using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.UI;
using Broiler.UI.Standard;

namespace Broiler.Mail.Linux.Hosting;

/// <summary>Owns the Linux mail UI session, dispatcher, keyboard navigation, and draft-close coordination.</summary>
internal sealed class LinuxMailSession : IDisposable
{
    private readonly StandardQueuedUiDispatcher _dispatcher;
    private readonly AppearanceController _appearance;
    private readonly MailKeyboardNavigation _keyboard;
    private bool _disposed;

    public LinuxMailSession(
        MailApplication application,
        IUiHost host,
        Action<Action>? post = null,
        Action<Uri>? openUrl = null)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(host);

        _dispatcher = post is null
            ? new StandardQueuedUiDispatcher()
            : new StandardQueuedUiDispatcher(() => { if (!_disposed) post(Drain); });
        Session = new StandardUiSessionBuilder().WithDispatcher(_dispatcher).Build(host);
        Model = application.CreateViewModel(_dispatcher);
        StandardControlPaint.ApplyTheme(AppearancePolicy.Resolve(
            Model.Settings.Settings.Theme,
            (host as IUiSystemSettingsHost)?.Settings ?? UiSystemSettings.Default));
        Shell = new MailShellView(
            Model,
            htmlPreview: null,
            openUrl: openUrl ?? OpenExternalUri);
        Shell.Attach(Session);
        _keyboard = Shell.CreateKeyboardNavigation(Session);
        _appearance = new AppearanceController(Session, Model.Settings, host as IUiSystemSettingsHost);
        Session.SetFocus(Shell.NavigationFocus);
    }

    public UiSession Session { get; }
    public MailShellView Shell { get; }
    public MailShellViewModel Model { get; }

    public void Drain()
    {
        if (!_disposed)
            _dispatcher.Drain();
    }

    public BRenderList? RenderFrame()
    {
        if (_disposed)
            return null;

        Drain();
        return Session.RenderFrame();
    }

    public void Dispatch(UiInputEvent input)
    {
        if (_disposed)
            return;

        if (!_keyboard.Handle(input))
            Session.DispatchInput(input);
    }

    public Task<bool> SaveDraftAsync() => Model.Composer.SaveAsync();

    public Task<bool> PrepareCloseAsync() => Shell.PrepareCloseAsync();

    internal async Task<bool> TryCloseAsync(Action<string> report)
    {
        try { if (await PrepareCloseAsync()) return true; }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Draft details and local paths stay in the composer feedback.
        }
        report("Mail could not close safely. Finish sending or save the draft, then try again.");
        return false;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _appearance.Dispose();
        Shell.Dispose();
        Session.Dispose();
    }

    private static void OpenExternalUri(Uri uri)
    {
        if (!OperatingSystem.IsLinux() || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return;

        var startInfo = new ProcessStartInfo("xdg-open")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add(uri.AbsoluteUri);
        using var _ = Process.Start(startInfo);
    }
}
