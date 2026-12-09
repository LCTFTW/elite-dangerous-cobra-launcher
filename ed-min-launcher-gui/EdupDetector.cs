namespace ed_min_launcher_gui;

/// <summary>Finds ED-UP's launcher (ED Unofficial Patch), which the tab offers as a pre-launch companion app. Read-only.</summary>
internal static class EdupDetector
{
    public const string ExeName = "ed-up-launcher.exe";
    public const string AppName = "ED-UP update";
    /// <summary>ED-UP's documented min-ed-launcher hook: updates and installs the mod, doesn't start the game.</summary>
    public const string HookArgs = "--update --install --dir \"" + CompanionArgs.ProductDirToken + "\"";

    /// <summary>The real machine's launcher, or null.</summary>
    public static string? Find() => Find(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    /// <summary><c>EDUP\launcher\ed-up-launcher.exe</c> under <paramref name="localAppData"/>, else the older <c>EDVR\launcher</c>, else null.</summary>
    public static string? Find(string localAppData)
    {
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return null;
        }

        foreach (string folder in (string[])["EDUP", "EDVR"])
        {
            string path = Path.Combine(localAppData, folder, "launcher", ExeName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>The pre-filled app the tab's "Add ED-UP" button adds.</summary>
    public static CompanionApp NewApp(string path) => new()
    {
        Name = AppName,
        Path = path,
        Args = HookArgs,
        Mode = CompanionApp.PreLaunchMode,
        DefaultOn = true,
    };
}
