// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   11
// Annotated:        0/11
// Exempt:           6
// Human-reviewed:   0/11
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       11
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

internal sealed class CacheMutationRecovery(
    string path,
    IMailCache cache,
    Func<MailMessageKey, CancellationToken, Task> delete,
    Func<MailMessageKey, MailMessageKey, CancellationToken, Task> move,
    Func<MailMessageKey, bool, bool, CancellationToken, Task> updateFlag) : IMailCacheRecovery, IAccountMailRecoveryState
{
    private readonly CacheRecoveryJournal _recovery = new(path + ".recovery.json");
    private readonly MutationIntentJournal _intents = new(path);
    private readonly SemaphoreSlim _repairGate = new(1);
    private int _pendingRecoveryCount;
    private RecoveryState _scoped = new(new Dictionary<Broiler.Mail.Core.Accounts.AccountId, int>(), true);
    private sealed record RecoveryState(IReadOnlyDictionary<Broiler.Mail.Core.Accounts.AccountId, int> Counts, bool Unreadable);
    public int GetPendingRecoveryCount(Broiler.Mail.Core.Accounts.AccountId account)
    {
        var state = Volatile.Read(ref _scoped);
        return Math.Max(state.Counts.GetValueOrDefault(account), state.Unreadable || _intents.HasPendingFor(account)
            ? 1 : _intents.ActiveCountFor(account));
    }
    public int PendingRecoveryCount { get => Math.Max(_pendingRecoveryCount, Math.Max(_intents.ActiveCount, _intents.PendingCount)); private set => _pendingRecoveryCount = value; }
    public async Task<int> GetPendingRecoveryCountAsync(CancellationToken token = default)
    {
        try
        {
            var receipts = await _recovery.ReadAsync(token).ConfigureAwait(false);
            var intents = await _intents.ReadAsync(token).ConfigureAwait(false);
            MutationIntentJournal.ValidateReceiptLinks(intents, receipts);
            var entries = receipts.Select(receipt => (receipt.Id, receipt.Source.AccountId))
                .Concat(intents.Select(intent => (intent.Id, intent.Source.AccountId))).Distinct().ToArray();
            Volatile.Write(ref _scoped, new(entries.GroupBy(entry => entry.AccountId).ToDictionary(group => group.Key, group => group.Count()), false));
            PendingRecoveryCount = entries.Length;
            return PendingRecoveryCount;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException) {
            Volatile.Write(ref _scoped, Volatile.Read(ref _scoped) with { Unreadable = true });
            PendingRecoveryCount = Math.Max(1, PendingRecoveryCount);
            throw;
        }
    }
    public async Task<IReadOnlyList<MailUncertainAction>> ReadUncertainActionsAsync(CancellationToken token = default)
    {
        var receipts = await _recovery.ReadAsync(token).ConfigureAwait(false); var intents = await _intents.ReadAsync(token).ConfigureAwait(false);
        MutationIntentJournal.ValidateReceiptLinks(intents, receipts);
        var actions = new List<MailUncertainAction>();
        foreach (var intent in intents.Where(intent => !receipts.Any(receipt => receipt.Id == intent.Id)))
        {
            var key = intent.Source;
            var rows = await cache.ReadSummariesAsync(new(key.AccountId, key.MailboxId, key.UidValidity), 1, key.Uid == uint.MaxValue ? null : key.Uid + 1, token).ConfigureAwait(false);
            string subject = rows.FirstOrDefault(message => message.Key == key)?.Subject ?? $"UID {key.Uid} (saved header unavailable)";
            actions.Add(new(intent.Id, key, intent.DestinationMailbox, $"{(intent.Operation == "flag" ? (intent.Flag == "seen" ? (intent.IsSet == true ? "Mark read" : "Mark unread") : (intent.IsSet == true ? "Star" : "Unstar")) : intent.DestinationMailbox is { } destination ? "Move to " + destination : "Permanent deletion")} — {key.MailboxId} — {subject}"));
        }
        return actions.AsReadOnly();
    }
    public async Task DismissUncertainActionAsync(Guid id, CancellationToken token = default)
    {
        if ((await _recovery.ReadAsync(token).ConfigureAwait(false)).Any(entry => entry.Id == id)) throw new InvalidOperationException("This action is confirmed; repair its local cache instead.");
        await _intents.DismissAsync(id, token).ConfigureAwait(false); await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false);
    }
    public async Task<MailCacheRecoveryReport> RepairAsync(CancellationToken token = default)
    {
        await _repairGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            int repaired = 0;
            var entries = await _recovery.ReadAsync(token).ConfigureAwait(false); await GetPendingRecoveryCountAsync(token).ConfigureAwait(false);
            foreach (var entry in entries)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (entry.Operation == "flag") await updateFlag(entry.Source, entry.IsSet!.Value, entry.Flag == "flagged", token).ConfigureAwait(false);
                    else if (entry.Destination is { } target) await move(entry.Source, target, token).ConfigureAwait(false);
                    else await delete(entry.Source, token).ConfigureAwait(false);
                    await _intents.CompleteIfPresentAsync(entry.Id, entry.Source, entry.Destination?.MailboxId, token, entry.Flag, entry.IsSet).ConfigureAwait(false);
                    await _recovery.CompleteAsync(entry.Id, token).ConfigureAwait(false); _intents.ForgetPending(entry.Id); repaired++;
                }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException) { }
            }
            return new(repaired, await GetPendingRecoveryCountAsync(token).ConfigureAwait(false));
        }
        finally
        {
            try { await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException) { PendingRecoveryCount = Math.Max(1, PendingRecoveryCount); }
            finally { _repairGate.Release(); }
        }
    }
    public Task ReconcilePermanentDeleteAsync(MailMessageKey key, CancellationToken token = default) => RecordAndReconcileAsync(key, null, token);
    public Task ReconcileMoveAsync(MailMessageKey source, MailMessageKey destination, CancellationToken token = default) => RecordAndReconcileAsync(source, destination, token);
    private async Task RecordAndReconcileAsync(MailMessageKey source, MailMessageKey? destination, CancellationToken token)
    {
        _ = new MailboxKey(source.AccountId, source.MailboxId, source.UidValidity);
        if (source.Uid == 0) throw new ArgumentException("A confirmed message UID is required.");
        if (destination is { } checkedTarget)
        {
            _ = new MailboxKey(checkedTarget.AccountId, checkedTarget.MailboxId, checkedTarget.UidValidity);
            if (checkedTarget.Uid == 0 || checkedTarget.AccountId != source.AccountId || checkedTarget.MailboxId == source.MailboxId)
                throw new ArgumentException("A verified same-account move between different mailboxes is required.");
        }
        await _repairGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var id = await _recovery.RecordAsync(source, destination, token).ConfigureAwait(false);
            await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false);
            if (destination is { } target) await move(source, target, token).ConfigureAwait(false);
            else await delete(source, token).ConfigureAwait(false);
            await _intents.CompleteIfPresentAsync(id, source, destination?.MailboxId, token).ConfigureAwait(false);
            await _recovery.CompleteAsync(id, token).ConfigureAwait(false); _intents.ForgetPending(id);
            await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false);
        }
        finally { _repairGate.Release(); }
    }
    internal async Task UpdateFlagAsync(MailMessageKey key, bool isRead, bool starred, CancellationToken cancellationToken)
    {
        _ = new MailboxKey(key.AccountId, key.MailboxId, key.UidValidity);
        if (key.Uid == 0) throw new ArgumentException("A confirmed message UID is required.");
        string flag = starred ? "flagged" : "seen";
        await _repairGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var id = await _recovery.RecordFlagAsync(key, flag, isRead, token: cancellationToken).ConfigureAwait(false);
            await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false);
            await updateFlag(key, isRead, starred, cancellationToken).ConfigureAwait(false);
            await _intents.CompleteIfPresentAsync(id, key, null, cancellationToken, flag, isRead).ConfigureAwait(false);
            await _recovery.CompleteAsync(id, cancellationToken).ConfigureAwait(false); _intents.ForgetPending(id);
            await GetPendingRecoveryCountAsync(CancellationToken.None).ConfigureAwait(false);
        }
        finally { _repairGate.Release(); }
    }
}
