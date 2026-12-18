namespace ed_min_launcher_gui;

/// <summary>
/// Who logs in for a launch (v0.10, docs/decisions/v0.10.md): a CMDR by its <see cref="Cmdr.Index"/>, or the Steam
/// account. The main window's CMDR list holds these; a launch is an account plus a profile.
/// </summary>
internal readonly record struct LaunchAccount
{
    private LaunchAccount(int? cmdrIndex, bool steam)
    {
        CmdrIndex = cmdrIndex;
        IsSteam = steam;
    }

    /// <summary>The Steam account: launches with <c>/steam</c>, only in a main window started by Steam.</summary>
    public static LaunchAccount Steam { get; } = new(null, true);

    /// <summary>The CMDR's index, or null for <see cref="Steam"/>.</summary>
    public int? CmdrIndex { get; }

    /// <summary>The Steam account. (A <c>default</c> value is neither a CMDR nor Steam.)</summary>
    public bool IsSteam { get; }

    public static LaunchAccount Cmdr(int index) => new(index, false);

    /// <summary>
    /// The account the profile pre-selects when clicked: the Steam account (<see cref="Profile.SteamAccount"/>), its
    /// CMDR, or null when it names none.
    /// </summary>
    public static LaunchAccount? Preferred(Profile profile) =>
        profile.SteamAccount ? Steam : profile.CmdrIndex is int index ? Cmdr(index) : null;

    /// <summary>
    /// The account of the last launch: <see cref="AppConfig.LastSteamAccount"/>, else <see cref="AppConfig.LastCmdrIndex"/>.
    /// A settings file from before v0.10 has neither: then the account that version launched the last profile with: the
    /// Steam account for a profile with the old Steam-login tick (<see cref="Profile.SteamCompatible"/>) when
    /// <paramref name="startedBySteam"/>, else the profile's own. Null when nothing is known. The CMDR may no longer
    /// exist; the caller checks.
    /// </summary>
    public static LaunchAccount? Remembered(AppConfig config, Profile? lastProfile, bool startedBySteam = false)
    {
        if (config.LastSteamAccount)
        {
            return Steam;
        }

        if (config.LastCmdrIndex is int index)
        {
            return Cmdr(index);
        }

        return lastProfile is null ? null
            : lastProfile.SteamCompatible && startedBySteam ? Steam
            : Preferred(lastProfile);
    }

    /// <summary>The settings after a launch with this account and profile <paramref name="profileId"/>.</summary>
    public AppConfig RememberIn(AppConfig config, int profileId) =>
        config with { LastProfileId = profileId, LastCmdrIndex = CmdrIndex, LastSteamAccount = IsSteam };

    public override string ToString() => IsSteam ? "Steam account" : "CMDR #" + CmdrIndex;
}
