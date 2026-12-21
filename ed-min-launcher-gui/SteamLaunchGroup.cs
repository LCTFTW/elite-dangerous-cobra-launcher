using System.Runtime.InteropServices;

namespace ed_min_launcher_gui;

/// <summary>
/// The General tab's "Steam launch option" box (v0.8.1): the text to paste into Elite Dangerous' Launch Options in
/// Steam, with a Copy button. Shown only while the game folder is a Steam install. Built in code below the designer's
/// Launcher group (<see cref="CodeLayout"/>, docs/gotchas.md).
/// </summary>
internal sealed class SteamLaunchGroup
{
    /// <summary>The designer size of the General tab's Launcher group, which this one sits under.</summary>
    public static readonly Size DesignedAboveSize = new(788, 137);

    /// <summary>The group's size at 100%: as wide as the Launcher group.</summary>
    public static readonly Size DesignedSize = new(788, 70);

    private readonly TextBox text;
    private readonly Action<string> log;

    /// <param name="page">The General tab page, already scaled by Windows; the group is added to it.</param>
    /// <param name="above">The designer's Launcher group on it: the group goes under it, at the factors it got.</param>
    /// <param name="exePath">This program's path, for the launch option; null hides the group for good.</param>
    /// <param name="log">The console, for "Copied." and clipboard errors.</param>
    public SteamLaunchGroup(TabPage page, Control above, string? exePath, Action<string> log)
    {
        this.log = log;
        ExePath = exePath;
        SizeF factors = CodeLayout.Factors(above.Size, DesignedAboveSize);

        Group = new GroupBox
        {
            Size = DesignedSize,
            Text = "Steam launch option",
            Visible = false,
        };

        Button[] copy = CodeLayout.PlaceRow(0, 19, page.Font, factors.Width, 75, Ui.NewButton("Copy", copy_Click));
        CodeLayout.AlignRight(DesignedSize.Width - 6, copy);
        this.text = new TextBox
        {
            Location = new Point(9, 20),
            ReadOnly = true,
            Size = new Size(copy[0].Left - 6 - 9, 20),
            Text = exePath == null ? "" : SteamLaunch.LaunchOption(exePath),
        };
        var help = new Label
        {
            Location = new Point(6, 46),
            Size = new Size(DesignedSize.Width - 12, 18),
            Text = "Paste this into Steam: Elite Dangerous > Properties > Launch Options. Then start the game from Steam to open Cobra Launcher.",
        };

        Group.Controls.AddRange([this.text, .. copy, help]);
        // No anchors: the window zoom lays out every control from its snapshot (docs/gotchas.md).
        CodeLayout.ScaleUnder(above, factors, Group);
        page.Controls.Add(Group);
    }

    public GroupBox Group { get; }

    public string? ExePath { get; }

    /// <summary>Shows the group while <paramref name="gameDir"/> is a Steam install.</summary>
    public void Update(string gameDir) => Group.Visible = ExePath != null && SteamLaunch.IsSteamInstall(gameDir);

    private void copy_Click(object? sender, EventArgs e)
    {
        try
        {
            Clipboard.SetText(this.text.Text);
            this.log("Copied the Steam launch option.");
        }
        catch (ExternalException ex)
        {
            // Another program holds the clipboard; the text box can still be copied by hand.
            this.log("Couldn't copy to the clipboard: " + ex.Message);
        }
    }
}
