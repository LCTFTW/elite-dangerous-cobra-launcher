using Microsoft.Win32;

namespace ed_min_launcher_gui;

/// <summary>
/// Windows' list of installed programs (v0.9.1): the uninstall keys of the current user and the machine (64-bit and
/// 32-bit). Read-only. The matching is in <see cref="KnownApps"/>, tested with made-up entries; this only reads.
/// </summary>
internal static class UninstallEntries
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

    /// <summary>Every entry with a display name. Unreadable keys and values are skipped; never throws.</summary>
    public static IReadOnlyList<UninstallEntry> Real()
    {
        var entries = new List<UninstallEntry>();
        read(RegistryHive.CurrentUser, RegistryView.Default, entries);
        read(RegistryHive.LocalMachine, RegistryView.Registry64, entries);
        read(RegistryHive.LocalMachine, RegistryView.Registry32, entries);
        return entries;
    }

    private static void read(RegistryHive hive, RegistryView view, List<UninstallEntry> entries)
    {
        try
        {
            using RegistryKey root = RegistryKey.OpenBaseKey(hive, view);
            using RegistryKey? uninstall = root.OpenSubKey(KeyPath);
            if (uninstall == null)
            {
                return;
            }

            foreach (string name in uninstall.GetSubKeyNames())
            {
                try
                {
                    using RegistryKey? key = uninstall.OpenSubKey(name);
                    if (key?.GetValue("DisplayName") is string displayName && !string.IsNullOrWhiteSpace(displayName))
                    {
                        entries.Add(new UninstallEntry(displayName, key.GetValue("InstallLocation") as string, key.GetValue("DisplayIcon") as string));
                    }
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
                {
                    // One unreadable program: skip it.
                }
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // The whole key is unreadable: nothing from this one.
        }
    }
}
