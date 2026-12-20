// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   32
// Annotated:        0/32
// Exempt:           0
// Human-reviewed:   0/32
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       32
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Protocols.Imap;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache
{
    private const string MailboxFilter = "account=@a AND mailbox=@m";
    private const string EpochFilter = MailboxFilter + " AND epoch=@e";
    private const string MessageFilter = EpochFilter + " AND uid=@uid";
    private const string SummaryColumns = "uid,sender,subject,received,is_read,is_starred,is_body_cached,has_attachments";
    private string BodyTable => _splitBodies ? "message_bodies" : "messages";

    public async Task<IReadOnlyCollection<uint>> ReadUidsWithAttachmentsAsync(MailboxKey mailbox,
        IReadOnlyCollection<uint> uids, CancellationToken cancellationToken = default)
    {
        var states = await ReadSavedRowStatesAsync(mailbox, uids, cancellationToken).ConfigureAwait(false);
        return states.Where(pair => pair.Value.HasAttachments == true).Select(pair => pair.Key).ToArray();
    }

    public async Task<IReadOnlyDictionary<uint, bool>> ReadAttachmentMarksAsync(MailboxKey mailbox,
        IReadOnlyCollection<uint> uids, CancellationToken cancellationToken = default)
    {
        var states = await ReadSavedRowStatesAsync(mailbox, uids, cancellationToken).ConfigureAwait(false);
        return states.Where(pair => pair.Value.HasAttachments.HasValue)
            .ToDictionary(pair => pair.Key, pair => pair.Value.HasAttachments!.Value);
    }

    public async Task<IReadOnlyDictionary<uint, MailSavedRowState>> ReadSavedRowStatesAsync(MailboxKey mailbox,
        IReadOnlyCollection<uint> uids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mailbox);
        ArgumentNullException.ThrowIfNull(uids);
        if (uids.Count > IMailAttachmentStateCache.MaximumRequestedUids)
            throw new ArgumentOutOfRangeException(nameof(uids));
        var requested = uids.ToHashSet();
        if (requested.Contains(0)) throw new ArgumentException("A message UID is required.", nameof(uids));
        var states = new Dictionary<uint, MailSavedRowState>();
        if (requested.Count == 0) return states;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            using var command = Scoped(_connection!, null, mailbox);
            command.CommandText = $"SELECT uid,has_attachments,is_body_cached FROM messages WHERE {EpochFilter} AND uid>=@low AND uid<=@high ORDER BY uid";
            command.Parameters.AddWithValue("@low", (long)requested.Min());
            command.Parameters.AddWithValue("@high", (long)requested.Max());
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                uint uid = checked((uint)reader.GetInt64(0));
                if (requested.Contains(uid))
                    states.Add(uid, new(reader.IsDBNull(1) ? null : reader.GetBoolean(1), reader.GetBoolean(2)));
            }
            return states;
        }
        finally { _gate.Release(); }
    }

    public Task ReconcileMoveAsync(MailMessageKey source, MailMessageKey destination, CancellationToken cancellationToken = default) =>
        _mutationRecovery?.ReconcileMoveAsync(source, destination, cancellationToken)
        ?? MoveCoreAsync(source, destination, cancellationToken);

    private async Task MoveCoreAsync(MailMessageKey source, MailMessageKey destination, CancellationToken token)
    {
        var from = Box(source);
        var to = Box(destination);
        if (source.AccountId != destination.AccountId || source.MailboxId == destination.MailboxId ||
            source.Uid == 0 || destination.Uid == 0)
            throw new ArgumentException("A verified same-account move between different mailboxes is required.");

        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var connection = _connection!;
            var targetHead = ReadHead(connection, null, to);
            if (targetHead is not null && targetHead.Key != to)
                throw new InvalidDataException("Receive the destination mailbox before reconciling its changed epoch.");

            var sourceRow = ReadMessage(connection, null, source);
            var targetRow = ReadMessage(connection, null, destination);
            if (sourceRow is null && targetRow is null)
                throw new InvalidDataException("The cached source and destination are unavailable.");

            var movedBody = ReadBody(connection, null, source);
            var existingBody = ReadBody(connection, null, destination);
            byte[]? bodyBytes = existingBody is null && movedBody is not null
                ? JsonSerializer.SerializeToUtf8Bytes(movedBody with { Key = destination }, CacheJsonContext.Default.MailMessageBody)
                : null;
            if (bodyBytes?.Length > MaximumBodyBytes) throw new InvalidDataException("Rekeyed body exceeds supported bounds.");
            if (_profileMaximumBytes.HasValue)
            {
                var saved = (targetRow ?? sourceRow)!.Value.Summary with { Key = destination };
                ReserveProfileWrite(4096L + HeaderWriteBytes(saved) + (bodyBytes?.LongLength ?? 0));
            }
            token.ThrowIfCancellationRequested();
            using var transaction = connection.BeginTransaction();
            if (targetRow is null && sourceRow is { } original)
                WriteHeaders(connection, transaction, to, [original.Summary with { Key = destination }], token);

            bool? attachmentMark = targetRow?.AttachmentMark ?? sourceRow?.AttachmentMark;
            if (bodyBytes is not null)
                WriteBody(connection, transaction, destination, bodyBytes, attachmentMark);
            else if (attachmentMark.HasValue && targetRow?.AttachmentMark is null)
            {
                using var mark = Scoped(connection, transaction, to, destination.Uid);
                mark.Parameters.AddWithValue("@att", attachmentMark.Value);
                mark.CommandText = $"UPDATE messages SET has_attachments=@att WHERE {MessageFilter}";
                mark.ExecuteNonQuery();
            }

            if (targetHead is null)
            {
                var sourceHead = ReadHead(connection, transaction, from);
                if (sourceHead is null || sourceHead.Key != from)
                    throw new InvalidDataException("The destination cache head is unavailable.");
                WriteHead(connection, transaction, to, sourceHead.ReceivedAt);
            }

            DeleteMessage(connection, transaction, source);
            var revision = AdvanceSearchRevision(connection, transaction);
            token.ThrowIfCancellationRequested();
            transaction.Commit();
            RefreshSearchIndex(connection, revision, [source, destination], token);
        }
        finally { _gate.Release(); }
    }

    private static MailboxKey Box(MailMessageKey key) => new(key.AccountId, key.MailboxId, key.UidValidity);

    private static BroilerCommand Scoped(BroilerConnection connection, BroilerTransaction? transaction,
        MailboxKey mailbox, uint? uid = null)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("@a", mailbox.AccountId.ToString());
        command.Parameters.AddWithValue("@m", mailbox.MailboxId);
        command.Parameters.AddWithValue("@e", (long)mailbox.UidValidity);
        if (uid.HasValue) command.Parameters.AddWithValue("@uid", (long)uid.Value);
        return command;
    }

    private static CachedMailbox? ReadHead(BroilerConnection connection, BroilerTransaction? transaction, MailboxKey mailbox)
    {
        using var command = Scoped(connection, transaction, mailbox);
        command.CommandText = $"SELECT epoch,received FROM mailbox_heads WHERE {MailboxFilter}";
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new(new(mailbox.AccountId, mailbox.MailboxId, checked((uint)reader.GetInt64(0))), ParseDate(reader.GetString(1)))
            : null;
    }

    private static void WriteHead(BroilerConnection connection, BroilerTransaction transaction, MailboxKey mailbox,
        DateTimeOffset received)
    {
        using var command = Scoped(connection, transaction, mailbox);
        command.CommandText = $"DELETE FROM mailbox_heads WHERE {MailboxFilter}";
        command.ExecuteNonQuery();
        command.Parameters.AddWithValue("@date", FormatDate(received));
        command.CommandText = "INSERT INTO mailbox_heads VALUES (@a,@m,@e,@date)";
        command.ExecuteNonQuery();
    }

    private static (MailMessageSummary Summary, bool? AttachmentMark)? ReadMessage(BroilerConnection connection,
        BroilerTransaction? transaction, MailMessageKey key)
    {
        using var command = Scoped(connection, transaction, Box(key), key.Uid);
        command.CommandText = $"SELECT {SummaryColumns} FROM messages WHERE {MessageFilter}";
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? (ReadSummary(reader, Box(key)), reader.IsDBNull(7) ? null : reader.GetBoolean(7))
            : null;
    }

    private static MailMessageSummary ReadSummary(BroilerDataReader reader, MailboxKey mailbox) => new()
    {
        Key = new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, checked((uint)reader.GetInt64(0))),
        Sender = reader.GetString(1),
        Subject = reader.GetString(2),
        ReceivedAt = reader.IsDBNull(3) ? null : ParseDate(reader.GetString(3)),
        IsRead = reader.GetBoolean(4),
        IsStarred = reader.GetBoolean(5),
        IsBodyCached = reader.GetBoolean(6),
        HasAttachments = !reader.IsDBNull(7) && reader.GetBoolean(7)
    };

    private MailMessageBody? ReadBody(BroilerConnection connection, BroilerTransaction? transaction, MailMessageKey key)
    {
        using var command = Scoped(connection, transaction, Box(key), key.Uid);
        command.CommandText = $"SELECT body FROM {BodyTable} WHERE {MessageFilter}";
        if (command.ExecuteScalar() is not byte[] bytes) return null;
        if (bytes.Length > MaximumBodyBytes) throw new InvalidDataException("Cached body exceeds its supported limit.");
        MailMessageBody body;
        try
        {
            body = JsonSerializer.Deserialize(bytes, CacheJsonContext.Default.MailMessageBody)
                ?? throw new InvalidDataException("Cached message is incomplete.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Cached message body is corrupt.", error);
        }
        if (body.Key != key) throw new InvalidDataException("Cached message identity is invalid.");
        ValidateBody(body);
        return body;
    }

    private void WriteBody(BroilerConnection connection, BroilerTransaction transaction, MailMessageKey key,
        byte[] bytes, bool? attachmentMark)
    {
        using var command = Scoped(connection, transaction, Box(key), key.Uid);
        command.Parameters.AddWithValue("@body", bytes);
        string bodyUpdate = _splitBodies ? "" : ", body=@body";
        string markUpdate = attachmentMark.HasValue ? ", has_attachments=@att" : "";
        if (attachmentMark.HasValue) command.Parameters.AddWithValue("@att", attachmentMark.Value);
        command.CommandText = $"UPDATE messages SET is_body_cached=TRUE{bodyUpdate}{markUpdate} WHERE {MessageFilter}";
        if (command.ExecuteNonQuery() != 1)
            throw new InvalidDataException("Save the message header before its body.");
        if (!_splitBodies) return;

        command.CommandText = $"UPDATE message_bodies SET body=@body WHERE {MessageFilter}";
        int rows = command.ExecuteNonQuery();
        if (rows == 0)
        {
            command.CommandText = "INSERT INTO message_bodies VALUES (@a,@m,@e,@uid,@body)";
            command.ExecuteNonQuery();
        }
        else if (rows != 1)
        {
            throw new InvalidDataException("Multiple cached bodies share the same message identity.");
        }
    }

    private void DeleteMessage(BroilerConnection connection, BroilerTransaction transaction, MailMessageKey key)
    {
        using var command = Scoped(connection, transaction, Box(key), key.Uid);
        command.CommandText = $"DELETE FROM messages WHERE {MessageFilter}";
        command.ExecuteNonQuery();
        if (!_splitBodies) return;
        command.CommandText = $"DELETE FROM message_bodies WHERE {MessageFilter}";
        command.ExecuteNonQuery();
    }

    private static void EnsureCheckpointSchema(BroilerConnection connection, BroilerCommand command)
    {
        if (!connection.TableDatabase.TryGetTable("mailbox_checkpoints", out _))
        {
            command.CommandText = """
                CREATE TABLE mailbox_checkpoints (
                    account TEXT NOT NULL, mailbox TEXT NOT NULL, epoch INTEGER NOT NULL,
                    observed TEXT NOT NULL, membership BLOB NOT NULL, checksum TEXT NOT NULL
                )
                """;
            command.ExecuteNonQuery();
        }
        command.CommandText = "CREATE INDEX IF NOT EXISTS idx_checkpoint_account ON mailbox_checkpoints (account)";
        command.ExecuteNonQuery();
    }

    public async Task<MailMailboxCheckpoint> ApplyMailboxSnapshotAsync(MailMailboxSnapshot snapshot,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(snapshot.Mailbox);
        ArgumentNullException.ThrowIfNull(snapshot.Messages);
        var mailbox = snapshot.Mailbox;
        var rows = snapshot.Messages.ToArray();
        if (ImapMailboxName.Validate(mailbox.MailboxId) != mailbox.MailboxId || snapshot.ObservedAt == default ||
            rows.Length > MailMailboxSnapshot.MaximumMessages ||
            rows.Any(row => row is null || !mailbox.Contains(row.Key) || row.Sender is null || row.Subject is null ||
                row.Sender.Length > 8192 || row.Subject.Length > 8192) ||
            rows.Select(row => row.Key.Uid).Distinct().Count() != rows.Length)
            throw new ArgumentException("A complete snapshot requires bounded unique headers from one canonical mailbox epoch.");

        uint[] uids = rows.Select(row => row.Key.Uid).Order().ToArray();
        var membership = new byte[uids.Length * sizeof(uint)];
        for (int i = 0; i < uids.Length; i++)
            BinaryPrimitives.WriteUInt32BigEndian(membership.AsSpan(i * sizeof(uint)), uids[i]);
        string checksum = MembershipHash(membership);

        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var connection = _connection!;
            if (_profileMaximumBytes.HasValue) ReserveProfileWrite(4096L + membership.Length + rows.Sum(HeaderWriteBytes));
            using var transaction = connection.BeginTransaction();
            if (ReadHead(connection, transaction, mailbox)?.ReceivedAt > snapshot.ObservedAt ||
                ReadCheckpoint(connection, transaction, mailbox)?.ObservedAt > snapshot.ObservedAt)
                throw new InvalidDataException("A newer saved observation exists; obtain a fresh complete snapshot.");

            WriteHeaders(connection, transaction, mailbox, rows, token);
            WriteHead(connection, transaction, mailbox, snapshot.ObservedAt);
            using var command = Scoped(connection, transaction, mailbox);
            command.CommandText = $"DELETE FROM mailbox_checkpoints WHERE {MailboxFilter}";
            command.ExecuteNonQuery();
            command.Parameters.AddWithValue("@observed", FormatDate(snapshot.ObservedAt));
            command.Parameters.AddWithValue("@members", membership);
            command.Parameters.AddWithValue("@checksum", checksum);
            command.CommandText = "INSERT INTO mailbox_checkpoints VALUES (@a,@m,@e,@observed,@members,@checksum)";
            command.ExecuteNonQuery();
            long absent = CountAbsent(connection, transaction, mailbox, uids.ToHashSet(), token);
            var revision = AdvanceSearchRevision(connection, transaction);
            token.ThrowIfCancellationRequested();
            transaction.Commit();
            RefreshSearchIndex(connection, revision, rows.Select(row => row.Key), token);
            return new(mailbox, snapshot.ObservedAt, uids.Length, checksum, absent);
        }
        finally { _gate.Release(); }
    }

    public async Task<MailMailboxCheckpoint?> ReadMailboxCheckpointAsync(AccountId account, string mailboxId,
        CancellationToken token = default)
    {
        var mailbox = new MailboxKey(account, mailboxId, 1);
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var connection = _connection!;
            var checkpoint = ReadCheckpoint(connection, null, mailbox);
            if (checkpoint is null) return null;
            var (key, observedAt, uids, checksum) = checkpoint.Value;
            return new(key, observedAt, uids.Count, checksum, CountAbsent(connection, null, key, uids, token));
        }
        finally { _gate.Release(); }
    }

    private static (MailboxKey Key, DateTimeOffset ObservedAt, HashSet<uint> Uids, string Checksum)? ReadCheckpoint(
        BroilerConnection connection, BroilerTransaction? transaction, MailboxKey mailbox)
    {
        using var command = Scoped(connection, transaction, mailbox);
        command.CommandText = $"SELECT epoch,observed,membership,checksum FROM mailbox_checkpoints WHERE {MailboxFilter}";
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var key = new MailboxKey(mailbox.AccountId, mailbox.MailboxId, checked((uint)reader.GetInt64(0)));
        var observed = ParseDate(reader.GetString(1));
        var membership = (byte[])reader.GetValue(2);
        string checksum = reader.GetString(3);
        if (observed == default || membership.Length % sizeof(uint) != 0 ||
            membership.Length > MailMailboxSnapshot.MaximumMessages * sizeof(uint) || MembershipHash(membership) != checksum)
            throw new InvalidDataException("Mailbox checkpoint membership is incomplete or changed.");

        var uids = new HashSet<uint>();
        uint previous = 0;
        for (int i = 0; i < membership.Length; i += sizeof(uint))
        {
            uint uid = BinaryPrimitives.ReadUInt32BigEndian(membership.AsSpan(i));
            if (uid <= previous) throw new InvalidDataException("Invalid checkpoint UID order.");
            uids.Add(uid);
            previous = uid;
        }
        return (key, observed, uids, checksum);
    }

    private static string MembershipHash(byte[] membership) =>
        Convert.ToHexString(SHA256.HashData(membership)).ToLowerInvariant();

    internal async Task<OrphanDownloadedMailPage> FindOrphanDownloadedMailAsync(
        IReadOnlyCollection<AccountId> configured, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(configured);
        var known = configured.Select(id => id.ToString()).ToHashSet(StringComparer.Ordinal);
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            return FindOrphans(_connection!, known, token);
        }
        finally { _gate.Release(); }
    }

    private static OrphanDownloadedMailPage FindOrphans(BroilerConnection connection, HashSet<string> known, CancellationToken token)
    {
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        using var command = connection.CreateCommand();
        foreach (string sql in new[] { "SELECT account FROM messages", "SELECT account FROM mailbox_heads" })
        {
            command.CommandText = sql;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                token.ThrowIfCancellationRequested();
                string id = reader.GetString(0);
                if (known.Contains(id)) continue;
                ids.Add(id);
                if (ids.Count > 65) ids.Remove(ids.Max!);
            }
        }

        var results = new List<AccountDownloadedMailInfo>();
        foreach (string value in ids.Take(64))
        {
            results.Add(ReadDownloadedMailInfo(connection, ProfileStorageService.ParseStoredAccount(value), token));
        }
        return new(results.AsReadOnly(), ids.Count > 64);
    }

    private static AccountDownloadedMailInfo ReadDownloadedMailInfo(BroilerConnection connection, AccountId account,
        CancellationToken token)
    {
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@a", account.ToString());
        command.CommandText = "SELECT is_body_cached FROM messages WHERE account=@a";
        long headers = 0, bodies = 0, folders = 0;
        using (var rows = command.ExecuteReader())
        {
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                headers++;
                if (rows.GetBoolean(0)) bodies++;
            }
        }
        command.CommandText = "SELECT mailbox FROM mailbox_heads WHERE account=@a";
        using (var rows = command.ExecuteReader())
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                folders++;
            }
        string? label = null;
        if (connection.TableDatabase.TryGetTable("mail_account_labels", out _))
        {
            command.CommandText = "SELECT label FROM mail_account_labels WHERE account=@a";
            label = command.ExecuteScalar() as string;
            if (label is { Length: > 512 } || label?.Any(char.IsControl) == true) label = null;
        }
        return new(account, headers, bodies, folders) { LastKnownLabel = label };
    }

    private static void SaveAccountLabel(BroilerConnection connection, AccountId account, string label, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var command = connection.CreateCommand();
        if (!connection.TableDatabase.TryGetTable("mail_account_labels", out _))
        {
            command.CommandText = "CREATE TABLE mail_account_labels (account TEXT NOT NULL, label TEXT NOT NULL)";
            command.ExecuteNonQuery();
        }
        using var transaction = connection.BeginTransaction();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("@a", account.ToString());
        command.Parameters.AddWithValue("@label", label);
        command.CommandText = "DELETE FROM mail_account_labels WHERE account=@a; INSERT INTO mail_account_labels VALUES (@a,@label)";
        command.ExecuteNonQuery();
        token.ThrowIfCancellationRequested();
        transaction.Commit();
    }

    // Profile storage must verify its backup and pending operations before invoking account cleanup.
    internal async Task ClearAccountDownloadedMailAsync(AccountId account, CancellationToken token = default)
    {
        _ = new MailboxKey(account, "INBOX", 1);
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            ClearMail(_connection!, account, token);
        }
        finally { _gate.Release(); }
    }

    private void ClearMail(BroilerConnection connection, AccountId? account, CancellationToken token)
    {
        var keys = new List<MailMessageKey>();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        if (account is { } id) command.Parameters.AddWithValue("@a", id.ToString());
        string where = account.HasValue ? " WHERE account=@a" : "";
        if (account is { } owner && SearchIndexExists)
        {
            command.CommandText = "SELECT mailbox,epoch,uid FROM messages WHERE account=@a";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                token.ThrowIfCancellationRequested();
                keys.Add(new(owner, reader.GetString(0), checked((uint)reader.GetInt64(1)), checked((uint)reader.GetInt64(2))));
            }
        }

        command.CommandText = $"DELETE FROM messages{where}; DELETE FROM mailbox_heads{where}; DELETE FROM mailbox_checkpoints{where}";
        if (connection.TableDatabase.TryGetTable("mail_account_labels", out _))
            command.CommandText += $"; DELETE FROM mail_account_labels{where}";
        if (connection.TableDatabase.TryGetTable("mail_folder_lists", out _))
            command.CommandText += $"; DELETE FROM mail_folder_lists{where}";
        command.ExecuteNonQuery();
        if (_splitBodies)
        {
            command.CommandText = $"DELETE FROM message_bodies{where}";
            command.ExecuteNonQuery();
        }

        var revision = AdvanceSearchRevision(connection, transaction);
        token.ThrowIfCancellationRequested();
        transaction.Commit();
        if (account.HasValue) RefreshSearchIndex(connection, revision, keys, token);
        else
        {
            try
            {
                CloseSearchIndex();
                if (SearchIndexExists) File.Delete(SearchIndexPath);
            }
            catch (Exception error) when (IsIndexFailure(error)) { }
        }
    }

    private static long CountAbsent(BroilerConnection connection, BroilerTransaction? transaction,
        MailboxKey mailbox, HashSet<uint> included, CancellationToken token)
    {
        using var command = Scoped(connection, transaction, mailbox);
        command.CommandText = $"SELECT uid FROM messages WHERE {EpochFilter}";
        using var reader = command.ExecuteReader();
        long count = 0;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            if (!included.Contains(checked((uint)reader.GetInt64(0)))) count++;
        }
        return count;
    }
}
