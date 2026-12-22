namespace ed_min_launcher_gui;

/// <summary>
/// The processes behind companion apps the GUI started (v0.8), per exe path: the started process and, for
/// <see cref="FollowTime"/> after the start, every process it starts in turn. That's how an app started through a
/// launcher stub (which starts the real app under another exe and exits) is still seen as running, isn't started a
/// second time, and is closed with it. UI thread only; the process lists are read on worker threads.
/// </summary>
/// <remarks>
/// Only a start whose process exited within the follow time is a stub (<see cref="TrackedStart"/>): then the processes
/// it started are the app. For any other app they're its helpers or programs it opened (a browser for a login), which
/// must not keep it "running" or be closed with it (v0.8 review).
/// </remarks>
/// <param name="programOf">
/// The exe a known app's launcher starts, or null (v0.14): <see cref="KnownApps.ProgramExe"/> on the shipped list when not
/// given. That's how the app is also seen when the user started it, or an earlier run of Cobra Launcher.
/// </param>
internal sealed class CompanionTracker(Func<string, string?>? programOf = null)
{
    /// <summary>How long after a start new child processes still count: long enough for a launcher that updates first.</summary>
    public static readonly TimeSpan FollowTime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FollowPoll = TimeSpan.FromSeconds(1);

    private readonly Dictionary<string, List<TrackedStart>> starts = new(StringComparer.OrdinalIgnoreCase);

    private readonly Func<string, string?> programOf = programOf ?? (path => KnownApps.ProgramExe(path, KnownApps.Real.Apps));

    /// <summary>Cancels the follow loops when the GUI closes.</summary>
    private readonly CancellationTokenSource stop = new();

    /// <summary>Remembers <paramref name="root"/> as started for <paramref name="path"/> and follows its children.</summary>
    public void Track(string path, ProcessNode root)
    {
        if (!this.starts.TryGetValue(path, out List<TrackedStart>? list))
        {
            this.starts[path] = list = [];
        }

        var start = new TrackedStart(root);
        list.Add(start);
        _ = followAsync(start, ProcessTree.IsBrowser(path), this.stop.Token);
    }

    /// <summary>The exes that are the app added as <paramref name="path"/>: that one, and the program a known launcher starts. Any thread.</summary>
    public IReadOnlyList<string> ExePaths(string path) => this.programOf(path) is string program ? [path, program] : [path];

    /// <summary>What counts as <paramref name="path"/> (possibly gone by now), a copy to hand to a worker thread.</summary>
    public List<ProcessNode> For(string path) =>
        this.starts.TryGetValue(path, out List<TrackedStart>? list) ? [.. list.SelectMany(s => s.Counted)] : [];

    /// <summary>What counts as each app, per path: a copy to hand to a worker thread.</summary>
    public Dictionary<string, List<ProcessNode>> All() =>
        this.starts.ToDictionary(e => e.Key, e => e.Value.SelectMany(s => s.Counted).ToList(), StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether one of <paramref name="tracked"/> still runs. Reads processes: call off the UI thread.</summary>
    public static bool AnyAlive(IEnumerable<ProcessNode> tracked) => ProcessTree.Alive(tracked, ProcessTree.RunningCreatedOf).Count > 0;

    /// <summary>True if <paramref name="path"/> runs, as itself or as the app its launcher stub started.</summary>
    public async Task<bool> IsRunningAsync(string path)
    {
        List<ProcessNode> tracked = For(path);
        return await Task.Run(() =>
        {
            List<ProcessEntry> processes = CompanionProcesses.Snapshot();
            return ExePaths(path).Any(exe => CompanionProcesses.IsRunning(exe, processes)) || AnyAlive(tracked);
        });
    }

    /// <summary>Stops the follow loops (the GUI is closing).</summary>
    public void Stop()
    {
        this.stop.Cancel();
    }

    private static async Task followAsync(TrackedStart start, bool browser, CancellationToken token)
    {
        DateTime end = DateTime.UtcNow + FollowTime;
        try
        {
            while (DateTime.UtcNow < end)
            {
                await Task.Delay(FollowPoll, token);
                List<ProcessNode> before = [.. start.Nodes];
                (List<ProcessNode> found, bool rootAlive) = await Task.Run(() => (
                    ProcessTree.Follow(before, ProcessTree.Snapshot(), ProcessTree.CreatedOf, browser),
                    ProcessTree.Alive([start.Root], ProcessTree.RunningCreatedOf).Count > 0), token);
                start.Update(found, rootAlive);
            }

            start.End();
        }
        catch (OperationCanceledException)
        {
            // The GUI is closing.
        }
    }
}

/// <summary>
/// One start of a companion app (v0.8): the started process (<see cref="Root"/>) and the processes found under it. Pure
/// state, fed by <see cref="CompanionTracker"/>'s follow loop; UI thread only.
/// </summary>
internal sealed class TrackedStart
{
    private List<ProcessNode> nodes;

    public TrackedStart(ProcessNode root)
    {
        Root = root;
        this.nodes = [root];
    }

    public ProcessNode Root { get; }

    /// <summary>Everything found so far, exited ones included (they lead to what they started).</summary>
    public IReadOnlyList<ProcessNode> Nodes => this.nodes;

    /// <summary>The started process exited while it was followed: a launcher stub, so what it started is the app.</summary>
    public bool Stub { get; private set; }

    /// <summary>What counts as the app: everything found for a stub, else the started process only.</summary>
    public IReadOnlyList<ProcessNode> Counted => Stub ? this.nodes : [Root];

    /// <summary>A poll: what was found now, and whether the started process still runs.</summary>
    public void Update(List<ProcessNode> found, bool rootAlive)
    {
        this.nodes = found;
        if (!rootAlive)
        {
            Stub = true;
        }
    }

    /// <summary>The follow time is over: an app that is still its own process drops what it started.</summary>
    public void End()
    {
        if (!Stub)
        {
            this.nodes = [Root];
        }
    }
}
