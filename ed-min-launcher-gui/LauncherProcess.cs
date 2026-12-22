using System.Diagnostics;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// Runs MinEdLauncher.exe once with output redirected. Never writes to its stdin: stdin is
/// redirected and left open, so a login prompt blocks on ReadLine instead of reading EOF
/// (min-ed-launcher would carry on with a null username or code), and min-ed-launcher skips its
/// "Press any key to quit..." wait because input is redirected. When a login prompt shows up,
/// the process is killed and <see cref="WasLoginRequired"/> becomes true.
/// Events are raised on background threads; marshal them to the UI thread.
/// </summary>
internal sealed class LauncherProcess
{
    private static readonly TimeSpan OutputDrainTimeout = TimeSpan.FromSeconds(2);

    /// <summary>How long a killed min-ed-launcher gets to go: a kill Windows refused mustn't hold the launch (v0.14).</summary>
    internal TimeSpan StopTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Ends the process; tests replace it to stand in for a kill Windows refuses.</summary>
    internal Action<Process> KillProcess { get; init; } = Kill;

    /// <summary>Guards the outputs and <see cref="finished"/>: nothing is raised once <see cref="RunAsync"/> has returned.</summary>
    private readonly object gate = new();
    private bool finished;

    /// <summary>
    /// The stdin of launchers that couldn't be stopped, open for as long as Cobra Launcher runs: closed (also by the
    /// garbage collector), min-ed-launcher would read end of input and carry on with an empty login.
    /// </summary>
    private static readonly List<StreamWriter> LeftOpen = [];

    private readonly string exePath;
    private readonly IReadOnlyList<string> arguments;
    private readonly bool hideTokens;
    private int loginRequired;

    /// <param name="hideTokens">Mask login tokens and the account's name, email and Steam ID in the console's text too (see <see cref="LauncherOutput"/>).</param>
    public LauncherProcess(string exePath, IReadOnlyList<string> arguments, bool hideTokens)
    {
        this.hideTokens = hideTokens;
        this.exePath = exePath;
        this.arguments = arguments;
    }

    /// <summary>
    /// A chunk of stdout or stderr text: the console's (as it arrives; with hideTokens, whole lines only, masked) and
    /// the log file's (always whole lines, masked). An unfinished line (such as a login prompt) follows when the
    /// stream ends. Either text can be "".
    /// </summary>
    public event Action<string, string>? Output;

    /// <summary>True once min-ed-launcher asked for a login; the process has been killed.</summary>
    public bool WasLoginRequired => Volatile.Read(ref this.loginRequired) == 1;

    /// <summary>
    /// Starts the process and completes with its exit code when it has exited and all output
    /// has been read. Cancelling kills min-ed-launcher only, not a game it already started. Null when it was to be
    /// killed but still runs after <see cref="StopTimeout"/>: it's left running. No <see cref="Output"/> after this.
    /// </summary>
    public async Task<int?> RunAsync(CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo(this.exePath)
        {
            WorkingDirectory = Path.GetDirectoryName(this.exePath) ?? "",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (string arg in this.arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = new Process { StartInfo = psi };
        process.Start();

        // Taken now: disposing a Process closes a redirected stdin nobody has asked for.
        StreamWriter stdin = process.StandardInput;

        // Cancelled by the caller or by a login prompt.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using CancellationTokenRegistration registration = stop.Token.Register(() => KillProcess(process));

        var stdoutText = new LauncherOutput(this.hideTokens);
        var stderrText = new LauncherOutput(this.hideTokens);
        Task stdout = PumpAsync(process.StandardOutput, stdoutText, stop);
        Task stderr = PumpAsync(process.StandardError, stderrText, stop);

        bool exited = await waitForExitAsync(process, stop.Token).ConfigureAwait(false);

        // A game started by min-ed-launcher can inherit our output pipe and keep it open after
        // min-ed-launcher is killed, so don't wait for end-of-output for long.
        await Task.WhenAny(Task.WhenAll(stdout, stderr), Task.Delay(OutputDrainTimeout)).ConfigureAwait(false);

        // What still arrives is the game's, and would land in the middle of a countdown (v0.14).
        lock (this.gate)
        {
            Emit(stdoutText.Flush());
            Emit(stderrText.Flush());
            this.finished = true;
        }

        if (!exited)
        {
            lock (LeftOpen)
            {
                LeftOpen.Add(stdin);
            }

            return null;
        }

        stdin.Dispose();
        return process.ExitCode;
    }

    /// <summary>Waits without a limit until <paramref name="stop"/>, then for <see cref="StopTimeout"/>. False: it still runs.</summary>
    private async Task<bool> waitForExitAsync(Process process, CancellationToken stop)
    {
        try
        {
            await process.WaitForExitAsync(stop).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            // Killed: below.
        }

        using var timeout = new CancellationTokenSource(StopTimeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Raises what <paramref name="reader"/> gives until <see cref="finished"/>, then reads on and drops it until the pipe
    /// closes: a program that inherited the pipe (the game) would block once it's full.
    /// </summary>
    private async Task PumpAsync(StreamReader reader, LauncherOutput output, CancellationTokenSource stop)
    {
        var buffer = new char[4096];
        var matcher = new LoginPromptMatcher();

        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) > 0)
            {
                string chunk = new string(buffer, 0, read);
                bool prompt;
                lock (this.gate)
                {
                    if (this.finished)
                    {
                        continue;
                    }

                    prompt = matcher.Feed(chunk);
                    Emit(output.Feed(chunk));
                    if (prompt)
                    {
                        // Show the held-back prompt now (masked: one names the account's email).
                        Emit(output.Flush());
                    }
                }

                if (prompt && Interlocked.Exchange(ref this.loginRequired, 1) == 0)
                {
                    try
                    {
                        stop.Cancel();
                    }
                    catch (ObjectDisposedException)
                    {
                        // The run ended just now.
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe broke or was closed after the process was killed: the output ends here.
        }

        lock (this.gate)
        {
            if (!this.finished)
            {
                Emit(output.Flush());
            }
        }
    }

    private void Emit((string Console, string Log) text)
    {
        if (text.Console.Length > 0 || text.Log.Length > 0)
        {
            Output?.Invoke(text.Console, text.Log);
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: false);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Already exited, or exiting.
        }
    }
}
