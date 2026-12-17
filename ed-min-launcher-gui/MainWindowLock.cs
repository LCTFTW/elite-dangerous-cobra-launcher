using System.Security.Cryptography;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// One named mutex per build, keyed on its folder (<see cref="AppFolders.Ours()"/>, v0.8; v0.7 keyed it on the settings
/// folder), held by main windows only. A second main window of the same build finds it taken and warns, even with
/// another <c>--data-dir</c>: both switch the same bindings and graphics sets, and saving the same files overwrites each
/// other's changes. Secondary windows don't take it: they write nothing.
/// </summary>
internal static class MainWindowLock
{
    public const string Warning = "Another " + AppTitle.Name + " main window is already open. Both switch the same bindings and graphics "
        + "sets, and changes can overwrite each other. To launch a second account, use 'Open secondary window' in the first window.";

    /// <summary><c>Local\ed-min-launcher-gui-&lt;hash&gt;</c>: the same for any spelling of the same folder (case, trailing separator).</summary>
    public static string MutexName(string folder)
    {
        string key = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)).ToUpperInvariant();
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return @"Local\" + AppFolders.ReleaseName + "-" + Convert.ToHexString(hash, 0, 16);
    }

    /// <summary>
    /// Takes the build folder's mutex. Keep the returned object alive (and dispose it) until the window closes.
    /// <paramref name="alreadyOpen"/> is true when another main window holds it.
    /// </summary>
    public static Mutex Take(string folder, out bool alreadyOpen)
    {
        var mutex = new Mutex(initiallyOwned: false, MutexName(folder), out bool createdNew);
        alreadyOpen = !createdNew;
        return mutex;
    }
}
