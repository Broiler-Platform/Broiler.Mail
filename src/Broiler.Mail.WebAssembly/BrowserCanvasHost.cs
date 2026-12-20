using Broiler.Graphics.Color;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Graphics.WebAssembly;
using Broiler.UI;

namespace Broiler.Mail.WebAssembly;

internal sealed class BrowserCanvasHost(BrowserCanvasRenderer renderer) : IUiHost, IUiTextInputHost, IUiSystemSettingsHost, IUiClipboardHost
{
    public BSize ViewportSize { get; private set; } = new(1100, 720);
    public double Scale { get; private set; } = 1;
    public UiSystemSettings Settings { get; private set; } = UiSystemSettings.Default;
    public event EventHandler<UiSystemSettingsChangedEventArgs>? SettingsChanged;
    public BColor Background { get; set; } = BColor.White;
    public UiTextCaretInfo? Caret { get; private set; }
    public bool UsedCpuFallback { get; private set; }
    private string? _clipboardText;
    public void SetText(string text) => _clipboardText = text;
    public bool TryGetText(out string text) { text = _clipboardText ?? ""; return _clipboardText is not null; }

    private readonly BRenderList _portable = new();

    public void Resize(double width, double height, double scale)
    {
        ViewportSize = new(Math.Max(1, width), Math.Max(1, height));
        Scale = Math.Clamp(scale, 1, 4);
    }

    public void UpdateAppearance(bool dark, bool reducedMotion, bool highContrast, double textScale)
    {
        var previous = Settings;
        Settings = previous with
        {
            TextScale = textScale,
            ColorScheme = dark ? UiColorScheme.Dark : UiColorScheme.Light,
            ReducedMotion = reducedMotion,
            ContrastPreference = highContrast ? UiContrastPreference.More : UiContrastPreference.NoPreference,
        };
        if (Settings != previous) SettingsChanged?.Invoke(this, new(Settings));
    }

    public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
    public void Invalidate(UiInvalidation invalidation) => BrowserInterop.ScheduleFrame();

    public void Present(BRenderList renderList)
    {
        var result = renderer.PresentFrame(UsePortableDialogBars(renderList), (int)Math.Ceiling(ViewportSize.Width * Scale),
            (int)Math.Ceiling(ViewportSize.Height * Scale), Scale, ViewportSize.Width, ViewportSize.Height, Background);
        UsedCpuFallback = result.UsedCpuFallback;
    }

    // Broiler.UI preview.36 paints the dialog close glyph as two rotated rectangle bars.
    // Graphics preview.20 can draw the same geometry natively as triangles. Without this
    // translation a single glyph sends the entire Compose frame through the bitmap fallback.
    private BRenderList UsePortableDialogBars(BRenderList source)
    {
        var commands = source.Commands;
        BRenderList? portable = null;
        for (int i = 0; i < commands.Count; i++)
        {
            if (i + 2 < commands.Count && commands[i] is BRenderCommand.PushTransform { Transform: var matrix }
                && matrix.M12 != 0 && matrix.M21 != 0
                && commands[i + 1] is BRenderCommand.FillRect fill
                && commands[i + 2] is BRenderCommand.PopTransform)
            {
                if (portable is null)
                {
                    portable = _portable;
                    portable.Clear();
                    for (int j = 0; j < i; j++) portable.Append(commands[j]);
                }

                var rect = fill.Rect;
                var a = matrix.Transform(new BPoint(rect.Left, rect.Top));
                var b = matrix.Transform(new BPoint(rect.Right, rect.Top));
                var c = matrix.Transform(new BPoint(rect.Right, rect.Bottom));
                var d = matrix.Transform(new BPoint(rect.Left, rect.Bottom));
                portable.FillTriangle(a, b, c, fill.Color);
                portable.FillTriangle(a, c, d, fill.Color);
                i += 2;
            }
            else
            {
                portable?.Append(commands[i]);
            }
        }

        return portable ?? source;
    }

    public void PublishCaret(UiTextCaretInfo caret) => Caret = caret;

    public void ClearCaret(UiElement owner)
    {
        if (ReferenceEquals(Caret?.Owner, owner)) Caret = null;
    }
}
