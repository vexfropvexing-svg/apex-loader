using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>One of our own characters: moving parts that share a small palette texture.</summary>
class Character
{
    public class Part { public string Name; public Vector3 Pivot; public Mesh Mesh; }

    public string Id, Name, Gets;
    public int Light;                   // the light on the stage while you look at it
    public readonly List<Part> Parts = new();
    public Texture2D Palette;
    public float Height;
    public Mesh Whole;                  // every part in one mesh, for crowds
    public Fit Fit;                     // where a crown and wings go

    public string Picture => "pic:" + Id;
}

/// <summary>The moving body of one of our characters: the player, the one on the stage, or a small one that runs after you.</summary>
sealed class Puppet
{
    sealed class Limb { public string Name; public Transform T; public Vector3 Rest; }

    public readonly Character Who;
    public readonly GameObject Go;
    public readonly Transform T;
    readonly List<Limb> limbs = new();
    float phase, squash;
    bool wasGround = true;

    public Puppet(Character who, int layer)
    {
        Who = who;
        Go = new GameObject("Apex " + who.Name) { layer = layer };
        T = Go.transform;
        UnityEngine.Object.DontDestroyOnLoad(Go);
        var look = Models.MaterialFor(who);
        foreach (var part in who.Parts)
        {
            var go = new GameObject(part.Name) { layer = layer };
            go.transform.SetParent(T, false);
            go.transform.localPosition = part.Pivot;
            go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = look;
            limbs.Add(new Limb { Name = part.Name, T = go.transform, Rest = part.Pivot });
        }
    }

    public Transform this[string part] { get { foreach (var l in limbs) if (l.Name == part) return l.T; return T; } }
    public bool Alive => Go != null;
    public void Show(bool on) { if (Go != null && Go.activeSelf != on) Go.SetActive(on); }
    public void Kill() { if (Go != null) UnityEngine.Object.Destroy(Go); }

    /// <summary>yaw in degrees, run from 0 to 1.</summary>
    public void Step(V3 feet, float yaw, float scale, float run, bool ground, float dt)
    {
        run = Num.Clamp(run);
        phase += dt * Num.Lerp(3f, 15f, run);

        // A short squash on every landing, like a bouncy toy.
        if (ground && !wasGround) squash = 1f;
        wasGround = ground;
        squash = Num.Move(squash, 0f, dt * 4.5f);
        float sq = MathF.Sin(squash * MathF.PI) * 0.22f;
        T.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(ground ? run * 9f : -6f, 0f, MathF.Sin(phase) * 3.5f * run));
        T.localScale = new V3(scale * (1f + sq), scale * (1f - sq), scale * (1f + sq));

        float swing = MathF.Sin(phase), bob = MathF.Abs(MathF.Cos(phase)) * 0.07f * run, idle = MathF.Sin(phase * 0.7f) * (1f - run);
        foreach (var limb in limbs)
        {
            float x = 0f, z = 0f, up = 0f, side = limb.Name[^1] == 'R' ? 1f : -1f;
            if (limb.Name[0] == 'l') x = ground ? swing * side * 48f * run : side * 26f;
            else
            {
                up = bob + idle * 0.012f;
                if (limb.Name[0] == 'a') { x = ground ? -swing * side * 38f * run : -20f; z = ground ? side * idle * 3f : side * (38f + MathF.Sin(phase * 1.5f) * 14f); }
                else if (limb.Name[0] == 'h') { x = MathF.Sin(phase * 2f) * 4f * run + idle * 2f; z = idle * 2.5f; }
            }
            var at = limb.Rest; at.y += up;
            limb.T.localPosition = at;
            limb.T.localRotation = Quaternion.Euler(x, 0f, z);
        }
    }
}

/// <summary>Swaps the player, or the enemies, for our own characters.</summary>
static class Models
{
    public static readonly List<Character> All = new();
    public static int Me = -1, Crowd = -1;      // index in All, -1 means the game's own look
    public static float Size = 1f;

    const int CrowdLimit = 70;                  // nearest enemies only, so a full horde stays smooth

    class Double { public Enemy Enemy; public GameObject Go; public MeshFilter Filter; public MeshRenderer Renderer; public bool Used; }

    static readonly Dictionary<int, Double> doubles = new();
    static readonly Dictionary<string, Material> materials = new();
    static bool hidden, crowdOn;

    /// <summary>Our body on the player, if there is one.</summary>
    public static Puppet Body { get; private set; }

    static readonly Dictionary<string, (string name, string gets, int light)> About = new()
    {
        ["clock"] = ("Wakey Wakey", "an angry alarm clock with a frying pan", 0xFFB84A),
        ["idol"] = ("Juni Volt", "a pop star who is always ready to sing", 0xFF8A5C),
        ["pigeon"] = ("Pigeon Boss", "a cool pigeon in cowboy boots", 0x7FC8FF),
        ["toaster"] = ("Disco Toaster", "a toaster that never stops dancing", 0x6FE8D0),
        ["cactus"] = ("Gym Cactus", "a cactus that lifts every day", 0x7BE07A),
        ["onion"] = ("Sad Onion", "an onion that makes itself cry", 0xC88AF0),
        ["wizard"] = ("Cone Wizard", "a wizard with a very orange hat", 0xFF9A4A),
    };

    // ---------- Loading ----------

    public static void Load(string path)
    {
        if (All.Count > 0 || !File.Exists(path)) return;
        using var r = new BinaryReader(new BufferedStream(new GZipStream(File.OpenRead(path), CompressionMode.Decompress), 1 << 16));
        string Text() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        int count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var c = new Character { Id = Text() }; var title = Text();
            (c.Name, c.Gets, c.Light) = About.TryGetValue(c.Id, out var a) ? a : (title, title, 0x7FDCFF);
            int colors = r.ReadInt32();
            var pal = new Color32[colors * 4];
            for (int k = 0; k < colors; k++)
            {
                var col = new Color32 { r = r.ReadByte(), g = r.ReadByte(), b = r.ReadByte(), a = 255 };
                for (int n = 0; n < 4; n++) pal[k * 4 + n] = col;
            }
            c.Palette = new Texture2D(colors * 4, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            c.Palette.SetPixels32(pal); c.Palette.Apply();

            var allV = new List<Vector3>(); var allN = new List<Vector3>(); var allU = new List<Vector2>(); var allT = new List<int>();
            var shape = new Shape(); V3 head = default, body = default; float shoulders = 1f; bool hasHead = false;
            int parts = r.ReadInt32();
            for (int p = 0; p < parts; p++)
            {
                var part = new Character.Part { Name = Text() };
                V3 pivot = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); part.Pivot = pivot;
                int nv = r.ReadInt32(), nt = r.ReadInt32(), start = allV.Count;
                var v = new Vector3[nv]; var n = new Vector3[nv]; var u = new Vector2[nv]; var t = new int[nt];
                for (int k = 0; k < nv; k++)
                {
                    V3 at = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    v[k] = at; n[k] = new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    at += pivot; allV.Add(at); shape.Points.Add(at);
                    c.Height = MathF.Max(c.Height, at.y);
                }
                var ids = r.ReadBytes(nv);
                for (int k = 0; k < nv; k++) u[k] = new Vector2((ids[k] + 0.5f) / colors, 0.5f);
                bool limb = part.Name.StartsWith("arm") || part.Name.StartsWith("leg");
                for (int k = 0; k < nt; k++) { t[k] = r.ReadInt32(); allT.Add(t[k] + start); if (!limb) shape.Corners.Add(t[k] + start); }
                allN.AddRange(n); allU.AddRange(u);
                part.Mesh = MakeMesh(c.Id + "." + part.Name, v, n, u, t);
                c.Parts.Add(part);
                if (part.Name == "head") { head = pivot; hasHead = true; } else if (part.Name == "body") body = pivot; else if (part.Name == "armL") shoulders = pivot.y;
            }
            c.Whole = MakeMesh(c.Id, allV.ToArray(), allN.ToArray(), allU.ToArray(), allT.ToArray());
            // Without a head of its own the crown sits on top of the body
            c.Fit = Fit.Measure(shape, hasHead ? head : new V3(0f, c.Height * 0.62f, 0f), shoulders);
            All.Add(c);
        }
    }

    static Mesh MakeMesh(string name, Vector3[] v, Vector3[] n, Vector2[] u, int[] t)
    {
        var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
        m.vertices = v; m.normals = n; m.uv = u; m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    /// <summary>The game's own material with our palette, so the light and shadows match everything else.</summary>
    public static Material MaterialFor(Character c)
    {
        if (materials.TryGetValue(c.Id, out var done) && done != null) return done;
        return materials[c.Id] = Art.EnsureToon() ? Art.ToonFrom(Art.Toon, c.Palette) : null;
    }

    // ---------- Every frame ----------

    static PlayerRenderer Look
    {
        get { var p = Mods.Player; return p == null ? null : p.playerRenderer; }
    }

    public static void LateTick()
    {
        TickMe();
        TickCrowd();
    }

    static void TickMe()
    {
        var look = Look;
        bool show = Me >= 0 && Me < All.Count && look != null && look.renderer != null && Art.EnsureToon();
        if (!show)
        {
            if (Body != null) { Body.Kill(); Body = null; }
            if (hidden && look != null && look.renderer != null) Hide(look, false);
            hidden = false;
            return;
        }
        var who = All[Me];
        if (Body == null || !Body.Alive || Body.Who != who) { Body?.Kill(); Body = new Puppet(who, look.renderer.gameObject.layer); }
        bool eyes = Visuals.FirstPerson;
        Body.Show(!eyes);
        Hide(look, true);
        hidden = true;

        var move = Mods.Player.playerMovement;
        var facing = look.rendererObject != null ? look.rendererObject.transform : look.transform;
        float tall = move.playerCollider != null ? move.playerCollider.height * move.playerCollider.transform.lossyScale.y : move.playerHeight;
        Body.Step(Mods.Player.GetFeetPosition(), facing.eulerAngles.y + Troll.SpinAngle, tall * 1.12f / who.Height * Size, move.GetSpeedHorizontal() / 12f, move.grounded, MyTime.paused ? 0f : Time.deltaTime);
    }

    /// <summary>Repeated every frame, because the game switches its own renderers back on.</summary>
    static void Hide(PlayerRenderer look, bool hide)
    {
        look.renderer.enabled = !hide;
        if (look.hatRenderer != null) look.hatRenderer.enabled = !hide;
        if (look.subRenderers == null) return;
        for (int i = 0; i < look.subRenderers.Count; i++)
            if (look.subRenderers[i] != null) look.subRenderers[i].enabled = !hide;
    }

    // ---------- Enemies in costume ----------

    static readonly List<(float d, Enemy e)> near = new();

    static void TickCrowd()
    {
        if (Crowd < 0 || Crowd >= All.Count || !Mods.InRun || !Art.EnsureToon())
        {
            if (crowdOn) ClearCrowd();
            return;
        }
        crowdOn = true;
        var model = All[Crowd]; var look = MaterialFor(model);
        foreach (var d in doubles.Values) d.Used = false;

        V3 me = Mods.Player.transform.position;
        near.Clear();
        foreach (var e in Mods.Enemies())
            if (e != null && e.renderer != null && !e.IsDeadOrDyingNextFrame()) { var far = (V3)e.transform.position - me; near.Add((V3.Dot(far, far), e)); }
        near.Sort((a, b) => a.d.CompareTo(b.d));

        float now = Time.time;
        for (int i = 0; i < near.Count && i < CrowdLimit; i++)
        {
            var e = near[i].e;
            int id = e.GetInstanceID();
            if (!doubles.TryGetValue(id, out var d) || d.Go == null)
            {
                var go = new GameObject("Apex costume") { layer = e.renderer.gameObject.layer };
                d = doubles[id] = new Double { Enemy = e, Go = go, Filter = go.AddComponent<MeshFilter>(), Renderer = go.AddComponent<MeshRenderer>() };
            }
            if (d.Filter.sharedMesh != model.Whole) { d.Filter.sharedMesh = model.Whole; d.Renderer.sharedMaterial = look; }
            d.Used = true;
            if (!d.Go.activeSelf) d.Go.SetActive(true);
            e.renderer.enabled = false;
            float hop = MathF.Abs(MathF.Sin(now * 7f + id)), scale = MathF.Max(0.5f, e.GetHeight()) / model.Height;
            V3 feet = e.GetFeetPosition(); feet.y += hop * 0.25f * scale;
            d.Go.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, e.transform.eulerAngles.y, MathF.Sin(now * 7f + id) * 9f));
            d.Go.transform.localScale = new V3(scale, scale, scale);
        }

        foreach (var d in doubles.Values)
            if (!d.Used && d.Go != null && d.Go.activeSelf) Undress(d);
    }

    static void Undress(Double d)
    {
        d.Go.SetActive(false);
        if (d.Enemy != null && d.Enemy.renderer != null) d.Enemy.renderer.enabled = true;
    }

    static void ClearCrowd()
    {
        foreach (var d in doubles.Values)
        {
            if (d.Go == null) continue;
            Undress(d);
            UnityEngine.Object.Destroy(d.Go);
        }
        doubles.Clear();
        crowdOn = false;
    }
}
