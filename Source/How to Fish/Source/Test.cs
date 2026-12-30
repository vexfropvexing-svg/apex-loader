// Only in test builds: plays by itself, muted, with its own save folder, and writes down what happened
#if TEST
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ApexFish;

class Test : MonoBehaviour
{
    static readonly string dir = Environment.GetEnvironmentVariable("APEX_OUT") ?? Path.Combine(Path.GetTempPath(), "apexfish");
    static readonly string part = Environment.GetEnvironmentVariable("APEX_PART") ?? "look";
    static void Say(string t) { File.AppendAllText(Path.Combine(dir, "log_" + part + ".txt"), t + "\n"); }
    static void Check(string what, bool ok, string more = "") => Say((ok ? "PASS " : "FAIL ") + what + (more == "" ? "" : " (" + more + ")"));

    [HarmonyPatch(typeof(SaveSystem), nameof(SaveSystem.Init))]
    static class OwnSaves { static bool Prefix() { var f = Path.Combine(dir, "Saves_" + part, "Saves", "0"); Directory.CreateDirectory(f); SaveSystem._saveFolder = f; SaveSystem._fullLocalSavePath = Path.Combine(f, "local.txt"); SaveSystem._localBackupPath = SaveSystem._fullLocalSavePath + ".backup"; SaveSystem._localTempPath = SaveSystem._fullLocalSavePath + ".tmp"; return false; } }

    void Awake()
    {
        Directory.CreateDirectory(dir); new Harmony("apextest").CreateClassProcessor(typeof(OwnSaves)).Patch(); AudioListener.volume = 0f; Application.runInBackground = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) Say("game error: " + m.Split('\n')[0] + " @ " + (s ?? "").Split('\n')[0]); };
        StartCoroutine(Run());
    }
    void LateUpdate() => AudioListener.volume = 0f;
    static WaitForSecondsRealtime Wait(float s) => new(s);
    static IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Destroy(t); }
    static Row R(string n) => Mods.Rows.First(r => r.Name == n);

    IEnumerator Run()
    {
        Say("started, rows " + Mods.Rows.Count + ", different names " + Mods.Rows.Select(r => r.Name).Distinct().Count()); yield return Wait(4f);
        Check("test saves are used", (SaveSystem._saveFolder ?? "").StartsWith(dir)); if (!(SaveSystem._saveFolder ?? "").StartsWith(dir)) { Application.Quit(); yield break; }
        SaveManager.OnServerLoaded(); SaveManager.CreateServer("Test", false, false, (Difficulty)1); ConnectionManager.Instance.CreateOfflineLobby();
        float end = Time.unscaledTime + 40f; while (!Game.Ready && Time.unscaledTime < end) yield return null; Check("world loaded", Game.Ready); if (!Game.Ready) { yield return Shot("noworld"); Application.Quit(); yield break; }
        yield return Wait(4f); Say("things " + Spawner.All.Count + ", islands " + OnlineIslandManager.CurIsland + ", room " + Game.Here);
        IEnumerator todo = part.StartsWith("fish") ? Fishing() : part == "mods" ? Try() : part == "world" ? Places() : Look();
        while (true) { object now; try { if (!todo.MoveNext()) break; now = todo.Current; } catch (Exception e) { Say("FAIL stopped: " + e); break; } yield return now; }
        Say("END"); Application.Quit();
    }

    IEnumerator Look()
    {
        Menu.Toggle(true); yield return Wait(1f);
        Menu.Go(Page.Spawn); yield return Wait(6f); var pics = Spawner.All.Where(t => t.Picture != null).ToList(); if (pics.Count > 0) { var im = (Texture2D)pics[0].Picture; var px = im.GetPixels(); Say("picture of " + pics[0].Name + ": see-through " + px.Count(c => c.a < 0.1f) * 100 / px.Length + "%, colored " + px.Count(c => c.a > 0.5f && c.maxColorComponent > 0.05f) * 100 / px.Length + "%"); } Say("pictures " + pics.Count);
        foreach (Page p in Enum.GetValues(typeof(Page))) { Menu.Go(p); yield return Wait(p == Page.Spawn ? 3.5f : 0.6f); yield return Shot("menu_" + p); }
        Menu.Toggle(false); yield return Wait(0.5f); Check("menu closed", !Menu.Open && !Game.Me.BlockInputs);
        yield return Shot("look_plain"); var st = Time.realtimeSinceStartup; int f = Time.frameCount; yield return Wait(2f); Say("frames per second closed " + ((Time.frameCount - f) / (Time.realtimeSinceStartup - st)).ToString("0"));
        Menu.Toggle(true); Menu.Go(Page.Player); yield return Wait(1f); st = Time.realtimeSinceStartup; f = Time.frameCount; yield return Wait(2f); Say("frames per second open " + ((Time.frameCount - f) / (Time.realtimeSinceStartup - st)).ToString("0")); Menu.Toggle(false);
        Mods.Weather.Index = 1; Mods.Filter.Index = 1; Mods.Ring.Index = 1; Mods.SeeCreatures.On = Mods.SeeItems.On = Mods.SeeBoat.On = true; Mods.ListOn.On = true; Mods.Cross.Index = 3; yield return Wait(3f); yield return Shot("look_frost");
        Mods.Weather.Index = 2; Mods.Filter.Index = 6; Mods.Sky.Index = 2; Mods.Bloom.Value = 2f; Mods.Trail.Index = 3; yield return Wait(3f); yield return Shot("look_vapor");
        for (int i = 0; i < 8; i++) { Mods.Filter.Index = i; Mods.Weather.Index = i % 7; Mods.Sky.Index = i % 4; Mods.Trail.Index = i % 6; Mods.Ring.Index = i % 5; yield return Wait(0.4f); }
        R("Turn everything off").Press(); yield return Wait(1f); yield return Shot("look_back");
    }

    IEnumerator Try()
    {
        var me = Game.Me; var life = me.Vitals; int m = MoneyManager.Money; R("Get $10,000").Press(); yield return Wait(0.3f); Check("money", MoneyManager.Money == m + 10000, m + " to " + MoneyManager.Money); int e0 = MoneyManager.Euro; R("Get 1,000 euro").Press(); yield return Wait(0.2f); Check("euro", MoneyManager.Euro == e0 + 1000);
        Mods.Free.On = true; m = MoneyManager.Money; MoneyManager.RemoveMoney(500, me, Currency.Dollar); Check("everything free", MoneyManager.Money == m && MoneyManager.CanAfford(99999999, Currency.Dollar)); Mods.Free.On = false;
        life.TakeDamage(30, Vector3.zero, Vector3.zero, true); yield return Wait(0.4f); int h = life.Health; Check("damage works without god mode", h < 100, h + ""); Mods.God.On = true; yield return Wait(0.2f); life.TakeDamage(50, Vector3.zero, Vector3.zero, true); yield return Wait(0.3f); Check("god mode", life.Health >= h, life.Health + ""); R("Heal").Press(); yield return Wait(0.3f); Check("heal", life.Health == 100, life.Health + "");
        float w = me.Movement._walkSpeed; Mods.Speed.Value = 4f; yield return Wait(0.2f); Check("walk speed", Mathf.Approximately(me.Movement._walkSpeed, w * 4)); Mods.Speed.Value = 1f; yield return Wait(0.2f); Check("walk speed back", Mathf.Approximately(me.Movement._walkSpeed, w));
        var p = Game.Here; Mods.Fly.On = true; yield return Wait(1f); Check("flying holds you", Mathf.Abs(Game.Here.y - p.y) < 1.5f); Mods.Fly.On = false; var to = p + new Vector3(0, 6, 0); R("Remember this spot").Press(); me.LocalTeleport(to, 0, true); yield return Wait(0.3f); Check("teleport", Game.Here.y > p.y + 1.5f, (Game.Here.y - p.y).ToString("0.0")); R("Back to the spot").Press(); yield return Wait(1f); Check("back to the spot", (Game.Here - p).magnitude < 3f);
        // Fish
        Mods.Count.Value = 3; Mods.Dead.On = true; var fish = Spawner.All.First(t => t.Kind == 1 && t.Prefab.GetComponent<Fish>() != null); int n0 = Game.Items.Count(); Spawner.Make(fish); yield return Wait(1.5f); Check("spawned 3 dead " + fish.Name, Game.Items.Count() >= n0 + 3, n0 + " to " + Game.Items.Count());
        R("Cook all fish").Press(); Mods.Price.Value = 10; m = MoneyManager.Money; R("Sell all fish").Press(); yield return Wait(0.5f); Check("sell all", MoneyManager.Money > m, (MoneyManager.Money - m) + " earned"); Mods.Price.Value = 1; Mods.Dead.On = false; Mods.Count.Value = 1;
        Mods.Shiny.On = true; Spawner.Make(fish); yield return Wait(0.8f); Check("shiny", Game.Living().Any(c => c.IsDrip)); Mods.Shiny.On = false; Check("alive", Game.Living().Any()); R("Kill everything").Press(); yield return Wait(1f); Check("kill everything", !Game.Living().Any(c => (int)c.BossType == 0), Game.Living().Count() + " left");
        Mods.Aura.On = true; Spawner.Make(fish); yield return Wait(1.5f); Check("kill aura", !Game.Living().Any(c => (c.transform.position - Game.Here).magnitude < 12f)); Mods.Aura.On = false;
        // Rod
        Item held = me.Holding.HeldItem; Say("holding " + (held == null ? "nothing" : held.GetName())); foreach (var i in Game.Items.ToList()) if (i != null && i.FishingRod != null) { Say("rod found, holder " + (i.Holder == me)); }
        var rodThing = Spawner.All.FirstOrDefault(t => t.Prefab.GetComponent<FishingRod>() != null); if (rodThing != null && (held == null || held.FishingRod == null)) { var rod = Spawner.Put(rodThing.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); rod.PickUp(me, true, true); yield return Wait(1.2f); held = me.Holding.HeldItem; }
        Check("holding a rod", held != null && held.FishingRod != null); if (held != null && held.FishingRod != null)
        {
            var pick = Spawner.Fish.FindIndex(s => s == fish.Name); Mods.Catch.Index = pick; Mods.Bite.On = true; Mods.Knock.On = true; Mods.Weight.Value = 5; Mods.Lucky.Value = 100; yield return Wait(0.3f); var b = held.FishingRod.Bait; CreatureManager.Instance.FindFishForBait(b); if (b.ServerItemOnBait == null) CreatureManager.Instance.HookItem(CreatureManager.Instance.GetRandomItem(b.transform.position, b.Info.ItemWeights).ItemToSpawn, b); yield return Wait(1f);
            var got = b.ServerItemOnBait; Check("always catch " + fish.Name, got != null && got.GetName() == fish.Name, got == null ? "nothing" : got.GetName()); if (got != null) { Check("catch is dead", got.Creature.IsDead); Check("catch is shiny", got.Creature.IsDrip); Check("heavier", got.RandomizedWeight > 2f, got.RandomizedWeight.ToString("0.0")); } Mods.Bite.On = Mods.Knock.On = false; Mods.Catch.Index = 0; Mods.Weight.Value = 1; Mods.Lucky.Value = 0;
        }
        // Gun
        var gunThing = Spawner.All.FirstOrDefault(t => t.Prefab.GetComponent<Weapon>() != null && !t.Prefab.GetComponent<Weapon>()._usesArrows); if (gunThing != null)
        {
            var g = Spawner.Put(gunThing.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); g.PickUp(me, true, true); yield return Wait(1.5f); var gun = me.Holding.HeldItem?.Weapon; Check("holding " + gunThing.Name, gun != null);
            if (gun != null) { Mods.Ammo.On = Mods.Magic.On = Mods.OneHit.On = Mods.Beams.On = Mods.Bursts.On = true; Mods.Fire.Value = 5; Spawner.Make(fish); yield return Wait(0.7f); int alive = Game.Living().Count(); var c = Game.Living().First(); { var q = Quaternion.LookRotation(c.transform.position - Game.Cam.transform.position).eulerAngles; if (q.x > 180) q.x -= 360; me.Camera._rot = q; } yield return Wait(0.3f); int full = gun.Attachments.AmmoPerMag; { int was = gun.Ammo; bool cd = gun.HasCooldown(), rl = gun._isReloading; gun.Shoot(); var cc = Game.Cam.transform; Say("shot: ammo " + was + " to " + gun.Ammo + ", waiting " + cd + ", reloading " + rl + ", holder me " + (gun.Holder == me) + ", angle " + Vector3.Angle(cc.forward, c.transform.position - cc.position) + ", far " + (c.transform.position - cc.position).magnitude + ", " + c.GetName() + " hp " + c.Hp); } yield return Wait(0.6f); Check("magic bullet kills", Game.Living().Count() < alive, alive + " to " + Game.Living().Count()); Check("endless ammo", gun.Ammo == full, gun.Ammo + " of " + full); yield return Shot("look_gun"); Mods.Ammo.On = Mods.Magic.On = Mods.OneHit.On = false; Mods.Fire.Value = 1; }
        }
        n0 = Game.Items.Count(); Mods.Blast(Game.Here + new Vector3(12, 1, 0)); yield return Wait(1f); Say("things after explosion " + n0 + " to " + Game.Items.Count());
        foreach (var n in new[] { "Unlock the boat", "Unlock the radar", "Best motor", "Next boat skin", "Bring the boat here", "Boat jump", "Go to the boat", "All pockets", "Best wishbone", "20 of every bait", "All weapon and boat skins", "All outfits", "Fill the journal", "Unlock the grill", "Unlock all islands", "Kill the boss", "Bring all fish to me", "Remove loose creatures", "Back to the island", "Back up my worlds", "Teleport where you look" }) { Say("- " + n); R(n).Press(); yield return Wait(0.5f); }
        Check("boat unlocked", BoatManager.Boat.BoatUnlocked && BoatManager.Boat.MotorIndex == BoatManager.Boat._motors.Count - 1); Check("pockets", me.Inventory.ExtraSlots == me.Inventory._extraSlotCosts.Length, me.Inventory.ExtraSlots + ""); Check("backup", Directory.Exists(Path.Combine(dir, "Saves_" + part, "Apex backups")));
        Mods.Gravity.Value = 0.2f; Mods.Time_.Value = 2f; yield return Wait(0.3f); Check("gravity and speed", Physics.gravity.y > -3f && Time.timeScale == 2f); Mods.Gravity.Value = 1f; Mods.Time_.Value = 1f; yield return Wait(0.3f); Check("gravity and speed back", Physics.gravity.y < -5f && Time.timeScale == 1f, Physics.gravity.y + "");
        // Every thing once
        int fail = 0; var log = 0; Mods.God.On = true; foreach (var t in Spawner.All.Where(t => t.Kind != 2)) { try { var made = Spawner.Put(t.Prefab, Game.Here + new Vector3(UnityEngine.Random.Range(-6, 6), 5, 14), false, true); log++; } catch (Exception e) { fail++; Say("cannot spawn " + t.Name + ": " + e.Message); } yield return null; if (log % 15 == 0) { yield return Wait(0.2f); foreach (var i in Game.Items.ToList()) if (i != null && !i.HasPlayerHolder && !i.IsInInventory) i.DespawnItemOnServer(); } } Check("every thing spawns", fail == 0, log + " made");
    }

    static int Fishes() => Game.Items.Count(i => i.Creature != null && !i.IsDestroying && i.GetName() != "Clam" && i.GetName() != "Seagull");
    static void Clear() { foreach (var i in Game.Items.ToList()) if (i != null && i.Creature != null) i.DespawnItemOnServer(); }
    static string Kinds() => string.Join(", ", Game.Items.Where(i => i != null && i.Creature != null && !i.IsDestroying).GroupBy(i => i.GetName() + (i.Creature.IsDead ? " dead" : "") + (i.AttachedRod != null ? " HOOK" : "")).Select(g => g.Count() + " " + g.Key + " at " + (g.First().transform.position - Game.Here).ToString("0")));
    IEnumerator Fishing()
    {
        var me = Game.Me; Mods.God.On = Mods.Fed.On = true; Say("at the start: " + Kinds()); if (part == "fishb") { var rt = Spawner.All.First(t => t.Name == "Fishing Rod"); var rr = Spawner.Put(rt.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); rr.PickUp(me, true, true); yield return Wait(1.6f); Mods.Bite.On = true; Say("rod in hand " + (me.Holding.HeldItem == rr)); } else Say("water " + WaterManager._waterLevel + ", bait level " + CreatureManager.Instance._minBaitLevel);
        foreach (var t in Spawner.All.Where(t => part == "fish" && t.Prefab.GetComponent<FishingRod>() != null).ToList())
        {
            foreach (var i in Game.Items.ToList()) if (i != null && i.FishingRod != null) i.DespawnItemOnServer(); yield return Wait(0.6f);
            var rod = Spawner.Put(t.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); rod.PickUp(me, true, true); yield return Wait(1.6f); var held = me.Holding.HeldItem; Check("holding " + t.Name, held == rod); if (held != rod) continue; Say("line " + rod.FishingRod._maxLineLength + ", bait " + rod.FishingRod.Bait.Info.name);
            // One bite, one fish, with nothing else on
            Mods.Bite.On = true; Mods.AutoFish.On = true; int c0 = Angler.Catches; float end = Time.time + 25f; while (Angler.Catches < c0 + 2 && Time.time < end) { if (rod.FishingRod.Bait.ItemOnBait != null && Fishes() < 2) { yield return Shot("fish_" + t.Name.Replace(" ", "")); } yield return null; } Check("auto fish with " + t.Name, Angler.Catches >= c0 + 2, (Angler.Catches - c0) + " catches"); yield return Wait(1f); Mods.AutoFish.On = false; Say("creatures " + Kinds()); Clear(); yield return Wait(0.5f);
        }
        var r = me.Holding.HeldItem?.FishingRod; if (r == null) yield break; int a; float stop; if (part == "fish") { Clear(); yield return Wait(0.5f);
        // Kill aura and a fish on the hook: how many fish come out of one hook in 8 seconds?
        Mods.Bite.On = true; Mods.Aura.On = true; Mods.AuraFar.Value = 60; Mods.AutoFish.On = true; stop = Time.time + 12f; while (r.Bait.ItemOnBait == null && Time.time < stop) yield return null; Mods.AutoFish.On = false; int most = 0; stop = Time.time + 8f; while (Time.time < stop) { most = Mathf.Max(most, Fishes()); yield return null; } Check("kill aura leaves one fish on the hook", most == 1 && r.Bait.ItemOnBait != null, "most " + most); Check("hooked fish is alive", r.Bait.ItemOnBait != null && !r.Bait.ItemOnBait.Creature.IsDead);
        // The old way, to see what went wrong
        Mods.Aura.On = false; most = 0; stop = Time.time + 8f; while (Time.time < stop) { foreach (var c in Game.Living().ToList()) Game.Kill(c); most = Mathf.Max(most, Fishes()); yield return Wait(0.25f); } Say(Kinds()); Say("old kill aura: most " + most + ", still on hook " + (r.Bait.ItemOnBait != null)); Clear(); yield return Wait(1f);
        // The whole way: aura plus auto fish gives one fish for each catch
        Mods.Aura.On = true; a = Angler.Catches; Mods.AutoFish.On = true; stop = Time.time + 40f; while (Angler.Catches < a + 3 && Time.time < stop) yield return null; Mods.AutoFish.On = false; yield return Wait(1.5f); int got = Fishes(); Say(Kinds()); Check("aura and auto fish: one fish for each catch", got <= Angler.Catches - a + (r.Bait.ItemOnBait != null ? 1 : 0) && Angler.Catches >= a + 3, got + " fish, " + (Angler.Catches - a) + " catches"); Clear(); yield return Wait(0.5f); Mods.Aura.On = false; yield break; }
        Say("now six at once"); Mods.Many.Value = 6; a = Angler.Catches; int f0 = Angler.Fish; Mods.AutoFish.On = true; stop = Time.time + 25f; while (Angler.Catches < a + 2 && Time.time < stop) yield return null; Mods.AutoFish.On = false; yield return Wait(1.5f); Check("6 fish with every catch", Angler.Fish - f0 == 12, (Angler.Fish - f0) + " fish, " + (Angler.Catches - a) + " catches"); Say("lying there " + Fishes() + ", dead " + Game.Items.Count(i => i != null && i.Creature != null && i.Creature.IsDead));
        Mods.FishLines.On = Mods.IslandLines.On = true; yield return Wait(0.8f); yield return Shot("fish_tracers"); me.Camera._rot = new Vector3(5, me.Camera._rot.y + 180, 0); yield return Wait(0.6f); yield return Shot("fish_tracers2");
        foreach (int k in new[] { 2, 3 }) { Mods.After.Index = k; int m = MoneyManager.Money; a = Angler.Catches; Mods.AutoFish.On = true; stop = Time.time + 25f; while (Angler.Catches < a + 1 && Time.time < stop) yield return null; Mods.AutoFish.On = false; yield return Wait(1.5f); Check("auto fish: " + Mods.After.Text, MoneyManager.Money > m, (MoneyManager.Money - m) + " earned"); }
        Mods.Many.Value = 1; Mods.After.Index = 0; Clear(); yield return Wait(0.5f); int n0 = Game.Items.Count(); R("Get a fishing rod").Press(); yield return Wait(0.5f); Check("get a rod", Game.Items.Count() == n0 + 1); R("Pull it in now").Press(); yield return Wait(0.5f);
        CreatureManager.Instance.HookItem(CreatureManager.Instance.GetRandomItem(r.Bait.transform.position, r.Bait.Info.ItemWeights).ItemToSpawn, r.Bait); yield return Wait(0.5f); int one = Fishes(); CreatureManager.Instance.HookItem(CreatureManager.Instance.GetRandomItem(r.Bait.transform.position, r.Bait.Info.ItemWeights).ItemToSpawn, r.Bait); yield return Wait(0.5f); Check("one hook holds one fish", one >= 1 && Fishes() == one, one + " to " + Fishes()); R("Pull it in now").Press(); yield return Wait(0.6f); Check("pull it in now", r.Bait.ItemOnBait == null);
        Menu.Toggle(true); Menu.Go(Page.Fishing); yield return Wait(0.8f); yield return Shot("menu_Fishing"); Menu.Toggle(false);
    }

    IEnumerator Places()
    {
        Mods.God.On = true; foreach (var n in (Environment.GetEnvironmentVariable("APEX_PLACES") ?? "Island 2,Island 3,Island 4,Island 5,Island 1,Small island,Test island").Split(new[] { (char)44 })) { byte was = OnlineIslandManager.CurIsland; R(n).Press(); yield return Wait(6f); Say(n + ": was " + was + ", is " + OnlineIslandManager.CurIsland + ", you at " + Game.Here + (Game.Ready ? "" : " NOT READY")); yield return Shot("place_" + n.Replace(" ", "")); }
    }
}
#endif
