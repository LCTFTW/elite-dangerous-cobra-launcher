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
    /// <summary>Where Windows' uninstall entry says it is (v0.9.1); checked before <see cref="Paths"/>. Optional.</summary>
    [JsonPropertyName("uninstall")] public KnownAppUninstall? Uninstall { get; init; }
    /// <summary>
    /// For an app that starts through a launcher which exits (v0.14): the exe that keeps running, relative to the launcher's
    /// folder. See <see cref="KnownApps.ProgramExe"/>. Optional.
    /// </summary>
    [JsonPropertyName("program")] public string? Program { get; init; }
}

/// <summary>
/// An app's uninstall entry (v0.9.1): <see cref="Name"/> is the entry's display name, or its start before a space
/// (<c>EDDiscovery</c> matches "EDDiscovery 19.1.2", not "EDDiscoveryX"); <see cref="Exe"/> is the exe inside the install
/// folder, maybe in a subfolder.
/// </summary>
internal sealed record KnownAppUninstall
{
    [JsonPropertyName("name")] public string Name { get; init; } = "";
    [JsonPropertyName("exe")] public string Exe { get; init; } = "";
}

/// <summary>One program in Windows' uninstall list: its display name, install folder and icon (both may be missing or junk).</summary>
internal sealed record UninstallEntry(string DisplayName, string? InstallLocation, string? DisplayIcon);

/// <summary>The file's root.</summary>
internal sealed record KnownAppsFile
{
    [JsonPropertyName("version")] public int Version { get; init; }
    [JsonPropertyName("apps")] public IReadOnlyList<KnownApp?>? Apps { get; init; }
}

/// <summary>
/// A known app found on this machine. <paramref name="Candidates"/>: every path it may have here, found or not (v0.9.1),
/// so a companion app added from another of them counts as this app; <paramref name="Path"/> alone when not given.
/// </summary>
internal sealed record DetectedApp(KnownApp App, string Path, IReadOnlyList<string>? Candidates = null)
{
    /// <summary>The paths that make a companion app this app.</summary>
    public IReadOnlyList<string> AllPaths => Candidates is { Count: > 0 } c ? [Path, .. c] : [Path];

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
    /// <summary>The Windows drive's root, <c>C:\</c> (v0.9.1); empty when unknown.</summary>
    public string SystemDrive { get; init; } = "";

    /// <summary>This machine's folders. Reads the registry for the Steam libraries.</summary>
    public static KnownAppFolders Real() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        GameDirDetector.SteamLibraryRoots())
    {
        SystemDrive = RealSystemDrive(),
    };

    private static string RealSystemDrive()
    {
        string? drive = Environment.GetEnvironmentVariable("SystemDrive");
        if (string.IsNullOrWhiteSpace(drive))
        {
            drive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        }

        return string.IsNullOrWhiteSpace(drive) ? "" : drive.TrimEnd('\\', '/') + "\\";
    }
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

    /// <summary>Windows' uninstall entries, read once per run: detection runs on the UI thread at every list refresh.</summary>
    private static readonly Lazy<IReadOnlyList<UninstallEntry>> RealEntries = new(UninstallEntries.Real);

    /// <summary>The list shipped next to the exe, read once per run.</summary>
    public static KnownAppsList Real => Shipped.Value;

    /// <summary>The shipped apps found on this machine. Reads the registry (uninstall entries) only if an app needs it.</summary>
    public static IReadOnlyList<DetectedApp> DetectReal()
    {
        IReadOnlyList<KnownApp> apps = Real.Apps;
        IReadOnlyList<UninstallEntry> entries = apps.Any(a => a.Uninstall != null) ? RealEntries.Value : [];
        return Detect(apps, KnownAppFolders.Real(), entries, File.Exists);
    }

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

    /// <summary>
    /// Parses the file's text. Entries without an id, a name, or a path or uninstall rule are skipped and named in the
    /// problem. An uninstall rule without a name or exe is dropped (the app keeps its paths).
    /// </summary>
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
            IReadOnlyList<string?> paths = app?.Paths ?? [];
            KnownAppUninstall? uninstall = app?.Uninstall is { } u && !string.IsNullOrWhiteSpace(u.Name) && !string.IsNullOrWhiteSpace(u.Exe)
                ? u with { Name = u.Name.Trim(), Exe = u.Exe.Trim() }
                : null;
            if (app == null || string.IsNullOrWhiteSpace(app.Id) || string.IsNullOrWhiteSpace(app.Name) || (paths.All(string.IsNullOrWhiteSpace) && uninstall == null))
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
                    Uninstall = uninstall,
                });
            }
        }

        string? problem = skipped.Count == 0 ? null : FileName + ": skipped entries without an id, name or path: " + string.Join(", ", skipped) + ".";
        return new(apps, problem);
    }

    /// <summary>
    /// The full paths a pattern stands for. Tokens (case-insensitive): <c>{localAppData}</c>, <c>{appData}</c>,
    /// <c>{programFiles}</c>, <c>{programFilesX86}</c>, <c>{systemDrive}</c> (v0.9.1), and <c>{steamLibraries}</c> (each Steam library's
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
            path = Replace(path, "{systemDrive}", folders.SystemDrive);
            if (path == null || path.Contains('{') || path.Contains('}') || !IsFullPath(path))
            {
                continue;
            }

            result.Add(Path.GetFullPath(path));
        }

        return result;
    }

    /// <summary>Each app with the first of its paths that <paramref name="exists"/>; apps found nowhere are left out.</summary>
    public static IReadOnlyList<DetectedApp> Detect(IReadOnlyList<KnownApp> apps, KnownAppFolders folders, Func<string, bool> exists) =>
        Detect(apps, folders, [], exists);

    /// <summary>
    /// Each app with the first of its candidates (<see cref="Candidates"/>: uninstall entries, then paths) that
    /// <paramref name="exists"/>; apps found nowhere are left out.
    /// </summary>
    public static IReadOnlyList<DetectedApp> Detect(IReadOnlyList<KnownApp> apps, KnownAppFolders folders, IReadOnlyList<UninstallEntry> entries, Func<string, bool> exists)
    {
        var found = new List<DetectedApp>();
        foreach (KnownApp app in apps)
        {
            IReadOnlyList<string> candidates = Candidates(app, folders, entries);
            string? path = candidates.FirstOrDefault(p => SafeExists(exists, p));
            if (path != null)
            {
                found.Add(new DetectedApp(app, path, candidates));
            }
        }

        return found;
    }

    /// <summary>Where the app may be, in order: the install folders of its matching uninstall entries, then its expanded paths, then the programs those launchers start. No duplicates.</summary>
    public static IReadOnlyList<string> Candidates(KnownApp app, KnownAppFolders folders, IReadOnlyList<UninstallEntry> entries)
    {
        var result = new List<string>();
        if (app.Uninstall is { } rule)
        {
            foreach (UninstallEntry entry in entries.Where(e => NameMatches(e.DisplayName, rule.Name)))
            {
                if (InstallFolder(entry) is string folder && ExeIn(folder, rule.Exe) is string exe)
                {
                    result.Add(exe);
                }
            }
        }

        result.AddRange(app.Paths.SelectMany(p => Expand(p, folders)));
        // Last, so the launcher is preferred: someone may have added the program itself, in any of these folders (v0.14).
        result.AddRange(result.Select(p => ProgramExe(p, [app])).OfType<string>().ToList());
        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// The exe that runs as the app when <paramref name="path"/> is a known app's launcher, which starts it and exits
    /// (<see cref="KnownApp.Program"/>, v0.14); null for any other path. By file name, so any install folder works.
    /// </summary>
    public static string? ProgramExe(string path, IEnumerable<KnownApp> apps)
    {
        if (ed_min_launcher_gui.Paths.TryFull(path) is not string full || Path.GetDirectoryName(full) is not string folder)
        {
            return null;
        }

        string file = Path.GetFileName(full);
        foreach (KnownApp app in apps)
        {
            if (string.IsNullOrWhiteSpace(app.Program) || sameFile(app.Program))
            {
                continue;
            }

            if (app.Paths.Any(sameFile) || (app.Uninstall is { } rule && sameFile(rule.Exe)))
            {
                return ExeIn(folder, app.Program.Trim());
            }
        }

        return null;

        bool sameFile(string other) => string.Equals(Path.GetFileName(other.Trim()), file, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The display name is the rule's name, or starts with it and a space ("EDDiscovery 19.1.2"). Case-insensitive.</summary>
    public static bool NameMatches(string? displayName, string ruleName)
    {
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(ruleName))
        {
            return false;
        }

        string name = displayName.Trim();
        string rule = ruleName.Trim();
        return name.Equals(rule, StringComparison.OrdinalIgnoreCase)
            || (name.Length > rule.Length && name.StartsWith(rule, StringComparison.OrdinalIgnoreCase) && name[rule.Length] == ' ');
    }

    /// <summary>
    /// The entry's install folder: <c>InstallLocation</c> when it's a full path, else the folder of <c>DisplayIcon</c>
    /// (without its <c>,0</c> icon index). Quotes are trimmed. Null when neither gives a full local path: network
    /// paths (<c>\\server\share</c>) are skipped, as checking them can hang the UI thread.
    /// </summary>
    public static string? InstallFolder(UninstallEntry entry)
    {
        string location = Unquote(entry.InstallLocation);
        if (location.Length > 0 && IsLocalFullPath(location))
        {
            return location;
        }

        string icon = Unquote(entry.DisplayIcon);
        int comma = icon.LastIndexOf(',');
        if (comma > 0 && int.TryParse(icon[(comma + 1)..].Trim(), out _))
        {
            icon = Unquote(icon[..comma]);
        }

        if (icon.Length == 0 || !IsLocalFullPath(icon))
        {
            return null;
        }

        try
        {
            return Path.GetDirectoryName(icon) is { Length: > 0 } folder ? folder : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The detected apps not yet in <paramref name="companions"/>: no companion app has any of their paths.</summary>
    public static IReadOnlyList<DetectedApp> NotAdded(IReadOnlyList<DetectedApp> detected, IEnumerable<CompanionApp> companions) =>
        detected.Where(d => !companions.Any(c => d.AllPaths.Any(p => ed_min_launcher_gui.Paths.Same(c.Path, p)))).ToList();

    private static bool IsLocalFullPath(string path) => !path.StartsWith(@"\\", StringComparison.Ordinal) && !path.StartsWith("//", StringComparison.Ordinal) && IsFullPath(path);

    private static string Unquote(string? text) => (text ?? "").Trim().Trim('"').Trim();

    /// <summary>The exe under the folder, as a full path; null when it isn't one or leaves the folder.</summary>
    private static string? ExeIn(string folder, string exe)
    {
        try
        {
            if (Path.IsPathRooted(exe))
            {
                return null;
            }

            string root = Path.GetFullPath(folder).TrimEnd('\\', '/') + "\\";
            string path = Path.GetFullPath(Path.Combine(root, exe));
            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase) && IsFullPath(path) ? path : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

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
