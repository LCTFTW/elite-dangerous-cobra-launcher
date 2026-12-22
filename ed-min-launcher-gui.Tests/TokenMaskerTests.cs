namespace ed_min_launcher_gui.Tests;

public sealed class TokenMaskerTests
{
    private const string H = TokenMasker.Mask;

    [Theory]
    // Dry run, empty server args: "ServerToken <machine> <session> "
    [InlineData(
        "\tE:\\ED\\EliteDangerous64.exe \"ServerToken 0a1b2c3d e4F/g+5h= \" /language en /novr",
        "\tE:\\ED\\EliteDangerous64.exe \"ServerToken " + H + " " + H + " \" /language en /novr")]
    // Server args after the tokens stay visible.
    [InlineData(
        "\"ServerToken abc def /Test\" /steam /vr",
        "\"ServerToken " + H + " " + H + " /Test\" /steam /vr")]
    // Watchdog with doubled quotes.
    [InlineData(
        "/Executable \"x.exe\" /ExecutableArgs \"\"\"ServerToken abc def \"\" /novr\" /MachineToken abc /Version 4 /AuthToken def /MachineId 99",
        "/Executable \"x.exe\" /ExecutableArgs \"\"\"ServerToken " + H + " " + H + " \"\" /novr\" /MachineToken " + H + " /Version 4 /AuthToken " + H + " /MachineId 99")]
    // Epic refresh token.
    [InlineData(
        "/novr \"ConfigureEpic r3fr3sh sid did\"",
        "/novr \"ConfigureEpic " + H + " sid did\"")]
    // Debug log line.
    [InlineData(
        "[18:09:35 DBG] Process: x.exe \"ServerToken abc def \" /novr",
        "[18:09:35 DBG] Process: x.exe \"ServerToken " + H + " " + H + " \" /novr")]
    // Each argument quoted on its own.
    [InlineData(
        "\"/MachineToken\" \"abc\" \"/AuthToken\" \"def\" \"ServerToken\" \"ghi jkl\"",
        "\"/MachineToken\" \"" + H + "\" \"/AuthToken\" \"" + H + "\" \"ServerToken\" \"" + H + " " + H + "\"")]
    [InlineData(
        "\"ServerToken\" \"ghi\" \"jkl\" \"/novr\"",
        "\"ServerToken\" \"" + H + "\" \"" + H + "\" \"/novr\"")]
    // A token can start with a slash.
    [InlineData(
        "\"ServerToken\" \"ghi\" \"/x9+Qk=\" \"/novr\"",
        "\"ServerToken\" \"" + H + "\" \"" + H + "\" \"/novr\"")]
    // Only one value: the next argument stays visible.
    [InlineData(
        "\"ServerToken\" \"ghi\" \"/novr\"",
        "\"ServerToken\" \"" + H + "\" \"/novr\"")]
    // The account's name, whatever it contains, and nothing else on the line or after it.
    [InlineData("[18:09:35 INF] Logged in via Frontier as John Jameson\r\n[18:09:36 INF] Checking for updates\r\n",
        "[18:09:35 INF] Logged in via Frontier as " + H + "\r\n[18:09:36 INF] Checking for updates\r\n")]
    [InlineData("[18:09:35 INF] Logged in via Steam as Known as José O'Neil", "[18:09:35 INF] Logged in via Steam as " + H)]
    [InlineData("Enter verification code that was sent to jameson@example.com: ", "Enter verification code that was sent to " + H)]
    // Printed by Steam's library with a Steam login. A made-up ID.
    [InlineData("Steam_SetMinidumpSteamID:  Caching Steam ID:  76561190000000001 [API loaded no]",
        "Steam_SetMinidumpSteamID:  Caching Steam ID:  " + H + " [API loaded no]")]
    public void MaskText_HidesTokens(string input, string expected)
    {
        Assert.Equal(expected, TokenMasker.MaskText(input));
    }

    [Theory]
    [InlineData("[18:09:35 INF] Logging in")]
    [InlineData("[18:09:35 INF] Elite Dangerous: Minimal Launcher - v0.14.0+139e4ff7")]
    [InlineData("[18:09:35 INF] Logged in via Frontier\n[18:09:36 INF] Same as before")]
    [InlineData("Setting breakpad minidump AppID = 359320")]
    [InlineData("Username (Email): ")]
    [InlineData("")]
    public void MaskText_LeavesOtherLinesAlone(string input)
    {
        Assert.Equal(input, TokenMasker.MaskText(input));
    }

    [Fact]
    public void Feed_ReturnsCompleteLinesOnly_AndFlushReturnsTheRest()
    {
        var masker = new TokenMasker();

        Assert.Equal("a\r\nb\r\n", masker.Feed("a\r\nb\r\nUsername (Em"));
        Assert.Equal("", masker.Feed("ail): "));
        Assert.Equal("Username (Email): ", masker.Flush());
        Assert.Equal("", masker.Flush());
    }

    [Fact]
    public void Feed_CarriageReturnEndsALine_SoProgressShowsAtOnce()
    {
        var masker = new TokenMasker();

        Assert.Equal("Downloading 1%\r", masker.Feed("Downloading 1%\rDownloading 2%"));
        Assert.Equal("Downloading 2%\r", masker.Feed("\r"));
        Assert.Equal("done\r", masker.Feed("done\r"));
        Assert.Equal("\n", masker.Feed("\n"));
        Assert.Equal("", masker.Flush());
    }

    [Theory]
    [InlineData("Enter verification code that was sent to", " jameson@example.com: ")]
    [InlineData("Enter verification code that was sent to jame", "son@example.com: ")]
    public void Flush_InsideTheEmailPrompt_DropsTheRestOfTheLine(string start, string rest)
    {
        var masker = new TokenMasker();
        Assert.Equal("", masker.Feed(start));

        Assert.Equal("Enter verification code that was sent to " + H, masker.Flush());

        Assert.Equal("", masker.Feed(rest));
        Assert.Equal("", masker.Flush());
        Assert.Equal("\r\nnext\n", masker.Feed("\r\nnext\n"));
    }

    [Fact]
    public void Feed_NameSplitAcrossChunks_IsHidden()
    {
        var masker = new TokenMasker();

        Assert.Equal("Logged in via Frontier as " + H + "\n", masker.Feed("Logged in via Frontier as John Ja") + masker.Feed("meson\n"));
    }

    [Fact]
    public void Feed_TokenSplitAcrossChunks_IsHidden()
    {
        var masker = new TokenMasker();

        string output = masker.Feed("\tx.exe \"Server") + masker.Feed("Token 0a1b2c") + masker.Feed("3d e4f5 \" /novr\r\n");

        Assert.Equal("\tx.exe \"ServerToken " + H + " " + H + " \" /novr\r\n", output);
        Assert.DoesNotContain("0a1b", output);
    }
}
