namespace ed_min_launcher_gui;

/// <summary>
/// Finds the Elite Dangerous install folder. Stub: only the default Steam path, as in v0.1.
/// Step 6 adds the Steam libraries, Epic and Frontier.
/// </summary>
internal static class GameDirDetector
{
    public const string LauncherExe = "MinEdLauncher.exe";

    /// <summary>The game folder, or null if none was found.</summary>
    public static string? Detect()
    {
        string steamDefault = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Steam", "steamapps", "common", "Elite Dangerous");

        return Directory.Exists(steamDefault) ? steamDefault : null;
    }
}
