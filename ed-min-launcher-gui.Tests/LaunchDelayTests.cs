namespace ed_min_launcher_gui.Tests;

public sealed class LaunchDelayTests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(4, 5)]
    [InlineData(5, 5)]
    [InlineData(30, 30)]
    public void AutoLaunch_WaitsAtLeastFiveSeconds(int setting, int expected) => Assert.Equal(expected, LaunchDelay.AutoLaunch(setting));
}
