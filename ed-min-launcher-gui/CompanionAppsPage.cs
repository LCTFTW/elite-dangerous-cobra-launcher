namespace ed_min_launcher_gui;

/// <summary>
/// The Companion apps tab: the global switch, the ED-UP offer, the app list with its status, and the buttons.
/// Built in code in the <see cref="MainForm"/> constructor, at fixed positions (the zoom freezes anchors, see
/// docs/gotchas.md). UI thread only; process listing, starting and closing run on worker threads.
/// </summary>
internal sealed class CompanionAppsPage
{
    private const int StatusColumn = 4;
    private const int DesignedPageWidth = 811;
    private static readonly TimeSpan StatusInterval = TimeSpan.FromSeconds(2);

    private readonly TabPage page;
    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly Action<string> appendConsole;
    private readonly Func<Profile?> currentProfile;
    private readonly CheckBox enabled;
    private readonly Label foundLabel;
    private readonly Button foundButton;
    private readonly ListView list;
    private readonly Button start;
    private readonly Button startForLaunch;
    private bool launchActive;
    private bool startingForLaunch;
    private readonly Button kill;
    private readonly ImageList icons = new() { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
    private readonly System.Windows.Forms.Timer statusTimer = new() { Interval = (int)StatusInterval.TotalMilliseconds };

    /// <summary>
    /// The known apps found on this PC that aren't in the list yet, looked up once per <see cref="RefreshList"/> and
    /// offered by "Add detected apps..." (v0.9.1; v0.9 offered the first one, ED-UP only before).
    /// </summary>
    private IReadOnlyList<DetectedApp> notAdded = [];
    private readonly Func<IReadOnlyList<DetectedApp>> detectApps;
    private bool refreshingStatus;

    /// <summary>A forced refresh asked for while one ran: it runs again when that one ends, as the snapshot may be older.</summary>
    private bool statusRefreshPending;
    private bool refreshingControls;

    /// <summary>Cancels pre-launch apps started with the Start button (they run without a window) when the GUI closes.</summary>
    private readonly CancellationTokenSource manualRuns = new();

    /// <param name="page">The empty tab page to fill.</param>
    /// <param name="log">A console message line.</param>
    /// <param name="appendConsole">Console text as-is (companion output, already split into lines).</param>
    /// <param name="currentProfile">The profile selected on the main window, for the folder tokens of a manual Start.</param>
    /// <param name="detectApps">The known apps installed on this PC; <see cref="KnownApps.DetectReal"/> when null (tests and previews pass their own).</param>
    /// <param name="tracker">The started apps' processes, shared with the launch (v0.11, <see cref="LaunchCoordinator"/>); a new one when null.</param>
    public CompanionAppsPage(TabPage page, AppStore store, Action<string> log, Action<string> appendConsole, Func<Profile?> currentProfile,
        Func<IReadOnlyList<DetectedApp>>? detectApps = null, CompanionTracker? tracker = null)
    {
        this.detectApps = detectApps ?? KnownApps.DetectReal;
        this.Tracker = tracker ?? new();
        this.page = page;
        this.store = store;
        this.log = log;
        this.appendConsole = appendConsole;
        this.currentProfile = currentProfile;
        // Laid out in 100% units, then scaled by the factor the page already got from Windows' display scaling
        // (the designed console page is 811 wide). See CodeLayout and docs/gotchas.md.
        float scale = CodeLayout.Factor(page.ClientSize.Width, DesignedPageWidth);
        int width = DesignedPageWidth;
        int height = CodeLayout.Unscaled(page.ClientSize.Height, scale);
        Font font = page.Font;

        this.enabled = new CheckBox { Text = "Start companion apps with launches", Location = new Point(9, 8), AutoSize = true };
        this.enabled.CheckedChanged += enabled_CheckedChanged;

        this.foundLabel = new Label { Location = new Point(9, 37), Size = new Size(width - 160, 15), AutoEllipsis = true, Visible = false };
        this.foundButton = Ui.NewButton("Add detected apps...", addFound_Click);
        this.foundButton.Location = new Point(width - 6 - 140, 32);
        this.foundButton.Size = new Size(140, 23);
        this.foundButton.Visible = false;

        // 75 wide at least, like the designer's buttons: at 90 the two rows nearly touched and read as one (v0.7).
        Button[] row = CodeLayout.PlaceRow(6, 62, font, scale, 75,
            Ui.NewButton("Add...", add_Click),
            Ui.NewButton("Edit...", edit_Click),
            Ui.NewButton("Remove", remove_Click),
            Ui.NewButton("Move up", (_, _) => move(down: false)),
            Ui.NewButton("Move down", (_, _) => move(down: true)));
        this.start = Ui.NewButton("Start", start_Click);
        this.startForLaunch = Ui.NewButton("Start for this launch", startForLaunch_Click);
        this.startForLaunch.Enabled = false;
        this.kill = Ui.NewButton("Kill", kill_Click);
        this.kill.Enabled = false;
        Button[] actions = CodeLayout.PlaceRow(6, 62, font, scale, 75, this.start, this.startForLaunch, this.kill);
        CodeLayout.AlignRight(width - 6, actions);

        var info = new Label
        {
            Location = new Point(9, 92),
            Size = new Size(width - 15, 30),
            Text = "Pre-launch apps run and finish before the game starts (for example an updater). Parallel apps run alongside it. "
                + "Choose the apps in each profile.",
        };

        this.list = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            SmallImageList = this.icons,
            Location = new Point(7, 126),
            Size = new Size(width - 13, height - 132),
        };
        this.list.Columns.Add("Name", CodeLayout.Scaled(240, scale));
        this.list.Columns.Add("Mode", CodeLayout.Scaled(80, scale));
        this.list.Columns.Add("Close with the game", CodeLayout.Scaled(160, scale));
        this.list.Columns.Add("Default on", CodeLayout.Scaled(75, scale));
        this.list.Columns.Add("Status", CodeLayout.Scaled(220, scale));
        this.list.DoubleClick += edit_Click;
        ContextMenuStrip menu = newMenu();
        this.list.ContextMenuStrip = menu;
        this.list.SelectedIndexChanged += (_, _) => updateKill();

        Control[] controls = [this.enabled, this.foundLabel, this.foundButton, .. row, .. actions, info, this.list];
        CodeLayout.Scale(scale, controls);
        page.Controls.AddRange(controls);

        this.statusTimer.Tick += async (_, _) => await RefreshStatusAsync();
        this.statusTimer.Start();
        page.Disposed += (_, _) =>
        {
            this.statusTimer.Dispose();
            menu.Dispose();
            this.icons.Dispose();
            this.Tracker.Stop();
            this.manualRuns.Dispose();
        };
    }

    /// <summary>The list's right-click menu (v0.14): everything the buttons do to the selected app, and Open folder.</summary>
    private ContextMenuStrip newMenu()
    {
        var startItem = new ToolStripMenuItem("Start", null, start_Click);
        var startForLaunchItem = new ToolStripMenuItem("Start for this launch", null, startForLaunch_Click);
        var killItem = new ToolStripMenuItem("Kill", null, kill_Click);
        var up = new ToolStripMenuItem("Move up", null, (_, _) => move(down: false));
        var down = new ToolStripMenuItem("Move down", null, (_, _) => move(down: true));
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(
        [
            startItem, startForLaunchItem, killItem, new ToolStripSeparator(),
            new ToolStripMenuItem("Edit...", null, edit_Click), up, down, new ToolStripMenuItem("Remove", null, remove_Click), new ToolStripSeparator(),
            new ToolStripMenuItem("Open folder", null, openFolder_Click),
        ]);
        menu.Opening += (_, e) =>
        {
            // Only on an app: a right-click selects the one under the mouse, or none.
            if (this.list.SelectedIndices.Count == 0)
            {
                e.Cancel = true;
                return;
            }

            int index = this.list.SelectedIndices[0];
            menu.Font = this.list.Font;   // follows the window zoom
            startItem.Enabled = this.start.Enabled;
            startForLaunchItem.Enabled = this.startForLaunch.Enabled;
            killItem.Enabled = this.kill.Enabled;
            up.Enabled = index > 0;
            down.Enabled = index < this.list.Items.Count - 1;
        };
        return menu;
    }

    /// <summary>The processes behind the apps the GUI started, launcher stubs' apps included (v0.8).</summary>
    public CompanionTracker Tracker { get; }

    /// <summary>Whether the launch started this exe path (status "Running (started by launch)"). Set by the main window.</summary>
    public Func<string, bool> StartedByLaunch { get; set; } = _ => false;

    /// <summary>Starts an app as part of the running launch ("Start for this launch"). Set by the main window.</summary>
    public Func<CompanionApp, Task>? StartForLaunch { get; set; }

    /// <summary>Whether a launch is in progress: enables "Start for this launch" (unless it's busy starting one).</summary>
    public bool LaunchActive
    {
        get => this.launchActive;
        set
        {
            this.launchActive = value;
            if (!this.startingForLaunch)
            {
                this.startForLaunch.Enabled = value;
            }
        }
    }

    private bool closing => this.page.IsDisposed || this.page.Disposing;

    /// <summary>
    /// From the main window's FormClosing: ends pre-launch apps still running from the Start button, so they aren't left
    /// running without a window. Kills them at once, on this thread.
    /// </summary>
    public void StopManualRuns() => this.manualRuns.Cancel();

    /// <summary>Fills the switch, the ED-UP line and the list from the store. Keeps the selection, or selects <paramref name="selectId"/>.</summary>
    public void RefreshList(int? selectId = null)
    {
        if (this.closing)
        {
            return;
        }

        this.refreshingControls = true;
        try
        {
            this.enabled.Checked = this.store.Config.CompanionAppsEnabled;
        }
        finally
        {
            this.refreshingControls = false;
        }

        this.notAdded = KnownApps.NotAdded(this.detectApps(), this.store.Companions);
        this.foundLabel.Text = this.notAdded.Count == 0 ? ""
            : (this.notAdded.Count == 1 ? "1 companion app" : this.notAdded.Count + " companion apps") + " found on this PC.";
        this.foundLabel.Visible = this.notAdded.Count > 0;
        this.foundButton.Visible = this.notAdded.Count > 0;

        selectId ??= selectedApp()?.Id;
        this.list.BeginUpdate();
        try
        {
            this.list.Items.Clear();
            this.icons.Images.Clear();
            foreach (CompanionApp app in this.store.Companions)
            {
                var item = new ListViewItem(app.Name)
                {
                    Tag = app.Id,
                    ImageIndex = addIcon(app.Path),
                };
                item.SubItems.Add(app.IsPreLaunch ? "Pre-launch" : "Parallel");
                item.SubItems.Add(app.IsPreLaunch ? "-" : app.KillOnQuit ? "Yes" : "No");
                item.SubItems.Add(app.DefaultOn ? "Yes" : "No");
                item.SubItems.Add(File.Exists(app.Path) ? "" : "Program not found");
                this.list.Items.Add(item);
                if (app.Id == selectId)
                {
                    item.Selected = true;
                    item.Focused = true;
                }
            }
        }
        finally
        {
            this.list.EndUpdate();
        }

        updateKill();
        _ = RefreshStatusAsync(force: true);
    }

    /// <summary>
    /// Updates the Status column from a process snapshot taken on a worker thread. Skipped while the tab isn't shown or
    /// the window is minimised, unless <paramref name="force"/>.
    /// </summary>
    public async Task RefreshStatusAsync(bool force = false)
    {
        if (this.refreshingStatus && force)
        {
            this.statusRefreshPending = true;
            return;
        }

        if (this.refreshingStatus || this.closing || (!force && !isShown()))
        {
            return;
        }

        this.refreshingStatus = true;
        try
        {
            List<CompanionApp> apps = [.. this.store.Companions];
            Dictionary<string, List<ProcessNode>> tracked = this.Tracker.All();
            Dictionary<int, string> statuses = await Task.Run(() =>
            {
                List<ProcessEntry> processes = CompanionProcesses.Snapshot();
                return apps.ToDictionary(a => a.Id, a =>
                    !File.Exists(a.Path) ? "Program not found"
                    : this.Tracker.ExePaths(a.Path).Any(exe => CompanionProcesses.IsRunning(exe, processes))
                        || (tracked.TryGetValue(a.Path, out List<ProcessNode>? nodes) && CompanionTracker.AnyAlive(nodes)) ? "Running"
                    : "Not running");
            });

            if (this.closing)
            {
                return;
            }

            foreach (ListViewItem item in this.list.Items)
            {
                if (item.Tag is int id && statuses.TryGetValue(id, out string? status))
                {
                    CompanionApp? app = this.store.GetCompanion(id);
                    if (status == "Running" && app != null && StartedByLaunch(app.Path))
                    {
                        status = "Running (started by launch)";
                    }

                    if (item.SubItems[StatusColumn].Text != status)
                    {
                        item.SubItems[StatusColumn].Text = status;
                    }
                }
            }

            updateKill();
        }
        finally
        {
            this.refreshingStatus = false;
            if (this.statusRefreshPending)
            {
                this.statusRefreshPending = false;
                _ = RefreshStatusAsync(force: true);
            }
        }
    }

    /// <summary>Kill is only clickable while the selected app's last status says it runs.</summary>
    private void updateKill() =>
        this.kill.Enabled = this.list.SelectedItems.Count > 0
            && this.list.SelectedItems[0].SubItems[StatusColumn].Text.StartsWith("Running", StringComparison.Ordinal);

    private bool isShown() =>
        this.page.Parent is TabControl tabs && tabs.SelectedTab == this.page
        && this.page.FindForm() is Form form && form.WindowState != FormWindowState.Minimized;

    /// <summary>
    /// Adds <paramref name="image"/> to <paramref name="list"/>, disposes it and returns its index. The list copies an
    /// image only once its handle exists; before that it keeps the caller's image and copies it when the handle is made
    /// (when the list view first shows), so the handle is created first. Disposing without it broke the list (v0.8 test
    /// build: "Parameter is not valid" when the handle was made, then a NullReferenceException in the status refresh).
    /// </summary>
    internal static int AddCopy(ImageList list, Image image)
    {
        _ = list.Handle;
        list.Images.Add(image);
        image.Dispose();
        return list.Images.Count - 1;
    }

    /// <summary>Adds the exe's icon (a blank one if it can't be read) and returns its index.</summary>
    private int addIcon(string exePath)
    {
        Image image;
        try
        {
            using Icon? icon = File.Exists(exePath) ? Icon.ExtractAssociatedIcon(exePath) : null;
            using Icon? small = icon != null ? new Icon(icon, 16, 16) : null;
            image = small?.ToBitmap() ?? new Bitmap(16, 16);
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            image = new Bitmap(16, 16);
        }

        return AddCopy(this.icons, image);
    }

    private CompanionApp? selectedApp() =>
        this.list.SelectedItems.Count > 0 && this.list.SelectedItems[0].Tag is int id ? this.store.GetCompanion(id) : null;

    /// <summary>Opens the folder of the selected app's exe in Explorer (v0.14). Nothing is run.</summary>
    private void openFolder_Click(object? sender, EventArgs e)
    {
        if (selectedApp() is not CompanionApp app)
        {
            return;
        }

        string? folder = Path.GetDirectoryName(app.Path);
        if (!Directory.Exists(folder))
        {
            // Explorer would open its default folder instead.
            Ui.Info(this.page, "The folder doesn't exist: " + (folder ?? app.Path), "Open folder");
            return;
        }

        Ui.OpenInExplorer(this.page, folder);
    }

    /// <summary>
    /// Runs a button's work with the button disabled, so it can't be clicked twice while the work awaits. Afterwards
    /// <paramref name="restore"/> sets the button's state again (unless the window is closing).
    /// </summary>
    private async Task whileDisabled(Button button, Func<Task> work, Action restore)
    {
        button.Enabled = false;
        try
        {
            await work();
        }
        finally
        {
            if (!this.closing)
            {
                restore();
            }
        }
    }

    private void enabled_CheckedChanged(object? sender, EventArgs e)
    {
        if (this.refreshingControls)
        {
            return;
        }

        bool on = this.enabled.Checked;
        if (!Ui.TrySave(this.page, "Companion apps", () => this.store.UpdateConfig(c => c with { CompanionAppsEnabled = on })))
        {
            // Not saved: show the stored value again.
            this.refreshingControls = true;
            this.enabled.Checked = this.store.Config.CompanionAppsEnabled;
            this.refreshingControls = false;
        }
    }

    private void add_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = EditCompanionApp.Ask(Ui.OwnerOf(this.page), null, isNew: true);
        if (app != null)
        {
            CompanionApp? added = null;
            Ui.TrySave(this.page, "Add companion app", () => added = this.store.AddCompanion(app));
            RefreshList(added?.Id);
            offerProfiles(added == null ? [] : [added]);
        }
    }

    private void addFound_Click(object? sender, EventArgs e)
    {
        if (this.notAdded.Count == 0)
        {
            return;
        }

        // Added with the list's settings; the user changes them afterwards with Edit (v0.9.1). A pre-launch app (ED-UP)
        // still opens the Edit dialog first, so the user sees what runs before every launch.
        var added = new List<CompanionApp>();
        foreach (DetectedApp found in AddDetectedApps.Ask(Ui.OwnerOf(this.page), this.notAdded))
        {
            CompanionApp? companion = found.ToCompanion();
            if (companion.IsPreLaunch)
            {
                companion = EditCompanionApp.Ask(Ui.OwnerOf(this.page), companion, isNew: true);
                if (companion == null)
                {
                    continue;
                }
            }

            CompanionApp? app = null;
            if (!Ui.TrySave(this.page, "Add " + found.App.Name, () => app = this.store.AddCompanion(companion)) || app == null)
            {
                break;   // one error box is enough: the next save would fail the same way
            }

            added.Add(app);
        }

        if (added.Count == 0)
        {
            return;
        }

        this.log("Added " + string.Join(", ", added.Select(a => a.Name)) + ".");
        RefreshList(added[^1].Id);
        offerProfiles(added);
    }

    /// <summary>After an Add (v0.8): asks once which profiles should use the new apps, and ticks them there.</summary>
    private void offerProfiles(IReadOnlyList<CompanionApp> added)
    {
        if (added.Count == 0 || this.store.Profiles.Count == 0)
        {
            return;
        }

        List<int> ids = ChooseProfiles.Ask(Ui.OwnerOf(this.page), Names(added), this.store.Profiles);
        if (ids.Count == 0)
        {
            return;
        }

        var done = new List<CompanionApp>();
        foreach (CompanionApp app in added)
        {
            if (!Ui.TrySave(this.page, "Add to profiles", () => this.store.AddCompanionToProfiles(app.Id, ids)))
            {
                break;   // one error box is enough
            }

            done.Add(app);
        }

        if (done.Count > 0)
        {
            this.log(Names(done) + " added to " + ids.Count + " profile(s).");
        }
    }

    /// <summary>"A", "A and B", "A, B and C".</summary>
    private static string Names(IReadOnlyList<CompanionApp> apps) =>
        apps.Count == 1 ? apps[0].Name : string.Join(", ", apps.Take(apps.Count - 1).Select(a => a.Name)) + " and " + apps[^1].Name;

    private void edit_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", "Edit companion app");
            return;
        }

        CompanionApp? edited = EditCompanionApp.Ask(Ui.OwnerOf(this.page), app, isNew: false);
        if (edited != null)
        {
            Ui.TrySave(this.page, "Edit companion app", () => this.store.UpdateCompanion(edited));
            RefreshList();
        }
    }

    private void remove_Click(object? sender, EventArgs e)
    {
        const string title = "Remove companion app";
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", title);
            return;
        }

        IReadOnlyList<string> usedBy = this.store.ProfilesUsingCompanion(app.Id);
        string uses = usedBy.Count == 0 ? "No profile uses it." : "It's ticked in " + usedBy.Count + " profile(s): " + string.Join(", ", usedBy) + ".";
        if (Ui.Confirm(this.page, "Remove " + app.Name + " from the list? " + uses + " The program itself stays installed.", title))
        {
            Ui.TrySave(this.page, title, () => this.store.RemoveCompanion(app.Id));
            RefreshList();
        }
    }

    private void move(bool down)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", "Move companion app");
            return;
        }

        bool moved = false;
        Ui.TrySave(this.page, "Move companion app", () => moved = this.store.MoveCompanion(app.Id, down));
        if (moved)
        {
            RefreshList(app.Id);
        }
    }

    /// <summary>Starts the app now, outside a launch and untracked. A pre-launch app runs with its output in the console.</summary>
    private async void start_Click(object? sender, EventArgs e) =>
        await whileDisabled(this.start, startSelectedAsync, () => this.start.Enabled = true);

    private async Task startSelectedAsync()
    {
        const string title = "Start companion app";
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", title);
            return;
        }

        if (!File.Exists(app.Path))
        {
            Ui.Info(this.page, "The program doesn't exist: " + app.Path, title);
            return;
        }

        bool running = await this.Tracker.IsRunningAsync(app.Path);
        if (this.closing)
        {
            return;
        }

        if (running)
        {
            Ui.Info(this.page, app.Name + " is already running.", title);
            return;
        }

        Profile? profile = this.currentProfile();
        if (!CompanionArgs.TryBuildFor(app, this.store.Config.GameDir, profile, out List<string> args, out string reason))
        {
            Ui.Info(this.page, app.Name + " wasn't started: " + reason + (profile == null ? " (no profile selected)." : "."), title);
            return;
        }

        this.log("Starting " + app.Name + " (" + app.Path + ")" + (args.Count > 0 ? " with: " + WindowsArgs.Join(args) : ""));
        if (app.IsPreLaunch)
        {
            int? code = await CompanionProcesses.RunPreLaunchAsync(app, args, this.store.Config.HideTokens, appendRaw, this.manualRuns.Token);
            if (this.closing)
            {
                return;
            }

            if (code != null)
            {
                this.log(app.Name + " exited: " + code);
            }
        }
        else
        {
            ProcessNode? root = null;
            await Task.Run(() => CompanionProcesses.StartParallel(app, args, appendRaw, out root));
            if (root is ProcessNode started && !this.closing)
            {
                this.Tracker.Track(app.Path, started);
            }
        }

        await RefreshStatusAsync(force: true);
    }

    /// <summary>Starts the app like a parallel app of the running launch, so "close when the game quits" applies to it.</summary>
    private async void startForLaunch_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", "Start for this launch");
            return;
        }

        if (StartForLaunch is { } start)
        {
            // Disabled while it runs, like Start and Kill, so a second click can't pass the "already running" check too.
            this.startingForLaunch = true;
            await whileDisabled(this.startForLaunch, async () =>
            {
                await start(app);
                await RefreshStatusAsync(force: true);
            }, () =>
            {
                this.startingForLaunch = false;
                this.startForLaunch.Enabled = this.launchActive;
            });
        }
    }

    private async void kill_Click(object? sender, EventArgs e) => await whileDisabled(this.kill, killSelectedAsync, updateKill);

    private async Task killSelectedAsync()
    {
        const string title = "Kill companion app";
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            Ui.Info(this.page, "Select an app first.", title);
            return;
        }

        DialogResult answer = MessageBox.Show(Ui.OwnerOf(this.page),
            "Close all running copies of " + app.Name + ", including ones you started yourself? "
            + "A copy that doesn't close within 5 seconds is forced to.",
            title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        List<ProcessNode> tracked = this.Tracker.For(app.Path);
        CloseResult result = await Task.Run(() => CompanionProcesses.CloseAllAsync(this.Tracker.ExePaths(app.Path), app.Name, appendRaw, tracked));
        if (this.closing)
        {
            return;
        }

        this.log(result.Message(app.Name));

        await RefreshStatusAsync(force: true);
    }

    private void appendRaw(string text) => this.appendConsole(text);
}
