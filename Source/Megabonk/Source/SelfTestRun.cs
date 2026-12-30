#if SELFTEST
using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts._Data.MapsAndStages;
using Assets.Scripts.Game.Other;
using Assets.Scripts.Inventory.Stats;
using Assets.Scripts.Inventory__Items__Pickups;
using Assets.Scripts.Inventory__Items__Pickups.GoldAndMoney;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Managers;
using Assets.Scripts.Menu.Shop;
using Assets.Scripts.Steam;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>The part of the test that happens inside a run.</summary>
public partial class SelfTest
{
    static int enemiesBefore, gold, level, upgrades, deaths, errors, many;
    static float damage, speed, clock, realClock, peak, far, height;
    static uint bossId;
    static readonly Dictionary<uint, Vector3> spots = new();
    static Assets.Scripts.Actors.Enemies.Enemy boss;
    static Vector3 open, blinkFrom;
    static Color light0; static bool fog0; static UnityEngine.Rendering.AmbientMode mode0;

    static bool Alive(Assets.Scripts.Actors.Enemies.Enemy e) => e != null && !e.IsDeadOrDyingNextFrame();
    static bool Playing() => Mods.InRun && MyTime.runTimer > 0.5f && Mods.Player.playerMovement.grounded;
    static void Wear(string group, string name) { var l = name == null ? null : Looks.All.Find(x => x.Group == group && x.Name == name); if (name != null && l == null) Log($"FAIL no look called {name}"); Looks.Put(group, l); }

    void StartRun() => Step(0, "start run", () =>
    {
        var map = DataManager.Instance.GetMap(EMap.Forest);
        MapController.StartNewMap(new RunConfig { mapData = map, stageData = map.stages[0], mapTierIndex = 0 });
    });

    // ================================================================ how it looks in the game

    static string Tally()
    {
        float my = Assets.Scripts.Saves___Serialization.Progression.Stats.MyStats.GetStat(Assets.Scripts.Saves___Serialization.Progression.Stats.TrackStats.GetStatString(Assets.Scripts.Saves___Serialization.Progression.Stats.EMyStat.kills));
        var hud = FindObjectOfType<KillsAndGoldCounter>();
        return $"run {Kills()}, total {my}, shown '{(hud == null ? "?" : hud.t_kills.text)}', gold {Mods.Inventory.goldInt}, deaths {Assets.Scripts.Actors.Enemies.Enemy.deaths}, alive {Mods.Enemies().Count(Alive)}";
    }
    static int Kills() => Assets.Scripts.Saves___Serialization.Progression.Stats.RunStats.GetStat(Assets.Scripts.Saves___Serialization.Progression.Stats.EMyStat.kills);

    void PlanHop()
    {
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson, "ready", () => { });
        StartRun();
        Until(12, Playing, "in run", () => { Mods.God = true; Mods.AutoPick = true; });
        Step(0.5f, "shrines", () =>
        {
            foreach (var g in FindObjectsOfType<BaseInteractable>().GroupBy(i => i.GetIl2CppType().Name)) Log($"  {g.Key} x{g.Count()} '{g.First().GetDebugName()}' '{g.First().GetInteractString()}'");
        });
        foreach (var way in new[] { "everything", "whole map aura alone" })
        {
            Step(0.3f, "horde", () => { Mods.NoSpawns = false; World.Horde(30); });
            Step(1.5f, "before", () => { Mods.NoSpawns = true; enemiesBefore = Mods.Enemies().Count(Alive); deaths = Kills(); damage = Credited(); Log($"  {way}: {Tally()}"); if (way == "everything") Mods.KillAll(); else Mods.AuraWholeMap = true; });
            Step(1.5f, "after", () => { Log($"  {way}: {Tally()}"); Check($"{way} counts as kills", enemiesBefore > 20 && Kills() - deaths >= enemiesBefore, $"{enemiesBefore} enemies, {Kills() - deaths} kills"); Check($"{way} counts for your weapon", Credited() - damage >= enemiesBefore, $"{damage} -> {Credited()}"); Mods.AuraWholeMap = false; });
        }
        Step(0.3f, "tracers", () => { Mods.NoSpawns = false; World.Horde(40); Finder.Enemies = Finder.Boss = Finder.Chests = Finder.Shrines = true; Watch("tracers on", 90); });
        Step(2f, "tracers", () => { Check("tracers and signs are there", Finder.Lines > 40 && Finder.Seen.Contains("Boss Shrine"), $"{Finder.Lines} lines, {Finder.Seen}"); Shot("f1-all"); });
        Step(0.2f, "enemies only", () => { Finder.Boss = Finder.Chests = Finder.Shrines = false; });
        Step(1f, "picture", () => Shot("f2-enemies"));
        Step(0.2f, "boss only", () => { Mods.NoSpawns = true; Mods.KillAll(); Finder.Enemies = false; Finder.Boss = true; });
        Step(1.2f, "picture", () => Shot("f3-boss"));
        Step(0.2f, "go there", () => { var b = Finder.First; Mods.Player.playerMovement.rb.position = new Vector3(b.x + 14f, b.y + 2f, b.z + 14f); turn = 0f; });
        Step(0.7f, "look at it", () => { turn = null; var to = (Vector3)Finder.First - Mods.Player.transform.position; Mods.Player.playerInput.cameraRotation = Mods.Player.playerInput.desiredCameraRotation = new Vector3(12f, Mathf.Atan2(to.x, to.z) * 57.3f, 0f); });
        Step(0.5f, "picture", () => { Shot("f4-near"); });
        Step(0.3f, "items", () => { Finder.Boss = false; Watch("getting everything", 60); bool ok = Modules.All.First(m => m.Name == "Get Everything").Press(); Check("get everything works", ok, ok); });
        Until(6f, () => Mods.GiftsLeft == 0, "gifts", () => { });
        Step(1f, "got", () => { var no = DataManager.Instance.unsortedItems.ToArray().Where(i => Mods.Inventory.itemInventory.GetAmount(i.eItem) < 1).Select(i => i.eItem.ToString()).ToList(); Check("you own every item", no.Count == 0, $"{DataManager.Instance.unsortedItems.Count} items, missing {string.Join(",", no)}"); Check("the game goes on", !MyTime.paused, MyTime.paused); });
        Step(1f, "menu", () => { Shot("f5-items"); Menu.Toggle(); });
        Step(1.6f, "items page", () => { Names(); Menu.GoTo("Items", "All"); });
        Step(1.3f, "picture", () => Shot("f6-itemspage"));
        Step(0.2f, "finder page", () => Menu.GoTo("Mods", "Finder"));
        Step(1.3f, "picture", () => Shot("f7-finder"));
        Step(0.3f, "done", () => { });
    }

    /// <summary>Kills the save counts for the weapons you carry.</summary>
    static float Credited()
    {
        float n = 0f;
        foreach (var w in Mods.Inventory.weaponInventory.weapons.Values)
        {
            var dc = new Assets.Scripts.Actors.DamageContainer(0f, w.weaponData.damageSourceName);
            var key = Assets.Scripts.Saves___Serialization.Progression.Stats.StatTrackingUtility.GetKeyKillsSource(dc);
            if (string.IsNullOrEmpty(key)) Log($"  no kill counter for {w.weaponData.damageSourceName}"); else n += Assets.Scripts.Saves___Serialization.Progression.Stats.MyStats.GetStat(key);
        }
        return n;
    }
    /// <summary>How long opening takes in the middle of a full run with everything you wear, without waiting for the screen.</summary>
    void PlanOpen()
    {
        void Speed(string name, int count) => Step(0.1f, name, () => { Menu.Laps.Clear(); Watch(name, count); });
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson, "ready", () => { });
        Step(1f, "characters", () =>
        {
            foreach (var c in DataManager.Instance.unsortedCharacterData)
            {
                bool u = Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsUnlocked(c, out var need);
                Log($"  {c.eCharacter} '{c.GetName()}' on {c.isEnabled}, unlocked {u}, bought {Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsPurchased(c)}, available {Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsAvailable(c)}, active {Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsActivated(c)}, black {c.IsBlackedOutInCharacterSelectionScreen()}, name {c.GetInternalName()}, icon {(c.icon == null ? 0 : c.icon.width)}");
            }
            Log($"  wearing {Looks.Worn}, vsync {QualitySettings.vSyncCount}, limit {Application.targetFrameRate}");
        });
        StartRun();
        Until(12, Playing, "in run", () => { Mods.God = Mods.AutoPick = true; World.Horde(250); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; });
        Speed("playing, no menu", 400); Step(5f, "played", () => { }); Speed("playing on, no menu", 400); Step(5f, "played", () => { });
        for (int i = 1; i <= 3; i++)
        {
            string name = "opening " + i;
            Step(0.1f, name, () => { Log($"  enemies {Mods.Enemies().Length}"); Menu.Laps.Clear(); Watch(name, 60); Menu.Toggle(); });
            Step(1.2f, "opened", () => Log("  parts, average/worst: " + Menu.Times));
            Speed("open, nothing moves", 100); Step(1.6f, "open", () => Log("  parts, average/worst: " + Menu.Times));
            Step(0.1f, "closing", () => { Watch("closing", 200); Menu.Toggle(); });
            Step(3f, "closed", () => { });
        }
        Step(0.1f, "open", () => Menu.Toggle());
        foreach (var (p, q) in new[] { ("Visuals", "Crowns"), ("Visuals", "Auras"), ("Items", "All"), ("Mods", "Combat") }) { Step(0.4f, "page", () => { Menu.GoTo(p, q); Menu.Laps.Clear(); Watch("page " + q, 60); }); Step(1f, "page", () => Log("  parts, average/worst: " + Menu.Times)); }
        Step(0.3f, "done", () => { QualitySettings.vSyncCount = 1; });
    }

    /// <summary>Every character can be played, and everything on the spawn page appears.</summary>
    void PlanSpawn()
    {
        ECharacter was = default, pick = default; bool had = Roster.Everyone; int before = 0; string where = "";
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson, "ready", () => { });
        Step(0.5f, "characters", () =>
        {
            var all = DataManager.Instance.unsortedCharacterData.ToArray().Where(c => c.isEnabled).ToList(); int owned = all.Count(Roster.Owned);
            int free = all.Count(c => Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsPurchased(c) && Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsAvailable(c) && !c.IsBlackedOutInCharacterSelectionScreen());
            Check("every character is yours", free == all.Count && free >= 20, $"{owned} in the save, {free} of {all.Count} with the mod, save says {Saves.Now}");
            was = Roster.Chosen ?? default; var locked = all.FirstOrDefault(c => !Roster.Owned(c)) ?? all[^1]; pick = locked.eCharacter;
            Roster.Everyone = false; Check("switched off the save decides", all.Count(c => Assets.Scripts.Saves___Serialization.Progression.Unlocks.MyAchievements.IsPurchased(c)) == owned, owned); Roster.Everyone = true;
            Menu.Toggle();
        });
        Step(0.8f, "home", () => { Menu.GoTo("Home", "Favorites"); Names(); });
        Step(0.8f, "picture", () => Shot("s1-home"));
        Step(0.1f, "characters page", () => Menu.GoTo("Characters", "The game's"));
        Step(0.5f, "take", () => Tap("Characters " + Modules.In("Characters", "The game's").First(m => m.Choice && m.Gets.Contains(DataManager.Instance.GetCharacterData(pick).GetName())).Name));
        Step(1.4f, "picture", () => { Check("a click picks the character", Roster.Chosen == pick, $"{Roster.Chosen}, wanted {pick}"); Shot("s2-characters"); Menu.Toggle(); });
        Step(0.3f, "game's own page", () => { var page = Resources.FindObjectsOfTypeAll<CharacterMenu>().FirstOrDefault(c => c.gameObject.scene.IsValid()); if (page != null) { for (var t = page.transform; t != null; t = t.parent) t.gameObject.SetActive(true); } });
        Step(1f, "buttons", () => { var b = FindObjectsOfType<MyButtonCharacter>(true); Check("the game lets you choose them all", b.Length > 0 && b.All(x => x.canUseCharacter), $"{b.Count(x => x.canUseCharacter)} of {b.Length} {string.Join(",", b.Where(x => !x.canUseCharacter).Select(x => x.cantUseCharacterReason).Distinct())}"); Shot("s3-game"); });
        StartRun();
        Until(12, Playing, "in run", () => { Check("you play the locked character", Mods.Player.playerRenderer.characterData.eCharacter == pick, Mods.Player.playerRenderer.characterData.eCharacter); Roster.Chosen = was; Roster.Everyone = had; Mods.God = Mods.AutoPick = Mods.NoSpawns = true; });
        Step(0.3f, "kill", () => Mods.KillAll());
        Step(1f, "enemies", () => { Spawner.Count = 1; Spawner.Bosses = 1; before = Mods.Enemies().Count(Alive); foreach (var m in Modules.All.Where(m => m.Page == "Spawn" && m.Section is "Enemies" && m.Press != null)) if (!m.Press()) where += m.Name + " "; });
        Step(1.6f, "there", () => { int want = Modules.All.Count(m => m.Page == "Spawn" && m.Section == "Enemies" && m.Press != null); var kinds = Mods.Enemies().Where(Alive).Select(e => e.enemyData.enemyName).Distinct().Count(); Check("every enemy spawns", kinds >= want - 1 && where == "", $"{want} on the page, {kinds} kinds there {where}"); Shot("s4-enemies"); Mods.KillAll(); });
        Step(1.2f, "bosses", () => { foreach (var m in Modules.All.Where(m => m.Page == "Spawn" && m.Section is "Bosses" && m.Press != null)) if (!m.Press()) where += m.Name + " "; });
        Step(1.6f, "there", () => { int want = Modules.All.Count(m => m.Page == "Spawn" && m.Section == "Bosses" && m.Press != null); var kinds = Mods.Enemies().Where(e => Alive(e) && e.IsBoss()).Select(e => e.enemyData.enemyName).Distinct().Count(); Check("every boss spawns", kinds >= want && where == "", $"{want} on the page, {kinds} kinds there {where}"); Shot("s5-bosses"); Mods.KillAll(); });
        Step(1f, "elites", () => { Spawner.Elites = true; Spawner.Count = 10; Modules.All.First(m => m.Page == "Spawn" && m.Section == "Enemies" && m.Press != null).Press(); });
        Step(1f, "there", () => { int n = Mods.Enemies().Count(e => Alive(e) && e.IsElite()); Check("ten elites", n >= 9, n); Spawner.Elites = false; Mods.KillAll(); });
        Step(0.5f, "objects", () =>
        {
            foreach (var m in Modules.All.Where(m => m.Page == "Spawn" && m.Section == "Objects"))
            {
                int n = FindObjectsOfType<BaseInteractable>().Length; bool ok = false; try { ok = m.Press(); } catch (Exception e) { Log($"  {m.Name} threw {e.Message}"); }
                int now = FindObjectsOfType<BaseInteractable>().Length; Check($"{m.Name} appears", ok && now > n, $"{ok}, {n} -> {now}");
            }
        });
        Step(1f, "power-ups", () => { Shot("s6-objects"); foreach (var m in Modules.All.Where(m => m.Page == "Spawn" && m.Section == "Power-Ups" && m.Name != "Drop Nuke")) if (!m.Press()) Log($"FAIL {m.Name}"); });
        Step(0.8f, "menu", () => { Menu.Toggle(); Menu.GoTo("Spawn", "Enemies"); });
        Step(2f, "picture", () => Shot("s7-spawn"));
        Step(0.1f, "page", () => Menu.GoTo("Spawn", "Bosses")); Step(1.3f, "picture", () => Shot("s8-bosspage"));
        Step(0.1f, "page", () => Menu.GoTo("Spawn", "Objects")); Step(0.9f, "picture", () => Shot("s9-objectpage"));
        Step(0.3f, "done", () => { });
    }

    void PlanWear()
    {
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson, "ready", () => { });
        StartRun();
        Until(12, Playing, "in run", () => { Check("run started", Mods.InRun, $"{MyTime.runTimer:0.0} s"); Mods.God = Mods.NoSpawns = Mods.AutoPick = true; Visuals.HideHud = Visuals.FarCamera = true; Visuals.CameraDistance = 0.8f; Visuals.List = false; turn = 205f; });
        Step(0.3f, "dress", () => { Wear("Crowns", "Royal Crown"); Wear("Wings", "Angel Wings"); Wear("Auras", "Frost Aura"); Wear("Pets", "Penguin"); Watch("dressed", 60); });
        Step(1.4f, "picture", () => Shot("w01-front"));
        Step(0.3f, "from behind", () => { turn = 20f; Wear("Auras", "Fire Aura"); Wear("Crowns", "Ice Crown"); });
        Step(1.2f, "picture", () => Shot("w02-behind"));
        Step(0.3f, "cape", () => { turn = 40f; Wear("Wings", "Royal Cape"); Wear("Auras", "Thunder Aura"); Wear("Crowns", "Angel Halo"); Wear("Pets", "Ice Dragon"); });
        Step(1.2f, "picture", () => Shot("w03-cape"));
        Step(0.2f, "run", () => { Visuals.CameraDistance = 0.8f; open = Open(); Move.FakeWish = open; Wear("Trails", "Rainbow"); Wear("Auras", null); Move.SpeedMode = true; Move.SpeedValue = 18f; turn = null; Watch("running with everything", 60); });
        Step(1.4f, "picture", () => Shot("w04-rainbow"));
        Step(0.2f, "clones", () => { open = Open(); Move.FakeWish = open; Wear("Trails", "Shadow Clones"); Wear("Wings", "Rocket Pack"); });
        Step(1.1f, "picture", () => Shot("w05-clones"));
        Step(0.1f, "stop", () => { Move.FakeWish = Vector3.zero; Move.SpeedMode = false; Wear("Trails", null); Wear("Jumps", "Ice Spikes"); Visuals.CameraDistance = 0.8f; });
        Step(0.7f, "jump", () => Mods.Player.playerMovement.Jump());
        Until(4f, () => Dress.Landed, "landed", () => Check("a jump effect plays when you land", Dress.Landed, Dress.Landed));
        Step(0.22f, "picture", () => Shot("w06-spikes"));
        // Enemies
        Step(0.4f, "horde", () => { Mods.NoSpawns = false; Visuals.CameraDistance = 0.9f; World.Horde(30); Wear("Hits", "Bonk Words"); Wear("Kills", "Ice Shatter"); Combat.BlackHole = true; });
        Until(9f, () => Mods.Enemies().Count(e => Alive(e) && Vector3.Distance(e.transform.position, Mods.Player.transform.position) < 22f) >= 9, "enemies near", () => Watch("fighting with effects", 60));
        Step(0.8f, "picture", () => Shot("w07-hits"));
        Step(0.2f, "kill", () => { Combat.BlackHole = false; Watch("killing everybody", 60); Mods.KillAll(); });
        Step(0.28f, "picture", () => Shot("w08-shatter"));
        Step(0.4f, "more", () => { World.Horde(24); Combat.BlackHole = true; Wear("Kills", "Black Hole Kill"); Wear("Skies", "Blood Moon"); });
        Until(7f, () => Mods.Enemies().Count(e => Alive(e) && Vector3.Distance(e.transform.position, Mods.Player.transform.position) < 22f) >= 7, "enemies near", () => Mods.KillAll());
        Step(0.4f, "picture", () => Shot("w09-holes"));
        Step(0.4f, "stop", () => { Combat.BlackHole = false; Mods.NoSpawns = true; });
        foreach (var (sky, kill) in new[] { ("Northern Lights", 0f), ("Sunset", 0f), ("Deep Space", 0f), ("Rainstorm", 0f), ("Candy Sky", 0f), ("Snowfall", 0f) })
        {
            Step(0.1f, "sky", () => { Wear("Skies", sky); turn = 0f; pitch = -8f; Visuals.CameraDistance = 0.9f; });
            Step(1.1f, "picture", () => Shot("w1-" + sky.Replace(" ", "").ToLowerInvariant()));
        }
        // On the screen
        Step(0.2f, "screen", () =>
        {
            Wear("Skies", null); pitch = 14f; Visuals.HideHud = Visuals.FarCamera = false; turn = null; Visuals.List = Visuals.Fps = Visuals.Speedo = true;
            Screens.Crosshair = Screens.Keystrokes = Screens.Watermark = Screens.Frost = Screens.Lines = true; open = Open(); Move.FakeWish = open; Move.SpeedMode = true; Move.SpeedValue = 40f;
            Modules.Find("Kill Aura").Use(); Modules.Find("Fly").Use(); Modules.Find("Fly").Use(); Watch("everything on the screen", 60);
        });
        Step(0.7f, "picture", () => Shot("w20-hud"));
        Step(0.3f, "glow", () => { Move.FakeWish = Vector3.zero; Move.SpeedMode = Mods.KillAura = Screens.Lines = Screens.Frost = false; Mods.NoSpawns = false; World.Horde(30); Screens.EnemyGlow = true; Screens.Bars = true; Screens.Mood = 1; });
        Step(2.5f, "picture", () => Shot("w21-glow"));
        Step(0.2f, "film", () => { Screens.Mood = 4; Screens.EnemyGlow = false; });
        Step(1f, "picture", () => Shot("w22-film"));
        Step(0.2f, "normal", () => { Screens.Mood = 0; Screens.Bars = false; });
        // The menu in the middle of a run
        Step(1f, "open", () => { Watch("opening in a run", 90); Menu.Toggle(); });
        for (int i = 1; i <= 2; i++) { int n = i; Step(i == 1 ? 1.8f : 0.1f, "opened", () => { if (n == 1) { Check("the run waits", MyTime.paused, MyTime.paused); Menu.GoTo("Visuals", "Crowns"); } }); }
        Step(1f, "picture", () => Shot("w23-menu"));
        Step(0.3f, "characters", () => { Menu.GoTo("Characters"); });
        Step(0.5f, "take one", () => Tap("Characters " + Models.All[2].Name));
        Step(0.9f, "picture", () => Shot("w24-character"));
        Step(0.2f, "close", () => { Menu.Mouse = null; Watch("closing in a run", 40); Menu.Toggle(); Wear("Crowns", "Royal Crown"); Wear("Wings", "Ice Wings"); Visuals.HideHud = Visuals.FarCamera = true; Visuals.CameraDistance = 0.8f; turn = 205f; Mods.NoSpawns = true; Mods.KillAll(); });
        Step(1.6f, "picture", () => { Check("the run goes on", !MyTime.paused, MyTime.paused); Shot("w25-ownmodel"); });
        Step(0.3f, "done", () => { });
    }

    /// <summary>The direction with the most room, so a hill does not decide the speed tests.</summary>
    static Vector3 Open()
    {
        var best = Vector3.forward; far = 0f;
        var from = Mods.Player.transform.position + Vector3.up * 1.5f;
        for (int i = 0; i < 24; i++)
        {
            var dir = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
            float d = Physics.Raycast(from, dir, out var hit, 400f, Mods.Player.playerMovement.whatIsGround) ? hit.distance : 400f;
            if (d > far) { far = d; best = dir; }
        }
        return best;
    }

    // ================================================================ whether every mod works

    static void Remember() { spots.Clear(); foreach (var e in Mods.Enemies()) if (Alive(e)) spots[e.id] = e.transform.position; }
    static float Moved()
    {
        var d = Mods.Enemies().Where(e => Alive(e) && spots.ContainsKey(e.id)).Select(e => Vector3.Distance(e.transform.position, spots[e.id])).ToList();
        return d.Count == 0 ? -1f : d.Average();
    }
    static int Owned()
    {
        int n = 0;
        foreach (EWeapon e in Enum.GetValues(typeof(EWeapon))) if (Mods.Inventory.weaponInventory.weapons.ContainsKey(e)) n += Mods.Inventory.weaponInventory.GetWeaponLevel(e);
        foreach (Assets.Scripts._Data.Tomes.ETome e in Enum.GetValues(typeof(Assets.Scripts._Data.Tomes.ETome))) if (Mods.Inventory.tomeInventory.HasTome(e)) n += Mods.Inventory.tomeInventory.GetTomeLevel(e);
        return n;
    }

    void PlanMods()
    {
        StartRun();
        Until(10, Playing, "in run", () => { Check("run started", Mods.InRun, $"run time {MyTime.runTimer:0.0}"); Check("run starts clean", !Ghost.RunCheated, Ghost.RunCheated); Mods.OnlyLegendaries = Mods.AutoPick = true; });
        Step(0, "ghost", () =>
        {
            int before = Ghost.BlockedUploads;
            Leaderboards.UploadScore(1);
            int queue = SteamLeaderboardsManagerNew.uploadQueue == null ? 0 : SteamLeaderboardsManagerNew.uploadQueue.Count;
            Check("score upload blocked", Ghost.BlockedUploads == before + 1 && queue == 0, $"blocked {Ghost.BlockedUploads - before}, queued {queue}");
            before = Ghost.BlockedUploads;
            Steamworks.SteamUserStats.UploadLeaderboardScore(default, Steamworks.ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest, 1, null, 0);
            Check("the last door to Steam is shut too", Ghost.BlockedUploads == before + 1, Ghost.BlockedUploads - before);
        });
        Step(0, "god", () =>
        {
            var h = Mods.Inventory.playerHealth;
            int a = h.GetCombinedHp();
            h.DamagePlayerExternal(5f, 0f, Vector3.zero, false, "", Assets.Scripts.Actors.DcFlags.BypassAll, 0, null);
            int b = h.GetCombinedHp();
            Mods.God = true;
            h.DamagePlayerExternal(5f, 0f, Vector3.zero, false, "", Assets.Scripts.Actors.DcFlags.BypassAll, 0, null);
            Check("god mode", b < a && h.GetCombinedHp() == b, $"off {a} -> {b}, on {b} -> {h.GetCombinedHp()}");
        });
        Step(0, "stats", () =>
        {
            damage = PlayerStats.GetStat(EStat.DamageMultiplier);
            speed = PlayerStats.GetStat(EStat.MoveSpeedMultiplier);
            Mods.SetBoost(EStat.DamageMultiplier, 5f);
            Mods.SetBoost(EStat.MoveSpeedMultiplier, 3f);
            float d = PlayerStats.GetStat(EStat.DamageMultiplier), s = PlayerStats.GetStat(EStat.MoveSpeedMultiplier);
            Check("damage x5", MathF.Abs(d - damage * 5f) < 0.01f, $"{damage} -> {d}");
            Check("speed x3", MathF.Abs(s - speed * 3f) < 0.01f, $"{speed} -> {s}");
            Mods.SetBoost(EStat.DamageMultiplier, 1f);
            Mods.SetBoost(EStat.MoveSpeedMultiplier, 1f);
            Check("stats go back", MathF.Abs(PlayerStats.GetStat(EStat.DamageMultiplier) - damage) < 0.01f, PlayerStats.GetStat(EStat.DamageMultiplier));
        });
        Step(0, "chests", () =>
        {
            var chest = FindObjectsOfType<Assets.Scripts.Inventory__Items__Pickups.Chests.InteractableChest>().First(c => c.GetPrice() > 0);
            bool before = chest.CanAfford();
            Mods.FreeChests = true;
            Check("free chests", !before && chest.CanAfford(), $"with {Mods.Inventory.goldInt} gold: could buy {before} -> {chest.CanAfford()}, price now {chest.GetPrice()}");
            gold = Mods.Inventory.goldInt;
            Mods.AddGold(10000);
        });
        Step(1, "gold", () => Check("gold +10,000", Mods.Inventory.goldInt >= gold + 9000, $"{gold} -> {Mods.Inventory.goldInt}"));
        Until(8, () => Mods.Enemies().Count(e => Alive(e) && !e.IsTeleporting()) >= 3, "walk", Remember);
        Step(1, "walked", () => { damage = Moved(); Mods.FreezeEnemies = true; });
        Step(0.5f, "frozen", Remember);
        Step(1, "freeze", () =>
        {
            float m = Moved();
            Check("enemies stop when frozen", damage > 0.5f && m >= 0f && m < damage * 0.1f, $"moved {damage:0.00} m normally, {m:0.00} m frozen, paused {MyTime.paused}");
            Mods.FreezeEnemies = false;
        });
        Step(0.5f, "thawed", Remember);
        Step(1, "thaw", () =>
        {
            Check("enemies walk again after", Moved() > 0.5f, $"{Moved():0.00} m, paused {MyTime.paused}");
            Mods.GameSpeed = 3f; Mods.SpeedOn = true;
            clock = MyTime.runTimer; realClock = Time.unscaledTime;
        });
        Step(1.5f, "speed", () =>
        {
            float rate = (MyTime.runTimer - clock) / (Time.unscaledTime - realClock);
            Check("game speed x3", rate > 2.5f && rate < 3.5f, $"run clock ran x{rate:0.00}, paused {MyTime.paused}");
            Mods.SpeedOn = false;
        });
        Step(0.3f, "speed back", () =>
        {
            Check("game speed back to x1", Time.timeScale == 1f, Time.timeScale);
            level = Mods.Inventory.GetCharacterLevel(); upgrades = Owned();
            Mods.AddLevels(3);
        });
        Step(0.7f, "auto pick", () => Check("auto pick upgrades", Mods.Inventory.GetCharacterLevel() >= level + 3 && Owned() > upgrades && !MyTime.paused, $"level {level} -> {Mods.Inventory.GetCharacterLevel()}, upgrade levels {upgrades} -> {Owned()}, window open {MyTime.paused}"));
        Step(0, "boss", () =>
        {
            var some = Mods.Enemies().First(Alive);
            boss = EnemyManager.Instance.SpawnBoss(some.enemyData.enemyName, 0, Assets.Scripts.Actors.Enemies.EEnemyFlag.Boss, Mods.Player.transform.position + Vector3.forward * 12f, 1f);
            bossId = boss.id; boss.maxHp = boss.hp = 1e7f;      // so only the aura can do it, not the weapons
        });
        Step(1.5f, "aura on", () => { enemiesBefore = Mods.Enemies().Length; Mods.AuraBosses = false; Mods.KillAura = true; Mods.AuraRadius = 60f; Wear("Kills", "Firework"); });
        Step(1.4f, "aura", () =>
        {
            var pos = Mods.Player.transform.position;
            int inside = Mods.Enemies().Count(e => Alive(e) && !e.IsBoss() && e.CanTakeDamage() && Vector3.Distance(e.transform.position, pos) < 55f);
            Check("kill aura clears the area", enemiesBefore > 1 && inside == 0, $"{enemiesBefore} alive before, {inside} left inside");
            Check("aura spares bosses when told to", Alive(boss), Alive(boss));
            Mods.AuraBosses = true;
        });
        Step(0.4f, "aura boss", () =>
        {
            bool gone = boss.id != bossId || !Alive(boss);   // the game reuses dead enemies under a new id
            Check("aura kills bosses", gone, gone);
            Mods.KillAura = false; Wear("Kills", null);
        });
        Step(0, "items", () =>
        {
            int total = DataManager.Instance.unsortedItems.ToArray().Count(i => i.rarity == EItemRarity.Legendary && i.inItemPool);
            Mods.GiveAllLegendaries();
            Check("give every legendary", Mods.Inventory.itemInventory.GetUniqueItemsInRarity(EItemRarity.Legendary) >= total, $"{Mods.Inventory.itemInventory.GetUniqueItemsInRarity(EItemRarity.Legendary)} of {total}");
        });
        Step(0.5f, "open menu", () => { Menu.SetOpen(true); Check("menu opens", Menu.IsOpen && MyTime.paused, $"{Modules.Count} modules, game paused {MyTime.paused}"); });
        Step(0.5f, "close", () => { Menu.SetOpen(false); Check("menu closes and game goes on", !Menu.IsOpen && !MyTime.paused, $"paused {MyTime.paused}"); });
        MoveAndLooks();
        Rarities();
        Step(0, "restart", () =>
        {
            Check("cheated run is marked", Ghost.RunCheated, Ghost.RunCheated);
            Mods.God = Mods.FreeChests = Mods.OnlyLegendaries = Mods.AutoPick = false;
            MapController.RestartRun();
        });
        Until(10, () => !Ghost.RunCheated && Playing(), "new run", () => Check("new run counts as clean again", Mods.InRun && !Ghost.RunCheated && Ghost.SessionCheated, $"run cheated {Ghost.RunCheated}, run time {MyTime.runTimer:0.0}"));
        Fresh();
    }

    void MoveAndLooks()
    {
        Step(0.3f, "count", () => { Mods.God = true; Mods.NoSpawns = true; Mods.KillAll(); errors = Runner.Errors; });
        Step(1.5f, "launch", () => { height = Mods.Player.transform.position.y; Move.Launch(); });
        Step(0.7f, "launched", () => Check("launch me", Mods.Player.transform.position.y > height + 15f, $"{Mods.Player.transform.position.y - height:0.0} m up"));
        Step(0f, "spot", () => { Move.SaveSpot(); blinkFrom = Mods.Player.transform.position; Move.Blink(); });
        Step(0.15f, "blinked", () => { var a = blinkFrom - Mods.Player.transform.position; a.y = 0f; Check("blink", a.magnitude > 1f && a.magnitude < 20f, $"{a.magnitude:0.0} m"); Move.LoadSpot(); });
        Step(0.2f, "back", () => { var a = blinkFrom - Mods.Player.transform.position; a.y = 0f; Check("go back to spot", a.magnitude < 2f, $"{a.magnitude:0.0} m away"); });
        Step(0.3f, "go chest", () => { bool ok = Modules.Find("Go to Chest").Press(); Check("go to chest", ok, ok); });
        Step(1f, "chest reached", () =>
        {
            var chest = Loot.Nearest<Assets.Scripts.Inventory__Items__Pickups.Chests.InteractableChest>(_ => true);
            float d = Vector3.Distance(chest.transform.position, Mods.Player.transform.position);
            Check("stands at the chest", d < 6f, $"{d:0.0} m");
        });
        Step(0.1f, "model", () => { Models.Me = 0; Wear("Crowns", "Royal Crown"); });
        for (int i = 0; i < 7; i++) { int n = i; Step(0.1f, "model", () => Models.Me = n); Step(0.25f, "hidden", () => { if (Mods.Player.playerRenderer.renderer.enabled) Check($"character {n} hides the old one", false, "still visible"); }); }
        Step(0.1f, "model off", () => { Models.Me = -1; Wear("Crowns", null); Mods.NoSpawns = false; });
        Step(0.3f, "own look", () => Check("own look comes back", Mods.Player.playerRenderer.renderer.enabled, true));
        Step(0.3f, "all on", () =>
        {
            Models.Crowd = Models.Me = -1;
            Check("no errors so far", Runner.Errors == errors, Runner.Errors - errors);
            errors = Runner.Errors; many = 0;
            foreach (var m in Modules.All) if (m.On != null && !m.Quiet && !m.On() && m.Page != "Characters" && m.Page != "Saves") { m.Set(true); many++; }
            Watch("every switch on at once", 60);
        });
        Step(2.2f, "all off", () =>
        {
            Check("every switch on at once", Runner.Errors == errors, $"{many} switched on, {Runner.Errors - errors} errors");
            foreach (var m in Modules.All) if (m.On != null && !m.Quiet && m.On()) m.Set(false);
            Mods.God = true;
        });
        Step(1f, "normal again", () =>
        {
            var stuck = Modules.All.Where(m => m.On != null && !m.Quiet && m.On() && m.Name != "God Mode").Select(m => m.Name).ToList();
            Check("all switches go off", stuck.Count == 0 && MathF.Abs(PlayerStats.GetStat(EStat.EnemySizeMultiplier) - 1f) < 0.001f, $"left on: {string.Join(",", stuck)}, enemy size {PlayerStats.GetStat(EStat.EnemySizeMultiplier)}, clock x{Time.timeScale}");
            Shot("m1-normal");
        });
        Step(0.3f, "buttons", () =>
        {
            errors = 0;
            var no = new List<string>();
            foreach (var m in Modules.All)
            {
                if (m.Press == null || m.Page is "Items" or "Spawn" || m.Name is "Give Up" or "Next Stage" or "Open a Chest" or "Ten Levels" or "Level Up" or "XP Burst" or "One of Everything") continue;
                try { if (!m.Press()) no.Add(m.Name); } catch (Exception e) { errors++; Log($"  {m.Name} threw {e.Message}"); }
            }
            Check("buttons work", errors == 0 && no.Count == 0, $"{errors} threw, said no: {string.Join(",", no)}");
        });
        Step(0.5f, "reset", () =>
        {
            foreach (var m in Modules.All) if (m.On != null && !m.Quiet && m.Page == "Mods") m.Set(true);
            Move.SpeedValue = 120f; Mods.AuraRadius = 200f;
            Modules.ResetMods();
            var left = Modules.All.Where(m => m.Page == "Mods" && m.On != null && m.On() != m.Start).Select(m => m.Name).ToList();
            Check("reset turns every mod off", left.Count == 0 && Move.SpeedValue == 45f && Mods.AuraRadius == 60f, $"left {string.Join(",", left)}");
            Mods.God = true;
        });
    }

    void Rarities()
    {
        Step(0, "legendary upgrades", () =>
        {
            Mods.OnlyLegendaries = true;
            var got = new HashSet<ERarity>();
            for (int i = 0; i < 60; i++) got.Add(Rarity.GetUpgradeOfferRarity(0f));
            Check("only legendary upgrades", got.Count == 1 && got.Contains(ERarity.Legendary), string.Join(",", got));
        });
        Step(0, "legendary items", () =>
        {
            var got = new HashSet<EItemRarity>();
            for (int i = 0; i < 60; i++) got.Add(ItemUtility.GetRandomItem(0f).rarity);
            Check("only legendary items", got.Count == 1 && got.Contains(EItemRarity.Legendary), string.Join(",", got));
        });
        Step(0, "legendary chests", () =>
        {
            var got = new HashSet<EItemRarity>();
            for (int i = 0; i < 60; i++) got.Add(ItemUtility.GetRandomChestItem(0, 0f).rarity);
            Check("only legendary chests", got.Count == 1 && got.Contains(EItemRarity.Legendary), string.Join(",", got));
        });
    }

    void Fresh()
    {
        var move = (Func<PlayerMovement>)(() => Mods.Player.playerMovement);
        Step(0.2f, "speed mode", () =>
        {
            Mods.God = Mods.NoSpawns = true;
            light0 = RenderSettings.ambientLight; fog0 = RenderSettings.fog; mode0 = RenderSettings.ambientMode;
            open = Open(); peak = 0f; Move.FakeWish = open; Move.SpeedMode = true; Move.SpeedValue = 45f;
        });
        Step(0.8f, "speed measured", () => { Check("speed mode holds its speed", peak > 42f && peak < 50f, $"{peak:0.0} m/s at best, set to 45, {far:0} m of room"); Move.FakeWish = Vector3.zero; });
        Step(0.4f, "stopped", () => { Check("speed mode stops on the spot", move().GetSpeedHorizontal() < 3f, $"{move().GetSpeedHorizontal():0.0} m/s"); Move.SpeedMode = false; });
        Step(0.3f, "let it fall", () => { });
        Until(8f, () => move().grounded, "on the ground", () => { });
        Step(0.2f, "bhop on", () => { Move.Hops = 0; open = Open(); peak = 0f; Move.FakeWish = open; Move.FakeJump = true; Move.Bhop = true; });
        Step(3f, "bhop", () =>
        {
            Check("bhop gets faster", peak > 40f, $"0 -> {peak:0.0} m/s within 3 s, {Move.Hops} hops, {far:0} m of room");
            Move.Bhop = Move.FakeJump = false; Move.FakeWish = Vector3.zero;
            Mods.NoSpawns = false; deaths = Assets.Scripts.Actors.Enemies.Enemy.deaths;
            World.Horde(40); Models.Me = 4; Models.Crowd = 2;
        });
        Step(1.5f, "horde", () =>
        {
            int alive = Mods.Enemies().Count(Alive), dead = Assets.Scripts.Actors.Enemies.Enemy.deaths - deaths;
            Check("horde spawns", alive + dead >= 35, $"{alive} alive, {dead} already dead");
            Combat.BlackHole = true; Combat.HoleRange = 100f;
        });
        Until(5f, () => Mods.Enemies().Count(e => Alive(e) && Vector3.Distance(e.transform.position, Mods.Player.transform.position) < 20f) >= 10, "army near", () =>
        {
            Check("army wears the costume", Mods.Enemies().Any(e => Alive(e) && !e.renderer.enabled), Mods.Enemies().Count(e => Alive(e) && !e.renderer.enabled));
            Shot("m2-army");
        });
        Step(0.3f, "bright", () => { Combat.BlackHole = false; Models.Crowd = Models.Me = -1; Visuals.NoFog = Visuals.FullBright = Troll.Disco = Visuals.ChestBeams = true; Wear("Skies", "Sunset"); });
        Step(1.2f, "beams", () => Check("enemies look normal again", Mods.Enemies().Where(Alive).All(e => e.renderer.enabled), true));
        Step(0.2f, "dark", () => { Visuals.NoFog = Visuals.FullBright = Troll.Disco = Visuals.ChestBeams = false; Wear("Skies", null); });
        Step(0.4f, "light back", () =>
        {
            Check("light and fog go back", RenderSettings.ambientLight == light0 && RenderSettings.fog == fog0 && RenderSettings.ambientMode == mode0, $"{mode0} {light0} fog {fog0} -> {RenderSettings.ambientMode} {RenderSettings.ambientLight} fog {RenderSettings.fog}");
            Shot("m3-end");
        });
        Step(0.3f, "done", () => Log($"  blocked uploads {Ghost.BlockedUploads}"));
    }
}
#endif
