namespace ed_min_launcher_gui;

/// <summary>
/// The known companion apps found on this PC and not yet added (v0.9.1): tick the ones to add. Replaces v0.9's
/// one-at-a-time "found" line on the Companion apps tab.
/// </summary>
internal sealed class AddDetectedApps : Form
{
    private readonly CheckedListBox list = new() { Location = new Point(12, 46), Size = new Size(456, 156), CheckOnClick = true, IntegralHeight = false, HorizontalScrollbar = true, TabIndex = 0 };
    private readonly Button ok;

    private AddDetectedApps(IReadOnlyList<DetectedApp> apps)
    {
        // The dialog pattern for forms built in code (docs/gotchas.md), like ChooseProfiles.
        SuspendLayout();
        var prompt = new Label
        {
            Text = "These companion apps are installed on this PC. Tick the ones to add; you can change their settings afterwards with Edit.",
            Location = new Point(12, 9),
            Size = new Size(456, 32),
            AutoEllipsis = true,
        };
        foreach (DetectedApp app in apps)
        {
            this.list.Items.Add(new Item(app));
        }

        var all = new Button { Text = "Tick all", Location = new Point(12, 212), Size = new Size(75, 23), TabIndex = 1 };
        all.Click += (_, _) =>
        {
            bool tick = this.list.CheckedItems.Count < this.list.Items.Count;
            for (int i = 0; i < this.list.Items.Count; i++)
            {
                this.list.SetItemChecked(i, tick);
            }
        };
        this.ok = new Button { Text = "Add", Location = new Point(312, 212), Size = new Size(75, 23), TabIndex = 2, DialogResult = DialogResult.OK, Enabled = false };
        var cancel = new Button { Text = "Cancel", Location = new Point(393, 212), Size = new Size(75, 23), TabIndex = 3, DialogResult = DialogResult.Cancel };
        // ItemCheck fires before the tick changes: count the new state.
        this.list.ItemCheck += (_, e) => this.ok.Enabled = this.list.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : -1) > 0;
        Controls.AddRange([prompt, this.list, all, this.ok, cancel]);
        AcceptButton = this.ok;
        CancelButton = cancel;

        Text = "Add detected apps";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(480, 247);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>The ticked apps, in list order; empty for Cancel.</summary>
    public static List<DetectedApp> Ask(IWin32Window owner, IReadOnlyList<DetectedApp> apps)
    {
        using var dialog = new AddDetectedApps(apps);
        FormZoom.ZoomDialog(dialog, (owner as MainForm)?.Zoom ?? 1.0);
        return dialog.ShowDialog(owner) == DialogResult.OK
            ? [.. dialog.list.CheckedItems.Cast<Item>().Select(item => item.App)]
            : [];
    }

    /// <summary>A list line: the app's name and where it was found.</summary>
    private sealed record Item(DetectedApp App)
    {
        public override string ToString() => App.App.Name + "  (" + App.Path + ")";
    }
}
