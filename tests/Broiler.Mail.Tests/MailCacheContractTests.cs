// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.Data.AdoNet;
using Broiler.Data.File;

namespace Broiler.Mail.Tests;

public sealed class MailCacheContractTests
{
    [Theory]
#if !BROILER_MAIL_DATA_ONLY
    [InlineData(MailCacheBackend.Sqlite)]
#endif
    [InlineData(MailCacheBackend.BroilerData)]
    public async Task AConfirmedMoveSurvivesFailureAndRepairsOfflineAfterReopen(MailCacheBackend backend)
    {
        using var directory = new TestDirectory();
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var archive = new MailboxKey(inbox.AccountId, "Archive", 9);
        var source = Row(inbox, 1, "Move this");
        var destination = Row(archive, 6, "Move this").Key;
        var observed = DateTimeOffset.UtcNow;
        IMailCache cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            await cache.SaveSummariesAsync(inbox, [source], observed);
            await cache.SaveBodyAsync(inbox, new(source.Key, "Saved before moving"));
            await cache.SaveSummariesAsync(new(inbox.AccountId, archive.MailboxId, 8), [], observed);
            await Assert.ThrowsAsync<InvalidDataException>(() => ((IMailMoveCache)cache).ReconcileMoveAsync(source.Key, destination));
            Assert.Equal(1, await ((IMailCacheRecovery)cache).GetPendingRecoveryCountAsync());
            Assert.NotNull(await cache.ReadBodyAsync(inbox, 1));
            await cache.SaveSummariesAsync(archive, [], observed.AddMinutes(1));
        }
        finally { (cache as IDisposable)?.Dispose(); }

        cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            Assert.Equal(new MailCacheRecoveryReport(1, 0), await ((IMailCacheRecovery)cache).RepairAsync());
            Assert.Null(await cache.ReadBodyAsync(inbox, 1));
            var moved = await cache.ReadBodyAsync(archive, 6);
            Assert.Equal(destination, moved?.Key);
            Assert.Equal("Saved before moving", moved?.PlainText);
            Assert.Equal(observed.AddMinutes(1), (await cache.GetLatestMailboxAsync(inbox.AccountId, archive.MailboxId))?.ReceivedAt);
            await ((IMailMoveCache)cache).ReconcileMoveAsync(source.Key, destination);
            await ((IMailStarStateCache)cache).UpdateStarStateAsync(destination, true);
            Assert.True(Assert.Single(await cache.ReadSummariesAsync(archive, 10)).IsStarred);
            await ((IMailDeleteCache)cache).ReconcilePermanentDeleteAsync(destination);
            Assert.Null(await cache.ReadBodyAsync(archive, 6));
            Assert.Equal(0, await ((IMailCacheRecovery)cache).GetPendingRecoveryCountAsync());
        }
        finally { (cache as IDisposable)?.Dispose(); }
    }

    [Theory]
#if !BROILER_MAIL_DATA_ONLY
    [InlineData(MailCacheBackend.Sqlite)]
#endif
    [InlineData(MailCacheBackend.BroilerData)]
    public async Task RepairReappliesConfirmedFlagsAndLeavesUncertainFlagsForReview(MailCacheBackend backend)
    {
        using var directory = new TestDirectory();
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var confirmed = Row(inbox, 1, "Confirmed") with { IsStarred = true };
        var uncertain = Row(inbox, 2, "Uncertain");
        var cache = MailCacheFactory.Create(directory.Root, backend);
        try { await cache.SaveSummariesAsync(inbox, [confirmed, uncertain], DateTimeOffset.UtcNow); }
        finally { (cache as IDisposable)?.Dispose(); }

        var intents = new MutationIntentJournal(MailCacheFactory.GetCachePath(directory.Root, backend));
        Guid confirmedId = await intents.BeginAsync(confirmed.Key, null, flag: "flagged", isSet: true);
        await intents.Receipts.RecordFlagAsync(confirmed.Key, "flagged", true, confirmedId);
        Guid uncertainId = await intents.BeginAsync(uncertain.Key, null, flag: "seen", isSet: true);
        cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            var recovery = (IMailCacheRecovery)cache;
            Assert.Equal(new MailCacheRecoveryReport(1, 1), await recovery.RepairAsync());
            Assert.Equal(uncertainId, Assert.Single(await recovery.ReadUncertainActionsAsync()).Id);
            Assert.False((await cache.ReadSummariesAsync(inbox, 10)).First(row => row.Key == uncertain.Key).IsRead);
            Assert.True((await cache.ReadSummariesAsync(inbox, 10)).First(row => row.Key == confirmed.Key).IsStarred);
            await recovery.DismissUncertainActionAsync(uncertainId);
            Assert.Equal(0, await recovery.GetPendingRecoveryCountAsync());
        }
        finally { (cache as IDisposable)?.Dispose(); }
    }

    [Theory]
#if !BROILER_MAIL_DATA_ONLY
    [InlineData(MailCacheBackend.Sqlite)]
#endif
    [InlineData(MailCacheBackend.BroilerData)]
    public async Task CompleteSnapshotsKeepPreviouslySavedHeadersAndAttachmentMarks(MailCacheBackend backend)
    {
        using var directory = new TestDirectory();
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var seen = Row(inbox, 1, "Seen");
        var prior = Row(inbox, 2, "Earlier");
        var observed = DateTimeOffset.UtcNow;
        var cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            await cache.SaveSummariesAsync(inbox, [seen, prior with { HasAttachments = true }], observed);
            var attachments = (IMailAttachmentStateCache)cache;
            Assert.Null((await attachments.ReadSavedRowStatesAsync(inbox, [1]))[1].HasAttachments);
            await cache.SaveBodyAsync(inbox, new(seen.Key, "Decoded") { Attachments = [] });
            var snapshots = (IMailMailboxSnapshotCache)cache;
            var snapshot = new MailMailboxSnapshot(inbox, [seen with { HasAttachments = true }], observed.AddSeconds(1));
            var checkpoint = await snapshots.ApplyMailboxSnapshotAsync(snapshot);
            Assert.Equal(checkpoint, await snapshots.ReadMailboxCheckpointAsync(inbox.AccountId, inbox.MailboxId));
            Assert.Equal(2, (await cache.ReadSummariesAsync(inbox, 10)).Count);
            var states = await attachments.ReadSavedRowStatesAsync(inbox, [1, 2, 3]);
            Assert.Equal(new MailSavedRowState(false, true), states[1]);
            Assert.Equal(new MailSavedRowState(true, false), states[2]);
            Assert.False(states.ContainsKey(3));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => snapshots.ApplyMailboxSnapshotAsync(
                snapshot with { ObservedAt = observed.AddSeconds(2), Messages = [] }, new(true)));
            Assert.Equal(checkpoint, await snapshots.ReadMailboxCheckpointAsync(inbox.AccountId, inbox.MailboxId));
        }
        finally { (cache as IDisposable)?.Dispose(); }
    }

    [Theory]
#if !BROILER_MAIL_DATA_ONLY
    [InlineData(MailCacheBackend.Sqlite)]
#endif
    [InlineData(MailCacheBackend.BroilerData)]
    public async Task LiteralAndIndexedSearchPreserveScopePagingAndRetainedBodyCoverage(MailCacheBackend backend)
    {
        using var directory = new TestDirectory();
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 1);
        var archive = new MailboxKey(inbox.AccountId, "Archive", 2);
        var other = new MailboxKey(AccountId.New(), "INBOX", 1);
        var inboxRow = Row(inbox, 1, "Project notes");
        var archiveRow = Row(archive, 1, "Project notes");
        var date = DateTimeOffset.UtcNow;
        var cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            await cache.SaveSummariesAsync(inbox, [inboxRow with { ReceivedAt = date }], date);
            await cache.SaveSummariesAsync(archive, [archiveRow with { ReceivedAt = date.AddDays(-1) }], date);
            await cache.SaveSummariesAsync(other, [Row(other, 1, "Project notes")], date);
            await cache.SaveBodyAsync(inbox, new(inboxRow.Key, "Preview only")
            { RetainedBodyText = new string('a', 34_000) + " Café agenda Cafe\u0301 noir ΤΕΛΟΣ" });
            var search = (IMailLocalSearch)cache;
            var index = (IMailSearchIndex)cache;
            var query = new MailHeaderSearchQuery(inbox.AccountId, "project") { MaximumCount = 1, SenderContains = "sender" };
            var first = await search.SearchHeadersAsync(query);
            Assert.True(first.HasMore);
            Assert.Equal(inboxRow.Key, Assert.Single(first.Messages).Key);
            Assert.Equal(archiveRow.Key, Assert.Single((await search.SearchHeadersAsync(MailHeaderSearchOrder.Next(query, first))).Messages).Key);

            var retained = new MailHeaderSearchQuery(inbox.AccountId, "CAFÉ agenda")
            { Field = MailHeaderSearchField.IndexedRetainedBody };
            await index.RebuildSearchIndexAsync();
            Assert.Equal(inboxRow.Key, Assert.Single((await search.SearchHeadersAsync(retained)).Messages).Key);
            Assert.Empty((await search.SearchHeadersAsync(retained with { Text = "cafe agenda" })).Messages);
            Assert.Single((await search.SearchHeadersAsync(retained with { Text = "CAFE\u0301 noir" })).Messages);
            Assert.Empty((await search.SearchHeadersAsync(retained with { Text = "cafe noir" })).Messages);
            Assert.Single((await search.SearchHeadersAsync(retained with { Text = "τελος" })).Messages);
            Assert.Empty((await search.SearchHeadersAsync(retained with { MailboxId = "Archive" })).Messages);
            Assert.Equal(1, (await index.GetSearchIndexInfoAsync()).RetainedBodyDocuments);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => index.RebuildSearchIndexAsync(new(true)));
            Assert.True((await index.GetSearchIndexInfoAsync()).Ready);

            await cache.SaveBodyAsync(inbox, new(inboxRow.Key, "Changed") { RetainedBodyText = "new text" });
            Assert.Empty((await search.SearchHeadersAsync(retained)).Messages);
            Assert.Equal(inboxRow.Key, Assert.Single((await search.SearchHeadersAsync(retained with { Text = "new text" })).Messages).Key);
            await index.DisableSearchIndexAsync();
            await Assert.ThrowsAsync<MailSearchIndexUnavailableException>(() => search.SearchHeadersAsync(retained));
            Assert.Single((await search.SearchHeadersAsync(query)).Messages);
        }
        finally { (cache as IDisposable)?.Dispose(); }
    }

    [Fact]
    public async Task BroilerDataAccountCleanupClearsOnlyItsAccountAndDerivedDocuments()
    {
        using var directory = new TestDirectory();
        using var cache = (BroilerDataMailCache)MailCacheFactory.Create(directory.Root, MailCacheBackend.BroilerData);
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var other = new MailboxKey(AccountId.New(), "INBOX", 7);
        var row = Row(inbox, 1, "Old mail");
        var date = DateTimeOffset.UtcNow;
        await cache.ApplyMailboxSnapshotAsync(new(inbox, [row], date));
        await cache.SaveBodyAsync(inbox, new(row.Key, "Old body"));
        await cache.SaveSummariesAsync(other, [Row(other, 1, "Keep")], date);
        await cache.RebuildSearchIndexAsync();
        var orphans = await cache.FindOrphanDownloadedMailAsync([other.AccountId]);
        Assert.Equal(new AccountDownloadedMailInfo(inbox.AccountId, 1, 1, 1), Assert.Single(orphans.Accounts));
        await cache.ClearAccountDownloadedMailAsync(inbox.AccountId);
        Assert.Null(await cache.GetLatestMailboxAsync(inbox.AccountId, inbox.MailboxId));
        Assert.Null(await cache.ReadMailboxCheckpointAsync(inbox.AccountId, inbox.MailboxId));
        Assert.Null(await cache.ReadBodyAsync(inbox, 1));
        Assert.Single(await cache.ReadSummariesAsync(other, 10));
        Assert.Equal(1, (await cache.GetSearchIndexInfoAsync()).Documents);
        Assert.Empty((await cache.FindOrphanDownloadedMailAsync([other.AccountId])).Accounts);
    }

    [Fact]
    public async Task BroilerDataRejectsAStaleOrDamagedIndexAndKeepsLiteralSearchAvailable()
    {
        using var directory = new TestDirectory();
        string path = MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.BroilerData);
        string indexPath = path + ".search.bdb";
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var date = DateTimeOffset.UtcNow;
        var query = new MailHeaderSearchQuery(inbox.AccountId, "changed");
        using (var cache = new BroilerDataMailCache(path))
        {
            await cache.SaveSummariesAsync(inbox, [Row(inbox, 1, "Original")], date);
            await cache.RebuildSearchIndexAsync();
            using (var lease = new FileKeyValueStore(indexPath))
                await cache.SaveSummariesAsync(inbox, [Row(inbox, 1, "Changed")], date);

            Assert.False((await cache.GetSearchIndexInfoAsync()).Ready);
            await Assert.ThrowsAsync<MailSearchIndexUnavailableException>(() =>
                cache.SearchHeadersAsync(query with { Field = MailHeaderSearchField.IndexedSubject }));
            Assert.Single((await cache.SearchHeadersAsync(query)).Messages);
            await cache.RebuildSearchIndexAsync();
            Assert.True((await cache.GetSearchIndexInfoAsync()).Ready);
        }

        File.WriteAllBytes(indexPath, [1, 2, 3]);
        using var reopened = new BroilerDataMailCache(path);
        Assert.False((await reopened.GetSearchIndexInfoAsync()).Ready);
        Assert.Single((await reopened.SearchHeadersAsync(query)).Messages);
        await reopened.RebuildSearchIndexAsync();
        Assert.True((await reopened.GetSearchIndexInfoAsync()).Ready);
    }

    [Fact]
    public async Task BroilerDataRejectsACheckpointWithChangedMembership()
    {
        using var directory = new TestDirectory();
        string path = MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.BroilerData);
        var inbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        using (var cache = new BroilerDataMailCache(path))
            await cache.ApplyMailboxSnapshotAsync(new(inbox, [Row(inbox, 1, "Keep")], DateTimeOffset.UtcNow));
        using (var connection = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path }.ConnectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE mailbox_checkpoints SET membership=@membership";
            command.Parameters.AddWithValue("@membership", new byte[] { 0, 0, 0, 2 });
            command.ExecuteNonQuery();
        }
        using var reopened = new BroilerDataMailCache(path);
        await Assert.ThrowsAsync<InvalidDataException>(() => reopened.ReadMailboxCheckpointAsync(inbox.AccountId, inbox.MailboxId));
        Assert.Equal("Keep", Assert.Single(await reopened.ReadSummariesAsync(inbox, 10)).Subject);
    }

    private static MailMessageSummary Row(MailboxKey mailbox, uint uid, string subject) => new()
    {
        Key = new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid),
        Sender = "sender@example.test",
        Subject = subject
    };
}
