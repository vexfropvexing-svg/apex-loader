using System;
using System.Collections.Generic;
using Assets.Scripts._Data;
using Assets.Scripts._Data.Tomes;
using Assets.Scripts.Actors;
using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Actors.Player;
using Assets.Scripts.Inventory__Items__Pickups;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Inventory__Items__Pickups.Pickups;
using Assets.Scripts.Inventory__Items__Pickups.Stats;
using Assets.Scripts.Managers;
using Assets.Scripts.Menu.Shop;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>Keeps scores off the leaderboards and, if wanted, cheated progress out of the save.</summary>
static class Ghost
{
    /// <summary>A cheat was used in this run. Its score can never be uploaded, even with ghost mode off.</summary>
    public static bool RunCheated { get; private set; }
    /// <summary>A cheat was used since the game started. The save in memory holds cheated progress.</summary>
    public static bool SessionCheated { get; private set; }
    public static int BlockedUploads { get; private set; }

#if SELFTEST
    public static bool HoldSaves => true;
#else
    public static bool HoldSaves => Plugin.CleanSave.Value && SessionCheated || Saves.Hold;
#endif

    public static void MarkCheated() => RunCheated = SessionCheated = true;
    /// <summary>An old save was loaded, so nothing in memory comes from mods any more.</summary>
    public static void Forget() => SessionCheated = false;

    public static bool AllowUpload(string where)
    {
#if !SELFTEST
        if (!Plugin.GhostMode.Value && !RunCheated) return true;
#endif
        BlockedUploads++;
        Plugin.Log.LogInfo($"Ghost mode stopped a leaderboard upload ({where})");
        return false;
    }

    // Cleared only once a fresh run is really playing, after the old run's score was handled.
    public static void OnStagePlaying()
    {
        if (MapController.IsFirstStage() && MyTime.runTimer < 5f) { RunCheated = false; Move.NewRun(); }
    }
}

static class Mods
{
    // Aura
    public static bool KillAura, AuraWholeMap, AuraBosses = true, AuraRing = true, AutoXp;
    public static float AuraRadius = 60f;
    // Player
    public static bool God, InfiniteJumps, Fly;
    public static float FlySpeed = 40f;
    // Loot
    public static bool OnlyLegendaries, AutoPick, FreeChests, InfiniteRerolls;
    // World
    public static bool FreezeEnemies, NoSpawns;
    public static bool SpeedOn;
    public static float GameSpeed = 2f;

    /// <summary>Stat multipliers set from the menu. 1 means untouched.</summary>
    static readonly Dictionary<EStat, float> Multiply = new();
    static readonly Dictionary<EStat, float> Extra = new();

    const int KillsPerPulse = 80;      // spreads a full map over a few pulses so the game does not hitch
    const float PulseSeconds = 0.1f;
    static float nextPulse, nextXp;
    static bool killAllPending, speedChanged;
    static bool frozen;
    static float nextFreeze;
    static int pendingLevels;
    static float nextLevel;

    public static MyPlayer Player => MyPlayer.Instance;
    public static PlayerInventory Inventory
    {
        get { var p = Player; return p == null ? null : p.inventory; }
    }
    public static bool InRun => Inventory != null;


    public static void Tick()
    {
        if (!InRun) { Ring.Hide(); killAllPending = false; pendingLevels = 0; gifts.Clear(); return; }
        for (int i = 0; i < 5 && gifts.Count > 0; i++) Inventory.itemInventory.AddItem(gifts.Dequeue());

        // One at a time: the game drops levels that arrive in the same frame.
        if (pendingLevels > 0 && Time.unscaledTime >= nextLevel)
        {
            nextLevel = Time.unscaledTime + 0.05f;
            pendingLevels--;
            Inventory.AddLevel();
        }

        if (InfiniteRerolls)
        {
            var inv = Inventory;
            inv.refreshes = Math.Max(inv.refreshes, 99);
            inv.skips = Math.Max(inv.skips, 99);
            inv.banishes = Math.Max(inv.banishes, 99);
        }

        if (KillAura && AuraRing && !AuraWholeMap) Ring.Show(Player.GetFeetPosition(), AuraRadius); else Ring.Hide();

        if (MyTime.paused) return;
        // Repeated, so new enemies and ones the game woke up after a pause freeze too.
        if (FreezeEnemies && Time.unscaledTime >= nextFreeze)
        {
            nextFreeze = Time.unscaledTime + 0.2f;
            foreach (var e in Enemies()) if (e != null && !e.IsDeadOrDyingNextFrame()) e.Freeze();
            frozen = true;
        }
        else if (frozen && !FreezeEnemies)
        {
            foreach (var e in Enemies()) if (e != null && !e.IsDeadOrDyingNextFrame()) e.UnFreeze();
            frozen = false;
        }
        if ((KillAura || AuraWholeMap || killAllPending) && Time.unscaledTime >= nextPulse)
        {
            nextPulse = Time.unscaledTime + PulseSeconds;
            Pulse();
        }
        if (AutoXp && Time.unscaledTime >= nextXp)
        {
            nextXp = Time.unscaledTime + 1f;
            var pm = PickupManager.Instance;
            if (pm != null) pm.PickupAllXp();
        }
    }

    public static void FixedTick()
    {
        if (!Fly || !InRun || MyTime.paused) return;
        var cam = Camera.main;
        var rb = Player.playerMovement.rb;
        if (cam == null || rb == null || rb.isKinematic) return;
        var t = cam.transform;
        var dir = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) dir += t.forward;
        if (Input.GetKey(KeyCode.S)) dir -= t.forward;
        if (Input.GetKey(KeyCode.D)) dir += t.right;
        if (Input.GetKey(KeyCode.A)) dir -= t.right;
        if (Input.GetKey(KeyCode.Space)) dir += Vector3.up;
        if (Input.GetKey(KeyCode.LeftControl)) dir -= Vector3.up;
        rb.velocity = dir.sqrMagnitude > 0.01f ? dir.normalized * FlySpeed : Vector3.zero;
    }

    public static void LateTick()
    {
        // The game sets time to 0 for its own pauses; those are left alone.
        if (SpeedOn && InRun && !MyTime.paused && Time.timeScale > 0f)
        {
            Time.timeScale = GameSpeed;
            speedChanged = true;
        }
        else if (speedChanged && (!SpeedOn || !InRun))
        {
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            speedChanged = false;
        }
    }

    // ---------- Kill aura ----------

    public static Enemy[] Enemies()
    {
        var em = EnemyManager.Instance;
        if (em == null || em.enemies == null || em.enemies.Count == 0) return Array.Empty<Enemy>();
        var values = em.enemies.Values;
        var buffer = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Enemy>(values.Count);
        values.CopyTo(buffer, 0);
        return buffer;
    }

    static void Pulse()
    {
        bool everything = killAllPending || AuraWholeMap;
        bool bosses = killAllPending || AuraBosses;
        var center = Player.transform.position;
        float reach = AuraRadius * AuraRadius;
        int kills = 0;
        bool more = false;
        foreach (var enemy in Enemies())
        {
            if (enemy == null || enemy.IsDeadOrDyingNextFrame()) continue;
            if (!everything && (enemy.transform.position - center).sqrMagnitude > reach) continue;
            if (!bosses && enemy.IsBoss()) continue;
            if (!enemy.CanTakeDamage()) continue;      // bosses between phases
            if (kills >= KillsPerPulse) { more = true; break; }
            Hit(enemy);
            kills++;
        }
        if (killAllPending && !more) killAllPending = false;
    }

    static int turn;
    /// <summary>Kills count for the weapons you carry, one after the other, like kills you make yourself.</summary>
    static string Credit()
    {
        var owned = Inventory.weaponInventory.weapons; int n = owned == null ? 0 : owned.Count;
        if (n == 0) return DamageContainer.unknownDamageSource;
        int at = turn++ % n;
        foreach (var w in owned.Values) if (at-- == 0) return w.weaponData.damageSourceName;
        return DamageContainer.unknownDamageSource;
    }

    public static void Hit(Enemy enemy)
    {
        var dc = new DamageContainer(0f, Credit())
        {
            enemy = enemy,
            damage = enemy.maxHp * 2f + 1000f,
            flags = DcFlags.IgnoreArmor,
            direction = (enemy.transform.position - Player.transform.position).normalized,
        };
        enemy.Damage(dc);
    }

    public static bool KillAll()
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        killAllPending = true;
        return true;
    }

    // ---------- Stats ----------

    public static float GetBoost(EStat stat) => Multiply.TryGetValue(stat, out var v) ? v : 1f;

    public static void SetBoost(EStat stat, float value)
    {
        if (Mathf.Approximately(value, 1f)) Multiply.Remove(stat); else Multiply[stat] = value;
        RefreshStat(stat);
    }

    public static void SetExtra(EStat stat, float value)
    {
        if (value == 0f) Extra.Remove(stat); else Extra[stat] = value;
        RefreshStat(stat);
    }

    public static void RefreshStat(EStat stat)
    {
        if (InRun) Inventory.playerStats.UpdateStat(stat);
    }

    public static void ApplyBoost(PlayerStatsNew stats, EStat stat)
    {
        bool jumps = InfiniteJumps && stat == EStat.ExtraJumps;
        if (!jumps && !Multiply.ContainsKey(stat) && !Extra.ContainsKey(stat)) return;
        if (!stats.stats.ContainsKey(stat)) return;
        float value = stats.stats[stat] * GetBoost(stat) + (Extra.TryGetValue(stat, out var more) ? more : 0f);
        stats.stats[stat] = jumps ? value + 999f : value;
    }

    // ---------- Loot ----------

    /// <summary>Legendary, or the best rarity below it if you have no legendary items unlocked yet.</summary>
    public static EItemRarity BestItemRarity()
    {
        var pool = RunUnlockables.availableItems;
        for (var r = EItemRarity.Legendary; r > EItemRarity.Common; r--)
            if (pool != null && pool.ContainsKey(r) && pool[r].Count > 0) return r;
        return EItemRarity.Common;
    }

    /// <summary>Returns false when it replaced the game's own roll.</summary>
    public static bool RollItemRarity(ref EItemRarity result)
    {
        if (!OnlyLegendaries) return true;
        result = BestItemRarity();
        return false;
    }

    public static bool GiveItem(EItem item)
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        Inventory.itemInventory.AddItem(item);
        return true;
    }

    static readonly Queue<EItem> gifts = new();
    public static int GiftsLeft => gifts.Count;
    /// <summary>One of each, a few every frame so the game does not hitch. Without a rarity you get all of them.</summary>
    public static bool GiveAll(EItemRarity? rarity = null)
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        foreach (var item in DataManager.Instance.unsortedItems) if (rarity == null || item.rarity == rarity) gifts.Enqueue(item.eItem);
        return true;
    }

    public static bool GiveAllLegendaries()
    {
        if (!InRun) return false;
        foreach (var item in DataManager.Instance.unsortedItems)
            if (item.rarity == EItemRarity.Legendary && item.inItemPool) GiveItem(item.eItem);
        return true;
    }

    /// <summary>One legendary upgrade for each weapon you carry.</summary>
    public static bool UpgradeWeapons()
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        var owned = Inventory.weaponInventory.weapons;
        foreach (EWeapon e in Enum.GetValues(typeof(EWeapon)))
        {
            if (e == EWeapon.None || !owned.ContainsKey(e)) continue;
            var data = owned[e].weaponData;
            Inventory.AddUpgrade(data.Cast<IUpgradable>(), data.GetUpgradeOffer(ERarity.Legendary), ERarity.Legendary);
        }
        return true;
    }

    public static bool UpgradeTomes()
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        var owned = Inventory.tomeInventory;
        foreach (ETome e in Enum.GetValues(typeof(ETome)))
        {
            if (!owned.HasTome(e)) continue;
            var data = DataManager.Instance.GetTome(e);
            Inventory.AddUpgrade(data.Cast<IUpgradable>(), data.GetUpgradeOffer(ERarity.Legendary), ERarity.Legendary);
        }
        return true;
    }

    // ---------- Player and world buttons ----------

    public static bool AddGold(int amount)
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        Inventory.ChangeGold(amount);
        return true;
    }

    public static bool AddLevels(int count)
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        pendingLevels += count;
        return true;
    }

    public static bool Heal()
    {
        if (!InRun) return false;
        Ghost.MarkCheated();
        var h = Inventory.playerHealth;
        h.Heal(h.maxHp, true);
        return true;
    }

    public static bool Drop(EPickup pickup)
    {
        var pm = PickupManager.Instance;
        if (!InRun || pm == null) return false;
        Ghost.MarkCheated();
        pm.SpawnPickup(pickup, Player.transform.position + Vector3.up, 1, false, 0f);
        return true;
    }

    public static bool NextStage()
    {
        if (!InRun || MapController.IsLastStage()) return false;
        Ghost.MarkCheated();
        MapController.LoadNextStage();
        return true;
    }
}

/// <summary>The circle on the ground that shows how far the kill aura reaches.</summary>
static class Ring
{
    const int Points = 72;
    static LineRenderer line;
    static bool failed;

    public static void Show(Vector3 center, float radius)
    {
        if (failed) return;
        if (line == null && !Build()) return;
        line.gameObject.SetActive(true);
        float pulse = (0.25f + radius * 0.012f) * (1f + 0.25f * Mathf.Sin(Time.time * 6f));
        line.startWidth = line.endWidth = pulse;
        for (int i = 0; i < Points; i++)
        {
            float a = i * Mathf.PI * 2f / Points;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0.3f, Mathf.Sin(a) * radius));
        }
    }

    public static void Hide()
    {
        if (line != null) line.gameObject.SetActive(false);
    }

    static bool Build()
    {
        line = NewLine("Apex Ring", Points);
        if (line == null) { failed = true; return false; }
        line.startColor = line.endColor = new Color(0.5f, 0.86f, 1f);
        line.loop = true;
        return true;
    }

    public static LineRenderer NewLine(string name, int points)
    {
        var shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        if (shader == null) return null;
        var go = new GameObject(name);
        UnityEngine.Object.DontDestroyOnLoad(go);
        var made = go.AddComponent<LineRenderer>();
        made.material = new Material(shader);
        made.useWorldSpace = true;
        made.positionCount = points;
        made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return made;
    }
}
