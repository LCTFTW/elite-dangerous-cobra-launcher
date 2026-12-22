namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="ProcessTree.Follow"/> and <see cref="ProcessTree.Alive"/> on injected process lists; nothing real is read.</summary>
public sealed class ProcessTreeTests
{
    /// <summary>The stub, created at 100, already exited (no creation time any more).</summary>
    private static readonly ProcessNode Stub = new(10, 100);

    [Fact]
    public void ExitedStub_ItsChildIsFound()
    {
        var created = new Dictionary<int, long> { [20] = 150, [30] = 50 };
        ProcessLink[] processes = [new(20, 10), new(30, 1)];

        List<ProcessNode> result = ProcessTree.Follow([Stub], processes, Lookup(created));

        Assert.Equal([Stub, new ProcessNode(20, 150)], result);
    }

    [Fact]
    public void Grandchildren_AreFound_ThroughAnExitedUpdater()
    {
        // stub 10 -> updater 20 (exited) -> app 30
        var created = new Dictionary<int, long> { [30] = 300 };
        ProcessNode updater = new(20, 200);
        ProcessLink[] processes = [new(30, 20)];

        List<ProcessNode> result = ProcessTree.Follow([Stub, updater], processes, Lookup(created));

        Assert.Equal([Stub, updater, new ProcessNode(30, 300)], result);
    }

    [Fact]
    public void ChildOlderThanItsParent_IsNotFound()
    {
        // Process 20 names 10 as its parent, but is older than the stub: its real parent had the id before.
        var created = new Dictionary<int, long> { [20] = 90 };

        List<ProcessNode> result = ProcessTree.Follow([Stub], [new(20, 10)], Lookup(created));

        Assert.Equal([Stub], result);
    }

    [Fact]
    public void ReusedParentId_ChildrenOfTheNewProcess_AreNotFound()
    {
        // The stub's id 10 now belongs to a process created at 500; 20 is the stub's child, 30 the new process's.
        var created = new Dictionary<int, long> { [10] = 500, [20] = 150, [30] = 600 };
        ProcessLink[] processes = [new(20, 10), new(30, 10)];

        List<ProcessNode> result = ProcessTree.Follow([Stub], processes, Lookup(created));

        Assert.Equal([Stub, new ProcessNode(20, 150)], result);
    }

    [Fact]
    public void ParentIdHeldByAnUnreadableProcess_ItsChildrenAreNotFound()
    {
        // The stub's id 10 is in the list again, but its creation time can't be read: it may be a reuse by another
        // user's process, so 20 (newer than the stub) isn't taken.
        var created = new Dictionary<int, long> { [20] = 600 };
        ProcessLink[] processes = [new(10, 4), new(20, 10)];

        List<ProcessNode> result = ProcessTree.Follow([Stub], processes, Lookup(created));

        Assert.Equal([Stub], result);
    }

    [Theory]
    [InlineData("Chrome.exe", false)]
    [InlineData("msedge.exe", false)]
    [InlineData("msedgewebview2.exe", true)]
    [InlineData("EDMarketConnector.exe", true)]
    public void ABrowserTheAppOpened_IsNotFound_NorWhatItStarts(string exe, bool found)
    {
        var created = new Dictionary<int, long> { [20] = 150, [30] = 200 };
        ProcessLink[] processes = [new(20, 10, exe), new(30, 20, "helper.exe")];

        List<ProcessNode> result = ProcessTree.Follow([Stub], processes, Lookup(created));

        Assert.Equal(found ? [Stub, new ProcessNode(20, 150), new ProcessNode(30, 200)] : [Stub], result);
    }

    [Fact]
    public void ABrowser_IsFound_WhenTheAppIsOne()
    {
        var created = new Dictionary<int, long> { [20] = 150 };

        List<ProcessNode> result = ProcessTree.Follow([Stub], [new(20, 10, "msedge.exe")], Lookup(created), browsers: true);

        Assert.Equal([Stub, new ProcessNode(20, 150)], result);
    }

    [Theory]
    [InlineData(@"C:\Edge\MSEDGE_PROXY.exe", true)]
    [InlineData(@"C:\Chrome\chrome_proxy.exe", true)]
    [InlineData(@"C:\Chrome\chrome.exe", true)]
    [InlineData(@"C:\Apps\EDMarketConnector.exe", false)]
    [InlineData("", false)]
    public void IsBrowser(string path, bool expected) => Assert.Equal(expected, ProcessTree.IsBrowser(path));

    [Fact]
    public void AlreadyTracked_IsNotAddedTwice()
    {
        var created = new Dictionary<int, long> { [10] = 100, [20] = 150 };
        ProcessNode child = new(20, 150);

        List<ProcessNode> result = ProcessTree.Follow([Stub, child], [new(20, 10), new(10, 10)], Lookup(created));

        Assert.Equal([Stub, child], result);
    }

    [Fact]
    public void Alive_NeedsTheSameCreationTime()
    {
        var created = new Dictionary<int, long> { [10] = 100, [20] = 999 };

        List<ProcessNode> alive = ProcessTree.Alive([Stub, new(20, 150), new(30, 300)], Lookup(created));

        Assert.Equal([Stub], alive);
    }

    private static Func<int, long?> Lookup(Dictionary<int, long> created) =>
        id => created.TryGetValue(id, out long time) ? time : null;
}
