using Android.Content.Res;
using Broiler.Hosting.Android;
using Broiler.UI;
using Broiler.Mail.Application.Views;

namespace Broiler.Mail.Android;

internal sealed class MailAndroidUiHost(AndroidBroilerView view, Configuration configuration,
    Action<UiTextCaretInfo?> caretChanged)
    : AndroidUiHost(() => view.ViewportSize, () => view.Scale, _ => view.InvalidateFrame(),
        list => Present(view, list), view.GetClipboardText, view.SetClipboardText, caretChanged, view.Dispose), IUiSystemSettingsHost, ICompactTouchMailHost
{
    private static void Present(AndroidBroilerView view, Broiler.Graphics.RenderList.BRenderList frame)
    {
        // Paint the entire current surface using the live theme, including space exposed during a resize.
        var painted = new Broiler.Graphics.RenderList.BRenderList(frame.Commands.Count + 1);
        painted.FillRect(new Broiler.Graphics.Geometry.BRect(0, 0, view.ViewportSize.Width, view.ViewportSize.Height),
            Broiler.UI.Standard.StandardControlPaint.Theme.Surface);
        painted.Append(frame);
        view.Present(painted);
    }

    public UiSystemSettings Settings { get; private set; } = Read(configuration);
    public event EventHandler<UiSystemSettingsChangedEventArgs>? SettingsChanged;

    public bool HasHardwareKeyboard { get; private set; } = HasKeyboard(configuration);
    public event EventHandler? HardwareKeyboardChanged;

    private static bool HasKeyboard(Configuration config) => config.Keyboard == KeyboardType.Qwerty && config.HardKeyboardHidden != HardKeyboardHidden.Yes;

    public void Refresh(Configuration configuration)
    {
        bool hasKeyboard = HasKeyboard(configuration);
        if (hasKeyboard != HasHardwareKeyboard)
        {
            HasHardwareKeyboard = hasKeyboard;
            HardwareKeyboardChanged?.Invoke(this, EventArgs.Empty);
        }
        var settings = Read(configuration);
        if (settings == Settings) return;
        Settings = settings;
        SettingsChanged?.Invoke(this, new UiSystemSettingsChangedEventArgs(settings));
    }

    internal static UiSystemSettings Read(Configuration configuration) => UiSystemSettings.Default with
    {
        TextScale = configuration.FontScale,
        ColorScheme = (configuration.UiMode & UiMode.NightMask) == UiMode.NightYes
            ? UiColorScheme.Dark : UiColorScheme.Light,
    };
}
