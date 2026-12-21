namespace ed_min_launcher_gui.Tests;

public sealed class AppVersionTests
{
    [Theory]
    [InlineData("0.4.0", "v0.4.0")]
    [InlineData("0.4.0+c5ec4b2abcdef", "v0.4.0")]
    [InlineData(" 1.2.3-beta+x ", "v1.2.3-beta")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("+abc", "")]
    public void Display_StripsTheSourceRevision(string? informational, string expected)
    {
        Assert.Equal(expected, AppVersion.Display(informational));
    }

    [Fact]
    public void Current_IsTheProjectVersion()
    {
        // The assembly version comes from the csproj <Version> too, without an -rc suffix.
        Assert.StartsWith("v" + typeof(AppVersion).Assembly.GetName().Version!.ToString(3), AppVersion.Current);
        Assert.DoesNotContain("+", AppVersion.Current);
    }
}
