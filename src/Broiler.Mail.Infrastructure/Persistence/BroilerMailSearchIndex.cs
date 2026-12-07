// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   25
// Annotated:        0/25
// Exempt:           2
// Human-reviewed:   0/25
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       25
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Infrastructure.Persistence;

internal sealed class BroilerMailSearchIndex : IDisposable
{
    internal const long MaximumBytes = 256L * 1024 * 1024;
    private readonly string _path;
    private readonly BroilerConnection _connection;

    internal BroilerMailSearchIndex(string path, bool create = false)
    {
        _path = path;
        var settings = new BroilerConnectionStringBuilder { DataSource = path, UseJournal = create };
        _connection = new(settings.ConnectionString);
        try
        {
            _connection.Open();
            if (create)
            {
                using var command = _connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE search_state(revision TEXT NOT NULL);
                    CREATE TABLE search_documents(id TEXT NOT NULL, content BLOB NOT NULL, retained BOOLEAN NOT NULL);
                    CREATE TABLE search_postings(term TEXT NOT NULL, id TEXT NOT NULL);
                    """;
                command.ExecuteNonQuery();
            }
            else if (!_connection.TableDatabase.TryGetTable("search_state", out _) ||
                !_connection.TableDatabase.TryGetTable("search_documents", out _) ||
                !_connection.TableDatabase.TryGetTable("search_postings", out _))
            {
                throw new InvalidDataException("The saved search index format is unsupported.");
            }
        }
        catch
        {
            _connection.Dispose();
            throw;
        }
    }

    internal string? ReadRevision()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT revision FROM search_state";
        return command.ExecuteScalar() as string;
    }

    internal void WriteRevision(string revision)
    {
        RequireCapacity(1024);
        using var transaction = _connection.BeginTransaction();
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("@value", revision);
        command.CommandText = "DELETE FROM search_state";
        command.ExecuteNonQuery();
        command.CommandText = "INSERT INTO search_state VALUES (@value)";
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    internal void FinishRebuild(string revision)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            CREATE INDEX idx_search_document ON search_documents (id);
            CREATE INDEX idx_search_term ON search_postings (term);
            CREATE INDEX idx_search_posting_doc ON search_postings (id);
            """;
        command.ExecuteNonQuery();
        WriteRevision(revision);
    }

    internal long Documents => Count("SELECT id FROM search_documents");
    internal long RetainedDocuments => Count("SELECT id FROM search_documents WHERE retained=TRUE");

    private long Count(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        long count = 0;
        while (reader.Read()) count++;
        return count;
    }

    internal HashSet<string> Find(string term)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT id FROM search_postings WHERE term=@term";
        command.Parameters.AddWithValue("@term", Digest(term));
        using var reader = command.ExecuteReader();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read()) ids.Add(reader.GetString(0));
        return ids;
    }

    internal BroilerSearchDocument? Read(MailMessageKey key) => ReadDocument(DocumentId(key));

    internal void ReplaceBatch(IEnumerable<(MailMessageKey Key, BroilerSearchDocument? Document)> changes,
        bool rebuilding = false)
    {
        const int maximumDocuments = 128;
        const long maximumBatchBytes = 16L * 1024 * 1024;
        var pending = new List<IndexChange>();
        long estimatedBytes = 0;
        foreach (var (key, document) in changes)
        {
            string id = DocumentId(key);
            var oldTerms = rebuilding ? [] : Terms(ReadDocument(id));
            var newTerms = Terms(document);
            var remove = oldTerms.Except(newTerms).Select(Digest).ToArray();
            var add = newTerms.Except(oldTerms).Select(Digest).ToArray();
            byte[]? body = document is null ? null :
                JsonSerializer.SerializeToUtf8Bytes(document, BroilerSearchJson.Default.BroilerSearchDocument);
            long cost = (body?.LongLength ?? 0) + 384L * (remove.Length + add.Length) + 4096;
            if (pending.Count != 0 && (pending.Count >= maximumDocuments || estimatedBytes + cost > maximumBatchBytes))
            {
                CommitBatch(pending, estimatedBytes, rebuilding);
                pending.Clear();
                estimatedBytes = 0;
            }
            pending.Add(new(id, body, document?.Retained is not null, remove, add));
            estimatedBytes += cost;
        }

        if (pending.Count > 0) CommitBatch(pending, estimatedBytes, rebuilding);
    }

    private void CommitBatch(List<IndexChange> changes, long estimatedBytes, bool rebuilding)
    {
        RequireCapacity(estimatedBytes);
        using var tx = _connection.BeginTransaction();
        using var removeDoc = Command("DELETE FROM search_documents WHERE id=@id");
        using var addDoc = Command("INSERT INTO search_documents VALUES (@id,@content,@retained)");
        var content = addDoc.Parameters.AddWithValue("@content", Array.Empty<byte>());
        var retained = addDoc.Parameters.AddWithValue("@retained", false);
        using var removeTerm = Command("DELETE FROM search_postings WHERE id=@id AND term=@term");
        var oldTerm = removeTerm.Parameters.AddWithValue("@term", "");
        using var addTerm = Command("INSERT INTO search_postings VALUES (@term,@id)");
        var newTerm = addTerm.Parameters.AddWithValue("@term", "");

        foreach (var change in changes)
        {
            if (!rebuilding)
            {
                removeDoc.Parameters[0].Value = change.Id;
                removeDoc.ExecuteNonQuery();
            }
            if (change.Document is not null)
            {
                addDoc.Parameters[0].Value = change.Id;
                content.Value = change.Document;
                retained.Value = change.Retained;
                addDoc.ExecuteNonQuery();
            }
            removeTerm.Parameters[0].Value = change.Id;
            foreach (string term in change.Remove)
            {
                oldTerm.Value = term;
                removeTerm.ExecuteNonQuery();
            }
            addTerm.Parameters[0].Value = change.Id;
            foreach (string term in change.Add)
            {
                newTerm.Value = term;
                addTerm.ExecuteNonQuery();
            }
        }
        tx.Commit();

        BroilerCommand Command(string sql)
        {
            var command = _connection.CreateCommand();
            command.Transaction = tx;
            command.CommandText = sql;
            command.Parameters.AddWithValue("@id", "");
            return command;
        }
    }

    private sealed record IndexChange(string Id, byte[]? Document, bool Retained, string[] Remove, string[] Add);

    private void RequireCapacity(long additionalBytes)
    {
        if (new FileInfo(_path).Length + additionalBytes > MaximumBytes)
            throw new IOException("The saved search index exceeds its 256 MiB budget.");
    }

    private BroilerSearchDocument? ReadDocument(string id)
    {
        using var command = _connection.CreateCommand();
        command.Parameters.AddWithValue("@id", id);
        command.CommandText = "SELECT content FROM search_documents WHERE id=@id";
        return command.ExecuteScalar() is byte[] bytes
            ? JsonSerializer.Deserialize(bytes, BroilerSearchJson.Default.BroilerSearchDocument)
                ?? throw new InvalidDataException("A saved search document is incomplete.")
            : null;
    }

    private static HashSet<string> Terms(BroilerSearchDocument? document)
    {
        var terms = new HashSet<string>(StringComparer.Ordinal);
        if (document is null) return terms;
        terms.UnionWith(Tokenize(document.Sender));
        terms.UnionWith(Tokenize(document.Subject));
        terms.UnionWith(Tokenize(document.Preview));
        terms.UnionWith(Tokenize(document.Retained));
        return terms;
    }

    internal static IEnumerable<string> Tokenize(string? value)
    {
        if (value is null) yield break;
        var token = new StringBuilder();
        foreach (Rune rune in value.EnumerateRunes())
        {
            if (Rune.IsLetter(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.DecimalDigitNumber
                or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber or UnicodeCategory.PrivateUse)
            {
                token.Append(rune.Value == 'ς' ? "σ" : Rune.ToLowerInvariant(rune).ToString());
                continue;
            }
            if (token.Length != 0 && IsCombiningDiacritic(rune))
            {
                token.Append(rune.ToString());
                continue;
            }
            if (token.Length == 0) continue;
            yield return token.ToString();
            token.Clear();
        }
        if (token.Length > 0) yield return token.ToString();
    }

    // Keep the combining marks accepted within words by the legacy unicode61 tokenizer.
    private static bool IsCombiningDiacritic(Rune rune) => rune.Value is
        >= 0x0300 and <= 0x0304 or >= 0x0306 and <= 0x030C or 0x030F or 0x0311 or 0x031B
        or >= 0x0323 and <= 0x0328 or 0x032D or 0x032E or 0x0330 or 0x0331;

    internal static bool ContainsPhrase(string? value, string[] phrase)
    {
        if (value is null || phrase.Length == 0) return false;
        var window = new Queue<string>(phrase.Length + 1);
        foreach (string token in Tokenize(value))
        {
            window.Enqueue(token);
            if (window.Count > phrase.Length) window.Dequeue();
            if (window.Count == phrase.Length && window.SequenceEqual(phrase, StringComparer.Ordinal)) return true;
        }
        return false;
    }

    internal static string DocumentId(MailMessageKey key) => Digest(FormattableString.Invariant(
        $"{key.AccountId}/{key.MailboxId.Length}/{key.MailboxId}/{key.UidValidity}/{key.Uid}"));

    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public void Dispose() => _connection.Dispose();
}

internal sealed record BroilerSearchDocument(string Sender, string Subject, string? Preview, string? Retained);

[JsonSerializable(typeof(BroilerSearchDocument))]
internal sealed partial class BroilerSearchJson : JsonSerializerContext;
