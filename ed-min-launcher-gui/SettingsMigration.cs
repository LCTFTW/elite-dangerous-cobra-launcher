namespace ed_min_launcher_gui;

/// <summary>
/// v0.8 moved the settings files (<see cref="AppStore.Files"/>) from min-ed-launcher's folder to the launcher's own. On the
/// first start with none of them in the new folder, they're copied over once. The old folder is only read, and only by
/// file name: min-ed-launcher keeps its stored logins there. Nothing in it is changed, so v0.7 still starts from it.
/// </summary>
internal static class SettingsMigration
{
    private const string TempSuffix = ".migrating";

    /// <param name="Copied">The files were copied: use the new folder.</param>
    /// <param name="Failed">The copy failed and the new folder was left without them: use the old folder for this run.</param>
    /// <param name="Message">A line for the console, or null when nothing was to be done.</param>
    public sealed record Result(bool Copied, bool Failed, string? Message);

    private static readonly Result Nothing = new(false, false, null);

    public static Result CopyFromOldFolder(string newFolder, string oldFolder)
    {
        if (AppStore.Files.Any(f => File.Exists(Path.Combine(newFolder, f))))
        {
            return Nothing;
        }

        List<string> found = AppStore.Files.Where(f => File.Exists(Path.Combine(oldFolder, f))).ToList();
        if (found.Count == 0)
        {
            return Nothing;
        }

        // Copy everything under temporary names first, then rename: a failure never leaves the new folder half-filled.
        var written = new List<string>();
        try
        {
            Directory.CreateDirectory(newFolder);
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
                File.Move(temp, target, overwrite: false);
                written.Add(target);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            foreach (string path in written)
            {
                tryDelete(path);
            }

            return new Result(false, true,
                $"Settings couldn't be copied from {oldFolder} to {newFolder} ({e.Message}). This run uses the old folder; the next start tries again.");
        }

        return new Result(true, false,
            $"Settings copied from {oldFolder} to {newFolder} ({string.Join(", ", found)}). The old files were left there and aren't used any more.");
    }

    private static void tryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort: the next start sees a leftover temp, which is ignored.
        }
    }
}
