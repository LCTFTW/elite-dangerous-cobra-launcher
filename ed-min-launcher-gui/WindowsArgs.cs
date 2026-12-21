using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// Joins arguments into one command line string that the usual Windows parser (<c>CommandLineToArgvW</c>, the C runtime)
/// splits back into the same arguments. For the shell-execute fallback and for showing arguments in the console (v0.14);
/// everything else is started with <see cref="System.Diagnostics.ProcessStartInfo.ArgumentList"/>.
/// </summary>
internal static class WindowsArgs
{
    public static string Join(IEnumerable<string> args)
    {
        var result = new StringBuilder();
        foreach (string arg in args)
        {
            if (result.Length > 0)
            {
                result.Append(' ');
            }

            Append(result, arg);
        }

        return result.ToString();
    }

    private static void Append(StringBuilder result, string arg)
    {
        if (arg.Length > 0 && arg.IndexOfAny([' ', '\t', '\n', '\v', '"']) < 0)
        {
            result.Append(arg);
            return;
        }

        result.Append('"');
        int backslashes = 0;
        foreach (char c in arg)
        {
            if (c == '\\')
            {
                backslashes++;
                continue;
            }

            // Backslashes are literal unless they come before a quote: then each one is doubled, plus one for the quote.
            result.Append('\\', c == '"' ? (backslashes * 2) + 1 : backslashes);
            backslashes = 0;
            result.Append(c);
        }

        // Before the closing quote they are doubled too.
        result.Append('\\', backslashes * 2);
        result.Append('"');
    }
}
