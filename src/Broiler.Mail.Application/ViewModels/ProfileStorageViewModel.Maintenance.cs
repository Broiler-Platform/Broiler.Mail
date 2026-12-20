// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        0/12
// Exempt:           5
// Human-reviewed:   0/12
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Application.ViewModels;

public sealed partial class ProfileStorageViewModel
{
    private IProfileStorageMaintenance? Maintenance => StorageBackend as IProfileStorageMaintenance;
    public bool SupportsMaintenance => Maintenance is not null;
    public IReadOnlyList<ProfileBackupInfo> Backups { get; private set; } = [];
    public ProfileBackupInfo? SelectedBackup { get; private set; }
    public ProfileBackupInfo? PendingBackupDeletion { get; private set; }
    public bool OfferEmergencyRecovery { get; private set; }
    public int EmergencyConfirmation { get; private set; }

    private async Task<Action> ReadUsageAsync(CancellationToken token)
    {
        var info = await StorageBackend.GetInfoAsync(token).ConfigureAwait(false);
        var backups = Maintenance is { } options ? await options.ListBackupsAsync(token).ConfigureAwait(false) : [];
        return () =>
        {
            Info = info;
            Backups = backups;
            if (SelectedBackup is { } selected && !backups.Contains(selected)) SelectedBackup = null;
            if (PendingBackupDeletion is { } pending && !backups.Contains(pending)) PendingBackupDeletion = null;
        };
    }

    private async Task<Action> ReadUsageAfterChangeAsync()
    {
        try { return await ReadUsageAsync(CancellationToken.None).ConfigureAwait(false); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        { return () => { Info = null; Backups = []; SelectedBackup = null; }; }
    }

    public void SelectBackup(int index)
    {
        if (_disposed || IsBusy || PendingBackupDeletion is not null) return;
        SelectedBackup = index >= 0 && index < Backups.Count ? Backups[index] : null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void RequestBackupDeletion()
    {
        if (_disposed || IsBusy || SelectedBackup is null || EmergencyConfirmation != 0) return;
        PendingBackupDeletion = SelectedBackup;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Task DeleteSelectedBackupAsync()
    {
        if (_disposed || IsBusy || Maintenance is not { } options || PendingBackupDeletion is not { } target) return Task.CompletedTask;
        PendingBackupDeletion = null;
        return RunAsync(async token =>
        {
            await options.DeleteBackupAsync(target, token).ConfigureAwait(false);
            var usage = await ReadUsageAfterChangeAsync().ConfigureAwait(false);
            return () => { usage(); Status = $"Deleted backup {target.Name}."; };
        }, "Deleting selected backup…");
    }

    public void RequestEmergencyClear()
    {
        if (_disposed || IsBusy || !SupportsMaintenance || PendingBackupDeletion is not null) return;
        ConfirmClear = false;
        EmergencyConfirmation = 1;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ContinueEmergencyClear()
    {
        if (_disposed || IsBusy || EmergencyConfirmation != 1) return;
        EmergencyConfirmation = 2;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Task ClearCacheWithoutBackupAsync()
    {
        if (_disposed || IsBusy || EmergencyConfirmation != 2 || Maintenance is not { } options) return Task.CompletedTask;
        EmergencyConfirmation = 0;
        return RunAsync(async token =>
        {
            await options.ClearCacheWithoutBackupAsync(token).ConfigureAwait(false);
            var usage = await ReadUsageAfterChangeAsync().ConfigureAwait(false);
            return () =>
            {
                usage();
                OfferEmergencyRecovery = false;
                Status = "Downloaded mail cache cleared. Accounts, settings, drafts and passwords were kept.";
            };
        }, "Replacing the local mail cache…", cleanup: true, emergency: true);
    }

    public bool CancelMaintenanceConfirmation()
    {
        if (PendingBackupDeletion is null && EmergencyConfirmation == 0 && !ConfirmClear) return false;
        EmergencyConfirmation = 0;
        PendingBackupDeletion = null;
        ConfirmClear = false;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
