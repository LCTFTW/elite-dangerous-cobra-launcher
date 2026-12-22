namespace ed_min_launcher_gui.Tests;

public sealed class LaunchArgsTests
{
    private static readonly Cmdr Main = new() { Index = 0, Username = "Jameson", Alias = "main" };
    private static readonly LaunchAccount MainAccount = LaunchAccount.Cmdr(0);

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

        Assert.Equal(expected, LaunchArgs.Build(config, profile, MainAccount, Main, startedBySteam: false));
    }

    [Fact]
    public void Build_AliasWithSpaces_IsOneArgument()
    {
        var cmdr = Main with { Alias = "my alt" };

        List<string>? args = LaunchArgs.Build(new AppConfig(), new Profile { CmdrIndex = 0 }, MainAccount, cmdr, startedBySteam: false);

        Assert.Equal(["/autorun", "/autoquit", "waitForExit", "/frontier", "my alt"], args);
    }

    [Fact]
    public void Build_MissingCmdr_ReturnsNull()
    {
        Assert.Null(LaunchArgs.Build(new AppConfig { DryRun = true }, new Profile { CmdrIndex = 3 }, LaunchAccount.Cmdr(3), null, startedBySteam: false));
        Assert.Equal("That CMDR no longer exists. Choose a CMDR.", LaunchArgs.WhyNot(LaunchAccount.Cmdr(3), secondary: false));
    }

    [Fact]
    public void Build_NoAccount_ReturnsNull()
    {
        // The profile's own CMDR doesn't launch it (v0.10): only the selected account does.
        Assert.Null(LaunchArgs.Build(new AppConfig(), new Profile { CmdrIndex = 0 }, null, Main, startedBySteam: false));
        Assert.Null(LaunchArgs.Build(new AppConfig(), new Profile { CmdrIndex = 0 }, default(LaunchAccount), Main, startedBySteam: false));
        Assert.Equal("Choose a CMDR.", LaunchArgs.WhyNot(null, secondary: false));
    }

    [Fact]
    public void Build_TheSelectedCmdrLaunches_NotTheProfilesOwn()
    {
        var other = new Cmdr { Index = 5, Username = "Alt", Alias = "alt" };
        var profile = new Profile { CmdrIndex = 0, Product = "edo" };

        Assert.Equal(
            ["/autorun", "/autoquit", "waitForExit", "/frontier", "alt", "/edo"],
            LaunchArgs.Build(new AppConfig(), profile, LaunchAccount.Cmdr(5), other, startedBySteam: false));
    }

    [Theory]
    [InlineData(false, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/steam" })]
    [InlineData(true, false, null, new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/dryrun" })]
    [InlineData(false, true, "edo", new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/vr", "/edo" })]
    [InlineData(true, true, "edh4", new[] { "/autorun", "/autoquit", "waitForExit", "/steam", "/dryrun", "/vr", "/edh4" })]
    public void Build_SteamAccountStartedBySteam_UsesSteam(bool dryRun, bool vr, string? product, string[] expected)
    {
        var config = new AppConfig { DryRun = dryRun };
        var profile = new Profile { Vr = vr, Product = product };

        Assert.Equal(expected, LaunchArgs.Build(config, profile, LaunchAccount.Steam, null, startedBySteam: true));
        Assert.True(LaunchArgs.UsesSteamLogin(LaunchAccount.Steam, startedBySteam: true));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Build_ACmdrAlwaysUsesFrontier_WhateverSteamCompatibleSays(bool steamCompatible, bool startedBySteam)
    {
        // v0.10 ignores steamCompatible: the Steam account is its own entry.
        var profile = new Profile { CmdrIndex = 0, Product = "edo", SteamCompatible = steamCompatible, SteamAccount = steamCompatible };

        Assert.Equal(
            ["/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/edo"],
            LaunchArgs.Build(new AppConfig(), profile, MainAccount, Main, startedBySteam));
        Assert.False(LaunchArgs.UsesSteamLogin(MainAccount, startedBySteam));
    }

    [Fact]
    public void Build_SteamAccount_NotStartedBySteam_ReturnsNull()
    {
        // No Frontier fallback, even if a CMDR is passed.
        Assert.Null(LaunchArgs.Build(new AppConfig(), new Profile(), LaunchAccount.Steam, null, startedBySteam: false));
        Assert.Null(LaunchArgs.Build(new AppConfig(), new Profile(), LaunchAccount.Steam, Main, startedBySteam: false));
        Assert.False(LaunchArgs.UsesSteamLogin(LaunchAccount.Steam, startedBySteam: false));
        Assert.StartsWith("The Steam account only works when Steam starts Cobra Launcher.", LaunchArgs.WhyNot(LaunchAccount.Steam, secondary: false));
        Assert.Equal("The Steam account launches only from a main window started by Steam.", LaunchArgs.WhyNot(LaunchAccount.Steam, secondary: true));
    }

    [Fact]
    public void Preferred_IsTheProfilesSteamAccountOrCmdr()
    {
        Assert.Equal(LaunchAccount.Steam, LaunchAccount.Preferred(new Profile { SteamAccount = true, SteamCompatible = true }));
        Assert.Equal(LaunchAccount.Cmdr(3), LaunchAccount.Preferred(new Profile { CmdrIndex = 3, SteamCompatible = true }));
        Assert.Null(LaunchAccount.Preferred(new Profile()));
        Assert.NotEqual(LaunchAccount.Steam, default);
        Assert.False(default(LaunchAccount).IsSteam);
    }

    [Fact]
    public void Build_AppendsExtraArgsLast()
    {
        var profile = new Profile { CmdrIndex = 0, Product = "edo", ExtraArgs = "/restart 10  /skipinstallprompt" };

        Assert.Equal(
            ["/autorun", "/autoquit", "waitForExit", "/frontier", "main", "/dryrun", "/edo", "/restart", "10", "/skipinstallprompt"],
            LaunchArgs.Build(new AppConfig { DryRun = true }, profile, MainAccount, Main, startedBySteam: false));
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
