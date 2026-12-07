using System;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Imaging;
using Broiler.Graphics.Rendering;
using Broiler.Graphics.RenderList;
using Broiler.Graphics.Resources;
using Broiler.Hosting.Linux;
using Broiler.UI;

namespace Broiler.Mail.Linux.Hosting;

/// <summary>
/// Linux desktop UI host adapter implementing <see cref="IUiHost"/>, clipboard, text-input caret tracking,
/// image resource management, and system appearance settings over a caller-owned renderer and surface.
/// </summary>
internal sealed class LinuxMailUiHost : IUiHost, IUiClipboardHost, IUiTextInputHost, IUiImageHost, IUiSystemSettingsHost
{
    private readonly IBroilerRenderer _renderer;
    private readonly LinuxUiHost _inner;
    private readonly Func<string?> _getClipboardText;
    private readonly Action<string> _setClipboardText;
    private UiSystemSettings _settings;

    public LinuxMailUiHost(
        IBroilerRenderer renderer,
        IBroilerSurface surface,
        LinuxX11Clipboard? clipboard = null,
        UiSystemSettings? initialSettings = null)
        : this(
            renderer,
            surface,
            clipboard is null ? static () => null : () => clipboard.TryGetText(out string text) ? text : null,
            clipboard is null ? static _ => { } : clipboard.SetText,
            initialSettings)
    {
    }

    internal LinuxMailUiHost(
        IBroilerRenderer renderer,
        IBroilerSurface surface,
        Func<string?> getClipboardText,
        Action<string> setClipboardText,
        UiSystemSettings? initialSettings = null)
    {
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        ArgumentNullException.ThrowIfNull(surface);
        _inner = new LinuxUiHost(renderer, surface);
        _getClipboardText = getClipboardText ?? throw new ArgumentNullException(nameof(getClipboardText));
        _setClipboardText = setClipboardText ?? throw new ArgumentNullException(nameof(setClipboardText));
        _settings = initialSettings ?? UiSystemSettings.Default;
    }

    public BSize ViewportSize => _inner.ViewportSize;
    public double Scale => _inner.Scale;
    public bool IsInvalidated => _inner.IsInvalidated;
    public BRenderList? LastRenderList { get; private set; }
    public UiTextCaretInfo? CurrentCaret { get; private set; }
    public UiSystemSettings Settings => _settings;

    public event EventHandler<UiSystemSettingsChangedEventArgs>? SettingsChanged;

    public BRenderList CreateRenderList(int capacity = 0) => _inner.CreateRenderList(capacity);

    public void Invalidate(UiInvalidation invalidation) => _inner.Invalidate(invalidation);

    public void Present(BRenderList renderList)
    {
        ArgumentNullException.ThrowIfNull(renderList);
        LastRenderList = renderList;
        _inner.Present(renderList);
    }

    public bool TryGetText(out string text)
    {
        string? value = _getClipboardText();
        if (value is null)
        {
            text = string.Empty;
            return false;
        }

        text = value;
        return true;
    }

    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _setClipboardText(text);
    }

    public void PublishCaret(UiTextCaretInfo caret) => CurrentCaret = caret;

    public void ClearCaret(UiElement owner)
    {
        if (CurrentCaret is { Owner: var currentOwner } && ReferenceEquals(currentOwner, owner))
            CurrentCaret = null;
    }

    public BImageHandle CreateImage(ReadOnlySpan<byte> encodedImage)
    {
        if (encodedImage.IsEmpty)
            return BImageHandle.Invalid;

        try
        {
            return _renderer.CreateImage(encodedImage);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return BImageHandle.Invalid;
        }
    }

    public BImageHandle CreateImage(BPixelBuffer pixels)
    {
        try
        {
            return _renderer.CreateImage(pixels);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return BImageHandle.Invalid;
        }
    }

    public void ReleaseImage(BImageHandle image)
    {
        if (image.IsValid)
            _renderer.ReleaseImage(image);
    }

    public void UpdateSettings(UiSystemSettings settings)
    {
        if (_settings == settings)
            return;

        _settings = settings;
        SettingsChanged?.Invoke(this, new UiSystemSettingsChangedEventArgs(settings));
    }
}
