using Broiler.Mail.Application;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Mail;
using Broiler.Mail.Infrastructure.Mime;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Android;

internal static class CompositionRoot
{
    public static async Task<MailApplication> OpenAsync(string directory, ICredentialStore credentials)
    {
        var profile = MailProfile.Open(directory);
        try
        {
            var cache = profile.OpenCache();
            await ((IMailCacheRecovery)cache).RepairAsync().ConfigureAwait(false);
            var accounts = new JsonAccountCollectionStore(profile.DirectoryPath);
            var storage = new ProfileStorageService(profile, cache);
            var receiver = new ImapMailReceiver(credentials, new MutationIntentJournal(profile.CachePath));
            var exports = new FileMessageSourceExports(profile.DirectoryPath, storage);
            var application = new MailApplication(
                accounts, new JsonSettingsStore(profile.SettingsPath),
                receiver, new SmtpMailSender(credentials), credentials,
                new JsonDraftStore(profile.DraftsPath),
                new ImapSentCopyWriter(credentials), new SmtpConnectionTester(credentials),
                cache: cache, profileLifetime: profile, storage: storage,
                accountRemoval: new AccountRemovalService(accounts, storage, credentials),
                recipientBook: new JsonRecipientBook(Path.Combine(profile.DirectoryPath, "recipients.json")),
                offlineFolders: new JsonOfflineFolderStore(Path.Combine(profile.DirectoryPath, "offline-folders.json")),
                navigation: new JsonAccountNavigationStore(Path.Combine(profile.DirectoryPath, "account-navigation.json")),
                sourceExports: exports,
                attachmentReader: new MessageAttachmentReader(receiver, receiver, exports, exports));
            await application.InitializeAsync().ConfigureAwait(false);
            return application;
        }
        catch
        {
            profile.Dispose();
            throw;
        }
    }
}
