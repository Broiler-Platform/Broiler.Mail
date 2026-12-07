using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace Broiler.Mail.ProfileConverter;

public sealed record ProfileConversionResult(string Directory, long Headers, long Bodies, long Mailboxes, long Checkpoints);

public static class LegacyProfileConverter
{
    public static async Task<ProfileConversionResult> ConvertAsync(string sourceDirectory, string destinationDirectory,
        bool fromBackup = false, CancellationToken token = default)
    {
        string source = Path.GetFullPath(sourceDirectory);
        string destination = Path.GetFullPath(destinationDirectory);
        if (ProfileStorageService.Within(destination, source))
            throw new ArgumentException("Choose a new profile folder outside the source.");
        token.ThrowIfCancellationRequested();
        if (!Directory.Exists(source) || (File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Choose an existing local source folder without directory links.");
        var target = ProfileStorageService.NewDestination(destination);
        try
        {
            if (fromBackup)
            {
                var backup = ProfileStorageService.ReadBackupManifest(source);
                if (backup.SchemaVersion != 1) throw new InvalidDataException("This backup already uses Broiler.Data. Restore it through Mail.");
                string verified = Path.Combine(target.Stage, "legacy-backup");
                Directory.CreateDirectory(verified);
                ProfileStorageService.CopyBackupFiles(source, verified, backup, token);
                var manifest = MailProfile.ReadManifest(Path.Combine(verified, "profile.json"));
                var converted = await ImportAsync(verified, target.Stage, manifest, rebuildSearch: false, token).ConfigureAwait(false);
                // Every copied file is named in the validated v1 manifest. Remove the staging copy before publication.
                foreach (var file in backup.Files) File.Delete(Path.Combine(verified, file.Name));
                Directory.Delete(verified);
                return Publish(converted);
            }

            using var lease = MailProfile.AcquireLease(source);
            var sourceManifest = MailProfile.ReadManifest(Path.Combine(source, "profile.json"));
            if (sourceManifest.SchemaVersion != 1) throw new InvalidDataException("This profile already uses Broiler.Data.");
            using var configuration = ProfileStorageService.AcquireConfigurationLocks(source, 1, token);
            var result = await ImportAsync(source, target.Stage, sourceManifest,
                File.Exists(Path.Combine(source, MailProfile.SqliteCacheName + ".search.db")), token).ConfigureAwait(false);
            await new FileMessageSourceExports(source).CopySavedFilesForConversionAsync(target.Stage, token).ConfigureAwait(false);
            return Publish(result);

            ProfileConversionResult Publish(ProfileConversionResult result)
            {
                token.ThrowIfCancellationRequested();
                Directory.Move(target.Stage, target.Destination);
                return result with { Directory = target.Destination };
            }
        }
        finally { target.Cleanup(); }
    }

    private static async Task<ProfileConversionResult> ImportAsync(string source, string stage, ProfileManifest manifest,
        bool rebuildSearch, CancellationToken token)
    {
        string sourceCache = Path.Combine(source, MailProfile.SqliteCacheName);
        if ((File.GetAttributes(sourceCache) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("The legacy cache must be a local file without links.");
        using var legacy = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = sourceCache, Mode = SqliteOpenMode.ReadOnly, Pooling = false, DefaultTimeout = 2
        }.ToString());
        legacy.Open();
        using var read = legacy.BeginTransaction(deferred: true);
        using var command = legacy.CreateCommand();
        command.Transaction = read;
        long version = ValidateSource(command);
        foreach (string file in ProfileStorageService.ConfigurationFileNames(1))
        {
            string path = Path.Combine(source, file);
            if (!File.Exists(path)) continue;
            string name = file.StartsWith(MailProfile.SqliteCacheName + ".", StringComparison.Ordinal)
                ? MailProfile.BroilerDataCacheName + file[MailProfile.SqliteCacheName.Length..]
                : file;
            ProfileStorageService.CopyAndHash(path, Path.Combine(stage, name), name, token);
        }

        string database = Path.Combine(stage, MailProfile.BroilerDataCacheName);
        var samples = new List<Sample>();
        long headers = 0, bodies = 0, heads = 0, checkpoints = 0;
        CachedMailbox? sampleHead = null;
        MailMailboxCheckpoint? sampleCheckpoint = null;
        using (var cache = new BroilerDataMailCache(database))
        {
            cache.SetInitialProfileQuota(manifest.CacheMaximumBytes);
            command.CommandText = "SELECT account,mailbox,epoch,uid,sender,subject,received,is_read," +
                (version >= 2 ? "is_starred," : "0,") + (version >= 6 ? "has_attachments," : "NULL,") +
                "length(body),body FROM messages ORDER BY account,mailbox,epoch,uid";
            using (var rows = command.ExecuteReader())
            {
                var batch = new List<ImportedMailRow>();
                MailboxKey? mailbox = null;
                long bytes = 0;
                while (rows.Read())
                {
                    token.ThrowIfCancellationRequested();
                    var box = ReadBox(rows);
                    long size = rows.IsDBNull(10) ? 0 : rows.GetInt64(10);
                    if (size > BroilerDataMailCache.MaximumBodyBytes)
                        throw new InvalidDataException("A legacy saved body exceeds the supported size.");
                    if (batch.Count > 0 && (mailbox != box || batch.Count == 500 || bytes + size > 4 * 1024 * 1024))
                    {
                        await cache.ImportMessagesAsync(mailbox!, batch, token).ConfigureAwait(false);
                        batch.Clear();
                        bytes = 0;
                    }
                    mailbox = box;
                    bool? mark = rows.IsDBNull(9) ? null : ReadBoolean(rows, 9);
                    var summary = new MailMessageSummary
                    {
                        Key = new(box.AccountId, box.MailboxId, box.UidValidity, checked((uint)rows.GetInt64(3))),
                        Sender = rows.GetString(4),
                        Subject = rows.GetString(5),
                        ReceivedAt = rows.IsDBNull(6) ? null : ReadDate(rows, 6),
                        IsRead = ReadBoolean(rows, 7),
                        IsStarred = ReadBoolean(rows, 8),
                        IsBodyCached = !rows.IsDBNull(11),
                        HasAttachments = mark == true
                    };
                    var payload = summary.IsBodyCached ? rows.GetFieldValue<byte[]>(11) : null;
                    var mail = new ImportedMailRow(summary, mark, payload);
                    batch.Add(mail);
                    bytes += size;
                    if (headers == 0 || headers % 10_000 == 0 || bodies == 0 && payload is not null)
                        samples.Add(CaptureSample(mail));
                    headers++;
                    if (payload is not null) bodies++;
                }
                if (batch.Count > 0)
                {
                    samples.Add(CaptureSample(batch[^1]));
                    await cache.ImportMessagesAsync(mailbox!, batch, token).ConfigureAwait(false);
                }
            }

            command.CommandText = "SELECT account,mailbox,epoch,received FROM mailbox_heads";
            using (var rows = command.ExecuteReader())
                while (rows.Read())
                {
                    token.ThrowIfCancellationRequested();
                    var head = new CachedMailbox(ReadBox(rows), ReadDate(rows, 3));
                    await cache.ImportHeadAsync(head, token).ConfigureAwait(false);
                    sampleHead = head;
                    heads++;
                }

            if (version >= 5)
            {
                long members = 0;
                command.CommandText = "SELECT account,mailbox,epoch,observed,uid_count,uid_hash FROM mailbox_snapshots";
                using (var rows = command.ExecuteReader())
                    while (rows.Read())
                    {
                        token.ThrowIfCancellationRequested();
                        var box = ReadBox(rows);
                        var observed = ReadDate(rows, 3);
                        long count = rows.GetInt64(4);
                        if (count is < 0 or > MailMailboxSnapshot.MaximumMessages)
                            throw new InvalidDataException("A legacy mailbox checkpoint exceeds its membership limit.");
                        string checksum = rows.GetString(5);
                        byte[] membership = ReadMembership(legacy, read, box, (int)count, checksum, token);
                        await cache.ImportCheckpointAsync(box, observed, membership, checksum, token).ConfigureAwait(false);
                        sampleCheckpoint = new(box, observed, (int)count, checksum, 0);
                        checkpoints++;
                        members += count;
                    }
                command.CommandText = "SELECT count(*) FROM mailbox_snapshot_uids";
                if ((long)command.ExecuteScalar()! != members)
                    throw new InvalidDataException("The legacy cache has unlinked checkpoint membership.");
            }
            _ = await cache.CompactImportedCacheAsync(token).ConfigureAwait(false);
        }
        MailProfile.WriteManifest(Path.Combine(stage, "profile.json"), manifest with { SchemaVersion = 2 }, token);
        ProfileStorageService.ValidateProfileFiles(stage, manifest.ProfileId, 2, token);
        using (var profile = MailProfile.Open(stage))
        {
            var cache = (BroilerDataMailCache)profile.OpenCache();
            if (await cache.ImportCountsAsync(token).ConfigureAwait(false) != (headers, bodies, heads, checkpoints))
                throw new InvalidDataException("The converted cache has different record counts.");
            foreach (var sample in samples)
                if (!await cache.VerifyImportedRowAsync(sample.Summary, sample.AttachmentMark, sample.BodyHash, token).ConfigureAwait(false))
                    throw new InvalidDataException("A converted message or saved body did not match its source.");
            if (sampleHead is { } head &&
                await cache.GetLatestMailboxAsync(head.Key.AccountId, head.Key.MailboxId, token).ConfigureAwait(false) != head)
                throw new InvalidDataException("A converted mailbox head did not match its source.");
            if (sampleCheckpoint is { } checkpoint)
            {
                var saved = await cache.ReadMailboxCheckpointAsync(checkpoint.Mailbox.AccountId, checkpoint.Mailbox.MailboxId, token).ConfigureAwait(false);
                if (saved is null || saved with { RetainedAbsentMessages = 0 } != checkpoint)
                    throw new InvalidDataException("A converted mailbox checkpoint did not match its source.");
            }
            if (rebuildSearch) await cache.RebuildSearchIndexAsync(token).ConfigureAwait(false);
        }
        return new(stage, headers, bodies, heads, checkpoints);
    }

    private static byte[] ReadMembership(SqliteConnection legacy, SqliteTransaction read, MailboxKey box, int count,
        string checksum, CancellationToken token)
    {
        using var command = legacy.CreateCommand();
        command.Transaction = read;
        command.CommandText = "SELECT uid FROM mailbox_snapshot_uids WHERE account=$a AND mailbox=$m AND epoch=$e ORDER BY uid LIMIT 4097";
        command.Parameters.AddWithValue("$a", box.AccountId.ToString());
        command.Parameters.AddWithValue("$m", box.MailboxId);
        command.Parameters.AddWithValue("$e", (long)box.UidValidity);
        using var rows = command.ExecuteReader();
        var data = new byte[count * sizeof(uint)];
        int i = 0;
        uint previous = 0;
        while (rows.Read())
        {
            token.ThrowIfCancellationRequested();
            uint uid = checked((uint)rows.GetInt64(0));
            if (i == count || uid <= previous) throw new InvalidDataException("The legacy checkpoint membership is invalid.");
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(i++ * sizeof(uint)), uid);
            previous = uid;
        }
        if (i != count || !Convert.ToHexString(SHA256.HashData(data)).Equals(checksum, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The legacy checkpoint membership did not match its checksum.");
        return data;
    }

    private static long ValidateSource(SqliteCommand command)
    {
        const long mailApplicationId = 0x424D4149;
        command.CommandText = "PRAGMA user_version";
        long version = (long)command.ExecuteScalar()!;
        command.CommandText = "PRAGMA application_id";
        if (version is < 1 or > 6 || (long)command.ExecuteScalar()! != mailApplicationId)
            throw new InvalidDataException("The SQLite cache has an unsupported schema or application identity.");
        command.CommandText = "PRAGMA quick_check";
        if ((string?)command.ExecuteScalar() != "ok")
            throw new InvalidDataException("The SQLite cache failed its integrity check.");
        if (version >= 3)
        {
            command.CommandText = "SELECT revision FROM cache_search_state WHERE id=1";
            if (command.ExecuteScalar() is not long revision || revision < 0)
                throw new InvalidDataException("The SQLite cache search revision is missing or invalid.");
        }
        return version;
    }

    private static MailboxKey ReadBox(SqliteDataReader row) =>
        new(ProfileStorageService.ParseStoredAccount(row.GetString(0)), row.GetString(1), checked((uint)row.GetInt64(2)));

    private static DateTimeOffset ReadDate(SqliteDataReader row, int ordinal) =>
        DateTimeOffset.ParseExact(row.GetString(ordinal), "O", CultureInfo.InvariantCulture);

    private static bool ReadBoolean(SqliteDataReader row, int ordinal) => row.GetInt64(ordinal) switch
    {
        0 => false,
        1 => true,
        _ => throw new InvalidDataException("A legacy cached flag is invalid.")
    };

    private static Sample CaptureSample(ImportedMailRow mail) =>
        new(mail.Summary, mail.AttachmentMark, mail.Body is { } bytes ? SHA256.HashData(bytes) : null);

    private sealed record Sample(MailMessageSummary Summary, bool? AttachmentMark, byte[]? BodyHash);
}
