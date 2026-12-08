using System.Collections;

namespace ed_min_launcher_gui;

/// <summary>Whether the GUI was started by Steam as Elite Dangerous (see docs/launcher.md, "Steam login").</summary>
internal static class SteamLaunch
{
    public const string EliteDangerousAppId = "359320";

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
                && (name.Equals("SteamAppId", StringComparison.OrdinalIgnoreCase) || name.Equals("SteamGameId", StringComparison.OrdinalIgnoreCase))
                && entry.Value is string value
                && value.Trim() == EliteDangerousAppId)
            {
                return true;
            }
        }

        return false;
    }
}
