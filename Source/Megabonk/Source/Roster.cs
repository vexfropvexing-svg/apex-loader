using System;
using System.Collections.Generic;
using Assets.Scripts._Data;
using Assets.Scripts.Saves___Serialization.Progression.Achievements;
using Assets.Scripts.Saves___Serialization.Progression.Unlocks;
using HarmonyLib;

namespace ApexMods;

/// <summary>Every character of the game is yours while this is on. Nothing is written into the save, so no quest and no Steam achievement is touched.</summary>
static class Roster
{
    static readonly HashSet<IntPtr> all = new();
    static int asking;

    public static bool Everyone
    {
        get => Plugin.EveryCharacter.Value;
        set { Plugin.EveryCharacter.Value = value; if (!value && Chosen is { } c && !Owned(DataManager.Instance.GetCharacterData(c))) Chosen = ECharacter.Fox; }
    }

    public static void Learn(CharacterData c) => all.Add(c.Pointer);
    public static bool Gives(Il2CppSystem.Object thing) => asking == 0 && thing != null && Plugin.EveryCharacter.Value && all.Contains(thing.Pointer);

    /// <summary>Whether it is really bought in your save.</summary>
    public static bool Owned(CharacterData c) { asking++; try { return MyAchievements.IsPurchased(c); } finally { asking--; } }

    /// <summary>The character for your next run.</summary>
    public static ECharacter? Chosen
    {
        get { var p = Preferences; return p == null ? null : p.selectedCharacter; }
        set { var p = Preferences; if (p == null || value == null) return; p.selectedCharacter = value.Value; CharacterMenu.selectedCharacter = value.Value; }
    }
    static Assets.Scripts.Saves___Serialization.SaveFiles.Configs.Preferences Preferences => !SaveManager.loaded || SaveManager.Instance == null || SaveManager.Instance.config == null ? null : SaveManager.Instance.config.preferences;
}

[HarmonyPatch(typeof(MyAchievements), nameof(MyAchievements.IsPurchased))]
static class CharacterBought { static void Postfix(UnlockableBase __0, ref bool __result) { if (!__result && Roster.Gives(__0)) __result = true; } }

[HarmonyPatch(typeof(MyAchievements), nameof(MyAchievements.IsUnlocked), new[] { typeof(UnlockableBase), typeof(string) }, new[] { ArgumentType.Normal, ArgumentType.Out })]
static class CharacterUnlocked { static void Postfix(UnlockableBase __0, ref bool __result) { if (!__result && Roster.Gives(__0)) __result = true; } }

[HarmonyPatch(typeof(MyAchievements), nameof(MyAchievements.IsAvailable))]
static class CharacterAvailable { static void Postfix(UnlockableBase __0, ref bool __result) { if (!__result && Roster.Gives(__0)) __result = true; } }

[HarmonyPatch(typeof(CharacterData), nameof(CharacterData.IsBlackedOutInCharacterSelectionScreen))]
static class CharacterShown { static void Postfix(CharacterData __instance, ref bool __result) { if (__result && Roster.Gives(__instance)) __result = false; } }