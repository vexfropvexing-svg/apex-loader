using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Apex Loader Setup")]
[assembly: AssemblyProduct("Apex Loader")]
[assembly: AssemblyCompany(ApexLoader.Here.Maker)]
[assembly: AssemblyCopyright(ApexLoader.Here.Rights)]
[assembly: AssemblyFileVersion(ApexLoader.Here.Version)]

namespace ApexLoader
{
    /// <summary>The installer. It carries the whole app inside itself and needs no administrator.</summary>
    static class Setup
    {
        const string Exe = "Apex Loader.exe", Removal = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Apex Loader";
        static readonly string[] steps = { "Welcome", "License", "Options", "Install", "Finish" };
        static Window w;
        static int page;
        static string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Apex Loader");

        [STAThread]
        static int Main(string[] args)
        {
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) => { MessageBox.Show(e.Exception.Message, "Apex Loader Setup", MessageBoxButton.OK, MessageBoxImage.Warning); e.Handled = true; };
#if TEST
            if (args.Length > 1 && args[0] == "--test") return Test(args[1], args[2]);
#endif
            Make();
            if (args.Length > 2 && args[0] == "--update" && int.TryParse(args[1], out int was) && File.Exists(Path.Combine(args[2], "files.txt")) && Agreed(args[2])) { app.ShutdownMode = ShutdownMode.OnExplicitShutdown; return app.Run(Quiet(app, was, args[2])); }
            if (args.Length > 2 && args[0] == "--update" && int.TryParse(args[1], out int old) && File.Exists(Path.Combine(args[2], "files.txt"))) Renew(old, args[2]);
            return app.Run(w);
        }

        static bool renew;
        /// <summary>Started by the app itself: the choices of the first time stay. Only a changed agreement is shown again.</summary>
        static void Renew(int old, string to)
        {
            renew = true; folder = to;
            w.Loaded += async (s, e) => { await Task.Run(() => Gone(old)); Show(1); };
        }

        static bool Agreed(string to) { var f = Path.Combine(to, "License.txt"); return File.Exists(f) && File.ReadAllText(f) == Ui.Text("License.txt"); }
        static void Gone(int old) { try { using (var p = Process.GetProcessById(old)) p.WaitForExit(20000); } catch (ArgumentException) { } }

        /// <summary>Asks the app in that folder to close. False when it is still open after a while.</summary>
        static bool Close(string to)
        {
            var exe = Path.Combine(to, Exe); var open = new List<Process>();
            foreach (var p in Process.GetProcessesByName("Apex Loader")) try { if (string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) open.Add(p); } catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }
            foreach (var p in open) p.CloseMainWindow();
            return open.All(p => p.WaitForExit(8000));
        }

        /// <summary>An update without the installer: a small sign while the files are swapped, then the app is back.</summary>
        static Window Quiet(Application app, int old, string to, bool only = false)
        {
            var bar = new Border { Height = 4, Width = 0, CornerRadius = new CornerRadius(2), Background = Ui.Brush("LeafBlue"), HorizontalAlignment = HorizontalAlignment.Left };
            var words = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(new TextBlock { Text = "Updating Apex Loader", FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Ui.Brush("White") }); words.Children.Add(new TextBlock { Text = "It opens again in a moment", FontSize = 13.5, Foreground = Ui.Brush("Soft"), Margin = new Thickness(0, 2, 0, 0) });
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) }; row.Children.Add(new System.Windows.Shapes.Path { Data = (Geometry)app.FindResource("Leaf"), Fill = Ui.Brush("LeafBlue"), Width = 36, Height = 35, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(words);
            var all = new StackPanel { Margin = new Thickness(26, 24, 26, 26) }; all.Children.Add(row); all.Children.Add(new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = Ui.Brush("Line"), Child = bar });
            var s = new Window { Title = "Updating Apex Loader", Width = 360, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, WindowStartupLocation = WindowStartupLocation.CenterScreen, ShowInTaskbar = false, FontFamily = w.FontFamily, Content = new Border { Background = Ui.Brush("Plate"), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Child = all } };
            s.Loaded += async (a, b) =>
            {
                if (only) return;
                var seen = new Progress<(double, string)>(p => bar.Width = 306 * Math.Min(1, p.Item1));     // made here, so it reports to this window
                try { await Task.Run(() => { Gone(old); if (!Close(to)) throw new IOException("Apex Loader is still open."); Install(to, false, false, seen); }); await Task.Delay(250); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { MessageBox.Show("The update did not go in: " + e.Message + "\n\nOpen Apex Loader and try it again.", "Apex Loader", MessageBoxButton.OK, MessageBoxImage.Warning); }
                try { Process.Start(new ProcessStartInfo(Path.Combine(to, Exe)) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { }
                app.Shutdown();
            };
            return s;
        }

        static void Make()
        {
            // Installing again goes to the same place
            if (Registry.CurrentUser.OpenSubKey(Removal)?.GetValue("InstallLocation") is string old && Directory.Exists(old)) folder = old;
            w = Ui.Load("Setup.xaml");
            w.Get<TextBlock>("LicenseText").Text = Ui.Text("License.txt"); w.Get<TextBlock>("MarkText").Text = Here.Mark;
            w.Get<TextBlock>("PathText").Text = folder;
            using (var z = Payload()) w.Get<TextBlock>("SizeText").Text = $"Needs {z.Entries.Sum(e => e.Length) / 1048576} MB";
            w.Get<Button>("CloseButton").Click += (s, e) => w.Close();
            w.Closing += (s, e) => e.Cancel = page == 3;
            w.Get<CheckBox>("Accept").Click += (s, e) => Show(page);
            w.Get<Button>("Back").Click += (s, e) => Show(page - 1);
            w.Get<Button>("Next").Click += (s, e) => Next();
            w.Get<Button>("Browse").Click += (s, e) =>
            {
                using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose where Apex Loader goes" })
                    if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) { folder = Path.GetFileName(d.SelectedPath) == Here.Name ? d.SelectedPath : Path.Combine(d.SelectedPath, Here.Name); w.Get<TextBlock>("PathText").Text = folder; }
            };
            var list = w.Get<StackPanel>("Steps");
            foreach (var s in steps)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
                row.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(new TextBlock { Text = s, FontSize = 14.5, Margin = new Thickness(13, 0, 0, 0) });
                list.Children.Add(row);
            }
            Show(0);
        }

        static void Show(int n)
        {
            bool fresh = n != page || !w.IsLoaded; page = n;
            for (int i = 0; i < steps.Length; i++)
            {
                var p = w.Get<FrameworkElement>("Page" + i); p.Visibility = i == n ? Visibility.Visible : Visibility.Collapsed; if (i == n && fresh) Ui.Rise(p, 12);
                var row = (StackPanel)w.Get<StackPanel>("Steps").Children[i]; ((Border)row.Children[0]).Background = Ui.Brush(i <= n ? "Accent" : "Line"); ((TextBlock)row.Children[1]).Foreground = Ui.Brush(i == n ? "White" : i < n ? "Soft" : "Dim");
            }
            var next = w.Get<Button>("Next");
            next.Content = n == 2 || renew && n == 1 ? (renew ? "Update" : "Install") : n == 4 ? "Open Apex Loader" : "Next"; next.IsEnabled = n != 1 || w.Get<CheckBox>("Accept").IsChecked == true;
            next.Visibility = n == 3 ? Visibility.Hidden : Visibility.Visible;
            w.Get<Button>("Back").Visibility = !renew && (n == 1 || n == 2) ? Visibility.Visible : Visibility.Collapsed;
        }

        static void Next()
        {
            if (page == 4) { Process.Start(new ProcessStartInfo(Path.Combine(folder, Exe)) { UseShellExecute = true }); w.Close(); return; }
            if (page != 2 && !(renew && page == 1)) { Show(page + 1); return; }
            if (!Close(folder)) { MessageBox.Show("Apex Loader is still busy. Close it, then click Install again.", "Apex Loader Setup"); return; }
            Put();
        }

        static async void Put()
        {
            Show(3);
            bool desk = !renew && w.Get<CheckBox>("Desk").IsChecked == true, menu = !renew && w.Get<CheckBox>("Menu").IsChecked == true; var track = w.Get<Border>("Track"); var bar = w.Get<Border>("Bar"); var name = w.Get<TextBlock>("FileText");
            var seen = new Progress<(double, string)>(p => { bar.Width = track.ActualWidth * p.Item1; name.Text = p.Item2; });
            try
            {
                await Task.Run(() => Install(folder, desk, menu, seen)); await Task.Delay(350);
                w.Get<TextBlock>("DoneText").Text = (desk ? "You can open it from your desktop. " : menu ? "You can find it in the Start menu. " : "") + "Pick a game, choose your mods and click Inject.";
                Show(4); if (renew) Next();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(renew ? 1 : 2); MessageBox.Show("It could not be installed there: " + e.Message, "Apex Loader Setup", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        static ZipArchive Payload() => new ZipArchive(typeof(Setup).Assembly.GetManifestResourceStream("Payload.zip"), ZipArchiveMode.Read);

        static void Install(string to, bool desk, bool menu, IProgress<(double, string)> seen)
        {
            Directory.CreateDirectory(to); var list = new List<string>();
            var log = Path.Combine(to, "files.txt"); if (File.Exists(log)) list.AddRange(File.ReadAllLines(log));      // what an older version left is still known
            using (var z = Payload())
            {
                // What the older version brought and this one does not goes away
                var stays = new HashSet<string>(z.Entries.Select(e => e.FullName.Replace('/', '\\')), StringComparer.OrdinalIgnoreCase);
                foreach (var gone in list.Where(l => !l.StartsWith("link|") && !stays.Contains(l) && Safe.Inside(to, l)).ToList()) { File.Delete(Path.Combine(to, gone)); list.Remove(gone); for (var d = Path.GetDirectoryName(gone); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) { var full = Path.Combine(to, d); if (Directory.Exists(full) && !Directory.EnumerateFileSystemEntries(full).Any()) Directory.Delete(full); } }
                long all = Math.Max(1, z.Entries.Sum(e => e.Length)), now = 0;
                foreach (var e in z.Entries.Where(e => e.Name != ""))
                {
                    var rel = e.FullName.Replace('/', '\\'); var f = Path.Combine(to, rel); if (!Safe.Inside(to, rel)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f, true); list.Add(rel);
                    now += e.Length; seen?.Report(((double)now / all, e.Name));
                }
            }
            var exe = Path.Combine(to, Exe);
            if (desk) list.Add("link|" + Link(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), exe));
            if (menu) list.Add("link|" + Link(Environment.GetFolderPath(Environment.SpecialFolder.Programs), exe));
            File.WriteAllLines(log, list.Distinct());
            if (Here.Testing) return;
            using (var k = Registry.CurrentUser.CreateSubKey(Removal))
            {
                k.SetValue("DisplayName", Here.Name); k.SetValue("DisplayVersion", Here.Shown); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", to); k.SetValue("Publisher", Here.Maker);
                k.SetValue("UninstallString", $"\"{exe}\" --uninstall"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
                k.SetValue("EstimatedSize", (int)(new DirectoryInfo(to).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) / 1024));
            }
        }

        static string Link(string at, string exe)
        {
            if (Here.Testing) { at = Path.Combine(Here.Data, "links"); Directory.CreateDirectory(at); }
            var file = Path.Combine(at, "Apex Loader.lnk"); var type = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(type);
            var link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { file });
            void Set(string name, string value) => link.GetType().InvokeMember(name, BindingFlags.SetProperty, null, link, new object[] { value });
            Set("TargetPath", exe); Set("WorkingDirectory", Path.GetDirectoryName(exe)); Set("Description", "Mods for Megabonk, Poppy Playtime, Undertale, How to Fish, Teardown and Garry's Mod");
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            return file;
        }

#if TEST
        static int Test(string pictures, string to)
        {
            Make(); w.ShowActivated = false; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -3000; w.Show();
            void Wait(double s) { var f = new System.Windows.Threading.DispatcherFrame(); var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(s) }; t.Tick += (a, b) => { t.Stop(); f.Continue = false; }; t.Start(); System.Windows.Threading.Dispatcher.PushFrame(f); }
            Wait(0.5); for (int i = 0; i < 5; i++) { Show(i); if (i == 1 && w.Get<Button>("Next").IsEnabled) return 3; if (i == 3) { w.Get<Border>("Bar").Width = 210; w.Get<TextBlock>("FileText").Text = "ApexMods.dll"; } Wait(0.5); Ui.Shot(w, Path.Combine(pictures, $"setup{i}.png")); }
            var small = Quiet(Application.Current, 0, Path.Combine(pictures, "nowhere"), true); small.ShowActivated = false; small.WindowStartupLocation = WindowStartupLocation.Manual; small.Left = -3000; small.Show(); Wait(0.3); Ui.Shot(small, Path.Combine(pictures, "app-updating.png")); small.Close();
            Install(to, true, true, null);
            return 0;
        }
#endif
    }
}
