using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ApexLoader
{
    /// <summary>Folders of the app itself. A test can point them somewhere else.</summary>
    static class Here
    {
        public const string Name = "Apex Loader", Version = "1.0.0.8", Shown = "1.0", Maker = "Apex Studios", Mark = "Made by " + Maker, Rights = "Copyright (c) 2026 " + Maker + ". Free, not for sale.";
        public static readonly string App = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        public static readonly string Data = Environment.GetEnvironmentVariable("APEXLOADER_DATA") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);
        public static readonly string TestSteam = Environment.GetEnvironmentVariable("APEXLOADER_STEAM");
        public static bool Testing => TestSteam != null;

        public static void Log(string line)
        {
            try { Directory.CreateDirectory(Data); File.AppendAllText(Path.Combine(Data, "log.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}\r\n"); } catch (IOException) { }
        }
    }

    /// <summary>What you chose, one "name=value" per line.</summary>
    static class Settings
    {
        static readonly string file = Path.Combine(Here.Data, "settings.txt");
        static Dictionary<string, string> all;
        static Dictionary<string, string> All
        {
            get
            {
                if (all != null) return all;
                all = new Dictionary<string, string>();
                if (File.Exists(file)) foreach (var l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) all[l.Substring(0, i)] = l.Substring(i + 1); }
                return all;
            }
        }
        public static string Get(string key) => All.TryGetValue(key, out var v) ? v : null;
        public static void Set(string key, string value) { All[key] = value; Directory.CreateDirectory(Here.Data); File.WriteAllLines(file, All.Select(p => p.Key + "=" + p.Value)); }
    }

    static class Steam
    {
        static string Root => Here.TestSteam ?? (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string)?.Replace('/', '\\') ?? @"C:\Program Files (x86)\Steam";

        static IEnumerable<string> Libraries()
        {
            yield return Root;
            var list = Path.Combine(Root, @"steamapps\libraryfolders.vdf");
            if (File.Exists(list)) foreach (Match m in Regex.Matches(File.ReadAllText(list), "\"path\"\\s+\"([^\"]+)\"")) yield return m.Groups[1].Value.Replace(@"\\", @"\");
        }

        public static string Find(string folder) => Libraries().Select(l => Path.Combine(l, @"steamapps\common", folder)).FirstOrDefault(Directory.Exists);
        /// <summary>Where Steam itself says that it put the game.</summary>
        public static string Find(int id)
        {
            foreach (var l in Libraries())
            {
                var note = Path.Combine(l, "steamapps", "appmanifest_" + id + ".acf"); if (!File.Exists(note)) continue;
                var m = Regex.Match(File.ReadAllText(note), "\"installdir\"\\s+\"([^\"]+)\""); if (!m.Success || !Safe.Inside(Path.Combine(l, @"steamapps\common"), m.Groups[1].Value)) continue;
                var at = Path.Combine(l, @"steamapps\common", m.Groups[1].Value); if (Directory.Exists(at)) return at;
            }
            return null;
        }

        /// <summary>Steam needs a moment before it knows that a game was closed, and starts nothing until then.</summary>
        public static void Rest(int id)
        {
            if (Here.Testing) return;
            for (int i = 0; i < 60 && Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "RunningAppID", 0) is int now && now == id; i++) System.Threading.Thread.Sleep(250);
            System.Threading.Thread.Sleep(1500);
        }

        /// <summary>A picture of the game that Steam already keeps on this PC, so none has to come with the app.</summary>
        public static string Picture(int id, string name)
        {
            var at = Path.Combine(Root, @"appcache\librarycache", id.ToString());
            try { return Directory.Exists(at) ? Directory.EnumerateFiles(at, name, SearchOption.AllDirectories).FirstOrDefault() : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }
    }

    /// <summary>A place the loader goes to: the folder of the game, or one chapter.</summary>
    sealed class Target { public string Name, Root; }

    sealed class Mod
    {
        public string Id, Title, About, Source;     // Source: our copy of its files, null when it only lives in the game
        public bool Ours;                           // came with the app
        public bool On;
    }

    /// <summary>A problem the user can do something about. The text is shown as it is.</summary>
    sealed class Trouble : Exception { public Trouble(string text) : base(text) { } }

    abstract class Game
    {
        public string Key, Title, SteamFolder, Hint, Loader, Kinds;
        public int SteamId;

        public static readonly Game[] All = { new Megabonk(), new Poppy(), new Undertale(), new HowToFish(), new Teardown(), new GarrysMod(), new AnyUnity("valheim", "Valheim", 892970, "valheim"), new Charles(), new AnyUnity("parcel", "Parcel Delivery Simulator", 4078230), new AnyUnity("prison", "Prison Escape Simulator: Dig Out", 3672720) };

        public string Folder
        {
            get
            {
                var own = Settings.Get(Key + ".folder"); if (own != null && IsGame(own)) return own;
                return new[] { Steam.Find(SteamFolder), Steam.Find(SteamId) }.FirstOrDefault(f => f != null && IsGame(f));
            }
        }
        public abstract bool IsGame(string folder);
        public abstract List<Target> Targets();
        public abstract string[] Processes { get; }
        /// <summary>Whether only one mod fits in the game at a time.</summary>
        public virtual bool OnlyOne => false;
        /// <summary>Whether something has to lie next to the game before it knows mods.</summary>
        public virtual bool NeedsLoader => true;
        /// <summary>The small file next to the game that wakes the mod loader up. Without it the game knows nothing of mods.</summary>
        protected abstract string Proxy { get; }
        /// <summary>The part of the mod loader that has to be there for the small file to be any use.</summary>
        protected abstract string Heart { get; }
        protected abstract IEnumerable<string> Installed(Target t);
        /// <summary>On, off, or null when it is not in the game.</summary>
        protected abstract bool? State(Target t, string id);
        protected abstract void Switch(Target t, Mod m, bool on);
        protected abstract void Put(Target t, Mod m, Action<string> say);
        protected abstract void Drop(Target t, Mod m);
        protected abstract string Unpack(string file, string temp);

        protected virtual string Package => Path.Combine(Here.App, "Packages", Key);
        /// <summary>The mod loader that goes next to the game.</summary>
        protected virtual string LoaderFiles(Target t) => Path.Combine(Package, "loader");
        string Library => Path.Combine(Here.Data, "Mods", Key);
        const string Receipt = "Apex Loader files.txt";
        /// <summary>Whether we put files into that folder once, also when the app was installed anew since.</summary>
        protected static bool FromUs(Target t, string folder) { var list = Path.Combine(t.Root, Receipt); return File.Exists(list) && File.ReadLines(list).Any(l => l.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase)); }
        /// <summary>Two editions of the same mod that would get in each other's way.</summary>
        static readonly string[][] twins = { new[] { "ArgonPoppyPlaytime", "ApexPoppyPlaytime" } };

        // ---------- What there is ----------

        public bool Chosen(Target t) => Settings.Get(Key + ".skip." + t.Name) != "1";
        public void Choose(Target t, bool on) => Settings.Set(Key + ".skip." + t.Name, on ? "0" : "1");
        public List<Target> Picked() => Targets().Where(Chosen).ToList();
        public virtual bool Ready(Target t) => File.Exists(Path.Combine(t.Root, Proxy)) && File.Exists(Path.Combine(t.Root, Heart));

        public List<Mod> Mods()
        {
            var list = new List<Mod>(); var targets = Targets();
            foreach (var (at, ours) in new[] { (Path.Combine(Package, "mods"), true), (Library, false) })
            {
                if (!Directory.Exists(at)) continue;
                foreach (var d in Directory.GetDirectories(at))
                {
                    var id = Path.GetFileName(d); if (list.Any(m => Same(m.Id, id))) continue;
                    var words = new[] { d + "." + Key + ".txt", d + ".txt" }.Where(File.Exists).Select(p => File.ReadAllLines(p)).FirstOrDefault() ?? new string[0];
                    list.Add(new Mod { Id = id, Title = words.Length > 0 ? words[0] : Spaced(id), About = words.Length > 1 ? words[1] : "Added by you", Source = d, Ours = ours });
                }
            }
            foreach (var id in targets.SelectMany(Installed).Distinct(StringComparer.OrdinalIgnoreCase))
                if (!list.Any(m => Same(m.Id, id))) list.Add(new Mod { Id = id, Title = Spaced(id), About = "Already in your game" });

            // What you chose counts, then what the game has. A mod nobody decided about yet starts switched on.
            int Rank(Mod m) => Settings.Get(Key + ".mod." + m.Id) == "1" ? 0 : targets.Any(t => State(t, m.Id) == true) ? 1 : 2;
            foreach (var m in list)
            {
                var said = Settings.Get(Key + ".mod." + m.Id); var states = targets.Select(t => State(t, m.Id)).Where(s => s != null).ToList();
                m.On = said != null ? said == "1" : states.Count > 0 ? states.Any(s => s == true) : m.Source != null;
            }
            foreach (var pair in twins) foreach (var m in list.Where(m => m.On && pair.Contains(m.Id)).OrderBy(Rank).Skip(1).ToList()) m.On = false;
            if (OnlyOne) foreach (var m in list.Where(m => m.On).OrderBy(Rank).Skip(1).ToList()) m.On = false;
            return list;
        }

        /// <summary>Returns the name of a mod that had to be switched off because the two cannot run together.</summary>
        public virtual string Want(Mod m, bool on)
        {
            var pair = on ? twins.FirstOrDefault(p => p.Contains(m.Id)) : null;
            var other = pair == null ? null : Mods().FirstOrDefault(x => x.On && x.Id != m.Id && pair.Contains(x.Id));
            Settings.Set(Key + ".mod." + m.Id, on ? "1" : "0");
            if (other != null) Settings.Set(Key + ".mod." + other.Id, "0");
            return other?.Title;
        }

        public bool Running()
        {
#if TEST
            if (Here.Testing && Environment.GetEnvironmentVariable("APEXLOADER_OPEN") == null) return false;
#endif
            foreach (var name in Processes) { var p = Process.GetProcessesByName(name); foreach (var x in p) x.Dispose(); if (p.Length > 0) return true; }
            return false;
        }

        /// <summary>Asks the game to close, the same as its own X. It is never forced, so it can still save. False when it stays open.</summary>
        public bool Close()
        {
            for (int i = 0; i < 100; i++)
            {
                // A game that is still starting has no window yet, and a launcher can lie behind it
                if (i % 20 == 0) foreach (var name in Processes) foreach (var p in Process.GetProcessesByName(name)) using (p) try { p.CloseMainWindow(); } catch (InvalidOperationException) { }
                if (!Running()) { Steam.Rest(SteamId); return true; }
                System.Threading.Thread.Sleep(200);
            }
            return false;
        }

        // ---------- Putting mods in and taking them out ----------

        /// <summary>Whether Windows lets us write next to the game without asking for more rights.</summary>
        public bool CanWrite()
        {
            foreach (var t in Targets())
                try { Directory.CreateDirectory(t.Root); var f = Path.Combine(t.Root, "apexloader.tmp"); File.WriteAllText(f, ""); File.Delete(f); }
                catch (Exception e) when (e is UnauthorizedAccessException || e is IOException) { return false; }
            return true;
        }

        public virtual void PutLoader(Target t, Action<string> say, Action<int, int> step)
        {
            string proxy = Path.Combine(t.Root, Proxy), off = proxy + ".off"; bool heart = File.Exists(Path.Combine(t.Root, Heart));
            if (heart && File.Exists(proxy)) { say(Loader + " is already there"); return; }
            if (heart && File.Exists(off)) { File.Move(off, proxy); say(Loader + " woken up again"); return; }
            if (!heart && File.Exists(proxy)) throw new Trouble($"{t.Name} already has a {Proxy} from another program. Remove that program first, then try again.");
            var from = LoaderFiles(t); var files = Directory.GetFiles(from, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                var rel = files[i].Substring(from.Length + 1);
                if (!File.Exists(Path.Combine(t.Root, rel))) Copy(t, files[i], rel);       // settings somebody already has stay as they are
                step(i + 1, files.Length);
            }
            say($"{Loader} put in, {files.Length} files");
        }

        public void Apply(Target t, Mod m, Action<string> say)
        {
            var state = State(t, m.Id);
            if (!m.On) { if (state == true) { Switch(t, m, false); say(m.Title + " switched off"); } return; }
            if (m.Source == null && state == null) return;                                  // it lives in another chapter
            if (state == false) Switch(t, m, true);
            if (m.Source != null) Put(t, m, say); else say(m.Title + " is on");
        }

        /// <summary>The game starts as if there had never been a mod. Everything stays where it is, so waking the mods up takes a moment.</summary>
        public virtual bool Sleep(Target t)
        {
            string proxy = Path.Combine(t.Root, Proxy), off = proxy + ".off";
            if (!File.Exists(proxy) || !File.Exists(Path.Combine(t.Root, Heart))) return false;
            if (File.Exists(off)) File.Delete(off);
            File.Move(proxy, off);
            return true;
        }

        /// <summary>Deletes the files we once put there, and nothing else.</summary>
        public virtual int Clean(Target t)
        {
            var list = Path.Combine(t.Root, Receipt); if (!File.Exists(list)) return 0;
            int n = 0; var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // A mod that was switched off moved to another folder
            foreach (var rel in File.ReadAllLines(list).SelectMany(r => new[] { r, r.StartsWith(@"BepInEx\") ? @"BepInEx\apex-off" + r.Substring(7) : r.StartsWith(@"mods\") ? "mods-off" + r.Substring(4) : r.StartsWith(@"addons\") ? "apex-off" + r.Substring(6) : r }).Distinct())
            {
                if (!Safe.Inside(t.Root, rel)) continue;
                foreach (var f in new[] { Path.Combine(t.Root, rel), Path.Combine(t.Root, rel) + ".off" }) if (File.Exists(f)) { File.Delete(f); n++; }
                for (var d = Path.GetDirectoryName(rel); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) folders.Add(d);
            }
            foreach (var d in folders.OrderByDescending(d => d.Length)) { var full = Path.Combine(t.Root, d); if (Directory.Exists(full) && !Directory.EnumerateFileSystemEntries(full).Any()) Directory.Delete(full); }
            File.Delete(list);
            return n;
        }

        // ---------- Your own mods ----------

        public Mod Add(string file)
        {
            var temp = Path.Combine(Here.Data, "unpack-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(temp);
                var id = Unpack(file, temp);
                if (Directory.Exists(Path.Combine(Package, "mods", id))) throw new Trouble(id + " already comes with Apex Loader.");
                var to = Path.Combine(Library, id); Directory.CreateDirectory(Library);
                if (Directory.Exists(to)) Directory.Delete(to, true);
                Directory.Move(Path.Combine(temp, "out", id), to);
                Want(Mods().First(m => Same(m.Id, id)), true);
                return Mods().First(m => Same(m.Id, id));
            }
            catch (InvalidDataException) { throw new Trouble("That zip is broken or not a real zip."); }
            finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
        }

        /// <summary>Forgets a mod you added and takes it out of the game.</summary>
        public void Forget(Mod m)
        {
            if (m.Ours || m.Source == null) return;
            foreach (var t in Targets()) Drop(t, m);
            Directory.Delete(m.Source, true); Settings.Set(Key + ".mod." + m.Id, "0");
        }

        // ---------- Helpers ----------

        protected static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        static string Spaced(string s) => Regex.Replace(s.Replace('_', ' ').Replace('-', ' '), "(?<=[a-z])(?=[A-Z])", " ").Trim();

        protected static string Id(string name)
        {
            var id = Regex.Replace(name, @"[^\w \-\.]", "").Trim(' ', '.');
            return id == "" ? throw new Trouble("That mod has no usable name.") : id;
        }

        protected static void Copy(Target t, string from, string rel)
        {
            if (!Safe.Inside(t.Root, rel)) throw new Trouble("The mod wants to write outside the game's folder, so it was stopped.");
            var to = Path.Combine(t.Root, rel); bool fresh = !File.Exists(to);
            Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Copy(from, to, true);
            if (fresh) File.AppendAllText(Path.Combine(t.Root, Receipt), rel + "\r\n");
        }

        /// <summary>Copies what is missing or older than ours. A newer version in the game is left alone.</summary>
        protected static int CopyNew(Target t, string from, string into)
        {
            int n = 0;
            foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                var rel = Path.Combine(into, f.Substring(from.Length + 1)); var to = Path.Combine(t.Root, rel);
                if (File.Exists(to) && (File.GetLastWriteTimeUtc(f) <= File.GetLastWriteTimeUtc(to).AddSeconds(3) || Safe.Equal(f, to))) continue;
                Copy(t, f, rel); n++;
            }
            return n;
        }

        protected static void Unzip(string file, string into)
        {
            using (var z = ZipFile.OpenRead(file))
                foreach (var e in z.Entries)
                {
                    if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) continue;
                    var rel = e.FullName.Replace('/', '\\');
                    if (!Safe.Inside(into, rel)) throw new Trouble("That zip tries to write outside its own folder, so it was not added.");
                    var to = Path.Combine(into, rel); Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true);
                }
        }

        protected static void CopyAll(string from, string to)
        {
            foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) { var x = Path.Combine(to, f.Substring(from.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(x)); File.Copy(f, x, true); }
        }
    }

    static class Safe
    {
        /// <summary>Whether a path from outside really stays in its folder.</summary>
        public static bool Inside(string root, string rel)
        {
            try { return !Path.IsPathRooted(rel) && Path.GetFullPath(Path.Combine(root, rel)).StartsWith(Path.GetFullPath(root).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return false; }
        }
        public static bool Equal(string a, string b) => new FileInfo(a).Length == new FileInfo(b).Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
    }

    sealed class Megabonk : Unity
    {
        public Megabonk() { Key = "megabonk"; Title = SteamFolder = "Megabonk"; SteamId = 3405340; }
        protected override string Heart => @"BepInEx\core\BepInEx.Unity.IL2CPP.dll";
    }

    /// <summary>Its Steam folder holds a second folder with the same name, the game is in there. It runs on the older BepInEx 5.</summary>
    sealed class HowToFish : Unity
    {
        public HowToFish() { Key = "howtofish"; Title = "How to Fish"; SteamFolder = @"How to Fish\How to Fish"; SteamId = 4001890; }
        protected override string Heart => @"BepInEx\core\BepInEx.Preloader.dll";
    }

    /// <summary>
    /// A Unity game whose menu was written without the game at hand. So the loader looks for itself: where Steam put it, what its program is called,
    /// and whether it runs normal .NET code or was turned into C++, which decides the mod loader. Both come from the games that already have them.
    /// </summary>
    sealed class AnyUnity : Unity
    {
        readonly string exe;
        public AnyUnity(string key, string title, int id, string exe = null) { Key = key; Title = title; SteamId = id; this.exe = exe; SteamFolder = title.Replace(":", ""); }

        /// <summary>The program next to its own _Data folder, in the folder itself or one below.</summary>
        string Program(string folder)
        {
            if (folder == null || !Directory.Exists(folder)) return null;
            try
            {
                foreach (var at in new[] { folder }.Concat(Directory.GetDirectories(folder)))
                    foreach (var d in Directory.GetDirectories(at, "*_Data")) { var n = Path.GetFileName(d); n = n.Substring(0, n.Length - 5); if (File.Exists(Path.Combine(at, n + ".exe")) && (exe == null || Same(exe, n))) return Path.Combine(at, n + ".exe"); }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }
        static bool Cpp(string root) => File.Exists(Path.Combine(root, "GameAssembly.dll"));
        public override bool IsGame(string folder) => Program(folder) != null;
        public override List<Target> Targets() { var p = Program(Folder); return p == null ? new List<Target>() : new List<Target> { new Target { Name = Title, Root = Path.GetDirectoryName(p) } }; }
        public override string[] Processes { get { var p = Program(Folder); return p == null ? new string[0] : new[] { Path.GetFileNameWithoutExtension(p) }; } }
        protected override string Heart { get { var p = Program(Folder); return p != null && Cpp(Path.GetDirectoryName(p)) ? @"BepInEx\core\BepInEx.Unity.IL2CPP.dll" : @"BepInEx\core\BepInEx.Preloader.dll"; } }
        protected override string Package => Path.Combine(Here.App, "Packages", "unity");
        protected override string LoaderFiles(Target t) => Path.Combine(Here.App, "Packages", Cpp(t.Root) ? "megabonk" : "howtofish", "loader");
        protected override string From(Target t, Mod m, string kind) { var own = Path.Combine(m.Source, kind + "-" + Key); if (Cpp(t.Root) && Directory.Exists(own)) return own; var other = Path.Combine(m.Source, kind + "-il2cpp"); return Cpp(t.Root) && Directory.Exists(other) ? other : base.From(t, m, kind); }
    }

    /// <summary>A Unity game, its mods run on BepInEx.</summary>
    abstract class Unity : Game
    {
        protected Unity() { Loader = "BepInEx"; Kinds = "*.zip;*.dll"; Hint = "Press Right Shift in the game to open the menu"; }
        public override bool IsGame(string folder) => File.Exists(Path.Combine(folder, Title + ".exe")) && Directory.Exists(Path.Combine(folder, Title + "_Data"));
        public override List<Target> Targets() { var f = Folder; return f == null ? new List<Target>() : new List<Target> { new Target { Name = Title, Root = f } }; }
        public override string[] Processes => new[] { Title };
        protected override string Proxy => "winhttp.dll";

        static readonly string[] kinds = { "plugins", "patchers" };
        static string At(string kind, bool on) => Path.Combine(on ? "BepInEx" : @"BepInEx\apex-off", kind);

        static IEnumerable<string> Names(string at) => !Directory.Exists(at) ? new string[0]
            : Directory.GetDirectories(at).Where(d => Directory.EnumerateFiles(d, "*.dll", SearchOption.AllDirectories).Any()).Select(Path.GetFileName).Concat(Directory.GetFiles(at, "*.dll").Select(Path.GetFileNameWithoutExtension));
        protected override IEnumerable<string> Installed(Target t) => Names(Path.Combine(t.Root, At("plugins", true))).Concat(Names(Path.Combine(t.Root, At("plugins", false))));

        static bool Has(string at) => Directory.Exists(at) || File.Exists(at + ".dll");
        protected override bool? State(Target t, string id) => Has(Path.Combine(t.Root, At("plugins", true), id)) ? true : Has(Path.Combine(t.Root, At("plugins", false), id)) ? false : (bool?)null;

        protected override void Switch(Target t, Mod m, bool on)
        {
            foreach (var kind in kinds)
                foreach (var end in new[] { "", ".dll" })
                {
                    string a = Path.Combine(t.Root, At(kind, !on), m.Id + end), b = Path.Combine(t.Root, At(kind, on), m.Id + end);
                    if (end == "" ? !Directory.Exists(a) : !File.Exists(a)) continue;
                    if (Directory.Exists(b)) Directory.Delete(b, true);
                    if (File.Exists(b)) File.Delete(b);
                    Directory.CreateDirectory(Path.GetDirectoryName(b)); Directory.Move(a, b);
                }
        }

        /// <summary>Where the files for this game lie in a mod.</summary>
        protected virtual string From(Target t, Mod m, string kind) => Path.Combine(m.Source, kind);
        protected override void Put(Target t, Mod m, Action<string> say)
        {
            int n = 0;
            foreach (var kind in kinds) { var from = From(t, m, kind); if (Directory.Exists(from)) n += CopyNew(t, from, Path.Combine(At(kind, true), m.Id)); }
            say(m.Title + (n == 0 ? " is up to date" : $" injected, {n} files"));
        }

        protected override void Drop(Target t, Mod m)
        {
            foreach (var kind in kinds) foreach (var on in new[] { true, false }) { var d = Path.Combine(t.Root, At(kind, on), m.Id); if (Directory.Exists(d)) Directory.Delete(d, true); }
        }

        protected override string Unpack(string file, string temp)
        {
            var id = Id(Path.GetFileNameWithoutExtension(file)); var to = Path.Combine(temp, "out", id);
            if (file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) { Directory.CreateDirectory(Path.Combine(to, "plugins")); File.Copy(file, Path.Combine(to, "plugins", Path.GetFileName(file))); return id; }
            if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new Trouble($"A {Title} mod is a .dll or a .zip.");
            var at = Path.Combine(temp, "in"); Unzip(file, at);
            if (new[] { "BepInEx.Core.dll", "BepInEx.Preloader.dll" }.Any(n => Directory.GetFiles(at, n, SearchOption.AllDirectories).Any())) throw new Trouble("That zip is a mod loader. Apex Loader already brings one, so just add the mods.");
            if (!Directory.GetFiles(at, "*.dll", SearchOption.AllDirectories).Any()) throw new Trouble($"There is no {Title} mod in that zip. It should have a .dll inside.");
            bool any = false;
            foreach (var kind in kinds)
                foreach (var d in Directory.GetDirectories(at, kind, SearchOption.AllDirectories))
                {
                    // plugins\Name\... becomes our own folder with that name, so the name does not appear twice
                    var inner = Directory.GetDirectories(d); CopyAll(inner.Length == 1 && Directory.GetFiles(d).Length == 0 ? inner[0] : d, Path.Combine(to, kind)); any = true;
                }
            if (!any) CopyAll(at, Path.Combine(to, "plugins"));
            return id;
        }
    }

    /// <summary>An Unreal game in five chapters, its mods run on UE4SS.</summary>
    class Poppy : Game
    {
        public Poppy() { Key = "poppy"; Title = "Poppy Playtime"; SteamFolder = "Poppy Playtime"; SteamId = 1721470; Loader = "UE4SS"; Kinds = "*.zip;*.pak"; Hint = "Press Right Shift in the game to open the menu"; }

        static readonly Dictionary<string, string> chapters = new Dictionary<string, string> { ["Poppy_Playtime"] = "Chapter 1", ["Playtime_Prototype4"] = "Chapter 2", ["Playtime_Chapter3"] = "Chapter 3", ["ch4_pro"] = "Chapter 4", ["ch5_pro"] = "Chapter 5" };
        /// <summary>These come with UE4SS, nobody chose them.</summary>
        static readonly HashSet<string> parts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "shared", "Keybinds", "BPML_GenericFunctions", "BPModLoaderMod", "CheatManagerEnablerMod", "ConsoleCommandsMod", "ConsoleEnablerMod", "LineTraceMod", "SplitScreenMod", "ActorDumperMod", "EventViewerMod", "jsbLuaProfilerMod" };

        public override bool IsGame(string folder) => Directory.Exists(folder) && Find(folder).Any();
        protected virtual IEnumerable<Target> Find(string folder)
        {
            foreach (var a in Directory.GetDirectories(folder))
                foreach (var b in Directory.GetDirectories(a))
                {
                    var own = Path.GetFileName(b); if (!chapters.TryGetValue(own, out var name)) continue;
                    var win = Path.Combine(b, @"Binaries\Win64");
                    if (File.Exists(Path.Combine(win, own + "-Win64-Shipping.exe"))) yield return new Target { Name = name, Root = win };
                }
        }
        public override List<Target> Targets() { var f = Folder; return f == null ? new List<Target>() : Find(f).OrderBy(t => t.Name).ToList(); }
        public override string[] Processes => chapters.Keys.Select(k => k + "-Win64-Shipping").Concat(new[] { "PlaytimeLauncher-Win64-Shipping", "PlaytimeLauncher" }).ToArray();
        protected override string Proxy => "dwmapi.dll";
        protected override string Heart => @"ue4ss\UE4SS.dll";

        const string Shelf = @"ue4ss\Mods";
        static string Dir(Target t, string id) => Path.Combine(t.Root, Shelf, id);
        static string Names(Target t) => Path.Combine(t.Root, Shelf, "mods.txt");
        static string PakShelf(Target t) => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(t.Root)), @"Content\Paks\LogicMods");
        static string[] Paks(Mod m) => m.Source == null || !Directory.Exists(Path.Combine(m.Source, "paks")) ? new string[0] : Directory.GetFiles(Path.Combine(m.Source, "paks"));

        protected override IEnumerable<string> Installed(Target t) => !Directory.Exists(Path.Combine(t.Root, Shelf)) ? new string[0]
            : Directory.GetDirectories(Path.Combine(t.Root, Shelf)).Where(d => Directory.Exists(Path.Combine(d, "Scripts")) || Directory.Exists(Path.Combine(d, "dlls"))).Select(Path.GetFileName).Where(n => !parts.Contains(n));

        static Regex Line(string id) => new Regex(@"^[ \t]*" + Regex.Escape(id) + @"[ \t]*:[ \t]*([01])", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        protected override bool? State(Target t, string id)
        {
            if (!Directory.Exists(Dir(t, id))) return null;
            if (File.Exists(Path.Combine(Dir(t, id), "enabled.txt"))) return true;
            var said = File.Exists(Names(t)) ? Line(id).Match(File.ReadAllText(Names(t))) : Match.Empty;
            return said.Success && said.Groups[1].Value == "1";
        }

        protected override void Switch(Target t, Mod m, bool on)
        {
            var mark = Path.Combine(Dir(t, m.Id), "enabled.txt");
            if (on) { if (!File.Exists(mark)) File.WriteAllText(mark, ""); return; }
            if (File.Exists(mark)) File.Delete(mark);
            if (File.Exists(Names(t))) { var all = File.ReadAllText(Names(t)); var now = Line(m.Id).Replace(all, x => x.Value.Substring(0, x.Value.Length - 1) + "0"); if (now != all) File.WriteAllText(Names(t), now); }
            foreach (var p in Paks(m)) { var f = Path.Combine(PakShelf(t), Path.GetFileName(p)); if (File.Exists(f)) File.Delete(f); }
        }

        protected override void Put(Target t, Mod m, Action<string> say)
        {
            int n = 0; var from = Path.Combine(m.Source, "mod");
            if (Directory.Exists(from)) n = CopyNew(t, from, Path.Combine(Shelf, m.Id));
            Directory.CreateDirectory(Dir(t, m.Id)); Switch(t, m, true);        // the folder also remembers a mod that is only a .pak
            foreach (var p in Paks(m)) { var to = Path.Combine(PakShelf(t), Path.GetFileName(p)); if (File.Exists(to) && Safe.Equal(p, to)) continue; Directory.CreateDirectory(PakShelf(t)); File.Copy(p, to, true); n++; }
            say(m.Title + (n == 0 ? " is up to date" : $" injected, {n} files"));
        }

        protected override void Drop(Target t, Mod m) { if (Directory.Exists(Dir(t, m.Id))) { Switch(t, m, false); Directory.Delete(Dir(t, m.Id), true); } }

        protected override string Unpack(string file, string temp)
        {
            var id = Id(Path.GetFileNameWithoutExtension(file)); var at = Path.Combine(temp, "in");
            if (file.EndsWith(".pak", StringComparison.OrdinalIgnoreCase)) { var p = Path.Combine(temp, "out", id, "paks"); Directory.CreateDirectory(p); File.Copy(file, Path.Combine(p, Path.GetFileName(file))); return id; }
            if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new Trouble($"A {Title} mod is a .zip or a .pak.");
            Unzip(file, at);
            var all = Directory.GetFiles(at, "*", SearchOption.AllDirectories);
            bool Start(string f) { var d = Path.GetFileName(Path.GetDirectoryName(f)); return Same(d, "Scripts") && Same(Path.GetFileName(f), "main.lua") || Same(d, "dlls") && Same(Path.GetFileName(f), "main.dll"); }
            var mods = all.Where(Start).Select(f => Path.GetDirectoryName(Path.GetDirectoryName(f))).Distinct().Where(d => !parts.Contains(Path.GetFileName(d))).ToList();
            var paks = all.Where(f => new[] { ".pak", ".ucas", ".utoc" }.Contains(Path.GetExtension(f).ToLowerInvariant())).ToList();
            if (mods.Count == 0 && paks.Count == 0) throw new Trouble($"There is no {Title} mod in that zip. It should have a Scripts folder or a .pak inside.");
            if (mods.Count > 1) throw new Trouble("There is more than one mod in that zip. Add them one at a time.");
            if (mods.Count == 1) { if (!Same(mods[0], at)) id = Id(Path.GetFileName(mods[0])); CopyAll(mods[0], Path.Combine(temp, "out", id, "mod")); }
            foreach (var p in paks) { if (mods.Count == 1 && p.StartsWith(mods[0] + "\\", StringComparison.OrdinalIgnoreCase)) continue; var to = Path.Combine(temp, "out", id, "paks"); Directory.CreateDirectory(to); File.Copy(p, Path.Combine(to, Path.GetFileName(p)), true); }
            return id;
        }
    }

    /// <summary>One Unreal game instead of five chapters, with the same mod loader. Its program is looked for, because the menu was written without the game.</summary>
    sealed class Charles : Poppy
    {
        public Charles() { Key = "charles"; Title = SteamFolder = "Choo-Choo Charles"; SteamId = 1766740; }
        protected override IEnumerable<Target> Find(string folder)
        {
            foreach (var a in Directory.GetDirectories(folder)) { var win = Path.Combine(a, @"Binaries\Win64"); if (Directory.Exists(win) && Directory.GetFiles(win, "*-Win64-Shipping.exe").Any()) yield return new Target { Name = Title, Root = win }; }
        }
        public override string[] Processes => Targets().SelectMany(t => Directory.GetFiles(t.Root, "*-Win64-Shipping.exe")).Select(Path.GetFileNameWithoutExtension).ToArray();
        protected override string LoaderFiles(Target t) => Path.Combine(Here.App, "Packages", "poppy", "loader");
    }
}