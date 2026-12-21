using System.Diagnostics;
using Velopack;

namespace ed_min_launcher_gui;

/// <summary>
/// The General tab's "Updates" box (v0.9): the daily-check setting, "Check now", what the last check found, and the
/// button that updates (installed) or opens the release page (zip). Built in code under the Steam launch option box
/// (<see cref="CodeLayout"/>, docs/gotchas.md). Results also go to the console.
/// </summary>
internal sealed class UpdatesGroup
{
    /// <summary>The group's size at 100%: as wide as the Steam launch option box, which it sits under.</summary>
    public static readonly Size DesignedSize = new(788, 74);

    private const string Title = "Updates";

    private readonly AppStore store;
    private readonly Action<string> log;
    private readonly Func<Action, bool> saveSetting;
    private readonly Func<string?> blockReason;
    private readonly Action closeForUpdate;
    private readonly bool enabled;
    private readonly CheckBox daily;
    private readonly Button checkNow;
    private readonly Label status;
    private readonly Button action;
    private bool checking;
    private bool updating;
    private bool refreshing;
    private LauncherUpdate? found;

    /// <summary>A downloaded update not applied yet (Velopack doesn't apply it on start, Program): "Restart to update".</summary>
    private VelopackAsset? pending;

    /// <summary>Cancelled when the box goes with the window: stops a running download.</summary>
    private readonly CancellationTokenSource closing = new();

    /// <summary>The update download fails when no progress arrives for this long.</summary>
    private static readonly TimeSpan DownloadIdleTimeout = TimeSpan.FromSeconds(60);

    /// <param name="page">The General tab page, already scaled by Windows; the group is added to it.</param>
    /// <param name="above">The Steam launch option box on it (shown or not): the group goes under it, at its factors.</param>
    /// <param name="saveSetting">Saves a settings change (the main window's, with its error message).</param>
    /// <param name="blockReason">Why an update can't run now (a launch, the game), or null when it can.</param>
    /// <param name="closeForUpdate">Closes the main window so Velopack can apply the update and restart.</param>
    /// <param name="enabled">False in a secondary window: no checks, no updates.</param>
    public UpdatesGroup(TabPage page, Control above, AppStore store, Action<string> log, Func<Action, bool> saveSetting, Func<string?> blockReason,
        Action closeForUpdate, bool enabled)
    {
        this.store = store;
        this.log = log;
        this.saveSetting = saveSetting;
        this.blockReason = blockReason;
        this.closeForUpdate = closeForUpdate;
        this.enabled = enabled;
        SizeF factors = CodeLayout.Factors(above.Size, SteamLaunchGroup.DesignedSize);

        Group = new GroupBox { Size = DesignedSize, Text = Title };

        Button[] row1 = CodeLayout.PlaceRow(0, 17, page.Font, factors.Width, 75, Ui.NewButton("Check now", checkNow_Click));
        CodeLayout.AlignRight(DesignedSize.Width - 6, row1);
        this.checkNow = row1[0];
        // Sized for the longest text it gets.
        Button[] row2 = CodeLayout.PlaceRow(0, 44, page.Font, factors.Width, 75, Ui.NewButton("Open download page", action_Click));
        CodeLayout.AlignRight(DesignedSize.Width - 6, row2);
        this.action = row2[0];
        this.action.Visible = false;

        this.daily = new CheckBox
        {
            Location = new Point(9, 20),
            Size = new Size(this.checkNow.Left - 6 - 9, 20),
            Text = "Check for Cobra Launcher and min-ed-launcher updates once a day",
        };
        this.daily.CheckedChanged += daily_CheckedChanged;
        this.status = new Label
        {
            Location = new Point(9, 48),
            Size = new Size(this.action.Left - 6 - 9, 18),
            AutoEllipsis = true,
            Text = enabled ? "" : "Updates are checked in the main window.",
        };

        Group.Controls.AddRange([this.daily, .. row1, this.status, .. row2]);
        // No anchors: the window zoom lays out every control from its snapshot (docs/gotchas.md).
        CodeLayout.ScaleUnder(above, factors, Group);
        page.Controls.Add(Group);
        Group.Disposed += (_, _) => this.closing.Cancel();
        Refresh();
    }

    public GroupBox Group { get; }

    /// <summary>Shows the settings' value and what can be clicked now.</summary>
    public void Refresh()
    {
        this.refreshing = true;
        try
        {
            this.daily.Checked = this.store.Config.CheckForUpdates;
        }
        finally
        {
            this.refreshing = false;
        }

        this.daily.Enabled = this.enabled;
        this.checkNow.Enabled = this.enabled && !this.checking && !this.updating;
        this.action.Enabled = this.enabled && !this.checking && !this.updating;
    }

    /// <summary>The start-up check: when the setting is on and the last check is a day old. Errors only go to the console.</summary>
    public Task CheckAtStartAsync()
    {
        if (this.enabled && findPending())
        {
            this.log(AppTitle.Name + " " + this.pending!.Version + " is downloaded: Configuration → General → Restart to update.");
            return Task.CompletedTask;
        }

        AppConfig config = this.store.Config;
        return this.enabled && config.CheckForUpdates && UpdateCheck.IsDue(config.LastUpdateCheck, DateTimeOffset.Now)
            ? checkAsync(manual: false)
            : Task.CompletedTask;
    }

    private async Task checkAsync(bool manual)
    {
        if (this.checking || this.updating)
        {
            return;
        }

        this.checking = true;
        this.status.Text = "Checking...";
        Refresh();
        try
        {
            AppConfig config = this.store.Config;
            string? minEdExe = config.GameDir.Length == 0 ? null
                : Path.Combine(config.GameDir, MinEdLauncherInstaller.ExeNameIn(config));
            UpdateResult result = await UpdateCheck.RunAsync(minEdExe, CancellationToken.None);
            if (Group.IsDisposed)
            {
                return;
            }

            foreach (string line in UpdateCheck.Messages(result, AppInstall.IsInstalled, manual))
            {
                this.log(line);
            }

            if (result.LauncherChecked)
            {
                this.found = result.Launcher;
                this.saveSetting(() => this.store.UpdateConfig(c => c with { LastUpdateCheck = DateTimeOffset.Now }));
            }

            showFound(result);
        }
        finally
        {
            this.checking = false;
            if (!Group.IsDisposed)
            {
                Refresh();
            }
        }
    }

    /// <summary>Looks for a downloaded update (installed copies only) and shows it. True when there is one.</summary>
    private bool findPending()
    {
        try
        {
            this.pending = AppInstall.IsInstalled ? AppInstall.Updates.UpdatePendingRestart : null;
        }
        catch (Exception ex) // Velopack's local package folder unreadable: no offer, the check still runs.
        {
            this.log("Couldn't look for a downloaded update: " + ex.Message);
            this.pending = null;
        }

        showPending();
        return this.pending != null;
    }

    private void showPending()
    {
        if (this.pending is { } asset)
        {
            this.status.Text = AppTitle.Name + " " + asset.Version + " is downloaded and ready.";
            this.action.Text = "Restart to update";
            this.action.Visible = true;
        }
    }

    private void showFound(UpdateResult result)
    {
        if (this.pending != null)
        {
            showPending();
            return;
        }

        string when = DateTime.Now.ToString("t", System.Globalization.CultureInfo.CurrentCulture);
        if (this.found is { } update)
        {
            this.status.Text = AppTitle.Name + " " + update.Version + " is available (you have " + UpdateCheck.Plain(result.Current) + ").";
            this.action.Text = update.Installed != null ? "Update to " + update.Version : "Open download page";
            this.action.Visible = update.Installed != null || update.PageUrl != null;
        }
        else
        {
            this.action.Visible = false;
            this.status.Text = result.LauncherError != null
                ? "Couldn't check (" + when + "): " + result.LauncherError
                : "Up to date: " + UpdateCheck.Compared(result.Current, result.LauncherLatest) + " (checked " + when + ")."
                    + (result.MinEd is { } m ? " min-ed-launcher " + m.VersionText + " is available." : "");
        }
    }

    private void daily_CheckedChanged(object? sender, EventArgs e)
    {
        if (!this.refreshing)
        {
            bool on = this.daily.Checked;
            this.saveSetting(() => this.store.UpdateConfig(c => c with { CheckForUpdates = on }));
        }
    }

    private async void checkNow_Click(object? sender, EventArgs e) => await checkAsync(manual: true);

    private async void action_Click(object? sender, EventArgs e)
    {
        if (this.pending is { } downloaded)
        {
            if (this.blockReason() is string blocked)
            {
                Ui.Info(Group, blocked, Title);
                return;
            }

            applyAndRestart(downloaded);
            return;
        }

        if (this.found is not { } update)
        {
            return;
        }

        if (update.Installed is not { } info)
        {
            if (update.PageUrl != null)
            {
                try
                {
                    using Process? browser = Process.Start(new ProcessStartInfo(update.PageUrl) { UseShellExecute = true });
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    this.log("Couldn't open the browser: " + ex.Message + ". The download page: " + update.PageUrl);
                    Ui.Warn(Group, "Couldn't open the browser: " + ex.Message + Environment.NewLine + Environment.NewLine + update.PageUrl, Title);
                }
            }

            return;
        }

        if (this.blockReason() is string reason)
        {
            Ui.Info(Group, reason, Title);
            return;
        }

        this.updating = true;
        Refresh();
        try
        {
            this.log("Downloading " + AppTitle.Name + " " + update.Version + "...");
            int lastReported = -1;
            // Stops when the window closes, or when no progress arrives for DownloadIdleTimeout.
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(this.closing.Token);
            idle.CancelAfter(DownloadIdleTimeout);
            try
            {
                await AppInstall.Updates.DownloadUpdatesAsync(info, percent =>
                {
                    // Called on a worker thread, maybe after the window or the token went: never throw into Velopack.
                    try
                    {
                        idle.CancelAfter(DownloadIdleTimeout);
                        int step = percent / 25;   // every 25% is enough for the console
                        if (step > lastReported && !Group.IsDisposed)
                        {
                            lastReported = step;
                            Group.BeginInvoke(() => this.log("  " + percent + "%"));
                        }
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
                    {
                        // The window is closing; the download is being cancelled anyway.
                    }
                }, idle.Token);
            }
            catch (OperationCanceledException) when (!this.closing.IsCancellationRequested)
            {
                throw new TimeoutException("The download stalled: no data for " + DownloadIdleTimeout.TotalSeconds + " seconds.");
            }

            if (Group.IsDisposed)
            {
                return;
            }

            this.found = null;
            this.pending = info.TargetFullRelease;
            showPending();

            // Checked again: a launch may have started during the download.
            if (this.blockReason() is string late)
            {
                this.log("The update is downloaded. " + late + " Then: Configuration → General → Restart to update.");
                Ui.Info(Group, late + Environment.NewLine + Environment.NewLine + "The update is downloaded: click Restart to update after that.", Title);
                return;
            }

            applyAndRestart(info.TargetFullRelease);
        }
        catch (Exception ex) // Download or Velopack errors: say so, the app keeps running on this version.
        {
            if (Group.IsDisposed || this.closing.IsCancellationRequested)
            {
                return;   // the window closed during the download
            }

            this.log("The update failed: " + ex.Message);
            Ui.Warn(Group, "The update failed: " + ex.Message, Title);
        }
        finally
        {
            this.updating = false;
            if (!Group.IsDisposed)
            {
                Refresh();
            }
        }
    }

    /// <summary>Starts Velopack's updater (it waits for this process to exit) and closes the window; it restarts with the same arguments.</summary>
    private void applyAndRestart(VelopackAsset asset)
    {
        try
        {
            this.log("Restarting to apply the update...");
            AppInstall.Updates.WaitExitThenApplyUpdates(asset, silent: false, restart: true, AppInstall.RestartArgs(Environment.GetCommandLineArgs().Skip(1)));
            this.closeForUpdate();
        }
        catch (Exception ex) // Velopack couldn't start its updater: the app keeps running on this version.
        {
            this.log("The update failed: " + ex.Message);
            Ui.Warn(Group, "The update failed: " + ex.Message, Title);
        }
    }
}
