using System.Diagnostics;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// Runs MinEdLauncher.exe once with output redirected. Never writes to its stdin: stdin is
/// redirected and left open, so a login prompt blocks on ReadLine instead of reading EOF
/// (min-ed-launcher would carry on with a null username or code), and min-ed-launcher skips its
/// "Press any key to quit..." wait because input is redirected. When a login prompt shows up,
/// the process is killed and <see cref="LoginRequired"/> is raised.
/// Events are raised on background threads; marshal them to the UI thread.
/// </summary>
internal sealed class LauncherProcess
{
    private static readonly TimeSpan OutputDrainTimeout = TimeSpan.FromSeconds(2);

    private readonly string exePath;
    private readonly IReadOnlyList<string> arguments;
    private readonly bool hideTokens;
    private int loginRequired;

    /// <param name="hideTokens">Mask login tokens in <see cref="Output"/> (see <see cref="TokenMasker"/>).</param>
    public LauncherProcess(string exePath, IReadOnlyList<string> arguments, bool hideTokens)
    {
        this.hideTokens = hideTokens;
        this.exePath = exePath;
        this.arguments = arguments;
    }

    /// <summary>
    /// A chunk of stdout or stderr text, as it arrives (not split into lines). With hideTokens, whole lines only,
    /// masked; an unfinished line (such as a login prompt) follows when the stream ends.
    /// </summary>
    public event Action<string>? Output;

    /// <summary>min-ed-launcher asked for a login. The process has already been killed.</summary>
    public event Action? LoginRequired;

    public bool WasLoginRequired => Volatile.Read(ref this.loginRequired) == 1;

    /// <summary>
    /// Starts the process and completes with its exit code when it has exited and all output
    /// has been read, which includes a game still holding the output pipe. Cancelling kills
    /// min-ed-launcher only, not a game it already started.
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

        // The game inherits our output pipe, so the output only ends when the game has closed too.
        // min-ed-launcher can exit right after "Launching" (seen with /autoquit and Odyssey), so after a
        // normal exit keep waiting for the end of output, as v0.1 did; Cancel ends that wait.
        // After a kill (Cancel, login prompt) the game may keep running, so only drain briefly.
        Task output = Task.WhenAll(stdout, stderr);
        await Task.WhenAny(output, Task.Delay(OutputDrainTimeout)).ConfigureAwait(false);
        if (!output.IsCompleted && !cancellationToken.IsCancellationRequested && !WasLoginRequired)
        {
            Output?.Invoke(Environment.NewLine + "min-ed-launcher has exited. Waiting for the game to close..." + Environment.NewLine);
            try
            {
                await output.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Cancelled while the game runs: leave the game alone.
            }
        }

        process.StandardInput.Dispose();
        return process.ExitCode;
    }

    private async Task PumpAsync(Process process, StreamReader reader)
    {
        var buffer = new char[4096];
        var matcher = new LoginPromptMatcher();
        TokenMasker? masker = this.hideTokens ? new TokenMasker() : null;

        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) > 0)
            {
                string chunk = new string(buffer, 0, read);
                Emit(masker is null ? chunk : masker.Feed(chunk));

                if (matcher.Feed(chunk))
                {
                    // Show the held-back prompt now (prompts carry no tokens).
                    Emit(masker?.Flush() ?? "");
                    if (Interlocked.Exchange(ref this.loginRequired, 1) == 0)
                    {
                        Kill(process);
                        LoginRequired?.Invoke();
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe broke or was closed after the process was killed: the output ends here.
        }

        Emit(masker?.Flush() ?? "");
    }

    private void Emit(string text)
    {
        if (text.Length > 0)
        {
            Output?.Invoke(text);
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
