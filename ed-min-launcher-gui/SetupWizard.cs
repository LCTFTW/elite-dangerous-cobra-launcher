namespace ed_min_launcher_gui;

/// <summary>
/// The first-start setup (v0.8.1, docs/plan.md): game folder, min-ed-launcher, the first account, ED-UP, the first
/// profile. Each page saves when the user goes past it; Cancel keeps what was saved and creates no profile. It only adds,
/// never deletes or overwrites (also when run again with <c>--setup</c>). The logic without UI is in
/// <see cref="FirstStartSetup"/>. Built in code like <c>InitializeComponent</c>, so display scaling scales it.
/// </summary>
internal sealed class SetupWizard : Form
{
    private const string Title = "Set up " + AppTitle.Name;
    private const int PageWidth = 496;

    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly Action<Cmdr, Control> openLogin;
    private readonly Func<CancellationToken, Task<IReadOnlyList<MinEdRelease>>> getReleases;
    private readonly string optionsFolder;
    private readonly IReadOnlyList<DetectedApp> knownApps;
    private readonly CancellationTokenSource closing = new();

    private readonly Panel[] pages;
    private int page;
    private readonly Button back;
    private readonly Button next;
    private readonly Button cancel;

    // Game
    private readonly TextBox gameDir;
    private readonly Label[] checkLines;

    // min-ed-launcher
    private readonly Label installed;
    private readonly ComboBox versions;
    private readonly Button install;
    private readonly Label installStatus;
    private bool installing;
    private bool releasesLoaded;

    // Account
    private readonly RadioButton frontier;
    private readonly RadioButton steam;
    private readonly Panel frontierPanel;
    private readonly Panel steamPanel;
    private readonly TextBox cmdrName;
    private readonly TextBox cmdrAlias;
    private readonly TextBox launchOption;
    private Cmdr? cmdr;

    // Companion apps
    private readonly CheckedListBox apps;
    private readonly Label appsNote;
    private readonly Label noApps;

    // Done
    private readonly Label summary;

    /// <param name="exePath">This program's path, for the Steam launch option.</param>
    /// <param name="openLogin">Opens min-ed-launcher's login window for a saved CMDR (the main window's Log in...), messages over the given window.</param>
    /// <param name="getReleases">The min-ed-launcher release list (GitHub).</param>
    /// <param name="optionsFolder">The game's settings folder, for its check.</param>
    /// <param name="knownApps">The known companion apps found on this PC (<see cref="KnownApps.DetectReal"/>), v0.9; ED-UP only before.</param>
    public SetupWizard(AppStore store, string? exePath, Action<string> log, Action<Cmdr, Control> openLogin,
        Func<CancellationToken, Task<IReadOnlyList<MinEdRelease>>> getReleases, string optionsFolder, IReadOnlyList<DetectedApp> knownApps)
    {
        this.store = store;
        this.log = log;
        this.openLogin = openLogin;
        this.getReleases = getReleases;
        this.optionsFolder = optionsFolder;
        this.knownApps = knownApps;

        // The dialog pattern for forms built in code (docs/gotchas.md): controls first, autoscale settings after them.
        SuspendLayout();

        // Page 1: game folder.
        this.gameDir = new TextBox { Location = new Point(0, 64), Size = new Size(415, 20), Text = store.Config.GameDir, TabIndex = 0 };
        this.gameDir.TextChanged += (_, _) => showChecks();
        var browse = new Button { Text = "Browse...", Location = new Point(421, 62), Size = new Size(75, 23), TabIndex = 1 };
        browse.Click += browse_Click;
        this.checkLines = [.. Enumerable.Range(0, 4).Select(i => new Label { Location = new Point(0, 96 + i * 22), Size = new Size(PageWidth, 18) })];
        Panel gamePage = newPage("Game folder",
            "Where Elite Dangerous is installed: the folder with EDLaunch.exe. It was looked for in your Steam libraries and the Frontier launcher's folder.",
            [this.gameDir, browse, .. this.checkLines]);

        // Page 2: min-ed-launcher.
        this.installed = new Label { Location = new Point(0, 64), Size = new Size(PageWidth, 32) };
        this.versions = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(0, 104), Size = new Size(220, 21), TabIndex = 0 };
        this.install = new Button { Text = "Install", Location = new Point(226, 103), Size = new Size(75, 23), TabIndex = 1 };
        this.install.Click += install_Click;
        this.installStatus = new Label { Location = new Point(0, 134), Size = new Size(PageWidth, 48) };
        Panel minEdPage = newPage("min-ed-launcher",
            "This launcher runs min-ed-launcher, a community launcher, to log in and start the game. It goes in the game folder.",
            [this.installed, this.versions, this.install, this.installStatus]);

        // Page 3: account.
        this.frontier = new RadioButton { Text = "Frontier account (a CMDR)", Location = new Point(0, 64), Size = new Size(240, 20), Checked = true, TabIndex = 0 };
        this.steam = new RadioButton { Text = "Steam account", Location = new Point(246, 64), Size = new Size(240, 20), TabIndex = 1 };
        this.frontier.CheckedChanged += (_, _) => showAccountPanel();
        this.cmdrName = new TextBox { Location = new Point(90, 0), Size = new Size(200, 20), TabIndex = 0 };
        this.cmdrAlias = new TextBox { Location = new Point(90, 26), Size = new Size(200, 20), TabIndex = 1 };
        var login = new Button { Text = "Log in...", Location = new Point(0, 116), Size = new Size(100, 23), TabIndex = 2 };
        login.Click += login_Click;
        this.frontierPanel = new Panel { Location = new Point(0, 94), Size = new Size(PageWidth, 176) };
        this.frontierPanel.Controls.AddRange([
            new Label { Text = "CMDR name", Location = new Point(0, 3), Size = new Size(88, 18) },
            this.cmdrName,
            new Label { Text = "Alias", Location = new Point(0, 29), Size = new Size(88, 18) },
            this.cmdrAlias,
            new Label
            {
                Text = "The alias is min-ed-launcher's name for this account's login, such as main or alt1 (no spaces).",
                Location = new Point(0, 54), Size = new Size(PageWidth, 18),
            },
            new Label
            {
                Text = "Log in opens min-ed-launcher in its own window: enter your email, password and the code Frontier sends you "
                    + "there. This launcher never sees them. You can also log in later under Configuration > Profiles.",
                Location = new Point(0, 76), Size = new Size(PageWidth, 36),
            },
            login,
        ]);
        this.launchOption = new TextBox
        {
            Location = new Point(0, 2),
            Size = new Size(415, 20),
            ReadOnly = true,
            Text = exePath == null ? "" : SteamLaunch.LaunchOption(exePath),
            TabIndex = 0,
        };
        var copy = new Button { Text = "Copy", Location = new Point(421, 0), Size = new Size(75, 23), TabIndex = 1 };
        copy.Click += copy_Click;
        this.steamPanel = new Panel { Location = new Point(0, 94), Size = new Size(PageWidth, 176), Visible = false };
        this.steamPanel.Controls.AddRange([
            this.launchOption,
            copy,
            new Label
            {
                Text = "Paste this into Steam: Elite Dangerous > Properties > Launch Options. Then start the game from Steam: "
                    + "Steam starts this launcher, with the Steam account at the top of the CMDR list. It's also on Configuration > General.",
                Location = new Point(0, 30), Size = new Size(PageWidth, 48),
            },
        ]);
        Panel accountPage = newPage("Account", "Which account should the launcher start with? You pick the CMDR and the profile separately.",
            [this.frontier, this.steam, this.frontierPanel, this.steamPanel]);

        // Page 4: companion apps.
        // v0.9: every known app found (known-apps.json), ticked; ED-UP only before.
        this.apps = new CheckedListBox { Location = new Point(0, 64), Size = new Size(PageWidth, 84), CheckOnClick = true, IntegralHeight = false, HorizontalScrollbar = true, TabIndex = 0 };
        this.appsNote = new Label
        {
            Text = "Ticked apps are added under Companion apps and used by this profile. Pre-launch apps run before each launch.",
            Location = new Point(0, 154),
            Size = new Size(PageWidth, 32),
        };
        this.noApps = new Label
        {
            Text = "No companion apps found. You can add apps (EDMC, EDDiscovery, ...) under the Companion apps tab.",
            Location = new Point(0, 64),
            Size = new Size(PageWidth, 32),
        };
        Panel appsPage = newPage("Companion apps", "Programs that run with the game. This launcher can start and close them for each launch.",
            [this.apps, this.appsNote, this.noApps]);
        foreach (DetectedApp app in knownApps)
        {
            // Only the apps meant for every launch (ED-UP) are pre-ticked: with ten known apps, ticking all would start them all (v0.9.1).
            this.apps.Items.Add(new AppItem(app), isChecked: app.App.DefaultOn);
        }

        // Page 5: done.
        this.summary = new Label { Location = new Point(0, 64), Size = new Size(PageWidth, 36) };
        Panel donePage = newPage("Done", "Finish selects this account, creates the profile and opens it, so you can check its settings:",
            [this.summary,
             new Label
             {
                 Text = "Profiles, CMDRs and companion apps can be changed any time under Configuration and Companion apps.",
                 Location = new Point(0, 110), Size = new Size(PageWidth, 32),
             }]);

        this.pages = [gamePage, minEdPage, accountPage, appsPage, donePage];

        this.back = new Button { Text = "< Back", Location = new Point(271, 296), Size = new Size(75, 23), TabIndex = 10 };
        this.next = new Button { Text = "Next >", Location = new Point(352, 296), Size = new Size(75, 23), TabIndex = 11 };
        this.cancel = new Button { Text = "Cancel", Location = new Point(433, 296), Size = new Size(75, 23), TabIndex = 12, DialogResult = DialogResult.Cancel };
        this.back.Click += (_, _) => showPage(this.page - 1);
        this.next.Click += next_Click;
        Controls.AddRange([.. this.pages, this.back, this.next, this.cancel]);
        AcceptButton = this.next;
        CancelButton = this.cancel;

        Text = Title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(520, 331);
        ResumeLayout(false);
        PerformLayout();

        FormClosing += (_, e) =>
        {
            if (this.installing && DialogResult != DialogResult.OK
                && !Ui.Confirm(this, "min-ed-launcher is still being installed. Stop the install and close the setup?", Title))
            {
                e.Cancel = true;
                return;
            }

            this.closing.Cancel();
        };
        Disposed += (_, _) => this.closing.Dispose();
        showPage(0);
    }

    /// <summary>The profile Finish created, or null.</summary>
    public Profile? CreatedProfile { get; private set; }

    /// <summary>Which page shows (0 = game folder), for the render preview.</summary>
    public int PageIndex => this.page;

    /// <summary>Shows page <paramref name="index"/> (0 to 4), for the render preview.</summary>
    public void ShowPageForPreview(int index) => showPage(index);

    private static Panel newPage(string heading, string intro, Control[] controls)
    {
        var panel = new Panel { Location = new Point(12, 12), Size = new Size(PageWidth, 272), Visible = false };
        var title = new Label { Text = heading, Location = new Point(0, 0), Size = new Size(PageWidth, 22) };
        title.Font = new Font(title.Font.FontFamily, 11F, FontStyle.Bold);
        var text = new Label { Text = intro, Location = new Point(0, 26), Size = new Size(PageWidth, 32) };
        panel.Controls.AddRange([title, text, .. controls]);
        return panel;
    }

    private void showPage(int index)
    {
        this.page = Math.Clamp(index, 0, this.pages.Length - 1);
        for (int i = 0; i < this.pages.Length; i++)
        {
            this.pages[i].Visible = i == this.page;
        }

        switch (this.page)
        {
            case 0: showChecks(); break;
            case 1: showMinEdLauncher(); break;
            case 2: showAccount(); break;
            case 3: showApps(); break;
            case 4: showSummary(); break;
        }

        this.back.Enabled = this.page > 0 && !this.installing;
        this.next.Enabled = !this.installing;
        this.next.Text = this.page == this.pages.Length - 1 ? "Finish" : "Next >";
    }

    private void next_Click(object? sender, EventArgs e)
    {
        bool ok = this.page switch
        {
            0 => saveGameFolder(),
            2 => saveAccount(),
            3 => saveApps(),
            4 => finish(),
            _ => true,
        };
        if (ok && this.page < this.pages.Length - 1)
        {
            showPage(this.page + 1);
        }
    }

    // --- Game folder ---

    private void showChecks()
    {
        GameFolderChecks checks = FirstStartSetup.CheckGameFolder(this.gameDir.Text, this.optionsFolder);
        setCheck(0, checks.EliteFound, "Elite Dangerous found", "Elite Dangerous not found in this folder");
        setCheck(1, true, checks.SteamInstall ? "Steam install" : "Frontier (or other) install", "");
        setCheck(2, checks.OptionsFolderFound, "Game settings folder found",
            "Game settings folder not found yet: it appears after the game has run once");
        setCheck(3, checks.MinEdLauncherFound, "min-ed-launcher found in the game folder", "min-ed-launcher not installed yet (next page)");
    }

    private void setCheck(int line, bool good, string goodText, string badText) =>
        this.checkLines[line].Text = (good ? "✓ " : "✗ ") + (good ? goodText : badText);

    private void browse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select the Elite Dangerous folder (the one with EDLaunch.exe)",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };
        string current = this.gameDir.Text.Trim();
        if (current.Length > 0 && Directory.Exists(current))
        {
            dialog.InitialDirectory = current;
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            this.gameDir.Text = dialog.SelectedPath;
        }
    }

    private bool saveGameFolder()
    {
        string dir = this.gameDir.Text.Trim();
        if (dir.Length == 0 || !Directory.Exists(dir))
        {
            Ui.Info(this, dir.Length == 0 ? "Choose the Elite Dangerous folder (Browse...)." : "That folder doesn't exist: " + dir, Title);
            return false;
        }

        if (!FirstStartSetup.CheckGameFolder(dir, this.optionsFolder).EliteFound
            && !Ui.Confirm(this, "Elite Dangerous wasn't found in " + dir + " (no EDLaunch.exe or game files). Use this folder anyway?", Title))
        {
            return false;
        }

        bool hasLauncher = File.Exists(Path.Combine(dir, GameDirDetector.LauncherExe));
        return Ui.TrySave(this, Title, () => this.store.UpdateConfig(c => c with
        {
            GameDir = dir,
            MinEdLauncherExecutable = hasLauncher ? GameDirDetector.LauncherExe : c.MinEdLauncherExecutable,
        }), log: this.log);
    }

    // --- min-ed-launcher ---

    private string launcherPath()
    {
        AppConfig config = this.store.Config;
        string exe = config.MinEdLauncherExecutable.Length > 0 ? config.MinEdLauncherExecutable : MinEdLauncherInstaller.ExeName;
        return Path.Combine(config.GameDir, exe);
    }

    private void showMinEdLauncher()
    {
        string? version = MinEdLauncherInstaller.InstalledVersion(launcherPath());
        bool missing = version == null;
        this.installed.Text = missing
            ? "min-ed-launcher isn't installed in the game folder yet. Install it here, or later under Configuration > General."
            : "Installed: min-ed-launcher " + version + ". You can change the version later under Configuration > General.";
        this.versions.Visible = missing;
        this.install.Visible = missing;
        if (missing && !this.releasesLoaded)
        {
            _ = loadReleasesAsync();
        }
    }

    private async Task loadReleasesAsync()
    {
        this.releasesLoaded = true;
        this.install.Enabled = false;
        this.versions.Items.Clear();
        this.versions.Items.Add("Loading...");
        this.versions.SelectedIndex = 0;
        IReadOnlyList<MinEdRelease> list;
        try
        {
            list = await this.getReleases(this.closing.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            list = [];
            if (!this.IsDisposed)
            {
                this.installStatus.Text = "Couldn't load the release list: " + ex.Message + " Go back and forward to try again.";
                this.releasesLoaded = false;
            }
        }

        if (this.IsDisposed)
        {
            return;
        }

        MinEdRelease? best = MinEdLauncherInstaller.DefaultRelease(list);
        this.versions.Items.Clear();
        if (best == null)
        {
            this.versions.Items.Add("(none found)");
        }
        else
        {
            this.versions.Items.Add(new VersionItem("Recommended (" + best.Tag + ")", best));
            foreach (MinEdRelease release in list)
            {
                this.versions.Items.Add(new VersionItem(release.Tag + (MinEdLauncherInstaller.IsCompatible(release) ? "" : " (untested)"), release));
            }
        }

        this.versions.SelectedIndex = 0;
        this.install.Enabled = best != null;
    }

    private sealed record VersionItem(string Text, MinEdRelease Release)
    {
        public override string ToString() => Text;
    }

    private async void install_Click(object? sender, EventArgs e)
    {
        if (this.versions.SelectedItem is not VersionItem item)
        {
            return;
        }

        string dir = this.store.Config.GameDir;
        this.installing = true;
        this.install.Enabled = false;
        this.back.Enabled = false;
        this.next.Enabled = false;
        var progress = new Progress<string>(line =>
        {
            this.log(line);
            if (!this.IsDisposed)
            {
                this.installStatus.Text = line;
            }
        });
        try
        {
            await MinEdLauncherInstaller.InstallAsync(item.Release, dir, progress, this.closing.Token);
            Ui.TrySave(this, Title, () => this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = MinEdLauncherInstaller.ExeName }), log: this.log);
            if (!this.IsDisposed)
            {
                this.installStatus.Text = "Installed min-ed-launcher " + item.Release.Tag + ".";
            }
        }
        catch (OperationCanceledException) when (this.closing.IsCancellationRequested)
        {
            // The setup is closing; the installer has cleaned up its temp folder.
            this.log("min-ed-launcher install stopped.");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TaskCanceledException or TimeoutException)
        {
            this.log("Install failed: " + ex.Message);
            if (!this.IsDisposed)
            {
                this.installStatus.Text = "Installing failed: " + ex.Message;
            }
        }
        finally
        {
            this.installing = false;
            if (!this.IsDisposed)
            {
                showPage(this.page);
                this.install.Enabled = true;
            }
        }
    }

    // --- Account ---

    private void showAccount()
    {
        bool steamInstall = FirstStartSetup.AccountChoices(SteamLaunch.IsSteamInstall(this.store.Config.GameDir)).Contains(SetupAccount.Steam);
        this.steam.Visible = steamInstall && this.launchOption.Text.Length > 0;
        if (!this.steam.Visible)
        {
            this.frontier.Checked = true;
        }

        showAccountPanel();
    }

    private void showAccountPanel()
    {
        this.frontierPanel.Visible = this.frontier.Checked;
        this.steamPanel.Visible = !this.frontier.Checked;
    }

    private SetupAccount account => this.frontier.Checked ? SetupAccount.Frontier : SetupAccount.Steam;

    /// <summary>The CMDR from the boxes: an existing one with that alias, or a new one saved now. Null with a message if not.</summary>
    private Cmdr? saveCmdr()
    {
        string name = this.cmdrName.Text.Trim();
        string alias = this.cmdrAlias.Text.Trim();
        if (FirstStartSetup.ExistingCmdr(name, alias, this.store.Cmdrs, out string? problem) is Cmdr existing)
        {
            if (this.cmdr?.Index != existing.Index)
            {
                this.log("Setup: using the existing CMDR " + existing.Username + " [" + existing.Alias + "].");
            }

            return existing;
        }

        if (problem != null)
        {
            Ui.Info(this, problem, Title);
            return null;
        }

        if (!Ui.TrySave(this, Title, () => this.store.TryAddCmdr(name, alias), log: this.log))
        {
            return null;
        }

        return this.store.Cmdrs.FirstOrDefault(c => string.Equals(c.Alias, alias, StringComparison.OrdinalIgnoreCase));
    }

    private bool saveAccount()
    {
        if (this.account == SetupAccount.Steam)
        {
            return true;
        }

        this.cmdr = saveCmdr();
        return this.cmdr != null;
    }

    private void login_Click(object? sender, EventArgs e)
    {
        this.cmdr = saveCmdr();
        if (this.cmdr != null)
        {
            this.openLogin(this.cmdr, this);
        }
    }

    private void copy_Click(object? sender, EventArgs e)
    {
        try
        {
            Clipboard.SetText(this.launchOption.Text);
            this.log("Copied the Steam launch option.");
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            Ui.Info(this, "Couldn't copy to the clipboard: " + ex.Message + " Select the text and press Ctrl+C instead.", Title);
        }
    }

    // --- Companion apps ---

    /// <summary>A found app in the list; the text says whether Companion apps has it already.</summary>
    private sealed record AppItem(DetectedApp App, bool Added = false)
    {
        public override string ToString() =>
            App.App.Name + (App.ToCompanion().IsPreLaunch ? " (before each launch)" : " (with the game)")
            + (Added ? ", already in Companion apps" : "") + ": " + App.Path;
    }

    private CompanionApp? existing(DetectedApp app) =>
        this.store.Companions.FirstOrDefault(a => app.AllPaths.Any(p => Paths.Same(a.Path, p)));

    private IEnumerable<DetectedApp> tickedApps =>
        this.apps.CheckedItems.Cast<AppItem>().Select(i => i.App);

    private void showApps()
    {
        bool any = this.knownApps.Count > 0;
        this.apps.Visible = any;
        this.appsNote.Visible = any;
        this.noApps.Visible = !any;

        // Rebuilt for the "already in Companion apps" text (Back after Next adds them); ticks are kept.
        var ticked = tickedApps.ToHashSet();
        this.apps.BeginUpdate();
        try
        {
            this.apps.Items.Clear();
            foreach (DetectedApp app in this.knownApps)
            {
                this.apps.Items.Add(new AppItem(app, existing(app) != null), ticked.Contains(app));
            }
        }
        finally
        {
            this.apps.EndUpdate();
        }
    }

    private bool saveApps()
    {
        foreach (DetectedApp app in tickedApps.Where(a => existing(a) == null).ToList())
        {
            if (!Ui.TrySave(this, Title, () => this.store.AddCompanion(app.ToCompanion()), log: this.log))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The ticked apps' ids in Companion apps (after <see cref="saveApps"/> added them). Not from <c>apps.Visible</c>:
    /// that reads false on every page but this one, as the page's panel is hidden.
    /// </summary>
    private List<int> tickedIds =>
        this.knownApps.Count > 0 ? [.. tickedApps.Select(existing).OfType<CompanionApp>().Select(c => c.Id)] : [];

    // --- Done ---

    private Profile newProfile() => FirstStartSetup.BuildProfile(this.tickedIds, this.store.Profiles.Select(p => p.Name));

    /// <summary>The account selected with the new profile (v0.10). Only once the Frontier choice has a CMDR.</summary>
    private LaunchAccount newAccount() => FirstStartSetup.Account(this.account, this.cmdr);

    private void showSummary()
    {
        if (this.account == SetupAccount.Frontier && this.cmdr == null)
        {
            this.summary.Text = "";
            return;
        }

        Profile profile = newProfile();
        this.summary.Text = FirstStartSetup.Summary(newAccount(), this.cmdr, profile,
            [.. this.store.Companions.Where(c => profile.CompanionAppIds.Contains(c.Id)).Select(c => c.Name)]);
    }

    private bool finish()
    {
        if (this.account == SetupAccount.Frontier && this.cmdr == null)
        {
            showPage(2);
            return false;
        }

        Profile profile = newProfile();
        if (!Ui.TrySave(this, Title, () => CreatedProfile = this.store.AddProfile(profile), log: this.log))
        {
            return false;
        }

        // The new pair is the last launched one (v0.10), so the main window and auto-run start on it. The profile is
        // saved already: a failure here is reported and the setup still finishes, rather than adding it twice.
        LaunchAccount launchAccount = newAccount();
        int createdId = CreatedProfile!.Id;
        Ui.TrySave(this, Title, () => this.store.RememberLaunch(createdId, launchAccount), log: this.log);

        DialogResult = DialogResult.OK;
        return false;
    }
}
