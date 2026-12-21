namespace ed_min_launcher_gui;

/// <summary>
/// The graphics viewer (v0.13): a graphics set's values (or the game's current ones) in sections, each as "name: value",
/// with a search box. Read-only: it never writes a file. Built in code with a docked layout, like
/// <see cref="ControlViewer"/>; modeless, so it can stay open next to the launcher.
/// </summary>
internal sealed class GraphicsViewer : Form
{
    private readonly GraphicsView view;
    private readonly TextBox search = new() { Dock = DockStyle.Fill, TabIndex = 0 };
    // ShowNodeToolTips here, not later: setting it recreates the tree's window, which closes every open node.
    private readonly TreeView tree = new() { Dock = DockStyle.Fill, HideSelection = false, ShowNodeToolTips = true, TabIndex = 1 };
    private readonly Label status = new() { Dock = DockStyle.Bottom, AutoEllipsis = true, Height = 20, TextAlign = ContentAlignment.MiddleLeft };
    private readonly string source;

    /// <summary>The row id to select on the first fill (from the Key settings tab); cleared by it, so a later search doesn't jump back.</summary>
    private string? focusId;

    internal GraphicsViewer(string title, string source, GraphicsView view, string? tableProblem, string? focus = null)
    {
        this.view = view;
        this.focusId = focus;
        this.source = string.Join("    ", new[] { view.QualitySource, view.Problem, tableProblem, source }.Where(p => !string.IsNullOrEmpty(p)));

        SuspendLayout();
        var searchLabel = new Label { Text = "Search:", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 4, 0) };
        var top = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(8, 4, 8, 0) };
        top.Controls.AddRange([this.search, searchLabel]);
        this.status.Padding = new Padding(8, 0, 8, 0);
        if (view.Problem != null || tableProblem != null)
        {
            this.status.ForeColor = SystemColors.GrayText;
        }

        var treeHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        treeHolder.Controls.Add(this.tree);
        Controls.AddRange([treeHolder, this.status, top]);

        this.search.TextChanged += (_, _) => fill();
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

        Text = "Graphics settings: " + title;
        ShowIcon = false;
        ShowInTaskbar = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 600);
        MinimumSize = new Size(320, 300);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>Opens the viewer for <paramref name="folder"/>, read off the UI thread, optionally at row <paramref name="focus"/>.</summary>
    public static async Task ShowFor(Control owner, AppStore store, string title, string folder, string? focus = null)
    {
        GraphicsNames names = GraphicsNames.Real;
        string? gameDir = store.Config.GameDir;
        GraphicsView view = await Task.Run(() => GraphicsSettings.Read(names, folder, gameDir));

        if (owner.IsDisposed || owner.FindForm() is not Form form || form.IsDisposed)
        {
            return;
        }

        var viewer = new GraphicsViewer(title, folder, view, names.Problem, focus);
        double zoom = (form as MainForm)?.Zoom ?? 1.0;
        if (Math.Abs(zoom - 1.0) > 0.001)
        {
            // Docked controls follow the font (AutoScaleMode.Font); the window grows with it.
            viewer.Font = new Font(viewer.Font.FontFamily, (float)(viewer.Font.Size * zoom), viewer.Font.Style);
        }

        viewer.Show(form);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        fill();
    }

    private void fill()
    {
        IReadOnlyList<GraphicsSection> shown = GraphicsSettings.Filter(this.view.Sections, this.search.Text);
        int count = 0;
        TreeNode? focusNode = null;

        this.tree.BeginUpdate();
        try
        {
            this.tree.Nodes.Clear();
            foreach (GraphicsSection section in shown)
            {
                TreeNode sectionNode = this.tree.Nodes.Add(section.Name);
                if (section.Problem != null)
                {
                    sectionNode.Nodes.Add(new TreeNode(section.Problem) { ForeColor = SystemColors.GrayText });
                }

                foreach (GraphicsRow row in section.Rows)
                {
                    count++;
                    var node = new TreeNode(row.Name + ": " + row.Value) { ToolTipText = row.File + ", " + row.Id[(row.Id.IndexOf(':', StringComparison.Ordinal) + 1)..] };
                    sectionNode.Nodes.Add(node);
                    if (focusNode == null && string.Equals(row.Id, this.focusId, StringComparison.Ordinal))
                    {
                        focusNode = node;
                    }
                }

                sectionNode.Expand();
            }
        }
        finally
        {
            this.tree.EndUpdate();
        }

        if (this.tree.Nodes.Count > 0)
        {
            this.tree.Nodes[0].EnsureVisible();
        }

        // Opened at a key setting: scrolls to it and selects it, on the first fill only (found or not).
        this.focusId = null;
        if (focusNode != null)
        {
            focusNode.EnsureVisible();
            this.tree.SelectedNode = focusNode;
            ActiveControl = this.tree;
        }

        bool searching = this.search.Text.Trim().Length > 0;
        this.status.Text = (searching ? count + " settings match" : count + " settings") + "    " + this.source;
    }

    /// <summary>Ctrl+C copies the selected line.</summary>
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
