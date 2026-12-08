namespace ed_min_launcher_gui;

/// <summary>Builds the min-ed-launcher argument list for a profile (see docs/launcher.md, "Invocation").</summary>
internal static class LaunchArgs
{
    /// <summary>True when this launch logs in through Steam (<c>/steam</c>) rather than the CMDR's Frontier alias.</summary>
    public static bool UsesSteamLogin(Profile profile, bool startedBySteam) =>
        (profile.SteamCompatible || profile.SteamAccount) && startedBySteam;

    /// <summary>
    /// The arguments, or null if a Frontier login is needed and the profile's CMDR is missing, or the profile uses
    /// the Steam account and the GUI wasn't started by Steam. A Steam login (see <see cref="UsesSteamLogin"/>)
    /// doesn't need the CMDR.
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
        else if (cmdr == null || profile.SteamAccount)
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
