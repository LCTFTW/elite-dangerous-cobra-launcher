namespace ed_min_launcher_gui;

/// <summary>
/// Zooms everything inside a window from a snapshot of its layout (v0.5). Every <see cref="Apply"/> sets each
/// control's font, bounds, padding and minimum/maximum size from the snapshot times the scale, so repeated zooms
/// (a live drag) can't drift the way WinForms autoscaling does, which scales the current, already rounded bounds.
/// Anything WinForms scales on its own (a DPI change, font autoscaling) is overwritten by the next Apply.
/// </summary>
/// <remarks>
/// WinForms autoscaling must never run inside the window: it scales the current values (margins, splitter
/// widths, ...) by a factor worked out from an older state, so it compounds on every zoom (a live drag took a
/// splitter from 4 to over 40,000 px). So the root's own font is never changed, every nested
/// <see cref="ContainerControl"/> gets <c>AutoScaleMode.None</c> and no font of its own, and every other control
/// gets its font set explicitly. Anchors are frozen to top-left: the window's size only changes with the zoom,
/// and anchored controls would otherwise also move when their (docked) parent is laid out after them.
/// </remarks>
internal sealed class FormZoom : IDisposable
{
    private sealed record Entry(Control Control, Rectangle Bounds, Padding Padding, Padding Margin, Size MinimumSize, Size MaximumSize, Font Font, bool LayoutOwned);

    private readonly record struct FontKey(string Name, FontStyle Style, GraphicsUnit Unit, byte CharSet, bool Vertical, float Size);

    /// <summary>Font sizes are rounded to quarter points, so a live drag only replaces fonts now and then.</summary>
    private const float FontStep = 0.25f;

    private readonly Control root;
    private readonly List<Entry> entries = [];
    private readonly List<(SplitContainer Split, int Distance, int Width)> splitters = [];

    /// <summary>
    /// <see cref="ListView"/> column widths at scale 1.0. A column the user resizes gets its new width (divided by the
    /// current scale) as its base, so the next zoom keeps it.
    /// </summary>
    private readonly Dictionary<ColumnHeader, int> columns = [];

    /// <summary>True while <see cref="Apply"/> sets column widths, which raises the list's own resize event.</summary>
    private bool applying;

    /// <summary>Fonts this class created for the current scale (the snapshot's own fonts are never disposed).</summary>
    private Dictionary<FontKey, Font> fonts = [];

    /// <summary>Takes the snapshot: the layout of everything inside <paramref name="root"/> as it is now.</summary>
    public FormZoom(Control root)
    {
        this.root = root;
        capture(root);
    }

    /// <summary>The scale last applied; 1.0 is the snapshot.</summary>
    public double Scale { get; private set; } = 1.0;

    private void capture(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            // Docked controls, tab pages and split panels are sized by their parent's layout.
            bool layoutOwned = control.Dock != DockStyle.None || control is TabPage or SplitterPanel;
            this.entries.Add(new Entry(control, control.Bounds, control.Padding, control.Margin, control.MinimumSize, control.MaximumSize, control.Font, layoutOwned));
            if (!layoutOwned)
            {
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            }

            if (control is ContainerControl container)
            {
                container.AutoScaleMode = AutoScaleMode.None;
            }

            if (control is SplitContainer split)
            {
                this.splitters.Add((split, split.SplitterDistance, split.SplitterWidth));
            }

            if (control is ListView list)
            {
                captureColumns(list);
            }

            capture(control);
        }
    }

    /// <summary>Fixed column widths only: a negative width means "size to content" or "to the header", which zoom on their own.</summary>
    private void captureColumns(ListView list)
    {
        foreach (ColumnHeader column in list.Columns)
        {
            if (column.Width > 0)
            {
                this.columns[column] = column.Width;
            }
        }

        list.ColumnWidthChanged += (_, e) =>
        {
            if (this.applying || e.ColumnIndex < 0 || e.ColumnIndex >= list.Columns.Count)
            {
                return;
            }

            ColumnHeader column = list.Columns[e.ColumnIndex];
            if (this.columns.ContainsKey(column))
            {
                this.columns[column] = WindowZoom.Round(column.Width / Scale);
            }
        };
    }

    /// <summary>Lays out everything inside the root at <paramref name="scale"/> times the snapshot. Doesn't resize the root.</summary>
    public void Apply(double scale)
    {
        Scale = scale;
        var containers = this.entries.Where(e => e.Control.Controls.Count > 0).Select(e => e.Control).Prepend(this.root).ToList();
        foreach (Control container in containers)
        {
            container.SuspendLayout();
        }

        Dictionary<FontKey, Font> previous = this.fonts;
        this.fonts = [];
        try
        {
            // Fonts first, so the sizes below win over anything a font change does. Containers get none (see remarks).
            foreach (Entry entry in this.entries)
            {
                if (entry.Control is ContainerControl)
                {
                    continue;
                }

                Font font = fontAt(entry.Font, scale, previous);
                if (!ReferenceEquals(entry.Control.Font, font))
                {
                    entry.Control.Font = font;
                }
            }

            // Parents before children (the snapshot is in that order).
            foreach (Entry entry in this.entries)
            {
                Control control = entry.Control;
                control.Padding = scalePadding(entry.Padding, scale);
                control.Margin = scalePadding(entry.Margin, scale);
                if (!entry.MaximumSize.IsEmpty)
                {
                    control.MaximumSize = Size.Empty;
                }

                control.MinimumSize = entry.MinimumSize.IsEmpty ? Size.Empty : WindowZoom.Scale(entry.MinimumSize, scale);
                if (!entry.MaximumSize.IsEmpty)
                {
                    control.MaximumSize = WindowZoom.Scale(entry.MaximumSize, scale);
                }

                if (!entry.LayoutOwned)
                {
                    control.Bounds = WindowZoom.Scale(entry.Bounds, scale);
                }
            }
        }
        finally
        {
            for (int i = containers.Count - 1; i >= 0; i--)
            {
                containers[i].ResumeLayout(true);
            }

            foreach (Font font in previous.Values.Except(this.fonts.Values))
            {
                font.Dispose();
            }
        }

        // After the layout, so each split container already has its new size.
        foreach ((SplitContainer split, int distance, int width) in this.splitters)
        {
            split.SplitterWidth = Math.Max(1, WindowZoom.Round(width * scale));
            int length = split.Orientation == Orientation.Horizontal ? split.Height : split.Width;
            int max = length - split.Panel2MinSize - split.SplitterWidth;
            if (max >= split.Panel1MinSize)
            {
                split.SplitterDistance = Math.Clamp(WindowZoom.Round(distance * scale), split.Panel1MinSize, max);
            }
        }

        this.applying = true;
        try
        {
            foreach ((ColumnHeader column, int width) in this.columns)
            {
                column.Width = Math.Max(1, WindowZoom.Round(width * scale));
            }
        }
        finally
        {
            this.applying = false;
        }
    }

    /// <summary>The snapshot font at <paramref name="scale"/>: the snapshot's own object when the size comes out the same.</summary>
    private Font fontAt(Font original, double scale, Dictionary<FontKey, Font> previous)
    {
        float size = Math.Max(1f, MathF.Round(WindowZoom.Scale(original.Size, scale) / FontStep) * FontStep);
        if (size == original.Size)
        {
            return original;
        }

        var key = new FontKey(original.Name, original.Style, original.Unit, original.GdiCharSet, original.GdiVerticalFont, size);
        if (!this.fonts.TryGetValue(key, out Font? font))
        {
            font = previous.TryGetValue(key, out Font? kept)
                ? kept
                : new Font(original.FontFamily, size, original.Style, original.Unit, original.GdiCharSet, original.GdiVerticalFont);
            this.fonts[key] = font;
        }

        return font;
    }

    private static Padding scalePadding(Padding padding, double scale) => new(
        WindowZoom.Round(padding.Left * scale), WindowZoom.Round(padding.Top * scale),
        WindowZoom.Round(padding.Right * scale), WindowZoom.Round(padding.Bottom * scale));

    /// <summary>
    /// Opens <paramref name="dialog"/> at <paramref name="zoom"/>, made smaller if it wouldn't fit the screen: when it
    /// loads (after Windows' own scaling), its layout and client size are scaled and it's centred on its owner again.
    /// </summary>
    /// <remarks>
    /// At high display scaling Windows caps a window at the screen's height, so the dialog can load shorter than its
    /// controls (v0.8). Its size at zoom 1 is then taken from how far the controls reach (<see cref="WindowZoom.ContentBase"/>).
    /// </remarks>
    public static void ZoomDialog(Form dialog, double zoom)
    {
        dialog.Load += (_, _) =>
        {
            Size client = dialog.ClientSize;
            Control[] shown = [.. dialog.Controls.Cast<Control>().Where(c => c.Visible)];
            int right = shown.Length == 0 ? 0 : shown.Max(c => c.Right);
            int bottom = shown.Length == 0 ? 0 : shown.Max(c => c.Bottom);
            Size baseClient = WindowZoom.ContentBase(client, right, bottom, WindowZoom.Round(12 * dialog.DeviceDpi / 96.0));
            Rectangle area = Screen.FromControl(dialog.Owner ?? dialog).WorkingArea;
            double fit = WindowZoom.FitZoom(baseClient, dialog.Size - client, area);
            double used = Math.Min(zoom, fit);
            if (Math.Abs(used - 1.0) < 0.001 && baseClient == client)
            {
                return;
            }

            var formZoom = new FormZoom(dialog);
            dialog.Disposed += (_, _) => formZoom.Dispose();
            formZoom.Apply(used);
            dialog.ClientSize = WindowZoom.Scale(baseClient, used);

            if (dialog.Owner is Form owner)
            {
                Rectangle around = owner.Bounds;
                int x = around.Left + ((around.Width - dialog.Width) / 2);
                int y = around.Top + ((around.Height - dialog.Height) / 2);
                dialog.Location = new Point(
                    Math.Max(area.Left, Math.Min(x, area.Right - dialog.Width)),
                    Math.Max(area.Top, Math.Min(y, area.Bottom - dialog.Height)));
            }
        };
    }

    public void Dispose()
    {
        // The controls may still use these fonts while they're disposed; only dispose them once the window is gone.
        foreach (Font font in this.fonts.Values)
        {
            font.Dispose();
        }

        this.fonts.Clear();
    }
}
