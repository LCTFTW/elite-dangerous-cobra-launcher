namespace ed_min_launcher_gui;

/// <summary>
/// After a companion app is added (v0.8): which profiles should use it. One window that is both the question and the
/// answer: tick profiles and "Add to profiles", or "Not now" for none.
/// </summary>
internal sealed class ChooseProfiles : Form
{
    private readonly CheckedListBox list = new() { Location = new Point(12, 58), Size = new Size(360, 144), CheckOnClick = true, IntegralHeight = false, TabIndex = 0 };

    private ChooseProfiles(string appName, IReadOnlyList<Profile> profiles)
    {
        // The dialog pattern for forms built in code (docs/gotchas.md), like NamePrompt.
        SuspendLayout();
        var prompt = new Label
        {
            Text = "Use " + appName + " in these profiles? Companion apps are switched on for the profiles you tick. "
                + "You can change this later in each profile.",
            Location = new Point(12, 9),
            Size = new Size(360, 45),
            AutoEllipsis = true,
        };
        foreach (Profile profile in profiles)
        {
            this.list.Items.Add(new KeyValuePair<int, string>(profile.Id, profile.Name));
        }

        this.list.DisplayMember = "Value";
        var all = new Button { Text = "Tick all", Location = new Point(12, 212), Size = new Size(75, 23), TabIndex = 1 };
        all.Click += (_, _) =>
        {
            bool tick = this.list.CheckedItems.Count < this.list.Items.Count;
            for (int i = 0; i < this.list.Items.Count; i++)
            {
                this.list.SetItemChecked(i, tick);
            }
        };
        var ok = new Button { Text = "Add to profiles", Location = new Point(176, 212), Size = new Size(115, 23), TabIndex = 2, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Not now", Location = new Point(297, 212), Size = new Size(75, 23), TabIndex = 3, DialogResult = DialogResult.Cancel };
        Controls.AddRange([prompt, this.list, all, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;

        Text = "Add to profiles";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(384, 247);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>The ids of the ticked profiles; empty for "Not now" or when nothing is ticked.</summary>
    public static List<int> Ask(IWin32Window owner, string appName, IReadOnlyList<Profile> profiles)
    {
        using var dialog = new ChooseProfiles(appName, profiles);
        FormZoom.ZoomDialog(dialog, (owner as MainForm)?.Zoom ?? 1.0);
        return dialog.ShowDialog(owner) == DialogResult.OK
            ? [.. dialog.list.CheckedItems.Cast<KeyValuePair<int, string>>().Select(item => item.Key)]
            : [];
    }
}
