using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ed_min_launcher_gui;

/// <summary>
/// Device names for bindings (v0.12): a <c>.binds</c> file names a device by the name in the game's
/// <c>DeviceMappings.xml</c> (<c>GamePad</c>, <c>ThrustMasterWarthogJoystick</c>) or by its vendor and product id
/// (<c>231D0200</c>), which that file maps to a name where it knows the device.
/// </summary>
internal sealed class DeviceNames
{
    /// <summary>The game's device list, in its <c>ControlSchemes</c> folder.</summary>
    public const string FileName = "DeviceMappings.xml";

    private readonly Dictionary<string, string> byId;

    private DeviceNames(Dictionary<string, string> byId) => this.byId = byId;

    /// <summary>No device list: devices show by their own names or ids.</summary>
    public static DeviceNames None { get; } = new(new(StringComparer.OrdinalIgnoreCase));

    /// <summary>Reads <c>DeviceMappings.xml</c> from <paramref name="controlSchemesFolder"/>; <see cref="None"/> when it can't.</summary>
    public static DeviceNames Load(string? controlSchemesFolder)
    {
        if (controlSchemesFolder == null)
        {
            return None;
        }

        try
        {
            return Parse(StartPreset.ReadShared(Path.Combine(controlSchemesFolder, FileName)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return None;
        }
    }

    /// <summary>Parses the device list: each element of the root is a device, with its PID/VID and alternatives.</summary>
    public static DeviceNames Parse(string text)
    {
        var byId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        XDocument doc;
        try
        {
            using var reader = XmlReader.Create(new StringReader(text), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            doc = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return None;
        }

        foreach (XElement device in doc.Root?.Elements() ?? [])
        {
            string name = device.Name.LocalName;
            foreach (XElement ids in new[] { device }.Concat(device.Elements("Alternative")))
            {
                string vid = ((string?)ids.Element("VID") ?? "").Trim();
                string pid = ((string?)ids.Element("PID") ?? "").Trim();
                if (vid.Length > 0 && pid.Length > 0)
                {
                    byId.TryAdd(vid + pid, name);
                }
            }
        }

        return new DeviceNames(byId);
    }

    /// <summary>The device's readable name: "Keyboard", "Mouse", "Gamepad", a known device's name split into words, or "Device &lt;id&gt;".</summary>
    public string Describe(InputKey input)
    {
        if (input.Key.StartsWith("GamePad_", StringComparison.Ordinal))
        {
            return "Gamepad";
        }

        string device = input.Device;
        if (device is "Keyboard" or "Mouse")
        {
            return device;
        }

        string? name = this.byId.GetValueOrDefault(device) ?? (Regex.IsMatch(device, "^[0-9A-Fa-f]{8}$") ? null : device);
        return name == null ? "Device " + device : name == "GamePad" ? "Gamepad" : BindingText.Words(name);
    }
}

/// <summary>Bindings in plain words (v0.12): "Keyboard: Left Shift + A", "Gamepad: L Bumper", "Saitek X52: Button 5".</summary>
internal static class BindingText
{
    private static readonly Regex WordBreak = new("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|_+", RegexOptions.CultureInvariant);

    /// <summary>A button binding: the device, then the modifiers and the key joined with " + ".</summary>
    public static string Describe(Binding binding, DeviceNames devices)
    {
        string device = devices.Describe(binding.Input);
        IEnumerable<string> modifiers = binding.Modifiers.Select(m => devices.Describe(m) == device ? Key(m.Key) : devices.Describe(m) + " " + Key(m.Key));
        return device + ": " + string.Join(" + ", modifiers.Append(Key(binding.Input.Key)));
    }

    /// <summary>An axis binding: the device and the axis, and " (inverted)" when it is.</summary>
    public static string Describe(AxisBinding axis, DeviceNames devices) =>
        devices.Describe(axis.Input) + ": " + Key(axis.Input.Key) + (axis.Inverted ? " (inverted)" : "");

    /// <summary>
    /// A key in plain words: the device prefix dropped and the name split (<c>Key_LeftShift</c> → "Left Shift",
    /// <c>GamePad_LBumper</c> → "L Bumper", <c>Joy_5</c> → "Button 5", <c>Joy_RZAxis</c> → "RZ Axis",
    /// <c>Neg_Joy_XAxis</c> → "X Axis −"). v0.12.1 names gamepad and joystick keys properly.
    /// </summary>
    public static string Key(string key)
    {
        string sign = "";
        if (key.StartsWith("Pos_", StringComparison.Ordinal))
        {
            sign = " +";
            key = key[4..];
        }
        else if (key.StartsWith("Neg_", StringComparison.Ordinal))
        {
            sign = " −";
            key = key[4..];
        }

        int underscore = key.IndexOf('_');
        string prefix = underscore > 0 ? key[..underscore] : "";
        string rest = underscore > 0 ? key[(underscore + 1)..] : key;
        if (rest.Length == 0)
        {
            return key + sign;
        }

        string words = (prefix is "Joy" or "Mouse") && rest.All(char.IsAsciiDigit) ? "Button " + rest : Words(rest);
        return words + sign;
    }

    /// <summary>A name split into words at case changes and underscores ("ThrustMasterWarthog" → "Thrust Master Warthog").</summary>
    public static string Words(string name) => WordBreak.Replace(name, " ").Trim();
}
