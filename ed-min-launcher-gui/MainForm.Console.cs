using System.Runtime.InteropServices;

namespace ed_min_launcher_gui
{
    /// <summary>The Console tab and its log file. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        private const int SB_VERT = 1;
        private const uint SIF_ALL = 0x17;

        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        private const int EM_LINESCROLL = 0x00B6;
        private const int EM_GETSCROLLPOS = 0x04DD;
        private const int EM_SETSCROLLPOS = 0x04DE;

        /// <summary>
        /// Set when the console scrolled to the end while hidden (another tab shown), which may not have worked: the next
        /// time it's shown it scrolls again. Otherwise showing it leaves the view, and any selection, alone.
        /// </summary>
        private bool consoleScrollPending;

        /// <summary>
        /// Whether new output scrolls the console (v0.8): true while the view is at the end. Kept up to date by the
        /// user's scrolling, so it still holds while the console is hidden.
        /// </summary>
        private bool consoleFollowing = true;

        /// <summary>True while <see cref="changeConsole"/> runs: its own scrolling isn't the user's.</summary>
        private bool consoleChanging;

        /// <summary>Hooks the console's scroll event: scrolling to the end resumes following, scrolling up stops it.</summary>
        private void initConsoleFollowing()
        {
            this.richTextBox_console.VScroll += (_, _) =>
            {
                if (!this.consoleChanging && this.richTextBox_console.Visible)
                {
                    this.consoleFollowing = consoleShowsEnd();
                }
            };

            // VScroll misses scrolling that doesn't go through the scroll bar or the wheel (Ctrl+Home, Page Up, a selection
            // dragged upwards): read the position as the console tab is left, while it's still shown (v0.8 review).
            this.tabControl1.Deselecting += (_, e) =>
            {
                if (e.TabPage == this.tabPage_console && this.richTextBox_console.Visible)
                {
                    this.consoleFollowing = consoleShowsEnd();
                }
            };
        }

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
                // The masked text, as in the log file: kept for gui_crash.log even when the log file is off (v0.12).
                CrashLog.Recent.Feed(logText);
                writeLogFile(logText);
            }

            if (text.Length == 0)
            {
                return;
            }

            changeConsole(console =>
            {
                console.AppendText(text);

                // Trim from the top, at a line start, keeping about the newest ConsoleTrimToChars characters.
                int cut = console.TextLength > ConsoleMaxChars ? ConsoleText.TrimCut(console.Text, ConsoleMaxChars, ConsoleTrimToChars) : 0;
                if (cut > 0)
                {
                    console.Select(0, cut);
                    console.SelectedText = "";
                }

                return cut;
            });
        }

        /// <summary>
        /// Changes the console text (UI thread only) without disturbing the user (v0.8): the selection keeps its text (a
        /// caret at the end stays at the end), and the view follows the new end only if it showed the end before;
        /// scrolled up, it stays on the same lines. <paramref name="edit"/> returns how many characters it cut from the top.
        /// </summary>
        private void changeConsole(Func<RichTextBox, int> edit)
        {
            RichTextBox console = this.richTextBox_console;
            bool follow = consoleAtEnd();
            int start = console.SelectionStart;
            int selected = console.SelectionLength;
            bool caretAtEnd = selected == 0 && start >= console.TextLength;
            bool handle = console.IsHandleCreated;
            var scroll = new POINT(0, 0);
            int firstVisible = 0;
            if (handle)
            {
                SendMessage(console.Handle, EM_GETSCROLLPOS, 0, ref scroll);
                firstVisible = console.GetCharIndexFromPosition(new Point(1, 1));
                SendMessage(console.Handle, WM_SETREDRAW, 0, 0);
            }

            this.consoleChanging = true;
            try
            {
                int cut = edit(console);
                (int newStart, int newLength) = ConsoleText.Selection(start, selected, caretAtEnd, cut, console.TextLength);
                console.Select(newStart, newLength);
                if (follow)
                {
                    scrollConsoleToEnd();
                }
                else if (handle && cut == 0)
                {
                    SendMessage(console.Handle, EM_SETSCROLLPOS, 0, ref scroll);
                }
                else if (handle)
                {
                    // The trim moved every line up: show the same first line as before, if it's still there.
                    int line = console.GetLineFromCharIndex(Math.Max(0, firstVisible - cut));
                    int now = (int)SendMessage(console.Handle, EM_GETFIRSTVISIBLELINE, 0, 0);
                    SendMessage(console.Handle, EM_LINESCROLL, 0, line - now);
                }
            }
            finally
            {
                this.consoleChanging = false;
                if (handle)
                {
                    SendMessage(console.Handle, WM_SETREDRAW, 1, 0);
                    console.Invalidate();
                }
            }
        }

        /// <summary>
        /// Scrolls so the last line sits at the bottom, leaving the selection alone (v0.8). As before v0.8, a caret at
        /// the end is also scrolled to; ScrollToCaret alone is unreliable on a hidden tab or after the font changed (zoom),
        /// hence the WM_VSCROLL.
        /// </summary>
        private void scrollConsoleToEnd()
        {
            RichTextBox console = this.richTextBox_console;
            if (console.SelectionLength == 0 && console.SelectionStart >= console.TextLength)
            {
                console.ScrollToCaret();
            }

            if (console.IsHandleCreated)
            {
                SendMessage(console.Handle, WM_VSCROLL, SB_BOTTOM, 0);
            }

            this.consoleScrollPending = !console.Visible;
            this.consoleFollowing = true;
        }

        /// <summary>
        /// Whether the console shows its last line (within one line), so new output and a relayout keep it there. While
        /// hidden: whether it showed the end when it was last visible.
        /// </summary>
        private bool consoleAtEnd()
        {
            RichTextBox console = this.richTextBox_console;
            if (!console.Visible)
            {
                return this.consoleFollowing;
            }

            return consoleShowsEnd();
        }

        /// <summary>The visible console's scroll position: true at the end, or without a scroll bar.</summary>
        private bool consoleShowsEnd()
        {
            RichTextBox console = this.richTextBox_console;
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

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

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
            bool replaced = false;
            if (start >= 0)
            {
                changeConsole(c =>
                {
                    c.Select(start, previous.Length);
                    if (c.SelectedText == previous)
                    {
                        c.SelectedText = text;
                        replaced = true;
                    }

                    return 0;
                });
            }

            if (!replaced)
            {
                appendConsole(" " + text, toLogFile: false);
            }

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
