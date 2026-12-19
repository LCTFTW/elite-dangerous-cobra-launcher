using System.Globalization;

namespace ed_min_launcher_gui;

/// <summary>
/// The named sets of one options kind (folders under <see cref="OptionsSwap.SetsFolder"/>): list, save the game's
/// current folder as a new set, rename, delete. Methods throw <see cref="IOException"/> with a message for the user.
/// Which profiles use a set is the caller's business (<see cref="AppStore"/>).
/// </summary>
internal sealed class OptionSets(OptionsSwap swap)
{
    public const int MaxNameLength = 50;

    private static readonly string[] ReservedNames =
    [
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    ];

    public OptionsSwap Swap { get; } = swap;

    /// <summary>Set names, sorted ignoring case. Empty if there are none yet.</summary>
    public IReadOnlyList<string> List() =>
        Directory.Exists(Swap.SetsFolder)
            ? [.. Directory.GetDirectories(Swap.SetsFolder).Select(d => Path.GetFileName(d)!).Order(StringComparer.OrdinalIgnoreCase)]
            : [];

    public bool Exists(string name) => List().Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Null if <paramref name="name"/> can be a set name, else why not. <paramref name="renaming"/> is the set being
    /// renamed, which may keep its own name in another case.
    /// </summary>
    public string? CheckName(string name, string? renaming = null)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Enter a name.";
        }

        if (trimmed.Length > MaxNameLength)
        {
            return $"Use at most {MaxNameLength} characters.";
        }

        if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || trimmed.EndsWith('.') || trimmed == "..")
        {
            return "Use letters, digits, spaces and simple punctuation only (no \\ / : * ? \" < > | and no dot at the end).";
        }

        string stem = trimmed.Split('.')[0].TrimEnd();
        if (ReservedNames.Contains(stem, StringComparer.OrdinalIgnoreCase))
        {
            return $"{trimmed} is a name Windows reserves. Pick another.";
        }

        if (!string.Equals(trimmed, renaming, StringComparison.OrdinalIgnoreCase) && Exists(trimmed))
        {
            return $"A set named {trimmed} already exists.";
        }

        return null;
    }

    /// <summary>
    /// Copies the game's own folder (the saved original while a set is linked in) as a new set, without the files the
    /// game rewrites on every start. Returns the trimmed name.
    /// </summary>
    /// <remarks>Runs under the swap's lock, so the state can't change between the check and the copy.</remarks>
    public string SaveCurrentAs(string name) => Swap.Locked(() =>
    {
        string trimmed = Valid(name, renaming: null);
        string source = Swap.GetState() switch
        {
            OptionsState.Normal or OptionsState.Conflict => Swap.GameFolder,
            OptionsState.Swapped or OptionsState.HalfRestored => Swap.OriginalFolder,
            OptionsState.Missing => throw new IOException($"{Swap.GameFolder} doesn't exist. Start the game once, then save its {Swap.Kind.FolderName.ToLowerInvariant()} as a set."),
            _ => throw new IOException($"{Swap.GameFolder} isn't a normal folder right now; check it, then try again."),
        };

        string target = Swap.SetFolder(trimmed);
        try
        {
            OptionsSwap.CopyFolder(source, target, Swap.Kind.SkippedOnSave);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A failed cleanup must not hide why the save failed.
            OptionsSwap.TryDeleteFolder(target);
            throw new IOException($"Couldn't save set {trimmed}: {e.Message}", e);
        }

        // Versions left by an earlier set of this name (deleted before v0.12.2) aren't this set's.
        tryMoveVersionsAside(trimmed);
        return trimmed;
    });

    /// <summary>
    /// Renames the set and its versions folder. Versions left under the new name by a deleted set move to
    /// <see cref="OptionsSwap.DeletedBackupsFolder"/> first. Refused while the set is linked in. Returns the trimmed new name.
    /// </summary>
    /// <remarks>
    /// Runs under the swap's lock, so the set can't be linked in between the check and the move. Only the set folder's
    /// move can fail the rename: a failed versions move after it only warns, so profiles are never left on a set
    /// that was renamed anyway.
    /// </remarks>
    public string Rename(string oldName, string newName) => Swap.Locked(() =>
    {
        string trimmed = Valid(newName, renaming: oldName);
        RefuseIfLinked(oldName, "renamed");
        string from = Swap.SetFolder(oldName);
        string to = Swap.SetFolder(trimmed);
        Wrap($"Couldn't rename set {oldName}", () => MoveFolder(from, to));
        try
        {
            string backupsFrom = Path.Combine(Swap.BackupsFolder, oldName);
            string backupsTo = Path.Combine(Swap.BackupsFolder, trimmed);
            if (Directory.Exists(backupsTo) && !SameIgnoringCase(oldName, trimmed))
            {
                // Left by a deleted set of the new name: not this set's versions.
                moveVersionsAside(trimmed);
            }

            if (Directory.Exists(backupsFrom))
            {
                MoveFolder(backupsFrom, backupsTo);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Swap.Warn?.Invoke($"Set {oldName} is now called {trimmed}, but its versions couldn't be moved along (they stay in {Path.Combine(Swap.BackupsFolder, oldName)}): {e.Message}");
        }

        return trimmed;
    });

    /// <summary>
    /// Deletes the set. Its versions move to <see cref="OptionsSwap.DeletedBackupsFolder"/>, so a new set with the same
    /// name starts without them. Refused while the set is linked in.
    /// </summary>
    /// <remarks>Runs under the swap's lock, so the set can't be linked in between the check and the delete.</remarks>
    public void Delete(string name) => Swap.Locked(() =>
    {
        RefuseIfLinked(name, "deleted");
        Wrap($"Couldn't delete set {name}", () => Directory.Delete(Swap.SetFolder(name), recursive: true));
        tryMoveVersionsAside(name);
        return true;
    });

    /// <summary>Moves <c>backups\bindings\&lt;name&gt;</c>, if any, to <c>backups\deleted-bindings\&lt;name&gt; &lt;time&gt;</c>.</summary>
    private void moveVersionsAside(string name)
    {
        string versions = Path.Combine(Swap.BackupsFolder, name);
        if (!Directory.Exists(versions))
        {
            return;
        }

        Directory.CreateDirectory(Swap.DeletedBackupsFolder);
        string target = OptionsSwap.UniqueFolder(Path.Combine(Swap.DeletedBackupsFolder, name + " " + Swap.Now().ToString(OptionsSwap.StampFormat, CultureInfo.InvariantCulture)));
        Directory.Move(versions, target);
    }

    /// <summary><see cref="moveVersionsAside"/> after the set change itself worked: a failure only warns.</summary>
    private void tryMoveVersionsAside(string name)
    {
        try
        {
            moveVersionsAside(name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Swap.Warn?.Invoke($"Could not move the old versions of set {name} to {Swap.DeletedBackupsFolder}: {e.Message}");
        }
    }

    private string Valid(string name, string? renaming)
    {
        string? problem = CheckName(name, renaming);
        return problem == null ? name.Trim() : throw new IOException(problem);
    }

    private void RefuseIfLinked(string name, string what)
    {
        if (SameIgnoringCase(Swap.LinkedSet(), name))
        {
            throw new IOException($"Set {name} is in use by the game right now, so it can't be {what}. Try again after Elite has closed.");
        }
    }

    private static bool SameIgnoringCase(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Directory.Move, also for a change of case only (which Windows treats as the same name).</summary>
    private static void MoveFolder(string from, string to)
    {
        if (SameIgnoringCase(from, to))
        {
            string between = from + ".renaming";
            Directory.Move(from, between);
            Directory.Move(between, to);
            return;
        }

        Directory.Move(from, to);
    }

    private static void Wrap(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"{what}: {e.Message}", e);
        }
    }
}
