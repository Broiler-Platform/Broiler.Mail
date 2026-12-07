// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   17
// Annotated:        0/17
// Exempt:           2
// Human-reviewed:   0/17
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       17
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text.Json;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache
{
    private const string SearchIndexDisabled = "Search index is disabled. Rebuild it in Settings → Storage.";
    private string _searchIndexIssue = SearchIndexDisabled;
    private BroilerMailSearchIndex? _searchIndex;
    private string SearchIndexPath => _path + ".search.bdb";
    private bool SearchIndexExists => _splitBodies && _path != ":memory:" && File.Exists(SearchIndexPath);

    private static void EnsureSearchSchema(BroilerConnection connection, BroilerCommand command)
    {
        if (!connection.TableDatabase.TryGetTable("mail_search_state", out _))
        {
            command.CommandText = "CREATE TABLE mail_search_state (revision TEXT NOT NULL)";
            command.ExecuteNonQuery();
        }
        command.CommandText = "SELECT revision FROM mail_search_state";
        if (command.ExecuteScalar() is string) return;
        command.CommandText = "INSERT INTO mail_search_state VALUES (@revision)";
        command.Parameters.AddWithValue("@revision", Guid.NewGuid().ToString("N"));
        command.ExecuteNonQuery();
        command.Parameters.Clear();
    }

    private static string ReadSearchRevision(BroilerConnection connection, BroilerTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT revision FROM mail_search_state";
        return command.ExecuteScalar() is string revision && Guid.TryParseExact(revision, "N", out _)
            ? revision : throw new InvalidDataException("The saved search revision is invalid.");
    }

    private static (string Previous, string Current) AdvanceSearchRevision(BroilerConnection connection,
        BroilerTransaction transaction)
    {
        string previous = ReadSearchRevision(connection, transaction);
        string current = Guid.NewGuid().ToString("N");
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE mail_search_state SET revision=@revision";
        command.Parameters.AddWithValue("@revision", current);
        if (command.ExecuteNonQuery() != 1) throw new InvalidDataException("The cache search revision is invalid.");
        return (previous, current);
    }

    private BroilerMailSearchIndex? TryOpenSearchIndex(BroilerConnection connection) =>
        SearchIndexExists ? OpenSearchIndex(ReadSearchRevision(connection)) : DisabledSearchIndex();

    private BroilerMailSearchIndex? DisabledSearchIndex()
    {
        CloseSearchIndex();
        _searchIndexIssue = SearchIndexDisabled;
        return null;
    }

    private BroilerMailSearchIndex? OpenSearchIndex(string revision)
    {
        try
        {
            _searchIndex ??= new(SearchIndexPath);
            if (_searchIndex.ReadRevision() == revision)
            {
                _searchIndexIssue = "Index ready: word phrases over saved headers, previews and complete retained decoded bodies.";
                return _searchIndex;
            }
            _searchIndexIssue = "The search index is stale. Rebuild it from saved mail.";
        }
        catch (Exception error) when (IsIndexFailure(error))
        {
            _searchIndexIssue = "The search index is unavailable. Rebuild or disable it; literal search is available.";
        }
        CloseSearchIndex();
        return null;
    }

    private void CloseSearchIndex()
    {
        var index = _searchIndex;
        _searchIndex = null;
        index?.Dispose();
    }

    private static bool IsIndexFailure(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException;

    private void RefreshSearchIndex(BroilerConnection connection, (string Previous, string Current) revision,
        IEnumerable<MailMessageKey> changed, CancellationToken token)
    {
        if (!SearchIndexExists || token.IsCancellationRequested) return;
        try
        {
            var index = OpenSearchIndex(revision.Previous);
            if (index is null) return;
            index.ReplaceBatch(Updates());
            if (!token.IsCancellationRequested)
                index.WriteRevision(revision.Current);

            IEnumerable<(MailMessageKey, BroilerSearchDocument?)> Updates()
            {
                foreach (var key in changed.Distinct())
                {
                    if (token.IsCancellationRequested) yield break;
                    yield return (key, BuildSearchDocument(connection, key));
                }
            }
        }
        catch (Exception error) when (IsIndexFailure(error))
        {
            // The cache already committed. A revision mismatch prevents using a partial index update.
            _searchIndexIssue = "The search index could not be updated. Rebuild it from saved mail.";
            CloseSearchIndex();
        }
    }

    public async Task<MailSearchIndexInfo> GetSearchIndexInfoAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var index = TryOpenSearchIndex(_connection!);
            long documents = index?.Documents ?? 0;
            long retained = index?.RetainedDocuments ?? 0;
            string status = _searchIndexIssue;
            if (index is not null) status += $" Complete retained body text: {retained} of {documents} indexed messages.";
            return new(index is not null, documents, SearchIndexExists ? new FileInfo(SearchIndexPath).Length : 0, status)
            { RetainedBodyDocuments = retained };
        }
        finally { _gate.Release(); }
    }

    public async Task DisableSearchIndexAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            CloseSearchIndex();
            if (SearchIndexExists) File.Delete(SearchIndexPath);
            _searchIndexIssue = SearchIndexDisabled;
        }
        finally { _gate.Release(); }
    }

    public async Task RebuildSearchIndexAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        string? stage = null;
        try
        {
            ThrowIfDisposed();
            if (!_splitBodies || _path == ":memory:")
                throw new MailSearchIndexUnavailableException("A saved search index requires a file-backed version 2 mail cache.");
            var connection = _connection!;
            string revision = ReadSearchRevision(connection);
            stage = SearchIndexPath + "." + Guid.NewGuid().ToString("N") + ".partial";
            using (var index = new BroilerMailSearchIndex(stage, create: true))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT account,mailbox,epoch,uid,sender,subject,is_body_cached FROM messages";
                using var reader = command.ExecuteReader();
                index.ReplaceBatch(Documents(), rebuilding: true);
                cancellationToken.ThrowIfCancellationRequested();
                index.FinishRebuild(revision);

                IEnumerable<(MailMessageKey, BroilerSearchDocument?)> Documents()
                {
                    while (reader.Read())
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var key = new MailMessageKey(new AccountId(Guid.Parse(reader.GetString(0))), reader.GetString(1),
                            checked((uint)reader.GetInt64(2)), checked((uint)reader.GetInt64(3)));
                        var body = reader.GetBoolean(6) ? ReadBody(connection, null, key) : null;
                        yield return (key, new(reader.GetString(4), reader.GetString(5), body?.PlainText, body?.RetainedBodyText));
                    }
                }
            }
            cancellationToken.ThrowIfCancellationRequested();
            CloseSearchIndex();
            File.Move(stage, SearchIndexPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (stage is not null)
                {
                    File.Delete(stage);
                    File.Delete(stage + ".lock");
                }
            }
            finally { _gate.Release(); }
        }
    }

    private BroilerSearchDocument? BuildSearchDocument(BroilerConnection connection, MailMessageKey key)
    {
        var row = ReadMessage(connection, null, key);
        if (row is null) return null;
        var body = row.Value.Summary.IsBodyCached ? ReadBody(connection, null, key) : null;
        return new(row.Value.Summary.Sender, row.Value.Summary.Subject, body?.PlainText, body?.RetainedBodyText);
    }
}
