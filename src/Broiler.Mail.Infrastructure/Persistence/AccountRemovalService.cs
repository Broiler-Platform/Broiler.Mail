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

public sealed class AccountRemovalService(IAccountCollectionStore accounts, IProfileStorage storage, ICredentialStore credentials) : IAccountRemovalService
{
    public bool CanClearLocalMail => storage is ProfileStorageService;

    public Task RemoveAsync(AccountProfile expected, bool forgetPasswords, Action<string> backupCreated, CancellationToken cancellationToken = default) =>
        RemoveAsync(expected, forgetPasswords, clearMail: false, backupCreated, cancellationToken);

    public Task RemoveAndClearLocalMailAsync(AccountProfile expected, Action<string> backupCreated, CancellationToken token = default) =>
        RemoveAsync(expected, forgetPasswords: false, clearMail: true, backupCreated, token);

    private async Task RemoveAsync(AccountProfile expected, bool forgetPasswords, bool clearMail, Action<string> backupCreated, CancellationToken cancellationToken)
    {
        await EnsureReadyAsync(expected, cancellationToken).ConfigureAwait(false);
        string destination = Path.Combine(storage.ProfileDirectory, "backups", "before-account-removal-" + Guid.NewGuid().ToString("N"));
        if (clearMail)
        {
            if (storage is not ProfileStorageService downloaded) throw new NotSupportedException("Account mail cleanup is unavailable.");
            await downloaded.ClearAccountDownloadedMailAsync(expected.Id, destination, backupCreated, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            if (storage is ProfileStorageService labels) await labels.RememberAccountLabelAsync(expected, cancellationToken).ConfigureAwait(false);
            backupCreated(await storage.CreateBackupAsync(destination, cancellationToken).ConfigureAwait(false));
        }
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureReadyAsync(expected, cancellationToken).ConfigureAwait(false);
        // Forget first: a crash/partial failure leaves the account available for repair/retry.
        // The OS vault and JSON store cannot participate in a single transaction.
        if (forgetPasswords)
        {
            try
            {
                await credentials.DeleteAsync(CredentialKey.ForDeletion(expected.Id, MailProtocol.Imap), cancellationToken).ConfigureAwait(false);
                await credentials.DeleteAsync(CredentialKey.ForDeletion(expected.Id, MailProtocol.Smtp), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
            { throw new IOException("Password cleanup did not finish. The account remains listed; one password may already be forgotten. You can retry removal.", error); }
        }
        try
        {
            await EnsureReadyAsync(expected, cancellationToken).ConfigureAwait(false);
            await accounts.RemoveIfUnchangedAsync(expected, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        { throw new IOException(forgetPasswords ? "The account remains listed. Passwords were forgotten; review the account or retry removal." : "The account remains listed. Passwords were kept. Review the recovery backup and local mail before retrying.", error); }
    }
    private async Task EnsureReadyAsync(AccountProfile expected, CancellationToken cancellationToken)
    {
        var state = await accounts.LoadStateAsync(cancellationToken).ConfigureAwait(false);
        if (state.SelectedAccountId != expected.Id || !AccountProfileConfiguration.Matches(expected, state.Accounts.SingleOrDefault(profile => profile.Id == expected.Id)))
            throw new InvalidOperationException("The selected account changed. Review it before removing it.");
        var drafts = await new JsonDraftStore(Path.Combine(storage.ProfileDirectory, "drafts.json")).LoadAsync(cancellationToken).ConfigureAwait(false);
        if (drafts.Draft?.Draft.AccountId == expected.Id || (drafts.SavedDrafts ?? []).Any(row => row.Draft.AccountId == expected.Id))
            throw new InvalidOperationException("Resolve this account's retained draft or submission record before removing it.");
        string cachePath = storage is ProfileStorageService profileStorage
            ? profileStorage.CachePath
            : Path.Combine(storage.ProfileDirectory, MailProfile.BroilerDataCacheName);
        var journal = new MutationIntentJournal(cachePath);
        if (await journal.BlocksAccountRemovalAsync(expected.Id, cancellationToken).ConfigureAwait(false))
            throw new InvalidOperationException("Resolve this account's active, confirmed or uncertain mail changes before removing it. Repair or review them in Local mail storage; no server operation was repeated.");
    }

}
