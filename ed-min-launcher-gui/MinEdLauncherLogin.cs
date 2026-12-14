using System.ComponentModel;
using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>
/// Opens min-ed-launcher's own Frontier login for an alias in its own console window (v0.8.1, docs/launcher.md "Log in").
/// The GUI never sees what the user types there: nothing is redirected, read or written (the credentials rule in
/// CLAUDE.md). <c>/dryrun</c> logs in without starting the game; the window stays open until the user closes it.
/// </summary>
internal static class MinEdLauncherLogin
{
    /// <summary>What to tell the user before the window opens.</summary>
    public const string Explanation =
        "min-ed-launcher opens in its own window. Log in there (email, password, then the code Frontier sends you). "
        + "When it says it's ready, close that window.";

    /// <summary>
    /// Why the login can't start, or null if it can: <paramref name="gameDir"/> must exist,
    /// <paramref name="exePath"/> must be a file, <paramref name="alias"/> must not be empty.
    /// </summary>
    public static string? Problem(string gameDir, string exePath, string alias)
    {
        if (gameDir.Length == 0 || !Directory.Exists(gameDir))
        {
            return "Set the Elite Dangerous folder first (Configuration → General).";
        }

        if (!File.Exists(exePath))
        {
            return "min-ed-launcher isn't installed in the game folder (" + exePath + "). Install it under Configuration → General.";
        }

        return alias.Trim().Length == 0 ? "This CMDR has no alias." : null;
    }

    /// <summary>
    /// The start: <paramref name="exePath"/> <c>/frontier &lt;alias&gt; /dryrun</c> in <paramref name="gameDir"/>, in a
    /// console window of its own (a GUI process has none to share), no redirection, every Steam variable removed so it
    /// can't log in through Steam instead.
    /// </summary>
    public static ProcessStartInfo StartInfo(string gameDir, string exePath, string alias)
    {
        var psi = new ProcessStartInfo(exePath)
        {
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardInput = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
            WorkingDirectory = gameDir,
        };
        psi.ArgumentList.Add("/frontier");
        psi.ArgumentList.Add(alias.Trim());
        psi.ArgumentList.Add("/dryrun");
        SteamLaunch.RemoveVariables(psi.Environment);
        return psi;
    }

    /// <summary>Opens the login window and returns at once (the window isn't waited for). Returns an error message, or null.</summary>
    public static string? Start(string gameDir, string exePath, string alias)
    {
        if (Problem(gameDir, exePath, alias) is string problem)
        {
            return problem;
        }

        try
        {
            using Process? started = Process.Start(StartInfo(gameDir, exePath, alias));
            return null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return "Couldn't start min-ed-launcher: " + e.Message;
        }
    }
}
