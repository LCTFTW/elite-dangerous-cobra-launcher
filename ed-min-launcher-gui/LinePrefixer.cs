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

    /// <summary>False while the last line fed is unfinished.</summary>
    public bool AtLineStart => this.atLineStart;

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

/// <summary>
/// Several streams (stdout, stderr) of one program into one console, each line prefixed. Each stream has its own
/// <see cref="LinePrefixer"/>; when a stream writes while another one's line is unfinished, that line is ended first, so
/// the two never share a console line. Not thread-safe: the caller locks.
/// </summary>
internal sealed class PrefixedStreams(string prefix, int count)
{
    private readonly LinePrefixer[] streams = [.. Enumerable.Range(0, count).Select(_ => new LinePrefixer(prefix))];

    /// <summary>The stream whose unfinished line is the console's last line, or -1.</summary>
    private int open = -1;

    public string Feed(int stream, string chunk)
    {
        if (chunk.Length == 0)
        {
            return "";
        }

        string end = this.open >= 0 && this.open != stream ? this.streams[this.open].Flush() : "";
        string text = this.streams[stream].Feed(chunk);
        this.open = this.streams[stream].AtLineStart ? -1 : stream;
        return end + text;
    }

    /// <summary>A line end if <paramref name="stream"/>'s last line wasn't finished, else "" (call when it ends).</summary>
    public string Flush(int stream)
    {
        if (this.open == stream)
        {
            this.open = -1;
        }

        return this.streams[stream].Flush();
    }
}

