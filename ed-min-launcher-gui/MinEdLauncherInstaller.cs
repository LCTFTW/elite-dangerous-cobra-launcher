using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace ed_min_launcher_gui;

/// <summary>
/// A min-ed-launcher release that has a Windows x64 zip. <paramref name="Sha256"/> is the zip's SHA-256 from GitHub's
/// <c>digest</c> field (null when GitHub gives none); <paramref name="Size"/> its size in bytes (null when unknown).
/// </summary>
internal sealed record MinEdRelease(Version Version, string Tag, string ZipUrl, byte[]? Sha256 = null, long? Size = null)
{
    /// <summary>The tag without the leading "v", e.g. "0.12.2".</summary>
    public string VersionText => Tag.TrimStart('v', 'V');
}

/// <summary>Lists min-ed-launcher releases on GitHub and installs MinEdLauncher.exe into the game folder.</summary>
internal static class MinEdLauncherInstaller
{
    /// <summary>
    /// Which releases count as compatible with this GUI version. null = every release (newest wins);
    /// a version prefix like "0.12" = the newest 0.12.x; a full version like "0.12.2" = exactly that one.
    /// Set this per GUI release to a line the GUI has been tested with (v0.9: the owner runs v0.14.0).
    /// </summary>
    public const string? CompatibleVersion = "0.14";

    public const string ExeName = GameDirDetector.LauncherExe;

    /// <summary>The executable setting, or <see cref="ExeName"/> while it's empty. Relative to the game folder, or a full path.</summary>
    public static string ExeNameIn(AppConfig config) =>
        config.MinEdLauncherExecutable.Length > 0 ? config.MinEdLauncherExecutable : ExeName;

    /// <summary>Downloads are only taken from min-ed-launcher's own release assets (v0.9).</summary>
    public const string AllowedDownloadPrefix = "https://github.com/rfvgyhn/min-ed-launcher/releases/download/";

    /// <summary>The download limit when GitHub gives no size.</summary>
    public const long DefaultDownloadLimit = 200L * 1024 * 1024;

    /// <summary>The slack over GitHub's size before a download counts as too big.</summary>
    public const long DownloadSlack = 1024 * 1024;

    private const string ReleasesUrl = "https://api.github.com/repos/rfvgyhn/min-ed-launcher/releases?per_page=100";

    // No overall timeout: the zip download can take a while. The release list uses its own token timeout.
    private static HttpClient Client => GitHubHttp.Client;

    /// <summary>The zip download fails when no data arrives for this long.</summary>
    private static readonly TimeSpan DownloadIdleTimeout = TimeSpan.FromSeconds(30);

    // Read through a field so the checks below don't trip "expression is always constant" warnings.
    private static readonly string? Compatible = CompatibleVersion;

    public static bool IsCompatible(MinEdRelease release) =>
        Compatible is null
        || release.VersionText.Equals(Compatible, StringComparison.OrdinalIgnoreCase)
        || release.VersionText.StartsWith(Compatible + ".", StringComparison.OrdinalIgnoreCase);

    /// <summary>The newest compatible release, or null.</summary>
    public static MinEdRelease? DefaultRelease(IReadOnlyList<MinEdRelease> releases) =>
        releases.FirstOrDefault(IsCompatible);

    /// <summary>Published, non-pre-release releases with a win-x64 zip, newest first. Throws on network or format errors.</summary>
    public static async Task<IReadOnlyList<MinEdRelease>> GetReleasesAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        using HttpResponseMessage response = await Client.GetAsync(ReleasesUrl, timeout.Token).ConfigureAwait(false);
        ThrowIfFailed(response);
        string json = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        return ParseReleases(json);
    }

    /// <summary>
    /// Throws for an unsuccessful GitHub response, with a readable message when GitHub's rate limit is used up.
    /// Also used by the update check.
    /// </summary>
    public static void ThrowIfFailed(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? message = RateLimitMessage(response.StatusCode, Header(response, "x-ratelimit-remaining"), Header(response, "x-ratelimit-reset"));
        if (message != null)
        {
            throw new HttpRequestException(message, null, response.StatusCode);
        }

        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// The message for a response that hit GitHub's rate limit (403 or 429 with no requests left), else null.
    /// <paramref name="reset"/> is GitHub's <c>x-ratelimit-reset</c> (Unix seconds); the time shows in local time.
    /// </summary>
    public static string? RateLimitMessage(HttpStatusCode status, string? remaining, string? reset)
    {
        if (status is not (HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) || remaining?.Trim() != "0")
        {
            return null;
        }

        string when = long.TryParse(reset, NumberStyles.Integer, CultureInfo.InvariantCulture, out long seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)
            : "an hour";
        return "GitHub's rate limit for this PC is used up; try again after " + when + ".";
    }

    /// <summary>The releases in GitHub's release-list JSON: published, not pre-release, with an allowed win-x64 zip; newest first.</summary>
    public static IReadOnlyList<MinEdRelease> ParseReleases(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        var releases = new List<MinEdRelease>();

        foreach (JsonElement item in doc.RootElement.EnumerateArray())
        {
            if (GetBool(item, "draft") || GetBool(item, "prerelease"))
            {
                continue;
            }

            string tag = GetString(item, "tag_name");
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out Version? version))
            {
                continue;
            }

            if (!item.TryGetProperty("assets", out JsonElement assets) || assets.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            JsonElement? zip = assets.EnumerateArray()
                .Where(a => GetString(a, "name").EndsWith("_win-x64.zip", StringComparison.OrdinalIgnoreCase))
                .Select(a => (JsonElement?)a)
                .FirstOrDefault();
            if (zip is not { } asset)
            {
                continue;
            }

            string url = GetString(asset, "browser_download_url");
            if (!IsAllowedDownloadUrl(url))
            {
                continue;
            }

            long? size = asset.TryGetProperty("size", out JsonElement s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out long n) && n > 0 ? n : null;
            releases.Add(new MinEdRelease(version, tag, url, ParseSha256Digest(GetString(asset, "digest")), size));
        }

        return releases.OrderByDescending(r => r.Version).ToList();
    }

    /// <summary>True for an https URL under <see cref="AllowedDownloadPrefix"/> (case-sensitive, as GitHub's paths are).</summary>
    public static bool IsAllowedDownloadUrl(string? url) =>
        url != null
        && url.StartsWith(AllowedDownloadPrefix, StringComparison.Ordinal)
        && url.Length > AllowedDownloadPrefix.Length
        && !url.Contains("..", StringComparison.Ordinal)
        && Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>The hash in GitHub's <c>digest</c> field (<c>sha256:&lt;64 hex&gt;</c>), or null for anything else.</summary>
    public static byte[]? ParseSha256Digest(string? digest)
    {
        const string prefix = "sha256:";
        if (digest == null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string hex = digest[prefix.Length..].Trim();
        if (hex.Length != 64)
        {
            return null;
        }

        try
        {
            return Convert.FromHexString(hex);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>The most bytes a download of <paramref name="size"/> may have before it's stopped.</summary>
    public static long DownloadLimit(long? size) => size is > 0 ? size.Value + DownloadSlack : DefaultDownloadLimit;

    /// <summary>True if <paramref name="path"/>'s SHA-256 equals <paramref name="expected"/>.</summary>
    public static bool HashMatches(string path, byte[] expected)
    {
        using FileStream stream = File.OpenRead(path);
        byte[] actual = SHA256.HashData(stream);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    /// <summary>The installed launcher's version (from its file version info), or null if it isn't there.</summary>
    public static string? InstalledVersion(string exePath)
    {
        if (!File.Exists(exePath))
        {
            return null;
        }

        FileVersionInfo info = FileVersionInfo.GetVersionInfo(exePath);
        string? text = string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion : info.ProductVersion;
        if (string.IsNullOrWhiteSpace(text))
        {
            return "unknown version";
        }

        // ProductVersion can carry build metadata ("0.12.2+abc123").
        int plus = text.IndexOf('+');
        return plus > 0 ? text[..plus] : text;
    }

    /// <summary>
    /// Downloads the release zip into a temp folder, checks its size and (when GitHub gave one) its SHA-256, extracts
    /// MinEdLauncher.exe and puts it into <paramref name="gameDir"/> (overwriting; the caller confirms first) through
    /// <see cref="PlaceExe"/>. Cleans up the temp folder. Returns the installed path. Throws on network, check, zip or
    /// file errors.
    /// </summary>
    public static Task<string> InstallAsync(MinEdRelease release, string gameDir, IProgress<string> progress, CancellationToken cancellationToken) =>
        InstallAsync(Client, release, gameDir, progress, cancellationToken);

    /// <summary>As above with the given <paramref name="client"/>, for tests.</summary>
    internal static async Task<string> InstallAsync(
        HttpClient client, MinEdRelease release, string gameDir, IProgress<string> progress, CancellationToken cancellationToken)
    {
        if (!IsAllowedDownloadUrl(release.ZipUrl))
        {
            throw new InvalidDataException("Not a min-ed-launcher release download: " + release.ZipUrl);
        }

        string tempDir = Path.Combine(Path.GetTempPath(), AppFolders.ReleaseName + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            string zipPath = Path.Combine(tempDir, "min-ed-launcher.zip");
            progress.Report("Downloading " + release.Tag + "...");
            long limit = DownloadLimit(release.Size);

            // The client has no overall timeout (the zip can be slow); give up instead when no data
            // arrives for DownloadIdleTimeout. The timer restarts after every chunk.
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            idle.CancelAfter(DownloadIdleTimeout);
            try
            {
                using HttpResponseMessage response = await client.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead, idle.Token).ConfigureAwait(false);
                ThrowIfFailed(response);
                long? total = response.Content.Headers.ContentLength;
                if (total > limit)
                {
                    throw new InvalidDataException(TooBig(release, limit));
                }

                await using Stream source = await response.Content.ReadAsStreamAsync(idle.Token).ConfigureAwait(false);
                await using FileStream target = File.Create(zipPath);

                var buffer = new byte[81920];
                long done = 0;
                long nextReport = 1024 * 1024;
                int read;
                while ((read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false)) > 0)
                {
                    idle.CancelAfter(DownloadIdleTimeout);
                    done += read;
                    if (done > limit)
                    {
                        throw new InvalidDataException(TooBig(release, limit));
                    }

                    await target.WriteAsync(buffer.AsMemory(0, read), idle.Token).ConfigureAwait(false);
                    if (done >= nextReport)
                    {
                        progress.Report(total is > 0
                            ? $"  {done / 1024 / 1024} of {total.Value / 1024 / 1024} MB"
                            : $"  {done / 1024 / 1024} MB");
                        nextReport += 1024 * 1024;
                    }
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("The download stalled: no data for " + DownloadIdleTimeout.TotalSeconds + " seconds.");
            }

            if (release.Sha256 is { } expected)
            {
                if (!HashMatches(zipPath, expected))
                {
                    throw new InvalidDataException("The download doesn't match the checksum GitHub gave for " + release.Tag + ". Nothing was installed.");
                }

                progress.Report("Checksum matches GitHub's.");
            }
            else
            {
                progress.Report("GitHub gave no checksum for " + release.Tag + ", so the download wasn't checked.");
            }

            progress.Report("Extracting " + ExeName + "...");
            string extracted = Path.Combine(tempDir, ExeName);
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                ZipArchiveEntry entry = archive.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidDataException(ExeName + " was not found in " + release.Tag + "'s zip.");
                entry.ExtractToFile(extracted, overwrite: true);
            }

            string destination = PlaceExe(extracted, gameDir);
            progress.Report("Installed " + release.Tag + " to " + destination);
            return destination;
        }
        finally
        {
            try
            {
                Directory.Delete(tempDir, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Leftovers in %TEMP% are harmless.
            }
        }
    }

    /// <summary>
    /// Copies <paramref name="extracted"/> to <c>MinEdLauncher.exe.new</c> in <paramref name="gameDir"/>, then moves
    /// it over <c>MinEdLauncher.exe</c>, so a failed copy never leaves a half-written launcher. The <c>.new</c> file is
    /// deleted on failure. Returns the launcher's path.
    /// </summary>
    public static string PlaceExe(string extracted, string gameDir)
    {
        string destination = Path.Combine(gameDir, ExeName);
        string temp = destination + ".new";
        try
        {
            File.Copy(extracted, temp, overwrite: true);
            File.Move(temp, destination, overwrite: true);
            return destination;
        }
        catch
        {
            try
            {
                File.Delete(temp);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The original error matters more.
            }

            throw;
        }
    }

    private static string TooBig(MinEdRelease release, long limit) =>
        release.Tag + "'s download is bigger than expected (over " + (limit / 1024 / 1024) + " MB). Nothing was installed.";

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out IEnumerable<string>? values) ? values.FirstOrDefault() : null;

    private static bool GetBool(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    private static string GetString(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object
        && obj.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
}
