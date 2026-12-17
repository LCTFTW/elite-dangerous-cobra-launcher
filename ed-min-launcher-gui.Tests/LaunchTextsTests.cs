namespace ed_min_launcher_gui.Tests;

public sealed class LaunchTextsTests
{
    private static readonly List<Cmdr> Cmdrs =
    [
        new() { Index = 3, Username = "Jameson", Alias = "main" },
        new() { Index = 0, Username = "Alt", Alias = "alt" },
    ];

    [Fact]
    public void AccountRows_CmdrsInFileOrder_WithLoginStatus_NoAlias()
    {
        List<KeyValuePair<int?, string>> rows = LaunchTexts.AccountRows(Cmdrs, showSteam: false, c => c.Index == 3);

        Assert.Equal([new(3, "CMDR Jameson"), new(0, "CMDR Alt (not logged in)")], rows);
    }

    [Fact]
    public void AccountRows_SteamAccountFirst_WhenShown()
    {
        List<KeyValuePair<int?, string>> rows = LaunchTexts.AccountRows(Cmdrs, showSteam: true, _ => true);

        Assert.Equal(new KeyValuePair<int?, string>(LaunchTexts.SteamKey, "Steam account"), rows[0]);
        Assert.Equal(3, rows.Count);
        Assert.Equal([new KeyValuePair<int?, string>(LaunchTexts.SteamKey, "Steam account")], LaunchTexts.AccountRows([], showSteam: true, _ => true));
    }

    [Theory]
    [InlineData(false, "LAUNCH — CMDR Jameson · HOTAS + VR")]
    [InlineData(true, "LAUNCH (DRY RUN) — CMDR Jameson · HOTAS + VR")]
    public void ButtonText_NamesThePair(bool dryRun, string expected)
    {
        var profile = new Profile { Name = "HOTAS + VR" };

        Assert.Equal(expected, LaunchTexts.ButtonText(LaunchAccount.Cmdr(3), Cmdrs[0], profile, dryRun));
    }

    [Fact]
    public void ButtonText_SteamAccount_AndMissingParts()
    {
        var profile = new Profile { Name = "Odyssey" };

        Assert.Equal("LAUNCH — Steam account · Odyssey", LaunchTexts.ButtonText(LaunchAccount.Steam, null, profile, dryRun: false));
        Assert.Equal("LAUNCH", LaunchTexts.ButtonText(null, null, profile, dryRun: false));
        Assert.Equal("LAUNCH (DRY RUN)", LaunchTexts.ButtonText(LaunchAccount.Cmdr(3), Cmdrs[0], null, dryRun: true));
        Assert.Equal("LAUNCH", LaunchTexts.ButtonText(LaunchAccount.Cmdr(9), null, profile, dryRun: false));
    }

    [Fact]
    public void Summary_ListsWhatTheProfileDoes()
    {
        var profile = new Profile { Product = "edo", Vr = true, BindingsSet = "HOTAS", GraphicsSet = "VR 90Hz" };

        Assert.Equal("Odyssey · VR · Bindings: HOTAS · Graphics: VR 90Hz · 4 companion apps", LaunchTexts.Summary(profile, 4, secondary: false));
        Assert.Equal("Horizons · 1 companion app", LaunchTexts.Summary(new Profile { Product = "edh4" }, 1, secondary: false));
        Assert.Equal("Horizons (legacy)", LaunchTexts.Summary(new Profile { Product = "edh" }, 0, secondary: false));
        Assert.Equal("Game defaults", LaunchTexts.Summary(new Profile(), 0, secondary: false));
        Assert.Equal("", LaunchTexts.Summary(null, 0, secondary: false));
    }

    [Fact]
    public void Summary_SecondaryWindow_LeavesOutSetsAndApps()
    {
        var profile = new Profile { Product = "edo", Vr = true, BindingsSet = "HOTAS" };

        Assert.Equal("Odyssey · VR · secondary window: no sets or companion apps", LaunchTexts.Summary(profile, 0, secondary: true));
    }

    [Fact]
    public void PreselectKey_IsTheProfilesListedAccount()
    {
        List<int?> listed = [LaunchTexts.SteamKey, 3, 0];

        Assert.Equal(0, LaunchTexts.PreselectKey(new Profile { CmdrIndex = 0 }, listed));
        Assert.Equal(LaunchTexts.SteamKey, LaunchTexts.PreselectKey(new Profile { SteamAccount = true }, listed));
        Assert.Null(LaunchTexts.PreselectKey(new Profile(), listed));
        Assert.Null(LaunchTexts.PreselectKey(new Profile { CmdrIndex = 9 }, listed));
        Assert.Null(LaunchTexts.PreselectKey(new Profile { SteamAccount = true }, [3, 0]));
    }

    [Fact]
    public void AutoRunAccount_OnlyTheRememberedOne_WhenListed()
    {
        Assert.Equal(LaunchAccount.Cmdr(3), LaunchTexts.AutoRunAccount(LaunchAccount.Cmdr(3), [3, 0]));
        Assert.Null(LaunchTexts.AutoRunAccount(LaunchAccount.Cmdr(5), [3, 0]));
        Assert.Null(LaunchTexts.AutoRunAccount(LaunchAccount.Steam, [3, 0]));
        Assert.Equal(LaunchAccount.Steam, LaunchTexts.AutoRunAccount(LaunchAccount.Steam, [LaunchTexts.SteamKey, 3]));
        Assert.Null(LaunchTexts.AutoRunAccount(null, [3]));
    }

    [Fact]
    public void AccountKeys_RoundTrip()
    {
        Assert.Equal(LaunchAccount.Steam, LaunchTexts.AccountFromKey(LaunchTexts.AccountKey(LaunchAccount.Steam)));
        Assert.Equal(LaunchAccount.Cmdr(0), LaunchTexts.AccountFromKey(LaunchTexts.AccountKey(LaunchAccount.Cmdr(0))));
        Assert.Equal(LaunchAccount.Cmdr(7), LaunchTexts.AccountFromKey(7));
        Assert.Null(LaunchTexts.AccountFromKey(null));
        Assert.Null(LaunchTexts.AccountKey(null));
        Assert.Null(LaunchTexts.AccountKey(default(LaunchAccount)));
    }
}
