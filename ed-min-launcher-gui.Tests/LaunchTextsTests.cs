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
