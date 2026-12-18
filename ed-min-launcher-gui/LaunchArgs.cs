namespace ed_min_launcher_gui;

/// <summary>Builds the min-ed-launcher argument list for a profile (see docs/launcher.md, "Invocation").</summary>
internal static class LaunchArgs
{
    /// <summary>
    /// True when this launch logs in through Steam (<c>/steam</c>): the Steam account, in a GUI started by Steam (v0.10:
    /// a CMDR always uses its Frontier alias; the profile's <see cref="Profile.SteamCompatible"/> is ignored).
    /// </summary>
    public static bool UsesSteamLogin(LaunchAccount? account, bool startedBySteam) => account is { IsSteam: true } && startedBySteam;

    /// <summary>
    /// The arguments for the profile launched with <paramref name="account"/>, or null when it can't launch (see
    /// <see cref="WhyNot"/>): no account, a CMDR that is gone (<paramref name="cmdr"/> null), or the Steam account in a
    /// GUI that Steam didn't start.
    /// </summary>
    /// <param name="cmdr">The CMDR <paramref name="account"/> names, or null if it doesn't exist. Unused for Steam.</param>
    public static List<string>? Build(AppConfig config, Profile profile, LaunchAccount? account, Cmdr? cmdr, bool startedBySteam)
    {
        // A bare /autoquit makes min-ed-launcher (0.11+) quit as soon as the game has started;
        // waitForExit keeps it running until the game exits, so auto-restart and auto-close wait for the game.
        var args = new List<string> { "/autorun", "/autoquit", "waitForExit" };

        if (UsesSteamLogin(account, startedBySteam))
        {
            args.Add("/steam");
        }
        else if (account is not { IsSteam: false, CmdrIndex: not null } || cmdr == null)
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

        args.AddRange(SplitExtra(profile.ExtraArgs));
        return args;
    }

    /// <summary>Why <see cref="Build"/> gave null, for the console and a message box.</summary>
    public static string WhyNot(LaunchAccount? account, bool secondary) => account switch
    {
        { IsSteam: true } when secondary => "The Steam account launches only from a main window started by Steam.",
        { IsSteam: true } => "The Steam account only works when Steam starts this launcher. Set it as the launch option of "
            + "Elite Dangerous in Steam (see the README) and start the game from Steam.",
        { CmdrIndex: not null } => "That CMDR no longer exists. Choose a CMDR.",
        _ => "Choose a CMDR.",
    };

    /// <summary>
    /// Splits a profile's extra arguments on whitespace. Double quotes group a part that contains spaces
    /// and are removed (<c>a "b c"</c> gives <c>a</c>, <c>b c</c>); <c>""</c> gives an empty argument.
    /// An unclosed quote runs to the end. No other escapes.
    /// </summary>
    public static List<string> SplitExtra(string? text)
    {
        var parts = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;
        bool hasPart = false;

        foreach (char c in text ?? "")
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                hasPart = true;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (hasPart)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                    hasPart = false;
                }
            }
            else
            {
                current.Append(c);
                hasPart = true;
            }
        }

        if (hasPart)
        {
            parts.Add(current.ToString());
        }

        return parts;
    }
}
