// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   43
// Annotated:        18/43
// Exempt:           27
// Human-reviewed:   0/43
// IP risk:          Low
// Security risk:    Critical
// Criteria:         18/3
// Resource impact:  7/10 max
// Unverified:       43
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Graphics.Rendering;
using Broiler.Graphics.RenderList;
using Broiler.Graphics.Windowing;
using Broiler.Graphics.Windows;
using Broiler.Mail.Application;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Settings;
using Broiler.Mail.Application.Views;
using Broiler.Input.Keyboard;
using Broiler.UI;
using Broiler.UI.Splitter;
using Broiler.UI.Standard;
using Broiler.Hosting.Windows;
using Broiler.Hosting.Windows.Accessibility;
using Broiler.Hosting.Windows.Input;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Windows.Measurement;
using Broiler.Mail.Windows.Preview;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static Broiler.Native.Windows.WindowNative;

namespace Broiler.Mail.Windows.Hosting;

/// <summary>Minimal native host. OS chrome handles moving, resizing, and closing.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=7; Fingerprint=0A6203
// Hairs-Falsified-If: a WM_GETMINMAXINFO or WM_DPICHANGED for the render child window reaches WindowsWindowSizing.OnMessage, whose Marshal reads and writes through lParam then act on the wrong window
// Hairs-Human:        PENDING
internal sealed class WindowsMailWindow : Direct2DWindow
{
    private readonly WindowsUiHost _host;
    private readonly StandardQueuedUiDispatcher _dispatcher;
    private readonly UiSession _session;
    private readonly MailShellView _shell;
    private readonly MailKeyboardNavigation _keyboard;
    private readonly AppearanceController _appearance;
    private readonly MailShellViewModel _model;
    private readonly WindowRestorePlan _restore;
    private WindowPlacement? _normal;
    private bool _maximized;
    private bool _closePending;
    private bool _isWindowResizing;
    private readonly WindowsHtmlPreviewHost _htmlPreview;
    private readonly HtmlMeasurementHost? _htmlMeasurement;
    private readonly FrameRecorder? _recorder;
    private int _exitCode;
    // A simulated display scale (demo --scale, DPI tests); null reports Windows' own.
    private double? _simulatedScale;
    // WindowsWindowSizing's default minimum client size in DIPs.
    private const int MinimumClientWidth = 640, MinimumClientHeight = 480;
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=ED2638
    // Hairs-Falsified-If: IME positioning calls receive the top-level frame handle instead of the render child window that holds keyboard focus, so the composition window is placed against the wrong client origin
    // Hairs-Human:        PENDING
    // Both bridges subclass native windows, which exist only from WM_CREATE on; see OnCreated.
    private WindowsAutomationBridge? _automationBridge;
    private WindowsInputBridge? _inputBridge;
    private MailWindowIcon? _icon;
    private readonly MailTooltips _tooltips;
    internal WindowsAutomationBridge? AutomationBridge => _host.ActiveHostWindow?.AutomationBridge ?? _automationBridge;
    internal WindowsInputBridge? InputBridge => _host.ActiveHostWindow?.InputBridge ?? _inputBridge;
    internal MailShellView Shell => _shell;
    internal MailShellViewModel Model => _model;
    internal UiSession Session => _host.ActiveHostWindow?.Session ?? _shell.ActiveAboutDialog?.Session ?? _shell.ActiveDialog?.Session ?? _session;
    internal nint NativeHandleForTests => _host.ActiveHostWindow?.NativeHandle ?? NativeHandle;
    internal nint RenderNativeHandleForTests => _host.ActiveHostWindow?.RenderHandle ?? RenderNativeHandle;
    internal nint InputHandle => RenderNativeHandle;

    // Broiler.Graphics currently exposes legacy events at this host boundary.
    // TODO: Replace this adapter when the backend exposes the neutral input source directly.
#pragma warning disable CS0618
    private readonly StandardLegacyGraphicsInputAdapter _input = new("broiler-mail-windows");
#pragma warning restore CS0618

    // Hairs-AI:           Origin=AI; Spec=ADR-0001; IP=Low; Security=Medium; Resources=3; Fingerprint=4C47CD
    // Hairs-Falsified-If: a result posted by a background mail operation runs its callback on the posting thread instead of waiting for DrainDispatcher on the window thread
    // Hairs-Human:        PENDING
    public WindowsMailWindow(MailApplication application, DemoOptions? demo = null)
        : this(application, demo, WindowRestorePlan.For(application.LoadedSettings, WindowsScreen.WorkAreas(), WindowsScreen.SystemScale()))
    {
    }

    private WindowsMailWindow(MailApplication application, DemoOptions? demo, WindowRestorePlan restore)
        : base(new BWindowOptions
        {
            Title = demo is null ? "Broiler Mail" : demo.WindowTitle,
            // Remembered geometry, already clamped to the current monitors; otherwise the initial size, centered.
            ClientWidth = restore.ClientWidth,
            ClientHeight = restore.ClientHeight,
            Left = restore.Left,
            Top = restore.Top,
            // Application-managed close must be able to keep the window open after a failed draft save.
            OwnsMessageLoop = false,
            RenderOptions = new BRenderOptions(
                Antialias: true,
                VSync: true,
                SubpixelText: true),
        })
    {
        // Before Show creates the native window, so OnCreated sizes it for this scale.
        _simulatedScale = demo?.ScalePercent / 100.0;
        _host = new WindowsUiHost(this, () => InputHandle);
        // Results posted from any thread, this one included, wait until the window drains them:
        // on the message the wake-up posts, or before the next frame if no window existed yet.
        _dispatcher = new StandardQueuedUiDispatcher(() => PostToUiThread(DrainDispatcher));
        _session = new StandardUiSessionBuilder().WithDispatcher(_dispatcher).Build(_host);
        _host.TrackFocus(_session);
        var model = application.CreateViewModel(_dispatcher);
        _model = model;
        _restore = restore;
        _normal = restore.Normal;
        _maximized = restore.Maximized;
        // A preview opens with the shell's current theme, so its caption matches and its zoom starts at the text size.
        _htmlPreview = new WindowsHtmlPreviewHost(() => _appearance?.Current)
        {
            RendererProvider = () => Renderer,
            ScaleProvider = () => DpiScale,
            UseBackgroundRaster = true,
        };
        _shell = new MailShellView(model, _htmlPreview, demo is null ? null : DemoApplication.CreateDateFormatter(), modelessComposer: true);
        _shell.Attach(_session);
        _keyboard = _shell.CreateKeyboardNavigation(_session);
        _host.KeyboardFilter = (ownerSession, input) => _shell.CreateKeyboardNavigation(ownerSession).Handle(input);
        _shell.ActivateInboxHost = () => Broiler.Native.Windows.WindowNative.SetForegroundWindow(NativeHandle);
        _tooltips = new MailTooltips(this, _session, _shell.Window, Invalidate);
        // The caption names the folder and account; a demo keeps its fixture title so a capture is never taken for real mail.
        if (demo is null)
        {
            string caption = "";
            void UpdateCaption() { if (model.WindowTitle is var next && next != caption) SetTitle(caption = next); }
            model.Inbox.Changed += (_, _) => UpdateCaption();
            model.Account.Changed += (_, _) => UpdateCaption();
            UpdateCaption();
        }
        (_shell.ActiveDialog?.Session ?? _session).SetFocus(_shell.NavigationFocus);
        // Saved theme and OS appearance changes re-theme the live controls; no restart is needed. In high
        // contrast the palette comes from the system's own contrast colors.
        _appearance = new AppearanceController(_session, model.Settings, _host, MailSystemSettings.HighContrastTheme);
        _tooltips.ApplyTheme(_appearance.Current ?? StandardControlPaint.Theme);
        _appearance.Applied += (_, _) =>
        {
            WindowsTitleBar.ApplyDarkMode(NativeHandle, _appearance.Current!.IsDark);
            _tooltips.ApplyTheme(_appearance.Current);
            // An open HTML preview follows too; it runs its own session on its own thread.
            _htmlPreview.ApplyTheme(_appearance.Current);
            _htmlMeasurement?.ApplyTheme(_appearance.Current);
            foreach (var hostWindow in _host.HostWindows)
                hostWindow.ApplyTheme(_appearance.Current);
            Invalidate();
        };
        if (demo is { Interactive: false })
        {
            var driver = DemoScenarioDriver.Start(demo, model, _shell, _dispatcher);
            if (demo.Measure is not null)
            {
                if (DemoOptions.MeasuresPreview(demo.Measure.Value)) _htmlMeasurement = new(() => _appearance.Current);
                _recorder = new FrameRecorder(demo.Detail);
                MeasurementRun.Start(this, _recorder, demo, driver.Completion);
            }
        }
        StateChanged += (_, _) => _ = RememberLayout();
        CloseRequested += (_, _) => RequestClose();
        Closed += (_, _) => PostQuitMessage(_exitCode);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=DC0DA0
    // Hairs-Falsified-If: a GetMessage return of -1 is passed to TranslateMessage and DispatchMessage instead of ending the loop with a Win32Exception
    // Hairs-Human:        PENDING
    protected override int RunCore()
    {
        // Broiler's secondary-window mode delegates close requests. Own its outer loop here so
        // a close can wait for autosave without blocking dispatch or silently dropping edits.
        Show();
        DrainDispatcher();
        if (_restore.MoveAfterShow is { } position) WindowsScreen.MoveTo(NativeHandle, position.Left, position.Top);
        if (_restore.Maximized) SetWindowState(BWindowState.Maximized);
        while (true)
        {
            int result = GetMessage(out MSG message, nint.Zero, 0, 0);
            if (result == -1) throw new Win32Exception(Marshal.GetLastWin32Error());
            if (result == 0) return unchecked((int)message.WParam);
            TranslateMessage(ref message);
            DispatchMessage(ref message);
            // --measure --detail: the render window's WM_PAINT has rendered and presented the frame it built. The
            // frame window's own WM_PAINT draws nothing, so it cannot present a frame built elsewhere (a resize).
            if (message.Message == 0x000F && _recorder is { Detail: true })
            {
                if (_host.ActiveHostWindow is { Measurement: not null } measured)
                {
                    if (message.Hwnd == measured.RenderHandle) _recorder.EndPaint();
                }
                else if (message.Hwnd == RenderNativeHandle) _recorder.EndPaint();
            }
        }
    }

    /// <summary>
    /// Records the normal bounds (kept unchanged while maximized or minimized), the maximized state,
    /// and the inbox split, and saves them quietly through the settings view model.
    /// </summary>
    private Task RememberLayout()
    {
        if (WindowState != BWindowState.Minimized) _maximized = WindowState == BWindowState.Maximized;
        if (WindowState == BWindowState.Normal && WindowsScreen.OuterBounds(NativeHandle) is { } outer)
        {
            _normal = new WindowPlacement
            {
                Left = outer.Left, Top = outer.Top, Width = outer.Width, Height = outer.Height,
                // The minimum-size handling can leave a fraction of a DIP below the limit at some scales.
                ClientWidth = Math.Clamp((int)Math.Round(ClientSize.Width), 640, 7680),
                ClientHeight = Math.Clamp((int)Math.Round(ClientSize.Height), 480, 4320),
            };
        }
        var placement = _normal is null ? null : _normal with { Maximized = _maximized };
        return _model.Settings.RememberLayoutAsync(placement, _model.Inbox.SplitterFraction);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=3; Fingerprint=7E4CEC
    // Hairs-Falsified-If: the window closes although PrepareCloseAsync returned false or threw, discarding an unsaved draft
    // Hairs-Human:        PENDING
    private async void RequestClose()
    {
        if (_closePending) return;
        _closePending = true;
        // Capture geometry while the window still exists; the write finishes before the window closes.
        var layout = RememberLayout();
        bool saved;
        try { saved = await _shell.PrepareCloseAsync().ConfigureAwait(false); }
        catch (Exception error) { System.Diagnostics.Debug.WriteLine(error); saved = false; }
        try { await layout.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false); }
        catch (Exception error) { System.Diagnostics.Debug.WriteLine(error); }
        PostToUiThread(() =>
        {
            _closePending = false;
            if (saved) Close();
            else { _shell.ShowView("compose"); Invalidate(); }
        });
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=7; Fingerprint=AA8045
    // Hairs-Falsified-If: a mail result queued before a paint is not applied until a later frame, so the painted frame shows the state from before that result
    // Hairs-Human:        PENDING
    protected override BRenderList? BuildRenderList(BSize clientSize)
    {
        var recorder = _host.ActiveHostWindow?.Measurement is null ? _recorder : null;
        var frame = recorder?.BeginFrame();
        _host.Update(clientSize, DpiScale);
        DrainDispatcher();
        UpdateHtmlResize();
        BRenderList renderList;
        FramePhases? phases = null;
        // --measure --detail times layout and the render list apart; otherwise the frame is built as always.
        if (recorder is { Detail: true })
        {
            renderList = FramePhaseTimer.Render(_session, Stopwatch.GetTimestamp(), out var timed);
            phases = timed;
        }
        else renderList = _session.RenderFrame();
        if (frame is { } begin) recorder!.EndFrame(begin, phases);
        return renderList;
    }

    /// <summary>The window's display scale, or the simulated one after --scale or <see cref="SimulateDpiChange"/>.</summary>
    public override double DpiScale => _simulatedScale ?? base.DpiScale;

    internal WindowsUiHost Host => _host;

    /// <summary>Windows' own scale for the window, whether or not a simulated one is rendered.</summary>
    internal double SystemDpiScale => base.DpiScale;

    /// <summary>
    /// Changes the scale the way a WM_DPICHANGED from Windows does, for checks on one monitor: from now on
    /// <see cref="DpiScale"/> reports <paramref name="scale"/> to layout, rendering, input, UI Automation, and
    /// the IME, and the message resizes the window to <paramref name="suggested"/> (outer bounds in physical
    /// pixels) through the same handlers as a real change. Windows' own DPI for the window and its frame stay
    /// unchanged, so this shows Mail's reaction to a scale change, not a monitor move. Call it on the window thread.
    /// </summary>
    internal void SimulateDpiChange(double scale, PixelRect suggested)
    {
        _simulatedScale = scale;
        WindowsScreen.SendDpiChanged(NativeHandle, (uint)Math.Round(scale * 96), suggested);
    }

    // UI-12 measurement hooks; only a --measure demo run uses them.
    internal bool RunOnUiThread(Action action) => PostToUiThread(action);

    internal HtmlMeasurementHost HtmlMeasurement => _htmlMeasurement ?? throw new InvalidOperationException("HTML measurement was not requested.");

    /// <summary>The recorder of a --measure run; null otherwise.</summary>
    internal FrameRecorder? Recorder => _recorder;

    internal void MeasureComposerWindow()
    {
        if (_host.ActiveHostWindow is { } composer && _recorder is { } recorder)
            composer.Measurement = recorder;
    }

    internal void DispatchMeasured(UiInputEvent input)
    {
        _recorder?.MarkInput();
        long started = Stopwatch.GetTimestamp();
        if (_host.ActiveHostWindow is { Measurement: not null } measured)
            measured.DispatchMeasuredInput(input);
        else Dispatch(input);
        _recorder?.EndDispatch(started);
    }

    internal void DispatchUnmeasured(UiInputEvent input)
    {
        if (_host.ActiveHostWindow is { Measurement: not null } measured) measured.DispatchMeasuredInput(input);
        else Dispatch(input);
    }

    internal void ApplyThemeForMeasurement(StandardThemeTokens tokens)
    {
        _recorder?.MarkInput();
        long started = Stopwatch.GetTimestamp();
        StandardThemeController.Apply(_session, tokens);
        WindowsTitleBar.ApplyDarkMode(NativeHandle, tokens.IsDark);
        Invalidate();
        _recorder?.EndDispatch(started);
    }

    internal (int Width, int Height) OuterSize() => WindowsScreen.OuterSize(NativeHandle);

    internal void ResizeForMeasurement(int width, int height)
    {
        // The resize draws and presents its frame before SetWindowPos returns, so the mark comes first.
        _recorder?.MarkInput();
        WindowsScreen.Resize(NativeHandle, width, height);
        _recorder?.EndPaint();
    }

    internal void CloseAfterMeasurement(int exitCode)
    {
        _exitCode = exitCode;
        Close();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=2CD656
    // Hairs-Falsified-If: an exception thrown by one queued UI callback escapes Drain and ends the message loop or aborts the frame being built
    // Hairs-Human:        PENDING
    private void DrainDispatcher()
    {
        // Log a failing callback as Direct2DWindow logs its own posted callbacks. The callbacks
        // after it stay queued, and the dispatcher has already asked for another drain.
        try { _dispatcher.Drain(); }
        catch (Exception exception)
        {
            GlobalExceptionHandler.LogException(exception, "WindowsMailWindow.DrainDispatcher");
            System.Diagnostics.Debug.WriteLine(exception);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=53A44C
    // Hairs-Falsified-If: after a resize or DPI change the UI session lays out against the old viewport size or scale until another resize arrives
    // Hairs-Human:        PENDING
    /// <summary>
    /// Runs during WM_CREATE, once both the frame and the render child exist and before the window is
    /// shown. Constructing the bridges earlier passed zero handles, so neither subclassed anything: UI
    /// Automation clients saw an empty render pane, and native IME and wheel handling never ran.
    /// </summary>
    protected override void OnCreated()
    {
        base.OnCreated();
        _icon = MailWindowIcon.TryAttach(NativeHandle);
        _automationBridge ??= new WindowsAutomationBridge(RenderNativeHandle, _session, _shell.Window, () => DpiScale);
        _inputBridge ??= new WindowsInputBridge(NativeHandle, RenderNativeHandle, _session, _keyboard.Handle, () => DpiScale, Invalidate);
        // The focus was set before the render window existed; its IME state follows it from now on.
        _host.FollowFocus();
        // Before the first paint, so a dark caption never flashes light.
        WindowsTitleBar.ApplyDarkMode(NativeHandle, _appearance.Current!.IsDark);
        // The window was sized from the option DIPs at the system scale, with a frame for that scale.
        // On a monitor with another scale it renders at that monitor's scale (Windows sends no
        // WM_DPICHANGED for a new window) and draws that monitor's frame; a simulated scale need not
        // be the system's either. Before the window is shown, give it the planned DIP client size at
        // the scale it has, so a remembered size reopens as it was instead of drifting with every start.
        double scale = DpiScale;
        WindowsScreen.FitClient(NativeHandle, (int)Math.Round(_restore.ClientWidth * scale), (int)Math.Round(_restore.ClientHeight * scale),
            centered: _restore.Left is null);
    }

    protected override void OnResized(BSize clientSize, double dpiScale)
    {
        _host.Update(clientSize, dpiScale);
        Invalidate();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=1; Fingerprint=5BFC39
    // Hairs-Falsified-If: a WM_GETMINMAXINFO or WM_DPICHANGED addressed to a window other than NativeHandle is handed to WindowsWindowSizing.OnMessage, which then writes through that message's lParam
    // Hairs-Human:        PENDING
    protected override void OnNativeWindowMessage(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if (hwnd == NativeHandle)
        {
            WindowsWindowSizing.OnMessage(hwnd, message, lParam, DpiScale);
            // WM_GETMINMAXINFO: a simulated scale keeps Windows' frame and needs its own pixels on any desktop.
            if (message == 0x0024 && _simulatedScale is { } simulated)
                WindowsScreen.SimulatedTrackSize(hwnd, lParam, (int)Math.Ceiling(MinimumClientWidth * simulated), (int)Math.Ceiling(MinimumClientHeight * simulated));
            _inputBridge?.OnTopLevelMessage(message, wParam, lParam);
            // WM_SIZING: defer expensive HTML reflow and tile re-raster while dragging the window border.
            if (message == 0x0214)
            {
                _isWindowResizing = true;
                UpdateHtmlResize();
            }
            // WM_EXITSIZEMOVE: one write when a move or resize ends, never one per pixel.
            if (message == 0x0232)
            {
                _isWindowResizing = false;
                UpdateHtmlResize();
                _ = RememberLayout();
            }
            // WM_SETTINGCHANGE, WM_THEMECHANGED, WM_SYSCOLORCHANGE. A switch between two contrast themes changes
            // only the colors, so the palette is resolved again even when the settings stay the same.
            if (message is 0x001A or 0x031A or 0x0015)
            {
                OnSystemThemeOrColorChanged();
            }
        }
    }

    private void UpdateHtmlResize() =>
        _htmlPreview.SetLiveResizing(_isWindowResizing || _session.CapturedElement is UiSplitter);

    protected override void OnGraphicsResourcesReleasing() => _htmlPreview?.ReleaseGraphicsResources();

    internal void OnSystemThemeOrColorChanged()
    {
        _host.RefreshSettings();
        foreach (var hostWindow in _host.HostWindows)
            hostWindow.RefreshSettings();
        _appearance.Apply();
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=626D97
    // Hairs-Falsified-If: pressing a mouse button over a control delivers no pointer-down input to the UI session, or delivers it as a pointer move
    // Hairs-Human:        PENDING
    protected override void OnPointerDown(BPointerEventArgs e) => Dispatch(_input.FromPointerButton(e));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=EF3419
    // Hairs-Falsified-If: releasing a mouse button delivers no pointer-up input to the UI session, so a pressed button never completes its click
    // Hairs-Human:        PENDING
    protected override void OnPointerUp(BPointerEventArgs e) => Dispatch(_input.FromPointerButton(e));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=780407
    // Hairs-Falsified-If: moving the pointer delivers a button event to the UI session instead of a move, starting a click or drag the user did not make
    // Hairs-Human:        PENDING
    protected override void OnPointerMove(BPointerEventArgs e) => Dispatch(_input.FromPointerMove(e));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=13EC08
    // Hairs-Falsified-If: a wheel notch over the message list delivers no wheel input to the UI session, so the list does not scroll
    // Hairs-Human:        PENDING
    protected override void OnMouseWheel(BMouseWheelEventArgs e) => Dispatch(_input.FromMouseWheel(e));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=C5177F
    // Hairs-Falsified-If: a key press reaches MailKeyboardNavigation or the UI session as a key-up transition
    // Hairs-Human:        PENDING
    protected override void OnKeyDown(BKeyEventArgs e) => Dispatch(_input.FromKey(e, KeyboardKeyTransition.Down));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=C41524
    // Hairs-Falsified-If: a key release reaches MailKeyboardNavigation or the UI session as a key-down transition, repeating the action of that key
    // Hairs-Human:        PENDING
    protected override void OnKeyUp(BKeyEventArgs e) => Dispatch(_input.FromKey(e, KeyboardKeyTransition.Up));
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; Fingerprint=8F04BC
    // Hairs-Falsified-If: a character committed through WM_CHAR or the IME is inserted into the focused editor a number of times other than once
    // Hairs-Human:        PENDING
    protected override void OnTextInput(BTextInputEventArgs e) => _inputBridge?.ProcessTextInput(e.Character);

    protected override void OnAnimationTick() => _tooltips.Tick();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=7ABD26
    // Hairs-Falsified-If: an input that MailKeyboardNavigation handles, such as Tab, is also dispatched to the UI session and inserts text into the focused editor
    // Hairs-Human:        PENDING
    private void Dispatch(UiInputEvent input)
    {
        // Application navigation owns Tab; dispatching it to RichEdit first would also insert text.
        if (_keyboard.Handle(input) || _session.DispatchInput(input))
            Invalidate();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=D20E5E
    // Hairs-Human:        PENDING
    protected override void CloseCore()
    {
        try { (_shell.ActiveDialog?.Session ?? _session).SetFocus(null); }
        catch (Exception) { }
        try
        {
            base.CloseCore();
        }
        catch (COMException)
        {
        }
        catch (Exception)
        {
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=1948EB
    // Hairs-Falsified-If: an HTML preview opened from this mail window stays open after the mail window is disposed
    // Hairs-Human:        PENDING
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _icon?.Dispose();
            try { _automationBridge?.Dispose(); } catch (Exception) { }
            _automationBridge = null;
            _inputBridge?.Dispose();
            _shell.Dispose();
            _host.DisposeHostWindows();
            _htmlPreview.Dispose();
            _htmlMeasurement?.Dispose();
            _appearance.Dispose();
            _session.Dispose();
        }
        base.Dispose(disposing);
    }
}
