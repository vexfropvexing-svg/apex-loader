#if TEST
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ApexLoader
{
    /// <summary>Takes pictures of the window and tries adding, switching and removing mods. Only in the test build, only on copies of the games.</summary>
    static class Test
    {
        static void Wait(double s) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(s) }; t.Tick += (a, b) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }

        public static int Run(Application app, string work)
        {
            if (work == "clean") { Removal.TakeOut(); return 0; }
            if (work == "look") { var u = Update.Look(); if (u == null) return 10; try { u.Fetch(p => { }); return 11; } catch (Trouble) { return Directory.GetFiles(Path.Combine(Here.Data, "update")).Length == 0 ? 12 : 13; } }
            if (work == "update")
            {
                var m = new MainWindow(); bool closed = false; m.Window.Closed += (a, b) => closed = true; m.Window.ShowActivated = false; m.Window.Show(); Wait(2.5); var ub = m.Window.Get<Button>("UpdateButton"); if (!ub.IsVisible) return 20;
                m.Window.Dispatcher.BeginInvoke(new Action(() => ub.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)))); for (int i = 0; i < 150 && !closed; i++) Wait(0.1); return closed ? 0 : 21;
            }
            if (work.StartsWith("talk|")) app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            if (work.StartsWith("talk|")) return Talk(work.Substring(5));
            if (work == "open") { var g = Game.All.First(x => x.Key == "howtofish"); if (!g.Running()) return 30; return g.Close() && !g.Running() ? 0 : 31; }
            var log = new StringWriter(); int bad = 0;
            void Check(string what, bool ok, object more = null) { log.WriteLine($"{(ok ? "PASS" : "FAIL")} {what} {more}"); if (!ok) bad++; }
            string Fails(Action a) { try { a(); return "no complaint"; } catch (Trouble t) { return t.Message; } }

            var main = new MainWindow(); var w = main.Window; w.ShowActivated = false; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -3000; w.Top = 0; w.Show();
            var bonk = Game.All[0]; var poppy = Game.All[1]; var under = Game.All[2]; var fish = Game.All[3]; var tear = Game.All[4]; var gmod = Game.All[5];
            Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-megabonk.png")); main.Show(poppy); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-poppy.png")); main.Show(under); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-undertale.png")); main.Show(fish); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-fish.png")); main.Show(tear); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-teardown.png")); main.Show(gmod); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-gmod.png")); foreach (var n in new[] { "valheim", "charles", "parcel", "prison" }) { main.Show(Game.All.First(g => g.Key == n)); Wait(0.7); Ui.Shot(w, Path.Combine(work, "app-" + n + ".png")); }

            if (Environment.GetEnvironmentVariable("APEXLOADER_FEED") != null) { Wait(2); var ub = w.Get<Button>("UpdateButton"); Check("the update shows up", ub.IsVisible, w.Get<TextBlock>("UpdateText").Text); Ui.Shot(w, Path.Combine(work, "app-update.png")); }
            var files = Path.Combine(work, "mods");
            if (Directory.Exists(files))
            {
                string F(string n) => Path.Combine(files, n);
                Check("a .dll mod", bonk.Add(F("Lone.dll")).On); Check("a Megabonk zip", bonk.Add(F("Bonk.zip")).Source != null);
                Check("a Poppy zip", poppy.Add(F("PoppyLua.zip")).Id == "FunMod"); Check("a .pak", poppy.Add(F("Skin.pak")).On);
                string outside = Fails(() => bonk.Add(F("Evil.zip"))), empty = Fails(() => poppy.Add(F("Bonk.zip"))), wrong = Fails(() => bonk.Add(F("PoppyLua.zip"))), broken = Fails(() => bonk.Add(F("Broken.zip")));
                Check("a zip that breaks out is refused", outside.Contains("outside"), outside); Check("a Megabonk mod is refused by Poppy", empty.Contains("no Poppy"), empty); Check("a Poppy mod is refused by Megabonk", wrong.Contains("no Megabonk"), wrong); Check("a broken zip is refused", broken.Contains("broken"), broken);
                Check("nothing left over", !Directory.GetDirectories(Here.Data, "unpack-*").Any());
                var argon = poppy.Mods().First(m => m.Id == "ArgonPoppyPlaytime"); var apex = poppy.Mods().First(m => m.Id == "ApexPoppyPlaytime");
                Check("Apex is on, Argon waits", apex.On && apex.Ours && !argon.On && !argon.Ours);
                Check("switching to Argon switches the other off", poppy.Want(argon, true) == apex.Title && !poppy.Mods().First(m => m.Id == apex.Id).On); Check("and back", poppy.Want(apex, true) == argon.Title);
                var ours = under.Mods().First(m => m.Id == "ApexUndertale"); Check("Apex Undertale is on", ours.On && ours.Ours);
                var own = under.Add(F("OwnTale.zip")); Check("an Undertale zip goes in and ours waits", own.On && !under.Mods().First(m => m.Id == ours.Id).On); Check("a zip without data.win is refused", Fails(() => under.Add(F("Bonk.zip"))).Contains("no Undertale"));
                Check("back to ours", under.Want(ours, true) == own.Title && !under.Mods().First(m => m.Id == own.Id).On);
                Check("How to Fish and its mod are found", fish.Folder != null && fish.Mods().Any(m => m.Id == "ApexHowToFish" && m.On && m.Ours)); Check("a How to Fish .dll goes in", fish.Add(F("Lone.dll")).On); Check("a Poppy mod is refused by How to Fish", Fails(() => fish.Add(F("PoppyLua.zip"))).Contains("no How to Fish"));
                Check("Teardown and its mod are found", tear.Folder != null && tear.Mods().Any(m => m.Id == "ApexTeardown" && m.On && m.Ours)); Check("the player's own Teardown mods are not listed", !tear.Mods().Any(m => m.Id == "My Map")); Check("a Teardown zip goes in", tear.Add(F("TearMod.zip")).Id == "TearMod"); Check("a zip without info.txt is refused", Fails(() => tear.Add(F("Bonk.zip"))).Contains("no Teardown")); var same = Fails(() => tear.Add(F("MyMap.zip"))); Check("the player's own mod is not written over", same.Contains("already have"), same);
                Check("Garry's Mod and its mod are found", gmod.Folder != null && gmod.Mods().Any(m => m.Id == "apex_garrysmod" && m.On && m.Ours)); Check("the player's own addons are not listed", !gmod.Mods().Any(m => m.Id == "my_addon")); Check("an addon zip goes in", gmod.Add(F("GAddon.zip")).Id == "gaddon"); Check("a zip without an addon is refused", Fails(() => gmod.Add(F("Bonk.zip"))).Contains("no Garry")); Check("the player's own addon is not written over", Fails(() => gmod.Add(F("GOwn.zip"))).Contains("already have")); Check("a folder without the game does not count", !gmod.IsGame(Path.Combine(work, "gmod-empty")));
                foreach (var (n, id) in new[] { ("valheim", "ApexUnityGames"), ("charles", "ApexChooChooCharles"), ("parcel", "ApexUnityGames"), ("prison", "ApexUnityGames") }) { var g = Game.All.First(q => q.Key == n); Check(g.Title + " and its mod are found", g.Folder != null && g.Targets().Count == 1 && g.Processes.Length == 1 && g.Mods().Any(m => m.Id == id && m.On && m.Ours), g.Folder); }
                main.Show(bonk); Wait(0.8); Ui.Shot(w, Path.Combine(work, "app-added.png"));
                var d = Dialog.Make(w, "Remove Bonk?", "It is taken out of the game and deleted from Apex Loader. The file you added it from stays where it is.", "Remove", null); d.ShowActivated = false; d.WindowStartupLocation = WindowStartupLocation.Manual; d.Left = -3000; d.Show(); Wait(0.6); Ui.Shot(d, Path.Combine(work, "app-dialog.png")); d.Close();
            }
            File.WriteAllText(Path.Combine(work, "ui.txt"), log.ToString()); return bad;
        }

        static IEnumerable<T> Within<T>(DependencyObject o) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); if (c is T t) yield return t; foreach (var x in Within<T>(c)) yield return x; }
        }

        /// <summary>Feedback and the admin page, with a pretend GitHub that remembers what it was asked.</summary>
        static int Talk(string work)
        {
            var log = new StringWriter(); int bad = 0; var asked = new List<string>(); string who = "somebody-else", answer = null;
            void Check(string what, bool ok, object more = null) { log.WriteLine($"{(ok ? "PASS" : "FAIL")} {what} {more}"); if (!ok) bad++; }
            string Issue(int n, string title, string body, string state, params string[] labels) => $"{{\"number\":{n},\"comments\":{n % 3},\"title\":\"{title}\",\"body\":{body},\"state\":\"{state}\",\"created_at\":\"2026-12-2{n}T10:00:00Z\",\"user\":{{\"login\":\"player{n}\"}},\"labels\":[{string.Join(",", labels.Select(l => $"{{\"name\":\"{l}\"}}"))}]}}";
            var good = "[" + string.Join(",", Issue(1, "Menu does not open in Megabonk", "\"### What goes wrong?\\n\\nI press Right Shift and nothing happens.\\n\\n### Version\\n\\n1.0.0\"", "open", "bug"), Issue(2, "Add Valheim", "\"Flying and god mode please\"", "open", "game suggestion"), Issue(3, "Love the leaf", "null", "open"), Issue(4, "Add Muck", "\"Item spawner\"", "open", "game suggestion", "planned"), Issue(5, "Old bug", "\"Gone now\"", "closed", "bug"),
                Issue(6, "A pull request", "\"x\"", "open").Replace("\"number\":6", "\"pull_request\":{},\"number\":6")) + "]";
            Admin.Fake = q => { asked.Add(q); if (q.StartsWith("api user")) return who + "\n"; if (q.StartsWith("api")) return answer ?? good; return ""; };
            Window Out(Window x) { x.ShowActivated = false; x.WindowStartupLocation = WindowStartupLocation.Manual; x.Left = -3000; x.Top = 0; x.Show(); return x; }
            void Press(System.Windows.Controls.Primitives.ButtonBase b) { b.Dispatcher.BeginInvoke(new Action(() => b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)))); Wait(0.6); }

            Check("somebody else is not the owner", !Admin.IsHere());
            var m = Out(new MainWindow().Window); Wait(0.8); Check("and sees no admin button", !m.Get<Button>("AdminButton").IsVisible); Check("but the feedback button", m.Get<Button>("FeedbackButton").IsVisible);
            string sent = null; var f = Feedback.Make(m, u => sent = u); Out(f); Wait(0.6);
            var send = Within<Button>(f).First(b => (b.Content as string) == "Continue on GitHub"); var boxes = Within<TextBox>(f).ToList(); Check("empty cannot be sent", !send.IsEnabled);
            Within<RadioButton>(f).First(r => (string)r.Content == "Game suggestion").IsChecked = true; boxes[0].Text = "Valheim & more?"; boxes[1].Text = "Flying, 100% god mode\r\n#1 wish: caf\u00e9"; Wait(0.3); Check("filled in can be sent", send.IsEnabled); Ui.Shot(f, Path.Combine(work, "app-feedback.png"));
            Press(send); Check("goes to the right form", sent != null && sent.StartsWith(Hub.Page + "/issues/new?template=game.yml&title=Valheim%20%26%20more%3F&"), sent); Check("the text survives", sent != null && Uri.UnescapeDataString(sent.Substring(sent.IndexOf("&details=") + 9)).Contains("#1 wish: caf\u00e9"));
            var big = Feedback.Link(Section.All[0], "x", string.Concat(Enumerable.Repeat("\ud83c\udf43", 1400))); Check("a long one still fits", big.Length <= 6000 && Uri.IsWellFormedUriString(big, UriKind.Absolute), big.Length); m.Close();

            m = Out(new MainWindow().Window); var li = Out(Options.License(m)); Wait(0.6); Check("the license can be read again", Within<TextBlock>(li).Any(x => x.Text.Contains("12. Changes") && x.Text == Ui.Text("License.txt"))); Ui.Shot(li, Path.Combine(work, "app-license.png")); li.Close();
            string did = ""; var deeds = new Options.Deeds { Pick = g => did += g.Key + " ", Log = () => did += "log ", Remove = () => did += "remove ", Changed = () => did += "changed ", Look = () => System.Threading.Tasks.Task.FromResult("nothing newer") };
            var o = Out(Options.Make(m, deeds)); Wait(0.7); Ui.Shot(o, Path.Combine(work, "app-settings.png")); var sw = Within<CheckBox>(o).ToList(); Check("three switches, a folder for every game", sw.Count == 3 && Within<Button>(o).Count(b => (string)(b.Content as string) == "Change" || (b.Content as string) == "Choose") == Game.All.Length);
            Check("they start as they should", sw[0].IsChecked == true && sw[1].IsChecked == false && sw[2].IsChecked == true); sw[2].IsChecked = false; Press(sw[2]); Check("a switch is kept", Settings.Get(Options.Updates) == "0" && File.ReadAllText(Path.Combine(Here.Data, "settings.txt")).Contains("app.updates=0"), did); Settings.Set(Options.Updates, "1");
            Press(Within<Button>(o).First(b => (b.Content as string) == "Look now")); Check("looking now answers", Within<TextBlock>(o).Any(x => x.Text == "nothing newer")); Press(Within<Button>(o).First(b => (b.Content as string) == "Open")); Check("the log opens from here", did.Contains("log"));
            Within<ScrollViewer>(o).First().ScrollToEnd(); Wait(0.3); Ui.Shot(o, Path.Combine(work, "app-settings-end.png")); Press(Within<Button>(o).First(b => (b.Content as string) == "Remove")); Check("removing closes the page first", did.Contains("remove") && !o.IsVisible); m.Close();

            who = Hub.Owner; Admin.OtherPc = "another-pc"; int before = asked.Count; Check("the owner on another PC is no admin", !Admin.IsHere() && asked.Count == before); Admin.OtherPc = null; Check("the owner is known", Admin.IsHere()); m = Out(new MainWindow().Window); Wait(1.2); Check("the owner gets the admin button", m.Get<Button>("AdminButton").IsVisible, m.Get<Button>("AdminButton").Content); Check("with how many are new", (string)m.Get<Button>("AdminButton").Content == "Admin, 3 new"); Ui.Shot(m, Path.Combine(work, "app-admin-button.png"));
            var all = Admin.Read(); Check("five entries, no pull request", all.Count == 5); Check("sections come from the labels", all[0].Section.Label == "bug" && all[1].Section.Label == "game suggestion" && all[2].Section.Label == "feedback"); Check("form headings read well", all[0].Text.StartsWith("What goes wrong?\nI press"), all[0].Text.Replace("\n", "/"));
            List<Entry> seen = null; var a = Out(Admin.Make(m, all, x => seen = x)); Wait(0.8); Ui.Shot(a, Path.Combine(work, "app-admin.png"));
            int Rows(string words) => Within<Button>(a).Count(b => (b.Content as string) == words); Check("three new ones are shown", Rows("Plan it") == 3);
            Press(Within<Button>(a).First(b => (b.Content as string) == "Plan it")); Check("planning asks GitHub", asked.Last() == $"issue edit 3 --repo {Hub.Repo} --add-label planned", asked.Last()); Check("and it leaves the list", Rows("Plan it") == 2 && Admin.Fresh(seen) == 2);
            Press(Within<Button>(a).First(b => (b.Content as string) == "Done")); Check("done closes it", asked.Last() == $"issue close 2 --repo {Hub.Repo}", asked.Last()); Check("one left", Rows("Plan it") == 1);
            Within<RadioButton>(a).First(r => (r.Tag as string) == "Done").IsChecked = true; Wait(0.5); Check("the done list has two", Rows("Open again") == 2);
            Check("no push button without the right to", Rows("Push an update") == 0);
            var fake = Path.Combine(work, "send.ps1"); bool? told = null, yes = false; Push.Other = fake;
            File.WriteAllText(fake, "param($Kind,$NotesFile) \"STEP 40 Building\"; Start-Sleep 2; [IO.File]::WriteAllText(\"$PSScriptRoot\\sent.txt\",\"$Kind|\"+[IO.File]::ReadAllText($NotesFile)); if($Kind -eq 'update'){ 'TROUBLE Nothing was sent.'; exit 1 }; 'STEP 100 Done'");
            var pw = Out(Push.Make(m, (x, y) => yes == true, x => told = x)); Wait(0.6); var pb = Within<Button>(pw).First(b => (b.Content as string) == "Push to everyone"); var pt = Within<TextBox>(pw).First(); var mark = Path.Combine(work, "sent.txt"); File.Delete(mark);
            bool Says(string words) => Within<TextBlock>(pw).Any(x => x.Text.StartsWith(words));
            Check("push needs words", !pb.IsEnabled); pt.Text = "Caf\u00e9 \"quotes\" $(1+1)\r\n- second"; Wait(0.2); Check("and then can go", pb.IsEnabled); Ui.Shot(pw, Path.Combine(work, "app-push.png"));
            Press(pb); Wait(3); Check("a no sends nothing", !File.Exists(mark) && pb.IsEnabled); yes = true;
            Press(pb); Wait(1); pw.Close(); Check("it stays open while it works", pw.IsVisible && !pb.IsEnabled); Ui.Shot(pw, Path.Combine(work, "app-pushing.png")); Wait(5); Check("trouble is shown and can be tried again", Says("Nothing was sent") && pb.IsEnabled && told == null); Check("the words arrive whole", File.Exists(mark) && File.ReadAllText(mark) == "update|Caf\u00e9 \"quotes\" $(1+1)\r\n- second", File.Exists(mark) ? File.ReadAllText(mark) : "nothing");
            Within<RadioButton>(pw).First(r => (string)r.Content == "Full app update").IsChecked = true; Press(pb); Wait(6); Check("the full one goes through", told == true && Says("It is online") && File.ReadAllText(mark).StartsWith("full|")); pw.Close();
            Push.Other = null; pw = Out(Push.Make(m, (x, y) => true, x => told = x)); Wait(0.4); Within<TextBox>(pw).First().Text = "something"; Press(Within<Button>(pw).First(b => (b.Content as string) == "Push to everyone")); Check("without the source it says so", Says("The source of Apex Loader was not found")); pw.Close();
            var a2 = Out(Admin.Make(m, all, x => { }, x => told = null)); Wait(0.6); Ui.Shot(a2, Path.Combine(work, "app-admin.png")); Press(Within<Button>(a2).First(b => (b.Content as string) == "Push an update")); Check("the admin page has the button", told == null); a2.Close();
            answer = "not json"; Press(Within<Button>(a).First(b => (b.Content as string) == "Refresh")); Check("nonsense from GitHub does not crash it", Within<TextBlock>(a).Any(x => x.Text.StartsWith("GitHub sent something unexpected")) && Rows("Open again") == 2);
            answer = "[]"; Press(Within<Button>(a).First(b => (b.Content as string) == "Refresh")); Within<RadioButton>(a).First(r => (r.Tag as string) == "New").IsChecked = true; Wait(0.4); Check("an empty list says so", Within<TextBlock>(a).Any(x => x.Text.StartsWith("Nothing new here")));
            a.Close(); m.Close(); File.WriteAllText(Path.Combine(work, "talk.txt"), log.ToString()); return bad;
        }
    }
}
#endif
