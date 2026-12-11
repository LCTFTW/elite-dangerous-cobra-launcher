using System.Runtime.InteropServices;

namespace ed_min_launcher_gui
{
    // Window zoom (v0.5): the window keeps its aspect ratio when resized, and everything in it scales with it.
    // Geometry in WindowZoom, layout in FormZoom. See docs/decisions/v0.5.md.
    public partial class MainForm
    {
        private const int WM_SIZING = 0x0214;
        private const int WM_SETREDRAW = 0x000B;
        private const int WM_VSCROLL = 0x0115;
        private const int SB_BOTTOM = 7;

        /// <summary>The layout snapshot; null until the window has loaded.</summary>
        private FormZoom? formZoom;

        /// <summary>
        /// <c>ClientSize</c> and <c>AutoScaleDimensions</c> in MainForm.Designer.cs. WinForms overwrites the form's
        /// <c>AutoScaleDimensions</c> once it has scaled, so the design's are kept here. Change them with the designer.
        /// </summary>
        private static readonly Size DesignedClientSize = new(819, 754);
        private static readonly SizeF DesignedAutoScale = new(6F, 13F);

        /// <summary>The client size at zoom 1, at <see cref="zoomBaseDpi"/>.</summary>
        private Size zoomBaseClient;
        private int zoomBaseDpi;

        /// <summary>Set while the zoom code resizes the window itself, so the resize doesn't start another zoom.</summary>
        private bool zoomResizing;

        /// <summary>The current zoom. 1.0 is the designed layout at the current Windows scale.</summary>
        internal double Zoom { get; private set; } = 1.0;

        /// <summary>Monitor DPI relative to the snapshot's: the snapshot was taken at <see cref="zoomBaseDpi"/>.</summary>
        private double dpiScale => DeviceDpi / (double)this.zoomBaseDpi;

        /// <summary>The client size at zoom 1 at the current DPI.</summary>
        private Size baseClientNow => WindowZoom.Scale(this.zoomBaseClient, dpiScale);

        /// <summary>Frame and title bar.</summary>
        private Size nonClientSize => Size - ClientSize;

        private double fitZoom() => WindowZoom.FitZoom(baseClientNow, nonClientSize, Screen.FromHandle(Handle).WorkingArea);

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // Taken once the form has its handle and WinForms has scaled it for the monitor's DPI. Not ClientSize alone:
            // at high scaling Windows caps the window at the screen height, and the fit zoom then has to shrink it.
            this.zoomBaseClient = WindowZoom.UncappedBase(ClientSize, DesignedClientSize, DesignedAutoScale, CurrentAutoScaleDimensions);
            this.zoomBaseDpi = DeviceDpi;
            this.formZoom = new FormZoom(this);
            Disposed += (_, _) => this.formZoom.Dispose();
            startZoom();
        }

        /// <summary>
        /// The saved zoom and position, limited to the screen. A saved position that is no longer on a screen
        /// (or none saved) gives Windows' default position, moved inside the screen if the window sticks out.
        /// </summary>
        private void startZoom()
        {
            AppConfig config = this.store.Config;

            // A secondary window opens at the saved zoom but where Windows puts it, not on top of the main window.
            if (!this.secondary && config.WindowLeft is int left && config.WindowTop is int top)
            {
                // Limited with the size the window will have on the saved monitor, at that monitor's DPI (v0.7).
                var titleBar = new Point(left + 50, top + 15);
                Rectangle savedArea = Screen.FromPoint(titleBar).WorkingArea;
                double dpiRatio = (monitorDpi(titleBar) ?? DeviceDpi) / (double)DeviceDpi;
                (double savedZoom, Size windowSize) = WindowZoom.AtSavedMonitor(config.WindowZoom, baseClientNow, nonClientSize, savedArea, dpiRatio);
                if (WindowZoom.Restore(left, top, windowSize, Screen.AllScreens.Select(s => s.WorkingArea)) is Point position)
                {
                    setZoom(savedZoom);
                    Location = position;   // on a monitor with another scale, OnDpiChanged follows
                    return;
                }
            }

            setZoom(WindowZoom.Clamp(config.WindowZoom, fitZoom()));
            Rectangle area = Screen.FromHandle(Handle).WorkingArea;
            Location = WindowZoom.Restore(Left, Top, Size, [area]) ?? area.Location;
        }

        /// <summary>Saves the zoom and the position (of the normal window, also when minimized). Part of the close save.</summary>
        private void saveWindowPlacement()
        {
            if (this.formZoom == null)
            {
                return;
            }

            Point position = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
            double zoom = Math.Round(Zoom, 4);
            this.store.UpdateConfig(c => c with { WindowZoom = zoom, WindowLeft = position.X, WindowTop = position.Y });
        }

        /// <summary>Resizes the window to <paramref name="zoom"/> and lays it out.</summary>
        private void setZoom(double zoom)
        {
            this.zoomResizing = true;
            try
            {
                ClientSize = WindowZoom.ClientSizeAt(baseClientNow, zoom);
            }
            finally
            {
                this.zoomResizing = false;
            }

            applyZoom(zoom, force: false);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (this.formZoom == null || this.zoomResizing || WindowState == FormWindowState.Minimized)
            {
                return;
            }

            if (WindowState == FormWindowState.Maximized)
            {
                // The maximize button is off, but Windows can still maximize (e.g. dragging the title bar to the top).
                BeginInvoke(() => WindowState = FormWindowState.Normal);
                return;
            }

            zoomToClientSize(force: false);
        }

        /// <summary>
        /// Zooms to the current client size. A size at the wrong ratio (Aero Snap, Win+arrow keys) or outside the
        /// limits is corrected first.
        /// </summary>
        private void zoomToClientSize(bool force)
        {
            if (this.formZoom == null || WindowState != FormWindowState.Normal)
            {
                return;
            }

            Size baseClient = baseClientNow;
            double zoom = WindowZoom.Clamp(WindowZoom.ZoomFor(ClientSize, baseClient), fitZoom());
            if (!WindowZoom.Matches(ClientSize, baseClient, zoom))
            {
                setZoom(zoom);
                return;
            }

            applyZoom(zoom, force);
        }

        /// <summary>Lays everything out at <paramref name="zoom"/>, with the splitter's painting held until done.</summary>
        private void applyZoom(double zoom, bool force)
        {
            if (this.formZoom == null)
            {
                return;
            }

            Zoom = zoom;
            double scale = zoom * dpiScale;
            if (!force && this.formZoom.Scale == scale)
            {
                return;
            }

            // Hold painting on the content (not the top-level window: that can make it click-through) while
            // a hundred controls move, then paint once.
            bool consoleFollows = consoleAtEnd();
            bool hold = this.splitContainer1.IsHandleCreated;
            if (hold)
            {
                SendMessage(this.splitContainer1.Handle, WM_SETREDRAW, 0, 0);
            }

            try
            {
                this.formZoom.Apply(scale);
            }
            finally
            {
                if (hold)
                {
                    SendMessage(this.splitContainer1.Handle, WM_SETREDRAW, 1, 0);
                    this.splitContainer1.Invalidate(invalidateChildren: true);
                }
            }

            // The console's text rewraps at the new font size but keeps its first visible line, which pushes the
            // newest lines below the bottom edge. Scroll back down if it showed the end; a view scrolled up stays.
            if (consoleFollows)
            {
                scrollConsoleToEnd();
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SIZING && this.formZoom != null && Enum.IsDefined((WindowZoom.Edge)(int)m.WParam))
            {
                // Keep the ratio while the user drags an edge or corner.
                var rect = Marshal.PtrToStructure<RECT>(m.LParam);
                Rectangle adjusted = WindowZoom.AdjustSizing((WindowZoom.Edge)(int)m.WParam,
                    Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom), baseClientNow, nonClientSize, fitZoom());
                Marshal.StructureToPtr(new RECT(adjusted.Left, adjusted.Top, adjusted.Right, adjusted.Bottom), m.LParam, fDeleteOld: false);
                m.Result = 1;
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            if (this.formZoom == null)
            {
                base.OnDpiChanged(e);
                return;
            }

            // Moved to a monitor with another scale. WinForms would rescale the current (zoomed) layout; we
            // lay it out from the snapshot instead, at the new DPI (DeviceDpi is already the new one here).
            e.Cancel = true;
            base.OnDpiChanged(e);

            this.zoomResizing = true;
            try
            {
                Bounds = e.SuggestedRectangle;
            }
            finally
            {
                this.zoomResizing = false;
            }

            zoomToClientSize(force: true);

            // Again once the controls have handled the change themselves (they get it after the window).
            BeginInvoke(() => zoomToClientSize(force: true));
        }

        /// <summary>The effective DPI of the monitor nearest <paramref name="point"/>, or null if Windows can't tell.</summary>
        private static int? monitorDpi(Point point)
        {
            const uint MONITOR_DEFAULTTONEAREST = 2;
            const int MDT_EFFECTIVE_DPI = 0;
            IntPtr monitor = MonitorFromPoint(new POINT(point.X, point.Y), MONITOR_DEFAULTTONEAREST);
            return monitor != IntPtr.Zero && GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0
                ? (int)dpiX
                : null;
        }

        [StructLayout(LayoutKind.Sequential)]
        private readonly record struct RECT(int Left, int Top, int Right, int Bottom);

        [StructLayout(LayoutKind.Sequential)]
        private readonly record struct POINT(int X, int Y);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}
