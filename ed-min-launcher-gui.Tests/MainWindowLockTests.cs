namespace ed_min_launcher_gui.Tests;

public sealed class MainWindowLockTests
{
    [Fact]
    public void MutexName_IsTheSameForAnySpellingOfTheFolder()
    {
        string name = MainWindowLock.MutexName(@"C:\Users\Someone\AppData\Local\min-ed-launcher");

        Assert.StartsWith(@"Local\ed-min-launcher-gui-", name);
        Assert.Equal(name, MainWindowLock.MutexName(@"c:\users\someone\appdata\local\MIN-ED-LAUNCHER\"));
        Assert.Equal(name, MainWindowLock.MutexName(@"C:\Users\Someone\AppData\Local\.\min-ed-launcher"));
        Assert.NotEqual(name, MainWindowLock.MutexName(@"C:\Users\Someone\AppData\Local\ed-min-launcher-gui-dev"));
    }

    [Fact]
    public void Take_SecondTime_SaysAlreadyOpen_UntilTheFirstIsReleased()
    {
        // A folder name nobody else uses, so no real window's mutex is touched.
        string folder = Path.Combine(Path.GetTempPath(), "ed-min-launcher-gui-tests", Guid.NewGuid().ToString("N"));

        using (Mutex first = MainWindowLock.Take(folder, out bool firstOpen))
        {
            Assert.False(firstOpen);
            using Mutex second = MainWindowLock.Take(folder, out bool secondOpen);
            Assert.True(secondOpen);
        }

        using Mutex again = MainWindowLock.Take(folder, out bool againOpen);
        Assert.False(againOpen);
    }
}
