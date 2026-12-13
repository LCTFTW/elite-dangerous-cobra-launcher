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

    private readonly string exePath;
    private readonly IReadOnlyList<string> arguments;
    private readonly bool hideTokens;
    private int loginRequired;

    /// <param name="hideTokens">Mask login tokens in the console's text too (see <see cref="LauncherOutput"/>).</param>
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
    /// has been read. Cancelling kills min-ed-launcher only, not a game it already started.
    /// </summary>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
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

        using CancellationTokenRegistration registration = cancellationToken.Register(() => Kill(process));

        Task stdout = PumpAsync(process, process.StandardOutput);
        Task stderr = PumpAsync(process, process.StandardError);

        await process.WaitForExitAsync().ConfigureAwait(false);

        // A game started by min-ed-launcher can inherit our output pipe and keep it open after
        // min-ed-launcher is killed, so don't wait for end-of-output for long.
        await Task.WhenAny(Task.WhenAll(stdout, stderr), Task.Delay(OutputDrainTimeout)).ConfigureAwait(false);

        process.StandardInput.Dispose();
        return process.ExitCode;
    }

    private async Task PumpAsync(Process process, StreamReader reader)
    {
        var buffer = new char[4096];
        var matcher = new LoginPromptMatcher();
        var output = new LauncherOutput(this.hideTokens);

        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) > 0)
            {
                string chunk = new string(buffer, 0, read);
                Emit(output.Feed(chunk));

                if (matcher.Feed(chunk))
                {
                    // Show the held-back prompt now (prompts carry no tokens).
                    Emit(output.Flush());
                    if (Interlocked.Exchange(ref this.loginRequired, 1) == 0)
                    {
                        Kill(process);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe broke or was closed after the process was killed: the output ends here.
        }

        Emit(output.Flush());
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
