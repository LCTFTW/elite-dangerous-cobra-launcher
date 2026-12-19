using System.Diagnostics;

namespace ed_min_launcher_gui.Tests;

/// <summary>
/// A private temp copy of the FakeLauncher exe the build puts next to the tests (docs/decisions/v0.11.md: tests may
/// start the fake and nothing else). Each test gets its own copy, so tests running in parallel never close each
/// other's processes, and on dispose only processes started from this copy are killed. The copy's exe has a name of its
/// own: a fake from another test that is exiting can have a path Windows can't read for a moment, and the app then counts
/// a process with the same name as "might be running" (<see cref="CompanionProcesses.Matching"/>). The apphost still
/// loads FakeLauncher.dll, whose name it holds.
/// </summary>
internal sealed class FakeLauncherCopy : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly string folder;
    private int scripts;

    public FakeLauncherCopy()
    {
        string source = Path.Combine(AppContext.BaseDirectory, "FakeLauncher");
        this.folder = this.temp.Dir("fake");
        foreach (string file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(this.folder, Path.GetFileName(file)));
        }

        string copied = Path.Combine(this.folder, "FakeLauncher.exe");
        if (!File.Exists(copied))
        {
            throw new FileNotFoundException("FakeLauncher wasn't copied next to the tests.", copied);
        }

        ExePath = Path.Combine(this.folder, "FakeLauncher-" + Guid.NewGuid().ToString("N")[..8] + ".exe");
        File.Move(copied, ExePath);
    }

    /// <summary>The copy's exe.</summary>
    public string ExePath { get; }

    /// <summary>The temp folder, for the test's other files.</summary>
    public TempFolder Temp => this.temp;

    /// <summary>Writes a script (one command per line) and returns its path, for "--fake-script".</summary>
    public string Script(params string[] lines)
    {
        string path = this.temp.File($"script{++this.scripts}.txt");
        File.WriteAllLines(path, lines);
        return path;
    }

    /// <summary>The arguments that make the fake run <paramref name="lines"/>.</summary>
    public string[] ScriptArgs(params string[] lines) => ["--fake-script", Script(lines)];

    /// <summary>Processes still running from this copy.</summary>
    public int RunningCount()
    {
        int count = 0;
        foreach (Process process in fromThisCopy())
        {
            count++;
            process.Dispose();
        }

        return count;
    }

    /// <summary>
    /// <see cref="RunningCount"/> once it reaches 0, or after <paramref name="wait"/> (default 5 s): for a check right after
    /// a close or exit. A process that has just exited can still be listed for a moment on a busy machine (a CI runner).
    /// </summary>
    public int RunningCountAfterExit(TimeSpan? wait = null)
    {
        var watch = Stopwatch.StartNew();
        int count;
        while ((count = RunningCount()) > 0 && watch.Elapsed < (wait ?? TimeSpan.FromSeconds(5)))
        {
            Thread.Sleep(100);
        }

        return count;
    }

    public void Dispose()
    {
        foreach (Process process in fromThisCopy())
        {
            try
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Already gone.
            }
            finally
            {
                process.Dispose();
            }
        }

        this.temp.Dispose();
    }

    private List<Process> fromThisCopy()
    {
        var found = new List<Process>();
        foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExePath)))
        {
            string? path = null;
            try
            {
                path = process.MainModule?.FileName;
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Exited, or not ours to read.
            }

            if (path is not null && string.Equals(path, ExePath, StringComparison.OrdinalIgnoreCase))
            {
                found.Add(process);
            }
            else
            {
                process.Dispose();
            }
        }

        return found;
    }
}
