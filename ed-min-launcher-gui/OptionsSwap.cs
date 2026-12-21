using System.Diagnostics;
using System.Globalization;
using System.IO.Enumeration;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

/// <summary>
/// One kind of game options folder the GUI can switch per profile: bindings or graphics. A class, not a record: the
/// pattern arrays would make record equality compare by reference. Compare kinds by <see cref="OurName"/>.
/// </summary>
internal sealed class OptionsKind
{
    private OptionsKind(string folderName, string ourName, string[] comparedPatterns, string[] skippedOnSave)
    {
        FolderName = folderName;
        OurName = ourName;
        ComparedPatterns = comparedPatterns;
        SkippedOnSave = skippedOnSave;
    }

    /// <summary>The game's folder under <c>Options</c>, e.g. <c>Bindings</c>.</summary>
    public string FolderName { get; }

    /// <summary>Our folder name for its sets and backups, e.g. <c>bindings</c>.</summary>
    public string OurName { get; }

    /// <summary>Files that count as a change when the game rewrote them.</summary>
    public string[] ComparedPatterns { get; }

    /// <summary>Files left out when the game's folder is saved as a new set.</summary>
    public string[] SkippedOnSave { get; }

    /// <summary>The game writes <c>*.backup</c> files and <c>BindingLoadingErrors.log</c> on every start; those aren't changes.</summary>
    public static readonly OptionsKind Bindings = new("Bindings", "bindings", ["*.binds", "*.start"], ["*.backup", "*.log"]);

    /// <summary>
    /// <c>Settings.xml</c>, <c>DisplaySettings.xml</c> (resolution, monitor, VR or flat), <c>GraphicsConfigurationOverride.xml</c>
    /// and similar. All of them are part of a set, so a VR profile and a flat one can each keep their own.
    /// </summary>
    public static readonly OptionsKind Graphics = new("Graphics", "graphics", ["*.xml", "*.fxcfg", "*.start"], ["*.backup", "*.log"]);
}

/// <summary>What the game's options folder looks like right now. Always read from the disk.</summary>
internal enum OptionsState
{
    /// <summary>A real folder and no saved original: a set can be linked in.</summary>
    Normal,
    /// <summary>A junction into our sets, with the game's own folder saved next to it.</summary>
    Swapped,
    /// <summary>No folder, but a saved original: a restore was interrupted between its two steps.</summary>
    HalfRestored,
    /// <summary>A junction into our sets, but the saved original is gone.</summary>
    OriginalMissing,
    /// <summary>A real folder and a saved original both exist. The user has to pick one.</summary>
    Conflict,
    /// <summary>A link elsewhere, a file, or something else the GUI didn't make.</summary>
    Foreign,
    /// <summary>Neither exists (the game never ran on this Windows account).</summary>
    Missing,
}

/// <summary>
/// Links a named set in place of the game's options folder for one launch and puts the game's own folder back
/// afterwards. See "Keybinds design" in <c>docs/plan.md</c>. Every method reports to <c>log</c> and catches its own
/// IO errors: nothing here may fail a launch. Thread-safe: changes run under one lock.
/// </summary>
internal sealed class OptionsSwap
{
    public const string OriginalSuffix = ".edgui-original";
    public const string GameProcessName = "EliteDangerous64";
    public const int KeptBackups = 10;

    /// <summary>Backup and version folder names: local time to the second.</summary>
    internal const string StampFormat = "yyyyMMdd-HHmmss";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly object gate = new();
    private readonly string ourFolder;
    private readonly Func<bool> isGameRunning;
    private readonly Func<DateTime> now;

    /// <summary>Raised by every swap; a restore that waited for the game only runs if no newer swap happened.</summary>
    private int generation;

    /// <param name="optionsFolder">The game's <c>Options</c> folder (<see cref="DefaultOptionsFolder"/>).</param>
    /// <param name="ourFolder">The GUI's own folder for sets, backups and the state file (<see cref="AppFolders.Ours()"/>).</param>
    /// <param name="isGameRunning">Whether any Elite game runs (<see cref="IsEliteRunning"/>; tests fake it).</param>
    /// <param name="now">Local time for backup names; tests fix it.</param>
    /// <summary>Told about problems that don't fail the operation (such as old backups that couldn't be deleted).</summary>
    public Action<string>? Warn { get; init; }

    public OptionsSwap(OptionsKind kind, string optionsFolder, string ourFolder, Func<bool> isGameRunning, Func<DateTime>? now = null)
    {
        Kind = kind;
        this.ourFolder = ourFolder;
        this.isGameRunning = isGameRunning;
        this.now = now ?? (() => DateTime.Now);
        GameFolder = Path.Combine(optionsFolder, kind.FolderName);
        OriginalFolder = GameFolder + OriginalSuffix;
        SetsFolder = Path.Combine(ourFolder, kind.OurName);
        BackupsFolder = Path.Combine(ourFolder, "backups", kind.OurName);
        StateFile = Path.Combine(ourFolder, "swap_state_" + kind.OurName + ".json");
    }

    public OptionsKind Kind { get; }
    /// <summary>The game's folder, e.g. <c>Options\Bindings</c>. A junction while swapped.</summary>
    public string GameFolder { get; }
    /// <summary>Where the game's own folder waits while a set is linked in.</summary>
    public string OriginalFolder { get; }
    /// <summary>Our sets: one folder per set.</summary>
    public string SetsFolder { get; }
    /// <summary><c>backups\bindings\&lt;set&gt;\&lt;time&gt;</c>: earlier versions of sets the game changed.</summary>
    public string BackupsFolder { get; }
    /// <summary>Written while a set is linked in: which set, and where its snapshot is.</summary>
    public string StateFile { get; }

    public string SetFolder(string set) => Path.Combine(SetsFolder, set);

    /// <summary>Local time, for backup and version names (tests fix it).</summary>
    internal DateTime Now() => this.now();

    /// <summary><c>backups\game-bindings\&lt;time&gt;</c>: the game's own folder as it was before a set was loaded into it.</summary>
    public string GameBackupsFolder => Path.Combine(this.ourFolder, "backups", "game-" + Kind.OurName);

    /// <summary>
    /// <c>backups\deleted-bindings\&lt;set&gt; &lt;time&gt;</c> (v0.12.2): the versions of a deleted set, moved out of
    /// <see cref="BackupsFolder"/> so a new set with the same name doesn't show them as its own.
    /// </summary>
    public string DeletedBackupsFolder => Path.Combine(this.ourFolder, "backups", "deleted-" + Kind.OurName);

    /// <summary>
    /// Copies <paramref name="set"/> over the game's own folder for good (owner, 2026-12-08: "load bindings"), after
    /// backing the folder up to <see cref="GameBackupsFolder"/>. Files the set compares (<c>*.binds</c>, <c>*.start</c>)
    /// that the set doesn't have are removed; other files (the game's backups and logs) stay. Unlike the swap methods
    /// this one is a user action, so it throws <see cref="IOException"/> with a message for the user.
    /// </summary>
    /// <returns>The backup folder.</returns>
    public string LoadIntoGame(string set)
    {
        lock (this.gate)
        {
            if (this.isGameRunning())
            {
                throw new IOException($"Elite is running. Close it first, then load set {set}.");
            }

            OptionsState state = GetState();
            if (state == OptionsState.Missing)
            {
                throw new IOException($"{GameFolder} doesn't exist yet. Start the game once first.");
            }

            if (state != OptionsState.Normal)
            {
                throw new IOException($"{GameFolder} isn't the game's own folder right now (a set is still linked in, or it needs sorting out; see the console). Nothing was changed.");
            }

            string setFolder = SetFolder(set);
            if (!Directory.Exists(setFolder))
            {
                throw new IOException($"Set {set} doesn't exist (looked in {setFolder}).");
            }

            string backup = UniqueFolder(Path.Combine(GameBackupsFolder, this.now().ToString(StampFormat, CultureInfo.InvariantCulture)));
            try
            {
                CopyFolder(GameFolder, backup, skip: []);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                TryDeleteFolder(backup);
                throw new IOException($"Couldn't back up {GameFolder} first, so nothing was changed: {e.Message}", e);
            }

            try
            {
                Dictionary<string, string> wanted = MatchingFiles(setFolder, Kind.ComparedPatterns);
                foreach ((string relative, string path) in MatchingFiles(GameFolder, Kind.ComparedPatterns))
                {
                    if (!wanted.ContainsKey(relative))
                    {
                        File.Delete(path);
                    }
                }

                CopyFolder(setFolder, GameFolder, skip: [], overwrite: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new IOException($"Loading set {set} failed halfway: {e.Message} The game's {Kind.FolderName.ToLowerInvariant()} from before are in {backup}.", e);
            }

            try
            {
                PruneFolder(GameBackupsFolder);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The set is loaded; failing to tidy old backups must not look like a failed load.
                this.Warn?.Invoke($"Could not delete old {Kind.FolderName.ToLowerInvariant()} backups: {e.Message}");
            }

            return backup;
        }
    }

    /// <summary>%LOCALAPPDATA%\Frontier Developments\Elite Dangerous\Options</summary>
    public static string DefaultOptionsFolder() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frontier Developments", "Elite Dangerous", "Options");

    public static bool IsEliteRunning()
    {
        Process[] processes = Process.GetProcessesByName(GameProcessName);
        foreach (Process p in processes)
        {
            p.Dispose();
        }

        return processes.Length > 0;
    }

    public OptionsState GetState()
    {
        lock (this.gate)
        {
            return readState(out _);
        }
    }

    /// <summary>
    /// Runs <paramref name="work"/> under the swap's lock, so no swap, restore or load happens in between. For set
    /// changes (<see cref="OptionSets"/>) that check the state first. The lock is re-entrant; never block on the UI
    /// thread inside it.
    /// </summary>
    public T Locked<T>(Func<T> work)
    {
        lock (this.gate)
        {
            return work();
        }
    }

    /// <summary>Deletes <paramref name="folder"/> if it exists, for cleanup after a failure: errors are swallowed, so the original one is reported.</summary>
    internal static void TryDeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort: the caller is already reporting the real problem.
        }
    }

    /// <summary>
    /// The state, and for <see cref="OptionsState.Swapped"/> and <see cref="OptionsState.OriginalMissing"/> the
    /// linked set's name (never null then). The junction is read once, so the state and the set always agree.
    /// </summary>
    private OptionsState readState(out string? linkedSet)
    {
        linkedSet = null;
        if (File.Exists(OriginalFolder))
        {
            return OptionsState.Foreign;
        }

        bool original = Directory.Exists(OriginalFolder);
        string? target = Junction.TargetOf(GameFolder);
        if (target != null)
        {
            if (!IsOurSet(target))
            {
                return OptionsState.Foreign;
            }

            linkedSet = Path.GetFileName(Path.TrimEndingDirectorySeparator(target));
            return original ? OptionsState.Swapped : OptionsState.OriginalMissing;
        }

        if (Directory.Exists(GameFolder))
        {
            // A symlink or another kind of link we didn't make, or one we may not even look at.
            if (isReparsePointOrUnreadable(GameFolder))
            {
                return OptionsState.Foreign;
            }

            return original ? OptionsState.Conflict : OptionsState.Normal;
        }

        if (Path.Exists(GameFolder))
        {
            return OptionsState.Foreign;
        }

        return original ? OptionsState.HalfRestored : OptionsState.Missing;
    }

    private static bool isReparsePointOrUnreadable(string path)
    {
        try
        {
            return File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>The set the game's folder links to right now, or null.</summary>
    public string? LinkedSet()
    {
        lock (this.gate)
        {
            string? target = Junction.TargetOf(GameFolder);
            return target != null && IsOurSet(target) ? Path.GetFileName(Path.TrimEndingDirectorySeparator(target)) : null;
        }
    }

    /// <summary>
    /// Finishes a swap that wasn't undone (GUI closed or crashed while the game ran) when no game runs, and says
    /// so. Explains states it won't touch. Call at startup and before a launch.
    /// </summary>
    public void Recover(Action<string> log)
    {
        lock (this.gate)
        {
            recover(log);
        }
    }

    /// <summary>
    /// Links <paramref name="set"/> in place of the game's folder. False (with the reason logged) if it didn't:
    /// the launch then goes ahead with whatever the game's folder holds.
    /// </summary>
    public bool SwapIn(string set, Action<string> log)
    {
        lock (this.gate)
        {
            try
            {
                if (this.isGameRunning())
                {
                    log($"{Kind.FolderName}: Elite is already running, so set {set} isn't switched in. The running game's {Kind.FolderName.ToLowerInvariant()} stay.");
                    return false;
                }

                recover(log);
                OptionsState state = GetState();
                if (state == OptionsState.Missing)
                {
                    log($"{Kind.FolderName}: {GameFolder} doesn't exist yet (start the game once without a set). Not switching to set {set}.");
                    return false;
                }

                if (state != OptionsState.Normal)
                {
                    // recover() already said why.
                    return false;
                }

                string setFolder = SetFolder(set);
                if (!Directory.Exists(setFolder))
                {
                    log($"{Kind.FolderName}: set {set} doesn't exist (looked in {setFolder}). Launching with the game's own {Kind.FolderName.ToLowerInvariant()}.");
                    return false;
                }

                backUpOriginalOnce(log);
                return swapIn(set, setFolder, log);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                log($"{Kind.FolderName}: couldn't switch to set {set}: {e.Message}");
                return false;
            }
        }
    }

    /// <summary>
    /// Waits until no Elite game runs, then puts the game's own folder back (keeping a backup if the game
    /// changed the set). Does nothing if another swap started in the meantime; that one gets its own wait.
    /// Runs on the thread pool, the first check included (it can copy a folder); <paramref name="log"/> must work
    /// from any thread.
    /// </summary>
    public Task RestoreWhenGameClosedAsync(TimeSpan poll, Action<string> log, CancellationToken token)
    {
        int startedFor;
        lock (this.gate)
        {
            startedFor = this.generation;
        }

        return Task.Run(() => waitAndRestoreAsync(startedFor, poll, log, token));
    }

    private async Task waitAndRestoreAsync(int startedFor, TimeSpan poll, Action<string> log, CancellationToken token)
    {
        bool toldWaiting = false;
        while (true)
        {
            lock (this.gate)
            {
                if (startedFor != this.generation)
                {
                    return;
                }

                if (!this.isGameRunning())
                {
                    recover(log);
                    return;
                }
            }

            if (!toldWaiting)
            {
                log($"{Kind.FolderName}: waiting for Elite to close before putting the game's own {Kind.FolderName.ToLowerInvariant()} back.");
                toldWaiting = true;
            }

            try
            {
                await Task.Delay(poll, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void recover(Action<string> log)
    {
        try
        {
            switch (readState(out string? linked))
            {
                case OptionsState.Normal:
                    // A swap interrupted before the rename (the snapshot is just a copy), or a restore whose compare
                    // failed after the folder was back. Compare now, so a changed set's snapshot isn't lost.
                    compareWithSnapshot(ReadState()?.Set, log);
                    break;
                case OptionsState.Swapped:
                    if (!this.isGameRunning())
                    {
                        restore(linked!, log);
                    }

                    break;
                case OptionsState.HalfRestored:
                    Directory.Move(OriginalFolder, GameFolder);
                    log($"{Kind.FolderName}: finished putting the game's own folder back after an interrupted restore.");
                    compareWithSnapshot(ReadState()?.Set, log);
                    break;
                case OptionsState.OriginalMissing:
                    if (!this.isGameRunning())
                    {
                        string set = linked!;
                        Junction.Remove(GameFolder);
                        CopyFolder(SetFolder(set), GameFolder, skip: []);
                        log($"{Kind.FolderName}: the game's own folder ({OriginalFolder}) was missing. Removed the link and put a copy of set {set} in {GameFolder} instead.");
                        compareWithSnapshot(set, log);
                    }

                    break;
                case OptionsState.Conflict:
                    log($"{Kind.FolderName}: both {GameFolder} and {OriginalFolder} exist, so no set is switched in. Keep the one with the {Kind.FolderName.ToLowerInvariant()} you want as {Kind.FolderName} and move the other one away.");
                    break;
                case OptionsState.Foreign:
                    string? otherBuild = linkedByOtherBuild();
                    log(otherBuild != null
                        ? $"{Kind.FolderName}: set {Path.GetFileName(otherBuild)} is linked in by the other build (Debug or Release) of this launcher ({otherBuild}), so no set is switched in. Start that build with Elite closed to put the game's own folder back."
                        : $"{Kind.FolderName}: {GameFolder} (or {OriginalFolder}) is a link or file this launcher didn't make, so no set is switched in.");
                    break;
                case OptionsState.Missing:
                    break;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"{Kind.FolderName}: couldn't put the game's own folder back: {e.Message} It's in {OriginalFolder}; the launcher tries again at the next start and launch.");
        }
    }

    /// <summary>State <see cref="OptionsState.Swapped"/>, no game running: unlink, rename back, compare.</summary>
    private void restore(string set, Action<string> log)
    {
        Junction.Remove(GameFolder);
        Directory.Move(OriginalFolder, GameFolder);
        log($"{Kind.FolderName}: set {set} unlinked; the game's own {Kind.FolderName.ToLowerInvariant()} are back.");
        compareWithSnapshot(set, log);
    }

    /// <summary>Keeps the swap's snapshot as a backup if the game changed the set, else deletes it. Ends the swap's state.</summary>
    /// <remarks>
    /// Logs its own errors, since the game's folder is already back by then. The state file stays, so the next
    /// start compares again.
    /// </remarks>
    private void compareWithSnapshot(string? set, Action<string> log)
    {
        try
        {
            SwapStateFile? state = ReadState();
            if (state != null && set != null && string.Equals(state.Set, set, StringComparison.OrdinalIgnoreCase)
                && Directory.Exists(state.Snapshot) && Paths.IsUnder(state.Snapshot, BackupsFolder))
            {
                if (!Directory.Exists(SetFolder(set)))
                {
                    log($"{Kind.FolderName} set {set} is gone; its copy from before the launch is in {state.Snapshot}.");
                    dropState(keepSnapshot: true);
                    return;
                }

                if (!SameFiles(SetFolder(set), state.Snapshot, Kind.ComparedPatterns))
                {
                    log($"{Kind.FolderName} set {set} was changed in game; the previous version is in {state.Snapshot}.");
                    dropState(keepSnapshot: true);
                    try
                    {
                        SetVersions.Prune(this, set);
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                        // The compare worked and the version is kept; only the tidying failed.
                        log($"Could not delete old versions of {Kind.FolderName.ToLowerInvariant()} set {set}: {e.Message}");
                    }

                    return;
                }
            }

            dropState(keepSnapshot: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"{Kind.FolderName}: the game's own folder is back, but set {set} couldn't be compared with its copy from before the launch: {e.Message} The launcher tries again at the next start.");
        }
    }

    private bool swapIn(string set, string setFolder, Action<string> log)
    {
        string snapshot = UniqueFolder(Path.Combine(BackupsFolder, set, this.now().ToString(StampFormat, CultureInfo.InvariantCulture)));
        bool renamed = false;
        try
        {
            CopyFolder(setFolder, snapshot, skip: []);
            WriteState(new SwapStateFile { Kind = Kind.FolderName, Set = set, Snapshot = snapshot, StartedUtc = this.now().ToUniversalTime() });
            Directory.Move(GameFolder, OriginalFolder);
            renamed = true;
            Junction.Create(GameFolder, setFolder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"{Kind.FolderName}: couldn't switch to set {set}: {e.Message} Launching with the game's own {Kind.FolderName.ToLowerInvariant()}.");
            undoSwap(renamed, snapshot, log);
            return false;
        }

        this.generation++;
        log($"{Kind.FolderName}: using set {set} for this launch.");
        return true;
    }

    private void undoSwap(bool renamed, string snapshot, Action<string> log)
    {
        try
        {
            if (renamed && !Path.Exists(GameFolder))
            {
                Directory.Move(OriginalFolder, GameFolder);
            }

            File.Delete(StateFile);
            if (Directory.Exists(snapshot))
            {
                Directory.Delete(snapshot, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"{Kind.FolderName}: couldn't undo the half-done switch: {e.Message} Check {GameFolder} and {OriginalFolder}.");
        }
    }

    /// <summary>Before the very first swap, a full copy of the game's own folder (<c>backups\original-bindings-&lt;time&gt;</c>).</summary>
    private void backUpOriginalOnce(Action<string> log)
    {
        string backups = Path.Combine(this.ourFolder, "backups");
        string prefix = "original-" + Kind.OurName + "-";
        if (Directory.Exists(backups) && Directory.EnumerateDirectories(backups, prefix + "*").Any())
        {
            return;
        }

        string target = UniqueFolder(Path.Combine(backups, prefix + this.now().ToString(StampFormat, CultureInfo.InvariantCulture)));
        try
        {
            CopyFolder(GameFolder, target, skip: []);
        }
        catch
        {
            // A half copy would count as the backup next time.
            TryDeleteFolder(target);
            throw;
        }

        log($"{Kind.FolderName}: first switch, so the game's own folder was backed up once to {target}.");
    }

    /// <summary>
    /// Keeps the <see cref="KeptBackups"/> newest sub-folders (names are timestamps) and deletes the rest. For
    /// <see cref="GameBackupsFolder"/>; a set's versions are pruned by <see cref="SetVersions.Prune"/>.
    /// </summary>
    private static void PruneFolder(string folder)
    {
        foreach (string old in Directory.GetDirectories(folder).OrderByDescending(d => GregorianStamp(Path.GetFileName(d)), StringComparer.Ordinal).Skip(KeptBackups))
        {
            Directory.Delete(old, recursive: true);
        }
    }

    /// <summary>
    /// A timestamp folder name with a Buddhist year (2569) as the Gregorian one (2026). Up to v0.13.1 a Thai Windows named
    /// folders that way; unchanged, they'd sort as the newest forever and every new backup would be pruned at once.
    /// </summary>
    internal static string GregorianStamp(string name)
    {
        const int BuddhistOffset = 543;
        return name.Length > 4 && int.TryParse(name.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year >= 2500
            ? (year - BuddhistOffset).ToString("0000", CultureInfo.InvariantCulture) + name[4..]
            : name;
    }

    private void dropState(bool keepSnapshot)
    {
        SwapStateFile? state = ReadState();
        if (!keepSnapshot && state != null && Directory.Exists(state.Snapshot) && Paths.IsUnder(state.Snapshot, BackupsFolder))
        {
            Directory.Delete(state.Snapshot, recursive: true);
        }

        File.Delete(StateFile);
    }

    /// <summary>
    /// The link's target if it is a set of this launcher's other build (<c>ed-min-launcher-gui</c> vs <c>-dev</c>),
    /// else null. That build's state file has the snapshot, so only that build may put the folder back.
    /// </summary>
    private string? linkedByOtherBuild()
    {
        string? target = Junction.TargetOf(GameFolder);
        if (target == null || IsOurSet(target))
        {
            return null;
        }

        string? sets = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(target)));
        string? root = sets == null ? null : Path.GetDirectoryName(sets);
        bool other = sets != null && root != null
            && string.Equals(Path.GetFileName(sets), Kind.OurName, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(root).StartsWith(AppFolders.ReleaseName, StringComparison.OrdinalIgnoreCase);
        return other ? target : null;
    }

    private bool IsOurSet(string target) =>
        string.Equals(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(target))),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(SetsFolder)), StringComparison.OrdinalIgnoreCase);

    internal SwapStateFile? ReadState()
    {
        try
        {
            return File.Exists(StateFile) ? JsonSerializer.Deserialize<SwapStateFile>(File.ReadAllText(StateFile)) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void WriteState(SwapStateFile state)
    {
        Directory.CreateDirectory(this.ourFolder);
        File.WriteAllText(StateFile, JsonSerializer.Serialize(state, JsonOptions));
    }

    internal static string UniqueFolder(string folder)
    {
        string candidate = folder;
        for (int i = 2; Path.Exists(candidate); i++)
        {
            candidate = folder + "-" + i;
        }

        return candidate;
    }

    /// <summary>
    /// Copies a folder tree; <paramref name="skip"/> are file name patterns left out (e.g. <c>*.log</c>).
    /// Existing files are only replaced with <paramref name="overwrite"/>.
    /// </summary>
    internal static void CopyFolder(string from, string to, string[] skip, bool overwrite = false)
    {
        Directory.CreateDirectory(to);
        foreach (string file in Directory.GetFiles(from))
        {
            string name = Path.GetFileName(file);
            if (!skip.Any(p => FileSystemName.MatchesSimpleExpression(p, name)))
            {
                File.Copy(file, Path.Combine(to, name), overwrite);
            }
        }

        foreach (string dir in Directory.GetDirectories(from))
        {
            CopyFolder(dir, Path.Combine(to, Path.GetFileName(dir)), skip, overwrite);
        }
    }

    /// <summary>True if both trees hold the same files matching <paramref name="patterns"/>, byte for byte.</summary>
    internal static bool SameFiles(string a, string b, string[] patterns)
    {
        Dictionary<string, string> left = MatchingFiles(a, patterns);
        Dictionary<string, string> right = MatchingFiles(b, patterns);
        return left.Count == right.Count
            && left.All(kv => right.TryGetValue(kv.Key, out string? other) && File.ReadAllBytes(kv.Value).AsSpan().SequenceEqual(File.ReadAllBytes(other)));
    }

    /// <summary>The files under <paramref name="folder"/> matching <paramref name="patterns"/>, by relative path.</summary>
    internal static Dictionary<string, string> MatchingFiles(string folder, string[] patterns) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(f => patterns.Any(p => FileSystemName.MatchesSimpleExpression(p, Path.GetFileName(f))))
            .ToDictionary(f => Path.GetRelativePath(folder, f), f => f, StringComparer.OrdinalIgnoreCase);
}

/// <summary><c>swap_state_bindings.json</c>, kept while a set is linked in.</summary>
internal sealed record SwapStateFile
{
    [JsonPropertyName("kind")] public string Kind { get; init; } = "";
    [JsonPropertyName("set")] public string Set { get; init; } = "";
    [JsonPropertyName("snapshot")] public string Snapshot { get; init; } = "";
    [JsonPropertyName("startedUtc")] public DateTime StartedUtc { get; init; }
}
