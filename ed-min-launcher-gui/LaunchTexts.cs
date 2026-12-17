namespace ed_min_launcher_gui;

/// <summary>The texts and list keys of the main window's launch panel (v0.10, <see cref="LaunchPanel"/>).</summary>
internal static class LaunchTexts
{
    public const string SteamAccountText = "Steam account";

    /// <summary>The CMDR list's key for the Steam account. CMDR indexes are never this low (<see cref="AppStore"/> counts up from 0).</summary>
    public const int SteamKey = int.MinValue;

    /// <summary>The CMDR list key of <paramref name="account"/>; null for none (or a <c>default</c> account).</summary>
    public static int? AccountKey(LaunchAccount? account) => account is { IsSteam: true } ? SteamKey : account?.CmdrIndex;

    /// <summary>The account a CMDR list key stands for; null for no selection.</summary>
    public static LaunchAccount? AccountFromKey(int? key) => key switch
    {
        null => null,
        SteamKey => LaunchAccount.Steam,
        int index => LaunchAccount.Cmdr(index),
    };

    /// <summary>
    /// The CMDR list: "Steam account" first when <paramref name="showSteam"/> (a main window started by Steam), then the
    /// CMDRs in file order as "CMDR &lt;username&gt;", with " (not logged in)" when <paramref name="hasLogin"/> says so.
    /// </summary>
    public static List<KeyValuePair<int?, string>> AccountRows(IEnumerable<Cmdr> cmdrs, bool showSteam, Func<Cmdr, bool> hasLogin)
    {
        List<KeyValuePair<int?, string>> rows = [];
        if (showSteam)
        {
            rows.Add(new(SteamKey, SteamAccountText));
        }

        rows.AddRange(cmdrs.Select(c => new KeyValuePair<int?, string>(c.Index, LoginStatus.Label("CMDR " + c.Username, hasLogin(c)))));
        return rows;
    }
}
