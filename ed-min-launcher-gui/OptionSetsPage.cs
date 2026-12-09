using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>
/// One Configuration sub-tab for a kind of options sets (Bindings, Graphics): the set list and its buttons, and the
/// swap around each run, including the wait that puts the game's own folder back once Elite has closed.
/// Built in code so both tabs share it. UI thread only, except <see cref="SwapForRun"/>; set file work runs on a
/// worker thread through <c>busy</c>.
/// </summary>
internal sealed class OptionSetsPage
{
    private readonly TabPage page;
    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly OptionSets sets;
    private readonly ListBox list;

    /// <summary>Lower case, plural, for messages: "bindings", "graphics settings".</summary>
    private readonly string noun;

    /// <summary>Example set names for the save prompt, e.g. "HOTAS or Keyboard".</summary>
    private readonly string exampleNames;

    /// <summary>Cancels the pending "restore when Elite has closed" wait (a newer swap or closing the GUI).</summary>
    private CancellationTokenSource? restoreCts;

    /// <param name="page">The empty tab page to fill.</param>
    /// <param name="noun">Lower case and plural, for buttons and messages: "bindings", "graphics settings".</param>
    /// <param name="example">Example set names for the save prompt, e.g. "HOTAS or Keyboard".</param>
    /// <param name="info">The explanation shown above the list.</param>
    public OptionSetsPage(TabPage page, OptionsSwap swap, AppStore store, Action<string> log, string noun, string example, string info)
    {
        this.page = page;
        this.store = store;
        this.log = log;
        this.noun = noun;
        this.exampleNames = example;
        Swap = swap;
        this.sets = new OptionSets(swap);

        // Row 1: what you do with sets, Save and Load first (owner, 2026-12-08). Row 2: the two folders.
        // Placed straight on the page: a FlowLayoutPanel starts at 200x100 and doesn't shrink, so it hid row 2 and the label.
        Button[] row1 = placeRow(6,
            newButton("Save current " + noun + " as...", save_Click),
            newButton("Load into game...", load_Click),
            newButton("Rename...", rename_Click));
        Button[] row2 = placeRow(35,
            newButton("Open sets folder", openSets_Click),
            newButton("Open game folder", openGame_Click));

        Button delete = newButton("Delete selected", delete_Click);
        delete.Width = 121;
        delete.Location = new Point(page.ClientSize.Width - 6 - delete.Width, 6);
        delete.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        var label = new Label
        {
            Location = new Point(7, 64),
            Size = new Size(page.ClientSize.Width - 13, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Text = info,
        };

        this.list = new ListBox
        {
            FormattingEnabled = true,
            Location = new Point(7, 97),
            Size = new Size(page.ClientSize.Width - 13, page.ClientSize.Height - 103),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };

        page.Controls.AddRange([.. row1, .. row2, delete, label, this.list]);
    }

    public OptionsSwap Swap { get; }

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
        this.list.DataSource = null;
        this.list.DisplayMember = "Value";
        this.list.ValueMember = "Key";
        this.list.DataSource = items;
        int index = items.FindIndex(i => string.Equals(i.Key, select, StringComparison.OrdinalIgnoreCase));

        // Use the control's own Items.Count, not our list: a list that isn't bound to the form any more (while closing) stays empty.
        int count = this.list.Items.Count;
        this.list.SelectedIndex = index >= 0 && index < count ? index : count > 0 ? 0 : -1;
    }

    /// <summary>
    /// Puts the game's own folder back if an earlier run left a set linked in (GUI closed or crashed while the
    /// game ran). If Elite is still running, waits for it in the background.
    /// </summary>
    public async Task RecoverAtStartupAsync()
    {
        OptionsState state = await Task.Run(() =>
        {
            Swap.Recover(this.log);
            return Swap.GetState();
        });

        if (state is OptionsState.Swapped or OptionsState.OriginalMissing)
        {
            StartRestore();
        }

        RefreshList();
    }

    /// <summary>
    /// Before a run, on a worker thread: links the profile's set in, or for a profile without one only puts back
    /// a leftover swap. Returns whether a set was linked in (then call <see cref="StartRestore"/> after the run).
    /// </summary>
    public bool SwapForRun(Profile profile)
    {
        string set = profile.OptionsSet(Kind);
        if (set.Length > 0)
        {
            return Swap.SwapIn(set, this.log);
        }

        Swap.Recover(this.log);
        return false;
    }

    /// <summary>Restores the game's own folder once no Elite runs. Replaces an older wait (its swap is gone).</summary>
    public async void StartRestore()
    {
        this.restoreCts?.Cancel();
        using var cts = new CancellationTokenSource();
        this.restoreCts = cts;
        await Swap.RestoreWhenGameClosedAsync(TimeSpan.FromSeconds(5), this.log, cts.Token);
        if (this.restoreCts == cts)
        {
            this.restoreCts = null;
        }

        // Cancelled means the window is closing (its lists may already be unbound) or a newer wait took over.
        if (!cts.IsCancellationRequested)
        {
            RefreshList();
        }
    }

    /// <summary>
    /// When the GUI closes. Normally the wait has already restored the game's folder. If not and Elite has closed,
    /// do it now; if Elite still runs, the next start of the GUI finishes it.
    /// </summary>
    public void RecoverOnClose()
    {
        this.restoreCts?.Cancel();
        if (Swap.GetState() != OptionsState.Normal)
        {
            Swap.Recover(this.log);
        }
    }

    private string? selectedSet() => this.list.SelectedValue as string;

    private async void save_Click(object? sender, EventArgs e)
    {
        string title = "Save current " + this.noun;
        string? name = NamePrompt.Ask(owner(), title, "Name for the new set (for example " + this.exampleNames + "):", "", n => this.sets.CheckName(n));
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
            info("Select a set first.", title);
            return;
        }

        string? name = NamePrompt.Ask(owner(), title, "New name for " + set + ":", set, n => this.sets.CheckName(n, renaming: set));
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
            warn(ex.Message + (back != null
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
            info("Select a set first.", title);
            return;
        }

        IReadOnlyList<string> usedBy = this.store.ProfilesUsingSet(Kind, set);
        if (usedBy.Count > 0)
        {
            info("Set " + set + " is used by profiles: " + string.Join(", ", usedBy) + ". Pick another set in those profiles first.", title);
            return;
        }

        DialogResult answer = MessageBox.Show(owner(), "Delete " + this.noun + " set " + set + "? Its backups stay in " + Swap.BackupsFolder + ".",
            title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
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
            info("Select a set first.", title);
            return;
        }

        DialogResult answer = MessageBox.Show(owner(),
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
        info(done, title);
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
            info("Couldn't create " + folder + ": " + ex.Message, "Open sets folder");
            return;
        }

        openInExplorer(folder);
    }

    /// <summary>The game's own folder (e.g. Options\Bindings). Never created here: that folder is the game's.</summary>
    private void openGame_Click(object? sender, EventArgs e)
    {
        string folder = Swap.GameFolder;
        if (!Directory.Exists(folder))
        {
            info("The game's " + this.noun + " folder doesn't exist yet: " + folder
                + Environment.NewLine + "Elite creates it once you change a setting in game.", "Open game folder");
            return;
        }

        string? linked = Swap.LinkedSet();
        if (linked != null)
        {
            this.log(Kind.FolderName + " set " + linked + " is linked in for the running game, so the game folder shows that set's files.");
        }

        openInExplorer(folder);
    }

    private static void openInExplorer(string folder)
    {
        var psi = new ProcessStartInfo("explorer.exe");
        psi.ArgumentList.Add(folder);
        Process.Start(psi);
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
                warn(ex.Message, title);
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

    private IWin32Window owner() => (IWin32Window?)this.page.FindForm() ?? this.page;

    private void info(string text, string title) =>
        MessageBox.Show(owner(), text, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void warn(string text, string title) =>
        MessageBox.Show(owner(), text, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private static Button newButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(100, 23),
            UseVisualStyleBackColor = true,
        };
        button.Click += click;
        return button;
    }

    /// <summary>Puts <paramref name="buttons"/> side by side at height <paramref name="y"/>, from the left edge.</summary>
    private static Button[] placeRow(int y, params Button[] buttons)
    {
        int x = 6;
        foreach (Button button in buttons)
        {
            button.Location = new Point(x, y);
            x += Math.Max(button.PreferredSize.Width, button.MinimumSize.Width) + 6;
        }

        return buttons;
    }
}
