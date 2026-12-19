using System.Globalization;
using System.Text;

namespace ed_min_launcher_gui;

/// <summary>
/// The last console lines, for <see cref="CrashLog"/> (v0.12). Fed the text the log file gets, which is masked
/// (<see cref="LauncherOutput"/>), so it holds no tokens. Thread-safe; a carriage return ends a line too.
/// </summary>
internal sealed class RecentLines(int capacity)
{
    private readonly Queue<string> lines = new();
    private readonly StringBuilder pending = new();
    private readonly Lock gate = new();

    public void Feed(string text)
    {
        lock (this.gate)
        {
            foreach (char c in text)
            {
                if (c is '\n' or '\r')
                {
                    add();
                }
                else
                {
                    this.pending.Append(c);
                }
            }
        }
    }

    /// <summary>The kept lines, oldest first, with an unfinished last line at the end.</summary>
    public IReadOnlyList<string> Snapshot()
    {
        lock (this.gate)
        {
            List<string> result = [.. this.lines];
            if (this.pending.Length > 0)
            {
                result.Add(this.pending.ToString());
            }

            return result.Count > capacity ? result[^capacity..] : result;
        }
    }

    private void add()
    {
        if (this.pending.Length == 0)
        {
            return;
        }

        this.lines.Enqueue(this.pending.ToString());
        this.pending.Clear();
        while (this.lines.Count > capacity)
        {
            this.lines.Dequeue();
        }
    }
}

/// <summary>
/// <c>gui_crash.log</c> in the data folder (v0.12): each unexpected error is appended with the time, the version, the
/// exception (stack trace and inner exceptions) and the last console lines, for bug reports. Writing never throws.
/// </summary>
internal static class CrashLog
{
    public const string FileName = "gui_crash.log";
    public const int LineCount = 50;

    /// <summary>The console's last lines, fed by the main window.</summary>
    public static RecentLines Recent { get; } = new(LineCount);

    /// <summary>The data folder, set once it's known at startup; null before that (the log then goes nowhere).</summary>
    public static string? Folder { get; set; }

    /// <summary>One entry of the file.</summary>
    public static string Text(DateTimeOffset time, string version, Exception? ex, IReadOnlyList<string> lines)
    {
        var text = new StringBuilder();
        text.Append("==== ").Append(time.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture))
            .Append(" | ").Append(AppTitle.Name).Append(' ').Append(version.Length > 0 ? version : "(dev build)")
            .Append(" | ").Append(Environment.OSVersion.VersionString).AppendLine();
        // Exception.ToString holds the type, message, stack trace and every inner exception.
        text.AppendLine(ex?.ToString() ?? "Unknown error (no exception given).");
        text.AppendLine();
        text.Append("Last console lines (").Append(lines.Count).AppendLine("):");
        foreach (string line in lines)
        {
            text.Append("  ").AppendLine(line);
        }

        text.AppendLine();
        return text.ToString();
    }

    /// <summary>Appends <paramref name="entry"/> to the file in <paramref name="folder"/>.</summary>
    /// <returns>The file's path, or null if it couldn't be written.</returns>
    public static string? Write(string? folder, string entry)
    {
        if (string.IsNullOrEmpty(folder))
        {
            return null;
        }

        try
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, FileName);
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            writer.Write(entry);
            return path;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
        {
            return null;
        }
    }

    /// <summary>Writes <paramref name="ex"/> to the real file. Never throws.</summary>
    public static string? Save(Exception? ex)
    {
        try
        {
            return Write(Folder, Text(DateTimeOffset.Now, AppVersion.Current, ex, Recent.Snapshot()));
        }
        catch (Exception)
        {
            // Called from the crash handler: nothing may get out of here.
            return null;
        }
    }
}
