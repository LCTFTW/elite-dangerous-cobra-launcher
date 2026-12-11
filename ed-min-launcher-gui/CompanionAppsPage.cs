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
    private readonly Label edupLabel;
    private readonly Button edupButton;
    private readonly ListView list;
    private readonly Button startForLaunch;
    private bool launchActive;
    private bool startingForLaunch;
    private readonly Button kill;
    private readonly ImageList icons = new() { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
    private readonly System.Windows.Forms.Timer statusTimer = new() { Interval = (int)StatusInterval.TotalMilliseconds };

    /// <summary>ED-UP's launcher, looked up once per <see cref="RefreshList"/>.</summary>
    private string? edupPath;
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
    public CompanionAppsPage(TabPage page, AppStore store, Action<string> log, Action<string> appendConsole, Func<Profile?> currentProfile)
    {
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

        this.edupLabel = new Label { Location = new Point(9, 37), Size = new Size(width - 130, 15), AutoEllipsis = true, Visible = false };
        this.edupButton = newButton("Add ED-UP", addEdup_Click);
        this.edupButton.Location = new Point(width - 6 - 110, 32);
        this.edupButton.Size = new Size(110, 23);
        this.edupButton.Visible = false;

        // 75 wide at least, like the designer's buttons: at 90 the two rows nearly touched and read as one (v0.7).
        Button[] row = CodeLayout.PlaceRow(6, 62, font, scale, 75,
            newButton("Add...", add_Click),
            newButton("Edit...", edit_Click),
            newButton("Remove", remove_Click),
            newButton("Move up", (_, _) => move(down: false)),
            newButton("Move down", (_, _) => move(down: true)));
        this.startForLaunch = newButton("Start for this launch", startForLaunch_Click);
        this.startForLaunch.Enabled = false;
        this.kill = newButton("Kill", kill_Click);
        this.kill.Enabled = false;
        Button[] actions = CodeLayout.PlaceRow(6, 62, font, scale, 75, newButton("Start", start_Click), this.startForLaunch, this.kill);
        CodeLayout.AlignRight(width - 6, actions);

        var info = new Label
        {
            Location = new Point(9, 92),
            Size = new Size(width - 15, 30),
            Text = "Pre-launch apps run before each run of the game and are waited for (for example an updater). Parallel apps start "
                + "alongside the game. Apps that are already running are left alone. Profiles choose which apps start.",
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
        this.list.Columns.Add("Close when the game quits", CodeLayout.Scaled(160, scale));
        this.list.Columns.Add("Default on", CodeLayout.Scaled(75, scale));
        this.list.Columns.Add("Status", CodeLayout.Scaled(220, scale));
        this.list.DoubleClick += edit_Click;
        this.list.SelectedIndexChanged += (_, _) => updateKill();

        Control[] controls = [this.enabled, this.edupLabel, this.edupButton, .. row, .. actions, info, this.list];
        CodeLayout.Scale(scale, controls);
        page.Controls.AddRange(controls);

        this.statusTimer.Tick += async (_, _) => await RefreshStatusAsync();
        this.statusTimer.Start();
        page.Disposed += (_, _) =>
        {
            this.statusTimer.Dispose();
            this.icons.Dispose();
            this.manualRuns.Dispose();
        };
    }

    /// <summary>Whether the launch started this exe path (status "Running (started by launch)"). Set by the launch code.</summary>
    public Func<string, bool> StartedByLaunch { get; set; } = _ => false;

    /// <summary>Starts an app as part of the running launch ("Start for this launch"). Set by the launch code.</summary>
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

        this.edupPath = EdupDetector.Find();
        bool offerEdup = this.edupPath != null && !this.store.Companions.Any(a => samePath(a.Path, this.edupPath));
        this.edupLabel.Text = offerEdup ? "ED-UP found: " + this.edupPath : "";
        this.edupLabel.Visible = offerEdup;
        this.edupButton.Visible = offerEdup;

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
                item.SubItems.Add(File.Exists(app.Path) ? "" : "Missing exe");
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
            Dictionary<int, string> statuses = await Task.Run(() =>
            {
                List<ProcessEntry> processes = CompanionProcesses.Snapshot();
                return apps.ToDictionary(a => a.Id, a =>
                    !File.Exists(a.Path) ? "Missing exe"
                    : !CompanionProcesses.IsRunning(a.Path, processes) ? "Not running"
                    : "Running");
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

    private static bool samePath(string a, string b)
    {
        try
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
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

        // The image list keeps its own copy.
        this.icons.Images.Add(image);
        image.Dispose();
        return this.icons.Images.Count - 1;
    }

    private CompanionApp? selectedApp() =>
        this.list.SelectedItems.Count > 0 && this.list.SelectedItems[0].Tag is int id ? this.store.GetCompanion(id) : null;

    /// <summary>The window, or the page itself once it has left the window (while closing), so a message box never gets null.</summary>
    private IWin32Window owner() => (IWin32Window?)this.page.FindForm() ?? this.page;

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
        if (!save("Companion apps", () => this.store.UpdateConfig(c => c with { CompanionAppsEnabled = on })))
        {
            // Not saved: show the stored value again.
            this.refreshingControls = true;
            this.enabled.Checked = this.store.Config.CompanionAppsEnabled;
            this.refreshingControls = false;
        }
    }

    private void add_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = EditCompanionApp.Ask(owner(), null, isNew: true);
        if (app != null)
        {
            CompanionApp? added = null;
            save("Add companion app", () => added = this.store.AddCompanion(app));
            RefreshList(added?.Id);
        }
    }

    private void addEdup_Click(object? sender, EventArgs e)
    {
        if (this.edupPath == null)
        {
            return;
        }

        // Shown in the dialog first, so the user sees what the hook does and can change it.
        CompanionApp? app = EditCompanionApp.Ask(owner(), EdupDetector.NewApp(this.edupPath), isNew: true);
        if (app != null)
        {
            CompanionApp? added = null;
            save("Add ED-UP", () => added = this.store.AddCompanion(app));
            RefreshList(added?.Id);
        }
    }

    private void edit_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            info("Select an app first.", "Edit companion app");
            return;
        }

        CompanionApp? edited = EditCompanionApp.Ask(owner(), app, isNew: false);
        if (edited != null)
        {
            save("Edit companion app", () => this.store.UpdateCompanion(edited));
            RefreshList();
        }
    }

    private void remove_Click(object? sender, EventArgs e)
    {
        const string title = "Remove companion app";
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            info("Select an app first.", title);
            return;
        }

        IReadOnlyList<string> usedBy = this.store.ProfilesUsingCompanion(app.Id);
        string uses = usedBy.Count == 0 ? "No profile uses it." : "It's ticked in " + usedBy.Count + " profile(s): " + string.Join(", ", usedBy) + ".";
        DialogResult answer = MessageBox.Show(owner(), "Remove " + app.Name + " from the list? " + uses + " The program itself isn't touched.",
            title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer == DialogResult.Yes)
        {
            save(title, () => this.store.RemoveCompanion(app.Id));
            RefreshList();
        }
    }

    private void move(bool down)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            info("Select an app first.", "Move companion app");
            return;
        }

        bool moved = false;
        save("Move companion app", () => moved = this.store.MoveCompanion(app.Id, down));
        if (moved)
        {
            RefreshList(app.Id);
        }
    }

    /// <summary>Starts the app now, outside a launch and untracked. A pre-launch app runs with its output in the console.</summary>
    private async void start_Click(object? sender, EventArgs e)
    {
        if (sender is Button button)
        {
            await whileDisabled(button, startSelectedAsync, () => button.Enabled = true);
        }
    }

    private async Task startSelectedAsync()
    {
        const string title = "Start companion app";
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            info("Select an app first.", title);
            return;
        }

        if (!File.Exists(app.Path))
        {
            info("The program doesn't exist: " + app.Path, title);
            return;
        }

        bool running = await Task.Run(() => CompanionProcesses.IsRunning(app.Path, CompanionProcesses.Snapshot()));
        if (this.closing)
        {
            return;
        }

        if (running)
        {
            info(app.Name + " is already running.", title);
            return;
        }

        Profile? profile = this.currentProfile();
        if (!CompanionArgs.TryBuildFor(app, this.store.Config.GameDir, profile, out List<string> args, out string reason))
        {
            info(app.Name + " wasn't started: " + reason + (profile == null ? " (no profile selected)." : "."), title);
            return;
        }

        this.log("Starting " + app.Name + " (" + app.Path + ")" + (args.Count > 0 ? " with: " + string.Join(" ", args) : ""));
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
            await Task.Run(() => CompanionProcesses.StartParallel(app, args, appendRaw));
        }

        await RefreshStatusAsync(force: true);
    }

    /// <summary>Starts the app like a parallel app of the running launch, so "close when the game quits" applies to it.</summary>
    private async void startForLaunch_Click(object? sender, EventArgs e)
    {
        CompanionApp? app = selectedApp();
        if (app == null)
        {
            info("Select an app first.", "Start for this launch");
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
            info("Select an app first.", title);
            return;
        }

        DialogResult answer = MessageBox.Show(owner(),
            "Close every running " + app.Name + " (" + app.Path + ")? Each gets 5 seconds to close, then it's ended. "
            + "This includes instances you started yourself.",
            title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        CloseResult result = await Task.Run(() => CompanionProcesses.CloseAllAsync(app.Path, app.Name, appendRaw));
        if (this.closing)
        {
            return;
        }

        this.log(result.Found == 0 ? app.Name + " wasn't running."
            : result.Left > 0 ? app.Name + ": " + result.Left + " of " + result.Found + " process(es) still running (see above)."
            : "Closed " + app.Name + " (" + result.Found + " process(es)).");

        await RefreshStatusAsync(force: true);
    }

    private void appendRaw(string text) => this.appendConsole(text);

    /// <summary>Runs a store change; a failed save is shown as a warning. False if it failed (nothing changed then).</summary>
    private bool save(string title, Action change)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(owner(), ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void info(string message, string title) =>
        MessageBox.Show(owner(), message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    private static Button newButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            UseVisualStyleBackColor = true,
        };
        button.Click += click;
        return button;
    }
}
