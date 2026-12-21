using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>Add or edit one companion app. Built in code like <see cref="NamePrompt"/>; zoomed like the other dialogs.</summary>
internal sealed class EditCompanionApp : Form
{
    private readonly TextBox name = new() { Location = new Point(110, 12), Size = new Size(338, 20), TabIndex = 0 };
    private readonly TextBox path = new() { Location = new Point(110, 41), Size = new Size(257, 20), TabIndex = 1 };
    private readonly Button browse = new() { Text = "Browse...", Location = new Point(373, 40), Size = new Size(75, 23), TabIndex = 2 };
    private readonly TextBox args = new() { Location = new Point(110, 70), Size = new Size(338, 20), TabIndex = 3 };
    private readonly RadioButton preLaunch = new()
    {
        Text = "Pre-launch: run it before each run and wait until it exits",
        Location = new Point(110, 118),
        AutoSize = true,
        TabIndex = 4,
    };
    private readonly RadioButton parallel = new()
    {
        Text = "Parallel: start it alongside the game and leave it running",
        Location = new Point(110, 141),
        AutoSize = true,
        TabIndex = 5,
    };
    private readonly CheckBox killOnQuit = new()
    {
        Text = "Close it when the game closes (only if the launch started it)",
        Location = new Point(110, 168),
        AutoSize = true,
        TabIndex = 6,
    };
    private readonly CheckBox defaultOn = new()
    {
        Text = "Default on (ticked in profiles that use companion apps)",
        Location = new Point(110, 191),
        AutoSize = true,
        TabIndex = 7,
    };
    private readonly CompanionApp original;

    private EditCompanionApp(CompanionApp? app, bool isNew)
    {
        this.original = app ?? new CompanionApp();

        // The dialog pattern for forms built in code (NamePrompt, docs/gotchas.md): controls first with layout
        // suspended, then the autoscale settings, so display scaling scales them all.
        SuspendLayout();
        var hint = new Label
        {
            Text = CompanionArgs.GameDirToken + " = game folder, " + CompanionArgs.ProductDirToken + " = product folder",
            Location = new Point(110, 94),
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
        };
        var save = new Button { Text = "Save", Location = new Point(292, 222), Size = new Size(75, 23), TabIndex = 8 };
        var cancel = new Button { Text = "Cancel", Location = new Point(373, 222), Size = new Size(75, 23), TabIndex = 9, DialogResult = DialogResult.Cancel };
        save.Click += save_Click;
        this.browse.Click += browse_Click;
        this.preLaunch.CheckedChanged += (_, _) => this.killOnQuit.Enabled = !this.preLaunch.Checked;

        this.name.Text = this.original.Name;
        this.path.Text = this.original.Path;
        this.args.Text = this.original.Args;
        this.preLaunch.Checked = this.original.IsPreLaunch;
        this.parallel.Checked = !this.original.IsPreLaunch;
        this.killOnQuit.Checked = this.original.KillOnQuit;
        this.killOnQuit.Enabled = !this.original.IsPreLaunch;
        this.defaultOn.Checked = this.original.DefaultOn;

        Controls.AddRange([
            label("Name:", 15), this.name,
            label("Program (.exe):", 44), this.path, this.browse,
            label("Arguments:", 73), this.args, hint,
            label("Mode:", 120), this.preLaunch, this.parallel,
            this.killOnQuit, this.defaultOn, save, cancel,
        ]);
        AcceptButton = save;
        CancelButton = cancel;

        Text = isNew ? "Add companion app" : "Edit companion app";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 257);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>The edited app (same id as <paramref name="app"/>), or null if cancelled. <paramref name="app"/> pre-fills the fields.</summary>
    public static CompanionApp? Ask(IWin32Window owner, CompanionApp? app, bool isNew)
    {
        using var dialog = new EditCompanionApp(app, isNew);
        FormZoom.ZoomDialog(dialog, (owner as MainForm)?.Zoom ?? 1.0);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Result() : null;
    }

    /// <summary>The exe's file description, else its file name without extension.</summary>
    public static string DefaultName(string exePath)
    {
        try
        {
            string? description = FileVersionInfo.GetVersionInfo(exePath).FileDescription?.Trim();
            if (!string.IsNullOrEmpty(description))
            {
                return description;
            }
        }
        catch (FileNotFoundException)
        {
            // Fall back to the file name.
        }

        return Path.GetFileNameWithoutExtension(exePath);
    }

    private CompanionApp Result() => this.original with
    {
        Name = this.name.Text.Trim(),
        Path = this.path.Text.Trim(),
        Args = this.args.Text.Trim(),
        Mode = this.preLaunch.Checked ? CompanionApp.PreLaunchMode : CompanionApp.ParallelMode,
        KillOnQuit = this.killOnQuit.Checked,
        DefaultOn = this.defaultOn.Checked,
    };

    private static Label label(string text, int y) => new() { Text = text, Location = new Point(12, y), AutoSize = true };

    private void browse_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "Programs (*.exe)|*.exe", Title = "Choose the companion app" };
        string current = this.path.Text.Trim();
        if (current.Length > 0 && Directory.Exists(Path.GetDirectoryName(current)))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(current);
        }

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        this.path.Text = dialog.FileName;
        if (this.name.Text.Trim().Length == 0)
        {
            this.name.Text = DefaultName(dialog.FileName);
        }
    }

    private void save_Click(object? sender, EventArgs e)
    {
        string exe = this.path.Text.Trim();
        string? problem =
            this.name.Text.Trim().Length == 0 ? "Enter a name."
            : !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "Choose a program (.exe). Shortcuts and scripts aren't supported."
            : !File.Exists(exe) ? "The program doesn't exist: " + exe
            : null;
        if (problem != null)
        {
            MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult = DialogResult.OK;
    }
}
