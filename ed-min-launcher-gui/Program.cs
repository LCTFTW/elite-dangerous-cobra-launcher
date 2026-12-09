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

            string? folder = DataFolder(args);
            if (folder == null)
            {
                return;
            }

            AppStore store;
            try
            {
                store = new AppStore(folder);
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
                    "ed-min-launcher-gui: settings repaired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            bool startedBySteam = SteamLaunch.IsStartedBySteam(Environment.GetEnvironmentVariables());
            var mainForm = new MainForm(store, startedBySteam);
            mainForm.Text += " " + AppVersion.Current;
            if (!IsSameFolder(store.FolderPath, AppStore.DefaultFolder()))
            {
                mainForm.Text += " [DEV: " + store.FolderPath + "]";
            }

            Application.Run(mainForm);
        }

        /// <summary>
        /// The folder for the GUI's own gui_*.json files: <c>--data-dir &lt;folder&gt;</c> if given, else the dev folder
        /// in Debug builds, else min-ed-launcher's folder. Other arguments (e.g. Steam's %command%) are ignored.
        /// </summary>
        /// <returns>null (after telling the user) when the <c>--data-dir</c> value isn't a valid path.</returns>
        private static string? DataFolder(string[] args)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("--data-dir", StringComparison.OrdinalIgnoreCase) && args[i + 1].Trim().Length > 0)
                {
                    string value = args[i + 1].Trim();
                    try
                    {
                        return Path.GetFullPath(value);
                    }
                    catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
                    {
                        ShowStartupError("--data-dir \"" + value + "\" isn't a valid folder: " + e.Message);
                        return null;
                    }
                }
            }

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
            MessageBox.Show(message, "ed-min-launcher-gui: can't start", MessageBoxButtons.OK, MessageBoxIcon.Error);

        private static void ShowError(Exception? ex)
        {
            // Trace, not Debug: Debug.WriteLine is compiled out of Release builds, which lost the stack trace.
            System.Diagnostics.Trace.WriteLine(ex);
            MessageBox.Show(
                ex?.Message ?? "Unknown error.",
                "ed-min-launcher-gui: unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
