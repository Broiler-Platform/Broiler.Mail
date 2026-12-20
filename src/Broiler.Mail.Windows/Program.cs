// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        2/4
// Exempt:           0
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  7/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Imaging;
using Broiler.Hosting.Windows;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.Mail.Windows.Hosting;
using Broiler.Mail.Windows.Services;
using Broiler.Media;
using Broiler.Media.Image.Managed;
using Broiler.UI.Standard;
using System.Text;

namespace Broiler.Mail.Windows;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=D26BF0
// Hairs-Falsified-If: a --smoke-test run creates or reads files under the default data directory instead of only a fresh directory under the temp path
// Hairs-Human:        PENDING
internal static class Program
{
    private const string Usage = "Broiler.Mail.Windows [" + DemoOptions.Usage + " | --smoke-test | --data-directory <path>]";

    /// <summary>
    /// Usage, then the fixtures, the workloads, and the acceptance-only options, in that order.
    /// scripts/Accept-UI.ps1 reads the fixture names between the first two headings.
    /// </summary>
    internal static void WriteHelp(TextWriter output)
    {
        output.WriteLine(Usage);
        // One column wide enough for every name, so descriptions line up.
        int column = DemoOptions.Gallery.Select(item => item.Name).Concat(DemoOptions.Workloads.Select(item => item.Name)).Max(name => name.Length);
        output.WriteLine("Plain --demo starts the interactive demo. A named scenario opens prepared synthetic state with a fixed clock:");
        foreach (var (name, _, description) in DemoOptions.Gallery)
            output.WriteLine($"  {name.PadRight(column)} {description}");
        output.WriteLine("--measure runs a fixed workload on the scenario, prints UI frame statistics, writes them to --report, and exits:");
        foreach (var (name, _, description) in DemoOptions.Workloads)
            output.WriteLine($"  {name.PadRight(column)} {description}");
        output.WriteLine("--detail also times each frame's phases (input dispatch, layout, render list) and the render-and-present call; compare detailed runs only with detailed runs.");
        output.WriteLine("Acceptance-only options simulate conditions for UI checks; they are not settings:");
        foreach (var (name, description) in DemoOptions.AcceptanceOptions)
        {
            output.WriteLine($"  {name}");
            output.WriteLine($"      {description}");
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=D9E590
    // Hairs-Falsified-If: an argument list other than none, --help, a valid --demo option list, --smoke-test or --data-directory with a non-blank path starts the application instead of returning exit code 2
    // Hairs-Human:        PENDING
    [STAThread]
    private static int Main(string[] args)
    {
        // Caption measurement can rasterize before the HTML reader is ever opened.
        Preview.HtmlRuntime.ConfigureWindowsRaster();
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try { BImageCodecs.Use(new MediaCodecCatalog(ManagedImageCodecs.CreateCodecs())); }
        catch (InvalidOperationException) { }
        GlobalExceptionHandler.Install();
        if (args is ["--profile-smoke-reopen", var fixtureId] && Guid.TryParseExact(fixtureId, "N", out var fixtureGuid))
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                ProfileSmokeCheck.ReopenAsync(new(fixtureGuid), timeout.Token).GetAwaiter().GetResult();
                return 0;
            }
            catch { return 1; }
        }
        bool smoke = args.SequenceEqual(["--smoke-test"]);
        bool demo = DemoOptions.TryParse(args, out var demoOptions);
        bool customDirectory = args.Length == 2 && args[0] == "--data-directory" && !string.IsNullOrWhiteSpace(args[1]);
        if (args.SequenceEqual(["--help"]))
        {
            WriteHelp(Console.Out);
            return 0;
        }
        if (args.Length != 0 && !smoke && !demo && !customDirectory)
        {
            return 2;
        }

        StandardControlPaint.ApplyTheme(StandardThemeTokens.Light);

        try
        {
            if (smoke)
            {
                // The smoke check never reads or creates the user's application data.
                ProfileSmokeCheck.RunAsync(separateProcess: true).GetAwaiter().GetResult();
                HtmlRasterSmokeCheck.Run();
                RemoteImageBrokerSmokeCheck.RunAsync().GetAwaiter().GetResult();
                string isolatedPath = Path.Combine(Path.GetTempPath(), "Broiler.Mail.Smoke", Guid.NewGuid().ToString("N"));
                using var smokeApplication = CompositionRoot.CreateApplication(isolatedPath);
                smokeApplication.InitializeAsync().GetAwaiter().GetResult();
                using var shell = smokeApplication.CreateShell();
                ShellSmokeCheck.Run(shell);
                return 0;
            }

            string dataDirectory = customDirectory ? Path.GetFullPath(args[1]) : CompositionRoot.DefaultDataDirectory;
            using var application = demo ? DemoApplication.Create(demoOptions) : CompositionRoot.CreateApplication(dataDirectory);
            // Before the window exists, complete initialization without changing the STA thread.
            application.InitializeAsync().GetAwaiter().GetResult();
            // The same policy the running window applies live: system high contrast first, then the saved choice.
            MailSystemSettings.TextScaleOverride = demoOptions?.TextScalePercent / 100.0;
            MailSystemSettings.HighContrastOverride = demoOptions?.HighContrast == true;
            MailSystemSettings.ContrastColorsOverride = demoOptions?.ContrastColors;
            StandardControlPaint.ApplyTheme(AppearancePolicy.Resolve(application.LoadedSettings.Theme, MailSystemSettings.Query(), MailSystemSettings.HighContrastTheme));
            using var window = new WindowsMailWindow(application, demoOptions);
            return window.Run();
        }
        catch (InvalidDataException error) when (MailProfile.GetLegacyProfileDiagnostic(error) is { } diagnostic)
        {
            MailLogger.Warning("Startup", $"Profile open refused | reason=legacy_profile | {diagnostic} | {error.Message}");
            return 1;
        }
        catch (Exception error)
        {
            GlobalExceptionHandler.LogException(error, "Program.Main", ExceptionSource.Captured, isTerminating: true);
            return 1;
        }
    }
}
