// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        0/6
// Exempt:           0
// Human-reviewed:   0/6
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class ProfileStorageService
{
    private static void CheckCleanupAccount(AccountId account)
    { if (account.Value == Guid.Empty) throw new ArgumentException("A stable account identity is required."); }
    public Task<AccountDownloadedMailInfo> GetAccountDownloadedMailInfoAsync(AccountId account, CancellationToken token = default)
    {
        CheckCleanupAccount(account);
        return _storage.WithStorageAsync(session => session.CountMail(account, token), token);
    }
    public Task<AccountMailCleanupResult> ClearAccountDownloadedMailAsync(AccountId account, string recoveryDirectory, Action<string>? backupCreated = null, CancellationToken token = default)
        => ClearLocalAccountMailAsync(account, recoveryDirectory, backupCreated, false, token);
    public Task<AccountMailCleanupResult> ClearOrphanDownloadedMailAsync(AccountId account, string recoveryDirectory, Action<string>? backupCreated = null, CancellationToken token = default)
        => ClearLocalAccountMailAsync(account, recoveryDirectory, backupCreated, true, token);
    private Task<AccountMailCleanupResult> ClearLocalAccountMailAsync(AccountId account, string recoveryDirectory, Action<string>? backupCreated, bool requireOrphan, CancellationToken token)
    {
        CheckCleanupAccount(account);
        return _storage.WithStorageAsync(session =>
        {
            using var locks = AcquireConfigurationLocks(token);
            if (requireOrphan && new JsonAccountCollectionStore(ProfileDirectory).ReadExistingAccountsAsync(token).GetAwaiter().GetResult().Any(row => row.Id == account))
                throw new InvalidOperationException("This account is configured again. Reload the removed-account mail list; use the configured account controls for its mail.");
            if (_recovery.GetPendingRecoveryCountAsync(token).GetAwaiter().GetResult() != 0)
                throw new InvalidOperationException("Resolve pending confirmed or uncertain mailbox changes before clearing downloaded mail. No server commands were sent.");
            var before = session.CountMail(account, token);
            string backup = CreateSnapshot(session, recoveryDirectory, token); backupCreated?.Invoke(backup);
            token.ThrowIfCancellationRequested();
            string offline = Path.Combine(ProfileDirectory, "offline-folders.json");
            if (File.Exists(offline)) new JsonOfflineFolderStore(offline).ResetProgressWithLockHeldAsync(token, account).GetAwaiter().GetResult();
            session.ClearMail(account, token);
            return new AccountMailCleanupResult(account, backup, session.Compact(), before.HeaderCount, before.DownloadedBodyCount);
        }, token);
    }
}
