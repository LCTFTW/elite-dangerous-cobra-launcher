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
    // Prompts as printed by min-ed-launcher (Console.fs). They have no trailing newline, so
    // they are matched against the current partial line, not only against complete lines.
    private static readonly string[] LoginPrompts =
    [
        "Enter Frontier credentials",
        "Username (Email):",
        "Password:",
        "Enter verification code that was sent to",
    ];

    private static readonly TimeSpan OutputDrainTimeout = TimeSpan.FromSeconds(2);

    private readonly string exePath;
    private readonly IReadOnlyList<string> arguments;
    private int loginRequired;

    public LauncherProcess(string exePath, IReadOnlyList<string> arguments)
    {
        this.exePath = exePath;
        this.arguments = arguments;
    }

    /// <summary>A chunk of stdout or stderr text, as it arrives (not split into lines).</summary>
    public event Action<string>? Output;

    /// <summary>min-ed-launcher asked for a login. The process has already been killed.</summary>
    public event Action? LoginRequired;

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
        var partialLine = new StringBuilder();

        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false)) > 0)
            {
                string chunk = new string(buffer, 0, read);
                Output?.Invoke(chunk);

                if (ContainsLoginPrompt(partialLine, chunk) && Interlocked.Exchange(ref this.loginRequired, 1) == 0)
                {
                    Kill(process);
                    LoginRequired?.Invoke();
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The pipe broke or was closed after the process was killed: the output ends here.
        }
    }

    /// <summary>Appends the chunk to the current line and checks every line it completes, plus the new partial line.</summary>
    private static bool ContainsLoginPrompt(StringBuilder partialLine, string chunk)
    {
        bool found = false;

        foreach (char c in chunk)
        {
            if (c == '\n')
            {
                found |= IsLoginPrompt(partialLine.ToString());
                partialLine.Clear();
            }
            else if (c != '\r')
            {
                partialLine.Append(c);
            }
        }

        return found || IsLoginPrompt(partialLine.ToString());
    }

    private static bool IsLoginPrompt(string line)
    {
        string trimmed = line.TrimStart();
        return LoginPrompts.Any(p => trimmed.StartsWith(p, StringComparison.Ordinal));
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
