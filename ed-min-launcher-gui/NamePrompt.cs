namespace ed_min_launcher_gui;

/// <summary>A small "enter a name" dialog. OK stays open with a message while <c>check</c> returns a problem.</summary>
internal sealed class NamePrompt : Form
{
    private readonly TextBox textBox = new() { Location = new Point(12, 32), Size = new Size(360, 20), TabIndex = 0 };
    private readonly Func<string, string?> check;

    private NamePrompt(string title, string label, string initial, Func<string, string?> check)
    {
        this.check = check;

        // The dialog pattern for forms built in code (docs/gotchas.md): like InitializeComponent, the controls go in
        // while layout is suspended, and the autoscale settings come after them, so display scaling scales them all.
        SuspendLayout();
        var prompt = new Label { Text = label, Location = new Point(12, 12), AutoSize = true };
        var ok = new Button { Text = "OK", Location = new Point(216, 62), Size = new Size(75, 23), TabIndex = 1 };
        var cancel = new Button { Text = "Cancel", Location = new Point(297, 62), Size = new Size(75, 23), TabIndex = 2, DialogResult = DialogResult.Cancel };
        ok.Click += ok_Click;
        this.textBox.Text = initial;
        Controls.AddRange([prompt, this.textBox, ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(384, 96);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>The entered name (trimmed), or null if cancelled.</summary>
    public static string? Ask(IWin32Window owner, string title, string label, string initial, Func<string, string?> check)
    {
        using var dialog = new NamePrompt(title, label, initial, check);
        FormZoom.ZoomDialog(dialog, (owner as MainForm)?.Zoom ?? 1.0);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.textBox.Text.Trim() : null;
    }

    private void ok_Click(object? sender, EventArgs e)
    {
        string? problem = this.check(this.textBox.Text);
        if (problem != null)
        {
            MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.textBox.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
    }
}
