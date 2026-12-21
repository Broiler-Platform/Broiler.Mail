// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   28
// Annotated:        0/28
// Exempt:           6
// Human-reviewed:   0/28
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       28
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Globalization;
using System.Text.Json;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

/// <summary>
/// Fully managed mail cache powered by Broiler.Data and ADO.NET.
/// </summary>
public sealed partial class BroilerDataMailCache : IMailCache, IMailFolderCache, IMailReadStateCache, IMailStarStateCache,
    IMailDeleteCache, IMailMoveCache, IMailAttachmentStateCache, IMailMailboxSnapshotCache, IMailCacheRecovery, IAccountMailRecoveryState, IMailLocalSearch, IMailSearchIndex, IDisposable
{
    public const int MaximumBodyBytes = 8 * 1024 * 1024;
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly bool _splitBodies;
    private readonly CacheMutationRecovery? _mutationRecovery;
    private BroilerConnection? _connection;
    private bool _isDisposed;

    public BroilerDataMailCache(string path) : this(path, requireProfileSchema: false) { }

    internal BroilerDataMailCache(string path, bool requireProfileSchema)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = string.Equals(path, ":memory:", StringComparison.OrdinalIgnoreCase)
            ? ":memory:"
            : Path.GetFullPath(path);

        if (_path != ":memory:")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        }

        var settings = new BroilerConnectionStringBuilder
        {
            DataSource = _path,
            UseJournal = _path != ":memory:" && !File.Exists(_path)
        };
        var connection = new BroilerConnection(settings.ConnectionString);
        try
        {
            connection.Open();
            if (requireProfileSchema)
            {
                ValidateProfileSchema(connection);
                _splitBodies = true;
            }
            else _splitBodies = EnsureSchema(connection);
            _connection = connection;
            if (_path != ":memory:")
                _mutationRecovery = new(_path, this, DeleteCoreAsync, MoveCoreAsync, UpdateFlagCoreAsync);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static bool EnsureSchema(BroilerConnection connection)
    {
        using var command = connection.CreateCommand();
        bool hasMessages = connection.TableDatabase.TryGetTable("messages", out var messages);
        bool hasBodies = connection.TableDatabase.TryGetTable("message_bodies", out _);
        bool hasEmbeddedBodies = hasMessages && messages!.Schema.Columns.Any(column => column.Name == "body");
        if (hasMessages && hasBodies == hasEmbeddedBodies)
            throw new InvalidDataException("The mail cache body tables have an unsupported layout.");

        if (!hasMessages && !hasBodies)
        {
            command.CommandText = """
                CREATE TABLE message_bodies (
                    account TEXT NOT NULL,
                    mailbox TEXT NOT NULL,
                    epoch INTEGER NOT NULL,
                    uid INTEGER NOT NULL,
                    body BLOB NOT NULL
                )
                """;
            command.ExecuteNonQuery();
            hasBodies = true;
        }

        if (!connection.TableDatabase.TryGetTable("mailbox_heads", out _))
        {
            command.CommandText = """
                CREATE TABLE mailbox_heads (
                    account TEXT NOT NULL,
                    mailbox TEXT NOT NULL,
                    epoch INTEGER NOT NULL,
                    received TEXT NOT NULL
                )
                """;
            command.ExecuteNonQuery();
        }

        if (!hasMessages)
        {
            command.CommandText = """
                CREATE TABLE messages (
                    account TEXT NOT NULL,
                    mailbox TEXT NOT NULL,
                    epoch INTEGER NOT NULL,
                    uid INTEGER NOT NULL,
                    sender TEXT NOT NULL,
                    subject TEXT NOT NULL,
                    received TEXT,
                    is_read BOOLEAN NOT NULL,
                    is_starred BOOLEAN NOT NULL,
                    is_body_cached BOOLEAN NOT NULL,
                    has_attachments BOOLEAN
                )
                """;
            command.ExecuteNonQuery();
        }

        EnsureCheckpointSchema(connection, command);
        EnsureSearchSchema(connection, command);
        command.CommandText = """
            CREATE INDEX IF NOT EXISTS idx_mbheads_account ON mailbox_heads (account);
            CREATE INDEX IF NOT EXISTS idx_msg_mailbox ON messages (mailbox);
            CREATE INDEX IF NOT EXISTS idx_msg_uid ON messages (uid);
            CREATE INDEX IF NOT EXISTS idx_msg_account ON messages (account);
            """;
        command.ExecuteNonQuery();
        if (hasBodies)
        {
            command.CommandText = """
                CREATE INDEX IF NOT EXISTS idx_body_uid ON message_bodies (uid);
                CREATE INDEX IF NOT EXISTS idx_body_account ON message_bodies (account);
                """;
            command.ExecuteNonQuery();
        }
        return hasBodies;
    }

    public async Task<CachedMailbox?> GetLatestMailboxAsync(AccountId account, string mailboxId,
        CancellationToken cancellationToken = default)
    {
        _ = new MailboxKey(account, mailboxId, 1);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            using var command = _connection!.CreateCommand();
            command.CommandText = "SELECT epoch, received FROM mailbox_heads WHERE account = @a AND mailbox = @m";
            command.Parameters.AddWithValue("@a", account.ToString());
            command.Parameters.AddWithValue("@m", mailboxId);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                uint epoch = checked((uint)reader.GetInt64(0));
                DateTimeOffset received = ParseDate(reader.GetString(1));
                return new CachedMailbox(new MailboxKey(account, mailboxId, epoch), received);
            }

            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<MailMessageSummary>> ReadSummariesAsync(MailboxKey mailbox, int maximumCount,
        uint? afterUid = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        if (maximumCount is < 1 or > 501) throw new ArgumentOutOfRangeException(nameof(maximumCount));
        if (afterUid == 0) throw new ArgumentOutOfRangeException(nameof(afterUid));

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            using var command = _connection!.CreateCommand();
            if (afterUid.HasValue)
            {
                command.CommandText = $"SELECT uid, sender, subject, received, is_read, is_starred, is_body_cached, has_attachments FROM messages WHERE account = @a AND mailbox = @m AND epoch = @e AND uid < @before ORDER BY uid DESC LIMIT {maximumCount}";
                command.Parameters.AddWithValue("@before", (long)afterUid.Value);
            }
            else
            {
                command.CommandText = $"SELECT uid, sender, subject, received, is_read, is_starred, is_body_cached, has_attachments FROM messages WHERE account = @a AND mailbox = @m AND epoch = @e ORDER BY uid DESC LIMIT {maximumCount}";
            }

            command.Parameters.AddWithValue("@a", mailbox.AccountId.ToString());
            command.Parameters.AddWithValue("@m", mailbox.MailboxId);
            command.Parameters.AddWithValue("@e", (long)mailbox.UidValidity);

            using var reader = command.ExecuteReader();
            var list = new List<MailMessageSummary>();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                list.Add(ReadSummary(reader, mailbox));
            }
            return list.AsReadOnly();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveSummariesAsync(MailboxKey mailbox, IReadOnlyList<MailMessageSummary> messages,
        DateTimeOffset receivedAt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        ArgumentNullException.ThrowIfNull(messages);

        var batch = messages.ToArray();
        if (batch.Length > 500 || batch.Any(m => !mailbox.Contains(m.Key) ||
            m.Sender is null || m.Subject is null || m.Sender.Length > 8192 || m.Subject.Length > 8192))
        {
            throw new ArgumentException("The bounded header batch must belong to one mailbox epoch.", nameof(messages));
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (_profileMaximumBytes.HasValue) ReserveProfileWrite(4096 + batch.Sum(HeaderWriteBytes));
            using var transaction = _connection!.BeginTransaction();
            try
            {
                WriteHeaders(_connection, transaction, mailbox, batch, cancellationToken);
                WriteHead(_connection, transaction, mailbox, receivedAt);

                var revision = AdvanceSearchRevision(_connection, transaction);
                cancellationToken.ThrowIfCancellationRequested();
                transaction.Commit();
                RefreshSearchIndex(_connection, revision, batch.Select(row => row.Key), cancellationToken);
            }
            catch
            {
                try { transaction.Rollback(); } catch { }
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private static void WriteHeaders(BroilerConnection connection, BroilerTransaction transaction, MailboxKey mailbox,
        IReadOnlyList<MailMessageSummary> batch, CancellationToken cancellationToken)
    {
        string accountIdStr = mailbox.AccountId.ToString();
        long epochVal = (long)mailbox.UidValidity;

        // Reuse prepared commands across the entire batch to leverage BroilerCommand AST caching
        using var selectCmd = connection.CreateCommand();
        selectCmd.Transaction = transaction;
        selectCmd.CommandText = "SELECT has_attachments FROM messages WHERE account = @a AND mailbox = @m AND epoch = @e AND uid = @uid";
        selectCmd.Parameters.AddWithValue("@a", accountIdStr);
        selectCmd.Parameters.AddWithValue("@m", mailbox.MailboxId);
        selectCmd.Parameters.AddWithValue("@e", epochVal);
        var pSelUid = selectCmd.Parameters.AddWithValue("@uid", 0L);

        using var updateCmd = connection.CreateCommand();
        updateCmd.Transaction = transaction;
        updateCmd.CommandText = "UPDATE messages SET sender = @sender, subject = @subject, received = @date, is_read = @read, is_starred = @star, has_attachments = @has_attachments WHERE account = @a AND mailbox = @m AND epoch = @e AND uid = @uid";
        var pUpdSender = updateCmd.Parameters.AddWithValue("@sender", "");
        var pUpdSubject = updateCmd.Parameters.AddWithValue("@subject", "");
        var pUpdDate = updateCmd.Parameters.AddWithValue("@date", DBNull.Value);
        var pUpdRead = updateCmd.Parameters.AddWithValue("@read", false);
        var pUpdStar = updateCmd.Parameters.AddWithValue("@star", false);
        var pUpdAtt = updateCmd.Parameters.AddWithValue("@has_attachments", DBNull.Value);
        updateCmd.Parameters.AddWithValue("@a", accountIdStr);
        updateCmd.Parameters.AddWithValue("@m", mailbox.MailboxId);
        updateCmd.Parameters.AddWithValue("@e", epochVal);
        var pUpdUid = updateCmd.Parameters.AddWithValue("@uid", 0L);

        using var insertCmd = connection.CreateCommand();
        insertCmd.Transaction = transaction;
        insertCmd.CommandText = "INSERT INTO messages (account, mailbox, epoch, uid, sender, subject, received, is_read, is_starred, is_body_cached, has_attachments) VALUES (@a, @m, @e, @uid, @sender, @subject, @date, @read, @star, @cached, @has_attachments)";
        insertCmd.Parameters.AddWithValue("@a", accountIdStr);
        insertCmd.Parameters.AddWithValue("@m", mailbox.MailboxId);
        insertCmd.Parameters.AddWithValue("@e", epochVal);
        var pInsUid = insertCmd.Parameters.AddWithValue("@uid", 0L);
        var pInsSender = insertCmd.Parameters.AddWithValue("@sender", "");
        var pInsSubject = insertCmd.Parameters.AddWithValue("@subject", "");
        var pInsDate = insertCmd.Parameters.AddWithValue("@date", DBNull.Value);
        var pInsRead = insertCmd.Parameters.AddWithValue("@read", false);
        var pInsStar = insertCmd.Parameters.AddWithValue("@star", false);
        insertCmd.Parameters.AddWithValue("@cached", false);
        var pInsAtt = insertCmd.Parameters.AddWithValue("@has_attachments", DBNull.Value);

        foreach (var msg in batch)
        {
            cancellationToken.ThrowIfCancellationRequested();

            long uidVal = (long)msg.Key.Uid;
            pSelUid.Value = uidVal;

            bool exists = false;
            bool? existingAtt = null;
            using (var reader = selectCmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    exists = true;
                    existingAtt = reader.IsDBNull(0) ? null : reader.GetBoolean(0);
                }
            }

            bool? finalAtt = existingAtt ?? (msg.HasAttachments ? true : null);
            object dateParam = msg.ReceivedAt is { } date ? FormatDate(date) : DBNull.Value;
            object attParam = finalAtt.HasValue ? finalAtt.Value : DBNull.Value;

            if (exists)
            {
                pUpdSender.Value = msg.Sender;
                pUpdSubject.Value = msg.Subject;
                pUpdDate.Value = dateParam;
                pUpdRead.Value = msg.IsRead;
                pUpdStar.Value = msg.IsStarred;
                pUpdAtt.Value = attParam;
                pUpdUid.Value = uidVal;
                updateCmd.ExecuteNonQuery();
            }
            else
            {
                pInsUid.Value = uidVal;
                pInsSender.Value = msg.Sender;
                pInsSubject.Value = msg.Subject;
                pInsDate.Value = dateParam;
                pInsRead.Value = msg.IsRead;
                pInsStar.Value = msg.IsStarred;
                pInsAtt.Value = attParam;
                insertCmd.ExecuteNonQuery();
            }
        }
    }

    public async Task<MailMessageBody?> ReadBodyAsync(MailboxKey mailbox, uint uid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        ArgumentOutOfRangeException.ThrowIfZero(uid);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            return ReadBody(_connection!, null, new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveBodyAsync(MailboxKey mailbox, MailMessageBody body, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        ArgumentNullException.ThrowIfNull(body);
        if (!mailbox.Contains(body.Key)) throw new ArgumentException("Body belongs to another mailbox epoch.", nameof(body));
        ValidateBody(body);

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(body, CacheJsonContext.Default.MailMessageBody);
        if (bytes.Length > MaximumBodyBytes) throw new InvalidDataException("Message body exceeds the local cache limit.");

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (_profileMaximumBytes.HasValue)
            {
                var header = ReadMessage(_connection!, null, body.Key)?.Summary
                    ?? throw new InvalidDataException("Save the message header before its body.");
                ReserveProfileWrite(4096L + HeaderWriteBytes(header) + bytes.LongLength);
            }
            using var transaction = _connection!.BeginTransaction();
            try
            {
                bool? attachmentMark = body.Attachments is { } list && (list.Count > 0 || !body.IsAttachmentListIncomplete)
                    ? list.Count > 0
                    : null;
                WriteBody(_connection, transaction, body.Key, bytes, attachmentMark);

                var revision = AdvanceSearchRevision(_connection, transaction);
                cancellationToken.ThrowIfCancellationRequested();
                transaction.Commit();
                RefreshSearchIndex(_connection, revision, [body.Key], cancellationToken);
            }
            catch
            {
                try { transaction.Rollback(); } catch { }
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task UpdateReadStateAsync(MailMessageKey key, bool isRead, CancellationToken cancellationToken = default) =>
        _mutationRecovery?.UpdateFlagAsync(key, isRead, starred: false, cancellationToken)
        ?? UpdateFlagCoreAsync(key, isRead, starred: false, cancellationToken);

    public Task UpdateStarStateAsync(MailMessageKey key, bool isStarred, CancellationToken cancellationToken = default) =>
        _mutationRecovery?.UpdateFlagAsync(key, isStarred, starred: true, cancellationToken)
        ?? UpdateFlagCoreAsync(key, isStarred, starred: true, cancellationToken);

    private async Task UpdateFlagCoreAsync(MailMessageKey key, bool value, bool starred, CancellationToken token)
    {
        var mailbox = Box(key);
        if (key.Uid == 0) throw new ArgumentException("A message UID is required.", nameof(key));
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            token.ThrowIfCancellationRequested();
            if (_profileMaximumBytes.HasValue)
            {
                var header = ReadMessage(_connection!, null, key)?.Summary
                    ?? throw new InvalidDataException("The cached message is no longer available.");
                ReserveProfileWrite(4096 + HeaderWriteBytes(header));
            }
            using var command = Scoped(_connection!, null, mailbox, key.Uid);
            string column = starred ? "is_starred" : "is_read";
            command.CommandText = $"UPDATE messages SET {column}=@value WHERE {MessageFilter}";
            command.Parameters.AddWithValue("@value", value);
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidDataException("The cached message is no longer available.");
        }
        finally { _gate.Release(); }
    }

    public int GetPendingRecoveryCount(AccountId account) => _mutationRecovery?.GetPendingRecoveryCount(account) ?? 0;

    public int PendingRecoveryCount => _mutationRecovery?.PendingRecoveryCount ?? 0;

    public Task<int> GetPendingRecoveryCountAsync(CancellationToken cancellationToken = default) =>
        _mutationRecovery?.GetPendingRecoveryCountAsync(cancellationToken) ?? Task.FromResult(0);

    public Task<IReadOnlyList<MailUncertainAction>> ReadUncertainActionsAsync(CancellationToken cancellationToken = default) =>
        _mutationRecovery?.ReadUncertainActionsAsync(cancellationToken)
        ?? Task.FromResult<IReadOnlyList<MailUncertainAction>>([]);

    public Task DismissUncertainActionAsync(Guid id, CancellationToken cancellationToken = default) =>
        _mutationRecovery?.DismissUncertainActionAsync(id, cancellationToken) ?? Task.CompletedTask;

    public Task<MailCacheRecoveryReport> RepairAsync(CancellationToken cancellationToken = default) =>
        _mutationRecovery?.RepairAsync(cancellationToken) ?? Task.FromResult(new MailCacheRecoveryReport(0, 0));

    public Task ReconcilePermanentDeleteAsync(MailMessageKey key, CancellationToken cancellationToken = default) =>
        _mutationRecovery?.ReconcilePermanentDeleteAsync(key, cancellationToken) ?? DeleteCoreAsync(key, cancellationToken);

    private async Task DeleteCoreAsync(MailMessageKey key, CancellationToken cancellationToken)
    {
        _ = new MailboxKey(key.AccountId, key.MailboxId, key.UidValidity);
        if (key.Uid == 0) throw new ArgumentException("A message UID is required.", nameof(key));

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            using var transaction = _connection!.BeginTransaction();
            DeleteMessage(_connection, transaction, key);
            var revision = AdvanceSearchRevision(_connection, transaction);
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
            RefreshSearchIndex(_connection, revision, [key], cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<string>> GetCachedMailboxIdsAsync(AccountId account, CancellationToken cancellationToken = default)
    {
        _ = new MailboxKey(account, "INBOX", 1);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            using var command = _connection!.CreateCommand();
            command.CommandText = "SELECT mailbox FROM mailbox_heads WHERE account = @a ORDER BY mailbox ASC";
            command.Parameters.AddWithValue("@a", account.ToString());

            using var reader = command.ExecuteReader();
            var names = new List<string>();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                string name = reader.GetString(0);
                if (name.Length is < 1 or > 1024 || name.Any(char.IsControl) || names.Count >= 512)
                {
                    throw new InvalidDataException("Saved mailbox catalog exceeds supported bounds.");
                }
                names.Add(name);
            }
            return names.AsReadOnly();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _gate.Wait();
        try
        {
            if (_isDisposed) return;
            _isDisposed = true;
            try { CloseSearchIndex(); }
            finally
            {
                _connection?.Dispose();
                _connection = null;
            }
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_isDisposed, this);

    private static string FormatDate(DateTimeOffset value) => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset ParseDate(string value) => DateTimeOffset.ParseExact(value, "O", CultureInfo.InvariantCulture);

    private static void ValidateBody(MailMessageBody body)
    {
        if (body.PlainText is null || body.PlainText.Length > 32000 ||
            body.RetainedBodyText?.Length > MailMessageBody.MaximumRetainedTextCharacters ||
            body.HtmlText?.Length > 1_280_000 ||
            body.EmbeddedImages is null || body.EmbeddedImages.Count > MailEmbeddedImage.MaximumImageCount ||
            body.EmbeddedImages.Any(pair => pair.Key.Length > 4096 || pair.Value is null || pair.Value.Data is null || pair.Value.Data.Length > MailEmbeddedImage.MaximumImageBytes) ||
            body.EmbeddedImages.Sum(pair => (long)pair.Value.Data.Length) > MailEmbeddedImage.MaximumTotalBytes)
        {
            throw new InvalidDataException("Cached body exceeds supported text/image bounds.");
        }

        if (body.Attachments is { } attachments &&
            (attachments.Count > MailAttachmentDescriptor.MaximumCount || attachments.Any(attachment => attachment is null ||
                attachment.PartNumber is < 1 or > 256 ||
                string.IsNullOrEmpty(attachment.FileName) || attachment.FileName.Length > MailAttachmentDescriptor.MaximumFileNameLength ||
                attachment.FileName.Any(char.IsControl) ||
                attachment.MediaType is null || attachment.MediaType.Length > 127 ||
                attachment.DecodedBytes is < 0 or > 12 * 1024 * 1024)))
        {
            throw new InvalidDataException("Cached attachment list exceeds supported bounds.");
        }
    }
}
