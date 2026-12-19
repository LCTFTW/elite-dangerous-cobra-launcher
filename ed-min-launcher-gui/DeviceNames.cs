using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ed_min_launcher_gui;

/// <summary>
/// Device names for bindings (v0.12): a <c>.binds</c> file names a device by the name in the game's
/// <c>DeviceMappings.xml</c> (<c>GamePad</c>, <c>ThrustMasterWarthogJoystick</c>) or by its vendor and product id
/// (<c>231D0200</c>), which that file maps to a name where it knows the device. v0.12.1 adds the game's per-device
/// button names (<see cref="ButtonMaps"/>).
/// </summary>
internal sealed class DeviceNames
{
    /// <summary>The game's device list, in its <c>ControlSchemes</c> folder.</summary>
    public const string FileName = "DeviceMappings.xml";

    /// <summary>The Steam Input virtual pad's id: it sends <c>GamePad_</c> keys.</summary>
    public const string SteamInputPad = "28DE11FF";

    private static readonly Regex RawId = new("^[0-9A-Fa-f]{8}$", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, string> byId;
    private readonly ButtonMaps buttons;

    private DeviceNames(Dictionary<string, string> byId, ButtonMaps buttons)
    {
        this.byId = byId;
        this.buttons = buttons;
    }

    /// <summary>No device list: devices show by their own names or ids.</summary>
    public static DeviceNames None { get; } = new(new(StringComparer.OrdinalIgnoreCase), ButtonMaps.None);

    /// <summary>
    /// Reads <c>DeviceMappings.xml</c> from <paramref name="controlSchemesFolder"/> and the button names from it and from
    /// <paramref name="bindingsFolder"/>; what can't be read is left out. Never throws.
    /// </summary>
    public static DeviceNames Load(string? controlSchemesFolder, string? bindingsFolder = null)
    {
        DeviceNames devices = None;
        if (controlSchemesFolder != null)
        {
            try
            {
                devices = Parse(StartPreset.ReadShared(Path.Combine(controlSchemesFolder, FileName)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // No list: ids stay ids.
            }
        }

        return devices.With(ButtonMaps.Load(controlSchemesFolder, bindingsFolder));
    }

    /// <summary>Parses the device list: each element of the root is a device, with its PID/VID and alternatives.</summary>
    public static DeviceNames Parse(string text)
    {
        var byId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        XDocument? doc = ButtonMaps.ParseXml(text);
        if (doc == null)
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

        return new DeviceNames(byId, ButtonMaps.None);
    }

    /// <summary>These names with <paramref name="buttons"/> as the button names.</summary>
    public DeviceNames With(ButtonMaps buttons) => new(this.byId, buttons);

    /// <summary>The game's name for a device: its own when the file uses one, else the device list's for its id, else null.</summary>
    public string? GameName(string device) =>
        this.byId.GetValueOrDefault(device) ?? (RawId.IsMatch(device) || device is "Keyboard" or "Mouse" ? null : device);

    /// <summary>
    /// The device's readable name: "Keyboard", "Mouse", "Gamepad" ("Gamepad (Steam Input)" for Steam's virtual pad), a
    /// known device's name split into words, or "Device &lt;id&gt;".
    /// </summary>
    public string Describe(InputKey input)
    {
        string device = input.Device;
        if (input.Key.StartsWith("GamePad_", StringComparison.Ordinal))
        {
            return string.Equals(device, SteamInputPad, StringComparison.OrdinalIgnoreCase) ? "Gamepad (Steam Input)" : "Gamepad";
        }

        if (device is "Keyboard" or "Mouse")
        {
            return device;
        }

        string? name = GameName(device);
        return name == null ? "Device " + device : name == "GamePad" ? "Gamepad" : BindingText.Words(name);
    }

    /// <summary>The key's name: the game's button name for the device when it has one (v0.12.1), else <see cref="BindingText.Key"/>.</summary>
    public string KeyName(InputKey input)
    {
        (string key, string sign) = BindingText.SplitSign(input.Key);
        return GameName(input.Device) is string device && this.buttons.Name(device, key) is string name
            ? name + sign
            : BindingText.Key(input.Key);
    }
}

/// <summary>
/// The game's per-device button names (v0.12.1): <c>DeviceButtonMaps\&lt;device&gt;.buttonMap</c> in its
/// <c>ControlSchemes</c> folder and in the bindings folder, <c>&lt;Root&gt;&lt;Joy_1&gt;Trigger&lt;/Joy_1&gt;&lt;/Root&gt;</c>, for
/// devices the game's list names. The bindings folder's names win. Read-only.
/// </summary>
internal sealed class ButtonMaps
{
    public const string FolderName = "DeviceButtonMaps";
    public const string Extension = ".buttonMap";

    private readonly Dictionary<string, Dictionary<string, string>> byDevice;

    private ButtonMaps(Dictionary<string, Dictionary<string, string>> byDevice) => this.byDevice = byDevice;

    /// <summary>No button names.</summary>
    public static ButtonMaps None { get; } = new(new(StringComparer.OrdinalIgnoreCase));

    /// <summary>The name the files give <paramref name="key"/> (without <c>Pos_</c>/<c>Neg_</c>) on the game's device <paramref name="device"/>, or null.</summary>
    public string? Name(string device, string key) =>
        this.byDevice.TryGetValue(device, out Dictionary<string, string>? keys) ? keys.GetValueOrDefault(key) : null;

    /// <summary>Reads the files of both folders (either may be null); files that can't be read or parsed are skipped. Never throws.</summary>
    public static ButtonMaps Load(string? controlSchemesFolder, string? bindingsFolder)
    {
        var byDevice = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (string? folder in new[] { controlSchemesFolder, bindingsFolder })
        {
            if (folder == null)
            {
                continue;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(Path.Combine(folder, FolderName), "*" + Extension);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (string file in files.Where(f => f.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase))
            {
                Dictionary<string, string>? names;
                try
                {
                    names = Parse(StartPreset.ReadShared(file));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                if (names == null)
                {
                    continue;
                }

                string device = Path.GetFileNameWithoutExtension(file);
                if (!byDevice.TryGetValue(device, out Dictionary<string, string>? keys))
                {
                    byDevice[device] = keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                foreach ((string key, string name) in names)
                {
                    keys[key] = name;
                }
            }
        }

        return new ButtonMaps(byDevice);
    }

    /// <summary>
    /// One file's names: each child of the root, element name = key, text = name. Empty names and the game's icon names
    /// (<c>[x360A]</c>) are left out. Null when it isn't XML.
    /// </summary>
    public static Dictionary<string, string>? Parse(string text)
    {
        XDocument? doc = ParseXml(text);
        if (doc?.Root == null)
        {
            return null;
        }

        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (XElement element in doc.Root.Elements())
        {
            string name = element.Value.Trim();
            if (name.Length > 0 && !(name.StartsWith('[') && name.EndsWith(']')))
            {
                names[element.Name.LocalName] = name;
            }
        }

        return names;
    }

    /// <summary>XML without DTDs or outside references, or null when it doesn't parse.</summary>
    internal static XDocument? ParseXml(string text)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(text), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return null;
        }
    }
}
