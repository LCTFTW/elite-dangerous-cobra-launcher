namespace ed_min_launcher_gui;

/// <summary>
/// The launcher's folder names in one place (v0.8). Every method has a version taking <c>localAppData</c> (tests) and
/// one using the real <c>%LOCALAPPDATA%</c>. The names never change: settings, sets and the window lock depend on them.
/// </summary>
internal static class AppFolders
{
    /// <summary>The Release build's folder name; also the prefix of the mutex and the installer's temp folders.</summary>
    public const string ReleaseName = "ed-min-launcher-gui";

    /// <summary>Debug builds keep their settings, sets and logs here, away from the real ones (owner decision, v0.2).</summary>
    public const string DevName = ReleaseName + "-dev";

    public const string MinEdLauncherName = "min-ed-launcher";

    public const string LogsName = "launcher_gui_logs";

#if DEBUG
    /// <summary>This build's folder name.</summary>
    public const string OursName = DevName;
#else
    /// <summary>This build's folder name.</summary>
    public const string OursName = ReleaseName;
#endif

    /// <summary>%LOCALAPPDATA%\ed-min-launcher-gui: the Release build's folder (settings from v0.8 on, sets, backups).</summary>
    public static string Release(string localAppData) => Path.Combine(localAppData, ReleaseName);

    public static string Release() => Release(LocalAppData());

    /// <summary>This build's folder: <see cref="Release(string)"/>, or <c>ed-min-launcher-gui-dev</c> in Debug builds.</summary>
    public static string Ours(string localAppData) => Path.Combine(localAppData, OursName);

    public static string Ours() => Ours(LocalAppData());

    /// <summary>
    /// %LOCALAPPDATA%\min-ed-launcher: min-ed-launcher's own folder (its settings and stored logins). The GUI's
    /// settings lived here up to v0.7. Never write there.
    /// </summary>
    public static string MinEdLauncher(string localAppData) => Path.Combine(localAppData, MinEdLauncherName);

    public static string MinEdLauncher() => MinEdLauncher(LocalAppData());

    /// <summary>The log folder when the exe's own folder can't be written: <c>launcher_gui_logs</c> in <see cref="Ours(string)"/>.</summary>
    public static string LogsFallback(string localAppData) => Path.Combine(Ours(localAppData), LogsName);

    public static string LogsFallback() => LogsFallback(LocalAppData());

    private static string LocalAppData() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
}
