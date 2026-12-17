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

    /// <summary>The products a profile can launch, as min-ed-launcher names them and as the UI shows them.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> Products =
    [
        new("edo", "Odyssey"),
        new("edh4", "Horizons"),
        new("edh", "Horizons (legacy)"),
    ];

    /// <summary>
    /// The CMDR list key to select when the user picks <paramref name="profile"/>: its preferred account
    /// (<see cref="LaunchAccount.Preferred"/>) if that's in the list, else null (the selection stays).
    /// </summary>
    public static int? PreselectKey(Profile profile, IEnumerable<int?> listedKeys)
    {
        int? key = AccountKey(LaunchAccount.Preferred(profile));
        return key is not null && listedKeys.Contains(key) ? key : null;
    }

    /// <summary>
    /// The account auto-run may launch: the remembered one, only if it's in the CMDR list (a deleted CMDR, or the Steam
    /// account without a Steam start, gives null: auto-run never launches another account instead).
    /// </summary>
    public static LaunchAccount? AutoRunAccount(LaunchAccount? remembered, IEnumerable<int?> listedKeys) =>
        remembered is LaunchAccount account && listedKeys.Contains(AccountKey(account)) ? account : null;

    /// <summary>
    /// LAUNCH while idle: "LAUNCH — CMDR &lt;username&gt; · &lt;profile&gt;" (or "Steam account"), with "(DRY RUN)" after
    /// LAUNCH while dry run is on; just "LAUNCH" when the profile or the account is missing.
    /// </summary>
    /// <param name="cmdr">The CMDR <paramref name="account"/> names; null if it doesn't exist.</param>
    public static string ButtonText(LaunchAccount? account, Cmdr? cmdr, Profile? profile, bool dryRun)
    {
        string launch = dryRun ? "LAUNCH (DRY RUN)" : "LAUNCH";
        string? who = account switch
        {
            { IsSteam: true } => SteamAccountText,
            { CmdrIndex: not null } when cmdr != null => "CMDR " + cmdr.Username,
            _ => null,
        };
        return profile == null || who == null ? launch : launch + " — " + who + " · " + profile.Name;
    }

    /// <summary>
    /// The launch summary of <paramref name="profile"/>: product, VR, the bindings and graphics sets and the number of
    /// companion apps it switches in, joined with " · ". A secondary window switches neither (v0.7) and says so instead.
    /// </summary>
    /// <param name="companionApps">How many companion apps a launch of it starts here.</param>
    public static string Summary(Profile? profile, int companionApps, bool secondary)
    {
        if (profile == null)
        {
            return "";
        }

        List<string> parts = [];
        if (Products.FirstOrDefault(p => p.Key == profile.Product).Value is string product)
        {
            parts.Add(product);
        }

        if (profile.Vr)
        {
            parts.Add("VR");
        }

        if (secondary)
        {
            parts.Add("secondary window: no sets or companion apps");
            return string.Join(" · ", parts);
        }

        if (profile.BindingsSet.Length > 0)
        {
            parts.Add("Bindings: " + profile.BindingsSet);
        }

        if (profile.GraphicsSet.Length > 0)
        {
            parts.Add("Graphics: " + profile.GraphicsSet);
        }

        if (companionApps > 0)
        {
            parts.Add(companionApps + (companionApps == 1 ? " companion app" : " companion apps"));
        }

        return parts.Count == 0 ? "Game defaults" : string.Join(" · ", parts);
    }
}
