namespace ed_min_launcher_gui;

/// <summary>
/// The control viewer (v0.12): a bindings set's controls (or the game's current ones) as the in-game tabs, sections and
/// controls, with each control's bindings, a search box and "Hide unbound". Read-only: it never writes a file. Built in
/// code with a docked layout, so it resizes; modeless, so it can stay open next to the launcher.
/// </summary>
internal sealed class ControlViewer : Form
{
    private const string Title = "Devices";

    private IReadOnlyList<TabNode> tabs;
    private readonly TextBox search = new() { Dock = DockStyle.Fill, TabIndex = 0 };
    private readonly CheckBox hideUnbound = new() { Text = "Hide unbound", AutoSize = true, Dock = DockStyle.Right, TabIndex = 1 };
    // ShowNodeToolTips here, not later: setting it recreates the tree's window, which closes every open node.
    private readonly TreeView tree = new() { Dock = DockStyle.Fill, HideSelection = false, ShowNodeToolTips = true, TabIndex = 2 };
    private readonly Label status = new() { Dock = DockStyle.Bottom, AutoEllipsis = true, Height = 20, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Button upload = new() { Text = "Upload to EDRefCard...", AutoSize = true, Dock = DockStyle.Right, TabIndex = 4 };
    private readonly Button devices = new() { Text = "Devices...", AutoSize = true, Dock = DockStyle.Right, TabIndex = 3 };
    private readonly CheckBox test = new() { Text = "Filter by button", Appearance = Appearance.Button, AutoSize = true, Dock = DockStyle.Right, TabIndex = 1 };
    private readonly Func<IControllerSource>? controllers;

    /// <summary>The device names the tree uses, for the device test's labels and matching.</summary>
    private DeviceNames names;

    /// <summary>Stops the device test's polling; null while it's off.</summary>
    private CancellationTokenSource? testing;

    /// <summary>The device test's last input, or null (none yet, or the test is off).</summary>
    private ControllerInput? testInput;

    /// <summary>The search text from before the device test, put back when it stops.</summary>
    private string searchBeforeTest = "";
    private readonly string source;

    /// <summary>Why <c>controls.json</c> couldn't be used fully, shown in the status line; or null.</summary>
    private readonly string? tableProblem;

    /// <summary>
    /// The control (game name) to select when the tree is first filled (v0.12.3, from the Bindings page's primary list);
    /// cleared by the first fill, so a later search doesn't jump back to it.
    /// </summary>
    private string? focusControl;

    /// <param name="upload">What "Upload to EDRefCard" does; null hides the button (previews).</param>
    /// <param name="devices">What "Devices" does (v0.12.1); null hides the button.</param>
    /// <param name="names">The device names the tree was built with (v0.12.1, the device test); null: none.</param>
    /// <param name="controllers">Makes the controller reader for the device test (v0.12.1); null hides its button.</param>
    internal ControlViewer(string title, string source, IReadOnlyList<TabNode> tabs, string? tableProblem, Func<Control, Task>? upload = null,
        Func<ControlViewer, Task>? devices = null, DeviceNames? names = null, Func<IControllerSource>? controllers = null)
    {
        this.tabs = tabs;
        this.source = source;
        this.names = names ?? DeviceNames.None;
        this.controllers = controllers;

        SuspendLayout();
        var searchLabel = new Label { Text = "Search:", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 4, 0) };
        var top = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(8, 4, 8, 0) };
        top.Controls.AddRange([this.search, this.hideUnbound, searchLabel]);
        if (controllers != null)
        {
            // Between the search box and "Hide unbound": docking goes from the last child to the first, so these sit
            // just before "Hide unbound" in the list (a spacer, then the toggle inside it).
            var gap = new Panel { Dock = DockStyle.Right, Width = 6 };
            top.Controls.Add(gap);
            top.Controls.SetChildIndex(gap, top.Controls.GetChildIndex(this.hideUnbound));
            top.Controls.Add(this.test);
            top.Controls.SetChildIndex(this.test, top.Controls.GetChildIndex(gap));
            var innerGap = new Panel { Dock = DockStyle.Right, Width = 6 };
            top.Controls.Add(innerGap);
            top.Controls.SetChildIndex(innerGap, top.Controls.GetChildIndex(this.test));
            this.test.CheckedChanged += (_, _) => testChanged();
        }

        // Right of "Hide unbound": docked controls added later sit further out.
        if (devices != null)
        {
            addButton(top, this.devices, () => devices(this));
        }

        if (upload != null)
        {
            addButton(top, this.upload, () => upload(this));
        }

        this.status.Padding = new Padding(8, 0, 8, 0);
        if (tableProblem != null)
        {
            this.status.ForeColor = SystemColors.GrayText;
        }

        var treeHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 4) };
        treeHolder.Controls.Add(this.tree);
        Controls.AddRange([treeHolder, this.status, top]);

        this.search.TextChanged += (_, _) => fill();
        this.hideUnbound.CheckedChanged += (_, _) => fill();
        this.tree.KeyDown += tree_KeyDown;
        // Mouse buttons and the wheel count while filtering by button, when used over the list.
        this.tree.MouseDown += (_, e) =>
        {
            if (this.test.Checked && KeyboardMouse.MouseButton(e.Button) is string button)
            {
                show([new ControllerInput("Mouse", button)]);
            }
        };
        this.tree.MouseWheel += (_, e) =>
        {
            if (this.test.Checked && e.Delta != 0)
            {
                show([KeyboardMouse.Wheel(e.Delta)]);
            }
        };
        this.search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && this.tree.Nodes.Count > 0)
            {
                this.tree.Focus();
                this.tree.SelectedNode ??= this.tree.Nodes[0];
                e.Handled = true;
            }
        };

        Text = "Controls: " + title;
        ShowIcon = false;
        ShowInTaskbar = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(680, 600);
        MinimumSize = new Size(360, 300);
        ResumeLayout(false);
        PerformLayout();

        this.tableProblem = tableProblem;
        KeyPreview = true;
    }

    /// <summary>
    /// While filtering by button, every key goes to the filter (none moves the focus or the tree), and Escape stops it.
    /// ProcessCmdKey sees each key first, Tab and the arrows included.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!this.test.Checked)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Escape)
        {
            this.test.Checked = false;
        }
        else if (KeyboardMouse.Key(key, rightHeld(key)) is string name)
        {
            show([new ControllerInput("Keyboard", name)]);
        }

        return true;
    }

    /// <summary>Whether the right-hand Shift, Ctrl or Alt is down: Windows reports both as one key.</summary>
    private static bool rightHeld(Keys key)
    {
        int vk = key switch
        {
            Keys.ShiftKey => 0xA1,
            Keys.ControlKey => 0xA3,
            Keys.Menu => 0xA5,
            _ => 0,
        };
        return vk != 0 && (GetKeyState(vk) & 0x8000) != 0;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);

    /// <summary>Closing stops the device test's polling.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        this.testing?.Cancel();
        base.OnFormClosed(e);
    }

    /// <summary>Shows every binding again with <paramref name="names"/> (v0.12.1: after a device was renamed).</summary>
    internal void Relabel(DeviceNames names)
    {
        this.names = names;
        this.tabs = ControlTree.Relabel(this.tabs, names);
        fill();
    }

    /// <summary>The tree as built, for the Devices dialog.</summary>
    internal IReadOnlyList<TabNode> Tabs => this.tabs;

    /// <summary>A button at the right of the top row that is disabled while its action runs.</summary>
    private void addButton(Panel top, Button button, Func<Task> action)
    {
        top.Height = 30;
        top.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
        top.Controls.Add(button);
        button.Click += async (_, _) =>
        {
            button.Enabled = false;
            try
            {
                await action();
            }
            finally
            {
                if (!IsDisposed)
                {
                    button.Enabled = true;
                }
            }
        };
    }

    /// <summary>Filled once the window shows and the tree has its handle: nodes expanded before that show closed.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        fill();
    }

    /// <summary>
    /// Builds the tree for <paramref name="bindingsFolder"/> off the UI thread, then shows the viewer next to
    /// <paramref name="owner"/>. Never throws: what can't be read shows in the viewer.
    /// </summary>
    /// <param name="store">The game folder (built-in presets, device names) and the user's device names, which "Devices" saves.</param>
    /// <param name="title">"Set HOTAS", "game's current bindings".</param>
    /// <param name="description">The description an EDRefCard upload starts with.</param>
    /// <param name="log">The console, for the upload.</param>
    /// <param name="focus">A control (game name) to select and scroll to (v0.12.3); null: none.</param>
    public static async Task ShowFor(Control owner, AppStore store, string title, string bindingsFolder, string description, Action<string> log, string? focus = null)
    {
        ControlNames names = ControlNames.Real;
        string? gameDir = store.Config.GameDir;
        NameMap yours = store.Config.DeviceNames;
        (IReadOnlyList<TabNode> tabs, DeviceNames baseNames) = await Task.Run(() => LoadTree(names, gameDir, yours, bindingsFolder));

        if (owner.IsDisposed || owner.FindForm() is not Form form || form.IsDisposed)
        {
            return;
        }

        var viewer = new ControlViewer(title, bindingsFolder, tabs, names.Problem,
            near => EdRefCardUpload.RunAsync(near, title, bindingsFolder, gameDir, description, log),
            v => renameDevicesAsync(v, store, baseNames, log, new WinMmXInputSource()), baseNames.With(yours), () => new WinMmXInputSource());
        double zoom = (form as MainForm)?.Zoom ?? 1.0;
        if (Math.Abs(zoom - 1.0) > 0.001)
        {
            // Docked controls follow the font (AutoScaleMode.Font); the window grows with it.
            viewer.Font = new Font(viewer.Font.FontFamily, (float)(viewer.Font.Size * zoom), viewer.Font.Style);
        }

        viewer.focusControl = focus;
        viewer.Show(form);
    }

    /// <summary>
    /// The tree for <paramref name="bindingsFolder"/> as the viewer shows it, and the device names without the user's
    /// (<paramref name="yours"/> is applied to the tree only). Reads the game folder, the bindings and Windows' device
    /// names (the registry): call it off the UI thread. Also the Bindings page's primary list (v0.12.3).
    /// </summary>
    internal static (IReadOnlyList<TabNode> Tabs, DeviceNames BaseNames) LoadTree(ControlNames names, string? gameDir, NameMap yours, string bindingsFolder)
    {
        string? schemes = PresetFiles.ControlSchemesFor(gameDir);
        DeviceNames found = DeviceNames.Load(schemes, bindingsFolder).With(NameMap.Empty, WindowsDeviceNames.Real, DeviceTable.Real);
        return (ControlTree.Build(names, bindingsFolder, schemes, found.With(yours)), found);
    }

    /// <summary>
    /// "Devices" (v0.12.1): the dialog for the devices the shown bindings use and the connected joysticks (one read of
    /// <paramref name="controllers"/>); saves the names changed and redraws. The controllers and Windows' names (the
    /// registry) are read off the UI thread.
    /// </summary>
    private static async Task renameDevicesAsync(ControlViewer viewer, AppStore store, DeviceNames baseNames, Action<string> log, IControllerSource controllers)
    {
        IReadOnlyList<string> used = ControlTree.Devices(viewer.Tabs);
        NameMap yours = store.Config.DeviceNames;
        List<DeviceEntry> entries = await Task.Run(() => DeviceEntries(used, controllers.Poll(), baseNames, yours));
        if (viewer.IsDisposed || DeviceNamesDialog.Ask(viewer, entries, !store.ReadOnly) is not IReadOnlyDictionary<string, string> changed)
        {
            return;
        }

        bool saved = Ui.TrySave(viewer, Title, () => store.UpdateConfig(c => c with
        {
            DeviceNames = changed.Aggregate(c.DeviceNames, (map, e) => map.With(e.Key, e.Value)),
        }), log: log);
        if (saved && !viewer.IsDisposed)
        {
            viewer.Relabel(baseNames.With(store.Config.DeviceNames));
        }
    }

    /// <summary>
    /// The device test (v0.12.1) on or off. On: the search box shows what to do, the reader is polled about every 50 ms
    /// off the UI thread, and each new input filters the tree. Off: polling stops and the search comes back.
    /// </summary>
    private void testChanged()
    {
        this.testing?.Cancel();
        this.testing = null;
        this.testInput = null;
        if (this.test.Checked && this.controllers != null)
        {
            this.searchBeforeTest = this.search.Text;
            this.search.Enabled = false;
            this.hideUnbound.Enabled = false;
            this.search.Text = "Waiting for a key, button or axis...";
            var cts = new CancellationTokenSource();
            this.testing = cts;
            _ = pollAsync(this.controllers(), cts);
        }
        else
        {
            this.search.Enabled = true;
            this.hideUnbound.Enabled = true;
            this.search.Text = this.searchBeforeTest;
        }

        fill();
    }

    private async Task pollAsync(IControllerSource source, CancellationTokenSource cts)
    {
        var watcher = new InputWatcher();
        try
        {
            while (!cts.IsCancellationRequested)
            {
                DeviceNames names = this.names;
                IReadOnlyList<ControllerState> states = await Task.Run(() =>
                {
                    IReadOnlyList<ControllerState> read = source.Poll();
                    foreach (ControllerState state in read.Where(s => !s.IsPad))
                    {
                        names.Lookup(state.Id);   // Windows' name from the registry, cached here rather than on the UI thread
                    }

                    return read;
                }, cts.Token);
                if (cts.IsCancellationRequested || IsDisposed)
                {
                    return;
                }

                IReadOnlyList<ControllerInput> inputs = watcher.Next(states);
                if (inputs.Count > 0)
                {
                    show(inputs);
                }

                await Task.Delay(50, cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped.
        }
        catch (Exception ex)
        {
            // Never silently: the test stops, says why, and the toggle comes back up.
            if (this.testing == cts)
            {
                this.testing = null;
            }

            if (!IsDisposed)
            {
                this.test.Checked = false;
                this.status.Text = "Filter by button stopped: " + ex.Message;
            }
        }
        finally
        {
            if (this.testing == cts)
            {
                this.testing = null;
            }

            cts.Dispose();
        }
    }

    /// <summary>
    /// The Devices dialog's list: the devices <paramref name="used"/> by the bindings, then connected joysticks they don't
    /// use; a used device is connected when a connected one has its id or game name. Pads (read through XInput, or a
    /// WinMM device the game calls GamePad) aren't listed (their keys show as "Gamepad").
    /// </summary>
    internal static List<DeviceEntry> DeviceEntries(IReadOnlyList<string> used, IReadOnlyList<ControllerState> connected, DeviceNames baseNames, NameMap yours)
    {
        // A pad also shows up through WinMM under an id the game calls GamePad: its keys show as "Gamepad", so it isn't listed.
        List<string> sticks = [.. connected.Where(c => !c.IsPad && baseNames.GameName(c.Id) != "GamePad").Select(c => c.Id).Distinct(StringComparer.OrdinalIgnoreCase)];
        bool same(string a, string b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase)
            || (baseNames.GameName(a) is string game && string.Equals(game, baseNames.GameName(b), StringComparison.OrdinalIgnoreCase));
        DeviceEntry entry(string device, bool isConnected)
        {
            (string name, DeviceNameSource source) = baseNames.Lookup(device);
            return new DeviceEntry(device, name, source, isConnected, yours.GetValueOrDefault(device));
        }

        return [.. used.Select(d => entry(d, sticks.Any(s => same(s, d)))), .. sticks.Where(s => !used.Any(d => same(s, d))).Select(s => entry(s, true))];
    }

    /// <summary>Filters the tree by one of <paramref name="inputs"/> (filtering by button): one some control uses, else a pad's own (a pad shows up twice, through XInput and WinMM), else the first.</summary>
    private void show(IReadOnlyList<ControllerInput> inputs)
    {
        this.testInput = inputs.FirstOrDefault(i => ControlTree.FilterByInput(this.tabs, i, this.names).Count > 0)
            ?? inputs.FirstOrDefault(i => i.Device.StartsWith(ControllerStates.PadPrefix, StringComparison.Ordinal)) ?? inputs[0];
        this.search.Text = this.testInput.Describe(this.names);
        fill();
    }

    private void fill()
    {
        bool deviceTest = this.test.Checked;
        IReadOnlyList<TabNode> shown =
            !deviceTest ? ControlTree.Filter(this.tabs, this.search.Text, this.hideUnbound.Checked)
            : this.testInput == null ? this.tabs
            : ControlTree.FilterByInput(this.tabs, this.testInput, this.names);
        bool searching = deviceTest ? this.testInput != null : this.search.Text.Trim().Length > 0;
        int count = 0;
        var expand = new List<TreeNode>();
        TreeNode? focusNode = null;

        this.tree.BeginUpdate();
        try
        {
            this.tree.Nodes.Clear();
            foreach (TabNode tab in shown)
            {
                TreeNode tabNode = this.tree.Nodes.Add(tab.Title);
                if (tab.Problem != null)
                {
                    tabNode.Nodes.Add(new TreeNode(tab.Problem) { ForeColor = SystemColors.GrayText });
                }

                foreach (SectionNode section in tab.Sections)
                {
                    TreeNode sectionNode = tabNode.Nodes.Add(section.Name);
                    foreach (ControlRow row in section.Controls)
                    {
                        count++;
                        var node = new TreeNode(row.Text)
                        {
                            ToolTipText = row.RawName,
                            ForeColor = row.IsBound ? SystemColors.WindowText : SystemColors.GrayText,
                        };
                        sectionNode.Nodes.Add(node);
                        if (focusNode == null && this.focusControl != null && string.Equals(row.RawName, this.focusControl, StringComparison.Ordinal))
                        {
                            focusNode = node;
                        }
                    }

                    if (searching)
                    {
                        expand.Add(sectionNode);
                    }
                }

                expand.Add(tabNode);
            }
        }
        finally
        {
            this.tree.EndUpdate();
        }

        foreach (TreeNode node in expand)
        {
            node.Expand();
        }

        if (this.tree.Nodes.Count > 0)
        {
            this.tree.Nodes[0].EnsureVisible();
        }

        // Opened at a control (v0.12.3): opens its tab and section, scrolls to it and selects it. Only on the first fill
        // (OnShown), found or not (a control missing from the file isn't in the tree), so a later search never jumps.
        this.focusControl = null;
        if (focusNode != null)
        {
            focusNode.EnsureVisible();
            this.tree.SelectedNode = focusNode;
            ActiveControl = this.tree;
        }

        if (deviceTest)
        {
            this.status.Text = this.testInput == null ? "Press a key, a controller button or hat, or move an axis far; click or scroll in the list for the mouse. Esc stops."
                : count == 0 ? "No control uses " + this.testInput.Describe(this.names) + "."
                : count + (count == 1 ? " control uses " : " controls use ") + this.testInput.Describe(this.names) + ".";
            return;
        }

        this.status.Text = (searching || this.hideUnbound.Checked ? count + " controls match" : count + " controls")
            + "    " + (this.tableProblem ?? this.source);
    }

    /// <summary>Ctrl+C copies the selected line; Enter or a double-click opens or closes a group (the tree's own).</summary>
    private void tree_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.C && this.tree.SelectedNode is TreeNode node)
        {
            try
            {
                Clipboard.SetText(node.Text);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                // The clipboard is busy: nothing copied.
            }

            e.Handled = true;
        }
    }
}
