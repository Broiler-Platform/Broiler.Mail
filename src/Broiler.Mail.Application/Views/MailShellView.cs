// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   63
// Annotated:        5/63
// Exempt:           55
// Human-reviewed:   0/63
// IP risk:          Low
// Security risk:    Medium
// Criteria:         4/0
// Resource impact:  7/10 max
// Unverified:       63
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.UI.Forms;
using Broiler.UI.Forms.Standard;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Label;
using Broiler.UI.Label.Standard;
using Broiler.UI.Panel;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.AboutDialog.Standard;
using Broiler.UI.Dialog;
using Broiler.UI.Dialog.Standard;
using Broiler.UI.Menu;
using Broiler.UI.Menu.Standard;
using Broiler.UI.Window;
using Broiler.UI.ScrollView;
using Broiler.UI.ScrollView.Standard;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Text;
using Broiler.UI.Window.Standard;
using Broiler.UI.Standard;
using Broiler.UI;
using Broiler.Mail.Application.Preview;

namespace Broiler.Mail.Application.Views;

/// <summary>Single-account inbox, reading pane, and configuration workflow.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=7; Fingerprint=126B98
// Hairs-Falsified-If: PrepareCloseAsync completes true without waiting for Composer.PrepareCloseAsync, so the window may close before the draft reaches storage
// Hairs-Human:        PENDING
public sealed class MailShellView : IDisposable
{
    private readonly MailShellViewModel _model;
    private readonly Action<Uri>? _openUrl;
    private readonly AccountProfileView _accountView;
    internal void ShowFolderMapping(MailFolderRole role)
    {
        if (ShowView("account")) _accountView.FocusFolderMapping(role);
    }
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=7; Fingerprint=AD8622
    // Hairs-Falsified-If: with an unconfigured account the Account setup dialog is not opened
    // Hairs-Human:        PENDING
    public MailShellView(MailShellViewModel model, IInlineHtmlPreviewHost? htmlPreview = null, MessageDateFormatter? dates = null, Action<Uri>? openUrl = null, IMailFilePicker? files = null, bool modelessComposer = false, ICompactTouchMailHost? touchHost = null)
    {
        _model = model;
        CompactTouchMode = touchHost is not null;
        _modelessComposer = modelessComposer;
        _openUrl = openUrl;
        Window = new StandardWindow { Title = model.Title };
        // One picker for every view. The default is the desktop file dialog, presented over the open form or the window.
        Files = files ?? (_ownedFileDialogs = new MailFileDialogs(() => (UiWindow?)ActiveDialog ?? Window,
            attachmentOwner: () => (UiWindow?)ComposeWindow ?? ActiveDialog ?? (UiWindow)Window));
        Window.ApplyTheme(StandardControlPaint.Theme);
        var layout = _layout;
        // Literal: statuses carry addresses and server text, where '&' is a character, not an access key.
        var status = Footer = new StandardLabel { Text = model.Status, Wrapping = UiTextWrapping.Wrap, UseMnemonic = false };
        Menu = CreateMenu();
        var menuRow = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        layout.AddChild(menuRow);
        layout.SetDock(menuRow, UiDock.Top);
        if (model.Accounts is { } accounts)
        {
            accounts.CanChangeView = () => ActiveAboutDialog is null && ActiveFileDialog is null &&
                (ActiveDialog is null || ActiveViewId is "manage-accounts" or "account-activity" or "removed-account-mail");
            var selection = new AccountSelectionView(accounts, () => ShowView("account"), model.AccountReceives) { Shell = this }.CreateContent();
            AccountSelectionContent = selection;
            if (!CompactTouchMode) { layout.AddChild(selection); layout.SetDock(selection, UiDock.Top); }
        }
        // Keep the status clear of the window edges.
        var footer = _footer = new Inset(status, 12, FooterPadding);
        var statusRow = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        var connectionMode = ConnectionMode = new StandardButton { AccessibleName = "Work offline", PaddingX = 8, PaddingY = 3 };
        connectionMode.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
            await model.SetWorkOfflineAsync(!model.Inbox.IsWorkOffline));
        statusRow.AddChild(connectionMode); statusRow.SetDock(connectionMode, UiDock.Right);
        statusRow.AddChild(footer);
        layout.AddChild(statusRow);
        layout.SetDock(statusRow, UiDock.Bottom);

        Inbox = new InboxView(model.Inbox, htmlPreview, dates, model.Compose, model.Settings) { Shell = this, Contacts = model.ReaderContacts };
        var inboxContent = Inbox.CreateContent();
        _contents.Add("inbox", inboxContent);
        var settings = model.Settings.Settings;
        Workspace = new(new(new MailNavigationTreeDataSource(), NavigateAsync, model.Inbox, RunFolderContextAsync),
            settings.NavigationRailWidth, settings.IsNavigationRailCollapsed, CompactTouchMode);
        if (CompactTouchMode && AccountSelectionContent is { } accountControls) Workspace.Rail.AddAccountControls(accountControls);
        Workspace.DrawerChanged += Inbox.RefreshViewing;
        Workspace.PreferencesChanged += () =>
        {
            _ = model.Settings.RememberNavigationAsync(Workspace.RailWidth, Workspace.IsRailCollapsed);
            _refreshCommands?.Invoke();
        };
        menuRow.AddChild(Workspace.Folders);
        menuRow.SetDock(Workspace.Folders, CompactTouchMode ? UiDock.Left : UiDock.Right);
        menuRow.AddChild(ReturnToDraft);
        menuRow.SetDock(ReturnToDraft, UiDock.Right);
        ReturnToDraft.Clicked += (_, _) => ShowView("compose");
        menuRow.AddChild(Menu);
        if (CompactTouchMode)
        {
            menuRow.SetDock(Menu, UiDock.Right);
            var search = new StandardButton { Text = "⌕", AccessibleName = "Search saved mail", PaddingX = 0, PreferredSize = new BSize(48, 48) };
            search.Clicked += (_, _) =>
            {
                if (ActiveViewId == "inbox" && Inbox.HideSearch()) return;
                if (ShowView("inbox")) Inbox.ShowSearch();
            };
            menuRow.AddChild(search);
            menuRow.SetDock(search, UiDock.Right);
            var title = new StandardLabel { UseMnemonic = false, TextStyle = StandardTextStyle.Subtitle };
            menuRow.AddChild(new Inset(title, 8, 8));
            void UpdateTitle() => title.Text = _workspaceId switch
            {
                "unified" => "Unified inbox", "originals" => "Saved originals", "outbox" => "Outbox",
                _ => model.Inbox.SelectedMailboxId == "INBOX" ? "Inbox" : model.Inbox.SelectedMailboxId.Split('/')[^1],
            };
            model.Inbox.Changed += (_, _) => UpdateTitle();
            _mobileTitle = UpdateTitle;
            UpdateTitle();
        }
        Workspace.AddPage(inboxContent);
        // Again after the inbox view, which updates its reader on the same event, so Save message as .eml… follows it.
        model.Inbox.Changed += (_, _) => _refreshCommands?.Invoke();
        _refreshCommands?.Invoke();
        var account = _accountView = new AccountProfileView(model.Account);
        _contents.Add("account", account.CreateContent());
        var settingsView = new SettingsView(model.Settings, Files, model.Inbox, touchHost);
        _contents.Add("settings", settingsView.CreateContent());
        _showShortcutHelp = () => settingsView.SelectShortcuts?.Invoke();
        var composer = Composer = new ComposerView(model.Composer, model.Inbox, model.Compose, Files);
        _contents.Add("compose", composer.CreateContent(supportsInlineReply: true));
        Outbox = new OutboxView(model.Composer, () => { if (!_disposing && ActiveViewId == "outbox") ShowView("compose"); });
        _contents.Add("outbox", Outbox.CreateContent());
        SavedOriginals = new SavedOriginalsView(model.Inbox.SourceExports, htmlPreview as ILocalOriginalHtmlHost, Files, autoLoad: true); SavedOriginals.SetAccount(model.CurrentAccount);
        _contents.Add("originals", SavedOriginals);
        UnifiedInbox = new UnifiedSavedInboxView(model.Inbox.LocalCache, OpenInAccountInboxAsync);
        void UpdateUnifiedAccounts() => UnifiedInbox.SetAccounts(model.Accounts?.Profiles ?? (model.CurrentAccount is {} current ? [current] : []));
        UpdateUnifiedAccounts(); _contents.Add("unified", UnifiedInbox);
        model.Account.Changed += (_,_) => UpdateUnifiedAccounts();
        if (model.Accounts is {} collection) collection.Changed += (_,_) => UpdateUnifiedAccounts();
        model.Account.Changed += (_,_) => SavedOriginals.SetAccount(model.CurrentAccount);
        foreach (var id in new[] { "outbox", "originals", "unified" }) Workspace.AddPage(_contents[id]);
        Workspace.ShowPage(inboxContent);
        model.Inbox.Changed += (_, _) => RefreshNavigation();
        model.Composer.Changed += (_, _) => RefreshNavigation();
        if (model.Accounts is { } profiles) profiles.Changed += (_, _) =>
        {
            RefreshNavigation();
            LoadOtherFolderLists();
        };
        RefreshNavigation();
        if (model.Account.Profile is null) ActiveViewId = "account";
        _refreshStatus = RefreshStatus;
        void RefreshStatus()
        {
            if (status.IsDisposed) return;
            if (ActiveViewId == "account" && ActiveDialog is { IsDisposed: false } accountDialog)
                accountDialog.Title = AccountDialogTitle;
            string text = ActiveViewId switch
            {
                // A problem is explained below the form's buttons; the footer names it and points there.
                "account" => IsProblem(model.Account.StatusKind) ? $"{model.Account.StatusSummary} {DetailsBelow}"
                    : !string.IsNullOrEmpty(model.Account.Status) ? model.Account.Status
                    : model.Account.NextStep == AccountSetupStep.Ready ? "This account is ready to receive mail."
                    : "",
                "outbox" => model.Composer.OutboxNotice,
                "unified" => "Saved inbox mail across configured accounts.",
                "originals" => "Saved originals for the selected account.",
                "settings" => IsProblem(model.Settings.StatusKind) ? $"{model.Settings.StatusSummary} {DetailsBelow}"
                    : string.IsNullOrEmpty(model.Settings.Status) ? "Saved appearance and inbox spacing apply immediately. The window reopens at its last size and position." : model.Settings.Status,
                // Informational composer messages appear only here; the composer shows the others inline,
                // and the footer points to a problem there as the other forms do.
                "compose" or "inbox" when ActiveViewId == "compose" || IsInlineReplyOpen => !string.IsNullOrEmpty(model.Composer.Status) && model.Composer.StatusKind == FeedbackKind.Information && !model.Composer.IsBusy
                    ? model.Composer.Status
                    : IsProblem(model.Composer.StorageKind) ? $"The draft is not saved. {DetailsBelow}"
                    : IsProblem(model.Composer.StatusKind) && !string.IsNullOrEmpty(model.Composer.Status) ? $"The draft has a problem. {DetailsBelow}"
                    : model.Composer.StorageStatus,
                _ => InboxStatus(model.Inbox, Inbox),
            };
            status.Text = ActiveViewId == "inbox" && model.Inbox.FolderDiscoveryNotice is { } notice &&
                !model.Inbox.IsBusy && !model.Inbox.StatusIsAboutMessage ? notice : text;
            connectionMode.Text = model.Inbox.IsWorkOffline ? "Offline" : "Online";
            connectionMode.AccessibleName = model.Inbox.IsWorkOffline ? "Go online" : "Work offline";
            connectionMode.ToolTipText = connectionMode.AccessibleName;
        }
        model.Compose.Requested += (_, e) =>
        {
            var session = Window.Session;
            var focused = session?.FocusedElement;
            if (ActiveViewId == "inbox" && ComposeWindow is null && !Workspace.DrawerOpen && e.Kind is (CompositionKind.Reply or CompositionKind.ReplyAll))
            {
                if (e.Started && model.Inbox.Body is { } original && model.Composer.DraftId is { } draft)
                    _inlineReply = (original.Key, draft, e.Kind.Value);
                if (TryOpenInlineReply()) return;
            }
            if (!ShowDialogView("compose")) return;
            if (focused is not null && focused.IsDescendantOf(inboxContent)) _readerFocus = focused;
            var target = e.Focus == CompositionFocus.Recipients ? composer.Recipients : composer.Body;
            var activeSession = ComposeWindow?.Session ?? ActiveDialog?.Session ?? session;
            if (activeSession is not null && target is not null) FocusNavigation.FocusAndReveal(activeSession, target);
        };
        model.Inbox.Changed += (_, _) =>
        {
            if (IsInlineReplyOpen && model.Inbox.SelectedMessage?.Key != _inlineReply?.Message)
                CloseInlineReply();
            RefreshStatus();
        };
        // Opening a message, Back, or a resize hides or shows a pane. A resize does so during layout,
        // after the footer was laid out, so the new text waits until after that frame and is laid out
        // in the next one.
        Inbox.PanesChanged += (_, _) =>
        {
            if (Window.Session is { } session) session.Dispatcher.Post(RefreshStatus);
            else RefreshStatus();
        };
        model.Account.Changed += (_, _) => RefreshStatus();
        model.Settings.Changed += (_, _) => RefreshStatus();
        model.Composer.Changed += (_, _) =>
        {
            if (_inlineReply is { } reply && model.Composer.DraftId != reply.Draft)
            {
                CloseInlineReply();
                _inlineReply = null;
            }
            RefreshStatus();
        };
        RefreshStatus();
        layout.AddChild(_parked);
        foreach (var id in new[] { "account", "settings", "compose" }) _parked.AddChild(_contents[id]);
        layout.AddChild(_composeSpace);
        layout.SetDock(_composeSpace, UiDock.Right);
        layout.AddChild(Workspace);
        Window.AddChild(new MeasuredContent(layout, size =>
        {
            UpdateComposerPlacement(size);
            Workspace.UpdateNavigationButton(new BSize(Math.Max(0, size.Width - _composeSpace.Width), size.Height));
            double line = BTextMeasurer.GetLineHeight(Menu.Font);
            double height = Math.Max(CompactTouchMode ? 48 : 28, line + 8);
            Workspace.Folders.PreferredSize = new BSize(CompactTouchMode ? 48 : 0, height);
            connectionMode.PreferredSize = new BSize(CompactTouchMode ? 48 : 0, Math.Max(CompactTouchMode ? 48 : 22, line));
            if (CompactTouchMode) { ApplyTouchTargets(layout); ApplyTouchTargets(Workspace.Rail); }
            if (Menu.MenuBarHeight != height)
            {
                Menu.MenuBarHeight = height;
                Menu.ItemHeight = Math.Max(CompactTouchMode ? 48 : 26, line + 6);
                Menu.InvalidateMeasure();
            }
            if (ActiveDialog is { } dialog)
            {
                dialog.TitleFont = StandardControlPaint.GetTheme(Window).FontBody;
                dialog.TitleBarHeight = Math.Max(28, BTextMeasurer.GetLineHeight(dialog.TitleFont) + 8);
            }
            if (ActiveDialog is { IsBrokenOut: false } && size != _ownerSize) ActiveDialog.SetPlacement(DialogPlacement(size));
            if (ActiveAboutDialog is { IsBrokenOut: false } about && size != _ownerSize)
            {
                double aboutWidth = Math.Min(about.PreferredSize.Width, Math.Max(0, size.Width - 32));
                double aboutHeight = Math.Min(about.PreferredSize.Height, Math.Max(0, size.Height - 32));
                about.SetPlacement(new BRect(Math.Max(0, (size.Width - aboutWidth) / 2), Math.Max(0, (size.Height - aboutHeight) / 2), aboutWidth, aboutHeight));
            }
            if (size != _ownerSize) _ownedFileDialogs?.Reposition(size);
            _ownerSize = size;
        }));
    }

    private UiElement? _readerFocus;
    private readonly Action _showShortcutHelp;
    internal void ShowShortcutHelp()
    {
        if (ShowView("settings")) _showShortcutHelp();
    }
    private UiElement? _inlineReturnFocus;
    private (MailMessageKey Message, Guid Draft, CompositionKind Kind)? _inlineReply;
    private readonly Dictionary<string, UiElement> _contents = [];
    public bool CompactTouchMode { get; }
    public bool CloseFolderDrawer() => Workspace.CloseDrawer();
    private Action? _mobileTitle;

    private readonly Dictionary<string, (string Title, Func<bool> Available, Action? Closed, Action? Opened, UiMenuItem Item)> _inboxDialogs = [];

    internal void RegisterInboxDialog(string id, string title, UiElement content, Func<bool> available, Action? closed = null, Action? opened = null, bool accountTool = false)
    {
        var scroll = new StandardScrollView { Constraint = UiScrollConstraint.ConstrainWidth, FocusWhenScrollable = true, AccessibleName = title };
        scroll.AddChild(new Inset(content, 12, 8));
        _contents.Add(id, scroll);
        var item = new UiMenuItem(id, title + "…") { IsEnabled = available() };
        _inboxDialogs.Add(id, (title, available, closed, opened, item));
        _parked.AddChild(scroll);
        var group = accountTool ? _accountMenu : _mailboxMenu;
        group.Children.Add(item);
        group.IsEnabled = true;
    }
    private readonly Dictionary<string, (UiScrollView Scroll, BPoint Offset)[]> _scrollOffsets = [];
    private readonly StandardPanel _layout = new() { LayoutMode = UiPanelLayoutMode.Dock };
    // Keep forms alive and themed between presentations, including unsaved fields and scroll positions.
    private readonly UiMenuItem _accountMenu = new("account-tools", "Accounts") { IsEnabled = false };
    private readonly UiMenuItem _mailboxMenu = new("mailbox-tools", "Mailbox and message") { IsEnabled = false };
    private readonly StandardPanel _parked = new() { Visibility = UiVisibility.Collapsed };
    private readonly Inset _footer;
    private readonly Action _refreshStatus;
    private readonly bool _modelessComposer;
    private readonly ComposerSpace _composeSpace = new();
    internal StandardButton ReturnToDraft { get; } = new() { Text = "Return to draft", Visibility = UiVisibility.Collapsed };
    private UiElement? _composeFocus;
    private bool _disposing;

    private sealed class ComposerSpace : UiElement
    {
        public double Width { get; set; }
        protected override BSize MeasureCore(BSize availableSize) => new(Math.Min(Width, availableSize.Width), 0);
    }
    private BSize _ownerSize;
    private StandardButton? _dialogClose;
    private readonly MailFileDialogs? _ownedFileDialogs;

    /// <summary>Attaches the shell and opens setup or a recovered draft when necessary.</summary>
    public void Attach(UiSession session)
    {
        session.AddRoot(Window);
        var initial = ActiveViewId;
        ActiveViewId = "inbox";
        ShowView(initial);
        LoadOtherFolderLists();
    }

    private string _workspaceId = "inbox";
    private readonly Dictionary<AccountId, IReadOnlyList<MailFolder>> _knownFolders = [];
    private readonly HashSet<AccountId> _requestedFolderLists = [];
    private bool _changingFolder;

    private void LoadOtherFolderLists()
    {
        if (_disposing || Window.Session is not { IsDisposed: false } session ||
            _model.Inbox.LocalCache is not IMailFolderCache cache || _model.Accounts is not { } accounts) return;
        foreach (var account in accounts.Profiles)
        {
            if (account.Id == _model.CurrentAccount?.Id || !_requestedFolderLists.Add(account.Id)) continue;
            _ = LoadAsync(account.Id);
        }

        async Task LoadAsync(AccountId id)
        {
            IReadOnlyList<MailFolder>? folders;
            try { folders = await Task.Run(() => cache.ReadDiscoveredFoldersAsync(id)).ConfigureAwait(false); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ObjectDisposedException)
            { return; }
            if (folders is null) return;
            try
            {
                session.Dispatcher.Post(() =>
                {
                    if (_disposing || _model.CurrentAccount?.Id == id ||
                        !accounts.Profiles.Any(profile => profile.Id == id) || _knownFolders.ContainsKey(id)) return;
                    _knownFolders[id] = folders;
                    RefreshNavigation();
                });
            }
            catch (ObjectDisposedException) { }
        }
    }
    private bool _starredWorkspace;
    internal MailWorkspaceLayout Workspace { get; }

    private void RefreshNavigation()
    {
        if (_disposing) return;
        var current = _model.CurrentAccount;
        var inbox = _model.Inbox;
        var composer = _model.Composer;
        if (current is not null) _knownFolders[current.Id] = inbox.Folders;
        if (_model.Accounts is { } collection)
            foreach (var removed in _knownFolders.Keys.Where(id => !collection.Profiles.Any(profile => profile.Id == id)).ToArray())
            {
                _knownFolders.Remove(removed);
                _requestedFolderLists.Remove(removed);
            }
        var accounts = _model.Accounts?.Profiles ?? (current is null ? [] : [current]);
        var folders = accounts.Select(profile =>
        {
            bool active = profile.Id == current?.Id;
            var known = _knownFolders.GetValueOrDefault(profile.Id) ?? [];
            var roles = active ? inbox.FolderRoles : MailFolderRoles.Resolve(profile.FolderOverrides, known);
            var records = active ? composer.NavigationOutboxRecords : [];
            return new MailNavigationAccount(profile, known, roles,
                active && inbox.SelectedMailboxId == "INBOX" && !inbox.IsSearchActive ? inbox.Messages.Count(message => !message.IsRead) : 0,
                active ? composer.SavedDrafts.Count : 0,
                records.Count(row => row.IsInProgress || row.IsUnsent || row.NeedsReview), records.Any(row => row.NeedsReview));
        }).ToArray();
        Workspace.Rail.Source.Update(folders, inbox.LocalCache is not null, inbox.SourceExports is IAccountSourceExportCatalog, inbox.SupportsLocalSearch);
        var selected = _workspaceId switch
        {
            "outbox" => MailNavigationTreeDataSource.Id(composer.SelectedOutboxFilter == OutboxFilter.Unsent ? MailDestination.Drafts : MailDestination.Outbox, current?.Id),
            "originals" => MailNavigationTreeDataSource.Id(MailDestination.Originals, current?.Id),
            "unified" => MailNavigationTreeDataSource.Id(MailDestination.Unified),
            _ when _starredWorkspace && inbox.IsSearchActive => MailNavigationTreeDataSource.Id(MailDestination.Starred, current?.Id),
            _ => MailNavigationTreeDataSource.Id(MailDestination.Folder, current?.Id, inbox.SelectedMailboxId),
        };
        Workspace.Rail.Select(selected);
    }

    private async Task<bool> SelectAccountAsync(AccountId id)
    {
        if (_model.CurrentAccount?.Id == id) return true;
        if (_model.Accounts is not { CanSwitch: true } accounts) return false;
        await accounts.SwitchAsync(id);
        if (_model.CurrentAccount?.Id != id) return false;
        await _model.Inbox.CacheLoadTask;
        return _model.CurrentAccount?.Id == id;
    }

    private async Task RunFolderContextAsync(MailNavigationTarget target, string command)
    {
        if (_disposing || _changingFolder || ActiveDialog is not null || ActiveAboutDialog is not null || ActiveFileDialog is not null) return;
        _changingFolder = true;
        try
        {
            if (target.Account is { } account && !await SelectAccountAsync(account)) return;
            var inbox = _model.Inbox;
            switch (command)
            {
                case "receive" when target.Mailbox is { } folder && !inbox.IsBusy && !inbox.IsWorkOffline:
                    if (inbox.SelectFolder(folder))
                    {
                        Workspace.CloseDrawer();
                        ShowView("inbox");
                        await inbox.ReceiveAsync();
                    }
                    break;
                case "offline" when target.Mailbox is { } folder: await inbox.ToggleOfflineFolderAsync(folder); break;
                case "pin" when target.Mailbox is { } folder: await inbox.TogglePinnedFolderAsync(folder); break;
                case "startup" when target.Mailbox is { } folder: await inbox.SetStartFolderAsync(folder); break;
                case "refresh": await inbox.RefreshFoldersAsync(); break;
                case "account": Workspace.CloseDrawer(); ShowView("account"); break;
            }
        }
        finally { _changingFolder = false; }
    }

    private async Task NavigateAsync(MailNavigationTarget target)
    {
        if (_disposing || _changingFolder || ActiveDialog is not null || ActiveAboutDialog is not null || ActiveFileDialog is not null) return;
        _changingFolder = true;
        try
        {
            if (target.Account is { } account && !await SelectAccountAsync(account)) return;
            Workspace.CloseDrawer();
            _starredWorkspace = target.Destination == MailDestination.Starred;
            var inbox = _model.Inbox;
            switch (target.Destination)
            {
                case MailDestination.Folder:
                    ShowView("inbox");
                    inbox.SelectFolder(target.Mailbox!, refreshOnline: true);
                    break;
                case MailDestination.Drafts or MailDestination.Outbox:
                    _model.Composer.SetOutboxFilter(target.Destination == MailDestination.Drafts ? OutboxFilter.Unsent : OutboxFilter.All);
                    ShowView("outbox");
                    break;
                case MailDestination.Originals:
                    ShowView("originals");
                    break;
                case MailDestination.Unified:
                    ShowView("unified");
                    break;
                case MailDestination.Starred:
                    ShowView("inbox");
                    if (inbox.IsSearchActive) await inbox.ClearSearchAsync();
                    inbox.SetSearchText("");
                    inbox.SetSearchSenderText("");
                    inbox.SetSearchFilters(null, true, null);
                    inbox.SetSearchReceivedWithinDays(null);
                    inbox.SetSearchAllSavedFolders(true);
                    await inbox.SearchSavedHeadersAsync();
                    break;
            }
        }
        finally { _changingFolder = false; }
    }

    private async Task OpenInAccountInboxAsync(UnifiedSavedInboxRow row)
    {
        if (_changingFolder || _disposing || ActiveViewId != "unified") return;
        _changingFolder = true;
        try
        {
            if (!await SelectAccountAsync(row.Account.Id) || ActiveViewId != "unified") return;
            if (!_model.Inbox.SelectFolder("INBOX")) return;
            await _model.Inbox.CacheLoadTask;
            if (ActiveViewId != "unified" || _model.CurrentAccount?.Id != row.Account.Id) return;
            ShowWorkspace("inbox", focus: false);
            var reading = _model.Inbox.SelectCachedInboxMessageAsync(row.Message);
            Inbox.OpenReaderForReply();
            await reading;
        }
        finally { _changingFolder = false; }
    }

    private static bool IsWorkspace(string id) => id is "inbox" or "outbox" or "originals" or "unified";

    private void ShowWorkspace(string id, bool focus)
    {
        Workspace.CloseDrawer();
        bool changed = _workspaceId != id;
        _workspaceId = ActiveViewId = id;
        Window.Session?.Dispatcher.Post(Inbox.RefreshViewing);
        _mobileTitle?.Invoke();
        Workspace.ShowPage(GetContent(id));
        if (changed) CloseInlineReply(restoreFocus: false);
        else if (id == "inbox" && focus) CloseInlineReply();
        SavedOriginals.SetActive(id == "originals");
        UnifiedInbox.SetActive(id == "unified");
        RefreshNavigation();
        _refreshStatus();
        _refreshCommands?.Invoke();
        if (focus && changed && Window.Session is { } session) session.Dispatcher.Post(() =>
        {
            if (_disposing || ActiveViewId != id || ActiveDialog is not null) return;
            session.RenderFrame();
            session.SetFocus(MailKeyboardNavigation.TabStops(GetContent(id)).FirstOrDefault() ?? Menu);
        });
    }

    /// <summary>Switches workspace pages or opens a configuration or composition dialog.</summary>
    public bool ShowView(string id) =>
        (id == "compose" && TryOpenInlineReply()) || ShowDialogView(id);

    private string AccountDialogTitle
    {
        get
        {
            string email = (_model.Account.Profile?.EmailAddress ?? _model.Account.EmailAddress).Trim();
            return email.Length == 0 ? "Account" : $"Account — {email}";
        }
    }

    private bool ShowDialogView(string id, bool accountReady = false)
    {
        if (!_contents.ContainsKey(id)) return false;
        if (id == "compose" && _modelessComposer) return ShowModelessComposer();
        if (!accountReady && id == "account" && ComposeWindow is not null && ActiveDialog is null)
            return OpenAccountWithDraft();
        if (_inboxDialogs.TryGetValue(id, out var inboxDialog) && !inboxDialog.Available()) return false;
        // While a file dialog is open over a form, nothing replaces that form underneath it.
        if (ActiveFileDialog is not null) return ActiveViewId == id;
        if (IsWorkspace(id))
        {
            if ((ActiveDialog is not null || ActiveAboutDialog is not null) && !CloseDialog()) return false;
            if (ComposeWindow is { IsBrokenOut: false } compose && _ownerSize.Width < DockComposerWidth)
                HideComposer(compose);
            ShowWorkspace(id, focus: true);
            return true;
        }
        if (Window.Session is not { } session) { ActiveViewId = id; return true; }
        if (ActiveDialog is not null && ActiveViewId == id) return true;
        string previousView = ActiveViewId;
        if (ActiveDialog is not null || ActiveAboutDialog is not null)
        {
            if (!CloseDialog()) return false;
        }
        else CloseInlineReply();
        if (ComposeWindow is { IsBrokenOut: true }) ActivateInboxHost?.Invoke();

        RememberReaderFocus();
        var content = GetContent(id);
        var offsets = _scrollOffsets.GetValueOrDefault(id) ?? [];
        _scrollOffsets.Remove(id);
        _parked.RemoveChild(content);
        var dialog = new StandardDialog
        {
            Title = inboxDialog.Title ?? id switch { "account" => AccountDialogTitle, "settings" => "Settings", "outbox" => "Outbox", "originals" => "Saved originals", "unified" => "Unified saved inbox", _ => "Compose message" },
            PreferredSize = new BSize(940, 680), Padding = 0,
            BreakOutMode = UiWindowBreakOutMode.Automatic,
        };
        var body = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        var close = _dialogClose = new StandardButton { Text = "Close", AccessibleName = "Close dialog and return to inbox" };
        close.Clicked += (_, _) => CloseDialog();
        if (id == "account") AddAccountCloseGuard(dialog, body, close);
        var actions = new StandardPanel { LayoutMode = UiPanelLayoutMode.Stack, StackOrientation = UiStackOrientation.Horizontal };
        actions.AddChild(close);
        var actionsInset = new Inset(actions, 12, 4);
        body.AddChild(actionsInset);
        body.SetDock(actionsInset, UiDock.Bottom);
        bool moveFooter = inboxDialog.Title is null;
        var statusHost = _footer.Parent!;
        BSize footerBeforeDialog = _footer.DesiredSize;
        if (moveFooter)
        {
            statusHost.RemoveChild(_footer);
            var placeholder = new FooterSpace(footerBeforeDialog);
            statusHost.AddChild(placeholder);
            body.AddChild(_footer);
            dialog.Closing += (_, e) => { if (!e.Cancel) { statusHost.RemoveChild(placeholder); placeholder.Dispose(); } };
            body.SetDock(_footer, UiDock.Bottom);
        }
        body.AddChild(content);
        if (CompactTouchMode) ApplyTouchTargets(body);
        dialog.AddChild(new MeasuredContent(body, measureLimit: () =>
            dialog.IsBrokenOut || dialog.Placement.IsEmpty
                ? null
                : new BSize(dialog.Placement.Width, Math.Max(0, dialog.Placement.Height - dialog.TitleBarHeight))));
        ActiveViewId = id;
        Window.Session?.Dispatcher.Post(Inbox.RefreshViewing);
        ActiveDialog = dialog;
        _model.Accounts?.RefreshAvailability();
        // Detach persistent controls before UiWindow.Close disposes the dialog's children.
        dialog.Closing += (_, e) =>
        {
            if (e.Cancel) return;
            if (id == "settings") _model.Settings.Storage?.CancelMaintenanceConfirmation();
            _scrollOffsets[id] = Descendants(content).OfType<UiScrollView>()
                .Where(scroll => !scroll.IsDisposed)
                .Select(scroll => (scroll, scroll.Offset))
                .ToArray();
            body.RemoveChild(content);
            _parked.AddChild(content);
            if (moveFooter)
            {
                body.RemoveChild(_footer);
                statusHost.AddChild(_footer);
            }
        };
        dialog.Closed += (_, _) =>
        {
            ActiveDialog = null;
            _dialogClose = null;
            ActiveViewId = _workspaceId;
            Window.Session?.Dispatcher.Post(Inbox.RefreshViewing);
            inboxDialog.Closed?.Invoke();
            _model.Accounts?.RefreshAvailability();
            if (_disposing || session.IsDisposed) return;
            session.SetFocus(_readerFocus is { CanFocus: true } ? _readerFocus : Menu);
            _readerFocus = null;
            _refreshStatus();
        };
        _refreshStatus();
        _ = dialog.ShowModal(Window, DialogPlacement(_ownerSize == BSize.Empty ? session.Host.ViewportSize : _ownerSize));
        var activeSession = dialog.Session ?? session;
        StandardThemeController.ApplyToSubtree(dialog, StandardControlPaint.GetTheme(Window));
        session.RenderFrame();
        if (activeSession != session) activeSession.RenderFrame();
        foreach (var (scroll, offset) in offsets)
        {
            bool disposed = scroll.IsDisposed;
            bool attached = scroll == content || scroll.IsDescendantOf(content);
            if (disposed || !attached)
            {
                MailLogger.Debug("Navigation",
                    $"Scroll position skipped | from_view={previousView} | to_view={id} | disposed={disposed} | attached={attached}");
                continue;
            }
            try
            {
                scroll.SetOffset(offset);
            }
            catch (ObjectDisposedException)
            {
                MailLogger.Warning("Navigation",
                    $"Scroll position failed | from_view={previousView} | to_view={id} | disposed={scroll.IsDisposed} | attached={attached}");
                throw;
            }
        }
        activeSession.RenderFrame();
        // Start in the form, not on the Close button below it: the first enabled control of the
        // content (Account's first field, Settings' Theme). A view that knows better, such as Compose
        // choosing To or the body, moves focus again when it opens.
        var first = MailKeyboardNavigation.TabStops(content).FirstOrDefault(stop => stop is not UiScrollView);
        activeSession.SetFocus(first ?? close);
        // A reopened view keeps the scroll position it had; only a first opening scrolls to the field.
        if (first is not null && offsets.Length == 0) FocusNavigation.Reveal(activeSession, first);
        inboxDialog.Opened?.Invoke();
        return true;
    }

    private Func<bool>? _keepAccountEditing;
    internal bool KeepAccountEditing() => _keepAccountEditing?.Invoke() == true;

    private void AddAccountCloseGuard(StandardDialog dialog, StandardPanel body, StandardButton close)
    {
        bool bypass = false;
        UiElement? previousFocus = null;
        var prompt = new StandardPanel { Spacing = 4, Visibility = UiVisibility.Collapsed };
        ConfigurationForm.AddText(prompt, "Account setup has unsaved changes.");
        var keep = new StandardButton { Text = "Keep editing" };
        var save = new StandardButton { Text = "Save changes" };
        var discard = new StandardButton { Text = "Discard unsaved changes" };
        prompt.AddChild(FormSurface.ActionBar(keep, save, discard));
        var inset = new Inset(prompt, 12, 4) { Visibility = UiVisibility.Collapsed };
        body.AddChild(inset);
        body.SetDock(inset, UiDock.Bottom);
        void Focus(UiElement target)
        {
            if (dialog.Session is not { IsDisposed: false } session) return;
            session.RenderFrame();
            if (target.CanFocus) FocusNavigation.FocusAndReveal(session, target);
        }
        bool Keep()
        {
            if (prompt.Visibility != UiVisibility.Visible || _model.Account.IsBusy) return false;
            prompt.Visibility = inset.Visibility = UiVisibility.Collapsed;
            Focus(previousFocus is { CanFocus: true } previous ? previous : close);
            return true;
        }
        _keepAccountEditing = Keep;
        keep.Clicked += (_, _) => Keep();
        discard.Clicked += (_, _) =>
        {
            if (_model.Account.IsBusy) return;
            if (_model.Accounts?.DiscardNewAccountEdits() != true) _accountView.DiscardChanges();
            bypass = true;
            dialog.Cancel();
        };
        save.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            if (_model.Account.IsBusy) return;
            prompt.Visibility = inset.Visibility = UiVisibility.Collapsed;
            if (await _accountView.SaveChangesAsync() && !dialog.IsDisposed && !_accountView.HasUnsavedChanges)
            {
                bypass = true;
                dialog.Cancel();
            }
        });
        dialog.Closing += (_, e) =>
        {
            if (_disposing || bypass || e.Reason == UiWindowCloseReason.OwnerClosed) return;
            bool saving = _model.Account.IsBusy && !_model.Account.CanCancelTest;
            if (saving || _model.Account.IsSelectionBusy) { e.Cancel = true; return; }
            if (!_accountView.HasUnsavedChanges)
            {
                _model.Accounts?.DiscardNewAccountEdits();
                return;
            }
            e.Cancel = true;
            if (_model.Account.IsBusy) return;
            if (prompt.Visibility == UiVisibility.Visible) return;
            previousFocus = dialog.Session?.FocusedElement;
            prompt.Visibility = inset.Visibility = UiVisibility.Visible;
            save.IsEnabled = _model.Account.CanSave;
            Focus(keep);
        };
        dialog.Closed += (_, _) =>
        {
            _keepAccountEditing = null;
            _accountView.ClearTypedPasswords();
        };
    }

    private static void ApplyTouchTargets(UiElement root)
    {
        static BSize AtLeast48(BSize size) => new(Math.Max(48, size.Width), Math.Max(48, size.Height));
        foreach (var element in Descendants(root))
        {
            switch (element)
            {
                case StandardButton button when button.PreferredSize != AtLeast48(button.PreferredSize):
                    button.PreferredSize = AtLeast48(button.PreferredSize); break;
                case Broiler.UI.ComboBox.Standard.StandardComboBox combo:
                    if (combo.PreferredSize != AtLeast48(combo.PreferredSize)) combo.PreferredSize = AtLeast48(combo.PreferredSize);
                    if (combo.ItemHeight < 48) combo.ItemHeight = 48;
                    break;
                case Broiler.UI.Edit.UiEdit edit when edit.PreferredSize != AtLeast48(edit.PreferredSize):
                    edit.PreferredSize = AtLeast48(edit.PreferredSize); break;
                case Broiler.UI.ListView.Standard.StandardListView list when list.EffectiveItemHeight < 48:
                    list.ItemHeight = 48; break;
                case StandardMenu menu when menu.ItemHeight < 48: menu.ItemHeight = 48; break;
                case Broiler.UI.TreeView.Standard.StandardTreeView tree when tree.RowHeight < 48:
                    tree.SecondaryLabelPlacement = Broiler.UI.TreeView.TreeSecondaryLabelPlacement.BelowLabel;
                    if (tree.RowHeight >= 48) break;
                    tree.Font = tree.Font with { Size = tree.Font.Size * 48 / tree.RowHeight }; break;
            }
        }
    }

    private static IEnumerable<UiElement> Descendants(UiElement element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var descendant in Descendants(child)) yield return descendant;
    }

    public bool CloseDialog()
    {
        // A file dialog sits over the form that opened it: Escape or Back closes only the file dialog.
        if (ActiveFileDialog is { } file)
            return file.Cancel();
        if (ActiveAboutDialog is { } about)
            return about.Cancel();
        return ActiveDialog?.Cancel() ?? (IsComposerFocused ? ComposeWindow!.Cancel() : CloseInlineReply());
    }

    private bool TryOpenInlineReply()
    {
        if (ComposeWindow is not null || ActiveViewId != "inbox" || ActiveDialog is not null || ActiveFileDialog is not null || ActiveAboutDialog is not null ||
            Window.Session is not { IsDisposed: false } session || Inbox.ReplyLayout is not { } layout ||
            _inlineReply is not { } reply || _model.Composer.DraftId != reply.Draft ||
            _model.Inbox.SelectedMessage?.Key != reply.Message || !Inbox.OpenReaderForReply())
            return false;

        if (!IsInlineReplyOpen)
        {
            _inlineReturnFocus = session.FocusedElement;
            var content = GetContent("compose");
            _parked.RemoveChild(content);
            Composer.SetInlineReply(reply.Kind == CompositionKind.ReplyAll ? "Reply all" : "Reply", () => CloseInlineReply());
            layout.Reply = content;
            _refreshStatus();
        }
        if (Composer.Body is { } body) FocusNavigation.FocusAndReveal(session, body);
        return true;
    }

    internal bool CloseInlineReply(bool restoreFocus = true)
    {
        if (Inbox.ReplyLayout is not { IsDisposed: false, Reply: { } content } layout) return false;

        var session = Window.Session;
        bool focusedReply = session?.FocusedElement is { } focused && focused.IsDescendantOf(content);
        // Move focus before detaching its subtree. The next frame can relocate the
        // reply toolbar after the reader regains its full height.
        if (restoreFocus && focusedReply && !_disposing && session is { IsDisposed: false })
        {
            var target = _inlineReturnFocus is { CanFocus: true } previous && previous.Session == session && !previous.GetVisibleBounds().IsEmpty
                ? previous : Inbox.ReplyFocus is { CanFocus: true } reply && !reply.GetVisibleBounds().IsEmpty ? reply : Menu;
            session.SetFocus(target);
        }
        _inlineReturnFocus = null;
        layout.Reply = null;
        _parked.AddChild(content);
        Composer.SetInlineReply(null, null);
        _refreshStatus();
        return true;
    }

    public bool ShowAbout()
    {
        if (Window.Session is not { IsDisposed: false } session) return false;
        if (ActiveAboutDialog is not null) return true;
        if (ActiveFileDialog is not null) return false;
        if (ActiveDialog is not null)
        {
            if (!CloseDialog()) return false;
        }
        else CloseInlineReply();
        RememberReaderFocus();
        var viewport = _ownerSize == BSize.Empty ? session.Host.ViewportSize : _ownerSize;
        var dialog = MailAbout.Show(Window, viewport, typeof(MailShellView).Assembly, _openUrl);
        if (dialog is null) return false;
        ActiveAboutDialog = dialog;
        _model.Accounts?.RefreshAvailability();
        var activeSession = dialog.Session ?? session;
        StandardThemeController.ApplyToSubtree(dialog, StandardControlPaint.GetTheme(Window));
        dialog.Closed += (_, _) =>
        {
            ActiveAboutDialog = null;
            _model.Accounts?.RefreshAvailability();
            if (_disposing || session.IsDisposed) return;
            session.SetFocus(_readerFocus is { CanFocus: true } ? _readerFocus : Menu);
            _readerFocus = null;
            _refreshStatus();
        };
        session.RenderFrame();
        if (activeSession != session) activeSession.RenderFrame();
        return true;
    }

    internal void RememberReaderFocus()
    {
        if (Window.Session?.FocusedElement is { } focused && (focused.IsDescendantOf(GetContent("inbox")) ||
            AccountSelectionContent is { } accounts && focused.IsDescendantOf(accounts)))
            _readerFocus = focused;
    }

    internal void RestoreReaderFocus()
    {
        if (_readerFocus is { CanFocus: true }) Window.Session?.SetFocus(_readerFocus);
        _readerFocus = null;
    }

    private const double DockComposerWidth = 1240;
    private bool _openingAccount;
    private bool _closingComposer;
    private bool _allowComposerClose;

    private bool OpenAccountWithDraft()
    {
        if (_openingAccount || _closingComposer || _model.Composer.IsBusy || ActiveFileDialog is not null || ActiveAboutDialog is not null) return false;
        _ = OpenAccountAsync();
        return true;
    }

    private async Task OpenAccountAsync()
    {
        _openingAccount = true;
        _model.Composer.SetAccountDialogOpen(true);
        bool saved = await _model.Composer.SaveAsync().ConfigureAwait(false);
        await _model.Composer.ContinueCompositionOnUiAsync(() =>
        {
            _openingAccount = false;
            if (!_disposing && saved && ActiveDialog is null && ActiveAboutDialog is null && ActiveFileDialog is null &&
                ShowDialogView("account", accountReady: true) && ActiveDialog is { } account)
                account.Closed += (_, _) => _model.Composer.SetAccountDialogOpen(false);
            else _model.Composer.SetAccountDialogOpen(false);
        });
    }

    private bool ShowModelessComposer()
    {
        if (Window.Session is not { } session) return false;
        if (ActiveDialog is not null || ActiveAboutDialog is not null || ActiveFileDialog is not null || _openingAccount) return false;
        if (ComposeWindow is { } existing)
        {
            existing.Visibility = UiVisibility.Visible;
            UpdateComposerSpace(session.Host.ViewportSize);
            FocusComposer(existing);
            return true;
        }

        CloseInlineReply(restoreFocus: false);
        var content = GetContent("compose");
        _parked.RemoveChild(content);
        var dialog = new StandardDialog
        {
            Title = "Compose message",
            PreferredSize = new BSize(760, 620),
            Padding = 0,
            CanResize = true,
            BreakOutMode = UiWindowBreakOutMode.Automatic,
        };
        var body = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        var close = new StandardButton { Text = "Close", AccessibleName = "Close composer" };
        close.Clicked += (_, _) => dialog.Cancel();
        var browse = new StandardButton { Text = "Browse inbox" };
        browse.Clicked += (_, _) => FocusInboxFromComposer();
        var actions = new Inset(FormSurface.ActionBar(browse, close), 8, 0);
        body.AddChild(actions);
        body.SetDock(actions, UiDock.Bottom);
        body.AddChild(content);
        if (CompactTouchMode) ApplyTouchTargets(body);
        dialog.AddChild(new MeasuredContent(body, measureLimit: () =>
            dialog.IsBrokenOut || dialog.Placement.IsEmpty ? null :
                new BSize(dialog.Placement.Width, Math.Max(0, dialog.Placement.Height - dialog.TitleBarHeight))));
        dialog.Closing += (_, e) =>
        {
            if (!_disposing && e.Reason != UiWindowCloseReason.OwnerClosed && !_allowComposerClose)
            {
                e.Cancel = true;
                _ = CloseComposerAfterSaveAsync(dialog);
                return;
            }
            body.RemoveChild(content);
            if (!_parked.IsDisposed) _parked.AddChild(content);
            else content.Dispose();
        };
        dialog.Closed += (_, _) =>
        {
            ComposeWindow = null;
            ComposeCloseButton = null;
            _composeFocus = null;
            UpdateComposerSpace(session.Host.ViewportSize);
            if (!_disposing && !session.IsDisposed && session.FocusedElement is null && ActiveDialog is null)
                RestoreWorkspaceFocus(session);
        };
        ComposeWindow = dialog;
        ComposeCloseButton = close;
        var viewport = session.Host.ViewportSize;
        var placement = session.Host is IUiWindowHost
            ? new BRect(32, 32, dialog.PreferredSize.Width, dialog.PreferredSize.Height)
            : ComposePlacement(viewport);
        _ = dialog.ShowModeless(Window, placement);
        StandardThemeController.ApplyToSubtree(dialog, StandardControlPaint.GetTheme(Window));
        UpdateComposerSpace(viewport);
        FocusComposer(dialog);
        return true;
    }

    private async Task CloseComposerAfterSaveAsync(StandardDialog dialog)
    {
        if (_model.Composer.IsBusy || _closingComposer) return;
        _closingComposer = true;
        try
        {
            bool saved = await _model.Composer.FlushAndPauseForWindowCloseAsync().ConfigureAwait(false);
            await _model.Composer.ContinueCompositionOnUiAsync(() =>
            {
                _allowComposerClose = true;
                try { if (saved && !dialog.IsDisposed && !dialog.IsClosed) dialog.Close(); }
                finally
                {
                    _allowComposerClose = false;
                    _model.Composer.ResumeAfterWindowClose();
                }
            });
        }
        finally { _closingComposer = false; }
    }

    private void FocusComposer(StandardDialog dialog)
    {
        dialog.Activate();
        if (dialog.Session?.Host is IUiHostWindow host) host.Activate();
        if (dialog.Session is not { } session) return;
        session.RenderFrame();
        var target = _composeFocus is { CanFocus: true } previous && previous.IsDescendantOf(dialog)
            ? previous : _model.Composer.HasDraft ? Composer.Body : MailKeyboardNavigation.TabStops(GetContent("compose")).FirstOrDefault();
        if (target is not null && target.CanFocus) FocusNavigation.FocusAndReveal(session, target);
        else session.SetFocus(ComposeCloseButton);
    }

    internal void FocusInboxFromComposer()
    {
        if (Window.Session is not { } session) return;
        if (ComposeWindow is { } dialog)
        {
            if (dialog.Session?.FocusedElement is { } focused && focused.IsDescendantOf(GetContent("compose"))) _composeFocus = focused;
            if (!dialog.IsBrokenOut && session.Host.ViewportSize.Width < DockComposerWidth) HideComposer(dialog);
        }
        ActivateInboxHost?.Invoke();
        ShowWorkspace("inbox", focus: true);
        RestoreWorkspaceFocus(session);
    }

    private void RestoreWorkspaceFocus(UiSession session)
    {
        session.RenderFrame();
        var stops = MailKeyboardNavigation.TabStops(ActiveContent);
        var target = stops.OfType<StandardListView>().FirstOrDefault() ?? stops.FirstOrDefault();
        session.SetFocus(target ?? Menu);
    }

    private void HideComposer(StandardDialog dialog)
    {
        dialog.Visibility = UiVisibility.Collapsed;
        UpdateComposerSpace(Window.Session!.Host.ViewportSize);
    }

    private void UpdateComposerSpace(BSize size)
    {
        ReturnToDraft.Visibility = ComposeWindow is { Visibility: UiVisibility.Collapsed }
            ? UiVisibility.Visible : UiVisibility.Collapsed;
        double width = size.Width >= DockComposerWidth && ComposeWindow is { IsBrokenOut: false, Visibility: UiVisibility.Visible }
            ? ComposePlacement(size).Width + 16 : 0;
        if (_composeSpace.Width == width) return;
        _composeSpace.Width = width;
        _composeSpace.InvalidateMeasure();
    }

    private void UpdateComposerPlacement(BSize size)
    {
        UpdateComposerSpace(size);
        if (size != _ownerSize && ComposeWindow is { IsBrokenOut: false } dialog)
            dialog.SetPlacement(ComposePlacement(size));
    }

    private static BRect ComposePlacement(BSize size)
    {
        double width = Math.Min(540, Math.Max(1, size.Width - 24));
        double height = Math.Min(size.Width >= DockComposerWidth ? 760 : 620, Math.Max(1, size.Height - 88));
        return new BRect(Math.Max(0, size.Width - width - 12), 40, width, height);
    }

    private static BRect DialogPlacement(BSize size)
    {
        double width = Math.Min(940, Math.Max(0, size.Width - 24));
        double height = Math.Min(680, Math.Max(0, size.Height - 24));
        return new BRect((size.Width - width) / 2, (size.Height - height) / 2, width, height);
    }

    private StandardMenu CreateMenu()
    {
        var menu = new StandardMenu { PresentationMode = CompactTouchMode ? UiMenuPresentationMode.Overflow : UiMenuPresentationMode.MenuBar, Focusable = true, AccessibleName = "Mail menu", PopupWidth = 300 };
        double line = BTextMeasurer.GetLineHeight(menu.Font);
        menu.MenuBarHeight = Math.Max(28, line + 8);
        menu.ItemHeight = Math.Max(26, line + 6);
        UiMenuItem Item(string id, string text, MailCommand command) => new(id, text) { Accelerator = MailShortcuts.For(command).Gesture };
        var mail = new UiMenuItem("file", "File") { AccessKey = 'F' };
        mail.Children.Add(Item("inbox", "Inbox", MailCommand.Inbox));
        var newMessage = Item("new", "New message", MailCommand.NewMessage);
        mail.Children.Add(newMessage);
        // Both ask for a file, the documented exemption to the no-modal-while-reading rule; neither is in Mailbox and message.
        var openEml = Item("open-eml", "Open .eml file…", MailCommand.OpenLocalOriginal);
        var saveEml = Item("save-eml", "Save message as .eml…", MailCommand.SaveMessageAsEml);
        mail.Children.Add(openEml);
        mail.Children.Add(saveEml);
        mail.Children.Add(Item("compose", "Open draft", MailCommand.Compose));
        var receive = Item("receive", "Receive mail", MailCommand.Receive);
        mail.Children.Add(receive);
        var sync = Item("sync-offline", "Sync offline folders", MailCommand.SyncOfflineFolders);
        if (_model.Inbox.SupportsOfflineFolders) mail.Children.Add(sync);
        var offline = new UiMenuItem("work-offline", "Work offline") { IsCheckable = true };
        mail.Children.Add(offline);
        var otherMail = new UiMenuItem("other-mail", "Other mail views");
        var unified = Item("unified", "Unified saved inbox", MailCommand.UnifiedSavedInbox);
        var originals = Item("originals", "Saved originals", MailCommand.SavedOriginals);
        otherMail.Children.Add(Item("outbox", "Outbox", MailCommand.Outbox));
        otherMail.Children.Add(unified);
        otherMail.Children.Add(originals);
        mail.Children.Add(otherMail);
        mail.Children.Add(_accountMenu);
        // Search opens the inbox's search header, as Ctrl+K does; it is not a dialog.
        var searchMail = Item("search", "Search saved mail", MailCommand.SearchMail);
        if (_model.Inbox.SupportsLocalSearch) _mailboxMenu.Children.Insert(0, searchMail);
        mail.Children.Add(_mailboxMenu);
        var edit = new UiMenuItem("edit", "Edit") { AccessKey = 'E' };
        var view = new UiMenuItem("view", "View") { AccessKey = 'V' };
        var folderPane = Item("folder-pane", "Folder pane", MailCommand.FolderPane);
        folderPane.IsCheckable = true;
        view.Children.Add(folderPane);
        var message = new UiMenuItem("message", "Message") { AccessKey = 'M' };
        message.Children.Add(Item("reply", "Reply", MailCommand.Reply));
        message.Children.Add(Item("reply-all", "Reply all", MailCommand.ReplyAll));
        message.Children.Add(Item("forward", "Forward", MailCommand.Forward));
        // Find opens the reader's inline find bar, as Ctrl+F does; it is not a dialog.
        var findInMessage = Item("find-message", "Find in message", MailCommand.FindInMessage);
        edit.Children.Add(findInMessage);
        var editSearch = Item("search", "Search saved mail", MailCommand.SearchMail);
        edit.Children.Add(editSearch);
        var tools = new UiMenuItem("tools", "Tools") { AccessKey = 'T' };
        tools.Children.Add(Item("account", "Account...", MailCommand.Account));
        tools.Children.Add(Item("settings", "Settings...", MailCommand.Settings));
        var help = new UiMenuItem("help", "Help") { AccessKey = 'H' };
        help.Children.Add(new UiMenuItem("about", "About Broiler Mail"));
        if (CompactTouchMode)
        {
            var manage = new UiMenuItem("manage-accounts", "Manage accounts");
            var more = new UiMenuItem("more-mail", "More mail");
            more.Children.Add(otherMail);
            more.Children.Add(receive);
            if (_model.Inbox.SupportsOfflineFolders) more.Children.Add(sync);
            more.Children.Add(_accountMenu);
            more.Children.Add(tools.Children[0]);
            more.Children.Add(_mailboxMenu);
            var filesMenu = new UiMenuItem("mail-files", "Message files");
            filesMenu.Children.Add(saveEml);
            filesMenu.Children.Add(openEml);
            filesMenu.Children.Add(help.Children[0]);
            more.Children.Add(filesMenu);
            var accountEntry = _model.Accounts is null ? tools.Children[0] : manage;
            menu.SetItems([newMessage, accountEntry, tools.Children[1], offline, more]);
        }
        else menu.SetItems([mail, edit, view, message, tools, help]);
        menu.ItemInvoked += (_, e) =>
        {
            // StandardMenu restores focus after ItemInvoked. Dispatch afterward so it cannot
            // move focus behind the dialog or undo the composer's recipient/body focus.
            Window.Session?.Dispatcher.Post(() =>
            {
                if (_disposing || Window.Session is not { IsDisposed: false } session) return;
                if (e.Item.Id == "work-offline")
                {
                    _ = _model.SetWorkOfflineAsync(!_model.Inbox.IsWorkOffline);
                    return;
                }
                if (e.Item.Id == "about")
                {
                    ShowAbout();
                    return;
                }
                if (_inboxDialogs.ContainsKey(e.Item.Id))
                {
                    ShowView(e.Item.Id);
                    return;
                }
                var command = e.Item.Id switch
                {
                    "inbox" => MailCommand.Inbox, "new" => MailCommand.NewMessage,
                    "compose" => MailCommand.Compose, "receive" => MailCommand.Receive, "sync-offline" => MailCommand.SyncOfflineFolders, "outbox" => MailCommand.Outbox, "originals" => MailCommand.SavedOriginals, "unified" => MailCommand.UnifiedSavedInbox,
                    "reply" => MailCommand.Reply, "reply-all" => MailCommand.ReplyAll,
                    "forward" => MailCommand.Forward, "account" => MailCommand.Account,
                    "find-message" => MailCommand.FindInMessage, "search" => MailCommand.SearchMail,
                    "folder-pane" => MailCommand.FolderPane,
                    "open-eml" => MailCommand.OpenLocalOriginal, "save-eml" => MailCommand.SaveMessageAsEml,
                    _ => MailCommand.Settings,
                };
                CreateKeyboardNavigation(session).Execute(command);
            });
        };
        void RefreshCommands()
        {
            if (menu.IsDisposed) return;
            newMessage.IsEnabled = _model.Compose.CanCompose;
            receive.IsEnabled = _model.Inbox.CanReceive;
            sync.IsEnabled = _model.Inbox.CanSyncOfflineFolders;
            offline.IsChecked = _model.Inbox.IsWorkOffline;
            folderPane.IsChecked = Workspace?.IsRailCollapsed == false;
            openEml.IsEnabled = CanOpenLocalOriginal;
            // The inbox view does not exist yet while the menu is first built.
            saveEml.IsEnabled = Files.Capabilities.HasFlag(MailFilePickerCapabilities.SaveFile) && Inbox?.CanSaveMessageAsEml == true;
            unified.IsEnabled = _model.Inbox.LocalCache is not null;
            originals.IsEnabled = _model.Inbox.SourceExports is IAccountSourceExportCatalog;
            foreach (var item in message.Children) item.IsEnabled = _model.Compose.CanRespond;
            findInMessage.IsEnabled = ActiveViewId == "inbox" && _model.Inbox.Body is not null;
            editSearch.IsEnabled = searchMail.IsEnabled = _model.Inbox.SupportsLocalSearch && !_model.Inbox.IsBusy;
            foreach (var page in _inboxDialogs.Values) page.Item.IsEnabled = page.Available();
            _accountMenu.IsEnabled = _accountMenu.Children.Any(item => item.IsEnabled);
            _mailboxMenu.IsEnabled = _mailboxMenu.Children.Any(item => item.IsEnabled);
            menu.Invalidate(UiInvalidationKind.Render | UiInvalidationKind.Semantic);
        }
        _model.Inbox.Changed += (_, _) => RefreshCommands();
        _model.Composer.Changed += (_, _) => RefreshCommands();
        if (_model.Accounts is { } accounts) accounts.Changed += (_, _) => RefreshCommands();
        _refreshCommands = RefreshCommands;
        RefreshCommands();
        return menu;
    }

    private Action? _refreshCommands;

    /// <summary>Brings the menu's enabled items up to date, as before the menu opens.</summary>
    internal void RefreshMenuCommands() => _refreshCommands?.Invoke();

    /// <summary>Open .eml file… can run: the picker opens files and the host keeps local originals.</summary>
    public bool CanOpenLocalOriginal => Files.Capabilities.HasFlag(MailFilePickerCapabilities.OpenFile) && _model.Inbox.SourceExports is ILocalMessageOriginals;

    /// <summary>
    /// Asks for an .eml file first and, only once one is chosen, shows Saved originals and opens it there read-only.
    /// Canceling the picker changes nothing. The file dialog is the documented exemption to the no-modal rule.
    /// </summary>
    public async Task<bool> OpenLocalOriginalAsync()
    {
        if (_disposing || !CanOpenLocalOriginal || ActiveFileDialog is not null || ActiveAboutDialog is not null) return false;
        if (ActiveDialog is not null && ActiveViewId != "originals") return false;
        // A pending removal or another running operation would drop the file: say why instead of asking for one.
        if (ExplainLocalOriginalOpenBlocked()) return false;
        var pick = await Files.PickOpenFileAsync(LocalOriginalsView.OpenRequest);
        if (_disposing || pick.Status != MailFilePickStatus.Picked || pick.Item is not { } file) return false;
        if (ActiveDialog is not null && ActiveViewId != "originals") return false;
        if (!ShowView("originals")) return false;
        SavedOriginals.LocalImports.YieldInventoryToFileOpen();
        if (ExplainLocalOriginalOpenBlocked()) return false;
        SavedOriginals.ShowDetails();
        var opening = SavedOriginals.LocalImports.OpenPickedAsync(file);
        if (Window.Session is { } session) FocusNavigation.Reveal(session, SavedOriginals.LocalImports);
        await opening;
        return true;
    }

    private bool ExplainLocalOriginalOpenBlocked()
    {
        if (!SavedOriginals.LocalImports.ExplainOpenBlocked()) return false;
        if ((ActiveDialog?.Session ?? Window.Session) is { } session) FocusNavigation.Reveal(session, SavedOriginals.LocalImports);
        return true;
    }

    private sealed class FooterSpace(BSize size) : UiElement
    {
        protected override BSize MeasureCore(BSize availableSize) => new(
            Math.Min(size.Width, availableSize.Width), Math.Min(size.Height, availableSize.Height));
    }

    private const string DetailsBelow = "Details are below the buttons.";

    /// <summary>The space above and below the footer's text.</summary>
    public const double FooterPadding = 4;

    private static bool IsProblem(FeedbackKind kind) => kind is FeedbackKind.Error or FeedbackKind.Warning;

    /// <summary>
    /// The inbox's status or, for a problem, a pointer to its explanation and Retry, which sit in the
    /// affected pane: above the list, or under the message's header. While compact mode hides that
    /// pane, the footer says how to show it instead, naming the reader's way back by its label. So
    /// does the status of a message the compact list selected without showing it. At the session limit,
    /// which is explained above the list, the compact reader's footer likewise points there instead of
    /// giving the reading status, so it is no longer than that status. A message problem, in the reader,
    /// comes first.
    /// </summary>
    private static string InboxStatus(InboxViewModel inbox, InboxView view)
    {
        bool paneShown = view.ShowsPaneOf(inbox.ProblemScope);
        return (inbox.ProblemScope, inbox.ProblemIsCancellation, paneShown) switch
        {
            (InboxProblemScope.None, _, _) => inbox.SessionLimitNotice is not null && !view.ShowsPaneOf(InboxProblemScope.List)
                ? $"Session limit reached. Use {InboxView.BackText} to see the details."
                : inbox.StatusIsAboutMessage && !view.ShowsPaneOf(InboxProblemScope.Message) ? "Message selected. Open it to read." : inbox.Status,
            (_, true, true) => "Canceled. Retry is available.",
            (InboxProblemScope.Message, true, false) => "Canceled. Open the message to retry.",
            (_, true, false) => $"Canceled. Use {InboxView.BackText} to retry.",
            (InboxProblemScope.Message, false, true) => "The message could not be loaded. Details and Retry are below its date.",
            (InboxProblemScope.Message, false, false) => "The message could not be loaded. Open it to see the details and Retry.",
            _ => (inbox.ProblemIsOlderPage ? "Older messages could not be loaded. " : "Mail could not be received. ")
                + (paneShown ? "Details and Retry are above the list." : $"Use {InboxView.BackText} to see the details and Retry."),
        };
    }

    public StandardWindow Window { get; }
    public StandardMenu Menu { get; }
    public StandardDialog? ActiveDialog { get; private set; }
    public StandardDialog? ComposeWindow { get; private set; }
    internal bool IsComposerFocused => ActiveDialog is null && ActiveAboutDialog is null && ComposeWindow is { Session.FocusedElement: { } focused, Visibility: UiVisibility.Visible } compose &&
        (focused == compose || focused.IsDescendantOf(compose));
    public Action? ActivateInboxHost { get; set; }
    private StandardButton? ComposeCloseButton { get; set; }
    public StandardAboutDialog? ActiveAboutDialog { get; private set; }
    /// <summary>The picker every view chooses files and folders with; never null.</summary>
    public IMailFilePicker Files { get; }
    /// <summary>The open file or folder dialog of the shell's own picker, or null.</summary>
    public UiDialog? ActiveFileDialog => _ownedFileDialogs?.ActiveDialog;
    /// <summary>Gives the open file dialog the keys it takes before its focused control, such as Ctrl+Enter.</summary>
    internal bool PreviewFileDialogInput(UiInputEvent input) => _ownedFileDialogs?.PreviewInput(input) == true;
    internal ComposerView Composer { get; }
    public string ActiveViewId { get; private set; } = "inbox";
    public bool IsInlineReplyOpen => Inbox.ReplyLayout is { IsDisposed: false, Reply: not null };
    public UiElement ActiveContent => GetContent(ActiveViewId);
    public UiElement NavigationFocus => (UiElement?)_dialogClose ?? Menu;
    public UiElement GetContent(string id) => _contents[id];
    public InboxView Inbox { get; }
    public OutboxView Outbox { get; }
    public SavedOriginalsView SavedOriginals { get; }
    public UnifiedSavedInboxView UnifiedInbox { get; }
    public UiElement? AccountSelectionContent { get; }
    /// <summary>The status line for the active workspace or dialog.</summary>
    public StandardLabel Footer { get; }
    internal StandardButton ConnectionMode { get; }
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=3; Fingerprint=A9E9EB
    // Hairs-Falsified-If: PrepareCloseAsync completes true without waiting for Composer.PrepareCloseAsync, so the window may close before the draft reaches storage
    // Hairs-Human:        PENDING
    public Task<bool> PrepareCloseAsync() => _model.Composer.PrepareCloseAsync();

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=886976
    // Hairs-Human:        PENDING
    public MailKeyboardNavigation CreateKeyboardNavigation(UiSession session) => new(session, this, _model);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=DF6DD8
    // Hairs-Falsified-If: a connection test still running when the view is disposed is not canceled
    // Hairs-Human:        PENDING
    public void Dispose()
    {
        _disposing = true;
        _ownedFileDialogs?.Dispose();
        CloseDialog();
        ComposeWindow?.Close();
        _model.Account.CancelConnectionTest();
        _model.AccountReceives?.Dispose();
        _model.Inbox.Dispose();
        _model.Settings.Storage?.Dispose();
        _model.ReaderContacts?.Dispose();
        _model.Composer.Dispose();
        Window.Dispose();
    }
}
