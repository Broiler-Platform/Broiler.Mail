using System;
using System.Text;
using System.Threading;
using Broiler.Graphics.Imaging;
using Broiler.Graphics.Text;
using Broiler.Hosting.Linux;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Media;
using Broiler.Media.Image.Managed;

namespace Broiler.Mail.Linux;

internal static class Program
{
    private static int Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try { BImageCodecs.Use(new MediaCodecCatalog(ManagedImageCodecs.CreateCodecs())); }
        catch (InvalidOperationException) { }
        BSystemFonts.InstallFontFileResolver();
        GlobalExceptionHandler.Install();

        if (!LinuxMailOptions.TryParse(args, out LinuxMailOptions options))
        {
            if (!string.IsNullOrWhiteSpace(options.ParseError))
                Console.Error.WriteLine(options.ParseError);
            LinuxMailOptions.WriteHelp(Console.Error);
            return 2;
        }

        if (options.ShowHelp)
        {
            LinuxMailOptions.WriteHelp(Console.Out);
            return 0;
        }

        if (options.RunDiagnostics)
        {
            if (!OperatingSystem.IsLinux())
            {
                Console.Error.WriteLine("Linux X11/EGL diagnostics require Linux.");
                return 1;
            }

            try
            {
                return LinuxBackendDiagnostics.Run(Console.Out) ? 0 : 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 1;
            }
        }

        using CancellationTokenSource shutdown = new();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            shutdown.Cancel();
        };

        try
        {
            return LinuxMailRunner.Run(options, shutdown.Token);
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}
