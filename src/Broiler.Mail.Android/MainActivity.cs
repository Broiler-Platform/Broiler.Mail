using Android.App;
using Android.Content;
using Android.Window;
using Broiler.UI.Standard;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Views;
using Android.Widget;
using Broiler.Hosting.Android;
using Broiler.UI;
using Broiler.UI.Edit;

namespace Broiler.Mail.Android;

[Activity(Label = "Broiler Mail", Theme = "@android:style/Theme.Material.Light.NoActionBar",
    MainLauncher = true, Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize |
        ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.UiMode |
        ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public sealed class MainActivity : Activity
{
    private AndroidBroilerView? _view;
    private MailAndroidUiHost? _host;
    private MailSession? _mail;
    private Broiler.Mail.Application.MailApplication? _application;
    private bool _destroyed;
    private bool _closing;
    private bool _resumed;
    private AlertDialog? _passwordDialog;
    private UiEdit? _passwordOwner;
    private AndroidFilePicker? _files;
    private BackCallback? _backCallback;

    protected override async void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            _backCallback = new BackCallback(HandleBack);
            OnBackInvokedDispatcher?.RegisterOnBackInvokedCallback(0, _backCallback);
        }
        Window?.SetSoftInputMode(SoftInput.AdjustResize);
        SetContentView(new TextView(this) { Text = "Opening Broiler Mail…" });
        try
        {
            // NoBackupFilesDir also excludes data from automatic backup on newer Android versions.
            var directory = NoBackupFilesDir?.AbsolutePath
                ?? throw new IOException("Private application storage is unavailable.");
            var application = await Task.Run(() => CompositionRoot.OpenAsync(directory,
                new AndroidCredentialStore(Path.Combine(directory, "credentials"))));
            if (_destroyed)
            {
                application.Dispose();
                return;
            }
            _application = application;

            Broiler.Graphics.Text.BSystemFonts.InstallFontFileResolver();
            var initialTheme = Broiler.Mail.Application.Views.AppearancePolicy.Resolve(application.LoadedSettings.Theme,
                MailAndroidUiHost.Read(Resources!.Configuration!));
            var view = _view = new AndroidBroilerView(this, initialTheme.Surface);
            _files = new AndroidFilePicker(this);
            _host = new MailAndroidUiHost(_view, Resources!.Configuration!, NotifyCaretChanged);
            // View.Post always queues, unlike PostToUiThread's inline main-thread path.
            _mail = new MailSession(application, _host, action => { if (!_destroyed) view.Post(action); }, _files, OpenUrl);
            _mail.Model.Settings.Changed += (_, _) => view.Post(ApplySystemBars);
            _mail.Session.SemanticChanged += (_, change) =>
            {
                // Password controls intentionally publish no readable caret/text to platform IMEs.
                if (change.Change == UiSemanticChangeKind.FocusChanged &&
                    _mail?.Session.FocusedElement is UiEdit { IsPassword: true } password)
                    RequestPasswordEntry(password);
            };
            _view.RenderFrame = _mail.RenderFrame;
            _view.DispatchInput = _mail.Dispatch;
            _view.GetSession = () => _mail?.Session;
            var content = new MailInsetLayout(this);
            content.AddView(_view, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
            SetContentView(content);
            ApplySystemBars();
            _view.SetResumed(_resumed);
        }
        catch (Exception error)
        {
            ReleaseMail();
            // Startup failures must not leak paths, account data, or secrets into Android logs.
            global::Android.Util.Log.Error("Broiler.Mail", $"Startup failed ({error.GetType().Name}).");
            if (!_destroyed) SetContentView(new TextView(this)
                { Text = "Broiler Mail could not start. Close and reopen the app to retry." });
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        _resumed = true;
        _view?.SetResumed(true);
    }

    protected override void OnPause()
    {
        _resumed = false;
        _view?.SetResumed(false);
        if (_mail is { } mail) _ = SaveDraftAsync(mail);
        base.OnPause();
    }

    private async Task SaveDraftAsync(MailSession mail)
    {
        try { await mail.SaveDraftAsync(); }
        catch (Exception) { /* The draft journal reports save failures in the composer. */ }
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        _host?.Refresh(newConfig);
        ApplySystemBars();
        _view?.InvalidateFrame();
    }

    public override bool DispatchKeyEvent(KeyEvent? e) =>
        _passwordDialog is null && e is not null && _view?.ProcessKeyEvent(e) == true || base.DispatchKeyEvent(e);

    private void ApplySystemBars()
    {
        if (_mail is not { } mail || Window is not { } window) return;
        var theme = StandardControlPaint.GetTheme(mail.Shell.Window);
        var color = global::Android.Graphics.Color.Argb(theme.Surface.A, theme.Surface.R, theme.Surface.G, theme.Surface.B);
        window.DecorView.SetBackgroundColor(color);
        if (_view?.Parent is View content) content.SetBackgroundColor(color);
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && window.InsetsController is { } controller)
        {
            const int light = (int)WindowInsetsControllerAppearance.LightStatusBars | (int)WindowInsetsControllerAppearance.LightNavigationBars;
            controller.SetSystemBarsAppearance(theme.IsDark ? 0 : light, light);
        }
        else
        {
#pragma warning disable CS0618
            var light = SystemUiFlags.LightStatusBar;
            if (OperatingSystem.IsAndroidVersionAtLeast(26)) light |= SystemUiFlags.LightNavigationBar;
            var flags = window.DecorView.SystemUiVisibility;
            window.DecorView.SystemUiVisibility = (StatusBarVisibility)(theme.IsDark ? (int)flags & ~(int)light : (int)flags | (int)light);
#pragma warning restore CS0618
        }
        _view?.InvalidateFrame();
    }

    private void NotifyCaretChanged(UiTextCaretInfo? caret)
    {
        if (caret?.Owner is not UiEdit { IsPassword: true } owner)
        {
            _view?.NotifyCaretChanged(caret);
            return;
        }
        RequestPasswordEntry(owner);
    }

    private static string PasswordTitle(UiEdit owner)
    {
        string? title = owner.AccessibleName ?? (owner.LabeledBy as Broiler.UI.Label.UiLabel)?.Text;
        return title is null or "Password / app password" ? "IMAP password / app password" : title;
    }

    private void RequestPasswordEntry(UiEdit owner)
    {
        // The shared SurfaceView advertises ordinary text to the IME. Use Android's password
        // editor for secrets so suggestions/personalized learning are disabled at entry time.
        if (_passwordOwner == owner || _passwordDialog is not null) return;
        _view?.NotifyCaretChanged(null);
        _passwordOwner = owner;
        _view?.Post(() =>
        {
            if (_destroyed || owner.IsDisposed || _mail?.Session.FocusedElement != owner)
            { _passwordOwner = null; return; }
            var editor = new EditText(this)
            {
                InputType = global::Android.Text.InputTypes.ClassText | global::Android.Text.InputTypes.TextVariationPassword,
                ImeOptions = (global::Android.Views.InputMethods.ImeAction)global::Android.Views.InputMethods.ImeFlags.NoExtractUi,
                Text = owner.Text,
            };
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
                editor.ImeOptions |= (global::Android.Views.InputMethods.ImeAction)global::Android.Views.InputMethods.ImeFlags.NoPersonalizedLearning;
            editor.SetFilters([new global::Android.Text.InputFilterLengthFilter(1280)]);
            _passwordDialog = new AlertDialog.Builder(this)!.SetTitle(PasswordTitle(owner))!
                .SetView(editor)!.SetPositiveButton("Use password", (_, _) =>
                {
                    if (!owner.IsDisposed) owner.Text = editor.Text ?? "";
                })!.SetNegativeButton("Cancel", (_, _) => { })!.Create();
            _passwordDialog!.DismissEvent += (_, _) =>
            {
                _mail?.Session.SetFocus(null);
                editor.Text = "";
                editor.Dispose();
                _passwordDialog = null;
                _passwordOwner = null;
            };
            _passwordDialog.Show();
            editor.RequestFocus();
            _passwordDialog.Window?.SetSoftInputMode(SoftInput.StateAlwaysVisible);
        });
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (_files?.Complete(requestCode, resultCode, data) != true) base.OnActivityResult(requestCode, resultCode, data);
    }

    private void OpenUrl(Uri uri)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme is not ("http" or "https")) return;
        using var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(uri.AbsoluteUri));
        try { StartActivity(intent); }
        catch (ActivityNotFoundException) { Toast.MakeText(this, "No browser is available.", ToastLength.Short)?.Show(); }
    }

    private sealed class BackCallback(Action back) : Java.Lang.Object, IOnBackInvokedCallback
    {
        public void OnBackInvoked() => back();
    }

    public override void OnBackPressed() => HandleBack();

    private async void HandleBack()
    {
        if (_closing) return;
        if (_mail is null) { Finish(); return; }
        if (_mail.TryGoBack()) { _view?.InvalidateFrame(); return; }
        _closing = true;
        try
        {
            if (await _mail.PrepareCloseAsync()) Finish();
            else Toast.MakeText(this, "Finish sending or save the draft before closing.", ToastLength.Long)?.Show();
        }
        catch (Exception)
        {
            Toast.MakeText(this, "The draft could not be saved. Please try again.", ToastLength.Long)?.Show();
        }
        finally { _closing = false; }
    }

    protected override void OnDestroy()
    {
        _destroyed = true;
        if (OperatingSystem.IsAndroidVersionAtLeast(33) && _backCallback is { } callback)
        {
            OnBackInvokedDispatcher?.UnregisterOnBackInvokedCallback(callback);
            callback.Dispose();
        }
        _files?.Dispose();
        _passwordDialog?.Dismiss();
        _view?.SetResumed(false);
        ReleaseMail();
        base.OnDestroy();
    }

    private void ReleaseMail()
    {
        _mail?.Dispose();
        _application?.Dispose();
        _application = null;
        _host?.Dispose();
        _mail = null;
        _host = null;
        _view = null;
    }
}
