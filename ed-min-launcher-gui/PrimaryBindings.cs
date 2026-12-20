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
/// The primary bindings list (v0.12.3): <see cref="ControlNames.Primary"/> looked up in the viewer's tree
/// (<see cref="ControlTree.Build"/>), so a tab on a built-in preset shows that preset's bindings. An action counts as
/// bound when any of its controls is. No UI, no files.
/// </summary>
internal static class PrimaryBindings
{
    public const string NotBound = "not bound";

    /// <summary>
    /// The groups in the order their tab first appears in the list, rows in list order. A tab the tree doesn't have
    /// (the table had no such tab) is left out; a control the tree doesn't have counts as unbound.
    /// </summary>
    public static IReadOnlyList<PrimaryGroup> Build(ControlNames names, IReadOnlyList<TabNode> tabs)
    {
        var groups = new List<PrimaryGroup>();
        foreach (IGrouping<string, PrimaryEntry> entries in names.Primary.GroupBy(p => p.Tab, StringComparer.Ordinal))
        {
            ControlTab? tab = names.Tabs.FirstOrDefault(t => t.Id == entries.Key);
            TabNode? node = tab == null ? null : tabs.FirstOrDefault(t => t.Name == tab.Name && t.Name != ControlTree.OtherName);
            if (node == null)
            {
                continue;
            }

            if (node.Problem != null && node.Sections.Count == 0)
            {
                groups.Add(new PrimaryGroup(node.Name, node.Problem, []));
                continue;
            }

            var byControl = node.Sections.SelectMany(s => s.Controls)
                .GroupBy(c => c.RawName, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            groups.Add(new PrimaryGroup(node.Name, null, [.. entries.Select(e => row(e, byControl))]));
        }

        return groups;
    }

    /// <summary>"31 of 77 primary controls bound", over the groups without a problem.</summary>
    public static string Summary(IReadOnlyList<PrimaryGroup> groups)
    {
        List<PrimaryRow> rows = [.. groups.SelectMany(g => g.Rows)];
        return rows.Count(r => r.IsBound) + " of " + rows.Count + " primary controls bound";
    }

    private static PrimaryRow row(PrimaryEntry entry, Dictionary<string, ControlRow> byControl)
    {
        List<ControlRow> bound = [.. entry.Controls.Select(c => byControl.GetValueOrDefault(c)).OfType<ControlRow>().Where(c => c.IsBound)];
        if (bound.Count == 0)
        {
            return new PrimaryRow(entry.Name, NotBound, false, entry.Controls[0]);
        }

        string text = entry.Controls.Count == 1
            ? string.Join(" | ", bound[0].Bindings)
            : string.Join("; ", bound.Select(c => (string.Equals(c.Name, entry.Name, StringComparison.OrdinalIgnoreCase) ? "" : c.Name + ": ") + string.Join(" | ", c.Bindings)));
        return new PrimaryRow(entry.Name, text, true, bound[0].RawName);
    }
}
