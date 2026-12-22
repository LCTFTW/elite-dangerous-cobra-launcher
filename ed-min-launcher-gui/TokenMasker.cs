using System.Text;
using System.Text.RegularExpressions;

namespace ed_min_launcher_gui;

/// <summary>
/// Hides the login tokens that min-ed-launcher prints with the game's command line (dry run, debug log):
/// the two values after <c>ServerToken</c>, and the value after <c>/MachineToken</c>, <c>/AuthToken</c> and
/// <c>ConfigureEpic</c>; and (v0.14) the account's name in "Logged in via ... as ..." and its email in the prompt for the
/// verification code, and any Steam ID (see docs/launcher.md, "Tokens in the output"). Fed chunk by chunk: complete lines are
/// masked and returned, and an unfinished line is held back until its line end (\n or \r) or <see cref="Flush"/>, so a token
/// split across chunks can't slip through. One instance per output stream; not thread-safe.
/// </summary>
internal sealed partial class TokenMasker
{
    public const string Mask = "[hidden]";

    private readonly StringBuilder pending = new();

    /// <summary>The email prompt was flushed unfinished: the rest of its line is dropped, it can be part of the email.</summary>
    private bool droppingLine;

    /// <summary>
    /// The masked text up to and including the last line end in what has been fed so far, or "" if there is none.
    /// A carriage return counts as a line end, so a line that is rewritten in place (progress) shows up at once.
    /// </summary>
    public string Feed(string chunk)
    {
        if (this.droppingLine)
        {
            int lineEnd = chunk.IndexOfAny(['\n', '\r']);
            if (lineEnd < 0)
            {
                return "";
            }

            this.droppingLine = false;
            chunk = chunk[lineEnd..];
        }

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

    /// <summary>The masked unfinished line, or "" (call when the stream ends, or to show a prompt).</summary>
    public string Flush()
    {
        string rest = this.pending.ToString();
        this.droppingLine |= EmailPromptRegex().IsMatch(rest);
        rest = MaskText(rest);
        this.pending.Clear();
        return rest;
    }

    /// <summary>Masks the tokens, name, email and Steam ID in <paramref name="text"/> (any number of lines).</summary>
    public static string MaskText(string text)
    {
        text = ServerTokenRegex().Replace(text, m =>
            m.Groups[1].Value + Mask + (m.Groups[2].Success ? m.Groups[2].Value + Mask : ""));
        text = SingleTokenRegex().Replace(text, m => m.Groups[1].Value + Mask);
        text = SteamIdRegex().Replace(text, Mask);
        text = AccountNameRegex().Replace(text, m => m.Groups[1].Value + Mask);
        return EmailPromptRegex().Replace(text, m => m.Value[..m.Groups[1].Length] + " " + Mask);
    }

    // "ServerToken <machine token> <session token> [server args]". Values end at whitespace or a quote.
    // Quotes are allowed between the keyword and the first value ("/AuthToken" "abc" style), in case of quoted args,
    // and around the space between the two values ("abc" "def", v0.13.2). A quoted switch
    // ("/novr") after the first value is the next argument; any other value starting with / can be a token (base64).
    [GeneratedRegex(@"(ServerToken""*[ \t]+""*)[^\s""]+(?:([ \t]+|""+[ \t]+""+(?!/[a-z]{1,20}(?:[\s""]|$)))[^\s""]+)?", RegexOptions.IgnoreCase)]
    private static partial Regex ServerTokenRegex();

    [GeneratedRegex(@"((?:/MachineToken|/AuthToken|ConfigureEpic)""*[ \t]+""*)[^\s""]+", RegexOptions.IgnoreCase)]
    private static partial Regex SingleTokenRegex();

    // "Logged in via Frontier as <full name>" (App.fs). Without a name the line has no "as".
    [GeneratedRegex(@"(Logged in via [^\r\n]+? as[ \t]+)[^\r\n]+", RegexOptions.IgnoreCase)]
    private static partial Regex AccountNameRegex();

    // An account's 64-bit Steam ID, which leads to the Steam profile. Steam's own library prints it with a Steam login
    // ("Caching Steam ID:  7656119...").
    [GeneratedRegex(@"\b7656119[0-9]{10}\b")]
    private static partial Regex SteamIdRegex();

    // "Enter verification code that was sent to <email>: " (Console.fs). Matches without the email too: it can still follow.
    [GeneratedRegex(@"(Enter verification code that was sent to)[^\r\n]*", RegexOptions.IgnoreCase)]
    private static partial Regex EmailPromptRegex();
}
