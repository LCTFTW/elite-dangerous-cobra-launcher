using Velopack;
using Velopack.Sources;

namespace ed_min_launcher_gui;

/// <summary>
/// Whether this copy was installed by <c>Setup.exe</c> (Velopack, v0.9) or runs from a zip, and the paths that depend on
/// it. An installed copy runs from <c>%LOCALAPPDATA%\CobraLauncher\current\</c>: updates replace what's inside, the path
/// stays. The shortcuts start Velopack's stub <c>%LOCALAPPDATA%\CobraLauncher\Cobra Launcher.exe</c>, which starts it.
/// </summary>
internal static class AppInstall
{
    /// <summary>Velopack's package id: the install folder's name. Never a folder the settings live in (uninstall removes it).</summary>
    public const string PackId = "CobraLauncher";

    public const string ExeName = "cobra-launcher.exe";

    /// <summary>Where updates come from: the public repo's published (not draft, not pre-release) releases.</summary>
    public const string RepoUrl = "https://github.com/LCTFTW/elite-dangerous-cobra-launcher";

    private static readonly Lazy<UpdateManager> Manager = new(() => new UpdateManager(new GithubSource(RepoUrl, null, false)));

    /// <summary>The update manager for the public repo. Its check and download throw when <see cref="IsInstalled"/> is false.</summary>
    public static UpdateManager Updates => Manager.Value;

    /// <summary>True when Setup.exe installed this copy; false for the zips and dev builds.</summary>
    public static bool IsInstalled => Manager.Value.IsInstalled;

    /// <summary>
    /// The path the Steam launch option and the setup show: this exe. Installed, that's
    /// <c>%LOCALAPPDATA%\CobraLauncher\current\cobra-launcher.exe</c>, which keeps its path across updates (v0.9.2). Not
    /// Velopack's stub: it's named after the title (<c>Cobra Launcher.exe</c>), and it exits as soon as it has started
    /// this exe, so Steam would think the game stopped.
    /// </summary>
    public static string? LaunchPath() => Environment.ProcessPath;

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
