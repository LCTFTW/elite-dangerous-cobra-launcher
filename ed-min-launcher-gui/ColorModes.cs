namespace ed_min_launcher_gui;

/// <summary>The <c>colorMode</c> setting: <c>system</c>, <c>light</c> or <c>dark</c>, case-insensitive; anything else means system.</summary>
internal static class ColorModes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    /// <summary>In the order of the Config tab's combo box.</summary>
    public static readonly IReadOnlyList<string> All = [System, Light, Dark];

    /// <summary>One of <see cref="All"/>: the value lower-cased, or <see cref="System"/> if it's missing or unknown.</summary>
    public static string Normalize(string? value) =>
        All.FirstOrDefault(m => m.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? System;

    /// <summary>The WinForms colour mode for the setting. Light is WinForms' "Classic".</summary>
    public static SystemColorMode Parse(string? value) => Normalize(value) switch
    {
        Light => SystemColorMode.Classic,
        Dark => SystemColorMode.Dark,
        _ => SystemColorMode.System,
    };
}
