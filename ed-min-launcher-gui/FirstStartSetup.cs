namespace ed_min_launcher_gui;

/// <summary>Which account the first profile uses (the setup's Account page).</summary>
internal enum SetupAccount
{
    Frontier,
    Steam,
}

/// <summary>The setup's game folder checks, shown as ✓/✗ lines.</summary>
/// <param name="EliteFound"><c>EDLaunch.exe</c> or a known product folder is in the folder.</param>
/// <param name="SteamInstall">The folder is in a Steam library (<see cref="SteamLaunch.IsSteamInstall"/>).</param>
/// <param name="OptionsFolderFound">The game's settings folder exists (it appears after the game has run once).</param>
/// <param name="MinEdLauncherFound"><c>MinEdLauncher.exe</c> is in the folder.</param>
internal sealed record GameFolderChecks(bool EliteFound, bool SteamInstall, bool OptionsFolderFound, bool MinEdLauncherFound);

/// <summary>
/// The first-start setup's logic without UI (v0.8.1, docs/plan.md): when it shows, the game folder checks, the CMDR to
/// use and the first profile. Paths come in as parameters, so tests use temp folders only.
/// </summary>
internal static class FirstStartSetup
{
    public const string EdLaunchExe = "EDLaunch.exe";

    /// <summary>The first profile's game: Odyssey.</summary>
    public const string Product = "edo";

    /// <summary>The first profile's name (v0.10): named after the game, not an account, as it has none of its own.</summary>
    public const string ProfileName = "Odyssey";

    /// <summary>
    /// A fresh start: none of the GUI's settings files (<see cref="AppStore.Files"/>) is in <paramref name="folder"/>.
    /// Checked before the store loads and after the v0.8 settings copy, so upgrading users never see the setup.
    /// </summary>
    public static bool IsFirstStart(string folder) => !AppStore.Files.Any(f => File.Exists(Path.Combine(folder, f)));

    /// <summary>The checks for <paramref name="gameDir"/>; <paramref name="optionsFolder"/> is the game's settings folder.</summary>
    public static GameFolderChecks CheckGameFolder(string gameDir, string optionsFolder)
    {
        gameDir = gameDir.Trim();
        bool exists = gameDir.Length > 0 && Directory.Exists(gameDir);
        bool elite = exists
            && (File.Exists(Path.Combine(gameDir, EdLaunchExe))
                || ProductFolder.Detect(gameDir, "edo") != null
                || ProductFolder.Detect(gameDir, "edh") != null);
        return new GameFolderChecks(
            elite,
            gameDir.Length > 0 && SteamLaunch.IsSteamInstall(gameDir),
            optionsFolder.Length > 0 && Directory.Exists(optionsFolder),
            exists && File.Exists(Path.Combine(gameDir, GameDirDetector.LauncherExe)));
    }

    /// <summary>The Account page offers the Steam account only for a Steam install: Steam can't start the GUI otherwise.</summary>
    public static IReadOnlyList<SetupAccount> AccountChoices(bool steamInstall) =>
        steamInstall ? [SetupAccount.Frontier, SetupAccount.Steam] : [SetupAccount.Frontier];

    /// <summary>
    /// The CMDR the Frontier choice uses: an existing one with the same alias (any case; running the setup again
    /// reuses it rather than refusing), else null and the input checked as Add CMDR does (<paramref name="problem"/>).
    /// </summary>
    public static Cmdr? ExistingCmdr(string name, string alias, IReadOnlyList<Cmdr> cmdrs, out string? problem)
    {
        Cmdr? existing = cmdrs.FirstOrDefault(c => string.Equals(c.Alias, alias.Trim(), StringComparison.OrdinalIgnoreCase));
        problem = existing != null ? null : InputRules.Cmdr(name, alias, cmdrs.Select(c => c.Alias));
        return existing;
    }

    /// <summary>
    /// The account the setup selects with the first profile (v0.10): the CMDR for <see cref="SetupAccount.Frontier"/>, else
    /// the Steam account. Saved as the last launched pair, so the main window and auto-run start on it.
    /// </summary>
    /// <param name="cmdr">The CMDR for <see cref="SetupAccount.Frontier"/>; ignored for Steam.</param>
    public static LaunchAccount Account(SetupAccount account, Cmdr? cmdr) => account switch
    {
        SetupAccount.Steam => LaunchAccount.Steam,
        _ => LaunchAccount.Cmdr(cmdr?.Index ?? throw new ArgumentNullException(nameof(cmdr), "The Frontier account needs a CMDR.")),
    };

    /// <summary>
    /// The first profile: <see cref="ProfileName"/>, unique among <paramref name="takenNames"/> (<see cref="AppStore.CopyName"/>
    /// when taken), with no account of its own (v0.10, docs/decisions/v0.10.md: the setup selects the account next to
    /// it); Odyssey, VR off, sets "Don't switch"; companion apps on (owner, 2026-12-14: apps added later only need
    /// ticking), with <paramref name="companionAppIds"/> ticked (v0.9: every app the setup found and the user kept
    /// ticked; ED-UP only before).
    /// </summary>
    public static Profile BuildProfile(IReadOnlyCollection<int> companionAppIds, IEnumerable<string> takenNames)
    {
        string name = ProfileName;
        List<string> taken = [.. takenNames];
        if (taken.Any(n => string.Equals(n.Trim(), name, StringComparison.OrdinalIgnoreCase)))
        {
            name = AppStore.CopyName(name, taken);
        }

        return new Profile
        {
            Name = name,
            Product = Product,
            CompanionApps = true,
            CompanionAppIds = [.. companionAppIds.Distinct()],
        };
    }

    /// <summary>
    /// The Done page's line: "&lt;account&gt; with profile &lt;name&gt; (Odyssey)[, starting &lt;app&gt;, &lt;app&gt;]",
    /// the account as "CMDR &lt;name&gt; [&lt;alias&gt;]" or "Steam account".
    /// </summary>
    /// <param name="cmdr">The CMDR <paramref name="account"/> names; unused for Steam.</param>
    public static string Summary(LaunchAccount account, Cmdr? cmdr, Profile profile, IReadOnlyList<string> appNames) =>
        (account.IsSteam ? LaunchTexts.SteamAccountText : "CMDR " + cmdr?.Username + " [" + cmdr?.Alias + "]")
        + " with profile " + profile.Name + " (Odyssey)"
        + (appNames.Count > 0 ? ", starting " + string.Join(", ", appNames) : "");
}
