namespace ed_min_launcher_gui
{
    /// <summary>Companion apps around a launch (v0.6, docs/plan.md "Launch"). Part of <see cref="MainForm"/>. UI thread only.</summary>
    public partial class MainForm
    {
        private static readonly TimeSpan CompanionClosePoll = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Exe paths of "close when the game quits" apps that a launch started. Closed once Elite has gone after the launch;
        /// a new launch takes over the ones not closed yet (the close is cancelled). A path leaves the set when its close starts.
        /// </summary>
        private readonly HashSet<string> companionsStarted = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Cancels the close of <see cref="companionsStarted"/> (a new launch, or closing the GUI).</summary>
        private CancellationTokenSource? companionCloseCts;

        /// <summary>The close of <see cref="companionsStarted"/> last started; a new launch waits for it before it starts anything.</summary>
        private Task? companionCloseTask;

        /// <summary>True while that close is closing apps (not while it waits for the game): a new launch says it waits.</summary>
        private bool companionClosingApps;

        /// <summary>The profile of the launch in progress, for "Start for this launch"; null when no launch runs.</summary>
        private int? companionLaunchProfileId;

        private void initCompanions()
        {
            this.companionsPage.StartedByLaunch = path => this.companionsStarted.Contains(path);
            this.companionsPage.StartForLaunch = startForLaunchAsync;
        }

        /// <summary>
        /// At the start of a launch: a pending close from the previous launch is called off, and the apps it hasn't closed
        /// are this launch's now. Returns that close, or null: it may still be closing one app (up to about 5 s), and the
        /// launch must wait for it, or it would see that app as already running and the close would then kill it.
        /// </summary>
        private Task? beginCompanionLaunch(int profileId)
        {
            this.companionCloseCts?.Cancel();
            this.companionCloseCts = null;
            Task? closing = this.companionCloseTask;
            this.companionCloseTask = null;
            this.companionLaunchProfileId = profileId;
            this.companionsPage.LaunchActive = true;
            return closing;
        }

        /// <summary>
        /// The profile's ticked apps in list order, or none when companion apps are off globally or for the profile, or in a
        /// secondary window (the main window's launches start them).
        /// </summary>
        private List<CompanionApp> companionAppsFor(Profile profile) =>
            !this.secondary && this.store.Config.CompanionAppsEnabled && profile.CompanionApps
                ? [.. this.store.Companions.Where(a => profile.CompanionAppIds.Contains(a.Id))]
                : [];

        /// <summary>
        /// Before each run: the pre-launch apps, one at a time, each waited for. A failure is logged and the launch carries on.
        /// False if the launch was cancelled meanwhile.
        /// </summary>
        private async Task<bool> runPreLaunchCompanionsAsync(Profile profile, CancellationToken token)
        {
            foreach (CompanionApp app in companionAppsFor(profile).Where(a => a.IsPreLaunch))
            {
                if (token.IsCancellationRequested)
                {
                    return false;
                }

                List<string>? args = await prepareCompanionAsync(app, profile);
                if (args == null)
                {
                    continue;
                }

                log("Running " + app.Name + " before the game" + describeArgs(args) + "...");
                int? code = await CompanionProcesses.RunPreLaunchAsync(app, args, this.store.Config.HideTokens, appendConsole, token);
                if (token.IsCancellationRequested)
                {
                    log("Launch cancelled while " + app.Name + " ran.");
                    return false;
                }

                if (code != null)
                {
                    log(app.Name + " exited: " + code + (code == 0 ? "" : ". The launch carries on."));
                }
            }

            return !token.IsCancellationRequested;
        }

        /// <summary>Before each run, after the bindings/graphics swap: starts the parallel apps that aren't running.</summary>
        private async Task startParallelCompanionsAsync(Profile profile)
        {
            foreach (CompanionApp app in companionAppsFor(profile).Where(a => !a.IsPreLaunch))
            {
                List<string>? args = await prepareCompanionAsync(app, profile);
                if (args != null)
                {
                    await startTrackedAsync(app, args);
                }
            }

            _ = this.companionsPage.RefreshStatusAsync();
        }

        /// <summary>
        /// Starts an app like a parallel one and, for a parallel app with "close when the game quits", remembers its path for
        /// the end of the launch. A pre-launch app ("Start for this launch") is never tracked: the tick only applies to parallel
        /// apps, and the dialog keeps it saved when the mode changes.
        /// </summary>
        private async Task startTrackedAsync(CompanionApp app, List<string> args)
        {
            log("Starting " + app.Name + describeArgs(args) + ".");
            ProcessNode? root = null;
            bool started = await Task.Run(() => CompanionProcesses.StartParallel(app, args, appendConsole, out root));
            if (root is ProcessNode node)
            {
                this.companionsPage.Tracker.Track(app.Path, node);
            }

            if (started && !app.IsPreLaunch && app.KillOnQuit)
            {
                this.companionsStarted.Add(app.Path);
            }
        }

        /// <summary>
        /// The arguments to start <paramref name="app"/> with, or null (logged) when it's skipped: missing exe, a folder token
        /// without a value, or already running (then it's left alone, and never closed by this launch unless an earlier
        /// launch started it). Running includes an app the GUI started through a launcher stub (<see cref="CompanionTracker"/>),
        /// so a restart doesn't start it a second time.
        /// </summary>
        private async Task<List<string>?> prepareCompanionAsync(CompanionApp app, Profile profile)
        {
            if (!File.Exists(app.Path))
            {
                log(app.Name + " skipped: the program doesn't exist (" + app.Path + ").");
                return null;
            }

            if (!CompanionArgs.TryBuildFor(app, this.store.Config.GameDir, profile, out List<string> args, out string reason))
            {
                log(app.Name + " skipped: " + reason + ".");
                return null;
            }

            if (await this.companionsPage.Tracker.IsRunningAsync(app.Path))
            {
                log(app.Name + " is already running, left alone.");
                return null;
            }

            return args;
        }

        private static string describeArgs(List<string> args) => args.Count == 0 ? "" : " with: " + string.Join(" ", args);

        /// <summary>
        /// At the end of a launch (last run done, cancelled, failed; before the auto-close countdown): closes the apps the
        /// launch started with "close when the game quits", once no Elite runs. When no Elite runs now, the returned task
        /// ends once they're closed, so auto-close can't cut the close short; otherwise it ends at once and the close waits
        /// for the game in the background. Safe to call twice (the sync part runs before the first await).
        /// </summary>
        private async Task endCompanionLaunchAsync()
        {
            if (this.companionLaunchProfileId == null)
            {
                return;
            }

            this.companionLaunchProfileId = null;
            if (!this.IsDisposed && !this.Disposing)
            {
                this.companionsPage.LaunchActive = false;
            }

            if (this.companionsStarted.Count == 0 || this.formClosingConfirmed)
            {
                return;
            }

            var cts = new CancellationTokenSource();
            this.companionCloseCts = cts;
            Task closing = closeCompanionsWhenGameClosedAsync(cts);
            this.companionCloseTask = closing;
            if (!await Task.Run(OptionsSwap.IsEliteRunning))
            {
                await closing;
            }
        }

        private async Task closeCompanionsWhenGameClosedAsync(CancellationTokenSource cts)
        {
            try
            {
                bool told = false;
                while (await Task.Run(OptionsSwap.IsEliteRunning))
                {
                    if (!told)
                    {
                        log("Companion apps started by the launch close once Elite has closed.");
                        told = true;
                    }

                    await Task.Delay(CompanionClosePoll, cts.Token);
                }

                if (cts.IsCancellationRequested)
                {
                    return;
                }

                // One at a time, so a new launch that cancels this keeps the apps not closed yet.
                this.companionClosingApps = true;
                foreach (string path in this.companionsStarted.ToList())
                {
                    cts.Token.ThrowIfCancellationRequested();
                    if (!this.companionsStarted.Remove(path))
                    {
                        continue;
                    }

                    string name = this.store.Companions.FirstOrDefault(a => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase))?.Name
                        ?? Path.GetFileNameWithoutExtension(path);
                    List<ProcessNode> tracked = this.companionsPage.Tracker.For(path);
                    CloseResult result = await Task.Run(() => CompanionProcesses.CloseAllAsync(path, name, appendConsole, tracked));
                    if (result.Left > 0)
                    {
                        log(name + " couldn't be closed: " + result.Left + " process(es) still running.");
                    }
                    else if (result.Found > 0)
                    {
                        log("Closed " + name + ".");
                    }
                }

                _ = this.companionsPage.RefreshStatusAsync();
            }
            catch (OperationCanceledException)
            {
                // A new launch took the apps over, or the GUI is closing (then they keep running).
            }
            finally
            {
                this.companionClosingApps = false;
                if (this.companionCloseCts == cts)
                {
                    this.companionCloseCts = null;
                }

                cts.Dispose();
            }
        }

        /// <summary>The tab's "Start for this launch": starts the app like a parallel one of the running launch.</summary>
        private async Task startForLaunchAsync(CompanionApp app)
        {
            Profile? profile = this.store.GetProfile(this.companionLaunchProfileId);
            if (profile == null)
            {
                Ui.Info(this, "No launch is running.", "Start for this launch");
                return;
            }

            List<string>? args = await prepareCompanionAsync(app, profile);
            if (args != null)
            {
                await startTrackedAsync(app, args);
            }
        }
    }
}
