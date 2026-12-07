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

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Broiler.Data.AdoNet;
using Broiler.Data.Tables;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache
{
    public async Task<MailHeaderSearchResult> SearchHeadersAsync(MailHeaderSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        SavedMailSearch.Validate(query);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var connection = _connection!;
            var mailboxes = ReadSearchMailboxes(connection, query, cancellationToken);
            string? snapshot = query.MailboxId is null ? SearchMailboxFingerprint(query.AccountId, mailboxes) : null;
            if (query.AccountMailboxSnapshot is { } expected &&
                !string.Equals(expected, snapshot, StringComparison.OrdinalIgnoreCase))
                throw new MailSearchScopeChangedException("Saved account folders or UIDVALIDITY changed. Start a new search.");

            if (query.BeforeMessage is { } cursor)
            {
                if (!mailboxes.Contains(Box(cursor)))
                    throw new InvalidDataException("The saved mailbox epoch changed. Start a new search.");
                if (query.MailboxId is null && ReadMessage(connection, null, cursor) is { } saved &&
                    saved.Summary.ReceivedAt != query.BeforeReceivedAt)
                    throw new ArgumentException("Search continuation date does not match the saved message.", nameof(query));
            }

            bool blank = string.IsNullOrWhiteSpace(query.Text);
            bool scopeBodies = query.Scope is MailSearchScope.Everywhere or MailSearchScope.MessageBody;
            var index = (!blank && scopeBodies) || query.Field >= MailHeaderSearchField.IndexedHeaders
                ? TryOpenSearchIndex(connection) : null;
            bool indexed = query.Scope is not null
                ? scopeBodies && !blank && (query.Engine == MailSearchEngine.Indexed || query.Engine is null && index is not null)
                : query.Field >= MailHeaderSearchField.IndexedHeaders;
            if (indexed && index is null) throw new MailSearchIndexUnavailableException(_searchIndexIssue);
            var phrase = indexed && !blank ? BroilerMailSearchIndex.Tokenize(query.Text).ToArray() : [];
            var candidates = phrase.Length == 0 ? null : index!.Find(phrase[0]);
            bool headerOnly = false;

            var compare = Comparer<MailMessageSummary>.Create((left, right) => query.MailboxId is null
                ? MailHeaderSearchOrder.CompareChronological(left.ReceivedAt, left.Key, right.ReceivedAt, right.Key)
                : MailHeaderSearchOrder.Compare(left.Key, right.Key));
            var best = new PriorityQueue<MailMessageSummary, MailMessageSummary>(compare);
            var epochs = mailboxes.ToDictionary(box => box.MailboxId, box => box.UidValidity, StringComparer.Ordinal);
            foreach (var row in ReadSearchRows(connection, query.AccountId, epochs, cancellationToken))
            {
                if (!PassesSearchFilters(row, query)) continue;
                if (scopeBodies && !blank && !row.IsBodyCached) headerOnly = true;
                if (query.BeforeMessage is { } prior &&
                    (query.MailboxId is null
                        ? MailHeaderSearchOrder.CompareChronological(row.ReceivedAt, row.Key, query.BeforeReceivedAt, prior)
                        : MailHeaderSearchOrder.Compare(row.Key, prior)) >= 0)
                    continue;
                if (!MatchesSearch(connection, row, query, blank, index, indexed, phrase, candidates)) continue;

                best.Enqueue(row, row);
                if (best.Count > query.MaximumCount + 1) best.Dequeue();
            }

            cancellationToken.ThrowIfCancellationRequested();
            bool hasMore = best.Count > query.MaximumCount;
            if (hasMore) best.Dequeue();
            var result = new MailMessageSummary[best.Count];
            for (int i = result.Length - 1; i >= 0; i--) result[i] = best.Dequeue();
            return new(Array.AsReadOnly(result), hasMore)
            {
                AccountMailboxSnapshot = snapshot,
                Engine = indexed ? MailSearchEngine.Indexed : MailSearchEngine.Literal,
                HasHeaderOnlyMessages = headerOnly,
                SearchIndexIssue = !indexed && scopeBodies && !blank && SearchIndexExists
                    ? index is not null
                        ? "This search started with literal matching. Search again to use the index."
                        : _searchIndexIssue
                    : null
            };
        }
        finally { _gate.Release(); }
    }

    private static IEnumerable<MailMessageSummary> ReadSearchRows(BroilerConnection connection,
        AccountId account, Dictionary<string, uint> epochs, CancellationToken token)
    {
        if (epochs.Count == 0) yield break;
        var table = (IColumnSelectiveTable)connection.TableDatabase.GetTable("messages");
        string[] columns = ["account", "mailbox", "epoch", "uid", "sender", "subject", "received",
            "is_read", "is_starred", "is_body_cached", "has_attachments"];
        int[] projection = columns.Select(table.Schema.GetColumnIndex).ToArray();
        string accountValue = account.ToString();
        IEnumerable<long> rows = connection.IndexManager.TryGetIndex("idx_msg_account", out var accountIndex) && accountIndex.IsValid
            ? accountIndex.FindEqual(accountValue)
            : table.GetRecordIds();

        foreach (long rowId in rows)
        {
            token.ThrowIfCancellationRequested();
            if (!table.TryGetProjected(rowId, projection, out var row) || row.GetString(0) != accountValue) continue;
            string mailbox = row.GetString(1);
            if (!epochs.TryGetValue(mailbox, out uint epoch) || row.GetInt64(2) != epoch) continue;
            yield return new()
            {
                Key = new(account, mailbox, epoch, checked((uint)row.GetInt64(3))),
                Sender = row.GetString(4),
                Subject = row.GetString(5),
                ReceivedAt = row.IsNull(6) ? null : ParseDate(row.GetString(6)),
                IsRead = row.GetBoolean(7),
                IsStarred = row.GetBoolean(8),
                IsBodyCached = row.GetBoolean(9),
                HasAttachments = !row.IsNull(10) && row.GetBoolean(10)
            };
        }
    }

    private static bool PassesSearchFilters(MailMessageSummary row, MailHeaderSearchQuery query) =>
        (query.SenderContains is null || Contains(row.Sender, query.SenderContains)) &&
        (query.IsRead is null || row.IsRead == query.IsRead) &&
        (query.IsStarred is null || row.IsStarred == query.IsStarred) &&
        (query.IsBodyCached is null || row.IsBodyCached == query.IsBodyCached) &&
        (query.ReceivedFrom is null || row.ReceivedAt >= query.ReceivedFrom) &&
        (query.ReceivedBefore is null || row.ReceivedAt < query.ReceivedBefore);

    private bool MatchesSearch(BroilerConnection connection, MailMessageSummary row, MailHeaderSearchQuery query,
        bool blank, BroilerMailSearchIndex? index, bool indexed, string[] phrase, HashSet<string>? candidates)
    {
        bool scoped = query.Scope.HasValue;
        if (!row.IsBodyCached && (query.Scope == MailSearchScope.MessageBody || query.Field == MailHeaderSearchField.BodyPreview))
            return false;
        if (query.Field == MailHeaderSearchField.IndexedRetainedBody && blank)
            return index!.Read(row.Key)?.Retained is not null;
        if (blank) return true;

        string text = query.Text;
        bool sender = scoped ? query.Scope != MailSearchScope.MessageBody :
            query.Field is MailHeaderSearchField.SenderOrSubject or MailHeaderSearchField.Sender or MailHeaderSearchField.HeadersOrBodyPreview;
        bool subject = scoped ? sender :
            query.Field is MailHeaderSearchField.SenderOrSubject or MailHeaderSearchField.Subject or MailHeaderSearchField.HeadersOrBodyPreview;
        if ((sender && Contains(row.Sender, text)) || (subject && Contains(row.Subject, text))) return true;

        if (indexed)
        {
            if (candidates?.Contains(BroilerMailSearchIndex.DocumentId(row.Key)) != true) return false;
            var doc = index!.Read(row.Key);
            if (doc is null) return false;
            return scoped ? MatchesPhrase(doc.Preview) || MatchesPhrase(doc.Retained) : query.Field switch
            {
                MailHeaderSearchField.IndexedHeaders => MatchesPhrase(doc.Sender) || MatchesPhrase(doc.Subject),
                MailHeaderSearchField.IndexedSender => MatchesPhrase(doc.Sender),
                MailHeaderSearchField.IndexedSubject => MatchesPhrase(doc.Subject),
                MailHeaderSearchField.IndexedBodyPreview => MatchesPhrase(doc.Preview),
                MailHeaderSearchField.IndexedHeadersOrBodyPreview =>
                    MatchesPhrase(doc.Sender) || MatchesPhrase(doc.Subject) || MatchesPhrase(doc.Preview),
                MailHeaderSearchField.IndexedRetainedBody => MatchesPhrase(doc.Retained),
                MailHeaderSearchField.IndexedHeadersOrRetainedBody =>
                    MatchesPhrase(doc.Sender) || MatchesPhrase(doc.Subject) || MatchesPhrase(doc.Retained),
                _ => false
            };
        }

        bool bodies = scoped ? query.Scope != MailSearchScope.SenderOrSubject
            : query.Field is MailHeaderSearchField.BodyPreview or MailHeaderSearchField.HeadersOrBodyPreview;
        if (!bodies || !row.IsBodyCached) return false;
        var body = ReadBody(connection, null, row.Key);
        return body is not null && (Contains(body.PlainText, text) || scoped && Contains(body.RetainedBodyText, text));

        bool MatchesPhrase(string? value) => BroilerMailSearchIndex.ContainsPhrase(value, phrase);
    }

    private static bool Contains(string? value, string text) => value?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

    private static List<MailboxKey> ReadSearchMailboxes(BroilerConnection connection, MailHeaderSearchQuery query,
        CancellationToken token)
    {
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@a", query.AccountId.ToString());
        command.CommandText = "SELECT mailbox,epoch FROM mailbox_heads WHERE account=@a LIMIT 513";
        if (query.MailboxId is { } name)
        {
            command.Parameters.AddWithValue("@m", name);
            command.CommandText = $"SELECT mailbox,epoch FROM mailbox_heads WHERE {MailboxFilter}";
        }

        using var reader = command.ExecuteReader();
        var mailboxes = new List<MailboxKey>();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            if (mailboxes.Count == 512)
                throw new InvalidDataException("All-folder search supports at most 512 saved mailbox heads.");
            mailboxes.Add(new(query.AccountId, reader.GetString(0), checked((uint)reader.GetInt64(1))));
        }
        return mailboxes;
    }

    private static string SearchMailboxFingerprint(AccountId account, List<MailboxKey> mailboxes)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(account.ToString()));
        mailboxes.Sort((left, right) => MailHeaderSearchOrder.Compare(
            new(account, left.MailboxId, left.UidValidity, 1),
            new(account, right.MailboxId, right.UidValidity, 1)));
        Span<byte> number = stackalloc byte[4];
        foreach (var mailbox in mailboxes)
        {
            byte[] name = Encoding.UTF8.GetBytes(mailbox.MailboxId);
            BinaryPrimitives.WriteUInt32BigEndian(number, (uint)name.Length);
            hash.AppendData(number);
            hash.AppendData(name);
            BinaryPrimitives.WriteUInt32BigEndian(number, mailbox.UidValidity);
            hash.AppendData(number);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}
