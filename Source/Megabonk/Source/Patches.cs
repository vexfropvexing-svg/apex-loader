using System;
using Assets.Scripts.Inventory__Items__Pickups;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using Assets.Scripts.Inventory__Items__Pickups.GoldAndMoney;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Inventory__Items__Pickups.Stats;
using Assets.Scripts.Managers;
using Assets.Scripts.Menu.Shop;
using Assets.Scripts.Saves___Serialization.Progression.Unlocks;
using Assets.Scripts.Steam;
using Assets.Scripts.UI.InGame.Levelup;
using Assets.Scripts.UI.InGame.Rewards;
using HarmonyLib;
using UnityEngine;

namespace ApexMods;

// ---------- Ghost mode: no score ever leaves the PC ----------

[HarmonyPatch(typeof(Leaderboards), nameof(Leaderboards.UploadScore))]
static class NoUploadScore
{
    static bool Prefix() => Ghost.AllowUpload("UploadScore");
}

[HarmonyPatch(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.QueueLeaderboardUpload))]
static class NoQueueUpload
{
    static bool Prefix() => Ghost.AllowUpload("QueueLeaderboardUpload");
}

[HarmonyPatch(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.UploadLeaderboardScore))]
static class NoUploadLeaderboardScore
{
    static bool Prefix() => Ghost.AllowUpload("UploadLeaderboardScore");
}

/// <summary>The last door: the call that hands a score to Steam. Nothing in the game can get past this one.</summary>
[HarmonyPatch(typeof(Steamworks.SteamUserStats), nameof(Steamworks.SteamUserStats.UploadLeaderboardScore))]
static class NoSteamScore
{
    static bool Prefix(ref Steamworks.SteamAPICall_t __result)
    {
        if (Ghost.AllowUpload("Steam")) return true;
        __result = default;
        return false;
    }
}

[HarmonyPatch(typeof(GameManager), nameof(GameManager.StartPlaying))]
static class RunStarted
{
    static void Postfix() => Ghost.OnStagePlaying();
}

// ---------- Clean save: cheated progress is not written ----------

[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveStats))]
static class NoSaveStats { static bool Prefix() => !Ghost.HoldSaves; }

[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveProgression))]
static class NoSaveProgression { static bool Prefix() => !Ghost.HoldSaves; }

[HarmonyPatch(typeof(MyAchievements), nameof(MyAchievements.TryUnlock))]
static class NoUnlock
{
    static bool Prefix(ref bool __result)
    {
        if (!Ghost.HoldSaves) return true;
        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(SteamAchievementsManager), nameof(SteamAchievementsManager.TryUnlockAchievement))]
static class NoSteamUnlock { static bool Prefix() => !Ghost.HoldSaves; }

[HarmonyPatch(typeof(SteamAchievementsManager), nameof(SteamAchievementsManager.TryUploadAchievements))]
static class NoSteamUpload { static bool Prefix() => !Ghost.HoldSaves; }

// ---------- God mode ----------

[HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.DamagePlayer))]
static class GodTouch { static bool Prefix() => !Mods.God; }

[HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.DamagePlayerExternal))]
static class GodExternal { static bool Prefix() => !Mods.God; }

[HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Damage))]
static class GodDamage { static bool Prefix() => !Mods.God; }

[HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.KillPlayer))]
static class GodKill { static bool Prefix() => !Mods.God; }

// ---------- Stats ----------

[HarmonyPatch(typeof(PlayerStatsNew), nameof(PlayerStatsNew.UpdateStat))]
static class StatBoost
{
    static void Postfix(PlayerStatsNew __instance, EStat stat) => Mods.ApplyBoost(__instance, stat);
}

// ---------- Only legendaries ----------

[HarmonyPatch(typeof(Rarity), nameof(Rarity.GetUpgradeOfferRarity))]
static class LegendaryUpgrades
{
    static void Postfix(ref ERarity __result) { if (Mods.OnlyLegendaries) __result = ERarity.Legendary; }
}

[HarmonyPatch(typeof(Rarity), nameof(Rarity.GetEncounterOfferRarity))]
static class LegendaryEncounters
{
    static void Postfix(ref ERarity __result) { if (Mods.OnlyLegendaries) __result = ERarity.Legendary; }
}

[HarmonyPatch(typeof(Rarity), nameof(Rarity.GetItemRarity))]
static class LegendaryItems
{
    static bool Prefix(ref EItemRarity __result) => Mods.RollItemRarity(ref __result);
}

[HarmonyPatch(typeof(Rarity), nameof(Rarity.GetShadyGuyRarity))]
static class LegendaryShadyGuy
{
    static bool Prefix(ref EItemRarity __result) => Mods.RollItemRarity(ref __result);
}

[HarmonyPatch(typeof(MoneyUtility), nameof(MoneyUtility.GetChestPrice))]
static class FreeChestPrice
{
    static void Postfix(ref int __result) { if (Mods.FreeChests) __result = 0; }
}

[HarmonyPatch(typeof(InteractableChest), nameof(InteractableChest.GetPrice))]
static class FreeChest
{
    static void Postfix(ref int __result) { if (Mods.FreeChests) __result = 0; }
}

/// <summary>Takes an upgrade right away instead of opening the level-up window.</summary>
[HarmonyPatch(typeof(EncounterWindows), nameof(EncounterWindows.AddEncounter))]
static class AutoPickUpgrades
{
    static bool Prefix(EEncounter rewardWindowType)
    {
#if SELFTEST
        if (rewardWindowType != EEncounter.Levelup) { Plugin.Log.LogInfo($"[test]   skipped a {rewardWindowType} window"); return false; }
#endif
        if (!Mods.AutoPick || rewardWindowType != EEncounter.Levelup) return true;
        UpgradePicker.AutoSelectUpgrade();
        return false;
    }
}

// ---------- World ----------

[HarmonyPatch(typeof(EnemyManager), nameof(EnemyManager.CanSpawnEnemy))]
static class StopSpawns
{
    static void Postfix(ref bool __result) { if (Mods.NoSpawns && !Spawner.Busy) __result = false; }
}

[HarmonyPatch(typeof(Assets.Scripts.Actors.Enemies.Enemy), nameof(Assets.Scripts.Actors.Enemies.Enemy.Damage))]
static class EnemyHit
{
    static void Prefix(Assets.Scripts.Actors.Enemies.Enemy __instance, Assets.Scripts.Actors.DamageContainer damageContainer, out bool __state)
    {
        if (Combat.OneHit && damageContainer != null) damageContainer.damage = MathF.Max(damageContainer.damage, __instance.maxHp * 2f + 1000f);
        __state = Dress.Watches && !__instance.IsDeadOrDyingNextFrame();
    }

    static void Postfix(Assets.Scripts.Actors.Enemies.Enemy __instance, bool __state)
    {
        if (__state) Runner.Try("hit", () => Dress.Hit(__instance, __instance.IsDeadOrDyingNextFrame()));
    }
}

[HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.OnPlayerLanded))]
static class NoFallDamage { static bool Prefix() => !Move.NoFall; }

/// <summary>Runs right after the game limited the speed, so bhop and speed mode have the last word.</summary>
[HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.MovementTick))]
static class AfterMovement { static void Postfix() => Runner.Try("move", Move.FixedTick); }

// ---------- Looks ----------

[HarmonyPatch(typeof(EffectManager), nameof(EffectManager.NewDamageNumbers))]
static class HideNumbers { static bool Prefix() => !Visuals.NoNumbers; }

[HarmonyPatch(typeof(DamageNumbers), nameof(DamageNumbers.SetDamage), typeof(float), typeof(Color), typeof(Vector3), typeof(int))]
static class WordsForNumbers
{
    static bool Prefix(DamageNumbers __instance, Color color, Vector3 position, int textSize)
    {
        if (!Troll.MemeWords) return true;
        __instance.SetDamage(Troll.Word(), color, position, textSize);
        return false;
    }
}

[HarmonyPatch(typeof(PauseUi), nameof(PauseUi.Update))]
static class HoldPauseScreen { static bool Prefix() => !Menu.HoldsPause; }

// ---------- Hold the camera still while the menu uses the mouse ----------

[HarmonyPatch(typeof(PlayerInput), nameof(PlayerInput.Update))]
static class HoldCamera
{
    static void Prefix(PlayerInput __instance, out (Vector3 now, Vector3 want) __state)
        => __state = Menu.IsOpen ? (__instance.cameraRotation, __instance.desiredCameraRotation) : default;

    static void Postfix(PlayerInput __instance, (Vector3 now, Vector3 want) __state)
    {
        if (!Menu.IsOpen) return;
        __instance.cameraRotation = __state.now;
        __instance.desiredCameraRotation = __state.want;
    }
}

#if SELFTEST
// The test lets the game read copies, so it can go back and forth without touching the real save

[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.GetProgressionPath))]
static class TestProgression { static bool Prefix(ref string __result) { Saves.Asked++; var copy = Saves.Instead(0); if (copy == null) return true; __result = copy; return false; } }

[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.GetStatsPath))]
static class TestStats { static bool Prefix(ref string __result) { Saves.Asked++; var copy = Saves.Instead(1); if (copy == null) return true; __result = copy; return false; } }
#endif
