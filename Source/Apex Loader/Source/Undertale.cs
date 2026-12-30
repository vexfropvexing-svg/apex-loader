using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ApexLoader
{
    /// <summary>A GameMaker game. Its mods live inside data.win, so there is one at a time and the untouched file is kept next to it.</summary>
    sealed class Undertale : Game
    {
        public Undertale() { Key = "undertale"; Title = "Undertale"; SteamFolder = "Undertale"; SteamId = 391540; Loader = "Patcher"; Kinds = "*.zip;*.win"; Hint = "Press Right Shift in the game to open the menu"; }
        public override bool OnlyOne => true;
        public override bool IsGame(string folder) => File.Exists(Path.Combine(folder, "UNDERTALE.exe")) && (File.Exists(Path.Combine(folder, "data.win")) || File.Exists(Path.Combine(folder, "data.win" + Kept)));
        public override List<Target> Targets() { var f = Folder; return f == null ? new List<Target>() : new List<Target> { new Target { Name = "Undertale", Root = f } }; }
        public override string[] Processes => new[] { "UNDERTALE" };
        protected override string Proxy => "data.win";
        protected override string Heart => Note;

        const string Kept = ".original", Fresh = ".new", Note = "Apex Loader mod.txt";
        static string Win(Target t) => Path.Combine(t.Root, "data.win");

        /// <summary>The mod that is in the game and the hash of the file it made. Null when there is none, or when Steam put its own file back.</summary>
        static string[] Now(Target t, bool sure = false)
        {
            var note = Path.Combine(t.Root, Note); if (!File.Exists(note) || !File.Exists(Win(t)) || !File.Exists(Win(t) + Kept)) return null;
            var said = File.ReadAllLines(note); if (said.Length < 3 || said[2] != new FileInfo(Win(t)).Length.ToString()) return null;
            return sure && Patch.Hash(Win(t)) != said[1] ? null : said;
        }

        public override bool Ready(Target t) => Now(t) != null;
        protected override IEnumerable<string> Installed(Target t) { var now = Now(t); return now == null ? new string[0] : new[] { now[0] }; }
        protected override bool? State(Target t, string id) { var now = Now(t); return now != null && Same(now[0], id) ? true : (bool?)null; }
        protected override void Switch(Target t, Mod m, bool on) { if (!on) Restore(t); }
        protected override void Drop(Target t, Mod m) { if (State(t, m.Id) == true) Restore(t); }

        public override string Want(Mod m, bool on)
        {
            var other = on ? Mods().FirstOrDefault(x => x.On && !Same(x.Id, m.Id)) : null;
            if (on) foreach (var x in Mods()) Settings.Set(Key + ".mod." + x.Id, "0");
            Settings.Set(Key + ".mod." + m.Id, on ? "1" : "0");
            return other?.Title;
        }

        public override void PutLoader(Target t, Action<string> say, Action<int, int> step) { if (Now(t) == null) say("Your untouched game file is kept safe"); }

        /// <summary>Puts the untouched file back. When Steam already did, only our leftovers go.</summary>
        static bool Restore(Target t)
        {
            string win = Win(t), kept = win + Kept; bool ours = Now(t, true) != null;
            if (File.Exists(kept))
            {
                if (ours || !File.Exists(win)) { if (File.Exists(win)) File.Delete(win); File.Move(kept, win); } else File.Delete(kept);
            }
            foreach (var f in new[] { Path.Combine(t.Root, Note), win + Fresh }) if (File.Exists(f)) File.Delete(f);
            return ours;
        }
        public override bool Sleep(Target t) => Restore(t);
        public override int Clean(Target t) => Restore(t) ? 1 : 0;

        protected override void Put(Target t, Mod m, Action<string> say)
        {
            string win = Win(t), fresh = win + Fresh, patch = Path.Combine(m.Source, "changes.apex"), whole = Path.Combine(m.Source, "data.win");
            bool small = File.Exists(patch); if (!small && !File.Exists(whole)) throw new Trouble(m.Title + " has no game file inside.");
            var want = small ? Patch.Read(patch) : new[] { null, Patch.Hash(whole) };
            var now = Now(t, true); if (now != null && now[1] == want[1]) { say(m.Title + " is up to date"); return; }
            Restore(t);
            if (small && Patch.Hash(win) != want[0]) throw new Trouble("Your Undertale is not the version this mod is made for (1.08), or another mod already changed it. In Steam, open Undertale's properties, choose Installed Files and verify them, then try again.");
            try
            {
                if (small) Patch.Apply(win, patch, fresh); else File.Copy(whole, fresh, true);
                if (Patch.Hash(fresh) != want[1]) throw new Trouble("The modded file did not come out right, so nothing was changed.");
                File.Move(win, win + Kept); File.Move(fresh, win);
                File.WriteAllLines(Path.Combine(t.Root, Note), new[] { m.Id, want[1], new FileInfo(win).Length.ToString() });
            }
            finally { if (File.Exists(fresh)) File.Delete(fresh); }
            say(m.Title + " injected");
        }

        protected override string Unpack(string file, string temp)
        {
            var id = Id(Path.GetFileNameWithoutExtension(file)); var to = Path.Combine(temp, "out", id); var from = file;
            if (file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                var at = Path.Combine(temp, "in"); Unzip(file, at); var all = Directory.GetFiles(at, "data.win", SearchOption.AllDirectories);
                if (all.Length != 1) throw new Trouble(all.Length == 0 ? "There is no Undertale mod in that zip. It should have a data.win inside." : "There is more than one mod in that zip. Add them one at a time.");
                from = all[0];
            }
            else if (!file.EndsWith(".win", StringComparison.OrdinalIgnoreCase)) throw new Trouble("An Undertale mod is a data.win or a .zip with one inside.");
            using (var f = File.OpenRead(from)) { var b = new byte[4]; if (f.Read(b, 0, 4) != 4 || b[0] != 'F' || b[1] != 'O' || b[2] != 'R' || b[3] != 'M') throw new Trouble("That data.win is not a real one."); }
            Directory.CreateDirectory(to); File.Copy(from, Path.Combine(to, "data.win")); return id;
        }
    }
}
