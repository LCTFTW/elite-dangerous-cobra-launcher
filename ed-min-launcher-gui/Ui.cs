using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ed_min_launcher_gui;

/// <summary>Small UI helpers shared by the forms and tab pages (v0.8: one copy instead of one per class).</summary>
internal static class Ui
{
    /// <summary>The window <paramref name="near"/> is on, or the control itself once it has left the window (while closing), so a message box never gets null.</summary>
    public static IWin32Window OwnerOf(Control near) => (IWin32Window?)near.FindForm() ?? near;

    public static void Info(Control near, string text, string title) =>
        MessageBox.Show(OwnerOf(near), text, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Warn(Control near, string text, string title) =>
        MessageBox.Show(OwnerOf(near), text, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>A Yes/No question with No as the default. True for Yes.</summary>
    public static bool Confirm(Control near, string text, string title) =>
        MessageBox.Show(OwnerOf(near), text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            == DialogResult.Yes;

    /// <summary>
    /// Runs a store change. If saving fails (file locked, no access, disk full), the store keeps its old state:
    /// <paramref name="log"/> the message, show it (unless <paramref name="near"/> is gone), run <paramref name="revert"/>
    /// so the controls show the stored values again, and return false.
    /// </summary>
    public static bool TrySave(Control near, string title, Action change, Action? revert = null, Action<string>? log = null)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log?.Invoke(ex.Message);
            if (!near.IsDisposed)
            {
                Warn(near, ex.Message, title);
                revert?.Invoke();
            }

            return false;
        }
    }

    /// <summary>
    /// Keeps a dropdown dark on a tab control's first page (v0.14). WinForms gives it the dark theme, but the tab control
    /// takes that away again from every dropdown that exists when it's created, so it's set once more after that. Only call
    /// this in dark mode.
    /// </summary>
    public static void KeepDark(ComboBox box)
    {
        box.HandleCreated += (_, _) => later();
        if (box.IsHandleCreated)
        {
            later();
        }

        void later() => box.BeginInvoke(() =>
        {
            if (box.IsHandleCreated)
            {
                _ = SetWindowTheme(box.Handle, "DarkMode_CFD", null);
            }
        });
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? app, string? idList);

    public static Button NewButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, UseVisualStyleBackColor = true };
        button.Click += click;
        return button;
    }

    /// <summary>Opens <paramref name="folder"/> in Explorer, or says why it couldn't.</summary>
    public static void OpenInExplorer(Control near, string folder)
    {
        var psi = new ProcessStartInfo("explorer.exe");
        psi.ArgumentList.Add(folder);
        try
        {
            using Process? explorer = Process.Start(psi);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Warn(near, "Couldn't open " + folder + ": " + ex.Message, "Open folder");
        }
    }
}
