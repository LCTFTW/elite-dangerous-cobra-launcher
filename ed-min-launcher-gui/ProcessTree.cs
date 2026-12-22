using System.Runtime.InteropServices;

namespace ed_min_launcher_gui;

/// <summary>A process by identity: its id plus its creation time (FILETIME, UTC), so a reused id doesn't match.</summary>
internal readonly record struct ProcessNode(int Id, long Created);

/// <summary>A running process, the id of the process that started it and its exe's file name, as Windows lists them.</summary>
internal readonly record struct ProcessLink(int Id, int ParentId, string Exe = "");

/// <summary>
/// Follows the processes a started program starts in turn (v0.8). Many companion apps are a launcher stub that starts
/// the real app and exits (Odyssey Materials Helper's launcher): the app runs under another exe path, so closing by path
/// misses it. <see cref="Follow"/> is pure (injected process list and creation times); the rest reads real processes.
/// </summary>
internal static class ProcessTree
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint SnapProcess = 0x2;
    private const uint StillActive = 259;
    private static readonly IntPtr InvalidHandle = new(-1);

    /// <summary>
    /// Web browsers: a program an app opened (a login or a help page), never the app itself (v0.14).
    /// <c>msedgewebview2.exe</c> isn't one: that's an app's own window.
    /// </summary>
    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "msedge.exe", "chrome.exe", "chromium.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe", "arc.exe",
        "librewolf.exe", "waterfox.exe", "zen.exe", "floorp.exe", "iexplore.exe",
    };

    /// <summary>What a web app's shortcut starts: it starts the browser and exits.</summary>
    private static readonly HashSet<string> BrowserStubs = new(StringComparer.OrdinalIgnoreCase) { "chrome_proxy.exe", "msedge_proxy.exe" };

    /// <summary>True if <paramref name="path"/> is a web browser or its web app stub: then the browser is the app.</summary>
    public static bool IsBrowser(string path)
    {
        string exe = Path.GetFileName(path.Trim());
        return Browsers.Contains(exe) || BrowserStubs.Contains(exe);
    }

    /// <summary>
    /// <paramref name="tracked"/> plus every process started by one of them, and by those in turn. A child counts only if
    /// it was created at or after its parent (a process whose parent id is a reused id is older than the reuse), and, when
    /// the parent's id now belongs to a newer process, before that process. When the parent's id belongs to a running
    /// process whose creation time can't be read (another user's, protected), it can't be told apart from a reuse, so
    /// its children aren't taken (v0.8 review). A web browser (<see cref="Browsers"/>) is only taken
    /// with <paramref name="browsers"/>.
    /// </summary>
    /// <param name="createdOf">A process's creation time, or null when it's gone or can't be read.</param>
    /// <param name="browsers">Take web browsers too: the app is one (<see cref="IsBrowser"/>).</param>
    public static List<ProcessNode> Follow(IReadOnlyList<ProcessNode> tracked, IEnumerable<ProcessLink> processes, Func<int, long?> createdOf, bool browsers = false)
    {
        var result = new List<ProcessNode>(tracked);
        var ids = new HashSet<int>(tracked.Select(n => n.Id));
        List<ProcessLink> all = [.. processes];
        var running = new HashSet<int>(all.Select(p => p.Id));
        ILookup<int, ProcessLink> byParent = all.ToLookup(p => p.ParentId);
        var queue = new Queue<ProcessNode>(tracked);
        while (queue.Count > 0)
        {
            ProcessNode parent = queue.Dequeue();
            long? now = createdOf(parent.Id);
            if (now is null && running.Contains(parent.Id))
            {
                continue;
            }

            long reusedAt = now is long n && n != parent.Created ? n : long.MaxValue;
            foreach (ProcessLink child in byParent[parent.Id])
            {
                if (child.Id == parent.Id || ids.Contains(child.Id) || (!browsers && Browsers.Contains(child.Exe)))
                {
                    continue;
                }

                if (createdOf(child.Id) is long created && created >= parent.Created && created < reusedAt)
                {
                    var node = new ProcessNode(child.Id, created);
                    result.Add(node);
                    ids.Add(child.Id);
                    queue.Enqueue(node);
                }
            }
        }

        return result;
    }

    /// <summary>The nodes whose process still runs (same id, same creation time).</summary>
    public static List<ProcessNode> Alive(IEnumerable<ProcessNode> nodes, Func<int, long?> createdOf) =>
        [.. nodes.Where(n => createdOf(n.Id) == n.Created)];

    /// <summary>Every running process with its parent id. Call off the UI thread.</summary>
    public static List<ProcessLink> Snapshot()
    {
        var list = new List<ProcessLink>();
        IntPtr snapshot = CreateToolhelp32Snapshot(SnapProcess, 0);
        if (snapshot == InvalidHandle)
        {
            return list;
        }

        try
        {
            var entry = new ProcessEntry32 { Size = (uint)Marshal.SizeOf<ProcessEntry32>() };
            for (bool ok = Process32FirstW(snapshot, ref entry); ok; ok = Process32NextW(snapshot, ref entry))
            {
                list.Add(new ProcessLink((int)entry.ProcessId, (int)entry.ParentProcessId, entry.ExeFile));
            }
        }
        finally
        {
            CloseHandle(snapshot);
        }

        return list;
    }

    /// <summary>The process's creation time, or null when it's gone or can't be opened (another user's, protected).</summary>
    public static long? CreatedOf(int pid)
    {
        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return GetProcessTimes(handle, out long created, out _, out _, out _) ? created : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    /// <summary>
    /// The process's creation time while it still runs, or null when it has exited, is gone or can't be opened. For
    /// <see cref="Alive"/>: an exited process can still be opened, times and all, while any program holds a handle to it
    /// (v0.11), so <see cref="CreatedOf"/> alone would keep a closed app "running".
    /// </summary>
    public static long? RunningCreatedOf(int pid)
    {
        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            // An exit code of 259 itself would read as running; no companion app is known to exit with it.
            return GetProcessTimes(handle, out long created, out _, out _, out _)
                && GetExitCodeProcess(handle, out uint code) && code == StillActive ? created : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    /// <summary>The time now, in <see cref="ProcessNode.Created"/>'s units.</summary>
    public static long Now() => DateTime.UtcNow.ToFileTimeUtc();

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry32
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public IntPtr DefaultHeapId;
        public uint ModuleId;
        public uint Threads;
        public uint ParentProcessId;
        public int PriClassBase;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32FirstW(IntPtr snapshot, ref ProcessEntry32 entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32NextW(IntPtr snapshot, ref ProcessEntry32 entry);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
