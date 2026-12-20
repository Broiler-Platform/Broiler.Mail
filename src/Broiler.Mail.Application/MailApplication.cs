// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        3/9
// Exempt:           18
// Human-reviewed:   0/9
// IP risk:          Low
// Security risk:    High
// Criteria:         3/2
// Resource impact:  4/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Settings;
using Broiler.UI;
using Broiler.UI.Standard;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Application.Persistence;
using Broiler.Mail.Application.Preview;
using System.Text;

namespace Broiler.Mail.Application;

/// <summary>Application composition without native platform or protocol-library dependencies.</summary>
// Hairs-AI:           Origin=AI; Spec=ADR-0001; IP=Low; Security=High; Resources=4; Fingerprint=3E6BDE
// Hairs-Falsified-If: an unreadable drafts.json leaves DraftLoadError null, so the composer autosaves over the file
// Hairs-Human:        PENDING
public sealed class MailApplication(
    IAccountStore accounts, ISettingsStore settings, IMailReceiver receiver, IMailSender sender, ICredentialStore credentials, IDraftStore? drafts = null, ISentCopyWriter? sentCopies = null,
    IOutgoingConnectionTester? outgoingTester = null, IMailCache? cache = null, IDisposable? profileLifetime = null,
    IProfileStorage? storage = null, Action<string>? openProfile = null, IAccountRemovalService? accountRemoval = null, IRecipientBook? recipientBook = null, IOfflineFolderStore? offlineFolders = null, IAccountNavigationStore? navigation = null, IMessageSourceExports? sourceExports = null,
    IMessageAttachmentReader? attachmentReader = null) : IDisposable
{
    private readonly List<AccountReceiveQueueViewModel> _receiveQueues = [];
    public IAccountStore Accounts { get; } = accounts is CoordinatedAccountCollectionStore coordinated ? coordinated : accounts is IAccountCollectionStore collection ? new CoordinatedAccountCollectionStore(collection) : accounts ?? throw new ArgumentNullException(nameof(accounts));
    public ISettingsStore Settings { get; } = settings ?? throw new ArgumentNullException(nameof(settings));
    public IMailReceiver Receiver { get; } = receiver ?? throw new ArgumentNullException(nameof(receiver));
    public IMailSender Sender { get; } = sender ?? throw new ArgumentNullException(nameof(sender));
    public ICredentialStore Credentials { get; } = credentials ?? throw new ArgumentNullException(nameof(credentials));
    public IDraftStore Drafts { get; } = drafts ?? new MemoryDraftStore();
    public ISentCopyWriter? SentCopies { get; } = sentCopies;
    /// <summary>The non-sending SMTP sign-in test; without it the Account tab offers no SMTP test.</summary>
    public IOutgoingConnectionTester? OutgoingTester { get; } = outgoingTester;
    public IMailCache? Cache { get; } = cache;
    /// <summary>Reads attachments for interactive saves and forwards; null leaves both unavailable.</summary>
    public IMessageAttachmentReader? AttachmentReader { get; } = attachmentReader;
    public DraftStoreState LoadedDraft { get; private set; } = new(0, null);
    public string? DraftLoadError { get; private set; }

    public AccountProfile? LoadedAccount { get; private set; }
    public AccountCollectionState LoadedAccountCollection { get; private set; } = new([], null);
    public ApplicationSettings LoadedSettings { get; private set; } = new();
    public string? AccountLoadError { get; private set; }
    public string? SettingsLoadError { get; private set; }

    // Hairs-AI:           Origin=AI; Spec=ADR-0001; IP=Low; Security=High; Resources=4; Fingerprint=E3D0F2
    // Hairs-Falsified-If: an unreadable drafts.json leaves DraftLoadError null, so the composer autosaves over the file
    // Hairs-Human:        PENDING
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            LoadedDraft = await Drafts.LoadAsync(cancellationToken).ConfigureAwait(false);
            DraftLoadError = null;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            DraftLoadError = "The saved draft could not be loaded. Draft creation and saving are disabled; restore or repair drafts.json before restarting.";
        }
        try
        {
            if (Accounts is IAccountCollectionStore collection)
            {
                LoadedAccountCollection = await collection.LoadStateAsync(cancellationToken).ConfigureAwait(false);
                LoadedAccount = LoadedAccountCollection.Accounts.SingleOrDefault(profile => profile.Id == LoadedAccountCollection.SelectedAccountId);
            }
            else
            {
                var profiles = await Accounts.LoadAsync(cancellationToken).ConfigureAwait(false);
                if (profiles.Count > 1) throw new InvalidDataException("This account store supports only one active profile.");
                LoadedAccount = profiles.SingleOrDefault();
            }
            AccountLoadError = null;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            AccountLoadError = $"Account data could not be loaded: {error.Message} Saving is disabled to protect the file.";
        }

        try
        {
            LoadedSettings = await Settings.LoadAsync(cancellationToken).ConfigureAwait(false);
            SettingsLoadError = null;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            SettingsLoadError = $"Settings could not be loaded: {error.Message} Saving is disabled to protect the file.";
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=6F9E7B
    // Hairs-Falsified-If: a draft or account load error recorded by InitializeAsync is not passed to its view model, so saving is enabled over the unreadable file
    // Hairs-Human:        PENDING
    public MailShellView CreateShell(IUiDispatcher? dispatcher = null, IInlineHtmlPreviewHost? htmlPreview = null)
        => new(CreateViewModel(dispatcher), htmlPreview);

    /// <summary>Create state independently of views, allowing deterministic in-memory fixtures to be prepared before layout.</summary>
    public MailShellViewModel CreateViewModel(IUiDispatcher? dispatcher = null)
    {
        dispatcher ??= new ImmediateUiDispatcher();
        var model = new MailShellViewModel(
            new AccountProfileViewModel(Accounts is CoordinatedAccountCollectionStore collection ? new SelectedAccountEditorStore(collection) : Accounts, Credentials, Receiver, dispatcher, LoadedAccount, AccountLoadError, OutgoingTester),
            new SettingsViewModel(Settings, dispatcher, LoadedSettings, SettingsLoadError,
                storage is null ? null : new ProfileStorageViewModel(storage, dispatcher, openProfile)),
            new InboxViewModel(Receiver, dispatcher, Cache, storage?.Policy.Downloads ?? OfflineDownloadPolicy.OnDemand, offlineFolders, navigation, sourceExports) { AttachmentReader = AttachmentReader },
            new ComposerViewModel(Drafts, LoadedDraft, dispatcher, Sender, DraftLoadError, SentCopies, recipientBook) { AttachmentReader = AttachmentReader },
            recipientBook, dispatcher);
        if (Accounts is CoordinatedAccountCollectionStore accountsCollection)
        {
            model.ConfigureAccounts(accountsCollection, LoadedAccountCollection, dispatcher, AccountLoadError, accountRemoval, storage as IAccountDownloadedMailStorage);
            if (model.AccountReceives is {} queue) _receiveQueues.Add(queue);
        }
        return model;
    }

    private sealed class SelectedAccountEditorStore(IAccountCollectionStore collection) : IAccountStore
    {
        public Task<IReadOnlyList<AccountProfile>> LoadAsync(CancellationToken token = default) => collection.LoadAsync(token);
        public Task SaveAsync(AccountProfile profile, CancellationToken token = default) => collection.SaveAndSelectAsync(profile, token);
        public Task RemoveAsync(AccountId id, CancellationToken token = default) => collection.RemoveAsync(id, token);
    }

    public void Dispose() { foreach (var queue in _receiveQueues) queue.Dispose(); profileLifetime?.Dispose(); }
}
