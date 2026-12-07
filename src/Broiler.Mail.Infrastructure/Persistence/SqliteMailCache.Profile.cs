// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        0/12
// Exempt:           1
// Human-reviewed:   0/12
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Microsoft.Data.Sqlite;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class SqliteMailCache : IProfileCacheStorage
{
    string IProfileCacheStorage.DatabasePath => _path;
    MailCacheBackend IProfileCacheStorage.Backend => MailCacheBackend.Sqlite;

    Task<T> IProfileCacheStorage.WithStorageAsync<T>(Func<IProfileCacheSession, T> operation, CancellationToken token) =>
        WithExclusiveConnectionAsync(connection => operation(new StorageSession(this, connection)), token);

    private sealed class StorageSession(SqliteMailCache cache, SqliteConnection connection) : IProfileCacheSession
    {
        public (long Headers, long Bodies) CountMail(CancellationToken token)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT count(*),count(body) FROM messages";
            using var rows = command.ExecuteReader();
            rows.Read();
            return (rows.GetInt64(0), rows.GetInt64(1));
        }

        public AccountDownloadedMailInfo CountMail(AccountId account, CancellationToken token)
        {
            using var command = connection.CreateCommand();
            command.Parameters.AddWithValue("$a", account.ToString());
            command.CommandText = "SELECT count(*),count(body),(SELECT count(*) FROM mailbox_heads WHERE account=$a) FROM messages WHERE account=$a";
            using var rows = command.ExecuteReader();
            rows.Read();
            return new(account, rows.GetInt64(0), rows.GetInt64(1), rows.GetInt64(2));
        }

        public OrphanDownloadedMailPage FindOrphans(IReadOnlyCollection<AccountId> configured, CancellationToken token)
        {
            using var command = connection.CreateCommand();
            string[] parameters = configured.Select((account, index) =>
            {
                string name = "$a" + index;
                command.Parameters.AddWithValue(name, account.ToString());
                return name;
            }).ToArray();
            command.CommandText = "SELECT account FROM (SELECT account FROM messages UNION SELECT account FROM mailbox_heads) " +
                (parameters.Length == 0 ? "" : "WHERE account NOT IN (" + string.Join(',', parameters) + ") ") +
                "ORDER BY account LIMIT 65";
            var ids = new List<AccountId>();
            using (var rows = command.ExecuteReader())
                while (rows.Read())
                {
                    token.ThrowIfCancellationRequested();
                    ids.Add(ProfileStorageService.ParseStoredAccount(rows.GetString(0)));
                }
            return new(Array.AsReadOnly(ids.Take(64).Select(id => CountMail(id, token)).ToArray()), ids.Count > 64);
        }

        public bool SearchIndexEnabled => false; // The v1 manifest did not carry index preferences.

        public void SetPolicy(ProfileStoragePolicy policy, Action persist) => cache.ApplyStoragePolicy(connection, policy, persist);

        public void CopyDatabase(string destination, CancellationToken token)
        {
            using var snapshot = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = destination, Pooling = false }.ToString());
            snapshot.Open();
            connection.BackupDatabase(snapshot);
        }

        public void ClearMail(AccountId? account, CancellationToken token)
        {
            if (account is { } id)
            {
                cache.ClearAccountDownloadedMail(connection, id, token);
                return;
            }
            using (var transaction = connection.BeginTransaction())
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "DELETE FROM messages; DELETE FROM mailbox_heads";
                command.ExecuteNonQuery();
                command.CommandText = "PRAGMA user_version";
                if (Convert.ToInt64(command.ExecuteScalar()) >= 5)
                {
                    command.CommandText = "DELETE FROM mailbox_snapshots; DELETE FROM mailbox_snapshot_uids";
                    command.ExecuteNonQuery();
                }
                token.ThrowIfCancellationRequested();
                transaction.Commit();
            }
            cache.RemoveSearchIndex(connection);
        }

        public bool Compact()
        {
            try
            {
                using var vacuum = connection.CreateCommand();
                vacuum.CommandText = "VACUUM main";
                vacuum.ExecuteNonQuery();
                return true;
            }
            catch (SqliteException) { return false; }
        }
    }
}
