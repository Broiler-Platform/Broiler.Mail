using System;
using System.Diagnostics;
using System.IO;
using Broiler.Mail.Application;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Mail;
using Broiler.Mail.Infrastructure.Mime;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.Mail.Linux.Services;

namespace Broiler.Mail.Linux;

/// <summary>Composes the Linux desktop mail application and profile services.</summary>
internal static class CompositionRoot
{
    public static string DefaultDataDirectory => LinuxMailPaths.ResolveDataDirectory();

    public static MailApplication CreateApplication(string? dataDirectory = null, ICredentialStore? credentialStore = null)
    {
        dataDirectory = string.IsNullOrWhiteSpace(dataDirectory)
            ? DefaultDataDirectory
            : Path.GetFullPath(dataDirectory);

        LinuxMailPaths.EnsurePrivateDirectory(dataDirectory);
        var profile = MailProfile.Open(dataDirectory, MailCacheFactory.ResolveBackendFromEnvironment());
        var credentials = credentialStore ?? new LinuxCredentialStore();
        try
        {
            var cache = profile.OpenCache();
            ((IMailCacheRecovery)cache).RepairAsync().GetAwaiter().GetResult();
            var accounts = new JsonAccountCollectionStore(profile.DirectoryPath);
            var storage = new ProfileStorageService(profile, cache);
            var receiver = new ImapMailReceiver(credentials, new MutationIntentJournal(profile.CachePath));
            var sourceExports = new FileMessageSourceExports(profile.DirectoryPath, storage);
            return new MailApplication(
                accounts,
                new JsonSettingsStore(profile.SettingsPath),
                receiver,
                new SmtpMailSender(credentials),
                credentials,
                new JsonDraftStore(profile.DraftsPath),
                new ImapSentCopyWriter(credentials),
                new SmtpConnectionTester(credentials),
                cache,
                profile,
                storage,
                OpenProfile,
                new AccountRemovalService(accounts, storage, credentials),
                new JsonRecipientBook(Path.Combine(profile.DirectoryPath, "recipients.json")),
                new JsonOfflineFolderStore(Path.Combine(profile.DirectoryPath, "offline-folders.json")),
                new JsonAccountNavigationStore(Path.Combine(profile.DirectoryPath, "account-navigation.json")),
                sourceExports,
                new MessageAttachmentReader(receiver, receiver, sourceExports, sourceExports));
        }
        catch
        {
            profile.Dispose();
            throw;
        }
    }

    private static void OpenProfile(string directory)
    {
        string? processPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(processPath))
            processPath = Path.Combine(AppContext.BaseDirectory, "Broiler.Mail.Linux");

        var start = new ProcessStartInfo(processPath) { UseShellExecute = false };
        start.ArgumentList.Add("--data-directory");
        start.ArgumentList.Add(directory);
        using var process = Process.Start(start) ?? throw new IOException("A new Mail window could not be started.");
    }
}
