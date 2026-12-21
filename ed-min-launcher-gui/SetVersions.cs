using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

/// <summary>Why a version of a set was kept.</summary>
internal enum SetVersionKind
{
    /// <summary>The copy from before a launch in which the game changed the set (since v0.4; no <c>version.json</c>).</summary>
    ChangedInGame,
    /// <summary>Saved by the user with Save version; never pruned.</summary>
    Manual,
    /// <summary>The set's files just before a restore, so the restore can be undone.</summary>
    BeforeRestore,
    /// <summary>
    /// <c>version.json</c> is there but couldn't be read (v0.13.2), or has a kind this version doesn't know. It may be one
    /// the user saved, so it's never pruned.
    /// </summary>
    Unknown,
}

/// <summary>One kept copy of a set: <c>backups\bindings\&lt;set&gt;\&lt;yyyyMMdd-HHmmss&gt;</c>.</summary>
internal sealed record SetVersion(string Folder, DateTime When, SetVersionKind Kind, string Note);

/// <summary>
/// The versions of a set (v0.12.2, <c>docs/decisions/v0.12.2.md</c>): the copies <see cref="OptionsSwap"/> keeps when
/// the game changes a set, copies saved by hand, and copies made before a restore. No UI, so the Bindings tab's pane
/// (and v0.13's for graphics) stays thin. User actions throw <see cref="IOException"/> with a message for the user.
/// </summary>
internal sealed class SetVersions(OptionsSwap swap)
{
    public const string InfoFile = "version.json";
    public const int MaxNoteLength = 80;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public OptionsSwap Swap { get; } = swap;

    /// <summary><c>backups\bindings\&lt;set&gt;</c>.</summary>
    public string Folder(string set) => Path.Combine(Swap.BackupsFolder, set);

    /// <summary>
    /// The set's versions, newest first. Folders whose name isn't a timestamp are skipped, and so is the snapshot of
    /// a launch that is still running (it only becomes a version if the game changes the set).
    /// </summary>
    public IReadOnlyList<SetVersion> List(string set) => list(Swap, set);

    /// <summary>True if the version's compared files (<c>*.binds</c>, <c>*.start</c>) are the set's, byte for byte.</summary>
    public bool SameAsSet(string set, SetVersion version)
    {
        string setFolder = Swap.SetFolder(set);
        return Directory.Exists(setFolder) && Directory.Exists(version.Folder)
            && OptionsSwap.SameFiles(setFolder, version.Folder, Swap.Kind.ComparedPatterns);
    }

    /// <summary>Copies the set as a version saved by hand, with an optional note (trimmed, at most <see cref="MaxNoteLength"/>).</summary>
    public SetVersion Save(string set, string note) => Swap.Locked(() =>
    {
        // The game may be writing the set's files right now.
        if (string.Equals(Swap.LinkedSet(), set, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Set {set} is in use for a launch right now. Save a version after the game has closed.");
        }

        string setFolder = Swap.SetFolder(set);
        if (!Directory.Exists(setFolder))
        {
            throw new IOException($"Set {set} doesn't exist (looked in {setFolder}).");
        }

        string trimmed = note.Trim();
        if (trimmed.Length > MaxNoteLength)
        {
            trimmed = trimmed[..MaxNoteLength];
        }

        string target = newFolder(set);
        try
        {
            OptionsSwap.CopyFolder(setFolder, target, skip: []);
            WriteInfo(target, SetVersionKind.Manual, trimmed);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            OptionsSwap.TryDeleteFolder(target);
            throw new IOException($"Couldn't save a version of set {set}: {e.Message}", e);
        }

        return Read(target)!;
    });

    /// <summary>
    /// Puts the version's <c>*.binds</c> and <c>*.start</c> back into the set, after keeping the set's current files as
    /// a "Before restore" version. Compared files the version doesn't have are removed; other files stay. Refused
    /// while the set is linked in for a launch. Returns the "Before restore" version, or <paramref name="version"/>
    /// itself when it already matches the set (then nothing is copied).
    /// </summary>
    public SetVersion Restore(string set, SetVersion version) => Swap.Locked(() =>
    {
        if (string.Equals(Swap.LinkedSet(), set, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Set {set} is in use for a launch right now. Restore it after the game has closed.");
        }

        string setFolder = Swap.SetFolder(set);
        if (!Directory.Exists(setFolder))
        {
            throw new IOException($"Set {set} doesn't exist (looked in {setFolder}).");
        }

        if (!IsVersionOf(set, version.Folder) || !Directory.Exists(version.Folder))
        {
            throw new IOException($"The version of {Describe(version.When)} is gone (looked in {version.Folder}).");
        }

        Dictionary<string, string> wanted = OptionsSwap.MatchingFiles(version.Folder, Swap.Kind.ComparedPatterns);
        if (wanted.Count == 0)
        {
            throw new IOException($"The version of {Describe(version.When)} has no {Swap.Kind.FolderName.ToLowerInvariant()} files, so restoring it would empty the set. Nothing was changed.");
        }

        // Already the set's files: a "Before restore" copy would only be a duplicate.
        if (OptionsSwap.SameFiles(setFolder, version.Folder, Swap.Kind.ComparedPatterns))
        {
            return version;
        }

        string safety = newFolder(set);
        try
        {
            OptionsSwap.CopyFolder(setFolder, safety, skip: []);
            WriteInfo(safety, SetVersionKind.BeforeRestore, "");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            OptionsSwap.TryDeleteFolder(safety);
            throw new IOException($"Couldn't keep set {set}'s current files first, so nothing was changed: {e.Message}", e);
        }

        try
        {
            foreach ((string relative, string path) in OptionsSwap.MatchingFiles(setFolder, Swap.Kind.ComparedPatterns))
            {
                if (!wanted.ContainsKey(relative))
                {
                    File.Delete(path);
                }
            }

            foreach ((string relative, string path) in wanted)
            {
                string target = Path.Combine(setFolder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(path, target, overwrite: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Restoring set {set} failed halfway: {e.Message} Its files from before are in {safety}.", e);
        }

        try
        {
            // Never the version just restored, even when the safety copy pushes it past the limit.
            Prune(Swap, set, keep: version.Folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The set is restored; failing to tidy old versions must not look like a failed restore.
            Swap.Warn?.Invoke($"Could not delete old versions of set {set}: {e.Message}");
        }

        return Read(safety)!;
    });

    /// <summary>Deletes a version. Only folders in the set's versions folder, never a running launch's snapshot.</summary>
    public void Delete(string set, SetVersion version) => Swap.Locked(() =>
    {
        if (!IsVersionOf(set, version.Folder) || IsRunningSnapshot(Swap, version.Folder))
        {
            throw new IOException($"{version.Folder} isn't a version of set {set} that can be deleted.");
        }

        if (Directory.Exists(version.Folder))
        {
            Directory.Delete(version.Folder, recursive: true);
        }

        return true;
    });

    /// <summary>
    /// Keeps the <see cref="OptionsSwap.KeptBackups"/> newest automatic versions of the set (changed in game, before
    /// restore) and deletes older ones. Versions saved by hand, ones whose kind couldn't be read, a running launch's
    /// snapshot and <paramref name="keep"/> are never deleted.
    /// </summary>
    public static void Prune(OptionsSwap swap, string set, string? keep = null)
    {
        foreach (SetVersion old in list(swap, set).Where(v => (v.Kind is SetVersionKind.ChangedInGame or SetVersionKind.BeforeRestore) && !SamePath(keep, v.Folder)).Skip(OptionsSwap.KeptBackups))
        {
            Directory.Delete(old.Folder, recursive: true);
        }
    }

    /// <summary>"2026-12-19 22:27", for lists and messages.</summary>
    public static string Describe(DateTime when) => when.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Reads a version folder's name and <c>version.json</c>; null if the name isn't a timestamp.</summary>
    internal static SetVersion? Read(string folder)
    {
        string name = OptionsSwap.GregorianStamp(Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)));
        // UniqueFolder adds "-2", "-3" to a name already taken in the same second.
        string stamp = name.Length > OptionsSwap.StampFormat.Length && name[OptionsSwap.StampFormat.Length] == '-'
            && name[(OptionsSwap.StampFormat.Length + 1)..].All(char.IsAsciiDigit)
            ? name[..OptionsSwap.StampFormat.Length]
            : name;
        if (!DateTime.TryParseExact(stamp, OptionsSwap.StampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime when))
        {
            return null;
        }

        SetVersionKind kind = SetVersionKind.ChangedInGame;
        string note = "";
        try
        {
            string file = Path.Combine(folder, InfoFile);
            if (File.Exists(file))
            {
                VersionInfo? info = JsonSerializer.Deserialize<VersionInfo>(File.ReadAllText(file));
                kind = info?.Kind switch
                {
                    "manual" => SetVersionKind.Manual,
                    "beforeRestore" => SetVersionKind.BeforeRestore,
                    _ => SetVersionKind.Unknown,
                };
                note = kind == SetVersionKind.Manual ? (info?.Note ?? "").Trim() : "";
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Held by a virus scanner for a moment, or broken: not "changed in game", which would let it be pruned.
            kind = SetVersionKind.Unknown;
        }

        return new SetVersion(folder, when, kind, note);
    }

    private static IReadOnlyList<SetVersion> list(OptionsSwap swap, string set)
    {
        string folder = Path.Combine(swap.BackupsFolder, set);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        string? running = swap.ReadState()?.Snapshot;
        return [.. Directory.GetDirectories(folder)
            .Where(d => !SamePath(running, d))
            .OrderByDescending(d => OptionsSwap.GregorianStamp(Path.GetFileName(d)), StringComparer.Ordinal)
            .Select(Read)
            .OfType<SetVersion>()];
    }

    private string newFolder(string set) =>
        OptionsSwap.UniqueFolder(Path.Combine(Folder(set), Swap.Now().ToString(OptionsSwap.StampFormat, CultureInfo.InvariantCulture)));

    private bool IsVersionOf(string set, string folder) =>
        Paths.IsUnder(folder, Folder(set))
        && string.Equals(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder))),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder(set))), StringComparison.OrdinalIgnoreCase);

    private static bool IsRunningSnapshot(OptionsSwap swap, string folder) => SamePath(swap.ReadState()?.Snapshot, folder);

    private static bool SamePath(string? a, string b) =>
        !string.IsNullOrEmpty(a)
        && string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private static void WriteInfo(string folder, SetVersionKind kind, string note)
    {
        var info = new VersionInfo
        {
            Kind = kind == SetVersionKind.Manual ? "manual" : "beforeRestore",
            Note = note,
        };
        File.WriteAllText(Path.Combine(folder, InfoFile), JsonSerializer.Serialize(info, JsonOptions));
    }

    /// <summary><c>version.json</c> in a version's folder.</summary>
    private sealed record VersionInfo
    {
        [JsonPropertyName("kind")] public string Kind { get; init; } = "";
        [JsonPropertyName("note")] public string? Note { get; init; }
    }
}
