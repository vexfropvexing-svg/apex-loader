// Apex How to Fish - made by Apex Studios
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ApexFish;

/// <summary>Fishes by itself: throws the bait into water near you, waits for a bite, pulls the catch in and does with it what you picked.</summary>
static class Angler
{
    enum Step { Rest, Throw, Wait, Pull, Busy }
    static Step step; static float since, wait, reel, warned, dry; static Vector3 from, to; static FishingRod last;
    /// <summary>How many times something was pulled in, and how many fish that were.</summary>
    public static int Catches, Fish;

    static void Next(Step s, float rest = 0f) { step = s; since = Time.time; wait = Time.time + rest; reel = dry = 0f; }
    static void Warn(string t) { if (Time.time < warned) return; warned = Time.time + 8f; Hud.Say(t, D.Gold); }

    public static void Tick()
    {
        if (!Mods.AutoFish.On || !Game.Ready) { if (step != Step.Busy) step = Step.Rest; return; }
        if (step == Step.Busy || Time.time < wait) return;
        var item = Game.Me.Holding.HeldItem; var rod = item != null ? item.FishingRod : null;
        if (rod == null) { step = Step.Rest; Warn("Auto fish: take a fishing rod in your hand"); return; }
        if (rod != last) { last = rod; Next(Step.Rest, 0.8f); return; }
        if (rod._isDisabled || Time.time - rod.TimeOfEquip < 0.8f) return;
        var bait = rod.Bait; var caught = bait.ItemOnBait;
        if (BossManager.Boss != null || caught != null && caught.Creature != null && caught.Creature.BossType != 0) { step = Step.Rest; Warn("Auto fish waits until the boss is gone"); return; }
        if (caught != null && step != Step.Pull) Next(Step.Pull);
        switch (step)
        {
            case Step.Rest:
                if (bait.ServerItemOnBait != null) return;
                if (!Water(rod, out to)) { Warn("Auto fish: go closer to the water"); wait = Time.time + 1f; return; }
                from = bait.transform.position; Next(Step.Throw); break;
            case Step.Throw:
                float t = Mathf.Clamp01((Time.time - since) / 0.7f); var at = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 4f;
                Line(rod, at, 2f); bait.transform.position = at; bait.Rig.position = at; if (!bait.Rig.isKinematic) bait.Rig.linearVelocity = Vector3.zero;
                if (t >= 1f) Next(Step.Wait); break;
            case Step.Wait:
                // Some baits only work while you reel
                if (bait.Info != null && bait.Info.RequireReelingToCatch) bait.TimeUnderWater += Time.deltaTime;
                dry = Bait.BaitsUnderWater.Contains(bait) ? 0f : dry + Time.deltaTime;
                if (dry > 3f || Time.time - since > 90f) Next(Step.Rest); break;
            case Step.Pull:
                if (caught == null) { Next(Step.Rest, 0.5f); return; }
                reel += Time.deltaTime * 14f * Mods.Reel.Value; int n = (int)reel; reel -= n; rod._curLineLengthMulti = Mathf.Max(0, rod._curLineLengthMulti - n);
                if ((caught.transform.position - Game.Here).magnitude < 5f || Time.time - since > 5f) { step = Step.Busy; Plugin.Me.StartCoroutine(Take(rod, caught)); }
                break;
        }
    }

    static void Line(FishingRod rod, Vector3 at, float slack)
    {
        float far = Vector3.Distance(at, rod._tipJoint.position) + slack; rod._isReelingOut = false; rod._isReelingIn = false; rod._holdReelTimer = 0f; rod._lineReelVelRef = 0f;
        rod._curLineLengthMulti = Mathf.CeilToInt(Mathf.Max(0f, far - rod._minLineLength) / Mathf.Max(0.01f, rod._lineReelStepLength)); rod.Bait.SetLineLength(far);
    }

    /// <summary>Looks for deep water, first where you look, then to the sides and closer.</summary>
    static bool Water(FishingRod rod, out Vector3 spot)
    {
        var f = Game.Cam.transform.forward; f.y = 0; if (f.sqrMagnitude < 0.01f) f = Vector3.forward; f.Normalize(); float most = Mathf.Max(6f, Mathf.Min(Mods.Throw.Value, rod._maxLineLength - 4f)), level = WaterManager._waterLevel; var boat = BoatManager.Boat;
        foreach (float a in new[] { 0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f, 125f, -125f, 160f, -160f, 180f })
            foreach (float k in new[] { 1f, 0.75f, 0.5f, 0.3f })
            {
                spot = Game.Here + Quaternion.Euler(0, a, 0) * f * (most * k); spot.y = level + 0.3f; if ((spot - Game.Here).magnitude > rod._maxLineLength) continue;
                if (boat != null && boat.VisualBoat != null && (boat.VisualBoat.position - spot).sqrMagnitude < 25f) continue;
                if (Physics.Raycast(spot + Vector3.up * 60f, Vector3.down, out var hit, 200f, GameInfo.LevelLayer, QueryTriggerInteraction.Ignore) && hit.point.y > level - 2f) continue;
                return true;
            }
        spot = default; return false;
    }

    static IEnumerator Take(FishingRod rod, Item main)
    {
        var all = new List<Item> { main }; fresh = all; rod._curLineLengthMulti = 0; rod.ReleaseItem(main); yield return null; yield return null; fresh = null;
        Catches++; int n = 0; foreach (var i in all) if (i != null && !i.IsDestroying) { Mods.Pull2(i, n++); if (i.Creature != null) Fish++; }
        int what = Mods.After.Index; if (what != 1) { yield return new WaitForSeconds(0.25f); foreach (var i in all) if (i != null && i.Creature != null && !i.Creature.IsDead) Game.Kill(i.Creature); }
        if (what >= 2)
        {
            yield return new WaitForSeconds(0.35f); int before = MoneyManager.Money; float best = Mods.Best();
            foreach (var i in all) if (i != null && i.Creature != null && !i.IsDestroying && !i.HasPlayerHolder && !i.IsInInventory && !i.IsQuestItem) { if (what == 3) i._cookness.Value = best; MoneyManager.SellItem(i); i.DespawnItemOnServer(); }
            if (MoneyManager.Money > before) Hud.Say("Sold for $" + (MoneyManager.Money - before).ToString("N0"), D.Good);
        }
        Next(Step.Rest, 0.4f);
    }

    // ---------- More fish with one catch ----------
    static readonly Dictionary<Item, (List<Item> more, Player holder)> waiting = new(); static List<Item> fresh;
    /// <summary>Picks what comes along with the fish that just bit.</summary>
    public static void Plan(Bait bait, Item main)
    {
        int n = (int)Mods.Many.Value - 1; if (n < 1 || main.Creature == null || main.Creature.BossType != 0) return; var more = new List<Item>();
        for (int i = 0; i < n * 4 && more.Count < n; i++) { var f = CreatureManager.Instance.GetRandomItem(bait.transform.position, bait.Info.ItemWeights); var c = f != null && f.ItemToSpawn != null ? f.ItemToSpawn.GetComponent<Creature>() : null; if (c != null && c.BossType == 0) more.Add(f.ItemToSpawn); }
        foreach (var old in waiting.Keys.Where(k => k == null).ToList()) waiting.Remove(old); waiting[main] = (more, bait.FishingRod.Holder);
    }
    /// <summary>They appear when the first one comes off the hook, so they do not get lost in deep water.</summary>
    public static void Off(Item main)
    {
        if (main == null || !waiting.TryGetValue(main, out var w)) return; waiting.Remove(main); if (w.holder == null || main.IsDestroying) return;
        var near = main.transform.position; var hand = w.holder.Transform.position; if ((near - hand).sqrMagnitude > 49f || near.y < WaterManager._waterLevel + 0.2f) { var f = w.holder.CamObject.forward; f.y = 0; near = hand + f.normalized * 1.6f + Vector3.up; }
        foreach (var p in w.more) { var i = Spawner.Put(p, near + Vector3.up * 0.4f + Random.insideUnitSphere * 0.6f, Random.Range(0, 100) < 10 + w.holder.Inventory.WishboneShinyChance, Mods.Knock.On); if (Mods.Weight.Changed) i._syncedRandomWeight.Value *= Mods.Weight.Value; fresh?.Add(i); }
    }

    // ---------- Kill aura ----------
    static readonly Dictionary<Creature, float> hit = new(); static float next;
    /// <summary>Kills each creature once. What hangs on a hook or swims under water is left alone.</summary>
    public static void Aura()
    {
        if (!Mods.Aura.On || Time.time < next) return; next = Time.time + 0.25f; if (hit.Count > 200) hit.Clear(); int n = 0; float far = Mods.AuraFar.Value * Mods.AuraFar.Value;
        foreach (var c in Game.Living().ToList())
        {
            if ((c.transform.position - Game.Here).sqrMagnitude > far || !Loose(c)) continue; if (c.BossType == 0 && hit.TryGetValue(c, out var at) && Time.time - at < 3f) continue;
            if (n++ >= 8) break; hit[c] = Time.time; Game.Kill(c);
        }
    }
    public static bool Loose(Creature c) => c.BossType != 0 || c.AttachedRod == null && c.transform.position.y > WaterManager._waterLevel - 0.6f;
}

static class FishingPatches
{
    /// <summary>One hook holds one fish.</summary>
    [HarmonyPatch(typeof(CreatureManager), "HookItem")]
    public static class OneHook { static bool Prefix(Bait bait) => bait.ServerItemOnBait == null && bait.ItemOnBait == null; }
    [HarmonyPatch(typeof(Item), nameof(Item.SetAttachedRod))]
    public static class Off { static void Prefix(Item __instance, FishingRod rod) { if (rod == null && Game.Ready) Angler.Off(__instance); } }
}
