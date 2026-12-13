namespace ed_min_launcher_gui;

/// <summary>Path comparisons, case-insensitive as on Windows (v0.8: one copy instead of one per class).</summary>
internal static class Paths
{
    /// <summary>The full path of <paramref name="path"/> (trimmed), or null when it's blank or not a valid path.</summary>
    public static string? TryFull(string path)
    {
        try
        {
            return string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path.Trim());
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Whether both are the same path: full paths, a trailing separator ignored. False if either is invalid.</summary>
    public static bool Same(string a, string b) =>
        TryFull(a) is { } fullA && TryFull(b) is { } fullB
        && string.Equals(Path.TrimEndingDirectorySeparator(fullA), Path.TrimEndingDirectorySeparator(fullB), StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether <paramref name="path"/> is inside <paramref name="folder"/> (not the folder itself). False if either is invalid.</summary>
    public static bool IsUnder(string path, string folder) =>
        TryFull(path) is { } fullPath && TryFull(folder) is { } fullFolder
        && fullPath.StartsWith(Path.TrimEndingDirectorySeparator(fullFolder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
