using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

/// <summary>One entry of <c>known-apps.json</c> (v0.9): a companion app the launcher can find and pre-fill.</summary>
internal sealed record KnownApp
{
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    [JsonPropertyName("name")] public string Name { get; init; } = "";
    /// <summary>Where the exe may be, in order; with the tokens of <see cref="KnownApps.Expand"/>. The first that exists wins.</summary>
    [JsonPropertyName("paths")] public IReadOnlyList<string> Paths { get; init; } = [];
    [JsonPropertyName("args")] public string Args { get; init; } = "";
    [JsonPropertyName("mode")] public string Mode { get; init; } = CompanionApp.ParallelMode;
    [JsonPropertyName("defaultOn")] public bool DefaultOn { get; init; }
    [JsonPropertyName("killOnQuit")] public bool KillOnQuit { get; init; } = true;
}

/// <summary>The file's root.</summary>
internal sealed record KnownAppsFile
{
    [JsonPropertyName("version")] public int Version { get; init; }
    [JsonPropertyName("apps")] public IReadOnlyList<KnownApp?>? Apps { get; init; }
}

/// <summary>A known app found on this machine.</summary>
internal sealed record DetectedApp(KnownApp App, string Path)
{
    /// <summary>The companion app to add (the store assigns the id).</summary>
    public CompanionApp ToCompanion() => new()
    {
        Name = App.Name,
        Path = Path,
        Args = App.Args,
        Mode = App.Mode,
        DefaultOn = App.DefaultOn,
        KillOnQuit = App.KillOnQuit,
    };
}

/// <summary>The folders the path tokens stand for. Empty strings and lists mean "not on this machine".</summary>
internal sealed record KnownAppFolders(string LocalAppData, string AppData, string ProgramFiles, string ProgramFilesX86, IReadOnlyList<string> SteamLibraries)
{
    /// <summary>This machine's folders. Reads the registry for the Steam libraries.</summary>
    public static KnownAppFolders Real() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        GameDirDetector.SteamLibraryRoots());
}

/// <summary>The loaded list: the valid apps, and what was wrong with the file (null when nothing was).</summary>
internal sealed record KnownAppsList(IReadOnlyList<KnownApp> Apps, string? Problem);

/// <summary>
/// Companion apps the launcher knows, from <c>known-apps.json</c> next to the exe (v0.9). The setup and the Companion
/// apps tab offer the ones installed. Read-only: nothing here writes, and a missing or broken file only means no apps.
/// </summary>
internal static class KnownApps
{
    public const string FileName = "known-apps.json";

    /// <summary>The newest file format this build reads.</summary>
    public const int FormatVersion = 1;

    private static readonly Lazy<KnownAppsList> Shipped = new(() => Load(Path.Combine(AppContext.BaseDirectory, FileName)));

    /// <summary>The list shipped next to the exe, read once per run.</summary>
    public static KnownAppsList Real => Shipped.Value;

    /// <summary>The shipped apps found on this machine.</summary>
    public static IReadOnlyList<DetectedApp> DetectReal() => Detect(Real.Apps, KnownAppFolders.Real(), File.Exists);

    /// <summary>Reads the list. Never throws: a missing, unreadable or broken file gives no apps and a problem text.</summary>
    public static KnownAppsList Load(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            return new([], FileName + " is missing, so no companion apps are found automatically.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new([], FileName + " couldn't be read: " + ex.Message);
        }

        return Parse(text);
    }

    /// <summary>Parses the file's text. Entries without an id, a name or a path are skipped and named in the problem.</summary>
    public static KnownAppsList Parse(string text)
    {
        KnownAppsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<KnownAppsFile>(text, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            return new([], FileName + " is broken: " + ex.Message);
        }

        if (file == null)
        {
            return new([], FileName + " is empty.");
        }

        if (file.Version > FormatVersion)
        {
            return new([], FileName + " is made for a newer launcher (format " + file.Version + ").");
        }

        var apps = new List<KnownApp>();
        var skipped = new List<string>();
        int index = 0;
        foreach (KnownApp? app in file.Apps ?? [])
        {
            index++;
            // JSON nulls arrive as nulls despite the non-nullable types: treat them as missing, never dereference them.
            IReadOnlyList<string?>? paths = app?.Paths;
            if (app == null || string.IsNullOrWhiteSpace(app.Id) || string.IsNullOrWhiteSpace(app.Name) || paths == null || paths.All(string.IsNullOrWhiteSpace))
            {
                skipped.Add(app != null && !string.IsNullOrWhiteSpace(app.Id) ? app.Id : "#" + index);
            }
            else
            {
                apps.Add(app with
                {
                    Paths = [.. paths.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!)],
                    Args = app.Args ?? "",
                    Mode = app.Mode ?? CompanionApp.ParallelMode,
                });
            }
        }

        string? problem = skipped.Count == 0 ? null : FileName + ": skipped entries without an id, name or path: " + string.Join(", ", skipped) + ".";
        return new(apps, problem);
    }

    /// <summary>
    /// The full paths a pattern stands for. Tokens (case-insensitive): <c>{localAppData}</c>, <c>{appData}</c>,
    /// <c>{programFiles}</c>, <c>{programFilesX86}</c>, and <c>{steamLibraries}</c> (each Steam library's
    /// <c>steamapps\common</c>, one path per library). A pattern with a token whose folder is unknown, an unknown
    /// token, or a result that isn't a full path gives nothing.
    /// </summary>
    public static IReadOnlyList<string> Expand(string pattern, KnownAppFolders folders)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return [];
        }

        IEnumerable<string> bases = [pattern];
        const string steam = "{steamLibraries}";
        if (pattern.Contains(steam, StringComparison.OrdinalIgnoreCase))
        {
            bases = folders.SteamLibraries
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => pattern.Replace(steam, Path.Combine(l, "steamapps", "common"), StringComparison.OrdinalIgnoreCase));
        }

        var result = new List<string>();
        foreach (string candidate in bases)
        {
            string? path = Replace(candidate, "{localAppData}", folders.LocalAppData);
            path = Replace(path, "{appData}", folders.AppData);
            path = Replace(path, "{programFilesX86}", folders.ProgramFilesX86);
            path = Replace(path, "{programFiles}", folders.ProgramFiles);
            if (path == null || path.Contains('{') || path.Contains('}') || !IsFullPath(path))
            {
                continue;
            }

            result.Add(Path.GetFullPath(path));
        }

        return result;
    }

    /// <summary>Each app with the first of its paths that <paramref name="exists"/>; apps found nowhere are left out.</summary>
    public static IReadOnlyList<DetectedApp> Detect(IReadOnlyList<KnownApp> apps, KnownAppFolders folders, Func<string, bool> exists)
    {
        var found = new List<DetectedApp>();
        foreach (KnownApp app in apps)
        {
            string? path = app.Paths.SelectMany(p => Expand(p, folders)).FirstOrDefault(p => SafeExists(exists, p));
            if (path != null)
            {
                found.Add(new DetectedApp(app, path));
            }
        }

        return found;
    }

    /// <summary>The detected apps not yet in <paramref name="companions"/> (same exe path).</summary>
    public static IReadOnlyList<DetectedApp> NotAdded(IReadOnlyList<DetectedApp> detected, IEnumerable<CompanionApp> companions) =>
        detected.Where(d => !companions.Any(c => ed_min_launcher_gui.Paths.Same(c.Path, d.Path))).ToList();

    private static string? Replace(string? path, string token, string folder)
    {
        if (path == null || !path.Contains(token, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        return string.IsNullOrWhiteSpace(folder) ? null : path.Replace(token, folder.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFullPath(string path)
    {
        try
        {
            return Path.IsPathFullyQualified(path) && path.IndexOfAny(Path.GetInvalidPathChars()) < 0;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool SafeExists(Func<string, bool> exists, string path)
    {
        try
        {
            return exists(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
