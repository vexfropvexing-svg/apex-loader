using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ApexMods;

/// <summary>One of our models: a crown, a wing, a pet.</summary>
sealed class Thing
{
    public sealed class Part
    {
        public string Name, Parent;
        public V3 Pivot;
        public Mesh Mesh;
        public bool Solid, Light;                    // which of its two surfaces it has
        internal float[] Raw; internal ushort[] Color; internal int[] Dark, Bright;
    }
    public string Id, Title;
    public readonly List<Part> Parts = new();
}

/// <summary>Reads apex.art while the game starts and hands the graphics card one piece per frame, so nothing ever has to be drawn or loaded when the menu opens.</summary>
static unsafe class Art
{
    sealed class Piece { public string Name; public int W, H, Size; public byte Flags; public byte* Data; }
    struct Paint { public Tone Tone; public float Fade; public bool Bright; public Color32 Plain; }
    const int Mips = 1, Clamp = 2, Cover = 8, Mirror = 16;

    public static readonly Dictionary<string, Texture2D> Tex = new();
    public static readonly Dictionary<string, Uv> Spot = new();       // where each shape and picture is on its sheet
    public static readonly Dictionary<string, Thing> Things = new();
    public static int LedgeTop;
    /// <summary>Everything is on the graphics card.</summary>
    public static bool Ready { get; private set; }
    /// <summary>The file is missing or broken.</summary>
    public static bool Failed { get; private set; }

    public static Material Fx, Toon;
    static readonly ConcurrentQueue<Action> uploads = new();
    static readonly List<Paint> paints = new();
    static volatile bool read;
    static Texture2D palette;
    const int PaletteSide = 64;           // 64 x 64 colors, 4 x 4 pixels each

    // ---------- Reading, on its own thread ----------

    public static void Begin(string path)
    {
        if (!File.Exists(path)) { Failed = true; Plugin.Log.LogError($"{path} is missing"); return; }
        new Thread(() =>
        {
            try { Read(path); }
            catch (Exception e) { Failed = true; Plugin.Log.LogError($"Art: {e}"); }
            finally { read = true; }
        }) { IsBackground = true, Name = "Apex art", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
    }

    static string Words(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

    static void Read(string path)
    {
        using var r = new BinaryReader(new BufferedStream(File.OpenRead(path), 1 << 20));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "APX4") throw new InvalidDataException("not an art file");
        int textures = r.ReadInt32(), models = r.ReadInt32();
        foreach (var line in Words(r).Split('\n'))
        {
            var w = line.Split(' ');
            if (w.Length < 7) continue;
            int x = int.Parse(w[1]), y = int.Parse(w[2]), a = int.Parse(w[3]), b = int.Parse(w[4]);
            if (w[0] == "ledge-top") LedgeTop = x; else Spot[w[0]] = Uv.Px(x, y, a, b, int.Parse(w[5]), int.Parse(w[6]), w[0].StartsWith("ui:") ? 0f : 0.5f);
        }
        Letters.Read(Words(r).Split('\n'));
        for (int i = 0; i < textures; i++)
        {
            var name = Words(r);
            int w = r.ReadInt32(), h = r.ReadInt32(), n = r.ReadInt32();
            byte flags = r.ReadByte();
            var raw = Block(r);
            for (int k = w * n; k < raw.Length; k++) raw[k] += raw[k - w * n];     // rows are stored as differences
            var piece = new Piece { Name = name, W = w, H = h, Flags = flags };
            for (int a = w, b = h; ; a = Math.Max(1, a / 2), b = Math.Max(1, b / 2)) { piece.Size += a * b * 4; if ((flags & Mips) == 0 || a == 1 && b == 1) break; }
            piece.Data = (byte*)NativeMemory.Alloc((nuint)piece.Size);
            fixed (byte* from = raw)
            {
                if (n == 4) Buffer.MemoryCopy(from, piece.Data, piece.Size, raw.Length);
                else for (int k = 0; k < raw.Length; k++) { byte v = from[k]; byte* q = piece.Data + k * 4; q[0] = q[1] = q[2] = v; q[3] = 0; }     // pure light
            }
            if ((flags & Mips) != 0) Shrink(piece.Data, w, h);
            if ((flags & Cover) != 0)
            {
                // White shapes and letters: the hidden share is worked out in linear light, so edges look like in a browser
                var table = new byte[256];
                for (int k = 0; k < 256; k++) table[k] = (byte)MathF.Round(Tone.Lin(k / 255f) * 255f);
                for (byte* q = piece.Data, end = q + piece.Size; q < end; q += 4) q[3] = table[q[0]];
            }
            uploads.Enqueue(() => Upload(piece));
        }
        for (int i = 0; i < models; i++) ReadModels(Block(r));
        uploads.Enqueue(MakePalette);
    }

    static byte[] Block(BinaryReader r)
    {
        var raw = new byte[r.ReadInt32()];
        using var z = new DeflateStream(new MemoryStream(r.ReadBytes(r.ReadInt32())), CompressionMode.Decompress);
        for (int at = 0; at < raw.Length;) { int n = z.Read(raw, at, raw.Length - at); if (n == 0) throw new EndOfStreamException(); at += n; }
        return raw;
    }

    /// <summary>Half the size, again and again, for pictures that are shown small.</summary>
    static void Shrink(byte* from, int w, int h)
    {
        while (w > 1 || h > 1)
        {
            int a = Math.Max(1, w / 2), b = Math.Max(1, h / 2), dx = w > 1 ? 4 : 0, dy = h > 1 ? w * 4 : 0;
            byte* to = from + w * h * 4;
            for (int y = 0; y < b; y++)
                for (int x = 0; x < a; x++)
                {
                    byte* s = from + (y * (h > 1 ? 2 : 1) * w + x * (w > 1 ? 2 : 1)) * 4; byte* t = to + (y * a + x) * 4;
                    for (int k = 0; k < 4; k++) t[k] = (byte)((s[k] + s[k + dx] + s[k + dy] + s[k + dx + dy] + 2) >> 2);
                }
            from = to; w = a; h = b;
        }
    }

    static void ReadModels(byte[] data)
    {
        using var r = new BinaryReader(new MemoryStream(data));
        int count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var thing = new Thing { Id = Words(r), Title = Words(r) };
            int colors = r.ReadInt32(), first = paints.Count;
            for (int k = 0; k < colors; k++)
            {
                byte a = r.ReadByte(), b = r.ReadByte(), c = r.ReadByte(), glow = r.ReadByte(), alpha = r.ReadByte();
                paints.Add(new Paint { Tone = Tone.Hex(a << 16 | b << 8 | c, glow > 0 ? glow / 10f : 1f), Fade = alpha / 255f, Bright = glow > 0 || alpha < 255, Plain = new Color32 { r = a, g = b, b = c, a = 255 } });
            }
            int parts = r.ReadInt32();
            for (int p = 0; p < parts; p++)
            {
                var part = new Thing.Part { Name = Words(r), Parent = Words(r), Pivot = new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
                int nv = r.ReadInt32(), solid = r.ReadInt32(), glow = r.ReadInt32(), soft = r.ReadInt32();
                part.Raw = new float[nv * 6]; Buffer.BlockCopy(r.ReadBytes(nv * 24), 0, part.Raw, 0, nv * 24);
                part.Color = new ushort[nv]; var ids = r.ReadBytes(nv); for (int k = 0; k < nv; k++) part.Color[k] = (ushort)(first + ids[k]);
                part.Dark = new int[solid]; Buffer.BlockCopy(r.ReadBytes(solid * 4), 0, part.Dark, 0, solid * 4);
                part.Bright = new int[glow + soft]; Buffer.BlockCopy(r.ReadBytes(part.Bright.Length * 4), 0, part.Bright, 0, part.Bright.Length * 4);
                part.Solid = solid > 0; part.Light = part.Bright.Length > 0;
                thing.Parts.Add(part);
            }
            uploads.Enqueue(() => MakeMeshes(thing));
        }
    }

    // ---------- Uploading, a little every frame ----------

    /// <summary>Does the next piece of work. True once everything is there.</summary>
    public static bool Next()
    {
        if (Ready || Failed) return true;
        if (uploads.TryDequeue(out var work)) { work(); return false; }
        if (!read) return false;
        Fx = Light(Tex["fx"], 3100);
        Ready = true;
        return true;
    }

    /// <summary>For someone who opens the menu before it is ready.</summary>
    public static void Finish() { while (!Next()) if (uploads.IsEmpty && !read) Thread.Sleep(1); }

    static void Upload(Piece p)
    {
        bool mips = (p.Flags & Mips) != 0;
        var tex = new Texture2D(p.W, p.H, TextureFormat.RGBA32, mips, false)
        {
            name = "Apex " + p.Name, hideFlags = HideFlags.HideAndDontSave, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear,
            wrapModeU = (p.Flags & Mirror) != 0 ? TextureWrapMode.Mirror : (p.Flags & Clamp) != 0 ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp,
        };
        // Letters and icons are painted at twice their size, half of that is what a screen of 1080 lines shows
        tex.mipMapBias = (p.Flags & Cover) != 0 || p.Name == "icons" ? -1f : p.Name == "pics" ? -0.6f : 0f;
        tex.LoadRawTextureData((IntPtr)p.Data, p.Size);
        tex.Apply(false, true);
        NativeMemory.Free(p.Data);
        Tex[p.Name] = tex;
    }

    static void MakePalette()
    {
        int side = PaletteSide * 4;
        var px = (Color32*)NativeMemory.Alloc((nuint)(side * side * 4));
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++) { int i = y / 4 * PaletteSide + x / 4; px[y * side + x] = i < paints.Count ? paints[i].Plain : new Color32 { r = 255, g = 0, b = 255, a = 255 }; }
        palette = new Texture2D(side, side, TextureFormat.RGBA32, false, false) { name = "Apex palette", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        palette.LoadRawTextureData((IntPtr)px, side * side * 4);
        palette.Apply(false, true);
        NativeMemory.Free(px);
    }

    static void MakeMeshes(Thing thing)
    {
        var white = FxSprites.At(Spr.Square); float wu = (white.u0 + white.u1) / 2, wv = (white.v0 + white.v1) / 2;
        foreach (var part in thing.Parts)
        {
            int n = part.Color.Length;
            var pos = new Il2CppStructArray<Vector3>(n); var nrm = new Il2CppStructArray<Vector3>(n); var col = new Il2CppStructArray<Color>(n); var uv = new Il2CppStructArray<Vector2>(n);
            float* p = (float*)Sheet.At(pos), q = (float*)Sheet.At(nrm), c = (float*)Sheet.At(col), u = (float*)Sheet.At(uv);
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 3; k++) { p[i * 3 + k] = part.Raw[i * 6 + k]; q[i * 3 + k] = part.Raw[i * 6 + 3 + k]; }
                int id = part.Color[i]; var paint = paints[id];
                if (paint.Bright) { Sheet.Put(c + i * 4, paint.Tone, paint.Fade, 1f); u[i * 2] = wu; u[i * 2 + 1] = wv; }
                else { c[i * 4] = c[i * 4 + 1] = c[i * 4 + 2] = c[i * 4 + 3] = 1f; u[i * 2] = (id % PaletteSide + 0.5f) / PaletteSide; u[i * 2 + 1] = (id / PaletteSide + 0.5f) / PaletteSide; }
            }
            var mesh = new Mesh { name = thing.Id + "." + part.Name, hideFlags = HideFlags.HideAndDontSave, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetColors(col); mesh.SetUVs(0, uv);
            mesh.subMeshCount = (part.Solid ? 1 : 0) + (part.Light ? 1 : 0);
            int sub = 0;
            if (part.Solid) mesh.SetIndices((Il2CppStructArray<int>)part.Dark, MeshTopology.Triangles, sub++);
            if (part.Light) mesh.SetIndices((Il2CppStructArray<int>)part.Bright, MeshTopology.Triangles, sub);
            mesh.RecalculateBounds();
            part.Mesh = mesh;
            part.Raw = null; part.Color = null; part.Dark = part.Bright = null;
        }
        Things[thing.Id] = thing;
    }

    // ---------- Materials ----------

    /// <summary>Draws light: a color above 1 glows, and every quad says for itself how much of what is behind it stays visible.</summary>
    public static Material Light(Texture tex, int queue) =>
        new(Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply")) { mainTexture = tex, renderQueue = queue, hideFlags = HideFlags.HideAndDontSave };

    /// <summary>The game's own look for characters with our colors, so light, shadow and ink lines match everything else.</summary>
    public static Material ToonFrom(Material source, Texture picture, float ink = 0.3f)
    {
        var m = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        m.mainTexture = picture; m.mainTextureScale = Vector2.one; m.mainTextureOffset = Vector2.zero;
        if (m.HasProperty("_AlbedoMap")) m.SetTexture("_AlbedoMap", picture);
        if (m.HasProperty("_AlbedoColor")) m.SetColor("_AlbedoColor", Color.white);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        if (m.HasProperty("_OutlineSize")) m.SetFloat("_OutlineSize", 50f * ink);
        return m;
    }

    /// <summary>Needs a character of the game to copy from, so it comes last.</summary>
    public static bool EnsureToon()
    {
        if (Toon != null) return true;
        var data = DataManager.Instance == null ? null : DataManager.Instance.unsortedCharacterData;
        if (data == null || palette == null) return false;
        foreach (var c in data)
        {
            var skin = c.prefab == null ? null : c.prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || skin.sharedMaterial == null || !skin.sharedMaterial.HasProperty("_OutlineSize")) continue;
            Toon = ToonFrom(skin.sharedMaterial, palette);
            return true;
        }
        return false;
    }
}

/// <summary>A model standing in the world, with parts that can move.</summary>
sealed class Prop
{
    public readonly GameObject Go;
    public readonly Transform T;
    readonly Dictionary<string, (Transform t, V3 pivot, V3 rest)> parts = new();
    readonly List<MeshRenderer> looks = new();

    public Prop(string id, int layer, Transform parent = null)
    {
        Go = new GameObject("Apex " + id) { layer = layer };
        T = Go.transform;
        if (parent != null) T.SetParent(parent, false); else UnityEngine.Object.DontDestroyOnLoad(Go);
        if (!Art.Things.TryGetValue(id, out var thing)) return;
        foreach (var part in thing.Parts)
        {
            var go = new GameObject(part.Name) { layer = layer };
            var up = part.Parent != "" && parts.TryGetValue(part.Parent, out var above) ? above : (T, default, default);
            var rest = part.Pivot - up.pivot;
            go.transform.SetParent(up.t, false);
            go.transform.localPosition = rest;
            go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterials = part.Solid && part.Light ? new[] { Art.Toon, Art.Fx } : new[] { part.Solid ? Art.Toon : Art.Fx };
            if (!part.Solid) look.shadowCastingMode = ShadowCastingMode.Off;
            looks.Add(look);
            parts[part.Name] = (go.transform, part.Pivot, rest);
        }
    }

    public Transform this[string part] => parts.TryGetValue(part, out var p) ? p.t : T;
    public bool Has(string part) => parts.ContainsKey(part);
    public bool Alive => Go != null;
    public void Turn(string part, float x, float y, float z) { if (parts.TryGetValue(part, out var p)) p.t.localRotation = Quaternion.Euler(x, y, z); }
    public void Set(string part, V3 at) { if (parts.TryGetValue(part, out var p)) p.t.localPosition = at; }
    public void Lift(string part, V3 by) { if (parts.TryGetValue(part, out var p)) p.t.localPosition = p.rest + by; }
    public void Put(V3 at, Quaternion turn, float scale) { T.SetPositionAndRotation(at, turn); Scale(scale); }
    public void Scale(float scale) { Vector3 s = default; s.x = s.y = s.z = scale; T.localScale = s; }
    public void Show(bool on) { if (Go != null && Go.activeSelf != on) Go.SetActive(on); }
    public void Kill() { if (Go != null) UnityEngine.Object.Destroy(Go); }
}
