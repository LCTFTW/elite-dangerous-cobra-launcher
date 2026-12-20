namespace ed_min_launcher_gui;

/// <summary>
/// One action of the primary bindings list as the Bindings page shows it (v0.12.3): its name, what it is bound to in
/// words, whether anything is bound, and the control the viewer opens at.
/// </summary>
/// <param name="Bindings">One control: its bindings joined " | ". Several: each bound one as "name: bindings", joined
/// "; ", without the name when it is the action's own ("Throttle" for the throttle axis). Nothing bound:
/// <see cref="PrimaryBindings.NotBound"/>.</param>
/// <param name="FocusControl">The first bound control, else the first listed (a game control name).</param>
internal sealed record PrimaryRow(string Name, string Bindings, bool IsBound, string FocusControl);

/// <summary>
/// An in-game tab's primary actions (v0.12.3). <paramref name="Problem"/> is the tab's own (no preset, preset missing...);
/// then <paramref name="Rows"/> is empty.
/// </summary>
internal sealed record PrimaryGroup(string Name, string? Problem, IReadOnlyList<PrimaryRow> Rows);

/// <summary>
/// Something the primary list can show (v0.12.3): one control, or an axis paired with its buttons by a
/// <c>primary</c> entry. <paramref name="Id"/> is what <see cref="AppConfig.PrimaryControls"/> saves: the control's game
/// name, or the pair's first control.
/// </summary>
internal sealed record PrimaryAction(string Id, string Name, string TabId, string Tab, string Section, IReadOnlyList<string> Controls);

/// <summary>
/// The primary bindings list (v0.12.3): the chosen actions looked up in the viewer's tree
/// (<see cref="ControlTree.Build"/>), so a tab on a built-in preset shows that preset's bindings. An action counts as
/// bound when any of its controls is. The choices are every control of <c>controls.json</c>, pairs merged
/// (<see cref="Catalog"/>); the defaults are the <c>primary</c> entries not marked <c>"default": false</c>. No UI, no files.
/// </summary>
internal static class PrimaryBindings
{
    public const string NotBound = "not bound";

    /// <summary>
    /// Every action the list can show, in game order: tab, section, then the table's order. A <c>primary</c> entry's
    /// controls the table knows are one action, placed at the first of them, under the entry's name; the first entry
    /// that names a control wins it. An entry with no control the table knows is left out.
    /// </summary>
    public static IReadOnlyList<PrimaryAction> Catalog(ControlNames names)
    {
        var pairOf = new Dictionary<string, PrimaryEntry>(StringComparer.Ordinal);
        foreach (PrimaryEntry entry in names.Primary)
        {
            foreach (string control in entry.Controls)
            {
                pairOf.TryAdd(control, entry);
            }
        }

        var bySection = names.Order.GroupBy(c => names.For(c)!.Section, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var placed = new HashSet<PrimaryEntry>();
        var actions = new List<PrimaryAction>();
        foreach (ControlTab tab in names.Tabs)
        {
            foreach (ControlSection section in tab.Sections)
            {
                foreach (string control in bySection.GetValueOrDefault(section.Id) ?? [])
                {
                    if (!pairOf.TryGetValue(control, out PrimaryEntry? entry))
                    {
                        actions.Add(new PrimaryAction(control, names.For(control)!.Name, tab.Id, tab.Name, section.Name, [control]));
                    }
                    else if (placed.Add(entry))
                    {
                        // Only the controls this entry won and the table knows: no control is in two actions, and the
                        // id is always a known control.
                        List<string> own = [.. entry.Controls.Where(c => pairOf[c] == entry && names.For(c) != null)];
                        actions.Add(new PrimaryAction(own[0], entry.Name, tab.Id, tab.Name, section.Name, own));
                    }
                }
            }
        }

        return actions;
    }

    /// <summary>The default list: the ids of the <c>primary</c> entries without <c>"default": false</c> that <see cref="Catalog"/> has.</summary>
    public static IReadOnlyList<string> Defaults(ControlNames names)
    {
        IReadOnlyList<PrimaryAction> catalog = Catalog(names);
        return [.. names.Primary.Where(e => e.Default)
            .Select(e => catalog.FirstOrDefault(a => a.Name == e.Name && e.Controls.Contains(a.Id, StringComparer.Ordinal))?.Id)
            .OfType<string>()];
    }

    /// <summary>
    /// The groups for the chosen actions (<paramref name="selected"/> ids; null: <see cref="Defaults"/>), in tab order,
    /// rows in game order. Ids the catalog doesn't have (a control a newer table dropped) are ignored. A control the
    /// tree doesn't have counts as unbound.
    /// </summary>
    /// <param name="tabs">The tree <see cref="ControlTree.Build"/> made with <paramref name="names"/>: its first nodes are
    /// <see cref="ControlNames.Tabs"/> in order, so a tab id finds its node by position, not by its display name.</param>
    public static IReadOnlyList<PrimaryGroup> Build(ControlNames names, IReadOnlyList<TabNode> tabs, IReadOnlyList<string>? selected = null)
    {
        var chosen = new HashSet<string>(selected ?? Defaults(names), StringComparer.Ordinal);
        var groups = new List<PrimaryGroup>();
        foreach (IGrouping<string, PrimaryAction> actions in Catalog(names).Where(a => chosen.Contains(a.Id)).GroupBy(a => a.TabId, StringComparer.Ordinal))
        {
            int index = names.Tabs.ToList().FindIndex(t => t.Id == actions.Key);
            if (index < 0 || index >= tabs.Count)
            {
                continue;
            }

            TabNode node = tabs[index];
            if (node.Problem != null && node.Sections.Count == 0)
            {
                groups.Add(new PrimaryGroup(node.Name, node.Problem, []));
                continue;
            }

            var byControl = node.Sections.SelectMany(s => s.Controls)
                .GroupBy(c => c.RawName, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            groups.Add(new PrimaryGroup(node.Name, null, [.. actions.Select(a => row(a, byControl))]));
        }

        return groups;
    }

    /// <summary>
    /// The actions whose name, section, tab or game control names contain every word of <paramref name="text"/>
    /// (case-insensitive), for the Edit list window's search. Blank text: all of them.
    /// </summary>
    public static IReadOnlyList<PrimaryAction> Filter(IReadOnlyList<PrimaryAction> catalog, string text)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return [.. catalog.Where(a =>
        {
            string haystack = a.Name + " " + a.Section + " " + a.Tab + " " + string.Join(" ", a.Controls);
            return words.All(w => haystack.Contains(w, StringComparison.OrdinalIgnoreCase));
        })];
    }

    /// <summary>
    /// What to save for <paramref name="selected"/>: null when it is the default list (in any order), so a later change
    /// of the defaults reaches users who never edited it; otherwise the ids in catalog order (unknown ones kept at the end).
    /// </summary>
    public static NameList? ToSave(ControlNames names, IEnumerable<string> selected)
    {
        var chosen = new HashSet<string>(selected, StringComparer.Ordinal);
        if (chosen.SetEquals(Defaults(names)))
        {
            return null;
        }

        IReadOnlyList<PrimaryAction> catalog = Catalog(names);
        var known = new HashSet<string>(catalog.Select(a => a.Id), StringComparer.Ordinal);
        return NameList.Create([.. catalog.Where(a => chosen.Contains(a.Id)).Select(a => a.Id), .. chosen.Where(id => !known.Contains(id))]);
    }

    /// <summary>"8 of 10 primary controls bound", over the groups without a problem.</summary>
    public static string Summary(IReadOnlyList<PrimaryGroup> groups)
    {
        List<PrimaryRow> rows = [.. groups.SelectMany(g => g.Rows)];
        return rows.Count(r => r.IsBound) + " of " + rows.Count + " primary controls bound";
    }

    /// <summary>Whether any group has rows: false when every tab's bindings couldn't be read (or there are no groups).</summary>
    public static bool AnyRows(IReadOnlyList<PrimaryGroup> groups) => groups.Any(g => g.Rows.Count > 0);

    private static PrimaryRow row(PrimaryAction action, Dictionary<string, ControlRow> byControl)
    {
        List<ControlRow> bound = [.. action.Controls.Select(c => byControl.GetValueOrDefault(c)).OfType<ControlRow>().Where(c => c.IsBound)];
        if (bound.Count == 0)
        {
            return new PrimaryRow(action.Name, NotBound, false, action.Controls[0]);
        }

        string text = action.Controls.Count == 1
            ? string.Join(" | ", bound[0].Bindings)
            : string.Join("; ", bound.Select(c => (string.Equals(c.Name, action.Name, StringComparison.OrdinalIgnoreCase) ? "" : c.Name + ": ") + string.Join(" | ", c.Bindings)));
        return new PrimaryRow(action.Name, text, true, bound[0].RawName);
    }
}
