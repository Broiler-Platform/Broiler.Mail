using System.Collections.Concurrent;
using System.Security.Cryptography;
using Broiler.Mail.Application;
using Broiler.Mail.Application.Persistence;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Settings;

namespace Broiler.Mail.WebAssembly;

// The browser target composes only these in-memory services and Mail's in-memory draft store.
internal sealed class FixtureMailbox(bool simulateSubmission, bool accountSetup, bool offlineSync, bool storageMaintenance, bool batchTriage) : IAccountStore, ISettingsStore, ICredentialStore, IMailFolderReceiver, IMailSender, IMailCache, IMailFolderCache, IMessageSourceExports, IAccountSourceExportCatalog, IVerifiedMessageSourceExports, IRecipientBook, IOutgoingConnectionTester, IOfflineFolderStore,
    IMailReadStateWriter, IMailReadStateCache, IMailStarStateWriter, IMailStarStateCache, IMailMover, IMailMoveCache, IMailPermanentDeleter, IMailDeleteCache
{
    private const string Unavailable = "This fixture uses synthetic messages and cannot connect to a mail server.";
    private static readonly AccountProfile Account = new()
    {
        Id = new AccountId(new Guid("23027def-0e61-4d4e-9dc8-7b6e57150673")),
        DisplayName = "Demo Reader",
        EmailAddress = "reader@example.test",
        IncomingServer = new MailServerSettings { Host = "imap.example.test", Port = 993, UserName = "reader" },
    };

    internal static readonly DateTimeOffset FixtureDate = new(2026, 12, 15, 11, 0, 0, TimeSpan.Zero);
    private static MailMessageKey MessageKey(uint uid, string folder = "INBOX") => new(Account.Id, folder, 1, uid);

    private static readonly MailFolder[] Folders =
    [
        new("INBOX", "/", true, []),
        new("Sent", "/", true, ["\\Sent"]),
        new("Archive", "/", true, ["\\Archive"]),
        new("Trash", "/", true, ["\\Trash"]),
        new("Projects", "/", false, ["\\Noselect"]),
        new("Projects/Studio", "/", true, []),
    ];
    private static readonly (MailMessageSummary Summary, MailMessageBody Body)[] Messages =
    [
        Message(MessageKey(4), "Mira Klein", "mira@example.test", "December design review",
            """
            The review starts at eleven. Bring one idea for a calmer inbox.

            I’d like to start with the reading pane. A clear subject, a recognizable sender, and enough room between lines should make a long message easier to scan.

            After that, let’s try the same note in a narrow window and in dark mode. We can compare how easily we find the message, read it, and start a reply.

            See you at the review,
            Mira
            """, FixtureDate),
        Message(MessageKey(3), "Broiler Team", "team@example.test", "Welcome to Broiler Mail",
            "This is a synthetic mailbox. Replies stay in this browser session.", FixtureDate.AddMinutes(-30)),
        Message(MessageKey(2), "Studio North", "studio@example.test", "Friday workshop",
            "Bring one screen you’d like to improve. We’ll cover spacing, typography, and accessible interactions.",
            FixtureDate.AddDays(-1), isRead: true),
        Message(MessageKey(1), "Alex Weber", "alex@example.test", "Thanks for the update",
            "The latest draft looks good. Let’s share it at the next review.", FixtureDate.AddDays(-1).AddHours(-1), isRead: true),
        Message(MessageKey(6, "Projects/Studio"), "Studio North", "studio@example.test", "Studio reading notes",
            "The archived reference is available from the saved copy.", FixtureDate.AddDays(-2), isRead: true),
        Message(MessageKey(5, "Archive"), "Mira Klein", "mira@example.test", "November review notes",
            "Saved for the next design review.", FixtureDate.AddDays(-7), isRead: true),
    ];

    private static readonly (MailMessageSummary Summary, MailMessageBody Body) NewSyncMessage = Message(
        MessageKey(7), "Mira Klein", "mira@example.test", "Field notes for offline reading",
        "This field report was downloaded by offline folder sync. The original route notes are available without a connection.",
        FixtureDate.AddMinutes(10));

    private readonly ConcurrentDictionary<MailMessageKey, (MailMessageSummary Summary, MailMessageBody Body)> _triageRows =
        new(Messages.ToDictionary(row => row.Summary.Key));
    private readonly ConcurrentDictionary<MailMessageKey, MailMessageSummary> _syncHeaders = new();
    private readonly ConcurrentDictionary<MailMessageKey, MailMessageBody> _syncBodies = new();
    private IReadOnlyList<string> _offlineFolders = ["INBOX", "Projects/Studio"];

    Task<IReadOnlyList<string>> IOfflineFolderStore.LoadAsync(AccountId account, CancellationToken token) =>
        Task.FromResult(account == Account.Id ? _offlineFolders : []);

    Task IOfflineFolderStore.SaveAsync(AccountId account, IReadOnlyList<string> mailboxIds, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (account != Account.Id) throw new IOException(Unavailable);
        _offlineFolders = mailboxIds.ToArray();
        return Task.CompletedTask;
    }

    private bool _clearedForMaintenance;
    private AccountProfile? _setupProfile;
    private readonly HashSet<CredentialKey> _fixtureCredentials = [];
    private ApplicationSettings _settings = new();
    private readonly Dictionary<string, SavedRecipient> _contacts = new(StringComparer.OrdinalIgnoreCase);
    Task<IReadOnlyList<SavedRecipient>> IRecipientBook.LoadAsync(AccountId account, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<SavedRecipient>>(_contacts.Values.Where(row => row.AccountId == account)
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Address, StringComparer.OrdinalIgnoreCase).ToArray());
    }
    Task IRecipientBook.SaveAsync(SavedRecipient recipient, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var row = SavedRecipient.Create(recipient.AccountId, recipient.Address, recipient.Name);
        _contacts[$"{row.AccountId}:{row.Address}"] = row;
        return Task.CompletedTask;
    }
    Task IRecipientBook.RemoveAsync(AccountId account, string address, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        _contacts.Remove($"{account}:{address}");
        return Task.CompletedTask;
    }

    public int SimulatedSubmissions { get; private set; }

    private static readonly AccountProfile SubmissionAccount = Account with
    {
        SenderAliases = "reader-alias@example.test",
        SenderIdentities = [new() { Address = "reader-alias@example.test", DisplayName = "Demo Reader Alias", Signature = "Demo Reader Alias" }],
        OutgoingServer = new MailServerSettings { Host = "smtp.example.test", Port = 465, UserName = "reader" },
    };

    public MailApplication Create() =>
        new(this, this, this, this, this, drafts: new MemoryDraftStore(libraryEnabled: true), cache: this, recipientBook: this, sourceExports: this, storage: storageMaintenance ? new FixtureProfileStorage(() => _clearedForMaintenance = true) : null, offlineFolders: offlineSync ? this : null, outgoingTester: accountSetup ? this : null);

    private static (MailMessageSummary, MailMessageBody) Message(
        MailMessageKey key, string sender, string address, string subject, string text, DateTimeOffset date, bool isRead = false) =>
        (new MailMessageSummary { Key = key, Sender = $"{sender} <{address}>", Subject = subject, ReceivedAt = date, IsRead = isRead, IsBodyCached = true, Preview = MailMessagePreview.FromPlainText(text) },
         new MailMessageBody(key, text)
         {
             Composition = new MailCompositionSource
             {
                 Subject = subject,
                 From = [$"{sender} <{address}>"],
                 To = [Account.EmailAddress],
                 MessageId = $"message-{key.Uid}@example.test",
             },
         });

    public Task<MailInboxPage> GetInboxAsync(AccountProfile account, int maximumCount, MailInboxCursor? older = null,
        CancellationToken cancellationToken = default) => GetMailboxAsync(account, "INBOX", maximumCount, older, cancellationToken);

    public Task<IReadOnlyList<MailFolder>> GetFoldersAsync(AccountProfile account, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (account.Id != Account.Id) throw new MailConnectionException(Unavailable);
        return Task.FromResult<IReadOnlyList<MailFolder>>(Folders);
    }

    public async Task<MailInboxPage> GetMailboxAsync(AccountProfile account, string mailboxId, int maximumCount,
        MailInboxCursor? older = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (account.Id != Account.Id || !Folders.Any(folder => folder.MailboxId == mailboxId && folder.IsSelectable))
            throw new MailConnectionException(Unavailable);
        var rows = older is null ? ReadRows(mailboxId, maximumCount, null, server: true) : [];
        if (offlineSync) await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
        return new MailInboxPage(rows, null) { Mailbox = new(Account.Id, mailboxId, 1) };
    }

    private MailMessageSummary[] ReadRows(string mailbox, int capacity, uint? after, bool server = false)
    {
        IEnumerable<MailMessageSummary> rows = (batchTriage ? _triageRows.Values.AsEnumerable() : Messages).Select(row => row.Summary);
        if (_clearedForMaintenance && !server) return [];
        if (offlineSync)
        {
            rows = server
                ? rows.Append(NewSyncMessage.Summary).Select(row => row with { IsBodyCached = false, Preview = null })
                : rows.Where(row => row.Key.MailboxId != "Projects/Studio").Concat(_syncHeaders.Values).DistinctBy(row => row.Key)
                    .Select(row => _syncBodies.TryGetValue(row.Key, out var body)
                        ? row with { IsBodyCached = true, Preview = MailMessagePreview.FromPlainText(body.PlainText) }
                        : row);
        }
        return rows.Where(row => row.Key.MailboxId == mailbox && (after is null || row.Key.Uid < after))
            .OrderByDescending(row => row.Key.Uid).Take(capacity).ToArray();
    }

    public Task<CachedMailbox?> GetLatestMailboxAsync(AccountId account, string mailboxId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CachedMailbox?>(!_clearedForMaintenance && account == Account.Id && Folders.Any(folder => folder.MailboxId == mailboxId && folder.IsSelectable)
            && (!offlineSync || mailboxId != "Projects/Studio" || _syncHeaders.Keys.Any(key => key.MailboxId == mailboxId))
            ? new(new(account, mailboxId, 1), FixtureDate) : null);

    public Task<IReadOnlyList<MailMessageSummary>> ReadSummariesAsync(MailboxKey mailbox, int maximumCount, uint? afterUid = null,
        CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<MailMessageSummary>>(
            mailbox.AccountId == Account.Id && mailbox.UidValidity == 1 ? ReadRows(mailbox.MailboxId, maximumCount, afterUid) : []);

    public Task<MailMessageBody?> ReadBodyAsync(MailboxKey mailbox, uint uid, CancellationToken cancellationToken = default) =>
        Task.FromResult<MailMessageBody?>(_syncBodies.TryGetValue(new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid), out var saved)
            ? saved : batchTriage ? _triageRows.GetValueOrDefault(new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid)).Body : Array.Find(Messages, row => (!offlineSync || row.Summary.Key.MailboxId != "Projects/Studio")
                && row.Summary.Key.Uid == uid && mailbox.Contains(row.Summary.Key)).Body);

    public Task SaveSummariesAsync(MailboxKey mailbox, IReadOnlyList<MailMessageSummary> messages, DateTimeOffset receivedAt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (offlineSync)
            foreach (var row in messages) _syncHeaders[row.Key] = row;
        return Task.CompletedTask;
    }

    public Task SaveBodyAsync(MailboxKey mailbox, MailMessageBody body, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (offlineSync) _syncBodies[body.Key] = body;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> GetCachedMailboxIdsAsync(AccountId account, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(account == Account.Id ? Folders.Where(folder => folder.IsSelectable).Select(folder => folder.MailboxId).ToArray() : []);

    public Task<IReadOnlyList<MailFolder>?> ReadDiscoveredFoldersAsync(AccountId account, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MailFolder>?>(account == Account.Id ? Folders : null);

    private static readonly byte[] SavedOriginal = "From: Mira Klein <mira@example.test>\r\nSubject: November review notes\r\n\r\nSaved for the next design review.\r\n"u8.ToArray();
    private static readonly MessageSourceExport OriginalReceipt = new(MessageKey(5, "Archive"),
        "fixture-november-review.eml", SavedOriginal.Length, Convert.ToHexString(SHA256.HashData(SavedOriginal)));
    public string ExportDirectory => "fixture";
    public Task<MessageSourceExport> SaveAsync(MailMessageSource source, CancellationToken token = default) =>
        Task.FromException<MessageSourceExport>(new IOException(Unavailable));

    public Task<IReadOnlyList<SavedMessageSourceExport>> ListAccountExportsAsync(AccountId account, CancellationToken token = default) =>
        Task.FromResult<IReadOnlyList<SavedMessageSourceExport>>(account == Account.Id ? [new(OriginalReceipt, FixtureDate)] : []);

    public Task<MailMessageSource> ReadVerifiedAsync(MessageSourceExport export, CancellationToken token = default) =>
        export == OriginalReceipt ? Task.FromResult(new MailMessageSource(export.Key, SavedOriginal.ToArray()))
            : Task.FromException<MailMessageSource>(new IOException(Unavailable));

    public async Task<MailMessageBody> GetBodyAsync(AccountProfile account, MailMessageKey message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var body = offlineSync && NewSyncMessage.Summary.Key == message
            ? NewSyncMessage.Body : Array.Find(Messages, row => row.Summary.Key == message).Body;
        if (account.Id != Account.Id || body is null)
            throw new MailConnectionException("This message is outside the fixture mailbox.");
        if (offlineSync) await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        return body;
    }

    public async Task<ReadStateChangeResult> SetReadStateAsync(AccountProfile account, MailMessageKey key, bool isRead, CancellationToken cancellationToken = default)
    {
        await CheckBatchFixture(account, key, cancellationToken);
        // A simulated uncertain result after one confirmed row exercises the batch stop.
        return key.Uid == 3 && !isRead
            ? new(key, isRead, MailFlagChangeStatus.Unknown, "The fixture interrupted the read-state update. Refresh the folder.")
            : new(key, isRead, MailFlagChangeStatus.Confirmed, "Read state updated.");
    }

    public async Task<MailFlagChangeResult> SetStarStateAsync(AccountProfile account, MailMessageKey key, bool isStarred, CancellationToken cancellationToken = default)
    {
        await CheckBatchFixture(account, key, cancellationToken);
        return new(key, isStarred, MailFlagChangeStatus.Confirmed, "Star updated.");
    }

    public Task UpdateReadStateAsync(MailMessageKey key, bool isRead, CancellationToken cancellationToken = default) =>
        UpdateFixtureRow(key, row => row with { IsRead = isRead }, cancellationToken);
    public Task UpdateStarStateAsync(MailMessageKey key, bool isStarred, CancellationToken cancellationToken = default) =>
        UpdateFixtureRow(key, row => row with { IsStarred = isStarred }, cancellationToken);
    private Task UpdateFixtureRow(MailMessageKey key, Func<MailMessageSummary, MailMessageSummary> update, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var row = _triageRows[key];
        _triageRows[key] = (update(row.Summary), row.Body);
        return Task.CompletedTask;
    }

    public async Task<MailMoveResult> MoveAsync(AccountProfile account, MailMessageKey key, string destinationMailboxId, CancellationToken cancellationToken = default)
    {
        await CheckBatchFixture(account, key, cancellationToken);
        return new(key, destinationMailboxId, MailMoveStatus.Confirmed, key with { MailboxId = destinationMailboxId }, "Message moved.");
    }

    public Task ReconcileMoveAsync(MailMessageKey source, MailMessageKey destination, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_triageRows.TryRemove(source, out var row))
            _triageRows[destination] = (row.Summary with { Key = destination }, row.Body with { Key = destination });
        return Task.CompletedTask;
    }

    public async Task<MailDeleteResult> PermanentlyDeleteAsync(AccountProfile account, MailMessageKey key, CancellationToken cancellationToken = default)
    {
        await CheckBatchFixture(account, key, cancellationToken);
        return new(key, MailDeleteStatus.Confirmed, "Message deleted.");
    }

    public Task ReconcilePermanentDeleteAsync(MailMessageKey key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _triageRows.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    private async Task CheckBatchFixture(AccountProfile account, MailMessageKey key, CancellationToken token)
    {
        if (!batchTriage || account.Id != Account.Id || !_triageRows.ContainsKey(key))
            throw new MailConnectionException(Unavailable);
        await Task.Delay(TimeSpan.FromMilliseconds(450), token);
    }

    public Task<IReadOnlyList<AccountProfile>> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AccountProfile>>(accountSetup ? _setupProfile is { } saved ? [saved] : [] : [simulateSubmission ? SubmissionAccount : Account]);
    public Task SaveAsync(AccountProfile profile, CancellationToken cancellationToken = default)
    {
        if (!accountSetup) return Task.FromException(new IOException("The fixture account is read-only."));
        cancellationToken.ThrowIfCancellationRequested();
        _setupProfile = profile;
        return Task.CompletedTask;
    }
    public Task RemoveAsync(AccountId id, CancellationToken cancellationToken = default) =>
        Task.FromException(new IOException("The fixture account is read-only."));
    Task<ApplicationSettings> ISettingsStore.LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_settings);
    public Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default)
    {
        _settings = settings;
        return Task.CompletedTask;
    }

    public Task<string?> ReadAsync(CredentialKey key, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(_fixtureCredentials.Contains(key) ? "fixture" : null);
    public Task WriteAsync(CredentialKey key, string secret, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!accountSetup || secret.Length == 0 || _setupProfile is not { } profile ||
            key != CredentialKey.For(profile, MailProtocol.Imap) &&
                (profile.OutgoingServer is null || key != CredentialKey.For(profile, MailProtocol.Smtp)))
            return Task.FromException(new IOException(Unavailable));
        // Record only the presence of a credential. The browser fixture never retains the typed password.
        _fixtureCredentials.Add(key);
        return Task.CompletedTask;
    }
    public Task DeleteAsync(CredentialKey key, CancellationToken cancellationToken = default)
    {
        if (!accountSetup) return Task.FromException(new IOException(Unavailable));
        _fixtureCredentials.Remove(key);
        return Task.CompletedTask;
    }
    public Task TestConnectionAsync(AccountProfile account, CancellationToken cancellationToken = default) =>
        FixtureConnectionAsync(account, MailProtocol.Imap, cancellationToken);
    Task IOutgoingConnectionTester.TestConnectionAsync(AccountProfile account, CancellationToken cancellationToken) =>
        FixtureConnectionAsync(account, MailProtocol.Smtp, cancellationToken);

    private Task FixtureConnectionAsync(AccountProfile account, MailProtocol protocol, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return accountSetup && account == _setupProfile && _fixtureCredentials.Contains(CredentialKey.For(account, protocol))
            ? Task.CompletedTask : Task.FromException(new MailConnectionException(Unavailable, MailConnectionFailure.MissingPassword));
    }
    public bool IsAvailable => simulateSubmission;
    public Task<SendResult> SendAsync(AccountProfile account, MailDraft draft, CancellationToken cancellationToken = default)
    {
        if (!simulateSubmission || account.Id != Account.Id || draft.AccountId != Account.Id ||
            !SubmissionAccount.HasSenderAddress(draft.FromAddress) || !draft.To.SequenceEqual([Account.EmailAddress]) ||
            draft.Cc.Count != 0 || draft.Bcc.Count != 0)
            return Task.FromResult(new SendResult(SubmissionStatus.Rejected, Unavailable));
        cancellationToken.ThrowIfCancellationRequested();
        SimulatedSubmissions++;
        return Task.FromResult(new SendResult(SubmissionStatus.Accepted, "Fixture submission recorded in memory."));
    }
}
