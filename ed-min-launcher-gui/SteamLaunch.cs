using System.Collections;

namespace ed_min_launcher_gui;

/// <summary>Whether the GUI was started by Steam as Elite Dangerous (see docs/launcher.md, "Steam login").</summary>
internal static class SteamLaunch
{
    public const string EliteDangerousAppId = "359320";

    /// <summary>The variables Steam sets on what it starts, which min-ed-launcher reads for its Steam login.</summary>
    public static readonly string[] Variables = ["SteamAppId", "SteamGameId"];

    /// <summary>
    /// True when <c>SteamAppId</c> or <c>SteamGameId</c> is Elite Dangerous' app id. Steam sets these on whatever
    /// the game's launch options run, and min-ed-launcher inherits them for its Steam login.
    /// </summary>
    /// <remarks>Names are compared case-insensitively, as Windows does.</remarks>
    public static bool IsStartedBySteam(IDictionary environment)
    {
        foreach (DictionaryEntry entry in environment)
        {
            if (entry.Key is string name
                && IsVariable(name)
                && entry.Value is string value
                && value.Trim() == EliteDangerousAppId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Removes the Steam variables (any casing) from a child's environment, so what it starts never logs in
    /// through Steam: companion apps, and secondary windows (docs/decisions/v0.8.md).
    /// </summary>
    public static void RemoveVariables(IDictionary<string, string?> environment)
    {
        foreach (string key in environment.Keys.Where(IsVariable).ToList())
        {
            environment.Remove(key);
        }
    }

    private static bool IsVariable(string name) => Variables.Contains(name, StringComparer.OrdinalIgnoreCase);
}
