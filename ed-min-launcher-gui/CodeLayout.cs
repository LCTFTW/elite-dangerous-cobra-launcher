namespace ed_min_launcher_gui;

/// <summary>
/// The one rule for controls built in code (v0.7 decision C1). Windows may already have scaled the designer's controls
/// for the display when code adds its own, so code lays out in 100% units (the designer's), then scales its controls by
/// the factor a designer control actually got: its width now / its designed width. Do it before the controls are added
/// to a container, and before <see cref="FormZoom"/> takes its snapshot. See docs/gotchas.md.
/// </summary>
internal static class CodeLayout
{
    /// <summary>The 100% height of a button row (the designer's button height).</summary>
    public const int ButtonHeight = 23;

    /// <summary>The 100% gap between buttons in a row.</summary>
    public const int Gap = 6;

    /// <summary>The factor Windows' display scaling gave a designer control: <paramref name="actualWidth"/> / <paramref name="designedWidth"/>.</summary>
    public static float Factor(int actualWidth, int designedWidth) => actualWidth / (float)designedWidth;

    /// <summary>
    /// The width and height factors a designer control got. They differ (v0.13.2): Windows scales by the font's average
    /// character width and its height, 1.33 and 1.54 at 125%. A control placed under a designer control on the same page
    /// needs both; the width factor alone put it on top of the one above it.
    /// </summary>
    public static SizeF Factors(Size actual, Size designed) => new(Factor(actual.Width, designed.Width), Factor(actual.Height, designed.Height));

    /// <summary>A 100% value at <paramref name="factor"/>, rounded.</summary>
    public static int Scaled(int value, float factor) => (int)Math.Round(value * factor);

    /// <summary>A value measured at <paramref name="factor"/> back in 100% units, rounded.</summary>
    public static int Unscaled(int value, float factor) => (int)Math.Round(value / factor);

    /// <summary>Scales controls laid out in 100% units by <paramref name="factor"/> (bounds, and the children of containers).</summary>
    public static void Scale(float factor, IEnumerable<Control> controls) => Scale(new SizeF(factor, factor), controls);

    /// <summary>As <see cref="Scale(float, IEnumerable{Control})"/>, with <see cref="Factors"/>' two factors.</summary>
    public static void Scale(SizeF factors, IEnumerable<Control> controls)
    {
        foreach (Control control in controls)
        {
            control.Scale(factors);
        }
    }

    /// <summary>
    /// Scales <paramref name="control"/>, laid out in 100% units, and puts it <see cref="Gap"/> under <paramref name="above"/>
    /// (already scaled), at its left edge.
    /// </summary>
    public static void ScaleUnder(Control above, SizeF factors, Control control)
    {
        Scale(factors, [control]);
        control.Location = new Point(above.Left, above.Bottom + Scaled(Gap, factors.Height));
    }

    /// <summary>
    /// Puts <paramref name="buttons"/> side by side from (<paramref name="x"/>, <paramref name="y"/>), in 100% units. Each
    /// gets a fixed size (no <c>AutoSize</c>, which would size it in the already scaled font): at least
    /// <paramref name="minWidth"/> wide, or its text's width in <paramref name="font"/> (the container's, already at
    /// <paramref name="factor"/>) divided by <paramref name="factor"/>. A button not yet in a container would measure
    /// in the default font instead.
    /// </summary>
    public static Button[] PlaceRow(int x, int y, Font font, float factor, int minWidth, params Button[] buttons)
    {
        foreach (Button button in buttons)
        {
            button.AutoSize = false;
            button.Font = font;
            int measured = button.PreferredSize.Width;
            button.ResetFont();   // back to the container's font once added, which the window zoom then sets
            button.Location = new Point(x, y);
            button.Size = new Size(Math.Max((int)Math.Ceiling(measured / factor), minWidth), ButtonHeight);
            x += button.Width + Gap;
        }

        return buttons;
    }

    /// <summary>Moves a row placed from the left so its last button ends <paramref name="right"/> (100% units).</summary>
    public static void AlignRight(int right, params Button[] row)
    {
        int shift = right - row[^1].Right;
        foreach (Button button in row)
        {
            button.Left += shift;
        }
    }

    /// <summary>
    /// The pairs of <paramref name="container"/>'s direct children whose bounds overlap, for tests. Hidden controls count
    /// too: <see cref="Control.Visible"/> reads false for every control of a window that isn't shown.
    /// </summary>
    public static IReadOnlyList<(Control First, Control Second)> Overlaps(Control container)
    {
        Control[] children = container.Controls.Cast<Control>().ToArray();
        List<(Control, Control)> overlaps = [];
        for (int i = 0; i < children.Length; i++)
        {
            for (int j = i + 1; j < children.Length; j++)
            {
                if (children[i].Bounds.IntersectsWith(children[j].Bounds))
                {
                    overlaps.Add((children[i], children[j]));
                }
            }
        }

        return overlaps;
    }

    /// <summary>The direct children of <paramref name="container"/> that reach outside its client area, for tests.</summary>
    public static IReadOnlyList<Control> Outside(Control container) =>
        container.Controls.Cast<Control>().Where(c => !new Rectangle(Point.Empty, container.ClientSize).Contains(c.Bounds)).ToList();
}
