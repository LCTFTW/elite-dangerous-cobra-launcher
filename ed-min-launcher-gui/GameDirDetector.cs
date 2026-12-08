using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace ed_min_launcher_gui;

/// <summary>
/// Finds the Elite Dangerous install folder: Steam libraries, then Epic, then the Frontier launcher.
/// The first folder that exists wins. Read-only: it never writes anything, and every failure
/// (missing registry key, unreadable or malformed file) just skips that source.
/// </summary>
internal static class GameDirDetector
{
    public const string LauncherExe = "MinEdLauncher.exe";

    private const string SteamAppId = "359320";
    private const string SteamDefaultInstallDir = "Elite Dangerous";

    /// <summary>The game folder, or null if none was found. Reads the registry, ProgramData and Program Files.</summary>
    public static string? Detect()
    {
        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string?[] steamRootCandidates =
        [
            Try(() => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string),
            Try(() => Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string),
            Path.Combine(programFilesX86, "Steam"),
        ];

        return Detect(
            steamRootCandidates,
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            programFilesX86);
    }

    /// <summary>
    /// The same search with the machine's locations passed in: Steam root candidates in order (null or blank
    /// entries are skipped), the ProgramData folder (Epic manifests) and Program Files (x86) (Frontier launcher).
    /// </summary>
    internal static string? Detect(IEnumerable<string?> steamRootCandidates, string programData, string programFilesX86) =>
        FromSteam(steamRootCandidates) ?? FromEpic(programData) ?? FromFrontier(programFilesX86);

    private static string? FromSteam(IEnumerable<string?> steamRootCandidates)
    {
        string? steamRoot = SteamRoot(steamRootCandidates);
        if (steamRoot is null)
        {
            return null;
        }

        foreach (string library in SteamLibraries(steamRoot))
        {
            string? dir = Try(() =>
            {
                string manifest = Path.Combine(library, "steamapps", $"appmanifest_{SteamAppId}.acf");
                if (!File.Exists(manifest))
                {
                    return null;
                }

                string installDir = FindValue(Vdf.Parse(File.ReadAllText(manifest)), "AppState", "installdir")
                    ?? SteamDefaultInstallDir;
                string candidate = Path.Combine(library, "steamapps", "common", installDir);
                return Directory.Exists(candidate) ? candidate : null;
            });

            if (dir is not null)
            {
                return dir;
            }
        }

        return null;
    }

    private static string? SteamRoot(IEnumerable<string?> candidates)
    {
        foreach (string? candidate in candidates)
        {
            // SteamPath uses forward slashes ("c:/program files (x86)/steam"); GetFullPath normalises them.
            string? full = string.IsNullOrWhiteSpace(candidate) ? null : Try(() => Path.GetFullPath(candidate));
            if (full is not null && Directory.Exists(full))
            {
                return full;
            }
        }

        return null;
    }

    /// <summary>The Steam root first, then every library in libraryfolders.vdf, without duplicates.</summary>
    private static List<string> SteamLibraries(string steamRoot)
    {
        var libraries = new List<string> { steamRoot };

        string vdfPath = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        List<Vdf.Node>? root = Try(() => File.Exists(vdfPath) ? Vdf.Parse(File.ReadAllText(vdfPath)) : null);
        List<Vdf.Node>? folders = root?.FirstOrDefault(n => n.Key.Equals("libraryfolders", StringComparison.OrdinalIgnoreCase))?.Children;

        foreach (Vdf.Node entry in folders ?? [])
        {
            // Current format: "0" { "path" "..." ... }. Old format: "1" "D:\\SteamLibrary".
            string? path = entry.Children is null
                ? (int.TryParse(entry.Key, out _) ? entry.Value : null)
                : entry.Children.FirstOrDefault(c => c.Key.Equals("path", StringComparison.OrdinalIgnoreCase))?.Value;

            string? full = string.IsNullOrWhiteSpace(path) ? null : Try(() => Path.GetFullPath(path));
            if (full is not null && !libraries.Contains(full, StringComparer.OrdinalIgnoreCase))
            {
                libraries.Add(full);
            }
        }

        return libraries;
    }

    private static string? FromEpic(string programData)
    {
        string manifests = Path.Combine(programData, "Epic", "EpicGamesLauncher", "Data", "Manifests");

        string[] files = Try(() => Directory.Exists(manifests) ? Directory.GetFiles(manifests, "*.item") : null) ?? [];

        foreach (string file in files)
        {
            string? dir = Try(() =>
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file),
                    new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                JsonElement item = doc.RootElement;

                if (!GetString(item, "DisplayName").Contains("Elite Dangerous", StringComparison.OrdinalIgnoreCase)
                    || (item.TryGetProperty("bIsIncompleteInstall", out JsonElement incomplete) && incomplete.ValueKind == JsonValueKind.True))
                {
                    return null;
                }

                string location = GetString(item, "InstallLocation");
                return location.Length > 0 && Directory.Exists(location) ? Path.GetFullPath(location) : null;
            });

            if (dir is not null)
            {
                return dir;
            }
        }

        return null;
    }

    private static string? FromFrontier(string programFilesX86)
    {
        string dir = Path.Combine(programFilesX86, "Frontier", "EDLaunch");
        return Directory.Exists(dir) ? dir : null;
    }

    private static string GetString(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object
        && obj.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";

    private static string? FindValue(List<Vdf.Node> root, string section, string key) =>
        root.FirstOrDefault(n => n.Key.Equals(section, StringComparison.OrdinalIgnoreCase))?
            .Children?.FirstOrDefault(c => c.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && c.Children is null)?
            .Value;

    private static T? Try<T>(Func<T?> action) where T : class
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
                                       or JsonException or FormatException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Minimal reader for Valve's text KeyValues format (libraryfolders.vdf, appmanifest_*.acf):
    /// quoted keys, each followed by a quoted value or a { } block. Unquoted tokens and
    /// conditionals ([$WIN32]) don't appear in these files and are skipped.
    /// </summary>
    private static class Vdf
    {
        public sealed record Node(string Key, string? Value, List<Node>? Children);

        public static List<Node> Parse(string text)
        {
            int pos = 0;
            return ParseBlock(text, ref pos);
        }

        private static List<Node> ParseBlock(string text, ref int pos)
        {
            var nodes = new List<Node>();

            while (NextToken(text, ref pos) is string token)
            {
                if (token == "}")
                {
                    break;
                }

                if (token == "{" || !token.StartsWith('"'))
                {
                    continue; // Stray brace or unquoted token: not expected in these files.
                }

                string key = token[1..];
                int afterKey = pos;
                string? next = NextToken(text, ref pos);

                if (next == "{")
                {
                    nodes.Add(new Node(key, null, ParseBlock(text, ref pos)));
                }
                else if (next is not null && next.StartsWith('"'))
                {
                    nodes.Add(new Node(key, next[1..], null));
                }
                else
                {
                    pos = afterKey; // Key without a value: let the next loop see the token.
                }
            }

            return nodes;
        }

        /// <summary>"{", "}", a quoted string returned as '"' + unescaped content, an unquoted word, or null at the end.</summary>
        private static string? NextToken(string text, ref int pos)
        {
            while (pos < text.Length)
            {
                char c = text[pos];

                if (char.IsWhiteSpace(c))
                {
                    pos++;
                }
                else if (c == '/' && pos + 1 < text.Length && text[pos + 1] == '/')
                {
                    while (pos < text.Length && text[pos] != '\n')
                    {
                        pos++;
                    }
                }
                else if (c is '{' or '}')
                {
                    pos++;
                    return c.ToString();
                }
                else if (c == '"')
                {
                    var sb = new StringBuilder("\"");
                    pos++;
                    while (pos < text.Length && text[pos] != '"')
                    {
                        if (text[pos] == '\\' && pos + 1 < text.Length)
                        {
                            pos++;
                            sb.Append(text[pos] switch { 'n' => '\n', 't' => '\t', _ => text[pos] });
                        }
                        else
                        {
                            sb.Append(text[pos]);
                        }

                        pos++;
                    }

                    pos++; // Closing quote (or past the end).
                    return sb.ToString();
                }
                else
                {
                    int start = pos;
                    while (pos < text.Length && !char.IsWhiteSpace(text[pos]) && text[pos] is not ('{' or '}' or '"'))
                    {
                        pos++;
                    }

                    return text[start..pos];
                }
            }

            return null;
        }
    }
}
