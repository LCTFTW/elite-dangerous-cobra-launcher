namespace ed_min_launcher_gui;

/// <summary>
/// One device in the Devices dialog (v0.12.1): as the files write it, the name it has without the user's own and where
/// that comes from, whether it's connected, and the user's own name (or null).
/// </summary>
internal sealed record DeviceEntry(string Device, string Name, DeviceNameSource Source, bool Connected, string? Yours);

/// <summary>
/// The control viewer's "Devices" dialog (v0.12.1): the controller devices the shown bindings use (and the connected
/// ones), each with its name and where it comes from; the user can give each their own name. Returns the names changed.
/// </summary>
internal sealed class DeviceNamesDialog : Form
{
    private const string Title = "Devices";

    private readonly ListView list = new()
    {
        Location = new Point(12, 30),
        Size = new Size(496, 180),
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        TabIndex = 0,
    };

    private readonly TextBox yours = new() { Location = new Point(90, 219), Size = new Size(418, 20), MaxLength = 80, Enabled = false, TabIndex = 1 };
    private readonly Dictionary<string, string> edited = new(StringComparer.OrdinalIgnoreCase);
    private bool filling;

    private DeviceNamesDialog(IReadOnlyList<DeviceEntry> entries, bool saves)
    {
        // The dialog pattern for forms built in code (docs/gotchas.md), like AddDetectedApps.
        SuspendLayout();
        var prompt = new Label
        {
            Text = entries.Count == 0 ? "These bindings use no joystick or other controller (only keyboard, mouse or gamepad)." : "Select a device to give it your own name. Leave it empty to use the name shown.",
            Location = new Point(12, 9),
            Size = new Size(496, 16),
            AutoEllipsis = true,
        };
        this.list.Columns.Add("Device");
        this.list.Columns.Add("Id");
        this.list.Columns.Add("Name from");
        this.list.Columns.Add("Connected");
        foreach (DeviceEntry entry in entries)
        {
            var item = new ListViewItem(entry.Yours ?? entry.Name) { Tag = entry };
            item.SubItems.Add(entry.Device);
            item.SubItems.Add(entry.Yours != null ? SourceText(DeviceNameSource.Yours) : SourceText(entry.Source));
            item.SubItems.Add(entry.Connected ? "Yes" : "");
            this.list.Items.Add(item);
        }

        var yoursLabel = new Label { Text = "Your name:", Location = new Point(12, 222), Size = new Size(72, 13) };
        var note = new Label
        {
            Text = saves
                ? "Names are saved in Cobra Launcher's settings; the game's files aren't changed."
                : "This is a second window: names apply here until it closes, and aren't saved.",
            Location = new Point(12, 248),
            Size = new Size(496, 16),
            ForeColor = SystemColors.GrayText,
        };
        var ok = new Button { Text = "OK", Location = new Point(352, 272), Size = new Size(75, 23), TabIndex = 2, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Location = new Point(433, 272), Size = new Size(75, 23), TabIndex = 3, DialogResult = DialogResult.Cancel };
        Controls.AddRange([prompt, this.list, yoursLabel, this.yours, note, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;

        this.list.SelectedIndexChanged += (_, _) => showSelected();
        this.yours.TextChanged += (_, _) => yoursChanged();

        Text = Title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(520, 307);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>"you", "game", "Windows", "Cobra Launcher's list" or "none", for the "Name from" column.</summary>
    internal static string SourceText(DeviceNameSource source) => source switch
    {
        DeviceNameSource.Yours => "you",
        DeviceNameSource.Game => "game",
        DeviceNameSource.Windows => "Windows",
        DeviceNameSource.Table => "Cobra Launcher's list",
        _ => "none",
    };

    /// <summary>
    /// Shows the dialog. Returns the names changed (device → the new name, empty to remove yours), or null for Cancel or
    /// no change.
    /// </summary>
    /// <param name="saves">False in a secondary window: the note says names aren't saved.</param>
    public static IReadOnlyDictionary<string, string>? Ask(Control near, IReadOnlyList<DeviceEntry> entries, bool saves)
    {
        using var dialog = new DeviceNamesDialog(entries, saves);
        Form? nearForm = near.FindForm();
        FormZoom.ZoomDialog(dialog, (nearForm as MainForm ?? nearForm?.Owner as MainForm)?.Zoom ?? 1.0);
        return dialog.ShowDialog(Ui.OwnerOf(near)) == DialogResult.OK && dialog.edited.Count > 0 ? dialog.edited : null;
    }

    /// <summary>Column widths once the dialog is scaled: the device name gets what's left.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int width = this.list.ClientSize.Width;
        int id = width * 18 / 100;
        int from = width * 24 / 100;
        int connected = width * 14 / 100;
        this.list.Columns[0].Width = width - id - from - connected;
        this.list.Columns[1].Width = id;
        this.list.Columns[2].Width = from;
        this.list.Columns[3].Width = connected;
        if (this.list.Items.Count > 0)
        {
            this.list.Items[0].Selected = true;
        }
    }

    private void showSelected()
    {
        this.filling = true;
        try
        {
            if (this.list.SelectedItems.Count == 0 || this.list.SelectedItems[0].Tag is not DeviceEntry entry)
            {
                this.yours.Text = "";
                this.yours.Enabled = false;
                return;
            }

            this.yours.Enabled = true;
            this.yours.Text = this.edited.TryGetValue(entry.Device, out string? name) ? name : entry.Yours ?? "";
        }
        finally
        {
            this.filling = false;
        }
    }

    private void yoursChanged()
    {
        if (this.filling || this.list.SelectedItems.Count == 0 || this.list.SelectedItems[0] is not { Tag: DeviceEntry entry } item)
        {
            return;
        }

        string name = this.yours.Text.Trim();
        if (name == (entry.Yours ?? ""))
        {
            this.edited.Remove(entry.Device);
        }
        else
        {
            this.edited[entry.Device] = name;
        }

        item.Text = name.Length > 0 ? name : entry.Name;
        item.SubItems[2].Text = SourceText(name.Length > 0 ? DeviceNameSource.Yours : entry.Source);
    }
}

