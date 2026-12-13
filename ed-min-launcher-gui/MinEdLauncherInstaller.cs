using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ed_min_launcher_gui;

/// <summary>A min-ed-launcher release that has a Windows x64 zip.</summary>
internal sealed record MinEdRelease(Version Version, string Tag, string ZipUrl)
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
    /// Set this per GUI release to a line the GUI has been tested with.
    /// </summary>
    public const string? CompatibleVersion = null;

    public const string ExeName = GameDirDetector.LauncherExe;

    private const string ReleasesUrl = "https://api.github.com/repos/rfvgyhn/min-ed-launcher/releases?per_page=100";

    private static readonly HttpClient Client = CreateClient();

    /// <summary>The zip download fails when no data arrives for this long.</summary>
    private static readonly TimeSpan DownloadIdleTimeout = TimeSpan.FromSeconds(30);

    private static HttpClient CreateClient()
    {
        // No overall timeout: the zip download can take a while. The release list uses its own token timeout.
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("elite-dangerous-advanced-launcher", AppVersion.Current.TrimStart('v') is { Length: > 0 } v ? v : "dev"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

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
        response.EnsureSuccessStatusCode();
        string json = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);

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

            string? zipUrl = null;
            if (item.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
            {
                zipUrl = assets.EnumerateArray()
                    .Where(a => GetString(a, "name").EndsWith("_win-x64.zip", StringComparison.OrdinalIgnoreCase))
                    .Select(a => GetString(a, "browser_download_url"))
                    .FirstOrDefault(u => u.Length > 0);
            }

            if (zipUrl is not null)
            {
                releases.Add(new MinEdRelease(version, tag, zipUrl));
            }
        }

        return releases.OrderByDescending(r => r.Version).ToList();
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
    /// Downloads the release zip into a temp folder, extracts MinEdLauncher.exe and copies it into
    /// <paramref name="gameDir"/> (overwriting; the caller confirms first). Cleans up the temp folder.
    /// Returns the installed path. Throws on network, zip or file errors.
    /// </summary>
    public static async Task<string> InstallAsync(MinEdRelease release, string gameDir, IProgress<string> progress, CancellationToken cancellationToken)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), AppFolders.ReleaseName + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            string zipPath = Path.Combine(tempDir, "min-ed-launcher.zip");
            progress.Report("Downloading " + release.Tag + "...");

            // The client has no overall timeout (the zip can be slow); give up instead when no data
            // arrives for DownloadIdleTimeout. The timer restarts after every chunk.
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            idle.CancelAfter(DownloadIdleTimeout);
            try
            {
                using HttpResponseMessage response = await Client.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead, idle.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;

                await using Stream source = await response.Content.ReadAsStreamAsync(idle.Token).ConfigureAwait(false);
                await using FileStream target = File.Create(zipPath);

                var buffer = new byte[81920];
                long done = 0;
                long nextReport = 1024 * 1024;
                int read;
                while ((read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false)) > 0)
                {
                    idle.CancelAfter(DownloadIdleTimeout);
                    await target.WriteAsync(buffer.AsMemory(0, read), idle.Token).ConfigureAwait(false);
                    done += read;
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

            progress.Report("Extracting " + ExeName + "...");
            string extracted = Path.Combine(tempDir, ExeName);
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                ZipArchiveEntry entry = archive.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidDataException(ExeName + " was not found in " + release.Tag + "'s zip.");
                entry.ExtractToFile(extracted, overwrite: true);
            }

            string destination = Path.Combine(gameDir, ExeName);
            File.Copy(extracted, destination, overwrite: true);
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

    private static bool GetBool(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    private static string GetString(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object
        && obj.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
}
