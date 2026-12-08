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
        Assert.StartsWith("v0.", AppVersion.Current);
        Assert.DoesNotContain("+", AppVersion.Current);
    }
}
