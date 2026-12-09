namespace ed_min_launcher_gui
{
    /// <summary>The Console tab and its log file. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        /// <summary>Appends launcher output. Called from background threads.</summary>
        private void appendConsole(string text) => appendConsole(text, toLogFile: true);

        /// <param name="toLogFile">False for text the log file gets in another form (the countdown).</param>
        private void appendConsole(string text, bool toLogFile)
        {
            if (this.IsDisposed || this.Disposing)
            {
                return;
            }

            if (this.InvokeRequired)
            {
                try
                {
                    this.BeginInvoke(() => appendConsole(text, toLogFile));
                }
                catch (InvalidOperationException)
                {
                    // The form is closing.
                }

                return;
            }

            RichTextBox console = this.richTextBox_console;
            console.AppendText(text);
            if (toLogFile)
            {
                writeLogFile(text);
            }

            if (console.TextLength > ConsoleMaxChars)
            {
                // Trim from the top, at a line start, keeping the newest ConsoleTrimToChars characters.
                string all = console.Text;
                int cut = all.Length - ConsoleTrimToChars;
                int lineStart = all.IndexOf('\n', cut);
                console.Text = all.Substring(lineStart >= 0 ? lineStart + 1 : cut);
            }

            scrollConsoleToEnd();
        }

        /// <summary>
        /// Puts the caret at the end and scrolls so the last line sits at the bottom. ScrollToCaret alone is unreliable
        /// here: on a hidden tab, or after the font changed (zoom), it can leave the newest lines below the visible area.
        /// </summary>
        private void scrollConsoleToEnd()
        {
            RichTextBox console = this.richTextBox_console;
            console.SelectionStart = console.TextLength;
            console.ScrollToCaret();
            if (console.IsHandleCreated)
            {
                SendMessage(console.Handle, WM_VSCROLL, SB_BOTTOM, 0);
            }
        }

        /// <summary>
        /// Replaces <paramref name="previous"/> at the end of the console with <paramref name="text"/> (UI thread only).
        /// If something else was appended since, appends <paramref name="text"/> instead. Returns <paramref name="text"/>.
        /// Console only: the caller writes the log file.
        /// </summary>
        private string replaceConsoleTail(string previous, string text)
        {
            if (this.IsDisposed || this.Disposing)
            {
                return text;
            }

            RichTextBox console = this.richTextBox_console;
            int start = console.TextLength - previous.Length;
            if (start >= 0)
            {
                console.Select(start, previous.Length);
                if (console.SelectedText == previous)
                {
                    console.SelectedText = text;
                    scrollConsoleToEnd();
                    return text;
                }
            }

            appendConsole(" " + text, toLogFile: false);
            return text;
        }

        /// <summary>
        /// Appends <paramref name="text"/> to the log file when the setting is on (UI thread only). The log's own
        /// notices (fallback folder, stopped) go to the console, and so into the log too if it still works.
        /// </summary>
        private void writeLogFile(string text)
        {
            if (!this.store.Config.LogToFile)
            {
                return;
            }

            string? notice = this.consoleLog.Write(text);
            if (notice != null)
            {
                log(notice);
            }
        }

        /// <summary>A line from the GUI itself in the console.</summary>
        private void log(string line)
        {
            appendConsole(Environment.NewLine + line + Environment.NewLine);
        }
    }
}
