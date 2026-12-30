// Apex How to Fish - made by Apex Studios
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ApexFish;

/// <summary>Something you can spawn, with a small picture made from the game's own model.</summary>
class Thing
{
    public Item Prefab; public string Name; public int Kind; public Color Tone; Texture2D pic; bool asked; GameObject stage; Bounds box;
    public Texture Picture { get { if (pic == null && !asked) { asked = true; Spawner.Wanted.Enqueue(this); } return pic; } }
    /// <summary>Puts the model far below the world. One frame later the game knows it and Shoot takes the picture.</summary>
    public bool Paint()
    {
        const int layer = 0; var root = stage = new GameObject("Apex Photo"); root.transform.position = new Vector3(0, -4000, 0); var top = Prefab.transform; Bounds? all = null;
        {
            foreach (var r in Prefab.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (mesh == null || !r.enabled) continue;
                bool seen = true; for (var t = r.transform; t != null && t != top; t = t.parent) seen &= t.gameObject.activeSelf; if (!seen) continue;
                var part = new GameObject("part") { layer = layer }; part.transform.SetParent(root.transform, false); var m = top.worldToLocalMatrix * r.transform.localToWorldMatrix; part.transform.localPosition = m.GetColumn(3); part.transform.localRotation = m.rotation; part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = part.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials; mr.shadowCastingMode = ShadowCastingMode.Off; if (all is Bounds b) { b.Encapsulate(mr.bounds); all = b; } else all = mr.bounds;
            }
            if (!(all is Bounds b2)) { UnityEngine.Object.Destroy(stage); return false; } box = b2; return true;
        }
    }
    public void Shoot()
    {
        try
        {
            var cam = Spawner.Lens(); var ext = box.size; bool along = ext.z > ext.x; var look = Quaternion.Euler(18, along ? -68 : -22, 0); float size = box.extents.magnitude * 0.86f;
            cam.transform.rotation = look; cam.transform.position = box.center - look * Vector3.forward * (box.extents.magnitude * 2f + 1f); cam.orthographicSize = Mathf.Max(0.02f, size); cam.farClipPlane = box.extents.magnitude * 5f + 5f;
            // The game's renderer keeps no see-through parts, so one picture on black and one on white tell what is background
            var rt = RenderTexture.GetTemporary(192, 192, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); bool fog = RenderSettings.fog; RenderSettings.fog = false; Color32[] On(Color back)
            {
                cam.backgroundColor = back; var ask = new UniversalRenderPipeline.SingleCameraRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(cam, ask)) RenderPipeline.SubmitRenderRequest(cam, ask); else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
                var t = new Texture2D(192, 192, TextureFormat.RGBA32, false); var was = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 192, 192), 0, 0); RenderTexture.active = was; var c = t.GetPixels32(); UnityEngine.Object.Destroy(t); return c;
            }
            var dark = On(Color.black); var pale = On(Color.white); RenderSettings.fog = fog; RenderTexture.ReleaseTemporary(rt);
            for (int i = 0; i < dark.Length; i++) { var d = dark[i]; var p = pale[i]; int see = Mathf.Clamp(255 - Mathf.Max(p.r - d.r, Mathf.Max(p.g - d.g, p.b - d.b)), 0, 255); if (see > 0) { d.r = (byte)Mathf.Min(255, d.r * 255 / see); d.g = (byte)Mathf.Min(255, d.g * 255 / see); d.b = (byte)Mathf.Min(255, d.b * 255 / see); } d.a = (byte)see; dark[i] = d; }
            pic = new Texture2D(192, 192, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; pic.SetPixels32(dark); pic.Apply(true);
        }
        finally { UnityEngine.Object.DestroyImmediate(stage); }
    }
}

static class Spawner
{
    public static List<Thing> All = new(); public static List<string> Fish = new() { "Leave it to luck" }; static readonly List<Creature> fish = new() { null };
    public static readonly Queue<Thing> Wanted = new(); static Camera lens; static Thing posing;
    public static Camera Lens()
    {
        if (lens != null) return lens; var go = new GameObject("Apex Camera") { hideFlags = HideFlags.HideAndDontSave }; UnityEngine.Object.DontDestroyOnLoad(go); lens = go.AddComponent<Camera>();
        lens.enabled = false; lens.orthographic = true; lens.cullingMask = 1; lens.clearFlags = CameraClearFlags.SolidColor; lens.backgroundColor = Color.clear; lens.allowHDR = false; lens.nearClipPlane = 0.01f; var d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = false; d.renderShadows = false; return lens;
    }
    public static void Tick()
    {
        if (All.Count == 0 && Game.Playing && GameInfo._idToSpawnable.Count > 0)
        {
            foreach (var i in GameInfo._idToSpawnable.Values.Where(i => i != null && i.GetComponent<DeadPlayer>() == null).Distinct())
            {
                var c = i.GetComponent<Creature>(); bool gun = i.GetComponent<Weapon>() != null || i.GetComponent<Melee>() != null; int kind = c != null ? (int)c._bossType != 0 ? 2 : 1 : gun ? 3 : 4; string name; try { name = i.GetName(); } catch { name = null; } if (string.IsNullOrWhiteSpace(name)) name = i.name;
                All.Add(new Thing { Prefab = i, Name = name, Kind = kind, Tone = kind == 1 ? D.Accent : kind == 2 ? D.Bad : kind == 3 ? D.Gold : D.Good });
            }
            All = All.OrderBy(t => t.Kind).ThenBy(t => t.Name).ToList(); foreach (var t in All.Where(t => t.Kind <= 2)) { fish.Add(t.Prefab.GetComponent<Creature>()); Fish.Add(t.Name); }
        }
        if (posing != null) { var p = posing; posing = null; p.Shoot(); }
        if (Wanted.Count > 0) { var t = Wanted.Dequeue(); try { if (t.Prefab != null && t.Paint()) posing = t; } catch (Exception e) { Plugin.Log.LogWarning("No picture of " + t.Name + ": " + e.Message); } }
    }
    static Fishable hook;
    /// <summary>What was picked under "Always catch", or null.</summary>
    public static Fishable Picked()
    {
        int i = Mods.Catch.Index; if (i <= 0 || i >= fish.Count || fish[i] == null || (int)fish[i]._bossType != 0 && BossManager.Boss != null) return null;
        if (hook == null) hook = ScriptableObject.CreateInstance<Fishable>(); hook._itemToSpawn = fish[i]; return hook;
    }
    public static Item Put(Item prefab, Vector3 at, bool shiny, bool dead)
    {
        var made = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity); var c = made.Creature != null ? made.Creature : made.GetComponent<Creature>();
        if (c != null && shiny) c.SetDrip(); if (c != null && dead) c.ServerKillOnSpawn();
        Server.Instance.Spawn(made.gameObject, null, default); return made;
    }
    public static void Make(Thing t)
    {
        if (!Game.Ready) { Hud.Say(Game.Playing ? "Only the host can use this" : "Load a world first", D.Gold); return; }
        Game.Used = true; int n = t.Kind == 2 ? 1 : (int)Mods.Count.Value; var cam = Game.Cam.transform;
        try { for (int i = 0; i < n; i++) Put(t.Prefab, cam.position + cam.forward * (t.Kind == 2 ? 14f : 2.5f) + (n > 1 ? UnityEngine.Random.insideUnitSphere * Mathf.Min(3f, n * 0.25f) : Vector3.zero), Mods.Shiny.On, Mods.Dead.On && t.Kind == 1); Hud.Say(n > 1 ? n + " x " + t.Name : t.Name); }
        catch (Exception e) { Plugin.Log.LogError(t.Name + ": " + e); Hud.Say(t.Name + " could not be spawned", D.Bad); }
    }
}

/// <summary>Names and lines over things in the world.</summary>
static class Finder
{
    static readonly List<(Transform at, string name, Creature life, Color tone, bool far, bool line)> found = new(); static readonly List<(Vector3 at, string name, bool locked)> islands = new(); static float next;
    public static void Draw()
    {
        if (!Game.Ready || Menu.Open || !(Mods.SeeCreatures.On || Mods.SeeBosses.On || Mods.SeeItems.On || Mods.SeeBoat.On || Mods.FishLines.On || Mods.IslandLines.On)) return;
        if (Time.unscaledTime > next)
        {
            next = Time.unscaledTime + 0.3f; found.Clear();
            foreach (var i in Game.Items)
            {
                if (i == null || i.HasPlayerHolder || i.IsInInventory || i.IsDestroying) continue; var c = i.Creature; bool boss = c != null && (int)c.BossType != 0;
                bool fish = c != null && !boss && Mods.FishLines.On; if (fish || (boss ? Mods.SeeBosses.On : c != null ? Mods.SeeCreatures.On : Mods.SeeItems.On)) found.Add((i.transform, i.GetName(), c, boss ? D.Bad : c != null ? c.IsDrip ? D.Gold : D.Accent : D.Good, boss || fish, fish || Mods.Lines.On));
            }
            if (Mods.SeeBoat.On && BoatManager.Boat != null) found.Add((BoatManager.Boat.VisualBoat, "Boat", null, D.White, true, Mods.Lines.On)); Islands();
        }
        var cam = Game.Cam; if (cam == null) return; var me = cam.transform.position; int n = 0; DrawIslands(cam);
        foreach (var f in found)
        {
            if (f.at == null) continue; float d = (f.at.position - me).magnitude; if (!f.far && d > Mods.See.Value || n++ > 90) continue; var p = cam.WorldToScreenPoint(f.at.position + Vector3.up * 0.5f); if (p.z < 0.3f) continue;
            float x = p.x / Screen.width * D.W, y = D.H - p.y / Screen.height * D.H; if (x < -100 || x > D.W + 100 || y < -50 || y > D.H + 50) continue; float a = f.far ? 1f : Mathf.Lerp(1f, 0.35f, d / Mods.See.Value);
            if (f.line) D.Ray(D.W / 2, D.H - 40, x, y, f.tone.With(0.4f * a), 1.2f);
            D.Mid(f.name, x + 1, y - 13, 14, Color.black.With(0.7f * a), true); D.Mid(f.name, x, y - 14, 14, f.tone.With(a), true); D.Mid(Mathf.RoundToInt(d) + " m", x, y + 3, 12, D.White.With(0.8f * a));
            if (f.life != null && !f.life.IsDead && f.life.MaxHp > 0) { float hp = Mathf.Clamp01((float)f.life.Hp / f.life.MaxHp); D.Box(x - 24, y + 14, 48, 4, 2, Color.black.With(0.55f * a)); D.Box(x - 24, y + 14, Mathf.Max(2, 48 * hp), 4, 2, Color.Lerp(D.Bad, D.Good, hp).With(a)); }
        }
    }
    /// <summary>All big islands and the small one that is there right now.</summary>
    static void Islands()
    {
        islands.Clear(); if (!Mods.IslandLines.On || IslandManager._instance == null) return; var all = IslandManager._instance._islandInfos;
        for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i]._spawnPosition != null) islands.Add((i == OnlineIslandManager.CurIsland ? Island.IslandPos : all[i].IslandPosition, "Island " + (i + 1), i > OnlineIslandManager.MaxIslandUnlocked));
        if (Island.MiniIsland != null) islands.Add((Island.MiniPos, "Small island", false));
    }
    /// <summary>Where a place is on the screen. What is behind you or to the side ends up at the edge.</summary>
    static Vector2 Edge(Camera cam, Vector3 at)
    {
        var p = cam.WorldToScreenPoint(at); float x = p.x / Screen.width * D.W, y = D.H - p.y / Screen.height * D.H; if (p.z > 0.3f && x > 60 && x < D.W - 60 && y > 40 && y < D.H - 60) return new Vector2(x, y);
        var d = cam.transform.InverseTransformPoint(at); var v = new Vector2(d.x, -d.y); if (v.sqrMagnitude < 0.01f) v = Vector2.up; float k = Mathf.Min((D.W / 2 - 70) / Mathf.Max(0.01f, Mathf.Abs(v.x)), (D.H / 2 - 70) / Mathf.Max(0.01f, Mathf.Abs(v.y))); return new Vector2(D.W / 2, D.H / 2) + v * k;
    }
    static void DrawIslands(Camera cam)
    {
        foreach (var i in islands)
        {
            var p = Edge(cam, i.at + Vector3.up * 12f); var c = i.locked ? D.Dim : D.Good; D.Ray(D.W / 2, D.H - 40, p.x, p.y, c.With(0.55f), 1.6f); D.Box(p.x - 5, p.y - 5, 10, 10, 5, c);
            string far = Mathf.RoundToInt((i.at - Game.Here).magnitude) + " m" + (i.locked ? ", locked" : ""); D.Mid(i.name, p.x + 1, p.y - 21, 15, Color.black.With(0.7f), true); D.Mid(i.name, p.x, p.y - 22, 15, c, true); D.Mid(far, p.x, p.y + 17, 12, D.White.With(0.85f));
        }
    }
    public static void Cross()
    {
        if (!Game.Playing || Menu.Open || Mods.Cross.Index == 0) return; float x = D.W / 2, y = D.H / 2; var c = D.Accent;
        switch (Mods.Cross.Index)
        {
            case 1: D.Box(x - 3, y - 3, 6, 6, 3, c); break;
            case 2: D.Box(x - 1, y - 13, 2, 8, 1, c); D.Box(x - 1, y + 5, 2, 8, 1, c); D.Box(x - 13, y - 1, 8, 2, 1, c); D.Box(x + 5, y - 1, 8, 2, 1, c); break;
            case 3: D.Edge(x - 11, y - 11, 22, 22, 11, c, 2); D.Box(x - 1.5f, y - 1.5f, 3, 3, 1.5f, c); break;
            case 4: D.Ray(x, y, x - 9, y + 11, c, 2.4f); D.Ray(x, y, x + 9, y + 11, c, 2.4f); break;
        }
    }
}

/// <summary>Weather, trails, lights and colors. Only you see them.</summary>
static class Effects
{
    static Material light; static ParticleSystem weather; static int weatherIs, trailIs, skyIs, ringIs; static TrailRenderer trail; static readonly List<TrailRenderer> ring = new(); static Transform root; static ParticleSystem burst;
    static Volume volume; static ColorAdjustments col; static Bloom bloom; static Vignette vig; static ChromaticAberration chroma; static FilmGrain grain; static WhiteBalance balance;
    static float sun = -1f, ambient, fogWas = -1f, fogSet = -1f, discoNext; static Color sunTone; static Item danced;

    static Material Light()
    {
        if (light != null) return light; var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Mathf.Clamp01(1f - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31f); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(d * d * 1.2f + (d > 0.72f ? (d - 0.72f) * 3f : 0f)))); }
        t.Apply(); return light = new Material(Shader.Find("Sprites/Default")) { mainTexture = t, hideFlags = HideFlags.HideAndDontSave };
    }
    static Transform Root() { if (root == null) { root = new GameObject("Apex Effects").transform; UnityEngine.Object.DontDestroyOnLoad(root.gameObject); } return root; }
    static ParticleSystem System(string name)
    {
        var go = new GameObject(name); go.transform.SetParent(Root(), false); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Light(); r.shadowCastingMode = ShadowCastingMode.Off; r.maxParticleSize = 0.2f; var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.playOnAwake = false; return p;
    }
    static Gradient Fade(params Color[] c) { var g = new Gradient(); g.SetKeys(c.Select((k, i) => new GradientColorKey(k, c.Length == 1 ? 0 : i / (c.Length - 1f))).ToArray(), new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) }); return g; }

    static void Weather(int k)
    {
        if (weather != null) UnityEngine.Object.Destroy(weather.gameObject); weather = null; if (k == 0) return; weather = System("Weather"); var m = weather.main; var e = weather.emission; var s = weather.shape; var n = weather.noise; var v = weather.velocityOverLifetime; var c = weather.colorOverLifetime;
        s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(44, 16, 44); m.maxParticles = 2500; n.enabled = true; n.strength = 0.6f; n.frequency = 0.25f; m.startSpeed = 0; v.enabled = true; c.enabled = true; m.startLifetime = new ParticleSystem.MinMaxCurve(5, 9); float down = 0, rate = 150, small = 0.05f, big = 0.12f; Color a = Color.white, b = Color.white;
        switch (k) { case 1: down = -2.2f; rate = 280; b = D.Hex(0xBFE8FF); break; case 2: down = 0.1f; rate = 45; small = 0.1f; big = 0.22f; a = D.Hex(0xD8FF7A); b = D.Hex(0xFFE27A); n.strength = 1.4f; break; case 3: down = 1.3f; rate = 70; small = 0.1f; big = 0.34f; a = D.Hex(0x9BE7FF); b = D.Hex(0xE8FBFF); break; case 4: down = 1.8f; rate = 130; a = D.Hex(0xFF7A2A); b = D.Hex(0xFFD166); n.strength = 1.5f; break; case 5: down = -1f; rate = 90; small = 0.12f; big = 0.22f; a = D.Hex(0xFFB7D5); b = D.Hex(0xFFE3EF); n.strength = 1.6f; break; case 6: down = 0; rate = 110; small = 0.06f; big = 0.26f; a = D.Hex(0xB9A8FF); b = D.Hex(0xFFFFFF); break; }
        v.x = v.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f); v.y = new ParticleSystem.MinMaxCurve(down * 1.25f, down * 0.75f); e.rateOverTime = rate; m.startSize = new ParticleSystem.MinMaxCurve(small, big); m.startColor = new ParticleSystem.MinMaxGradient(a, b); c.color = Fade(Color.white); m.prewarm = true; m.loop = true; weather.transform.position = Game.Cam.transform.position; weather.Play();
    }
    static Gradient Tint(int k) => k switch { 1 => Fade2(0xFFFFFF, 0x7FDBFF, 0x3A7BFF), 2 => Fade2(0xFFF3B0, 0xFF8A2A, 0xE0301E), 3 => Fade2(0xFF5A6E, 0xFFD166, 0x5CE8A8, 0x5AA9FF, 0xC77DFF), 4 => Fade2(0xFFFFFF, 0xFFD166, 0xB8860B), _ => Fade2(0xE8FFB0, 0x7CFF4F, 0x1E8F3A) };
    static Gradient Fade2(params int[] c) { var g = new Gradient(); g.SetKeys(c.Select((k, i) => new GradientColorKey(D.Hex(k), i / (c.Length - 1f))).ToArray(), new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) }); return g; }
    static TrailRenderer Line(string name, float time, float wide, Gradient g) { var go = new GameObject(name); go.transform.SetParent(Root(), false); go.transform.position = Game.Here; var t = go.AddComponent<TrailRenderer>(); t.sharedMaterial = Light(); t.time = time; t.widthCurve = AnimationCurve.Linear(0, wide, 1, 0); t.colorGradient = g; t.minVertexDistance = 0.05f; t.shadowCastingMode = ShadowCastingMode.Off; t.numCapVertices = 4; return t; }

    public static void Burst(Vector3 at)
    {
        if (!Mods.Bursts.On || !Game.Playing) return; if (burst == null) { burst = System("Burst"); var m = burst.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(2, 9); m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.32f); m.startColor = new ParticleSystem.MinMaxGradient(D.Accent, D.White); m.gravityModifier = 0.5f; m.maxParticles = 1500; var s = burst.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.2f; var e = burst.emission; e.rateOverTime = 0; var c = burst.colorOverLifetime; c.enabled = true; c.color = Fade(Color.white); }
        burst.transform.position = at; burst.Emit(60);
    }
    public static void Beam()
    {
        if (!Mods.Beams.On || !Game.Playing) return; var c = Game.Cam.transform; var go = new GameObject("Beam"); go.transform.SetParent(Root(), false); var l = go.AddComponent<LineRenderer>(); l.sharedMaterial = Light(); l.positionCount = 2; l.SetPosition(0, c.position + c.right * 0.25f - c.up * 0.2f + c.forward * 0.8f); l.SetPosition(1, Game.Aim(300f)); l.startWidth = 0.09f; l.endWidth = 0.04f; l.startColor = D.White; l.endColor = D.Accent; l.shadowCastingMode = ShadowCastingMode.Off; go.AddComponent<Dying>();
    }

    static void Colours()
    {
        bool need = Mods.Filter.Index > 0 || Mods.Colour.Changed || Mods.Bloom.Changed || Mods.Rainbow.On || Mods.Hue.Changed; if (volume == null) { if (!need) return; var go = new GameObject("Apex Colors"); go.transform.SetParent(Root(), false); volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 5000; var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>(); col = p.Add<ColorAdjustments>(); bloom = p.Add<Bloom>(); vig = p.Add<Vignette>(); chroma = p.Add<ChromaticAberration>(); grain = p.Add<FilmGrain>(); balance = p.Add<WhiteBalance>(); }
        volume.weight = Mathf.MoveTowards(volume.weight, need && Game.Playing ? 1f : 0f, Time.unscaledDeltaTime * 3f); volume.enabled = volume.weight > 0; if (!volume.enabled) return;
        float sat = 0, con = 0, exp = 0, glow = Mods.Bloom.Value, dark = 0, split = 0, dust = 0, warm = 0, green = 0, hue = Mods.Hue.Value; var tint = Color.white;
        switch (Mods.Filter.Index) { case 1: warm = -45; tint = D.Hex(0xD6F0FF); con = 8; glow += 0.5f; break; case 2: warm = 55; tint = D.Hex(0xFFE2C4); sat = 15; glow += 0.6f; break; case 3: sat = 12; con = -14; exp = 0.25f; tint = D.Hex(0xFFE6FA); glow += 1.8f; dark = 0.2f; break; case 4: sat = -100; con = 35; dark = 0.42f; dust = 0.5f; break; case 5: green = -60; tint = D.Hex(0xD0FFB8); sat = 20; dark = 0.3f; break; case 6: hue += 28; sat = 35; warm = -20; tint = D.Hex(0xFFD0FF); split = 0.5f; glow += 0.8f; break; case 7: sat = -45; warm = 40; dust = 0.9f; dark = 0.38f; tint = D.Hex(0xFFEBCB); con = 10; break; }
        if (Mods.Rainbow.On) hue += Mathf.Repeat(Time.unscaledTime * 60f, 360f) - 180f; sat += (Mods.Colour.Value - 1f) * 100f;
        col.saturation.Override(Mathf.Clamp(sat, -100, 100)); col.contrast.Override(con); col.postExposure.Override(exp); col.colorFilter.Override(tint); col.hueShift.Override(Mathf.Repeat(hue + 180f, 360f) - 180f); if (glow > 0) { bloom.active = true; bloom.intensity.Override(glow); bloom.threshold.Override(0.85f); } else bloom.active = false; if (dark > 0) { vig.active = true; vig.intensity.Override(dark); } else vig.active = false; chroma.active = split > 0; chroma.intensity.Override(split); grain.active = dust > 0; grain.intensity.Override(dust); balance.temperature.Override(warm); balance.tint.Override(green);
    }
    static void Sky()
    {
        int k = Mods.Sky.Index; var l = GameInfo._instance != null ? GameInfo._instance._mainLight : null; if (l == null) return; if (k == 0 && skyIs == 0) return;
        if (sun < 0) { sun = l.intensity; sunTone = l.color; ambient = RenderSettings.ambientIntensity; }
        if (k != skyIs) { if (skyIs == 1 || k == 1) ShaderManager.ToggleSunset(k == 1); skyIs = k; if (k < 2) { l.intensity = sun; l.color = sunTone; RenderSettings.ambientIntensity = ambient; if (k == 0) sun = -1f; return; } }
        if (k == 2) { l.intensity = sun * 0.12f; l.color = D.Hex(0x8FB4FF); RenderSettings.ambientIntensity = ambient * 0.3f; } else if (k == 3) { l.intensity = sun * 1.3f; l.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.25f, 1f), 0.75f, 1f); RenderSettings.ambientIntensity = ambient * 0.6f; }
    }

    public static void Tick()
    {
        Colours(); if (!Game.Playing) { if (root != null && (weather != null || trail != null || ring.Count > 0)) { if (weather != null) UnityEngine.Object.Destroy(weather.gameObject); if (trail != null) UnityEngine.Object.Destroy(trail.gameObject); foreach (var r in ring) UnityEngine.Object.Destroy(r.gameObject); ring.Clear(); weather = null; trail = null; weatherIs = trailIs = ringIs = 0; } skyIs = 0; sun = -1; fogWas = fogSet = -1; return; }
        Sky(); if (Mods.Weather.Index != weatherIs) Weather(weatherIs = Mods.Weather.Index); if (weather != null) weather.transform.position = Game.Cam.transform.position + Vector3.up * 2f;
        if (Mods.Trail.Index != trailIs) { trailIs = Mods.Trail.Index; if (trail != null) UnityEngine.Object.Destroy(trail.gameObject); trail = trailIs > 0 ? Line("Trail", 1.6f, 0.55f, Tint(trailIs)) : null; } if (trail != null) trail.transform.position = Game.Here + Vector3.up * 0.25f;
        if (Mods.Ring.Index != ringIs) { ringIs = Mods.Ring.Index; foreach (var r in ring) if (r != null) UnityEngine.Object.Destroy(r.gameObject); ring.Clear(); int n = ringIs == 0 ? 0 : ringIs == 4 ? 7 : ringIs == 2 ? 2 : 3; for (int i = 0; i < n; i++) ring.Add(Line("Light", ringIs == 2 ? 1.1f : 0.5f, ringIs == 4 ? 0.07f : 0.11f, Tint(1 + i % 3 * (ringIs == 1 ? 1 : 0)))); }
        float t = Time.time; for (int i = 0; i < ring.Count; i++) { float a = t * (ringIs == 4 ? 5f + i : 2.6f) + i * Mathf.PI * 2f / ring.Count, w = ringIs == 4 ? 1.2f + i * 0.2f : 1.5f, y = ringIs == 2 ? 2.1f : ringIs == 3 ? Mathf.Repeat(t * 0.7f + i / 3f, 1f) * 2.4f : ringIs == 4 ? 0.3f + i * 0.35f : 1f + Mathf.Sin(t * 2f + i * 2f) * 0.5f; ring[i].transform.position = Game.Here + new Vector3(Mathf.Cos(a) * w, y - 0.4f, Mathf.Sin(a) * w); }
        var item = Game.Me.Holding.HeldItem; if (Mods.Disco.On && item != null && item.SkinPreset != null && item.SkinPreset.Skins.Count > 1) { if (Time.time > discoNext) { discoNext = Time.time + 0.18f; danced = item; item.ApplySkin(item.SkinPreset.Skins[UnityEngine.Random.Range(0, item.SkinPreset.Skins.Count)]); } } else if (danced != null) { if (danced.SkinPreset != null && danced.CurSkin < danced.SkinPreset.Skins.Count) danced.ApplySkin(danced.SkinPreset.Skins[danced.CurSkin]); danced = null; }
        if (Mods.Fog.Changed) { if (!Mathf.Approximately(RenderSettings.fogDensity, fogSet)) fogWas = RenderSettings.fogDensity; RenderSettings.fogDensity = fogSet = fogWas * Mods.Fog.Value; } else if (fogSet >= 0) { if (Mathf.Approximately(RenderSettings.fogDensity, fogSet)) RenderSettings.fogDensity = fogWas; fogSet = -1; }
    }
}

/// <summary>A line of light that thins out and goes away.</summary>
class Dying : MonoBehaviour
{
    float age; LineRenderer line; void Start() => line = GetComponent<LineRenderer>();
    void Update() { age += Time.deltaTime * 4f; if (age >= 1f) { Destroy(gameObject); return; } line.widthMultiplier = 1f - age; }
}
