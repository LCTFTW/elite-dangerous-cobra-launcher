using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// Puts a prefix (such as <c>[EDMC] </c>) in front of every line of a text that arrives in chunks. \n and \r both end a
/// line; the prefix goes in front of the next character that isn't a line end. One instance per stream; not thread-safe.
/// </summary>
internal sealed class LinePrefixer(string prefix)
{
    private bool atLineStart = true;

    public string Feed(string chunk)
    {
        var result = new StringBuilder(chunk.Length + prefix.Length);
        foreach (char c in chunk)
        {
            if (c is '\n' or '\r')
            {
                this.atLineStart = true;
            }
            else if (this.atLineStart)
            {
                result.Append(prefix);
                this.atLineStart = false;
            }

            result.Append(c);
        }

        return result.ToString();
    }

    /// <summary>A line end if the last line wasn't finished, else "" (call when the stream ends).</summary>
    public string Flush()
    {
        if (this.atLineStart)
        {
            return "";
        }

        this.atLineStart = true;
        return Environment.NewLine;
    }
}
