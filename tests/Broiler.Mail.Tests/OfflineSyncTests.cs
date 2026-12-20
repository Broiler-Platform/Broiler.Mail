// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI.Standard;

namespace Broiler.Mail.Tests;

public sealed class OfflineSyncTests
{
    [Fact]
    public async Task SyncAcquiresBoundedPagesAndBodiesThatCanBeOpenedAfterRestart()
    {
        using var directory = new TestDirectory();
        var account = TestDirectory.Profile();
        var store = new JsonOfflineFolderStore(directory.File("offline-folders.json"));
        await store.SaveAsync(account.Id, ["INBOX", "Archive"]);
        string database = directory.File("mail.bdb");
        var receiver = new OfflineHeaderTests.Receiver
        {
            FetchBody = (key, _) => Task.FromResult(new MailMessageBody(key, $"Saved from {key.MailboxId}: {key.Uid}")),
        };

        using (var cache = new BroilerDataMailCache(database))
        using (var model = new InboxViewModel(receiver, new ImmediateUiDispatcher(), cache, offlineFolders: store))
        {
            model.SetAccount(account);
            await model.CacheLoadTask;
            await model.OfflineFolderLoadTask;
            Assert.Empty(model.Messages);

            await model.SyncOfflineFoldersAsync();
            Assert.Null(model.ListProblem);
            Assert.Equal(2, receiver.Calls.Count);
            Assert.Equal(52, receiver.Bodies);
            Assert.Equal(50, model.Messages.Count);
            Assert.Equal(101u, model.Messages[0].Key.Uid);
            Assert.All(model.Messages, row => Assert.True(row.IsBodyCached));

            await model.SyncOfflineFoldersAsync();
            Assert.Null(model.ListProblem);
            Assert.Equal("INBOX", receiver.Calls[^1].Folder);
            Assert.NotNull(receiver.Calls[^1].Cursor);
            Assert.Equal(102, receiver.Bodies);
        }

        using var reopenedCache = new BroilerDataMailCache(database);
        using var reopened = new InboxViewModel(receiver, new ImmediateUiDispatcher(), reopenedCache, offlineFolders: store);
        reopened.SetAccount(account with { IsEnabled = false });
        await reopened.CacheLoadTask;
        await reopened.OfflineFolderLoadTask;
        Assert.False(reopened.CanSyncOfflineFolders);
        await reopened.SelectAsync(reopened.Messages[0].Key);
        Assert.True(reopened.IsBodyFromCache);
        Assert.Equal("Saved from INBOX: 101", reopened.Body?.PlainText);
        Assert.True(reopened.SelectFolder("Archive"));
        await reopened.CacheLoadTask;
        await reopened.SelectAsync(reopened.Messages[0].Key);
        Assert.True(reopened.IsBodyFromCache);
        Assert.Equal("Saved from Archive: 2", reopened.Body?.PlainText);
        Assert.Equal(102, receiver.Bodies);
    }

    [Fact]
    public async Task ChangedServerContinuationRestartsAtNewestAndSkipsSavedBodies()
    {
        using var fixture = await OfflineHeaderTests.Fixture.Create();
        fixture.Receiver.FetchBody = (key, _) => Task.FromResult(new MailMessageBody(key, "Saved body"));
        using var model = await fixture.Model();
        await model.SyncOfflineFoldersAsync();

        fixture.Receiver.Override = (account, folder, cursor) => cursor is not null
            ? throw new MailConnectionException("Fixture folder changed.", MailConnectionFailure.MailboxChanged)
            : Task.FromResult(OfflineHeaderTests.Page(account, folder, folder == "INBOX" ? 102 : 2, null));
        await model.SyncOfflineFoldersAsync();
        Assert.True(model.ProblemIsOfflineSync);
        await model.RetryAsync(InboxProblemScope.List);
        Assert.Null(model.ListProblem);
        Assert.Equal(102u, model.Messages[0].Key.Uid);
        Assert.Equal(53, fixture.Receiver.Bodies);
    }
}
