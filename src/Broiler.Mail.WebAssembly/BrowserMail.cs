using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.WebAssembly;
using Broiler.Input;
using Broiler.Input.Keyboard;
using Broiler.Input.Mouse;
using Broiler.Input.Text;
using Broiler.Mail.Application.Preview;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.WebAssembly;

internal sealed partial class BrowserMail
{
    private static readonly InputDeviceId PointerDevice = InputDeviceId.FromOpaqueValue("mail-browser-pointer");
    private static readonly InputDeviceId KeyboardDevice = InputDeviceId.FromOpaqueValue("mail-browser-keyboard");
    private static readonly InputDeviceId TextDevice = InputDeviceId.FromOpaqueValue("mail-browser-text");
    private static BrowserMail? _app;
    private readonly BrowserCanvasHost _host;
    private readonly FixtureMailbox _fixture;
    private readonly Broiler.UI.ComboBox.Standard.StandardComboBox _senderChoice;
    private readonly StandardQueuedUiDispatcher _dispatcher;
    private readonly UiSession _session;
    private readonly MailShellViewModel _model;
    private readonly MailShellView _shell;
    private readonly MailKeyboardNavigation _keyboard;
    private readonly StandardListView _messages;
    private readonly StandardEdit _inboxFilter;
    private readonly StandardButton _clearInboxFilter;
    private readonly StandardButton _reply;
    private readonly StandardButton _back;
    private readonly ScrollableMessageText _readerText;
    private readonly UiElement _draftEditor;
    private readonly StandardButton _replyDetails;
    private long _sequence;
    private MouseButtons _buttons;

    private BrowserMail(BrowserCanvasHost host, StandardQueuedUiDispatcher dispatcher, MailShellViewModel model, FixtureMailbox fixture)
    {
        _host = host;
        _fixture = fixture;
        _dispatcher = dispatcher;
        _model = model;
        _session = new StandardUiSessionBuilder().WithDispatcher(dispatcher).Build(host);
        var dates = new MessageDateFormatter(new FixtureClock(), CultureInfo.GetCultureInfo("en-US"));
        _shell = new MailShellView(model, dates: dates,
            files: new UnavailableMailFilePicker("Local files are outside this fixture preview."), modelessComposer: true);
        _shell.Attach(_session);
        _keyboard = _shell.CreateKeyboardNavigation(_session);
        var controls = Descendants(_shell.GetContent("inbox")).ToArray();
        _messages = controls.OfType<StandardListView>().Single(list => list.AccessibleName == "Messages");
        _inboxFilter = controls.OfType<StandardEdit>().Single(edit => edit.AccessibleName == "Search loaded messages");
        _clearInboxFilter = controls.OfType<StandardButton>().Single(button => button.AccessibleName == "Clear loaded-message search");
        _reply = controls.OfType<StandardButton>().Single(button => button.Text == "Reply");
        _back = controls.OfType<StandardButton>().Single(button => button.Text == InboxView.BackText);
        _readerText = controls.OfType<ScrollableMessageText>().Single();
        var composer = Descendants(_shell.GetContent("compose")).ToArray();
        _draftEditor = composer.OfType<Broiler.UI.RichEdit.Standard.StandardRichEdit>().Single();
        _senderChoice = composer.OfType<Broiler.UI.ComboBox.Standard.StandardComboBox>().Single(box => box.AccessibleName == "From address");
        _replyDetails = composer.OfType<StandardButton>().Single(button => button.AccessibleName == "Reply details");
        _session.SetFocus(_shell.NavigationFocus);
        var appearance = new AppearanceController(_session, model.Settings, host);
        appearance.Applied += (_, _) => host.Background = appearance.Current!.Surface;
        host.Background = appearance.Current!.Surface;
    }

    private static IEnumerable<UiElement> Descendants(UiElement element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var descendant in Descendants(child))
                yield return descendant;
    }

    internal static async Task StartAsync()
    {
        await BrowserCanvasRenderer.LoadModuleAsync(BrowserInterop.AssetUrl("broiler.graphics.webassembly.js"));
        var renderer = new BrowserCanvasRenderer();
        renderer.Initialize("#mail-canvas");
        var host = new BrowserCanvasHost(renderer);
        var fixture = new FixtureMailbox(BrowserInterop.SimulateSubmission(), BrowserInterop.AccountSetup(), BrowserInterop.OfflineSync(), BrowserInterop.StorageMaintenance(), BrowserInterop.BatchTriage());
        var app = fixture.Create();
        await app.InitializeAsync();
        // This fixture uses the default single-threaded browser runtime.
        var dispatcher = new StandardQueuedUiDispatcher(BrowserInterop.ScheduleFrame);
        _app = new BrowserMail(host, dispatcher, app.CreateViewModel(dispatcher), fixture);
        BrowserInterop.Ready();

    }

    [JSExport]
    internal static void Resize(double width, double height, double dpr) => _app?._host.Resize(width, height, dpr);

    [JSExport]
    internal static void Appearance(bool dark, bool reducedMotion, bool highContrast, double textScale) =>
        _app?._host.UpdateAppearance(dark, reducedMotion, highContrast, textScale);

    [JSExport]
    internal static void Render()
    {
        if (_app is not { } app) return;
        app._dispatcher.Drain();
        app._session.RenderFrame();
        var caret = app._host.Caret;
        bool textFocused = caret is not null && ReferenceEquals(caret.Owner, app._session.FocusedElement);
        BrowserInterop.PublishCaret(textFocused, caret?.Bounds.Left ?? 0, caret?.Bounds.Bottom ?? 0);
    }

    [JSExport]
    internal static void Pointer(string kind, double x, double y, int buttons, int button, int modifiers, double time)
    {
        if (_app is not { } app) return;
        var position = InputPoint.ClientDeviceIndependentPixels(x, y);
        app._buttons = (MouseButtons)buttons;
        var header = app.Header(PointerDevice, time);
        if (kind == "move")
            app.Dispatch(UiInputEvent.FromMouseMove(new MouseMoveEvent(header, position, app._buttons)));
        else
            app.Dispatch(UiInputEvent.FromMouseButton(new MouseButtonEvent(header, position, app._buttons,
                button switch { 0 => MouseButton.Left, 1 => MouseButton.Middle, 2 => MouseButton.Right, _ => MouseButton.None },
                kind == "down" ? MouseButtonTransition.Down : MouseButtonTransition.Up, Modifiers: (InputModifiers)modifiers)));
    }

    [JSExport]
    internal static void CancelPointer(double time)
    {
        if (_app is not { } app) return;
        foreach (var (flag, button) in new[] { (MouseButtons.Left, MouseButton.Left), (MouseButtons.Right, MouseButton.Right), (MouseButtons.Middle, MouseButton.Middle) })
        {
            if ((app._buttons & flag) == 0) continue;
            app._buttons &= ~flag;
            app.Dispatch(UiInputEvent.FromMouseButton(new MouseButtonEvent(app.Header(PointerDevice, time),
                InputPoint.ClientDeviceIndependentPixels(-1, -1), app._buttons, button, MouseButtonTransition.Up)));
        }
        if (app._session.CapturedElement is { } captured) app._session.ReleaseInputCapture(captured);
    }

    [JSExport]
    internal static void Wheel(double x, double y, double delta, bool horizontal, double time)
    {
        if (_app is not { } app || delta == 0) return;
        app.Dispatch(UiInputEvent.FromMouseWheel(new MouseWheelEvent(app.Header(PointerDevice, time),
            InputPoint.ClientDeviceIndependentPixels(x, y), app._buttons,
            horizontal ? MouseWheelAxis.Horizontal : MouseWheelAxis.Vertical, delta)));
    }

    [JSExport]
    internal static void Key(string key, int code, bool down, int modifiers, bool repeat, double time)
    {
        if (_app is not { } app) return;
        app.Dispatch(UiInputEvent.FromKeyboardKey(new KeyboardKeyEvent(app.Header(KeyboardDevice, time),
            KeyboardKey.FromName(key), down ? KeyboardKeyTransition.Down : KeyboardKeyTransition.Up,
            (KeyboardModifierState)modifiers, code, ScanCode: 0, RepeatCount: repeat ? 2 : 1,
            IsExtended: false, WasDown: repeat)));
    }

    [JSExport]
    internal static void Text(string text, double time)
    {
        if (_app is { } app && text.Length != 0)
            app.Dispatch(UiInputEvent.FromTextInput(new TextInputEvent(app.Header(TextDevice, time), text)));
    }

    // Read-only observation of the fixture. The smoke test still uses browser pointer and keyboard events.
    [JSExport] internal static int MessageCount() => _app?._model.Inbox.Messages.Count ?? 0;
    [JSExport] internal static string OpenBody() => _app?._model.Inbox.Body?.PlainText ?? "";
    [JSExport] internal static string ActiveView() => _app?._shell.ActiveViewId ?? "";
    [JSExport] internal static bool ComposerOpen() => _app?._shell.ComposeWindow is { Visibility: UiVisibility.Visible };
    [JSExport] internal static double OriginalScrollOffset() =>
        _app?._readerText.Children.OfType<Broiler.UI.ScrollView.Standard.StandardScrollView>().Single().Offset.Y ?? 0;
    [JSExport] internal static bool ComposerHasDraft() => _app?._model.Composer.HasDraft == true;
    [JSExport] internal static string ComposerPause() => _app?._model.Composer.EditingPausedReason ?? "";
    [JSExport] internal static double ComposerControl(string control, bool vertical)
    {
        if (_app is not { } app) return -1;
        UiElement? element = control switch
        {
            "editor" => app._draftEditor,
            "original" => app._readerText.Editor,
            "messages" => app._messages,
            "Return to draft" => app._shell.ReturnToDraft,
            _ => app._shell.ComposeWindow is { } composer ? Descendants(composer).OfType<StandardButton>()
                .FirstOrDefault(button => button.Text == control) : null,
        };
        return Coordinate(element, vertical);
    }

    [JSExport] internal static bool InlineReplyOpen() => _app?._shell.IsInlineReplyOpen == true;
    [JSExport] internal static double OriginalTextHeight() => _app?._readerText.Editor.GetVisibleBounds().Height ?? 0;
    [JSExport] internal static double DraftEditorHeight() => _app?._draftEditor.GetVisibleBounds().Height ?? 0;
    [JSExport] internal static bool DraftEditorFocused() => _app is { } app && ReferenceEquals(
        app._session.FocusedElement, app._draftEditor);
    [JSExport]
    internal static double DraftActionCoordinate(string label, bool vertical) => _app is { } app
        ? Coordinate(Descendants(app._shell.GetContent("compose")).OfType<StandardButton>()
            .FirstOrDefault(button => button.Text == label), vertical)
        : -1;
    [JSExport]
    internal static double DraftPickerCoordinate(string control, bool vertical)
    {
        if (_app?._shell.Composer.Drafts is not { } drafts) return -1;
        if (control == "trigger") return Coordinate(drafts.Children.OfType<StandardButton>().Single(), vertical);
        if (drafts.Popup is not { } popup) return -1;
        if (control == "list") return Coordinate(Descendants(popup).OfType<StandardListView>().Single(), vertical);
        return Coordinate(Descendants(popup).OfType<StandardButton>()
            .FirstOrDefault(button => button.Text == control && button.IsEnabled), vertical);
    }

    [JSExport]
    internal static string FirstSavedDraftSubject() => _app?._shell.Composer.Drafts?.Popup is { } popup
        ? Descendants(popup).OfType<StandardListView>().Single().Items.FirstOrDefault()?.Text ?? ""
        : "";

    [JSExport] internal static string OfflineSyncStatus() => _app?._model.Inbox.OfflineSyncStatus ?? "";
    [JSExport] internal static bool IsBodyFromCache() => _app?._model.Inbox.IsBodyFromCache == true;
    [JSExport] internal static string StorageState(string field) => _app?._model.Settings.Storage is { } storage ? field switch
    {
        "usage" => storage.Usage, "status" => storage.Status,
        "backups" => storage.Backups.Count.ToString(),
        "stage" => storage.EmergencyConfirmation.ToString(),
        "pendingDelete" => storage.PendingBackupDeletion?.Name ?? "",
        _ => "",
    } : "";
    [JSExport] internal static double ActiveComboCoordinate(string label, bool vertical) => _app?._shell.ActiveContent is { } content
        ? Coordinate(Descendants(content).OfType<Broiler.UI.ComboBox.Standard.StandardComboBox>()
            .FirstOrDefault(combo => combo.AccessibleName == label), vertical)
        : -1;
    [JSExport] internal static double ActiveButtonCoordinate(string label, bool vertical) => _app?._shell.ActiveContent is { } content
        ? Coordinate(Descendants(content).OfType<StandardButton>()
            .FirstOrDefault(button => button.Text == label && !button.GetVisibleBounds().IsEmpty), vertical)
        : -1;
    [JSExport] internal static string FocusedButton() => _app?._session.FocusedElement is StandardButton button ? button.Text : "";
    [JSExport]
    internal static double ReaderContactCoordinate(string label, bool vertical) => _app is { } app
        ? Coordinate(Descendants(app._shell.GetContent("inbox")).OfType<StandardButton>()
            .FirstOrDefault(button => button.Text == label), vertical) : -1;
    [JSExport] internal static string FirstRecipientSuggestion() => _app is { } app
        ? Descendants(app._shell.GetContent("compose")).OfType<RecipientAutocomplete>()
            .FirstOrDefault(suggestions => !suggestions.OverlayBounds.IsEmpty)?.Matches.FirstOrDefault()?.Label ?? ""
        : "";
    [JSExport] internal static string DraftCc() => _app?._model.Composer.Cc ?? "";
    [JSExport] internal static string DraftBcc() => _app?._model.Composer.Bcc ?? "";
    [JSExport] internal static string AccountState(string field) => _app?._model.Account is { } model ? field switch
    {
        "name" => model.DisplayName,
        "imapPort" => model.Port,
        "smtpPort" => model.SmtpPort,
        "imapSaved" => model.HasPassword == true ? "yes" : "",
        "smtpSaved" => model.HasSmtpPassword == true ? "yes" : "",
        "savedName" => model.Profile?.DisplayName ?? "",
        "test" => model.ConnectionCheck.ToString(),
        "smtpTest" => model.OutgoingCheck.ToString(),
        _ => "",
    } : "";

    [JSExport] internal static double AccountControl(string label, bool vertical)
    {
        if (_app?._shell is not { ActiveViewId: "account", ActiveDialog: { } dialog }) return -1;
        var controls = Descendants(dialog);
        if (label is "incoming-tab" or "outgoing-tab")
        {
            var tabs = controls.OfType<Broiler.UI.TabView.Standard.StandardTabView>().Single();
            var bounds = tabs.GetTabHeaderBounds(label == "incoming-tab" ? 0 : 1).Intersect(tabs.GetVisibleBounds());
            return bounds.IsEmpty ? -1 : vertical ? bounds.Top + bounds.Height / 2 : bounds.Left + bounds.Width / 2;
        }
        var control = controls.OfType<Broiler.UI.Forms.Standard.FormField>().FirstOrDefault(field => field.Label.Text == label)?.Control ??
            controls.OfType<StandardButton>().FirstOrDefault(button => button.Text == label);
        return Coordinate(control, vertical);
    }

    [JSExport] internal static string DraftSender() => _app?._model.Composer.FromAddress ?? "";
    [JSExport] internal static int SimulatedSubmissions() => _app?._fixture.SimulatedSubmissions ?? 0;
    [JSExport] internal static bool SenderPickerOpen() => _app?._senderChoice.IsDropDownOpen == true;
    [JSExport] internal static bool SenderPickerEnabled() => _app?._senderChoice.IsEnabled == true;
    [JSExport] internal static double SenderPickerCoordinate(bool vertical) => Coordinate(_app?._senderChoice, vertical);
    [JSExport]
    internal static double DraftFieldCoordinate(string label, bool vertical) => _app is { } app
        ? Coordinate(Descendants(app._shell.GetContent("compose")).OfType<Broiler.UI.Forms.Standard.FormField>()
            .FirstOrDefault(field => field.Label.Text == label)?.Control, vertical)
        : -1;
    [JSExport] internal static string DraftSubject() => _app?._model.Composer.Subject ?? "";
    [JSExport] internal static string DraftTo() => _app?._model.Composer.To ?? "";
    [JSExport] internal static string DraftText() => _app?._model.Composer.PlainText ?? "";
    [JSExport] internal static bool CanSend() => _app?._model.Composer.CanSend ?? false;
    [JSExport] internal static bool UsedCpuFallback() => _app?._host.UsedCpuFallback ?? false;
    [JSExport] internal static bool IsHighContrast() => _app?._host.Settings.ContrastPreference == UiContrastPreference.More;
    [JSExport] internal static bool IsDark() => _app?._host.Settings.ColorScheme == UiColorScheme.Dark;
    [JSExport] internal static string SelectedMailbox() => _app?._model.Inbox.SelectedMailboxId ?? "";
    [JSExport] internal static bool RailInline() => _app?._shell.Workspace.IsRailInline == true;
    [JSExport] internal static bool NavigationDrawerOpen() => _app?._shell.Workspace.DrawerOpen == true;
    [JSExport] internal static bool WorkOffline() => _app?._model.Inbox.IsWorkOffline == true;
    [JSExport] internal static bool ModalOpen() => _app?._session.ModalElement is not null;
    [JSExport] internal static int SavedOriginalCount() => _app?._shell.SavedOriginals.Exports.Count ?? 0;
    [JSExport]
    internal static double UnifiedCoordinate(bool open, bool vertical)
    {
        if (_app is not { } app) return -1;
        var content = Descendants(app._shell.UnifiedInbox);
        if (open) return Coordinate(content.OfType<StandardButton>()
            .FirstOrDefault(button => button.IsEnabled && button.Text.StartsWith("Open in ", StringComparison.Ordinal)), vertical);
        var list = content.OfType<StandardListView>().Single();
        if (list.GetVisibleBounds().IsEmpty) return -1;
        return vertical ? list.ContentBounds.Top + list.EffectiveItemHeight / 2 : list.ContentBounds.Left + 36;
    }
    [JSExport] internal static int SavedInboxCount() => _app?._shell.UnifiedInbox.Rows.Count ?? 0;
    [JSExport] internal static double WorkspaceButtonCoordinate(bool connection, bool vertical) =>
        Coordinate(connection ? _app?._shell.ConnectionMode : _app?._shell.Workspace.Folders, vertical);

    [JSExport]
    internal static double FolderCoordinate(string label, bool vertical)
    {
        if (_app?._shell.Workspace.Rail is not { } rail || rail.Tree.GetVisibleBounds().IsEmpty) return -1;
        var rows = rail.Tree.Rows;
        for (int i = rail.Tree.FirstVisibleRow; i < rows.Count; i++)
        {
            if (rail.Source.GetPresentation(rows[i].Id).Label != label) continue;
            return vertical ? rail.Tree.Bounds.Top + (i - rail.Tree.FirstVisibleRow + 0.5) * rail.Tree.RowHeight
                : rail.Tree.Bounds.Left + 36 + rows[i].Depth * 16;
        }
        return -1;
    }

    private static double Coordinate(UiElement? element, bool vertical)
    {
        var bounds = element?.GetVisibleBounds() ?? BRect.Empty;
        return bounds.IsEmpty ? -1 : vertical ? bounds.Top + bounds.Height / 2 : bounds.Left + bounds.Width / 2;
    }

    [JSExport] internal static bool ListVisible() => _app is { } app && !app._messages.GetVisibleBounds().IsEmpty;

    [JSExport]
    internal static double ReaderButtonCoordinate(bool back, bool vertical)
    {
        if (_app is not { } app) return -1;
        var bounds = (back ? app._back : app._reply).GetVisibleBounds();
        return bounds.IsEmpty ? -1 : vertical ? bounds.Top + bounds.Height / 2 : bounds.Left + bounds.Width / 2;
    }

    [JSExport] internal static int FilteredMessageCount() => _app?._messages.Items.Count ?? 0;
    [JSExport] internal static string FirstVisibleRow() => _app?._messages.GetSemanticNode().Children.FirstOrDefault()?.Name ?? "";
    [JSExport] internal static string FirstRowPreview() => _app?._messages.GetSemanticNode().Children.FirstOrDefault()?.Description ?? "";
    [JSExport]
    internal static double ClearInboxFilterCoordinate(bool vertical)
    {
        if (_app is not { } app) return -1;
        var bounds = app._clearInboxFilter.GetVisibleBounds();
        return bounds.IsEmpty ? -1 : vertical ? bounds.Top + bounds.Height / 2 : bounds.Left + bounds.Width / 2;
    }

    [JSExport]
    internal static double ReplyDetailsCoordinate(bool vertical)
    {
        if (_app is not { } app) return -1;
        var bounds = app._replyDetails.GetVisibleBounds();
        return bounds.IsEmpty ? -1 : vertical ? bounds.Top + bounds.Height / 2 : bounds.Left + bounds.Width / 2;
    }

    [JSExport] internal static string FocusedEditText() => _app?._session.FocusedElement is StandardEdit { IsPassword: false } edit ? edit.Text : "";

    [JSExport] internal static double InboxFilterX() => (_app?._inboxFilter.Bounds.Left ?? 0) + 32;
    [JSExport] internal static double InboxFilterY() => _app is { } app ? app._inboxFilter.Bounds.Top + app._inboxFilter.Bounds.Height / 2 : 0;

    [JSExport] internal static bool SingleKeyTriage() => _app?._model.Settings.Settings.SingleKeyTriage == true;
    [JSExport] internal static string SelectedSubject() => _app?._model.Inbox.SelectedMessage?.Subject ?? "";
    [JSExport] internal static double SettingsControl(string name, bool vertical)
    {
        if (_app?._shell is not { ActiveViewId: "settings", ActiveDialog: { } dialog }) return -1;
        var children = Descendants(dialog).ToArray();
        if (name.EndsWith("-tab", StringComparison.Ordinal))
        {
            var tabs = children.OfType<Broiler.UI.TabView.Standard.StandardTabView>().Single();
            var rect = tabs.GetTabHeaderBounds(name == "reading-tab" ? 1 : name == "storage-tab" ? 2 : 3).Intersect(tabs.GetVisibleBounds());
            return rect.IsEmpty ? -1 : vertical ? rect.Top + rect.Height / 2 : rect.Left + rect.Width / 2;
        }
        return Coordinate(children.FirstOrDefault(child => child.AccessibleName == name ||
            child is StandardButton button && button.Text == name), vertical);
    }

    [JSExport] internal static string ContextMenuName() =>
        _app?._session.FocusedElement is Broiler.UI.Menu.Standard.StandardMenu { IsOpen: true, Parent: MailContextMenu } menu
            ? menu.AccessibleName ?? "" : "";

    [JSExport] internal static string FocusedContextOwner() =>
        _app?._session.FocusedElement?.AccessibleName ?? "";

    [JSExport] internal static int SelectedRows() => _app?._messages.SelectedItemIds.Count ?? 0;
    [JSExport] internal static double MessageRowHeight() => _app?._messages.EffectiveItemHeight ?? 0;
    [JSExport] internal static int ReadRows() => _app?._model.Inbox.Messages.Count(row => row.IsRead) ?? 0;
    [JSExport] internal static int StarredRows() => _app?._model.Inbox.Messages.Count(row => row.IsStarred) ?? 0;
    [JSExport] internal static string BatchStatus() => _app?._model.Inbox.BatchStatus ?? "";

    [JSExport] internal static double BatchButton(string text, bool vertical)
    {
        if (_app is not { } app) return -1;
        var inbox = app._shell.GetContent("inbox");
        var scope = text is "Receive mail" or "Review selected messages" ? inbox : Descendants(inbox).OfType<InboxBatchSummary>().Single();
        return Coordinate(Descendants(scope).OfType<StandardButton>().FirstOrDefault(button => button.Text == text && button.CanFocus), vertical);
    }

    [JSExport] internal static double FirstRowX() => (_app?._messages.ContentBounds.Left ?? 0) + 32;
    [JSExport] internal static double FirstRowY() =>
        _app is { } app ? app._messages.ContentBounds.Top + app._messages.EffectiveItemHeight / 2 : 0;

    private InputEventHeader Header(InputDeviceId device, double time) =>
        new(device, new InputTimestamp((long)Math.Max(0, time * 1000), 1_000_000, "browser-performance"), ++_sequence);

    private void Dispatch(UiInputEvent input)
    {
        if (!_keyboard.Handle(input)) _session.DispatchInput(input);
        BrowserInterop.ScheduleFrame();
    }

    private sealed class FixtureClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixtureMailbox.FixtureDate;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
