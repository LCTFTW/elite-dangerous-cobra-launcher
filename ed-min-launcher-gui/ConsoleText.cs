namespace ed_min_launcher_gui;

/// <summary>
/// The console's text arithmetic (v0.8): where the trim cuts, and where the user's selection goes after new output and
/// a trim. <see cref="Trim"/> is the one part that touches the box.
/// </summary>
internal static class ConsoleText
{
    /// <summary>
    /// How many characters to cut from the top of <paramref name="all"/>: 0 while it's at most <paramref name="max"/>
    /// long, else enough to keep about the newest <paramref name="keep"/>, cut after a line end so a line isn't split
    /// (or exactly there if no line end follows).
    /// </summary>
    public static int TrimCut(string all, int max, int keep)
    {
        if (all.Length <= max)
        {
            return 0;
        }

        int cut = all.Length - keep;
        int lineEnd = all.IndexOf('\n', cut);
        return lineEnd >= 0 ? lineEnd + 1 : cut;
    }

    /// <summary>
    /// Cuts the top of <paramref name="console"/> as <see cref="TrimCut"/> says and returns how many characters went.
    /// Changes the selection. A read-only RichTextBox ignores a delete without an error (v0.13.2: the console was never
    /// trimmed), so it's writable for that moment.
    /// </summary>
    public static int Trim(RichTextBox console, int max, int keep)
    {
        int cut = console.TextLength > max ? TrimCut(console.Text, max, keep) : 0;
        if (cut == 0)
        {
            return 0;
        }

        bool readOnly = console.ReadOnly;
        console.ReadOnly = false;
        try
        {
            console.Select(0, cut);
            console.SelectedText = "";
        }
        finally
        {
            console.ReadOnly = readOnly;
        }

        return cut;
    }

    /// <summary>
    /// The selection after text was added at the end and <paramref name="cut"/> characters removed from the top. A caret
    /// at the end (nothing selected) stays at the end; otherwise the selection keeps its text. A selection cut away
    /// entirely becomes a caret at the end; one cut in part keeps what is left.
    /// </summary>
    /// <param name="atEnd">The caret was at the end before, with nothing selected.</param>
    /// <param name="length">The new text length.</param>
    public static (int Start, int Length) Selection(int start, int selected, bool atEnd, int cut, int length)
    {
        if (atEnd)
        {
            return (length, 0);
        }

        int newStart = start - cut;
        int newEnd = start + selected - cut;
        if (newEnd < 0 || (newEnd == 0 && selected > 0))
        {
            return (length, 0);
        }

        newStart = Math.Clamp(newStart, 0, length);
        return (newStart, Math.Clamp(newEnd, newStart, length) - newStart);
    }
}
