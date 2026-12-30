using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ApexMods;

/// <summary>Own positions. Every operation on the game's Vector3 is a slow call into the game, these are not.</summary>
struct V3
{
    public float x, y, z;
    public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    public static readonly V3 Up = new(0, 1, 0);
    public static V3 operator +(V3 a, V3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static V3 operator -(V3 a, V3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static V3 operator -(V3 a) => new(-a.x, -a.y, -a.z);
    public static V3 operator *(V3 a, float k) => new(a.x * k, a.y * k, a.z * k);
    public static float Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    public static V3 Cross(V3 a, V3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    public static V3 Lerp(V3 a, V3 b, float t) => new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    public float Length => MathF.Sqrt(x * x + y * y + z * z);
    public float Flat => MathF.Sqrt(x * x + z * z);
    public V3 Unit { get { float l = Length; return l < 1e-6f ? default : this * (1f / l); } }
    /// <summary>Turned around the upright axis.</summary>
    public V3 Turn(float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new V3(x * c + z * s, y, z * c - x * s); }
    public static implicit operator V3(Vector3 v) => new(v.x, v.y, v.z);
    public static implicit operator Vector3(V3 v) { Vector3 r = default; r.x = v.x; r.y = v.y; r.z = v.z; return r; }
}

/// <summary>A color as light, the way the graphics card counts. Above 1 it glows.</summary>
struct Tone
{
    public float r, g, b;
    public Tone(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
    public static readonly Tone White = new(1, 1, 1), Black = default;
    public static float Lin(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
    static float Screen(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;
    public static Tone Hex(int v, float glow = 1f) => new Tone(Lin((v >> 16 & 255) / 255f), Lin((v >> 8 & 255) / 255f), Lin((v & 255) / 255f)) * glow;
    public static Tone Of(Color c) => new(Lin(c.r), Lin(c.g), Lin(c.b));
    public Color ToColor(float a = 1f) { Color c = default; c.r = Screen(MathF.Min(1f, r)); c.g = Screen(MathF.Min(1f, g)); c.b = Screen(MathF.Min(1f, b)); c.a = a; return c; }
    public static Tone Hue(float h, float s = 1f, float glow = 1f)
    {
        h = (h - MathF.Floor(h)) * 6f;
        float F(float n) { float k = (n + h) % 6f; return 1f - s * Math.Clamp(MathF.Min(k, 4f - k), 0f, 1f); }
        return new Tone(Lin(F(5)), Lin(F(3)), Lin(F(1))) * glow;
    }
    public static Tone operator *(Tone a, float k) => new(a.r * k, a.g * k, a.b * k);
    public static Tone operator *(Tone a, Tone b) => new(a.r * b.r, a.g * b.g, a.b * b.b);
    public static Tone operator +(Tone a, Tone b) => new(a.r + b.r, a.g + b.g, a.b + b.b);
    public static Tone Lerp(Tone a, Tone b, float t) => new(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
}

/// <summary>A place on a texture, 0 to 1, v counted from the bottom.</summary>
struct Uv
{
    public float u0, v0, u1, v1;
    public Uv(float u0, float v0, float u1, float v1) { this.u0 = u0; this.v0 = v0; this.u1 = u1; this.v1 = v1; }
    /// <summary>From pixels counted from the top left corner.</summary>
    public static Uv Px(float x, float y, float w, float h, float W, float H, float inset = 0.5f) =>
        new((x + inset) / W, 1f - (y + h - inset) / H, (x + w - inset) / W, 1f - (y + inset) / H);
    public Uv Part(float x0, float y0, float x1, float y1) => new(u0 + (u1 - u0) * x0, v1 + (v0 - v1) * y1, u0 + (u1 - u0) * x1, v1 + (v0 - v1) * y0);
}

static class Num
{
    static uint seed = 88172645;
    /// <summary>Quick dice, 0 to 1.</summary>
    public static float Roll() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / 16777216f; }
    public static float Roll(float a, float b) => a + (b - a) * Roll();
    public static int Pick(int n) => Math.Min(n - 1, (int)(Roll() * n));
    public static V3 Ball() { float z = Roll(-1, 1), a = Roll(0, 6.2832f), r = MathF.Sqrt(1 - z * z); return new V3(MathF.Cos(a) * r, z, MathF.Sin(a) * r); }
    public static V3 Round(float a, float r = 1f) => new(MathF.Sin(a) * r, 0, MathF.Cos(a) * r);
    public static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Step(float a, float b, float v) { v = Clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    public static float Out(float v) { v = 1f - Clamp(v); return 1f - v * v * v; }
    /// <summary>Shoots a little past the end and comes back.</summary>
    public static float Back(float v) { v = Clamp(v) - 1f; return 1f + 2.4f * v * v * v + 1.4f * v * v; }
    public static float Toward(float from, float to, float speed, float dt) => from + (to - from) * (1f - MathF.Exp(-speed * dt));
    public static float Move(float from, float to, float step) => from < to ? MathF.Min(to, from + step) : MathF.Max(to, from - step);
}

/// <summary>A mesh made of quads that is written anew every frame, straight into the game's memory. One of these costs next to nothing.</summary>
sealed unsafe class Sheet
{
    const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
    const int Block = 64;       // the size only changes in steps, so the buffers on the graphics card stay

    public readonly GameObject Go;
    public readonly MeshRenderer Look;
    public int Count { get; private set; }
    readonly Mesh mesh;
    readonly int most;
    readonly Il2CppStructArray<Vector3> pos;
    readonly Il2CppStructArray<Color> col;
    readonly Il2CppStructArray<Vector2> uv;
    readonly Il2CppStructArray<int> idx;
    readonly float* p, c, u;
    int shown;

    public static T* At<T>(Il2CppStructArray<T> a) where T : unmanaged => (T*)IntPtr.Add(a.Pointer, 4 * IntPtr.Size);

    public Sheet(string name, int most, Material material, int layer, int order, Transform parent = null)
    {
        this.most = most = (most + Block - 1) / Block * Block;
        pos = new Il2CppStructArray<Vector3>(most * 4); col = new Il2CppStructArray<Color>(most * 4); uv = new Il2CppStructArray<Vector2>(most * 4); idx = new Il2CppStructArray<int>(most * 6);
        p = (float*)At(pos); c = (float*)At(col); u = (float*)At(uv);
        int* t = At(idx);
        for (int q = 0; q < most; q++) { int a = q * 4, b = q * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3; }
        mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, indexFormat = most > 16000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.MarkDynamic();
        Go = new GameObject(name) { layer = layer };
        if (parent != null) Go.transform.SetParent(parent, false); else UnityEngine.Object.DontDestroyOnLoad(Go);
        Go.AddComponent<MeshFilter>().sharedMesh = mesh;
        Look = Go.AddComponent<MeshRenderer>();
        Look.sharedMaterial = material;
        Look.sortingOrder = order;
        Look.shadowCastingMode = ShadowCastingMode.Off;
        Look.receiveShadows = false;
        Look.lightProbeUsage = LightProbeUsage.Off;
        Look.reflectionProbeUsage = ReflectionProbeUsage.Off;
        Look.enabled = false;
    }

    /// <summary>Corners from the top left, clockwise. cover 1 hides what is behind, 0 only adds light.</summary>
    public void Quad(V3 a, V3 b, V3 cc, V3 d, Uv r, Tone tone, float fade, float cover = 1f) => Quad(a, b, cc, d, r, tone, tone, fade, fade, cover);

    public void Quad(V3 a, V3 b, V3 cc, V3 d, Uv r, Tone top, Tone low, float fadeTop, float fadeLow, float cover = 1f)
    {
        if (Count >= most || fadeTop <= 0.002f && fadeLow <= 0.002f) return;
        int i = Count++ * 4;
        float* v = p + i * 3;
        v[0] = a.x; v[1] = a.y; v[2] = a.z; v[3] = b.x; v[4] = b.y; v[5] = b.z; v[6] = cc.x; v[7] = cc.y; v[8] = cc.z; v[9] = d.x; v[10] = d.y; v[11] = d.z;
        float* t = u + i * 2;
        t[0] = r.u0; t[1] = r.v1; t[2] = r.u1; t[3] = r.v1; t[4] = r.u1; t[5] = r.v0; t[6] = r.u0; t[7] = r.v0;
        float* k = c + i * 4;
        Put(k, top, fadeTop, cover); k[4] = k[0]; k[5] = k[1]; k[6] = k[2]; k[7] = k[3];
        Put(k + 8, low, fadeLow, cover); k[12] = k[8]; k[13] = k[9]; k[14] = k[10]; k[15] = k[11];
    }

    /// <summary>Any four corners, each with its own place on the picture.</summary>
    public void Free(V3 a, V3 b, V3 cc, V3 d, (float u, float v) ta, (float u, float v) tb, (float u, float v) tc, (float u, float v) td, Tone tone, float fade, float cover = 1f)
    {
        if (Count >= most || fade <= 0.002f) return;
        float* t = u + Count * 8;
        Quad(a, b, cc, d, default, tone, tone, fade, fade, cover);
        t[0] = ta.u; t[1] = ta.v; t[2] = tb.u; t[3] = tb.v; t[4] = tc.u; t[5] = tc.v; t[6] = td.u; t[7] = td.v;
    }

    /// <summary>The shader multiplies the color with alpha once and alpha with itself, so both are given as roots.</summary>
    public static void Put(float* k, Tone t, float fade, float cover)
    {
        if (fade < 0f) fade = 0f;
        float a = MathF.Max(0.02f, MathF.Sqrt(fade * cover)), m = fade / a;
        k[0] = t.r * m; k[1] = t.g * m; k[2] = t.b * m; k[3] = a;
    }

    /// <summary>Hands everything drawn since the last call to the game.</summary>
    public void Show()
    {
        bool any = Count > 0;
        if (Look.enabled != any) Look.enabled = any;
        if (!any) return;
        int n = (Count + Block - 1) / Block * Block;
        if (n < shown && n * 3 > shown) n = shown;          // a bit less is not worth new buffers
        for (float* v = p + Count * 12, end = p + n * 12; v < end; v++) *v = 0f;
        if (n < shown) Size(n);                             // the triangles may never ask for corners that are gone
        mesh.SetVertices(pos, 0, n * 4, Quiet);
        mesh.SetColors(col, 0, n * 4, Quiet);
        mesh.SetUVs(0, uv, 0, n * 4, Quiet);
        if (n > shown) Size(n);
        Count = 0;
    }

    void Size(int n) { mesh.SetIndices(idx, 0, n * 6, MeshTopology.Triangles, 0, false, 0); mesh.bounds = Everywhere; shown = n; }

    public void Hide() { Count = 0; if (Look.enabled) Look.enabled = false; }

    public static readonly Bounds Everywhere = new(Vector3.zero, Vector3.one * 20000f);
}
