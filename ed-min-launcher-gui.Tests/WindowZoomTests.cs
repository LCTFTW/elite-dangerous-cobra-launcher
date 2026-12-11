using Edge = ed_min_launcher_gui.WindowZoom.Edge;

namespace ed_min_launcher_gui.Tests;

public sealed class WindowZoomTests
{
    // The main window's designed client size and a typical frame (borders + title bar).
    private static readonly Size Base = new(819, 754);
    private static readonly Size Frame = new(16, 39);
    private static readonly Rectangle FullHd = new(0, 0, 1920, 1032);

    [Fact]
    public void FitZoom_IsTheTighterOfWidthAndHeight()
    {
        // Height limits: (1032 - 39) / 754.
        Assert.Equal(993 / 754.0, WindowZoom.FitZoom(Base, Frame, FullHd), 9);
        // Width limits on a narrow, tall area: (900 - 16) / 819.
        Assert.Equal(884 / 819.0, WindowZoom.FitZoom(Base, Frame, new Rectangle(0, 0, 900, 3000)), 9);
    }

    [Fact]
    public void AtSavedMonitor_LimitsAtThatMonitorsDpi()
    {
        // Started on a 150% monitor, saved on a 100% Full HD one: there the window is 2/3 the size it is here.
        var base150 = new Size(1229, 1131);
        var frame150 = new Size(24, 59);

        (double zoom, Size window) = WindowZoom.AtSavedMonitor(1.2, base150, frame150, FullHd, 96 / 144.0);

        Assert.Equal(1.2, zoom, 9);   // at the current DPI it was cut to (1032 - 59) / 1131 = 0.86
        Assert.Equal(new Size(983 + 16, 905 + 39), window);
    }

    [Fact]
    public void AtSavedMonitor_SameDpi_IsTheOldLimit()
    {
        (double zoom, Size window) = WindowZoom.AtSavedMonitor(3.0, Base, Frame, FullHd, 1.0);

        Assert.Equal(993 / 754.0, zoom, 9);
        Assert.Equal(WindowZoom.ClientSizeAt(Base, zoom) + Frame, window);
    }

    [Fact]
    public void FitZoom_NeverGoesBelowTheFloor()
    {
        Assert.Equal(0.25, WindowZoom.FitZoom(Base, Frame, new Rectangle(0, 0, 50, 50)));
    }

    [Theory]
    [InlineData(1.0, 2.0, 1.0)]
    [InlineData(0.5, 2.0, 0.75)]   // below the minimum
    [InlineData(99, 10, 4.0)]      // above the stored maximum
    [InlineData(1.8, 1.3, 1.3)]    // limited by the screen
    [InlineData(1.0, 0.6, 0.6)]    // fitting the screen wins over the minimum
    [InlineData(0.5, 0.6, 0.6)]
    [InlineData(double.NaN, 2.0, 1.0)]
    [InlineData(double.PositiveInfinity, 2.0, 1.0)]
    public void Clamp(double zoom, double fit, double expected)
    {
        Assert.Equal(expected, WindowZoom.Clamp(zoom, fit), 9);
    }

    [Fact]
    public void ClientSizeAt_Rounds()
    {
        Assert.Equal(Base, WindowZoom.ClientSizeAt(Base, 1.0));
        Assert.Equal(new Size(1229, 1131), WindowZoom.ClientSizeAt(Base, 1.5));    // 1228.5 rounds up
        Assert.Equal(new Size(614, 566), WindowZoom.ClientSizeAt(Base, 0.75));     // 614.25, 565.5
    }

    [Theory]
    [InlineData((int)Edge.Right)]
    [InlineData((int)Edge.Left)]
    [InlineData((int)Edge.BottomRight)]
    [InlineData((int)Edge.BottomLeft)]
    [InlineData((int)Edge.TopRight)]
    [InlineData((int)Edge.TopLeft)]
    public void AdjustSizing_WidthEdgesAndCorners_FollowTheWidth(int edgeValue)
    {
        var edge = (Edge)edgeValue;   // the enum is internal, so theories take it as an int
        // Start: zoom 1 at (100, 50). Drag to a client width of 1024 (zoom 1.25); the proposed height is off.
        var start = new Rectangle(100, 50, Base.Width + Frame.Width, Base.Height + Frame.Height);
        bool left = edge is Edge.Left or Edge.TopLeft or Edge.BottomLeft;
        bool top = edge is Edge.TopLeft or Edge.TopRight;
        int newWidth = 1024 + Frame.Width;
        var proposed = Rectangle.FromLTRB(
            left ? start.Right - newWidth : start.Left,
            top ? start.Top - 7 : start.Top,
            left ? start.Right : start.Left + newWidth,
            top ? start.Bottom : start.Bottom + 7);

        Rectangle result = WindowZoom.AdjustSizing(edge, proposed, Base, Frame, fitZoom: 3);

        Size client = WindowZoom.ClientSizeAt(Base, 1024 / 819.0);
        Assert.Equal(client + Frame, result.Size);
        Assert.Equal(left ? start.Right : start.Left, left ? result.Right : result.Left);
        Assert.Equal(top ? start.Bottom : start.Top, top ? result.Bottom : result.Top);
    }

    [Theory]
    [InlineData((int)Edge.Bottom)]
    [InlineData((int)Edge.Top)]
    public void AdjustSizing_TopAndBottom_FollowTheHeight(int edgeValue)
    {
        var edge = (Edge)edgeValue;
        var start = new Rectangle(100, 50, Base.Width + Frame.Width, Base.Height + Frame.Height);
        int newHeight = 377 + Frame.Height;   // client height 377 = zoom 0.5, clamped to 0.75
        var proposed = edge == Edge.Top
            ? Rectangle.FromLTRB(start.Left, start.Bottom - newHeight, start.Right, start.Bottom)
            : new Rectangle(start.Left, start.Top, start.Width, newHeight);

        Rectangle result = WindowZoom.AdjustSizing(edge, proposed, Base, Frame, fitZoom: 3);

        Assert.Equal(WindowZoom.ClientSizeAt(Base, 0.75) + Frame, result.Size);
        Assert.Equal(start.Left, result.Left);
        Assert.Equal(edge == Edge.Top ? start.Bottom : start.Top, edge == Edge.Top ? result.Bottom : result.Top);
    }

    [Fact]
    public void AdjustSizing_StopsAtTheScreen()
    {
        var proposed = new Rectangle(0, 0, 5000, 900);

        Rectangle result = WindowZoom.AdjustSizing(Edge.BottomRight, proposed, Base, Frame, fitZoom: 1.2);

        Assert.Equal(WindowZoom.ClientSizeAt(Base, 1.2) + Frame, result.Size);
        Assert.Equal(Point.Empty, result.Location);
    }

    [Fact]
    public void ZoomFor_RightRatio_UsesTheWidth()
    {
        Size client = WindowZoom.ClientSizeAt(Base, 1.37);
        double zoom = WindowZoom.ZoomFor(client, Base);
        Assert.Equal(client.Width / 819.0, zoom, 9);
        Assert.True(WindowZoom.Matches(client, Base, zoom));
    }

    [Fact]
    public void ZoomFor_StretchedSize_FitsInside()
    {
        // Aero Snap to the left half of a 1080p screen: tall and narrow.
        var snapped = new Size(944, 1000);
        double zoom = WindowZoom.ZoomFor(snapped, Base);
        Assert.Equal(944 / 819.0, zoom, 9);
        Assert.False(WindowZoom.Matches(snapped, Base, zoom));

        // Wide and short: the height limits.
        Assert.Equal(600 / 754.0, WindowZoom.ZoomFor(new Size(1800, 600), Base), 9);
    }

    [Fact]
    public void ZoomFor_IsStableAfterACorrection()
    {
        // Correcting to ClientSizeAt(zoom) must not ask for another correction (no resize loop).
        foreach (double z in new[] { 0.75, 0.8123, 1.0, 1.0567, 1.31, 1.5, 2.2, 3.999 })
        {
            Size client = WindowZoom.ClientSizeAt(Base, z);
            double again = WindowZoom.ZoomFor(client, Base);
            Assert.True(WindowZoom.Matches(client, Base, again), $"zoom {z}");
        }
    }

    private static readonly Rectangle[] TwoScreens = [FullHd, new Rectangle(1920, 0, 2560, 1400)];
    private static readonly Size Window = new(835, 793);

    [Fact]
    public void Restore_NothingSaved_IsDefault()
    {
        Assert.Null(WindowZoom.Restore(null, 10, Window, TwoScreens));
        Assert.Null(WindowZoom.Restore(10, null, Window, TwoScreens));
    }

    [Fact]
    public void Restore_OnScreen_KeepsThePosition()
    {
        Assert.Equal(new Point(200, 100), WindowZoom.Restore(200, 100, Window, TwoScreens));
        Assert.Equal(new Point(2000, 300), WindowZoom.Restore(2000, 300, Window, TwoScreens));
    }

    [Fact]
    public void Restore_PartlyOff_IsMovedInside()
    {
        // Title bar mostly on the first screen, the rest hangs off the right and bottom of it.
        Assert.Equal(new Point(1920 - 835, 1032 - 793), WindowZoom.Restore(1500, 900, Window, [FullHd]));
    }

    [Theory]
    [InlineData(99999, 100)]     // far right
    [InlineData(-5000, 100)]     // monitor on the left was removed
    [InlineData(200, -20)]       // title bar above the screen
    [InlineData(1850, 100)]      // only 70 px of the title bar visible
    public void Restore_OffScreen_IsDefault(int left, int top)
    {
        Assert.Null(WindowZoom.Restore(left, top, Window, [FullHd]));
    }

    [Fact]
    public void Scale_RoundsEdges_SoNeighboursStayFlush()
    {
        var a = new Rectangle(3, 6, 101, 23);
        var b = new Rectangle(104, 6, 75, 23);   // starts where a ends

        foreach (double z in new[] { 0.75, 1.1, 1.333, 2.7 })
        {
            Assert.Equal(WindowZoom.Scale(a, z).Right, WindowZoom.Scale(b, z).Left);
        }

        Assert.Equal(a, WindowZoom.Scale(a, 1.0));
        Assert.Equal(Rectangle.FromLTRB(5, 9, 156, 44), WindowZoom.Scale(a, 1.5));   // 4.5, 9, 156, 43.5 rounded
        Assert.Equal(12.375f, WindowZoom.Scale(8.25f, 1.5));
    }

    [Fact]
    public void UncappedBase_KeepsAnUncappedClient()
    {
        // 100%: 819x754 at 6x13 scaled to 7x15 gives 955.5 x 870; WinForms truncated the width to 955.
        Assert.Equal(new Size(955, 870), WindowZoom.UncappedBase(new Size(955, 870), new Size(819, 754), new SizeF(6, 13), new SizeF(7, 15)));
    }

    [Fact]
    public void UncappedBase_RestoresTheHeightWindowsCapped()
    {
        // 200% on a 1440 high screen: the layout needs 1740, Windows left the client about 1400 high.
        Size base1 = WindowZoom.UncappedBase(new Size(1911, 1400), new Size(819, 754), new SizeF(6, 13), new SizeF(14, 30));
        Assert.Equal(new Size(1911, 1740), base1);

        // The fit zoom then shrinks the window onto the screen.
        double fit = WindowZoom.FitZoom(base1, new Size(16, 60), new Rectangle(0, 0, 3440, 1392));
        Assert.True(WindowZoom.ClientSizeAt(base1, fit).Height + 60 <= 1392);
    }

    [Fact]
    public void ContentBase_GrowsOnlyWhereControlsStickOut()
    {
        Assert.Equal(new Size(700, 500), WindowZoom.ContentBase(new Size(700, 500), 690, 480, 12));
        Assert.Equal(new Size(700, 912), WindowZoom.ContentBase(new Size(700, 500), 690, 900, 12));
        Assert.Equal(new Size(812, 500), WindowZoom.ContentBase(new Size(700, 500), 800, 500, 12));
    }
}
