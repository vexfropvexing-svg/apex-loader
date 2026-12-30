using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

[assembly: AssemblyTitle("Apex Loader")]
[assembly: AssemblyProduct("Apex Loader")]
[assembly: AssemblyCompany(ApexLoader.Here.Maker)]
[assembly: AssemblyCopyright(ApexLoader.Here.Rights)]
[assembly: AssemblyFileVersion(ApexLoader.Here.Version)]

namespace ApexLoader
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int how);

        [STAThread]
        static int Main(string[] args)
        {
            string what = args.Length > 0 ? args[0] : "", which = args.Length > 1 ? args[1] : "";
            if (what == "--inject" || what == "--plain") return Injector.Run(which, what == "--inject");
            if (what == "--finish") { Removal.Finish(which, int.Parse(args[2])); return 0; }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Here.Log("ERROR  " + e.Exception); MessageBox.Show(e.Exception.Message, Here.Name, MessageBoxButton.OK, MessageBoxImage.Warning); e.Handled = true; };
#if TEST
            if (what == "--test") return Test.Run(app, which);
#endif
            using (var one = new Mutex(true, Here.Testing ? "Apex Loader test window" : "Apex Loader window", out bool first))
            {
                if (!first && what != "--uninstall")
                {
                    foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName)) if (p.MainWindowHandle != IntPtr.Zero && p.MainWindowTitle == Here.Name) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); }
                    return 0;
                }
                var w = new MainWindow();
                if (what == "--uninstall") { w.Window.Loaded += (s, e) => { if (Removal.Ask(w.Window)) app.Shutdown(); else app.Shutdown(1); }; w.Window.Opacity = 0; w.Window.ShowInTaskbar = false; }
                return app.Run(w.Window);
            }
        }
    }

    sealed class MainWindow
    {
        public readonly Window Window;
        Game game;
        bool busy;
        readonly TextBlock title, state, note;
        readonly StackPanel pages, list;
        readonly WrapPanel chapters;
        readonly Button inject, clean, folder; readonly List<TextBlock> found = new List<TextBlock>();

        public MainWindow()
        {
            Window = Ui.Load("App.xaml");
            title = Window.Get<TextBlock>("GameTitle"); state = Window.Get<TextBlock>("StateText"); note = Window.Get<TextBlock>("NoteText");
            pages = Window.Get<StackPanel>("Pages"); list = Window.Get<StackPanel>("ModList"); chapters = Window.Get<WrapPanel>("Chapters");
            inject = Window.Get<Button>("InjectButton"); clean = Window.Get<Button>("CleanButton"); folder = Window.Get<Button>("FolderButton");
            Window.Get<TextBlock>("VersionText").Text = "Version " + Here.Shown; Window.Get<TextBlock>("MarkText").Text = Here.Mark; Window.Get<TextBlock>("MarkText").ToolTip = Here.Rights;
            Window.Get<Button>("CloseButton").Click += (s, e) => Window.Close();
            Window.Get<Button>("SmallButton").Click += (s, e) => Window.WindowState = WindowState.Minimized;
            Window.Get<Button>("LicenseButton").Click += (s, e) => Options.License(Window).ShowDialog();
            Window.Get<Button>("SettingsButton").Click += (s, e) => { Options.Make(Window, Deeds()).ShowDialog(); Again(); };
            Window.Get<Button>("AddButton").Click += (s, e) => Browse();
            inject.Click += (s, e) => Start("--inject");
            clean.Click += (s, e) => Start("--plain");
            folder.Click += (s, e) => PickFolder(game);
            Window.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) && game.Folder != null ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
            Window.Drop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files) Add(files); };
            // Somebody may have changed the game's folder meanwhile
            Window.Activated += (s, e) => { if (game != null && !busy) Fill(false); };

            Ui.Still = !Options.Is(Options.Motion, true);
            foreach (var g in Game.All)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(8), Background = Ui.Picture((Steam.Picture(g.SteamId, "library_capsule.jpg") ?? Steam.Picture(g.SteamId, "library_600x900.jpg")), 90) is ImageSource p ? new ImageBrush(p) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Center } : Ui.Brush("PlateHover") });
                var words = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                words.Children.Add(new TextBlock { Text = g.Title, ToolTip = g.Title, MaxWidth = 128, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Left, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Ui.Brush("White") });
                var there = new TextBlock { Text = g.Folder == null ? "Not found" : "Installed", FontSize = 12.5, Foreground = Ui.Brush("Dim") }; words.Children.Add(there); found.Add(there);
                row.Children.Add(words);
                var b = new RadioButton { Content = row, Style = Ui.Style("Page"), GroupName = "games" }; var mine = g;
                b.Checked += (s, e) => { game = mine; Settings.Set("last", mine.Key); Fill(true); };
                pages.Children.Add(b);
            }
            Show(Game.All.FirstOrDefault(g => g.Key == Settings.Get("last")) ?? Game.All[0]);
            Window.Get<Button>("UpdateButton").Click += (s, e) => Fetch();
            Window.Get<Button>("FeedbackButton").Click += (s, e) => Feedback.Make(Window, Browser).ShowDialog();
            Window.Get<Button>("AdminButton").Click += (s, e) => Admin.Make(Window, entries, Count, Send).ShowDialog();
            Window.Loaded += async (s, e) => { if (await Task.Run(() => Admin.IsHere())) Owner(); };
            Window.Loaded += async (s, e) => { var u = await Task.Run(() => { Update.Tidy(); return Options.Is(Options.Updates, true) ? Update.Look() : null; }); if (u != null) Offer(u); };
        }

        // ---------- Settings ----------

        /// <summary>A folder may have been chosen meanwhile.</summary>
        void Again() { for (int i = 0; i < Game.All.Length; i++) found[i].Text = Game.All[i].Folder == null ? "Not found" : "Installed"; Fill(false); }

        public Options.Deeds Deeds() => new Options.Deeds
        {
            Pick = PickFolder, Changed = () => Ui.Still = !Options.Is(Options.Motion, true),
            Log = () => { var log = Path.Combine(Here.Data, "log.txt"); if (File.Exists(log)) Process.Start(new ProcessStartInfo(log) { UseShellExecute = true }); else Say("Nothing has happened yet"); },
            Remove = () => { if (busy) { Say("Wait until the game has started"); return; } if (Removal.Ask(Window)) Window.Close(); },
            Look = async () => { if (fetching) return "An update is on its way"; var u = await Task.Run(() => Update.Look()); if (u == null) return "Nothing newer was found"; Offer(u); return "A newer one is here. Click the blue leaf"; }
        };

        // ---------- Feedback ----------

        List<Entry> entries;

        void Browser(string url) { try { Hub.Open(url); } catch (Win32Exception) { Say("No browser opened. Feedback goes to " + Hub.Page); } }
        void Count(List<Entry> all) { entries = all; int n = Admin.Fresh(all); Window.Get<Button>("AdminButton").Content = n == 0 ? "Admin" : $"Admin, {n} new"; }
        async void Owner()
        {
            Window.Get<Button>("AdminButton").Visibility = Visibility.Visible;
            try { Count(await Task.Run(() => Admin.Read())); } catch (Exception e) when (e is Trouble || e is Win32Exception || e is IOException || e is ArgumentException || e is InvalidOperationException) { Here.Log("admin: " + e.Message); }
        }

        /// <summary>The owner sends a new version out, and this app takes it like everybody else's.</summary>
        void Send(Window over)
        {
            bool now = false; Window w = null;
            w = Push.Make(over, (x, full) => Dialog.Ask(x, full ? "Push a full app update?" : "Push this update?", "It goes public right away, and everyone who has Apex Loader gets it.", "Push", out _), full => { now = full; if (full) w.Close(); else Renew(false); });
            w.ShowDialog(); if (now) { over.Close(); Renew(true); }
        }
        async void Renew(bool now) { if (fetching) return; var u = await Task.Run(() => Update.Look()); if (u == null) return; Offer(u); if (now) Fetch(); }

        // ---------- Updates ----------

        Update update;
        bool fetching;

        public void Offer(Update u)
        {
            update = u; Words("Ready to update", News);
            var b = Window.Get<Button>("UpdateButton"); b.Visibility = Visibility.Visible; Ui.Rise(b, 12);
            // The leaf sways as if there were a little wind
            ((RotateTransform)Window.Get<System.Windows.Shapes.Path>("LeafIcon").RenderTransform).BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-7, 9, TimeSpan.FromSeconds(1.7)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
        }
        /// <summary>A small fix can keep the same number.</summary>
        string News => update.Short == Here.Shown ? "A better " + update.Short + " is here" : "Version " + update.Short + " is here";
        void Words(string title, string text) { Window.Get<TextBlock>("UpdateTitle").Text = title; Window.Get<TextBlock>("UpdateText").Text = text; }

        async void Fetch()
        {
            if (fetching) return;
            if (busy) { Say("Wait until the game has started"); return; }
            fetching = true; var bar = Window.Get<Border>("UpdateBar"); Words("Updating", "Starting the download");
            var seen = new Progress<double>(p => { if (!fetching) return; bar.Width = 190 * Math.Min(1, p); Window.Get<TextBlock>("UpdateText").Text = p < 1 ? $"Downloading, {(int)(p * 100)}%" : "Checking it"; });
            try { var file = await Task.Run(() => update.Fetch(((IProgress<double>)seen).Report)); if (busy) throw new Trouble("A game is starting. Click update again after that."); Here.Log("updating to " + update.Version); Update.Hand(file); Window.Close(); }
            catch (Exception e) when (e is Trouble || e is Win32Exception || e is IOException || e is UnauthorizedAccessException) { fetching = false; bar.Width = 0; Words("Ready to update", News); Say(e.Message); }
        }

        public void Show(Game g) => ((RadioButton)pages.Children[Array.IndexOf(Game.All, g)]).IsChecked = true;

        void Fill(bool fresh)
        {
            var targets = game.Targets(); bool there = targets.Count > 0, awake = targets.Any(game.Ready);
            title.Text = game.Title;
            state.Text = !there ? "Not found on this PC" : awake ? "Mods are in" + (game.Key == "poppy" ? $", {targets.Count(game.Ready)} of {targets.Count} chapters" : "") : "No mods in the game right now";
            Window.Get<System.Windows.Shapes.Ellipse>("Lamp").Fill = Ui.Brush(!there ? "Bad" : awake ? "Good" : "Dim");
            inject.Visibility = clean.Visibility = there ? Visibility.Visible : Visibility.Collapsed; folder.Visibility = there ? Visibility.Collapsed : Visibility.Visible;
            inject.IsEnabled = clean.IsEnabled = !busy; inject.Content = busy ? "Working..." : "Inject";
            Window.Get<Button>("AddButton").IsEnabled = there && !busy;

            Window.Get<StackPanel>("ChapterPart").Visibility = targets.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            chapters.Children.Clear();
            if (targets.Count > 1) foreach (var t in targets) { var c = new CheckBox { Content = t.Name, Style = Ui.Style("Chip"), IsChecked = game.Chosen(t) }; var mine = t; c.Click += (s, e) => game.Choose(mine, c.IsChecked == true); chapters.Children.Add(c); }

            list.Children.Clear(); int n = 0;
            foreach (var m in game.Mods()) { var row = Row(m); list.Children.Add(row); if (fresh) Ui.Rise(row, 12, 0.04 + 0.03 * Math.Min(n++, 8)); }
            if (!fresh) return;
            var hero = Window.Get<Image>("Hero"); hero.Source = Ui.Picture(Steam.Picture(game.SteamId, "library_hero.jpg"), 1400);
            hero.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.35)));
            Ui.Rise(title, 10); Ui.Rise((FrameworkElement)state.Parent, 10, 0.04);
        }

        Border Row(Mod m)
        {
            var line = new DockPanel();
            var on = new CheckBox { Style = Ui.Style("Switch"), IsChecked = m.On, VerticalAlignment = VerticalAlignment.Center }; System.Windows.Automation.AutomationProperties.SetName(on, m.Title);
            on.Click += (s, e) => { var other = game.Want(m, on.IsChecked == true); if (other != null) { Fill(false); Say($"{other} is off now, the two cannot run together"); } };
            DockPanel.SetDock(on, Dock.Right); line.Children.Add(on);
            if (!m.Ours && m.Source != null)
            {
                var gone = new Button { Style = Ui.Style("Quiet"), Content = "Remove", Margin = new Thickness(0, 0, 10, 0), IsEnabled = !busy }; DockPanel.SetDock(gone, Dock.Right); line.Children.Add(gone);
                gone.Click += (s, e) => { if (!Dialog.Ask(Window, "Remove " + m.Title + "?", "It is taken out of the game and deleted from Apex Loader. The file you added it from stays where it is.", "Remove", out _)) return; if (game.Running()) { Say("Close " + game.Title + " first"); return; } game.Forget(m); Fill(false); };
            }
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(new TextBlock { Text = m.Title, FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = Ui.Brush("White") });
            words.Children.Add(new TextBlock { Text = m.About, FontSize = 13, Foreground = Ui.Brush("Dim"), Margin = new Thickness(0, 2, 12, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            line.Children.Add(words);
            return new Border { Background = Ui.Brush("Plate"), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 13, 18, 13), Margin = new Thickness(0, 0, 0, 8), Child = line };
        }

        void Say(string text)
        {
            note.Text = text; var box = Window.Get<Border>("Note");
            var a = new DoubleAnimationUsingKeyFrames(); foreach (var (at, v) in new[] { (0.0, 0.0), (0.2, 1.0), (4.2, 1.0), (4.7, 0.0) }) a.KeyFrames.Add(new LinearDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(at))));
            box.BeginAnimation(UIElement.OpacityProperty, a);
        }

        void Start(string what)
        {
            if (what == "--inject" && game.Picked().Count == 0) { Say("Choose at least one chapter"); return; }
            if (game.Running() && !Dialog.Ask(Window, game.Title + " is open", (what == "--inject" ? "Mods can only go in when a game starts. " : "Mods can only go out when a game starts. ") + $"Apex Loader closes {game.Title} and opens it again for you. Save your game first.", what == "--inject" ? "Close it and inject" : "Close it and restart", out _)) return;
            Here.Log(what.Substring(2) + " clicked: " + game.Title);
            var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, what + " " + game.Key) { UseShellExecute = true };
            if (!game.CanWrite()) info.Verb = "runas";
            Process p; try { p = Process.Start(info); } catch (Win32Exception) { Say("Windows did not allow it"); return; }
            busy = true; Fill(false);
            p.EnableRaisingEvents = true; p.Exited += (s, e) => Window.Dispatcher.BeginInvoke(new Action(() => { busy = false; int code = 1; try { code = p.ExitCode; } catch (InvalidOperationException) { } if (code == 0 && !fetching && Options.Is(Options.Leave, false)) Window.Close(); else Fill(false); }));
        }

        void PickFolder(Game game)
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose the folder of " + game.Title })
            {
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                if (!game.IsGame(d.SelectedPath)) { Say(game.Title + " is not in that folder"); return; }
                Settings.Set(game.Key + ".folder", d.SelectedPath); Again();
            }
        }

        void Browse()
        {
            var d = new OpenFileDialog { Title = "Choose a mod for " + game.Title, Filter = $"Mods ({game.Kinds})|{game.Kinds}", Multiselect = true };
            if (d.ShowDialog(Window) == true) Add(d.FileNames);
        }

        void Add(string[] files)
        {
            if (busy || game.Folder == null) return;
            if (!Dialog.Ask(Window, files.Length == 1 ? "Add " + Path.GetFileName(files[0]) + "?" : $"Add {files.Length} mods?", "A mod can do anything on your PC that a program can. Only add mods from people you trust.", "Add", out _)) return;
            foreach (var f in files)
                try { var m = game.Add(f); Say(m.Title + " is added. It goes in with the next inject."); }
                catch (Exception e) when (e is Trouble || e is IOException || e is UnauthorizedAccessException) { Here.Log("not added: " + f + "  " + e.Message); Say(e.Message); }
            Fill(false);
        }
    }

    static class Dialog
    {
        public static bool Ask(Window owner, string title, string text, string yes, out bool ticked, string tick = null)
        {
            var box = tick == null ? null : new CheckBox { Style = Ui.Style("Tick"), Content = tick, Margin = new Thickness(0, 18, 0, 0) };
            var w = Make(owner, title, text, yes, box); bool ok = w.ShowDialog() == true;
            ticked = box?.IsChecked == true; return ok;
        }

        public static Window Make(Window owner, string title, string text, string yes, UIElement extra)
        {
            var all = new StackPanel { Margin = new Thickness(28, 24, 28, 24) };
            all.Children.Add(new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Ui.Brush("White"), TextWrapping = TextWrapping.Wrap });
            all.Children.Add(new TextBlock { Text = text, FontSize = 14.5, LineHeight = 22, Foreground = Ui.Brush("Soft"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) });
            if (extra != null) all.Children.Add(extra);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) };
            var no = new Button { Style = Ui.Style("Button"), Content = "Cancel", IsCancel = true }; var ok = new Button { Style = Ui.Style("Main"), Content = yes, IsDefault = true, Margin = new Thickness(10, 0, 0, 0) };
            row.Children.Add(no); row.Children.Add(ok); all.Children.Add(row);
            var w = new Window
            {
                Title = Here.Name, Width = 460, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = owner.Opacity == 0,
                WindowStartupLocation = owner.Opacity == 0 ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner, FontFamily = owner.FontFamily, UseLayoutRounding = true,
                Content = new Border { Background = Ui.Brush("Plate"), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Child = all }
            };
            if (owner.IsVisible) w.Owner = owner;
            ok.Click += (s, e) => w.DialogResult = true; w.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); };
            w.Loaded += (s, e) => Ui.Rise((FrameworkElement)w.Content, 10);
            return w;
        }
    }

    /// <summary>Takes the app off this PC again.</summary>
    static class Removal
    {
        public const string List = "files.txt", Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Apex Loader";

        public static bool Ask(Window owner)
        {
            if (!Dialog.Ask(owner, "Remove Apex Loader?", "Your games and your saves stay as they are.", "Remove", out bool games, "Also take out the mods it put into my games")) return false;
            if (games) TakeOut();
            // A running program cannot delete itself, a copy does the rest
            var copy = Path.Combine(Path.GetTempPath(), "Apex Loader removal.exe"); File.Copy(Assembly.GetExecutingAssembly().Location, copy, true);
            Process.Start(new ProcessStartInfo(copy, $"--finish \"{Here.App}\" {Process.GetCurrentProcess().Id}") { UseShellExecute = false });
            return true;
        }

        public static void TakeOut()
        {
            foreach (var g in Game.All)
            {
                if (g.Running()) { Here.Log(g.Title + " is open, its mods stay"); MessageBox.Show(g.Title + " is open, so its mods stay in.", Here.Name); continue; }
                foreach (var t in g.Targets()) try { Here.Log($"{t.Name}: {g.Clean(t)} files taken out"); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Here.Log(t.Name + ": " + e.Message); }
            }
        }

        /// <summary>Deletes exactly what the installer wrote down.</summary>
        public static void Finish(string from, int wait)
        {
            try { Process.GetProcessById(wait).WaitForExit(15000); } catch (ArgumentException) { }
            var list = Path.Combine(from, List); if (!File.Exists(list)) return;
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in File.ReadAllLines(list))
            {
                if (line.StartsWith("link|")) { var l = line.Substring(5); if (l.EndsWith("Apex Loader.lnk") && File.Exists(l)) File.Delete(l); continue; }
                if (!Safe.Inside(from, line)) continue;
                var f = Path.Combine(from, line);
                for (int i = 0; i < 20 && File.Exists(f); i++) try { File.Delete(f); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Thread.Sleep(200); }
                for (var d = Path.GetDirectoryName(line); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) folders.Add(d);
            }
            File.Delete(list);
            foreach (var d in folders.OrderByDescending(d => d.Length).Select(d => Path.Combine(from, d)).Concat(new[] { from })) if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            if (!Here.Testing) Registry.CurrentUser.DeleteSubKeyTree(Key, false);
            if (Directory.Exists(Here.Data)) Directory.Delete(Here.Data, true);
        }
    }
}
