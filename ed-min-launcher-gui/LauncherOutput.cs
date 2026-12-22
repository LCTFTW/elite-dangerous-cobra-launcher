namespace ed_min_launcher_gui;

/// <summary>
/// Splits one output stream of min-ed-launcher into the console's text and the log file's text. The log's is always
/// masked (<see cref="TokenMasker"/>, whole lines only); the console's is masked too when "Hide sensitive information" is on,
/// otherwise it's the raw text as it arrives (docs/decisions/v0.8.md). One instance per stream; not thread-safe.
/// </summary>
internal sealed class LauncherOutput
{
    private readonly TokenMasker masker = new();
    private readonly bool hideInConsole;

    public LauncherOutput(bool hideInConsole) => this.hideInConsole = hideInConsole;

    /// <summary>The text for the console and for the log file so far (either can be "").</summary>
    public (string Console, string Log) Feed(string chunk)
    {
        string masked = this.masker.Feed(chunk);
        return (this.hideInConsole ? masked : chunk, masked);
    }

    /// <summary>The held-back unfinished line, for the log (and the console when it's masked).</summary>
    public (string Console, string Log) Flush()
    {
        string masked = this.masker.Flush();
        return (this.hideInConsole ? masked : "", masked);
    }
}
