// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           0
// Human-reviewed:   0/8
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Security.Cryptography;
using System.Text.Json;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

internal sealed record ImportedMailRow(MailMessageSummary Summary, bool? AttachmentMark, byte[]? Body);

public sealed partial class BroilerDataMailCache
{
    internal Task<bool> ImportMessagesAsync(MailboxKey mailbox, IReadOnlyList<ImportedMailRow> rows, CancellationToken token) =>
        WithProfileConnectionAsync(connection =>
        {
            long reservation = 4096;
            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();
                if (!mailbox.Contains(row.Summary.Key) || row.Summary.Key.Uid == 0 ||
                    row.Summary.Subject.Length > 8192 || row.Summary.Sender.Length > 8192 ||
                    row.Summary.IsBodyCached != (row.Body is not null))
                    throw new InvalidDataException("A legacy message has an unsupported identity or header.");
                if (row.Body is { Length: > MaximumBodyBytes })
                    throw new InvalidDataException("A legacy message body exceeds the supported size.");
                if (row.Body is not null)
                {
                    var body = JsonSerializer.Deserialize(row.Body, CacheJsonContext.Default.MailMessageBody)
                        ?? throw new InvalidDataException("A legacy saved body is incomplete.");
                    if (body.Key != row.Summary.Key) throw new InvalidDataException("A legacy saved body has a different message identity.");
                    ValidateBody(body);
                }
                reservation += HeaderWriteBytes(row.Summary) * (row.Body is null ? 1 : 2) + (row.Body?.LongLength ?? 0);
            }
            ReserveProfileWrite(reservation);
            using var transaction = connection.BeginTransaction();
            WriteHeaders(connection, transaction, mailbox, rows.Select(row => row.Summary).ToArray(), token);
            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();
                if (row.Body is not null)
                    WriteBody(connection, transaction, row.Summary.Key, row.Body, row.AttachmentMark);
                else if (row.AttachmentMark == false)
                {
                    using var mark = Scoped(connection, transaction, mailbox, row.Summary.Key.Uid);
                    mark.CommandText = $"UPDATE messages SET has_attachments=FALSE WHERE {MessageFilter}";
                    mark.ExecuteNonQuery();
                }
            }
            token.ThrowIfCancellationRequested();
            transaction.Commit();
            return true;
        }, token);

    internal Task<bool> ImportHeadAsync(CachedMailbox head, CancellationToken token) =>
        WithProfileConnectionAsync(connection =>
        {
            ReserveProfileWrite(4096);
            using var transaction = connection.BeginTransaction();
            if (ReadHead(connection, transaction, head.Key) is not null)
                throw new InvalidDataException("The legacy cache has duplicate mailbox heads.");
            WriteHead(connection, transaction, head.Key, head.ReceivedAt);
            token.ThrowIfCancellationRequested();
            transaction.Commit();
            return true;
        }, token);

    internal Task<bool> ImportCheckpointAsync(MailboxKey mailbox, DateTimeOffset observed, byte[] members, string checksum,
        CancellationToken token) => WithProfileConnectionAsync(connection =>
        {
            ReserveProfileWrite(4096L + members.Length);
            using var transaction = connection.BeginTransaction();
            if (ReadCheckpoint(connection, transaction, mailbox) is not null)
                throw new InvalidDataException("The legacy cache has duplicate mailbox checkpoints.");
            using var command = Scoped(connection, transaction, mailbox);
            command.Parameters.AddWithValue("@observed", FormatDate(observed));
            command.Parameters.AddWithValue("@members", members);
            command.Parameters.AddWithValue("@checksum", checksum);
            command.CommandText = "INSERT INTO mailbox_checkpoints VALUES (@a,@m,@e,@observed,@members,@checksum)";
            command.ExecuteNonQuery();
            _ = ReadCheckpoint(connection, transaction, mailbox);
            token.ThrowIfCancellationRequested();
            transaction.Commit();
            return true;
        }, token);

    internal Task<(long Headers, long Bodies, long Heads, long Checkpoints)> ImportCountsAsync(CancellationToken token) =>
        WithProfileConnectionAsync(connection =>
        {
            var tables = connection.TableDatabase;
            return ((long)tables.GetTable("messages").Count, (long)tables.GetTable("message_bodies").Count,
                (long)tables.GetTable("mailbox_heads").Count, (long)tables.GetTable("mailbox_checkpoints").Count);
        }, token);

    internal Task<bool> VerifyImportedRowAsync(MailMessageSummary summary, bool? attachmentMark, byte[]? bodyHash, CancellationToken token) =>
        WithProfileConnectionAsync(connection =>
        {
            var row = ReadMessage(connection, null, summary.Key);
            if (row is null || row.Value.Summary != summary || row.Value.AttachmentMark != attachmentMark)
                return false;
            using var command = Scoped(connection, null, Box(summary.Key), summary.Key.Uid);
            command.CommandText = $"SELECT body FROM message_bodies WHERE {MessageFilter}";
            var body = command.ExecuteScalar() as byte[];
            return body is null ? bodyHash is null : bodyHash is not null && SHA256.HashData(body).AsSpan().SequenceEqual(bodyHash);
        }, token);

    internal Task<bool> CompactImportedCacheAsync(CancellationToken token) =>
        WithProfileConnectionAsync(connection => new StorageSession(this, connection).Compact(), token);
}
