namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="TrackedStart"/>: what counts as the app after a start. Pure state; nothing real is read.</summary>
public sealed class TrackedStartTests
{
    private static readonly ProcessNode Root = new(10, 100);
    private static readonly ProcessNode Child = new(20, 150);

    [Fact]
    public void AnAppThatKeepsRunning_CountsOnlyItself()
    {
        // EDMC opening a browser for its login: the browser isn't EDMC.
        var start = new TrackedStart(Root);
        start.Update([Root, Child], rootAlive: true);

        Assert.False(start.Stub);
        Assert.Equal([Root], start.Counted);

        start.End();
        Assert.Equal([Root], start.Counted);
        Assert.Equal([Root], start.Nodes);
    }

    [Fact]
    public void AStubThatExits_CountsWhatItStarted()
    {
        var start = new TrackedStart(Root);
        start.Update([Root, Child], rootAlive: false);
        start.End();

        Assert.True(start.Stub);
        Assert.Equal([Root, Child], start.Counted);
    }

    [Fact]
    public void AStubStaysAStub_WhenLaterPollsFindMore()
    {
        var start = new TrackedStart(Root);
        start.Update([Root], rootAlive: false);
        ProcessNode grandchild = new(30, 200);
        start.Update([Root, Child, grandchild], rootAlive: false);

        Assert.Equal([Root, Child, grandchild], start.Counted);
    }
}
