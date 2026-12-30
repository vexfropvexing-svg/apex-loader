using System;
using System.Collections.Generic;

namespace ApexMods;

/// <summary>Runs all the time while it is on.</summary>
delegate void Flow(Rig r, Field f, float dt, Memo m);
/// <summary>Plays once at a place. size is how tall the thing there is in meters, dir where the blow came from.</summary>
delegate void Burst(Field f, V3 at, float size, V3 dir);
/// <summary>Plays when somebody jumps or lands.</summary>
delegate void Hop(Rig r, Field f, bool land);

/// <summary>Every aura, trail, jump, hit and kill effect. Sizes are meters for a person of 1.8 m, colors are light.</summary>
static class Effects
{
    static Tone C(int rgb, float glow = 1f) => Tone.Hex(rgb, glow);
    static float R(float a, float b) => Num.Roll(a, b);
    static readonly int[] Party = { 0xFF4F6D, 0xFFC93C, 0x3DDC84, 0x3FA9FF, 0xB56BFF, 0xFF8A3C };

    public static void Register()
    {
        Auras(); Trails(); Jumps(); Hits(); Kills();
    }

    // ================================================================ around you
    static void Auras()
    {
        static void Add(string name, string gets, int color, Flow flow) => Looks.Add(new Look { Group = "Auras", Name = name, Gets = gets, Color = color, Flow = flow });

        Add("Frost Aura", "cold mist, frost on the ground and snowflakes around you", 0x7FDCFF, (r, f, dt, m) =>
        {
            f.Floor(Spr.Glow, r.Feet, 3.0f, C(0x2E9BFF, 0.7f), 0.55f);
            f.Floor(Spr.FrostRing, r.Feet, 2.5f, C(0x8FE4FF, 1.5f), 0.85f, m.T * 0.25f);
            for (int i = m.Every(0, 26, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Flake, r.Near(0.35f, 1.0f, 0f, 0.4f), R(1.2f, 2f), R(0.07f, 0.15f), C(0xCFF4FF, 1.9f));
                b.v = new V3(0, R(0.4f, 1.0f), 0); b.spin = R(-2f, 2f); b.sway = 0.07f; b.follow = 0.85f;
            }
            for (int i = m.Every(1, 9, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Puff, r.Near(0.4f, 0.9f, 0.05f, 0.2f), 1.5f, 0.7f, C(0x9FDCFF), 0.20f, 0.35f);
                b.v = (b.p - r.Feet).Unit * 0.3f; b.grow = 2f; b.spin = R(-0.6f, 0.6f); b.turn = R(0, 6); b.follow = 0.7f; b.rise = 0.3f;
            }
            for (int i = m.Every(2, 7, dt); i > 0; i--) f.Add(Spr.Spark, r.Near(0.2f, 0.6f, 0.3f, 1.8f), 0.5f, R(0.15f, 0.35f), C(0xDDF8FF, 2f)).follow = 1f;
        });

        Add("Fire Aura", "flames that burn around your feet and embers that fly up", 0xFF7A2A, (r, f, dt, m) =>
        {
            float flick = 0.8f + 0.2f * MathF.Sin(m.T * 23f) * MathF.Sin(m.T * 7f);
            f.Floor(Spr.Glow, r.Feet, 3.2f, C(0xFF6A1A, 1.2f), 0.6f * flick);
            f.Floor(Spr.Crackle, r.Feet, 2.3f, C(0xFF7A20, 2f), 0.8f, 1f);
            for (int i = m.Every(0, 90, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Flame, r.Near(0.42f, 0.72f, 0f, 0.12f), R(0.45f, 0.85f), R(0.34f, 0.62f), C(0xFFB43A, 2.1f), 0.85f, 0.1f);
                b.b = C(0xFF2A08, 1.3f); b.v = new V3(0, R(0.7f, 1.5f), 0); b.grow = 0.55f; b.wide = R(0.75f, 1.05f); b.turn = R(-0.25f, 0.25f); b.follow = 0.92f;
            }
            for (int i = m.Every(1, 16, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Ember, r.Near(0.2f, 0.8f, 0.2f, 1.2f), R(0.8f, 1.6f), R(0.05f, 0.10f), C(0xFFB050, 3f));
                b.v = new V3(R(-0.3f, 0.3f), R(1.4f, 2.8f), R(-0.3f, 0.3f)); b.sway = 0.12f; b.follow = 0.8f;
            }
        });

        Add("Thunder Aura", "lightning that jumps around your body", 0x6FC8FF, (r, f, dt, m) =>
        {
            if (m.Beat(0, 0.07f, dt)) { m.A = R(0, 6.28f); m.B = R(0.5f, 1f); }
            f.Floor(Spr.Glow, r.Feet, 3.0f, C(0x3A8BFF, 1f), 0.5f * m.B);
            f.Floor(Spr.Crackle, r.Feet, 2.6f, C(0x7FC8FF, 2f), 0.75f * m.B, m.A);
            f.Face(Spr.Electric, r.At(0, 0.95f, 0), 2.3f, C(0x5FB4FF, 1.6f), 0.55f * m.B, m.A);
            if (m.Beat(1, 0.11f, dt))
            {
                float a = R(0, 6.28f), b = a + R(-1.4f, 1.4f), y0 = R(0f, 0.7f), y1 = R(1.1f, 2.1f), r0 = R(0.4f, 0.8f), r1 = R(0.3f, 0.7f);
                f.During(0.13f, t => f.Zap(r.Round(a, r0, y0), r.Round(b, r1, y1), 0.035f, 0.16f, C(0x4FA8FF, 2.4f), 1f - t));
            }
            for (int i = m.Every(2, 22, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Streak, r.Near(0.2f, 0.5f, 0.3f, 1.7f), R(0.2f, 0.4f), 0.07f, C(0xBFE6FF, 3f));
                b.how = How.Fly; b.wide = 3f; b.v = Num.Ball() * R(1.5f, 3f); b.pull = 6f; b.follow = 0.9f;
            }
        });

        Add("Shadow Aura", "black smoke with a purple glow, straight from the dark side", 0x9B5CFF, (r, f, dt, m) =>
        {
            f.Shade(r.Feet, 2.8f, 0.8f);
            f.Floor(Spr.Glow, r.Feet, 3.0f, C(0x7A3BFF, 0.7f), 0.6f);
            f.Floor(Spr.Swirl, r.Feet, 2.6f, C(0x8A4BFF, 1f), 0.8f, m.T * 1.1f);
            for (int i = m.Every(0, 30, dt); i > 0; i--)
            {
                ref var b = ref f.Add(i % 2 == 0 ? Spr.Puff : Spr.Puff2, r.Near(0.35f, 0.85f, 0f, 0.5f), R(0.9f, 1.5f), R(0.45f, 0.8f), new Tone(0.012f, 0.004f, 0.03f), 0.85f, 1f);
                b.v = new V3(0, R(0.6f, 1.3f), 0); b.grow = 0.5f; b.turn = R(0, 6); b.spin = R(-1f, 1f); b.follow = 0.85f; b.sway = 0.05f;
            }
            for (int i = m.Every(1, 24, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Flame, r.Near(0.45f, 0.75f, 0f, 0.4f), R(0.5f, 0.8f), R(0.25f, 0.5f), C(0x8A4BFF, 1.7f), 0.8f);
                b.b = C(0x3A12C0, 1f); b.v = new V3(0, R(1f, 1.9f), 0); b.grow = 0.3f; b.follow = 0.92f;
            }
            for (int i = m.Every(2, 10, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Ember, r.Near(0.2f, 0.9f, 0.2f, 1.6f), 1.1f, 0.07f, C(0xC79BFF, 3f)); b.v = new V3(0, 0.9f, 0); b.sway = 0.15f; b.follow = 0.8f; }
        });

        Add("Power Up", "a golden energy blaze, like you just went past your limit", 0xFFC93C, (r, f, dt, m) =>
        {
            f.Floor(Spr.Rays, r.Feet, 3.4f, C(0xFFC23A, 1f), 0.45f, m.T * 0.6f);
            f.Floor(Spr.Glow, r.Feet, 3.0f, C(0xFFAA22, 1.2f), 0.6f);
            for (int i = 0; i < 3; i++)
            {
                float s = MathF.Sin(m.T * (17f + i * 5f) + i * 2f);
                f.Stand(Spr.Flame, r.At(0, -0.15f, 0), 2.0f - i * 0.35f + s * 0.12f, 2.9f - i * 0.4f + s * 0.18f, i == 2 ? C(0xFFE28A, 1f) : C(0xFFB01E, 0.9f), 0.30f, 0.42f);
            }
            for (int i = m.Every(0, 42, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Streak, r.Near(0.45f, 0.85f, 0f, 1.1f), R(0.25f, 0.45f), R(0.07f, 0.12f), C(0xFFD76A, 2.6f));
                b.how = How.Fly; b.wide = R(5f, 8f); b.v = new V3(0, R(4f, 7f), 0); b.follow = 0.97f;
            }
            if (m.Beat(1, 0.55f, dt)) { ref var b = ref f.Add(Spr.Wave, r.Feet + V3.Up * (0.05f * r.K), 0.7f, 0.7f, C(0xFFC84A, 1.6f), 0.8f); b.how = How.Floor; b.grow = 4.6f; b.follow = 0.9f; }
            for (int i = m.Every(2, 7, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Shard, r.Near(0.6f, 1.0f, 0f, 0.1f), 1.3f, R(0.07f, 0.16f), C(0x8A7458), 1f, 1f);
                b.v = new V3(0, R(0.7f, 1.4f), 0); b.spin = R(-4f, 4f); b.turn = R(0, 6); b.follow = 0.9f;
            }
        });

        Add("Love Aura", "hearts that float up and rose petals that fall down", 0xFF5C8D, (r, f, dt, m) =>
        {
            f.Floor(Spr.Glow, r.Feet, 2.8f, C(0xFF3A7A, 0.9f), 0.5f);
            for (int i = m.Every(0, 9, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Heart, r.Near(0.4f, 0.85f, 0.1f, 1.2f), R(1.4f, 2.1f), R(0.13f, 0.26f), C(i % 2 == 0 ? 0xFF3A6E : 0xFF7AA8, 1.15f), 1f, 1f);
                b.v = new V3(0, R(0.4f, 0.8f), 0); b.sway = 0.08f; b.follow = 0.92f; b.turn = R(-0.3f, 0.3f); b.fall = 0.3f;
            }
            for (int i = m.Every(1, 8, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Petal, r.Near(0.3f, 1.1f, 1.6f, 2.3f), 2.4f, R(0.07f, 0.12f), C(0xFF8FB4), 0.95f, 1f);
                b.v = new V3(0, -R(0.5f, 0.9f), 0); b.sway = 0.18f; b.spin = R(-3f, 3f); b.turn = R(0, 6); b.follow = 0.85f;
            }
            for (int i = m.Every(2, 6, dt); i > 0; i--) f.Add(Spr.Spark, r.Near(0.3f, 0.8f, 0.3f, 1.9f), 0.6f, R(0.15f, 0.35f), C(0xFFC2D8, 2f)).follow = 1f;
        });

        Add("Solar System", "a sun over your head and planets that circle around you", 0xFFC23A, (r, f, dt, m) =>
        {
            string[] names = { "ringed", "blue", "red", "ice" }; int[] colors = { 0xE8B07A, 0x3A8BE0, 0xD9553A, 0x9BE8F5 };
            if (!f.Window && (m.Props.Count == 0 || !m.Props[0].Alive)) { m.Props.Clear(); m.Props.Add(new Prop("planets", r.Layer)); }
            var sun = new V3(0, 2.25f, 0);
            if (!f.Window) { var p = m.Props[0]; p.Put(r.Feet, UnityEngine.Quaternion.identity, r.K); p.Set("sun", sun); p.T.localScale = new V3(r.K, r.K, r.K); }
            f.Face(Spr.Glow, r.Feet + sun * r.K, 0.95f, C(0xFFA62A, 1.6f), 0.8f); f.Face(Spr.Rays, r.Feet + sun * r.K, 0.8f, C(0xFFC24A, 1.4f), 0.5f, m.T * 0.4f);
            if (f.Window) f.Face(Spr.Core, r.Feet + sun * r.K, 0.5f, C(0xFFE08A, 3f));
            for (int i = 0; i < 4; i++)
            {
                float rad = 0.72f + i * 0.17f, a = m.T * (1.9f - i * 0.33f) + i * 2.1f, tilt = 0.20f - i * 0.10f, y = 1.05f + i * 0.03f;
                V3 u = new V3(rad, rad * tilt, 0), v = new(0, 0, rad);
                f.Plane(Spr.Ring, r.Feet + new V3(0, y * r.K, 0), u * 1.18f, v * 1.18f, C(0x8FB4FF, 1f), 0.26f);
                var at = new V3(MathF.Sin(a) * rad, y + MathF.Sin(a) * rad * tilt, MathF.Cos(a) * rad);
                if (f.Window) f.Face(Spr.Glow, r.Feet + at * r.K, 0.34f, C(colors[i], 1.4f), 1f, 0f, 0.8f);
                else { m.Props[0].Set(names[i], at); m.Props[0].Turn(names[i], 18f, m.T * 50f, 10f); }
            }
            for (int i = m.Every(0, 9, dt); i > 0; i--) f.Add(Spr.Spark, r.Near(0.5f, 1.4f, 0.2f, 2.3f), 1.1f, R(0.08f, 0.2f), C(0xDDE8FF, 1.8f)).follow = 1f;
        });

        Add("Orbit Blades", "five magic swords that circle around you", 0x7FDCFF, (r, f, dt, m) =>
        {
            if (!f.Window && (m.Props.Count == 0 || !m.Props[0].Alive)) { m.Kill(); for (int i = 0; i < 5; i++) m.Props.Add(new Prop("sword", r.Layer)); }
            f.Floor(Spr.Rune, r.Feet, 2.2f, C(0x3FA9FF, 1f), 0.45f, -m.T * 0.4f);
            for (int i = 0; i < 5; i++)
            {
                float a = m.T * 2.1f + i * 1.2566f, y = 0.62f + 0.10f * MathF.Sin(m.T * 2.4f + i * 1.3f);
                var at = r.Round(a, 0.95f, y);
                if (f.Window) f.Face(Spr.Shard, at + V3.Up * 0.3f, 0.62f, C(0x9BE4FF, 1.3f), 1f, 0f, 1f);
                else m.Props[i].Put(at, UnityEngine.Quaternion.Euler(0f, a * 57.2958f + 90f, 0f) * UnityEngine.Quaternion.Euler(0f, 0f, -14f), r.K);
                f.Face(Spr.Glow, at + V3.Up * (0.32f * r.K), 0.75f, C(0x4FB8FF, 1f), 0.45f);
                for (int k = 1; k < 7; k++)        // a short sweep of light behind each blade
                {
                    float a0 = a - (k - 1) * 0.10f, a1 = a - k * 0.10f, g = 0.34f * (1f - k / 7f);
                    f.Strip(r.Round(a0, 0.95f, y + 0.62f), r.Round(a0, 0.95f, y + 0.02f), r.Round(a1, 0.95f, y + 0.02f), r.Round(a1, 0.95f, y + 0.62f), FxSprites.White, C(0x4FB8FF, 1.1f), C(0x4FB8FF, 1.1f), g, g * 0.8f, 0f);
                }
            }
        });

        Add("Magic Circle", "glowing runes on the ground with pillars of light", 0xB57BFF, (r, f, dt, m) =>
        {
            f.Floor(Spr.Glow, r.Feet, 3.2f, C(0x7A3BFF, 0.9f), 0.5f);
            f.Floor(Spr.Rune, r.Feet, 2.7f, C(0xB98AFF, 2f), 1f, m.T * 0.35f);
            f.Floor(Spr.Rune, r.Feet + V3.Up * (0.02f * r.K), 1.45f, C(0xFFD98A, 1.6f), 0.55f, -m.T * 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float a = m.T * 0.35f + i * 1.0472f, h = 0.75f + 0.45f * MathF.Sin(m.T * 2f + i * 1.7f);
                f.Stand(Spr.Beam, r.Round(-a, 1.02f, 0f), 0.24f, h, C(0xB98AFF, 1.5f), 0f, 0.7f);
            }
            for (int i = m.Every(0, 14, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Spark, r.Near(0.4f, 1.2f, 0f, 0.3f), R(0.9f, 1.6f), R(0.12f, 0.28f), C(0xE2CCFF, 2f)); b.v = new V3(0, R(0.6f, 1.3f), 0); b.follow = 0.9f; }
        });

        Add("Fireflies", "a cloud of little lights that dances around you", 0xD9FF6A, (r, f, dt, m) =>
        {
            f.Floor(Spr.Glow, r.Feet, 2.6f, C(0x7AC02A, 0.6f), 0.35f);
            for (int i = m.Every(0, 13, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Ember, r.Near(0.35f, 1.15f, 0.1f, 2.0f), R(2.2f, 3.6f), R(0.10f, 0.20f), C(0xD9FF5A, 2.6f));
                b.v = Num.Ball() * R(0.1f, 0.35f); b.sway = R(0.08f, 0.25f); b.follow = 0.93f; b.rise = 0.3f;
            }
        });

        Add("Money Rain", "dollar bills and gold coins falling from the sky", 0x6FE08A, (r, f, dt, m) =>
        {
            for (int i = m.Every(0, 15, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Bill, r.Near(0.1f, 1.15f, 2.3f, 2.9f), R(1.7f, 2.4f), R(0.2f, 0.28f), C(0xFFFFFF, 0.95f), 1f, 1f);
                b.v = new V3(0, -R(1.0f, 1.6f), 0); b.sway = 0.22f; b.spin = R(-3.5f, 3.5f); b.turn = R(0, 6); b.follow = 0.92f; b.fall = 0.15f; b.rise = 0.06f;
            }
            for (int i = m.Every(1, 7, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Coin, r.Near(0.1f, 1.0f, 2.4f, 2.9f), 1.15f, R(0.12f, 0.17f), C(0xFFFFFF, 1.1f), 1f, 1f);
                b.v = new V3(0, -1f, 0); b.pull = 2.6f; b.follow = 0.92f; b.fall = 0.1f; b.rise = 0.06f;
            }
            for (int i = m.Every(2, 5, dt); i > 0; i--) f.Add(Spr.Spark, r.Near(0.3f, 1f, 0.2f, 2.2f), 0.5f, R(0.2f, 0.4f), C(0xFFE28A, 2f)).follow = 1f;
        });

        Add("Music Aura", "notes in every color and rings on the beat", 0xFF7AE0, (r, f, dt, m) =>
        {
            if (m.Beat(0, 0.5f, dt)) { m.N++; ref var b = ref f.Add(Spr.Wave, r.Feet + V3.Up * (0.05f * r.K), 0.8f, 0.6f, Tone.Hue(m.N * 0.13f, 0.7f, 1.4f), 0.9f); b.how = How.Floor; b.grow = 5f; b.follow = 0.9f; }
            for (int i = m.Every(1, 8, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Note, r.Near(0.4f, 0.8f, 0.4f, 1.4f), R(1.2f, 1.9f), R(0.18f, 0.30f), Tone.Hue(R(0, 1), 0.65f, 1.3f), 1f, 1f);
                b.v = (b.p - r.At(0, 0.4f, 0)).Unit * 0.5f + new V3(0, 0.4f, 0); b.sway = 0.10f; b.turn = R(-0.3f, 0.3f); b.follow = 0.92f;
            }
        });

        Add("Glitch", "broken pixels, like the game cannot handle you", 0x3FF0E0, (r, f, dt, m) =>
        {
            for (int i = m.Every(0, 46, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Square, r.Near(0.1f, 0.65f, 0f, 2.0f), R(0.06f, 0.22f), R(0.03f, 0.13f), C(new[] { 0x25F4EE, 0xFE2C75, 0xFFFFFF }[Num.Pick(3)], 1.3f), 0.95f, 0.8f);
                b.wide = R(1f, 6f); b.rise = 0.01f; b.fall = 0.01f; b.follow = 1f;
            }
            if (m.Beat(1, 0.13f, dt)) m.A = R(0.1f, 1.8f);
            f.Face(Spr.Square, r.At(R(-0.05f, 0.05f), m.A, 0), 0.05f, C(0x25F4EE, 1.2f), 0.5f, 0f, 0.4f, 24f);
            f.Face(Spr.Square, r.At(R(-0.08f, 0.08f), m.A - 0.07f, 0), 0.03f, C(0xFE2C75, 1.2f), 0.5f, 0f, 0.4f, 30f);
        });

        Add("Galaxy Aura", "a spinning galaxy under your feet, full of stars", 0x9A7BFF, (r, f, dt, m) =>
        {
            f.Shade(r.Feet, 3.2f, 0.75f, new Tone(0.01f, 0.004f, 0.05f));
            f.Floor(Spr.Swirl, r.Feet, 3.3f, C(0x8A5BFF, 1.2f), 0.9f, m.T * 0.7f);
            f.Floor(Spr.Swirl, r.Feet + V3.Up * (0.02f * r.K), 2.1f, C(0x3FC8FF, 1.4f), 0.7f, m.T * 1.2f);
            int stars = f.Window ? 26 : 70;
            for (int i = 0; i < stars; i++)
            {
                float k = (i + 0.5f) / stars, rad = 0.3f + k * 1.15f, a = i * 2.39996f - m.T * (1.7f - k), y = 0.12f + 0.5f * (i * 0.618f % 1f) * (1.2f - k) + 0.03f * MathF.Sin(m.T * 2f + i);
                f.Face(Spr.Core, r.Round(a, rad, y), 0.16f + 0.12f * (i % 3), i % 4 == 0 ? C(0xFFD9A8, 2.4f) : C(0xC8D8FF, 2.2f), 0.6f + 0.4f * MathF.Sin(m.T * 5f + i * 1.9f));
            }
        });
    }

    // ================================================================ behind you

    /// <summary>A ribbon along the way somebody took, from low to high meters above the ground, or flat with a width.</summary>
    static void Ribbon(Rig r, Field f, float life, Func<float, Tone> tone, float low, float high, float fade, float cover, Spr? spr = null, float wave = 0f, float time = 0f)
    {
        var uv = Along(spr); var t = r.Trace; float k = r.K;
        for (int i = 0; i + 1 < t.Count; i++)
        {
            ref var a = ref t[i]; ref var b = ref t[i + 1];
            if (b.Age > life) break;
            if (a.Cut || b.Cut) continue;
            float x = a.Age / life, y = b.Age / life, wa = wave * MathF.Sin(a.Age * 9f - time * 9f) * MathF.Min(1f, x * 5f), wb = wave * MathF.Sin(b.Age * 9f - time * 9f) * MathF.Min(1f, y * 5f);
            f.Strip(a.P + V3.Up * ((low + wa) * k), a.P + V3.Up * ((high + wa) * k), b.P + V3.Up * ((high + wb) * k), b.P + V3.Up * ((low + wb) * k), uv, tone(x), tone(y), fade * (1f - x), fade * (1f - y), cover);
        }
    }
    /// <summary>Only the middle rows of a picture, so the pieces of a ribbon join without stripes.</summary>
    static Uv Along(Spr? spr) => spr is Spr s ? FxSprites.At(s).Part(0f, 0.47f, 1f, 0.53f) : FxSprites.White;
    static void Carpet(Rig r, Field f, float life, Func<float, Tone> tone, float from, float to, float up, float fade, float cover, Spr? spr = null)
    {
        var uv = Along(spr); var t = r.Trace; float k = r.K;
        for (int i = 0; i + 1 < t.Count; i++)
        {
            ref var a = ref t[i]; ref var b = ref t[i + 1];
            if (b.Age > life) break;
            if (a.Cut || b.Cut) continue;
            float x = a.Age / life, y = b.Age / life; var h = V3.Up * (up * k);
            f.Strip(a.P + a.Side * (from * k) + h, a.P + a.Side * (to * k) + h, b.P + b.Side * (to * k) + h, b.P + b.Side * (from * k) + h, uv, tone(x), tone(y), fade * MathF.Min(1f, (1f - x) * 1.6f), fade * MathF.Min(1f, (1f - y) * 1.6f), cover);
        }
    }
    /// <summary>A place on the way that is not older than this.</summary>
    static bool OnTrace(Rig r, float age, out V3 at)
    {
        int n = 0; while (n + 1 < r.Trace.Count && r.Trace[n + 1].Age < age && !r.Trace[n + 1].Cut) n++;
        at = r.Feet; if (n < 1) return false;
        int i = Num.Pick(n); at = V3.Lerp(r.Trace[i].P, r.Trace[i + 1].P, Num.Roll()); return true;
    }

    static void Trails()
    {
        static void Add(string name, string gets, int color, Flow flow) => Looks.Add(new Look { Group = "Trails", Name = name, Gets = gets, Color = color, Flow = flow });
        int[] bow = { 0xFF3B4E, 0xFF9A2E, 0xFFE14A, 0x3DDC6A, 0x3FA9FF, 0x9B5CFF };

        Add("Rainbow", "a rainbow that flies behind you wherever you run", 0xFF7AB0, (r, f, dt, m) =>
        {
            for (int i = 0; i < 6; i++) { var c = C(bow[i], 1.15f); Ribbon(r, f, 1.5f, _ => c, 0.95f - i * 0.13f, 1.08f - i * 0.13f, 1f, 0.9f, null, 0.06f, m.T); }
            if (r.Speed > 0.5f) for (int i = m.Every(0, 12, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Spark, r.Near(0f, 0.3f, 0.3f, 1.2f), 0.8f, R(0.15f, 0.4f), C(0xFFFFFF, 2f)); b.v = Num.Ball() * 0.4f; }
        });

        Add("Ice Path", "a frozen road with ice crystals that grows behind you", 0x7FDCFF, (r, f, dt, m) =>
        {
            Carpet(r, f, 2.4f, x => Tone.Lerp(C(0xB4ECFF, 0.85f), C(0x3F9FDC, 0.6f), x), -0.42f, 0.42f, 0.03f, 0.75f, 0.8f); Carpet(r, f, 2.4f, _ => C(0xDDF8FF, 1.5f), -0.46f, -0.40f, 0.04f, 0.9f, 0.6f); Carpet(r, f, 2.4f, _ => C(0xDDF8FF, 1.5f), 0.40f, 0.46f, 0.04f, 0.9f, 0.6f);
            m.A += r.Speed * dt;
            if (m.A > 0.38f)
            {
                m.A = 0f; m.N++;
                for (int s = -1; s <= 1; s += 2)
                {
                    ref var b = ref f.Add(Spr.Shard, r.Feet + r.Trace[0].Side * (s * R(0.40f, 0.56f) * r.K), R(1.6f, 2.2f), R(0.22f, 0.55f), C(0xBFEFFF, 1.15f), 0.95f, 0.9f);
                    b.how = How.Stand; b.rise = 0.07f; b.fall = 0.25f; b.turn = s * R(0.05f, 0.35f); b.wide = 0.9f;
                }
            }
            if (r.Speed > 0.5f) for (int i = m.Every(0, 16, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Flake, r.Near(0f, 0.5f, 0f, 0.5f), 1.2f, R(0.07f, 0.13f), C(0xDDF8FF, 1.8f)); b.v = new V3(0, R(0.2f, 0.7f), 0); b.spin = 2f; }
        });

        Add("Burning Steps", "fire that burns wherever you walked", 0xFF7A2A, (r, f, dt, m) =>
        {
            Carpet(r, f, 1.5f, x => Tone.Lerp(C(0xFFB23A, 1.9f), C(0xC01A08, 0.8f), x), -0.34f, 0.34f, 0.03f, 0.8f, 0f, Spr.Beam);
            for (int i = m.Every(0, 70, dt); i > 0; i--)
                if (OnTrace(r, 1.15f, out var at))
                {
                    ref var b = ref f.Add(Spr.Flame, at + new V3(R(-0.2f, 0.2f), 0.1f, R(-0.2f, 0.2f)) * r.K, R(0.35f, 0.65f), R(0.3f, 0.6f), C(0xFFB43A, 2f), 0.9f, 0.1f);
                    b.b = C(0xFF2A08, 1.2f); b.v = new V3(0, R(0.8f, 1.6f), 0); b.grow = 0.35f; b.turn = R(-0.2f, 0.2f);
                }
            for (int i = m.Every(1, 10, dt); i > 0; i--) if (OnTrace(r, 1f, out var at)) { ref var b = ref f.Add(Spr.Ember, at, 1.1f, 0.07f, C(0xFFB050, 3f)); b.v = new V3(R(-0.3f, 0.3f), R(1f, 2.2f), R(-0.3f, 0.3f)); }
        });

        Add("Neon Wall", "a wall of light behind you, like a bike from the grid", 0x25E8FF, (r, f, dt, m) =>
        {
            // Glass in the middle, light at its upper and lower edge
            Ribbon(r, f, 2.6f, _ => C(0x18A8FF, 0.8f), 0f, 0.95f, 0.20f, 0.10f);
            Ribbon(r, f, 2.6f, _ => C(0x18C8FF, 1.5f), 0.45f, 1.45f, 0.55f, 0f, Spr.Beam); Ribbon(r, f, 2.6f, _ => C(0x2A7BFF, 1.4f), -0.45f, 0.45f, 0.55f, 0f, Spr.Beam);
            Ribbon(r, f, 2.6f, _ => C(0xBFF8FF, 2.4f), 0.92f, 0.98f, 1f, 0.5f); Ribbon(r, f, 2.6f, _ => C(0x7FE4FF, 1.8f), 0.60f, 0.625f, 0.5f, 0f); Ribbon(r, f, 2.6f, _ => C(0x7FE4FF, 1.8f), 0.30f, 0.325f, 0.5f, 0f);
            Carpet(r, f, 2.6f, _ => C(0x18B8FF, 1.2f), -0.5f, 0.5f, 0.03f, 0.55f, 0f, Spr.Beam);
        });

        Add("Star Dust", "a golden stream of sparkling stars", 0xFFD76A, (r, f, dt, m) =>
        {
            Ribbon(r, f, 0.9f, x => Tone.Lerp(C(0xFFE08A, 1.4f), C(0xFF7AC0, 1f), x), 0.20f, 1.50f, 0.42f, 0f, Spr.Beam);
            if (r.Speed > 0.5f) for (int i = m.Every(0, 60, dt); i > 0; i--)
            {
                ref var b = ref f.Add(i % 3 == 0 ? Spr.Star : i % 3 == 1 ? Spr.Spark : Spr.Ember, r.Near(0f, 0.35f, 0.15f, 1.6f), R(0.7f, 1.5f), i % 3 == 0 ? R(0.07f, 0.14f) : R(0.12f, 0.34f), C(new[] { 0xFFD76A, 0xFFF2C0, 0xFF9AD0 }[Num.Pick(3)], i % 3 == 0 ? 1.2f : 2.4f), 1f, i % 3 == 0 ? 1f : 0f);
                b.v = Num.Ball() * 0.35f; b.pull = 0.5f; b.spin = R(-3f, 3f);
            }
        });

        Add("Shadow Clones", "copies of yourself that stay behind for a moment", 0x9B7BFF, (r, f, dt, m) =>
        {
            if (r.Speed > 1f && m.Beat(0, 0.16f, dt)) { m.N++; r.Copy?.Invoke(Tone.Hue(0.58f + 0.2f * MathF.Sin(m.N * 0.5f), 0.8f, 0.9f), 0.7f); }
        });

        Add("Glow Steps", "glowing footprints in all colors of the rainbow", 0x3DDC84, (r, f, dt, m) =>
        {
            if (!r.Stepped) return;
            var c = Tone.Hue(m.N++ * 0.075f, 0.75f, 1.7f); var at = r.At(r.Left ? -0.13f : 0.13f, 0.04f, 0f);
            ref var b = ref f.Add(Spr.Foot, at, 4f, 0.46f, c, 1f, 0.3f); b.how = How.Floor; b.turn = -r.Yaw + (r.Left ? 0.12f : -0.12f); b.rise = 0.02f; b.fall = 0.5f;
            ref var g = ref f.Add(Spr.Glow, at, 1.4f, 1.0f, c, 0.6f); g.how = How.Floor; g.rise = 0.04f; g.fall = 0.9f;
            ref var w = ref f.Add(Spr.Ring, at, 0.6f, 0.3f, c, 0.8f); w.how = How.Floor; w.grow = 3.2f; w.rise = 0.02f; w.fall = 0.8f;
        });

        Add("Cloud Walk", "little clouds under every step", 0xDDEBFF, (r, f, dt, m) =>
        {
            if (r.Stepped)
            {
                ref var b = ref f.Add(Spr.Cloud, r.At(r.Left ? -0.12f : 0.12f, 0.14f, -0.05f), 1.5f, 0.46f, C(0xFFFFFF, 1f), 1f, 1f); b.grow = 1.5f; b.v = new V3(0, 0.12f, 0); b.rise = 0.05f; b.fall = 0.6f;
                for (int i = 0; i < 3; i++) { ref var p = ref f.Add(Spr.Puff, r.Near(0.05f, 0.3f, 0.05f, 0.15f), 0.9f, 0.32f, C(0xEAF4FF, 1f), 0.6f, 0.7f); p.grow = 2f; p.v = Num.Ball() * 0.3f; p.turn = R(0, 6); }
            }
        });

        Add("Pixel Trail", "falling blocks like in an old computer game", 0x3DDC84, (r, f, dt, m) =>
        {
            if (r.Speed > 0.5f) for (int i = m.Every(0, 46, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Square, r.Near(0f, 0.3f, 0.2f, 1.6f), R(0.7f, 1.2f), 0.05f * (1 + Num.Pick(3)), C(Party[Num.Pick(6)], 1.2f), 1f, 1f);
                b.v = new V3(R(-0.7f, 0.7f), R(0f, 1.6f), R(-0.7f, 0.7f)); b.pull = 5f; b.rise = 0.01f; b.fall = 0.25f; b.grow = 0.5f;
            }
        });

        Add("Bubble Trail", "soap bubbles that float up behind you", 0x9BE8FF, (r, f, dt, m) =>
        {
            for (int i = m.Every(0, r.Speed > 0.5f ? 18 : 4, dt); i > 0; i--)
            {
                ref var b = ref f.Add(Spr.Bubble, r.Near(0.1f, 0.4f, 0.1f, 1.4f), R(1.2f, 2.4f), R(0.10f, 0.34f), Tone.Lerp(C(0xBFEFFF, 1.2f), C(0xFFC0F0, 1.2f), R(0, 1)), 1f, 0.9f);
                b.v = new V3(R(-0.2f, 0.2f), R(0.3f, 0.8f), R(-0.2f, 0.2f)); b.sway = 0.08f; b.fall = 0.12f; b.grow = 1.25f;
            }
        });

        Add("Comet Tail", "a long blue tail, as if you fell from space", 0x5FA8FF, (r, f, dt, m) =>
        {
            Ribbon(r, f, 1.1f, x => Tone.Lerp(C(0xCFEAFF, 1.8f), C(0x2A5BFF, 1f), x), 0.35f, 1.45f, 0.7f, 0f, Spr.Beam); Ribbon(r, f, 0.6f, _ => C(0xFFFFFF, 1.6f), 0.75f, 1.05f, 0.8f, 0f, Spr.Beam);
            f.Face(Spr.Glow, r.At(0, 0.9f, 0), 2.0f, C(0x3F8BFF, 1.2f), MathF.Min(0.6f, r.Speed * 0.1f));
            if (r.Speed > 0.5f) for (int i = m.Every(0, 34, dt); i > 0; i--) { ref var b = ref f.Add(Spr.Ember, r.Near(0f, 0.4f, 0.3f, 1.5f), R(0.4f, 1f), R(0.08f, 0.16f), C(0xBFE0FF, 2.8f)); b.v = Num.Ball() * 0.6f; }
        });
    }

    // ================================================================ when you jump and land
    static void Dust(Field f, V3 at, float k, Tone tone, int n, float speed, float size = 0.4f, float fade = 0.6f)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * 6.2832f / n + R(-0.2f, 0.2f); var d = Num.Round(a);
            ref var b = ref f.Add(i % 2 == 0 ? Spr.Puff : Spr.Puff2, at + d * (0.25f * k) + V3.Up * (0.08f * k), R(0.5f, 0.8f), size, tone, fade, 0.8f);
            b.v = d * R(speed * 0.7f, speed) + new V3(0, 0.3f, 0); b.drag = 4f; b.grow = 2f; b.turn = R(0, 6); b.rise = 0.05f; b.fall = 0.8f;
        }
    }
    static void Around(Field f, Spr s, V3 at, float k, Tone tone, float size, float grow, float life, float fade = 1f, float turn = 0f)
    {
        ref var b = ref f.Add(s, at + V3.Up * (0.04f * k), life, size, tone, fade); b.how = How.Floor; b.grow = grow; b.rise = 0.04f; b.fall = 0.8f; b.turn = turn;
    }

    static void Jumps()
    {
        static void Add(string name, string gets, int color, Hop hop) => Looks.Add(new Look { Group = "Jumps", Name = name, Gets = gets, Color = color, Hop = hop });

        Add("Ice Spikes", "a ring of ice spikes that shoots out of the ground", 0x7FDCFF, (r, f, land) =>
        {
            if (!land) { Around(f, Spr.FrostRing, r.Feet, r.K, C(0x9FE8FF, 1.6f), 0.8f, 2.2f, 0.6f); return; }
            Around(f, Spr.FrostRing, r.Feet, r.K, C(0x9FE8FF, 1.8f), 1.2f, 2.3f, 1.1f); Around(f, Spr.Glow, r.Feet, r.K, C(0x3FA9FF, 1.4f), 3f, 1.2f, 0.7f, 0.8f);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 0.4833f + R(-0.1f, 0.1f); bool far = i % 2 == 0; var at = r.Round(a, far ? 1.05f : 0.72f, 0f);
                ref var b = ref f.Add(Spr.Shard, at, R(0.9f, 1.2f), far ? R(0.75f, 1.1f) : R(0.45f, 0.7f), C(0xBFEFFF, 1.2f), 1f, 0.92f);
                b.how = How.Stand; b.rise = 0.10f; b.fall = 0.3f; b.wide = 0.9f; b.turn = 0.45f * V3.Dot(at - r.Feet, f.Eye.Right) / r.K;
            }
            for (int i = 0; i < 18; i++) { ref var b = ref f.Add(Spr.Flake, r.Near(0.3f, 1f, 0f, 0.2f), R(0.7f, 1.2f), R(0.08f, 0.16f), C(0xDDF8FF, 2f)); b.v = new V3(R(-1f, 1f), R(1.5f, 3.2f), R(-1f, 1f)); b.pull = 4f; b.spin = 3f; }
        });

        Add("Shockwave", "a blast that rolls over the ground", 0xFFFFFF, (r, f, land) =>
        {
            float k = land ? 1f : 0.55f;
            Around(f, Spr.Wave, r.Feet, r.K, C(0xEAF6FF, 1.6f), 0.7f * k, 7.5f, 0.5f); Around(f, Spr.Ring, r.Feet, r.K, C(0xFFFFFF, 2f), 0.5f * k, 9f, 0.4f);
            Dust(f, r.Feet, r.K, C(0xE4EAF2, 0.9f), land ? 16 : 8, land ? 4.2f : 2f, 0.45f);
        });

        Add("Jump Circle", "a magic ring that spins on the spot where you jumped", 0xB57BFF, (r, f, land) =>
        {
            var c = Tone.Hue(0.74f + R(-0.12f, 0.12f), 0.6f, 1.8f);
            ref var b = ref f.Add(Spr.Rune, r.Feet + V3.Up * (0.05f * r.K), land ? 1.0f : 1.3f, 0.6f, c); b.how = How.Floor; b.grow = 3.4f; b.spin = land ? -2.4f : 2.4f; b.rise = 0.05f; b.fall = 0.6f;
            Around(f, Spr.Glow, r.Feet, r.K, c, 2.4f, 1.2f, 0.8f, 0.6f);
            for (int i = 0; i < 8; i++) { ref var s = ref f.Add(Spr.Spark, r.Round(i * 0.7854f, 0.8f, 0.1f), 0.8f, 0.3f, c); s.v = new V3(0, R(0.8f, 1.8f), 0); }
        });

        Add("Meteor Landing", "a burning crater every time you hit the ground", 0xFF7A2A, (r, f, land) =>
        {
            if (!land) { Dust(f, r.Feet, r.K, C(0xFFB46A, 0.8f), 8, 2f, 0.35f); return; }
            Around(f, Spr.Crackle, r.Feet, r.K, C(0xFF7A20, 2.4f), 2.6f, 1.15f, 1.7f, 1f, R(0, 6)); Around(f, Spr.Wave, r.Feet, r.K, C(0xFFA23A, 2f), 0.7f, 6f, 0.45f); Around(f, Spr.Glow, r.Feet, r.K, C(0xFF6A1A, 2.2f), 3.4f, 1.1f, 0.9f);
            for (int i = 0; i < 14; i++) { float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Shard, r.Round(a, 0.4f, 0.1f), R(0.7f, 1.1f), R(0.10f, 0.26f), C(0x5A4238), 1f, 1f); b.v = Num.Round(a, R(1.5f, 3.5f)) + new V3(0, R(3f, 5.5f), 0); b.pull = 13f; b.spin = R(-9f, 9f); b.fall = 0.15f; }
            for (int i = 0; i < 22; i++) { ref var b = ref f.Add(Spr.Flame, r.Near(0.2f, 0.95f, 0f, 0.2f), R(0.4f, 0.9f), R(0.4f, 0.8f), C(0xFFB43A, 2.1f), 0.9f, 0.1f); b.b = C(0xFF2A08, 1.2f); b.v = new V3(0, R(0.8f, 2.2f), 0); b.grow = 0.4f; }
            Dust(f, r.Feet, r.K, C(0x54443C, 0.8f), 12, 3.4f, 0.5f, 0.7f);
        });

        Add("Splash", "a big splash, as if the ground were a pool", 0x3FA9FF, (r, f, land) =>
        {
            Around(f, Spr.Ring, r.Feet, r.K, C(0x7FD0FF, 1.8f), 0.6f, 4.6f, 0.9f); Around(f, Spr.Wave, r.Feet, r.K, C(0x3FA9FF, 1.3f), 0.4f, 6f, 0.65f);
            for (int i = land ? 26 : 10; i > 0; i--)
            {
                float a = R(0, 6.28f); ref var b = ref f.Add(Spr.Streak, r.Round(a, 0.25f, 0.05f), R(0.5f, 0.8f), R(0.10f, 0.18f), C(0x9BDCFF, 1.6f), 0.95f, 0.3f);
                b.how = How.Fly; b.wide = 2.6f; b.v = Num.Round(a, R(0.8f, 2.2f)) + new V3(0, R(2.4f, land ? 5f : 3f), 0); b.pull = 11f; b.fall = 0.2f;
            }
            for (int i = 0; i < 7; i++) { ref var b = ref f.Add(Spr.Bubble, r.Near(0.2f, 0.7f, 0.1f, 0.4f), R(0.7f, 1.3f), R(0.10f, 0.22f), C(0xCFF0FF, 1.2f)); b.v = new V3(0, R(0.6f, 1.6f), 0); b.fall = 0.1f; }
        });

        Add("Star Pop", "a ring of stars that bursts out of the ground", 0xFFD23C, (r, f, land) =>
        {
            Around(f, Spr.Glow, r.Feet, r.K, C(0xFFC23A, 1.6f), 2f, 1.5f, 0.4f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 0.4488f; ref var b = ref f.Add(Spr.Star, r.Round(a, 0.3f, 0.1f), R(0.6f, 0.9f), R(0.16f, 0.26f), C(i % 2 == 0 ? 0xFFD23C : 0xFFF0A8, 1.2f), 1f, 1f);
                b.v = Num.Round(a, land ? 3.4f : 2f) + new V3(0, R(1.6f, 2.8f), 0); b.pull = 7f; b.drag = 1.5f; b.spin = R(-6f, 6f); b.fall = 0.3f;
            }
        });

        Add("Cloud Jump", "a fluffy cloud that catches every jump", 0xDDEBFF, (r, f, land) =>
        {
            for (int i = 0; i < 7; i++) { float a = i * 0.8976f; ref var b = ref f.Add(Spr.Cloud, r.Round(a, 0.35f, 0.12f), R(0.8f, 1.2f), R(0.4f, 0.6f), C(0xFFFFFF, 1f), 1f, 1f); b.v = Num.Round(a, land ? 1.8f : 0.9f); b.drag = 3f; b.grow = 1.3f; b.fall = 0.5f; }
            ref var s = ref f.Add(Spr.SmokeRing, r.Feet + V3.Up * (0.1f * r.K), 0.8f, 0.8f, C(0xEAF4FF), 0.9f, 0.6f); s.how = How.Floor; s.grow = 3f; s.fall = 0.8f;
        });
    }

    // ================================================================ when you hit something
    static void Hits()
    {
        static void Add(string name, string gets, int color, Burst burst) => Looks.Add(new Look { Group = "Hits", Name = name, Gets = gets, Color = color, Burst = burst });
        static void Flash(Field f, V3 at, Tone c, float size = 0.9f) { ref var b = ref f.Add(Spr.Glow, at, 0.12f, size, c, 1f); b.rise = 0.01f; b.fall = 0.9f; }
        static ref Bit Out(Field f, Spr s, V3 at, V3 dir, float speed, float life, float size, Tone c, float cover) { ref var b = ref f.Add(s, at, life, size, c, 1f, cover); b.v = (Num.Ball() * 0.8f + dir * 0.7f + new V3(0, 0.5f, 0)) * speed; b.rise = 0.01f; b.fall = 0.35f; return ref b; }

        Add("Sparks", "orange sparks with every hit", 0xFF9A3C, (f, at, size, dir) =>
        {
            Flash(f, at, C(0xFFB45A, 2.4f)); f.Add(Spr.Spark, at, 0.14f, 0.9f, C(0xFFF0D0, 2.6f)).turn = R(0, 6);
            for (int i = 0; i < 11; i++) { ref var b = ref Out(f, Spr.Streak, at, dir, R(2.5f, 6f), R(0.25f, 0.5f), R(0.07f, 0.11f), C(0xFFB050, 3f), 0f); b.b = C(0xFF4A10, 2f); b.how = How.Fly; b.wide = 3.4f; b.pull = 9f; }
        });
        Add("Dizzy Stars", "yellow stars that fly out of the enemy", 0xFFD23C, (f, at, size, dir) =>
        {
            Flash(f, at, C(0xFFD76A, 1.6f), 0.7f);
            for (int i = 0; i < 6; i++) { ref var b = ref Out(f, Spr.Star, at, dir, R(1.8f, 3.2f), R(0.5f, 0.8f), R(0.14f, 0.26f), C(0xFFD23C, 1.25f), 1f); b.spin = R(-8f, 8f); b.pull = 5f; }
        });
        Add("Love Hits", "hearts instead of pain", 0xFF5C8D, (f, at, size, dir) =>
        {
            Flash(f, at, C(0xFF6A9A, 1.4f), 0.7f);
            for (int i = 0; i < 5; i++) { ref var b = ref Out(f, Spr.Heart, at, dir, R(1.2f, 2.4f), R(0.6f, 1f), R(0.15f, 0.28f), C(i % 2 == 0 ? 0xFF3A6E : 0xFF8AB4, 1.2f), 1f); b.drag = 2f; b.pull = -1f; b.turn = R(-0.4f, 0.4f); }
        });
        Add("Snow Hits", "snowflakes and cold air with every hit", 0x9FE8FF, (f, at, size, dir) =>
        {
            Flash(f, at, C(0x7FD0FF, 1.6f), 0.8f);
            for (int i = 0; i < 8; i++) { ref var b = ref Out(f, Spr.Flake, at, dir, R(1.4f, 3f), R(0.5f, 0.9f), R(0.12f, 0.24f), C(0xDDF8FF, 2f), 0f); b.drag = 2f; b.spin = R(-4f, 4f); }
            ref var p = ref f.Add(Spr.Puff, at, 0.5f, 0.5f, C(0xCFEFFF), 0.5f, 0.6f); p.grow = 2.2f;
        });
        Add("Sword Slash", "a clean cut of light through every enemy", 0xBFE6FF, (f, at, size, dir) =>
        {
            float a = R(0, 6.28f);
            for (int i = 0; i < 2; i++) { ref var b = ref f.Add(Spr.Slash, at, 0.20f + i * 0.05f, 1.5f - i * 0.5f, i == 0 ? C(0x9BDCFF, 2.4f) : C(0xFFFFFF, 2.4f), 1f, 0.1f); b.turn = a + i * 0.2f; b.spin = 5f; b.rise = 0.02f; b.fall = 0.7f; b.grow = 1.25f; }
            for (int i = 0; i < 5; i++) { ref var b = ref Out(f, Spr.Streak, at, dir, R(2f, 4f), 0.3f, 0.07f, C(0xCFEAFF, 2.6f), 0f); b.how = How.Fly; b.wide = 3f; }
        });
        Add("Bonk Words", "BONK, POW, BAM and OOF, like in a comic", 0xFF7A3C, (f, at, size, dir) =>
        {
            ref var b = ref f.Add(Spr.Bonk + Num.Pick(8), at + new V3(R(-0.3f, 0.3f), R(0.1f, 0.5f), 0) * f.K, 0.75f, 0.62f, Tone.White * 1.05f, 1f, 1f);
            b.wide = 2f; b.v = new V3(0, 0.9f, 0); b.grow = 1.35f; b.rise = 0.05f; b.fall = 0.25f; b.turn = R(-0.25f, 0.25f);
            for (int i = 0; i < 6; i++) { ref var s = ref Out(f, Spr.Streak, at, dir, R(2.5f, 4f), 0.28f, 0.09f, C(0xFFE08A, 2.4f), 0f); s.how = How.Fly; s.wide = 3f; }
        });
        Add("Coin Hits", "gold coins that pop out of every enemy", 0xFFC93C, (f, at, size, dir) =>
        {
            Flash(f, at, C(0xFFC84A, 1.6f), 0.6f);
            for (int i = 0; i < 5; i++) { ref var b = ref Out(f, Spr.Coin, at, dir, R(1.8f, 3.4f), R(0.5f, 0.8f), R(0.13f, 0.19f), C(0xFFFFFF, 1.15f), 1f); b.pull = 9f; b.fall = 0.15f; }
        });
        Add("Confetti Hits", "a little party with every hit", 0xFF7AE0, (f, at, size, dir) =>
        {
            for (int i = 0; i < 13; i++) { ref var b = ref Out(f, Spr.Square, at, dir, R(1.8f, 4f), R(0.6f, 1.1f), R(0.05f, 0.09f), C(Party[Num.Pick(6)], 1.2f), 1f); b.wide = R(0.5f, 1.6f); b.pull = 5f; b.drag = 2f; b.spin = R(-12f, 12f); }
        });
        Add("Zap Hits", "electric shocks that jump over the enemy", 0x6FC8FF, (f, at, size, dir) =>
        {
            Flash(f, at, C(0x4FA8FF, 2f)); f.Add(Spr.Electric, at, 0.16f, 0.9f, C(0x9BD8FF, 2.2f)).turn = R(0, 6);
            var a = at + Num.Ball() * (0.5f * f.K); var c = at + Num.Ball() * (0.5f * f.K); f.During(0.14f, t => f.Zap(a, c, 0.03f, 0.2f, C(0x4FA8FF, 2.4f), 1f - t, 5));
        });
    }

    // ================================================================ when you kill something
    static void Kills()
    {
        static void Add(string name, string gets, int color, Burst burst) => Looks.Add(new Look { Group = "Kills", Name = name, Gets = gets, Color = color, Burst = burst });

        Add("Light Beam", "a pillar of light that shoots into the sky", 0xFFD76A, (f, at, size, dir) =>
        {
            float s = MathF.Max(0.7f, size * 0.6f);
            f.During(0.75f, t => { float k = (1f - t) * (1f - t); f.Stand(Spr.Beam, at, 1.5f * s * k + 0.04f, 16f, C(0xFFC84A, 2f), 0f, 1f - t); f.Stand(Spr.Beam, at, 0.6f * s * k + 0.02f, 16f, C(0xFFF6DC, 2.6f), 0f, 1f - t); });
            Around(f, Spr.Wave, at, f.K, C(0xFFC84A, 1.8f), 0.6f * s, 5f, 0.6f);
            for (int i = 0; i < 9; i++) { ref var b = ref f.Add(Spr.Ember, at + new V3(R(-0.4f, 0.4f), R(0f, 0.6f), R(-0.4f, 0.4f)) * f.K, R(0.6f, 1.1f), R(0.08f, 0.16f), C(0xFFE28A, 3f)); b.v = new V3(0, R(2f, 6f), 0); }
        });
        Add("Ice Shatter", "enemies that burst into pieces of ice", 0x7FDCFF, (f, at, size, dir) =>
        {
            var mid = at + V3.Up * (size * 0.5f * f.K); float s = MathF.Max(0.6f, size * 0.6f);
            ref var g = ref f.Add(Spr.Glow, mid, 0.18f, 1.8f * s, C(0x7FD0FF, 2f)); g.rise = 0.01f; g.fall = 0.9f;
            for (int i = 0; i < 13; i++) { ref var b = ref f.Add(Spr.Shard, mid + Num.Ball() * (0.2f * size * f.K), R(0.6f, 1.0f), R(0.18f, 0.42f) * s, C(0xBFEFFF, 1.2f), 1f, 0.9f); b.v = Num.Ball() * R(2f, 4f) + new V3(0, 1.6f, 0); b.pull = 10f; b.spin = R(-10f, 10f); b.turn = R(0, 6); b.fall = 0.25f; b.rise = 0.01f; }
            Around(f, Spr.FrostRing, at, f.K, C(0x9FE8FF, 1.6f), 0.8f * s, 2.4f, 0.9f); Dust(f, at, f.K, C(0xCFEFFF), 6, 1.6f, 0.4f, 0.5f);
        });
        Add("Firework", "a rocket that goes up and explodes in color", 0xFF7AB0, (f, at, size, dir) =>
        {
            float hue = R(0, 1), up = R(2.6f, 3.6f); var top = at + V3.Up * (up * f.K); var c = Tone.Hue(hue, 0.75f, 2.6f); bool done = false;
            f.During(0.45f, t =>
            {
                float y = 1f - (1f - t) * (1f - t);
                f.Line(at + V3.Up * (up * MathF.Max(0f, y - 0.25f) * f.K), at + V3.Up * (up * y * f.K), 0.12f, C(0xFFD9A0, 2.6f), 1f);
                if (t < 0.86f || done) return;
                done = true;
                ref var g = ref f.Add(Spr.Glow, top, 0.3f, 2.4f, c); g.rise = 0.01f; g.fall = 0.9f;
                for (int i = 0; i < 30; i++) { ref var b = ref f.Add(Spr.Streak, top, R(0.7f, 1.1f), 0.10f, i % 3 == 0 ? Tone.White * 2.4f : c); b.how = How.Fly; b.wide = 3.2f; b.v = Num.Ball() * R(2.6f, 3.8f); b.drag = 1.6f; b.pull = 2.6f; b.rise = 0.01f; b.fall = 0.5f; }
            });
        });
        Add("Lost Soul", "a ghostly skull that leaves the body", 0x8FF0D8, (f, at, size, dir) =>
        {
            var p = at + V3.Up * (size * 0.6f * f.K); float s = MathF.Max(0.4f, size * 0.35f);
            ref var b = ref f.Add(Spr.Skull, p, 1.4f, s, C(0x9FFFE4, 1.5f), 0.8f, 0.25f); b.v = new V3(0, 1.3f, 0); b.sway = 0.12f; b.grow = 1.35f; b.rise = 0.12f; b.fall = 0.6f;
            ref var g = ref f.Add(Spr.Glow, p, 1.4f, s * 2.4f, C(0x3FE0B4, 1f), 0.6f); g.v = b.v; g.sway = 0.12f; g.seed = b.seed;
            for (int i = 0; i < 8; i++) { ref var w = ref f.Add(Spr.Puff, p + Num.Ball() * (0.2f * f.K), R(0.7f, 1.3f), R(0.2f, 0.4f), C(0x7FF0D0, 0.9f), 0.5f, 0.1f); w.v = new V3(0, R(0.7f, 1.5f), 0); w.sway = 0.1f; w.grow = 0.4f; }
        });
        Add("Black Hole Kill", "a black hole that swallows what is left", 0x9B5CFF, (f, at, size, dir) =>
        {
            var c = at + V3.Up * (size * 0.5f * f.K); float s = MathF.Max(0.8f, size * 0.8f), a = R(0, 6);
            f.During(0.75f, t =>
            {
                float k = Num.Out(MathF.Min(1f, t * 5f)) * (1f - Num.Step(0.6f, 1f, t));
                f.Face(Spr.Swirl, c, 2.6f * s * k, C(0x8A4BFF, 1.8f), 1f, a - t * 16f); f.Dark(c, 1.05f * s * k, 1f); f.Face(Spr.Ring, c, 0.95f * s * k, C(0xE2CCFF, 2.4f), 0.9f);
            });
            for (int i = 0; i < 14; i++) { var d = Num.Ball(); ref var b = ref f.Add(Spr.Streak, c + d * (1.5f * s * f.K), 0.5f, 0.07f, C(0xC79BFF, 2.4f)); b.how = How.Fly; b.wide = 3f; b.v = d * (-2.8f * s); b.rise = 0.2f; b.fall = 0.1f; }
        });
        Add("Lightning Strike", "a bolt from the sky that finishes the job", 0x9BD8FF, (f, at, size, dir) =>
        {
            var top = at + new V3(R(-1.5f, 1.5f), 11f, R(-1.5f, 1.5f)) * f.K;
            f.During(0.26f, t => { float k = t < 0.5f ? 1f : 2f - t * 2f; f.Zap(at, top, 0.10f, 0.05f, C(0x4FA8FF, 3f), k, 11); if (t < 0.4f) f.Face(Spr.Glow, at + V3.Up * (0.4f * f.K), 3.4f, C(0x9BD0FF, 2.4f), 1f - t * 2f); });
            Around(f, Spr.Crackle, at, f.K, C(0x8FD0FF, 2.2f), 2.0f, 1.1f, 0.9f, 1f, R(0, 6));
            for (int i = 0; i < 10; i++) { ref var b = ref f.Add(Spr.Streak, at + V3.Up * (0.2f * f.K), R(0.3f, 0.6f), 0.08f, C(0xCFEAFF, 3f)); b.how = How.Fly; b.wide = 3.2f; b.v = Num.Ball() * 3f + new V3(0, 3f, 0); b.pull = 10f; }
        });
        Add("Confetti Party", "a confetti cannon for every enemy that falls", 0xFFC93C, (f, at, size, dir) =>
        {
            var p = at + V3.Up * (size * 0.4f * f.K);
            for (int i = 0; i < 30; i++) { ref var b = ref f.Add(Spr.Square, p, R(1.2f, 2f), R(0.06f, 0.11f), C(Party[Num.Pick(6)], 1.2f), 1f, 1f); b.wide = R(0.5f, 1.8f); b.v = new V3(R(-2f, 2f), R(3.5f, 6.5f), R(-2f, 2f)); b.pull = 6f; b.drag = 1.6f; b.spin = R(-13f, 13f); b.rise = 0.01f; b.fall = 0.2f; b.sway = 0.08f; }
        });
        Add("Coin Burst", "a fountain of gold coins", 0xFFC93C, (f, at, size, dir) =>
        {
            var p = at + V3.Up * (size * 0.4f * f.K); ref var g = ref f.Add(Spr.Glow, p, 0.25f, 1.6f, C(0xFFC84A, 2f)); g.rise = 0.01f; g.fall = 0.9f;
            for (int i = 0; i < 15; i++) { ref var b = ref f.Add(Spr.Coin, p, R(0.8f, 1.1f), R(0.16f, 0.24f), C(0xFFFFFF, 1.15f), 1f, 1f); b.v = new V3(R(-1.8f, 1.8f), R(3.4f, 5.6f), R(-1.8f, 1.8f)); b.pull = 11f; b.rise = 0.01f; b.fall = 0.12f; }
            for (int i = 0; i < 6; i++) f.Add(Spr.Spark, p + Num.Ball() * (0.5f * f.K), R(0.3f, 0.7f), R(0.3f, 0.6f), C(0xFFE8A8, 2.4f));
        });
        Add("Tombstone", "a gravestone on the spot where they fell", 0xAEB8C8, (f, at, size, dir) =>
        {
            float s = MathF.Max(0.8f, size * 0.7f); Dust(f, at, f.K, C(0x7A6A5A, 0.8f), 8, 1.6f, 0.4f, 0.7f); Graves.Put(f, at, s);
            ref var b = ref f.Add(Spr.Skull, at + V3.Up * (0.9f * s * f.K), 1.1f, 0.3f * s, C(0xDDE8F5, 1f), 0.8f, 0.6f); b.v = new V3(0, 0.8f, 0); b.sway = 0.06f;
        });
        Add("Pillow Fight", "white feathers that slowly float down", 0xF2F6FC, (f, at, size, dir) =>
        {
            var p = at + V3.Up * (size * 0.5f * f.K); ref var g = ref f.Add(Spr.Puff, p, 0.5f, 1f, C(0xFFFFFF), 0.8f, 0.8f); g.grow = 1.8f;
            for (int i = 0; i < 15; i++) { ref var b = ref f.Add(Spr.Feather, p, R(1.4f, 2.4f), R(0.16f, 0.30f), C(0xFFFFFF, 1f), 1f, 1f); b.v = Num.Ball() * R(1.5f, 3f) + new V3(0, 1.6f, 0); b.drag = 2.6f; b.pull = 1.3f; b.sway = 0.18f; b.turn = R(0, 6); b.spin = R(-2.5f, 2.5f); b.rise = 0.01f; b.fall = 0.25f; }
        });
    }
}

/// <summary>Gravestones that pop out of the ground and sink back after a while.</summary>
static class Graves
{
    sealed class Grave { public Prop Prop; public V3 At; public float Age = 99f, Size, Turn; }
    const int Most = 16;
    static readonly List<Grave> all = new();

    public static void Put(Field f, V3 at, float size)
    {
        if (f.Window) { f.During(0.85f, t => { float side = 78f * (Num.Back(t * 4f) - Num.Step(0.82f, 1f, t)); if (side > 2f) Ui.Picture("pic:tomb", f.X, f.Y - side * 0.42f, side); }); return; }
        Grave g = null;
        foreach (var o in all) if (o.Age > 3f || !o.Prop.Alive) { g = o; break; }
        if (g == null) { if (all.Count >= Most) { g = all[0]; foreach (var o in all) if (o.Age > g.Age) g = o; } else all.Add(g = new Grave()); }
        if (g.Prop == null || !g.Prop.Alive) g.Prop = new Prop("tomb", 0);
        g.At = at; g.Size = size * f.K; g.Age = 0f; g.Turn = Num.Roll(-25f, 25f);
        foreach (var t in g.Prop.Go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = f == Stage.Fx ? Stage.Layer : 7;
        var look = f.Eye.At - at; g.Turn += MathF.Atan2(look.x, look.z) * 57.2958f;
    }

    public static void Step(float dt)
    {
        foreach (var g in all)
        {
            if (g.Prop == null || !g.Prop.Alive) continue;
            g.Age += dt;
            bool on = g.Age < 3f; g.Prop.Show(on);
            if (!on) continue;
            float up = Num.Back(g.Age / 0.28f) - Num.Step(2.5f, 3f, g.Age);
            g.Prop.Put(g.At + V3.Up * ((up - 1f) * 0.62f * g.Size), UnityEngine.Quaternion.Euler(MathF.Sin(g.Age * 9f) * 4f * MathF.Max(0f, 1f - g.Age), g.Turn, 0f), g.Size);
        }
    }
}
