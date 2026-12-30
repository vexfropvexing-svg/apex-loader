using System;
using System.Collections.Generic;
using Assets.Scripts.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace ApexMods;

enum Weather { None, Snow, Rain, Sparkle, Embers }

/// <summary>The colors of a sky, from straight above down to the horizon, and what hangs in it.</summary>
sealed class Sky
{
    public int Top, High, Low, Edge;             // the four steps of the sky
    public int Sun = 0xFFFFFF; public float SunK = 1f;       // the light on the world
    public int Shade = 0x8FA2BC;                 // the light in the shadows
    public float Fog = 1f;                       // how thick the air is, 1 is the game's own
    public float Stars; public int Curtain1, Curtain2; public float Curtains;
    public int Orb; public float OrbSize, OrbGlow, OrbUp = 0.42f; public bool Moon;
    public int Cloud; public float Clouds;
    public Weather Weather; public float Much = 1f;
    public int Land = 0xFFFFFF;                  // tints the mountains on the stage
}

static class Skies
{
    /// <summary>What the stage shows when no other sky is on.</summary>
    public static readonly Sky Night = new() { Top = 0x061020, High = 0x0B2140, Low = 0x1D4468, Edge = 0x35617F, Curtain1 = 0x2F6BFF, Curtain2 = 0x5FF0E0, Curtains = 0.42f, Weather = Weather.Snow, Much = 0.35f, Stars = 0.5f };

    public static void Register()
    {
        static void Add(string name, string gets, string icon, int color, Sky sky) => Looks.Add(new Look { Group = "Skies", Name = name, Gets = gets, Icon = "icon:" + icon, Color = color, Sky = sky });
        Add("Northern Lights", "green and purple lights that dance over the whole map", "sky_aurora", 0x7FF0C8, new Sky
        {
            Top = 0x040B1C, High = 0x0A1E3C, Low = 0x123F55, Edge = 0x1F6470, Sun = 0xA8E8E0, SunK = 0.75f, Shade = 0x5F86A8, Stars = 1f, Curtain1 = 0x35F09A, Curtain2 = 0x9A5CFF, Curtains = 1f, Land = 0xBFF0E8,
        });
        Add("Sunset", "a warm evening with a huge sun", "sky_sunset", 0xFFA05A, new Sky
        {
            Top = 0x2A2458, High = 0x8A3E78, Low = 0xF0785A, Edge = 0xFFC078, Sun = 0xFFB27A, SunK = 1.05f, Shade = 0x9A7A9A, Orb = 0xFFD08A, OrbSize = 150f, OrbGlow = 1.6f, OrbUp = 0.13f, Cloud = 0xFFA08A, Clouds = 0.6f, Fog = 0.9f, Land = 0xFFC0A8,
        });
        Add("Blood Moon", "a red night with a giant moon", "sky_blood", 0xFF4A4A, new Sky
        {
            Top = 0x0C0306, High = 0x2A060E, Low = 0x5A0E18, Edge = 0x7A1A1E, Sun = 0xFF8A7A, SunK = 0.8f, Shade = 0x7A4450, Stars = 0.5f, Orb = 0xFF5038, OrbSize = 190f, OrbGlow = 1.1f, OrbUp = 0.38f, Moon = true, Weather = Weather.Embers, Much = 0.6f, Land = 0xFF9A9A,
        });
        Add("Deep Space", "thousands of stars and glowing clouds", "sky_space", 0xB08AFF, new Sky
        {
            Top = 0x03030C, High = 0x0A0820, Low = 0x1C1244, Edge = 0x3A1E66, Sun = 0xD0C4FF, SunK = 0.8f, Shade = 0x6A62A0, Stars = 2.4f, Cloud = 0x7A3AE0, Clouds = 1.3f, Orb = 0xB8C8FF, OrbSize = 110f, OrbGlow = 0.8f, OrbUp = 0.5f, Moon = true, Fog = 0.8f, Land = 0xC8B8FF,
        });
        Add("Snowfall", "a white winter day with falling snow", "sky_snow", 0xD8F0FF, new Sky
        {
            Top = 0x7FA6C8, High = 0xA4C2DA, Low = 0xCBDDEA, Edge = 0xE2EDF4, Sun = 0xF0F6FF, SunK = 0.85f, Shade = 0xA8BACC, Fog = 1.5f, Weather = Weather.Snow, Much = 1f, Cloud = 0xFFFFFF, Clouds = 0.5f, Land = 0xF0F8FF,
        });
        Add("Rainstorm", "dark clouds, heavy rain and lightning", "sky_rain", 0x7FA8D8, new Sky
        {
            Top = 0x1E2A38, High = 0x32424F, Low = 0x4C5F6C, Edge = 0x647682, Sun = 0xB4C8DC, SunK = 0.6f, Shade = 0x64788C, Fog = 1.7f, Weather = Weather.Rain, Much = 1f, Cloud = 0x2A3644, Clouds = 1.2f, Land = 0xA8B8C8,
        });
        Add("Candy Sky", "pink and blue clouds like in a dream", "sky_candy", 0xFF9AD8, new Sky
        {
            Top = 0x6FB8FF, High = 0xA8C8FF, Low = 0xFFC4E8, Edge = 0xFFE0D0, Sun = 0xFFE4F0, SunK = 1f, Shade = 0xC0A8D8, Fog = 0.9f, Cloud = 0xFFF0FA, Clouds = 1.2f, Weather = Weather.Sparkle, Much = 0.6f, Land = 0xFFD8F0,
        });
    }

    // ---------- The sky over the map ----------

    static Sheet dome, curtains;
    static float time, flash, nextFlash = 4f;
    static readonly (V3 at, float size, float seed, int kind)[] stars = MakeStars();

    static (V3, float, float, int)[] MakeStars()
    {
        var a = new (V3, float, float, int)[520]; var dice = new System.Random(7);
        float R() => (float)dice.NextDouble();
        for (int i = 0; i < a.Length; i++)
        {
            float turn = R() * 6.2832f, up = 0.03f + 0.97f * R(), flat = MathF.Sqrt(1f - up * up);
            a[i] = (new V3(MathF.Sin(turn) * flat, up, MathF.Cos(turn) * flat), 1.5f + 5f * MathF.Pow(R(), 5f), R() * 6.28f, i % 9);
        }
        return a;
    }

    /// <summary>The sky for the game, null when the game should keep its own.</summary>
    public static Sky Now => Mods.InRun ? Looks.On("Skies")?.Sky : null;

    public static void LateTick()
    {
        var sky = Now;
        var cam = PlayerCamera.Instance == null ? null : PlayerCamera.Instance.camera;
        if (sky == null || cam == null || !Art.Ready || Menu.IsOpen) { dome?.Hide(); curtains?.Hide(); return; }
        if (dome == null)
        {
            dome = new Sheet("Apex sky", 1400, Art.Light(Art.Tex["fx"], 2600), 0, 0);
            curtains = new Sheet("Apex curtains", 200, Art.Light(Art.Tex["aurora"], 2601), 0, 0);
        }
        float dt = MyTime.paused ? 0f : Time.deltaTime; time += dt;
        var at = cam.transform.position;
        dome.Go.transform.position = at; curtains.Go.transform.position = at;
        Paint(sky, dome, curtains, 700f, time);
        if (sky.Weather != Weather.None && dt > 0f) Fall(sky, Dress.Fx, at, cam.transform.forward, dt);
    }

    /// <summary>Rings of color, stars, a moon, clouds and curtains of light, all around the viewer.</summary>
    static void Paint(Sky s, Sheet dome, Sheet curtains, float far, float t)
    {
        ReadOnlySpan<float> up = stackalloc float[] { 1.571f, 1.05f, 0.72f, 0.45f, 0.25f, 0.11f, 0f, -0.12f, -0.6f };
        Span<Tone> tones = stackalloc Tone[9];
        Tone top = Tone.Hex(s.Top), high = Tone.Hex(s.High), low = Tone.Hex(s.Low), edge = Tone.Hex(s.Edge);
        for (int i = 0; i < 9; i++) { float a = up[i]; tones[i] = a > 0.62f ? Tone.Lerp(high, top, (a - 0.62f) / 0.95f) : a > 0.2f ? Tone.Lerp(low, high, (a - 0.2f) / 0.42f) : Tone.Lerp(edge, low, Num.Clamp(a / 0.2f)); }
        if (flash > 0f) for (int i = 0; i < 9; i++) tones[i] = tones[i] + new Tone(0.5f, 0.6f, 0.8f) * flash;
        const int Around = 24;
        for (int r = 0; r < 8; r++)
        {
            float y0 = MathF.Sin(up[r]), f0 = MathF.Cos(up[r]), y1 = MathF.Sin(up[r + 1]), f1 = MathF.Cos(up[r + 1]);
            for (int i = 0; i < Around; i++)
            {
                float a = i * 6.28319f / Around, b = (i + 1) * 6.28319f / Around, sa = MathF.Sin(a), ca = MathF.Cos(a), sb = MathF.Sin(b), cb = MathF.Cos(b);
                dome.Quad(new V3(sa * f0, y0, ca * f0) * far, new V3(sb * f0, y0, cb * f0) * far, new V3(sb * f1, y1, cb * f1) * far, new V3(sa * f1, y1, ca * f1) * far, FxSprites.White, tones[r], tones[r + 1], 1f, 1f);
            }
        }
        for (int i = 0; i < stars.Length && i < s.Stars * 210; i++)
        {
            var (at, size, seed, kind) = stars[i];
            float blink = 0.65f + 0.35f * MathF.Sin(t * (0.7f + kind * 0.25f) + seed);
            Hang(dome, size > 4f ? Spr.Spark : Spr.Core, at, far * 0.98f, size * (size > 4f ? 4f : 1.7f), kind < 2 ? new Tone(0.7f, 0.85f, 1.2f) : kind == 2 ? new Tone(1.2f, 0.9f, 0.7f) : Tone.White, blink * Num.Step(0.02f, 0.2f, at.y), 0f);
        }
        if (s.Clouds > 0f)
        {
            var tone = Tone.Hex(s.Cloud);
            bool deep = s.Stars > 1.5f;
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f + t * 0.004f, high1 = (deep ? 0.12f : 0.09f) + 0.5f * (i * 0.618f % 1f), flat = MathF.Sqrt(1f - high1 * high1), size = 150f + 190f * (i * 0.381f % 1f);
                Hang(dome, i % 2 == 0 ? Spr.Puff : Spr.Puff2, new V3(MathF.Sin(a) * flat, high1, MathF.Cos(a) * flat), far * 0.96f, size, deep && i % 3 == 0 ? new Tone(tone.b, tone.g, tone.r) : tone, s.Clouds * (deep ? 0.16f : 0.42f), deep ? 0f : 0.8f, 2.1f, i * 1.7f % 0.7f - 0.35f);
            }
        }
        if (s.OrbSize > 0f)
        {
            var at = new V3(0.55f, s.OrbUp, 0.83f).Unit; var tone = Tone.Hex(s.Orb);
            Hang(dome, Spr.Glow, at, far * 0.95f, s.OrbSize * 4.2f, tone, 0.55f * s.OrbGlow, 0f);
            if (s.Moon) Hang(dome, Spr.Moon, at, far * 0.94f, s.OrbSize, tone * 1.3f, 1f, 1f); else Hang(dome, Spr.Core, at, far * 0.94f, s.OrbSize * 1.5f, tone * 3f, 1f, 0.6f);
        }
        dome.Show();

        if (s.Curtains > 0f)
        {
            for (int c = 0; c < 3; c++)
            {
                Tone low1 = Tone.Hex(c == 1 ? s.Curtain2 : s.Curtain1, 1.5f), high1 = Tone.Hex(c == 1 ? s.Curtain1 : s.Curtain2, 1.1f);
                const int Parts = 44;
                for (int i = 0; i < Parts; i++)
                {
                    (V3 lo, V3 hi, float u, float f) At(float k)
                    {
                        float a = -1.9f + k * 3.8f + c * 1.35f, wave = 0.10f * MathF.Sin(k * 9f + t * 0.22f + c * 2f) + 0.05f * MathF.Sin(k * 21f - t * 0.35f), y = 0.20f + 0.10f * c + wave, tall = 0.42f + 0.08f * MathF.Sin(k * 7f + c + t * 0.15f), d = 1f - 0.12f * MathF.Sin(k * 5f + c);
                        return (new V3(MathF.Sin(a) * d, y, MathF.Cos(a) * d) * (far * 0.9f), new V3(MathF.Sin(a + 0.05f) * d * 0.92f, y + tall, MathF.Cos(a + 0.05f) * d * 0.92f) * (far * 0.9f), k * 2.2f + t * 0.008f * (c - 1.4f), Num.Step(0f, 0.15f, k) * Num.Step(1f, 0.85f, k));
                    }
                    var p = At(i / (float)Parts); var q = At((i + 1f) / Parts); float fade = s.Curtains * 0.62f * MathF.Min(p.f, q.f);
                    curtains.Quad(p.hi, q.hi, q.lo, p.lo, new Uv(p.u, 0f, q.u, 1f), high1, low1, fade, fade, 0f);
                }
            }
            curtains.Show();
        }
        else curtains.Hide();
    }

    /// <summary>A picture on the inside of the dome, turned to the viewer in the middle.</summary>
    static void Hang(Sheet s, Spr spr, V3 way, float far, float size, Tone tone, float fade, float cover, float wide = 1f, float turn = 0f)
    {
        var right = V3.Cross(V3.Up, way).Unit; if (right.Length < 0.5f) right = new V3(1, 0, 0);
        var up = V3.Cross(way, right); float c = MathF.Cos(turn), n = MathF.Sin(turn);
        V3 r = (right * c + up * n) * (size * 0.5f * wide), u = (up * c - right * n) * (size * 0.5f), at = way * far;
        s.Quad(at - r + u, at + r + u, at + r - u, at - r - u, FxSprites.At(spr), tone, fade, cover);
    }

    // ---------- What falls from it ----------

    static readonly Memo memo = new();

    static void Fall(Sky s, Field f, V3 at, V3 ahead, float dt)
    {
        if (f == null) return;
        float k = f.K; var middle = at + new V3(ahead.x, 0, ahead.z).Unit * (9f * k);
        V3 Spot(float wide, float up) => middle + new V3(Num.Roll(-wide, wide), Num.Roll(up * 0.4f, up), Num.Roll(-wide, wide)) * k;
        switch (s.Weather)
        {
            case Weather.Snow:
                for (int i = memo.Every(0, 330 * s.Much, dt); i > 0; i--)
                {
                    bool soft = Num.Roll() < 0.6f; ref var b = ref f.Add(soft ? Spr.Core : Spr.Flake, Spot(17f, 9f), Num.Roll(2.6f, 4f), soft ? Num.Roll(0.06f, 0.13f) : Num.Roll(0.10f, 0.20f), Tone.White, 0.9f, 0.7f);
                    b.v = new V3(Num.Roll(-0.7f, 0.2f), -Num.Roll(1.7f, 3.1f), Num.Roll(-0.4f, 0.4f)); b.sway = 0.18f; b.spin = Num.Roll(-1f, 1f); b.fall = 0.15f;
                }
                break;
            case Weather.Rain:
                for (int i = memo.Every(0, 520 * s.Much, dt); i > 0; i--)
                {
                    ref var b = ref f.Add(Spr.Streak, Spot(15f, 9f), Num.Roll(0.4f, 0.62f), 0.035f, new Tone(0.55f, 0.7f, 0.85f), 0.55f, 0.1f);
                    b.how = How.Fly; b.wide = 30f; b.v = new V3(-1.6f, -21f, 0f); b.rise = 0.05f; b.fall = 0.1f;
                }
                if (Mods.InRun) for (int i = memo.Every(1, 40 * s.Much, dt); i > 0; i--)
                {
                    float a = Num.Roll(0f, 6.28f), d = Num.Roll(0.5f, 9f) * k; V3 feet = Mods.Player.GetFeetPosition();
                    ref var b = ref f.Add(Spr.Ring, feet + new V3(MathF.Sin(a) * d, 0.06f * k, MathF.Cos(a) * d), 0.3f, 0.12f, new Tone(0.7f, 0.85f, 1f), 0.5f); b.how = How.Floor; b.grow = 3f;
                }
                flash = MathF.Max(0f, flash - dt * 4f);
                if ((nextFlash -= dt) <= 0f) { nextFlash = Num.Roll(5f, 13f); flash = 1f; }
                break;
            case Weather.Sparkle:
                for (int i = memo.Every(0, 60 * s.Much, dt); i > 0; i--)
                {
                    ref var b = ref f.Add(i % 3 == 0 ? Spr.Star : Spr.Spark, Spot(12f, 6f), Num.Roll(1.5f, 2.6f), i % 3 == 0 ? 0.10f : Num.Roll(0.25f, 0.5f), Tone.Hue(Num.Roll(0.75f, 1.1f), 0.45f, 1.6f), 0.9f);
                    b.v = new V3(0.2f, -0.5f, 0f); b.sway = 0.2f; b.spin = 1f; b.rise = 0.3f;
                }
                break;
            case Weather.Embers:
                for (int i = memo.Every(0, 90 * s.Much, dt); i > 0; i--)
                {
                    ref var b = ref f.Add(Spr.Ember, Spot(14f, 5f) - new V3(0, 2.5f * k, 0), Num.Roll(2f, 3.6f), Num.Roll(0.05f, 0.11f), Tone.Hex(0xFF5A2A, 3f), 1f);
                    b.v = new V3(Num.Roll(-0.3f, 0.6f), Num.Roll(0.5f, 1.4f), 0f); b.sway = 0.25f; b.rise = 0.2f;
                }
                break;
        }
    }
}

/// <summary>The light and air of the world. Several mods and the stage of the menu want to change them, so it is all decided here, and always put back.</summary>
static class Air
{
    static IntPtr Scene() => (IntPtr)(UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle | 1);
    static readonly Held<bool> fog = new(Scene, () => RenderSettings.fog, v => RenderSettings.fog = v);
    static readonly Held<Color> haze = new(Scene, () => RenderSettings.fogColor, v => RenderSettings.fogColor = v);
    static readonly Held<float> thick = new(Scene, () => RenderSettings.fogDensity, v => RenderSettings.fogDensity = v);
    static readonly Held<Color> shade = new(Scene, () => RenderSettings.ambientLight, v => RenderSettings.ambientLight = v);
    static readonly Held<AmbientMode> mode = new(Scene, () => RenderSettings.ambientMode, v => RenderSettings.ambientMode = v);
    static readonly Held<Color> sunColor = new(Sun, () => sun.color, v => sun.color = v);
    static readonly Held<float> sunPower = new(Sun, () => sun.intensity, v => sun.intensity = v);
    static Light sun; static int sunScene;

    static IntPtr Sun()
    {
        int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if ((sun == null || sunScene != scene) && Every.Seconds("sun", 1f))
        {
            sun = null; sunScene = scene;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>()) if (l.type == LightType.Directional && l.name != Stage.LightName) { sun = l; break; }
        }
        return sun == null ? IntPtr.Zero : sun.Pointer;
    }

    public static void LateTick()
    {
        var sky = Menu.IsOpen ? null : Skies.Now;
        bool stage = Stage.Showing, plain = !stage && Mods.InRun, disco = plain && Troll.Disco, bright = plain && Visuals.FullBright;
        fog.Run(stage || plain && Visuals.NoFog, _ => false);
        haze.Run(sky != null, _ => Tone.Hex(sky.Edge).ToColor());
        thick.Run(sky != null, v => v * sky.Fog);
        bool flat = stage || disco || bright || sky != null;
        mode.Run(flat, _ => AmbientMode.Flat);
        shade.Run(flat, _ => stage ? Stage.Shade : disco ? Tone.Hue(Time.unscaledTime * 0.6f, 0.75f).ToColor() : bright ? Color.white : Tone.Hex(sky.Shade).ToColor());
        sunColor.Run(sky != null, _ => Tone.Hex(sky.Sun).ToColor());
        sunPower.Run(sky != null, v => v * sky.SunK);
    }
}
