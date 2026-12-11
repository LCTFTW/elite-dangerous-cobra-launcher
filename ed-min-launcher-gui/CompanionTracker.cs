namespace ed_min_launcher_gui;

/// <summary>
/// The processes behind companion apps the GUI started (v0.8), per exe path: the started process and, for
/// <see cref="FollowTime"/> after the start, every process it starts in turn. That's how an app started through a
/// launcher stub (which starts the real app under another exe and exits) is still seen as running, isn't started a
/// second time, and is closed with it. UI thread only; the process lists are read on worker threads.
/// </summary>
internal sealed class CompanionTracker
{
    /// <summary>How long after a start new child processes still count: long enough for a launcher that updates first.</summary>
    public static readonly TimeSpan FollowTime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FollowPoll = TimeSpan.FromSeconds(1);

    private readonly Dictionary<string, List<ProcessNode>> nodes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Cancels the follow loops when the GUI closes.</summary>
    private readonly CancellationTokenSource stop = new();

    /// <summary>Remembers <paramref name="root"/> as started for <paramref name="path"/> and follows its children.</summary>
    public void Track(string path, ProcessNode root)
    {
        if (!this.nodes.TryGetValue(path, out List<ProcessNode>? list))
        {
            this.nodes[path] = list = [];
        }

        list.Add(root);
        _ = followAsync(path, this.stop.Token);
    }

    /// <summary>A copy of what's tracked for <paramref name="path"/> (possibly gone by now), to hand to a worker thread.</summary>
    public List<ProcessNode> For(string path) => this.nodes.TryGetValue(path, out List<ProcessNode>? list) ? [.. list] : [];

    /// <summary>A copy of everything tracked, per path, to hand to a worker thread.</summary>
    public Dictionary<string, List<ProcessNode>> All() =>
        this.nodes.ToDictionary(e => e.Key, e => new List<ProcessNode>(e.Value), StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether one of <paramref name="tracked"/> still runs. Reads processes: call off the UI thread.</summary>
    public static bool AnyAlive(IEnumerable<ProcessNode> tracked) => ProcessTree.Alive(tracked, ProcessTree.CreatedOf).Count > 0;

    /// <summary>True if <paramref name="path"/> runs, as itself or as a process it started.</summary>
    public async Task<bool> IsRunningAsync(string path)
    {
        List<ProcessNode> tracked = For(path);
        return await Task.Run(() => CompanionProcesses.IsRunning(path, CompanionProcesses.Snapshot()) || AnyAlive(tracked));
    }

    /// <summary>Stops the follow loops (the GUI is closing).</summary>
    public void Stop()
    {
        this.stop.Cancel();
    }

    private async Task followAsync(string path, CancellationToken token)
    {
        DateTime end = DateTime.UtcNow + FollowTime;
        try
        {
            while (DateTime.UtcNow < end)
            {
                await Task.Delay(FollowPoll, token);
                if (!this.nodes.TryGetValue(path, out List<ProcessNode>? list))
                {
                    return;
                }

                List<ProcessNode> before = [.. list];
                List<ProcessNode> after = await Task.Run(() => ProcessTree.Follow(before, ProcessTree.Snapshot(), ProcessTree.CreatedOf), token);

                // Exited ones stay: an exited stub or updater is how the processes it started are found. Swapped in only
                // if no other start changed the list meanwhile (the next poll picks it up).
                if (this.nodes.TryGetValue(path, out List<ProcessNode>? current) && current.SequenceEqual(before))
                {
                    this.nodes[path] = after;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The GUI is closing.
        }
    }
}
