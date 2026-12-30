using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ApexLoader
{
    /// <summary>The settings page and the license, to read again at any time.</summary>
    static class Options
    {
        /// <summary>A switch counts as on until somebody turns it off, or the other way round.</summary>
        public static bool Is(string key, bool normal) { var v = Settings.Get(key); return v == null ? normal : v == "1"; }
        public const string Updates = "app.updates", Motion = "app.motion", Leave = "app.leave";

        public static Window License(Window owner)
        {
            var text = Sheet.Words(Ui.Text("License.txt"), 13.5, "Soft"); text.Margin = new Thickness(0, 0, 16, 0);
            var body = new Border { Background = Ui.Brush("Back"), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 6, 14), Child = new ScrollViewer { Content = text, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
            var w = Sheet.Make(owner, "License agreement", 720, 640, body, out var foot);
            var ok = new Button { Style = Ui.Style("Main"), Content = "Close" }; ok.Click += (s, e) => w.Close(); foot.Children.Add(ok);
            return w;
        }

        /// <summary>What the page asks the app to do.</summary>
        public sealed class Deeds { public Action<Game> Pick; public Action Log, Remove, Changed; public Func<Task<string>> Look; }

        public static Window Make(Window owner, Deeds app)
        {
            var list = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            var w = Sheet.Make(owner, "Settings", 660, 680, new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, out var foot);

            void Head(string words) { var t = Sheet.Words(words, 14.5, "White", true); t.Margin = new Thickness(2, list.Children.Count == 0 ? 0 : 18, 0, 8); list.Children.Add(t); }
            TextBlock Row(string title, string about, Control right)
            {
                var line = new DockPanel(); right.VerticalAlignment = VerticalAlignment.Center; right.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(right, Dock.Right); line.Children.Add(right); AutomationProperties.SetName(right, title);
                var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(Sheet.Words(title, 14.5, "White", true));
                var small = Sheet.Words(about, 13, "Dim"); small.TextWrapping = TextWrapping.NoWrap; small.TextTrimming = TextTrimming.CharacterEllipsis; small.ToolTip = about; words.Children.Add(small); line.Children.Add(words);
                list.Children.Add(new Border { Background = Ui.Brush("Back"), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 9, 16, 9), Margin = new Thickness(0, 0, 0, 8), Child = line }); return small;
            }
            void Switch(string key, bool normal, string title, string about) { var c = new CheckBox { Style = Ui.Style("Switch"), IsChecked = Is(key, normal) }; c.Click += (s, e) => { Settings.Set(key, c.IsChecked == true ? "1" : "0"); app.Changed(); }; Row(title, about, c); }
            Button Key(string words) => new Button { Style = Ui.Style("Button"), Content = words, Height = 36, FontSize = 13.5, Padding = new Thickness(16, 0, 16, 0) };

            Head("App");
            Switch(Motion, true, "Smooth animations", "Windows and lists glide in");
            Switch(Leave, false, "Close Apex Loader when a game starts", "It goes away once the mods are in");
            Switch(Updates, true, "Look for updates", "Every time Apex Loader opens");
            var look = Key("Look now"); var answer = Row("Version " + Here.Shown, "Build " + Here.Version, look);
            look.Click += async (s, e) => { look.IsEnabled = false; answer.Text = "Looking..."; answer.Text = await app.Look(); look.IsEnabled = true; };

            Head("Game folders");
            foreach (var g in Game.All)
            {
                var mine = g; var b = Key(g.Folder == null ? "Choose" : "Change"); var at = Row(g.Title, g.Folder ?? "Not found on this PC", b);
                b.Click += (s, e) => { app.Pick(mine); at.Text = mine.Folder ?? "Not found on this PC"; at.ToolTip = at.Text; b.Content = mine.Folder == null ? "Choose" : "Change"; };
            }

            Head("Help");
            var log = Key("Open"); log.Click += (s, e) => app.Log(); Row("Log", "What Apex Loader did, step by step", log);
            var gone = Key("Remove"); gone.Click += (s, e) => { w.Close(); app.Remove(); }; Row("Remove Apex Loader", "Your games and your saves stay", gone);

            var read = new Button { Style = Ui.Style("Quiet"), Content = "License agreement" }; read.Click += (s, e) => License(w).ShowDialog(); foot.Children.Add(read);
            var ok = new Button { Style = Ui.Style("Main"), Content = "Done", Margin = new Thickness(10, 0, 0, 0) }; ok.Click += (s, e) => w.Close(); foot.Children.Add(ok);
            return w;
        }
    }
}
