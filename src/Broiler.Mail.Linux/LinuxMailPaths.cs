using System;
using System.IO;
using System.Runtime.Versioning;

namespace Broiler.Mail.Linux;

/// <summary>XDG Base Directory resolution and private directory creation for Linux Mail.</summary>
internal static class LinuxMailPaths
{
    private const string ApplicationDirectoryName = "broiler-mail";

    public static string ResolveDataDirectory() =>
        ResolveDataDirectory(
            Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
            Environment.GetEnvironmentVariable("HOME"),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static string ResolveDataDirectory(string? xdgDataHome, string? home, string? localApplicationData)
    {
        if (IsValidRootedOverride(xdgDataHome))
            return Path.Combine(Path.GetFullPath(xdgDataHome!), ApplicationDirectoryName);

        if (IsValidRootedOverride(home))
            return Path.Combine(Path.GetFullPath(home!), ".local", "share", ApplicationDirectoryName);

        if (!string.IsNullOrWhiteSpace(localApplicationData))
            return Path.Combine(Path.GetFullPath(localApplicationData), "Broiler.Mail");

        return Path.Combine(AppContext.BaseDirectory, "data");
    }

    public static string ResolveConfigDirectory() =>
        ResolveConfigDirectory(
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"),
            Environment.GetEnvironmentVariable("HOME"),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    public static string ResolveConfigDirectory(string? xdgConfigHome, string? home, string? applicationData)
    {
        if (IsValidRootedOverride(xdgConfigHome))
            return Path.Combine(Path.GetFullPath(xdgConfigHome!), ApplicationDirectoryName);

        if (IsValidRootedOverride(home))
            return Path.Combine(Path.GetFullPath(home!), ".config", ApplicationDirectoryName);

        if (!string.IsNullOrWhiteSpace(applicationData))
            return Path.Combine(Path.GetFullPath(applicationData), "Broiler.Mail");

        return Path.Combine(AppContext.BaseDirectory, "config");
    }

    public static void EnsurePrivateDirectory(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Directory.CreateDirectory(path);
        if (OperatingSystem.IsLinux())
            SetOwnerOnlyDirectoryMode(path);
    }

    [SupportedOSPlatform("linux")]
    private static void SetOwnerOnlyDirectoryMode(string path) =>
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

    private static bool IsValidRootedOverride(string? candidate) =>
        !string.IsNullOrWhiteSpace(candidate) && Path.IsPathRooted(candidate);
}
