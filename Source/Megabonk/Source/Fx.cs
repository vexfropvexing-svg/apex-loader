using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexMods;

/// <summary>The pictures on the effects sheet, in the order they are painted there.</summary>
enum Spr
{
    Glow, Core, Spark, Star, Flake, Heart, Puff, Puff2, Flame, Streak, Ring, Wave, Flame2, Slash, Shard, Square, Coin, Bubble, Note, Petal, Cloud, Foot, Bolt, Beam, Drop, Bill, Dust, Flame3, Feather, Ember, SmokeRing, Skull,
    Bonk, Pow, Bam, Oof, Zap, Yeet, Ko, Crack, Rays, Electric, Swirl, Reticle, Rune, FrostRing, Moon, Crackle,
}

static class FxSprites
{
    static readonly Uv[] all = Make();
    public static Uv At(Spr s) => all[(int)s];
    public static readonly Uv White = At(Spr.Square).Part(0.45f, 0.45f, 0.55f, 0.55f);

    static Uv[] Make()
    {
        var a = new Uv[48];
        for (int i = 0; i < 32; i++) a[i] = Uv.Px(i % 8 * 128, i / 8 * 128, 128, 128, 2048, 1024, 1f);
        for (int i = 0; i < 8; i++) a[32 + i] = Uv.Px(i % 4 * 256, 512 + i / 4 * 128, 256, 128, 2048, 1024, 1f);
        for (int i = 0; i < 4; i++) a[40 + i] = Uv.Px(i * 256, 768, 256, 256, 2048, 1024, 1f);
        for (int i = 0; i < 4; i++) a[44 + i] = Uv.Px(1024 + i % 2 * 512, i / 2 * 512, 512, 512, 2048, 1024, 1f);
        return a;
    }
}

/// <summary>Facing the viewer, stretched along its flight, flat on the ground, or standing upright.</summary>
enum How : byte { Face, Fly, Floor, Stand }

/// <summary>One little thing that flies around. Sizes and speeds are meters for a person of 1.8 m.</summary>
struct Bit
{
    public V3 p, v;
    public float age, life, size, grow, wide, turn, spin, drag, pull, follow, rise, fall, fade, cover, sway, seed;
    public Tone a, b;
    public Spr spr;
    public How how;
}

/// <summary>Who looks, and from where.</summary>
struct Eye
{
    public V3 At, Right, Up, Ahead;
    public static Eye Of(Transform t) => new() { At = t.position, Right = t.right, Up = t.up, Ahead = t.forward };
}

/// <summary>A small world of effects: the game itself, the stage in the menu, or the inside of one tile.</summary>
sealed class Field
{
    readonly Bit[] bits;
    int n;
    Bit trash;
    readonly List<(float age, float life, Action<float> draw)> acts = new();
    readonly Sheet front, back;

    /// <summary>World units in one meter.</summary>
    public float K = 1f;
    public Eye Eye;
    /// <summary>How far the person moved this frame, and how the ground slides by when somebody runs on the spot.</summary>
    public V3 Carry, Slide;

    // Inside a tile of the menu
    public bool Window, AllBehind;
    public float X, Y, Zoom, Fade = 1f;
    public float X0, Y0, X1, Y1;                      // nothing is drawn outside of these edges

    public int Count => n;

    public Field(int most, Sheet front, Sheet back = null) { bits = new Bit[most]; this.front = front; this.back = back; }

    public void Clear() { n = 0; acts.Clear(); }

    // ---------- Things that fly ----------

    /// <summary>Adds one and hands it out, so the caller can change how it flies.</summary>
    public ref Bit Add(Spr spr, V3 at, float life, float size, Tone tone, float fade = 1f, float cover = 0f)
    {
        if (n >= bits.Length) { trash = default; trash.life = 1f; return ref trash; }
        ref var b = ref bits[n++];
        b = default;
        if (spr == Spr.Flame) spr = Num.Pick(3) switch { 0 => Spr.Flame, 1 => Spr.Flame2, _ => Spr.Flame3 };      // so no two look the same
        b.spr = spr; b.p = at; b.life = life; b.size = size; b.a = b.b = tone; b.fade = fade; b.cover = cover;
        b.grow = b.wide = 1f; b.rise = 0.12f; b.fall = 0.45f; b.seed = Num.Roll();
        return ref b;
    }

    /// <summary>Draws something every frame for a while. Gets 0 at the start and 1 at the end.</summary>
    public void During(float seconds, Action<float> draw) { if (acts.Count < 60) acts.Add((0f, seconds, draw)); }

    public void Step(float dt)
    {
        float m = K * dt; V3 slide = Slide * dt; int kept = 0;
        for (int i = 0; i < n; i++)
        {
            ref var b = ref bits[i];
            b.age += dt;
            if (b.age >= b.life) continue;
            b.v.y -= b.pull * dt;
            if (b.drag > 0f) b.v = b.v * MathF.Exp(-b.drag * dt);
            b.p = b.p + b.v * m + Carry * b.follow + slide * (1f - b.follow);
            b.turn += b.spin * dt;
            if (kept != i) bits[kept] = b;
            kept++;
        }
        n = kept;
        for (int i = acts.Count - 1; i >= 0; i--)
        {
            var a = acts[i]; a.age += dt;
            if (a.age >= a.life) acts.RemoveAt(i); else acts[i] = a;
        }
    }

    /// <summary>Puts everything on the sheet. The sheet still has to be shown.</summary>
    public void Draw()
    {
        for (int i = 0; i < acts.Count; i++) acts[i].draw(acts[i].age / acts[i].life);
        for (int i = 0; i < n; i++)
        {
            ref var b = ref bits[i];
            float t = b.age / b.life, fade = b.fade;
            if (t < b.rise) fade *= t / b.rise;
            if (t > 1f - b.fall) fade *= (1f - t) / b.fall;
            if (fade < 0.004f) continue;
            float s = b.size * (1f + (b.grow - 1f) * (1f - (1f - t) * (1f - t))) * K * 0.5f;
            var at = b.p;
            if (b.sway != 0f) at += Eye.Right * (MathF.Sin(b.age * 5f + b.seed * 6.28f) * b.sway * K);
            var tone = Tone.Lerp(b.a, b.b, t);
            switch (b.how)
            {
                case How.Face: Spin(b.spr, at, Eye.Right, Eye.Up, s * b.wide, s, b.turn, tone, fade, b.cover); break;
                case How.Floor: Spin(b.spr, at, new V3(1, 0, 0), new V3(0, 0, 1), s * b.wide, s, b.turn, tone, fade, b.cover); break;
                case How.Fly:
                {
                    var u = b.v.Unit; var r = V3.Cross(u, Eye.Ahead).Unit;
                    V3 w = r * s, l = u * (s * b.wide);      // the streak is painted lying down, everything else standing up
                    if (b.spr == Spr.Streak) Quad(at - l + w, at + l + w, at + l - w, at - l - w, FxSprites.At(b.spr), tone, tone, fade, fade, b.cover, at);
                    else Quad(at - w + l, at + w + l, at + w - l, at - w - l, FxSprites.At(b.spr), tone, tone, fade, fade, b.cover, at);
                    break;
                }
                case How.Stand:
                {
                    // Grows out of the ground
                    float up = MathF.Min(1f, t / MathF.Max(0.01f, b.rise)); up = Num.Back(up);
                    var r = Side(at) * (s * b.wide); var h = new V3(MathF.Sin(b.turn) * s * 2f * up, MathF.Cos(b.turn) * s * 2f * up, 0f);
                    Quad(at - r + h, at + r + h, at + r, at - r, FxSprites.At(b.spr), tone, tone, b.fade * (t > 1f - b.fall ? (1f - t) / b.fall : 1f), fade, b.cover, at);
                    break;
                }
            }
        }
    }

    // ---------- Things drawn just for this frame ----------

    /// <summary>To the right as seen by the viewer, but level.</summary>
    V3 Side(V3 at) { var r = V3.Cross(V3.Up, Eye.Ahead); float l = r.Length; return l < 0.05f ? Eye.Right : r * (1f / l); }

    void Spin(Spr spr, V3 at, V3 right, V3 up, float w, float h, float turn, Tone tone, float fade, float cover)
    {
        float c = MathF.Cos(turn), s = MathF.Sin(turn);
        V3 r = (right * c + up * s) * w, u = (up * c - right * s) * h;
        Quad(at - r + u, at + r + u, at + r - u, at - r - u, FxSprites.At(spr), tone, tone, fade, fade, cover, at);
    }

    /// <summary>A picture facing the viewer. size is its height in meters.</summary>
    public void Face(Spr spr, V3 at, float size, Tone tone, float fade = 1f, float turn = 0f, float cover = 0f, float wide = 1f) => Spin(spr, at, Eye.Right, Eye.Up, size * wide * K * 0.5f, size * K * 0.5f, turn, tone, fade, cover);
    /// <summary>A picture flat on the ground.</summary>
    public void Floor(Spr spr, V3 at, float size, Tone tone, float fade = 1f, float turn = 0f, float cover = 0f) => Spin(spr, at + new V3(0, 0.03f * K, 0), new V3(1, 0, 0), new V3(0, 0, 1), size * K * 0.5f, size * K * 0.5f, turn, tone, fade, cover);
    /// <summary>A picture in any plane, u and v are half its sides in meters.</summary>
    public void Plane(Spr spr, V3 at, V3 u, V3 v, Tone tone, float fade = 1f, float cover = 0f)
    {
        u *= K; v *= K;
        Quad(at - u + v, at + u + v, at + u - v, at - u - v, FxSprites.At(spr), tone, tone, fade, fade, cover, at);
    }
    /// <summary>An upright picture that starts on the ground.</summary>
    public void Stand(Spr spr, V3 at, float wide, float high, Tone tone, float fadeTop, float fadeLow, float cover = 0f)
    {
        var r = Side(at) * (wide * 0.5f * K); var h = new V3(0, high * K, 0);
        Quad(at - r + h, at + r + h, at + r, at - r, FxSprites.At(spr), tone, tone, fadeTop, fadeLow, cover, at);
    }
    /// <summary>A line of light between two places.</summary>
    public void Line(V3 a, V3 b, float wide, Tone tone, float fade, float cover = 0f, Spr spr = Spr.Beam)
    {
        var u = (b - a).Unit; var r = V3.Cross(u, Eye.Ahead).Unit * (wide * 0.5f * K);
        Quad(b - r, b + r, a + r, a - r, FxSprites.At(spr).Part(0f, 0.4f, 1f, 0.6f), tone, tone, fade, fade, cover, a);
    }
    /// <summary>A crooked line that looks different every time.</summary>
    public void Zap(V3 a, V3 b, float wide, float rough, Tone tone, float fade, int parts = 7)
    {
        var last = a; var d = b - a; float l = d.Length * rough;
        for (int i = 1; i <= parts; i++)
        {
            var next = a + d * (i / (float)parts);
            if (i < parts) next += Num.Ball() * l;
            Line(last, next, wide * 3f, tone * 0.5f, fade * 0.5f); Line(last, next, wide, Tone.White * 1.6f, fade);
            last = next;
        }
    }
    /// <summary>A soft dark spot on the ground. The light pictures can only make things brighter.</summary>
    public void Shade(V3 at, float size, float fade, Tone tone = default) => Soft(at + new V3(0, 0.025f * K, 0), new V3(size * 0.5f * K, 0, 0), new V3(0, 0, size * 0.5f * K), tone, fade);
    /// <summary>A soft dark spot that faces the viewer.</summary>
    public void Dark(V3 at, float size, float fade, Tone tone = default) => Soft(at, Eye.Right * (size * 0.5f * K), Eye.Up * (size * 0.5f * K), tone, fade);

    void Soft(V3 at, V3 u, V3 v, Tone tone, float fade)
    {
        const int Parts = 14;
        for (int i = 0; i < Parts; i++)
        {
            float a = i * 6.28319f / Parts, b = (i + 1) * 6.28319f / Parts;
            V3 p = u * MathF.Sin(a) + v * MathF.Cos(a), q = u * MathF.Sin(b) + v * MathF.Cos(b);
            Quad(at, at, at + q * 0.55f, at + p * 0.55f, FxSprites.White, tone, tone, fade, fade * 0.72f, 1f, at);
            Quad(at + p * 0.55f, at + q * 0.55f, at + q, at + p, FxSprites.White, tone, tone, fade * 0.72f, 0f, 1f, at);
        }
    }

    /// <summary>One piece of a ribbon: a and b are its newer end, c and d the older one.</summary>
    public void Strip(V3 a, V3 b, V3 c, V3 d, Uv uv, Tone newer, Tone older, float fadeNew, float fadeOld, float cover) => Quad(a, b, c, d, uv, newer, older, fadeNew, fadeOld, cover, a);

    void Quad(V3 a, V3 b, V3 c, V3 d, Uv uv, Tone top, Tone low, float fadeTop, float fadeLow, float cover, V3 at)
    {
        if (!Window) { front.Quad(a, b, c, d, uv, top, low, fadeTop, fadeLow, cover); return; }
        var sheet = AllBehind || at.z > 0.03f || at.y < 0.12f ? back : front;
        var (ax, ay) = Spot(a); var (bx, by) = Spot(b); var (cx, cy) = Spot(c); var (dx, dy) = Spot(d);
        float x0 = MathF.Min(MathF.Min(ax, bx), MathF.Min(cx, dx)), x1 = MathF.Max(MathF.Max(ax, bx), MathF.Max(cx, dx)), y0 = MathF.Min(MathF.Min(ay, by), MathF.Min(cy, dy)), y1 = MathF.Max(MathF.Max(ay, by), MathF.Max(cy, dy));
        if (x1 <= X0 || x0 >= X1 || y1 <= Y0 || y0 >= Y1) return;
        if (x0 < X0 || x1 > X1 || y0 < Y0 || y1 > Y1)
        {
            if (MathF.Abs(ay - by) < 0.01f && MathF.Abs(cy - dy) < 0.01f && MathF.Abs(ax - dx) < 0.01f && MathF.Abs(bx - cx) < 0.01f && bx - ax > 0.01f && dy - ay > 0.01f)
            {
                // Upright pictures are cut off cleanly
                float w = bx - ax, h = dy - ay, l = MathF.Max(0f, (X0 - ax) / w), r = MathF.Min(1f, (X1 - ax) / w), t = MathF.Max(0f, (Y0 - ay) / h), e = MathF.Min(1f, (Y1 - ay) / h);
                uv = uv.Part(l, t, r, e); (top, low) = (Tone.Lerp(top, low, t), Tone.Lerp(top, low, e)); (fadeTop, fadeLow) = (Num.Lerp(fadeTop, fadeLow, t), Num.Lerp(fadeTop, fadeLow, e));
            }
            ax = Math.Clamp(ax, X0, X1); bx = Math.Clamp(bx, X0, X1); cx = Math.Clamp(cx, X0, X1); dx = Math.Clamp(dx, X0, X1);
            ay = Math.Clamp(ay, Y0, Y1); by = Math.Clamp(by, Y0, Y1); cy = Math.Clamp(cy, Y0, Y1); dy = Math.Clamp(dy, Y0, Y1);
        }
        float near = Fade * Ui.Fade * Ui.Near((y0 + y1) / 2f);
        sheet.Quad(Ui.Spot(ax, ay), Ui.Spot(bx, by), Ui.Spot(cx, cy), Ui.Spot(dx, dy), uv, top, low, fadeTop * near, fadeLow * near, cover);
    }

    /// <summary>Where a place in a tile is on the screen.</summary>
    public (float x, float y) Spot(V3 p) => (X + V3.Dot(p, Eye.Right) * Zoom, Y - V3.Dot(p, Eye.Up) * Zoom);
}

/// <summary>The way somebody took, for everything that is left behind.</summary>
sealed class Trace
{
    public struct Dot { public V3 P, Side; public float Age; public bool Cut; }
    const int Most = 160;
    readonly Dot[] dots = new Dot[Most];
    int head = -1;
    public int Count { get; private set; }

    /// <summary>0 is where the person is now, higher numbers are older.</summary>
    public ref Dot this[int i] => ref dots[(head - i + Most * 2) % Most];

    public void Step(V3 at, float dt, V3 slide, float k)
    {
        for (int i = 0; i < Count; i++) { ref var d = ref this[i]; d.Age += dt; d.P += slide * dt; }
        while (Count > 0 && this[Count - 1].Age > 4f) Count--;
        if (Count == 0) { Push(at, false); Push(at, false); return; }
        ref var now = ref this[0]; ref var old = ref this[1];
        now.P = at; now.Age = 0f;
        var step = at - old.P; float far = step.Length;
        if (far > 9f * k) { Push(at, true); Push(at, false); return; }       // teleported
        var flat = new V3(step.z, 0, -step.x); if (flat.Length > 0.01f * k) now.Side = flat.Unit;
        if (far > 0.16f * k || old.Age > 0.06f && far > 0.02f * k) Push(at, false);
    }

    void Push(V3 at, bool cut) { var side = Count > 0 ? this[0].Side : new V3(1, 0, 0); head = (head + 1) % Most; dots[head] = new Dot { P = at, Side = side, Cut = cut }; if (Count < Most) Count++; }
    public void Clear() => Count = 0;
}

/// <summary>What an effect remembers between two frames.</summary>
sealed class Memo
{
    readonly float[] left = new float[10];
    public float T;                                   // seconds since it was put on
    public readonly List<Prop> Props = new();
    public float A, B;
    public int N;

    /// <summary>How many to add this frame for so many a second.</summary>
    public int Every(int slot, float perSecond, float dt) { left[slot] += perSecond * dt; int k = (int)left[slot]; left[slot] -= k; return Math.Min(k, 24); }
    /// <summary>True once every so many seconds.</summary>
    public bool Beat(int slot, float seconds, float dt) { left[slot] -= dt; if (left[slot] > 0f) return false; left[slot] = seconds; return true; }
    public void Kill() { foreach (var p in Props) p.Kill(); Props.Clear(); }
}

/// <summary>The person an effect belongs to, wherever that person stands.</summary>
sealed class Rig
{
    public V3 Feet, Last;
    public float Yaw;                                 // radians, 0 looks along +z
    public float K = 1f, Tall = 1.8f;                 // units per meter, height in meters
    public float Speed;                               // meters a second, level
    public bool Ground = true, Stepped, Left;
    public int Layer;
    public readonly Trace Trace = new();
    /// <summary>Leaves a copy of the person behind, if the place can do that.</summary>
    public Action<Tone, float> Copy;
    float walked;
    bool fresh = true;

    /// <summary>How far the person went since the last frame. Ask before Step.</summary>
    public V3 Moved => fresh ? default : Feet - Last;

    /// <summary>x to the right, y up, z ahead of the person, in meters from the feet.</summary>
    public V3 At(float x, float y, float z) => Feet + new V3(x, y, z).Turn(Yaw) * K;
    public V3 Round(float angle, float radius, float y) => Feet + new V3(MathF.Sin(angle) * radius, y, MathF.Cos(angle) * radius) * K;
    /// <summary>A random place around the person.</summary>
    public V3 Near(float r0, float r1, float y0, float y1) => Round(Num.Roll(0f, 6.2832f), MathF.Sqrt(Num.Roll(r0 * r0, r1 * r1)), Num.Roll(y0, y1));

    public void Step(float dt, V3 slide)
    {
        if (fresh) { Last = Feet; fresh = false; Trace.Clear(); }
        var d = Feet - Last; Last = Feet;
        float flat = (d - slide * dt).Flat / K;
        if (dt > 0f) Speed = Num.Toward(Speed, MathF.Min(200f, flat / dt), 12f, dt);
        Trace.Step(Feet, dt, slide, K);
        walked += MathF.Min(flat, 2f);
        Stepped = Ground && walked > (Speed > 9f ? 1.5f : 0.75f);
        if (Stepped) { walked = 0f; Left = !Left; }
    }
    public void Reset() { fresh = true; walked = 0f; }
}
