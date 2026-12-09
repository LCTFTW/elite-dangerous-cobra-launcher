using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ed_min_launcher_gui.Tests;

/// <summary>Holds a folder (or junction) open the way another program would, e.g. Explorer showing it.</summary>
internal static class OpenHandle
{
    public const uint ShareNone = 0;
    public const uint ShareAll = 0x1 | 0x2 | 0x4;

    private const uint GenericRead = 0x80000000;
    private const uint OpenExisting = 3;
    private const uint FlagBackupSemantics = 0x02000000;
    private const uint FlagOpenReparsePoint = 0x00200000;

    /// <summary>Opens <paramref name="path"/> itself (not the junction's target) for reading with <paramref name="shareMode"/>.</summary>
    public static SafeFileHandle Hold(string path, uint shareMode)
    {
        SafeFileHandle handle = CreateFileW(path, GenericRead, shareMode, IntPtr.Zero, OpenExisting,
            FlagBackupSemantics | FlagOpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new Win32Exception(error);
        }

        return handle;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes,
        uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);
}
