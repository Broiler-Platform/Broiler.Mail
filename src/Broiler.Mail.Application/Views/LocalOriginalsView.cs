using Broiler.Graphics.Geometry;
using Broiler.Mail.Application.Preview;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.ComboBox;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.Forms;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Toolbar;
using Broiler.UI.Toolbar.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>Explicit local byte inspection/import, with no invented server message identity.</summary>
public sealed class LocalOriginalsView : UiElement
{
    private readonly ILocalMessageOriginals? _store;
    private readonly StandardPanel _layout = new() { Spacing = 6 };
    private readonly StandardEdit _path = new() { MaxLength = 32767, AccessibleName = "Local .eml file path" };
    private readonly StandardButton _open = new() { Text = "Open local .eml source" }, _import = new() { Text = "Import opened original" },
        _list = new() { Text = "List local imports" }, _read = new() { Text = "Open selected import" }, _cancel = new() { Text = "Cancel local-original operation" };
    private readonly StandardComboBox _picker = new() { AccessibleName = "Local imported originals" };
    private readonly InlineFeedback _feedback = new();
    private ScrollableMessageText? _preview;
    private readonly StandardPanel _previewArea = new();
    private AccountProfile? _account; private bool _active; private int _generation; private CancellationTokenSource? _operation;
    private LocalOriginalContent? _opened;
    private IReadOnlyList<LocalOriginalReceipt> _rows = [];
    public bool IsBusy => _operation is not null;
    public IReadOnlyList<LocalOriginalReceipt> Imports => _rows;
    public string PreviewText => _preview?.Text ?? "";
    public string Status => _feedback.Message;
    public LocalOriginalsView(ILocalMessageOriginals? store)
    {
        _store = store; AddChild(_layout);
        ConfigurationForm.AddText(_layout, "Local .eml originals: enter an absolute file path, then Open to inspect a bounded byte-source preview. Import separately to keep an exact copy for this account, including disabled accounts. Imports have local IDs, never IMAP UIDs; they are not uploaded, synchronized or sent. Up to 2 MiB per file, 16 files/4 MiB per profile. Imported bytes are included in verified profile backups and retained by cache cleanup. MIME/HTML is shown as source text, never executed or opened externally.");
        ConfigurationForm.AddLabeledControl(_layout, "Absolute .eml file path", _path);
        var toolbar = new StandardToolbar { Overflow = UiToolbarOverflow.Wrap, Padding = 4, Spacing = 6 };
        foreach (var button in new[] { _open, _import, _list, _read, _cancel }) toolbar.AddChild(button);
        _layout.AddChild(toolbar); _layout.AddChild(_picker); _layout.AddChild(_feedback);
        _layout.AddChild(_previewArea);
        _open.Clicked += async (_, _) => await OpenFileAsync(_path.Text);
        _import.Clicked += async (_, _) => await ImportOpenedAsync(); _list.Clicked += async (_, _) => await ListAsync();
        _read.Clicked += async (_, _) => { if (Selected() is {} row) await ReadAsync(row); };
        _cancel.Clicked += (_, _) => Cancel();
        _path.TextChanged += (_, _) => InvalidatePreview();
        _picker.SelectionChanged += (_, _) => InvalidatePreview();
        _feedback.Set(store is null ? "Local original import is unavailable in this host." : "Open a file or List imports explicitly. Nothing is read automatically.", FeedbackKind.Information);
        UpdateControls();
    }
    public void SetAccount(AccountProfile? account)
    { if (IsDisposed || _account == account) return; _account = account; Reset(); }
    public void SetActive(bool active)
    { if (IsDisposed || _active == active) return; _active = active; if (!active) Reset(); else UpdateControls(); }
    private LocalOriginalReceipt? Selected() => _picker.SelectedIndex >= 0 && _picker.SelectedIndex < _rows.Count ? _rows[_picker.SelectedIndex] : null;
    private void ClearPreview()
    {
        _opened = null;
        foreach (var child in _previewArea.Children.ToArray()) { _previewArea.RemoveChild(child); child.Dispose(); }
        _preview = null;
    }
    private void ShowPreview(string text)
    {
        _preview = new(); _preview.Editor.AccessibleName = "Local original source byte preview"; _preview.Text = text;
        var frame = new BoundedScrollArea(_preview, 0.4, "Local original source preview"); _previewArea.AddChild(frame);
        if (Session is not null) StandardThemeController.ApplyToSubtree(frame, StandardControlPaint.GetTheme(this));
    }
    private void InvalidatePreview()
    {
        if (IsDisposed) return;
        if (IsBusy) { ++_generation; _operation?.Cancel(); }
        ClearPreview(); UpdateControls();
    }
    private void Reset()
    {
        ++_generation; _operation?.Cancel(); _operation = null; _rows = []; _picker.SetItems([]); _picker.SelectedIndex = -1; _path.Text = ""; ClearPreview();
        _feedback.Set(_store is null ? "Local original import is unavailable in this host." : "Context changed. Open a file or List this account's imports explicitly.", FeedbackKind.Information); UpdateControls(); RestoreActionFocus();
    }
    private void RestoreActionFocus()
    {
        if (_active && Session is {} session && session.FocusedElement == _cancel && _open.CanFocus)
            FocusNavigation.FocusAndReveal(session, _rows.Count > 0 ? _picker : _open);
    }
    public void Cancel() { if (!IsDisposed) _operation?.Cancel(); }
    public Task OpenFileAsync(string path) => RunAsync("open", path);
    public Task ImportOpenedAsync() => RunAsync("import");
    public Task ListAsync() => RunAsync("list");
    public Task ReadAsync(LocalOriginalReceipt receipt) => RunAsync("read", receipt: receipt);
    private async Task RunAsync(string operation, string? path = null, LocalOriginalReceipt? receipt = null)
    {
        if (IsDisposed || IsBusy || !_active || _account is not {} account || _store is null ||
            operation == "import" && _opened is null || operation == "read" && (receipt is null || !_rows.Contains(receipt))) return;
        var opened = _opened; ClearPreview();
        if (operation == "read") _picker.SelectedIndex = _rows.ToList().FindIndex(row => row == receipt);
        int generation = ++_generation; var cancellation = _operation = new CancellationTokenSource(); var token = cancellation.Token;
        _feedback.Set("Working with local original bytes…", FeedbackKind.Progress); UpdateControls();
        if (Session is {} session) FocusNavigation.FocusAndReveal(session, _cancel);
        LocalOriginalContent? content = null; LocalOriginalReceipt? imported = null; IReadOnlyList<LocalOriginalReceipt>? rows = null; string? error = null;
        try
        {
            switch (operation)
            {
                case "open": content = await Task.Run(() => _store.OpenFileAsync(path!, token), token).ConfigureAwait(false); break;
                case "import": imported = await Task.Run(() => _store.ImportAsync(account.Id, opened!, token), token).ConfigureAwait(false); break;
                case "list": rows = await Task.Run(() => _store.ListImportsAsync(account.Id, token), token).ConfigureAwait(false); break;
                case "read": content = await Task.Run(() => _store.ReadImportAsync(receipt!, token), token).ConfigureAwait(false); break;
            }
            token.ThrowIfCancellationRequested();
            if (content is not null && (content.Bytes is null || content.Bytes.Length is < 1 or > MailMessageSource.MaximumBytes)) throw new InvalidDataException("Invalid local original size.");
            if (rows is not null && (rows.Count > 16 || rows.Any(row => row.AccountId != account.Id) || rows.Select(row => row.Id).Distinct().Count() != rows.Count)) throw new InvalidDataException("Mismatched local-original inventory.");
            if (imported is not null && imported.AccountId != account.Id) throw new InvalidDataException("Import returned another account.");
        }
        catch (OperationCanceledException) { error = "Operation canceled. A copy already committed may remain; List imports to check. No server action occurred."; }
        catch (Exception failure) when (failure is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        { error = "Local-original operation did not finish. " + failure.Message; }
        void Commit()
        {
            if (IsDisposed || !ReferenceEquals(_operation, cancellation)) { cancellation.Dispose(); return; }
            bool canceled = cancellation.IsCancellationRequested; _operation = null; cancellation.Dispose();
            if (generation != _generation || !_active || _account != account)
            { ClearPreview(); _feedback.Set("Context changed. Open or List explicitly to continue.", FeedbackKind.Information); UpdateControls(); RestoreActionFocus(); return; }
            if (error is not null || canceled) _feedback.Set(error ?? "Operation canceled. List imports to check for an already committed copy.", FeedbackKind.Information);
            else if (content is not null)
            {
                var preview = OriginalSourceText.Format(content.Bytes); _opened = operation == "open" ? new(content.FileName, content.Bytes.ToArray()) : null;
                ShowPreview($"{content.FileName} — {preview.BytesShown} of {preview.TotalBytes} source bytes (ASCII byte view; not decoded MIME).\n" + preview.Text);
                _feedback.Set(operation == "open" ? "File opened read-only. Import explicitly to keep these exact bytes; the original file is unchanged." : "Imported original verified locally. No server identity or request.", FeedbackKind.Success);
            }
            else if (rows is not null)
            {
                _rows = Array.AsReadOnly(rows.ToArray()); _picker.SetItems(_rows.Select(row => new UiComboBoxItem(row.Id.ToString(), $"{row.FileName} · {row.Bytes} bytes · {row.ImportedAt:O}"))); _picker.SelectedIndex = -1;
                _feedback.Set($"{rows.Count} local originals for {account.DisplayName} <{account.EmailAddress}> ({account.Id}). Choose and Open explicitly.", FeedbackKind.Information);
            }
            else if (imported is not null) _feedback.Set($"Imported {imported.FileName}; local ID {imported.Id}; account {imported.AccountId}; {imported.Bytes} bytes; SHA-256 {imported.Sha256}. Included in profile backups. List imports to open it again.", FeedbackKind.Success);
            UpdateControls();
            if (Session is {} current && current.FocusedElement == _cancel) FocusNavigation.FocusAndReveal(current, _rows.Count > 0 ? _picker : _open);
        }
        try { if (Session?.Dispatcher is {} dispatcher) dispatcher.Post(Commit); else Commit(); }
        catch (ObjectDisposedException) { if (ReferenceEquals(_operation, cancellation)) _operation = null; cancellation.Dispose(); }
    }
    private void UpdateControls()
    {
        if (IsDisposed) return; bool available = _active && _account is not null && _store is not null && !IsBusy;
        _path.IsEnabled = available; _open.IsEnabled = available; _import.IsEnabled = available && _opened is not null;
        _list.IsEnabled = available; _read.IsEnabled = available && Selected() is not null; _picker.IsEnabled = available && _rows.Count > 0; _cancel.IsEnabled = IsBusy;
    }
    protected override BSize MeasureCore(BSize size) => _layout.Measure(size);
    protected override void ArrangeCore(BRect rect) => _layout.Arrange(rect);
    protected override void Dispose(bool disposing) { if (disposing) { ++_generation; _operation?.Cancel(); _operation = null; ClearPreview(); _rows = []; } base.Dispose(disposing); }
}
