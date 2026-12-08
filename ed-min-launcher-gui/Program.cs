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
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                e.SetObserved();
                ShowError(e.Exception);
            };

            ApplicationConfiguration.Initialize();

            var store = new AppStore(DataFolder(args));
            if (store.LoadMessages.Count > 0)
            {
                MessageBox.Show(string.Join(Environment.NewLine + Environment.NewLine, store.LoadMessages),
                    "ed-min-launcher-gui: settings repaired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (store.Config.GameDir.Length == 0 && GameDirDetector.Detect() is string gameDir)
            {
                bool hasLauncher = File.Exists(Path.Combine(gameDir, GameDirDetector.LauncherExe));
                store.UpdateConfig(c => c with
                {
                    GameDir = gameDir,
                    MinEdLauncherExecutable = hasLauncher ? GameDirDetector.LauncherExe : c.MinEdLauncherExecutable,
                });
            }

            var mainForm = new MainForm(store);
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
        private static string DataFolder(string[] args)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("--data-dir", StringComparison.OrdinalIgnoreCase) && args[i + 1].Trim().Length > 0)
                {
                    return Path.GetFullPath(args[i + 1].Trim());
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

        private static void ShowError(Exception? ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(
                ex?.Message ?? "Unknown error.",
                "ed-min-launcher-gui: unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
