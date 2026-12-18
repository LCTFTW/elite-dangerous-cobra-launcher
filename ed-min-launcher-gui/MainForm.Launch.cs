namespace ed_min_launcher_gui
{
    /// <summary>
    /// The launch button and the window's side of a launch (v0.11: <see cref="LaunchCoordinator"/> runs it; this is its
    /// <see cref="ILaunchHost"/>). Part of <see cref="MainForm"/>.
    /// </summary>
    public partial class MainForm : ILaunchHost
    {
        private async void button_launch_Click(object? sender, EventArgs e)
        {
            if (this.launch.State != LaunchState.Idle)
            {
                this.launch.Cancel();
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

            await this.launch.RunAsync(selectedProfile.Id, account, 0);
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
                this.button_launch.Text = this.launch.State == LaunchState.Idle
                    ? LaunchTexts.ButtonText(account, this.store.GetCmdr(account?.CmdrIndex),
                        this.store.GetProfile(this.listBox_profiles.SelectedValue as int?), this.store.Config.DryRun)
                    : this.launch.ButtonCountdown ?? "CANCEL";
            }
        }

        void ILaunchHost.Log(string line) => log(line);

        void ILaunchHost.Append(string text, string logText) => appendConsole(text, logText);

        string ILaunchHost.ReplaceConsoleTail(string previous, string text) => replaceConsoleTail(previous, text);

        void ILaunchHost.WriteLogFile(string text) => writeLogFile(text);

        bool ILaunchHost.WindowGone => this.IsDisposed || this.Disposing;

        void ILaunchHost.StateChanged() => showLaunchButtonText();

        void ILaunchHost.Notice(string message, string title) => Ui.Info(this, message, title);

        void ILaunchHost.AutoClose()
        {
            this.closingByAutoClose = true;
            this.Close();
        }

        Task? ILaunchHost.BeginCompanionLaunch(int profileId) => beginCompanionLaunch(profileId);

        bool ILaunchHost.CompanionClosingApps => this.companionClosingApps;

        Task<bool> ILaunchHost.RunPreLaunchCompanionsAsync(Profile profile, CancellationToken token) => runPreLaunchCompanionsAsync(profile, token);

        async Task<IReadOnlyList<OptionsSwapRunner>> ILaunchHost.SwapForRunAsync(Profile profile)
        {
            if (this.secondary)
            {
                return [];
            }

            List<OptionsSwapRunner> swapped = await Task.Run(() => this.swapRunners.Where(runner => runner.SwapForRun(profile)).ToList());
            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshList();
            }

            return swapped;
        }

        Task ILaunchHost.StartParallelCompanionsAsync(Profile profile) => startParallelCompanionsAsync(profile);

        Task ILaunchHost.EndCompanionLaunchAsync() => endCompanionLaunchAsync();
    }
}
