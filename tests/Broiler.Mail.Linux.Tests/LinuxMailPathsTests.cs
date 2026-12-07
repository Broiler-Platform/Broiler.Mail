using System.IO;

namespace Broiler.Mail.Linux.Tests;

public sealed class LinuxMailPathsTests
{
    [Fact]
    public void UsesRootedXdgOverridesWhenProvided()
    {
        string rootedData = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "xdg-data-test"));
        string rootedConfig = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "xdg-config-test"));
        string rootedHome = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "home-test"));

        Assert.Equal(
            Path.Combine(rootedData, "broiler-mail"),
            LinuxMailPaths.ResolveDataDirectory(rootedData, rootedHome, null));
        Assert.Equal(
            Path.Combine(rootedConfig, "broiler-mail"),
            LinuxMailPaths.ResolveConfigDirectory(rootedConfig, rootedHome, null));
    }

    [Fact]
    public void IgnoresRelativeXdgOverridesAndFallsBackToHome()
    {
        string rootedHome = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "home-test"));

        Assert.Equal(
            Path.Combine(rootedHome, ".local", "share", "broiler-mail"),
            LinuxMailPaths.ResolveDataDirectory("relative/data", rootedHome, null));
        Assert.Equal(
            Path.Combine(rootedHome, ".config", "broiler-mail"),
            LinuxMailPaths.ResolveConfigDirectory("relative/config", rootedHome, null));
    }

    [Fact]
    public void FallsBackToSpecialFolderWhenHomeIsUnset()
    {
        string localAppData = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "local-app-data"));
        string appData = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "app-data"));

        Assert.Equal(
            Path.Combine(localAppData, "Broiler.Mail"),
            LinuxMailPaths.ResolveDataDirectory(null, null, localAppData));
        Assert.Equal(
            Path.Combine(appData, "Broiler.Mail"),
            LinuxMailPaths.ResolveConfigDirectory(null, "", appData));
    }
}
