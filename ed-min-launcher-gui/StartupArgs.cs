namespace ed_min_launcher_gui;

/// <summary>
/// The GUI's own command-line arguments (v0.7): <c>--data-dir &lt;folder&gt;</c>, <c>--secondary</c> and (v0.8.1)
/// <c>--setup</c>, any case, in any order. Everything else (for example Steam's <c>%command%</c> arguments) is ignored.
/// </summary>
/// <param name="DataDir">The full path given with <c>--data-dir</c>, or null for the default folder.</param>
/// <param name="Secondary">A secondary window: launches only, writes nothing (docs/decisions/v0.7.md).</param>
/// <param name="Error">Why the <c>--data-dir</c> value isn't a valid path; the GUI doesn't start then.</param>
internal sealed record StartupArgs(string? DataDir, bool Secondary, string? Error)
{
    public const string DataDirOption = "--data-dir";
    public const string SecondaryOption = "--secondary";
    public const string SetupOption = "--setup";

    /// <summary>v0.8.1: show the first-start setup on this start, even with existing settings. Ignored in a secondary window.</summary>
    public bool Setup { get; init; }

    public static StartupArgs Parse(IReadOnlyList<string> args)
    {
        bool secondary = args.Any(a => a.Equals(SecondaryOption, StringComparison.OrdinalIgnoreCase));
        bool setup = args.Any(a => a.Equals(SetupOption, StringComparison.OrdinalIgnoreCase));

        // The first --data-dir with a value wins. An option right after it is not its value.
        for (int i = 0; i < args.Count - 1; i++)
        {
            string value = args[i + 1].Trim();
            if (!args[i].Equals(DataDirOption, StringComparison.OrdinalIgnoreCase) || value.Length == 0 || value.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                return new StartupArgs(Path.GetFullPath(value), secondary, null) { Setup = setup };
            }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return new StartupArgs(null, secondary, DataDirOption + " \"" + value + "\" isn't a valid folder: " + e.Message) { Setup = setup };
            }
        }

        return new StartupArgs(null, secondary, null) { Setup = setup };
    }
}
