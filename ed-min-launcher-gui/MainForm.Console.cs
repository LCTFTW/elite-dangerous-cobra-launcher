using System.Runtime.InteropServices;

namespace ed_min_launcher_gui
{
    /// <summary>The Console tab and its log file. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        private const int SB_VERT = 1;
        private const uint SIF_ALL = 0x17;

        /// <summary>
        /// Set when the console scrolled to the end while hidden (another tab shown), which may not have worked: the next
        /// time it's shown it scrolls again. Otherwise showing it leaves the view, and any selection, alone.
        /// </summary>
        private bool consoleScrollPending;
        /// <summary>Appends text to the console and the log file. Called from background threads.</summary>
        private void appendConsole(string text) => appendConsole(text, text);

        /// <param name="toLogFile">False for text the log file gets in another form (the countdown).</param>
        private void appendConsole(string text, bool toLogFile) => appendConsole(text, toLogFile ? text : "");

        /// <summary>
        /// Appends <paramref name="text"/> to the console and <paramref name="logText"/> to the log file, in one
        /// UI-thread call so their order with the GUI's own lines holds (min-ed-launcher's output: the log's is always
        /// masked, see <see cref="LauncherOutput"/>). Called from background threads.
        /// </summary>
        private void appendConsole(string text, string logText)
        {
            if (this.IsDisposed || this.Disposing)
            {
                return;
            }

            if (this.InvokeRequired)
            {
                try
                {
                    this.BeginInvoke(() => appendConsole(text, logText));
                }
                catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
                {
                    // The form is closing (its handle can go between the IsDisposed check and BeginInvoke).
                }

                return;
            }

            if (logText.Length > 0)
            {
                writeLogFile(logText);
            }

            if (text.Length == 0)
            {
                return;
            }

            RichTextBox console = this.richTextBox_console;
            console.AppendText(text);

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

            this.consoleScrollPending = !console.Visible;
        }

        /// <summary>
        /// Whether the console shows its last line (within one line), so a relayout should keep it there. While hidden:
        /// whether a scroll to the end is pending.
        /// </summary>
        private bool consoleAtEnd()
        {
            RichTextBox console = this.richTextBox_console;
            if (!console.Visible)
            {
                return this.consoleScrollPending;
            }

            if (!console.IsHandleCreated)
            {
                return true;
            }

            var info = new SCROLLINFO { cbSize = (uint)Marshal.SizeOf<SCROLLINFO>(), fMask = SIF_ALL };
            if (!GetScrollInfo(console.Handle, SB_VERT, ref info) || info.nPage == 0 || info.nMax - info.nMin < info.nPage)
            {
                return true;   // No scroll bar: everything is visible.
            }

            return info.nMax - (info.nPos + (int)info.nPage) < console.Font.Height;
        }

        /// <summary>When the console is shown again: catches up on a scroll to the end that happened while it was hidden.</summary>
        private void showConsole()
        {
            if (this.consoleScrollPending)
            {
                scrollConsoleToEnd();
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SCROLLINFO
        {
            public uint cbSize;
            public uint fMask;
            public int nMin;
            public int nMax;
            public uint nPage;
            public int nPos;
            public int nTrackPos;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetScrollInfo(IntPtr hwnd, int bar, ref SCROLLINFO info);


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
            if (!this.store.Config.LogToFile || this.secondary)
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
