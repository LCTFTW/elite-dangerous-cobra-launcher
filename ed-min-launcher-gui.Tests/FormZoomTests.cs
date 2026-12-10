namespace ed_min_launcher_gui.Tests;

/// <summary>Plain in-memory controls: no window handles, nothing shown.</summary>
public sealed class FormZoomTests : IDisposable
{
    private readonly Panel root = new() { Size = new Size(400, 300) };
    private readonly Panel group = new() { Bounds = new Rectangle(10, 10, 200, 120), Padding = new Padding(3) };
    private readonly Label bold = new() { Bounds = new Rectangle(5, 7, 90, 17), Font = new Font("Microsoft Sans Serif", 10F, FontStyle.Bold) };
    private readonly Button button = new() { Bounds = new Rectangle(101, 7, 75, 23), MinimumSize = new Size(75, 23), Anchor = AnchorStyles.Top | AnchorStyles.Right };
    private readonly ListBox list = new() { Bounds = new Rectangle(5, 40, 190, 70), IntegralHeight = false };
    private readonly Panel docked = new() { Dock = DockStyle.Bottom, Height = 50 };

    public FormZoomTests()
    {
        this.group.Controls.AddRange([this.bold, this.button, this.list]);
        this.root.Controls.AddRange([this.group, this.docked]);
        this.root.PerformLayout();
    }

    public void Dispose() => this.root.Dispose();

    private Dictionary<Control, (Rectangle Bounds, float FontSize, Padding Padding)> layout() =>
        new Control[] { this.group, this.bold, this.button, this.list, this.docked }
            .ToDictionary(c => c, c => (c.Bounds, c.Font.Size, c.Padding));

    [Fact]
    public void Apply_ScalesBoundsFontsPaddingAndMinimumSize()
    {
        float baseFont = this.button.Font.Size;
        using var zoom = new FormZoom(this.root);

        zoom.Apply(1.5);

        Assert.Equal(1.5, zoom.Scale);
        Assert.Equal(new Rectangle(15, 15, 300, 180), this.group.Bounds);
        Assert.Equal(new Padding(5), this.group.Padding);   // 4.5 rounds up
        Assert.Equal(Rectangle.FromLTRB(8, 11, 143, 36), this.bold.Bounds);
        Assert.Equal(15F, this.bold.Font.Size);
        Assert.True(this.bold.Font.Bold);
        Assert.Equal(new Size(113, 35), this.button.MinimumSize);
        Assert.Equal(MathF.Round(baseFont * 1.5f * 4) / 4, this.button.Font.Size);
    }

    [Fact]
    public void Apply_RoundTrip_GivesTheOriginalLayoutBack()
    {
        var before = layout();
        Font boldFont = this.bold.Font;
        using var zoom = new FormZoom(this.root);

        // A live drag: many small steps up and down.
        for (double z = 1.0; z < 2.3; z += 0.037)
        {
            zoom.Apply(z);
        }

        for (double z = 2.3; z > 0.75; z -= 0.041)
        {
            zoom.Apply(z);
        }

        zoom.Apply(1.0);

        Assert.Equal(before, layout());
        Assert.Same(boldFont, this.bold.Font);
        Assert.Equal(new Size(75, 23), this.button.MinimumSize);
    }

    [Fact]
    public void Apply_LeavesDockedControlsToTheLayout()
    {
        Rectangle before = this.docked.Bounds;
        using var zoom = new FormZoom(this.root);

        zoom.Apply(1.7);

        Assert.Equal(before, this.docked.Bounds);   // the root keeps its size, so the dock layout doesn't change it
    }

    [Fact]
    public void Capture_FreezesAnchorsToTopLeft()
    {
        using var zoom = new FormZoom(this.root);

        Assert.Equal(AnchorStyles.Top | AnchorStyles.Left, this.button.Anchor);
        Assert.Equal(DockStyle.Bottom, this.docked.Dock);
    }

    [Fact]
    public void Apply_ScalesSplitterDistance()
    {
        using var host = new Panel { Size = new Size(400, 600) };
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        host.Controls.Add(split);
        host.PerformLayout();
        split.SplitterDistance = 200;
        using var zoom = new FormZoom(host);

        zoom.Apply(1.5);
        Assert.Equal(300, split.SplitterDistance);

        zoom.Apply(5.0);   // too far for the container: clamped, no exception
        Assert.Equal(600 - split.Panel2MinSize - split.SplitterWidth, split.SplitterDistance);

        zoom.Apply(1.0);
        Assert.Equal(200, split.SplitterDistance);
    }

    [Fact]
    public void Capture_TurnsOffAutoscalingInNestedContainers_AndApplyLeavesTheirFont()
    {
        // WinForms autoscaling compounded on every zoom in a shown window (splitter 4 -> 40,000 px, smoke L3).
        var split = new SplitContainer { Bounds = new Rectangle(0, 0, 300, 200), AutoScaleMode = AutoScaleMode.Inherit };
        this.root.Controls.Add(split);
        Font before = split.Font;
        using var zoom = new FormZoom(this.root);

        zoom.Apply(1.5);

        Assert.Equal(AutoScaleMode.None, split.AutoScaleMode);
        Assert.Same(before, split.Font);
    }

    [Fact]
    public void Apply_RestoresSplitterWidthAndMargins_FromTheSnapshot()
    {
        using var host = new Panel { Size = new Size(400, 600) };
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        var label = new Label { Bounds = new Rectangle(3, 21, 66, 20), Margin = new Padding(3, 0, 3, 0) };
        split.Panel2.Controls.Add(label);
        host.Controls.Add(split);
        host.PerformLayout();
        using var zoom = new FormZoom(host);

        // What drift looked like: values WinForms had scaled on its own.
        split.SplitterWidth = 429;
        label.Margin = new Padding(482, 0, 482, 0);
        zoom.Apply(1.5);

        Assert.Equal(6, split.SplitterWidth);
        Assert.Equal(new Padding(5, 0, 5, 0), label.Margin);   // 4.5 rounds up

        zoom.Apply(1.0);
        Assert.Equal(4, split.SplitterWidth);
        Assert.Equal(new Padding(3, 0, 3, 0), label.Margin);
    }

    [Fact]
    public void Apply_ScalesListViewColumns_AndRoundTrips()
    {
        var view = new ListView { Bounds = new Rectangle(0, 140, 300, 100), View = View.Details };
        view.Columns.Add("Name", 120);
        view.Columns.Add("Status", 75);
        view.Columns.Add("Auto", -2);   // fills the rest: not ours to zoom
        this.root.Controls.Add(view);
        using var zoom = new FormZoom(this.root);

        zoom.Apply(1.5);
        Assert.Equal([180, 113], view.Columns.Cast<ColumnHeader>().Take(2).Select(c => c.Width));   // 112.5 rounds up

        for (double z = 1.5; z > 0.8; z -= 0.043)
        {
            zoom.Apply(z);
        }

        zoom.Apply(1.0);
        Assert.Equal([120, 75], view.Columns.Cast<ColumnHeader>().Take(2).Select(c => c.Width));
    }

    [Fact]
    public void Apply_KeepsAColumnTheUserResized()
    {
        var view = new ListView { Bounds = new Rectangle(0, 140, 300, 100), View = View.Details };
        view.Columns.Add("Name", 120);
        this.root.Controls.Add(view);
        _ = view.Handle;   // the resize event only comes from a real list
        using var zoom = new FormZoom(this.root);
        zoom.Apply(2.0);

        view.Columns[0].Width = 300;   // as if dragged by the user at 200%
        zoom.Apply(1.0);

        Assert.Equal(150, view.Columns[0].Width);
    }

    [Fact]
    public void Apply_SmallSteps_ReuseFonts()
    {
        using var zoom = new FormZoom(this.root);

        zoom.Apply(1.20);
        Font first = this.bold.Font;
        zoom.Apply(1.205);   // 12.05 pt rounds to the same quarter point as 12.0

        Assert.Same(first, this.bold.Font);
    }
}
