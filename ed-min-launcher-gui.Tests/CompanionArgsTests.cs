namespace ed_min_launcher_gui.Tests;

public sealed class CompanionArgsTests
{
    private static CompanionApp App(string args) => new() { Name = "x", Path = @"C:\x.exe", Args = args };

    [Fact]
    public void Tokens_AreReplacedInsideArguments_AndPathsWithSpacesStayOneArgument()
    {
        bool ok = CompanionArgs.TryBuild(
            App("--update --dir \"{productDir}\" --log={gameDir}\\logs"),
            @"C:\Games\Elite Dangerous", @"C:\Games\Elite Dangerous\Products\odyssey", out List<string> args, out string reason);

        Assert.True(ok);
        Assert.Equal("", reason);
        Assert.Equal(["--update", "--dir", @"C:\Games\Elite Dangerous\Products\odyssey", @"--log=C:\Games\Elite Dangerous\logs"], args);
    }

    [Fact]
    public void Tokens_AreCaseSensitive_AndUnknownBracesAreKept()
    {
        Assert.True(CompanionArgs.TryBuild(App("{GameDir} {other} {gameDir}"), @"D:\ED", null, out List<string> args, out _));

        Assert.Equal(["{GameDir}", "{other}", @"D:\ED"], args);
    }

    [Fact]
    public void NoTokens_NeedNoFolders()
    {
        Assert.True(CompanionArgs.TryBuild(App("-a \"b c\""), "", null, out List<string> args, out _));

        Assert.Equal(["-a", "b c"], args);
    }

    [Fact]
    public void EmptyArgs_GiveEmptyList()
    {
        Assert.True(CompanionArgs.TryBuild(App(""), "", null, out List<string> args, out _));

        Assert.Empty(args);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void GameDirToken_WithoutGameDir_Skips(string? gameDir)
    {
        Assert.False(CompanionArgs.TryBuild(App("{gameDir}"), gameDir, @"C:\p", out List<string> args, out string reason));

        Assert.Empty(args);
        Assert.Contains("{gameDir}", reason);
    }

    [Fact]
    public void ProductDirToken_WithoutProductFolder_Skips()
    {
        Assert.False(CompanionArgs.TryBuild(App("--dir \"{productDir}\""), @"C:\g", null, out List<string> args, out string reason));

        Assert.Empty(args);
        Assert.Contains("{productDir}", reason);
    }

    [Fact]
    public void TryBuildFor_UsesTheProfilesOverride_AndSkipsAMissingOne()
    {
        using var dir = new TempFolder();
        string product = dir.Dir("Odyssey");
        CompanionApp app = App("--dir {productDir}");

        Assert.True(CompanionArgs.TryBuildFor(app, dir.Path, new Profile { Product = "edo", ProductDir = product }, out List<string> args, out _));
        Assert.Equal(["--dir", product], args);

        string missing = Path.Combine(dir.Path, "Missing");
        Assert.False(CompanionArgs.TryBuildFor(app, dir.Path, new Profile { Product = "edo", ProductDir = missing }, out args, out string reason));
        Assert.Empty(args);
        Assert.Contains(missing, reason);

        // An app without the token doesn't care about the folder.
        Assert.True(CompanionArgs.TryBuildFor(App("-x"), dir.Path, new Profile { Product = "edo", ProductDir = missing }, out args, out _));
    }

    [Fact]
    public void TryBuildFor_DetectsTheFolder_OrSkipsWithoutAProfile()
    {
        using var dir = new TempFolder();
        string product = dir.Dir(Path.Combine("Products", "elite-dangerous-odyssey-64"));
        CompanionApp app = App("{productDir}");

        Assert.True(CompanionArgs.TryBuildFor(app, dir.Path, new Profile { Product = "edh4" }, out List<string> args, out _));
        Assert.Equal([product], args);
        Assert.False(CompanionArgs.TryBuildFor(app, dir.Path, null, out _, out _));
    }

    [Fact]
    public void EdupHookArgs_Build()
    {
        // ED-UP's entry in the shipped known-apps.json (v0.9; EdupDetector before).
        KnownApp edup = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName)).Apps.Single(a => a.Id == "ed-up");
        CompanionApp app = new DetectedApp(edup, @"C:\L\ed-up-launcher.exe").ToCompanion();

        Assert.True(CompanionArgs.TryBuild(app, @"C:\G", @"C:\G\Products\p q", out List<string> args, out _));

        Assert.Equal(["--update", "--install", "--dir", @"C:\G\Products\p q"], args);
    }
}
