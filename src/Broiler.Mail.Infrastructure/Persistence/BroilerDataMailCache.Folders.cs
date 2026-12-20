// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        0/5
// Exempt:           0
// Human-reviewed:   0/5
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text.Json;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache
{
    private const int MaximumFolderSnapshotBytes = 2 * 1024 * 1024;

    private static void ValidateFolderList(IReadOnlyList<MailFolder> folders)
    {
        if (folders.Count > 10_000 ||
            folders.Any(folder => folder is null || string.IsNullOrWhiteSpace(folder.MailboxId) ||
                folder.MailboxId.Length > 1024 || folder.MailboxId.Any(char.IsControl) ||
                folder.HierarchyDelimiter is { Length: not 1 } ||
                folder.Attributes is null || folder.Attributes.Any(string.IsNullOrWhiteSpace)) ||
            folders.Select(folder => folder.MailboxId).Distinct(StringComparer.Ordinal).Count() != folders.Count)
            throw new InvalidDataException("Folder listing contains unsupported or duplicate folder identities.");
    }

    public async Task<IReadOnlyList<MailFolder>?> ReadDiscoveredFoldersAsync(AccountId account, CancellationToken cancellationToken = default)
    {
        _ = new MailboxKey(account, "INBOX", 1);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            var connection = _connection!;
            if (!connection.TableDatabase.TryGetTable("mail_folder_lists", out _)) return null;
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT folders FROM mail_folder_lists WHERE account = @a";
            command.Parameters.AddWithValue("@a", account.ToString());
            if (command.ExecuteScalar() is not byte[] bytes) return null;
            if (bytes.Length > MaximumFolderSnapshotBytes) throw new InvalidDataException("Saved folder listing exceeds its size limit.");
            try
            {
                var folders = JsonSerializer.Deserialize(bytes, CacheJsonContext.Default.MailFolderArray)
                    ?? throw new InvalidDataException("Saved folder listing is empty.");
                ValidateFolderList(folders);
                return folders;
            }
            catch (JsonException error)
            {
                throw new InvalidDataException("Saved folder listing is invalid.", error);
            }
        }
        finally { _gate.Release(); }
    }

    public async Task SaveDiscoveredFoldersAsync(AccountId account, IReadOnlyList<MailFolder> folders, CancellationToken cancellationToken = default)
    {
        _ = new MailboxKey(account, "INBOX", 1);
        ValidateFolderList(folders);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(folders.ToArray(), CacheJsonContext.Default.MailFolderArray);
        if (bytes.Length > MaximumFolderSnapshotBytes) throw new InvalidDataException("Folder listing exceeds its size limit.");
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();
            ReserveProfileWrite(bytes.Length + 4096L);
            var connection = _connection!;
            using var command = connection.CreateCommand();
            // The table is optional in old profiles and backups. Only a successful discovery writes it.
            if (!connection.TableDatabase.TryGetTable("mail_folder_lists", out _))
            {
                command.CommandText = "CREATE TABLE mail_folder_lists (account TEXT NOT NULL, folders BLOB NOT NULL)";
                command.ExecuteNonQuery();
            }
            using var transaction = connection.BeginTransaction();
            command.Transaction = transaction;
            command.Parameters.AddWithValue("@a", account.ToString());
            command.CommandText = "DELETE FROM mail_folder_lists WHERE account = @a";
            command.ExecuteNonQuery();
            command.Parameters.AddWithValue("@folders", bytes);
            command.CommandText = "INSERT INTO mail_folder_lists (account, folders) VALUES (@a, @folders)";
            command.ExecuteNonQuery();
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
        }
        finally { _gate.Release(); }
    }
}
