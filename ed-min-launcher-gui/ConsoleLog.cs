using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace ed_min_launcher_gui;

/// <summary>
/// Appends the console text to <c>console.log</c> in the first of the candidate folders that can be written
/// (<see cref="DefaultFolders"/>: <c>launcher_gui_logs</c> next to the exe, then one in LocalAppData). The file is
/// opened on the first write and kept open, shared for reading, writing and deleting (v0.7): another program can read
/// it, and a second GUI window on the same exe can write and rotate it too. Each write goes to the current end of the
/// file, so two writers don't overwrite each other. Past the size limit it becomes <c>console.old.log</c> and a new
/// file starts; a second window whose file was moved away that way reopens <c>console.log</c> before it writes (v0.13.2:
/// it rotated again instead, and the full log was lost). If that move fails, the log keeps growing in place for the rest of the run. Other IO errors never
/// throw: they turn the log off for the rest of the run. Methods that can change what the user should know return a
/// one-line notice for the console, else null. UI thread only (not thread-safe).
/// </summary>
internal sealed class ConsoleLog : IDisposable
{
    public const string FolderName = AppFolders.LogsName;
    public const string FileName = "console.log";
    public const string OldFileName = "console.old.log";
    public const long DefaultMaxBytes = 5L * 1024 * 1024;

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    private readonly IReadOnlyList<string> folders;
    private readonly long maxBytes;
    private StreamWriter? writer;

    /// <summary>The path Windows gave for the file when it was opened; null if it couldn't tell.</summary>
    private string? openedPath;
    private bool failed;

    /// <summary>Set when the file couldn't be moved to <see cref="OldFileName"/>: no more rotation this run.</summary>
    private bool rotationFailed;

    public ConsoleLog(IReadOnlyList<string> folders, long maxBytes = DefaultMaxBytes)
    {
        if (folders.Count == 0)
        {
            throw new ArgumentException("At least one folder is needed.", nameof(folders));
        }

        this.folders = folders;
        this.maxBytes = maxBytes;
    }

    /// <summary>
    /// The exe folder's <c>launcher_gui_logs</c>, then <see cref="AppFolders.LogsFallback()"/> (this build's folder:
    /// <c>-dev</c> in Debug). An installed copy only uses the second (v0.9, <see cref="AppInstall.LogFolders"/>).
    /// </summary>
    public static IReadOnlyList<string> DefaultFolders() =>
        AppInstall.LogFolders(AppInstall.IsInstalled, AppContext.BaseDirectory, AppFolders.LogsFallback());

    /// <summary>The folder the log is written to, once it has been opened.</summary>
    public string? FolderInUse { get; private set; }

    /// <summary>Appends <paramref name="text"/> as is. Opens the file first if needed.</summary>
    /// <returns>A notice when the log fell back to another folder or stopped, else null.</returns>
    public string? Write(string text)
    {
        if (this.failed || text.Length == 0)
        {
            return null;
        }

        string? notice = null;
        if (this.writer == null)
        {
            notice = Open();
            if (this.writer == null)
            {
                return notice;
            }
        }

        try
        {
            if (movedAway())
            {
                // The same folder again, not Open(): that would repeat the fallback notice, or change folders.
                Close();
                Directory.CreateDirectory(this.FolderInUse!);
                openWriter(this.FolderInUse!);
            }

            // Another window may have appended since our last write (the writer is flushed, so nothing is buffered).
            this.writer.BaseStream.Seek(0, SeekOrigin.End);
            this.writer.Write(text);
            this.writer.Flush();
            if (!this.rotationFailed && this.writer.BaseStream.Length >= this.maxBytes && !movedAway())
            {
                notice = Rotate() ?? notice;
            }

            return notice;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail("Console log stopped for this run: " + e.Message);
        }
    }

    /// <summary>
    /// The folder to show the user: the one in use, else the first that already has a log, else the first that can be
    /// created. Null if none can.
    /// </summary>
    public string? FolderToShow()
    {
        if (this.FolderInUse != null)
        {
            return this.FolderInUse;
        }

        string? existing = this.folders.FirstOrDefault(f => File.Exists(Path.Combine(f, FileName)));
        if (existing != null)
        {
            return existing;
        }

        foreach (string folder in this.folders)
        {
            try
            {
                Directory.CreateDirectory(folder);
                return folder;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                // Try the next one.
            }
        }

        return null;
    }

    /// <summary>Closes the file. The next <see cref="Write"/> opens it again (unless the log has failed).</summary>
    public void Close()
    {
        this.writer?.Dispose();
        this.writer = null;
    }

    public void Dispose() => Close();

    private string? Open()
    {
        var problems = new List<string>();
        foreach (string folder in this.folders)
        {
            try
            {
                Directory.CreateDirectory(folder);
                openWriter(folder);
                this.FolderInUse = folder;
                return problems.Count == 0
                    ? null
                    : "Console log: couldn't write to " + string.Join("; ", problems) + ". Writing to " + folder + " instead.";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                problems.Add(folder + " (" + e.Message + ")");
            }
        }

        return Fail("Console log off for this run: couldn't write to " + string.Join("; ", problems) + ".");
    }

    private void openWriter(string folder)
    {
        var stream = new FileStream(Path.Combine(folder, FileName), FileMode.Append, FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete);
        this.writer = new StreamWriter(stream, Utf8NoBom);
        this.openedPath = finalPath(stream.SafeFileHandle);
    }

    /// <summary>
    /// True when another window has rotated the open file: it's <see cref="OldFileName"/> now. The open handle follows
    /// the file, not the name.
    /// </summary>
    private bool movedAway() =>
        this.openedPath != null
        && this.writer?.BaseStream is FileStream stream
        && !string.Equals(finalPath(stream.SafeFileHandle), this.openedPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>The current path of an open file, or null (some network and virtual drives can't tell, and a deleted file has none).</summary>
    private static string? finalPath(SafeFileHandle handle)
    {
        var buffer = new char[1024];
        uint length = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, 0);
        return length > 0 && length < buffer.Length ? new string(buffer, 0, (int)length) : null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, [Out] char[] path, uint length, uint flags);

    /// <summary>
    /// Moves the file to <see cref="OldFileName"/> and starts a new one. If the move fails (another program holds
    /// either file), the log stays where it is and keeps growing: returns a notice and never rotates again this run.
    /// Reopening the file can still fail; that throws to <see cref="Write"/>, which turns the log off.
    /// </summary>
    private string? Rotate()
    {
        string folder = this.FolderInUse!;
        Close();
        string? notice = null;
        try
        {
            File.Move(Path.Combine(folder, FileName), Path.Combine(folder, OldFileName), overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            this.rotationFailed = true;
            notice = "Console log: couldn't start a new log file (" + e.Message + "). The current one keeps growing for this run.";
        }

        openWriter(folder);
        return notice;
    }

    private string Fail(string notice)
    {
        Close();
        this.failed = true;
        return notice;
    }
}
