using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ApexLoader
{
    /// <summary>The page of Apex Loader on GitHub.</summary>
    static class Hub
    {
        public const string Owner = "vexfropvexing-svg", Repo = Owner + "/apex-loader", Page = "https://github.com/" + Repo;
        public static void Open(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    /// <summary>One kind of feedback. The form with that name lies on GitHub and gives the entry its label.</summary>
    sealed class Section
    {
        public string Form, Label, One, Many, Ask, Hint;
        public static readonly Section[] All =
        {
            new Section { Form = "bug.yml", Label = "bug", One = "Bug", Many = "Bugs", Ask = "What goes wrong?", Hint = "What did you do, and what happened then?" },
            new Section { Form = "game.yml", Label = "game suggestion", One = "Game suggestion", Many = "Game suggestions", Ask = "Which game?", Hint = "What should the mod menu for it be able to do?" },
            new Section { Form = "feedback.yml", Label = "feedback", One = "Feedback", Many = "Feedback", Ask = "What is it about?", Hint = "What do you like, and what should be better?" },
        };
    }

    /// <summary>Writing feedback. It is sent on GitHub, by the person who wrote it.</summary>
    static class Feedback
    {
        const int Longest = 6000;

        public static string Link(Section s, string title, string text)
        {
            string head = $"{Hub.Page}/issues/new?template={s.Form}&title={Uri.EscapeDataString(title.Trim())}&version={Uri.EscapeDataString(Here.Version)}&details=";
            text = text.Trim(); var body = Uri.EscapeDataString(text);
            // A browser only takes an address of a certain length
            while (head.Length + body.Length > Longest) { int keep = text.Length * 9 / 10; if (char.IsHighSurrogate(text[keep - 1])) keep--; text = text.Substring(0, keep); body = Uri.EscapeDataString(text); }
            return head + body;
        }

        public static Window Make(Window owner, Action<string> open)
        {
            var all = new StackPanel(); var picked = Section.All[0];
            all.Children.Add(Sheet.Words("Found a bug, or want a game added? Pick a section and tell us.", 14.5, "Soft"));
            var chips = new WrapPanel { Margin = new Thickness(0, 18, 0, 20) }; all.Children.Add(chips);
            var ask = Sheet.Words("", 14, "White", true); var title = new TextBox { Style = Ui.Style("Field"), MaxLength = 100, Margin = new Thickness(0, 8, 0, 18) };
            var hint = Sheet.Words("", 14, "White", true); var text = new TextBox { Style = Ui.Style("Field"), MaxLength = 3000, Height = 150, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var x in new UIElement[] { ask, title, hint, text }) all.Children.Add(x);
            all.Children.Add(Sheet.Words("Your browser opens with this filled in, and you send it there. You need a free GitHub account. Everyone can read it, so leave out private things.", 13, "Dim"));
            ((FrameworkElement)all.Children[all.Children.Count - 1]).Margin = new Thickness(0, 14, 0, 0);

            var w = Sheet.Make(owner, "Feedback", 560, double.NaN, all, out var foot);
            var send = new Button { Style = Ui.Style("Main"), Content = "Continue on GitHub", IsEnabled = false }; foot.Children.Add(send);
            void Look() => send.IsEnabled = title.Text.Trim().Length > 2 && text.Text.Trim().Length > 4;
            title.TextChanged += (s, e) => Look(); text.TextChanged += (s, e) => Look();
            foreach (var s in Section.All)
            {
                var mine = s; var c = new RadioButton { Style = Ui.Style("Chip"), Content = s.One, GroupName = "section" };
                c.Checked += (a, b) => { picked = mine; ask.Text = mine.Ask; hint.Text = mine.Hint; System.Windows.Automation.AutomationProperties.SetName(title, mine.Ask); System.Windows.Automation.AutomationProperties.SetName(text, mine.Hint); };
                chips.Children.Add(c); if (s == picked) c.IsChecked = true;
            }
            send.Click += (s, e) => { open(Link(picked, title.Text, text.Text)); w.Close(); };
            w.Loaded += (s, e) => title.Focus();
            return w;
        }
    }

    /// <summary>One entry somebody sent in.</summary>
    sealed class Entry
    {
        public int Number, Answers; public string Title, Text, From; public DateTime When; public bool Done, Planned; public Section Section;
    }

    /// <summary>Only for whoever GitHub knows as the owner on this PC, through GitHub's own tool. The app itself holds no password and no key.</summary>
    static class Admin
    {
        static readonly string tool = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"GitHub CLI\gh.exe");
#if TEST
        public static Func<string, string> Fake;
        public static string OtherPc;
#endif
        /// <summary>A fingerprint of the one PC that may see the admin page. The number behind it cannot be read back from it.</summary>
        const string Pc = "1581F67375C7B975DB1C79E8DCFE53E5C3129949BEB074D27F13C16C73D41545";

        static bool RightPc()
        {
            using (var k = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var id = k?.GetValue("MachineGuid") as string;
#if TEST
                id = OtherPc ?? id;
#endif
                return id != null && BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("apex-loader admin|" + id))).Replace("-", "") == Pc;
            }
        }

        static string Ask(string what)
        {
#if TEST
            if (Fake != null) return Fake(what);
            if (Here.Testing) throw new Trouble("no GitHub in a test");
#endif
            if (!File.Exists(tool)) throw new Trouble("GitHub CLI is not on this PC.");
            using (var p = Process.Start(new ProcessStartInfo(tool, what) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 }))
            {
                var wrong = p.StandardError.ReadToEndAsync(); var said = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(30000)) { try { p.Kill(); } catch (InvalidOperationException) { } throw new Trouble("GitHub did not answer. Try again."); }
                if (p.ExitCode != 0) { Here.Log("GitHub: " + wrong.Result.Trim()); throw new Trouble("GitHub said no. The log has the reason."); }
                return said.Result;
            }
        }

        /// <summary>Whether this is the owner's PC and signed in as the owner. Nobody else is asked anything.</summary>
        public static bool IsHere()
        {
            if (!RightPc()) return false;
#if TEST
            if (Fake == null)
#endif
            if (!File.Exists(tool)) return false;
            try { return string.Equals(Ask("api user --jq .login").Trim(), Hub.Owner, StringComparison.OrdinalIgnoreCase); }
            catch (Exception e) when (e is Trouble || e is Win32Exception || e is IOException) { return false; }
        }

        public static List<Entry> Read()
        {
            var all = new List<Entry>();
            for (int page = 1; page <= 10; page++)
            {
                var some = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<ArrayList>(Ask($"api \"repos/{Hub.Repo}/issues?state=all&per_page=100&page={page}\""));
                foreach (Dictionary<string, object> x in some)
                {
                    if (x.ContainsKey("pull_request")) continue;
                    var labels = ((ArrayList)x["labels"]).Cast<Dictionary<string, object>>().Select(l => (string)l["name"]).ToList();
                    all.Add(new Entry
                    {
                        Number = (int)x["number"], Answers = (int)x["comments"], Title = (string)x["title"], Text = Plain((string)x["body"]), From = (x["user"] as Dictionary<string, object>)?["login"] as string ?? "somebody",
                        When = DateTime.Parse((string)x["created_at"], System.Globalization.CultureInfo.InvariantCulture), Done = (string)x["state"] == "closed", Planned = labels.Contains("planned"),
                        Section = Section.All.FirstOrDefault(s => labels.Contains(s.Label)) ?? Section.All[2]
                    });
                }
                if (some.Count < 100) break;
            }
            return all;
        }

        static string Plain(string body) => Regex.Replace((body ?? "").Replace("\r", ""), @"^#+ *(.+)\n+", "$1\n", RegexOptions.Multiline).Trim();

        public static void Plan(Entry x, bool on) { Ask($"issue edit {x.Number} --repo {Hub.Repo} --{(on ? "add" : "remove")}-label planned"); x.Planned = on; }
        public static void Finish(Entry x, bool done) { Ask($"issue {(done ? "close" : "reopen")} {x.Number} --repo {Hub.Repo}"); x.Done = done; }

        /// <summary>What nobody has looked at yet.</summary>
        public static int Fresh(List<Entry> all) => all.Count(x => !x.Done && !x.Planned);

        public static Window Make(Window owner, List<Entry> first, Action<List<Entry>> seen, Action<Window> push = null)
        {
            var entries = first; Section section = null; string state = "New"; bool busy = false;
            var all = new DockPanel(); var top = new StackPanel(); DockPanel.SetDock(top, Dock.Top); all.Children.Add(top);
            var kinds = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) }; var states = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) }; top.Children.Add(kinds); top.Children.Add(states);
            var list = new StackPanel { Margin = new Thickness(0, 0, 8, 0) }; all.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            var w = Sheet.Make(owner, "Admin", 860, 680, all, out var foot);
            var note = Sheet.Words("", 13.5, "Soft"); note.VerticalAlignment = VerticalAlignment.Center; note.Margin = new Thickness(0, 0, 16, 0); var again = new Button { Style = Ui.Style("Button"), Content = "Refresh" }; foot.Children.Add(note); foot.Children.Add(again); if (push != null) { var send = new Button { Style = Ui.Style("Main"), Content = "Push an update", Margin = new Thickness(10, 0, 0, 0) }; send.Click += (s, e) => push(w); foot.Children.Add(send); }

            async void Do(Action what)
            {
                if (busy) return; busy = true; note.Text = "Asking GitHub..."; list.IsEnabled = again.IsEnabled = false;
                try { await Task.Run(what); note.Text = ""; }
                catch (Exception e) when (e is Trouble || e is Win32Exception || e is IOException || e is ArgumentException || e is InvalidOperationException) { note.Text = e is Trouble ? e.Message : "GitHub sent something unexpected."; Here.Log("admin: " + e.Message); }
                busy = false; list.IsEnabled = again.IsEnabled = true; Fill(false); if (entries != null) seen(entries);
            }
            bool Fits(Entry x, string s) => s == "Done" ? x.Done : !x.Done && x.Planned == (s == "Planned");
            void Fill(bool fresh)
            {
                list.Children.Clear(); if (entries == null) return;
                foreach (RadioButton c in kinds.Children) { var s = (Section)c.Tag; c.Content = (s == null ? "All" : s.Many) + "  " + entries.Count(x => (s == null || x.Section == s) && Fits(x, state)); }
                foreach (RadioButton c in states.Children) c.Content = c.Tag + "  " + entries.Count(x => Fits(x, (string)c.Tag));
                var some = entries.Where(x => (section == null || x.Section == section) && Fits(x, state)).OrderByDescending(x => x.When).ToList(); int n = 0;
                foreach (var x in some) { var row = Row(x); list.Children.Add(row); if (fresh) Ui.Rise(row, 12, 0.03 * Math.Min(n++, 8)); }
                if (some.Count == 0) { var none = Sheet.Words(state == "New" ? "Nothing new here. When somebody sends feedback, it shows up in this list." : "Nothing here yet.", 14.5, "Dim"); none.Margin = new Thickness(4, 20, 0, 0); list.Children.Add(none); }
            }
            Border Row(Entry x)
            {
                var body = new StackPanel(); body.Children.Add(Sheet.Words(x.Title, 15.5, "White", true));
                var about = Sheet.Words($"{x.Section.One}, from {x.From}, {x.When.ToLocalTime():d MMMM yyyy}{(x.Answers > 0 ? $", {x.Answers} {(x.Answers == 1 ? "answer" : "answers")}" : "")}", 13, "Dim"); about.Margin = new Thickness(0, 3, 0, 0); body.Children.Add(about);
                if (x.Text != "") { var t = Sheet.Words(x.Text.Length > 900 ? x.Text.Substring(0, 900) + "..." : x.Text, 14, "Soft"); t.Margin = new Thickness(0, 10, 0, 0); body.Children.Add(t); }
                var row = new WrapPanel { Margin = new Thickness(-12, 10, 0, 0) }; body.Children.Add(row);
                void Key(string words, Action what) { var b = new Button { Style = Ui.Style("Quiet"), Content = words, Foreground = Ui.Brush("Accent") }; System.Windows.Automation.AutomationProperties.SetName(b, words + ": " + x.Title); b.Click += (s, e) => what(); row.Children.Add(b); }
                if (!x.Done) { if (x.Planned) Key("Back to new", () => Do(() => Plan(x, false))); else Key("Plan it", () => Do(() => Plan(x, true))); }
                Key(x.Done ? "Open again" : "Done", () => Do(() => Finish(x, !x.Done))); Key("Answer on GitHub", () => Hub.Open($"{Hub.Page}/issues/{x.Number}"));
                return new Border { Background = Ui.Brush("Back"), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 18, 8), Margin = new Thickness(0, 0, 0, 8), Child = body };
            }
            foreach (var s in new Section[] { null }.Concat(Section.All)) { var mine = s; var c = new RadioButton { Style = Ui.Style("Chip"), Tag = s, Content = s == null ? "All" : s.Many, GroupName = "kind", IsChecked = s == null }; c.Checked += (a, b) => { section = mine; Fill(true); }; kinds.Children.Add(c); }
            foreach (var s in new[] { "New", "Planned", "Done" }) { var mine = s; var c = new RadioButton { Style = Ui.Style("Chip"), Tag = s, Content = s, GroupName = "state", IsChecked = s == "New" }; c.Checked += (a, b) => { state = mine; Fill(true); }; states.Children.Add(c); }
            again.Click += (s, e) => Do(() => entries = Read());
            Fill(true); if (entries == null) w.Loaded += (s, e) => Do(() => entries = Read());
            return w;
        }
    }

    /// <summary>A window that lies over the app, in the same look.</summary>
    static class Sheet
    {
        public static TextBlock Words(string text, double size, string color, bool strong = false) => new TextBlock { Text = text, FontSize = size, LineHeight = size * 1.5, Foreground = Ui.Brush(color), FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };

        public static Window Make(Window owner, string title, double width, double height, UIElement body, out StackPanel foot)
        {
            var all = new DockPanel { Margin = new Thickness(28, 22, 28, 24) }; var top = new DockPanel { Margin = new Thickness(0, 0, 0, 14), Background = Brushes.Transparent }; DockPanel.SetDock(top, Dock.Top);
            var x = new Button { Style = Ui.Style("Corner"), Content = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0,0 L 11,11 M 11,0 L 0,11"), Stroke = Brushes.White, StrokeThickness = 1.4 }, IsCancel = true, Margin = new Thickness(0, 0, -12, 0) }; System.Windows.Automation.AutomationProperties.SetName(x, "Close");
            DockPanel.SetDock(x, Dock.Right); top.Children.Add(x); top.Children.Add(new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = Ui.Brush("White"), VerticalAlignment = VerticalAlignment.Center });
            foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) }; DockPanel.SetDock(foot, Dock.Bottom);
            all.Children.Add(top); all.Children.Add(foot); all.Children.Add(body);
            var w = new Window
            {
                Title = Here.Name + " " + title, Width = width, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = owner.FontFamily, UseLayoutRounding = true,
                Content = new Border { Background = Ui.Brush("Plate"), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Child = all }
            };
            if (double.IsNaN(height)) w.SizeToContent = SizeToContent.Height; else w.Height = height;
            if (owner.IsVisible) w.Owner = owner;
            x.Click += (s, e) => w.Close(); top.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); };
            w.Loaded += (s, e) => Ui.Rise((FrameworkElement)w.Content, 14);
            return w;
        }
    }
}
