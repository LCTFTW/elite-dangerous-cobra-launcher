namespace ed_min_launcher_gui;

/// <summary>
/// The Primary bindings tab's "Edit list" window (v0.12.3): every control of <c>controls.json</c> as a checkbox in a tree
/// by in-game tab and section (an axis paired with its buttons is one), a search box, and Defaults / OK / Cancel.
/// Ticking a tab or section ticks everything under it that is shown. Returns the chosen ids. The logic is in
/// <see cref="PrimaryBindings"/>; this is the UI only. Built in code, docked, so it can be resized.
/// </summary>
internal sealed class PrimaryControlsDialog : Form
{
    private readonly IReadOnlyList<PrimaryAction> catalog;
    private readonly IReadOnlyList<string> defaults;
    private readonly HashSet<string> chosen;
    private readonly TextBox search = new() { Dock = DockStyle.Fill, TabIndex = 0 };

    // CheckBoxes and ShowNodeToolTips here, not later: setting them recreates the tree's window.
    private readonly TreeView tree = new() { Dock = DockStyle.Fill, CheckBoxes = true, HideSelection = false, ShowNodeToolTips = true, TabIndex = 1 };
    private readonly Label count = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };

    /// <summary>True while the code sets checkboxes, so AfterCheck doesn't act on its own changes.</summary>
    private bool filling;

    private PrimaryControlsDialog(IReadOnlyList<PrimaryAction> catalog, IReadOnlyList<string> defaults, IEnumerable<string> chosen, bool saves)
    {
        this.catalog = catalog;
        this.defaults = defaults;
        this.chosen = new HashSet<string>(chosen, StringComparer.Ordinal);

        SuspendLayout();
        var searchLabel = new Label { Text = "Search:", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 4, 0) };
        var top = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(8, 4, 8, 0) };
        top.Controls.AddRange([this.search, searchLabel]);

        var note = new Label
        {
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            ForeColor = SystemColors.GrayText,
            Text = saves
                ? "One list for every bindings set, saved in Cobra Launcher's settings."
                : "This is a second window: the list applies here until it closes, and isn't saved.",
        };
        var defaultsButton = new Button { Text = "Defaults", AutoSize = true, Dock = DockStyle.Left, TabIndex = 2 };
        var ok = new Button { Text = "OK", Size = new Size(75, 23), Dock = DockStyle.Right, TabIndex = 3, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Size = new Size(75, 23), Dock = DockStyle.Right, TabIndex = 4, DialogResult = DialogResult.Cancel };
        // At the bottom edge, the note filling what's left: fixed heights came out cut off at high display scaling.
        var buttons = new Panel { Dock = DockStyle.Bottom, Height = 23 };
        // Docking goes from the last child to the first: Cancel at the far right, then a gap and OK; Defaults, the count.
        buttons.Controls.AddRange([this.count, new Panel { Dock = DockStyle.Left, Width = 8 }, defaultsButton, ok, new Panel { Dock = DockStyle.Right, Width = 6 }, cancel]);
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(8, 4, 8, 8) };
        bottom.Controls.AddRange([note, buttons]);

        var treeHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 0) };
        treeHolder.Controls.Add(this.tree);
        Controls.AddRange([treeHolder, bottom, top]);
        AcceptButton = ok;
        CancelButton = cancel;

        this.search.TextChanged += (_, _) => fill();
        this.tree.AfterCheck += tree_AfterCheck;
        defaultsButton.Click += (_, _) =>
        {
            this.chosen.Clear();
            this.chosen.UnionWith(this.defaults);
            fill();
        };

        Text = "Primary bindings";
        ShowIcon = false;
        ShowInTaskbar = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(440, 560);
        MinimumSize = new Size(320, 300);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>The ids ticked when OK was pressed.</summary>
    private IReadOnlyList<string> Chosen => [.. this.chosen];

    /// <summary>
    /// Shows the window with <paramref name="chosen"/> ticked. Returns the ticked ids for OK, or null for Cancel.
    /// </summary>
    /// <param name="saves">False in a secondary window: the note says the list isn't saved.</param>
    public static IReadOnlyList<string>? Ask(Control near, IReadOnlyList<PrimaryAction> catalog, IReadOnlyList<string> defaults, IEnumerable<string> chosen, bool saves)
    {
        using var dialog = new PrimaryControlsDialog(catalog, defaults, chosen, saves);
        Form? nearForm = near.FindForm();
        double zoom = (nearForm as MainForm ?? nearForm?.Owner as MainForm)?.Zoom ?? 1.0;
        if (Math.Abs(zoom - 1.0) > 0.001)
        {
            // Docked controls follow the font (AutoScaleMode.Font), like the control viewer.
            dialog.Font = new Font(dialog.Font.FontFamily, (float)(dialog.Font.Size * zoom), dialog.Font.Style);
        }

        return dialog.ShowDialog(Ui.OwnerOf(near)) == DialogResult.OK ? dialog.Chosen : null;
    }

    /// <summary>Filled once the window shows and the tree has its handle: nodes expanded before that show closed.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        fill();
        this.search.Focus();
    }

    /// <summary>
    /// The tree for the search: tabs, sections and actions, ticked as chosen; a tab or section is ticked when all its
    /// actions are. Searching opens everything; otherwise the tabs and sections with a ticked action are open.
    /// </summary>
    private void fill()
    {
        IReadOnlyList<PrimaryAction> shown = PrimaryBindings.Filter(this.catalog, this.search.Text);
        bool searching = this.search.Text.Trim().Length > 0;
        var expand = new List<TreeNode>();
        this.filling = true;
        this.tree.BeginUpdate();
        try
        {
            this.tree.Nodes.Clear();
            foreach (IGrouping<string, PrimaryAction> tab in shown.GroupBy(a => a.TabId, StringComparer.Ordinal))
            {
                TreeNode tabNode = this.tree.Nodes.Add(tab.First().Tab);
                foreach (IGrouping<string, PrimaryAction> section in tab.GroupBy(a => a.Section, StringComparer.Ordinal))
                {
                    TreeNode sectionNode = tabNode.Nodes.Add(section.Key);
                    foreach (PrimaryAction action in section)
                    {
                        sectionNode.Nodes.Add(new TreeNode(action.Name)
                        {
                            Tag = action.Id,
                            Checked = this.chosen.Contains(action.Id),
                            ToolTipText = string.Join(", ", action.Controls),
                        });
                    }

                    sectionNode.Checked = allChecked(sectionNode);
                    if (searching || sectionNode.Nodes.Cast<TreeNode>().Any(n => n.Checked))
                    {
                        expand.Add(sectionNode);
                    }
                }

                tabNode.Checked = allChecked(tabNode);
                if (searching || expand.Any(n => n.Parent == tabNode))
                {
                    expand.Add(tabNode);
                }
            }
        }
        finally
        {
            this.tree.EndUpdate();
            this.filling = false;
        }

        foreach (TreeNode node in expand)
        {
            node.Expand();
        }

        if (this.tree.Nodes.Count > 0)
        {
            this.tree.Nodes[0].EnsureVisible();
        }

        showCount();
    }

    private static bool allChecked(TreeNode parent) => parent.Nodes.Count > 0 && parent.Nodes.Cast<TreeNode>().All(n => n.Checked);

    /// <summary>An action changes the list; a tab or section ticks or clears everything under it. Then the parents follow.</summary>
    private void tree_AfterCheck(object? sender, TreeViewEventArgs e)
    {
        if (this.filling || e.Node == null)
        {
            return;
        }

        this.filling = true;
        try
        {
            setChecked(e.Node, e.Node.Checked);
            for (TreeNode? parent = e.Node.Parent; parent != null; parent = parent.Parent)
            {
                parent.Checked = allChecked(parent);
            }
        }
        finally
        {
            this.filling = false;
        }

        showCount();
    }

    private void setChecked(TreeNode node, bool on)
    {
        node.Checked = on;
        if (node.Tag is string id)
        {
            if (on)
            {
                this.chosen.Add(id);
            }
            else
            {
                this.chosen.Remove(id);
            }
        }

        foreach (TreeNode child in node.Nodes)
        {
            setChecked(child, on);
        }
    }

    private void showCount() => this.count.Text = this.chosen.Count == 1 ? "1 control chosen" : this.chosen.Count + " controls chosen";
}
