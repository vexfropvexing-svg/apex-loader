using System;
using System.Collections.Generic;
using Assets.Scripts.Utility;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace ApexMods;

/// <summary>What you see while you play: names of everything that is on, messages, speed, keys and the other screen looks.</summary>
static class Hud
{
    static readonly Tone Accent = Tone.Hex(0x7FDCFF), White = Tone.Hex(0xF3F8FC), Dim = Tone.Hex(0xA9BCCF), Dark = Tone.Hex(0x06121F), Night = Tone.Hex(0x030814);

    sealed class Toast { public Module What; public bool? On; public float Age; }
    static readonly List<Toast> toasts = new();
    static readonly Dictionary<Module, float> there = new();
    static float fps, barsT, frostT, linesT, time;

    static float Mid(Face f, float y) => y + Letters.Cap(f) / 2f;

    /// <summary>Says what was just switched on, off or used. on is empty for things you use once.</summary>
    public static void Notice(Module m, bool? on)
    {
        if (!Screens.Notices || Menu.IsOpen) return;
        toasts.RemoveAll(t => t.What == m);
        toasts.Insert(0, new Toast { What = m, On = on });
        if (toasts.Count > 4) toasts.RemoveAt(4);
    }

    public static void Draw(float dt)
    {
        time += dt;
        fps = Num.Lerp(fps, 1f / MathF.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
        bool play = Mods.InRun && !MyTime.paused, info = play && !Visuals.HideHud;

        // Looks that lie over the whole screen
        barsT = Num.Toward(barsT, play && Screens.Bars ? 1f : 0f, 7f, dt);
        if (barsT > 0.01f) { float h = 116f * barsT; Ui.Fill(Ui.Plate, 0f, 0f, Ui.W, h, Tone.Black); Ui.Fill(Ui.Plate, 0f, Ui.H - h, Ui.W, h, Tone.Black); }
        frostT = Num.Move(frostT, play && Screens.Frost ? 1f : 0f, dt * 1.4f);
        if (frostT > 0f) Frost(Num.Out(frostT));
        if (play && Screens.Lines) Wind(dt); else linesT = 0f;
        if (play && Screens.EnemyGlow) Glow();
        if (play && !Visuals.HideHud) Finder.Draw();

        if (info)
        {
            if (Screens.Crosshair) Cross();
            if (Screens.Keystrokes) Keys();
            Names(dt);
        }
        if (Screens.Watermark && !Visuals.HideHud) { Ui.Logo(Ui.Plate, Ui.W - 158f, Ui.H - 56f, 0.62f, Accent, 0.9f); Ui.Text(Ui.Plate, Face.Text, "Apex Mods", Ui.W - 122f, Mid(Face.Text, Ui.H - 43f), White, 0.9f); }
        Toasts(dt);
    }

    // ---------- Names of what is on ----------

    static void Names(float dt)
    {
        float y = 402f, right = Ui.W - 22f;
        void Line(string icon, string text, Tone tone, float t)
        {
            float slide = (1f - Num.Out(t)) * 60f, w = Letters.Width(Face.Text, text) + 70f; Ui.Fade = t;
            Ui.Side(Ui.Plate, right - w + slide, y, w + 22f, 27f, Night, 0f, 0.55f);
            Ui.Picture(icon, right - 13f + slide, y + 13.5f, icon != null && icon[0] == 'p' ? 27f : 23f);
            Ui.Right(Ui.Plate, Face.Text, text, right - 32f + slide, Mid(Face.Text, y + 13.5f), tone);
            Ui.Fade = 1f; y += 28f * t;
        }
        if (Visuals.Fps) Line("icon:monitor", $"{fps:0} FPS", Accent, 1f);
        if (Visuals.Speedo) Line("icon:gauge", $"{Mods.Player.playerMovement.GetSpeedHorizontal():0} m/s", Accent, 1f);
        if (!Visuals.List) return;
        int more = 0;
        foreach (var m in Modules.All)
        {
            if (m.Quiet || m.On == null) continue;
            bool on = m.Active; there.TryGetValue(m, out float t);
            if (!on && t <= 0f) continue;
            there[m] = t = Num.Move(t, on ? 1f : 0f, dt * 5f);
            if (t <= 0f) continue;
            if (y > Ui.H - 150f) { more++; continue; }
            Line(m.Icon ?? (m.Look.Group == "Trails" ? "pic:run" : m.Look.Group is "Hits" or "Kills" ? "icon:monster" : "pic:stand"), m.Name, White, t);
        }
        if (more > 0) Line(null, "and " + more + " more", Dim, 1f);
    }

    static void Toasts(float dt)
    {
        const float Seconds = 1.9f;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            var t = toasts[i]; t.Age += dt;
            if (t.Age > Seconds) { toasts.RemoveAt(i); continue; }
            float come = Num.Out(t.Age / 0.2f) * Num.Clamp((Seconds - t.Age) / 0.25f), y = Ui.H - 176f - i * 56f + (1f - come) * 18f;
            string word = t.On == null ? "" : t.On.Value ? "On" : "Off";
            float name = Letters.Width(Face.Name, t.What.Name), w = 60f + name + (word == "" ? 24f : 20f + Letters.Width(Face.Name, word) + 24f), x = (Ui.W - w) / 2f;
            Ui.Fade = come;
            Ui.Box(Ui.Plate, x, y, w, 46f, 22, Tone.Hex(0x0D182A), 0.92f); Ui.Edge(Ui.Plate, x, y, w, 46f, 22, 1, Tone.Hex(0x24405A), 0.9f);
            Ui.Picture(t.What.Icon ?? "pic:stand", x + 32f, y + 23f, 36f);
            Ui.Text(Ui.Plate, Face.Name, t.What.Name, x + 58f, Mid(Face.Name, y + 23f), White);
            if (word != "") Ui.Text(Ui.Plate, Face.Name, word, x + 58f + name + 20f, Mid(Face.Name, y + 23f), t.On.Value ? Accent : Dim);
            Ui.Fade = 1f;
        }
    }

    // ---------- Screen looks ----------

    static void Cross()
    {
        float x = Ui.W / 2f, y = Ui.H / 2f;
        void Bar(float dx, float dy, float w, float h) { Ui.Fill(Ui.Plate, x + dx - 1f, y + dy - 1f, w + 2f, h + 2f, Tone.Black, 0.55f); Ui.Fill(Ui.Plate, x + dx, y + dy, w, h, White); }
        Bar(-16f, -1f, 10f, 2f); Bar(6f, -1f, 10f, 2f); Bar(-1f, -16f, 2f, 10f); Bar(-1f, 6f, 2f, 10f); Bar(-1f, -1f, 2f, 2f);
    }

    static readonly float[] keyT = new float[6];
    static void Keys()
    {
        float x = 28f, y = Ui.H - 268f;
        void One(int i, KeyCode k, string name, float dx, float dy, float w)
        {
            float t = keyT[i] = Num.Toward(keyT[i], Input.GetKey(k) ? 1f : 0f, 26f, Time.unscaledDeltaTime);
            Ui.Box(Ui.Plate, x + dx, y + dy, w, 46f, 11, Tone.Lerp(Tone.Hex(0x0D182A), Accent, t), 0.72f + 0.2f * t);
            Ui.Middle(Ui.Plate, Face.Name, name, x + dx + w / 2f, Mid(Face.Name, y + dy + 23f), Tone.Lerp(White, Dark, t), 1f, 1f + t);
        }
        One(0, KeyCode.W, "W", 52f, 0f, 46f); One(1, KeyCode.A, "A", 0f, 52f, 46f); One(2, KeyCode.S, "S", 52f, 52f, 46f); One(3, KeyCode.D, "D", 104f, 52f, 46f); One(4, KeyCode.Space, "Space", 0f, 104f, 150f);
    }

    /// <summary>Ice grows from the corners and lies on the edges.</summary>
    static void Frost(float t)
    {
        var ice = Tone.Hex(0xD8F2FF); float side = 420f * (0.35f + 0.65f * t), glow = (0.20f + 0.03f * MathF.Sin(time * 1.3f)) * t; var fern = Ui.Shape("fern");
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 == 1, top = i > 1; float x = right ? Ui.W - side : 0f, y = top ? 0f : Ui.H - side;
            var uv = new Uv(right ? fern.u1 : fern.u0, top ? fern.v1 : fern.v0, right ? fern.u0 : fern.u1, top ? fern.v0 : fern.v1);
            Ui.Put(Ui.Plate, x, y, x + side, y + side, uv, ice, ice, 0.75f * t, 0.75f * t);
        }
        Ui.Fill(Ui.Plate, 0f, 0f, Ui.W, 150f, ice, ice, glow, 0f, 0.8f); Ui.Fill(Ui.Plate, 0f, Ui.H - 150f, Ui.W, 150f, ice, ice, 0f, glow, 0.8f);
        Ui.Side(Ui.Plate, 0f, 0f, 170f, Ui.H, ice, glow, 0f, 0.8f); Ui.Side(Ui.Plate, Ui.W - 170f, 0f, 170f, Ui.H, ice, 0f, glow, 0.8f);
    }

    static void Wind(float dt)
    {
        float speed = Mods.Player.playerMovement.GetSpeedHorizontal(); linesT = Num.Toward(linesT, Num.Clamp((speed - 13f) / 26f), 5f, dt);
        if (linesT < 0.02f) return;
        float cx = Ui.W / 2f, cy = Ui.H / 2f, far = MathF.Sqrt(cx * cx + cy * cy);
        for (int i = 0; i < 46; i++)
        {
            float round = time * (1.5f + i % 5 * 0.28f) + i * 0.377f, t = round - MathF.Floor(round), a = (i * 2.39996f + MathF.Floor(round) * 1.7f) % 6.2832f;
            float r0 = far * (0.50f + 0.55f * t), r1 = r0 + far * (0.10f + 0.16f * linesT), c = MathF.Cos(a), s = MathF.Sin(a), fade = MathF.Sin(t * MathF.PI) * 0.55f * linesT;
            Ui.Ray(Ui.Behind, cx + c * r0, cy + s * r0, cx + c * r1, cy + s * r1, 3f + 4f * t, White, 0f, fade);
        }
    }

    /// <summary>A light on every enemy that also shines through walls.</summary>
    static void Glow()
    {
        var cam = PlayerCamera.Instance == null ? null : PlayerCamera.Instance.camera;
        if (cam == null) return;
        var m = cam.projectionMatrix * cam.worldToCameraMatrix; int n = 0;
        foreach (var e in Mods.Enemies())
        {
            if (e == null || e.IsDeadOrDyingNextFrame()) continue;
            V3 p = e.GetCenterPosition(); float w = m.m30 * p.x + m.m31 * p.y + m.m32 * p.z + m.m33;
            if (w < 1f || w > 260f || ++n > 220) continue;
            float x = (m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03) / w, y = (m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13) / w;
            if (MathF.Abs(x) > 1.1f || MathF.Abs(y) > 1.1f) continue;
            float size = Math.Clamp(e.GetHeight() * m.m11 / w * Ui.H * 0.5f, 14f, 600f), px = (x * 0.5f + 0.5f) * Ui.W, py = (0.5f - y * 0.5f) * Ui.H;
            var tone = e.IsBoss() ? Tone.Hex(0xFF4A5E, 1.4f) : e.IsElite() ? Tone.Hex(0xFFC23A, 1.3f) : Tone.Hex(0x9A6BFF, 1.2f);
            Ui.Bit(Ui.Behind, Spr.Glow, px, py, size * 1.7f, size * 1.9f, tone, 0.62f); Ui.Bit(Ui.Behind, Spr.Core, px, py, size * 0.5f, size * 0.5f, tone, 0.35f);
        }
    }
}

/// <summary>Switches of the screen looks, and the color moods.</summary>
static class Screens
{
    public static bool Crosshair, Notices = true, Keystrokes, Watermark, Frost, Lines, Bars, EnemyGlow;
    /// <summary>0 is the game's own look, then vivid, warm, cold, old film.</summary>
    public static int Mood;

    static readonly PostProcessVolume[] moods = new PostProcessVolume[5];

    public static void LateTick()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 1; i < moods.Length; i++)
        {
            bool on = Mood == i && Mods.InRun;
            if (moods[i] == null) { if (!on) continue; moods[i] = Make(i); if (moods[i] == null) { Mood = 0; return; } }
            float w = Num.Move(moods[i].weight, on ? 1f : 0f, dt * 3f); if (w != moods[i].weight) moods[i].weight = w;
            if (moods[i].enabled != w > 0f) moods[i].enabled = w > 0f;
        }
    }

    static PostProcessVolume Make(int mood)
    {
        var layer = UnityEngine.Object.FindObjectOfType<PostProcessLayer>();
        if (layer == null) return null;
        int at = 0; while (at < 31 && (layer.volumeLayer.value & 1 << at) == 0) at++;
        var c = ScriptableObject.CreateInstance<ColorGrading>();
        c.enabled.Override(true); c.gradingMode.Override(GradingMode.HighDefinitionRange);
        switch (mood)
        {
            case 1: c.saturation.Override(42f); c.contrast.Override(14f); c.postExposure.Override(0.12f); break;
            case 2: c.temperature.Override(34f); c.tint.Override(6f); c.saturation.Override(12f); c.contrast.Override(6f); c.postExposure.Override(0.05f); break;
            case 3: c.temperature.Override(-38f); c.saturation.Override(-8f); c.contrast.Override(8f); break;
            default: c.saturation.Override(-100f); c.contrast.Override(26f); c.postExposure.Override(0.1f); break;
        }
        var list = new Il2CppReferenceArray<PostProcessEffectSettings>(1); list[0] = c;
        var v = PostProcessManager.instance.QuickVolume(at, 80f, list);
        v.weight = 0f; UnityEngine.Object.DontDestroyOnLoad(v.gameObject);
        return v;
    }
}
