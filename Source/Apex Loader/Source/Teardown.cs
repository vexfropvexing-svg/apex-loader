using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ApexLoader
{
    /// <summary>Teardown knows mods by itself: each is a folder in Documents. Other mods in there belong to the player, so only ours and added ones are ever touched.</summary>
    sealed class Teardown : Game
    {
        public Teardown() { Key = "teardown"; Title = "Teardown"; SteamFolder = "Teardown"; SteamId = 1167630; Loader = "Teardown's own mod menu"; Kinds = "*.zip"; Hint = "Once in Teardown: Mods, Global, switch Apex Teardown on. Then press Insert in a level"; }
        public override bool IsGame(string folder) => File.Exists(Path.Combine(folder, "teardown.exe"));
        static string Shelf => Path.Combine(Here.TestSteam != null ? Path.Combine(Here.TestSteam, "Documents") : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Teardown");
        public override List<Target> Targets() => Folder == null ? new List<Target>() : new List<Target> { new Target { Name = "Teardown", Root = Shelf } };
        public override string[] Processes => new[] { "teardown" };
        public override bool NeedsLoader => false;
        protected override string Proxy => "";
        protected override string Heart => "";

        const string On = "mods", Off = "mods-off";
        static string At(Target t, string id, bool on) => Path.Combine(t.Root, on ? On : Off, id);

        public override bool Ready(Target t) => Mods().Any(m => State(t, m.Id) == true);
        protected override IEnumerable<string> Installed(Target t) => new string[0];
        protected override bool? State(Target t, string id) => Directory.Exists(At(t, id, true)) ? true : Directory.Exists(At(t, id, false)) ? false : (bool?)null;
        protected override void Switch(Target t, Mod m, bool on)
        {
            string a = At(t, m.Id, !on), b = At(t, m.Id, on); if (!Directory.Exists(a)) return;
            if (Directory.Exists(b)) Directory.Delete(b, true);
            Directory.CreateDirectory(Path.GetDirectoryName(b)); Directory.Move(a, b);
        }
        protected override void Put(Target t, Mod m, Action<string> say) { int n = CopyNew(t, m.Source, Path.Combine(On, m.Id)); say(m.Title + (n == 0 ? " is up to date" : $" injected, {n} files")); }
        protected override void Drop(Target t, Mod m) { foreach (var on in new[] { true, false }) if (Directory.Exists(At(t, m.Id, on))) Directory.Delete(At(t, m.Id, on), true); }

        public override void PutLoader(Target t, Action<string> say, Action<int, int> step) => say("Teardown loads mods by itself");
        public override bool Sleep(Target t) { bool any = false; foreach (var m in Mods()) if (State(t, m.Id) == true) { Switch(t, m, false); any = true; } return any; }

        protected override string Unpack(string file, string temp)
        {
            if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new Trouble("A Teardown mod is a .zip.");
            var at = Path.Combine(temp, "in"); Unzip(file, at);
            var all = Directory.GetFiles(at, "info.txt", SearchOption.AllDirectories).Select(Path.GetDirectoryName).Where(d => File.Exists(Path.Combine(d, "main.lua")) || File.Exists(Path.Combine(d, "main.xml")) || Directory.GetFiles(d, "*.xml").Any()).ToList();
            if (all.Count != 1) throw new Trouble(all.Count == 0 ? "There is no Teardown mod in that zip. It should have an info.txt and a main.lua or main.xml inside." : "There is more than one mod in that zip. Add them one at a time.");
            var id = Id(Same(all[0], at) ? Path.GetFileNameWithoutExtension(file) : Path.GetFileName(all[0]));
            // A folder with that name that did not come from us is the player's own, it must not be written over
            foreach (var t in Targets()) if (State(t, id) != null && !Mods().Any(m => Same(m.Id, id)) && !FromUs(t, Path.Combine(On, id))) throw new Trouble("You already have a mod called " + id + " in Teardown.");
            CopyAll(all[0], Path.Combine(temp, "out", id)); return id;
        }
    }
}
