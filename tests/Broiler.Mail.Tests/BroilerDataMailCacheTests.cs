// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0

using Broiler.Mail.Core.Accounts;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using System.Security.Cryptography;

namespace Broiler.Mail.Tests;

public sealed class BroilerDataMailCacheTests
{
    [Theory]
#if !BROILER_MAIL_DATA_ONLY
    [InlineData(false)]
#endif
    [InlineData(true)]
    public async Task LargeBodyAndFlagsSurviveReopenWithinJournalWriteBudget(bool journal)
    {
        using var directory = new TestDirectory();
        var backend = journal ? MailCacheBackend.BroilerData : MailCacheBackend.Sqlite;
        string path = MailCacheFactory.GetCachePath(directory.Root, backend);
        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        string html = new('b', 1024 * 1024);
        byte[] image = new byte[1024 * 1024];
        new Random(1729).NextBytes(image);
        byte[] digest = SHA256.HashData(image);
        var cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1)], DateTimeOffset.UtcNow);
            await cache.SaveBodyAsync(mailbox, new MailMessageBody(Key(mailbox, 1), "", html)
            {
                EmbeddedImages = new Dictionary<string, MailEmbeddedImage> { ["payload"] = new("payload", "image/png", image) }
            });
            long before = new FileInfo(path).Length;
            await ((IMailReadStateCache)cache).UpdateReadStateAsync(Key(mailbox, 1), true);
            long after = new FileInfo(path).Length;
            if (journal) Assert.InRange(after - before, 1, 64 * 1024);
            await ((IMailStarStateCache)cache).UpdateStarStateAsync(Key(mailbox, 1), true);
            if (journal) Assert.InRange(new FileInfo(path).Length - after, 1, 64 * 1024);
        }
        finally { (cache as IDisposable)?.Dispose(); }
        cache = MailCacheFactory.Create(directory.Root, backend);
        try
        {
            var summary = Assert.Single(await cache.ReadSummariesAsync(mailbox, 1));
            Assert.True(summary.IsBodyCached);
            Assert.True(summary.IsRead);
            Assert.True(summary.IsStarred);
            var restored = await cache.ReadBodyAsync(mailbox, 1);
            Assert.NotNull(restored);
            Assert.Equal(html, restored.HtmlText);
            var bytes = restored.EmbeddedImages.Values.Single().Data;
            Assert.Equal(image.Length, bytes.Length);
            Assert.Equal(digest, SHA256.HashData(bytes));
        }
        finally { (cache as IDisposable)?.Dispose(); }
    }

    [Fact]
    public async Task ExistingEmbeddedBodyCacheRetainsItsPathAndCanBeReadAndWritten()
    {
        using var directory = new TestDirectory();
        string path = directory.File("mail-cache.bdb");
        using (var setup = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path }.ConnectionString))
        {
            setup.Open();
            using var command = setup.CreateCommand();
            command.CommandText = """
                CREATE TABLE mailbox_heads (account TEXT NOT NULL, mailbox TEXT NOT NULL, epoch INTEGER NOT NULL, received TEXT NOT NULL);
                CREATE TABLE messages (account TEXT NOT NULL, mailbox TEXT NOT NULL, epoch INTEGER NOT NULL, uid INTEGER NOT NULL,
                    sender TEXT NOT NULL, subject TEXT NOT NULL, received TEXT, is_read BOOLEAN NOT NULL, is_starred BOOLEAN NOT NULL,
                    is_body_cached BOOLEAN NOT NULL, body BLOB, has_attachments BOOLEAN);
                """;
            command.ExecuteNonQuery();
        }

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        Assert.Equal(path, MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.BroilerData));
        using (var cache = (BroilerDataMailCache)MailCacheFactory.Create(directory.Root, MailCacheBackend.BroilerData))
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1)], DateTimeOffset.UtcNow);
            await cache.SaveBodyAsync(mailbox, new MailMessageBody(Key(mailbox, 1), "Legacy body"));
            await cache.UpdateReadStateAsync(Key(mailbox, 1), true);
        }
        using var reopened = (BroilerDataMailCache)MailCacheFactory.Create(directory.Root, MailCacheBackend.BroilerData);
        Assert.Equal("Legacy body", (await reopened.ReadBodyAsync(mailbox, 1))?.PlainText);
        Assert.True(Assert.Single(await reopened.ReadSummariesAsync(mailbox, 1)).IsRead);
        Assert.False(File.Exists(directory.File("mail-cache-v2.bdb")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HeadersAndCompleteDecodedBodySurviveReopenWithoutLosingReplyOrCidData(bool journal)
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");
        if (!journal)
        {
            using var connection = new BroilerConnection(new BroilerConnectionStringBuilder
            {
                DataSource = dbPath
            }.ConnectionString);
            connection.Open();
        }

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var body = new MailMessageBody(Key(mailbox, 1), "Grüße aus Broiler.Data", "<p>Grüße<img src='cid:one'></p>")
        {
            IsTruncated = true,
            Composition = new()
            {
                From = ["sender@example.test"],
                References = ["<parent@example.test>"],
                MessageId = "<one@example.test>"
            },
            EmbeddedImages = new Dictionary<string, MailEmbeddedImage>
            {
                ["one"] = new("one", "image/png", [1, 2, 3])
            }
        };

        using (var cache = new BroilerDataMailCache(dbPath))
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1)], DateTimeOffset.UtcNow);
            await cache.SaveBodyAsync(mailbox, body);
        }

        using (var connection = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = dbPath }.ConnectionString))
        {
            connection.Open();
            if (journal)
                Assert.True(connection.Checkpoint());
            else
                Assert.Throws<InvalidOperationException>(() => connection.Checkpoint());
        }

        using (var reopened = new BroilerDataMailCache(dbPath))
        {
            var loaded = await reopened.ReadBodyAsync(mailbox, 1);
            Assert.NotNull(loaded);
            Assert.Equal(body.PlainText, loaded.PlainText);
            Assert.Equal(body.HtmlText, loaded.HtmlText);
            Assert.True(loaded.IsTruncated);
            Assert.Equal("<parent@example.test>", Assert.Single(loaded.Composition!.References));
            Assert.Equal(new byte[] { 1, 2, 3 }, loaded.EmbeddedImages["one"].Data);

            var summaries = await reopened.ReadSummariesAsync(mailbox, 50);
            var summary = Assert.Single(summaries);
            Assert.True(summary.IsBodyCached);
            Assert.False(summary.IsRead);
            Assert.False(summary.IsStarred);

            Assert.Null(await reopened.ReadBodyAsync(new(mailbox.AccountId, "Archive", 7), 1));
            Assert.Null(await reopened.ReadBodyAsync(new(AccountId.New(), "INBOX", 7), 1));
            Assert.Null(await reopened.ReadBodyAsync(new(mailbox.AccountId, "INBOX", 8), 1));
        }
    }

    [Fact]
    public async Task NewEmptyEpochBecomesLatestButCannotReadOldBodyUnderNewIdentity()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);

        using (var cache = new BroilerDataMailCache(dbPath))
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1)], DateTimeOffset.UtcNow);
            await cache.SaveBodyAsync(mailbox, new(Key(mailbox, 1), "old epoch"));

            var reset = new MailboxKey(mailbox.AccountId, "INBOX", 8);
            await cache.SaveSummariesAsync(reset, [], DateTimeOffset.UtcNow);

            var latest = await cache.GetLatestMailboxAsync(mailbox.AccountId, "INBOX");
            Assert.NotNull(latest);
            Assert.Equal(reset, latest.Key);

            Assert.Empty(await cache.ReadSummariesAsync(reset, 50));
            Assert.Null(await cache.ReadBodyAsync(reset, 1));
        }
    }

    [Fact]
    public async Task InvalidBatchAndCancellationLeaveThePreviousTimestampAndRowsUntouched()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var time = DateTimeOffset.UtcNow.AddHours(-1);

        using var cache = new BroilerDataMailCache(dbPath);
        await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1)], time);

        // Batch containing message belonging to another account must fail before writing
        await Assert.ThrowsAsync<ArgumentException>(() =>
            cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 2), Summary(new(AccountId.New(), "INBOX", 7), 3)], DateTimeOffset.UtcNow));

        // Cancellation must not alter data
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 2)], DateTimeOffset.UtcNow, cancellation.Token));

        var rows = await cache.ReadSummariesAsync(mailbox, 50);
        Assert.Single(rows);
        Assert.Equal(1u, rows[0].Key.Uid);

        var latest = await cache.GetLatestMailboxAsync(mailbox.AccountId, "INBOX");
        Assert.NotNull(latest);
        Assert.Equal(time, latest.ReceivedAt);
    }

    [Fact]
    public async Task UpdateReadStateAndStarStatePersistAndSurviveReopen()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 1);
        var key = Key(mailbox, 42);

        using (var cache = new BroilerDataMailCache(dbPath))
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 42)], DateTimeOffset.UtcNow);

            var initial = Assert.Single(await cache.ReadSummariesAsync(mailbox, 50));
            Assert.False(initial.IsRead);
            Assert.False(initial.IsStarred);

            await cache.UpdateReadStateAsync(key, true);
            await cache.UpdateStarStateAsync(key, true);

            var updated = Assert.Single(await cache.ReadSummariesAsync(mailbox, 50));
            Assert.True(updated.IsRead);
            Assert.True(updated.IsStarred);
        }

        using (var reopened = new BroilerDataMailCache(dbPath))
        {
            var verified = Assert.Single(await reopened.ReadSummariesAsync(mailbox, 50));
            Assert.True(verified.IsRead);
            Assert.True(verified.IsStarred);
        }
    }

    [Fact]
    public async Task ReconcilePermanentDeleteRemovesMessageAndLeavesMailboxUntouched()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 1);

        using (var cache = new BroilerDataMailCache(dbPath))
        {
            await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1), Summary(mailbox, 2), Summary(mailbox, 3)], DateTimeOffset.UtcNow);

            var rows = await cache.ReadSummariesAsync(mailbox, 50);
            Assert.Equal(3, rows.Count);

            await cache.SaveBodyAsync(mailbox, new MailMessageBody(Key(mailbox, 2), "Deleted body"));
            await cache.ReconcilePermanentDeleteAsync(Key(mailbox, 2));
            Assert.Null(await cache.ReadBodyAsync(mailbox, 2));

            var remaining = await cache.ReadSummariesAsync(mailbox, 50);
            Assert.Equal(2, remaining.Count);
            Assert.Equal([3u, 1u], remaining.Select(m => m.Key.Uid).ToArray());
        }

        using (var reopened = new BroilerDataMailCache(dbPath))
        {
            var remaining = await reopened.ReadSummariesAsync(mailbox, 50);
            Assert.Equal(2, remaining.Count);
            Assert.Equal([3u, 1u], remaining.Select(m => m.Key.Uid).ToArray());
            await reopened.SaveSummariesAsync(mailbox, [Summary(mailbox, 2)], DateTimeOffset.UtcNow);
            Assert.Null(await reopened.ReadBodyAsync(mailbox, 2));
        }
    }

    [Fact]
    public async Task QueryMessagesByFolderFiltersCorrectlyAndCatalogListsMailboxes()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var account = AccountId.New();
        var inbox = new MailboxKey(account, "INBOX", 1);
        var sent = new MailboxKey(account, "Sent", 1);

        using var cache = new BroilerDataMailCache(dbPath);
        await cache.SaveSummariesAsync(inbox, [Summary(inbox, 10), Summary(inbox, 20)], DateTimeOffset.UtcNow);
        await cache.SaveSummariesAsync(sent, [Summary(sent, 100)], DateTimeOffset.UtcNow);

        var inboxRows = await cache.ReadSummariesAsync(inbox, 50);
        Assert.Equal(2, inboxRows.Count);
        Assert.All(inboxRows, r => Assert.Equal("INBOX", r.Key.MailboxId));

        var sentRows = await cache.ReadSummariesAsync(sent, 50);
        Assert.Single(sentRows);
        Assert.Equal("Sent", sentRows[0].Key.MailboxId);

        var mailboxes = await cache.GetCachedMailboxIdsAsync(account);
        Assert.Equal(["INBOX", "Sent"], mailboxes);
    }

    [Fact]
    public void LockFileIdentityIsRetainedAndHandleReleasedOnDispose()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");
        string lockPath = dbPath + ".lock";

        var cache = new BroilerDataMailCache(dbPath);
        Assert.True(File.Exists(lockPath), "Lock file must exist while connection is open.");

        cache.Dispose();
        using (File.Open(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
    }

    [Fact]
    public async Task PaginationWithAfterUidAndLimitWorksAsExpected()
    {
        using var directory = new TestDirectory();
        string dbPath = directory.File("mail.bdb");

        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 1);
        var messages = Enumerable.Range(1, 10).Select(i => Summary(mailbox, (uint)i)).ToArray();

        using var cache = new BroilerDataMailCache(dbPath);
        await cache.SaveSummariesAsync(mailbox, messages, DateTimeOffset.UtcNow);

        // Page 1: Top 5 newest (10, 9, 8, 7, 6)
        var page1 = await cache.ReadSummariesAsync(mailbox, maximumCount: 5, afterUid: null);
        Assert.Equal([10u, 9u, 8u, 7u, 6u], page1.Select(m => m.Key.Uid).ToArray());

        // Page 2: Next 5 after UID 6 (5, 4, 3, 2, 1)
        var page2 = await cache.ReadSummariesAsync(mailbox, maximumCount: 5, afterUid: 6);
        Assert.Equal([5u, 4u, 3u, 2u, 1u], page2.Select(m => m.Key.Uid).ToArray());
    }

    [Fact]
    public void MailCacheFactoryUsesTheBuildDefaultAndCanOpenBroilerData()
    {
        using var directory = new TestDirectory();

#if BROILER_MAIL_DATA_ONLY
        Assert.False(MailCacheFactory.SupportsLegacySqlite);
        Assert.Equal(MailCacheBackend.BroilerData, MailCacheFactory.DefaultBackend);
        Assert.Throws<InvalidOperationException>(() => MailCacheFactory.ResolveBackend("sqlite"));
        Assert.Throws<InvalidOperationException>(() => MailCacheFactory.Create(directory.Root, MailCacheBackend.Sqlite));
        using (var defaultCache = Assert.IsType<BroilerDataMailCache>(MailCacheFactory.Create(directory.Root)))
            Assert.EndsWith("mail-cache-v2.bdb", MailCacheFactory.GetCachePath(directory.Root), StringComparison.OrdinalIgnoreCase);
#else
        Assert.Equal(MailCacheBackend.Sqlite, MailCacheFactory.DefaultBackend);
        Assert.Equal(MailCacheBackend.Sqlite, MailCacheFactory.ResolveBackend(null));
        Assert.Equal(MailCacheBackend.Sqlite, MailCacheFactory.ResolveBackend(""));
        Assert.Equal(MailCacheBackend.Sqlite, MailCacheFactory.ResolveBackend("sqlite"));
        var defaultCache = MailCacheFactory.Create(directory.Root);
        Assert.IsType<SqliteMailCache>(defaultCache);
        Assert.EndsWith("mail-cache.db", MailCacheFactory.GetCachePath(directory.Root), StringComparison.OrdinalIgnoreCase);
#endif
        Assert.Equal(MailCacheFactory.DefaultBackend, MailCacheFactory.ResolveBackend(null));
        Assert.Equal(MailCacheBackend.BroilerData, MailCacheFactory.ResolveBackend("BroilerData"));
        Assert.Equal(MailCacheBackend.BroilerData, MailCacheFactory.ResolveBackend("broiler.data"));
        Assert.Throws<ArgumentException>(() => MailCacheFactory.ResolveBackend("unknown"));

        var experimentalCache = MailCacheFactory.Create(directory.Root, MailCacheBackend.BroilerData);
        try
        {
            Assert.IsType<BroilerDataMailCache>(experimentalCache);
            string bdbPath = MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.BroilerData);
            Assert.EndsWith("mail-cache-v2.bdb", bdbPath, StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(bdbPath), "Broiler.Data database file should be created independently of SQLite.");
            Assert.False(File.Exists(directory.File(MailProfile.SqliteCacheName)));
        }
        finally
        {
            (experimentalCache as IDisposable)?.Dispose();
        }
    }

    [Fact]
    public async Task CompleteMailCacheWorkflowViaFactorySurvivesReopenAndPreservesSeparateFiles()
    {
        using var directory = new TestDirectory();
        var account = AccountId.New();
        var inbox = new MailboxKey(account, "INBOX", 42);
        var archive = new MailboxKey(account, "Archive", 9);
        var receivedAt = new DateTimeOffset(2026, 12, 1, 7, 30, 0, TimeSpan.Zero);

        // 1. Initialize fresh Broiler.Data backend via selector and execute full workflow
        var backend = MailCacheFactory.ResolveBackend("broiler.data");
        using (var cache = Assert.IsType<BroilerDataMailCache>(MailCacheFactory.Create(directory.Root, backend)))
        {
            // Store messages in two folders
            await cache.SaveSummariesAsync(inbox, [Summary(inbox, 10), Summary(inbox, 20)], receivedAt);
            await cache.SaveSummariesAsync(archive, [Summary(archive, 1)], receivedAt);

            // Save decoded body with attachment descriptor
            var body = new MailMessageBody(Key(inbox, 20), "Hello from Broiler.Data", "<p>Hello</p>")
            {
                Attachments = [new MailAttachmentDescriptor(1, "invoice.pdf", "application/pdf", 2048)]
            };
            await cache.SaveBodyAsync(inbox, body);

            // Update message metadata flags
            await cache.UpdateReadStateAsync(Key(inbox, 20), true);
            await cache.UpdateStarStateAsync(Key(inbox, 20), true);

            // Upsert updated subject while preserving previously cached body and attachment mark
            var updatedSummary = new MailMessageSummary
            {
                Key = Key(inbox, 20),
                Sender = "sender@example.test",
                Subject = "Updated Subject 20",
                ReceivedAt = receivedAt,
                IsRead = true,
                IsStarred = true
            };
            await cache.SaveSummariesAsync(inbox, [updatedSummary], receivedAt.AddMinutes(5));

            // Delete message UID 10
            await cache.ReconcilePermanentDeleteAsync(Key(inbox, 10));
        }

        // The stable lock file must be available for exclusive acquisition after close.
        string bdbPath = MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.BroilerData);
        using (File.Open(bdbPath + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }

        // 2. Reopen database and verify full persisted state
        using (var reopened = Assert.IsType<BroilerDataMailCache>(MailCacheFactory.Create(directory.Root, MailCacheBackend.BroilerData)))
        {
            var latestInbox = await reopened.GetLatestMailboxAsync(account, "INBOX");
            Assert.NotNull(latestInbox);
            Assert.Equal(inbox, latestInbox.Key);
            Assert.Equal(receivedAt.AddMinutes(5), latestInbox.ReceivedAt);

            var inboxMessages = await reopened.ReadSummariesAsync(inbox, 50);
            var survivor = Assert.Single(inboxMessages);
            Assert.Equal(20u, survivor.Key.Uid);
            Assert.Equal("Updated Subject 20", survivor.Subject);
            Assert.True(survivor.IsRead);
            Assert.True(survivor.IsStarred);
            Assert.True(survivor.IsBodyCached);
            Assert.True(survivor.HasAttachments);

            var loadedBody = await reopened.ReadBodyAsync(inbox, 20);
            Assert.NotNull(loadedBody);
            Assert.Equal("Hello from Broiler.Data", loadedBody.PlainText);
            Assert.Equal("invoice.pdf", Assert.Single(loadedBody.Attachments!).FileName);

            var archiveMessages = await reopened.ReadSummariesAsync(archive, 50);
            Assert.Single(archiveMessages);
            Assert.Equal(["Archive", "INBOX"], await reopened.GetCachedMailboxIdsAsync(account));
        }

#if !BROILER_MAIL_DATA_ONLY
        var sqliteCache = Assert.IsType<SqliteMailCache>(MailCacheFactory.Create(directory.Root));
        await sqliteCache.SaveSummariesAsync(inbox, [Summary(inbox, 99)], receivedAt);
        Assert.Equal(99u, Assert.Single(await sqliteCache.ReadSummariesAsync(inbox, 50)).Key.Uid);
        Assert.True(File.Exists(MailCacheFactory.GetCachePath(directory.Root, MailCacheBackend.Sqlite)));
#endif
        Assert.True(File.Exists(bdbPath));
    }

    private static MailMessageSummary Summary(MailboxKey mailbox, uint uid) => new()
    {
        Key = Key(mailbox, uid),
        Sender = "sender@example.test",
        Subject = $"Message {uid}",
        ReceivedAt = DateTimeOffset.UtcNow
    };

    private static MailMessageKey Key(MailboxKey mailbox, uint uid) =>
        new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid);
}
