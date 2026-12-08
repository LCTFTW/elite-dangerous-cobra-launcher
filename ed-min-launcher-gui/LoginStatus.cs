namespace ed_min_launcher_gui;

/// <summary>
/// Whether min-ed-launcher has a stored login for an alias. Only checks that its login file exists:
/// never opens, reads, copies, lists or logs it (the GUI doesn't handle credentials).
/// </summary>
internal static class LoginStatus
{
    public const string NotLoggedInSuffix = " (not logged in)";

    /// <summary>
    /// True if <c>.frontier-&lt;alias lower-cased&gt;.cred</c> exists in <paramref name="minEdLauncherFolder"/>
    /// (upstream <c>Settings.fs</c>, <c>frontierCredPath</c>). False for an empty alias, an alias that isn't
    /// a plain file name part, or an invalid path. Never throws.
    /// </summary>
    public static bool HasStoredLogin(string minEdLauncherFolder, string alias)
    {
        if (string.IsNullOrWhiteSpace(minEdLauncherFolder) || string.IsNullOrWhiteSpace(alias)
            || alias.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return false;
        }

        try
        {
            return File.Exists(Path.Combine(minEdLauncherFolder, ".frontier-" + alias.ToLowerInvariant() + ".cred"));
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The CMDR list text: <paramref name="text"/>, plus <see cref="NotLoggedInSuffix"/> without a stored login.</summary>
    public static string Label(string text, bool hasStoredLogin) => hasStoredLogin ? text : text + NotLoggedInSuffix;
}
