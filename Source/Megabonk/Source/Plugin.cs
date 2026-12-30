using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Common;
using UnityEngine;

namespace ApexMods;

[BepInPlugin("apexmods.menu", "Apex Mods", "3.2.0")]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;
    internal static ConfigEntry<KeyCode> MenuKey;
    internal static ConfigEntry<bool> GhostMode;
    internal static ConfigEntry<bool> CleanSave;
    internal static ConfigEntry<bool> EveryCharacter;
    internal static ConfigEntry<string> Favorites;
    internal static ConfigEntry<bool> LoadingWindow;

    const double SplashSeconds = 4.0;
    static readonly string[] Jokes =
    {
        "Waking up the alarm clock", "Toasting bread for the disco", "Asking the onion to stop crying", "Teaching the cactus to bench press",
        "Polishing cowboy boots, size pigeon", "Telling the wizard he is not a road sign", "Asking the angels for spare wings", "Blowing up balloons",
    };

    /// <summary>The folder this plugin sits in.</summary>
    public static string Here => Path.GetDirectoryName(typeof(Plugin).Assembly.Location);

    public override void Load()
    {
        Log = base.Log;
        MenuKey = Config.Bind("Menu", "MenuKey", KeyCode.RightShift, "Key that opens and closes the menu");
        LoadingWindow = Config.Bind("Menu", "LoadingWindow", true, "Show the loading window when the game starts");
        GhostMode = Config.Bind("Ghost", "GhostMode", true, "Never send any score to the leaderboards");
        CleanSave = Config.Bind("Ghost", "CleanSave", false, "After using mods, stop saving progress and achievements until the game restarts");

        EveryCharacter = Config.Bind("Menu", "EveryCharacter", true, "All characters of the game can be played, without changing the save");
        Favorites = Config.Bind("Menu", "Favorites", "Mods/Player/God Mode|Mods/Combat/Whole Map Aura|Mods/Finder/Enemy Tracers|Mods/Finder/Boss Shrine Finder|Mods/Movement/Speed Mode|Mods/Movement/Fly|Mods/Loot/Gold +10,000|Items/All/Get Everything", "What is on the home page");
        if (LoadingWindow.Value) Splash.Begin(); else Splash.Close();
        try { LoadAll(); }
        catch (Exception e) { Log.LogError(e); Splash.Step("Something went wrong, see BepInEx\\LogOutput.log"); }
        finally { Splash.Finish(SplashSeconds); }      // the window may never stay open behind the game
    }

    void LoadAll()
    {
        int joke = Environment.TickCount & 7;
        void Joke() { Splash.Joke(Jokes[joke++ % Jokes.Length]); Splash.Wait(25); }

        Joke();
        Art.Begin(Path.Combine(Here, "apex.art"));          // goes on in the background, there is a lot of it
        Models.Load(Path.Combine(Here, "models.bin"));
        foreach (var c in Models.All) { Splash.Ok($"Character  {c.Name}"); Splash.Wait(18); }
        Looks.Register();
        Looks.Load(Config);
        foreach (var g in Looks.Groups) { Splash.Ok($"{g,-10} {Looks.All.Count(l => l.Group == g)}"); Splash.Wait(14); }

        Joke();
        // One failed patch must not take the others down with it.
        var harmony = new Harmony("apexmods.menu");
        var patched = new HashSet<IntPtr>();
        int good = 0, failed = 0;
        foreach (var type in typeof(Plugin).Assembly.GetTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
            try
            {
                // The game merges functions with identical code. Patching such a function twice makes it
                // call itself forever, and one patch already covers every name it has.
                if (patched.Add(NativeAddress(type))) harmony.CreateClassProcessor(type).Patch();
                else Log.LogInfo($"Patch {type.Name} skipped, its code is shared with an earlier patch");
                good++;
            }
            catch (Exception e) { failed++; Log.LogError($"Patch {type.Name} failed: {e.Message}"); }
        }
        Splash.Ok($"Hooks  {good} in place{(failed > 0 ? $", {failed} failed" : "")}");

        Joke();
        Modules.LoadLiked(); Modules.Build();
        Config.SaveOnConfigSet = false;      // one save at the end instead of one for every key
        Modules.LoadKeys(Config);
        Config.SaveOnConfigSet = true;
        Config.Save();
        foreach (var name in Modules.Sections("Mods"))
        {
            Splash.Ok($"{name,-10} {Modules.In("Mods", name).Count} mods");
            Splash.Wait(18);
        }
        Log.LogInfo($"{Modules.Count} modules, {Models.All.Count} characters, {Looks.All.Count} looks, {good} hooks, {failed} failed");

        AddComponent<Runner>();
#if SELFTEST
        AddComponent<SelfTest>();
#endif
        Splash.Ok(GhostMode.Value ? "Ghost mode on, no score leaves this PC" : "Ghost mode off");
        Joke();
    }

    static IntPtr NativeAddress(Type patch)
    {
        var target = ((HarmonyPatch)patch.GetCustomAttributes(typeof(HarmonyPatch), false)[0]).info;
        var method = AccessTools.Method(target.declaringType, target.methodName, target.argumentTypes);
        var info = (IntPtr)Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(method).GetValue(null);
        return Marshal.ReadIntPtr(info);   // the first field of MethodInfo is the code address
    }
}

/// <summary>Drives the modules and the menu. Each part runs on its own, so one error never stops the rest.</summary>
public class Runner : MonoBehaviour
{
    public Runner(IntPtr p) : base(p) { }

    void Update()
    {
        Try("modules", Modules.Tick);
        Try("mods", Mods.Tick);
        Try("combat", Combat.Tick);
        Try("loot", Loot.Tick);
        Try("world", World.Tick);
        Try("spawner", Spawner.Tick);
        Try("prepare", Menu.Prepare);
        Try("saves", Saves.Tick);
        Try("menu", Menu.Tick);
    }

    void FixedUpdate()
    {
        Try("fly", Mods.FixedTick);
        Try("push", Combat.FixedTick);
    }

    void LateUpdate()
    {
        Try("speed", Mods.LateTick);
        Try("troll", Troll.LateTick);
        Try("visuals", Visuals.LateTick);
        Try("moods", Screens.LateTick);
        Try("models", Models.LateTick);
        Try("sky", Skies.LateTick);
        Try("dress", Dress.LateTick);
        Try("draw", Menu.LateTick);
        Try("air", Air.LateTick);
    }

    public static int Errors { get; private set; }
    static readonly HashSet<string> Seen = new();
    public static void Try(string where, Action run)
    {
        try { run(); }
        catch (Exception e) { if (Seen.Add(where + e.Message)) { Errors++; Plugin.Log.LogError($"[{where}] {e}"); } }
    }
}
