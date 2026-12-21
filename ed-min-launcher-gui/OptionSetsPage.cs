using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>
/// One Configuration sub-tab for a kind of options sets (Bindings, Graphics): the set list and its buttons. The swap
/// around each run lives in <see cref="OptionsSwapRunner"/>; the list refreshes when its restore finishes. The list on
/// the left (Bindings v0.12.2, Graphics v0.13), on the right two tabs for the selected set: its primary bindings
/// (v0.12.3, <see cref="PrimaryBindings"/>) or key graphics settings (v0.13, <see cref="GraphicsSettings"/>), and its
/// versions (<see cref="SetVersions"/>).
/// Built in code so both tabs share it. UI thread only; set file work runs on a worker thread through <c>busy</c>.
/// </summary>
internal sealed class OptionSetsPage
{
    /// <summary>The designer width of the Configuration sub-tab pages (797 at 100%).</summary>
    private const int DesignedPageWidth = 797;

    /// <summary>The Primary bindings tab's Edit list button height, in 100% units: a little lower than the others (owner, rc4).</summary>
    internal const int EditListHeight = 20;

    /// <summary>Where the right pane starts, in 100% units; the set list ends 6 before it.</summary>
    private const int PaneLeft = 340;

    private readonly TabPage page;
    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly OptionSets sets;
    private readonly ListBox list;

    /// <summary>The versions pane (v0.12.2; on the Graphics page too since v0.13).</summary>
    private readonly SetVersions versions;
    private readonly ListView versionsList;
    private readonly Label versionsStatus;
    private readonly Button[] versionButtons;

    /// <summary>Raised by every versions refresh, so a slower earlier one doesn't overwrite a newer one.</summary>
    private int versionsGeneration;

    /// <summary>The primary bindings tab (Bindings only, v0.12.3); null on the Graphics page.</summary>
    private readonly ListView? primaryList;
    private readonly Label? primaryStatus;

    /// <summary>Raised by every primary refresh, like <see cref="versionsGeneration"/>.</summary>
    private int primaryGeneration;

    /// <summary>The set the primary list shows (null: none), so a double-click opens that one even while a newer refresh runs.</summary>
    private string? primarySet;

    /// <summary>The key settings tab (Graphics only, v0.13); null on the Bindings page.</summary>
    private readonly ListView? keyList;
    private readonly Label? keyStatus;

    /// <summary>Raised by every key settings refresh, like <see cref="versionsGeneration"/>.</summary>
    private int keyGeneration;

    /// <summary>The set the key settings list shows (null: none), like <see cref="primarySet"/>.</summary>
    private string? keySet;

    /// <summary>True while <see cref="RefreshList"/> rebinds the list: its selection events don't refresh the pane, RefreshList does once.</summary>
    private bool rebinding;

    /// <summary>The shown set is linked in for a running game: no restore.</summary>
    private bool versionsInUse;

    /// <summary>Lower case, plural, for messages: "bindings", "graphics settings".</summary>
    private readonly string noun;

    /// <summary>Example set names for the save prompt, e.g. "HOTAS or Keyboard".</summary>
    private readonly string exampleNames;

    /// <param name="page">The empty tab page to fill.</param>
    /// <param name="runner">The swap for this kind; the list refreshes after its restores.</param>
    /// <param name="noun">Lower case and plural, for buttons and messages: "bindings", "graphics settings".</param>
    /// <param name="example">Example set names for the save prompt, e.g. "HOTAS or Keyboard".</param>
    /// <param name="info">The explanation shown above the list.</param>
    public OptionSetsPage(TabPage page, OptionsSwapRunner runner, AppStore store, Action<string> log, string noun, string example, string info)
    {
        this.page = page;
        this.store = store;
        this.log = log;
        this.noun = noun;
        this.exampleNames = example;
        Swap = runner.Swap;
        this.sets = new OptionSets(Swap);
        runner.Restored += () => RefreshList();

        // Laid out in 100% units (the designed page is 797x523), then scaled by the factor the page already got from
        // Windows' display scaling (CodeLayout, docs/gotchas.md).
        float factor = CodeLayout.Factor(page.ClientSize.Width, DesignedPageWidth);
        int width = DesignedPageWidth;
        int height = CodeLayout.Unscaled(page.ClientSize.Height, factor);

        // Row 1: what you do with sets, Save and Load first (owner, 2026-12-08). Row 2: the two folders.
        // Placed straight on the page: a FlowLayoutPanel starts at 200x100 and doesn't shrink, so it hid row 2 and the label.
        Font font = page.Font;
        // v0.12: the control viewer for bindings (the EDRefCard upload is in the viewer, owner, 2026-12-19); v0.13: the
        // graphics viewer in the same places.
        bool bindings = Kind == OptionsKind.Bindings;
        string viewSet = bindings ? "View controls" : "View settings";
        Button[] row1 = CodeLayout.PlaceRow(6, 6, font, factor, 100,
        [
            Ui.NewButton("Save current " + noun + " as", save_Click),
            Ui.NewButton("Load into game", load_Click),
            Ui.NewButton("Rename", rename_Click),
            Ui.NewButton(viewSet, viewSet_Click),
        ]);
        Button[] row2 = CodeLayout.PlaceRow(6, 35, font, factor, 100,
        [
            Ui.NewButton("Open sets folder", openSets_Click),
            Ui.NewButton("Open game folder", openGame_Click),
            Ui.NewButton(bindings ? "View active controls" : "View active settings", viewGame_Click),
        ]);
        Button[] delete = CodeLayout.PlaceRow(6, 6, font, factor, 121, Ui.NewButton("Delete selected", delete_Click));
        CodeLayout.AlignRight(width - 6, delete);

        var label = new Label
        {
            Location = new Point(7, 64),
            Size = new Size(width - 13, 30),
            Text = info,
        };

        this.list = new ListBox
        {
            FormattingEnabled = true,
            IntegralHeight = false,
            Location = new Point(7, 97),
            Size = new Size(PaneLeft - 6 - 13, height - 103),
        };

        this.versions = new SetVersions(Swap);
        this.versionButtons =
        [
            Ui.NewButton("Save version", saveVersion_Click),
            Ui.NewButton("Restore", restoreVersion_Click),
            Ui.NewButton("Delete", deleteVersion_Click),
            Ui.NewButton("Open folder", openVersion_Click),
        ];
        // Until the first refresh has a set to show (showVersions enables them).
        foreach (Button button in this.versionButtons)
        {
            button.Enabled = false;
        }

        TabControl pane = buildPane(font, factor, new Rectangle(PaneLeft, 97, width - 6 - PaneLeft, height - 103), bindings, out this.versionsList, out this.versionsStatus);
        if (bindings)
        {
            this.primaryList = pane.TabPages[0].Controls.OfType<ListView>().Single();
            this.primaryStatus = pane.TabPages[0].Controls.OfType<Label>().Single();
        }
        else
        {
            this.keyList = pane.TabPages[0].Controls.OfType<ListView>().Single();
            this.keyStatus = pane.TabPages[0].Controls.OfType<Label>().Single();
        }

        this.list.SelectedIndexChanged += (_, _) =>
        {
            if (!this.rebinding)
            {
                refreshPane();
            }
        };
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(viewSet, null, viewSet_Click);
            this.list.ContextMenuStrip = menu;
            // A right-click selects the set under the mouse first, so the menu acts on it; one on empty space selects
            // nothing, so the menu never acts on a set that was selected before.
            this.list.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    this.list.SelectedIndex = this.list.IndexFromPoint(e.Location);
                }
            };
            page.Disposed += (_, _) => menu.Dispose();
        }

        // No anchors: the window zoom lays out every control from its snapshot (docs/gotchas.md).
        Control[] controls = [.. row1, .. row2, .. delete, label, this.list, pane];
        CodeLayout.Scale(factor, controls);
        page.Controls.AddRange(controls);
    }

    public OptionsSwap Swap { get; }

    /// <summary>The right pane's tab control: Primary bindings or Key settings, then Versions. For layout tests.</summary>
    internal TabControl? Pane { get; private set; }

    public OptionsKind Kind => Swap.Kind;

    private bool closing => this.page.IsDisposed || this.page.Disposing;

    /// <summary>The set names, or none if the folder can't be read (the error goes to the console).</summary>
    public IReadOnlyList<string> ListSets()
    {
        try
        {
            return this.sets.List();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            this.log("Couldn't read the " + this.noun + " sets in " + Swap.SetsFolder + ": " + ex.Message);
            return [];
        }
    }

    /// <summary>The sets, each with the profiles that use it. Keeps the selection, or selects <paramref name="select"/>.</summary>
    public void RefreshList(string? select = null)
    {
        if (this.closing)
        {
            return;
        }

        string? linked = Swap.LinkedSet();
        List<KeyValuePair<string, string>> items = ListSets()
            .Select(set =>
            {
                IReadOnlyList<string> usedBy = this.store.ProfilesUsingSet(Kind, set);
                string text = set
                    + (usedBy.Count > 0 ? "    (profiles: " + string.Join(", ", usedBy) + ")" : "    (no profile uses it)")
                    + (string.Equals(set, linked, StringComparison.OrdinalIgnoreCase) ? "    [linked in for the running game]" : "");
                return new KeyValuePair<string, string>(set, text);
            })
            .ToList();

        select ??= selectedSet();
        // Rebinding fires SelectedIndexChanged several times; the pane is refreshed once, below.
        this.rebinding = true;
        try
        {
            this.list.DataSource = null;
            this.list.DisplayMember = "Value";
            this.list.ValueMember = "Key";
            this.list.DataSource = items;
            int index = items.FindIndex(i => string.Equals(i.Key, select, StringComparison.OrdinalIgnoreCase));

            // Use the control's own Items.Count, not our list: a list that isn't bound to the form any more (while closing) stays empty.
            int count = this.list.Items.Count;
            this.list.SelectedIndex = index >= 0 && index < count ? index : count > 0 ? 0 : -1;
        }
        finally
        {
            this.rebinding = false;
        }

        // Also when the selection stayed: a launch that just ended may have added a version or changed the set.
        refreshPane();
    }

    /// <summary>Both tabs of the right pane, for the selected set.</summary>
    private void refreshPane()
    {
        RefreshFirstTab();
        RefreshVersions();
    }

    /// <summary>The pane's first tab: primary bindings or key settings, whichever the page has. Also after the game folder changes (built-in presets).</summary>
    public void RefreshFirstTab()
    {
        RefreshPrimary();
        RefreshKey();
    }

    private string? selectedSet() => this.list.SelectedValue as string;

    private async void save_Click(object? sender, EventArgs e)
    {
        string title = "Save current " + this.noun;
        string? name = NamePrompt.Ask(Ui.OwnerOf(this.page), title, "Name for the new set (for example " + this.exampleNames + "):", "", n => this.sets.CheckName(n));
        if (name == null)
        {
            return;
        }

        string? saved = await busy(title, () => this.sets.SaveCurrentAs(name));
        if (saved != null)
        {
            RefreshList(saved);
        }
    }

    private async void rename_Click(object? sender, EventArgs e)
    {
        string title = "Rename " + this.noun + " set";
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", title);
            return;
        }

        string? name = NamePrompt.Ask(Ui.OwnerOf(this.page), title, "New name for " + set + ":", set, n => this.sets.CheckName(n, renaming: set));
        if (name == null || name == set)
        {
            return;
        }

        string? renamed = await busy(title, () => this.sets.Rename(set, name));
        if (renamed == null)
        {
            RefreshList();
            return;
        }

        try
        {
            this.store.RenameSet(Kind, set, renamed);
        }
        catch (IOException ex)
        {
            // The profiles still name the old set, so the folder goes back too.
            string? back = await busy(title, () => this.sets.Rename(renamed, set), quiet: true);
            Ui.Warn(this.page, ex.Message + (back != null
                ? " Set " + set + " keeps its old name."
                : " The set is now called " + renamed + ", but profiles still use " + set + ": rename it back by hand."), title);
            RefreshList(back ?? renamed);
            return;
        }

        RefreshList(renamed);
    }

    private async void delete_Click(object? sender, EventArgs e)
    {
        string title = "Delete " + this.noun + " set";
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", title);
            return;
        }

        IReadOnlyList<string> usedBy = this.store.ProfilesUsingSet(Kind, set);
        if (usedBy.Count > 0)
        {
            Ui.Info(this.page, "Set " + set + " is used by profiles: " + string.Join(", ", usedBy) + ". Pick another set in those profiles first.", title);
            return;
        }

        if (!Ui.Confirm(this.page, "Delete " + this.noun + " set " + set + "? Its versions move to " + Swap.DeletedBackupsFolder + ". This can't be undone.", title))
        {
            return;
        }

        await busy(title, () =>
        {
            this.sets.Delete(set);
            return set;
        });
        RefreshList();
    }

    private async void load_Click(object? sender, EventArgs e)
    {
        string title = "Load " + this.noun + " into the game";
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", title);
            return;
        }

        DialogResult answer = MessageBox.Show(Ui.OwnerOf(this.page),
            "Replace the game's own " + this.noun + " with set " + set + "? This is for good, also for profiles set to \"Don't switch\" "
            + "and for launches outside this launcher. The current " + this.noun + " are backed up to " + Swap.GameBackupsFolder + " first.",
            title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        string? backup = await busy(title, () => Swap.LoadIntoGame(set));
        if (backup == null || this.closing)
        {
            return;
        }

        string done = "Loaded " + this.noun + " set " + set + " into the game. The game's previous " + this.noun + " are in " + backup + ".";
        this.log(done);
        Ui.Info(this.page, done, title);
    }

    /// <summary>The folder with all sets, not the selected one (owner, 2026-12-08).</summary>
    private void openSets_Click(object? sender, EventArgs e)
    {
        string folder = Swap.SetsFolder;
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Ui.Info(this.page, "Couldn't create " + folder + ": " + ex.Message, "Open sets folder");
            return;
        }

        Ui.OpenInExplorer(this.page, folder);
    }

    /// <summary>The game's own folder (e.g. Options\Bindings). Never created here: that folder is the game's.</summary>
    private void openGame_Click(object? sender, EventArgs e)
    {
        string folder = Swap.GameFolder;
        if (!Directory.Exists(folder))
        {
            Ui.Info(this.page, "The game's " + this.noun + " folder doesn't exist yet: " + folder
                + Environment.NewLine + "Elite creates it once you change a setting in game.", "Open game folder");
            return;
        }

        string? linked = Swap.LinkedSet();
        if (linked != null)
        {
            this.log(Kind.FolderName + " set " + linked + " is linked in for the running game, so the game folder shows that set's files.");
        }

        Ui.OpenInExplorer(this.page, folder);
    }

    /// <summary>The control viewer (v0.12) or graphics viewer (v0.13) for the selected set. Read-only.</summary>
    private async void viewSet_Click(object? sender, EventArgs e)
    {
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", Kind == OptionsKind.Bindings ? "View controls" : "View settings");
            return;
        }

        if (Kind == OptionsKind.Bindings)
        {
            await ControlViewer.ShowFor(this.page, this.store, "set " + set, Swap.SetFolder(set), set, this.log);
        }
        else
        {
            await GraphicsViewer.ShowFor(this.page, this.store, "set " + set, Swap.SetFolder(set));
        }
    }

    /// <summary>The graphics viewer for the set the key settings list shows, at the selected row (v0.13). Read-only.</summary>
    private async void viewKey_Click(object? sender, EventArgs e)
    {
        // The set the list was built for, not the selection: a newer refresh may still be reading another set.
        string? set = this.keySet;
        if (set == null || this.keyList is not { SelectedItems.Count: > 0 } list || list.SelectedItems[0].Tag is not KeyRow row)
        {
            return;
        }

        await GraphicsViewer.ShowFor(this.page, this.store, "set " + set, Swap.SetFolder(set), row.FocusId);
    }

    /// <summary>The control viewer for the set the primary list shows, at the selected row's control (v0.12.3). Read-only.</summary>
    private async void viewPrimary_Click(object? sender, EventArgs e)
    {
        // The set the list was built for, not the selection: a newer refresh may still be reading another set.
        string? set = this.primarySet;
        if (set == null || this.primaryList is not { SelectedItems.Count: > 0 } list || list.SelectedItems[0].Tag is not PrimaryRow row)
        {
            return;
        }

        await ControlViewer.ShowFor(this.page, this.store, "set " + set, Swap.SetFolder(set), set, this.log, row.FocusControl);
    }

    /// <summary>
    /// The control viewer (v0.12) or graphics viewer (v0.13) for the game's own folder, or the set linked in for a
    /// running game.
    /// </summary>
    private async void viewGame_Click(object? sender, EventArgs e)
    {
        bool bindings = Kind == OptionsKind.Bindings;
        string folder = Swap.GameFolder;
        if (!Directory.Exists(folder))
        {
            Ui.Info(this.page, "The game's " + (bindings ? "bindings" : "graphics") + " folder doesn't exist yet: " + folder + Environment.NewLine
                + "Elite creates it once you change a setting in game.", bindings ? "View active controls" : "View active settings");
            return;
        }

        string? linked = Swap.LinkedSet();
        if (!bindings)
        {
            await GraphicsViewer.ShowFor(this.page, this.store, linked == null ? "game's current settings" : "game's current settings (set " + linked + " is linked in)", folder);
            return;
        }

        await ControlViewer.ShowFor(this.page, this.store, linked == null ? "game's current bindings" : "game's current bindings (set " + linked + " is linked in)",
            folder, linked ?? "", this.log);
    }

    /// <summary>
    /// The right half of the page: a tab control with Primary bindings (v0.12.3) or Key settings (v0.13), first and
    /// selected, and Versions (v0.12.2). Laid out in 100% units like the rest of the page.
    /// </summary>
    private TabControl buildPane(Font font, float factor, Rectangle bounds, bool bindings, out ListView versionsList, out Label status)
    {
        var tabs = new TabControl { Bounds = bounds };
        // An unshown TabControl leaves its page at 200x100 (docs/gotchas.md): give each page the size it gets once shown.
        TabPage newPage(string text) => new(text)
        {
            Location = new Point(4, 24),
            Size = new Size(bounds.Width - 8, bounds.Height - 28),
            UseVisualStyleBackColor = !Application.IsDarkModeEnabled,
        };

        TabPage first = newPage(bindings ? "Primary bindings" : "Key settings");
        tabs.TabPages.Add(first);
        if (bindings)
        {
            buildPrimaryTab(first, font, factor);
        }
        else
        {
            buildKeyTab(first, factor);
        }

        var tab = newPage("Versions");
        tabs.TabPages.Add(tab);
        int innerWidth = tab.Width;

        Button[] row = CodeLayout.PlaceRow(6, 6, font, factor, 75, this.versionButtons);
        status = new Label
        {
            Location = new Point(7, 35),
            Size = new Size(innerWidth - 13, 30),
        };
        versionsList = new ListView
        {
            FullRowSelect = true,
            HideSelection = false,
            Location = new Point(7, 68),
            MultiSelect = false,
            ShowItemToolTips = true,
            Size = new Size(innerWidth - 13, tab.Height - 74),
            View = View.Details,
        };
        // Column widths aren't scaled by Control.Scale: scale them here (the window zoom takes it from there).
        versionsList.Columns.Add("When", CodeLayout.Scaled(95, factor));
        versionsList.Columns.Add("Why", CodeLayout.Scaled(190, factor));
        versionsList.Columns.Add("Note", CodeLayout.Scaled(innerWidth - 13 - 95 - 190 - 25, factor));
        versionsList.SelectedIndexChanged += (_, _) => updateVersionButtons();
        versionsList.DoubleClick += openVersion_Click;

        tab.Controls.AddRange([.. row, status, versionsList]);
        Pane = tabs;
        return tabs;
    }

    /// <summary>
    /// The Primary bindings tab (v0.12.3): a status line and a list (Control, Bound to), with a heading row per
    /// in-game tab when the list spans several.
    /// Read-only; double-click or Enter opens the viewer at the control.
    /// </summary>
    private void buildPrimaryTab(TabPage tab, Font font, float factor)
    {
        int innerWidth = tab.Width;
        // Edit list under the list, a little lower than the other buttons (owner, rc4).
        Button[] row = CodeLayout.PlaceRow(6, tab.Height - 6 - EditListHeight, font, factor, 75, Ui.NewButton("Edit list", editPrimary_Click));
        foreach (Button button in row)
        {
            button.Height = EditListHeight;
        }

        var status = new Label
        {
            Location = new Point(7, 6),
            Size = new Size(innerWidth - 13, 30),
            Text = "Select a set to see its primary bindings.",
        };
        var list = new ListView
        {
            FullRowSelect = true,
            HideSelection = false,
            Location = new Point(7, 39),
            MultiSelect = false,
            ShowItemToolTips = true,
            Size = new Size(innerWidth - 13, tab.Height - 39 - 6 - EditListHeight - 6),
            View = View.Details,
        };
        // Column widths aren't scaled by Control.Scale: scale them here (the window zoom takes it from there).
        list.Columns.Add("Control", CodeLayout.Scaled(150, factor));
        list.Columns.Add("Bound to", CodeLayout.Scaled(innerWidth - 13 - 150 - 25, factor));
        list.DoubleClick += viewPrimary_Click;
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                viewPrimary_Click(null, EventArgs.Empty);
            }
        };
        tab.Controls.AddRange([.. row, status, list]);
    }

    /// <summary>
    /// "Edit list" (v0.12.3): the window with a checkbox per control; OK saves the list for every set (null when it is
    /// the defaults) and redraws the tab. In a secondary window the list applies until it closes (the store doesn't save).
    /// </summary>
    private void editPrimary_Click(object? sender, EventArgs e)
    {
        const string title = "Primary bindings";
        ControlNames names = ControlNames.Real;
        IReadOnlyList<PrimaryAction> catalog = PrimaryBindings.Catalog(names);
        if (catalog.Count == 0)
        {
            Ui.Info(this.page, "There are no controls to choose from: " + (names.Problem ?? ControlNames.FileName + " has none."), title);
            return;
        }

        IReadOnlyList<string> defaults = PrimaryBindings.Defaults(names);
        IReadOnlyList<string>? picked = PrimaryControlsDialog.Ask(this.page, catalog, defaults, this.store.Config.PrimaryControls ?? defaults, !this.store.ReadOnly);
        if (picked == null)
        {
            return;
        }

        NameList? save = PrimaryBindings.ToSave(names, picked);
        if (Equals(save, this.store.Config.PrimaryControls))
        {
            return;
        }

        if (Ui.TrySave(this.page, title, () => this.store.UpdateConfig(c => c with { PrimaryControls = save }), log: this.log))
        {
            RefreshPrimary();
        }
    }

    /// <summary>"Not bound" rows (v0.12.3): orange that reads on the light and the dark list background.</summary>
    private static Color WarningText => Application.IsDarkModeEnabled ? Color.FromArgb(255, 160, 90) : Color.FromArgb(176, 64, 0);

    /// <summary>
    /// Reads the selected set's primary bindings off the UI thread (the viewer's tree, <see cref="ControlViewer.LoadTree"/>)
    /// and shows them. Never throws: what can't be read is the status line.
    /// </summary>
    public async void RefreshPrimary()
    {
        if (this.primaryList == null || this.primaryStatus == null || this.closing)
        {
            return;
        }

        int generation = ++this.primaryGeneration;
        string? set = selectedSet();
        if (set == null)
        {
            showPrimary(null, [], "Select a set to see its primary bindings.");
            return;
        }

        ControlNames names = ControlNames.Real;
        string? gameDir = this.store.Config.GameDir;
        NameMap yours = this.store.Config.DeviceNames;
        NameList? chosen = this.store.Config.PrimaryControls;
        string folder = Swap.SetFolder(set);
        IReadOnlyList<PrimaryGroup> groups = [];
        string text;
        try
        {
            groups = await Task.Run(() => PrimaryBindings.Build(names, ControlViewer.LoadTree(names, gameDir, yours, folder).Tabs, chosen));
            text = groups.Count == 0 ? "No primary bindings chosen: pick some with Edit list." + (names.Problem == null ? "" : " " + names.Problem)
                : !PrimaryBindings.AnyRows(groups) ? "The bindings of set " + set + " couldn't be read (below)."
                : PrimaryBindings.Summary(groups) + " in set " + set + ". Double-click one to see it in the viewer."
                    + (names.Problem == null ? "" : " " + names.Problem);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            text = "Couldn't read the bindings of set " + set + ": " + ex.Message;
        }

        if (generation != this.primaryGeneration || this.closing)
        {
            return;
        }

        showPrimary(set, groups, text);
    }

    private void showPrimary(string? set, IReadOnlyList<PrimaryGroup> groups, string status)
    {
        ListView list = this.primaryList!;
        this.primaryStatus!.Text = status;
        this.primarySet = set;
        list.BeginUpdate();
        list.Items.Clear();
        foreach (PrimaryGroup group in groups)
        {
            // A heading row only when there are several groups (the shipped list is Ship only). Not ListView groups:
            // their blue headings were hard to read (owner, rc2).
            if (groups.Count > 1)
            {
                list.Items.Add(new ListViewItem([group.Name, ""]) { ForeColor = SystemColors.ControlText, BackColor = SystemColors.Control });
            }

            if (group.Problem != null)
            {
                list.Items.Add(new ListViewItem([group.Problem, ""]) { ForeColor = SystemColors.GrayText, ToolTipText = group.Problem });
                continue;
            }

            foreach (PrimaryRow row in group.Rows)
            {
                // The Bound to column is a sub-item, which ShowItemToolTips doesn't cover on its own.
                list.Items.Add(new ListViewItem([row.Name, row.Bindings])
                {
                    Tag = row,
                    ToolTipText = row.Name + ": " + row.Bindings,
                    ForeColor = row.IsBound ? SystemColors.WindowText : WarningText,
                });
            }
        }

        list.EndUpdate();
    }

    /// <summary>
    /// The Key settings tab (v0.13): a status line and a list (Setting, Value) of the values that tell graphics sets
    /// apart. Read-only; double-click or Enter opens the graphics viewer at the setting.
    /// </summary>
    private void buildKeyTab(TabPage tab, float factor)
    {
        int innerWidth = tab.Width;
        var status = new Label
        {
            Location = new Point(7, 6),
            Size = new Size(innerWidth - 13, 30),
            Text = "Select a set to see its key settings.",
        };
        var list = new ListView
        {
            FullRowSelect = true,
            HideSelection = false,
            Location = new Point(7, 39),
            MultiSelect = false,
            ShowItemToolTips = true,
            Size = new Size(innerWidth - 13, tab.Height - 39 - 6),
            View = View.Details,
        };
        // Column widths aren't scaled by Control.Scale: scale them here (the window zoom takes it from there).
        list.Columns.Add("Setting", CodeLayout.Scaled(150, factor));
        list.Columns.Add("Value", CodeLayout.Scaled(innerWidth - 13 - 150 - 25, factor));
        list.DoubleClick += viewKey_Click;
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                viewKey_Click(null, EventArgs.Empty);
            }
        };
        tab.Controls.AddRange([status, list]);
    }

    /// <summary>
    /// Reads the selected graphics set off the UI thread (<see cref="GraphicsSettings.Read"/>) and shows its key
    /// settings. Never throws: what can't be read is the status line.
    /// </summary>
    public async void RefreshKey()
    {
        if (this.keyList == null || this.keyStatus == null || this.closing)
        {
            return;
        }

        int generation = ++this.keyGeneration;
        string? set = selectedSet();
        if (set == null)
        {
            showKey(null, [], "Select a set to see its key settings.");
            return;
        }

        GraphicsNames names = GraphicsNames.Real;
        string? gameDir = this.store.Config.GameDir;
        string folder = Swap.SetFolder(set);
        IReadOnlyList<KeyRow> rows = [];
        string text;
        try
        {
            GraphicsView view = await Task.Run(() => GraphicsSettings.Read(names, folder, gameDir));
            rows = view.Sections.Count == 0 ? [] : GraphicsSettings.Key(names, view);
            text = KeyStatus(set, view, names.Problem);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            text = "Couldn't read the graphics settings of set " + set + ": " + ex.Message;
        }

        if (generation != this.keyGeneration || this.closing)
        {
            return;
        }

        showKey(set, rows, text);
    }

    /// <summary>The Key settings tab's status line for a read set (v0.13): the preset and where its quality values came from, then problems.</summary>
    internal static string KeyStatus(string set, GraphicsView view, string? tableProblem)
    {
        string? quality = view.Sections.FirstOrDefault(s => s.Problem != null)?.Problem;
        string text = view.QualitySource != null ? "Set " + set + ": " + view.QualitySource + "."
            : view.PresetName != null ? "Set " + set + ": preset " + view.PresetName + "."
            : "Set " + set + ".";
        string? hint = view.Sections.Count > 0 ? "Double-click one to see it in the viewer." : null;
        return string.Join(" ", new[] { text, hint, view.Problem, quality, tableProblem }.Where(p => !string.IsNullOrEmpty(p)));
    }

    private void showKey(string? set, IReadOnlyList<KeyRow> rows, string status)
    {
        ListView list = this.keyList!;
        this.keyStatus!.Text = status;
        this.keySet = set;
        list.BeginUpdate();
        list.Items.Clear();
        foreach (KeyRow row in rows)
        {
            list.Items.Add(new ListViewItem([row.Name, row.Value])
            {
                Tag = row,
                ToolTipText = row.Name + ": " + row.Value,
                ForeColor = row.Known ? SystemColors.WindowText : SystemColors.GrayText,
            });
        }

        list.EndUpdate();
    }

    /// <summary>The selected version, or null.</summary>
    private SetVersion? selectedVersion() =>
        this.versionsList is { SelectedItems.Count: > 0 } list ? list.SelectedItems[0].Tag as SetVersion : null;

    /// <summary>Reads the selected set's versions off the UI thread and shows them; keeps the selection or selects <paramref name="select"/>.</summary>
    public async void RefreshVersions(string? select = null)
    {
        if (this.closing)
        {
            return;
        }

        int generation = ++this.versionsGeneration;
        select ??= selectedVersion()?.Folder;
        string? set = selectedSet();
        if (set == null)
        {
            showVersions(set, [], "Select a set to see its versions.", select);
            return;
        }

        string? problem = null;
        List<(SetVersion Version, bool Same)> found = [];
        string? linked = null;
        try
        {
            (found, linked) = await Task.Run(() =>
            {
                List<(SetVersion, bool)> rows = [.. this.versions.List(set).Select(v => (v, this.versions.SameAsSet(set, v)))];
                return (rows, Swap.LinkedSet());
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = "Couldn't read the versions of set " + set + ": " + ex.Message;
        }

        if (generation != this.versionsGeneration || this.closing)
        {
            return;
        }

        bool inUse = string.Equals(linked, set, StringComparison.OrdinalIgnoreCase);
        string text = problem
            ?? (inUse ? "Set " + set + " is linked in for the running game; save or restore a version after the game has closed."
                : found.Count == 0 ? "No versions yet. One is kept when the game changes the set, or save one now."
                : "Versions of set " + set + ", newest first. Restore keeps the current files as a version first.");
        showVersions(set, found, text, select, inUse);
    }

    private void showVersions(string? set, List<(SetVersion Version, bool Same)> found, string status, string? select, bool inUse = false)
    {
        ListView list = this.versionsList!;
        this.versionsStatus!.Text = status;
        this.versionsInUse = inUse;
        list.BeginUpdate();
        list.Items.Clear();
        foreach ((SetVersion version, bool same) in found)
        {
            string why = version.Kind switch
            {
                SetVersionKind.Manual => "Saved by you",
                SetVersionKind.BeforeRestore => "Before restore",
                SetVersionKind.Unknown => "Unknown",
                _ => "Changed in game",
            };
            // The note column is a sub-item, which ShowItemToolTips doesn't cover on its own.
            var item = new ListViewItem([SetVersions.Describe(version.When), same ? why + ", same as now" : why, version.Note]) { Tag = version, ToolTipText = version.Note };
            list.Items.Add(item);
            if (string.Equals(version.Folder, select, StringComparison.OrdinalIgnoreCase))
            {
                item.Selected = true;
                item.Focused = true;
            }
        }

        list.EndUpdate();
        list.SelectedItems.Cast<ListViewItem>().FirstOrDefault()?.EnsureVisible();
        this.versionButtons[0].Enabled = set != null && !inUse;
        updateVersionButtons();
    }

    /// <summary>Save version needs a set (set in showVersions); the others a selected version. Save and Restore also need the set not linked in.</summary>
    private void updateVersionButtons()
    {
        if (this.versionButtons.Length == 0)
        {
            return;
        }

        bool version = selectedVersion() != null;
        this.versionButtons[1].Enabled = version && !this.versionsInUse;
        this.versionButtons[2].Enabled = version;
        this.versionButtons[3].Enabled = version;
    }

    private async void saveVersion_Click(object? sender, EventArgs e)
    {
        const string title = "Save version";
        string? set = selectedSet();
        if (set == null)
        {
            return;
        }

        string? note = NamePrompt.Ask(Ui.OwnerOf(this.page), title, "Note for this version of set " + set + " (optional):", "",
            n => n.Trim().Length > SetVersions.MaxNoteLength ? "A note can have at most " + SetVersions.MaxNoteLength + " characters." : null);
        if (note == null)
        {
            return;
        }

        string? saved = await busy(title, () => this.versions.Save(set, note).Folder);
        if (saved != null)
        {
            RefreshVersions(saved);
        }
    }

    private async void restoreVersion_Click(object? sender, EventArgs e)
    {
        const string title = "Restore version";
        string? set = selectedSet();
        SetVersion? version = selectedVersion();
        if (set == null || version == null)
        {
            return;
        }

        string when = SetVersions.Describe(version.When);
        if (!Ui.Confirm(this.page, "Restore set " + set + " to the version of " + when + "? The current files are kept as a version first.", title))
        {
            return;
        }

        string? safety = await busy(title, () => this.versions.Restore(set, version).Folder);
        if (safety == null || this.closing)
        {
            refreshPane();
            return;
        }

        this.log(string.Equals(safety, version.Folder, StringComparison.OrdinalIgnoreCase)
            ? "Set " + set + " already has the files of the version of " + when + "; nothing to restore."
            : "Restored " + this.noun + " set " + set + " to the version of " + when + "; its files from before are kept as the newest version.");
        RefreshFirstTab();
        RefreshVersions(version.Folder);
    }

    private async void deleteVersion_Click(object? sender, EventArgs e)
    {
        const string title = "Delete version";
        string? set = selectedSet();
        SetVersion? version = selectedVersion();
        if (set == null || version == null)
        {
            return;
        }

        if (!Ui.Confirm(this.page, "Delete the version of " + SetVersions.Describe(version.When) + " of set " + set + "? This can't be undone.", title))
        {
            return;
        }

        await busy(title, () =>
        {
            this.versions.Delete(set, version);
            return version.Folder;
        });
        RefreshVersions();
    }

    private void openVersion_Click(object? sender, EventArgs e)
    {
        SetVersion? version = selectedVersion();
        if (version == null)
        {
            return;
        }

        if (!Directory.Exists(version.Folder))
        {
            Ui.Info(this.page, "This version is gone: " + version.Folder, "Open folder");
            RefreshVersions();
            return;
        }

        Ui.OpenInExplorer(this.page, version.Folder);
    }

    /// <summary>
    /// Runs set file work on a worker thread with the page disabled, so the window stays responsive and nothing
    /// is clicked twice. Shows an <see cref="IOException"/> (unless <paramref name="quiet"/>) and returns null.
    /// </summary>
    private async Task<string?> busy(string title, Func<string> work, bool quiet = false)
    {
        this.page.Enabled = false;
        try
        {
            return await Task.Run(work);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!quiet && !this.closing)
            {
                Ui.Warn(this.page, ex.Message, title);
            }

            return null;
        }
        finally
        {
            if (!this.closing)
            {
                this.page.Enabled = true;
            }
        }
    }
}
