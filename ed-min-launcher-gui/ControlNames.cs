using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

/// <summary>An in-game Controls tab (v0.12): its sections in menu order, and the <c>StartPreset</c> line it follows.</summary>
internal sealed record ControlTab(string Id, string Name, int Preset, IReadOnlyList<ControlSection> Sections);

/// <summary>A section of a tab (v0.12), e.g. "Flight rotation".</summary>
internal sealed record ControlSection(string Id, string Name);

/// <summary>A control's readable name and section (v0.12).</summary>
internal sealed record ControlInfo(string Section, string Name);

/// <summary>
/// An entry of the primary bindings list (v0.12.3): one action ("Yaw"), the in-game tab it belongs to (a tab id), the
/// controls that can do it (an axis and its buttons, or one control) in the order they are shown, and whether it is
/// in the default list (otherwise it only pairs the controls for the Edit list window).
/// </summary>
internal sealed record PrimaryEntry(string Tab, string Name, IReadOnlyList<string> Controls, bool Default = true);

/// <summary>
/// Readable names and in-game tabs for the controls of a <c>.binds</c> file, from <c>controls.json</c> next to the exe
/// (v0.12; names from EDRefCard2, MIT, <c>THIRD-PARTY-NOTICES.md</c>). Read-only. A missing or broken file gives no
/// tabs and a problem text: every control then shows under "Other" with its raw name.
/// </summary>
internal sealed class ControlNames
{
    public const string FileName = "controls.json";

    /// <summary>The newest file format this build reads.</summary>
    public const int FormatVersion = 1;

    private static readonly Lazy<ControlNames> Shipped = new(() => Load(Path.Combine(AppContext.BaseDirectory, FileName)));

    private readonly Dictionary<string, ControlInfo> controls;

    private ControlNames(IReadOnlyList<ControlTab> tabs, Dictionary<string, ControlInfo> controls, string? problem, IReadOnlyList<PrimaryEntry>? primary = null,
        IReadOnlyList<string>? order = null)
    {
        Tabs = tabs;
        this.controls = controls;
        Problem = problem;
        Primary = primary ?? [];
        Order = order ?? [];
    }

    /// <summary>The table shipped next to the exe, read once per run.</summary>
    public static ControlNames Real => Shipped.Value;

    /// <summary>The tabs in menu order.</summary>
    public IReadOnlyList<ControlTab> Tabs { get; }

    /// <summary>The known controls in the file's order (v0.12.3), which follows the in-game menu within a section.</summary>
    public IReadOnlyList<string> Order { get; }

    /// <summary>The primary bindings list (v0.12.3) in file order; empty when the file has none.</summary>
    public IReadOnlyList<PrimaryEntry> Primary { get; }

    /// <summary>Why the table is empty or incomplete, or null.</summary>
    public string? Problem { get; }

    /// <summary>The control's name and section, or null when the table doesn't know it.</summary>
    public ControlInfo? For(string control) => this.controls.GetValueOrDefault(control);

    /// <summary>Reads the table. Never throws.</summary>
    public static ControlNames Load(string path)
    {
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (FileNotFoundException)
        {
            return empty(FileName + " is missing, so controls show their game names.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return empty(FileName + " couldn't be read: " + ex.Message);
        }
    }

    /// <summary>
    /// Parses the table. Tabs and sections without an id or name, sections listed twice, and controls whose section
    /// isn't listed are left out and counted in the problem; a tab's preset is clamped to the <c>StartPreset</c> lines.
    /// Primary entries (v0.12.3) without a name or controls, or with a tab that isn't listed, are left out the same way;
    /// their control names aren't checked (the bindings decide what's there).
    /// </summary>
    public static ControlNames Parse(string text)
    {
        ControlsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<ControlsFile>(text, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            return empty(FileName + " is broken: " + ex.Message);
        }

        if (file == null)
        {
            return empty(FileName + " is empty.");
        }

        if (file.Version > FormatVersion)
        {
            return empty(FileName + " is made for a newer launcher (format " + file.Version + ").");
        }

        int skipped = 0;
        var sectionIds = new HashSet<string>(StringComparer.Ordinal);
        var tabs = new List<ControlTab>();
        foreach (TabEntry? tab in file.Tabs ?? [])
        {
            if (string.IsNullOrWhiteSpace(tab?.Id) || string.IsNullOrWhiteSpace(tab.Name))
            {
                skipped++;
                continue;
            }

            var sections = new List<ControlSection>();
            foreach (SectionEntry? section in tab.Sections ?? [])
            {
                if (string.IsNullOrWhiteSpace(section?.Id) || string.IsNullOrWhiteSpace(section.Name) || !sectionIds.Add(section.Id))
                {
                    skipped++;
                    continue;
                }

                sections.Add(new ControlSection(section.Id, section.Name));
            }

            tabs.Add(new ControlTab(tab.Id, tab.Name, Math.Clamp(tab.Preset, 0, StartPreset.Sections - 1), sections));
        }

        var controls = new Dictionary<string, ControlInfo>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach ((string name, ControlEntry? entry) in file.Controls ?? [])
        {
            if (entry?.Section is not string section || !sectionIds.Contains(section) || string.IsNullOrWhiteSpace(entry.Name))
            {
                skipped++;
                continue;
            }

            controls[name] = new ControlInfo(section, entry.Name);
            order.Add(name);
        }

        var tabIds = new HashSet<string>(tabs.Select(t => t.Id), StringComparer.Ordinal);
        var primary = new List<PrimaryEntry>();
        foreach (PrimaryJson? entry in file.Primary ?? [])
        {
            List<string> names = [.. (entry?.Controls ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!).Distinct(StringComparer.Ordinal)];
            if (entry?.Tab is not string tab || !tabIds.Contains(tab) || string.IsNullOrWhiteSpace(entry.Name) || names.Count == 0)
            {
                skipped++;
                continue;
            }

            primary.Add(new PrimaryEntry(tab, entry.Name, names, entry.Default ?? true));
        }

        return new ControlNames(tabs, controls, skipped == 0 ? null : FileName + ": " + skipped + " entries skipped (missing names or controls, or unknown sections or tabs).", primary, order);
    }

    private static ControlNames empty(string problem) => new([], new(StringComparer.Ordinal), problem);

    private sealed class ControlsFile
    {
        [JsonPropertyName("version")] public int Version { get; init; }

        [JsonPropertyName("tabs")] public List<TabEntry?>? Tabs { get; init; }

        [JsonPropertyName("controls")] public Dictionary<string, ControlEntry?>? Controls { get; init; }

        [JsonPropertyName("primary")] public List<PrimaryJson?>? Primary { get; init; }
    }

    private sealed class PrimaryJson
    {
        [JsonPropertyName("tab")] public string? Tab { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }

        [JsonPropertyName("controls")] public List<string?>? Controls { get; init; }

        [JsonPropertyName("default")] public bool? Default { get; init; }
    }

    private sealed class TabEntry
    {
        [JsonPropertyName("id")] public string? Id { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }

        [JsonPropertyName("preset")] public int Preset { get; init; }

        [JsonPropertyName("sections")] public List<SectionEntry?>? Sections { get; init; }
    }

    private sealed class SectionEntry
    {
        [JsonPropertyName("id")] public string? Id { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }
    }

    private sealed class ControlEntry
    {
        [JsonPropertyName("section")] public string? Section { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }
    }
}
