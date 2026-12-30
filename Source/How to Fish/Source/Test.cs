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
        Directory.CreateDirectory(dir); new Harmony("apextest").CreateClassProcessor(typeof(OwnSaves)).Patch(); try { new Harmony("apextest2").CreateClassProcessor(typeof(Hear)).Patch(); new Harmony("apextest3").CreateClassProcessor(typeof(Land)).Patch(); } catch (Exception e) { Say("cannot listen: " + e.Message); } AudioListener.volume = 0f; Application.runInBackground = true;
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
        IEnumerator todo = part.StartsWith("fish") ? Fishing() : part == "aimmelee" ? Slashing() : part.StartsWith("aim") ? Aiming() : part == "mods" ? Try() : part == "world" ? Places() : Look();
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

    static bool Heard; static Vector3 Shot0, Shot1;
    static string Struck = "";
    [HarmonyPatch(typeof(ProjectileManager), "Hit")] static class Land { static void Prefix(Projectile projectile, ProjectileType type, RaycastHit hit) { Struck += " | " + hit.collider.name + " of " + hit.collider.transform.root.name + " at " + (hit.point - Game.Cam.transform.position) + " r " + type.WidthRadius + " scan " + type.IsHitScan + " dmg " + projectile.Damage; } }
    [HarmonyPatch(typeof(Server), "AddProjectile")] static class Hear { static void Prefix(Vector3 pos, Vector3 vel) { if (Heard) { Shot0 = vel; Shot1 = pos; } } }
    static string Seen(Item f) { var c = Game.Cam.transform.position; return string.Join("; ", f.GetComponentsInChildren<Collider>().Select(q => q.name + (q.isTrigger ? " trigger" : "") + (q.enabled ? "" : " off") + " " + (Physics.Linecast(c, q.bounds.center, out var h, GameInfo.LevelLayer, QueryTriggerInteraction.Ignore) ? "behind " + h.collider.name + " by " + (Vector3.Distance(c, q.bounds.center) - h.distance).ToString("0.00") : "seen"))); }
    /// <summary>A place in the air, to the side, with nothing between it and you.</summary>
    static Vector3 Free(Vector3 ahead, float far) { var c = Game.Cam.transform.position; for (float up = 0.5f; up < 5f; up += 0.5f) foreach (float a in new[] { 15f, -15f }) { var d = Quaternion.Euler(0, a, 0) * ahead * far + Vector3.up * up; if (!Physics.SphereCast(c, 0.8f, d.normalized, out _, d.magnitude + 1f, GameInfo.LevelLayer)) return c + d; } return c + ahead * far; }
    static float Off(Item i) { var c = Game.Cam.transform; return Vector3.Angle(c.forward, i.GetComponentInChildren<Collider>().bounds.center - c.position); }
    static void Face(Vector3 d) { var q = Quaternion.LookRotation(d).eulerAngles; if (q.x > 180) q.x -= 360; Game.Me.Camera._rot = q; }
    IEnumerator Slashing()
    {
        var me = Game.Me; Mods.God.On = Mods.Fed.On = Mods.Freeze.On = true; var fish = Spawner.All.First(q => q.Kind == 1 && q.Prefab.GetComponent<Fish>() != null); var open = Quaternion.Euler(0, 15, 0) * Vector3.forward;
        foreach (var t in Spawner.All.Where(q => q.Prefab.GetComponent<Melee>() != null).Take(3).Concat(Spawner.All.Where(q => q.Prefab.GetComponent<Melee>() != null).Take(3)).ToList())
        {
            Clear(); var made = Spawner.Put(t.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); made.PickUp(me, true, true); yield return Wait(1.6f); var m = me.Holding.HeldItem != null ? me.Holding.HeldItem.Melee : null; Check("holding " + t.Name, m != null); if (m == null) continue;
            Mods.AimWhen.Index = 1; Mods.AimLock.On = Mods.Trigger.On = true; Face(open); int n = Aimer.Fired; var f = Spawner.Put(fish.Prefab, Game.Cam.transform.position + open * (m._range + 4f), false, false); yield return null; f.Rig.useGravity = false; f.Rig.linearVelocity = Vector3.zero; yield return Wait(1.2f); Check("too far away: no swing", Aimer.Fired == n, "range " + m._range); f.DespawnItemOnServer();
            Face(open); f = Spawner.Put(fish.Prefab, Game.Cam.transform.position + open * (m._range * 0.7f), false, false); yield return null; f.Rig.useGravity = false; f.Rig.linearVelocity = Vector3.zero; n = Aimer.Fired; float end = Time.time + 2f; while (f.Creature.Hp <= 0 && Time.time < end) yield return null; int hp = f.Creature.Hp; end = Time.time + 5f; float say = 0; while (f != null && f.Creature.Hp == hp && !f.Creature.IsDead && Time.time < end) { if (Time.time > say) { say = Time.time + 0.7f; Say("  " + Aimer.Now() + ", fish " + (f.transform.position - Game.Cam.transform.position).ToString("0.00") + " far " + (f.transform.position - Game.Cam.transform.position).magnitude.ToString("0.00") + ", can attack " + m.CanAttack() + ", " + Seen(f)); } yield return null; } if (m._hands.Any(h => h == null)) Check("unfinished " + t.Prefab.name + " is left alone", Aimer.Fired == n); else Check("trigger bot hits with " + t.Name, hp > 0 && Aimer.Fired > n && (f == null || f.Creature.Hp < hp), (Aimer.Fired - n) + " swings, life " + hp + " to " + (f == null ? 0 : f.Creature.Hp)); Mods.AimLock.On = Mods.Trigger.On = false; made.DespawnItemOnServer(); yield return Wait(0.6f);
        }
    }
    IEnumerator Aiming()
    {
        var me = Game.Me; Mods.God.On = Mods.Fed.On = true; var fish = Spawner.All.First(t => t.Kind == 1 && t.Prefab.GetComponent<Fish>() != null); var other = Spawner.All.First(t => t.Kind == 1 && t.Prefab.GetComponent<Creature>() is Crab); Clear(); yield return Wait(1f);
        // An open direction, so no wall is in the way
        var open = Vector3.forward; float most = 0; for (int a = 0; a < 360; a += 10) { var dir = Quaternion.Euler(0, a, 0) * Vector3.forward; float far = Physics.Raycast(Game.Cam.transform.position, dir, out var h, 60f, GameInfo.LevelLayer) ? h.distance : 60f; if (far > most) { most = far; open = dir; } } Say("open for " + most + " m");
        var right = Vector3.Cross(Vector3.up, open); Vector3 Spot(float side, float far) => Game.Cam.transform.position + open * far + right * side + Vector3.up * 0.3f;
        foreach (var t in Spawner.All.Where(t => t.Prefab.GetComponent<Weapon>() != null).GroupBy(t => t.Prefab.GetComponent<Weapon>() is Bow).Select(g => g.First()).ToList())
        {
            bool bow = t.Prefab.GetComponent<Weapon>() is Bow; if (bow != (part == "aimbow")) continue; var made = Spawner.Put(t.Prefab, Game.Here + Vector3.up, false, false); yield return Wait(0.6f); made.PickUp(me, true, true); yield return Wait(1.6f); var gun = me.Holding.HeldItem != null ? me.Holding.HeldItem.Weapon : null; Check("holding " + t.Name, gun != null); if (gun == null) yield break; Mods.Ammo.On = true; Mods.Freeze.On = true;
            // Nothing on: the view stays
            Face(open); var f = Spawner.Put(fish.Prefab, Spot(3f, 9f), false, false); yield return Wait(0.4f); f.Rig.useGravity = false; float before = Off(f); yield return Wait(0.5f); Check("off: the view is left alone", Mathf.Abs(Off(f) - before) < 4f, before.ToString("0") + " to " + Off(f).ToString("0"));
            Mods.AimWhen.Index = 1; Mods.AimLock.On = true; Mods.AimRing.On = true; yield return Wait(0.8f); Check("aim lock holds the fish", Aimer.Locked == f && Off(f) < 5f, Off(f).ToString("0.0") + " degrees off"); yield return Shot("aim_lock_" + (bow ? "bow" : "gun"));
            f.Rig.position += right * -5f; yield return Wait(0.7f); Check("and follows it", Off(f) < 5f, Off(f).ToString("0.0") + " degrees off"); Mods.AimAt.Index = 2; yield return Wait(0.2f); Check("only bosses: lets go of the fish", Aimer.Locked == null); Mods.AimAt.Index = 1;
            var crab = Spawner.Put(other.Prefab, Spot(0f, 6f), false, false); yield return Wait(0.5f); Check("only fish: the crab is ignored", Aimer.Locked == f || f.Creature.IsDead, Aimer.Locked == null ? "nothing" : Aimer.Locked.GetName()); crab.DespawnItemOnServer();
            Face(-open); yield return Wait(0.4f); Check("behind you is outside the circle", Aimer.Locked == null, Aimer.Now()); Mods.AimLock.On = false;
            // Trigger bot: quiet when nothing is there, fires when the crosshair is on the fish
            Mods.Trigger.On = true; int n = Aimer.Fired; yield return Wait(1.5f); Check("trigger bot waits", Aimer.Fired == n, (Aimer.Fired - n) + " shots"); int hp = f.Creature.Hp; Mods.AimLock.On = true; Mods.AimCircle.Value = 180; float end = Time.time + 6f; while (!f.Creature.IsDead && f.Creature.Hp == hp && Time.time < end) yield return null;
            Check("trigger bot hits the fish", f.Creature.IsDead || f.Creature.Hp < hp, (Aimer.Fired - n) + " shots, life " + hp + " to " + f.Creature.Hp); yield return Wait(0.3f); Mods.Trigger.On = Mods.AimLock.On = false; Mods.AimCircle.Value = 30; Clear(); yield return Wait(0.6f);
            // Shots that turn on their way out: you look 15 degrees past the fish and still hit it
            Face(open); yield return Wait(0.4f); f = Spawner.Put(fish.Prefab, Spot(3.2f, 12f), false, false); yield return Wait(0.4f); f.Rig.useGravity = false; hp = f.Creature.Hp;
            Say("on the dock: " + Seen(f)); yield return Shot("aim_dock"); Clear(); yield return Wait(0.6f); f = Spawner.Put(fish.Prefab, Free(open, 12f), false, false); yield return null; f.Rig.useGravity = false; f.Rig.linearVelocity = Vector3.zero; yield return Wait(0.4f); hp = f.Creature.Hp; Say("in the air: " + Seen(f)); yield return Shot("aim_air");
            for (int go = 0; go < 2; go++)
            {
                Mods.AimShots.On = go == 1; if (bow) { var b = (Bow)gun; float t0 = Time.time; while ((!b.CanShoot || b.HasPendingOrActiveReload) && Time.time < t0 + 10f) yield return null; Say("bow ready after " + (Time.time - t0) + " s"); b.PrimaryInput(default); t0 = Time.time; while (b._curCharge < 0.99f && Time.time < t0 + 6f) yield return null; Say("drawn " + b._curCharge + " after " + (Time.time - t0) + " s, speed " + b.GetProjectileSpeed()); Heard = true; b.PrimaryInputCancel(default); Heard = false; Say("shot from " + Shot1 + " is " + Vector3.Angle(Shot0, f.GetComponentInChildren<Collider>().bounds.center - Shot1) + " degrees off the fish, speed " + Shot0.magnitude); } else { int am = gun.Ammo; Heard = true; gun.Shoot(); Heard = false; Say("ammo " + am + " to " + gun.Ammo + ", cooldown " + gun._hasCoolDown + ", reloading " + gun._isReloading + ", fish dead " + f.Creature.IsDead + ", holder " + f.HasPlayerHolder + ", away " + (f.transform.position - Game.Here).magnitude + ", wall " + Physics.Linecast(Game.Cam.transform.position, f.GetComponentInChildren<Collider>().bounds.center, out var wh, GameInfo.LevelLayer) + " " + (wh.collider != null ? wh.collider.name : "") + ", speed " + f.Rig.linearVelocity); if (Shot0 != Vector3.zero) Say("shot from " + Shot1 + " is " + Vector3.Angle(Shot0, f.GetComponentInChildren<Collider>().bounds.center - Shot1) + " degrees off the fish, speed " + Shot0.magnitude); } if (bow && go == 1) for (int again = 0; again < 7; again++)
                {
                    // Several arrows, and how close each one gets
                    if (again > 0) { Clear(); yield return Wait(0.5f); Face(open); f = Spawner.Put(fish.Prefab, Free(open, 8f + again * 3f), false, false); yield return null; f.Rig.useGravity = false; f.Rig.linearVelocity = Vector3.zero; yield return Wait(0.3f); var b = (Bow)gun; float t0 = Time.time; while ((!b.CanShoot || b.HasPendingOrActiveReload) && Time.time < t0 + 10f) yield return null; b.PrimaryInput(default); t0 = Time.time; while (b._curCharge < 0.99f && Time.time < t0 + 6f) yield return null; hp = f.Creature.Hp; Struck = ""; b.PrimaryInputCancel(default); }
                    string all = Aimer.Why(f); var was = f.transform.position; var v0 = f.Rig.linearVelocity; float low = 999f, tt = Time.time; string line = ""; while (Time.time < tt + 1.2f) { var list = ProjectileManager.Instance._playerProjectiles.Values.SelectMany(q => q.Values).ToList(); if (f != null && list.Count > 0) { var q = list[list.Count - 1]; if (q.SpawnPos != default) { foreach (var k in f.GetComponentsInChildren<Collider>().Where(k => !k.isTrigger)) { var on = q.PreviousPosition + Vector3.Project(k.bounds.center - q.PreviousPosition, q.Position - q.PreviousPosition); float dd = Vector3.Distance(on, k.bounds.center); if (dd < low && Vector3.Dot(on - q.PreviousPosition, on - q.Position) <= 0f) { low = dd; line = "off by " + (on - k.bounds.center).ToString("0.00") + " size " + k.bounds.extents.ToString("0.00") + " after " + (Time.time - tt).ToString("0.00") + " g " + q.GravityForce; } } } } yield return null; }
                    Say("arrow " + again + ": hit " + (f == null || f.Creature.IsDead || f.Creature.Hp < hp) + ", " + "struck" + Struck + ", nearest " + low.ToString("0.00") + " " + line + ", fish moved " + (f == null ? 0 : (f.transform.position - was).magnitude) + ", speed " + v0);
                }
                yield return Wait(1.2f); bool hurt = f == null || f.Creature.IsDead || f.Creature.Hp < hp;
                Check(go == 0 ? "a normal shot past it misses" : "the same shot finds it", hurt == (go == 1), (f == null ? 0 : Off(f)).ToString("0") + " degrees off");
            }
            // Half behind the dock: what can be seen gets hit, what cannot is left alone
            if (!bow) for (int go = 0; go < 6; go++) { Clear(); Face(open + Vector3.up * 0.02f); yield return Wait(0.6f); f = Spawner.Put(fish.Prefab, Spot(3.2f - go * 0.5f, 12f), false, false); yield return Wait(0.5f); hp = f.Creature.Hp; string how = Seen(f); string why = Aimer.Why(f); bool any = why.Contains("sees True"); Struck = ""; Heard = true; gun.Shoot(); Heard = false; why += ", shot " + Vector3.Angle(Shot0, f.GetComponentInChildren<Collider>().bounds.center - Shot1).ToString("0.0") + " degrees off, from " + (Shot1 - Game.Cam.transform.position); yield return Wait(0.8f); bool hurt = f == null || f.Creature.IsDead || f.Creature.Hp < hp; Check("dock " + go + ": seen " + any + ", hit " + hurt, any == hurt, why + ", struck" + Struck + ", aimed way " + Shot0.normalized + ", hp " + hp + " to " + (f == null ? -1 : f.Creature.Hp) + ", spread " + gun._spread); }
            Mods.AimShots.On = false; Clear(); yield return Wait(0.5f);
            // Anything: a loose thing with "Everything", but not with "Anything alive"
            var thing = Spawner.Put(Spawner.All.First(q => q.Prefab.GetComponent<Creature>() == null && q.Prefab.GetComponent<Tool>() == null && q.Prefab.GetComponent<FishingRod>() == null && q.Prefab.GetComponentInChildren<Collider>() != null).Prefab, Free(open, 6f), false, false); yield return Wait(0.1f); if (thing.Rig != null) { thing.Rig.useGravity = false; thing.Rig.linearVelocity = Vector3.zero; } Mods.AimLock.On = true; Mods.AimAt.Index = 3; Mods.AimCircle.Value = 60; yield return Wait(0.6f); Mods.Trigger.On = true; Mods.TriggerAt.Index = 0; n = Aimer.Fired; yield return Wait(1f); Check("a thing is not alive, no shot", Aimer.Fired == n, thing.GetName()); Mods.TriggerAt.Index = 3; end = Time.time + 9f; float say = 0; while (Aimer.Fired == n && Time.time < end) { if (Time.time > say) { say = Time.time + 1.5f; Say("  " + Aimer.Now() + ", thing " + Off(thing) + " off, " + Seen(thing)); } yield return null; } Say("thing: " + Seen(thing) + ", angle " + Off(thing)); Say("took " + (Time.time - end + 9f) + " s, away " + (thing.transform.position - Game.Here).magnitude); Check("everything: it shoots at " + thing.GetName(), Aimer.Fired > n);
            Mods.Trigger.On = Mods.AimLock.On = false; Mods.AimAt.Index = Mods.TriggerAt.Index = 0; yield return Wait(0.4f); Check("off again: the bow is not left drawn", !(gun is Bow w) || !w._isCharging); Menu.Toggle(true); Menu.Go(Page.Combat); yield return Wait(0.8f); yield return Shot("menu_Combat"); Menu.Toggle(false);
        }
    }

    IEnumerator Places()
    {
        Mods.God.On = true; foreach (var n in (Environment.GetEnvironmentVariable("APEX_PLACES") ?? "Island 2,Island 3,Island 4,Island 5,Island 1,Small island,Test island").Split(new[] { (char)44 })) { byte was = OnlineIslandManager.CurIsland; R(n).Press(); yield return Wait(6f); Say(n + ": was " + was + ", is " + OnlineIslandManager.CurIsland + ", you at " + Game.Here + (Game.Ready ? "" : " NOT READY")); yield return Shot("place_" + n.Replace(" ", "")); }
    }
}
#endif
