using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ApexLoader
{
    /// <summary>Sending a new version to everybody. Only on the owner's PC: it needs the source, the key and the sign-in there, none of which is in the app.</summary>
    static class Push
    {
#if TEST
        public static string Other;
#endif
        /// <summary>The script beside the source, with the key's folder next to it. Null when they are not on this PC.</summary>
        static string Script()
        {
#if TEST
            if (Other != null || Here.Testing) return Other;
#endif
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var place in new[] { Path.Combine(home, "Downloads"), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) })
                try
                {
                    if (!Directory.Exists(place)) continue;
                    foreach (var d in new[] { place }.Concat(Directory.GetDirectories(place))) { var s = Path.Combine(d, @"Apex Loader\Source\send.ps1"); if (File.Exists(s) && Directory.Exists(Path.Combine(d, "Apex Loader signing key (keep private)"))) return s; }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        static void Run(bool full, string notes, Action<int, string> step)
        {
            var script = Script() ?? throw new Trouble("The source of Apex Loader was not found in Downloads, on the desktop or in Documents.");
            var file = Path.GetTempFileName(); string wrong = null;
            try
            {
                File.WriteAllText(file, notes, new UTF8Encoding(false));
                var shell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
                using (var p = new Process { StartInfo = new ProcessStartInfo(shell, $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{script}\" -Kind {(full ? "full" : "update")} -NotesFile \"{file}\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } })
                {
                    p.OutputDataReceived += (s, e) =>
                    {
                        if (string.IsNullOrWhiteSpace(e.Data)) return; Here.Log("push: " + e.Data);
                        var l = e.Data.Split(new[] { ' ' }, 3); if (l[0] == "STEP" && l.Length == 3 && int.TryParse(l[1], out int n)) step(n, l[2]); else if (l[0] == "TROUBLE") wrong = e.Data.Substring(8);
                    };
                    p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Here.Log("push: " + e.Data); };
                    p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    if (!p.WaitForExit(20 * 60000)) { try { p.Kill(); } catch (InvalidOperationException) { } throw new Trouble("It took too long and was stopped. The log has the details."); }
                    p.WaitForExit(); if (p.ExitCode != 0 || wrong != null) throw new Trouble(wrong ?? "It did not work. The log has the reason.");
                }
            }
            finally { File.Delete(file); }
        }

        /// <summary>sure: asks once more. done: it is online, and whether this app shall update itself now.</summary>
        public static Window Make(Window owner, Func<Window, bool, bool> sure, Action<bool> done)
        {
            var all = new StackPanel(); bool full = false, busy = false;
            var kinds = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) }; all.Children.Add(kinds);
            var about = Sheet.Words("", 14, "Soft"); about.MinHeight = 64; all.Children.Add(about);
            var head = Sheet.Words("What is new?", 14, "White", true); head.Margin = new Thickness(0, 14, 0, 8); all.Children.Add(head);
            var text = new TextBox { Style = Ui.Style("Field"), MaxLength = 3000, Height = 150, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; AutomationProperties.SetName(text, "What is new"); all.Children.Add(text);
            var bar = new Border { Background = Ui.Brush("Accent"), CornerRadius = new CornerRadius(3), Height = 6, Width = 0, HorizontalAlignment = HorizontalAlignment.Left };
            var track = new Border { Background = Ui.Brush("Back"), CornerRadius = new CornerRadius(3), Height = 6, Margin = new Thickness(0, 18, 0, 8), Child = bar }; all.Children.Add(track);
            var note = Sheet.Words("Everyone can read this on GitHub.", 13.5, "Dim"); note.MinHeight = 42; all.Children.Add(note);

            var w = Sheet.Make(owner, "Push an update", 580, double.NaN, all, out var foot);
            var go = new Button { Style = Ui.Style("Main"), Content = "Push to everyone", IsEnabled = false }; foot.Children.Add(go);
            void Look() => go.IsEnabled = !busy && text.Text.Trim().Length > 4;
            foreach (var big in new[] { false, true })
            {
                var mine = big; var c = new RadioButton { Style = Ui.Style("Chip"), Content = big ? "Full app update" : "Update", GroupName = "push" };
                c.Checked += (s, e) => { full = mine; about.Text = mine ? "Everything: the new version for everyone, the GitHub page, the source code, the installer in your Downloads folder, and this app updates itself." : "Builds the app and the mods as they are on this PC now. Everyone gets the blue leaf. The GitHub page and the source code stay as they are."; };
                kinds.Children.Add(c); c.IsChecked = !big;
            }
            text.TextChanged += (s, e) => Look();
            w.Closing += (s, e) => { if (busy) { e.Cancel = true; note.Text = "Wait until it is done."; } };
            go.Click += async (s, e) =>
            {
                if (busy || !sure(w, full)) return;
                busy = true; Look(); kinds.IsEnabled = text.IsEnabled = false; bool good = false; var words = text.Text.Trim(); bool whole = full;
                IProgress<Tuple<int, string>> seen = new Progress<Tuple<int, string>>(x => { if (!busy) return; bar.Width = track.ActualWidth * Math.Min(100, x.Item1) / 100; note.Text = x.Item2 + "..."; });
                try { await Task.Run(() => Run(whole, words, (n, t) => seen.Report(Tuple.Create(n, t)))); good = true; }
                catch (Exception x) when (x is Trouble || x is Win32Exception || x is IOException || x is UnauthorizedAccessException || x is InvalidOperationException) { Here.Log("push: " + x.Message); note.Text = x.Message; bar.Width = 0; }
                busy = false; kinds.IsEnabled = text.IsEnabled = true;
                if (good) { bar.Width = track.ActualWidth; text.Text = ""; note.Text = "It is online. Everyone gets it."; done(whole); }
                Look();
            };
            return w;
        }
    }
}