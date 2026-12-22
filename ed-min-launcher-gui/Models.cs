using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ed_min_launcher_gui;

// The JSON names are fixed by existing user files (see docs/data.md). Mixed casing is intentional.

/// <summary>gui_settings.json</summary>
internal sealed record AppConfig
{
    [JsonPropertyName("dryRun")] public bool DryRun { get; init; }
    [JsonPropertyName("minEdLauncherExecutable")] public string MinEdLauncherExecutable { get; init; } = "";
    [JsonPropertyName("gameDir")] public string GameDir { get; init; } = "";
    [JsonPropertyName("autoRun")] public bool AutoRun { get; init; }
    [JsonPropertyName("autoClose")] public bool AutoClose { get; init; }
    [JsonPropertyName("lastProfileId")] public int? LastProfileId { get; init; }
    /// <summary>v0.10: the CMDR of the last launch (see <see cref="LaunchAccount.Remembered"/>); null with the Steam account.</summary>
    [JsonPropertyName("lastCmdrIndex")] public int? LastCmdrIndex { get; init; }
    /// <summary>v0.10: the last launch used the Steam account.</summary>
    [JsonPropertyName("lastSteamAccount")] public bool LastSteamAccount { get; init; }
    [JsonPropertyName("autoRunDelay")] public int AutoRunDelay { get; init; } = 5;
    /// <summary><c>system</c>, <c>light</c> or <c>dark</c> (see <see cref="ColorModes"/>). Applied at startup.</summary>
    [JsonPropertyName("colorMode")] public string ColorMode { get; init; } = ColorModes.System;
    /// <summary>Mask min-ed-launcher's login tokens (ServerToken and similar) and, from v0.14, the account's name, email and Steam ID in the console.</summary>
    [JsonPropertyName("hideTokens")] public bool HideTokens { get; init; } = true;
    /// <summary>Append everything the console shows to a log file (see <see cref="ConsoleLog"/>).</summary>
    [JsonPropertyName("logToFile")] public bool LogToFile { get; init; }
    /// <summary>Main window zoom, 1.0 = the designed layout at the current Windows scale. Clamped when used, never on load.</summary>
    [JsonPropertyName("windowZoom")] public double WindowZoom { get; init; } = 1.0;
    /// <summary>Main window left edge in screen pixels; null = Windows' default position.</summary>
    [JsonPropertyName("windowLeft")] public int? WindowLeft { get; init; }
    /// <summary>Main window top edge in screen pixels; null = Windows' default position.</summary>
    [JsonPropertyName("windowTop")] public int? WindowTop { get; init; }
    /// <summary>
    /// v0.6: the Companion apps tab's global switch. Off by default; adding the first app to an empty list switches it on.
    /// </summary>
    [JsonPropertyName("companionAppsEnabled")] public bool CompanionAppsEnabled { get; init; }
    /// <summary>v0.9: check for Cobra Launcher and min-ed-launcher updates at start, at most once a day. On when missing.</summary>
    [JsonPropertyName("checkForUpdates")] public bool CheckForUpdates { get; init; } = true;
    /// <summary>v0.9: when the last update check worked; null = never. Only the start-up check reads it.</summary>
    [JsonPropertyName("lastUpdateCheck")] public DateTimeOffset? LastUpdateCheck { get; init; }
    /// <summary>
    /// v0.12.1: the user's own names for controller devices, by the device as <c>.binds</c> files write it (an id such as
    /// <c>231D0200</c>, or the game's name). Empty when missing.
    /// </summary>
    [JsonPropertyName("deviceNames")] public NameMap DeviceNames { get; init; } = NameMap.Empty;
    /// <summary>
    /// v0.12.3: the Primary bindings tab's list, by action id (a control's game name; for an axis paired with its
    /// buttons, the pair's first control). Null (missing or not a list) means the shipped defaults.
    /// </summary>
    [JsonPropertyName("primaryControls")] public NameList? PrimaryControls { get; init; }
}

/// <summary>One entry of gui_companions.json (v0.6): an exe the GUI starts around a launch.</summary>
internal sealed record CompanionApp
{
    public const string PreLaunchMode = "preLaunch";
    public const string ParallelMode = "parallel";

    [JsonPropertyName("id")] public int Id { get; init; }
    [JsonPropertyName("name")] public string Name { get; init; } = "";
    /// <summary>Full path to the <c>.exe</c>.</summary>
    [JsonPropertyName("path")] public string Path { get; init; } = "";
    /// <summary>Split like <see cref="Profile.ExtraArgs"/>; may hold <c>{gameDir}</c> and <c>{productDir}</c> (see <see cref="CompanionArgs"/>).</summary>
    [JsonPropertyName("args")] public string Args { get; init; } = "";
    /// <summary><see cref="PreLaunchMode"/> or <see cref="ParallelMode"/>; case-insensitive, anything else means parallel.</summary>
    [JsonPropertyName("mode")] public string Mode { get; init; } = ParallelMode;
    /// <summary>Close it at the end of the launch if the launch started it. Ignored for pre-launch apps.</summary>
    [JsonPropertyName("killOnQuit")] public bool KillOnQuit { get; init; } = true;
    /// <summary>Pre-ticked in profiles that switch companion apps on.</summary>
    [JsonPropertyName("defaultOn")] public bool DefaultOn { get; init; }

    /// <summary>Run and wait for it before each run, instead of starting it alongside the game.</summary>
    [JsonIgnore] public bool IsPreLaunch => string.Equals(Mode, PreLaunchMode, StringComparison.OrdinalIgnoreCase);
}

/// <summary>One entry of gui_cmdrs.json. <see cref="Alias"/> is the min-ed-launcher <c>/frontier</c> name.</summary>
internal sealed record Cmdr
{
    [JsonPropertyName("index")] public int Index { get; init; }
    [JsonPropertyName("username")] public string Username { get; init; } = "";
    [JsonPropertyName("alias")] public string Alias { get; init; } = "";
}

/// <summary>One entry of gui_profiles.json. <see cref="CmdrIndex"/> refers to <see cref="Cmdr.Index"/>.</summary>
internal sealed record Profile
{
    [JsonPropertyName("id")] public int Id { get; init; }
    [JsonPropertyName("name")] public string Name { get; init; } = "";
    /// <summary>v0.10: the preferred CMDR, which clicking the profile pre-selects; the selected CMDR launches (null = none).</summary>
    [JsonPropertyName("CmdrIndex")] public int? CmdrIndex { get; init; }
    /// <summary><c>edo</c>, <c>edh4</c>, <c>edh</c> or null.</summary>
    [JsonPropertyName("product")] public string? Product { get; init; }
    [JsonPropertyName("vr")] public bool Vr { get; init; }
    [JsonPropertyName("AutoRestart")] public bool AutoRestart { get; init; }
    [JsonPropertyName("RestartDelay")] public int RestartDelay { get; init; } = 5;
    /// <summary>
    /// v0.3–v0.9: launch with <c>/steam</c> instead of <c>/frontier</c> when the GUI was started by Steam. Ignored from
    /// v0.10 (the Steam account is its own CMDR entry) but kept when a profile is saved, for older versions.
    /// </summary>
    [JsonPropertyName("steamCompatible")] public bool SteamCompatible { get; init; }
    /// <summary>
    /// v0.4: logs in with the Steam account instead of a CMDR (<see cref="CmdrIndex"/> is null). Only works when the GUI
    /// was started by Steam. Saved with <see cref="SteamCompatible"/> true too, so v0.3 uses Steam for it as well.
    /// v0.10: the preferred CMDR is the Steam account (pre-selects it, like <see cref="CmdrIndex"/>).
    /// </summary>
    [JsonPropertyName("steamAccount")] public bool SteamAccount { get; init; }
    /// <summary>Extra min-ed-launcher arguments, appended after the GUI's own (see <see cref="LaunchArgs.SplitExtra"/>).</summary>
    [JsonPropertyName("extraArgs")] public string ExtraArgs { get; init; } = "";
    /// <summary>Bindings set linked in for this profile's launches (see <see cref="OptionsSwap"/>); <c>""</c> = don't switch.</summary>
    [JsonPropertyName("bindingsSet")] public string BindingsSet { get; init; } = "";
    /// <summary>Graphics set linked in for this profile's launches, like <see cref="BindingsSet"/>; <c>""</c> = don't switch.</summary>
    [JsonPropertyName("graphicsSet")] public string GraphicsSet { get; init; } = "";
    /// <summary>v0.6: start this profile's ticked companion apps (also needs <see cref="AppConfig.CompanionAppsEnabled"/>).</summary>
    [JsonPropertyName("companionApps")] public bool CompanionApps { get; init; }
    /// <summary>v0.6: the ticked <see cref="CompanionApp.Id"/>s. Ids that don't exist are ignored.</summary>
    [JsonPropertyName("companionAppIds")] public IdList CompanionAppIds { get; init; } = [];
    /// <summary>v0.6: the product folder for <c>{productDir}</c>; <c>""</c> = detect (see <see cref="ProductFolder"/>).</summary>
    [JsonPropertyName("productDir")] public string ProductDir { get; init; } = "";

    /// <summary>The set of <paramref name="kind"/> this profile uses (<c>""</c> = don't switch).</summary>
    public string OptionsSet(OptionsKind kind) => kind.OurName == OptionsKind.Graphics.OurName ? GraphicsSet : BindingsSet;

    /// <summary>A copy that uses <paramref name="set"/> for <paramref name="kind"/>.</summary>
    public Profile WithOptionsSet(OptionsKind kind, string set) =>
        kind.OurName == OptionsKind.Graphics.OurName ? this with { GraphicsSet = set } : this with { BindingsSet = set };
}

/// <summary>
/// A read-only int list with value equality, so a record that holds one (<see cref="Profile.CompanionAppIds"/>) still
/// compares by value. A plain array or list would make two equal profiles unequal. Saved as a JSON array.
/// </summary>
[CollectionBuilder(typeof(IdList), nameof(Create))]
[JsonConverter(typeof(IdListConverter))]
internal sealed class IdList : IReadOnlyList<int>, IEquatable<IdList>
{
    private readonly int[] items;

    private IdList(int[] items) => this.items = items;

    public static IdList Create(ReadOnlySpan<int> items) => new(items.ToArray());

    public int Count => items.Length;
    public int this[int index] => items[index];

    public bool Equals(IdList? other) => other is not null && items.AsSpan().SequenceEqual(other.items);
    public override bool Equals(object? obj) => Equals(obj as IdList);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (int item in items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }

    public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
}

/// <summary>
/// A read-only string-to-string map with value equality (v0.12.1), so <see cref="AppConfig"/> still compares by value.
/// Keys are case-insensitive; empty keys and names are dropped. Saved as a JSON object, sorted by key; a JSON null or
/// anything that isn't an object of strings reads as empty.
/// </summary>
[JsonConverter(typeof(NameMapConverter))]
internal sealed class NameMap : IReadOnlyDictionary<string, string>, IEquatable<NameMap>
{
    private readonly SortedDictionary<string, string> items;

    private NameMap(SortedDictionary<string, string> items) => this.items = items;

    public static NameMap Empty { get; } = new(new(StringComparer.OrdinalIgnoreCase));

    /// <summary>The entries, trimmed; blank keys or names are left out, and a later key wins over an earlier one.</summary>
    public static NameMap Create(IEnumerable<KeyValuePair<string, string>> entries)
    {
        var items = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string name) in entries)
        {
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(name))
            {
                items[key.Trim()] = name.Trim();
            }
        }

        return new(items);
    }

    /// <summary>This map with <paramref name="key"/> set to <paramref name="name"/>, or removed when the name is blank.</summary>
    public NameMap With(string key, string? name) =>
        Create(this.items.Where(e => !string.Equals(e.Key, key.Trim(), StringComparison.OrdinalIgnoreCase))
            .Append(new KeyValuePair<string, string>(key, name ?? "")));

    public int Count => this.items.Count;
    public string this[string key] => this.items[key];
    public IEnumerable<string> Keys => this.items.Keys;
    public IEnumerable<string> Values => this.items.Values;
    public bool ContainsKey(string key) => this.items.ContainsKey(key);
    public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out string value) => this.items.TryGetValue(key, out value);

    public bool Equals(NameMap? other) =>
        other is not null && other.Count == Count && this.items.All(e => other.TryGetValue(e.Key, out string? v) && string.Equals(v, e.Value, StringComparison.Ordinal));

    public override bool Equals(object? obj) => Equals(obj as NameMap);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach ((string key, string value) in this.items)
        {
            hash.Add(key, StringComparer.OrdinalIgnoreCase);
            hash.Add(value);
        }

        return hash.ToHashCode();
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => this.items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => this.items.GetEnumerator();
}

internal sealed class NameMapConverter : JsonConverter<NameMap>
{
    public override bool HandleNull => true;

    public override NameMap Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            reader.Skip();
            return NameMap.Empty;
        }

        var entries = new List<KeyValuePair<string, string>>();
        using JsonDocument doc = JsonDocument.ParseValue(ref reader);
        foreach (JsonProperty property in doc.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                entries.Add(new(property.Name, property.Value.GetString()!));
            }
        }

        return NameMap.Create(entries);
    }

    public override void Write(Utf8JsonWriter writer, NameMap value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach ((string key, string name) in value)
        {
            writer.WriteString(key, name);
        }

        writer.WriteEndObject();
    }
}

/// <summary>
/// A read-only string list with value equality (v0.12.3), so <see cref="AppConfig"/> still compares by value. Blank
/// entries and repeats are dropped (case-sensitive, like the game's control names). Saved as a JSON array; anything
/// that isn't an array reads as null, and non-string items are left out.
/// </summary>
[JsonConverter(typeof(NameListConverter))]
internal sealed class NameList : IReadOnlyList<string>, IEquatable<NameList>
{
    private readonly string[] items;

    private NameList(string[] items) => this.items = items;

    public static NameList Create(IEnumerable<string?> items) =>
        new([.. items.Select(i => i?.Trim()).OfType<string>().Where(i => i.Length > 0).Distinct(StringComparer.Ordinal)]);

    public int Count => items.Length;
    public string this[int index] => items[index];

    public bool Equals(NameList? other) => other is not null && items.AsSpan().SequenceEqual(other.items);
    public override bool Equals(object? obj) => Equals(obj as NameList);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (string item in items)
        {
            hash.Add(item, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
}

internal sealed class NameListConverter : JsonConverter<NameList>
{
    public override NameList? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            reader.Skip();
            return null;
        }

        using JsonDocument doc = JsonDocument.ParseValue(ref reader);
        return NameList.Create(doc.RootElement.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()));
    }

    public override void Write(Utf8JsonWriter writer, NameList value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (string item in value)
        {
            writer.WriteStringValue(item);
        }

        writer.WriteEndArray();
    }
}

internal sealed class IdListConverter : JsonConverter<IdList>
{
    /// <summary>Another type than an array gives an empty list and items that aren't ids are skipped: one bad value mustn't cost every profile (v0.13.2).</summary>
    public override IdList Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            reader.Skip();
            return [];
        }

        using JsonDocument doc = JsonDocument.ParseValue(ref reader);
        var ids = new List<int>();
        foreach (JsonElement item in doc.RootElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int id))
            {
                ids.Add(id);
            }
        }

        return [.. ids];
    }

    public override void Write(Utf8JsonWriter writer, IdList value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.ToArray(), options);
}
