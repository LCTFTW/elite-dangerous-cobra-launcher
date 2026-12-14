namespace ed_min_launcher_gui.Tests;

public sealed class AppTitleTests
{
    [Fact]
    public void MainWindow_NoVersionNoTags()
    {
        Assert.Equal("Cobra Launcher – Elite Dangerous", AppTitle.For(secondary: false, devFolder: null));
    }

    [Fact]
    public void Secondary_AddsTag()
    {
        Assert.Equal("Cobra Launcher – Elite Dangerous [Secondary]", AppTitle.For(secondary: true, devFolder: null));
    }

    [Fact]
    public void DevFolder_AddsTagAfterSecondary()
    {
        Assert.Equal(@"Cobra Launcher – Elite Dangerous [Secondary] [DEV: C:\data]", AppTitle.For(true, @"C:\data"));
        Assert.Equal(@"Cobra Launcher – Elite Dangerous [DEV: C:\data]", AppTitle.For(false, @"C:\data"));
    }

    [Theory]
    [InlineData("v0.8.2", "Cobra Launcher v0.8.2")]
    [InlineData("", "Cobra Launcher")]
    public void WithVersion(string version, string expected)
    {
        Assert.Equal(expected, AppTitle.WithVersion(version));
    }
}
