namespace ed_min_launcher_gui;

/// <summary>
/// Checks for what the user types into the CMDR and profile dialogs (v0.8). Each returns a short message to show,
/// or null when the input is fine. Inputs are checked as the dialog saves them: trimmed.
/// </summary>
internal static class InputRules
{
    /// <summary>
    /// A new or edited CMDR: a name and an alias. The alias names min-ed-launcher's login file, so it must work as a file name
    /// (no spaces, no characters Windows doesn't allow, not <c>.</c> or <c>..</c>) and be unique (case-insensitive).
    /// An unchanged alias is always fine, so a CMDR from a file edited by hand can still get another name.
    /// </summary>
    /// <param name="takenAliases">The aliases of all other CMDRs.</param>
    /// <param name="currentAlias">The CMDR's saved alias, or null for a new one.</param>
    public static string? Cmdr(string name, string alias, IEnumerable<string> takenAliases, string? currentAlias = null)
    {
        name = name.Trim();
        alias = alias.Trim();
        if (name.Length == 0)
        {
            return "Enter the CMDR name.";
        }

        if (alias.Length == 0)
        {
            return "Enter an alias.";
        }

        if (alias == currentAlias?.Trim())
        {
            return null;
        }

        if (alias.Any(char.IsWhiteSpace))
        {
            return "The alias can't contain spaces.";
        }

        if (alias.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return @"The alias can't contain any of these characters: \ / : * ? "" < > |";
        }

        if (alias is "." or "..")
        {
            return "The alias can't be . or ..";
        }

        if (takenAliases.Any(a => string.Equals(a, alias, StringComparison.OrdinalIgnoreCase)))
        {
            return "A CMDR with the alias '" + alias + "' already exists.";
        }

        return null;
    }

    /// <summary>
    /// A profile's name: not empty, and a new or changed name must not match another profile's (case-insensitive).
    /// An unchanged name (trimmed, as the dialog saves it) is fine even if another profile has it too (files from before
    /// v0.8, or edited by hand, can have duplicates).
    /// </summary>
    /// <param name="currentName">The profile's saved name, or null for a new profile.</param>
    /// <param name="otherNames">The names of all other profiles.</param>
    public static string? ProfileName(string name, string? currentName, IEnumerable<string> otherNames)
    {
        name = name.Trim();
        if (name.Length == 0)
        {
            return "Enter a profile name.";
        }

        if (name != currentName?.Trim() && otherNames.Any(n => string.Equals(n.Trim(), name, StringComparison.OrdinalIgnoreCase)))
        {
            return "Another profile is already called '" + name + "'.";
        }

        return null;
    }
}
