namespace ed_min_launcher_gui;

/// <summary>
/// The control viewer (v0.12): a bindings set's controls (or the game's current ones) as the in-game tabs, sections and
/// controls, with each control's bindings, a search box and "Hide unbound". Read-only: it never writes a file. Built in
/// code with a docked layout, so it resizes; modeless, so it can stay open next to the launcher.
/// </summary>
internal sealed class ControlViewer : Form
{
    private readonly IReadOnlyList<TabNode> tabs;
    private readonly TextBox search = new() { Dock = DockStyle.Fill, TabIndex = 0 };
    private readonly CheckBox hideUnbound = new() { Text = "Hide unbound", AutoSize = true, Dock = DockStyle.Right, TabIndex = 1 };
    // ShowNodeToolTips here, not later: setting it recreates the tree's window, which closes every open node.
    private readonly TreeView tree = new() { Dock = DockStyle.Fill, HideSelection = false, ShowNodeToolTips = true, TabIndex = 2 };
    private readonly Label status = new() { Dock = DockStyle.Bottom, AutoEllipsis = true, Height = 20, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Button upload = new() { Text = "Upload to EDRefCard", AutoSize = true, Dock = DockStyle.Right, TabIndex = 3 };
    private readonly string source;

    /// <summary>Why <c>controls.json</c> couldn't be used fully, shown in the status line; or null.</summary>
    private readonly string? tableProblem;

    /// <param name="upload">What "Upload to EDRefCard" does; null hides the button (previews).</param>
    internal ControlViewer(string title, string source, IReadOnlyList<TabNode> tabs, string? tableProblem, Func<Control, Task>? upload = null)
    {
        this.tabs = tabs;
        this.source = source;

        SuspendLayout();
        var searchLabel = new Label { Text = "Search:", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 4, 0) };
        var top = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(8, 4, 8, 0) };
        top.Controls.AddRange([this.search, this.hideUnbound, searchLabel]);
        if (upload != null)
        {
            // Right of "Hide unbound": docked controls added later sit further out.
            top.Height = 30;
            top.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            top.Controls.Add(this.upload);
            this.upload.Click += async (_, _) =>
            {
                this.upload.Enabled = false;
                try
                {
                    await upload(this);
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        this.upload.Enabled = true;
                    }
                }
            };
        }

        this.status.Padding = new Padding(8, 0, 8, 0);
        if (tableProblem != null)
        {
            this.status.ForeColor = SystemColors.GrayText;
        }

        var treeHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        treeHolder.Controls.Add(this.tree);
        Controls.AddRange([treeHolder, this.status, top]);

        this.search.TextChanged += (_, _) => fill();
        this.hideUnbound.CheckedChanged += (_, _) => fill();
        this.tree.KeyDown += tree_KeyDown;
        this.search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && this.tree.Nodes.Count > 0)
            {
                this.tree.Focus();
                this.tree.SelectedNode ??= this.tree.Nodes[0];
                e.Handled = true;
            }
        };

        Text = "Controls: " + title;
        ShowIcon = false;
        ShowInTaskbar = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 600);
        MinimumSize = new Size(360, 300);
        ResumeLayout(false);
        PerformLayout();

        this.tableProblem = tableProblem;
    }

    /// <summary>Filled once the window shows and the tree has its handle: nodes expanded before that show closed.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        fill();
    }

    /// <summary>
    /// Builds the tree for <paramref name="bindingsFolder"/> off the UI thread, then shows the viewer next to
    /// <paramref name="owner"/>. Never throws: what can't be read shows in the viewer.
    /// </summary>
    /// <param name="title">"Set HOTAS", "game's current bindings".</param>
    /// <param name="gameDir">The configured game folder, for the built-in presets and device names.</param>
    /// <param name="description">The description an EDRefCard upload starts with.</param>
    /// <param name="log">The console, for the upload.</param>
    /// <param name="deviceNames">The user's own device names (v0.12.1).</param>
    public static async Task ShowFor(Control owner, string title, string bindingsFolder, string? gameDir, string description, Action<string> log, NameMap deviceNames)
    {
        ControlNames names = ControlNames.Real;
        IReadOnlyList<TabNode> tabs = await Task.Run(() =>
        {
            string? schemes = PresetFiles.ControlSchemesFor(gameDir);
            DeviceNames devices = DeviceNames.Load(schemes, bindingsFolder).With(deviceNames, WindowsDeviceNames.Real, DeviceTable.Real);
            return ControlTree.Build(names, bindingsFolder, schemes, devices);
        });

        if (owner.IsDisposed || owner.FindForm() is not Form form || form.IsDisposed)
        {
            return;
        }

        var viewer = new ControlViewer(title, bindingsFolder, tabs, names.Problem,
            near => EdRefCardUpload.RunAsync(near, title, bindingsFolder, gameDir, description, log));
        double zoom = (form as MainForm)?.Zoom ?? 1.0;
        if (Math.Abs(zoom - 1.0) > 0.001)
        {
            // Docked controls follow the font (AutoScaleMode.Font); the window grows with it.
            viewer.Font = new Font(viewer.Font.FontFamily, (float)(viewer.Font.Size * zoom), viewer.Font.Style);
        }

        viewer.Show(form);
    }

    private void fill()
    {
        IReadOnlyList<TabNode> shown = ControlTree.Filter(this.tabs, this.search.Text, this.hideUnbound.Checked);
        bool searching = this.search.Text.Trim().Length > 0;
        int count = 0;
        var expand = new List<TreeNode>();

        this.tree.BeginUpdate();
        try
        {
            this.tree.Nodes.Clear();
            foreach (TabNode tab in shown)
            {
                TreeNode tabNode = this.tree.Nodes.Add(tab.Title);
                if (tab.Problem != null)
                {
                    tabNode.Nodes.Add(new TreeNode(tab.Problem) { ForeColor = SystemColors.GrayText });
                }

                foreach (SectionNode section in tab.Sections)
                {
                    TreeNode sectionNode = tabNode.Nodes.Add(section.Name);
                    foreach (ControlRow row in section.Controls)
                    {
                        count++;
                        sectionNode.Nodes.Add(new TreeNode(row.Text)
                        {
                            ToolTipText = row.RawName,
                            ForeColor = row.IsBound ? SystemColors.WindowText : SystemColors.GrayText,
                        });
                    }

                    if (searching)
                    {
                        expand.Add(sectionNode);
                    }
                }

                expand.Add(tabNode);
            }
        }
        finally
        {
            this.tree.EndUpdate();
        }

        foreach (TreeNode node in expand)
        {
            node.Expand();
        }

        if (this.tree.Nodes.Count > 0)
        {
            this.tree.Nodes[0].EnsureVisible();
        }

        this.status.Text = (searching || this.hideUnbound.Checked ? count + " controls match" : count + " controls")
            + "    " + (this.tableProblem ?? this.source);
    }

    /// <summary>Ctrl+C copies the selected line; Enter or a double-click opens or closes a group (the tree's own).</summary>
    private void tree_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.C && this.tree.SelectedNode is TreeNode node)
        {
            try
            {
                Clipboard.SetText(node.Text);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                // The clipboard is busy: nothing copied.
            }

            e.Handled = true;
        }
    }
}
