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
    /// Removes every variable Steam sets (any casing) from a child's environment, so what it starts never logs in
    /// through Steam and isn't taken for the game by Steam: companion apps, and secondary windows
    /// (docs/decisions/v0.8.md). That's <see cref="Variables"/> and the rest of Steam's: every name starting with
    /// <c>Steam</c> (<c>SteamOverlayGameId</c>, <c>SteamClientLaunch</c>, <c>SteamEnv</c>, ...) and Steam's Vulkan overlay
    /// layer switches (<c>ENABLE_VK_LAYER_VALVE_...</c>). Without them, Steam can put its overlay on a companion app
    /// (Odyssey Materials Helper, v0.8 testing).
    /// </summary>
    public static void RemoveVariables(IDictionary<string, string?> environment)
    {
        foreach (string key in environment.Keys.Where(IsSteamSet).ToList())
        {
            environment.Remove(key);
        }
    }

    /// <summary>
    /// True when <paramref name="gameDir"/> is in a Steam library: its path has a <c>steamapps</c> folder followed by
    /// <c>common</c> (any case, either slash). Only the path is checked, nothing on disk.
    /// </summary>
    public static bool IsSteamInstall(string gameDir)
    {
        string[] parts = gameDir.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (parts[i].Equals("steamapps", StringComparison.OrdinalIgnoreCase)
                && parts[i + 1].Equals("common", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The text for Elite Dangerous' Launch Options in Steam that starts this GUI instead of the game's launcher:
    /// <c>"&lt;exePath&gt;" %command%</c>. Steam replaces <c>%command%</c> with its own command line, which the GUI ignores.
    /// </summary>
    public static string LaunchOption(string exePath) => "\"" + exePath + "\" %command%";

    private static bool IsVariable(string name) => Variables.Contains(name, StringComparer.OrdinalIgnoreCase);

    private static bool IsSteamSet(string name) =>
        name.StartsWith("Steam", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("ENABLE_VK_LAYER_VALVE_", StringComparison.OrdinalIgnoreCase);
}
