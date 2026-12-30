// Apex How to Fish - made by Apex Studios
using System;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexFish;

[BepInPlugin("apexstudios.howtofish", "Apex How to Fish", Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Version = "1.2.0";
    internal static Plugin Me; internal static ManualLogSource Log;
    static bool backed; static string lastError; Harmony harmony;

    void Awake()
    {
        Me = this; Log = Logger; gameObject.hideFlags = HideFlags.HideAndDontSave; DontDestroyOnLoad(gameObject); useGUILayout = false;
        Mods.Build(); Settings.Load(); harmony = new Harmony("apexstudios.howtofish"); int bad = 0;
        // One by one, so a change in the game only takes away the mods that need it
        foreach (var t in typeof(Patches).GetNestedTypes().Concat(typeof(FishingPatches).GetNestedTypes()).Concat(typeof(AimPatches).GetNestedTypes())) try { harmony.CreateClassProcessor(t).Patch(); } catch (Exception e) { bad++; Log.LogError("Patch " + t.Name + ": " + e.Message); }
        Log.LogInfo($"Apex How to Fish {Version}, made by Apex Studios: {Mods.Rows.Count} rows, {bad} patches failed");
#if TEST
        gameObject.AddComponent<Test>();
#endif
    }
    void Start() { if (Keyboard.current != null) Keyboard.current.onTextInput += Menu.Typed; }
    void OnApplicationQuit() => Settings.Save();

    static void Safe(string what, Action a) { try { a(); } catch (Exception e) { var m = what + ": " + e; if (m != lastError) { lastError = m; Log.LogError(m); } } }
    void Update()
    {
        Safe("menu", Menu.Tick); Safe("spawner", Spawner.Tick); Safe("mods", Mods.Tick);
        if (!backed && Game.Ready) { backed = true; Safe("backup", () => Backup.Make()); }
    }
    void FixedUpdate() => Safe("physics", Mods.Physic);
    void LateUpdate() => Safe("effects", Effects.Tick);
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return; GUI.depth = -1000; D.Fit(); Safe("finder", Finder.Draw); Safe("crosshair", Finder.Cross); Safe("aim", Aimer.Draw); Safe("hud", Hud.Draw); Safe("draw", Menu.Draw);
    }
}

static class Patches
{
    [HarmonyPatch(typeof(Player), nameof(Player.BlockInputs), MethodType.Getter)]
    public static class Block { static void Postfix(ref bool __result) => __result |= Menu.Open; }

    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.ToggleMouse))]
    public static class Mouse_ { static void Prefix(ref bool unlock) => unlock |= Menu.Open; }

    [HarmonyPatch(typeof(PlayerCamera), "SetFov")]
    public static class Fov { static void Postfix(PlayerCamera __instance) { if (Mods.Fov.Changed) __instance._cam.fieldOfView = Mathf.Clamp(__instance._cam.fieldOfView * Mods.Fov.Value, 10f, 160f); } }

    [HarmonyPatch(typeof(PlayerMovement), "JumpInput")]
    public static class Jumps
    {
        static bool Prefix(PlayerMovement __instance) { if (!Mods.Air.On || !Game.Ready || __instance._player != Game.Me || __instance._player.BlockInputs || Mods.Fly.On) return true; __instance.Jump(); return false; }
    }

    [HarmonyPatch(typeof(PlayerMovement), "FixedUpdate")]
    public static class Flying
    {
        static bool ghost;
        static bool Prefix(PlayerMovement __instance)
        {
            var m = __instance; if (m._player != Game.Me) return true; bool fly = Mods.Fly.On && Game.Ready && !Boat.IsDrivingLocally, through = fly && Mods.Ghost.On;
            if (through != ghost) { ghost = through; m._col.enabled = m._footCol.enabled = !through; }
            if (!fly || m._waitingToTeleport) return true;
            var k = Keyboard.current; var c = m._player.CamObject; var d = Vector3.zero;
            if (!m._player.BlockInputs) { if (k.wKey.isPressed) d += c.forward; if (k.sKey.isPressed) d -= c.forward; if (k.dKey.isPressed) d += c.right; if (k.aKey.isPressed) d -= c.right; if (k.spaceKey.isPressed) d += Vector3.up; if (k.leftCtrlKey.isPressed) d += Vector3.down; }
            float s = Mods.FlySpeed.Value * (k.leftShiftKey.isPressed ? 2.5f : 1f); m._rig.linearVelocity = Vector3.Lerp(m._rig.linearVelocity, d.normalized * s, 0.25f); m._curVel = Vector3.zero; m._isSwimming = false; m._timeWentUnderWater = Time.time; return false;
        }
        static void Postfix(PlayerMovement __instance)
        {
            var m = __instance; if (!Mods.WaterWalk.On || !Game.Ready || m._player != Game.Me || Mods.Fly.On || Boat.IsDrivingLocally) return;
            float low = m._col.bounds.min.y, h = WaterManager.GetWaterHeight(m._rig.position) + 0.05f; if (low > h || low < h - 3f) return; var v = m._rig.linearVelocity; if (v.y > 0.5f) return;
            v.y = 0; m._rig.linearVelocity = v; m._rig.position += Vector3.up * Mathf.Min(h - low, 0.4f); m.Grounded = true; m._hasJumped = false; m._isSwimming = false; m._timeOfLastGrounded = Time.time; m._timeWentUnderWater = Time.time;
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.WishboneShinyChance), MethodType.Getter)]
    public static class Lucky { static void Postfix(ref int __result) { if (Mods.Lucky.Changed && Game.Ready) __result = Mathf.Max(__result, (int)Mods.Lucky.Value - 10); } }

    [HarmonyPatch(typeof(CreatureManager), nameof(CreatureManager.GetRandomItem))]
    public static class Pick { static bool Prefix(ref Fishable __result) { var p = Game.Ready ? Spawner.Picked() : null; if (p == null) return true; __result = p; return false; } }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.ServerOnBaitUsed))]
    public static class KeepBait { static bool Prefix() => !(Mods.KeepBait.On && Game.Ready); }

    [HarmonyPatch(typeof(CreatureManager), "HookItem")]
    public static class Hooked
    {
        static void Postfix(Bait bait, bool __runOriginal)
        {
            var i = bait.ServerItemOnBait; if (!__runOriginal || i == null || !Game.Ready || bait.FishingRod.Holder != Game.Me) return; Angler.Plan(bait, i); if (Mods.Weight.Changed) i._syncedRandomWeight.Value *= Mods.Weight.Value;
            if (Mods.Knock.On && i.Creature != null) Plugin.Me.StartCoroutine(Drop(i.Creature));
        }
        static System.Collections.IEnumerator Drop(Creature c) { for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.15f); if (c == null || c.IsDead) yield break; Game.Kill(c); } }
    }

    [HarmonyPatch(typeof(Item), nameof(Item.TotalWorth), MethodType.Getter)]
    public static class Worth { static void Postfix(ref int __result) { if (Mods.Price.Changed && Game.Ready) __result = (int)Mathf.Min(__result * Mods.Price.Value, 1e8f); } }

    [HarmonyPatch(typeof(MoneyManager), nameof(MoneyManager.CanAfford))]
    public static class Rich { static void Postfix(ref bool __result) => __result |= Mods.Free.On && Game.Ready; }
    [HarmonyPatch(typeof(MoneyManager), nameof(MoneyManager.RemoveMoney))]
    public static class Gift { static bool Prefix() => !(Mods.Free.On && Game.Ready); }

    [HarmonyPatch(typeof(Creature), nameof(Creature.LocalHit))]
    public static class Hits
    {
        static void Prefix(Player player, ref int damage, bool fromNpc) { if (!Game.Ready || fromNpc || player != Game.Me) return; damage = Mods.OneHit.On ? 999999 : (int)Mathf.Min(damage * Mods.Damage.Value, 999999f); }
        static void Postfix(Creature __instance, Player player, bool rangedHit, Vector3 point, bool fromNpc) { if (Mods.Boom.On && Game.Ready && rangedHit && !fromNpc && player == Game.Me) Mods.Blast(point); }
    }
    [HarmonyPatch(typeof(Creature), "OnDeath")]
    public static class Deaths { static void Postfix(Creature __instance) => Effects.Burst(__instance.transform.position); }

    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.Recoil))]
    public static class Still { static bool Prefix() => !(Mods.NoRecoil.On && Game.Ready); }
    [HarmonyPatch(typeof(Weapon), "AddModelRecoil")]
    public static class Still2 { static bool Prefix() => !(Mods.NoRecoil.On && Game.Ready); }

    [HarmonyPatch(typeof(Weapon), "Shoot")]
    public static class Shots
    {
        static void Prefix(Weapon __instance, out int __state) => __state = __instance.Ammo;
        static void Postfix(Weapon __instance, int __state)
        {
            if (__instance.Ammo >= __state || __instance.Holder != Game.Me) return; Effects.Beam(); if (!Mods.Magic.On || !Game.Ready) return; var c = Game.Cam.transform; Creature best = null; float near = 30f;
            foreach (var l in Game.Living()) { var d = l.transform.position - c.position; if (d.magnitude > 300f) continue; float a = Vector3.Angle(c.forward, d); if (a < near) { near = a; best = l; } }
            if (best != null) best.LocalHit(best.transform, best.transform.position, c.forward, Game.Me, Mathf.Max(1, __instance.Damage), true, Vector3.zero, false, false, false);
        }
    }

    [HarmonyPatch(typeof(BoatMotor), nameof(BoatMotor.Force), MethodType.Getter)]
    public static class Motor { static void Postfix(ref float __result) { if (Game.Ready) __result *= Mods.BoatSpeed.Value; } }

    [HarmonyPatch(typeof(AchievementManager), "UnlockAchievement")]
    public static class Honest
    {
#if TEST
        static bool Prefix() => false;
#else
        static bool Prefix() => !(Mods.Honest.On && Game.Used);
#endif
    }
}
