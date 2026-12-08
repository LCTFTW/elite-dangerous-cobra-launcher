using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// Spots min-ed-launcher's login prompts in its output, fed chunk by chunk. Prompts have no trailing
/// newline, so they are matched against the current partial line as well as every completed line.
/// One instance per output stream; not thread-safe.
/// </summary>
internal sealed class LoginPromptMatcher
{
    // Prompts as printed by min-ed-launcher (Console.fs).
    private static readonly string[] LoginPrompts =
    [
        "Enter Frontier credentials",
        "Username (Email):",
        "Password:",
        "Enter verification code that was sent to",
    ];

    private readonly StringBuilder partialLine = new();

    /// <summary>Appends the chunk to the current line and checks every line it completes, plus the new partial line.</summary>
    public bool Feed(string chunk)
    {
        bool found = false;

        foreach (char c in chunk)
        {
            if (c == '\n')
            {
                found |= IsLoginPrompt(this.partialLine.ToString());
                this.partialLine.Clear();
            }
            else if (c != '\r')
            {
                this.partialLine.Append(c);
            }
        }

        return found || IsLoginPrompt(this.partialLine.ToString());
    }

    private static bool IsLoginPrompt(string line)
    {
        string trimmed = line.TrimStart();
        return LoginPrompts.Any(p => trimmed.StartsWith(p, StringComparison.Ordinal));
    }
}
