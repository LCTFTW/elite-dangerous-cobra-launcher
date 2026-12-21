using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ed_min_launcher_gui;

/// <summary>A value of a graphics set (v0.13): its id (<c>file:element</c>), readable name, shown value and file name.</summary>
internal sealed record GraphicsRow(string Id, string Name, string Value, string File);

/// <summary>A section of the graphics viewer (v0.13); <paramref name="Problem"/> says why it has no rows (the Quality section's preset).</summary>
internal sealed record GraphicsSection(string Name, string? Problem, IReadOnlyList<GraphicsRow> Rows);

/// <summary>A row of the Key settings tab (v0.13). <paramref name="Known"/> is false for "not set"; <paramref name="FocusId"/> is the viewer row it opens.</summary>
internal sealed record KeyRow(string Name, string Value, bool Known, string FocusId);

/// <summary>
/// A graphics folder read for the viewer (v0.13): the active preset, where its quality values came from, problems
/// with the folder's files (null when all were read), and the values in sections.
/// </summary>
internal sealed record GraphicsView(string? PresetName, string? QualitySource, string? Problem, IReadOnlyList<GraphicsSection> Sections)
{
    /// <summary>The raw values by id, for the key rows.</summary>
    public IReadOnlyDictionary<string, string> Raw { get; init; } = new Dictionary<string, string>();

    /// <summary>Whether <c>GraphicsConfigurationOverride.xml</c> sets a HUD colour (has a <c>GUIColour</c> element).</summary>
    public bool CustomHud { get; init; }
}

/// <summary>
/// Reads a graphics set or the game's <c>Options\Graphics</c> into readable sections (v0.13), with no UI. Follows the
/// active preset like the control viewer follows a controls preset: <c>Settings.xml</c>'s <c>PresetName</c> picks the
/// quality values, from the folder's newest <c>Custom.&lt;major&gt;.&lt;minor&gt;.fxcfg</c> or the game's built-in
/// <c>OptionDefaults\&lt;preset&gt;.fxcfg</c>. Read-only: never writes a file, never throws for a bad file.
/// </summary>
internal static class GraphicsSettings
{
    public const string DisplayFile = "DisplaySettings.xml";
    public const string SettingsFile = "Settings.xml";
    public const string OverridesFile = "GraphicsConfigurationOverride.xml";
    public const string StartFile = "StartPreset.start";
    public const string OptionDefaultsFolder = "OptionDefaults";

    /// <summary>The ids of the two rows that aren't elements: the overrides file and the start preset.</summary>
    public const string OverridesId = "overrides:file";
    public const string StartId = "start:preset";

    private static readonly Regex CustomName = new(@"^Custom\.(\d{1,6})\.(\d{1,6})\.fxcfg$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Reads <paramref name="folder"/>; <paramref name="gameDir"/> finds the built-in presets (may be null).</summary>
    public static GraphicsView Read(GraphicsNames names, string folder, string? gameDir)
    {
        if (!Directory.Exists(folder))
        {
            return new GraphicsView(null, null, folder + " doesn't exist.", []);
        }

        var problems = new List<string>();
        var raw = new Dictionary<string, string>(StringComparer.Ordinal);
        var unknown = new List<GraphicsRow>();
        var files = new Dictionary<string, string>(StringComparer.Ordinal);

        void add(string file, string fileName, IReadOnlyList<(string Element, string Value)> values)
        {
            files[file] = fileName;
            foreach ((string element, string value) in values)
            {
                string id = file + ":" + element;
                if (raw.TryAdd(id, value) && names.For(id) == null)
                {
                    unknown.Add(new GraphicsRow(id, element, Format(null, value), fileName));
                }
            }
        }

        add("display", DisplayFile, readValues(Path.Combine(folder, DisplayFile), problems));
        int problemsBefore = problems.Count;
        add("settings", SettingsFile, readValues(Path.Combine(folder, SettingsFile), problems));
        bool settingsRead = problems.Count == problemsBefore;
        string? preset = raw.GetValueOrDefault("settings:PresetName")?.Trim();
        if (preset?.Length == 0)
        {
            preset = null;
        }

        string? qualityPath, source, qualityProblem;
        try
        {
            (qualityPath, source, qualityProblem) = findQuality(folder, gameDir, preset, settingsRead, File.Exists(Path.Combine(folder, SettingsFile)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The folder went away or is locked while it was read (listing the Custom files, the game folder).
            (qualityPath, source, qualityProblem) = (null, null, "The quality preset couldn't be found: " + ex.Message);
        }

        if (qualityPath != null)
        {
            var qualityProblems = new List<string>();
            add("quality", Path.GetFileName(qualityPath), readValues(qualityPath, qualityProblems));
            qualityProblem = qualityProblems.FirstOrDefault();
        }

        bool customHud = false;
        string overrides = Path.Combine(folder, OverridesFile);
        string? overridesText = readText(overrides);
        if (overridesText != null)
        {
            customHud = hasHudColour(overridesText);
            int lines = overridesText.Split('\n').Count(l => l.Trim().Length > 0);
            unknown.Add(new GraphicsRow(OverridesId, "Overrides file", "yes (" + lines + (lines == 1 ? " line)" : " lines)"), OverridesFile));
        }
        else
        {
            unknown.Add(new GraphicsRow(OverridesId, "Overrides file", "no", OverridesFile));
        }

        string? start = readText(Path.Combine(folder, StartFile));
        if (start != null)
        {
            unknown.Add(new GraphicsRow(StartId, "Start preset", Format(null, start.Split('\n')[0]), StartFile));
        }

        var sections = new List<GraphicsSection>();
        bool otherListed = names.Sections.Any(s => s.Id == GraphicsNames.OtherSection);
        foreach (GraphicsSectionInfo section in names.Sections)
        {
            List<GraphicsRow> rows = [.. names.Settings.Where(s => s.Section == section.Id && raw.ContainsKey(s.Id))
                .Select(s => new GraphicsRow(s.Id, s.Name, Format(s, raw[s.Id]), files[s.Id[..s.Id.IndexOf(':', StringComparison.Ordinal)]]))];
            if (section.Id == GraphicsNames.OtherSection)
            {
                rows.AddRange(unknown);
            }

            string? problem = section.Id == "quality" ? qualityProblem : null;
            if (rows.Count > 0 || problem != null)
            {
                sections.Add(new GraphicsSection(section.Name, rows.Count == 0 ? problem : null, rows));
            }
        }

        if (!otherListed)
        {
            sections.Add(new GraphicsSection("Other", null, unknown));
        }

        if (qualityProblem != null && !names.Sections.Any(s => s.Id == "quality"))
        {
            problems.Add(qualityProblem);
        }

        return new GraphicsView(preset, source, problems.Count == 0 ? null : string.Join(" ", problems), sections)
        {
            Raw = raw,
            CustomHud = customHud,
        };
    }

    /// <summary>The Key settings rows for a read folder, in the table's order.</summary>
    public static IReadOnlyList<KeyRow> Key(GraphicsNames names, GraphicsView view)
    {
        var rows = new List<KeyRow>();
        foreach (GraphicsKeyEntry entry in names.Key)
        {
            if (entry.Compute == "hud")
            {
                rows.Add(new KeyRow(entry.Name, view.CustomHud ? "Yes" : "No", true, OverridesId));
                continue;
            }

            List<string?> values = [.. entry.Settings.Select(id => view.Raw.TryGetValue(id, out string? value) ? value : null)];
            string focus = entry.Settings.FirstOrDefault(view.Raw.ContainsKey) ?? entry.Settings[0];
            if (values.All(v => v == null))
            {
                rows.Add(new KeyRow(entry.Name, "not set", false, focus));
                continue;
            }

            List<string> shown = [.. entry.Settings.Select((id, i) => values[i] == null ? "?" : Format(names.For(id), values[i]!))];
            string text = entry.Compute switch
            {
                "hz" => hertz(values),
                "fpscap" => frameCap(values, shown),
                _ when entry.Format != null => format(entry.Format, shown),
                _ => string.Join(" ", shown.Where((_, i) => values[i] != null)),
            };
            rows.Add(new KeyRow(entry.Name, text, true, focus));
        }

        return rows;
    }

    /// <summary>
    /// The sections with the rows that match every word of <paramref name="text"/> (case ignored) in their name,
    /// value, element name or section name; sections without a match are left out. Blank text keeps everything.
    /// </summary>
    public static IReadOnlyList<GraphicsSection> Filter(IReadOnlyList<GraphicsSection> sections, string text)
    {
        string[] words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return sections;
        }

        bool matches(GraphicsSection section, GraphicsRow row) =>
            words.All(w => row.Name.Contains(w, StringComparison.OrdinalIgnoreCase) || row.Value.Contains(w, StringComparison.OrdinalIgnoreCase)
                || row.Id[(row.Id.IndexOf(':', StringComparison.Ordinal) + 1)..].Contains(w, StringComparison.OrdinalIgnoreCase) || section.Name.Contains(w, StringComparison.OrdinalIgnoreCase));

        return [.. sections.Select(s => s with { Problem = null, Rows = [.. s.Rows.Where(r => matches(s, r))] }).Where(s => s.Rows.Count > 0)];
    }

    /// <summary>
    /// A raw value as shown: its label, Yes/No for <c>true</c>/<c>false</c> (and 0/1 of a flag), a decimal with its
    /// trailing zeros trimmed ("60.000000" → "60"), else the value itself; "(empty)" for nothing.
    /// </summary>
    public static string Format(GraphicsSettingInfo? info, string raw)
    {
        string value = raw.Trim();
        if (value.Length == 0)
        {
            return "(empty)";
        }

        if (info != null && info.Values.TryGetValue(value, out string? label))
        {
            return label;
        }

        if (bool.TryParse(value, out bool yes))
        {
            return yes ? "Yes" : "No";
        }

        if (info?.Flag == true && value is "0" or "1")
        {
            return value == "1" ? "Yes" : "No";
        }

        if (value.Contains('.', StringComparison.Ordinal)
            && decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number))
        {
            return number.ToString("0.##########", CultureInfo.InvariantCulture);
        }

        return value;
    }

    /// <summary>
    /// The game's <c>OptionDefaults</c> folder (built-in graphics presets) under <paramref name="gameDir"/>: the 4.0
    /// client's first, then Horizons 3.8's; null when the game folder isn't set or has neither.
    /// </summary>
    public static string? OptionDefaultsFor(string? gameDir)
    {
        foreach (string product in new[] { "edo", "edh" })
        {
            string? folder = ProductFolder.Detect(gameDir, product);
            string? defaults = folder == null ? null : Path.Combine(folder, OptionDefaultsFolder);
            if (defaults != null && Directory.Exists(defaults))
            {
                return defaults;
            }
        }

        return null;
    }

    /// <summary>The folder's newest <c>Custom.&lt;major&gt;.&lt;minor&gt;.fxcfg</c> by version number, or null.</summary>
    public static string? NewestCustom(string folder)
    {
        string? best = null;
        (int, int) bestVersion = (-1, -1);
        foreach (string path in Directory.EnumerateFiles(folder, "Custom.*.fxcfg"))
        {
            Match match = CustomName.Match(Path.GetFileName(path));
            if (!match.Success)
            {
                continue;
            }

            (int, int) version = (int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
            if (version.CompareTo(bestVersion) > 0)
            {
                (best, bestVersion) = (path, version);
            }
        }

        return best;
    }

    private static (string? Path, string? Source, string? Problem) findQuality(string folder, string? gameDir, string? preset, bool settingsRead, bool settingsExists)
    {
        if (preset == null)
        {
            return (null, null, settingsRead
                ? SettingsFile + " names no preset, so the quality values can't be found."
                : settingsExists
                    ? SettingsFile + " couldn't be read, so the quality preset isn't known."
                    : "No " + SettingsFile + ", so the quality preset isn't known.");
        }

        if (string.Equals(preset, "Custom", StringComparison.OrdinalIgnoreCase))
        {
            string? custom = NewestCustom(folder);
            return custom == null
                ? (null, null, "The preset is Custom, but there is no Custom.*.fxcfg file.")
                : (custom, "Custom preset (" + Path.GetFileName(custom) + ")", null);
        }

        if (preset.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || preset.Contains("..", StringComparison.Ordinal))
        {
            return (null, null, "The preset name \"" + preset + "\" isn't a file name, so its quality values can't be found.");
        }

        if (string.IsNullOrWhiteSpace(gameDir))
        {
            return (null, null, "The game folder isn't set, so the built-in preset " + preset + " can't be read.");
        }

        string? defaults = OptionDefaultsFor(gameDir);
        if (defaults == null)
        {
            return (null, null, "The game's " + OptionDefaultsFolder + " folder wasn't found, so the built-in preset " + preset + " can't be read.");
        }

        string path = Path.Combine(defaults, preset + ".fxcfg");
        return File.Exists(path)
            ? (path, "Built-in preset " + preset + " (game folder)", null)
            : (null, null, "The game has no built-in preset " + preset + " (" + OptionDefaultsFolder + "\\" + preset + ".fxcfg).");
    }

    /// <summary>The root's child elements that hold text, in file order. A missing or broken file adds a problem.</summary>
    private static IReadOnlyList<(string Element, string Value)> readValues(string path, List<string> problems)
    {
        if (!File.Exists(path))
        {
            problems.Add(Path.GetFileName(path) + " is missing.");
            return [];
        }

        try
        {
            XElement? root = XDocument.Load(path).Root;
            return root == null ? [] : [.. root.Elements().Where(e => !e.HasElements).Select(e => (e.Name.LocalName, e.Value))];
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            problems.Add(Path.GetFileName(path) + " couldn't be read: " + ex.Message);
            return [];
        }
    }

    private static string? readText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string hertz(List<string?> values)
    {
        if (values.Count >= 2 && double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double numerator)
            && double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double denominator) && denominator > 0)
        {
            return Math.Round(numerator / denominator, 2).ToString("0.##", CultureInfo.InvariantCulture) + " Hz";
        }

        return string.Join(" / ", values.Select(v => v ?? "?"));
    }

    private static string frameCap(List<string?> values, List<string> shown)
    {
        string? limit = values.ElementAtOrDefault(0)?.Trim();
        if (limit == null)
        {
            // Only the maximum is in the file: whether the limit is on isn't known.
            return "?";
        }

        string? max = values.ElementAtOrDefault(1)?.Trim();
        bool on = string.Equals(limit, "true", StringComparison.OrdinalIgnoreCase) || limit == "1";
        return on ? (string.IsNullOrEmpty(max) ? "on" : shown[1] + " fps") : "off";
    }

    /// <summary>Whether the overrides file has a <c>GUIColour</c> element (not a commented-out one); No when it isn't XML.</summary>
    private static bool hasHudColour(string text)
    {
        try
        {
            return XDocument.Parse(text).Descendants().Any(e => e.Name.LocalName == "GUIColour");
        }
        catch (XmlException)
        {
            return false;
        }
    }

    private static string format(string pattern, List<string> shown)
    {
        try
        {
            return string.Format(CultureInfo.InvariantCulture, pattern, [.. shown]);
        }
        catch (FormatException)
        {
            return string.Join(" ", shown);
        }
    }
}
