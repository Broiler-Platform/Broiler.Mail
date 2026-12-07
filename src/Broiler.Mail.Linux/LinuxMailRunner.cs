using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Graphics;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Imaging;
using Broiler.Graphics.Linux;
using Broiler.Graphics.Linux.OpenGL;
using Broiler.Graphics.Rendering;
using Broiler.Graphics.RenderList;
using Broiler.Hosting.Linux;
using Broiler.Mail.Application;
using Broiler.Mail.Linux.Hosting;
using Broiler.UI.Standard;

namespace Broiler.Mail.Linux;

/// <summary>Runs the Linux X11/EGL or offscreen OpenGL mail event loop.</summary>
internal static class LinuxMailRunner
{
    private static readonly TimeSpan InteractivePollInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan OffscreenPollInterval = TimeSpan.FromMilliseconds(1);

    public static int Run(LinuxMailOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.OpenWindow && !OperatingSystem.IsLinux())
        {
            Console.WriteLine("Windowed Broiler Mail uses the Linux X11/OpenGL backend; running offscreen on this OS.");
            options = options with { OpenWindow = false, EnableEvdevInput = false, RunUntilClose = false };
        }

        StandardControlPaint.ApplyTheme(StandardThemeTokens.Light);

        using MailApplication application = CompositionRoot.CreateApplication(options.DataDirectory);
        application.InitializeAsync().GetAwaiter().GetResult();

        int exitCode = 0;
        UiThreadSynchronizationContext.Run(async () =>
        {
            exitCode = await RunLoopAsync(application, options, cancellationToken).ConfigureAwait(false);
        });
        return exitCode;
    }

    private static async Task<int> RunLoopAsync(
        MailApplication application,
        LinuxMailOptions options,
        CancellationToken cancellationToken)
    {
        long renderTicks = 0;
        int renderedFrames = 0;

        using LinuxOpenGlRenderer renderer = new();
        BSurfaceDescriptor descriptor = BSurfaceDescriptor.Default(new BSize(options.Width, options.Height));
        using IBroilerSurface surface = options.OpenWindow
            ? renderer.CreateX11WindowSurface(descriptor, "Broiler Mail")
            : renderer.CreateSurface(descriptor);

        LinuxOpenGlX11WindowSurface? x11Window = surface as LinuxOpenGlX11WindowSurface;
        bool canUseEvdev = options.EnableEvdevInput && x11Window is not null;
        if (options.EnableEvdevInput && x11Window is null)
            Console.WriteLine("evdev input requested, but no focus-capable X11 window exists; input is disabled.");

        using LinuxX11Clipboard? clipboard = x11Window is not null ? LinuxX11Clipboard.TryOpen() : null;
        if (x11Window is not null && clipboard is null)
            Console.WriteLine("No X11 clipboard is available; copy and paste are disabled.");

        LinuxMailUiHost host = new(renderer, surface, clipboard);
        SynchronizationContext? uiContext = SynchronizationContext.Current;
        using LinuxMailSession mail = new(
            application,
            host,
            action => uiContext?.Post(static s => ((Action)s!)(), action));

        if (x11Window is not null)
        {
            string caption = string.Empty;
            void UpdateCaption()
            {
                string next = mail.Model.WindowTitle;
                if (!string.IsNullOrEmpty(next) && next != caption)
                {
                    caption = next;
                    x11Window.SetTitle(next);
                }
            }

            mail.Model.Inbox.Changed += (_, _) => UpdateCaption();
            mail.Model.Account.Changed += (_, _) => UpdateCaption();
            UpdateCaption();
        }

        await using LinuxInputCoordinator input = new(
            canUseEvdev,
            Console.WriteLine,
            externalPointer: x11Window is not null,
            applicationName: "Broiler Mail");
        await input.InitializeAsync(cancellationToken).ConfigureAwait(false);

        DateTimeOffset start = DateTimeOffset.UtcNow;
        bool firstFrame = true;
        bool closeAllowed = false;
        bool preparingClose = false;
        using PeriodicTimer timer = new(options.OpenWindow ? InteractivePollInterval : OffscreenPollInterval);

        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            bool processedWindowEvents = false;

            clipboard?.ProcessPendingEvents();
            if (x11Window is not null)
            {
                processedWindowEvents = x11Window.ProcessPendingEvents();
                bool inputActive = options.IgnoreInputFocus || x11Window.IsFocused;
                await input.SetActiveAsync(inputActive, cancellationToken).ConfigureAwait(false);
            }

            input.SetViewport(host.ViewportSize);
            if (x11Window is not null && x11Window.TryGetPointerPosition(out int pointerX, out int pointerY, out _))
            {
                double scale = host.Scale <= 0 ? 1.0 : host.Scale;
                input.SetExternalPointer(pointerX / scale, pointerY / scale);
            }

            int drained = input.Drain(mail.Dispatch);
            mail.Drain();

            if (firstFrame || host.IsInvalidated || processedWindowEvents || drained > 0)
            {
                firstFrame = false;
                Stopwatch stopwatch = Stopwatch.StartNew();
                mail.RenderFrame();
                stopwatch.Stop();
                renderTicks += stopwatch.ElapsedTicks;
                renderedFrames++;
            }

            if (x11Window is not null && x11Window.IsCloseRequested && !preparingClose)
            {
                preparingClose = true;
                try
                {
                    closeAllowed = await mail.PrepareCloseAsync().ConfigureAwait(false);
                }
                finally
                {
                    preparingClose = false;
                }

                if (closeAllowed)
                    break;
            }

            if (!options.OpenWindow)
            {
                await mail.PrepareCloseAsync().ConfigureAwait(false);
                break;
            }

            if (!options.RunUntilClose &&
                (DateTimeOffset.UtcNow - start).TotalMilliseconds >= options.DurationMilliseconds)
            {
                await mail.PrepareCloseAsync().ConfigureAwait(false);
                break;
            }
        }
        while (!closeAllowed && await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));

        await input.SetActiveAsync(false, cancellationToken).ConfigureAwait(false);

        if (options.ArtifactDirectory is not null || !options.OpenWindow)
        {
            using BBitmap bitmap = ReadSurface(surface);
            Console.WriteLine("Broiler Mail presentation:");
            Console.WriteLine("  presentation: " + PresentationState(surface));
            Console.WriteLine("  diagnostic: " + SurfaceDiagnostic(surface));
            Console.WriteLine("  bitmap: " + bitmap.Width.ToString(CultureInfo.InvariantCulture) + "x" + bitmap.Height.ToString(CultureInfo.InvariantCulture));
            Console.WriteLine("  render-time: " + FormatMilliseconds(renderTicks) + " ms total across " + renderedFrames.ToString(CultureInfo.InvariantCulture) + " frame(s)");
            SaveArtifacts(options, bitmap, host.LastRenderList, descriptor);
        }

        return 0;
    }

    private static BBitmap ReadSurface(IBroilerSurface surface) =>
        surface switch
        {
            LinuxOpenGlSurface openGlSurface => openGlSurface.ReadToBitmap(),
            LinuxOpenGlX11WindowSurface x11Surface => x11Surface.ReadToBitmap(),
            _ => throw new InvalidOperationException("Unexpected Linux mail surface."),
        };

    private static string PresentationState(IBroilerSurface surface) =>
        surface switch
        {
            LinuxOpenGlSurface openGlSurface => openGlSurface.IsGpuBacked ? "EGL/OpenGL pbuffer" : "CPU fallback",
            LinuxOpenGlX11WindowSurface x11Surface => x11Surface.IsGpuBacked ? "X11/EGL/OpenGL window" : "CPU fallback",
            _ => "unknown",
        };

    private static string SurfaceDiagnostic(IBroilerSurface surface) =>
        surface switch
        {
            LinuxOpenGlSurface openGlSurface => openGlSurface.Diagnostic,
            LinuxOpenGlX11WindowSurface x11Surface => x11Surface.Diagnostic,
            _ => string.Empty,
        };

    private static void SaveArtifacts(
        LinuxMailOptions options,
        BBitmap backendBitmap,
        BRenderList? renderList,
        BSurfaceDescriptor descriptor)
    {
        if (options.ArtifactDirectory is null)
            return;

        Directory.CreateDirectory(options.ArtifactDirectory);
        string backendPath = Path.Combine(options.ArtifactDirectory, "broiler-mail-linux-opengl.png");
        backendBitmap.Save(backendPath);

        if (renderList is not null)
        {
            using BImageRenderer cpu = new();
            using BBitmap cpuBitmap = cpu.RenderToImage(renderList, descriptor, BFrameContext.Default);
            string cpuPath = Path.Combine(options.ArtifactDirectory, "broiler-mail-linux-cpu.png");
            cpuBitmap.Save(cpuPath);
            Console.WriteLine("  artifacts: " + cpuPath + "; " + backendPath);
            return;
        }

        Console.WriteLine("  artifact: " + backendPath);
    }

    private static string FormatMilliseconds(long ticks) =>
        (ticks * 1000.0 / Stopwatch.Frequency).ToString("F2", CultureInfo.InvariantCulture);
}
