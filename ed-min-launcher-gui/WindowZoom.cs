namespace ed_min_launcher_gui;

/// <summary>
/// Geometry of the main window's zoom (v0.5): the window keeps the designed layout's aspect ratio, and
/// everything in it scales by one factor. Zoom 1.0 is the designed layout at the current Windows scale
/// (the "base client size"). Pure functions, so they can be tested without a window.
/// </summary>
internal static class WindowZoom
{
    public const double MinZoom = 0.75;

    /// <summary>Upper bound for a stored <c>windowZoom</c>, before the screen size limits it further.</summary>
    public const double MaxStoredZoom = 4.0;

    /// <summary>The smallest zoom ever used, even when the screen is smaller than <see cref="MinZoom"/> needs.</summary>
    private const double FloorZoom = 0.25;

    /// <summary>The <c>wParam</c> of <c>WM_SIZING</c>: which edge or corner is dragged.</summary>
    public enum Edge
    {
        Left = 1,
        Right = 2,
        Top = 3,
        TopLeft = 4,
        TopRight = 5,
        Bottom = 6,
        BottomLeft = 7,
        BottomRight = 8,
    }

    /// <summary>Rounds half away from zero, the same way everywhere in the zoom code.</summary>
    public static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

    public static Size ClientSizeAt(Size baseClient, double zoom) =>
        new(Round(baseClient.Width * zoom), Round(baseClient.Height * zoom));

    /// <summary>
    /// The client size at zoom 1 for a window designed at <paramref name="designed"/> with autoscale dimensions
    /// <paramref name="designedDims"/>, now scaled to <paramref name="currentDims"/>. Windows caps a window at about the
    /// screen's size, so at high display scaling the scaled <paramref name="client"/> can come out shorter than the
    /// layout its controls were scaled to (v0.8 test build: 1440p at high scaling cut off the bottom). Each side is the
    /// client's, unless the design needs more than 2 pixels more (WinForms truncates where this rounds).
    /// </summary>
    public static Size UncappedBase(Size client, Size designed, SizeF designedDims, SizeF currentDims)
    {
        int width = Round(designed.Width * currentDims.Width / designedDims.Width);
        int height = Round(designed.Height * currentDims.Height / designedDims.Height);
        return new Size(width > client.Width + 2 ? width : client.Width, height > client.Height + 2 ? height : client.Height);
    }

    /// <summary>
    /// A dialog's client size at zoom 1 when its controls reach <paramref name="contentRight"/> and
    /// <paramref name="contentBottom"/>: the client's, or, on a side where the controls stick out (Windows capped the
    /// window, see <see cref="UncappedBase"/>), the controls' extent plus <paramref name="margin"/>.
    /// </summary>
    public static Size ContentBase(Size client, int contentRight, int contentBottom, int margin) => new(
        contentRight > client.Width ? contentRight + margin : client.Width,
        contentBottom > client.Height ? contentBottom + margin : client.Height);

    /// <summary>The largest zoom at which the whole window (client area plus frame) fits the working area.</summary>
    public static double FitZoom(Size baseClient, Size nonClient, Rectangle workArea)
    {
        double byWidth = (workArea.Width - nonClient.Width) / (double)baseClient.Width;
        double byHeight = (workArea.Height - nonClient.Height) / (double)baseClient.Height;
        return Math.Max(FloorZoom, Math.Min(byWidth, byHeight));
    }

    /// <summary>
    /// The saved zoom limited to the monitor the window was saved on, and the window size it gives there.
    /// <paramref name="baseClient"/> and <paramref name="nonClient"/> are at the current monitor's DPI;
    /// <paramref name="dpiRatio"/> is the saved monitor's DPI over the current one, as everything scales by it there
    /// (WinForms rescales the window when it lands on that monitor).
    /// </summary>
    public static (double Zoom, Size WindowSize) AtSavedMonitor(double savedZoom, Size baseClient, Size nonClient, Rectangle savedArea, double dpiRatio)
    {
        Size baseThere = Scale(baseClient, dpiRatio);
        Size nonClientThere = Scale(nonClient, dpiRatio);
        double zoom = Clamp(savedZoom, FitZoom(baseThere, nonClientThere, savedArea));
        return (zoom, ClientSizeAt(baseThere, zoom) + nonClientThere);
    }

    /// <summary>
    /// <paramref name="zoom"/> limited to <see cref="MinZoom"/>..<see cref="MaxStoredZoom"/>, then to
    /// <paramref name="fitZoom"/>. Fitting the screen wins over the minimum. A value that isn't a number means 1.0.
    /// </summary>
    public static double Clamp(double zoom, double fitZoom)
    {
        if (!double.IsFinite(zoom))
        {
            zoom = 1.0;
        }

        return Math.Min(Math.Clamp(zoom, MinZoom, MaxStoredZoom), Math.Max(FloorZoom, fitZoom));
    }

    /// <summary>
    /// The window rectangle for a <c>WM_SIZING</c> proposal, with the aspect ratio and zoom limits applied.
    /// Left and right edges and the corners follow the width; top and bottom follow the height. The edge or
    /// corner opposite the dragged one stays where it is; for a side edge, the top (or left) stays.
    /// </summary>
    public static Rectangle AdjustSizing(Edge edge, Rectangle proposed, Size baseClient, Size nonClient, double fitZoom)
    {
        bool followsHeight = edge is Edge.Top or Edge.Bottom;
        double zoom = followsHeight
            ? (proposed.Height - nonClient.Height) / (double)baseClient.Height
            : (proposed.Width - nonClient.Width) / (double)baseClient.Width;
        zoom = Clamp(zoom, fitZoom);

        Size client = ClientSizeAt(baseClient, zoom);
        int width = client.Width + nonClient.Width;
        int height = client.Height + nonClient.Height;

        bool leftMoves = edge is Edge.Left or Edge.TopLeft or Edge.BottomLeft;
        bool topMoves = edge is Edge.Top or Edge.TopLeft or Edge.TopRight;
        int x = leftMoves ? proposed.Right - width : proposed.Left;
        int y = topMoves ? proposed.Bottom - height : proposed.Top;
        return new Rectangle(x, y, width, height);
    }

    /// <summary>
    /// The zoom a client size stands for. A size at the right ratio (to within a pixel) gives its width's zoom;
    /// any other size (Aero Snap, Win+arrow) gives the largest zoom that fits inside it.
    /// </summary>
    public static double ZoomFor(Size client, Size baseClient)
    {
        double byWidth = client.Width / (double)baseClient.Width;
        if (Math.Abs(baseClient.Height * byWidth - client.Height) <= 1)
        {
            return byWidth;
        }

        return Math.Min(byWidth, client.Height / (double)baseClient.Height);
    }

    /// <summary>Whether <paramref name="client"/> is the client size for <paramref name="zoom"/>, to within a pixel.</summary>
    public static bool Matches(Size client, Size baseClient, double zoom) =>
        Math.Abs(client.Width - baseClient.Width * zoom) <= 1 && Math.Abs(client.Height - baseClient.Height * zoom) <= 1;

    /// <summary>
    /// Where to put a window of <paramref name="windowSize"/> saved at (<paramref name="left"/>, <paramref name="top"/>):
    /// moved fully inside the working area that holds at least 100 px of the width of its top 30 px (its title bar),
    /// or null (Windows' default position) when no working area does or nothing was saved.
    /// </summary>
    public static Point? Restore(int? left, int? top, Size windowSize, IEnumerable<Rectangle> workAreas)
    {
        if (left is not int x || top is not int y)
        {
            return null;
        }

        var titleBar = new Rectangle(x, y, windowSize.Width, 30);
        foreach (Rectangle area in workAreas)
        {
            Rectangle visible = Rectangle.Intersect(area, titleBar);
            if (visible.Width >= Math.Min(100, windowSize.Width) && visible.Height >= titleBar.Height)
            {
                return new Point(
                    Math.Max(area.Left, Math.Min(x, area.Right - windowSize.Width)),
                    Math.Max(area.Top, Math.Min(y, area.Bottom - windowSize.Height)));
            }
        }

        return null;
    }

    /// <summary>A design-time rectangle at <paramref name="zoom"/>. Edges are rounded, so neighbours stay flush.</summary>
    public static Rectangle Scale(Rectangle rect, double zoom)
    {
        int left = Round(rect.Left * zoom);
        int top = Round(rect.Top * zoom);
        return Rectangle.FromLTRB(left, top, Round(rect.Right * zoom), Round(rect.Bottom * zoom));
    }

    public static Size Scale(Size size, double zoom) => new(Round(size.Width * zoom), Round(size.Height * zoom));

    public static float Scale(float fontSize, double zoom) => (float)(fontSize * zoom);
}
