// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   21
// Annotated:        0/21
// Exempt:           18
// Human-reviewed:   0/21
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       21
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Mail.Application.Preview;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.ListView;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Forms;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Toolbar;
using Broiler.UI.Toolbar.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>Optional local multi-account navigation without changing the active account or pinned draft.</summary>
public sealed class UnifiedSavedInboxView : UiElement
{
    private readonly IMailCache? _cache;
    private readonly StandardPanel _layout = new() { Spacing = 8 }, _details = new() { Spacing = 4 };
    private readonly StandardButton _refresh = new() { Text = "Refresh unified saved inbox" }, _read = new() { Text = "Read selected saved text" }, _cancel = new() { Text = "Cancel unified operation" };
    private readonly StandardListView _picker = new() { AccessibleName = "Unified saved INBOX messages with account attribution" };
    private readonly StandardButton _open = new() { Visibility = UiVisibility.Collapsed };
    private readonly MailRecordWorkspace _workspace;
    private bool _listed;
    private readonly bool _autoLoad;
    public Task LoadTask { get; private set; } = Task.CompletedTask;
    private readonly InlineFeedback _feedback = new();
    private AccountProfile[] _accounts = []; private bool _active; private int _generation; private CancellationTokenSource? _operation;
    private IReadOnlyList<UnifiedSavedInboxRow> _rows = [];
    public IReadOnlyList<UnifiedSavedInboxRow> Rows => _rows;
    public string Status => _feedback.Message;
    public string PreviewText { get; private set; } = "";
    public bool IsBusy => _operation is not null;
    public UnifiedSavedInboxView(IMailCache? cache, Func<UnifiedSavedInboxRow, Task>? open = null)
    {
        _cache = cache;
        _autoLoad = open is not null;
        var actions = new StandardToolbar { Overflow = UiToolbarOverflow.Wrap, Padding = 8, Spacing = 6 };
        actions.AddChild(_refresh); actions.AddChild(_read); actions.AddChild(_cancel);
        var readingActions = new StandardToolbar { Overflow = UiToolbarOverflow.Wrap, Padding = 8, Spacing = 6 };
        readingActions.AddChild(_open);
        _layout.AddChild(readingActions); _layout.AddChild(_feedback); _layout.AddChild(_details);
        _workspace = new(_picker, new BoundedScrollArea(_layout, 1, "Saved message details"), actions);
        AddChild(_workspace);
        if (open is not null)
        {
            _open.Visibility = UiVisibility.Visible;
            _open.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
            {
                if (Selected() is { } row) await open(row);
            });
        }
        void ReadRow() { if (Selected() is { } row) _ = ReadAsync(row); }
        _workspace.RowClicked += ReadRow;
        _picker.ItemActivated += (_, _) => ReadRow();
        _refresh.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await RefreshAsync()); _read.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => { if (Selected() is {} row) await ReadAsync(row); });
        _cancel.Clicked += (_, _) => Cancel();
        _picker.SelectionChanged += (_, _) =>
        {
            if (IsBusy) Pause();
            ClearPreview();
            UpdateControls();
        };
        _feedback.Set(cache is null ? "Unified saved inbox is unavailable in this host." : "Select a message to read its saved text.", FeedbackKind.Information); UpdateControls();
    }
    public void SetAccounts(IReadOnlyList<AccountProfile> accounts)
    {
        if (IsDisposed || _accounts.SequenceEqual(accounts)) return; _accounts = accounts.ToArray(); Reset("Configured accounts changed.");
        if (_active && _autoLoad) LoadTask = RefreshAsync();
    }
    public void SetActive(bool active)
    {
        if (IsDisposed || _active == active) return;
        _active = active;
        if (!active)
        {
            if (_autoLoad) Pause();
            else Reset("Unified inbox closed.");
        }
        UpdateControls();
        if (active && _autoLoad && !_listed) LoadTask = RefreshAsync();
    }
    internal bool GoBack() => _workspace.GoBack();
    private UnifiedSavedInboxRow? Selected() => _picker.SelectedIndex >= 0 && _picker.SelectedIndex < _rows.Count ? _rows[_picker.SelectedIndex] : null;
    private void Pause()
    {
        ++_generation;
        _operation?.Cancel();
        _operation = null;
    }
    private void ClearPreview()
    { PreviewText = ""; foreach (var child in _details.Children.ToArray()) { _details.RemoveChild(child); child.Dispose(); } }
    private void Reset(string message)
    {
        Pause(); _listed = false; _rows = []; _picker.SetItems([]); ClearPreview();
        _workspace.GoBack();
        _feedback.Set(_cache is null ? "Unified saved inbox is unavailable in this host." : message, FeedbackKind.Information); UpdateControls(); RestoreFocus();
    }
    private void RestoreFocus()
    { if (_active && Session is {} session && session.FocusedElement == _cancel && _refresh.CanFocus) FocusNavigation.FocusAndReveal(session, _rows.Count > 0 ? _picker : _refresh); }
    public void Cancel() { if (!IsDisposed) _operation?.Cancel(); }
    public Task RefreshAsync() => RunAsync(null);
    public Task ReadAsync(UnifiedSavedInboxRow row) => RunAsync(row);
    private async Task RunAsync(UnifiedSavedInboxRow? selected)
    {
        if (IsDisposed || IsBusy || !_active || _cache is null || _accounts.Length == 0 || selected is not null && !_rows.Contains(selected)) return;
        if (selected is not null)
        {
            _picker.SelectedItemId = RowId(selected);
            _workspace.ShowDetails();
        }
        if (selected is not null) ClearPreview();
        var dispatcher = Session?.Dispatcher;
        var accounts = _accounts; int generation = ++_generation;
        var cancellation = _operation = new CancellationTokenSource(); var token = cancellation.Token;
        _feedback.Set(selected is null ? "Reading saved INBOX headers across configured accounts…" : "Reading the selected account's cached text…", FeedbackKind.Progress); UpdateControls();
        if (selected is null && Session is {} session && session.FocusedElement == _refresh) FocusNavigation.FocusAndReveal(session, _cancel);
        UnifiedSavedInboxSnapshot? snapshot = null; Broiler.Mail.Core.Messages.MailMessageBody? body = null; string? error = null;
        try
        {
            if (selected is null) snapshot = await UnifiedSavedInbox.ReadAsync(_cache, accounts, token).ConfigureAwait(false);
            else body = await UnifiedSavedInbox.ReadBodyAsync(_cache, selected, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) { error = "Unified saved-mail operation canceled or timed out. Refresh or read explicitly to retry."; }
        catch (Exception failure) when (failure is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        { error = "Unified saved mail could not be read. " + failure.GetType().Name; }
        void Commit()
        {
            if (IsDisposed || !ReferenceEquals(_operation, cancellation)) { cancellation.Dispose(); return; }
            bool canceled = cancellation.IsCancellationRequested; _operation = null; cancellation.Dispose();
            if (generation != _generation || !_active || !ReferenceEquals(accounts, _accounts))
            { ClearPreview(); UpdateControls(); RestoreFocus(); return; }
            if (error is not null || canceled) _feedback.Set(error ?? "Unified operation canceled.", FeedbackKind.Information);
            else if (snapshot is not null)
            {
                _listed = true;
                _rows = snapshot.Rows;
                _picker.SetItems(_rows.Select(row => new UiListItem(RowId(row), OneLine(row.Message.Subject, 160),
                    $"{OneLine(row.Message.Sender, 80)} · {OneLine(row.Account.EmailAddress, 80)}", isRead: row.Message.IsRead)));
                string failures = string.Join("; ", snapshot.Failures.Select(row => $"{OneLine(row.Account.DisplayName, 50)} [{row.Account.Id}]: {row.Code}"));
                _feedback.Set($"{_rows.Count} saved headers across {snapshot.Accounts} accounts (up to 50 per inbox)." + (failures.Length == 0 ? "" : " Accounts unavailable: " + failures), FeedbackKind.Information);
            }
            else if (selected is not null && Selected() == selected)
            {
                if (body is null) _feedback.Set($"{selected.Account.DisplayName} <{selected.Account.EmailAddress}> [{selected.Account.Id}]: This message is unavailable offline. Open its account inbox to download it.", FeedbackKind.Information);
                else
                {
                    PreviewText = $"{selected.Account.DisplayName} <{selected.Account.EmailAddress}>\nAccount {selected.Account.Id}; INBOX; UIDVALIDITY {body.Key.UidValidity}; UID {body.Key.Uid}\n" +
                        $"Saved text preview; {(body.IsTruncated ? "truncated" : "supported decoded body")}{(body.IsHtmlFallback ? "; extracted from HTML" : "")}. No HTML or remote resources are opened here.\n\n" + body.PlainText;
                    var preview = new ScrollableMessageText { Text = PreviewText }; preview.Editor.AccessibleName = "Unified saved text with account and message identity";
                    var frame = new BoundedScrollArea(preview, 0.5, "Unified saved message text"); _details.AddChild(frame);
                    if (Session is not null) StandardThemeController.ApplyToSubtree(frame, StandardControlPaint.GetTheme(this));
                    _feedback.Set("Saved text read locally for the attributed account. The active account and any pinned draft remain unchanged.", FeedbackKind.Success);
                }
            }
            UpdateControls(); RestoreFocus();
        }
        try { if (dispatcher is not null) dispatcher.Post(Commit); else Commit(); }
        catch (ObjectDisposedException) { if (ReferenceEquals(_operation, cancellation)) _operation = null; cancellation.Dispose(); }
    }
    private static string OneLine(string value, int limit) => new(value.Take(limit).Select(ch => char.IsControl(ch) ? ' ' : ch).ToArray());
    private static string RowId(UnifiedSavedInboxRow row) => $"{row.Account.Id}:{row.Message.Key.UidValidity}:{row.Message.Key.Uid}";
    private void UpdateControls()
    {
        if (IsDisposed) return; bool available = _active && _cache is not null && _accounts.Length > 0 && !IsBusy;
        _refresh.IsEnabled = available; _picker.Focusable = available && _rows.Count > 0; _read.IsEnabled = available && Selected() is not null; _cancel.IsEnabled = IsBusy; _cancel.Visibility = IsBusy ? UiVisibility.Visible : UiVisibility.Collapsed;
        var selected = Selected();
        _open.IsEnabled = available && selected is not null;
        _open.Text = selected is null ? "Open in account Inbox" : $"Open in {OneLine(string.IsNullOrWhiteSpace(selected.Account.DisplayName) ? selected.Account.EmailAddress : selected.Account.DisplayName, 36)} Inbox";
    }
    protected override BSize MeasureCore(BSize size) => Children[0].Measure(size);
    protected override void ArrangeCore(BRect rect) => Children[0].Arrange(rect);
    protected override void Dispose(bool disposing) { if (disposing) { ++_generation; _operation?.Cancel(); _operation = null; _rows = []; ClearPreview(); } base.Dispose(disposing); }
}
