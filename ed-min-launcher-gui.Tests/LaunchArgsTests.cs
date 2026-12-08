namespace ed_min_launcher_gui.Tests;

public sealed class LaunchArgsTests
{
    private static readonly Cmdr Main = new() { Index = 0, Username = "Jameson", Alias = "main" };

    [Theory]
    [InlineData(false, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main" })]
    [InlineData(true, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/dryrun" })]
    [InlineData(false, true, null, new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/vr" })]
    [InlineData(false, false, "edo", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/edo" })]
    [InlineData(false, false, "edh4", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/edh4" })]
    [InlineData(false, false, "edh", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/edh" })]
    [InlineData(true, true, "edo", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/dryrun", "/vr", "/edo" })]
    [InlineData(true, false, "edh4", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/dryrun", "/edh4" })]
    [InlineData(false, true, "edh", new[] { "/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/vr", "/edh" })]
    public void Build_GivesExactArguments(bool dryRun, bool vr, string? product, string[] expected)
    {
        var config = new AppConfig { DryRun = dryRun };
        var profile = new Profile { Name = "p", CmdrIndex = 0, Vr = vr, Product = product };

        Assert.Equal(expected, LaunchArgs.Build(config, profile, Main, startedBySteam: false));
    }

    [Fact]
    public void Build_AliasWithSpaces_IsOneArgument()
    {
        var cmdr = Main with { Alias = "my alt" };

        List<string>? args = LaunchArgs.Build(new AppConfig(), new Profile { CmdrIndex = 0 }, cmdr, startedBySteam: false);

        Assert.Equal(["/autorun", "/autoquit", "waitForExit", "/frontier", "my alt"], args);
    }

    [Fact]
    public void Build_MissingCmdr_ReturnsNull()
    {
        Assert.Null(LaunchArgs.Build(new AppConfig { DryRun = true }, new Profile { CmdrIndex = 3 }, null, startedBySteam: false));
    }

    [Theory]
    [InlineData(false, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/steam" })]
    [InlineData(true, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/dryrun" })]
    [InlineData(false, true, "edo", new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/vr", "/edo" })]
    [InlineData(true, true, "edh4", new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/dryrun", "/vr", "/edh4" })]
    public void Build_SteamCompatibleAndStartedBySteam_UsesSteam(bool dryRun, bool vr, string? product, string[] expected)
    {
        var config = new AppConfig { DryRun = dryRun };
        var profile = new Profile { CmdrIndex = 0, Vr = vr, Product = product, SteamCompatible = true };

        Assert.Equal(expected, LaunchArgs.Build(config, profile, Main, startedBySteam: true));
        Assert.True(LaunchArgs.UsesSteamLogin(profile, startedBySteam: true));
    }

    [Fact]
    public void Build_SteamLogin_DoesNotNeedCmdr()
    {
        var profile = new Profile { CmdrIndex = 9, SteamCompatible = true };

        Assert.Equal(["/autorun", "/autoquit", "waitForExit", "/steam"], LaunchArgs.Build(new AppConfig(), profile, null, startedBySteam: true));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Build_OtherwiseUsesFrontier(bool steamCompatible, bool startedBySteam)
    {
        var profile = new Profile { CmdrIndex = 0, Product = "edo", SteamCompatible = steamCompatible };

        Assert.Equal(
            ["/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/edo"],
            LaunchArgs.Build(new AppConfig(), profile, Main, startedBySteam));
        Assert.False(LaunchArgs.UsesSteamLogin(profile, startedBySteam));
    }

    [Fact]
    public void Build_SteamCompatibleNotStartedBySteam_MissingCmdr_ReturnsNull()
    {
        var profile = new Profile { CmdrIndex = 9, SteamCompatible = true };

        Assert.Null(LaunchArgs.Build(new AppConfig(), profile, null, startedBySteam: false));
    }

    [Fact]
    public void Build_SteamAccount_UsesSteamOnlyWhenStartedBySteam()
    {
        var profile = new Profile { SteamAccount = true, Product = "edo" };

        Assert.Equal(["/autorun", "/autoquit", "waitForExit", "/steam", "/edo"], LaunchArgs.Build(new AppConfig(), profile, null, startedBySteam: true));
        Assert.True(LaunchArgs.UsesSteamLogin(profile, startedBySteam: true));

        // Not started by Steam: no Frontier fallback, even if a CMDR is passed.
        Assert.Null(LaunchArgs.Build(new AppConfig(), profile, null, startedBySteam: false));
        Assert.Null(LaunchArgs.Build(new AppConfig(), profile, Main, startedBySteam: false));
        Assert.False(LaunchArgs.UsesSteamLogin(profile, startedBySteam: false));
    }

    [Fact]
    public void Build_AppendsExtraArgsLast()
    {
        var profile = new Profile { CmdrIndex = 0, Product = "edo", ExtraArgs = "/restart 10  /skipinstallprompt" };

        Assert.Equal(
            ["/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/dryrun", "/edo", "/restart", "10", "/skipinstallprompt"],
            LaunchArgs.Build(new AppConfig { DryRun = true }, profile, Main, startedBySteam: false));
    }

    [Theory]
    [InlineData(null, new string[0])]
    [InlineData("", new string[0])]
    [InlineData("   ", new string[0])]
    [InlineData("/novr", new[] { "/novr" })]
    [InlineData(" a \t b ", new[] { "a", "b" })]
    [InlineData("/x \"C:\\Program Files\\y\" z", new[] { "/x", "C:\\Program Files\\y", "z" })]
    [InlineData("pre\"fix with\"space", new[] { "prefix withspace" })]
    [InlineData("a \"\" b", new[] { "a", "", "b" })]
    [InlineData("a \"unclosed quote", new[] { "a", "unclosed quote" })]
    public void SplitExtra_SplitsOnWhitespaceWithQuotes(string? text, string[] expected)
    {
        Assert.Equal(expected, LaunchArgs.SplitExtra(text));
    }
}
