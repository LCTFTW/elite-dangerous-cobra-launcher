using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>A running process as the matcher sees it. <see cref="Path"/> is null when it couldn't be read.</summary>
internal readonly record struct ProcessEntry(int Id, string? Path, string Name);

/// <summary>What <see cref="CompanionProcesses.CloseAllAsync"/> did: instances found, and how many of them still run.</summary>
internal readonly record struct CloseResult(int Found, int Left)
{
    /// <summary>
    /// The console line for closing <paramref name="name"/> (v0.11): "Closed X." or "Failed to close X: reason". A
    /// refused kill's own reason (access denied) is logged above it by the close.
    /// </summary>
    public string Message(string name) =>
        Found == 0 ? "Failed to close " + name + ": not running."
        : Left > 0 ? "Failed to close " + name + ": " + Left + " of " + Found + " process(es) still running (see above)."
        : Found == 1 ? "Closed " + name + "."
        : "Closed " + name + " (" + Found + " processes).";
}

/// <summary>
/// Finds, starts and closes companion apps. An app is identified by its exe path, not a PID: many apps are stubs
/// that start the real process and exit. The matcher is pure (an injected process list); everything else touches real
/// processes, which the unit tests do with FakeLauncher only. Nothing here blocks on the UI thread's behalf: call the
/// snapshot and close methods from a worker thread.
/// The <c>log</c> and <c>output</c> callbacks get console text as-is (messages end with a line end), on any thread.
/// </summary>
internal static class CompanionProcesses
{
    private const int ErrorElevationRequired = 740;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int MaxKillRounds = 5;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan KillWaitTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan OutputDrainTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The processes that are <paramref name="exePath"/>: same full path (case-insensitive), or, when a process's path
    /// couldn't be read, the same name as the exe without extension. <paramref name="sure"/> holds only the path matches.
    /// </summary>
    public static List<ProcessEntry> Matching(string exePath, IEnumerable<ProcessEntry> processes, out List<ProcessEntry> sure)
    {
        sure = [];
        var all = new List<ProcessEntry>();
        string? full = Paths.TryFull(exePath);
        if (full is null)
        {
            return all;
        }

        string name = System.IO.Path.GetFileNameWithoutExtension(full);
        foreach (ProcessEntry p in processes)
        {
            if (p.Path is null)
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    all.Add(p);
                }
            }
            else if (string.Equals(Paths.TryFull(p.Path), full, StringComparison.OrdinalIgnoreCase))
            {
                all.Add(p);
                sure.Add(p);
            }
        }

        return all;
    }

    /// <summary>True if any process is, or might be, <paramref name="exePath"/>. When unsure it counts as running.</summary>
    public static bool IsRunning(string exePath, IEnumerable<ProcessEntry> processes) =>
        Matching(exePath, processes, out _).Count > 0;

    /// <summary>Every running process with its full image path where it can be read. Slow-ish: call off the UI thread.</summary>
    public static List<ProcessEntry> Snapshot()
    {
        var list = new List<ProcessEntry>();
        foreach (Process p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    list.Add(new ProcessEntry(p.Id, ImagePath(p.Id), p.ProcessName));
                }
                catch (InvalidOperationException)
                {
                    // Exited while we looked.
                }
            }
        }

        return list;
    }

    /// <summary>
    /// Starts a parallel app and leaves it running. Returns false, after logging why, if it couldn't be started.
    /// <paramref name="root"/> is the started process for <see cref="CompanionTracker"/>, or null when Windows gave none.
    /// </summary>
    public static bool StartParallel(CompanionApp app, IReadOnlyList<string> args, Action<string> log, out ProcessNode? root)
    {
        root = null;
        // Taken before the start: a stub that has already exited when its time is read still gets a time its children
        // are newer than.
        long before = ProcessTree.Now();
        using Process? process = Start(app, args, redirect: false, log, out string? error);
        if (error != null)
        {
            log($"{app.Name}: couldn't start it: {error}" + Environment.NewLine);
            return false;
        }

        try
        {
            if (process != null)
            {
                root = new ProcessNode(process.Id, ProcessTree.CreatedOf(process.Id) ?? before);
            }
        }
        catch (InvalidOperationException)
        {
            // No id to follow.
        }

        return true;
    }

    /// <summary>
    /// Runs a pre-launch app and waits for it. Its output goes to <paramref name="output"/> with a <c>[name] </c> prefix on
    /// each line, as the console's text (masked when <paramref name="hideTokens"/>) and the log file's (always masked). stdin is closed at once, so a "press any key"
    /// can't hang it. Cancelling kills its process tree and waits up to 5 s for it; one still running then is left (logged).
    /// </summary>
    /// <returns>The exit code, or null if it couldn't be started (logged) or its exit code is unknown.</returns>
    public static async Task<int?> RunPreLaunchAsync(
        CompanionApp app, IReadOnlyList<string> args, bool hideTokens, Action<string, string> output, CancellationToken cancellationToken)
    {
        void log(string text) => output(text, text);
        using Process? process = Start(app, args, redirect: true, log, out string? error);
        if (error != null)
        {
            log($"{app.Name}: couldn't start it: {error}" + Environment.NewLine);
            return null;
        }

        if (process is null)
        {
            return null;
        }

        // Killed at once, on the cancelling thread: when closing the GUI cancels, a later kill might never run and leave a
        // windowless app behind. It's quick, and KillTree doesn't throw.
        using CancellationTokenRegistration registration = cancellationToken.Register(() => KillTree(process, log, app.Name));
        var tasks = new List<Task>();
        if (process.StartInfo.RedirectStandardOutput)
        {
            process.StandardInput.Close();
            // Two, as their unfinished lines can differ: the log gets whole lines only.
            var console = new PrefixedStreams($"[{app.Name}] ", 2);
            var logFile = new PrefixedStreams($"[{app.Name}] ", 2);
            tasks.Add(PumpAsync(process.StandardOutput, 0, hideTokens, console, logFile, output));
            tasks.Add(PumpAsync(process.StandardError, 1, hideTokens, console, logFile, output));
        }

        try
        {
            try
            {
                await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Killed by the registration above. Waited for with a limit: a kill that failed (an app running as
                // administrator) mustn't hold the launch until the app exits by itself.
                using var timeout = new CancellationTokenSource(CloseTimeout);
                try
                {
                    await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    log($"{app.Name} couldn't be stopped and was left running." + Environment.NewLine);
                    return null;
                }
            }

            await Task.WhenAny(Task.WhenAll(tasks), Task.Delay(OutputDrainTimeout, CancellationToken.None)).ConfigureAwait(false);
            return process.ExitCode;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Closes every instance of <paramref name="exePaths"/> (one app: <see cref="CompanionTracker.ExePaths"/>) whose path
    /// could be read: asks each to close (<c>CloseMainWindow</c>), waits up to 5 s, then kills the process trees left. Instances whose path couldn't be
    /// read are left alone (they may be another exe with the same name) and logged. Returns how many were found, and how
    /// many of those still run afterwards (a kill that was refused). The <paramref name="tracked"/> processes the GUI
    /// started for it (<see cref="CompanionTracker"/>: an app a launcher stub started) that still run are closed with them.
    /// </summary>
    public static async Task<CloseResult> CloseAllAsync(IReadOnlyList<string> exePaths, string name, Action<string> log, IReadOnlyCollection<ProcessNode>? tracked = null)
    {
        List<ProcessEntry> running = Snapshot();
        var sure = new List<ProcessEntry>();
        int unsure = 0;
        foreach (string exePath in exePaths)
        {
            unsure += Matching(exePath, running, out List<ProcessEntry> matches).Count - matches.Count;
            sure.AddRange(matches);
        }

        if (unsure > 0)
        {
            log($"{name}: {unsure} instance(s) couldn't be checked (probably running as administrator) and were left alone." + Environment.NewLine);
        }

        var ids = new HashSet<int>(sure.Select(e => e.Id));
        ids.UnionWith(ProcessTree.Alive(tracked ?? [], ProcessTree.RunningCreatedOf).Select(n => n.Id));
        var processes = new List<Process>();
        foreach (int id in ids)
        {
            try
            {
                processes.Add(Process.GetProcessById(id));
            }
            catch (ArgumentException)
            {
                // Already gone.
            }
        }

        try
        {
            foreach (Process p in processes)
            {
                try
                {
                    p.CloseMainWindow();
                }
                catch (Exception e) when (e is InvalidOperationException or Win32Exception)
                {
                    // Exited, or not ours to ask: the kill below says why if that fails too.
                }
            }

            using var timeout = new CancellationTokenSource(CloseTimeout);
            try
            {
                await Task.WhenAll(processes.Select(p => ExitOrDenied(p.WaitForExitAsync(timeout.Token), () => HasExited(p), timeout.Token))).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Some are still running: killed below.
            }

            foreach (Process p in processes)
            {
                KillTree(p, log, name);
            }

            // A kill returns before the process has gone.
            using var killWait = new CancellationTokenSource(KillWaitTimeout);
            try
            {
                await Task.WhenAll(processes.Select(p => ExitOrDenied(p.WaitForExitAsync(killWait.Token), () => HasExited(p), killWait.Token))).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Counted below.
            }

            return new CloseResult(ids.Count, processes.Count(p => !HasExited(p)));
        }
        finally
        {
            foreach (Process p in processes)
            {
                p.Dispose();
            }
        }
    }

    /// <summary>
    /// Waits for <paramref name="exit"/>, a <see cref="Process.WaitForExitAsync"/>. A process Windows doesn't let us wait for
    /// (running as administrator, protected) is polled with <paramref name="hasExited"/> instead of throwing (v0.13.2: it
    /// crashed the Kill button and left the other apps open), so it gets the same time to close. A cancelled wait still throws.
    /// </summary>
    internal static async Task ExitOrDenied(Task exit, Func<bool> hasExited, CancellationToken cancellationToken)
    {
        try
        {
            await exit.ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            // It has gone.
        }
        catch (Win32Exception)
        {
            while (!hasExited())
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static bool HasExited(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
        catch (Win32Exception)
        {
            return false;   // Can't tell: counted as still running.
        }
    }

    /// <summary>
    /// Starts the exe with the Steam variables removed. An exe that needs admin (error 740) is started again through the
    /// shell, which shows the UAC prompt; that way the Steam variables stay and output can't be read (logged).
    /// </summary>
    private static Process? Start(CompanionApp app, IReadOnlyList<string> args, bool redirect, Action<string> log, out string? error)
    {
        error = null;
        ProcessStartInfo psi = NewStartInfo(app.Path, args);
        psi.UseShellExecute = false;
        SteamLaunch.RemoveVariables(psi.Environment);

        if (redirect)
        {
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
        }

        try
        {
            return Process.Start(psi);
        }
        catch (Win32Exception e) when (e.NativeErrorCode == ErrorElevationRequired)
        {
            log($"{app.Name} needs administrator rights: starting it through Windows (admin prompt). Its output isn't shown"
                + " and it keeps the Steam variables." + Environment.NewLine);
            // Arguments as one string: it isn't confirmed that shell execute honours ArgumentList (decisions file).
            var shell = new ProcessStartInfo(app.Path, WindowsArgs.Join(args))
            {
                UseShellExecute = true,
                WorkingDirectory = System.IO.Path.GetDirectoryName(app.Path) ?? "",
            };
            try
            {
                return Process.Start(shell);
            }
            catch (Exception retry) when (retry is Win32Exception or InvalidOperationException or FileNotFoundException)
            {
                error = retry.Message;
                return null;
            }
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            error = e.Message;
            return null;
        }
    }

    private static ProcessStartInfo NewStartInfo(string exePath, IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo(exePath) { WorkingDirectory = System.IO.Path.GetDirectoryName(exePath) ?? "" };
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        return psi;
    }

    private static async Task PumpAsync(StreamReader reader, int stream, bool hideTokens, PrefixedStreams console, PrefixedStreams logFile, Action<string, string> output)
    {
        var buffer = new char[4096];
        var texts = new LauncherOutput(hideTokens);
        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) > 0)
            {
                Emit(texts.Feed(new string(buffer, 0, read)));
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe broke or was closed after a kill: the output ends here.
        }

        Emit(texts.Flush());
        lock (console)
        {
            Send(console.Flush(stream), logFile.Flush(stream));
        }

        void Emit((string Console, string Log) text)
        {
            // One lock for both streams, so their chunks reach the console whole and in the order they're fed.
            lock (console)
            {
                Send(console.Feed(stream, text.Console), logFile.Feed(stream, text.Log));
            }
        }

        void Send(string consoleText, string logText)
        {
            if (consoleText.Length > 0 || logText.Length > 0)
            {
                output(consoleText, logText);
            }
        }
    }

    /// <summary>
    /// Ends the process and what it started, except a web browser it opened and what that started
    /// (<see cref="ProcessTree.Follow"/>, v0.14: <c>Kill(entireProcessTree: true)</c> took the browser too).
    /// </summary>
    private static void KillTree(Process process, Action<string> log, string name)
    {
        if (HasExited(process))
        {
            return;
        }

        if (ProcessTree.CreatedOf(process.Id) is not long created)
        {
            Kill(process, log, name);
            return;
        }

        KillAndFollow(new ProcessNode(process.Id, created), tree => ProcessTree.Follow(tree, ProcessTree.Snapshot(), ProcessTree.CreatedOf), kill);

        void kill(ProcessNode node)
        {
            if (node.Id == process.Id)
            {
                Kill(process, log, name);
                return;
            }

            try
            {
                using Process child = Process.GetProcessById(node.Id);
                if (ProcessTree.CreatedOf(node.Id) == node.Created)
                {
                    Kill(child, log, name);
                }
            }
            catch (ArgumentException)
            {
                // Already gone.
            }
        }
    }

    /// <summary>
    /// Kills <paramref name="root"/> and what <paramref name="follow"/> finds below it, then looks again: one of them can
    /// have started another process just before its own kill. Ends when nothing new turns up, or after
    /// <see cref="MaxKillRounds"/> (a program that can't be killed may keep starting new ones).
    /// </summary>
    /// <param name="follow">Its argument plus what those started, in that order (<see cref="ProcessTree.Follow"/>).</param>
    internal static void KillAndFollow(ProcessNode root, Func<List<ProcessNode>, List<ProcessNode>> follow, Action<ProcessNode> kill)
    {
        // Followed before the first kill too, while the root is there to follow.
        List<ProcessNode> tree = follow([root]);
        int killed = 0;
        for (int round = 0; killed < tree.Count && round < MaxKillRounds; round++)
        {
            for (; killed < tree.Count; killed++)
            {
                kill(tree[killed]);
            }

            tree = follow(tree);
        }
    }

    private static void Kill(Process process, Action<string> log, string name)
    {
        try
        {
            process.Kill();
        }
        catch (Win32Exception e)
        {
            // Windows also refuses to end a process that is just exiting.
            if (!HasExited(process))
            {
                log($"{name}: couldn't close process {process.Id}: {e.Message}" + Environment.NewLine);
            }
        }
        catch (InvalidOperationException)
        {
            // Already exited.
        }
    }

    /// <summary>The full image path, or null when the process can't be opened (another user's, protected).</summary>
    private static string? ImagePath(int pid)
    {
        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var buffer = new StringBuilder(1024);
            int size = buffer.Capacity;
            return QueryFullProcessImageNameW(handle, 0, buffer, ref size) ? buffer.ToString(0, size) : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags, StringBuilder exeName, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
