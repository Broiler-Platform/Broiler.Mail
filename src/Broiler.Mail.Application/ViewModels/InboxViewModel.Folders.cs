// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        0/7
// Exempt:           7
// Human-reviewed:   0/7
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Application.ViewModels;

public sealed partial class InboxViewModel
{
    private readonly HashSet<AccountId> _discoveryAttempted = [];
    private readonly HashSet<(AccountId Account, string Folder)> _visitedOnline = [];
    private CancellationTokenSource? _folderDiscovery;
    private bool _automaticPage;
    private bool _localOperation;
    public bool IsWorkOffline { get; private set; }
    public string? FolderDiscoveryNotice { get; private set; }

    internal void SetWorkOffline(bool offline)
    {
        if (IsWorkOffline == offline || _disposed) return;
        IsWorkOffline = offline;
        if (offline)
        {
            CancelFolderDiscovery();
            if (IsBusy && !_localOperation) Cancel();
        }
        Notify();
    }

    private void RefreshFolderOnFirstVisit(AccountProfile account, string mailbox)
    {
        if (_account != account || SelectedMailboxId != mailbox || !CanReceive ||
            !_visitedOnline.Add((account.Id, mailbox))) return;
        _ = LoadPageAsync(null, automatic: true);
        DiscoverOnFirstReceive();
    }

    private void DiscoverOnFirstReceive()
    {
        if (_account is { } account && CanRefreshFolders && _discoveryAttempted.Add(account.Id))
            _ = DiscoverFoldersAsync(report: false);
    }

    public Task RefreshFoldersAsync()
    {
        if (!CanRefreshFolders) return Task.CompletedTask;
        _discoveryAttempted.Add(_account!.Id);
        return DiscoverFoldersAsync(report: true);
    }

    private async Task DiscoverFoldersAsync(bool report)
    {
        var account = _account!;
        var source = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var token = source.Token;
        _folderDiscovery = source;
        FolderDiscoveryNotice = report ? "Discovering server folders…" : null;
        Notify();
        IReadOnlyList<MailFolder>? folders = null;
        string? failure = null;
        try
        {
            folders = await ((IMailFolderReceiver)receiver).GetFoldersAsync(account, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (cache is IMailFolderCache folderCache)
                await folderCache.SaveDiscoveredFoldersAsync(account.Id, folders, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { failure = "Folder discovery was canceled or timed out."; }
        catch (Exception error) when (error is MailConnectionException or IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            failure = "Folders could not be refreshed. The previous listing is still available.";
            MailLogger.Debug("MailFolders", "Folder discovery failed: " + error.GetType().Name);
        }
        try
        {
            dispatcher.Post(() =>
            {
                if (_disposed || _storageMaintenance || !ReferenceEquals(_folderDiscovery, source)) return;
                _folderDiscovery = null;
                if (failure is null && folders is not null)
                {
                    _serverFolders = folders;
                    _confirmedFoldersThisSession = true;
                    UpdateFolders();
                }
                FolderDiscoveryNotice = failure ?? (report ? $"{folders?.Count ?? 0} server folders discovered." : null);
                if (report && failure is not null && !IsBusy)
                {
                    _lastFailureWasDiscovery = true;
                    Status = failure;
                    SetProblem(InboxProblemScope.List, failure, canceled: false);
                }
                else if (failure is null && _lastFailureWasDiscovery)
                {
                    _lastFailureWasDiscovery = false;
                    ListProblem = null;
                }
                Notify();
            });
        }
        catch (ObjectDisposedException) { }
        finally { source.Dispose(); }
    }

    private void CancelFolderDiscovery()
    {
        var source = _folderDiscovery;
        _folderDiscovery = null;
        FolderDiscoveryNotice = null;
        if (source is null) return;
        try { source.Cancel(); }
        catch (ObjectDisposedException) { }
    }
}
