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
    [JsonPropertyName("autoRunDelay")] public int AutoRunDelay { get; init; } = 5;
    /// <summary><c>system</c>, <c>light</c> or <c>dark</c> (see <see cref="ColorModes"/>). Applied at startup.</summary>
    [JsonPropertyName("colorMode")] public string ColorMode { get; init; } = ColorModes.System;
    /// <summary>Mask min-ed-launcher's login tokens (ServerToken and similar) in the console.</summary>
    [JsonPropertyName("hideTokens")] public bool HideTokens { get; init; } = true;
    /// <summary>Append everything the console shows to a log file (see <see cref="ConsoleLog"/>).</summary>
    [JsonPropertyName("logToFile")] public bool LogToFile { get; init; }
    /// <summary>Main window zoom, 1.0 = the designed layout at the current Windows scale. Clamped when used, never on load.</summary>
    [JsonPropertyName("windowZoom")] public double WindowZoom { get; init; } = 1.0;
    /// <summary>Main window left edge in screen pixels; null = Windows' default position.</summary>
    [JsonPropertyName("windowLeft")] public int? WindowLeft { get; init; }
    /// <summary>Main window top edge in screen pixels; null = Windows' default position.</summary>
    [JsonPropertyName("windowTop")] public int? WindowTop { get; init; }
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
    [JsonPropertyName("CmdrIndex")] public int? CmdrIndex { get; init; }
    /// <summary><c>edo</c>, <c>edh4</c>, <c>edh</c> or null.</summary>
    [JsonPropertyName("product")] public string? Product { get; init; }
    [JsonPropertyName("vr")] public bool Vr { get; init; }
    [JsonPropertyName("AutoRestart")] public bool AutoRestart { get; init; }
    [JsonPropertyName("RestartDelay")] public int RestartDelay { get; init; } = 5;
    /// <summary>Launch with <c>/steam</c> instead of <c>/frontier</c> when the GUI was started by Steam.</summary>
    [JsonPropertyName("steamCompatible")] public bool SteamCompatible { get; init; }
    /// <summary>
    /// v0.4: logs in with the Steam account instead of a CMDR (<see cref="CmdrIndex"/> is null). Only works when the GUI
    /// was started by Steam. Saved with <see cref="SteamCompatible"/> true too, so v0.3 uses Steam for it as well.
    /// </summary>
    [JsonPropertyName("steamAccount")] public bool SteamAccount { get; init; }
    /// <summary>Extra min-ed-launcher arguments, appended after the GUI's own (see <see cref="LaunchArgs.SplitExtra"/>).</summary>
    [JsonPropertyName("extraArgs")] public string ExtraArgs { get; init; } = "";
    /// <summary>Bindings set linked in for this profile's launches (see <see cref="OptionsSwap"/>); <c>""</c> = don't switch.</summary>
    [JsonPropertyName("bindingsSet")] public string BindingsSet { get; init; } = "";
    /// <summary>Graphics set linked in for this profile's launches, like <see cref="BindingsSet"/>; <c>""</c> = don't switch.</summary>
    [JsonPropertyName("graphicsSet")] public string GraphicsSet { get; init; } = "";

    /// <summary>The set of <paramref name="kind"/> this profile uses (<c>""</c> = don't switch).</summary>
    public string OptionsSet(OptionsKind kind) => kind.OurName == OptionsKind.Graphics.OurName ? GraphicsSet : BindingsSet;

    /// <summary>A copy that uses <paramref name="set"/> for <paramref name="kind"/>.</summary>
    public Profile WithOptionsSet(OptionsKind kind, string set) =>
        kind.OurName == OptionsKind.Graphics.OurName ? this with { GraphicsSet = set } : this with { BindingsSet = set };
}
