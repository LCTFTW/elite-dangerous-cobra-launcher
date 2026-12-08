namespace ed_min_launcher_gui.Tests;

public sealed class LaunchArgsTests
{
    private static readonly Cmdr Main = new() { Index = 0, Username = "Jameson", Alias = "main" };

    [Theory]
    [InlineData(false, false, null, new[] { "/autorun", "/autoquit", "/frontier", "main" })]
    [InlineData(true, false, null, new[] { "/autorun", "/autoquit", "/frontier", "main", "/dryrun" })]
    [InlineData(false, true, null, new[] { "/autorun", "/autoquit", "/frontier", "main", "/vr" })]
    [InlineData(false, false, "edo", new[] { "/autorun", "/autoquit", "/frontier", "main", "/edo" })]
    [InlineData(false, false, "edh4", new[] { "/autorun", "/autoquit", "/frontier", "main", "/edh4" })]
    [InlineData(false, false, "edh", new[] { "/autorun", "/autoquit", "/frontier", "main", "/edh" })]
    [InlineData(true, true, "edo", new[] { "/autorun", "/autoquit", "/frontier", "main", "/dryrun", "/vr", "/edo" })]
    [InlineData(true, false, "edh4", new[] { "/autorun", "/autoquit", "/frontier", "main", "/dryrun", "/edh4" })]
    [InlineData(false, true, "edh", new[] { "/autorun", "/autoquit", "/frontier", "main", "/vr", "/edh" })]
    public void Build_GivesExactArguments(bool dryRun, bool vr, string? product, string[] expected)
    {
        var config = new AppConfig { DryRun = dryRun };
        var profile = new Profile { Name = "p", CmdrIndex = 0, Vr = vr, Product = product };

        Assert.Equal(expected, LaunchArgs.Build(config, profile, Main));
    }

    [Fact]
    public void Build_AliasWithSpaces_IsOneArgument()
    {
        var cmdr = Main with { Alias = "my alt" };

        List<string>? args = LaunchArgs.Build(new AppConfig(), new Profile { CmdrIndex = 0 }, cmdr);

        Assert.Equal(["/autorun", "/autoquit", "/frontier", "my alt"], args);
    }

    [Fact]
    public void Build_MissingCmdr_ReturnsNull()
    {
        Assert.Null(LaunchArgs.Build(new AppConfig { DryRun = true }, new Profile { CmdrIndex = 3 }, null));
    }
}
