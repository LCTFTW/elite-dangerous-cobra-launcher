namespace ed_min_launcher_gui;

/// <summary>Builds the min-ed-launcher argument list for a profile (see docs/launcher.md, "Invocation").</summary>
internal static class LaunchArgs
{
    /// <summary>The arguments, or null if the profile's CMDR is missing.</summary>
    public static List<string>? Build(AppConfig config, Profile profile, Cmdr? cmdr)
    {
        if (cmdr == null)
        {
            return null;
        }

        var args = new List<string> { "/autorun", "/autoquit", "/frontier", cmdr.Alias };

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
