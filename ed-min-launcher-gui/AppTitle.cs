namespace ed_min_launcher_gui;

/// <summary>
/// The name users see (v0.8.2: "Cobra Launcher") and the main window's title. Internal names (data folders, mutex,
/// namespace) stay "ed-min-launcher-gui", see <see cref="AppFolders"/>.
/// </summary>
internal static class AppTitle
{
    /// <summary>The short name for captions and messages.</summary>
    public const string Name = "Cobra Launcher";

    /// <summary>The main window's title without tags. No version: that is on Configuration → General and in the console.</summary>
    public const string Window = Name + " – Elite Dangerous";

    /// <summary>The main window's title, with " [Secondary]" and, for a dev data folder, " [DEV: &lt;folder&gt;]".</summary>
    public static string For(bool secondary, string? devFolder) =>
        Window + (secondary ? " [Secondary]" : "") + (devFolder is null ? "" : " [DEV: " + devFolder + "]");

    /// <summary>"Cobra Launcher v0.8.2", or just the name when <paramref name="version"/> is empty.</summary>
    public static string WithVersion(string version) => version.Length == 0 ? Name : Name + " " + version;
}
