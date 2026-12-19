namespace ed_min_launcher_gui.Tests;

public sealed class StartupArgsTests
{
    [Fact]
    public void NoArguments_DefaultFolder_MainWindow()
    {
        Assert.Equal(new StartupArgs(null, false, null), StartupArgs.Parse([]));
    }

    [Theory]
    [InlineData("--data-dir", @"C:\data", "--secondary")]
    [InlineData("--SECONDARY", "--Data-Dir", @"C:\data")]
    public void BothOptions_InAnyOrderAndCase(params string[] args)
    {
        StartupArgs parsed = StartupArgs.Parse(args);

        Assert.Equal(@"C:\data", parsed.DataDir);
        Assert.True(parsed.Secondary);
        Assert.Null(parsed.Error);
    }

    [Fact]
    public void DataDir_IsMadeFull_AndTrimmed()
    {
        StartupArgs parsed = StartupArgs.Parse(["--data-dir", "  relative\\folder  "]);

        Assert.Equal(Path.GetFullPath(@"relative\folder"), parsed.DataDir);
    }

    [Fact]
    public void OtherArguments_AreIgnored()
    {
        // Steam passes the game's own command line after %command%.
        StartupArgs parsed = StartupArgs.Parse([@"C:\Steam\steamapps\common\Elite Dangerous\EDLaunch.exe", "/Steam", "-secondary", "--frontier"]);

        Assert.Equal(new StartupArgs(null, false, null), parsed);
    }

    [Theory]
    [InlineData("--data-dir")]
    [InlineData("--data-dir", "  ")]
    public void DataDir_WithoutAValue_IsIgnored(params string[] args)
    {
        Assert.Equal(new StartupArgs(null, false, null), StartupArgs.Parse(args));
    }

    [Fact]
    public void DataDir_FollowedByAnOption_DoesNotTakeItAsTheFolder()
    {
        StartupArgs parsed = StartupArgs.Parse(["--data-dir", "--secondary", "--data-dir", @"C:\data"]);

        Assert.Equal(@"C:\data", parsed.DataDir);
        Assert.True(parsed.Secondary);
    }

    [Fact]
    public void DataDir_InvalidPath_IsAnError()
    {
        StartupArgs parsed = StartupArgs.Parse(["--data-dir", "C:\\da\0ta"]);

        Assert.Null(parsed.DataDir);
        Assert.Contains("isn't a valid folder", parsed.Error);
    }

    [Theory]
    [InlineData("--setup")]
    [InlineData("--SETUP", "--data-dir", @"C:\data")]
    [InlineData("--data-dir", @"C:\data", "--Setup")]
    public void Setup_InAnyOrderAndCase(params string[] args)
    {
        Assert.True(StartupArgs.Parse(args).Setup);
    }

    [Fact]
    public void Setup_IsOffByDefault_AndNotTheFolderOfDataDir()
    {
        Assert.False(StartupArgs.Parse([]).Setup);
        Assert.False(StartupArgs.Parse(["-setup", "/setup"]).Setup);
        StartupArgs parsed = StartupArgs.Parse(["--data-dir", "--setup"]);
        Assert.Null(parsed.DataDir);
        Assert.True(parsed.Setup);
    }

    [Theory]
    [InlineData("--test-crash")]
    [InlineData("--data-dir", @"C:\data", "--Test-Crash")]
    [InlineData("--data-dir", "C:\\da\0ta", "--TEST-CRASH")]
    public void TestCrash_InAnyOrderAndCase(params string[] args) =>
        Assert.True(StartupArgs.Parse(args).TestCrash);

    [Fact]
    public void TestCrash_IsOffByDefault() =>
        Assert.False(StartupArgs.Parse(["--setup", "--secondary", "-test-crash"]).TestCrash);
}
