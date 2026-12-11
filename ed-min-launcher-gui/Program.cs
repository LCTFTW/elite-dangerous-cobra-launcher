namespace ed_min_launcher_gui
{
    internal static class Program
    {
        /// <summary>Debug builds keep their gui_*.json here, away from the real ones (owner decision, v0.2).</summary>
        private const string DevFolderName = "ed-min-launcher-gui-dev";

        [STAThread]
        static void Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowError(e.ExceptionObject as Exception);
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
                System.Diagnostics.Trace.WriteLine("ed-min-launcher-gui exiting, code " + Environment.ExitCode);
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                // Raised on the finalizer thread, long after the task failed: no dialog from there, only the trace.
                e.SetObserved();
                System.Diagnostics.Trace.WriteLine("Unobserved task exception: " + e.Exception);
            };

            ApplicationConfiguration.Initialize();

            StartupArgs startup = StartupArgs.Parse(args);
            if (startup.Error != null)
            {
                ShowStartupError(startup.Error);
                return;
            }

            string folder = startup.DataDir ?? DefaultDataFolder();
            string? startupNote = null;
#if !DEBUG
            // v0.8: the settings moved out of min-ed-launcher's folder. Copy them over once; a secondary window writes nothing.
            if (startup.DataDir == null && !startup.Secondary)
            {
                SettingsMigration.Result moved = SettingsMigration.CopyFromOldFolder(folder, AppStore.MinEdLauncherFolder());
                startupNote = moved.Message;
                if (moved.Failed)
                {
                    folder = AppStore.MinEdLauncherFolder();
                }
            }
#endif

            AppStore store;
            try
            {
                store = new AppStore(folder, readOnly: startup.Secondary);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Don't fall back to defaults: the next save would overwrite the user's profiles.
                ShowStartupError("The settings in " + folder + " couldn't be read: " + e.Message
                    + Environment.NewLine + Environment.NewLine + "Close any program that has them open and start again.");
                return;
            }

            // WinForms takes the colour mode only before the first window, so a change applies on the next start.
            Application.SetColorMode(ColorModes.Parse(store.Config.ColorMode));

            if (store.LoadMessages.Count > 0)
            {
                MessageBox.Show(string.Join(Environment.NewLine + Environment.NewLine, store.LoadMessages),
                    "ED Advanced Launcher: settings repaired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // Main windows only, held until the window closes. Two main windows still open, after a warning (v0.7).
            bool alreadyOpen = false;
            using Mutex? mainWindowLock = startup.Secondary ? null : MainWindowLock.Take(store.FolderPath, out alreadyOpen);
            if (alreadyOpen)
            {
                MessageBox.Show(MainWindowLock.Warning, "ED Advanced Launcher: already open", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // A secondary window never uses the Steam login, even if it was started with the Steam variables (v0.8).
            bool startedBySteam = !startup.Secondary && SteamLaunch.IsStartedBySteam(Environment.GetEnvironmentVariables());
            var mainForm = new MainForm(store, startedBySteam, startup.Secondary, startupNote);
            mainForm.Text += " " + AppVersion.Current + (startup.Secondary ? " [Secondary]" : "");
            // The old folder is a normal setup too (a failed copy, see above), not a dev one.
            if (!IsSameFolder(store.FolderPath, AppStore.DefaultFolder()) && !IsSameFolder(store.FolderPath, AppStore.MinEdLauncherFolder()))
            {
                mainForm.Text += " [DEV: " + store.FolderPath + "]";
            }

            Application.Run(mainForm);
        }

        /// <summary>
        /// The folder for the GUI's own gui_*.json files without <c>--data-dir</c>: the dev folder in Debug builds, else
        /// the launcher's own folder (min-ed-launcher's folder up to v0.7).
        /// </summary>
        private static string DefaultDataFolder()
        {
#if DEBUG
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DevFolderName);
#else
            return AppStore.DefaultFolder();
#endif
        }

        private static bool IsSameFolder(string a, string b) =>
            string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

        private static void ShowStartupError(string message) =>
            MessageBox.Show(message, "ED Advanced Launcher: can't start", MessageBoxButtons.OK, MessageBoxIcon.Error);

        private static void ShowError(Exception? ex)
        {
            // Trace, not Debug: Debug.WriteLine is compiled out of Release builds, which lost the stack trace.
            System.Diagnostics.Trace.WriteLine(ex);
            MessageBox.Show(
                ex?.Message ?? "Unknown error.",
                "ED Advanced Launcher: unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
