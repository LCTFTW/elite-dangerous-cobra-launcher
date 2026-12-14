using System.Reflection;

namespace ed_min_launcher_gui;

/// <summary>The version shown on Configuration → General and in the console's first line (the title bar until v0.8.1).</summary>
internal static class AppVersion
{
    /// <summary>"v0.4.0" for this build.</summary>
    public static string Current =>
        Display(typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>
    /// "v" + <paramref name="informationalVersion"/> without the "+&lt;git hash&gt;" suffix the SDK adds, or "" when
    /// there is none.
    /// </summary>
    public static string Display(string? informationalVersion)
    {
        string version = (informationalVersion ?? "").Trim();
        int plus = version.IndexOf('+');
        if (plus >= 0)
        {
            version = version[..plus];
        }

        return version.Length == 0 ? "" : "v" + version;
    }
}
