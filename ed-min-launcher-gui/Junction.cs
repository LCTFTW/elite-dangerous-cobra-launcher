using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace ed_min_launcher_gui;

/// <summary>
/// NTFS directory junctions (mount points). Unlike directory symlinks they need no admin rights or developer mode.
/// Made with <c>FSCTL_SET_REPARSE_POINT</c> directly, not with <c>mklink</c>, so no process is started.
/// Both ends must be local folders; the target must exist.
/// </summary>
internal static class Junction
{
    private const uint MountPointTag = 0xA0000003;
    private const uint FsctlSetReparsePoint = 0x000900A4;
    private const uint FsctlGetReparsePoint = 0x000900A8;
    private const uint GenericWrite = 0x40000000;
    private const uint ShareAll = 0x1 | 0x2 | 0x4; // FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE
    private const uint OpenExisting = 3;
    private const uint FlagBackupSemantics = 0x02000000;
    private const uint FlagOpenReparsePoint = 0x00200000;
    private const int HeaderSize = 8;
    private const int MaxBufferSize = 16 * 1024;
    private const string NtPrefix = @"\??\";

    /// <summary>Creates <paramref name="link"/> as a junction to <paramref name="target"/>. <paramref name="link"/> must not exist.</summary>
    /// <exception cref="IOException">The link exists, the target doesn't, or Windows refused (for example not NTFS).</exception>
    public static void Create(string link, string target)
    {
        string fullLink = Path.GetFullPath(link);
        string fullTarget = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
        if (Path.Exists(fullLink))
        {
            throw new IOException($"{fullLink} already exists.");
        }

        if (!Directory.Exists(fullTarget))
        {
            throw new IOException($"Junction target {fullTarget} doesn't exist.");
        }

        Directory.CreateDirectory(fullLink);
        try
        {
            byte[] buffer = MountPointBuffer(fullTarget);
            // The folder was just created; nobody else should have it open, so no sharing.
            using SafeFileHandle handle = Open(fullLink, GenericWrite, 0);
            if (!DeviceIoControl(handle, FsctlSetReparsePoint, buffer, buffer.Length, null, 0, out _, IntPtr.Zero))
            {
                throw Failed($"Couldn't create the junction {fullLink}");
            }
        }
        catch
        {
            try
            {
                // Still a plain empty folder (or a finished link): non-recursive never touches a target's files.
                Directory.Delete(fullLink, recursive: false);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Best effort: the original error says why the junction wasn't made.
            }

            throw;
        }
    }

    /// <summary>True if <paramref name="path"/> is a junction (not a symlink, not a plain folder).</summary>
    public static bool IsJunction(string path) => ReadTarget(path) is not null;

    /// <summary>The full target path of the junction, or null if <paramref name="path"/> isn't a junction.</summary>
    public static string? TargetOf(string path) => ReadTarget(path);

    /// <summary>Removes the junction itself. The target and its contents are untouched.</summary>
    /// <exception cref="IOException"><paramref name="path"/> isn't a junction.</exception>
    public static void Remove(string path)
    {
        if (!IsJunction(path))
        {
            throw new IOException($"{path} isn't a junction; not removing it.");
        }

        // Non-recursive: removes the reparse point only, never the target's files.
        Directory.Delete(path, recursive: false);
    }

    private static string? ReadTarget(string path)
    {
        string full = Path.GetFullPath(path);
        try
        {
            if (!Directory.Exists(full) || !File.GetAttributes(full).HasFlag(FileAttributes.ReparsePoint))
            {
                return null;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Can't even read its attributes: not one we can vouch for.
            return null;
        }

        byte[] buffer = new byte[MaxBufferSize];
        int returned;
        try
        {
            // No access rights needed for FSCTL_GET_REPARSE_POINT, and full sharing: Explorer or another program
            // having the folder open must not make our own junction look foreign.
            using SafeFileHandle handle = Open(full, 0, ShareAll);
            if (!DeviceIoControl(handle, FsctlGetReparsePoint, null, 0, buffer, buffer.Length, out returned, IntPtr.Zero))
            {
                return null;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Can't be read, so not one we can vouch for: callers treat it as someone else's link.
            return null;
        }

        return ParseMountPoint(buffer.AsSpan(0, Math.Clamp(returned, 0, buffer.Length)));
    }

    /// <summary>
    /// The target of a mount point REPARSE_DATA_BUFFER (as returned by <c>FSCTL_GET_REPARSE_POINT</c>), or null if
    /// <paramref name="data"/> isn't a well-formed mount point to a local path.
    /// </summary>
    internal static string? ParseMountPoint(ReadOnlySpan<byte> data)
    {
        const int pathStart = HeaderSize + 8;
        if (data.Length < pathStart || BitConverter.ToUInt32(data) != MountPointTag)
        {
            return null;
        }

        int offset = BitConverter.ToUInt16(data[HeaderSize..]);
        int length = BitConverter.ToUInt16(data[(HeaderSize + 2)..]);
        if (length == 0 || offset % 2 != 0 || length % 2 != 0 || pathStart + offset + length > data.Length)
        {
            return null;
        }

        string target = Encoding.Unicode.GetString(data.Slice(pathStart + offset, length));
        // Volume mount points ("\??\Volume{...}\") are junctions too, but not ours to follow.
        return target.StartsWith(NtPrefix, StringComparison.Ordinal) && target.Length > NtPrefix.Length
            && !target.StartsWith(NtPrefix + "Volume{", StringComparison.OrdinalIgnoreCase)
            ? target[NtPrefix.Length..]
            : null;
    }

    /// <summary>A mount point REPARSE_DATA_BUFFER for <paramref name="target"/> (for tests of <see cref="ParseMountPoint"/>).</summary>
    internal static byte[] MountPointData(string target) => MountPointBuffer(target);

    /// <summary>REPARSE_DATA_BUFFER for a mount point: substitute name (<c>\??\C:\...</c>) and print name, each null-terminated.</summary>
    private static byte[] MountPointBuffer(string target)
    {
        byte[] substitute = Encoding.Unicode.GetBytes(NtPrefix + target);
        byte[] print = Encoding.Unicode.GetBytes(target);
        int pathBytes = substitute.Length + 2 + print.Length + 2;
        int dataLength = 8 + pathBytes;
        if (HeaderSize + dataLength > MaxBufferSize)
        {
            throw new IOException($"Junction target path is too long: {target}");
        }

        byte[] buffer = new byte[HeaderSize + dataLength];
        BitConverter.GetBytes(MountPointTag).CopyTo(buffer, 0);
        BitConverter.GetBytes((ushort)dataLength).CopyTo(buffer, 4);
        BitConverter.GetBytes((ushort)0).CopyTo(buffer, HeaderSize);
        BitConverter.GetBytes((ushort)substitute.Length).CopyTo(buffer, HeaderSize + 2);
        BitConverter.GetBytes((ushort)(substitute.Length + 2)).CopyTo(buffer, HeaderSize + 4);
        BitConverter.GetBytes((ushort)print.Length).CopyTo(buffer, HeaderSize + 6);
        substitute.CopyTo(buffer, HeaderSize + 8);
        print.CopyTo(buffer, HeaderSize + 8 + substitute.Length + 2);
        return buffer;
    }

    private static SafeFileHandle Open(string path, uint access, uint shareMode)
    {
        SafeFileHandle handle = CreateFileW(path, access, shareMode, IntPtr.Zero, OpenExisting, FlagBackupSemantics | FlagOpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            Exception error = Failed($"Couldn't open {path}");
            handle.Dispose();
            throw error;
        }

        return handle;
    }

    private static IOException Failed(string what) =>
        new($"{what}: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes,
        uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint ioControlCode, byte[]? inBuffer, int inBufferSize,
        byte[]? outBuffer, int outBufferSize, out int bytesReturned, IntPtr overlapped);
}
