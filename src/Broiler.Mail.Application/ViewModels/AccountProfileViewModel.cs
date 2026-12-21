// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   46
// Annotated:        14/46
// Exempt:           58
// Human-reviewed:   0/46
// IP risk:          Low
// Security risk:    High
// Criteria:         14/9
// Resource impact:  7/10 max
// Unverified:       46
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Validation;
using Broiler.UI;

namespace Broiler.Mail.Application.ViewModels;

// Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=7; Fingerprint=CAB93C
// Hairs-Falsified-If: a password is written under a credential key for connection details that differ from the saved profile
// Hairs-Human:        PENDING
/// <summary>The next action that brings an account closer to receiving mail.</summary>
public enum AccountSetupStep { SaveDetails, SavePassword, TestConnection, Ready }

/// <summary>The result of the most recent connection test for the saved profile and password.</summary>
public enum ConnectionCheck { NotRun, Running, Passed, Failed }

/// <summary>Where optional outgoing mail stands. Separate from <see cref="AccountSetupStep"/>: receiving never waits for it.</summary>
public enum OutgoingSetupStep { NotConfigured, SavePassword, Test, Ready }

public sealed class AccountProfileViewModel : SaveViewModel
{
    private readonly IAccountStore _store;
    private AccountId _id;
    private bool _selectionBusy;
    private bool _newAccountEdited;
    internal bool HasPendingProfileEdits => Profile is null ? _newAccountEdited : HasUnsavedChanges;
    internal void DiscardEdits() => SelectProfile(Profile);
    internal bool IsSelectionBusy => _selectionBusy;
    protected override bool AdditionalBusy => _selectionBusy;
    public event EventHandler? ProfileSelected;
    public event EventHandler? ProfileSaved;
    internal void SetSelectionBusy(bool busy) { _selectionBusy = busy; NotifyChanged(); }

    internal void SelectProfile(AccountProfile? profile)
    {
        if (IsBusy) throw new InvalidOperationException("Finish the account operation before switching.");
        ++_credentialCheck;
        _newAccountEdited = false;
        Profile = profile; _id = profile?.Id ?? AccountId.New();
        DisplayName = profile?.DisplayName ?? ""; EmailAddress = profile?.EmailAddress ?? "";
        Host = profile?.IncomingServer.Host ?? ""; Port = (profile?.IncomingServer.Port ?? 993).ToString(System.Globalization.CultureInfo.InvariantCulture);
        UserName = profile?.IncomingServer.UserName ?? ""; Security = profile?.IncomingServer.Security ?? TransportSecurity.Tls;
        Authentication = profile?.IncomingServer.Authentication ?? AuthenticationMethod.Password;
        ConfigureSmtp = profile?.OutgoingServer is not null; SmtpHost = profile?.OutgoingServer?.Host ?? "";
        SmtpPort = (profile?.OutgoingServer?.Port ?? 587).ToString(System.Globalization.CultureInfo.InvariantCulture);
        SmtpUserName = profile?.OutgoingServer?.UserName ?? ""; SmtpSecurity = profile?.OutgoingServer?.Security ?? TransportSecurity.StartTls;
        SmtpAuthentication = profile?.OutgoingServer?.Authentication ?? AuthenticationMethod.Password;
        SentCopyMode = profile?.SentCopyMode ?? SentCopyMode.NotConfigured; SentFolder = profile?.SentFolder ?? "";
        HasPassword = HasSmtpPassword = null; ConnectionCheck = OutgoingCheck = ConnectionCheck.NotRun;
        ConnectionFailure = OutgoingFailure = null; OutgoingFailureKind = null; LastTest = null;
        DefaultSenderAddress = profile?.DefaultSenderAddress ?? ""; ReplyFromReceivingAlias = profile?.ReplyFromReceivingAlias ?? false;
        UseSeparateReplySignature = profile?.UseSeparateReplySignature ?? false; ReplySignature = profile?.ReplySignature ?? "";
        SenderAliases = profile?.SenderAliases ?? "";
        SenderIdentities = profile?.SenderIdentities;
        Signature = profile?.Signature ?? "";
        LoadFolderOverrides(profile);
        ProfileSelected?.Invoke(this, EventArgs.Empty);
        ResetFeedback(profile is null ? "Enter details for the new account." : "Account details loaded.");
        RefreshCredentialState();
    }
    private readonly ICredentialStore _credentials;
    private readonly IMailReceiver _receiver;
    private readonly IOutgoingConnectionTester? _outgoingTester;
    private CancellationTokenSource? _connectionCancellation;
    private int _credentialCheck;
    private int _smtpPasswordObservation;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=2F9477
    // Hairs-Falsified-If: a profile without an outgoing server opens with SMTP configuration switched on
    // Hairs-Human:        PENDING
    public AccountProfileViewModel(IAccountStore store, ICredentialStore credentials, IMailReceiver receiver,
        IUiDispatcher dispatcher, AccountProfile? profile, string? loadError, IOutgoingConnectionTester? outgoingTester = null)
        : base(dispatcher, loadError)
    {
        _store = store;
        _credentials = credentials;
        _receiver = receiver;
        _outgoingTester = outgoingTester;
        Profile = profile;
        _id = profile?.Id ?? AccountId.New();
        DisplayName = profile?.DisplayName ?? string.Empty;
        EmailAddress = profile?.EmailAddress ?? string.Empty;
        Host = profile?.IncomingServer.Host ?? string.Empty;
        Port = (profile?.IncomingServer.Port ?? 993).ToString(System.Globalization.CultureInfo.InvariantCulture);
        UserName = profile?.IncomingServer.UserName ?? string.Empty;
        Security = profile?.IncomingServer.Security ?? TransportSecurity.Tls;
        Authentication = profile?.IncomingServer.Authentication ?? AuthenticationMethod.Password;
        ConfigureSmtp = profile?.OutgoingServer is not null;
        SmtpHost = profile?.OutgoingServer?.Host ?? string.Empty;
        SmtpPort = (profile?.OutgoingServer?.Port ?? 587).ToString(System.Globalization.CultureInfo.InvariantCulture);
        SmtpUserName = profile?.OutgoingServer?.UserName ?? string.Empty;
        SmtpSecurity = profile?.OutgoingServer?.Security ?? TransportSecurity.StartTls;
        SmtpAuthentication = profile?.OutgoingServer?.Authentication ?? AuthenticationMethod.Password;
        SentCopyMode = profile?.SentCopyMode ?? SentCopyMode.NotConfigured;
        SentFolder = profile?.SentFolder ?? string.Empty;
        DefaultSenderAddress = profile?.DefaultSenderAddress ?? ""; ReplyFromReceivingAlias = profile?.ReplyFromReceivingAlias ?? false;
        UseSeparateReplySignature = profile?.UseSeparateReplySignature ?? false; ReplySignature = profile?.ReplySignature ?? "";
        SenderAliases = profile?.SenderAliases ?? "";
        SenderIdentities = profile?.SenderIdentities;
        Signature = profile?.Signature ?? "";
        LoadFolderOverrides(profile);
        if (loadError is null) RefreshCredentialState();
    }

    /// <summary>Whether an IMAP password is stored for the saved profile; null while still checking.</summary>
    public bool? HasPassword { get; private set; }
    /// <summary>Whether an SMTP password is stored for the saved outgoing server; null while checking or without SMTP.</summary>
    public bool? HasSmtpPassword { get; private set; }
    public ConnectionCheck ConnectionCheck { get; private set; }
    /// <summary>Why the last connection test failed, shown beside the setup step.</summary>
    public string? ConnectionFailure { get; private set; }
    /// <summary>The result of the most recent SMTP sign-in test. Kept in memory only; it never affects receiving.</summary>
    public ConnectionCheck OutgoingCheck { get; private set; }
    /// <summary>Why the last SMTP sign-in test failed, shown beside the outgoing step.</summary>
    public string? OutgoingFailure { get; private set; }
    /// <summary>The kind of the last SMTP sign-in failure, when the tester classified it.</summary>
    public MailConnectionFailure? OutgoingFailureKind { get; private set; }
    /// <summary>The protocol of the most recently started test, so Cancel can hand focus back to the test that ran.</summary>
    public MailProtocol? LastTest { get; private set; }
    /// <summary>Whether this app can test an SMTP sign-in at all.</summary>
    public bool SupportsOutgoingTest => _outgoingTester is not null;

    /// <summary>The form differs from the saved profile, including a profile that was never saved.</summary>
    public bool HasUnsavedChanges
    {
        get
        {
            if (Profile is null) return true;
            try { return BuildProfile() != Profile; }
            catch (ConfigurationValidationException) { return true; }
        }
    }

    public AccountSetupStep NextStep =>
        HasUnsavedChanges ? AccountSetupStep.SaveDetails
        : HasPassword != true ? AccountSetupStep.SavePassword
        : ConnectionCheck != ConnectionCheck.Passed ? AccountSetupStep.TestConnection
        : AccountSetupStep.Ready;

    public OutgoingSetupStep OutgoingStep =>
        Profile?.OutgoingServer is null ? OutgoingSetupStep.NotConfigured
        : OutgoingCheck == ConnectionCheck.Passed ? OutgoingSetupStep.Ready
        : HasSmtpPassword == false ? OutgoingSetupStep.SavePassword
        : OutgoingSetupStep.Test;

    /// <summary>The view calls this after copying edited fields, so unsaved-change state stays current.</summary>
    public void NotifyEdited()
    {
        if (Profile is null) _newAccountEdited = true;
        NotifyChanged();
    }

    internal static string PortAfterSecurityChange(string text, TransportSecurity previous, TransportSecurity next, MailProtocol protocol)
    {
        static int StandardPort(TransportSecurity security, MailProtocol protocol) =>
            protocol == MailProtocol.Imap ? security == TransportSecurity.Tls ? 993 : 143 :
                security == TransportSecurity.Tls ? 465 : 587;
        return previous != next && (string.IsNullOrWhiteSpace(text) || int.TryParse(text, out int value) && value == StandardPort(previous, protocol))
            ? StandardPort(next, protocol).ToString(System.Globalization.CultureInfo.InvariantCulture) : text;
    }

    /// <summary>
    /// Checks which passwords are stored for the saved profile. Only the presence is kept; the secret
    /// itself is dropped immediately and never reaches the view, status text, or diagnostics.
    /// </summary>
    private void RefreshCredentialState(bool receiving = true, bool sending = true)
    {
        int check = ++_credentialCheck;
        int smtpObservation = _smtpPasswordObservation;
        var profile = Profile;
        if (profile is null)
        {
            HasPassword = false;
            HasSmtpPassword = null;
            return;
        }
        // Both are read again; only a binding that changed shows as unknown until then.
        if (receiving) HasPassword = null;
        if (sending) HasSmtpPassword = null;
        _ = Task.Run(async () =>
        {
            bool? imap = await IsStoredAsync(CredentialKey.For(profile, MailProtocol.Imap)).ConfigureAwait(false);
            bool? smtp = profile.OutgoingServer is null ? null : await IsStoredAsync(CredentialKey.For(profile, MailProtocol.Smtp)).ConfigureAwait(false);
            Post(() =>
            {
                if (check != _credentialCheck) return;
                HasPassword = imap;
                if (smtpObservation == _smtpPasswordObservation) HasSmtpPassword = smtp;
                NotifyChanged();
            });
        });
    }

    private async Task<bool?> IsStoredAsync(CredentialKey key)
    {
        try { return await _credentials.ContainsAsync(key).ConfigureAwait(false); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
            // Unknown rather than missing: the store may be locked or unavailable.
            return null;
        }
    }

    public AccountProfile? Profile { get; private set; }
    public string DefaultSenderAddress { get; set; } = "";
    public bool ReplyFromReceivingAlias { get; set; }
    public bool UseSeparateReplySignature { get; set; }
    public string ReplySignature { get; set; } = "";
    public string SenderAliases { get; set; } = "";
    public IReadOnlyList<SenderIdentitySettings>? SenderIdentities { get; set; }
    public string Signature { get; set; } = "";
    public string DisplayName { get; set; }
    public string EmailAddress { get; set; }
    public string Host { get; set; }
    public string Port { get; set; }
    public string UserName { get; set; }
    public TransportSecurity Security { get; set; }
    public AuthenticationMethod Authentication { get; set; }
    public bool ConfigureSmtp { get; set; }
    public string SmtpHost { get; set; }
    public string SmtpPort { get; set; }
    public string SmtpUserName { get; set; }
    public TransportSecurity SmtpSecurity { get; set; }
    public AuthenticationMethod SmtpAuthentication { get; set; }
    public SentCopyMode SentCopyMode { get; set; }
    public string SentFolder { get; set; }
    public string FolderSent { get; set; } = "";
    public string FolderDrafts { get; set; } = "";
    public string FolderArchive { get; set; } = "";
    public string FolderTrash { get; set; } = "";
    public string FolderJunk { get; set; } = "";
    private void LoadFolderOverrides(AccountProfile? profile)
    {
        FolderSent = profile?.FolderOverrides.Sent ?? ""; FolderDrafts = profile?.FolderOverrides.Drafts ?? "";
        FolderArchive = profile?.FolderOverrides.Archive ?? ""; FolderTrash = profile?.FolderOverrides.Trash ?? "";
        FolderJunk = profile?.FolderOverrides.Junk ?? "";
    }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=C124B9
    // Hairs-Falsified-If: the password controls are enabled while no profile has been saved
    // Hairs-Human:        PENDING
    public bool CanManagePassword => CanSave && Profile is not null;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=37C46F
    // Hairs-Falsified-If: the SMTP password controls are enabled for a saved profile without an outgoing server
    // Hairs-Human:        PENDING
    public bool CanManageSmtpPassword => CanManagePassword && Profile?.OutgoingServer is not null;
    public bool IsWorkOffline { get; private set; }
    public bool CanTestOutgoing => !IsWorkOffline && CanManageSmtpPassword && SupportsOutgoingTest;

    internal void SetWorkOffline(bool offline)
    {
        if (IsWorkOffline == offline) return;
        IsWorkOffline = offline;
        if (offline) CancelConnectionTest();
        NotifyChanged();
    }
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=6D5116
    // Hairs-Falsified-If: Cancel is offered while no connection test is running
    // Hairs-Human:        PENDING
    public bool CanCancelTest => IsBusy && _connectionCancellation is not null;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=4; Fingerprint=92BFBD
    // Hairs-Falsified-If: Profile is replaced by field values edited after the store write began rather than by the candidate the store wrote
    // Hairs-Human:        PENDING
    public Task SaveAsync(CancellationToken cancellationToken = default)
    {
        AccountProfile? candidate = null;
        return SaveAsync(async () =>
        {
            candidate = BuildProfile();
            await _store.SaveAsync(candidate, cancellationToken).ConfigureAwait(false);
        }, () => CommitProfile(candidate!), "Account profile saved.");
    }

    internal sealed record AccountSaveResult(bool ProfileSaved, bool ImapSaved, bool SmtpSaved);

    internal async Task<AccountSaveResult> SaveSetupAsync(string imapPassword, string smtpPassword, CancellationToken token = default)
    {
        if (!CanSave) return new(false, false, false);
        var completion = new TaskCompletionSource<AccountSaveResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        AccountProfile? saved = null;
        bool imapSaved = false, smtpSaved = false;
        bool hasPasswords = imapPassword.Length > 0 || smtpPassword.Length > 0;
        await RunAsync(async () =>
        {
            var candidate = BuildProfile();
            await _store.SaveAsync(candidate, token).ConfigureAwait(false);
            saved = candidate;
            imapSaved = await TryStorePasswordAsync(candidate, MailProtocol.Imap, imapPassword, token).ConfigureAwait(false);
            smtpSaved = await TryStorePasswordAsync(candidate, MailProtocol.Smtp, smtpPassword, token).ConfigureAwait(false);
            if ((imapPassword.Length > 0 && !imapSaved) || (smtpPassword.Length > 0 && !smtpSaved))
                throw new IOException("Account details were saved. Retry saving the password still in the form.");
        }, () => { }, "Saving account…", hasPasswords ? "Account and passwords saved." : "Account profile saved.",
            "Not saved", "Account save canceled.", _ =>
            {
                if (saved is not null)
                {
                    CommitProfile(saved);
                    if (imapSaved) RecordPassword(MailProtocol.Imap, stored: true);
                    if (smtpSaved) RecordPassword(MailProtocol.Smtp, stored: true);
                }
                completion.TrySetResult(new(saved is not null, imapSaved, smtpSaved));
            }).ConfigureAwait(false);
        return await completion.Task.ConfigureAwait(false);
    }

    private async Task<bool> TryStorePasswordAsync(AccountProfile account, MailProtocol protocol, string password, CancellationToken token)
    {
        if (password.Length == 0) return false;
        var server = protocol == MailProtocol.Imap ? account.IncomingServer : account.OutgoingServer;
        if (server?.Authentication != AuthenticationMethod.Password) return false;
        try
        {
            await _credentials.WriteAsync(CredentialKey.For(account, protocol), password, token).ConfigureAwait(false);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or
            InvalidOperationException or OperationCanceledException or System.Security.SecurityException)
        {
            return false;
        }
    }

    private void CommitProfile(AccountProfile candidate)
    {
        var previous = Profile;
        Profile = candidate;
        _newAccountEdited = false;
        ProfileSaved?.Invoke(this, EventArgs.Empty);
        if (candidate == previous) return;
        bool receiving = previous is null || previous.IncomingServer != candidate.IncomingServer || previous.IsEnabled != candidate.IsEnabled;
        bool sending = previous is null || previous.OutgoingServer != candidate.OutgoingServer || previous.IsEnabled != candidate.IsEnabled;
        if (receiving) { ConnectionCheck = ConnectionCheck.NotRun; ConnectionFailure = null; }
        if (sending) ResetOutgoingCheck();
        RefreshCredentialState(receiving, sending);
    }

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=None; Security=High; Resources=2; Fingerprint=5E5C0D
    // Hairs-Falsified-If: the one-argument SavePasswordAsync stores the secret in the SMTP slot instead of the IMAP slot
    // Hairs-Human:        PENDING
    public Task SavePasswordAsync(string password, CancellationToken cancellationToken = default) =>
        SavePasswordAsync(password, MailProtocol.Imap, cancellationToken);

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=2; Fingerprint=2E269E
    // Hairs-Falsified-If: a password is written while the form host, port, user name or security differs from the saved profile instead of being refused
    // Hairs-Human:        PENDING
    public Task SavePasswordAsync(string password, MailProtocol protocol, CancellationToken cancellationToken = default) =>
        SavePasswordOperationAsync(password, protocol, cancellationToken, null);

    internal Task RetryPasswordAsync(string password, MailProtocol protocol, Action<bool> completed) =>
        SavePasswordOperationAsync(password, protocol, default, error => completed(error is null));

    private Task SavePasswordOperationAsync(string password, MailProtocol protocol, CancellationToken cancellationToken, Action<string?>? completed) =>
        RunAsync(async () =>
        {
            var account = RequireSavedProfile(protocol);
            if (!await TryStorePasswordAsync(account, protocol, password, cancellationToken).ConfigureAwait(false))
                throw new IOException("The credential store did not save this password. Retry when it is available.");
        }, () =>
        {
            RecordPassword(protocol, stored: true);
            RefreshCredentialState(receiving: false, sending: false);
        }, "Saving password…", "Password saved.", "Password not saved", "Password save canceled.",
            completed);

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=None; Security=High; Resources=2; Fingerprint=D33B47
    // Hairs-Falsified-If: the one-argument ForgetPasswordAsync deletes the SMTP credential slot instead of the IMAP one
    // Hairs-Human:        PENDING
    public Task ForgetPasswordAsync(CancellationToken cancellationToken = default) =>
        ForgetPasswordAsync(MailProtocol.Imap, cancellationToken);

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=2; Fingerprint=A1F5C0
    // Hairs-Falsified-If: after the saved profile switches that protocol to OAuth2, Forget password is refused and the previously saved secret stays in the credential store
    // Hairs-Human:        PENDING
    public Task ForgetPasswordAsync(MailProtocol protocol, CancellationToken cancellationToken = default) =>
        RunAsync(() => _credentials.DeleteAsync(CredentialKey.For(RequireSavedProfile(protocol), protocol), cancellationToken),
            () =>
            {
                RecordPassword(protocol, stored: false);
                RefreshCredentialState(receiving: false, sending: false);
            }, "Removing password…", "Saved password removed.", "Password not removed", "Password removal canceled.");

    private void RecordPassword(MailProtocol protocol, bool stored)
    {
        // A different password needs a new test of that protocol only.
        if (protocol == MailProtocol.Smtp)
        {
            HasSmtpPassword = stored;
            ResetOutgoingCheck();
            return;
        }
        HasPassword = stored;
        ConnectionCheck = ConnectionCheck.NotRun;
        ConnectionFailure = null;
    }

    private void ResetOutgoingCheck()
    {
        OutgoingCheck = ConnectionCheck.NotRun;
        OutgoingFailure = null;
        OutgoingFailureKind = null;
    }

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=7; Fingerprint=96D352
    // Hairs-Falsified-If: a connection test runs while the form holds unsaved connection edits instead of being refused with the save-your-changes message
    // Hairs-Human:        PENDING
    public Task TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (IsWorkOffline || !CanSave || ProfileToTest(MailProtocol.Imap) is not { } account) return Task.CompletedTask;
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _connectionCancellation = cancellation;
        LastTest = MailProtocol.Imap;
        ConnectionCheck = ConnectionCheck.Running;
        return RunAsync(() => _receiver.TestConnectionAsync(account, cancellation.Token), () => ConnectionCheck = ConnectionCheck.Passed,
            "Connecting and authenticating…", "Connected securely and authenticated. No messages were fetched.",
            "Connection test failed", "Connection test canceled.", failure =>
            {
                if (failure is not null)
                {
                    // A canceled test proves nothing either way; a real failure is kept beside the step.
                    bool canceled = cancellation.IsCancellationRequested;
                    ConnectionCheck = canceled ? ConnectionCheck.NotRun : ConnectionCheck.Failed;
                    ConnectionFailure = canceled ? null : failure;
                }
                _connectionCancellation = null;
                cancellation.Dispose();
            });
    }

    /// <summary>
    /// Signs in to the saved SMTP server without sending anything. The result stands beside the outgoing step
    /// only; the receiving checklist and <see cref="NextStep"/> never depend on it. Cancel and Escape stop it
    /// like the connection test, and only one test runs at a time.
    /// </summary>
    public Task TestOutgoingConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (IsWorkOffline || !CanSave || _outgoingTester is not { } tester || ProfileToTest(MailProtocol.Smtp) is not { } account) return Task.CompletedTask;
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _connectionCancellation = cancellation;
        LastTest = MailProtocol.Smtp;
        MailConnectionFailure? kind = null;
        OutgoingCheck = ConnectionCheck.Running;
        return RunAsync(async () =>
            {
                try { await tester.TestConnectionAsync(account, cancellation.Token).ConfigureAwait(false); }
                catch (MailConnectionException error) { kind = error.Failure; throw; }
            }, () => { ResetOutgoingCheck(); OutgoingCheck = ConnectionCheck.Passed; },
            "Signing in to the SMTP server… No message is sent.",
            "The SMTP server accepted the sign-in over an encrypted connection. No message was sent.",
            "SMTP sign-in test failed", "SMTP sign-in test canceled.", failure =>
            {
                if (failure is not null)
                {
                    // As for the connection test: canceled proves nothing, and a real failure stays beside the
                    // outgoing step with its kind.
                    if (cancellation.IsCancellationRequested) ResetOutgoingCheck();
                    else
                    {
                        OutgoingCheck = ConnectionCheck.Failed;
                        OutgoingFailure = failure;
                        OutgoingFailureKind = kind;
                        // The tester found no password bound to these details, whatever the earlier check said.
                        if (kind == MailConnectionFailure.MissingPassword)
                        {
                            // An earlier credential lookup may still have a result queued.
                            ++_smtpPasswordObservation;
                            HasSmtpPassword = false;
                        }
                    }
                }
                _connectionCancellation = null;
                cancellation.Dispose();
            });
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=27FE6E
    // Hairs-Falsified-If: Cancel pressed after a test finished throws ObjectDisposedException from the disposed token source
    // Hairs-Human:        PENDING
    public void CancelConnectionTest()
    {
        try { _connectionCancellation?.Cancel(); }
        catch (Exception ex) when (ex is ObjectDisposedException or OperationCanceledException or AggregateException) { }
    }

    /// <summary>
    /// The saved profile a test may use, or null after refusing the test. A test that cannot start, because of
    /// unsaved or invalid edits or a missing or unsupported server, is no result: the status says what to do
    /// first instead of reporting a failed test, and the results of the saved profile stand.
    /// </summary>
    private AccountProfile? ProfileToTest(MailProtocol protocol)
    {
        try { return RequireSavedProfile(protocol); }
        catch (Exception refusal) when (refusal is InvalidOperationException or ArgumentException)
        {
            Refuse(refusal, "The test did not start.");
            return null;
        }
    }

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=2; Fingerprint=4CBB0D
    // Hairs-Falsified-If: a form whose host differs from the saved Profile returns Profile, so a password is bound to or tested against details the user has not saved
    // Hairs-Human:        PENDING
    private AccountProfile RequireSavedProfile(MailProtocol protocol = MailProtocol.Imap)
    {
        if (Profile is null) throw new InvalidOperationException("Save the account profile first.");
        if (BuildProfile() != Profile) throw new InvalidOperationException("Save your account changes before using the password or testing the connection.");
        var server = protocol == MailProtocol.Smtp ? Profile.OutgoingServer ?? throw new InvalidOperationException("Configure and save SMTP first.") : Profile.IncomingServer;
        if (server.Authentication != AuthenticationMethod.Password)
            throw new InvalidOperationException("Only password or app-password authentication is currently supported.");
        return Profile;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=2; Fingerprint=6BB833
    // Hairs-Falsified-If: a host typed with a port, such as imap.example.com:993, yields a candidate profile without an ArgumentException
    // Hairs-Human:        PENDING
    private AccountProfile BuildProfile()
    {
        if (!int.TryParse(Port, out int port))
            throw new ConfigurationValidationException("IncomingServer.Port", "IMAP port must be a number between 1 and 65535.");
        MailServerSettings? outgoingServer = null;
        if (ConfigureSmtp)
        {
            if (!int.TryParse(SmtpPort, out int smtpPort))
                throw new ConfigurationValidationException("OutgoingServer.Port", "SMTP port must be a number between 1 and 65535.");
            outgoingServer = new MailServerSettings
            {
                Host = SmtpHost.Trim(), Port = smtpPort, UserName = SmtpUserName.Trim(),
                Security = SmtpSecurity, Authentication = SmtpAuthentication,
            };
        }
        var candidate = new AccountProfile
        {
            Id = _id, DisplayName = DisplayName.Trim(), EmailAddress = EmailAddress.Trim(), Signature = Signature, SenderAliases = SenderAliases, SenderIdentities = SenderIdentities,
            DefaultSenderAddress = DefaultSenderAddress.Trim(), ReplyFromReceivingAlias = ReplyFromReceivingAlias,
            UseSeparateReplySignature = UseSeparateReplySignature, ReplySignature = ReplySignature,
            IncomingServer = new MailServerSettings
            {
                Host = Host.Trim(), Port = port, UserName = UserName.Trim(), Security = Security, Authentication = Authentication,
            },
            OutgoingServer = outgoingServer,
            SentCopyMode = ConfigureSmtp ? SentCopyMode : SentCopyMode.NotConfigured,
            SentFolder = ConfigureSmtp && SentCopyMode == SentCopyMode.AppendToFolder ? SentFolder.Trim() : null,
            FolderOverrides = new()
            {
                Sent = FolderSent.Length == 0 ? null : FolderSent, Drafts = FolderDrafts.Length == 0 ? null : FolderDrafts,
                Archive = FolderArchive.Length == 0 ? null : FolderArchive, Trash = FolderTrash.Length == 0 ? null : FolderTrash,
                Junk = FolderJunk.Length == 0 ? null : FolderJunk,
            },
            IsEnabled = Profile?.IsEnabled ?? true,
        };
        ConfigurationValidator.Validate(candidate);
        return candidate;
    }
}
