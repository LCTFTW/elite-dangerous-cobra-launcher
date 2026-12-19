namespace ed_min_launcher_gui
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // v0.9: first, before anything else. Velopack runs its install, update and uninstall hooks here and may exit
            // the process. Does nothing in a zip or dev build. No auto-apply of a downloaded update: a secondary window or a
            // second start would replace the folder the main window runs from; the main window offers it (UpdatesGroup).
            Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false).Run();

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

            // Main windows only, held until the window closes. Two main windows still open, after a warning (v0.7). Taken
            // before the settings copy below, so two windows started at once never copy at the same time (v0.8).
            bool alreadyOpen = false;
            using Mutex? mainWindowLock = startup.Secondary ? null : MainWindowLock.Take(AppFolders.Ours(), out alreadyOpen);
            bool ourBuildOpen = alreadyOpen;
#if !DEBUG
            // v0.7 keyed its lock on its settings folder, min-ed-launcher's: hold that one too, so a v0.7 and a v0.8 main
            // window warn about each other (both switch the same sets).
            bool legacyOpen = false;
            using Mutex? legacyLock = startup.Secondary ? null : MainWindowLock.Take(AppFolders.MinEdLauncher(), out legacyOpen);
            alreadyOpen |= legacyOpen;
#endif

            string folder = startup.DataDir ?? DefaultDataFolder();
            string? startupNote = null;
#if !DEBUG
            // v0.8: the settings moved out of min-ed-launcher's folder. Copy them over once; a secondary window writes
            // nothing. A second main window leaves the copy to the first. If the first is this version, it may be copying
            // right now: wait for it, so both use the new folder (saves into the old one would be lost once it's done).
            // If the copy isn't done (it failed, or the other window is v0.7), use the old folder like the first one.
            if (startup.DataDir == null && !startup.Secondary)
            {
                if (alreadyOpen)
                {
                    bool done = ourBuildOpen
                        ? SettingsMigration.WaitUntilDone(folder, AppFolders.MinEdLauncher(), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(100))
                        : !SettingsMigration.IsPending(folder, AppFolders.MinEdLauncher());
                    if (!done)
                    {
                        folder = AppFolders.MinEdLauncher();
                    }
                }
                else
                {
                    SettingsMigration.Result moved = SettingsMigration.CopyFromOldFolder(folder, AppFolders.MinEdLauncher());
                    startupNote = moved.Message;
                    if (moved.Failed)
                    {
                        folder = AppFolders.MinEdLauncher();
                    }
                }
            }
#endif

            // v0.12: unexpected errors are written to gui_crash.log here from now on. Not by a secondary window, which
            // writes nothing to the data folder (v0.7).
            if (!startup.Secondary)
            {
                CrashLog.Folder = folder;
            }

            // v0.8.1: the setup shows on a fresh start (no settings files, checked before the store loads and after the
            // copy above, so upgrades never see it) or with --setup. Never in a secondary window.
            bool showSetup = !startup.Secondary && (startup.Setup || FirstStartSetup.IsFirstStart(folder));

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
                    AppTitle.Name + ": settings repaired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (alreadyOpen)
            {
                MessageBox.Show(MainWindowLock.Warning, AppTitle.Name + ": already open", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // A secondary window never uses the Steam login, even if it was started with the Steam variables (v0.8).
            bool startedBySteam = !startup.Secondary && SteamLaunch.IsStartedBySteam(Environment.GetEnvironmentVariables());
            var mainForm = new MainForm(store, startedBySteam, startup.Secondary, startupNote, showSetup);
            // The old folder is a normal setup too (a failed copy, see above), not a dev one.
            bool devFolder = !Paths.Same(store.FolderPath, AppFolders.Release()) && !Paths.Same(store.FolderPath, AppFolders.MinEdLauncher());
            mainForm.Text = AppTitle.For(startup.Secondary, devFolder ? store.FolderPath : null);

            if (startup.TestCrash)
            {
                // Goes to the ThreadException handler like any unexpected error: the dialog and gui_crash.log.
                mainForm.Shown += (_, _) => throw new InvalidOperationException("Test crash (" + StartupArgs.TestCrashOption + "): nothing is wrong.");
            }

            Application.Run(mainForm);
        }

        /// <summary>
        /// The folder for the GUI's own gui_*.json files without <c>--data-dir</c>: the dev folder in Debug builds, else
        /// the launcher's own folder (min-ed-launcher's folder up to v0.7).
        /// </summary>
        private static string DefaultDataFolder()
        {
            return AppFolders.Ours();
        }

        /// <summary>The error dialog's text: the message, then where the details were saved (v0.12).</summary>
        internal static string CrashMessage(string? message, string? savedTo) =>
            (string.IsNullOrWhiteSpace(message) ? "Unknown error." : message)
            + Environment.NewLine + Environment.NewLine
            + (savedTo != null
                ? "The details were saved to " + savedTo + ". Attach that file to a bug report (check it for personal details first)."
                : "The details couldn't be saved to " + CrashLog.FileName + ".");

        private static void ShowStartupError(string message) =>
            MessageBox.Show(message, AppTitle.Name + ": can't start", MessageBoxButtons.OK, MessageBoxIcon.Error);

        private static void ShowError(Exception? ex)
        {
            // Trace, not Debug: Debug.WriteLine is compiled out of Release builds, which lost the stack trace.
            System.Diagnostics.Trace.WriteLine(ex);
            string? saved = CrashLog.Save(ex);
            MessageBox.Show(
                CrashMessage(ex?.Message, saved),
                AppTitle.Name + ": unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
