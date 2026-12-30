using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ApexMods;

/// <summary>
/// The loading window. The boot patcher opens it as soon as the game starts, the plugin finishes it.
/// Both contain this file and share the window and the start time through the process itself.
/// </summary>
static class Splash
{
    [DllImport("kernel32", SetLastError = true)] static extern bool AllocConsole();
    [DllImport("kernel32")] static extern bool FreeConsole();
    [DllImport("kernel32")] static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool SetConsoleTitleW(string title);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr template);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool WriteConsoleW(IntPtr h, string text, int length, out int written, IntPtr reserved);
    [DllImport("kernel32")] static extern bool GetConsoleMode(IntPtr h, out uint mode);
    [DllImport("kernel32")] static extern bool SetConsoleMode(IntPtr h, uint mode);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32")] static extern IntPtr GetSystemMenu(IntPtr window, bool reset);
    [DllImport("user32")] static extern bool DeleteMenu(IntPtr menu, uint item, uint flags);

    const string Reset = "\x1b[0m", Ice = "\x1b[38;2;143;214;245m", White = "\x1b[38;2;234;246;252m",
                 Dim = "\x1b[38;2;104;134;156m", Yellow = "\x1b[1;38;2;255;214;0m", Green = "\x1b[38;2;127;224;170m";

    static IntPtr screen;
    static readonly object gate = new();

    static long Started
    {
        get => AppDomain.CurrentDomain.GetData("apex.splash") is long t ? t : 0;
        set => AppDomain.CurrentDomain.SetData("apex.splash", value);
    }

    /// <summary>False once the window is gone, so the log lines of the boot patcher stop too.</summary>
    public static bool Open => Started != 0;
    public static double Seconds => (Environment.TickCount64 - Started) / 1000.0;

    public static bool Begin()
    {
        try
        {
            if (!Open)
            {
                if (GetConsoleWindow() != IntPtr.Zero || !AllocConsole()) return false;   // never touch a console that is not ours
                Started = Environment.TickCount64;
                SetConsoleTitleW("Apex Mods");
                // Closing this window would close the game with it, so its close button goes away.
                var menu = GetSystemMenu(GetConsoleWindow(), false);
                if (menu != IntPtr.Zero) DeleteMenu(menu, 0xF060, 0);
                Connect();
                Raw("\x1b[?25l\x1b[2J\x1b[H\n" + Ice + Big("APEX MODS", '█') + Reset + "\n");
                Line("APEX MENU LOADING", White);
            }
            else Connect();
            return true;
        }
        catch { return false; }
    }

    static void Connect()
    {
        if (screen != IntPtr.Zero) return;
        screen = CreateFileW("CONOUT$", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (GetConsoleMode(screen, out var mode)) SetConsoleMode(screen, mode | 4);     // colours
    }

    static void Raw(string text)
    {
        if (!Open || screen == IntPtr.Zero) return;
        lock (gate) WriteConsoleW(screen, text.Replace("\n", "\r\n"), text.Replace("\n", "\r\n").Length, out _, IntPtr.Zero);
    }

    static void Line(string text, string color) =>
        Raw($"  {Dim}{Seconds,5:0.00}  {color}{text}{Reset}\n");

    /// <summary>Something that really just happened.</summary>
    public static void Step(string text) => Line(text, White);
    public static void Ok(string text) => Raw($"  {Dim}{Seconds,5:0.00}  {Green}OK  {White}{text}{Reset}\n");
    /// <summary>Just for fun.</summary>
    public static void Joke(string text) => Line(text, Ice);

    public static void Wait(int ms) { if (Open) Thread.Sleep(ms); }

    /// <summary>LOADED in big yellow, a short moment to read it, then the window goes away.</summary>
    public static void Finish(double seconds)
    {
        if (!Open) return;
        Raw("\n" + Yellow + Big("LOADED", '█') + Reset);
        double left = Math.Max(0.8, seconds - Seconds);
        Thread.Sleep((int)(left * 1000));
        Close();
    }

    public static void Close()
    {
        if (!Open) return;
        lock (gate)
        {
            Started = 0;
            if (screen != IntPtr.Zero) CloseHandle(screen);
            screen = IntPtr.Zero;
            // Unity's crash helper shares this console and would keep the window open until the game ends.
            ShowWindow(GetConsoleWindow(), 0);
            FreeConsole();
        }
    }

    // ---------- Big letters, five rows each ----------

    static string Letter(char c) => c switch
    {
        'A' => " ### /#   #/#####/#   #/#   #",
        'P' => "#### /#   #/#### /#    /#    ",
        'E' => "#####/#    /#### /#    /#####",
        'X' => "#   #/ # # /  #  / # # /#   #",
        'M' => "#   #/## ##/# # #/#   #/#   #",
        'O' => " ### /#   #/#   #/#   #/ ### ",
        'D' => "#### /#   #/#   #/#   #/#### ",
        'S' => " ####/#    / ### /    #/#### ",
        'L' => "#    /#    /#    /#    /#####",
        _ => "  /  /  /  /  ",
    };

    static string Big(string word, char block)
    {
        var sb = new StringBuilder();
        for (int row = 0; row < 5; row++)
        {
            sb.Append("  ");
            foreach (var c in word)
                foreach (var cell in Letter(c).Split('/')[row] + " ") sb.Append(cell == '#' ? new string(block, 2) : "  ");
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
