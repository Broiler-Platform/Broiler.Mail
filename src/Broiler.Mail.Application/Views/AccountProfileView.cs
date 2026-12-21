// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        2/8
// Exempt:           4
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  7/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.UI.RichEdit.Standard;
using Broiler.Graphics.Geometry;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Accounts;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.Label;
using Broiler.UI.Label.Standard;
using Broiler.UI.ComboBox;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Panel.Standard;

namespace Broiler.Mail.Application.Views;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=C09C5B
// Hairs-Falsified-If: the text of the SMTP password field reaches SavePasswordAsync without MailProtocol.Smtp, so it is stored and later sent as the IMAP password
// Hairs-Human:        PENDING
public sealed class AccountProfileView(AccountProfileViewModel model)
{
    private Action<MailFolderRole>? _focusFolderMapping;
    private Func<bool>? _hasTypedPasswords;
    private Func<Task<bool>>? _saveSetup;
    private Action? _clearPasswords;
    internal void ClearTypedPasswords() => _clearPasswords?.Invoke();
    internal bool HasUnsavedChanges => model.HasPendingProfileEdits || _hasTypedPasswords?.Invoke() == true;
    internal Task<bool> SaveChangesAsync() => _saveSetup?.Invoke() ?? Task.FromResult(false);
    internal void DiscardChanges() => model.DiscardEdits();
    internal void FocusFolderMapping(MailFolderRole role) => _focusFolderMapping?.Invoke(role);

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=535BCA
    // Hairs-Falsified-If: the text of the SMTP password field reaches SavePasswordAsync without MailProtocol.Smtp, so it is stored and later sent as the IMAP password
    // Hairs-Human:        PENDING
    public UiElement CreateContent()
    {
        bool applyingProfile = false;
        var panel = new StandardPanel { Spacing = 20 };
        var general = new StandardPanel { Spacing = 16 };
        var identity = ConfigurationForm.AddSection(general, "Account identity");
        var name = ConfigurationForm.AddField(identity, "Display name", model.DisplayName);
        var email = ConfigurationForm.AddField(identity, "Email address", model.EmailAddress);

        var signature = new StandardRichEdit { AcceptsReturn = true, AccessibleName = "Account signature", PreferredSize = new BSize(520, 90) };
        signature.SetPlainText(model.Signature);
        identity.AddChild(new StandardLabel { Text = "Plain-text signature (up to 4,000 characters; applied to new drafts)", Target = signature });
        identity.AddChild(signature);

        var aliasSection = new StandardPanel { Spacing = 12 };
        ConfigurationForm.AddText(aliasSection, "Add addresses your provider already allows this account to send from.");
        var aliases = new StandardRichEdit { AcceptsReturn = true, AccessibleName = "Sender aliases (one address per line)", PreferredSize = new BSize(520, 90) };
        aliases.SetPlainText(model.SenderAliases); aliasSection.AddChild(aliases);
        aliasSection.AddChild(SenderIdentitiesView.Create(model));
        var defaults = new StandardPanel { Spacing = 12 };
        ConfigurationForm.AddText(defaults, "Defaults affect newly started drafts. Explicit sender selection takes priority over automatic reply selection.");
        var defaultSender = ConfigurationForm.AddField(defaults, "Default sender address (blank uses primary)", model.DefaultSenderAddress);
        var replySender = new StandardComboBox();
        replySender.SetItems([new("Chosen", "Use chosen/default sender for replies"), new("Receiving", "Use the unique configured To/Cc address for replies")]);
        replySender.SelectedIndex = model.ReplyFromReceivingAlias ? 1 : 0;
        ConfigurationForm.AddLabeledControl(defaults, "Reply sender policy", replySender);
        var replySignatureMode = new StandardComboBox();
        replySignatureMode.SetItems([new("Same", "Use account signature for replies"), new("Separate", "Use separate reply signature")]);
        replySignatureMode.SelectedIndex = model.UseSeparateReplySignature ? 1 : 0;
        ConfigurationForm.AddLabeledControl(defaults, "Reply signature policy", replySignatureMode);
        var replySignature = new StandardRichEdit { AcceptsReturn = true, AccessibleName = "Separate reply signature", PreferredSize = new BSize(520, 90) };
        replySignature.SetPlainText(model.ReplySignature); defaults.AddChild(replySignature);
        var tabs = MailTabs.Create("Account sections", headerPadding: 5);
        panel.AddChild(tabs);
        tabs.AddPage("general", "General", new Inset(general, 12, 12));

        // Incoming mail — IMAP
        var incomingPanel = new StandardPanel { Spacing = 16 };
        var host = new StandardEdit { Text = model.Host, MaxLength = 320 };
        var port = new StandardEdit { Text = model.Port, MaxLength = 320 };
        incomingPanel.AddChild(new FormRow(
            new FormField("IMAP server (hostname only)", host),
            new FormField("IMAP port", port),
            0.72));

        var user = ConfigurationForm.AddField(incomingPanel, "Username", model.UserName);

        var security = new StandardComboBox();
        security.SetItems([new UiComboBoxItem("Tls", "TLS (usually port 993)"), new UiComboBoxItem("StartTls", "Required STARTTLS (usually port 143)")]);
        security.SelectedIndex = model.Security == TransportSecurity.StartTls ? 1 : 0;

        var authentication = new StandardComboBox();
        var loadedIncomingAuthentication = model.Authentication;
        authentication.SetItems(model.Authentication == AuthenticationMethod.Password
            ? [new UiComboBoxItem("Password", "Password or app password")]
            : [new UiComboBoxItem("Password", "Password or app password"), new UiComboBoxItem("Unsupported", $"{model.Authentication} (not available yet)")]);
        authentication.SelectedIndex = model.Authentication == AuthenticationMethod.Password ? 0 : 1;

        incomingPanel.AddChild(new FormRow(
            new FormField("Connection security", security),
            new FormField("Authentication (OAuth sign-in is not available yet)", authentication),
            0.5));

        var credentials = ConfigurationForm.AddSection(incomingPanel, "IMAP password", "Save your password or app password in this device’s credential store.");
        var password = ConfigurationForm.AddField(credentials, "Password / app password", string.Empty);
        password.IsPassword = true;
        password.MaxLength = 1280;
        var savePassword = new StandardButton { Text = "Save password" };
        var forgetPassword = new StandardButton { Text = "Forget saved password" };
        credentials.AddChild(FormSurface.ActionBar(savePassword, forgetPassword));

        var folderMapping = new StandardPanel { Spacing = 12 };
        ConfigurationForm.AddText(folderMapping, "Use exact folder names or leave them blank to use server defaults.");
        ConfigurationForm.AddText(folderMapping, "Refresh folders to read the server’s special-use roles. These settings affect navigation and leave Sent copies and server drafts alone.");
        var folderSent = ConfigurationForm.AddField(folderMapping, "Sent role override (exact mailbox name)", model.FolderSent);
        folderSent.MaxLength = 1024;
        var folderDrafts = ConfigurationForm.AddField(folderMapping, "Drafts role override (exact mailbox name)", model.FolderDrafts);
        folderDrafts.MaxLength = 1024;
        var folderArchive = ConfigurationForm.AddField(folderMapping, "Archive role override (exact mailbox name)", model.FolderArchive);
        folderArchive.MaxLength = 1024;
        var folderTrash = ConfigurationForm.AddField(folderMapping, "Trash role override (exact mailbox name)", model.FolderTrash);
        folderTrash.MaxLength = 1024;
        folderTrash.AccessibleName = "Trash role override";
        folderArchive.AccessibleName = "Archive role override";
        var folderJunk = ConfigurationForm.AddField(folderMapping, "Junk role override (exact mailbox name)", model.FolderJunk);
        folderJunk.MaxLength = 1024;
        var incomingCard = new Inset(incomingPanel, 12, 12);
        tabs.AddPage("incoming", "IMAP", incomingCard);

        // Outgoing mail — SMTP
        var outgoingPanel = new StandardPanel { Spacing = 12 };
        var smtpSetup = new StandardComboBox();
        smtpSetup.SetItems([new UiComboBoxItem("None", "Not configured"), new UiComboBoxItem("Smtp", "Configure SMTP")]);
        smtpSetup.SelectedIndex = model.ConfigureSmtp ? 1 : 0;
        ConfigurationForm.AddLabeledControl(outgoingPanel, "Outgoing mail setup", smtpSetup);

        var smtpFields = new StandardPanel { Spacing = 12 };
        outgoingPanel.AddChild(smtpFields);

        var smtpHost = new StandardEdit { Text = model.SmtpHost, MaxLength = 320 };
        var smtpPort = new StandardEdit { Text = model.SmtpPort, MaxLength = 320 };
        smtpFields.AddChild(new FormRow(
            new FormField("SMTP server (hostname only)", smtpHost),
            new FormField("SMTP port", smtpPort),
            0.72));

        var smtpUser = ConfigurationForm.AddField(smtpFields, "SMTP username", model.SmtpUserName);

        var smtpSecurity = new StandardComboBox();
        smtpSecurity.SetItems([new UiComboBoxItem("Tls", "TLS (usually port 465)"), new UiComboBoxItem("StartTls", "Required STARTTLS (usually port 587)")]);
        smtpSecurity.SelectedIndex = model.SmtpSecurity == TransportSecurity.StartTls ? 1 : 0;

        var smtpAuthentication = new StandardComboBox();
        var loadedSmtpAuthentication = model.SmtpAuthentication;
        // Preserve a previously stored unsupported mode; editing another field must not change its identity.
        smtpAuthentication.SetItems(model.SmtpAuthentication == AuthenticationMethod.Password
            ? [new UiComboBoxItem("Password", "Password or app password")]
            : [new UiComboBoxItem("Password", "Password or app password"), new UiComboBoxItem("Unsupported", $"{model.SmtpAuthentication} (not available yet)")]);
        smtpAuthentication.SelectedIndex = model.SmtpAuthentication == AuthenticationMethod.Password ? 0 : 1;

        smtpFields.AddChild(new FormRow(
            new FormField("SMTP connection security", smtpSecurity),
            new FormField("SMTP authentication (OAuth sign-in is not available yet)", smtpAuthentication),
            0.5));

        var smtpPassword = ConfigurationForm.AddField(smtpFields, "SMTP password / app password", string.Empty);
        smtpPassword.IsPassword = true;
        smtpPassword.MaxLength = 1280;
        var saveSmtpPassword = new StandardButton { Text = "Save SMTP password" };
        var forgetSmtpPassword = new StandardButton { Text = "Forget SMTP password" };
        var testSmtp = new StandardButton { Text = "Test SMTP sign-in" };
        smtpFields.AddChild(FormSurface.ActionBar(saveSmtpPassword, forgetSmtpPassword, testSmtp));
        ConfigurationForm.AddText(smtpFields, "Forget the SMTP password before removing outgoing setup.");

        var advanced = new StandardPanel { Spacing = 12 };
        var sentCopyHint = ConfigurationForm.AddText(advanced, "Enable outgoing mail in the SMTP tab to configure Sent copies.");
        var sentCopy = new StandardComboBox();
        sentCopy.SetItems([new UiComboBoxItem("None", "Not configured — no app copy"),
            new UiComboBoxItem("Provider", "Provider saves a copy automatically"),
            new UiComboBoxItem("Append", "Broiler.Mail appends one copy via IMAP")]);
        sentCopy.SelectedIndex = (int)model.SentCopyMode;
        ConfigurationForm.AddLabeledControl(advanced, "Sent-copy handling", sentCopy);
        var sentFolder = ConfigurationForm.AddField(advanced, "Sent folder path (exact IMAP path)", model.SentFolder);
        ConfigurationForm.AddText(advanced, "Use an existing folder only if your provider does not already save Sent mail. Failed or uncertain copies require review.");

        var outgoingCard = new Inset(outgoingPanel, 12, 12);
        tabs.AddPage("smtp", "SMTP", outgoingCard);

        tabs.AddPage("folders", "Folders", new Inset(folderMapping, 12, 12));
        tabs.AddPage("sent-copy", "Sent copies", new Inset(advanced, 12, 12));
        tabs.AddPage("aliases", "Aliases", new Inset(aliasSection, 12, 12));
        tabs.AddPage("defaults", "Defaults", new Inset(defaults, 12, 12));

        void SelectIncomingTab() => tabs.SelectTab("incoming");
        _focusFolderMapping = role =>
        {
            tabs.SelectTab("folders");
            var field = role switch
            {
                MailFolderRole.Archive => folderArchive,
                MailFolderRole.Trash => folderTrash,
                MailFolderRole.Sent => folderSent,
                MailFolderRole.Junk => folderJunk,
                _ => folderDrafts,
            };
            if (field.Session is { } session) FocusNavigation.FocusAndReveal(session, field);
        };
        void SelectOutgoingTab() => tabs.SelectTab("smtp");

        if (model.ConfigureSmtp && (model.OutgoingStep == OutgoingSetupStep.Test || model.OutgoingStep == OutgoingSetupStep.SavePassword || model.NextStep == AccountSetupStep.Ready))
            SelectOutgoingTab();

        var save = new StandardButton { Text = "Save account", IsDefault = true };
        var test = new StandardButton { Text = "Test connection" };
        var cancel = new StandardButton { Text = "Cancel test" };
        var status = new InlineFeedback();
        var surface = ConfigurationForm.NameFeedback(new FormSurface(panel, FormSurface.ActionBar(save, test, cancel), status));

        void RefreshState()
        {
            if (panel.IsDisposed || applyingProfile)
                return;
            foreach (var field in new[] { name, email, host, port, user })
                field.IsEnabled = model.CanSave;
            security.IsEnabled = model.CanSave;
            authentication.IsEnabled = model.CanSave;
            smtpSetup.IsEnabled = model.CanSave;
            smtpFields.Visibility = smtpSetup.SelectedIndex == 1 ? UiVisibility.Visible : UiVisibility.Collapsed;
            foreach (var field in new[] { smtpHost, smtpPort, smtpUser })
                field.IsEnabled = model.CanSave && smtpSetup.SelectedIndex == 1;
            smtpSecurity.IsEnabled = smtpAuthentication.IsEnabled = model.CanSave && smtpSetup.SelectedIndex == 1;
            smtpPassword.IsEnabled = model.CanSave && smtpSetup.SelectedIndex == 1;
            saveSmtpPassword.IsEnabled = forgetSmtpPassword.IsEnabled = model.CanManageSmtpPassword && smtpSetup.SelectedIndex == 1;
            sentCopyHint.Visibility = smtpSetup.SelectedIndex == 1 ? UiVisibility.Collapsed : UiVisibility.Visible;
            sentCopy.IsEnabled = model.CanSave && smtpSetup.SelectedIndex == 1;
            sentFolder.IsEnabled = sentCopy.IsEnabled && sentCopy.SelectedIndex == 2;
            folderSent.IsEnabled = model.CanSave;
            folderDrafts.IsEnabled = model.CanSave;
            signature.IsReadOnly = aliases.IsReadOnly = replySignature.IsReadOnly = !model.CanSave;
            defaultSender.IsEnabled = replySender.IsEnabled = replySignatureMode.IsEnabled = model.CanSave;
            replySignature.Visibility = model.UseSeparateReplySignature ? UiVisibility.Visible : UiVisibility.Collapsed;
            if (model.ValidationField is "DefaultSenderAddress" or "ReplySignature") tabs.SelectTab("defaults");
            if (model.ValidationField is "SenderAliases" or "SenderIdentities") tabs.SelectTab("aliases");
            folderArchive.IsEnabled = model.CanSave;
            folderTrash.IsEnabled = model.CanSave;
            folderJunk.IsEnabled = model.CanSave;
            save.IsEnabled = model.CanSave;
            password.IsEnabled = model.CanSave;
            savePassword.IsEnabled = forgetPassword.IsEnabled = model.CanManagePassword;
            test.IsEnabled = !model.IsWorkOffline && model.CanManagePassword && password.Text.Length == 0;
            // As for IMAP, typed text is never silently replaced by the saved secret: save it first.
            testSmtp.Visibility = model.SupportsOutgoingTest ? UiVisibility.Visible : UiVisibility.Collapsed;
            testSmtp.IsEnabled = model.CanTestOutgoing && model.HasSmtpPassword != false && smtpSetup.SelectedIndex == 1 && smtpPassword.Text.Length == 0;
            cancel.IsEnabled = model.CanCancelTest;
            bool returnFocus = !model.CanCancelTest && surface.Session?.FocusedElement == cancel;
            cancel.Visibility = model.CanCancelTest ? UiVisibility.Visible : UiVisibility.Collapsed;
            if (model.ValidationField is { } valField)
            {
                if (valField is "DisplayName" or "EmailAddress" or "Signature")
                    tabs.SelectTab("general");
                else if (valField.StartsWith("SentFolder", StringComparison.Ordinal))
                    tabs.SelectTab("sent-copy");
                else if (valField.StartsWith("OutgoingServer", StringComparison.Ordinal))
                    SelectOutgoingTab();
                else if (valField.StartsWith("FolderOverrides", StringComparison.Ordinal))
                    tabs.SelectTab("folders");
                else if (valField.StartsWith("IncomingServer", StringComparison.Ordinal))
                    SelectIncomingTab();
            }
            // Focus goes back to the test that ran, or to Test connection when that one cannot take it. The SMTP
            // test sits in the scrolling form, which may have scrolled away from it meanwhile.
            if (returnFocus && surface.Session is { } session)
            {
                if (model.LastTest == MailProtocol.Smtp)
                    SelectOutgoingTab();
                else
                    SelectIncomingTab();
                FocusNavigation.FocusAndReveal(session, model.LastTest == MailProtocol.Smtp && testSmtp.CanFocus ? testSmtp : test);
            }
            // A command that stays disabled once its work is done hands focus on: an SMTP test that found
            // no saved password to the SMTP password, which comes next. Focus stays while it runs.
            else if (!model.IsBusy && surface.Session is { } focusSession)
            {
                if (focusSession.FocusedElement == testSmtp)
                    SelectOutgoingTab();
                FocusNavigation.KeepFocusUsable(focusSession, surface, focusSession.FocusedElement == testSmtp ? smtpPassword : null);
            }
        }
        model.ProfileSelected += (_, _) =>
        {
            if (panel.IsDisposed) return;
            applyingProfile = true;
            name.Text = model.DisplayName; email.Text = model.EmailAddress;
            host.Text = model.Host; port.Text = model.Port; user.Text = model.UserName;
            security.SelectedIndex = model.Security == TransportSecurity.StartTls ? 1 : 0;
            loadedIncomingAuthentication = model.Authentication;
            authentication.SetItems(model.Authentication == AuthenticationMethod.Password
                ? [new UiComboBoxItem("Password", "Password or app password")]
                : [new UiComboBoxItem("Password", "Password or app password"), new UiComboBoxItem("Unsupported", $"{model.Authentication} (not available yet)")]);
            authentication.SelectedIndex = model.Authentication == AuthenticationMethod.Password ? 0 : 1;
            smtpSetup.SelectedIndex = model.ConfigureSmtp ? 1 : 0;
            smtpHost.Text = model.SmtpHost; smtpPort.Text = model.SmtpPort; smtpUser.Text = model.SmtpUserName;
            smtpSecurity.SelectedIndex = model.SmtpSecurity == TransportSecurity.StartTls ? 1 : 0;
            loadedSmtpAuthentication = model.SmtpAuthentication;
            smtpAuthentication.SetItems(model.SmtpAuthentication == AuthenticationMethod.Password
                ? [new UiComboBoxItem("Password", "Password or app password")]
                : [new UiComboBoxItem("Password", "Password or app password"), new UiComboBoxItem("Unsupported", $"{model.SmtpAuthentication} (not available yet)")]);
            smtpAuthentication.SelectedIndex = model.SmtpAuthentication == AuthenticationMethod.Password ? 0 : 1;
            sentCopy.SelectedIndex = (int)model.SentCopyMode; sentFolder.Text = model.SentFolder;
            folderSent.Text = model.FolderSent;
            folderDrafts.Text = model.FolderDrafts;
            folderArchive.Text = model.FolderArchive;
            folderTrash.Text = model.FolderTrash;
            folderJunk.Text = model.FolderJunk;
            signature.SetPlainText(model.Signature); aliases.SetPlainText(model.SenderAliases);
            defaultSender.Text = model.DefaultSenderAddress; replySender.SelectedIndex = model.ReplyFromReceivingAlias ? 1 : 0;
            replySignatureMode.SelectedIndex = model.UseSeparateReplySignature ? 1 : 0; replySignature.SetPlainText(model.ReplySignature);

            password.Text = smtpPassword.Text = "";
            applyingProfile = false; tabs.SelectTab("general"); RefreshState();
        };
        model.Changed += (_, _) => RefreshState();
        ConfigurationForm.BindFeedback(model, surface, status, new Dictionary<string, StandardEdit>
        {
            ["DisplayName"] = name, ["EmailAddress"] = email,
            ["IncomingServer.Host"] = host, ["IncomingServer.Port"] = port, ["IncomingServer.UserName"] = user,
            ["OutgoingServer.Host"] = smtpHost, ["OutgoingServer.Port"] = smtpPort, ["OutgoingServer.UserName"] = smtpUser,
            ["DefaultSenderAddress"] = defaultSender,
            ["SentFolder"] = sentFolder,
            ["FolderOverrides.Sent"] = folderSent,
            ["FolderOverrides.Drafts"] = folderDrafts,
            ["FolderOverrides.Archive"] = folderArchive,
            ["FolderOverrides.Trash"] = folderTrash,
            ["FolderOverrides.Junk"] = folderJunk,

        });
        defaultSender.TextChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        replySender.SelectionChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        replySignatureMode.SelectionChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        replySignature.DocumentChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        aliases.DocumentChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        signature.DocumentChanged += (_, _) => { if (!applyingProfile) { CaptureFields(); model.NotifyEdited(); } };
        password.TextChanged += (_, _) => RefreshState();
        smtpPassword.TextChanged += (_, _) => RefreshState();
        // Copying edits as they happen keeps the unsaved-changes step accurate.
        foreach (var field in new[] { name, email, host, port, user, smtpHost, smtpPort, smtpUser, sentFolder, folderSent, folderDrafts, folderArchive, folderTrash, folderJunk })
            field.TextChanged += (_, _) => { if (applyingProfile) return; CaptureFields(); model.NotifyEdited(); };
        security.SelectionChanged += (_, _) => UpdatePort(port, model.Security, security, MailProtocol.Imap);
        smtpSecurity.SelectionChanged += (_, _) => UpdatePort(smtpPort, model.SmtpSecurity, smtpSecurity, MailProtocol.Smtp);
        void UpdatePort(StandardEdit field, TransportSecurity previous, StandardComboBox combo, MailProtocol protocol)
        {
            if (applyingProfile) return;
            var nextSecurity = combo.SelectedIndex == 1 ? TransportSecurity.StartTls : TransportSecurity.Tls;
            applyingProfile = true;
            field.Text = AccountProfileViewModel.PortAfterSecurityChange(field.Text, previous, nextSecurity, protocol);
            applyingProfile = false;
            CaptureFields();
            model.NotifyEdited();
        }
        foreach (var combo in new[] { authentication, smtpAuthentication, sentCopy })
            combo.SelectionChanged += (_, _) => { if (applyingProfile) return; CaptureFields(); model.NotifyEdited(); };
        smtpSetup.SelectionChanged += (_, _) =>
        {
            if (applyingProfile) return;
            if (smtpSetup.SelectedIndex == 1)
                SelectOutgoingTab();
            CaptureFields();
            model.NotifyEdited();
            RefreshState();
        };
        sentCopy.SelectionChanged += (_, _) => RefreshState();
        void CaptureFields()
        {
            model.DisplayName = name.Text;
            model.EmailAddress = email.Text;
            model.Host = host.Text;
            model.Port = port.Text;
            model.UserName = user.Text;
            model.Security = security.SelectedIndex == 1 ? TransportSecurity.StartTls : TransportSecurity.Tls;
            model.Authentication = authentication.SelectedIndex == 0 ? AuthenticationMethod.Password : loadedIncomingAuthentication;
            model.ConfigureSmtp = smtpSetup.SelectedIndex == 1;
            model.SmtpHost = smtpHost.Text;
            model.SmtpPort = smtpPort.Text;
            model.SmtpUserName = smtpUser.Text;
            model.SmtpSecurity = smtpSecurity.SelectedIndex == 1 ? TransportSecurity.StartTls : TransportSecurity.Tls;
            model.SmtpAuthentication = smtpAuthentication.SelectedIndex == 0 ? AuthenticationMethod.Password : loadedSmtpAuthentication;
            model.SentCopyMode = (SentCopyMode)sentCopy.SelectedIndex;
            model.SentFolder = sentFolder.Text;
            model.FolderSent = folderSent.Text;
            model.FolderDrafts = folderDrafts.Text;
            model.FolderArchive = folderArchive.Text;
            model.FolderTrash = folderTrash.Text;
            model.FolderJunk = folderJunk.Text;
            model.Signature = signature.GetPlainText(); model.SenderAliases = aliases.GetPlainText();
            model.DefaultSenderAddress = defaultSender.Text; model.ReplyFromReceivingAlias = replySender.SelectedIndex == 1;
            model.UseSeparateReplySignature = replySignatureMode.SelectedIndex == 1; model.ReplySignature = replySignature.GetPlainText();

        }
        _clearPasswords = () => password.Text = smtpPassword.Text = "";
        _hasTypedPasswords = () => password.Text.Length > 0 || smtpSetup.SelectedIndex == 1 && smtpPassword.Text.Length > 0;
        _saveSetup = async () =>
        {
            if (!model.CanSave) return false;
            CaptureFields();
            bool needsImap = password.Text.Length > 0;
            bool needsSmtp = model.ConfigureSmtp && smtpPassword.Text.Length > 0;
            var result = await model.SaveSetupAsync(password.Text, needsSmtp ? smtpPassword.Text : "");
            if (result.ImapSaved) password.Text = "";
            if (result.SmtpSaved || result.ProfileSaved && !model.ConfigureSmtp) smtpPassword.Text = "";
            if (!result.ProfileSaved) return false;
            if (needsImap && !result.ImapSaved) FocusRetry(MailProtocol.Imap);
            else if (needsSmtp && !result.SmtpSaved) FocusRetry(MailProtocol.Smtp);
            return (!needsImap || result.ImapSaved) && (!needsSmtp || result.SmtpSaved);
        };
        void FocusRetry(MailProtocol protocol)
        {
            if (protocol == MailProtocol.Imap) SelectIncomingTab();
            else SelectOutgoingTab();
            var retry = protocol == MailProtocol.Imap ? savePassword : saveSmtpPassword;
            if (retry.Session is { } session) FocusNavigation.FocusAndReveal(session, retry);
        }
        save.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await SaveChangesAsync());
        saveSmtpPassword.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectOutgoingTab();
            CaptureFields();
            await model.RetryPasswordAsync(smtpPassword.Text, MailProtocol.Smtp, saved => { if (saved && !smtpPassword.IsDisposed) smtpPassword.Text = ""; });
        });
        forgetSmtpPassword.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectOutgoingTab();
            CaptureFields();
            smtpPassword.Text = string.Empty;
            await model.ForgetPasswordAsync(MailProtocol.Smtp);
        });
        savePassword.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectIncomingTab();
            CaptureFields();
            await model.RetryPasswordAsync(password.Text, MailProtocol.Imap, saved => { if (saved && !password.IsDisposed) password.Text = ""; });
        });
        forgetPassword.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectIncomingTab();
            CaptureFields();
            password.Text = string.Empty;
            await model.ForgetPasswordAsync();
        });
        test.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectIncomingTab();
            CaptureFields();
            if (password.Text.Length == 0) await model.TestConnectionAsync();
        });
        testSmtp.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            SelectOutgoingTab();
            CaptureFields();
            if (smtpPassword.Text.Length == 0) await model.TestOutgoingConnectionAsync();
        });
        cancel.Clicked += (_, _) => model.CancelConnectionTest();
        RefreshState();
        return surface;
    }
}
