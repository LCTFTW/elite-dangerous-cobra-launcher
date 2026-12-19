using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ed_min_launcher_gui;

/// <summary>One input: a device and its key (<c>Keyboard</c>, <c>Key_A</c>; <c>28DE11FF</c>, <c>GamePad_LBumper</c>).</summary>
internal readonly record struct InputKey(string Device, string Key);

/// <summary>A button binding: a key, held together with its modifiers (none, one or more).</summary>
internal sealed record Binding(InputKey Input, IReadOnlyList<InputKey> Modifiers);

/// <summary>An axis binding: the axis, and whether it's inverted.</summary>
internal sealed record AxisBinding(InputKey Input, bool Inverted);

/// <summary>
/// One control of a <c>.binds</c> file (v0.12): its name as the game writes it (<c>YawLeftButton</c>) and what is bound to
/// it. Unbound parts are null. A control can have an axis and buttons (an axis with buttons for each direction).
/// </summary>
internal sealed record BoundControl(string Name, Binding? Primary, Binding? Secondary, AxisBinding? Axis)
{
    public bool IsBound => Primary != null || Secondary != null || Axis != null;
}

/// <summary>
/// A game bindings file (<c>Custom.4.2.binds</c>, or a built-in preset in the game's <c>ControlSchemes</c>), read-only
/// (v0.12). The root names the preset and version; each child is a control, in the order of the in-game menu. Children
/// with only settings (<c>&lt;MouseSensitivity Value="1"/&gt;</c>) aren't controls and are skipped.
/// </summary>
internal sealed class BindsFile
{
    private const string NoDevice = "{NoDevice}";

    private BindsFile(string presetName, string version, IReadOnlyList<BoundControl> controls)
    {
        PresetName = presetName;
        Version = version;
        Controls = controls;
    }

    /// <summary>The root's <c>PresetName</c> (empty when missing).</summary>
    public string PresetName { get; }

    /// <summary>"Major.Minor" from the root, or empty.</summary>
    public string Version { get; }

    /// <summary>The controls in file order.</summary>
    public IReadOnlyList<BoundControl> Controls { get; }

    /// <summary>
    /// Reads <paramref name="path"/>, shared with a game that may have it open. Throws <see cref="IOException"/>,
    /// <see cref="UnauthorizedAccessException"/> or <see cref="InvalidDataException"/> (not a bindings file).
    /// </summary>
    public static BindsFile Load(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Parse(stream);
    }

    /// <summary>Parses a bindings file. Throws <see cref="InvalidDataException"/> when it isn't one.</summary>
    public static BindsFile Parse(Stream stream)
    {
        XDocument doc;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var reader = XmlReader.Create(stream, settings);
            doc = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException("Not a bindings file: " + ex.Message, ex);
        }

        XElement root = doc.Root ?? throw new InvalidDataException("Not a bindings file: it's empty.");
        if (root.Name.LocalName != "Root")
        {
            throw new InvalidDataException("Not a bindings file: it starts with <" + root.Name.LocalName + ">.");
        }

        string major = (string?)root.Attribute("MajorVersion") ?? "";
        string minor = (string?)root.Attribute("MinorVersion") ?? "";
        var controls = new List<BoundControl>();
        foreach (XElement element in root.Elements())
        {
            XElement? primary = element.Element("Primary");
            XElement? secondary = element.Element("Secondary");
            XElement? axis = element.Element("Binding");
            if (primary == null && secondary == null && axis == null)
            {
                continue;
            }

            controls.Add(new BoundControl(element.Name.LocalName, binding(primary), binding(secondary), axisBinding(element, axis)));
        }

        return new BindsFile((string?)root.Attribute("PresetName") ?? "", major.Length > 0 ? major + "." + minor : "", controls);
    }

    private static InputKey? input(XElement element)
    {
        string device = (string?)element.Attribute("Device") ?? "";
        string key = (string?)element.Attribute("Key") ?? "";
        return device.Length == 0 || key.Length == 0 || device == NoDevice ? null : new InputKey(device, key);
    }

    private static Binding? binding(XElement? element)
    {
        if (element == null || input(element) is not InputKey key)
        {
            return null;
        }

        List<InputKey> modifiers = [.. element.Elements("Modifier").Select(input).OfType<InputKey>()];
        return new Binding(key, modifiers);
    }

    private static AxisBinding? axisBinding(XElement control, XElement? element) =>
        element != null && input(element) is InputKey key
            ? new AxisBinding(key, (string?)control.Element("Inverted")?.Attribute("Value") == "1")
            : null;
}

/// <summary>
/// The presets the game uses (v0.12): <c>StartPreset.4.start</c> in a bindings folder names one per section, one per
/// line (the owner's: ConsoleX360, Custom, ConsoleX360, ConsoleX360). Read-only.
/// </summary>
internal static class StartPreset
{
    /// <summary>The sections that have a line, in order. Which in-game tabs follow which line is in <c>controls.json</c>.</summary>
    public const int Sections = 4;

    private static readonly string[] FileNames = ["StartPreset.4.start", "StartPreset.start"];

    /// <summary>
    /// The preset per section, <see cref="Sections"/> entries; null where none is set (no file, a shorter one). A file with
    /// a single line (older games) names the preset for every section.
    /// </summary>
    public static IReadOnlyList<string?> Load(string bindingsFolder)
    {
        foreach (string name in FileNames)
        {
            string path = Path.Combine(bindingsFolder, name);
            if (File.Exists(path))
            {
                return Parse(ReadShared(path));
            }
        }

        return new string?[Sections];
    }

    /// <summary>
    /// <see cref="Load"/> that doesn't throw: false, with no presets and the reason in <paramref name="problem"/>, when the
    /// file exists but can't be read (the game writing it, no access).
    /// </summary>
    public static bool TryLoad(string bindingsFolder, out IReadOnlyList<string?> presets, out string? problem)
    {
        try
        {
            presets = Load(bindingsFolder);
            problem = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            presets = new string?[Sections];
            problem = "StartPreset.4.start couldn't be read: " + ex.Message;
            return false;
        }
    }

    /// <summary>The presets from the file's text (see <see cref="Load"/>).</summary>
    public static IReadOnlyList<string?> Parse(string text)
    {
        string[] lines = [.. text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)];
        var result = new string?[Sections];
        for (int i = 0; i < Sections; i++)
        {
            result[i] = lines.Length == 1 ? lines[0] : i < lines.Length ? lines[i] : null;
        }

        return result;
    }

    internal static string ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

/// <summary>Where a preset's file is (v0.12): a custom one in the bindings folder, or a built-in one in the game's folder.</summary>
internal sealed record PresetFile(string Path, bool BuiltIn);

/// <summary>Finds a preset's <c>.binds</c> file (v0.12). Read-only.</summary>
internal static class PresetFiles
{
    /// <summary>The game's folder of built-in presets, under the product folder.</summary>
    public const string ControlSchemesFolder = "ControlSchemes";

    /// <summary>
    /// <paramref name="preset"/>'s file: in <paramref name="bindingsFolder"/> the highest
    /// <c>&lt;preset&gt;.&lt;major&gt;.&lt;minor&gt;.binds</c> (or a plain <c>&lt;preset&gt;.binds</c>; backups ignored),
    /// else <c>&lt;preset&gt;.binds</c> in <paramref name="controlSchemesFolder"/>; null when neither exists.
    /// </summary>
    public static PresetFile? Find(string preset, string bindingsFolder, string? controlSchemesFolder)
    {
        if (string.IsNullOrWhiteSpace(preset) || preset.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }

        var pattern = new Regex("^" + Regex.Escape(preset) + @"(?:\.(\d+)\.(\d+))?\.binds$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        string? best = null;
        (int, int) bestVersion = (-1, -1);
        try
        {
            if (Directory.Exists(bindingsFolder))
            {
                foreach (string file in Directory.EnumerateFiles(bindingsFolder, "*.binds"))
                {
                    Match match = pattern.Match(Path.GetFileName(file));
                    if (!match.Success)
                    {
                        continue;
                    }

                    // A version too big for an int isn't one the game writes: skipped, not taken as the highest.
                    (int, int) version = (0, 0);
                    if (match.Groups[1].Success && !(number(match.Groups[1].Value, out version.Item1) && number(match.Groups[2].Value, out version.Item2)))
                    {
                        continue;
                    }

                    if (version.CompareTo(bestVersion) > 0)
                    {
                        best = file;
                        bestVersion = version;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The folder can't be listed (a broken link to a set, no access): nothing custom found there.
            best = null;
        }

        if (best != null)
        {
            return new PresetFile(best, BuiltIn: false);
        }

        string? builtIn = controlSchemesFolder == null ? null : Path.Combine(controlSchemesFolder, preset + ".binds");
        return builtIn != null && File.Exists(builtIn) ? new PresetFile(builtIn, BuiltIn: true) : null;
    }

    /// <summary>
    /// The preset files the game uses for <paramref name="bindingsFolder"/> (its <c>StartPreset</c> lines), each once:
    /// custom ones first, then built-in ones, each in line order. Presets that can't be found are left out.
    /// </summary>
    public static IReadOnlyList<PresetFile> Used(string bindingsFolder, string? controlSchemesFolder)
    {
        if (!StartPreset.TryLoad(bindingsFolder, out IReadOnlyList<string?> presets, out _))
        {
            return [];
        }

        List<PresetFile> found = [.. presets.OfType<string>()
            .Select(p => Find(p, bindingsFolder, controlSchemesFolder)).OfType<PresetFile>()
            .DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase)];
        return [.. found.Where(f => !f.BuiltIn), .. found.Where(f => f.BuiltIn)];
    }

    /// <summary>
    /// The game's <c>ControlSchemes</c> folder under <paramref name="gameDir"/>: the 4.0 client's (Odyssey, Horizons 4.0)
    /// first, then Horizons 3.8's; null when the game folder isn't set or has neither.
    /// </summary>
    public static string? ControlSchemesFor(string? gameDir)
    {
        foreach (string product in new[] { "edo", "edh" })
        {
            string? folder = ProductFolder.Detect(gameDir, product);
            string? schemes = folder == null ? null : Path.Combine(folder, ControlSchemesFolder);
            if (schemes != null && Directory.Exists(schemes))
            {
                return schemes;
            }
        }

        return null;
    }

    private static bool number(string digits, out int value) =>
        int.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out value);
}
