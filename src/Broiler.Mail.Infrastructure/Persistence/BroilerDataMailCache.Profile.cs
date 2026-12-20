// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   20
// Annotated:        0/20
// Exempt:           1
// Human-reviewed:   0/20
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       20
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache : IProfileCacheStorage
{
    private long? _profileMaximumBytes;

    internal void SetInitialProfileQuota(long maximumBytes) => _profileMaximumBytes = maximumBytes;

    string IProfileCacheStorage.DatabasePath => _path;

    Task<T> IProfileCacheStorage.WithStorageAsync<T>(Func<IProfileCacheSession, T> operation, CancellationToken token) =>
        WithProfileConnectionAsync(connection => operation(new StorageSession(this, connection)), token);

    private async Task<T> WithProfileConnectionAsync<T>(Func<BroilerConnection, T> operation, CancellationToken token)
    {
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            token.ThrowIfCancellationRequested();
            return operation(_connection!);
        }
        finally { _gate.Release(); }
    }

    private sealed class StorageSession(BroilerDataMailCache cache, BroilerConnection connection) : IProfileCacheSession
    {
        public (long Headers, long Bodies) CountMail(CancellationToken token)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT is_body_cached FROM messages";
            using var rows = command.ExecuteReader();
            long headers = 0, bodies = 0;
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                headers++;
                if (rows.GetBoolean(0)) bodies++;
            }
            return (headers, bodies);
        }

        public AccountDownloadedMailInfo CountMail(AccountId account, CancellationToken token) =>
            ReadDownloadedMailInfo(connection, account, token);

        public OrphanDownloadedMailPage FindOrphans(IReadOnlyCollection<AccountId> configured, CancellationToken token) =>
            BroilerDataMailCache.FindOrphans(connection, configured.Select(id => id.ToString()).ToHashSet(StringComparer.Ordinal), token);

        public void SetPolicy(ProfileStoragePolicy policy, Action persist)
        {
            if (policy.MaximumBytes < MailProfile.MinimumCacheBytes || policy.MaximumBytes > MailProfile.MaximumCacheBytes ||
                !Enum.IsDefined(policy.Downloads))
                throw new ArgumentOutOfRangeException(nameof(policy), "Choose a cache quota within the supported range and a valid download policy.");
            if (new FileInfo(cache._path).Length > policy.MaximumBytes)
                throw new InvalidOperationException("The existing database allocation exceeds that limit. Choose a larger quota or use recovery-backed cleanup first.");
            persist();
            cache._profileMaximumBytes = policy.MaximumBytes;
        }

        public void CopyDatabase(string destination, CancellationToken token)
        {
            using var input = new FileStream(cache._path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            byte[] buffer = new byte[64 * 1024];
            int read;
            while ((read = input.Read(buffer)) != 0)
            {
                token.ThrowIfCancellationRequested();
                output.Write(buffer, 0, read);
            }
            output.Flush(flushToDisk: true);
        }

        public bool SearchIndexEnabled => cache.SearchIndexExists;

        public void ClearMail(AccountId? account, CancellationToken token) => cache.ClearMail(connection, account, token);

        public void SaveAccountLabel(AccountId account, string label, CancellationToken token) =>
            BroilerDataMailCache.SaveAccountLabel(connection, account, label, token);

        public void ReplaceWithEmptyCache(CancellationToken token) => cache.ReplaceWithEmptyCache(token);

        public bool Compact()
        {
            try { return connection.Checkpoint(maximumTemporaryBytes: cache._profileMaximumBytes ?? MailProfile.DefaultCacheBytes); }
            catch (Exception error) when (IsIndexFailure(error)) { return false; }
        }
    }

    internal static void ValidateProfileSnapshot(string path, CancellationToken token)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length == 0) throw new InvalidDataException("The Broiler.Data cache file is missing or empty.");
        long length = file.Length;
        using (var connection = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path }.ConnectionString))
        {
            connection.Open();
            ValidateProfileSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT account,mailbox FROM mailbox_checkpoints";
            using var rows = command.ExecuteReader();
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                var account = ProfileStorageService.ParseStoredAccount(rows.GetString(0));
                _ = ReadCheckpoint(connection, null, new(account, rows.GetString(1), 1));
            }

        }
        if (new FileInfo(path).Length != length)
            throw new InvalidDataException("The Broiler.Data cache required journal repair during verification.");
    }

    private static void ValidateProfileSchema(BroilerConnection connection)
    {
        RequireTable("messages", "account", "mailbox", "epoch", "uid", "sender", "subject", "received", "is_read", "is_starred", "is_body_cached", "has_attachments");
        RequireTable("message_bodies", "account", "mailbox", "epoch", "uid", "body");
        RequireTable("mailbox_heads", "account", "mailbox", "epoch", "received");
        RequireTable("mailbox_checkpoints", "account", "mailbox", "epoch", "observed", "membership", "checksum");
        RequireTable("mail_search_state", "revision");
        if (connection.TableDatabase.TryGetTable("mail_account_labels", out _)) RequireTable("mail_account_labels", "account", "label");
        if (connection.TableDatabase.TryGetTable("mail_folder_lists", out _)) RequireTable("mail_folder_lists", "account", "folders");
        _ = ReadSearchRevision(connection);

        void RequireTable(string name, params string[] columns)
        {
            if (!connection.TableDatabase.TryGetTable(name, out var table) ||
                !table.Schema.Columns.Select(column => column.Name).SequenceEqual(columns, StringComparer.Ordinal))
                throw new InvalidDataException($"Unsupported Broiler.Data Mail table {name}.");
        }
    }

    // The pinned provider's public transaction API has no admission hook. Reserve an upper bound
    // for the Mail rows and framing before any operation that can increase the retained data.
    private void ReserveProfileWrite(long bytes)
    {
        if (_profileMaximumBytes is not { } maximum || new FileInfo(_path).Length <= maximum - bytes) return;
        if (_connection!.Checkpoint(maximumTemporaryBytes: maximum) && new FileInfo(_path).Length <= maximum - bytes) return;
        throw new IOException("The cache write would exceed the configured quota. Increase the quota or clear downloaded mail.");
    }

    private static long HeaderWriteBytes(MailMessageSummary row) =>
        384L + Encoding.UTF8.GetByteCount(row.Key.MailboxId) + Encoding.UTF8.GetByteCount(row.Sender) +
        Encoding.UTF8.GetByteCount(row.Subject);
}
