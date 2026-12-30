using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace ApexMods;

/// <summary>Moves the parts of something you wear and adds its sparks. o is where it sits.</summary>
delegate void Motion(Prop p, Pose o, Rig r, Field f, float dt, Memo m);

/// <summary>A place with a direction and a size, for points on something you wear.</summary>
struct Pose
{
    public V3 P, X, Y, Z;
    public static Pose Of(V3 at, Quaternion q, float k)
    {
        float x = q.x, y = q.y, z = q.z, w = q.w; Pose o = default; o.P = at;
        o.X = new V3(1 - 2 * (y * y + z * z), 2 * (x * y + w * z), 2 * (x * z - w * y)) * k;
        o.Y = new V3(2 * (x * y - w * z), 1 - 2 * (x * x + z * z), 2 * (y * z + w * x)) * k;
        o.Z = new V3(2 * (x * z + w * y), 2 * (y * z - w * x), 1 - 2 * (x * x + y * y)) * k;
        return o;
    }
    public V3 this[float x, float y, float z] => P + X * x + Y * y + Z * z;
}

/// <summary>One thing from the visuals page. You can have one of each group.</summary>
sealed class Look
{
    public string Group, Name, Gets;
    public string Model;               // the thing you wear, or the pet
    public string Cloth;               // the picture on a cape
    public string Icon;                // for the tile, when there is no model and no effect to show
    public int Color = 0x7FDCFF;       // the light on the stage while you look at it
    public Character Mini;             // one of our characters as a pet
    public bool Walks;                 // a pet that stays on the ground
    public Motion Motion;
    public Flow Flow;
    public Burst Burst;
    public Hop Hop;
    public Sky Sky;

    public bool On => Looks.On(Group) == this;
    public string Picture => Icon ?? (Model != null ? "pic:" + Model : Mini != null ? "pic:" + Mini.Id : null);
    /// <summary>The tile shows the effect itself, on a little person.</summary>
    public bool Live => Picture == null;
}

/// <summary>All looks, and which ones are on.</summary>
static class Looks
{
    public static readonly string[] Groups = { "Crowns", "Wings", "Auras", "Pets", "Trails", "Jumps", "Hits", "Kills", "Skies" };
    public static readonly List<Look> All = new();
    static readonly Dictionary<string, Look> on = new();
    static readonly Dictionary<string, ConfigEntry<string>> kept = new();


    public static void Add(Look look) => All.Add(look);
    public static Look On(string group) => on.TryGetValue(group, out var l) ? l : null;


    public static void Put(string group, Look look)
    {
        if (look == null) on.Remove(group); else on[group] = look;
        if (kept.TryGetValue(group, out var entry)) entry.Value = look == null ? "" : look.Name;
    }

    public static void Clear() { foreach (var g in Groups) Put(g, null); }
    /// <summary>The names of everything you wear, for the words under your character.</summary>
    public static string Worn
    {
        get
        {
            var names = new List<string>();
            foreach (var g in Groups) if (on.TryGetValue(g, out var l)) names.Add(l.Name);
            return names.Count == 0 ? "No visuals on yet" : names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        }
    }

    /// <summary>Looks stay on when the game restarts.</summary>
    public static void Load(ConfigFile config)
    {
        foreach (var g in Groups)
        {
            var entry = kept[g] = config.Bind("Looks", g, "", "What is on, empty for nothing");
            var look = All.FirstOrDefault(l => l.Group == g && l.Name == entry.Value);
            if (look != null) on[g] = look;
        }
    }

    static Tone C(int rgb, float glow = 1f) => Tone.Hex(rgb, glow);
    static float R(float a, float b) => Num.Roll(a, b);

    // ================================================================ on your head

    /// <summary>Little flashes of light on a ring around something.</summary>
    static void Glint(Field f, Pose o, Memo m, float dt, int color, float perSecond, float radius = 0.22f, float y0 = -0.04f, float y1 = 0.2f, float size = 0.3f)
    {
        for (int i = m.Every(8, perSecond, dt); i > 0; i--)
        {
            float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Spark, o[MathF.Sin(a) * radius, R(y0, y1), MathF.Cos(a) * radius], R(0.3f, 0.6f), R(size * 0.5f, size), C(color, 2.4f));
            b.follow = 1f; b.spin = R(-1f, 1f); b.rise = 0.35f; b.fall = 0.6f;
        }
    }

    public static void Register()
    {
        static void Head(string name, string model, string gets, int color, Motion motion = null) => Add(new Look { Group = "Crowns", Name = name, Model = model, Gets = gets, Color = color, Motion = motion });

        Head("Royal Crown", "crown_royal", "a golden crown with real jewels", 0xFFC93C, (p, o, r, f, dt, m) => Glint(f, o, m, dt, 0xFFF0C0, 3.5f));
        Head("Ice Crown", "crown_ice", "a crown of ice crystals with cold mist", 0x7FDCFF, (p, o, r, f, dt, m) =>
        {
            Glint(f, o, m, dt, 0xDDF8FF, 3f, 0.24f, 0f, 0.36f); f.Face(Spr.Glow, o[0, 0.12f, 0], 1.0f, C(0x3FA9FF, 0.8f), 0.28f);
            for (int i = m.Every(0, 7, dt); i > 0; i--) { float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Flake, o[MathF.Sin(a) * 0.24f, R(-0.05f, 0.25f), MathF.Cos(a) * 0.24f], R(1f, 1.6f), R(0.04f, 0.08f), C(0xE4FBFF, 1.9f)); b.v = new V3(0, -R(0.15f, 0.4f), 0); b.sway = 0.05f; b.spin = 2f; b.follow = 0.9f; }
        });
        Head("Fire Crown", "crown_fire", "a burning crown with flying sparks", 0xFF9A3D, (p, o, r, f, dt, m) =>
        {
            float flick = 0.85f + 0.15f * MathF.Sin(m.T * 21f) * MathF.Sin(m.T * 8f); f.Face(Spr.Glow, o[0, 0.16f, 0], 1.3f, C(0xFF7A1F, 1.3f), 0.42f * flick);
            for (int i = m.Every(0, 62, dt); i > 0; i--)
            {
                float a = R(0, 6.28f), d = R(0.08f, 0.19f); ref var b = ref f.Add(Spr.Flame, o[MathF.Sin(a) * d, R(0f, 0.08f), MathF.Cos(a) * d], R(0.35f, 0.62f), R(0.18f, 0.34f), C(0xFFB43A, 2.2f), 0.85f, 0.05f);
                b.b = C(0xFF2A08, 1.2f); b.v = new V3(0, R(0.5f, 1.1f), 0); b.grow = 0.3f; b.turn = R(-0.3f, 0.3f); b.follow = 0.95f; b.rise = 0.15f;
            }
            for (int i = m.Every(1, 7, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Ember, o[R(-0.2f, 0.2f), 0.15f, R(-0.2f, 0.2f)], R(0.7f, 1.3f), R(0.03f, 0.06f), C(0xFFB050, 3.2f)); b.v = new V3(R(-0.2f, 0.2f), R(0.7f, 1.6f), R(-0.2f, 0.2f)); b.sway = 0.08f; b.follow = 0.75f; }
        });
        Head("Rose Thorns", "crown_thorn", "a crown of thorns with red roses", 0xFF5C7A, (p, o, r, f, dt, m) =>
        {
            for (int i = m.Every(0, 2.2f, dt); i > 0; i--) { float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Petal, o[MathF.Sin(a) * 0.25f, 0.02f, MathF.Cos(a) * 0.25f], 2.4f, R(0.05f, 0.08f), C(0xD8213F), 1f, 1f); b.v = new V3(0, -0.55f, 0); b.sway = 0.14f; b.spin = R(-3f, 3f); b.follow = 0.8f; }
        });
        Head("Tiny Crown", "crown_tiny", "a tiny crown that sits a bit crooked", 0xFFB0D8, (p, o, r, f, dt, m) => Glint(f, o, m, dt, 0xFFF0C0, 1.8f, 0.1f, 0f, 0.12f, 0.24f));
        Head("Skull Crown", "crown_skull", "a crown of bones with glowing eyes", 0xB07BFF, (p, o, r, f, dt, m) =>
        {
            f.Face(Spr.Glow, o[0, 0.05f, 0], 0.9f, C(0x8A3BFF, 1f), 0.25f + 0.1f * MathF.Sin(m.T * 3f));
            for (int i = m.Every(0, 8, dt); i > 0; i--) { float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Ember, o[MathF.Sin(a) * 0.23f, R(0f, 0.15f), MathF.Cos(a) * 0.23f], R(0.8f, 1.3f), R(0.03f, 0.06f), C(0xC48AFF, 3f)); b.v = new V3(0, R(0.3f, 0.7f), 0); b.sway = 0.06f; b.follow = 0.9f; }
        });
        Head("Angel Halo", "halo_angel", "a golden ring of light over your head", 0xFFD98A, (p, o, r, f, dt, m) =>
        {
            p.Lift("ring", new V3(0, 0.018f * MathF.Sin(m.T * 1.8f), 0)); p.Turn("ring", 5f * MathF.Sin(m.T * 1.1f), m.T * 26f, 4f * MathF.Cos(m.T * 0.9f));
            f.Face(Spr.Glow, o[0, 0.17f, 0], 1.5f, C(0xFFC23A, 1f), 0.34f); Glint(f, o, m, dt, 0xFFF4D0, 4f, 0.28f, 0.13f, 0.21f);
        });
        Head("Broken Halo", "halo_broken", "a dark halo in five floating pieces", 0xFF4A4A, (p, o, r, f, dt, m) =>
        {
            for (int i = 0; i < 5; i++) { float s = MathF.Sin(m.T * 1.3f + i * 1.7f); p.Lift("piece" + i, new V3(0, 0.022f * s, 0)); p.Turn("piece" + i, 5f * s, 3f * MathF.Cos(m.T + i), 5f * MathF.Cos(m.T * 1.2f + i * 2f)); }
            p.Turn("bits", 0, m.T * 34f, 0); f.Face(Spr.Glow, o[0, 0.17f, 0], 1.2f, C(0xFF1F2A, 1f), 0.26f);
            for (int i = m.Every(0, 8, dt); i > 0; i--) { float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Ember, o[MathF.Sin(a) * 0.27f, 0.17f, MathF.Cos(a) * 0.27f], R(0.7f, 1.2f), R(0.03f, 0.055f), C(0xFF4A3A, 3.2f)); b.v = new V3(0, R(-0.5f, 0.3f), 0); b.sway = 0.05f; b.follow = 0.9f; }
        });
        Head("Orbit Rings", "halo_rings", "three neon rings that spin around a crystal", 0x7FF0FF, (p, o, r, f, dt, m) =>
        {
            p.Turn("ring0", 0, m.T * 70f, 0); p.Turn("ring1", 0, -m.T * 95f, 0); p.Turn("ring2", 0, m.T * 130f, 0); p.Turn("core", 0, m.T * 50f, 0); p.Lift("core", new V3(0, 0.015f * MathF.Sin(m.T * 2f), 0));
            f.Face(Spr.Glow, o[0, 0.2f, 0], 1.0f, C(0x5FA8FF, 1.2f), 0.4f);
        });
        Head("Demon Horns", "horns_demon", "big horns with burning cracks", 0xFF6A3C, (p, o, r, f, dt, m) =>
        {
            for (int i = m.Every(0, 9, dt); i > 0; i--) { float s = i % 2 == 0 ? 1 : -1; ref var b = ref f.Add(Spr.Ember, o[s * R(0.16f, 0.28f), R(0.05f, 0.36f), 0f], R(0.6f, 1.1f), R(0.03f, 0.055f), C(0xFF7A2A, 3.2f)); b.v = new V3(0, R(0.4f, 0.9f), 0); b.sway = 0.05f; b.follow = 0.88f; }
        });
        Head("Propeller Cap", "hat_propeller", "a cap with a propeller that really spins", 0xFFD84A, (p, o, r, f, dt, m) => { m.A = Num.Toward(m.A, r.Ground ? 420f + r.Speed * 60f : 2200f, 4f, dt); m.B += m.A * dt; p.Turn("spin", 0, m.B % 360f, 0); });
        Head("Cat Ears", "ears_cat", "cat ears that move", 0xFF8AC8, (p, o, r, f, dt, m) =>
        {
            if (m.Beat(0, R(1.2f, 3.4f), dt)) { m.A = 0f; m.N = Num.Pick(3); }
            m.A += dt; float t = m.A < 0.35f ? MathF.Sin(m.A / 0.35f * 9.42f) * 13f : 0f, run = MathF.Min(1f, r.Speed / 10f) * -16f;
            p.Turn("earL", run + (m.N != 1 ? t : 0f), 0, m.N != 1 ? t * 0.6f : 0f); p.Turn("earR", run + (m.N != 0 ? t : 0f), 0, m.N != 0 ? -t * 0.6f : 0f);
        });
        Head("Party Hat", "hat_party", "a party hat that throws confetti", 0xFF7AB8, (p, o, r, f, dt, m) =>
        {
            if (m.Beat(0, 2.6f, dt)) for (int i = 0; i < 16; i++) { ref var b = ref f.Add(Spr.Square, o[0, 0.38f, 0], R(1f, 1.7f), R(0.035f, 0.06f), Tone.Hue(R(0, 1), 0.75f, 1.2f), 1f, 1f); b.wide = R(0.5f, 1.7f); b.v = new V3(R(-0.9f, 0.9f), R(1.3f, 2.6f), R(-0.9f, 0.9f)); b.pull = 3.4f; b.drag = 1.4f; b.spin = R(-10f, 10f); b.rise = 0.01f; b.follow = 0.8f; }
        });
        Head("Traffic Cone", "hat_cone", "a traffic cone on your head, nobody knows why", 0xFF8A3C);
        Head("Big Brain", "brain", "a brain so big that it does not fit in your head", 0xFF9AC0, (p, o, r, f, dt, m) =>
        {
            p.Scale(p.T.localScale.x * (1f + 0.02f * MathF.Sin(m.T * 5f)));
            if (m.Beat(0, 0.16f, dt)) { float a = R(0, 6.28f), b = a + R(0.5f, 1.4f); V3 u = o[MathF.Sin(a) * 0.2f, R(0.08f, 0.22f), MathF.Cos(a) * 0.23f], v = o[MathF.Sin(b) * 0.2f, R(0.08f, 0.22f), MathF.Cos(b) * 0.23f]; f.During(0.1f, t => f.Zap(u, v, 0.012f, 0.25f, C(0xFFE86A, 2.6f), 1f - t, 5)); }
        });
        Head("Banana Crown", "crown_banana", "a crown made of bananas", 0xFFDE4A);
        Head("Space Bubble", "bubble", "a space helmet full of stars", 0x8FE0FF, (p, o, r, f, dt, m) =>
        {
            for (int i = 0; i < 9; i++) { float a = m.T * (0.3f + 0.05f * i) + i * 2.4f, y = -0.225f + 0.26f * MathF.Sin(i * 1.9f + m.T * 0.4f), d = 0.18f + 0.09f * MathF.Sin(i * 2.7f); f.Face(Spr.Core, o[MathF.Sin(a) * d, y, MathF.Cos(a) * d], 0.05f, C(i % 3 == 0 ? 0xFFE0A8 : 0xFFFFFF, 2.6f), 0.5f + 0.5f * MathF.Sin(m.T * 4f + i * 1.3f)); }
        });
        Head("Unicorn Horn", "horn_unicorn", "a rainbow horn that sparkles", 0xFFB0F0, (p, o, r, f, dt, m) =>
        {
            for (int i = m.Every(0, 12, dt); i > 0; i--) { float t = R(0f, 0.44f); ref var b = ref f.Add(i % 2 == 0 ? Spr.Spark : Spr.Star, o[R(-0.03f, 0.03f), -0.05f + t * 0.92f, 0.115f + t * 0.39f], R(0.6f, 1.1f), i % 2 == 0 ? R(0.1f, 0.2f) : 0.05f, Tone.Hue(R(0, 1), 0.45f, 1.9f)); b.v = Num.Ball() * 0.25f; b.pull = 0.4f; b.follow = 0.85f; }
        });
        Head("Chicken", "chicken", "a chicken that lives on your head", 0xFFF0C0, (p, o, r, f, dt, m) =>
        {
            if (m.Beat(0, R(0.8f, 2.2f), dt)) { m.A = 0f; m.N = Num.Pick(3); m.B = R(-34f, 34f); }
            m.A += dt; float peck = m.N == 0 && m.A < 0.5f ? MathF.Abs(MathF.Sin(m.A * 12.56f)) * 38f : 0f, look = m.N == 0 ? 0f : m.B * Num.Step(0f, 0.12f, m.A) * (1f - Num.Step(0.6f, 0.75f, m.A));
            p.Turn("head", peck, look, 0); p.Turn("body", 0, 0, 3f * MathF.Sin(m.T * 2f + r.Speed)); if (m.N == 1 && m.Every(1, 1.2f, dt) > 0) { ref var b = ref f.Add(Spr.Feather, o[0, 0.12f, -0.1f], 1.8f, 0.09f, C(0xFFFFFF), 1f, 1f); b.v = new V3(R(-0.3f, 0.3f), 0.2f, R(-0.3f, 0.3f)); b.pull = 0.5f; b.sway = 0.1f; b.spin = 2f; b.follow = 0.8f; }
        });
        Head("Neon Cone", "cone_neon", "a spinning cone of neon light", 0x7FE0FF, (p, o, r, f, dt, m) => { p.Turn("body", 0, m.T * 80f, 0); f.Face(Spr.Glow, o[0, 0f, 0], 1.7f, Tone.Hue(m.T * 0.1f + 0.5f, 0.7f, 0.8f), 0.24f); });

        Back(); Pets(); Effects.Register(); Skies.Register();
    }

    // ================================================================ on your back

    /// <summary>Wings that breathe while you stand and beat while you fly.</summary>
    static void Flap(Prop p, Rig r, Memo m, float dt, float rest, float swing, float tip, float lift = 5f)
    {
        m.A = Num.Toward(m.A, r.Ground ? MathF.Min(1f, r.Speed / 14f) * 0.4f : 1f, 6f, dt); m.B += dt * (2f + m.A * 9f);
        float a = rest * (1f - 0.7f * m.A) + MathF.Sin(m.B) * swing * (0.22f + 0.78f * m.A), b = MathF.Sin(m.B - 0.9f) * tip * (0.35f + 0.65f * m.A), up = lift * MathF.Sin(m.B + 0.6f) * (0.4f + m.A);
        p.Turn("wingR", 0, a, up); p.Turn("wingL", 0, -a, -up); p.Turn("tipR", 0, b, 0); p.Turn("tipL", 0, -b, 0);
    }

    static void Back()
    {
        static void Add(string name, string model, string gets, int color, Motion motion = null, string cloth = null) => Looks.Add(new Look { Group = "Wings", Name = name, Model = model, Gets = gets, Color = color, Motion = motion, Cloth = cloth });

        Add("Angel Wings", "wings_angel", "white wings that lose a feather now and then", 0xBFE0FF, (p, o, r, f, dt, m) =>
        {
            Flap(p, r, m, dt, 22f, 24f, 14f);
            for (int i = m.Every(0, 1.1f + m.A * 5f, dt); i > 0; i--) { float s = i % 2 == 0 ? 1 : -1; ref var b = ref f.Add(Spr.Feather, o[s * R(0.3f, 0.9f), R(-0.4f, 0.5f), -0.2f], R(2f, 3f), R(0.10f, 0.17f), C(0xFFFFFF), 1f, 1f); b.v = new V3(R(-0.2f, 0.2f), -0.25f, R(-0.2f, 0.2f)); b.sway = 0.2f; b.spin = R(-1.6f, 1.6f); b.turn = R(0, 6); b.follow = 0.5f; }
        });
        Add("Phoenix Wings", "wings_phoenix", "wings of fire that rain sparks", 0xFF8A3C, (p, o, r, f, dt, m) =>
        {
            Flap(p, r, m, dt, 20f, 26f, 16f); f.Face(Spr.Glow, o[0, 0.1f, -0.15f], 2.6f, C(0xFF6A1A, 1f), 0.24f);
            for (int i = m.Every(0, 24, dt); i > 0; i--) { float s = Num.Roll() < 0.5f ? 1 : -1, x = R(0.25f, 1.1f); ref var b = ref f.Add(i % 3 == 0 ? Spr.Flame : Spr.Ember, o[s * x, R(-0.5f, 0.75f), -0.12f - 0.2f * x], R(0.6f, 1.2f), i % 3 == 0 ? R(0.14f, 0.26f) : R(0.04f, 0.09f), C(0xFFA63A, 2.8f)); b.b = C(0xFF3A10, 1.6f); b.v = new V3(0, R(0.3f, 1f), 0); b.sway = 0.08f; b.follow = 0.8f; }
        });
        Add("Ice Wings", "wings_ice", "wings of ice that leave snowflakes", 0x7FDCFF, (p, o, r, f, dt, m) =>
        {
            Flap(p, r, m, dt, 18f, 20f, 12f); f.Face(Spr.Glow, o[0, 0.1f, -0.15f], 2.4f, C(0x2E8BFF, 1f), 0.2f);
            for (int i = m.Every(0, 11, dt); i > 0; i--) { float s = Num.Roll() < 0.5f ? 1 : -1; ref var b = ref f.Add(i % 2 == 0 ? Spr.Flake : Spr.Spark, o[s * R(0.2f, 1.1f), R(-0.6f, 0.7f), -0.2f], R(1f, 1.8f), R(0.07f, 0.16f), C(0xE4FBFF, 1.9f)); b.v = new V3(0, -0.35f, 0); b.sway = 0.08f; b.spin = 1.5f; b.follow = 0.75f; }
        });
        Add("Demon Wings", "wings_demon", "dark leather wings with burning veins", 0xFF5A3C, (p, o, r, f, dt, m) =>
        {
            Flap(p, r, m, dt, 26f, 28f, 0f, 7f);
            for (int i = m.Every(0, 10, dt); i > 0; i--) { float s = Num.Roll() < 0.5f ? 1 : -1; ref var b = ref f.Add(Spr.Ember, o[s * R(0.2f, 1.1f), R(-0.4f, 0.6f), -0.15f], R(0.8f, 1.4f), R(0.03f, 0.07f), C(0xFF5A2A, 3f)); b.v = new V3(0, R(0.3f, 0.8f), 0); b.sway = 0.06f; b.follow = 0.8f; }
        });
        Add("Neon Wings", "wings_neon", "wings made of pink and blue light", 0xD07BFF, (p, o, r, f, dt, m) => { Flap(p, r, m, dt, 18f, 22f, 14f); f.Face(Spr.Glow, o[0.4f, 0.1f, -0.2f], 1.6f, C(0x35C8FF, 1f), 0.18f); f.Face(Spr.Glow, o[-0.4f, 0.1f, -0.2f], 1.6f, C(0xFF2EA6, 1f), 0.18f); });
        Add("Butterfly Wings", "wings_butterfly", "orange and blue wings with glowing dust", 0xFFB03C, (p, o, r, f, dt, m) =>
        {
            Flap(p, r, m, dt, 30f, 34f, 0f, 3f); float a = 26f * (1f - 0.7f * m.A) + MathF.Sin(m.B - 0.5f) * 30f * (0.22f + 0.78f * m.A); p.Turn("tipR", 0, a, 0); p.Turn("tipL", 0, -a, 0);
            for (int i = m.Every(0, 13, dt); i > 0; i--) { float s = Num.Roll() < 0.5f ? 1 : -1; ref var b = ref f.Add(Spr.Spark, o[s * R(0.2f, 0.9f), R(-0.6f, 0.7f), -0.1f], R(0.9f, 1.6f), R(0.08f, 0.18f), C(i % 2 == 0 ? 0xFFC94A : 0x7AC8FF, 2f)); b.v = new V3(0, -0.3f, 0); b.sway = 0.08f; b.follow = 0.7f; }
        });
        Add("Royal Cape", "cape_royal", "a red cape with gold that swings when you run", 0xFF6A5C, null, "cape-royal");
        Add("Galaxy Cape", "cape_galaxy", "a cape with a whole galaxy on it", 0xB88AFF, (p, o, r, f, dt, m) => { for (int i = m.Every(0, 8, dt); i > 0; i--) f.Add(Spr.Spark, o[R(-0.45f, 0.45f), R(-1f, 0f), R(-0.35f, -0.1f)], R(0.5f, 1f), R(0.08f, 0.2f), C(0xE0D0FF, 2f)).follow = 0.8f; }, "cape-galaxy");
        Add("Shadow Cloak", "cape_shadow", "a torn cloak that smokes", 0xA07BFF, (p, o, r, f, dt, m) => { for (int i = m.Every(0, 9, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Puff, o[R(-0.4f, 0.4f), R(-1.05f, -0.5f), R(-0.4f, -0.15f)], R(0.8f, 1.4f), R(0.25f, 0.45f), new Tone(0.02f, 0.008f, 0.05f), 0.6f, 1f); b.v = new V3(0, 0.25f, 0); b.grow = 1.5f; b.turn = R(0, 6); b.spin = 0.6f; b.follow = 0.7f; } }, "cape-shadow");
        Add("Rocket Pack", "jetpack", "a rocket pack with real flames when you jump", 0xFFA04A, (p, o, r, f, dt, m) =>
        {
            m.A = Num.Toward(m.A, r.Ground ? MathF.Min(0.45f, 0.12f + r.Speed * 0.03f) : 1f, 9f, dt);
            for (int s = -1; s <= 1; s += 2)
            {
                float l = (0.16f + 0.55f * m.A) * (0.85f + 0.3f * Num.Roll()); V3 a = o[s * 0.135f, -0.37f, -0.125f], b = o[s * 0.135f, -0.37f - l, -0.125f];
                f.Line(b, a, 0.17f, C(0xFF6A14, 2.2f), 0.8f, 0f, Spr.Beam); f.Line(V3.Lerp(a, b, 0.7f), a, 0.08f, C(0xFFE8A8, 3f), 1f, 0f, Spr.Beam); f.Face(Spr.Glow, a, 0.30f + 0.5f * m.A, C(0xFF8A2A, 1.6f), 0.6f);
                for (int i = m.Every(s + 2, 6 + 34 * m.A, dt); i > 0; i--) { ref var c = ref f.Add(i % 2 == 0 ? Spr.Puff : Spr.Ember, b, R(0.4f, 0.9f), i % 2 == 0 ? 0.2f : 0.05f, i % 2 == 0 ? C(0xB8BEC8, 0.8f) : C(0xFFB050, 3f), 0.6f, i % 2 == 0 ? 0.7f : 0f); c.v = new V3(R(-0.3f, 0.3f), -R(0.8f, 2.2f), R(-0.3f, 0.3f)); c.grow = 2.2f; c.follow = 0.4f; c.turn = R(0, 6); }
            }
        });
        Add("Twin Katanas", "katanas", "two swords crossed on your back", 0xFF9AA8, (p, o, r, f, dt, m) => Glint(f, o, m, dt, 0xFFFFFF, 0.8f, 0.3f, -0.4f, 0.4f, 0.34f));
        Add("Wind-Up Key", "windup", "a giant key that turns, like on an old toy", 0xFFD070, (p, o, r, f, dt, m) => { m.A += dt * (70f + r.Speed * 42f); p.Turn("spin", 0, 0, m.A % 360f); });
        Add("Loot Bag", "lootbag", "a bag so full that coins fall out", 0xFFD04A, (p, o, r, f, dt, m) =>
        {
            p.Turn("body", 2.5f * MathF.Sin(m.T * 3f + r.Speed), 0, 2.5f * MathF.Cos(m.T * 2.3f)); Glint(f, o, m, dt, 0xFFF0B0, 2.2f, 0.12f, 0.12f, 0.24f);
            for (int i = m.Every(0, 0.5f + MathF.Min(6f, r.Speed) * 0.7f, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Coin, o[R(-0.08f, 0.08f), 0.2f, -0.22f], 1f, 0.10f, C(0xFFFFFF, 1.1f), 1f, 1f); b.v = new V3(R(-0.6f, 0.6f), R(1f, 1.8f), R(-0.6f, 0.6f)); b.pull = 7f; b.follow = 0.4f; b.fall = 0.1f; b.rise = 0.02f; }
        });
        Add("Balloons", "balloons", "five balloons that pull on your back", 0x7FD0FF, (p, o, r, f, dt, m) =>
        {
            m.A = Num.Toward(m.A, MathF.Min(34f, r.Speed * 2.4f), 3f, dt);
            for (int i = 0; i < 5; i++) p.Turn("balloon" + i, m.A * -1f + 5f * MathF.Sin(m.T * (1.1f + i * 0.13f) + i), 0, 6f * MathF.Sin(m.T * (0.9f + i * 0.17f) + i * 2f));
        });
        Add("Turtle Shell", "turtle", "a strong shell like a turtle", 0x8FE07A);
    }

    // ================================================================ next to you
    static void Pets()
    {
        static void Add(string name, string model, string gets, int color, bool walks, Motion motion) => Looks.Add(new Look { Group = "Pets", Name = name, Model = model, Gets = gets, Color = color, Walks = walks, Motion = motion });

        Add("Little Ghost", "ghost", "a small ghost that waves at you", 0xBFD0FF, false, (p, o, r, f, dt, m) =>
        {
            float w = MathF.Sin(m.T * 5f) * 22f; p.Turn("armL", 0, 0, -w); p.Turn("armR", 0, 0, MathF.Sin(m.T * 5f + 1f) * 22f); p.Turn("body", 6f * MathF.Sin(m.T * 1.7f), 0, 4f * MathF.Sin(m.T * 2.1f)); f.Face(Spr.Glow, o[0, 0.18f, 0], 0.9f, C(0x7F9AFF, 1f), 0.28f);
            for (int i = m.Every(0, 5, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Puff, o[R(-0.08f, 0.08f), 0f, 0f], 1f, 0.12f, C(0xDDE6FF), 0.4f, 0.4f); b.v = new V3(0, -0.25f, 0); b.follow = 0.3f; b.grow = 0.4f; }
        });
        Add("UFO", "ufo", "a tiny alien ship with a green beam", 0x7FFFB8, false, (p, o, r, f, dt, m) =>
        {
            p.Turn("lights", 0, m.T * 110f, 0); p.Turn("body", 5f * MathF.Sin(m.T * 1.9f), 0, 5f * MathF.Cos(m.T * 1.6f)); float g = 0.30f + 0.06f * MathF.Sin(m.T * 9f);
            V3 a = o[0, 0.11f, 0], b = o[0, -0.42f, 0]; var side = f.Eye.Right; float k = f.K;
            f.Strip(a - side * (0.07f * k), a + side * (0.07f * k), b + side * (0.26f * k), b - side * (0.26f * k), FxSprites.White, C(0x5FFFA8, 1.6f), C(0x5FFFA8, 0.8f), g * 1.5f, 0f, 0f); f.Face(Spr.Glow, a, 0.5f, C(0x5FFFA8, 1.4f), 0.5f);
            for (int i = m.Every(0, 7, dt); i > 0; i--) { ref var c = ref f.Add(Spr.Ember, o[R(-0.14f, 0.14f), -0.4f, R(-0.1f, 0.1f)], 0.7f, 0.045f, C(0xBFFFD8, 2.6f)); c.v = new V3(0, 0.6f, 0); c.follow = 1f; }
        });
        Add("Ice Dragon", "dragon", "a baby dragon that breathes snow", 0x7FDCFF, false, (p, o, r, f, dt, m) =>
        {
            float w = MathF.Sin(m.T * 13f); p.Turn("wingR", 0, 0, 14f + w * 34f); p.Turn("wingL", 0, 0, -14f - w * 34f); p.Turn("tail", 8f * MathF.Sin(m.T * 2.2f), 16f * MathF.Sin(m.T * 2.9f), 0); p.Turn("head", 6f * MathF.Sin(m.T * 1.7f), 14f * MathF.Sin(m.T * 1.1f), 0);
            if (m.Beat(0, 3.2f, dt)) m.A = 0.55f;
            if ((m.A -= dt) > 0f) for (int i = m.Every(1, 60, dt); i > 0; i--) { ref var b = ref f.Add(i % 2 == 0 ? Spr.Flake : Spr.Puff, o[0, 0.29f, 0.24f], R(0.4f, 0.8f), i % 2 == 0 ? 0.07f : 0.12f, C(0xDDF8FF, i % 2 == 0 ? 2f : 1f), 0.8f, i % 2 == 0 ? 0f : 0.4f); b.v = (o.Z.Unit + Num.Ball() * 0.25f) * R(0.9f, 1.7f); b.grow = 2.4f; b.drag = 1.5f; b.follow = 0.8f; b.spin = 3f; b.rise = 0.05f; }
        });
        Add("Penguin", "penguin", "a penguin that runs after you", 0xBFE4FF, true, (p, o, r, f, dt, m) =>
        {
            float run = MathF.Min(1f, r.Speed / 2.2f), a = MathF.Sin(m.T * 17f) * run; p.Turn("legL", a * 42f, 0, 0); p.Turn("legR", -a * 42f, 0, 0); p.Turn("body", run * 10f, 0, a * 9f);
            float w = r.Ground ? run * 26f + 5f * MathF.Sin(m.T * 2f) : 60f + 30f * MathF.Sin(m.T * 26f); p.Turn("wingR", 0, 0, w); p.Turn("wingL", 0, 0, -w);
        });
        foreach (var c in Models.All) Looks.Add(new Look { Group = "Pets", Name = "Mini " + c.Name, Mini = c, Walks = true, Gets = "a tiny " + c.Name + " that runs after you", Color = c.Light });
    }
}
