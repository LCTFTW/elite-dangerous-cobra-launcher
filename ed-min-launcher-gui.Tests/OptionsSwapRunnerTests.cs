namespace ed_min_launcher_gui.Tests;

public sealed class OptionsSwapRunnerTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly List<string> logged = [];
    private volatile bool gameRunning;
    private readonly OptionsSwap swap;
    private readonly OptionsSwapRunner runner;
    private int restored;

    public OptionsSwapRunnerTests()
    {
        this.swap = new OptionsSwap(OptionsKind.Bindings, this.temp.Dir("Options"), this.temp.Dir("ours"), () => this.gameRunning);
        this.runner = new OptionsSwapRunner(this.swap, Log, TimeSpan.FromMilliseconds(10));
        this.runner.Restored += () => this.restored++;
        Write(this.swap.GameFolder, "Custom.4.2.binds", "game's own");
        Write(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds", "hotas");
    }

    public void Dispose() => this.temp.Dispose();

    private void Log(string line)
    {
        lock (this.logged)
        {
            this.logged.Add(line);
        }
    }

    private static void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, name), text);
    }

    private static Profile WithSet(string set) => new() { Name = "Test", BindingsSet = set };

    [Fact]
    public async Task SwapForRun_ThenRestore_PutsTheGamesFolderBackAndTellsTheList()
    {
        Assert.True(this.runner.SwapForRun(WithSet("HOTAS")));
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());

        await this.runner.StartRestore();

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal(1, this.restored);
    }

    [Fact]
    public void SwapForRun_ProfileWithoutASet_OnlyPutsBackALeftoverSwap()
    {
        Assert.True(this.swap.SwapIn("HOTAS", Log));

        Assert.False(this.runner.SwapForRun(WithSet("")));

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
    }

    [Fact]
    public async Task StartRestore_WaitsForTheGame_AndANewerWaitReplacesTheOlder()
    {
        Assert.True(this.runner.SwapForRun(WithSet("HOTAS")));
        this.gameRunning = true;

        Task first = this.runner.StartRestore();
        Task second = this.runner.StartRestore();
        await first;
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());

        this.gameRunning = false;
        await second.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal(1, this.restored);
    }

    [Fact]
    public async Task RecoverAtStartup_GameStillRunning_RestoresOnceItCloses()
    {
        // A GUI that closed while the game ran left the set linked in.
        Assert.True(this.swap.SwapIn("HOTAS", Log));
        this.gameRunning = true;

        await this.runner.RecoverAtStartupAsync();
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());

        this.gameRunning = false;
        DateTime giveUp = DateTime.UtcNow.AddSeconds(10);
        while (this.swap.GetState() != OptionsState.Normal && DateTime.UtcNow < giveUp)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal("game's own", File.ReadAllText(Path.Combine(this.swap.GameFolder, "Custom.4.2.binds")));
    }

    [Fact]
    public async Task RecoverOnClose_GameRunning_StopsTheWaitAndLeavesTheSwap()
    {
        Assert.True(this.runner.SwapForRun(WithSet("HOTAS")));
        this.gameRunning = true;
        Task wait = this.runner.StartRestore();

        this.runner.RecoverOnClose();
        await wait.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        // The next start of the GUI finishes it.
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
        Assert.Equal(0, this.restored);
    }

    [Fact]
    public void RecoverOnClose_GameClosed_RestoresNow()
    {
        Assert.True(this.runner.SwapForRun(WithSet("HOTAS")));

        this.runner.RecoverOnClose();

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
    }
}
