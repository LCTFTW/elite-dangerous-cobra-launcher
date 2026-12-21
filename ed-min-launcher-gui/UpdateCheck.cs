using System.Globalization;
using System.Text.Json;
using Velopack;

namespace ed_min_launcher_gui;

/// <summary>A newer Cobra Launcher: its version and, for a zip build, the release page to open.</summary>
internal sealed record LauncherUpdate(string Version, string? PageUrl, UpdateInfo? Installed);

/// <summary>
/// What one check found. Each part is null when there's nothing newer; an error replaces a part that failed.
/// <paramref name="Current"/> is this build's version and <paramref name="LauncherLatest"/> the newest published one
/// it was compared with (null: none published yet, or the check failed). <paramref name="MinEdLatest"/> is the newest
/// compatible min-ed-launcher release, compared with <paramref name="MinEdInstalled"/>.
/// </summary>
internal sealed record UpdateResult(LauncherUpdate? Launcher, string? LauncherError, MinEdRelease? MinEd, string? MinEdInstalled, string? MinEdError,
    string? Current = null, string? LauncherLatest = null, MinEdRelease? MinEdLatest = null)
{
    /// <summary>True when the Cobra Launcher check worked (it moves <c>lastUpdateCheck</c>).</summary>
    public bool LauncherChecked => LauncherError == null;
}

/// <summary>
/// The update checks (v0.9): Cobra Launcher (GitHub's latest release of the public repo; Velopack fetches the package when installed)
/// and min-ed-launcher (the newest compatible release against the installed one). The rules are pure and tested; the
/// network parts are thin.
/// </summary>
internal static class UpdateCheck
{
    /// <summary>How often the start-up check runs.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    private static readonly TimeSpan VelopackCheckTimeout = TimeSpan.FromSeconds(30);

    private const string LatestUrl = "https://api.github.com/repos/LCTFTW/elite-dangerous-cobra-launcher/releases/latest";

    /// <summary>True when the last successful check is missing, at least <see cref="Interval"/> old, or in the future (a changed clock).</summary>
    public static bool IsDue(DateTimeOffset? lastCheck, DateTimeOffset now) =>
        lastCheck is not { } last || now - last >= Interval || last > now + TimeSpan.FromMinutes(5);

    /// <summary>
    /// A version as (major, minor, patch, pre-release): "0.9", "v0.9.1", "0.9.1-rc1", "0.9.1+abc" (build metadata is
    /// ignored). Null for anything else, including an empty string (dev builds).
    /// </summary>
    public static (int Major, int Minor, int Patch, string Pre)? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string s = text.Trim().TrimStart('v', 'V');
        int plus = s.IndexOf('+');
        if (plus >= 0)
        {
            s = s[..plus];
        }

        string pre = "";
        int dash = s.IndexOf('-');
        if (dash >= 0)
        {
            pre = s[(dash + 1)..];
            s = s[..dash];
            if (pre.Length == 0)
            {
                return null;
            }
        }

        string[] parts = s.Split('.');
        if (parts.Length is < 2 or > 3)
        {
            return null;
        }

        var numbers = new int[3];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return null;
            }
        }

        return (numbers[0], numbers[1], numbers[2], pre);
    }

    /// <summary>
    /// True if <paramref name="candidate"/> is a newer version than <paramref name="current"/>. A pre-release is older
    /// than the same version without one; two pre-releases compare as text. False when either can't be read.
    /// </summary>
    public static bool IsNewer(string? current, string? candidate)
    {
        if (Parse(current) is not { } a || Parse(candidate) is not { } b)
        {
            return false;
        }

        int byNumber = (b.Major, b.Minor, b.Patch).CompareTo((a.Major, a.Minor, a.Patch));
        if (byNumber != 0)
        {
            return byNumber > 0;
        }

        if (a.Pre.Length == 0 || b.Pre.Length == 0)
        {
            return a.Pre.Length > 0 && b.Pre.Length == 0;
        }

        return string.CompareOrdinal(b.Pre, a.Pre) > 0;
    }

    /// <summary>GitHub's <c>releases/latest</c> answer: the tag and the release page. Throws <see cref="JsonException"/> on a bad answer.</summary>
    public static (string Tag, string PageUrl) ParseLatestRelease(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;
        string tag = root.TryGetProperty("tag_name", out JsonElement t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "" : "";
        string url = root.TryGetProperty("html_url", out JsonElement u) && u.ValueKind == JsonValueKind.String ? u.GetString() ?? "" : "";
        if (tag.Length == 0 || !url.StartsWith(AppInstall.RepoUrl + "/releases/", StringComparison.OrdinalIgnoreCase))
        {
            throw new JsonException("GitHub's answer has no release tag or page.");
        }

        return (tag, url);
    }

    /// <summary>
    /// The newest compatible min-ed-launcher release if it's newer than <paramref name="installed"/> (its file version),
    /// else null. Null too when it isn't installed or its version can't be read (the setup and Install cover that).
    /// </summary>
    public static MinEdRelease? NewerMinEd(string? installed, IReadOnlyList<MinEdRelease> releases)
    {
        if (ReadVersion(installed) is not { } have || MinEdLauncherInstaller.DefaultRelease(releases) is not { } best)
        {
            return null;
        }

        return Normalize(best.Version) > Normalize(have) ? best : null;
    }

    /// <summary>An installed min-ed-launcher's version text as a <see cref="Version"/>, or null when it isn't one ("unknown version").</summary>
    private static Version? ReadVersion(string? installed) =>
        installed != null && Version.TryParse(installed.Trim().TrimStart('v', 'V'), out Version? v) ? v : null;

    /// <summary>The console lines for what a check found (none when there's nothing to say and the check wasn't asked for).</summary>
    public static IReadOnlyList<string> Messages(UpdateResult result, bool installed, bool manual)
    {
        var lines = new List<string>();
        if (result.Launcher is { } l)
        {
            lines.Add(AppTitle.Name + " " + l.Version + " is available (you have " + Plain(result.Current) + "): Configuration → General → "
                + (installed ? "Update." : "Open download page."));
        }
        else if (result.LauncherError is { } le)
        {
            lines.Add("Couldn't check for " + AppTitle.Name + " updates: " + le);
        }
        else if (manual)
        {
            lines.Add(AppTitle.Name + " is up to date (" + Compared(result.Current, result.LauncherLatest) + ").");
        }

        if (result.MinEd is { } m)
        {
            lines.Add("min-ed-launcher " + m.VersionText + " is available (you have " + Plain(result.MinEdInstalled)
                + "): Configuration → General → Install selected version.");
        }
        else if (result.MinEdError is { } me)
        {
            lines.Add("Couldn't check for min-ed-launcher updates: " + me);
        }
        else if (manual && result.MinEdInstalled != null)
        {
            lines.Add(ReadVersion(result.MinEdInstalled) == null
                ? "min-ed-launcher's version (" + result.MinEdInstalled + ") couldn't be read, so it wasn't compared with the releases."
                : "min-ed-launcher is up to date (" + Compared(result.MinEdInstalled, result.MinEdLatest?.VersionText) + ").");
        }

        return lines;
    }

    /// <summary>"you have 0.9.0, newest release 0.9.0" (or "no release published yet" when there is none).</summary>
    public static string Compared(string? current, string? latest) =>
        "you have " + Plain(current) + ", " + (latest == null ? "no release published yet" : "newest release " + Plain(latest));

    /// <summary>A version without its "v" prefix, or "an unknown version" (a dev build has none).</summary>
    public static string Plain(string? version) =>
        string.IsNullOrWhiteSpace(version) ? "an unknown version" : version.Trim().TrimStart('v', 'V');

    /// <summary>
    /// Runs both checks. Never throws for network or format errors: they end up in the result. <paramref name="minEdExe"/>
    /// is the configured MinEdLauncher.exe (null or missing: no min-ed-launcher check).
    /// </summary>
    public static async Task<UpdateResult> RunAsync(string? minEdExe, CancellationToken cancellationToken)
    {
        LauncherUpdate? launcher = null;
        string? launcherError = null;
        string? latest = null;
        string current = CurrentVersion();
        try
        {
            (launcher, latest) = await CheckLauncherAsync(current, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) // A background check: any failure (network, GitHub, Velopack) is one console line, never a crash.
        {
            launcherError = ex is TimeoutException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
                ? "GitHub didn't answer in time." : ex.Message;
        }

        MinEdRelease? minEd = null;
        MinEdRelease? minEdLatest = null;
        string? minEdError = null;
        string? installed = minEdExe == null ? null : MinEdLauncherInstaller.InstalledVersion(minEdExe);
        if (installed != null)
        {
            try
            {
                IReadOnlyList<MinEdRelease> releases = await MinEdLauncherInstaller.GetReleasesAsync(cancellationToken).ConfigureAwait(false);
                minEdLatest = MinEdLauncherInstaller.DefaultRelease(releases);
                minEd = NewerMinEd(installed, releases);
            }
            catch (Exception ex) // As above.
            {
                minEdError = ex is OperationCanceledException && !cancellationToken.IsCancellationRequested ? "GitHub didn't answer in time." : ex.Message;
            }
        }

        return new UpdateResult(launcher, launcherError, minEd, installed, minEdError, current, latest, minEdLatest);
    }

    /// <summary>This build's version: Velopack's when installed (it may carry a pre-release suffix), else the assembly's.</summary>
    private static string CurrentVersion()
    {
        try
        {
            if (AppInstall.IsInstalled && AppInstall.Updates.CurrentVersion is { } v)
            {
                return v.ToString();
            }
        }
        catch (Exception) // Velopack's locator failing only costs the nicer version text.
        {
        }

        return AppVersion.Current;
    }

    /// <summary>
    /// GitHub's latest published release, compared with <paramref name="current"/>. When it's newer and this copy is
    /// installed, Velopack is asked for the update package. Returns the update (or null) and the latest version (null
    /// when nothing is published yet).
    /// </summary>
    private static async Task<(LauncherUpdate? Update, string? Latest)> CheckLauncherAsync(string current, CancellationToken cancellationToken)
    {
        string tag;
        string page;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            using HttpResponseMessage response = await GitHubHttp.Client.GetAsync(LatestUrl, timeout.Token).ConfigureAwait(false);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return (null, null); // No published release yet.
            }

            MinEdLauncherInstaller.ThrowIfFailed(response);
            (tag, page) = ParseLatestRelease(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false));
        }

        string latest = tag.TrimStart('v', 'V');
        if (!IsNewer(current, tag))
        {
            return (null, latest);
        }

        if (!AppInstall.IsInstalled)
        {
            return (new LauncherUpdate(latest, page, null), latest);
        }

        // Velopack's check takes no token: give up on it after a while (it's left to finish on its own).
        UpdateInfo? info = await AppInstall.Updates.CheckForUpdatesAsync().WaitAsync(VelopackCheckTimeout, cancellationToken).ConfigureAwait(false);
        if (info == null || info.IsDowngrade)
        {
            throw new InvalidOperationException("GitHub lists " + latest + ", but its update package isn't there yet. Try again later.");
        }

        return (new LauncherUpdate(info.TargetFullRelease.Version.ToString(), null, info), latest);
    }

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
}
