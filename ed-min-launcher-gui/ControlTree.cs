namespace ed_min_launcher_gui;

/// <summary>
/// One control as the viewer shows it (v0.12): readable name, game name, and its bindings in plain words. v0.12.1 keeps
/// the control itself (<paramref name="Control"/>), so the words can be redone with other device names and the device
/// test can match inputs.
/// </summary>
internal sealed record ControlRow(string Name, string RawName, IReadOnlyList<string> Bindings, BoundControl? Control = null)
{
    public bool IsBound => Bindings.Count > 0;

    /// <summary>Every input of the control's bindings: axis, primary and secondary keys and their modifiers.</summary>
    public IEnumerable<InputKey> Inputs =>
        Control == null ? []
        : new[] { Control.Axis?.Input }.OfType<InputKey>()
            .Concat(new[] { Control.Primary, Control.Secondary }.OfType<Binding>().SelectMany(b => b.Modifiers.Append(b.Input)));

    /// <summary>"Yaw left: Keyboard: A | Gamepad: LB", or "Yaw left: not bound".</summary>
    public string Text => Name + ": " + (IsBound ? string.Join(" | ", Bindings) : "not bound");
}

/// <summary>A section of a tab with its controls, in the file's order (v0.12).</summary>
internal sealed record SectionNode(string Name, IReadOnlyList<ControlRow> Controls);

/// <summary>
/// A tab (v0.12): its name, the preset it uses (and whether that's built in), or why it shows nothing, and its sections.
/// </summary>
internal sealed record TabNode(string Name, string? Preset, bool BuiltIn, string? Problem, IReadOnlyList<SectionNode> Sections)
{
    /// <summary>"Ship controls (Custom)", "On foot controls (ConsoleX360, built-in)", or the name alone.</summary>
    public string Title => Preset == null ? Name : Name + " (" + Preset + (BuiltIn ? ", built-in" : "") + ")";
}

/// <summary>
/// The viewer's tree (v0.12): the in-game tabs from <see cref="ControlNames"/>, each with the controls of the preset its
/// <c>StartPreset</c> line names, sorted into sections in the file's order. Controls the table doesn't know go to an
/// "Other" tab at the end, from the first custom preset (else the first preset found). Reads files only.
/// </summary>
internal static class ControlTree
{
    public const string OtherName = "Other";

    /// <summary>
    /// Builds the tree for the bindings in <paramref name="bindingsFolder"/>, with built-in presets from
    /// <paramref name="controlSchemesFolder"/> (null when the game folder isn't known). The result starts with one node
    /// per <see cref="ControlNames.Tabs"/> entry, in that order (<see cref="PrimaryBindings"/> relies on it), then
    /// "Other" if there are unknown controls.
    /// </summary>
    public static IReadOnlyList<TabNode> Build(ControlNames names, string bindingsFolder, string? controlSchemesFolder, DeviceNames devices)
    {
        if (!StartPreset.TryLoad(bindingsFolder, out IReadOnlyList<string?> presets, out string? startProblem))
        {
            return [.. names.Tabs.Select(t => new TabNode(t.Name, null, false, startProblem, []))];
        }

        var loaded = new Dictionary<string, (PresetFile? File, BindsFile? Binds, string? Problem)>(StringComparer.OrdinalIgnoreCase);

        (PresetFile? File, BindsFile? Binds, string? Problem) open(string preset)
        {
            if (loaded.TryGetValue(preset, out var hit))
            {
                return hit;
            }

            PresetFile? file = PresetFiles.Find(preset, bindingsFolder, controlSchemesFolder);
            (PresetFile?, BindsFile?, string?) result;
            if (file == null)
            {
                result = (null, null, "Preset " + preset + " wasn't found" + (controlSchemesFolder == null ? " (the game folder isn't set, so built-in presets can't be read)." : "."));
            }
            else
            {
                try
                {
                    result = (file, BindsFile.Load(file.Path), null);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    result = (file, null, Path.GetFileName(file.Path) + " couldn't be read: " + ex.Message);
                }
            }

            loaded[preset] = result;
            return result;
        }

        var tabs = new List<TabNode>();
        foreach (ControlTab tab in names.Tabs)
        {
            string? preset = presets[tab.Preset];
            if (preset == null)
            {
                tabs.Add(new TabNode(tab.Name, null, false, "No preset is set for this tab (the game writes StartPreset.4.start when its controls are saved).", []));
                continue;
            }

            (PresetFile? file, BindsFile? binds, string? problem) = open(preset);
            if (binds == null)
            {
                tabs.Add(new TabNode(tab.Name, preset, file?.BuiltIn ?? false, problem, []));
                continue;
            }

            var bySection = tab.Sections.ToDictionary(s => s.Id, _ => new List<ControlRow>(), StringComparer.Ordinal);
            foreach (BoundControl control in binds.Controls)
            {
                if (names.For(control.Name) is ControlInfo info && bySection.TryGetValue(info.Section, out List<ControlRow>? rows))
                {
                    rows.Add(row(control, info.Name, devices));
                }
            }

            List<SectionNode> sections = [.. tab.Sections.Where(s => bySection[s.Id].Count > 0).Select(s => new SectionNode(s.Name, bySection[s.Id]))];
            tabs.Add(new TabNode(tab.Name, preset, file!.BuiltIn, sections.Count == 0 ? "This preset has none of this tab's controls." : null, sections));
        }

        // Unknown controls, once: from the first custom preset the game uses, else the first one found.
        var found = presets.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Select(p => (Preset: p, Result: open(p)))
            .Where(r => r.Result.Binds != null).ToList();
        var source = found.FirstOrDefault(r => !r.Result.File!.BuiltIn);
        if (source.Preset == null && found.Count > 0)
        {
            source = found[0];
        }

        if (source.Preset != null)
        {
            List<ControlRow> unknown = [.. source.Result.Binds!.Controls.Where(c => names.For(c.Name) == null).Select(c => row(c, BindingText.Words(c.Name), devices))];
            if (unknown.Count > 0)
            {
                tabs.Add(new TabNode(OtherName, source.Preset, source.Result.File!.BuiltIn, null, [new SectionNode("Not in Cobra Launcher's list", unknown)]));
            }
        }

        return tabs;
    }

    /// <summary>
    /// The tree with only the controls where every word of <paramref name="text"/> starts a word of the name, the game
    /// name or the bindings (case-insensitive: "shift x" finds "Left Shift + X", "yawleft" finds <c>YawLeftButton</c>),
    /// and only bound ones when <paramref name="hideUnbound"/>. Empty sections drop out; a tab
    /// stays only if it has matches, or shows a problem and nothing is searched for.
    /// </summary>
    public static IReadOnlyList<TabNode> Filter(IReadOnlyList<TabNode> tabs, string text, bool hideUnbound)
    {
        string[] words = splitWords(text);
        bool matches(ControlRow row)
        {
            if (hideUnbound && !row.IsBound)
            {
                return false;
            }

            string[] haystack = splitWords(row.Name + " " + row.RawName + " " + string.Join(" ", row.Bindings));
            return words.All(w => haystack.Any(h => h.StartsWith(w, StringComparison.OrdinalIgnoreCase)));
        }

        var result = new List<TabNode>();
        foreach (TabNode tab in tabs)
        {
            List<SectionNode> sections = [.. tab.Sections
                .Select(s => s with { Controls = [.. s.Controls.Where(matches)] })
                .Where(s => s.Controls.Count > 0)];
            if (sections.Count > 0 || (tab.Problem != null && words.Length == 0))
            {
                result.Add(tab with { Sections = sections });
            }
        }

        return result;
    }

    /// <summary>
    /// The tree with only the controls that use <paramref name="input"/> (v0.12.1, the device test): as an axis, a key or
    /// a modifier, or a button on the half of the axis that moved. A device matches by its id or the game's name for it
    /// (<paramref name="devices"/>); a gamepad key matches on any device. Tabs and sections without matches drop out.
    /// </summary>
    public static IReadOnlyList<TabNode> FilterByInput(IReadOnlyList<TabNode> tabs, ControllerInput input, DeviceNames devices)
    {
        bool pad = input.Key.StartsWith("GamePad_", StringComparison.Ordinal);
        string? game = devices.GameName(input.Device);
        bool sameDevice(string device) =>
            pad || string.Equals(device, input.Device, StringComparison.OrdinalIgnoreCase)
            || (game != null && string.Equals(devices.GameName(device), game, StringComparison.OrdinalIgnoreCase));
        bool uses(ControlRow row) => row.Inputs.Any(i =>
            (string.Equals(i.Key, input.Key, StringComparison.OrdinalIgnoreCase) || (input.HalfKey != null && string.Equals(i.Key, input.HalfKey, StringComparison.OrdinalIgnoreCase)))
            && sameDevice(i.Device));

        var result = new List<TabNode>();
        foreach (TabNode tab in tabs)
        {
            List<SectionNode> sections = [.. tab.Sections
                .Select(s => s with { Controls = [.. s.Controls.Where(uses)] })
                .Where(s => s.Controls.Count > 0)];
            if (sections.Count > 0)
            {
                result.Add(tab with { Sections = sections });
            }
        }

        return result;
    }

    /// <summary>The tree with every binding described again with <paramref name="devices"/> (v0.12.1: after a device is renamed).</summary>
    public static IReadOnlyList<TabNode> Relabel(IReadOnlyList<TabNode> tabs, DeviceNames devices) =>
        [.. tabs.Select(t => t with
        {
            Sections = [.. t.Sections.Select(s => s with { Controls = [.. s.Controls.Select(r => r.Control == null ? r : row(r.Control, r.Name, devices))] })],
        })];

    /// <summary>
    /// The controller devices the tree's bindings use, as the files write them (v0.12.1), sorted: not the keyboard or
    /// mouse, and not a device only used with gamepad keys (those show as "Gamepad").
    /// </summary>
    public static IReadOnlyList<string> Devices(IReadOnlyList<TabNode> tabs) =>
        [.. tabs.SelectMany(t => t.Sections).SelectMany(s => s.Controls).SelectMany(r => r.Inputs)
            .Where(i => i.Device is not ("Keyboard" or "Mouse") && !i.Key.StartsWith("GamePad_", StringComparison.Ordinal))
            .Select(i => i.Device).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    private static string[] splitWords(string text) =>
        text.Split([.. text.Where(c => !char.IsLetterOrDigit(c)).Distinct()], StringSplitOptions.RemoveEmptyEntries);

    private static ControlRow row(BoundControl control, string name, DeviceNames devices)
    {
        var bindings = new List<string>();
        if (control.Axis != null)
        {
            bindings.Add(BindingText.Describe(control.Axis, devices));
        }

        if (control.Primary != null)
        {
            bindings.Add(BindingText.Describe(control.Primary, devices));
        }

        if (control.Secondary != null)
        {
            bindings.Add(BindingText.Describe(control.Secondary, devices));
        }

        return new ControlRow(name, control.Name, bindings, control);
    }
}
