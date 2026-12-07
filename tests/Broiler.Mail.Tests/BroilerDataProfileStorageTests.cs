using System.Security.Cryptography;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
#if !BROILER_MAIL_DATA_ONLY
using Broiler.Mail.ProfileConverter;
#endif

namespace Broiler.Mail.Tests;

public sealed class BroilerDataProfileStorageTests
{
    [Fact]
    public async Task BackupRestoresSearchAndPendingActionsWhileTheSourceStaysAvailable()
    {
        using var directory = new TestDirectory();
        using var profile = MailProfile.Open(directory.File("source"), MailCacheBackend.BroilerData);
        Assert.Throws<IOException>(() => MailProfile.Open(profile.DirectoryPath));
        var storage = new ProfileStorageService(profile);
        var cache = (BroilerDataMailCache)profile.OpenCache();
        Assert.Same(cache, profile.OpenCache());
        var account = TestDirectory.Profile();
        await new JsonAccountCollectionStore(profile.DirectoryPath).SaveAndSelectAsync(account);
        var inbox = new MailboxKey(account.Id, "INBOX", 7);
        var archive = new MailboxKey(account.Id, "Archive", 9);
        var when = DateTimeOffset.UtcNow;
        var first = Row(inbox, 1);
        var second = Row(inbox, 2);
        var third = Row(inbox, 3);
        await cache.ApplyMailboxSnapshotAsync(new(inbox, [first, second, third], when));
        await cache.SaveBodyAsync(inbox, new(first.Key, "Saved preview") { RetainedBodyText = "retained fixture phrase" });
        await storage.RebuildSearchIndexAsync();
        var destination = Row(archive, 91).Key;
        var journal = new CacheRecoveryJournal(profile.CachePath + ".recovery.json");
        await journal.RecordAsync(first.Key, destination);
        await journal.RecordFlagAsync(second.Key, "flagged", true);
        var uncertain = await new MutationIntentJournal(profile.CachePath).BeginAsync(third.Key, null, flag: "seen", isSet: true);
        await storage.SetPolicyAsync(new(16 * 1024 * 1024, OfflineDownloadPolicy.HeadersOnly));
        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.ClearDownloadedMailAsync(directory.File("refused")));
        Assert.False(Directory.Exists(directory.File("refused")));

        string backup = await storage.CreateBackupAsync(directory.File("backup"));
        var manifest = ProfileStorageService.ReadBackupManifest(backup);
        Assert.Equal(2, manifest.SchemaVersion);
        Assert.True(manifest.RebuildSearchIndex);
        Assert.Contains(manifest.Files, file => file.Name == Path.GetFileName(profile.CachePath) + ".recovery.json");
        Assert.DoesNotContain(manifest.Files, file => file.Name.Contains(".search", StringComparison.Ordinal));
        string restoredPath = await storage.RestoreBackupAsync(backup, directory.File("restored"));
        using (var restored = MailProfile.Open(restoredPath))
        {
            var restoredCache = (BroilerDataMailCache)restored.OpenCache();
            var restoredStorage = new ProfileStorageService(restored);
            Assert.Equal(profile.Manifest.ProfileId, restored.Manifest.ProfileId);
            Assert.Equal(storage.Policy, restoredStorage.Policy);
            Assert.Equal(account, Assert.Single(await new JsonAccountCollectionStore(restoredPath).LoadAsync()));
            Assert.Equal(3, (await restoredCache.ReadMailboxCheckpointAsync(account.Id, "INBOX"))!.ServerMessages);
            Assert.True((await restoredStorage.GetSearchIndexInfoAsync()).Ready);
            Assert.Equal(3, await restoredStorage.GetPendingRecoveryCountAsync());
            Assert.Equal(new MailCacheRecoveryReport(2, 1), await restoredStorage.RepairAsync());
            Assert.Equal(uncertain, Assert.Single(await restoredStorage.ReadUncertainActionsAsync()).Id);
            Assert.Equal(destination, (await restoredCache.ReadBodyAsync(archive, 91))!.Key);
            Assert.True((await restoredCache.ReadSummariesAsync(inbox, 10)).Single(row => row.Key == second.Key).IsStarred);
            var search = await restoredCache.SearchHeadersAsync(new(account.Id, "retained fixture phrase")
            { Field = MailHeaderSearchField.IndexedRetainedBody });
            Assert.Equal(destination, Assert.Single(search.Messages).Key);
        }
        Assert.NotNull(await cache.ReadBodyAsync(inbox, 1));
        Assert.Equal(3, await storage.GetPendingRecoveryCountAsync());
        await Assert.ThrowsAsync<IOException>(() => storage.RestoreBackupAsync(backup, restoredPath));

        await using (var stream = File.Open(Path.Combine(backup, Path.GetFileName(profile.CachePath)), FileMode.Append))
            stream.WriteByte(0x5a);
        await Assert.ThrowsAsync<InvalidDataException>(() => storage.RestoreBackupAsync(backup, directory.File("corrupt")));
        Assert.False(Directory.Exists(directory.File("corrupt")));
        Assert.Empty(Directory.GetDirectories(directory.Root, ".mail-pending-*"));
    }

    [Fact]
    public async Task ScopedCleanupKeepsItsVerifiedBackupAndCanRetryAfterCancellation()
    {
        using var directory = new TestDirectory();
        using var profile = MailProfile.Open(directory.File("source"), MailCacheBackend.BroilerData);
        var storage = new ProfileStorageService(profile);
        var cache = (BroilerDataMailCache)profile.OpenCache();
        var account = TestDirectory.Profile();
        await new JsonAccountCollectionStore(profile.DirectoryPath).SaveAndSelectAsync(account);
        var current = new MailboxKey(account.Id, "INBOX", 7);
        var orphan = new MailboxKey(AccountId.New(), "INBOX", 7);
        foreach (var box in new[] { current, orphan })
        {
            var row = Row(box, 1);
            await cache.ApplyMailboxSnapshotAsync(new(box, [row], DateTimeOffset.UtcNow));
            await cache.SaveBodyAsync(box, new(row.Key, box.AccountId.ToString()));
        }
        await storage.RebuildSearchIndexAsync();
        Assert.Equal(orphan.AccountId, Assert.Single((await storage.FindOrphanDownloadedMailAsync()).Accounts).AccountId);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            storage.ClearOrphanDownloadedMailAsync(current.AccountId, directory.File("configured")));
        using var cancel = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            storage.ClearOrphanDownloadedMailAsync(orphan.AccountId, directory.File("cancelled"), _ => cancel.Cancel(), cancel.Token));
        Assert.NotNull(await cache.ReadBodyAsync(orphan, 1));
        Assert.True(File.Exists(directory.File(Path.Combine("cancelled", "backup.json"))));
        var cleaned = await storage.ClearOrphanDownloadedMailAsync(orphan.AccountId, directory.File("recovery"));
        Assert.Null(await cache.ReadMailboxCheckpointAsync(orphan.AccountId, orphan.MailboxId));
        Assert.NotNull(await cache.ReadMailboxCheckpointAsync(current.AccountId, current.MailboxId));
        Assert.NotNull(await cache.ReadBodyAsync(current, 1));
        Assert.Null(await cache.ReadBodyAsync(orphan, 1));
        Assert.Empty((await storage.FindOrphanDownloadedMailAsync()).Accounts);
        Assert.Equal(1, (await storage.GetSearchIndexInfoAsync()).Documents);
        using var restored = MailProfile.Open(await storage.RestoreBackupAsync(cleaned.BackupDirectory, directory.File("restore")));
        Assert.NotNull(await restored.OpenCache().ReadBodyAsync(orphan, 1));
    }

    [Fact]
    public async Task ProfileNearItsQuotaRejectsTheNextBodyAndRestoresCommittedData()
    {
        using var directory = new TestDirectory();
        string source = directory.File("source");
        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        const long quota = 256 * 1024;
        string backup;
        using (var profile = MailProfile.Open(source, MailCacheBackend.BroilerData))
        {
            var storage = new ProfileStorageService(profile);
            var cache = profile.OpenCache();
            await storage.SetPolicyAsync(new(quota, OfflineDownloadPolicy.HeadersOnly));
            var rows = new[] { Row(mailbox, 1), Row(mailbox, 2), Row(mailbox, 3) };
            await cache.SaveSummariesAsync(mailbox, rows, DateTimeOffset.UtcNow);
            foreach (var row in rows.Take(2))
                await cache.SaveBodyAsync(mailbox, new(row.Key, "saved", new string('a', 118_000)));
            await Assert.ThrowsAsync<IOException>(() =>
                cache.SaveBodyAsync(mailbox, new(rows[2].Key, "over quota", new string('b', 60_000))));
            var info = await storage.GetInfoAsync();
            Assert.InRange(info.DatabaseBytes, quota * 9 / 10, quota);
            Assert.Equal(2, info.DownloadedBodyCount);
            backup = await storage.CreateBackupAsync(directory.File("backup"));
        }
        using var reopened = MailProfile.Open(source);
        Assert.Equal(quota, reopened.Manifest.CacheMaximumBytes);
        var reopenStorage = new ProfileStorageService(reopened);
        Assert.Equal("saved", (await reopened.OpenCache().ReadBodyAsync(mailbox, 1))!.PlainText);
        using var restored = MailProfile.Open(await reopenStorage.RestoreBackupAsync(backup, directory.File("restored")));
        Assert.Null(await restored.OpenCache().ReadBodyAsync(mailbox, 3));
        Assert.Equal(118_000, (await restored.OpenCache().ReadBodyAsync(mailbox, 2))!.HtmlText!.Length);
    }

    [Fact]
    public async Task InterruptedFreshPublicationResumesTheSameProfileAndRefusesAMissingPublishedCache()
    {
        using var directory = new TestDirectory();
        Guid id;
        string cachePath;
        using (var profile = MailProfile.Open(directory.Root, MailCacheBackend.BroilerData))
        {
            id = profile.Manifest.ProfileId;
            cachePath = profile.CachePath;
        }
        File.Move(directory.File("profile.json"), directory.File(".profile-initializing.json"));
        using (var resumed = MailProfile.Open(directory.Root))
        {
            Assert.Equal(id, resumed.Manifest.ProfileId);
            Assert.Equal(MailCacheBackend.BroilerData, resumed.CacheBackend);
            Assert.Empty(await resumed.OpenCache().ReadSummariesAsync(new(AccountId.New(), "INBOX", 7), 10));
        }
        File.Delete(cachePath);
        Assert.Throws<InvalidDataException>(() => MailProfile.Open(directory.Root));
        Assert.False(File.Exists(cachePath));
    }

#if !BROILER_MAIL_DATA_ONLY
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public async Task ConverterReadsLegacyVersionsAndPreservesTheSource(int version)
    {
        using var directory = new TestDirectory();
        string source = directory.File("legacy");
        var account = TestDirectory.Profile();
        var old = new MailboxKey(account.Id, "INBOX", 7);
        var current = new MailboxKey(account.Id, "INBOX", 8);
        Guid profileId;
        string legacyDatabase;
        byte[] sourceBytes = "Subject: Saved original\r\n\r\nExact bytes"u8.ToArray();
        using (var profile = MailProfile.Open(source))
        {
            profileId = profile.Manifest.ProfileId;
            legacyDatabase = profile.CachePath;
            var cache = (SqliteMailCache)profile.OpenCache();
            var storage = new ProfileStorageService(profile, cache);
            await new JsonAccountStore(profile.AccountsPath).SaveAsync(account);
            await cache.SaveSummariesAsync(old, [Row(old, 1)], DateTimeOffset.UtcNow.AddDays(-1));
            await cache.SaveBodyAsync(old, new(Row(old, 1).Key, "older epoch"));
            await cache.ApplyMailboxSnapshotAsync(new(current, [Row(current, 1) with { IsStarred = true }], DateTimeOffset.UtcNow));
            await cache.SaveBodyAsync(current, new(Row(current, 1).Key, "current epoch")
            {
                EmbeddedImages = new Dictionary<string, MailEmbeddedImage> { ["inline"] = new("inline", "image/png", [1, 2, 3]) },
                Attachments = version == 6 ? [new(2, "attached.pdf", "application/pdf", 100)] : null
            });
            await storage.SetPolicyAsync(new(16 * 1024 * 1024, OfflineDownloadPolicy.HeadersOnly));
            await new CacheRecoveryJournal(profile.CachePath + ".recovery.json").RecordFlagAsync(Row(current, 1).Key, "seen", true);
            if (version == 6)
                await new FileMessageSourceExports(source).SaveAsync(new(Row(current, 1).Key, sourceBytes));
            if (version < CacheSchemaFixture.CurrentVersion) CacheSchemaFixture.DowngradeTo(profile.CachePath, version);
        }
        byte[] before = SHA256.HashData(File.ReadAllBytes(legacyDatabase));
        var result = await LegacyProfileConverter.ConvertAsync(source, directory.File("converted"));
        Assert.Equal(before, SHA256.HashData(File.ReadAllBytes(legacyDatabase)));
        Assert.Equal((2L, 2L, 1L, version >= 5 ? 1L : 0L), (result.Headers, result.Bodies, result.Mailboxes, result.Checkpoints));
        using var converted = MailProfile.Open(result.Directory);
        Assert.Equal(profileId, converted.Manifest.ProfileId);
        Assert.Equal(MailCacheBackend.BroilerData, converted.CacheBackend);
        Assert.Equal(OfflineDownloadPolicy.HeadersOnly, converted.Manifest.DownloadPolicy);
        Assert.False(File.Exists(Path.Combine(result.Directory, MailProfile.SqliteCacheName)));
        var data = (BroilerDataMailCache)converted.OpenCache();
        Assert.Equal(current, (await data.GetLatestMailboxAsync(account.Id, "INBOX"))!.Key);
        Assert.Equal("older epoch", (await data.ReadBodyAsync(old, 1))!.PlainText);
        Assert.Equal(new byte[] { 1, 2, 3 }, (await data.ReadBodyAsync(current, 1))!.EmbeddedImages["inline"].Data);
        var saved = Assert.Single(await data.ReadSummariesAsync(current, 1));
        Assert.Equal(version >= 2, saved.IsStarred);
        Assert.Equal(version == 6, saved.HasAttachments);
        if (version == 6)
        {
            var exports = new FileMessageSourceExports(result.Directory);
            var original = Assert.Single(await exports.ListSavedExportsAsync(saved.Key));
            Assert.Equal(sourceBytes, (await exports.ReadVerifiedAsync(original.Export)).Bytes);
        }
        Assert.Equal(new MailCacheRecoveryReport(1, 0), await data.RepairAsync());
        Assert.True(Assert.Single(await data.ReadSummariesAsync(current, 1)).IsRead);
    }

    [Fact]
    public async Task VerifiedLegacyBackupCanConvertAfterCancellationAndCannotOverwrite()
    {
        using var directory = new TestDirectory();
        string backup;
        var mailbox = new MailboxKey(AccountId.New(), "Archive", 12);
        using (var profile = MailProfile.Open(directory.File("legacy")))
        {
            await profile.OpenCache().SaveSummariesAsync(mailbox, [Row(mailbox, 1)], DateTimeOffset.UtcNow);
            backup = await new ProfileStorageService(profile).CreateBackupAsync(directory.File("backup"));
        }
        string destination = directory.File("converted");
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LegacyProfileConverter.ConvertAsync(backup, destination, true, stop.Token));
        Assert.False(Directory.Exists(destination));
        Assert.Empty(Directory.GetDirectories(directory.Root, ".mail-pending-*"));
        await LegacyProfileConverter.ConvertAsync(backup, destination, true);
        await Assert.ThrowsAsync<IOException>(() => LegacyProfileConverter.ConvertAsync(backup, destination, true));

        await File.AppendAllTextAsync(Path.Combine(backup, "profile.json"), " ");
        await Assert.ThrowsAsync<InvalidDataException>(() => LegacyProfileConverter.ConvertAsync(backup, directory.File("invalid"), true));
        Assert.False(Directory.Exists(directory.File("invalid")));
        Assert.Empty(Directory.GetDirectories(directory.Root, ".mail-pending-*"));
    }
#endif

    private static MailMessageSummary Row(MailboxKey box, uint uid) => new()
    {
        Key = new(box.AccountId, box.MailboxId, box.UidValidity, uid), Sender = "sender@example.test", Subject = "Saved fixture"
    };
}
