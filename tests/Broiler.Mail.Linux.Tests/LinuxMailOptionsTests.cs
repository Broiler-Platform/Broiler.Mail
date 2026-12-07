namespace Broiler.Mail.Linux.Tests;

public sealed class LinuxMailOptionsTests
{
    [Fact]
    public void DefaultsEnableWindowedModeWithStandardDimensions()
    {
        Assert.True(LinuxMailOptions.TryParse([], out var options));
        Assert.False(options.ShowHelp);
        Assert.False(options.RunDiagnostics);
        Assert.True(options.OpenWindow);
        Assert.True(options.RunUntilClose);
        Assert.True(options.EnableEvdevInput);
        Assert.Equal(1280, options.Width);
        Assert.Equal(800, options.Height);
    }

    [Theory]
    [InlineData("--offscreen")]
    [InlineData("--no-window")]
    public void OffscreenFlagsDisableWindowAndEvdev(string flag)
    {
        Assert.True(LinuxMailOptions.TryParse([flag], out var options));
        Assert.False(options.OpenWindow);
        Assert.False(options.EnableEvdevInput);
        Assert.False(options.RunUntilClose);
    }

    [Fact]
    public void ParsesAllSupportedFlags()
    {
        Assert.True(LinuxMailOptions.TryParse([
            "--open-window",
            "--data-directory", "/tmp/mail-data",
            "--width", "1024",
            "--height", "768",
            "--duration", "250",
            "--artifact-dir", "/tmp/artifacts",
            "--no-evdev",
            "--ignore-input-focus",
        ], out var options));

        Assert.True(options.OpenWindow);
        Assert.Equal("/tmp/mail-data", options.DataDirectory);
        Assert.Equal(1024, options.Width);
        Assert.Equal(768, options.Height);
        Assert.Equal(250, options.DurationMilliseconds);
        Assert.False(options.RunUntilClose);
        Assert.Equal("/tmp/artifacts", options.ArtifactDirectory);
        Assert.False(options.EnableEvdevInput);
        Assert.True(options.IgnoreInputFocus);
    }

    [Theory]
    [InlineData(new object[] { new string[] { "--unknown" } })]
    [InlineData(new object[] { new string[] { "--width", "0" } })]
    [InlineData(new object[] { new string[] { "--height", "-10" } })]
    [InlineData(new object[] { new string[] { "--duration", "-1" } })]
    [InlineData(new object[] { new string[] { "--data-directory" } })]
    [InlineData(new object[] { new string[] { "--artifact-dir", "   " } })]
    [InlineData(new object[] { new string[] { "--diagnostics", "--data-directory", "/tmp/mail" } })]
    public void RejectsInvalidArguments(string[] args)
    {
        Assert.False(LinuxMailOptions.TryParse(args, out var options));
        Assert.False(string.IsNullOrWhiteSpace(options.ParseError));
    }
}
