using System.Text.RegularExpressions;

namespace ed_min_launcher_gui;

/// <summary>Bindings in plain words (v0.12): "Keyboard: Left Shift + A", "Gamepad: LB", "Saitek X52: Button 5".</summary>
internal static class BindingText
{
    private static readonly Regex WordBreak = new("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|_+", RegexOptions.CultureInvariant);
    private static readonly Regex Hat = new("^POV([0-9]+)(Up|Down|Left|Right)$", RegexOptions.CultureInvariant);
    private static readonly Regex Axis = new("^([A-Z]+)Axis$", RegexOptions.CultureInvariant);

    /// <summary>Gamepad keys with Xbox labels (v0.12.1, decision: Xbox only).</summary>
    private static readonly Dictionary<string, string> GamePad = new(StringComparer.Ordinal)
    {
        ["FaceDown"] = "A",
        ["FaceRight"] = "B",
        ["FaceLeft"] = "X",
        ["FaceUp"] = "Y",
        ["LBumper"] = "LB",
        ["RBumper"] = "RB",
        ["LTrigger"] = "LT",
        ["RTrigger"] = "RT",
        ["LThumb"] = "Left stick press",
        ["RThumb"] = "Right stick press",
        ["LStickX"] = "Left stick X",
        ["LStickY"] = "Left stick Y",
        ["RStickX"] = "Right stick X",
        ["RStickY"] = "Right stick Y",
        ["DPadUp"] = "D-pad up",
        ["DPadDown"] = "D-pad down",
        ["DPadLeft"] = "D-pad left",
        ["DPadRight"] = "D-pad right",
        ["Back"] = "View",
        ["Start"] = "Menu",
    };

    /// <summary>A button binding: the device, then the modifiers and the key joined with " + ".</summary>
    public static string Describe(Binding binding, DeviceNames devices)
    {
        string device = devices.Describe(binding.Input);
        IEnumerable<string> modifiers = binding.Modifiers.Select(m => devices.Describe(m) == device ? devices.KeyName(m) : devices.Describe(m) + " " + devices.KeyName(m));
        return device + ": " + string.Join(" + ", modifiers.Append(devices.KeyName(binding.Input)));
    }

    /// <summary>An axis binding: the device and the axis, and " (inverted)" when it is.</summary>
    public static string Describe(AxisBinding axis, DeviceNames devices) =>
        devices.Describe(axis.Input) + ": " + devices.KeyName(axis.Input) + (axis.Inverted ? " (inverted)" : "");

    /// <summary>
    /// A key in plain words: the device prefix dropped and the name split (<c>Key_LeftShift</c> → "Left Shift"), gamepad
    /// keys with Xbox labels (<c>GamePad_LBumper</c> → "LB"), joystick keys named (v0.12.1: <c>Joy_5</c> → "Button 5",
    /// <c>Joy_POV1Up</c> → "Hat 1 up", <c>Joy_RZAxis</c> → "RZ axis", <c>Neg_Joy_XAxis</c> → "X axis −").
    /// </summary>
    public static string Key(string key)
    {
        (key, string sign) = SplitSign(key);
        int underscore = key.IndexOf('_');
        string prefix = underscore > 0 ? key[..underscore] : "";
        string rest = underscore > 0 ? key[(underscore + 1)..] : key;
        if (rest.Length == 0)
        {
            return key + sign;
        }

        string words;
        if (prefix == "GamePad" && GamePad.TryGetValue(rest, out string? label))
        {
            words = label;
        }
        else if ((prefix is "Joy" or "Mouse") && rest.All(char.IsAsciiDigit))
        {
            words = "Button " + rest;
        }
        else if (prefix == "Joy" && Hat.Match(rest) is { Success: true } hat)
        {
            words = "Hat " + hat.Groups[1].Value + " " + hat.Groups[2].Value.ToLowerInvariant();
        }
        else if (prefix == "Mouse" && rest == "ZAxis")
        {
            words = "Wheel";
        }
        else if ((prefix is "Joy" or "Mouse") && Axis.Match(rest) is { Success: true } axis)
        {
            words = axis.Groups[1].Value + " axis";
        }
        else
        {
            words = Words(rest);
        }

        return words + sign;
    }

    /// <summary>A half-axis key without its <c>Pos_</c>/<c>Neg_</c> prefix, and the sign that stands for it (" +", " −" or "").</summary>
    public static (string Key, string Sign) SplitSign(string key) =>
        key.StartsWith("Pos_", StringComparison.Ordinal) ? (key[4..], " +")
        : key.StartsWith("Neg_", StringComparison.Ordinal) ? (key[4..], " −")
        : (key, "");

    /// <summary>A name split into words at case changes and underscores ("ThrustMasterWarthog" → "Thrust Master Warthog").</summary>
    public static string Words(string name) => WordBreak.Replace(name, " ").Trim();
}
