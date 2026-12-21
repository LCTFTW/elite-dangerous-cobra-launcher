using System.Text;
using System.Text.RegularExpressions;

namespace ed_min_launcher_gui;

/// <summary>
/// Hides the login tokens that min-ed-launcher prints with the game's command line (dry run, debug log):
/// the two values after <c>ServerToken</c>, and the value after <c>/MachineToken</c>, <c>/AuthToken</c> and
/// <c>ConfigureEpic</c> (see docs/launcher.md, "Tokens in the output"). Fed chunk by chunk: complete lines are
/// masked and returned, and an unfinished line is held back until its line end (\n or \r) or <see cref="Flush"/>, so a token
/// split across chunks can't slip through. One instance per output stream; not thread-safe.
/// </summary>
internal sealed partial class TokenMasker
{
    public const string Mask = "[hidden]";

    private readonly StringBuilder pending = new();

    /// <summary>
    /// The masked text up to and including the last line end in what has been fed so far, or "" if there is none.
    /// A carriage return counts as a line end, so a line that is rewritten in place (progress) shows up at once.
    /// </summary>
    public string Feed(string chunk)
    {
        this.pending.Append(chunk);
        string text = this.pending.ToString();
        int end = text.LastIndexOfAny(['\n', '\r']);
        if (end < 0)
        {
            return "";
        }

        this.pending.Remove(0, end + 1);
        return MaskText(text[..(end + 1)]);
    }

    /// <summary>The masked unfinished line, or "" (call when the stream ends).</summary>
    public string Flush()
    {
        string rest = MaskText(this.pending.ToString());
        this.pending.Clear();
        return rest;
    }

    /// <summary>Masks the tokens in <paramref name="text"/> (any number of lines).</summary>
    public static string MaskText(string text)
    {
        text = ServerTokenRegex().Replace(text, m =>
            m.Groups[1].Value + Mask + (m.Groups[2].Success ? m.Groups[2].Value + Mask : ""));
        return SingleTokenRegex().Replace(text, m => m.Groups[1].Value + Mask);
    }

    // "ServerToken <machine token> <session token> [server args]". Values end at whitespace or a quote.
    // Quotes are allowed between the keyword and the first value ("/AuthToken" "abc" style), in case of quoted args,
    // and around the space between the two values ("abc" "def", v0.13.2). A quoted switch
    // ("/novr") after the first value is the next argument; any other value starting with / can be a token (base64).
    [GeneratedRegex(@"(ServerToken""*[ \t]+""*)[^\s""]+(?:([ \t]+|""+[ \t]+""+(?!/[a-z]{1,20}(?:[\s""]|$)))[^\s""]+)?", RegexOptions.IgnoreCase)]
    private static partial Regex ServerTokenRegex();

    [GeneratedRegex(@"((?:/MachineToken|/AuthToken|ConfigureEpic)""*[ \t]+""*)[^\s""]+", RegexOptions.IgnoreCase)]
    private static partial Regex SingleTokenRegex();
}
