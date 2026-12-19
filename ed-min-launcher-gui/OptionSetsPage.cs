using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>
/// One Configuration sub-tab for a kind of options sets (Bindings, Graphics): the set list and its buttons. The swap
/// around each run lives in <see cref="OptionsSwapRunner"/>; the list refreshes when its restore finishes.
/// Built in code so both tabs share it. UI thread only; set file work runs on a worker thread through <c>busy</c>.
/// </summary>
internal sealed class OptionSetsPage
{
    /// <summary>The designer width of the Configuration sub-tab pages (797 at 100%).</summary>
    private const int DesignedPageWidth = 797;

    private readonly TabPage page;
    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly OptionSets sets;
    private readonly ListBox list;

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
        // v0.12: the control viewer and the EDRefCard upload, for bindings only.
        bool bindings = Kind == OptionsKind.Bindings;
        Button[] row1 = CodeLayout.PlaceRow(6, 6, font, factor, 100,
        [
            Ui.NewButton("Save current " + noun + " as", save_Click),
            Ui.NewButton("Load into game", load_Click),
            Ui.NewButton("Rename", rename_Click),
            .. bindings ? new[] { Ui.NewButton("View controls", viewSet_Click), Ui.NewButton("Upload to EDRefCard", uploadSet_Click) } : [],
        ]);
        Button[] row2 = CodeLayout.PlaceRow(6, 35, font, factor, 100,
        [
            Ui.NewButton("Open sets folder", openSets_Click),
            Ui.NewButton("Open game folder", openGame_Click),
            .. bindings ? new[] { Ui.NewButton("View active controls", viewGame_Click) } : [],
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
            Size = new Size(width - 13, height - 103),
        };
        if (bindings)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("View controls", null, viewSet_Click);
            menu.Items.Add("Upload to EDRefCard", null, uploadSet_Click);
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
        Control[] controls = [.. row1, .. row2, .. delete, label, this.list];
        CodeLayout.Scale(factor, controls);
        page.Controls.AddRange(controls);
    }

    public OptionsSwap Swap { get; }

    public OptionsKind Kind => Swap.Kind;

    private bool closing => this.page.IsDisposed || this.page.Disposing;

    /// <summary>An EDRefCard upload is running (it can take a minute): a second click doesn't start another.</summary>
    private bool uploading;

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
        this.list.DataSource = null;
        this.list.DisplayMember = "Value";
        this.list.ValueMember = "Key";
        this.list.DataSource = items;
        int index = items.FindIndex(i => string.Equals(i.Key, select, StringComparison.OrdinalIgnoreCase));

        // Use the control's own Items.Count, not our list: a list that isn't bound to the form any more (while closing) stays empty.
        int count = this.list.Items.Count;
        this.list.SelectedIndex = index >= 0 && index < count ? index : count > 0 ? 0 : -1;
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

        if (!Ui.Confirm(this.page, "Delete " + this.noun + " set " + set + "? Its backups stay in " + Swap.BackupsFolder + ". This can't be undone.", title))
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

        Ui.OpenInExplorer(folder);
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

        Ui.OpenInExplorer(folder);
    }

    /// <summary>The control viewer for the selected set (v0.12). Read-only.</summary>
    private async void viewSet_Click(object? sender, EventArgs e)
    {
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", "View controls");
            return;
        }

        await ControlViewer.ShowFor(this.page, "set " + set, Swap.SetFolder(set), this.store.Config.GameDir, set, this.log);
    }

    /// <summary>Uploads the selected set's bindings file to EDRefCard and opens the card (v0.12).</summary>
    private async void uploadSet_Click(object? sender, EventArgs e)
    {
        string? set = selectedSet();
        if (set == null)
        {
            Ui.Info(this.page, "Select a set first.", "Upload to EDRefCard");
            return;
        }

        if (this.uploading)
        {
            Ui.Info(this.page, "An upload to EDRefCard is already running.", "Upload to EDRefCard");
            return;
        }

        this.uploading = true;
        try
        {
            await EdRefCardUpload.RunAsync(this.page, "set " + set, Swap.SetFolder(set), this.store.Config.GameDir, set, this.log);
        }
        finally
        {
            this.uploading = false;
        }
    }

    /// <summary>The control viewer for the game's own bindings folder, or the set linked in for a running game (v0.12).</summary>
    private async void viewGame_Click(object? sender, EventArgs e)
    {
        string folder = Swap.GameFolder;
        if (!Directory.Exists(folder))
        {
            Ui.Info(this.page, "The game's bindings folder doesn't exist yet: " + folder + Environment.NewLine
                + "Elite creates it once you change a setting in game.", "View active controls");
            return;
        }

        string? linked = Swap.LinkedSet();
        await ControlViewer.ShowFor(this.page, linked == null ? "game's current bindings" : "game's current bindings (set " + linked + " is linked in)",
            folder, this.store.Config.GameDir, linked ?? "", this.log);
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
