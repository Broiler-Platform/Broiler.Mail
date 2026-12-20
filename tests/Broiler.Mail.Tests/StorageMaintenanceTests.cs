// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Settings;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Tests;

public sealed class StorageMaintenanceTests
{
    [Fact]
    public async Task BackupCleanupOnlyDeletesTheSelectedManagedBackup()
    {
        using var directory = new TestDirectory();
        using var profile = MailProfile.Open(directory.File("profile"));
        var service = new ProfileStorageService(profile);
        string root = Path.Combine(profile.DirectoryPath, "backups");
        string one = await service.CreateBackupAsync(Path.Combine(root, "first"));
        string two = await service.CreateBackupAsync(Path.Combine(root, "second"));
        string external = await service.CreateBackupAsync(directory.File("external"));
        string exported = Path.Combine(two, "user-export.eml");
        File.WriteAllText(exported, "fixture export");
        var selected = Assert.Single(await service.ListBackupsAsync());
        Assert.Equal("first", selected.Name);

        await Assert.ThrowsAsync<ArgumentException>(() => service.DeleteBackupAsync(selected with { Name = "../external" }));
        await service.DeleteBackupAsync(selected);
        Assert.False(Directory.Exists(one));
        Assert.True(File.Exists(exported));
        Assert.True(Directory.Exists(external));
        Assert.Empty(await service.ListBackupsAsync());
    }

    [Fact]
    public async Task EmergencyReplacementReclaimsCacheAndPreservesConfigurationAndDrafts()
    {
        using var directory = new TestDirectory();
        string path = directory.File("profile");
        var account = TestDirectory.Profile();
        var key = new MailMessageKey(account.Id, "INBOX", 7, 1);
        var mailbox = new MailboxKey(account.Id, "INBOX", 7);
        using (var profile = MailProfile.Open(path))
        {
            var cache = profile.OpenCache();
            var service = new ProfileStorageService(profile, cache);
            await new JsonAccountStore(profile.AccountsPath).SaveAsync(account);
            await new JsonSettingsStore(profile.SettingsPath).SaveAsync(new ApplicationSettings());
            var draftStore = new JsonDraftStore(profile.DraftsPath);
            var composer = new ComposerViewModel(draftStore);
            composer.SetAccount(account);
            Assert.True(composer.StartNew());
            composer.Edit("fixture@example.test", "", "", "Retained draft", "Retained body");
            Assert.True(await composer.SaveAsync());
            var protectedPaths = new[] { profile.AccountsPath, profile.SettingsPath, profile.DraftsPath };
            var protectedBytes = protectedPaths.Select(File.ReadAllBytes).ToArray();
            await cache.SaveSummariesAsync(mailbox, [new() { Key = key, Subject = "Saved", Sender = "fixture@example.test" }], DateTimeOffset.UtcNow);
            await cache.SaveBodyAsync(mailbox, new(key, new string('x', 30_000)));
            var prior = await service.GetInfoAsync();
            Assert.True(File.Exists(profile.CachePath + ".empty"));
            await service.ClearCacheWithoutBackupAsync();
            var after = await service.GetInfoAsync();
            Assert.Equal(0, after.HeaderCount);
            Assert.True(after.DatabaseBytes < prior.DatabaseBytes);
            for (int n = 0; n < protectedPaths.Length; n++) Assert.Equal(protectedBytes[n], File.ReadAllBytes(protectedPaths[n]));
            Assert.Null(await cache.ReadBodyAsync(mailbox, 1));
            Assert.Empty(await service.ListBackupsAsync());
        }
        using var reopened = MailProfile.Open(path);
        Assert.Empty(await reopened.OpenCache().ReadSummariesAsync(mailbox, 10));
    }

    [Fact]
    public async Task AccountRecoveryGuardsMutationsAndCleanupOnlyForTheOwningAccount()
    {
        using var directory = new TestDirectory();
        using var profile = MailProfile.Open(directory.File("profile"));
        var cache = (BroilerDataMailCache)profile.OpenCache();
        var service = new ProfileStorageService(profile, cache);
        var one = TestDirectory.Profile();
        var two = TestDirectory.Profile();
        var keyA = new MailMessageKey(one.Id, "INBOX", 7, 1);
        var keyB = new MailMessageKey(two.Id, "INBOX", 7, 1);
        var journal = new MutationIntentJournal(profile.CachePath);
        var a = await journal.BeginAsync(keyA, "Archive", guardAccount: true);
        await cache.GetPendingRecoveryCountAsync();
        Assert.Equal(1, cache.GetPendingRecoveryCount(one.Id));
        Assert.Equal(0, cache.GetPendingRecoveryCount(two.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => journal.BeginAsync(keyA with { Uid = 2 }, null, guardAccount: true));
        var b = await journal.BeginAsync(keyB, null, guardAccount: true);
        await journal.CompleteAsync(b);
        await service.ClearAccountDownloadedMailAsync(two.Id, directory.File("backup-B"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ClearAccountDownloadedMailAsync(one.Id, directory.File("backup-A")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ClearCacheWithoutBackupAsync());
        Assert.Equal(a, Assert.Single(await journal.ReadAsync()).Id);
    }

    [Fact]
    public void DiskFullClassificationUsesThePlatformErrorCode()
    {
        int diskFull = OperatingSystem.IsWindows() ? unchecked((int)0x80070070) : 28;
        Assert.True(ProfileStorageService.IsDiskFull(new IOException("fixture disk full", diskFull)));
        Assert.False(ProfileStorageService.IsDiskFull(new IOException("fixture I/O failure")));
    }
}
