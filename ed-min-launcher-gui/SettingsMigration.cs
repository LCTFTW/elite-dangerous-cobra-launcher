namespace ed_min_launcher_gui;

/// <summary>
/// v0.8 moved the settings files (<see cref="AppStore.Files"/>) from min-ed-launcher's folder to the launcher's own. On the
/// first start with none of them in the new folder, they're copied over once. The old folder is only read, and only by
/// file name: min-ed-launcher keeps its stored logins there. Nothing in it is changed, so v0.7 still starts from it.
/// </summary>
/// <remarks>
/// A marker file (<see cref="MarkerFile"/>) is in the new folder while a copy is incomplete. It's created before the
/// first file and deleted after the last. A copy that failed and couldn't clean up after itself leaves it behind, and
/// the next start copies again over whatever it left (that run used the old folder, so the new one holds nothing of
/// the user's). Without it, a half-filled new folder would look migrated and load without the missing files.
/// </remarks>
internal static class SettingsMigration
{
    private const string TempSuffix = ".migrating";

    /// <summary>In the new folder while a copy is incomplete.</summary>
    public const string MarkerFile = "gui_migration.pending";

    /// <param name="Copied">The files were copied: use the new folder.</param>
    /// <param name="Failed">The copy failed: use the old folder for this run (the next start tries again).</param>
    /// <param name="Message">A line for the console, or null when nothing was to be done.</param>
    public sealed record Result(bool Copied, bool Failed, string? Message);

    private static readonly Result Nothing = new(false, false, null);

    /// <summary>
    /// Whether a copy is still to be done: an incomplete one, or none yet while the old folder has settings. A second
    /// main window, which doesn't copy (the first one does), uses the old folder then.
    /// </summary>
    public static bool IsPending(string newFolder, string oldFolder) =>
        File.Exists(Path.Combine(newFolder, MarkerFile))
        || (!AppStore.Files.Any(f => File.Exists(Path.Combine(newFolder, f))) && AppStore.Files.Any(f => File.Exists(Path.Combine(oldFolder, f))));

    /// <summary>
    /// Waits up to <paramref name="timeout"/> for <see cref="IsPending"/> to clear, checking every
    /// <paramref name="poll"/>; true once it has. For a second main window while the first copies (v0.8 review): it then
    /// uses the new folder too, instead of saving into the old one, which is no longer read once the copy is done.
    /// </summary>
    public static bool WaitUntilDone(string newFolder, string oldFolder, TimeSpan timeout, TimeSpan poll)
    {
        DateTime end = DateTime.UtcNow + timeout;
        while (IsPending(newFolder, oldFolder))
        {
            if (DateTime.UtcNow >= end)
            {
                return false;
            }

            Thread.Sleep(poll);
        }

        return true;
    }

    public static Result CopyFromOldFolder(string newFolder, string oldFolder)
    {
        string marker = Path.Combine(newFolder, MarkerFile);
        bool redo = File.Exists(marker);
        if (!redo && AppStore.Files.Any(f => File.Exists(Path.Combine(newFolder, f))))
        {
            return Nothing;
        }

        List<string> found = AppStore.Files.Where(f => File.Exists(Path.Combine(oldFolder, f))).ToList();
        if (found.Count == 0)
        {
            if (redo)
            {
                // The old files are gone since: keep what the new folder has.
                tryDelete(marker);
            }

            return Nothing;
        }

        // Copy everything under temporary names first, then rename: a failure leaves the marker, never a folder that
        // looks complete.
        var written = new List<string>();
        bool markerMade = redo;
        try
        {
            Directory.CreateDirectory(newFolder);
            if (!redo)
            {
                File.WriteAllText(marker, "");
                markerMade = true;
            }

            foreach (string file in found)
            {
                string temp = Path.Combine(newFolder, file + TempSuffix);
                written.Add(temp);
                File.Copy(Path.Combine(oldFolder, file), temp, overwrite: true);
            }

            foreach (string file in found)
            {
                string temp = Path.Combine(newFolder, file + TempSuffix);
                string target = Path.Combine(newFolder, file);
                File.Move(temp, target, overwrite: true);
                written.Add(target);
            }

            File.Delete(marker);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Clean up; only a fully cleaned folder loses the marker. Never on a redo: files of the copy before it can still
            // be there, and without the marker they'd pass for a complete copy (v0.14).
            bool clean = written.Aggregate(true, (ok, path) => tryDelete(path) && ok);
            if (clean && markerMade && !redo)
            {
                tryDelete(marker);
            }

            return new Result(false, true,
                $"Settings couldn't be copied from {oldFolder} to {newFolder} ({e.Message}). This run uses the old folder; the next start tries again.");
        }

        return new Result(true, false,
            $"Settings copied from {oldFolder} to {newFolder} ({string.Join(", ", found)}). The old files were left there and aren't used any more.");
    }

    /// <summary>Deletes the file if it's there; false if it couldn't be deleted.</summary>
    private static bool tryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
