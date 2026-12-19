using System.Diagnostics;

namespace ed_min_launcher_gui;

/// <summary>
/// "Upload to EDRefCard" (v0.12): asks which preset file to send, a description and whether to list the card, then
/// uploads it with <see cref="EdRefCard"/> and opens the card. Used by the Bindings tab and the control viewer.
/// </summary>
internal sealed class EdRefCardUpload : Form
{
    private const string Title = "Upload to EDRefCard";

    private readonly ComboBox file = new() { Location = new Point(90, 12), Size = new Size(378, 21), DropDownStyle = ComboBoxStyle.DropDownList, TabIndex = 0 };
    private readonly TextBox description = new() { Location = new Point(90, 41), Size = new Size(378, 20), MaxLength = EdRefCard.MaxDescription, TabIndex = 1 };
    private readonly CheckBox listed = new() { Location = new Point(90, 68), Size = new Size(378, 20), Text = "List it in EDRefCard's public catalogue", TabIndex = 2 };

    private EdRefCardUpload(IReadOnlyList<PresetFile> files, string defaultDescription)
    {
        // The dialog pattern for forms built in code (docs/gotchas.md), like AddDetectedApps.
        SuspendLayout();
        var fileLabel = new Label { Text = "File:", Location = new Point(12, 15), Size = new Size(72, 13) };
        var descriptionLabel = new Label { Text = "Description:", Location = new Point(12, 44), Size = new Size(72, 13) };
        var note = new Label
        {
            Text = "EDRefCard makes a card of the file's bindings and gives it a link. Anyone with the link can see the card, "
                + "listed or not, and EDRefCard keeps the file (its privacy page). Up to 30 uploads an hour.",
            Location = new Point(12, 94),
            Size = new Size(456, 42),
        };
        foreach (PresetFile preset in files)
        {
            this.file.Items.Add(new Item(preset));
        }

        this.file.SelectedIndex = 0;
        this.description.Text = defaultDescription.Length > EdRefCard.MaxDescription ? defaultDescription[..EdRefCard.MaxDescription] : defaultDescription;
        var upload = new Button { Text = "Upload", Location = new Point(312, 142), Size = new Size(75, 23), TabIndex = 3, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Location = new Point(393, 142), Size = new Size(75, 23), TabIndex = 4, DialogResult = DialogResult.Cancel };
        Controls.AddRange([fileLabel, this.file, descriptionLabel, this.description, this.listed, note, upload, cancel]);
        AcceptButton = upload;
        CancelButton = cancel;

        Text = Title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(480, 177);
        ResumeLayout(false);
        PerformLayout();
    }

    /// <summary>
    /// The whole flow for <paramref name="bindingsFolder"/>: the dialog, the upload (with the console told), then the card
    /// in the browser. Problems are shown as messages; nothing here throws.
    /// </summary>
    /// <param name="what">For messages: "set HOTAS", "the game's current bindings".</param>
    /// <param name="defaultDescription">The description to start with (the set's name).</param>
    public static async Task RunAsync(Control near, string what, string bindingsFolder, string? gameDir, string defaultDescription, Action<string> log)
    {
        IReadOnlyList<PresetFile> files = await Task.Run(() => PresetFiles.Used(bindingsFolder, PresetFiles.ControlSchemesFor(gameDir)));
        if (near.IsDisposed)
        {
            return;
        }

        if (files.Count == 0)
        {
            Ui.Info(near, "No bindings file was found for " + what + " (StartPreset.4.start names none that exists here or in the game folder).", Title);
            return;
        }

        string path;
        string description;
        bool listed;
        using (var dialog = new EdRefCardUpload(files, defaultDescription))
        {
            // From a control viewer, the main window is the viewer's owner.
            Form? nearForm = near.FindForm();
            FormZoom.ZoomDialog(dialog, (nearForm as MainForm ?? nearForm?.Owner as MainForm)?.Zoom ?? 1.0);
            if (dialog.ShowDialog(Ui.OwnerOf(near)) != DialogResult.OK || dialog.file.SelectedItem is not Item item)
            {
                return;
            }

            path = item.File.Path;
            description = dialog.description.Text;
            listed = dialog.listed.Checked;
        }

        log("Uploading " + Path.GetFileName(path) + " to EDRefCard" + (listed ? " (listed)" : " (unlisted)") + "...");
        Form? form = near.FindForm();
        if (form != null)
        {
            form.UseWaitCursor = true;
        }

        EdRefCardResult result;
        try
        {
            result = await EdRefCard.Real.UploadAsync(path, description, listed, CancellationToken.None);
        }
        finally
        {
            if (form != null && !form.IsDisposed)
            {
                form.UseWaitCursor = false;
            }
        }

        foreach (string note in result.Notes)
        {
            log(note);
        }

        if (result.Url is not string url)
        {
            log("EDRefCard upload failed: " + result.Error);
            if (!near.IsDisposed)
            {
                Ui.Warn(near, result.Error ?? "The upload failed.", Title);
            }

            return;
        }

        log("EDRefCard card: " + url);
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log("Couldn't open the browser: " + ex.Message + ". The card's link is above.");
        }
    }

    /// <summary>A file in the list: "Custom (Custom.4.2.binds)" or "ConsoleX360 (built-in)".</summary>
    private sealed record Item(PresetFile File)
    {
        public override string ToString()
        {
            string name = Path.GetFileName(File.Path);
            string preset = name.Split('.')[0];
            return File.BuiltIn ? preset + " (built-in)" : preset + " (" + name + ")";
        }
    }
}
