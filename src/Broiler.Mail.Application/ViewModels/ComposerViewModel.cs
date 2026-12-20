// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   52
// Annotated:        30/52
// Exempt:           36
// Human-reviewed:   0/52
// IP risk:          Low
// Security risk:    High
// Criteria:         27/7
// Resource impact:  7/10 max
// Unverified:       52
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.UI.Forms;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Application.Persistence;
using Broiler.UI;
using Broiler.UI.Standard;

namespace Broiler.Mail.Application.ViewModels;

/// <summary>One recoverable composition with serialized autosave and explicit submission outcomes.</summary>
// Hairs-AI:           Origin=AI; Spec=ADR-0004; IP=Low; Security=High; Resources=7; Fingerprint=57C6F9
// Hairs-Falsified-If: a draft whose submission ended Accepted or Unknown is handed to the sender a second time
// Hairs-Human:        PENDING
public sealed partial class ComposerViewModel : IDisposable
{
    private AccountProfile? _account;
    private string? _selectedSender;
    private bool _senderWasExplicit;
    private MailDraft? _seed;
    private DraftJournal _journal;
    private readonly IDraftStore _draftStore;
    private readonly IUiDispatcher _dispatcher;
    private readonly IMailSender? _sender;
    private readonly ISentCopyWriter? _sentCopies;
    private readonly string? _loadError;
    private bool _disposed;
    private bool _closing;
    private bool _profileStorageBusy;
    private bool _accountDialogOpen;
    private bool _closingWindow;
    public string? EditingPausedReason => _closingWindow ? "Saving draft before closing…" :
        _profileStorageBusy ? "Editing is paused while profile storage is in use." :
        _accountDialogOpen ? "Editing is paused while Account settings are open." : null;
    private bool EditingIsPaused => _profileStorageBusy || _accountDialogOpen || _closingWindow;
    internal void SetAccountDialogOpen(bool open)
    {
        if (_accountDialogOpen == open) return;
        _accountDialogOpen = open;
        Notify();
    }
    internal Task<bool> FlushAndPauseForWindowCloseAsync()
    {
        _closingWindow = true;
        Notify();
        return _journal.IsSaved ? Task.FromResult(true) : SaveAsync();
    }
    internal void ResumeAfterWindowClose()
    {
        _closingWindow = false;
        Notify();
    }
    public void SetProfileStorageBusy(bool busy) { if (_profileStorageBusy == busy) return; _profileStorageBusy = busy; Notify(); }
    /// <summary>Reads an original message's attachments for a forward; null when this host offers none.</summary>
    public IMessageAttachmentReader? AttachmentReader { get; init; }
    // Hairs-AI:           Origin=AI; Spec=ADR-0004; IP=Low; Security=Medium; Resources=4; Fingerprint=A9C4DE
    // Hairs-Falsified-If: a draft saved in the Sending state reopens as Editing and can be sent again
    // Hairs-Human:        PENDING
    public ComposerViewModel(IDraftStore? store = null, DraftStoreState? initial = null,
        IUiDispatcher? dispatcher = null, IMailSender? sender = null, string? loadError = null, ISentCopyWriter? sentCopies = null, IRecipientBook? recipientBook = null)
    {
        initial ??= new(0, null);
        _draftStore = store ?? new MemoryDraftStore();
        _journal = new(_draftStore, initial);
        _savedDrafts = initial.SavedDrafts ?? [];
        _dispatcher = dispatcher ?? new ImmediateUiDispatcher();
        _sender = sender;
        _sentCopies = sentCopies;
        _loadError = loadError;
        if (recipientBook is not null)
        {
            RecipientBook = new(recipientBook, _dispatcher);
            RecipientBook.Changed += (_, _) => Notify();
        }
        if (initial.Draft is { } saved)
        {
            _seed = saved.Draft;
            To = saved.ToText; Cc = saved.CcText; Bcc = saved.BccText;
            Subject = saved.Draft.Subject; PlainText = saved.Draft.PlainText;
            SubmissionState = saved.State == DraftSubmissionState.Sending ? DraftSubmissionState.Unknown : saved.State;
            SentCopy = saved.SentCopy == SentCopyState.Pending ? SentCopyState.Unknown : saved.SentCopy;
            SentCopyFolder = saved.SentCopyFolder;
            Status = "Recovered your saved draft.";
        }
        _journal.Changed += OnStorageChanged;
        if (_loadError is null && (initial.Draft?.State == DraftSubmissionState.Sending || initial.Draft?.SentCopy == SentCopyState.Pending)) Persist();
    }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=8C487F
    // Hairs-Human:        PENDING
    public event EventHandler? Changed;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=4DADC2
    // Hairs-Human:        PENDING
    public Guid? DraftId => _seed?.Id;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=D61F57
    // Hairs-Human:        PENDING
    public bool HasDraft => _seed is not null;
    public AccountId? DraftAccountId => _seed?.AccountId;
    public bool HasUnreadableDraft => _loadError is not null;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=395FFB
    // Hairs-Falsified-If: Start is offered while a saved draft exists, so a new message would replace it
    // Hairs-Human:        PENDING
    public bool CanStart => !_disposed && !_closing && !EditingIsPaused && _loadError is null && !IsBusy && !HasDraft && _account is { IsEnabled: true };
    public bool IsBusy { get; private set; }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=7702C6
    // Hairs-Human:        PENDING
    public bool HasLoadError => _loadError is not null;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=33FB9A
    // Hairs-Falsified-If: CanEdit is true for a draft in the Accepted or Unknown state
    // Hairs-Human:        PENDING
    public bool CanEdit => !_disposed && !EditingIsPaused && _loadError is null && !_closing && HasDraft && !IsBusy && SubmissionState is DraftSubmissionState.Editing or DraftSubmissionState.Failed;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=C06173
    // Hairs-Falsified-If: Discard is offered while a send or discard is still in progress
    // Hairs-Human:        PENDING
    internal bool IsBlankDraft => SubmissionState == DraftSubmissionState.Editing && _seed?.SubmissionDate is null &&
        _seed is { InReplyTo: null } && _seed.References.Count == 0 &&
        To.Length == 0 && Cc.Length == 0 && Bcc.Length == 0 && Subject.Length == 0 &&
        PlainText.Length == 0 && Attachments.Count == 0;

    public bool CanDiscard => !_disposed && !EditingIsPaused && _loadError is null && !_closing && HasDraft && !IsBusy;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=39EFC5
    // Hairs-Falsified-If: CanSend is true for an account that has no outgoing server
    // Hairs-Human:        PENDING
    public bool IsWorkOffline { get; private set; }

    internal void SetWorkOffline(bool offline)
    {
        if (IsWorkOffline == offline) return;
        IsWorkOffline = offline;
        Notify();
    }

    public bool CanSend => !IsWorkOffline && CanEdit && _sender?.IsAvailable == true && DraftSenderAccount is { OutgoingServer: not null };
    public DraftSubmissionState SubmissionState { get; private set; }
    public SentCopyState SentCopy { get; private set; }
    public string? SentCopyFolder { get; private set; }
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=791967
    // Hairs-Falsified-If: the Failed or Unknown Sent-copy text tells the user to resend the message
    // Hairs-Human:        PENDING
    public string SentCopyText => SentCopy switch
    {
        SentCopyState.ProviderManaged => "Sent copy: managed by your provider. Broiler.Mail has not verified the copy.",
        SentCopyState.Pending => $"Sent copy: saving to {SentCopyFolder}… SMTP has already accepted the message.",
        SentCopyState.Saved => $"Sent copy: saved to {SentCopyFolder}.",
        SentCopyState.Failed => $"Sent copy: not saved to {SentCopyFolder}. Check the IMAP password, folder path, and permissions. SMTP acceptance is unchanged; do not resend. The composition is retained locally.",
        SentCopyState.Unknown => $"Sent copy: outcome unknown for {SentCopyFolder}. Check the folder before copying manually. No automatic retry or resend.",
        _ => SubmissionState == DraftSubmissionState.Accepted ? "Sent copy: not configured; no app copy was attempted." : "Sent copy: not attempted.",
    };
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=E6549D
    // Hairs-Falsified-If: the Unknown submission state is described as a failure that may be retried
    // Hairs-Human:        PENDING
    private long _submissionBytes;
    public string SubmissionText => SubmissionState switch
    {
        DraftSubmissionState.Sending => _submissionBytes > 0 ? $"Sending… {_submissionBytes:N0} bytes uploaded. Server acceptance is pending." : "Sending… Do not close the app.",
        DraftSubmissionState.Accepted => "Accepted by the server. Delivery is not guaranteed. This draft will not be sent again.",
        DraftSubmissionState.Failed => "Sending failed before acceptance. The draft is retained; retry only when ready.",
        DraftSubmissionState.Unknown => "Sending outcome unknown. Check the recipient/provider before starting another message; automatic resend is disabled.",
        _ => "Not sent.",
    };
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=EAA81F
    // Hairs-Falsified-If: StorageStatus reports that the draft is saved locally while the journal holds an unsaved edit
    // Hairs-Human:        PENDING
    public string StorageStatus => _loadError ?? _journal.Error ?? (!_journal.IsSaved ? "Saving draft…" :
        _journal.IsPersistent ? "Draft saved locally." : "Demo/headless draft is in memory only.");
    public FeedbackKind StorageKind => _loadError is not null || _journal.Error is not null ? FeedbackKind.Error :
        !_journal.IsSaved ? FeedbackKind.Progress : FeedbackKind.Information;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=C701FF
    // Hairs-Human:        PENDING
    /// <summary>Why an editable draft cannot be sent, or null. Shown instead of a permanent instruction.</summary>
    public string? SendUnavailableReason => !CanEdit ? null
        : IsWorkOffline ? "Go online to send this draft."
        : _sender?.IsAvailable != true ? "Sending is not available in this mode."
        : DraftSenderAccount is null ? "Choose an enabled account and sender address for this draft."
        : DraftSenderAccount.OutgoingServer is null ? "Add outgoing mail (SMTP) settings in Account to send this draft." : null;
    public string? FromDisplayName => _seed is null ? _account?.SenderDisplayName(FromAddress) : _seed.FromDisplayName;
    public string FromAddress => _seed?.FromAddress ?? _selectedSender ?? _account?.EmailAddress ?? "No saved account";
    public string To { get; private set; } = "";
    public string Cc { get; private set; } = "";
    public string Bcc { get; private set; } = "";
    public string Subject { get; private set; } = "";
    public string PlainText { get; private set; } = "";
    public string? AttachmentReminderText => CanEdit && Attachments.Count == 0 && AttachmentReminder.IsMentioned(Subject, PlainText)
        ? "This draft mentions an attachment but has no file attached; it will send plain text only." : null;

    // The pre-send attachment reminder: a Send click that would go out without the file it mentions asks first, inline.
    // "Send anyway" acknowledges the reminder for this draft until its subject or text changes again.
    private Guid? _reminderAcknowledged;
    private Guid? _sendConfirmationPending;

    /// <summary>Whether the inline "mentions an attachment" confirmation is waiting for Attach file… or Send anyway.</summary>
    public bool ShowsSendConfirmation => _sendConfirmationPending is { } pending && pending == DraftId && AttachmentReminderText is not null && CanSend;

    /// <summary>
    /// Called by Send before sending. Returns true, and shows the confirmation, when the draft mentions an attachment,
    /// has none, and the reminder was not acknowledged for this draft; the caller must then not send.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=BA96BC
    // Hairs-Falsified-If: a Send click with the attachment reminder active reaches IMailSender without Send anyway
    // Hairs-Human:        PENDING
    public bool RequestSendConfirmation()
    {
        // A pending forward offer already says what the original carries; it does not ask again before sending.
        if (!CanSend || AttachmentReminderText is null || ForwardAttachments is not null ||
            (_reminderAcknowledged is { } acknowledged && acknowledged == DraftId)) return false;
        if (_sendConfirmationPending != DraftId) { _sendConfirmationPending = DraftId; Notify(); }
        return true;
    }

    /// <summary>Hides the confirmation without sending; the next Send asks again.</summary>
    public void DismissSendConfirmation()
    {
        if (_sendConfirmationPending is null) return;
        _sendConfirmationPending = null;
        ClearBlankSubjectConfirmation();
        Notify();
    }

    /// <summary>Acknowledges the reminder for this draft and sends it as it is, through the unchanged <see cref="SendAsync"/>.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=781E50
    // Hairs-Falsified-If: a Send click with the attachment reminder active reaches IMailSender without Send anyway
    // Hairs-Human:        PENDING
    public Task SendAnywayAsync(CancellationToken cancellationToken = default)
    {
        if (!CanSend) return Task.CompletedTask;
        _reminderAcknowledged = DraftId;
        _sendConfirmationPending = null;
        return SendAsync(cancellationToken);
    }
    private string _status = "Save an account, then start a new message or read a message to reply.";
    public FeedbackKind StatusKind { get; private set; }
    public string Status
    {
        get => _status;
        private set
        {
            _status = value;
            StatusKind = FeedbackKind.Information;
            InvalidField = null;
            // Any newer status replaces a confirmation that was waiting to go away.
            _statusVersion++;
            _successTimer?.Dispose();
            _successTimer = null;
        }
    }

    /// <summary>
    /// The recipient field ("To", "Cc" or "Bcc") a draft check or a send refused, whose error <see cref="Status"/>
    /// reports; null otherwise. Any newer status clears it, an edit included.
    /// </summary>
    public string? InvalidField { get; private set; }

    /// <summary>The clock that times the draft check's confirmation, as <see cref="SaveViewModel.SuccessDisplayTime"/> does for saves.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;
    private ITimer? _successTimer;
    private int _statusVersion;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=BE7BFE
    // Hairs-Falsified-If: after the saved account changes its SMTP server, a send still uses the previous AccountProfile
    // Hairs-Human:        PENDING
    public void SetAccount(AccountProfile? account)
    {
        if (_account == account) return;
        // Only a change of account needs the retention notice; the first assignment keeps, for example, the recovery message.
        bool changed = _account is not null;
        _removeSaved = null; SelectedOutboxFilter = OutboxFilter.All;
        _account = account; _selectedSender = account?.DefaultSender; _senderWasExplicit = false;
        if (HasDraft) { if (changed) Status = "Your draft and its original sender are retained."; }
        else Status = CanStart ? "Start a new message, or read a message in Inbox to reply or forward." : "Save and enable an account to compose mail.";
        Notify();
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=0874DB
    // Hairs-Falsified-If: StartNew replaces an existing draft instead of refusing with the retained-draft status
    // Hairs-Human:        PENDING
    public bool StartNew() => Start(null, null);
    public bool StartFromMessage(MailMessageBody body, CompositionKind kind) => Start(body, kind);

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=4; Fingerprint=75FE4E
    // Hairs-Falsified-If: a reply whose original sender address has a quoted local part containing a comma becomes two recipients when the joined To text is parsed again
    // Hairs-Human:        PENDING
    private bool Start(MailMessageBody? body, CompositionKind? kind)
    {
        if (!CanStart)
        {
            Status = HasDraft ? "Your existing draft is retained. Discard it explicitly before starting another." : "Save and enable an account first.";
            Notify();
            return false;
        }
        try
        {
            Broiler.Mail.Core.Validation.ConfigurationValidator.ValidateSignature(_account!.Signature);
            Broiler.Mail.Core.Validation.ConfigurationValidator.ValidateSignature(_account.ReplySignature);
            string? sender = _selectedSender;
            bool replying = kind is CompositionKind.Reply or CompositionKind.ReplyAll;
            if (replying && _account.ReplyFromReceivingAlias && !_senderWasExplicit && body?.Composition is { } source)
            {
                var visible = source.To.Concat(source.Cc).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var matching = _account.SenderAddresses().Where(visible.Contains).Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
                if (matching.Length == 1) sender = matching[0];
            }
            var created = body is null ? MailComposition.Create(_account, sender) : MailComposition.Create(_account, body, kind!.Value, sender);
            string signature = SignatureBlock(_account, created.FromAddress, replying, created.PlainText.Length > 0);
            DraftReplyAllDefaults? replyAll = kind == CompositionKind.ReplyAll && body?.Composition is { } headers
                ? new(headers.ReplyTo.Count > 0 ? headers.ReplyTo : headers.From, headers.To, headers.Cc,
                    string.Join(", ", created.To), string.Join(", ", created.Cc)) : null;
            _seed = created with { PlainText = signature + created.PlainText, CompositionDefaults = new(replying, signature, replyAll, created.PlainText.Length > 0) };
        }
        catch (ArgumentException error) { Status = error.Message; StatusKind = FeedbackKind.Error; Notify(); return false; }
        ClearBlankSubjectConfirmation();
        _selectedSender = _account!.DefaultSender; _senderWasExplicit = false;
        To = string.Join(", ", _seed.To);
        Cc = string.Join(", ", _seed.Cc);
        Bcc = string.Join(", ", _seed.Bcc);
        Subject = _seed.Subject;
        PlainText = _seed.PlainText;
        SubmissionState = DraftSubmissionState.Editing;
        SentCopy = SentCopyState.NotRequested;
        SentCopyFolder = null;
        // Only a forward offers the original's files, and only on request: none is included by default.
        _forwardOffer = kind == CompositionKind.Forward && body?.Attachments?.Where(part => !part.IsContainer).ToArray() is { Length: > 0 } parts
            ? new ForwardAttachmentOffer(_seed.Id, body.Key, Array.AsReadOnly(parts)) { AccountName = _account.EmailAddress }
            : null;
        Status = "Draft started. Changes are saved automatically.";
        Persist();
        Notify();
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=EBD852
    // Hairs-Falsified-If: an Edit on an Accepted or Unknown draft resets the submission state to Editing so the message can be sent again
    // Hairs-Human:        PENDING
    public void Edit(string to, string cc, string bcc, string subject, string body)
    {
        if (!CanEdit) return;
        // A changed subject or text may mention an attachment anew, so the reminder asks again on the next Send.
        if (!string.Equals(Subject, subject, StringComparison.Ordinal) || !string.Equals(PlainText, body, StringComparison.Ordinal))
        { _reminderAcknowledged = null; _sendConfirmationPending = null; }
        if (_seed?.CompositionDefaults is { SignatureBlock.Length: > 0 } defaults && FindSignature(body, defaults.SignatureBlock, defaults.SignatureBeforeQuote) < 0)
            _seed = _seed with { CompositionDefaults = defaults with { SignatureBlock = null } };
        if (_seed?.CompositionDefaults?.ReplyAll is { } automatic)
        {
            // Once a recipient field is edited, its previous generated value no longer authorizes a rewrite.
            if (To != to && automatic.AutomaticTo != to) automatic = automatic with { AutomaticTo = null };
            if (Cc != cc && automatic.AutomaticCc != cc) automatic = automatic with { AutomaticCc = null };
            _seed = _seed with { CompositionDefaults = _seed.CompositionDefaults with { ReplyAll = automatic } };
        }
        if (Subject != subject) ClearBlankSubjectConfirmation();
        To = to; Cc = cc; Bcc = bcc; Subject = subject; PlainText = body;
        SubmissionState = DraftSubmissionState.Editing;
        // Clear an earlier result such as a draft check; routine edits need no announcement.
        Status = "";
        Persist();
        Notify();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; Fingerprint=982537
    // Hairs-Falsified-If: a draft started under one account builds after the saved account changed its EmailAddress, keeping the old From address instead of throwing
    // Hairs-Human:        PENDING
    public MailDraft BuildDraft()
    {
        if (_seed is null) throw new InvalidOperationException("Start a draft first.");
        if (DraftSenderAccount is not { } account)
            throw new InvalidOperationException("The saved sender changed. This draft retains its original sender; restore that account identity or start a new draft.");
        var to = MailComposition.ParseRecipients(To);
        var cc = MailComposition.ParseRecipients(Cc);
        var bcc = MailComposition.ParseRecipients(Bcc);
        var draft = _seed with { To = to, Cc = cc, Bcc = bcc, Subject = Subject, PlainText = PlainText, CompositionDefaults = null };
        MailComposition.ValidateDraft(account, draft);
        return draft;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; Fingerprint=CF0FFB
    // Hairs-Falsified-If: an invalid recipient makes CheckDraft throw instead of setting the validation message as the status
    // Hairs-Human:        PENDING
    public void CheckDraft()
    {
        try { _ = BuildDraft(); Status = "Draft fields are valid. No mail was sent."; StatusKind = FeedbackKind.Success; ClearAfterDisplayTime(); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { Refuse(error); }
        Notify();
    }

    /// <summary>Reports why <see cref="BuildDraft"/> refused the draft, and in which recipient field, if one.</summary>
    private void Refuse(Exception error)
    {
        Status = error.Message;
        StatusKind = FeedbackKind.Error;
        InvalidField = error is ArgumentException ? RefusedRecipientField() : null;
    }

    /// <summary>
    /// The recipient field <see cref="BuildDraft"/> stopped at, checked in its order: the first one whose text
    /// does not parse, or To when no field names anyone. The other refusals (more than 100 recipients across
    /// the fields, a parsed address the transport rules still refuse, the subject, the body) mark no field.
    /// </summary>
    private string? RefusedRecipientField()
    {
        int recipients = 0;
        foreach (var (field, text) in new[] { ("To", To), ("Cc", Cc), ("Bcc", Bcc) })
        {
            try { recipients += MailComposition.ParseRecipients(text).Count; }
            catch (ArgumentException) { return field; }
        }
        return recipients == 0 ? "To" : null;
    }

    /// <summary>
    /// A passed check goes away like an Account or Settings confirmation: the checked fields stay
    /// visible, so nothing is lost. A failed check stays until the next edit.
    /// </summary>
    private void ClearAfterDisplayTime()
    {
        int version = _statusVersion;
        _successTimer = Clock.CreateTimer(_ =>
        {
            try
            {
                _dispatcher.Post(() =>
                {
                    // A newer status, even another passed check, has its own timer.
                    if (_disposed || version != _statusVersion) return;
                    Status = "";
                    Notify();
                });
            }
            catch (ObjectDisposedException) { }
        }, null, SaveViewModel.SuccessDisplayTime, Timeout.InfiniteTimeSpan);
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=70FAA8
    // Hairs-Falsified-If: SaveAsync writes to the draft store after the saved draft failed to load
    // Hairs-Human:        PENDING
    public Task<bool> SaveAsync() => _loadError is null ? _journal.FlushAsync() : Task.FromResult(false);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=353A42
    // Hairs-Falsified-If: PrepareCloseAsync returns true while an edit has not been written by the draft store
    // Hairs-Human:        PENDING
    public async Task<bool> PrepareCloseAsync()
    {
        if (IsBusy) return false;
        _closing = true;
        Notify();
        bool saved = _journal.IsSaved || await SaveAsync().ConfigureAwait(false);
        if (!saved) await OnUiAsync(() => { _closing = false; Notify(); }).ConfigureAwait(false);
        return saved;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=C4D9C7
    // Hairs-Falsified-If: a discard whose tombstone write fails still clears the composer fields and loses the draft text
    // Hairs-Human:        PENDING
    public async Task<bool> DiscardAsync()
    {
        if (!CanDiscard) return false;
        IsBusy = true;
        Notify();
        var previous = Snapshot();
        _journal.Update(null);
        bool saved = await _journal.FlushAsync().ConfigureAwait(false);
        await OnUiAsync(() =>
        {
            if (saved)
            {
                _seed = null;
                ClearBlankSubjectConfirmation();
                _forwardOffer = null;
                To = Cc = Bcc = Subject = PlainText = "";
                SubmissionState = DraftSubmissionState.Editing;
                SentCopy = SentCopyState.NotRequested;
                SentCopyFolder = null;
                Status = "Draft discarded from local storage.";
            }
            else
            {
                _journal.Update(previous, save: false);
                Status = "Draft could not be discarded. Its text remains open.";
                StatusKind = FeedbackKind.Error;
            }
            IsBusy = false;
            Notify();
        }).ConfigureAwait(false);
        return saved;
    }

    // Hairs-AI:           Origin=AI; Spec=ADR-0004; IP=Low; Security=High; Resources=7; Fingerprint=3CE3C1
    // Hairs-Falsified-If: the sender is invoked before the draft store has written the Sending snapshot
    // Hairs-Human:        PENDING
    public async Task SendAsync(CancellationToken cancellationToken = default)
    {
        if (!CanSend || RequestBlankSubjectConfirmation()) return;
        MailDraft draft;
        try { draft = BuildDraft(); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { Refuse(error); Notify(); return; }
        var account = DraftSenderAccount!;
        ClearBlankSubjectConfirmation();
        draft = draft with { SubmissionDate = DateTimeOffset.UtcNow };
        _seed = _seed! with { SubmissionDate = draft.SubmissionDate };
        IsBusy = true;
        SubmissionState = DraftSubmissionState.Sending;
        _submissionBytes = 0;
        SentCopy = SentCopyState.NotRequested;
        SentCopyFolder = account.SentCopyMode == SentCopyMode.AppendToFolder ? account.SentFolder : null;
        Persist();
        Notify();
        // Persist intent before crossing the network boundary. An interrupted Sending record recovers as Unknown.
        if (!await _journal.FlushAsync().ConfigureAwait(false))
        {
            await OnUiAsync(() =>
            {
                SubmissionState = DraftSubmissionState.Failed;
                IsBusy = false;
                Status = "Sending was not started because the draft could not be saved.";
                StatusKind = FeedbackKind.Error;
                _journal.Update(Snapshot(), save: false);
                Notify();
            }).ConfigureAwait(false);
            return;
        }
        DraftSubmissionState outcome;
        string? outcomeMessage = null;
        try
        {
            var result = await Task.Run(() => cancellationToken.IsCancellationRequested
                ? Task.FromResult(new SendResult(SubmissionStatus.Rejected, "Canceled before connecting. The draft is retained."))
                : _sender is IProgressMailSender progressSender
                    ? progressSender.SendWithProgressAsync(account, draft, Report, cancellationToken)
                    : _sender!.SendAsync(account, draft, cancellationToken)).ConfigureAwait(false);
            outcomeMessage = result.StatusMessage;
            outcome = result.Status switch
            {
                SubmissionStatus.Accepted => DraftSubmissionState.Accepted,
                SubmissionStatus.Rejected => DraftSubmissionState.Failed,
                _ => DraftSubmissionState.Unknown,
            };
        }
        // Exceptions/cancellation after invoking a transport cannot prove that a server did not accept mail.
        catch (Exception)
        { outcome = DraftSubmissionState.Unknown; }
        await OnUiAsync(() =>
        {
            SubmissionState = outcome;
            if (outcome == DraftSubmissionState.Accepted)
                SentCopy = account.SentCopyMode switch
                {
                    SentCopyMode.ProviderManaged => SentCopyState.ProviderManaged,
                    SentCopyMode.AppendToFolder => SentCopyState.Pending,
                    _ => SentCopyState.NotRequested,
                };
            Persist(); Notify();
        }).ConfigureAwait(false);
        bool durable = await _journal.FlushAsync().ConfigureAwait(false);
        if (outcome == DraftSubmissionState.Accepted && account.SentCopyMode == SentCopyMode.AppendToFolder)
        {
            if (durable)
            {
                // The accepted/pending record must reach disk before the one append attempt.
                SentCopyState copy;
                try
                {
                    copy = _sentCopies is null ? SentCopyState.Failed : await Task.Run(
                        () => _sentCopies.AppendAsync(account, draft, cancellationToken)).ConfigureAwait(false);
                    if (copy is not (SentCopyState.Saved or SentCopyState.Failed or SentCopyState.Unknown)) copy = SentCopyState.Unknown;
                }
                catch (Exception) { copy = SentCopyState.Unknown; }
                await OnUiAsync(() => { SentCopy = copy; Persist(); Notify(); }).ConfigureAwait(false);
                durable = await _journal.FlushAsync().ConfigureAwait(false);
            }
            else
                await OnUiAsync(() => { SentCopy = SentCopyState.Failed; _journal.Update(Snapshot(), save: false); Notify(); }).ConfigureAwait(false);
        }
        await OnUiAsync(() =>
        {
            IsBusy = false;
            Status = durable ? outcomeMessage ?? "Submission result saved. The draft is retained." : "Submission or Sent-copy result could not be saved. Keep the app open and retry Save draft; do not resend or repeat the copy.";
            // The submission line already reports a failed or unknown outcome. This line adds a problem
            // only when the result was not stored or the server explained it; otherwise it is routine.
            StatusKind = !durable ? FeedbackKind.Error
                : outcomeMessage is null || outcome == DraftSubmissionState.Accepted ? FeedbackKind.Information
                : outcome == DraftSubmissionState.Failed ? FeedbackKind.Error : FeedbackKind.Warning;
            Notify();
        }).ConfigureAwait(false);

        void Report(long bytes)
        {
            try
            {
                _dispatcher.Post(() =>
                {
                    if (_disposed || DraftId != draft.Id || SubmissionState != DraftSubmissionState.Sending || cancellationToken.IsCancellationRequested) return;
                    _submissionBytes = bytes;
                    Notify();
                });
            }
            catch (ObjectDisposedException) { }
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=654915
    // Hairs-Falsified-If: a snapshot taken during submission omits the Sending state, so a crash during SMTP reopens the draft as Editing
    // Hairs-Human:        PENDING
    private DraftSnapshot? Snapshot() => _seed is null ? null : new()
    {
        Draft = _seed with { Subject = Subject, PlainText = PlainText },
        ToText = To, CcText = Cc, BccText = Bcc, State = SubmissionState,
        SentCopy = SentCopy, SentCopyFolder = SentCopyFolder,
    };
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=D6ED46
    // Hairs-Falsified-If: Persist hands the journal a snapshot with saving disabled, so an edit is never written
    // Hairs-Human:        PENDING
    private void Persist() => _journal.Update(Snapshot());
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=276C32
    // Hairs-Falsified-If: Changed is raised on the draft journal worker thread instead of through the UI dispatcher
    // Hairs-Human:        PENDING
    private void OnStorageChanged(object? sender, EventArgs args)
    {
        try { _dispatcher.Post(() => { if (!_disposed) Notify(); }); }
        catch (ObjectDisposedException) { }
    }
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=542ACA
    // Hairs-Falsified-If: an exception thrown by the posted action is swallowed and the awaiting SendAsync continues as if the update ran
    // Hairs-Human:        PENDING
    private Task OnUiAsync(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try { _dispatcher.Post(() => { try { action(); completion.SetResult(); } catch (Exception error) { completion.SetException(error); } }); }
        catch (ObjectDisposedException error) { completion.SetException(error); }
        return completion.Task;
    }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=68BC6B
    // Hairs-Falsified-If: Changed is raised after Dispose
    // Hairs-Human:        PENDING
    private void Notify() { if (!_disposed) { RecipientBook?.SetAccount(DraftAccountId ?? _account?.Id); Changed?.Invoke(this, EventArgs.Empty); } }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=32ED71
    // Hairs-Falsified-If: a draft write completing after Dispose still raises Changed on the disposed view model
    // Hairs-Human:        PENDING
    public void Dispose() { _switchBackTimer?.Dispose(); RecipientBook?.Dispose(); _disposed = true; CancelAttachment(); _journal.Changed -= OnStorageChanged; _successTimer?.Dispose(); }
}
