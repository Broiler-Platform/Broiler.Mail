// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        0/5
// Exempt:           3
// Human-reviewed:   0/5
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Application.ViewModels;

public sealed partial class InboxViewModel
{
    private OfflineHeaderWalk? _offlineSyncWalk;
    private bool _lastFailureWasOfflineSync;

    public bool IsSyncingOfflineFolders => IsBusy && _loadingPage && _lastFailureWasOfflineSync;
    public bool ProblemIsOfflineSync => ListProblem is not null && _lastFailureWasOfflineSync;
    public string? OfflineSyncStatus { get; private set; }
    public bool CanSyncOfflineFolders => SupportsOfflineFolders && CanReceive && !_loadingNavigation &&
        !IsSavingOfflineFolders && !IsSearchActive && OfflineFoldersReady && OfflineFolders.Count is > 0 and <= 8 &&
        (receiver is IMailFolderReceiver || OfflineFolders.All(folder => folder == "INBOX"));

    public Task SyncOfflineFoldersAsync()
    {
        if (!CanSyncOfflineFolders) return Task.CompletedTask;
        var account = _account!;
        string visibleFolder = SelectedMailboxId;
        int visibleCount = Math.Clamp(Messages.Count, PageSize, MaximumLoadedMessages);
        if (_offlineSyncWalk?.Snapshot().Count is null or 0) _offlineSyncWalk = new OfflineHeaderWalk(OfflineFolders);
        var walk = _offlineSyncWalk;
        var selectedFolders = OfflineFolders;
        var plan = walk.PlanBatch();
        int generation = 0;
        const string starting = "Syncing offline folders…";
        OfflineSyncStatus = starting;
        _lastFailureWasDiscovery = _lastFailureWasDownload = _lastPageWasOlder = false;
        _loadingPage = true;

        return RunAsync(async token =>
        {
            int completed = 0;
            foreach (var request in plan.Requests)
            {
                string folder = request.Key;
                token.ThrowIfCancellationRequested();
                ReportProgress(folder, completed);
                var page = await SaveOfflineHeaderPageAsync(account, folder, request.Value, token).ConfigureAwait(false);
                foreach (var row in page.Messages)
                {
                    token.ThrowIfCancellationRequested();
                    await SaveMissingOfflineBodyAsync(account, row.Key, token).ConfigureAwait(false);
                    if (++completed % 5 == 0) ReportProgress(folder, completed);
                }
                token.ThrowIfCancellationRequested();
                walk.Accept(plan.Attempt, folder, page);
            }

            var mailbox = selectedFolders.Contains(visibleFolder, StringComparer.Ordinal)
                ? await cache!.GetLatestMailboxAsync(account.Id, visibleFolder, token).ConfigureAwait(false) : null;
            IReadOnlyList<MailMessageSummary> rows = mailbox is null ? [] :
                await cache!.ReadSummariesAsync(mailbox.Key, visibleCount + 1, cancellationToken: token).ConfigureAwait(false);
            walk.CompleteBatch(plan.Attempt);
            return (Mailbox: mailbox, Rows: rows);
        }, saved =>
        {
            _cachedMailboxIds = _cachedMailboxIds.Concat(selectedFolders).Distinct(StringComparer.Ordinal).ToArray();
            UpdateFolders();
            if (saved.Mailbox is { } mailbox)
            {
                Messages = saved.Rows.Take(visibleCount).ToArray();
                _older = null;
                _hasOlderCached = saved.Rows.Count > visibleCount;
                HasLoaded = IsShowingCachedMail = true;
                LastReceivedAt = mailbox.ReceivedAt;
                if (SelectedMessage is { } open)
                {
                    if (!mailbox.Key.Contains(open.Key)) { SelectedMessage = null; Body = null; }
                    else SelectedMessage = Messages.FirstOrDefault(row => row.Key == open.Key) ?? open;
                }
            }
            OfflineSyncStatus = Status = $"Offline folders synced · {walk.Headers} messages available offline in this sync." +
                (walk.Snapshot().Count > 0 ? " Sync again for older messages." : "");
        }, starting, InboxProblemScope.List, began: value => generation = value, offlineSync: true);

        void ReportProgress(string folder, int available) => dispatcher.Post(() =>
        {
            if (_disposed || generation != _generation || !IsSyncingOfflineFolders) return;
            OfflineSyncStatus = Status = $"Syncing {folder} · {available} messages available offline in this batch";
            Notify();
        });
    }
}
