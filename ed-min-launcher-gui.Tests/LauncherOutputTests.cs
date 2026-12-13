namespace ed_min_launcher_gui.Tests;

public sealed class LauncherOutputTests
{
    private const string H = TokenMasker.Mask;

    [Fact]
    public void HideOff_ConsoleRawAtOnce_LogMaskedWholeLines()
    {
        var output = new LauncherOutput(hideInConsole: false);

        Assert.Equal(("x.exe \"ServerToken ab", ""), output.Feed("x.exe \"ServerToken ab"));
        Assert.Equal(("c def \"\nnext", "x.exe \"ServerToken " + H + " " + H + " \"\n"), output.Feed("c def \"\nnext"));
        Assert.Equal(("", "next"), output.Flush());
    }

    [Fact]
    public void HideOn_BothMasked()
    {
        var output = new LauncherOutput(hideInConsole: true);

        Assert.Equal(("", ""), output.Feed("/AuthToken se"));
        Assert.Equal(("/AuthToken " + H + "\n", "/AuthToken " + H + "\n"), output.Feed("cret\n"));
        Assert.Equal(("", ""), output.Feed("Password: "));
        Assert.Equal(("Password: ", "Password: "), output.Flush());
    }
}
