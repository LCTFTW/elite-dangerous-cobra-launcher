using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

/// <summary>A section of the graphics viewer (v0.13), e.g. "Display".</summary>
internal sealed record GraphicsSectionInfo(string Id, string Name);

/// <summary>
/// A graphics setting's readable name (v0.13). <paramref name="Id"/> is <c>file:element</c>; <paramref name="Values"/>
/// labels raw values ("0" = "Windowed"); <paramref name="Flag"/> shows 0 and 1 as No and Yes.
/// </summary>
internal sealed record GraphicsSettingInfo(string Id, string Name, string Section, IReadOnlyDictionary<string, string> Values, bool Flag);

/// <summary>
/// A row of the Key settings tab (v0.13): its name, the settings it shows (ids) and how: <paramref name="Format"/>
/// (<c>string.Format</c> over the shown values) or a named <paramref name="Compute"/> (<c>hz</c>, <c>fpscap</c>,
/// <c>hud</c>, see <see cref="GraphicsSettings.Key"/>).
/// </summary>
internal sealed record GraphicsKeyEntry(string Name, IReadOnlyList<string> Settings, string? Format, string? Compute);

/// <summary>
/// Readable names for the game's graphics files, from <c>graphics.json</c> next to the exe (v0.13). Read-only. A
/// missing or broken file gives an empty table and a problem text: every value then shows under "Other" with its game
/// name.
/// </summary>
internal sealed class GraphicsNames
{
    public const string FileName = "graphics.json";

    /// <summary>The newest file format this build reads.</summary>
    public const int FormatVersion = 1;

    /// <summary>The section unknown values go to; shown last when the table doesn't list it.</summary>
    public const string OtherSection = "other";

    /// <summary>The files a setting id can name: <c>DisplaySettings.xml</c>, <c>Settings.xml</c>, the preset's <c>.fxcfg</c>.</summary>
    public static readonly IReadOnlyList<string> Files = ["display", "settings", "quality"];

    /// <summary>The computed key rows this build knows.</summary>
    public static readonly IReadOnlyList<string> Computes = ["hz", "fpscap", "hud"];

    private static readonly Lazy<GraphicsNames> Shipped = new(() => Load(Path.Combine(AppContext.BaseDirectory, FileName)));

    private readonly Dictionary<string, GraphicsSettingInfo> byId;

    private GraphicsNames(IReadOnlyList<GraphicsSectionInfo> sections, IReadOnlyList<GraphicsSettingInfo> settings, IReadOnlyList<GraphicsKeyEntry> key, string? problem)
    {
        Sections = sections;
        Settings = settings;
        Key = key;
        Problem = problem;
        this.byId = settings.ToDictionary(s => s.Id, StringComparer.Ordinal);
    }

    /// <summary>The table shipped next to the exe, read once per run.</summary>
    public static GraphicsNames Real => Shipped.Value;

    /// <summary>The sections in viewer order.</summary>
    public IReadOnlyList<GraphicsSectionInfo> Sections { get; }

    /// <summary>The known settings in file order (the viewer's order within a section).</summary>
    public IReadOnlyList<GraphicsSettingInfo> Settings { get; }

    /// <summary>The Key settings rows in file order.</summary>
    public IReadOnlyList<GraphicsKeyEntry> Key { get; }

    /// <summary>Why the table is empty or incomplete, or null.</summary>
    public string? Problem { get; }

    /// <summary>The setting's name and labels, or null when the table doesn't know it.</summary>
    public GraphicsSettingInfo? For(string id) => this.byId.GetValueOrDefault(id);

    /// <summary>Reads the table. Never throws.</summary>
    public static GraphicsNames Load(string path)
    {
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (FileNotFoundException)
        {
            return empty(FileName + " is missing, so settings show their game names.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return empty(FileName + " couldn't be read: " + ex.Message);
        }
    }

    /// <summary>
    /// Parses the table. Sections without an id or name or listed twice, settings with a bad id (not
    /// <c>file:element</c> with a known file), no name, an unlisted section or listed twice, and key rows without a
    /// name, with a bad setting id, or with neither settings nor a known compute are left out and counted in the
    /// problem.
    /// </summary>
    public static GraphicsNames Parse(string text)
    {
        GraphicsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<GraphicsFile>(text, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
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
        var sections = new List<GraphicsSectionInfo>();
        var sectionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (SectionJson? section in file.Sections ?? [])
        {
            if (string.IsNullOrWhiteSpace(section?.Id) || string.IsNullOrWhiteSpace(section.Name) || !sectionIds.Add(section.Id))
            {
                skipped++;
                continue;
            }

            sections.Add(new GraphicsSectionInfo(section.Id, section.Name));
        }

        var settings = new List<GraphicsSettingInfo>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (SettingJson? setting in file.Settings ?? [])
        {
            if (setting?.Id is not string id || !IsId(id) || string.IsNullOrWhiteSpace(setting.Name) || setting.Section is not string section
                || !sectionIds.Contains(section) || !ids.Add(id))
            {
                skipped++;
                continue;
            }

            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach ((string raw, string? label) in setting.Values ?? [])
            {
                if (!string.IsNullOrWhiteSpace(label))
                {
                    values[raw.Trim()] = label;
                }
            }

            settings.Add(new GraphicsSettingInfo(id, setting.Name, section, values, setting.Flag ?? false));
        }

        var key = new List<GraphicsKeyEntry>();
        foreach (KeyJson? entry in file.Key ?? [])
        {
            List<string> named = [.. (entry?.Settings ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim())];
            string? compute = string.IsNullOrWhiteSpace(entry?.Compute) ? null : entry.Compute.Trim();
            if (string.IsNullOrWhiteSpace(entry?.Name) || !named.All(IsId) || (compute != null && !Computes.Contains(compute))
                || (named.Count == 0 && compute != "hud"))
            {
                skipped++;
                continue;
            }

            key.Add(new GraphicsKeyEntry(entry.Name, named, string.IsNullOrEmpty(entry.Format) ? null : entry.Format, compute));
        }

        return new GraphicsNames(sections, settings, key,
            skipped == 0 ? null : FileName + ": " + skipped + " entries skipped (missing names, bad ids, or unknown sections).");
    }

    /// <summary>Whether <paramref name="id"/> is <c>file:element</c> with a known file and an element name.</summary>
    public static bool IsId(string id)
    {
        int colon = id.IndexOf(':', StringComparison.Ordinal);
        return colon > 0 && colon < id.Length - 1 && Files.Contains(id[..colon]) && id.IndexOf(':', colon + 1) < 0;
    }

    private static GraphicsNames empty(string problem) => new([], [], [], problem);

    private sealed class GraphicsFile
    {
        [JsonPropertyName("version")] public int Version { get; init; }

        [JsonPropertyName("sections")] public List<SectionJson?>? Sections { get; init; }

        [JsonPropertyName("settings")] public List<SettingJson?>? Settings { get; init; }

        [JsonPropertyName("key")] public List<KeyJson?>? Key { get; init; }
    }

    private sealed class SectionJson
    {
        [JsonPropertyName("id")] public string? Id { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }
    }

    private sealed class SettingJson
    {
        [JsonPropertyName("id")] public string? Id { get; init; }

        [JsonPropertyName("name")] public string? Name { get; init; }

        [JsonPropertyName("section")] public string? Section { get; init; }

        [JsonPropertyName("values")] public Dictionary<string, string?>? Values { get; init; }

        [JsonPropertyName("flag")] public bool? Flag { get; init; }
    }

    private sealed class KeyJson
    {
        [JsonPropertyName("name")] public string? Name { get; init; }

        [JsonPropertyName("settings")] public List<string?>? Settings { get; init; }

        [JsonPropertyName("format")] public string? Format { get; init; }

        [JsonPropertyName("compute")] public string? Compute { get; init; }
    }
}
