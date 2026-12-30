using System;
using System.Collections.Generic;
using Actors.Enemies;
using Assets.Scripts._Data;
using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>Puts enemies, bosses and things of the map in front of you.</summary>
static class Spawner
{
    public static float Count = 5f, Bosses = 1f, Size = 1.6f;
    public static bool Elites;
    /// <summary>Our own spawns also work while "Stop Spawns" is on.</summary>
    public static bool Busy { get; private set; }

    static readonly Queue<(EnemyData data, bool boss)> waiting = new();
    static readonly Dictionary<Type, GameObject> prefabs = new();
    static int number;

    public static void Tick()
    {
        if (!Mods.InRun) { waiting.Clear(); return; }
        if (MyTime.paused) return;
        for (int i = 0; i < 3 && waiting.Count > 0; i++) { var (data, boss) = waiting.Dequeue(); One(data, boss); }
    }

    public static bool Enemy(EnemyData data, bool boss)
    {
        if (!Mods.InRun || data == null || EnemyManager.Instance == null) return false;
        for (int i = (int)(boss ? Bosses : Count); i > 0; i--) waiting.Enqueue((data, boss));
        return true;
    }

    static void One(EnemyData data, bool boss)
    {
        // A fan in front of you, not on top of you
        int n = number++; float turn = (n % 9 - 4) * 11f, far = (boss ? 16f : 11f) + n % 4 * 2.5f;
        var at = Spot(turn, far);
        Busy = true;
        try
        {
            if (boss) EnemyManager.Instance.SpawnBoss(data.enemyName, 0, EEnemyFlag.Boss, at, Size);
            else EnemyManager.Instance.SpawnEnemy(data, at, 0, true, Elites ? EEnemyFlag.Elite : EEnemyFlag.None, Elites, 1f);
        }
        finally { Busy = false; }
    }

    static float Yaw => PlayerCamera.Instance == null ? 0f : PlayerCamera.Instance.transform.eulerAngles.y;

    /// <summary>A place on the ground in front of you. A wall in between brings it closer.</summary>
    static Vector3 Spot(float turn, float far)
    {
        var dir = Quaternion.Euler(0f, Yaw + turn, 0f) * Vector3.forward; var me = Mods.Player.transform.position + Vector3.up * 1.5f; int ground = Mods.Player.playerMovement.whatIsGround;
        if (Physics.Raycast(me, dir, out var wall, far, ground)) far = Math.Max(2f, wall.distance - 1.5f);
        var over = me + dir * far;
        return Physics.Raycast(over + Vector3.up * 12f, Vector3.down, out var hit, 80f, ground) ? hit.point : over;
    }

    /// <summary>The original of a thing on the map, without which nothing can be copied. Only there while a map is loaded.</summary>
    public static GameObject Original<T>() where T : Component
    {
        if (prefabs.TryGetValue(typeof(T), out var known) && known != null) return known;
        if (!Mods.InRun) return null;
        GameObject best = null;
        foreach (var c in Resources.FindObjectsOfTypeAll<T>())
        {
            if (c == null || c.gameObject.scene.IsValid()) continue;
            best = c.transform.root.gameObject; break;
        }
        return prefabs[typeof(T)] = best;
    }

    public static bool Thing<T>() where T : Component => Put(Original<T>());

    public static bool Chest(bool free)
    {
        if (!Mods.InRun) return false;
        var map = UnityEngine.Object.FindObjectOfType<SpawnInteractables>(true);
        return Put(map != null ? free ? map.chestFree : map.chest : Original<InteractableChest>());
    }

    static bool Put(GameObject original)
    {
        if (!Mods.InRun || original == null) return false;
        int n = number++; var at = Spot((n % 3 - 1) * 24f, 7f);
        UnityEngine.Object.Instantiate(original, at, Quaternion.Euler(0f, Yaw + 180f, 0f)).SetActive(true);
        return true;
    }
}

/// <summary>Little pictures of the game's own models, made once when a card needs them.</summary>
static class Portraits
{
    const int Side = 192;
    static readonly V3 Far = new(0f, -3000f, 0f);
    static readonly Dictionary<EEnemy, Texture> enemies = new();
    static GameObject root, body;
    static Camera camera;
    static Light lamp;
    static MeshFilter shape;
    static MeshRenderer skin;
    static int frame;

    /// <summary>One picture a frame at most, the card shows its icon until then.</summary>
    public static Texture Of(EnemyData data)
    {
        if (enemies.TryGetValue(data.enemyName, out var done)) return done;
        if (Time.frameCount == frame) return null;
        frame = Time.frameCount; enemies[data.enemyName] = null;
        Runner.Try("portrait", () => enemies[data.enemyName] = Shoot(data));
        return enemies[data.enemyName];
    }

    static void Build()
    {
        if (root != null) return;
        root = new GameObject("Apex Portraits"); UnityEngine.Object.DontDestroyOnLoad(root); root.transform.position = Far;
        var eye = new GameObject("Eye"); eye.transform.SetParent(root.transform, false); camera = eye.AddComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.cullingMask = 1 << Stage.Layer; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.allowHDR = false; camera.allowMSAA = true; camera.useOcclusionCulling = false; camera.nearClipPlane = 0.01f; camera.farClipPlane = 60f;
        var l = new GameObject("Lamp"); l.transform.SetParent(root.transform, false); l.transform.rotation = Quaternion.LookRotation(new V3(0.4f, -0.5f, 0.76f));
        lamp = l.AddComponent<Light>(); lamp.type = LightType.Directional; lamp.cullingMask = 1 << Stage.Layer; lamp.intensity = 1.1f; lamp.shadows = LightShadows.None; lamp.enabled = false;
        body = new GameObject("Body") { layer = Stage.Layer }; body.transform.SetParent(root.transform, false);
        shape = body.AddComponent<MeshFilter>(); skin = body.AddComponent<MeshRenderer>();
    }

    static Texture Shoot(EnemyData data)
    {
        if (data.animation == null || data.material == null || data.animation.Animations.Count == 0) return null;
        Build();
        var meshes = data.animation.Animations[0].Meshes; if (meshes == null || meshes.Count == 0) return null;
        shape.sharedMesh = meshes[0]; skin.sharedMaterial = data.material;
        body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.Euler(0f, 205f, 0f) * Quaternion.Euler(data.rendererRotationOffset);
        body.SetActive(true); lamp.enabled = true;
        var box = skin.bounds; float half = Math.Max(0.05f, Math.Max(box.extents.y, box.extents.x) * 1.08f), deep = box.extents.magnitude + 0.5f;
        camera.orthographicSize = half; camera.farClipPlane = deep * 2f + 2f;
        camera.transform.position = box.center + Vector3.back * (deep + 0.5f); camera.transform.rotation = Quaternion.identity;
        var into = new RenderTexture(Side, Side, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
        camera.targetTexture = into; camera.Render(); camera.targetTexture = null;
        body.SetActive(false); lamp.enabled = false;
        return into;
    }
}