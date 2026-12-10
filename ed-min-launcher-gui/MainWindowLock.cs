using System.Security.Cryptography;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// One named mutex per settings folder, held by main windows only (v0.7). A second main window on the same folder
/// finds it taken and warns, as two windows saving the same files overwrite each other's changes. Secondary windows
/// don't take it: they write nothing.
/// </summary>
internal static class MainWindowLock
{
    public const string Warning = "Another ED Advanced Launcher window is already open with these settings. Changes in two windows can "
        + "overwrite each other. To launch a second account, use 'Open secondary window' in the first window.";

    /// <summary><c>Local\ed-min-launcher-gui-&lt;hash&gt;</c>: the same for any spelling of the same folder (case, trailing separator).</summary>
    public static string MutexName(string settingsFolder)
    {
        string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(settingsFolder)).ToUpperInvariant();
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(folder));
        return @"Local\ed-min-launcher-gui-" + Convert.ToHexString(hash, 0, 16);
    }

    /// <summary>
    /// Takes the folder's mutex. Keep the returned object alive (and dispose it) until the window closes.
    /// <paramref name="alreadyOpen"/> is true when another main window holds it.
    /// </summary>
    public static Mutex Take(string settingsFolder, out bool alreadyOpen)
    {
        var mutex = new Mutex(initiallyOwned: false, MutexName(settingsFolder), out bool createdNew);
        alreadyOpen = !createdNew;
        return mutex;
    }
}
