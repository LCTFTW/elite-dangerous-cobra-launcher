namespace ed_min_launcher_gui
{
    /// <summary>Launching a profile: countdown, runs, restarts and auto-close. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        private async void button_launch_Click(object? sender, EventArgs e)
        {
            if (this.launchState != LaunchState.Idle)
            {
                this.launchCts?.Cancel();
                return;
            }

            Profile? selectedProfile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
            if (selectedProfile == null)
            {
                Ui.Info(this, "Select a profile first.", "Launch");
                return;
            }

            // v0.10: the selected CMDR (or Steam account) launches, not the profile's own.
            if (selectedAccount() is not LaunchAccount account)
            {
                // Nothing to select without a Steam start when the Steam account is the one in use (the setup's choice).
                bool steamOnly = !this.startedBySteam && (this.store.Cmdrs.Count == 0 || this.store.RememberedAccount() is { IsSteam: true });
                Ui.Info(this, steamOnly ? LaunchArgs.WhyNot(LaunchAccount.Steam, this.secondary) : "Select a CMDR first.", "Launch");
                return;
            }

            await runLaunchAsync(selectedProfile.Id, account, 0);
        }

        private void setState(LaunchState state)
        {
            this.launchState = state;
            showLaunchButtonText();
        }

        private void showButtonCountdown(string button, int seconds)
        {
            this.buttonCountdown = button + " (" + seconds + "s)";
            showLaunchButtonText();
        }

        /// <summary>
        /// While idle, LAUNCH with the selected pair (v0.10, <see cref="LaunchTexts.ButtonText"/>; "(DRY RUN)" while dry
        /// run is on, v0.8); CANCEL during a launch; during a countdown what it cancels and the seconds left (v0.8), e.g.
        /// "CANCEL CLOSE (5s)".
        /// </summary>
        private void showLaunchButtonText()
        {
            if (!this.IsDisposed)
            {
                LaunchAccount? account = selectedAccount();
                this.button_launch.Text = this.launchState == LaunchState.Idle
                    ? LaunchTexts.ButtonText(account, this.store.GetCmdr(account?.CmdrIndex),
                        this.store.GetProfile(this.listBox_profiles.SelectedValue as int?), this.store.Config.DryRun)
                    : this.buttonCountdown ?? "CANCEL";
            }
        }

        /// <summary>
        /// One launch: optional start countdown, then run; while the profile has auto-restart, count down its
        /// delay and run again; then auto-close if configured. Cancel at any point ends the whole launch.
        /// A login prompt, a missing CMDR or a start failure also end it (no restart, no auto-close).
        /// </summary>
        /// <param name="account">Who logs in (v0.10), fixed for the whole launch, restarts included.</param>
        private async Task runLaunchAsync(int profileId, LaunchAccount? account, int startDelay)
        {
            using var cts = new CancellationTokenSource();
            this.launchCts = cts;
            this.launchedSinceStart = true;
            CancellationToken token = cts.Token;
            Task? companionClose = beginCompanionLaunch(profileId);

            // A header in the log file only, so launches are easy to find in it.
            writeLogFile(Environment.NewLine + "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                + " Launch: " + (this.store.GetProfile(profileId)?.Name ?? "?") + " ====" + Environment.NewLine);
            logSetsNotSwitched(profileId);

            try
            {
                if (companionClose is { IsCompleted: false })
                {
                    // A state that isn't Idle, so the button cancels this launch instead of starting another.
                    setState(LaunchState.CountingDown);
                    if (this.companionClosingApps)
                    {
                        log("Waiting for the previous launch to finish closing its companion apps...");
                    }

                    await companionClose;
                    if (token.IsCancellationRequested)
                    {
                        log("Launch cancelled.");
                        return;
                    }
                }

                if (startDelay > 0)
                {
                    setState(LaunchState.CountingDown);
                    string name = this.store.GetProfile(profileId)?.Name ?? "?";
                    if (!await countdownAsync("Launching profile " + name + " in", "CANCEL LAUNCH", startDelay, token))
                    {
                        log("Launch cancelled.");
                        return;
                    }
                }

                while (true)
                {
                    // Re-read every run, so edits made while running apply to the next restart.
                    Profile? profile = this.store.GetProfile(profileId);
                    if (profile == null)
                    {
                        log("The profile no longer exists.");
                        return;
                    }

                    if (await runOnceAsync(profile, account, token) != RunOutcome.Completed)
                    {
                        return;
                    }

                    if (!profile.AutoRestart)
                    {
                        break;
                    }

                    setState(LaunchState.Restarting);
                    if (!await countdownAsync("Restarting in", "CANCEL RESTART", profile.RestartDelay, token))
                    {
                        log("Restart cancelled.");
                        return;
                    }
                }

                // Before the auto-close countdown, and waited for when no game runs: a dry run's apps are closed before
                // the GUI closes (closing the GUI cancels a close still going). Closing, not Running, meanwhile: the
                // close prompt is only for a running min-ed-launcher. Cancel here still lets the close finish and only
                // calls off the auto-close.
                setState(LaunchState.Closing);
                await endCompanionLaunchAsync();

                AppConfig config = this.store.Config;
                if (config.AutoClose)
                {
                    if (!await countdownAsync("Closing in", "CANCEL CLOSE", config.AutoRunDelay, token))
                    {
                        log("Auto-close cancelled.");
                        return;
                    }

                    this.closingByAutoClose = true;
                    this.Close();
                }
            }
            finally
            {
                _ = endCompanionLaunchAsync();
                this.launchCts = null;
                setState(LaunchState.Idle);
            }
        }

        private async Task<RunOutcome> runOnceAsync(Profile profile, LaunchAccount? account, CancellationToken token)
        {
            AppConfig config = this.store.Config;

            List<string>? args = LaunchArgs.Build(config, profile, account, this.store.GetCmdr(account?.CmdrIndex), this.startedBySteam);
            if (args == null || account is not LaunchAccount launchAccount)
            {
                string why = LaunchArgs.WhyNot(account, this.secondary);
                log(why);
                Ui.Info(this, why, "Launch");
                return RunOutcome.Failed;
            }

            setState(LaunchState.Running);

            // Companion apps (v0.6): pre-launch apps first, then the swap, then parallel apps, then min-ed-launcher.
            if (!await runPreLaunchCompanionsAsync(profile, token))
            {
                log("Cancelled.");
                return RunOutcome.Cancelled;
            }

            // Sets are linked in only for this run; any leftover swap is put back first. Never in a secondary window.
            List<OptionsSwapRunner> swapped = this.secondary
                ? []
                : await Task.Run(() => this.swapRunners.Where(runner => runner.SwapForRun(profile)).ToList());
            if (!this.secondary)
            {
                foreach (OptionSetsPage page in this.optionPages)
                {
                    page.RefreshList();
                }
            }

            try
            {
                if (token.IsCancellationRequested)
                {
                    return RunOutcome.Cancelled;
                }

                await startParallelCompanionsAsync(profile);
                if (token.IsCancellationRequested)
                {
                    return RunOutcome.Cancelled;
                }

                return await startAndWaitAsync(profile, launchAccount, args, token);
            }
            finally
            {
                foreach (OptionsSwapRunner runner in swapped)
                {
                    _ = runner.StartRestore();
                }
            }
        }

        private async Task<RunOutcome> startAndWaitAsync(Profile profile, LaunchAccount account, List<string> args, CancellationToken token)
        {
            AppConfig config = this.store.Config;
            string startPath = Path.Combine(config.GameDir, config.MinEdLauncherExecutable);
            string login = LaunchArgs.UsesSteamLogin(account, this.startedBySteam) ? " (Steam login)" : " (Frontier login)";
            log("Starting (" + startPath + ") with: " + string.Join(" ", args) + login);

            var launcher = new LauncherProcess(startPath, args, config.HideTokens);
            launcher.Output += appendConsole;

            // Remember the last launched pair (v0.10: the profile and the account). Saved before the start, so a save
            // error can't leave a running min-ed-launcher behind; failing to save it doesn't stop the launch.
            try
            {
                this.store.RememberLaunch(profile.Id, account);
            }
            catch (IOException ex)
            {
                log(ex.Message);
            }

            int exitCode;
            try
            {
                exitCode = await launcher.RunAsync(token);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                log("Couldn't start min-ed-launcher: " + ex.Message);
                return RunOutcome.Failed;
            }

            log("min-ed-launcher exited: " + exitCode);

            if (token.IsCancellationRequested)
            {
                log("Cancelled.");
                return RunOutcome.Cancelled;
            }

            if (launcher.WasLoginRequired)
            {
                Cmdr? cmdr = this.store.GetCmdr(account.CmdrIndex);
                string message = account.IsSteam
                    ? "The Steam account was used, but min-ed-launcher asked for a Frontier login. "
                        + "Check that the Steam account owns Elite Dangerous and that Steam started this launcher."
                    : "CMDR " + (cmdr?.Username ?? "?") + " (alias " + (cmdr?.Alias ?? "?") + ") isn't logged in. "
                    + "Log in under Configuration → CMDRs → Log in..., then launch again.";
                log(message);
                Ui.Info(this, message, "Login required");
                return RunOutcome.LoginRequired;
            }

            if (exitCode != 0)
            {
                // min-ed-launcher failed (bad game folder, settings, network...). Restarting would
                // fail the same way, so stop here instead of looping.
                log("min-ed-launcher reported an error, so it won't be restarted. See the output above.");
                return RunOutcome.Failed;
            }

            return RunOutcome.Completed;
        }

        /// <summary>
        /// Counts down in the console on one line, updating the number in place, and on the launch button
        /// (<paramref name="button"/> and the seconds left). False if cancelled. The log file gets one line at the end,
        /// with where the count stopped.
        /// </summary>
        private async Task<bool> countdownAsync(string label, string button, int seconds, CancellationToken token)
        {
            string shown = seconds + "s";
            appendConsole(Environment.NewLine + label + " " + shown, toLogFile: false);
            showButtonCountdown(button, seconds);
            bool finished = false;
            try
            {
                for (int remaining = seconds; remaining > 0; remaining--)
                {
                    await Task.Delay(1000, token);
                    shown = replaceConsoleTail(shown, (remaining - 1) + "s");
                    showButtonCountdown(button, remaining - 1);
                }

                finished = true;
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            finally
            {
                this.buttonCountdown = null;
                showLaunchButtonText();
                if (!this.IsDisposed && !this.Disposing)
                {
                    writeLogFile(Environment.NewLine + label + " " + seconds + "s" + (finished ? "" : ", cancelled at " + shown));
                }

                appendConsole(Environment.NewLine);
            }
        }
    }
}
