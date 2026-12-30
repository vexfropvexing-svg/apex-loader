using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ApexLoader
{
    /// <summary>The command prompt: it does the work and shows every step while it happens.</summary>
    static class Injector
    {
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll")] static extern bool SetConsoleOutputCP(uint page);
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out uint mode);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, uint mode);

        const string Ice = "\x1b[38;2;127;220;255m", Dim = "\x1b[38;2;120;140;165m", Good = "\x1b[38;2;95;240;176m", Bad = "\x1b[38;2;255;130;120m", Gold = "\x1b[1;38;2;255;214;60m", Plain = "\x1b[0m";
        static readonly string[] big =
        {
            @"     _    ____  _______  __",
            @"    / \  |  _ \| ____\ \/ /",
            @"   / _ \ | |_) |  _|  \  / ",
            @"  / ___ \|  __/| |___ /  \ ",
            @" /_/   \_\_|   |_____/_/\_\",
        };

        static void Open(string title)
        {
            AllocConsole(); SetConsoleOutputCP(65001);
            var h = GetStdHandle(-11); if (GetConsoleMode(h, out var mode)) SetConsoleMode(h, mode | 4);        // 4: colors
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
            try { Console.Title = title; Console.CursorVisible = false; } catch (IOException) { }
            Console.WriteLine();
            for (int i = 0; i < big.Length; i++) { Console.WriteLine($"\x1b[38;2;{190 - i * 24};{238 - i * 16};255m  {big[i]}{Plain}"); Wait(35); }
            Console.WriteLine($"\r\n   {Dim}{Here.Name} {Here.Shown}{Plain}   {Ice}{Here.Mark}{Plain}\r\n");
        }

        static void Wait(int ms) { if (!Here.Testing) Thread.Sleep(ms); }
        static void Head(string s) { Console.WriteLine($"   {Ice}>{Plain} {s}"); Here.Log(s); Wait(180); }
        static void Say(string s) { Console.WriteLine($"     {Good}ok{Plain}  {s}"); Here.Log("  ok  " + s); Wait(110); }
        static void Bar(int now, int all)
        {
            if (now != all && now % 4 != 0) return;
            int full = 34 * now / all;
            Console.Write($"\r     {Ice}{new string('\u2588', full)}{Dim}{new string('\u2591', 34 - full)}{Plain} {100 * now / all,3}% ");
            if (now == all) Console.WriteLine(); else Wait(6);
        }

        /// <summary>Returns 0 when everything worked.</summary>
        public static int Run(string key, bool mods)
        {
            var g = Game.All.First(x => x.Key == key);
            Open($"{Here.Name} - {g.Title}");
            try
            {
                Head("Looking for " + g.Title);
                if (g.Folder == null) throw new Trouble(g.Title + " was not found. Choose its folder in Apex Loader.");
                Say(g.Folder);
                if (g.Running()) { Head("Closing " + g.Title); if (!g.Close()) throw new Trouble(g.Title + " did not close. Close it yourself, then click Inject again."); Say("It is closed"); }
                if (mods) Inject(g); else foreach (var t in g.Targets()) if (g.Sleep(t)) Say(t.Name + " starts without mods");
                Console.WriteLine($"\r\n   {Gold}{(mods ? "INJECTED" : "READY")}{Plain}  {Dim}{(mods ? g.Hint : "All mods are asleep")}{Plain}\r\n"); Here.Log(mods ? "INJECTED" : "READY");
                if (!Here.Testing) Play(g);
                Wait(1800);
                return 0;
            }
            catch (Exception e)
            {
                Here.Log("FAILED  " + (e is Trouble ? e.Message : e.ToString()));
                Console.WriteLine($"\r\n   {Bad}That did not work.{Plain}\r\n   {(e is UnauthorizedAccessException ? "Windows does not let Apex Loader write there. " : "")}{e.Message}\r\n\r\n   {Dim}Press a key to close this window.{Plain}");
                if (!Here.Testing) try { Console.ReadKey(true); } catch (InvalidOperationException) { }
                return 1;
            }
        }

        static void Inject(Game g)
        {
            var targets = g.Picked(); if (targets.Count == 0) throw new Trouble("No chapter is chosen. Choose at least one in Apex Loader.");
            var mods = g.Mods();
            foreach (var t in targets)
            {
                Head(g.Key == "poppy" ? t.Name : "Injecting");
                g.PutLoader(t, Say, Bar);
                foreach (var m in mods) g.Apply(t, m, Say);
                if (!g.Ready(t) && (mods.Any(m => m.On) || g.NeedsLoader && !g.OnlyOne)) throw new Trouble("The mod loader in " + t.Name + " vanished again. Your virus scanner may have removed it.");
            }
        }

        static void Play(Game g)
        {
            Head("Starting " + g.Title);
            var from = DateTime.Now; Process.Start(new ProcessStartInfo("steam://rungameid/" + g.SteamId) { UseShellExecute = true });
            while (!g.Running())
            {
                if ((DateTime.Now - from).TotalSeconds > 60) { Say("Steam is slow today. The mods are in, start the game yourself"); Thread.Sleep(3000); return; }
                Thread.Sleep(300);
            }
            Say(g.Key == "poppy" ? "The launcher is open, pick a chapter" : g.Title + " is starting");
        }
    }
}
