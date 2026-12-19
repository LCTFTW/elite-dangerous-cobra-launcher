using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace ed_min_launcher_gui;

/// <summary>
/// Controller brands and models by USB id (v0.12.1), from <c>devices.json</c> next to the exe: a name for a device the
/// game's list doesn't know. Brands by vendor id ("VKB device 0200"), models only where checked. Read-only. A missing or
/// broken file gives no names and a problem text.
/// </summary>
internal sealed class DeviceTable
{
    public const string FileName = "devices.json";

    /// <summary>The newest file format this build reads.</summary>
    public const int FormatVersion = 1;

    private static readonly Lazy<DeviceTable> Shipped = new(() => Load(Path.Combine(AppContext.BaseDirectory, FileName)));

    private readonly Dictionary<string, string> vendors;
    private readonly Dictionary<string, string> devices;

    private DeviceTable(Dictionary<string, string> vendors, Dictionary<string, string> devices, string? problem)
    {
        this.vendors = vendors;
        this.devices = devices;
        Problem = problem;
    }

    /// <summary>No names.</summary>
    public static DeviceTable Empty { get; } = new(new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), null);

    /// <summary>The table shipped next to the exe, read once per run.</summary>
    public static DeviceTable Real => Shipped.Value;

    /// <summary>Why the table is empty, or null.</summary>
    public string? Problem { get; }

    /// <summary>
    /// The name for an 8-digit id (vendor then product, as <c>.binds</c> files write it): the model when listed, else
    /// "&lt;brand&gt; device &lt;product id&gt;", else null.
    /// </summary>
    public string? Name(string id)
    {
        if (id.Length != 8)
        {
            return null;
        }

        return this.devices.GetValueOrDefault(id)
            ?? (this.vendors.GetValueOrDefault(id[..4]) is string brand ? brand + " device " + id[4..].ToUpperInvariant() : null);
    }

    /// <summary>Reads the table. Never throws.</summary>
    public static DeviceTable Load(string path)
    {
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (FileNotFoundException)
        {
            return empty(FileName + " is missing, so unknown devices show their ids.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return empty(FileName + " couldn't be read: " + ex.Message);
        }
    }

    /// <summary>Parses the table. Ids of the wrong length and blank names are left out.</summary>
    public static DeviceTable Parse(string text)
    {
        DevicesFile? file;
        try
        {
            file = JsonSerializer.Deserialize<DevicesFile>(text, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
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

        // A loop, not ToDictionary: ids that differ only in case would make that throw. The later one wins.
        static Dictionary<string, string> entries(Dictionary<string, string?>? source, int length)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string id, string? name) in source ?? [])
            {
                if (id.Length == length && !string.IsNullOrWhiteSpace(name))
                {
                    result[id] = name.Trim();
                }
            }

            return result;
        }

        return new DeviceTable(entries(file.Vendors, 4), entries(file.Devices, 8), null);
    }

    private static DeviceTable empty(string problem) =>
        new(new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), problem);

    private sealed class DevicesFile
    {
        [JsonPropertyName("version")] public int Version { get; init; }
        [JsonPropertyName("vendors")] public Dictionary<string, string?>? Vendors { get; init; }
        [JsonPropertyName("devices")] public Dictionary<string, string?>? Devices { get; init; }
    }
}

/// <summary>
/// The names Windows gives game controllers (v0.12.1), as its Game Controllers panel shows them: the <c>OEMName</c> under
/// <c>MediaProperties\PrivateProperties\Joystick\OEM\VID_xxxx&amp;PID_xxxx</c>, the user's hive first. Reads the real
/// registry: only the app uses it, tests pass their own lookup.
/// </summary>
internal static class WindowsDeviceNames
{
    private const string OemKey = @"System\CurrentControlSet\Control\MediaProperties\PrivateProperties\Joystick\OEM\";

    private static readonly Dictionary<string, string?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lock CacheLock = new();

    /// <summary>Windows' name for an 8-digit id, or null. Cached per run; never throws.</summary>
    public static string? Real(string id)
    {
        if (id.Length != 8 || !id.All(char.IsAsciiHexDigit))
        {
            return null;
        }

        lock (CacheLock)
        {
            if (Cache.TryGetValue(id, out string? cached))
            {
                return cached;
            }
        }

        string? name = null;
        string key = OemKey + "VID_" + id[..4].ToUpperInvariant() + "&PID_" + id[4..].ToUpperInvariant();
        foreach (RegistryKey root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using RegistryKey? oem = root.OpenSubKey(key);
                if (oem?.GetValue("OEMName") is string value && value.Trim().Length > 0)
                {
                    name = value.Trim();
                    break;
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
            {
                // Not readable: try the next hive.
            }
        }

        lock (CacheLock)
        {
            Cache[id] = name;
        }

        return name;
    }
}
