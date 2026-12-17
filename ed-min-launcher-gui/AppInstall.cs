using Velopack;
using Velopack.Sources;

namespace ed_min_launcher_gui;

/// <summary>
/// Whether this copy was installed by <c>Setup.exe</c> (Velopack, v0.9) or runs from a zip, and the paths that depend on
/// it. An installed copy runs from <c>%LOCALAPPDATA%\CobraLauncher\current\</c>, which every update replaces; the stub
/// <c>%LOCALAPPDATA%\CobraLauncher\cobra-launcher.exe</c> starts it and keeps its path across updates.
/// </summary>
internal static class AppInstall
{
    /// <summary>Velopack's package id: the install folder's name. Never a folder the settings live in (uninstall removes it).</summary>
    public const string PackId = "CobraLauncher";

    public const string ExeName = "cobra-launcher.exe";

    /// <summary>Where updates come from: the public repo's published (not draft, not pre-release) releases.</summary>
    public const string RepoUrl = "https://github.com/LCTFTW/elite-dangerous-cobra-launcher";

    /// <summary>The folder Velopack runs an installed copy from, under the install folder.</summary>
    public const string CurrentFolderName = "current";

    private static readonly Lazy<UpdateManager> Manager = new(() => new UpdateManager(new GithubSource(RepoUrl, null, false)));

    /// <summary>The update manager for the public repo. Its check and download throw when <see cref="IsInstalled"/> is false.</summary>
    public static UpdateManager Updates => Manager.Value;

    /// <summary>True when Setup.exe installed this copy; false for the zips and dev builds.</summary>
    public static bool IsInstalled => Manager.Value.IsInstalled;

    /// <summary>The stub's path for an installed copy, else null.</summary>
    public static string? StubPath() => StubPath(AppContext.BaseDirectory, IsInstalled);

    /// <summary>
    /// <c>..\cobra-launcher.exe</c> next to the <c>current</c> folder <paramref name="baseDirectory"/> is, for an installed
    /// copy; null for a zip, or when the folder isn't called <c>current</c> (then the layout isn't Velopack's).
    /// </summary>
    public static string? StubPath(string baseDirectory, bool installed)
    {
        if (!installed || string.IsNullOrWhiteSpace(baseDirectory))
        {
            return null;
        }

        string current = Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory));
        if (!Path.GetFileName(current).Equals(CurrentFolderName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? root = Path.GetDirectoryName(current);
        return root == null ? null : Path.Combine(root, ExeName);
    }

    /// <summary>The path shortcuts and the Steam launch option should use: the stub when installed, else this exe.</summary>
    public static string? LaunchPath() => LaunchPath(StubPath(), Environment.ProcessPath);

    public static string? LaunchPath(string? stubPath, string? processPath) => stubPath ?? processPath;

    /// <summary>
    /// The arguments to restart with after an update: the ones this copy started with (a <c>--data-dir</c> stays), without
    /// <c>--setup</c>, which shouldn't run again.
    /// </summary>
    public static string[] RestartArgs(IEnumerable<string> startArgs) =>
        [.. startArgs.Where(a => !a.Equals(StartupArgs.SetupOption, StringComparison.OrdinalIgnoreCase))];

    /// <summary>
    /// The folders the console log may go to: an installed copy skips its exe folder (an update would wipe it) and logs to
    /// the settings folder's <c>launcher_gui_logs</c>; a zip tries next to the exe first (v0.4).
    /// </summary>
    public static IReadOnlyList<string> LogFolders(bool installed, string baseDirectory, string fallback) =>
        installed ? [fallback] : [Path.Combine(baseDirectory, AppFolders.LogsName), fallback];
}
