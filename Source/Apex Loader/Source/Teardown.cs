using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ApexLoader
{
    /// <summary>Its mods lie in Documents.</summary>
    sealed class Teardown : Folders
    {
        public Teardown() { Key = "teardown"; Title = "Teardown"; SteamFolder = "Teardown"; SteamId = 1167630; Loader = "Teardown's own mod menu"; Kinds = "*.zip"; Hint = "Once in Teardown: Mods, Global, switch Apex Teardown on. Then press Insert in a level"; }
        public override bool IsGame(string folder) => File.Exists(Path.Combine(folder, "teardown.exe"));
        static string Shelf => Path.Combine(Here.TestSteam != null ? Path.Combine(Here.TestSteam, "Documents") : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Teardown");
        public override List<Target> Targets() => Folder == null ? new List<Target>() : new List<Target> { new Target { Name = "Teardown", Root = Shelf } };
        public override string[] Processes => new[] { "teardown" };
        protected override string On => "mods";
        protected override string Off => "mods-off";
        protected override bool IsMod(string d) => File.Exists(Path.Combine(d, "info.txt")) && (File.Exists(Path.Combine(d, "main.lua")) || File.Exists(Path.Combine(d, "main.xml")) || Directory.GetFiles(d, "*.xml").Any());
        protected override string Wanted => "It should have an info.txt and a main.lua or main.xml inside.";
    }

    /// <summary>Its mods are called addons. Ours only wakes up when somebody plays alone.</summary>
    sealed class GarrysMod : Folders
    {
        public GarrysMod() { Key = "garrysmod"; Title = "Garry's Mod"; SteamFolder = "GarrysMod"; SteamId = 4000; Loader = "Garry's Mod's own addons"; Kinds = "*.zip"; Hint = "Start a single player game, then press Right Shift"; }
        // Steam leaves the folder behind when the game is gone
        public override bool IsGame(string folder) => Directory.Exists(Path.Combine(folder, "garrysmod")) && new[] { "gmod.exe", "hl2.exe", @"bin\win64\gmod.exe" }.Any(x => File.Exists(Path.Combine(folder, x)));
        public override List<Target> Targets() { var f = Folder; return f == null ? new List<Target>() : new List<Target> { new Target { Name = Title, Root = Path.Combine(f, "garrysmod") } }; }
        public override string[] Processes => new[] { "gmod" };
        protected override string On => "addons";
        protected override string Off => "apex-off";
        protected override bool IsMod(string d) => new[] { "lua", "gamemodes", "materials", "models", "maps", "sound" }.Any(x => Directory.Exists(Path.Combine(d, x)));
        protected override string Wanted => "It should have a lua, models or maps folder inside.";
    }

    /// <summary>A game that knows mods by itself: each is a folder. Other mods in there belong to the player, so only ours and added ones are ever touched.</summary>
    abstract class Folders : Game
    {
        /// <summary>Where mods lie, and where they wait while they are off.</summary>
        protected abstract string On { get; }
        protected abstract string Off { get; }
        protected abstract bool IsMod(string folder);
        protected abstract string Wanted { get; }
        public override bool NeedsLoader => false;
        protected override string Proxy => "";
        protected override string Heart => "";

        string At(Target t, string id, bool on) => Path.Combine(t.Root, on ? On : Off, id);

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

        public override void PutLoader(Target t, Action<string> say, Action<int, int> step) => say(Title + " loads mods by itself");
        public override bool Sleep(Target t) { bool any = false; foreach (var m in Mods()) if (State(t, m.Id) == true) { Switch(t, m, false); any = true; } return any; }

        protected override string Unpack(string file, string temp)
        {
            if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new Trouble($"A {Title} mod is a .zip.");
            var at = Path.Combine(temp, "in"); Unzip(file, at);
            // Only the outermost folder of a mod counts, a part of it can look like one too
            var all = new[] { at }.Concat(Directory.GetDirectories(at, "*", SearchOption.AllDirectories)).Where(IsMod).ToList(); all = all.Where(d => !all.Any(o => d.StartsWith(o + "\\", StringComparison.OrdinalIgnoreCase))).ToList();
            if (all.Count != 1) throw new Trouble(all.Count == 0 ? $"There is no {Title} mod in that zip. " + Wanted : "There is more than one mod in that zip. Add them one at a time.");
            var id = Id(Same(all[0], at) ? Path.GetFileNameWithoutExtension(file) : Path.GetFileName(all[0]));
            // A folder with that name that did not come from us is the player's own, it must not be written over
            foreach (var t in Targets()) if (State(t, id) != null && !Mods().Any(m => Same(m.Id, id)) && !FromUs(t, Path.Combine(On, id))) throw new Trouble("You already have a mod called " + id + " in " + Title + ".");
            CopyAll(all[0], Path.Combine(temp, "out", id)); return id;
        }
    }
}
