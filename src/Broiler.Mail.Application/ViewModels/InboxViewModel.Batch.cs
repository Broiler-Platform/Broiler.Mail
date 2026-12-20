// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           11
// Human-reviewed:   0/8
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Application.ViewModels;

internal enum InboxBatchAction { MarkRead, MarkUnread, Star, Unstar, Archive, Move, Trash, Delete }

public sealed partial class InboxViewModel
{
    private bool _batchRunning;
    private int _batchCompleted, _batchTotal;

    internal bool IsBatchRunning => _batchRunning;
    internal string BatchStatus { get; private set; } = "";

    internal bool CanBatchFlag(bool starred) => !NeedsCacheRepair &&
        (starred ? SupportsStarStateChanges : SupportsReadStateChanges);

    internal bool CanBatch(InboxBatchAction action, string? destination = null)
    {
        if (_batchRunning || !CanReceive || NeedsCacheRepair || PendingPermanentDelete is not null) return false;
        return action switch
        {
            InboxBatchAction.MarkRead or InboxBatchAction.MarkUnread => SupportsReadStateChanges,
            InboxBatchAction.Star or InboxBatchAction.Unstar => SupportsStarStateChanges,
            InboxBatchAction.Archive => CanMoveInFolder && ConfirmedMoveRole(MailFolderRole.Archive) is not null,
            InboxBatchAction.Trash => CanMoveInFolder && ConfirmedMoveRole(MailFolderRole.Trash) is not null,
            InboxBatchAction.Move => CanMoveInFolder && MoveDestinations.Any(folder => folder.MailboxId == destination),
            InboxBatchAction.Delete => CanDeleteInFolder,
            _ => false,
        };
    }

    internal void StartBatch(InboxBatchAction action, IReadOnlyList<MailMessageKey> selection, string? destination = null)
    {
        if (selection.Count < 2 || !CanBatch(action, destination) || _account is not { } account) return;
        string folder = SelectedMailboxId;
        var rows = Messages.ToDictionary(row => row.Key);
        var keys = selection.Distinct().ToArray();
        if (keys.Length != selection.Count || keys.Any(key => key.AccountId != account.Id || key.MailboxId != folder || !rows.ContainsKey(key))) return;

        destination = action switch
        {
            InboxBatchAction.Archive => ConfirmedMoveRole(MailFolderRole.Archive),
            InboxBatchAction.Trash => ConfirmedMoveRole(MailFolderRole.Trash),
            _ => destination,
        };
        bool starred = action is InboxBatchAction.Star or InboxBatchAction.Unstar;
        bool set = action is InboxBatchAction.MarkRead or InboxBatchAction.Star;
        _batchRunning = true;
        _batchCompleted = 0;
        _batchTotal = keys.Length;
        Next();

        void Next()
        {
            if (!_batchRunning) return;
            while (_batchCompleted < keys.Length && AlreadyApplied(keys[_batchCompleted]))
                _batchCompleted++;
            if (_batchCompleted == keys.Length)
            {
                _batchRunning = false;
                BatchStatus = $"Completed {_batchCompleted} of {_batchTotal} messages.";
                Notify();
                return;
            }

            BatchStatus = $"Updating message {_batchCompleted + 1} of {_batchTotal}…";
            MailMessageKey key = keys[_batchCompleted];
            bool confirmed = false;
            void Confirmed() => confirmed = true;
            void Finished()
            {
                if (!_batchRunning) return;
                if (confirmed)
                {
                    _batchCompleted++;
                    Next();
                    return;
                }

                _batchRunning = false;
                BatchStatus = $"Stopped after {_batchCompleted} of {_batchTotal}. {Status}";
                Notify();
            }

            _ = action switch
            {
                InboxBatchAction.Delete => RunDeleteAsync(account, key, Confirmed, Finished),
                InboxBatchAction.Move or InboxBatchAction.Archive or InboxBatchAction.Trash
                    => RunMoveAsync(account, key, destination!, undo: false, Confirmed, Finished),
                _ => RunFlagAsync(account, key, set, starred, Confirmed, Finished),
            };
        }

        bool AlreadyApplied(MailMessageKey key) => action switch
        {
            InboxBatchAction.MarkRead or InboxBatchAction.MarkUnread => rows[key].IsRead == set,
            InboxBatchAction.Star or InboxBatchAction.Unstar => rows[key].IsStarred == set,
            _ => false,
        };
    }

    internal void ClearBatchStatus()
    {
        if (!_batchRunning) BatchStatus = "";
    }

    private void StopBatch()
    {
        if (!_batchRunning) return;
        _batchRunning = false;
        BatchStatus = $"Canceled after {_batchCompleted} of {_batchTotal}. Refresh the folder to check the interrupted message before trying again.";
    }
}
