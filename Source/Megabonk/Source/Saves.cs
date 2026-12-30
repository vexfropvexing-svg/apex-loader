using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Assets.Scripts.Managers;
using Assets.Scripts.Saves___Serialization.Progression.Unlocks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ApexMods;

/// <summary>
/// Copies of the game's progress you can go back to. A copy is made of the files the game itself writes: silver, quests, characters and shop.
/// The present state is always kept first, so going back never loses anything.
/// </summary>
static class Saves
{
    public sealed class Slot
    {
        public string Folder, Kind = "own";          // own, auto, back, first
        public DateTime When;
        public int Silver = -1, Quests = -1, Characters = -1;

        public string Title => Kind == "first" ? "Before the first mod" : Day(When);
        public string About => (Kind switch { "auto" => "When the game started, ", "back" => "Before you went back, ", _ => "" }) + (Silver < 0 ? "from " + When.ToString("d MMMM yyyy", CultureInfo.InvariantCulture) : Numbers(Silver, Quests, Characters));
        public string Icon => Kind switch { "first" => "icon:flag", "auto" => "icon:clock", "back" => "icon:rewind", _ => "icon:floppy" };
    }

    const int KeepAuto = 5;
    static readonly string[] Files = { "progression.json", "stats.json" };
    static readonly List<Slot> slots = new();
    static bool begun;
    static float reading;
    static string now = "";

    /// <summary>The files on the disk are older than what the running game knows. It must not write over them.</summary>
    public static bool Hold { get; private set; }
    public static IReadOnlyList<Slot> Slots => slots;
    public static bool Ready => begun;

    static SaveManager Game => SaveManager.Instance;

#if SELFTEST
    /// <summary>The test plays with copies, never with the real save.</summary>
    static string Test => Path.Combine(BepInEx.Paths.BepInExRootPath, "selftest", "saves");
    static string Root => Path.Combine(Test, "slots");
    static string Gift => Path.Combine(Test, "first save");
    static string own;
    static string[] Live => new[] { Path.Combine(Test, own, Files[0]), Path.Combine(Test, own, Files[1]) };
    /// <summary>Where the game itself should look during the test, once the copies are there.</summary>
    public static string Instead(int file) => own == null ? null : Live[file];
    public static int Asked;
#else
    static string Root => Path.Combine(Application.persistentDataPath, "Apex Saves");
    static string Gift => Path.Combine(Plugin.Here, "First save");
    static string[] Live => new[] { Game.GetProgressionPath(), Game.GetStatsPath() };
#endif

    // ---------- When the game starts ----------

    public static void Tick()
    {
        if (begun || Game == null || !SaveManager.loaded || DataManager.Instance == null || !Every.Seconds("saves", 0.5f)) return;
        begun = true;
#if SELFTEST
        string[] real = { Game.GetProgressionPath(), Game.GetStatsPath() }; own = Path.GetFileName(Path.GetDirectoryName(real[0]));
        Directory.CreateDirectory(Path.Combine(Test, own));
        for (int i = 0; i < 2; i++) File.Copy(real[i], Live[i], true);
#endif
        Directory.CreateDirectory(Root);
        Import();
        Read();
        // One copy for every start of the game, but only if something changed since the last one
        if (!slots.Any(s => Same(s))) Keep("auto");
        foreach (var old in slots.Where(s => s.Kind is "auto").OrderByDescending(s => s.When).Skip(KeepAuto).ToList()) { Directory.Delete(old.Folder, true); slots.Remove(old); }
        Plugin.Log.LogInfo($"{slots.Count} saves to go back to. {Now}");
    }

    /// <summary>A backup from before the mod was installed can lie next to the mod.</summary>
    static void Import()
    {
        string from = Gift, to = Path.Combine(Root, "first");
        if (Directory.Exists(to) || Files.Any(f => !File.Exists(Path.Combine(from, f)))) return;
        Directory.CreateDirectory(to);
        foreach (var f in Files) File.Copy(Path.Combine(from, f), Path.Combine(to, f));
        Note(new Slot { Folder = to, Kind = "first", When = File.GetLastWriteTime(Path.Combine(to, Files[0])) });
    }

    static void Read()
    {
        slots.Clear();
        foreach (var folder in Directory.GetDirectories(Root))
        {
            if (Files.Any(f => !File.Exists(Path.Combine(folder, f)))) continue;
            var s = new Slot { Folder = folder, When = File.GetLastWriteTime(Path.Combine(folder, Files[0])) };
            var note = Path.Combine(folder, "about.txt");
            if (File.Exists(note))
                foreach (var line in File.ReadAllLines(note))
                {
                    int at = line.IndexOf('='); if (at < 1) continue;
                    var value = line.Substring(at + 1);
                    switch (line.Substring(0, at))
                    {
                        case "kind": s.Kind = value; break;
                        case "when": if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) s.When = d; break;
                        case "silver": int.TryParse(value, out s.Silver); break;
                        case "quests": int.TryParse(value, out s.Quests); break;
                        case "characters": int.TryParse(value, out s.Characters); break;
                    }
                }
            slots.Add(s);
        }
        Sort();
    }

    static void Note(Slot s) => File.WriteAllLines(Path.Combine(s.Folder, "about.txt"), new[]
    {
        "kind=" + s.Kind, "when=" + s.When.ToString("s", CultureInfo.InvariantCulture), "silver=" + s.Silver, "quests=" + s.Quests, "characters=" + s.Characters,
    });

    static void Sort() => slots.Sort((a, b) => a.Kind == "first" != (b.Kind == "first") ? a.Kind == "first" ? -1 : 1 : b.When.CompareTo(a.When));

    static bool Same(Slot s) { for (int i = 0; i < Files.Length; i++) if (!File.ReadAllBytes(Path.Combine(s.Folder, Files[i])).AsSpan().SequenceEqual(File.ReadAllBytes(Live[i]))) return false; return true; }

    // ---------- Keeping ----------

    static Slot Keep(string kind)
    {
        var s = new Slot { Kind = kind, When = DateTime.Now, Folder = Path.Combine(Root, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + " " + kind) };
        (s.Silver, s.Quests, s.Characters) = Count();
        Directory.CreateDirectory(s.Folder);
        for (int i = 0; i < Files.Length; i++) File.Copy(Live[i], Path.Combine(s.Folder, Files[i]), true);
        Note(s);
        slots.RemoveAll(o => o.Folder == s.Folder); slots.Add(s); Sort();
        return s;
    }

    public static bool SaveNow()
    {
        if (!begun) return false;
        // What the game still has in its head goes to the disk first, unless mods made it dirty and you want a clean save
        if (!Ghost.HoldSaves && !Hold) { Game.SaveProgression(); Game.SaveStats(); }
        Keep("own");
        return true;
    }

    // ---------- Going back ----------

    /// <summary>Why it does not work right now, or null.</summary>
    public static string Trouble => !begun ? "The game is still loading" : Mods.InRun || !MapController.IsMainMenu() ? "Go to the main menu first" : null;

    public static bool GoBack(Slot s)
    {
        if (Trouble != null || Files.Any(f => !File.Exists(Path.Combine(s.Folder, f)))) return false;
        if (!slots.Any(o => o != s && Same(o))) Keep("back");
        for (int i = 0; i < Files.Length; i++)
        {
            var from = Path.Combine(s.Folder, Files[i]);
            File.Copy(from, Live[i], true);
            // The game reads its own .bak when the main file is broken, so that one goes back as well
            if (File.Exists(Live[i] + ".bak")) File.Copy(from, Live[i] + ".bak", true);
        }
        bool good = Reload() && (s.Silver < 0 || Count() == (s.Silver, s.Quests, s.Characters));
        Hold = !good;
        now = "";
        if (good) Ghost.Forget();
        Plugin.Log.LogInfo($"Went back to {s.Title}, {(good ? "loaded" : "needs a restart")}. {Now}");
        SceneManager.LoadScene(MapController.mainMenuSceneName);        // the menu of the game shows the old numbers otherwise
        return true;
    }

    /// <summary>
    /// Lets the running game read its files again. Load(bool) of the game does not work twice: it opens an error window that offers to delete the save.
    /// So this uses the part inside of it, which only says yes or no, and settings and everything that belongs to the start stay as they are.
    /// </summary>
    static bool Reload()
    {
        var settings = Game.config; var start = SaveManager.A_SavesLoaded; var before = Game.progression; var statsBefore = Game.stats;
        if (!ulong.TryParse(Path.GetFileName(Path.GetDirectoryName(Game.GetProgressionPath())), out var id)) id = SaveManager.steamIdSave;
        bool good = false; string why = "", where = "";
        SaveManager.loaded = false; SaveManager.A_SavesLoaded = null;
        try { good = Game.Load(id, false, out why, out where) && Game.progression != null && Game.stats != null; }
        catch (Exception e) { why = e.Message; }
        SaveManager.loaded = true; SaveManager.A_SavesLoaded = start; Game.config = settings;
        if (good) { if (before != null && before.Pointer != Game.progression.Pointer) before.OnDestroy(); }        // the old one must not go on counting
        else { Game.progression = before; Game.stats = statsBefore; Plugin.Log.LogWarning($"The game could not read its save: {why} {where}"); }
        return good;
    }

    // ---------- Words ----------

    static (int silver, int quests, int characters) Count()
    {
        var p = Game.progression; int own = 0;
        foreach (var c in DataManager.Instance.unsortedCharacterData) if (Roster.Owned(c)) own++;
        return (p.silver, p.achievements.Count, own);
    }

    static string Numbers(int silver, int quests, int characters) => string.Format(CultureInfo.InvariantCulture, "{0:N0} silver, {1} quest{2}, {3} character{4}", silver, quests, quests == 1 ? "" : "s", characters, characters == 1 ? "" : "s");

    /// <summary>What you have right now.</summary>
    public static string Now
    {
        get
        {
            if (!begun) return "";
            if (now == "" || Time.unscaledTime > reading) { var (a, b, c) = Count(); now = Numbers(a, b, c); reading = Time.unscaledTime + 1f; }
            return now;
        }
    }

    static string Day(DateTime t)
    {
        var day = t.Date == DateTime.Today ? "Today" : t.Date == DateTime.Today.AddDays(-1) ? "Yesterday" : t.ToString(t.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", CultureInfo.InvariantCulture);
        return day + ", " + t.ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
