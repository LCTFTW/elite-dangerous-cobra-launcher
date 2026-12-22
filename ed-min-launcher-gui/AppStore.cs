using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ed_min_launcher_gui;

/// <summary>
/// The GUI's own data: gui_settings.json, gui_cmdrs.json, gui_profiles.json and gui_companions.json. Loaded once, kept in memory,
/// and each file is saved atomically when it changes. Never reads or writes min-ed-launcher's own files (up to v0.7
/// these files lived in min-ed-launcher's folder, see <see cref="SettingsMigration"/>). Use from the UI thread only.
/// </summary>
internal sealed class AppStore
{
    public const string SettingsFile = "gui_settings.json";
    public const string CmdrsFile = "gui_cmdrs.json";
    public const string ProfilesFile = "gui_profiles.json";
    public const string CompanionsFile = "gui_companions.json";

    private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private readonly List<string> loadMessages = [];
    private List<Cmdr> cmdrs;
    private List<Profile> profiles;
    private List<CompanionApp> companions;

    public AppStore() : this(AppFolders.Release()) { }

    /// <param name="readOnly">
    /// For a secondary window (v0.7): changes stay in memory and no file is ever written, renamed or created, not even
    /// the <c>.bak</c> of an unreadable file. The load messages still say what was wrong.
    /// </param>
    public AppStore(string folderPath, bool readOnly = false)
    {
        FolderPath = folderPath;
        ReadOnly = readOnly;
        Config = Load(SettingsFile, ToConfig, () => new AppConfig());
        cmdrs = Load(CmdrsFile, n => ToList<Cmdr>(n, CmdrsFile, "index", c => c.Index, (c, i) => c with { Index = i }), () => []);
        // The array order is the order the lists show (v0.4: the user can move profiles), not the id order.
        profiles = Load(ProfilesFile, n => ToList<Profile>(n, ProfilesFile, "id", p => p.Id, (p, i) => p with { Id = i }), () => []);
        companions = Load(CompanionsFile, n => ToList<CompanionApp>(n, CompanionsFile, "id", a => a.Id, (a, i) => a with { Id = i }), () => []);
    }

    /// <summary>All four files, in load order.</summary>
    public static readonly IReadOnlyList<string> Files = [SettingsFile, CmdrsFile, ProfilesFile, CompanionsFile];

    public string FolderPath { get; }

    /// <summary>Nothing is ever written (a secondary window). Changes still apply in memory.</summary>
    public bool ReadOnly { get; }

    public AppConfig Config { get; private set; }
    public IReadOnlyList<Cmdr> Cmdrs => cmdrs;
    /// <summary>In the user's order (see reordering), not sorted by id.</summary>
    public IReadOnlyList<Profile> Profiles => profiles;
    /// <summary>Companion apps in the user's order (the order they start in).</summary>
    public IReadOnlyList<CompanionApp> Companions => companions;
    /// <summary>What loading had to repair or back up. Empty when everything loaded cleanly.</summary>
    public IReadOnlyList<string> LoadMessages => loadMessages;

    public Cmdr? GetCmdr(int? index) => index is null ? null : cmdrs.FirstOrDefault(c => c.Index == index);
    public Profile? GetProfile(int? id) => id is null ? null : profiles.FirstOrDefault(p => p.Id == id);
    public CompanionApp? GetCompanion(int? id) => id is null ? null : companions.FirstOrDefault(a => a.Id == id);

    /// <summary>Applies <paramref name="change"/> (usually <c>c => c with { ... }</c>) and saves if anything changed.</summary>
    public void UpdateConfig(Func<AppConfig, AppConfig> change)
    {
        AppConfig next = change(Config);
        if (next == Config)
        {
            return;
        }

        Save(SettingsFile, next);
        Config = next;
    }

    /// <summary>Adds a CMDR with the next free index. Returns false, and changes nothing, if the alias is taken (case-insensitive).</summary>
    public bool TryAddCmdr(string username, string alias)
    {
        if (cmdrs.Any(c => string.Equals(c.Alias, alias, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        // Never an index a profile still points at (a settings file edited by hand, or an older version's delete):
        // that profile would silently launch on the new account. Nor the last launch's CMDR (v0.10): it stays in the
        // settings after a delete, so auto-run finds it missing instead of launching the new account.
        IEnumerable<int> taken = cmdrs.Select(c => c.Index).Concat(profiles.Where(p => p.CmdrIndex is not null).Select(p => p.CmdrIndex!.Value));
        if (Config.LastCmdrIndex is int last)
        {
            taken = taken.Append(last);
        }

        var cmdr = new Cmdr { Index = NextId(taken), Username = username, Alias = alias };
        SaveCmdrs([.. cmdrs, cmdr]);
        return true;
    }

    /// <summary>
    /// Changes a CMDR's name (v0.14), which only Cobra Launcher shows. The alias stays: min-ed-launcher keeps the login
    /// under it. Returns false if there is no such CMDR.
    /// </summary>
    public bool RenameCmdr(int index, string username)
    {
        if (GetCmdr(index) is not Cmdr cmdr)
        {
            return false;
        }

        if (cmdr.Username != username)
        {
            SaveCmdrs([.. cmdrs.Select(c => c.Index == index ? c with { Username = username } : c)]);
        }

        return true;
    }

    /// <summary>Moves CMDR <paramref name="index"/> one place up, or down if <paramref name="down"/>, in the order every list shows (v0.14).</summary>
    /// <returns>false (and nothing saved) if the CMDR doesn't exist or is already first or last.</returns>
    public bool MoveCmdr(int index, bool down)
    {
        if (!TryMove(cmdrs, cmdrs.FindIndex(c => c.Index == index), down, out List<Cmdr> next))
        {
            return false;
        }

        SaveCmdrs(next);
        return true;
    }

    /// <summary>Names of the profiles that use CMDR <paramref name="index"/>.</summary>
    public IReadOnlyList<string> ProfilesUsingCmdr(int index) => [.. profiles.Where(p => p.CmdrIndex == index).Select(p => p.Name)];

    /// <summary>
    /// Deletes the CMDR; the profiles that use it get no CMDR (v0.8, owner 2026-12-11). Returns false if there is no
    /// such CMDR.
    /// </summary>
    /// <remarks>
    /// The profiles are saved first: the next CMDR added can get this index back, and a profile still pointing at it
    /// would launch on that account. If the CMDR save then fails, the CMDR is still there and its profiles have none.
    /// </remarks>
    public bool DeleteCmdr(int index)
    {
        if (GetCmdr(index) is null)
        {
            return false;
        }

        if (ProfilesUsingCmdr(index).Count > 0)
        {
            SaveProfiles([.. profiles.Select(p => p.CmdrIndex == index ? p with { CmdrIndex = null } : p)]);
        }

        SaveCmdrs([.. cmdrs.Where(c => c.Index != index)]);
        return true;
    }

    /// <summary>
    /// Adds the profile with the next free id (its own <see cref="Profile.Id"/> is ignored) and returns it: at the end,
    /// or right after profile <paramref name="afterId"/> if that exists (a clone, v0.8).
    /// </summary>
    /// <remarks>
    /// Never reuses the last launched profile's id, even if that profile is gone (a settings file from before v0.7, or
    /// a failed save): the new profile would become the auto-launch target.
    /// </remarks>
    public Profile AddProfile(Profile profile, int? afterId = null)
    {
        IEnumerable<int> taken = profiles.Select(p => p.Id);
        if (Config.LastProfileId is int last)
        {
            taken = taken.Append(last);
        }

        Profile added = profile with { Id = NextId(taken) };
        List<Profile> next = [.. profiles];
        int after = afterId is null ? -1 : next.FindIndex(p => p.Id == afterId);
        next.Insert(after >= 0 ? after + 1 : next.Count, added);
        SaveProfiles(next);
        return added;
    }

    /// <summary>
    /// The name for a copy of profile <paramref name="name"/>: "<c>name (copy)</c>", then "<c>(copy 2)</c>" and so on,
    /// the first that no name in <paramref name="taken"/> has (case-insensitive).
    /// </summary>
    public static string CopyName(string name, IEnumerable<string> taken)
    {
        var names = new HashSet<string>(taken.Select(n => n.Trim()), StringComparer.OrdinalIgnoreCase);
        string candidate = name.Trim() + " (copy)";
        for (int i = 2; names.Contains(candidate); i++)
        {
            candidate = name.Trim() + " (copy " + i + ")";
        }

        return candidate;
    }

    /// <summary>Replaces the profile with the same id.</summary>
    public void UpdateProfile(Profile profile)
    {
        if (GetProfile(profile.Id) is null)
        {
            throw new InvalidOperationException($"Profile {profile.Id} doesn't exist.");
        }

        SaveProfiles([.. profiles.Select(p => p.Id == profile.Id ? profile : p)]);
    }

    /// <summary>Names of the profiles that use <paramref name="kind"/> set <paramref name="set"/> (case-insensitive).</summary>
    public IReadOnlyList<string> ProfilesUsingSet(OptionsKind kind, string set) =>
        [.. profiles.Where(p => string.Equals(p.OptionsSet(kind), set, StringComparison.OrdinalIgnoreCase)).Select(p => p.Name)];

    /// <summary>Points every profile that uses <paramref name="kind"/> set <paramref name="oldName"/> at <paramref name="newName"/>.</summary>
    public void RenameSet(OptionsKind kind, string oldName, string newName)
    {
        if (ProfilesUsingSet(kind, oldName).Count == 0)
        {
            return;
        }

        SaveProfiles([.. profiles.Select(p =>
            string.Equals(p.OptionsSet(kind), oldName, StringComparison.OrdinalIgnoreCase) ? p.WithOptionsSet(kind, newName) : p)]);
    }

    /// <summary>
    /// Moves profile <paramref name="id"/> one place up, or down if <paramref name="down"/>, in the order every list shows.
    /// </summary>
    /// <returns>false (and nothing saved) if the profile doesn't exist or is already first or last.</returns>
    public bool MoveProfile(int id, bool down)
    {
        if (!TryMove(profiles, profiles.FindIndex(p => p.Id == id), down, out List<Profile> next))
        {
            return false;
        }

        SaveProfiles(next);
        return true;
    }

    /// <summary>Deletes the profile, and forgets it as the last launched one (the auto-launch target).</summary>
    public void DeleteProfile(int id)
    {
        if (GetProfile(id) is null)
        {
            return;
        }

        SaveProfiles([.. profiles.Where(p => p.Id != id)]);
        if (Config.LastProfileId == id)
        {
            UpdateConfig(c => c with { LastProfileId = null });
        }
    }

    /// <summary>The account of the last launch (see <see cref="LaunchAccount.Remembered"/>); it may no longer exist.</summary>
    /// <param name="startedBySteam">Steam started this window: an old file's Steam-login profile then gives the Steam account.</param>
    public LaunchAccount? RememberedAccount(bool startedBySteam = false) =>
        LaunchAccount.Remembered(Config, GetProfile(Config.LastProfileId), startedBySteam);

    /// <summary>Saves the pair a launch starts with: the auto-run target and the next start's selection (v0.10).</summary>
    public void RememberLaunch(int profileId, LaunchAccount account) => UpdateConfig(c => account.RememberIn(c, profileId));

    /// <summary>
    /// Adds the app at the end with the next free id (its own <see cref="CompanionApp.Id"/> is ignored) and returns it.
    /// Adding to an empty list also switches <see cref="AppConfig.CompanionAppsEnabled"/> on.
    /// </summary>
    public CompanionApp AddCompanion(CompanionApp app)
    {
        bool first = companions.Count == 0;
        CompanionApp added = app with { Id = NextId(companions.Select(a => a.Id)) };
        SaveCompanions([.. companions, added]);
        if (first)
        {
            UpdateConfig(c => c with { CompanionAppsEnabled = true });
        }

        return added;
    }

    /// <summary>Replaces the app with the same id.</summary>
    public void UpdateCompanion(CompanionApp app)
    {
        if (GetCompanion(app.Id) is null)
        {
            throw new InvalidOperationException($"Companion app {app.Id} doesn't exist.");
        }

        SaveCompanions([.. companions.Select(a => a.Id == app.Id ? app : a)]);
    }

    /// <summary>Names of the profiles that have companion app <paramref name="id"/> ticked.</summary>
    public IReadOnlyList<string> ProfilesUsingCompanion(int id) =>
        [.. profiles.Where(p => p.CompanionAppIds.Contains(id)).Select(p => p.Name)];

    /// <summary>
    /// Ticks companion app <paramref name="appId"/> in the profiles <paramref name="profileIds"/> and switches companion
    /// apps on for them (v0.8, after Add). Ids that don't exist are ignored; nothing is saved when nothing changes.
    /// </summary>
    public void AddCompanionToProfiles(int appId, IEnumerable<int> profileIds)
    {
        var ids = new HashSet<int>(profileIds);
        List<Profile> next = [.. profiles.Select(p => !ids.Contains(p.Id) ? p : p with
        {
            CompanionApps = true,
            CompanionAppIds = p.CompanionAppIds.Contains(appId) ? p.CompanionAppIds : [.. p.CompanionAppIds, appId],
        })];
        if (!next.SequenceEqual(profiles))
        {
            SaveProfiles(next);
        }
    }

    /// <summary>
    /// Removes the app and unticks it in every profile. Profiles are saved first, so a later app that gets the same
    /// id can't inherit old ticks.
    /// </summary>
    public void RemoveCompanion(int id)
    {
        if (GetCompanion(id) is null)
        {
            return;
        }

        if (ProfilesUsingCompanion(id).Count > 0)
        {
            SaveProfiles([.. profiles.Select(p =>
                p.CompanionAppIds.Contains(id) ? p with { CompanionAppIds = [.. p.CompanionAppIds.Where(i => i != id)] } : p)]);
        }

        SaveCompanions([.. companions.Where(a => a.Id != id)]);
    }

    /// <summary>Moves app <paramref name="id"/> one place up, or down if <paramref name="down"/>.</summary>
    /// <returns>false (and nothing saved) if the app doesn't exist or is already first or last.</returns>
    public bool MoveCompanion(int id, bool down)
    {
        if (!TryMove(companions, companions.FindIndex(a => a.Id == id), down, out List<CompanionApp> next))
        {
            return false;
        }

        SaveCompanions(next);
        return true;
    }

    private static bool TryMove<T>(List<T> list, int index, bool down, out List<T> next)
    {
        int target = down ? index + 1 : index - 1;
        next = [.. list];
        if (index < 0 || target < 0 || target >= list.Count)
        {
            return false;
        }

        (next[index], next[target]) = (next[target], next[index]);
        return true;
    }

    private static int NextId(IEnumerable<int> ids) => ids.Any() ? ids.Max() + 1 : 0;

    private void SaveCmdrs(List<Cmdr> next)
    {
        Save(CmdrsFile, next);
        cmdrs = next;
    }

    private void SaveProfiles(List<Profile> next)
    {
        Save(ProfilesFile, next);
        profiles = next;
    }

    private void SaveCompanions(List<CompanionApp> next)
    {
        Save(CompanionsFile, next);
        companions = next;
    }

    /// <summary>
    /// Writes <c>&lt;file&gt;.&lt;process id&gt;.tmp</c>, then swaps it in. Creates the folder if needed. The process id
    /// keeps two GUI windows on the same folder from writing the same temp file. Does nothing in a read-only store.
    /// </summary>
    private void Save<T>(string fileName, T value)
    {
        if (ReadOnly)
        {
            return;
        }

        string path = Path.Combine(FolderPath, fileName);
        string tmp = path + "." + Environment.ProcessId + ".tmp";
        try
        {
            Directory.CreateDirectory(FolderPath);
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, WriteOptions));
            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(tmp);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // Best effort; the next successful save overwrites it.
            }

            throw new IOException($"Couldn't save {fileName}: {e.Message} The change was not saved.", e);
        }
    }

    /// <summary>
    /// Missing, blank, <c>null</c> or <c>[]</c> → defaults. Unreadable → renamed to a timestamped .bak, then defaults.
    /// </summary>
    private T Load<T>(string fileName, Func<JsonNode, T> convert, Func<T> defaults)
    {
        string path = Path.Combine(FolderPath, fileName);
        if (!File.Exists(path))
        {
            return defaults();
        }

        string text = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(text))
        {
            return defaults();
        }

        try
        {
            JsonNode? node = JsonNode.Parse(text, NodeOptions, DocumentOptions);
            // v0.1 wrote "[]" into a new gui_settings.json, so an empty array means "no data" for every file.
            if (node is null or JsonArray { Count: 0 })
            {
                return defaults();
            }

            return convert(node);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException)
        {
            BackUp(path, fileName, e.Message);
            return defaults();
        }
    }

    private static AppConfig ToConfig(JsonNode node)
    {
        if (node is not JsonObject obj)
        {
            throw new JsonException("Expected an object.");
        }

        RemoveNulls(obj);
        return obj.Deserialize<AppConfig>(ReadOptions) ?? new AppConfig();
    }

    /// <summary>
    /// Reads an array of objects. Items with a missing or duplicate id get the next free one (first occurrence wins);
    /// the repair reaches disk on the next save of that file.
    /// </summary>
    private List<T> ToList<T>(JsonNode node, string fileName, string idName, Func<T, int> getId, Func<T, int, T> setId)
    {
        if (node is not JsonArray array)
        {
            throw new JsonException("Expected an array.");
        }

        var items = new List<(T Item, bool HasId)>();
        foreach (JsonNode? element in array)
        {
            if (element is not JsonObject obj)
            {
                throw new JsonException("Expected an array of objects.");
            }

            RemoveNulls(obj);
            T item = obj.Deserialize<T>(ReadOptions) ?? throw new JsonException("Empty item.");
            items.Add((item, obj.ContainsKey(idName)));
        }

        var seen = new HashSet<int>();
        bool[] keep = [.. items.Select(x => x.HasId && seen.Add(getId(x.Item)))];
        int next = NextId(seen);
        var result = new List<T>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            result.Add(keep[i] ? items[i].Item : setId(items[i].Item, next++));
        }

        int repaired = keep.Count(k => !k);
        if (repaired > 0)
        {
            loadMessages.Add($"{fileName}: {repaired} item(s) had a missing or duplicate {idName} and got a new one.");
        }

        return result;
    }

    /// <summary>Drops null-valued properties so the record defaults apply (STJ can't read null into an int).</summary>
    private static void RemoveNulls(JsonObject obj)
    {
        foreach (string key in obj.Where(p => p.Value is null).Select(p => p.Key).ToList())
        {
            obj.Remove(key);
        }
    }

    private void BackUp(string path, string fileName, string reason)
    {
        if (ReadOnly)
        {
            loadMessages.Add($"{fileName} couldn't be read ({reason}). This window uses defaults and leaves the file as it is.");
            return;
        }

        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string backup = $"{path}.{stamp}.bak";
        for (int n = 1; File.Exists(backup); n++)
        {
            backup = $"{path}.{stamp}-{n}.bak";
        }

        File.Move(path, backup);
        loadMessages.Add($"{fileName} couldn't be read ({reason}). It was renamed to {Path.GetFileName(backup)} and defaults are used.");
    }
}
