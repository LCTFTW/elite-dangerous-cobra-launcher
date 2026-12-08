namespace ed_min_launcher_gui;

/// <summary>Builds the min-ed-launcher argument list for a profile (see docs/launcher.md, "Invocation").</summary>
internal static class LaunchArgs
{
    /// <summary>True when this launch logs in through Steam (<c>/steam</c>) rather than the CMDR's Frontier alias.</summary>
    public static bool UsesSteamLogin(Profile profile, bool startedBySteam) => profile.SteamCompatible && startedBySteam;

    /// <summary>
    /// The arguments, or null if a Frontier login is needed and the profile's CMDR is missing.
    /// A Steam login (see <see cref="UsesSteamLogin"/>) doesn't need the CMDR.
    /// </summary>
    public static List<string>? Build(AppConfig config, Profile profile, Cmdr? cmdr, bool startedBySteam)
    {
        // A bare /autoquit makes min-ed-launcher (0.11+) quit as soon as the game has started;
        // waitForExit keeps it running until the game exits, so auto-restart and auto-close wait for the game.
        var args = new List<string> { "/autorun", "/autoquit", "waitForExit" };

        if (UsesSteamLogin(profile, startedBySteam))
        {
            args.Add("/steam");
        }
        else if (cmdr == null)
        {
            return null;
        }
        else
        {
            args.Add("/frontier");
            args.Add(cmdr.Alias);
        }

        if (config.DryRun)
        {
            args.Add("/dryrun");
        }

        if (profile.Vr)
        {
            args.Add("/vr");
        }

        if (profile.Product != null)
        {
            args.Add("/" + profile.Product);
        }

        return args;
    }
}
