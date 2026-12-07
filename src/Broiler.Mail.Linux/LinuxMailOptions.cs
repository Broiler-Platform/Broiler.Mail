using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Broiler.Mail.Linux;

/// <summary>Command-line options for the Linux desktop host.</summary>
internal sealed record LinuxMailOptions
{
    public bool ShowHelp { get; init; }
    public bool RunDiagnostics { get; init; }
    public bool OpenWindow { get; init; } = true;
    public bool RunUntilClose { get; init; } = true;
    public bool EnableEvdevInput { get; init; } = true;
    public bool IgnoreInputFocus { get; init; }
    public int Width { get; init; } = 1280;
    public int Height { get; init; } = 800;
    public int DurationMilliseconds { get; init; } = 1000;
    public string? DataDirectory { get; init; }
    public string? ArtifactDirectory { get; init; }
    public string? ParseError { get; init; }

    public static bool TryParse(string[] args, out LinuxMailOptions options)
    {
        ArgumentNullException.ThrowIfNull(args);

        var parsed = new LinuxMailOptions();
        bool sawDuration = false;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            switch (arg)
            {
                case "--help":
                case "-h":
                    parsed = parsed with { ShowHelp = true };
                    break;
                case "--diagnostics":
                    parsed = parsed with { RunDiagnostics = true };
                    break;
                case "--offscreen":
                case "--no-window":
                    parsed = parsed with { OpenWindow = false, EnableEvdevInput = false, RunUntilClose = false };
                    break;
                case "--open-window":
                    parsed = parsed with { OpenWindow = true };
                    break;
                case "--run-until-close":
                    parsed = parsed with { RunUntilClose = true };
                    break;
                case "--no-evdev":
                    parsed = parsed with { EnableEvdevInput = false };
                    break;
                case "--ignore-input-focus":
                    parsed = parsed with { IgnoreInputFocus = true };
                    break;
                case "--width":
                    if (!TryReadPositiveInt(args, ref i, "--width", out int width, out string? widthError))
                    {
                        options = parsed with { ParseError = widthError };
                        return false;
                    }
                    parsed = parsed with { Width = width };
                    break;
                case "--height":
                    if (!TryReadPositiveInt(args, ref i, "--height", out int height, out string? heightError))
                    {
                        options = parsed with { ParseError = heightError };
                        return false;
                    }
                    parsed = parsed with { Height = height };
                    break;
                case "--duration":
                    if (!TryReadNonNegativeInt(args, ref i, "--duration", out int duration, out string? durationError))
                    {
                        options = parsed with { ParseError = durationError };
                        return false;
                    }
                    sawDuration = true;
                    parsed = parsed with { DurationMilliseconds = duration, RunUntilClose = false };
                    break;
                case "--data-directory":
                    if (!TryReadNonEmptyString(args, ref i, "--data-directory", out string dataDirectory, out string? dataError))
                    {
                        options = parsed with { ParseError = dataError };
                        return false;
                    }
                    parsed = parsed with { DataDirectory = dataDirectory };
                    break;
                case "--artifact-dir":
                    if (!TryReadNonEmptyString(args, ref i, "--artifact-dir", out string artifactDirectory, out string? artifactError))
                    {
                        options = parsed with { ParseError = artifactError };
                        return false;
                    }
                    parsed = parsed with { ArtifactDirectory = artifactDirectory };
                    break;
                default:
                    options = parsed with { ParseError = $"Unknown or unexpected argument: {arg}" };
                    return false;
            }
        }

        if (parsed.RunDiagnostics && parsed.DataDirectory is not null)
        {
            options = parsed with { ParseError = "--diagnostics cannot be combined with --data-directory." };
            return false;
        }

        if (sawDuration && !parsed.OpenWindow)
            parsed = parsed with { RunUntilClose = false };

        options = parsed;
        return true;
    }

    public static void WriteHelp(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.WriteLine("Broiler.Mail.Linux [options]");
        output.WriteLine("  --help, -h               Show usage and exit (0).");
        output.WriteLine("  --diagnostics            Run Linux X11/EGL preflight checks and exit.");
        output.WriteLine("  --offscreen, --no-window Render offscreen without opening an X11 window.");
        output.WriteLine("  --open-window            Open an X11/EGL window (default on Linux).");
        output.WriteLine("  --data-directory <path>  Use an explicit profile data directory.");
        output.WriteLine("  --width <px>             Surface/window width in pixels (default: 1280).");
        output.WriteLine("  --height <px>            Surface/window height in pixels (default: 800).");
        output.WriteLine("  --duration <ms>          Run for the given duration in milliseconds and exit.");
        output.WriteLine("  --run-until-close        Keep running until the window is closed (default).");
        output.WriteLine("  --artifact-dir <path>    Save rendered PNG frames into <path>.");
        output.WriteLine("  --no-evdev               Disable direct evdev input coordination.");
        output.WriteLine("  --ignore-input-focus     Accept input even when the X11 window lacks focus.");
    }

    private static bool TryReadPositiveInt(string[] args, ref int index, string flag, out int value, out string? error)
    {
        if (!TryReadNonEmptyString(args, ref index, flag, out string raw, out error))
        {
            value = 0;
            return false;
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value <= 0)
        {
            error = $"{flag} requires a positive integer.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool TryReadNonNegativeInt(string[] args, ref int index, string flag, out int value, out string? error)
    {
        if (!TryReadNonEmptyString(args, ref index, flag, out string raw, out error))
        {
            value = 0;
            return false;
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 0)
        {
            error = $"{flag} requires a non-negative integer.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool TryReadNonEmptyString(string[] args, ref int index, string flag, out string value, out string? error)
    {
        if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
        {
            value = string.Empty;
            error = $"{flag} requires a non-empty value.";
            return false;
        }

        index++;
        value = args[index];
        error = null;
        return true;
    }
}
