using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using UnityEngine;

namespace ApexMods;

/// <summary>Lines and signs that show where things are.</summary>
static class Finder
{
    public static bool Boss, Enemies, Chests, Shrines;
    public static float Range = 120f;

    const int Most = 250;               // lines at once
    static readonly Tone White = Tone.Hex(0xF3F8FC), Night = Tone.Hex(0x0D182A), Violet = Tone.Hex(0xB07BFF, 1.3f), Gold = Tone.Hex(0xFFC93C, 1.2f), Green = Tone.Hex(0x5FE08A, 1.2f),
        Ice = Tone.Hex(0x7FDCFF, 1.1f), Orange = Tone.Hex(0xFF8A3A, 1.3f), Red = Tone.Hex(0xFF4A5E, 1.4f);

    static readonly List<(V3 at, string name, string icon, Tone tone)> bosses = new();
    static readonly List<V3> chests = new(), shrines = new();
    static float nextLook;
    static int look;
    static Matrix4x4 m;

#if SELFTEST
    public static string Seen => $"{bosses.Count} boss signs ({string.Join(", ", bosses.ConvertAll(b => b.name))}), {chests.Count} chests, {shrines.Count} shrines";
    public static int Lines;
    public static V3 First => bosses[0].at;
#endif

    /// <summary>Looks for one kind of thing at a time, so no single frame gets long.</summary>
    static void Look()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.25f;
        switch (look++ % 3)
        {
            case 0: bosses.Clear(); if (Boss) LookForBoss(); break;
            case 1: chests.Clear(); if (Chests) foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableChest>()) if (!c.opening) chests.Add(c.transform.position); break;
            default: shrines.Clear(); if (Shrines) LookForShrines(); break;
        }
    }

    static void LookForBoss()
    {
        void Sign(Component c, string name, string icon, Tone tone) { V3 p = c.transform.position; bosses.Add((new V3(p.x, p.y + 3f, p.z), name, icon, tone)); }
        // After the fight the way out is what you want to find
        foreach (var p in UnityEngine.Object.FindObjectsOfType<InteractablePortal>()) if (!p.done) Sign(p, "Next Stage", "icon:portal", Ice);
        foreach (var p in UnityEngine.Object.FindObjectsOfType<InteractablePortalFinal>()) if (!p.done) Sign(p, "Way Out", "icon:portal", Ice);
        if (bosses.Count == 0)
        {
            foreach (var b in UnityEngine.Object.FindObjectsOfType<InteractableBossSpawner>()) Sign(b, "Boss Shrine", "icon:shrine", Violet);
            foreach (var b in UnityEngine.Object.FindObjectsOfType<InteractableBossSpawnerFinal>()) if (!b.done) Sign(b, "Final Boss", "icon:shrine", Red);
        }
        foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableShrineCursed>()) if (!c.done) Sign(c, "Boss Curse", "icon:skull", Orange);
    }

    static void LookForShrines()
    {
        void Take(Component c) => shrines.Add(c.transform.position);
        foreach (var c in UnityEngine.Object.FindObjectsOfType<ChargeShrine>()) if (!c.completed) Take(c);
        foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableShrineGreed>()) if (!c.done) Take(c);
        foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableShrineMoai>()) if (!c.done) Take(c);
        foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableShrineChallenge>()) if (!c.done) Take(c);
        foreach (var c in UnityEngine.Object.FindObjectsOfType<InteractableShrineMagnet>()) if (!c.done) Take(c);
    }

    /// <summary>Where a place is on the screen. Things behind you end up far outside, on the side you have to turn to.</summary>
    static bool Place(V3 p, out float x, out float y)
    {
        float w = m.m30 * p.x + m.m31 * p.y + m.m32 * p.z + m.m33;
        x = (m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03) * Ui.W / 2f; y = -(m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13) * Ui.H / 2f;
        if (w > 0.5f) { x /= w; y /= w; }
        float far = MathF.Sqrt(x * x + y * y);
        if (w <= 0.5f || far > 4000f) { float k = 4000f / MathF.Max(1f, far); x *= k; y *= k; }
        x += Ui.W / 2f; y += Ui.H / 2f;
        return w > 0.5f && x > 0f && x < Ui.W && y > 0f && y < Ui.H;
    }

    public static void Draw()
    {
#if SELFTEST
        Lines = 0;
#endif
        if (!Boss && !Enemies && !Chests && !Shrines) return;
        var cam = PlayerCamera.Instance == null ? null : PlayerCamera.Instance.camera;
        if (cam == null) return;
        Look();
        m = cam.projectionMatrix * cam.worldToCameraMatrix;
        V3 me = Mods.Player.transform.position;
        // Lines begin at your body. When it is not in the picture they come from below.
        if (Visuals.FirstPerson || !Place(me, out float x0, out float y0)) { x0 = Ui.W / 2f; y0 = Ui.H; }

        int n = 0;
        void Line(V3 at, float wide, Tone tone, float fade)
        {
            if (++n > Most) return;
            Place(at, out float x, out float y);
            Ui.Ray(Ui.Behind, x0, y0, x, y, wide, tone, fade * 0.25f, fade, 0.6f);
#if SELFTEST
            Lines++;
#endif
        }
        if (Chests) foreach (var c in chests) Line(c, 4f, Gold, 0.6f);
        if (Shrines) foreach (var c in shrines) Line(c, 4f, Green, 0.6f);
        if (Enemies)
            foreach (var e in Mods.Enemies())
            {
                if (e == null || e.IsDeadOrDyingNextFrame()) continue;
                V3 p = e.GetCenterPosition(); float dx = p.x - me.x, dy = p.y - me.y, dz = p.z - me.z; bool boss = e.IsBoss();
                if (!boss && dx * dx + dy * dy + dz * dz > Range * Range) continue;
                if (boss) Line(p, 9f, Red, 1f); else if (e.IsElite()) Line(p, 6f, Orange, 0.9f); else Line(p, 5f, Ice, 0.9f);
            }
        if (!Boss) return;
        foreach (var b in bosses) Line(b.at, 7f, b.tone, 0.85f);
        // The shrine first, then the curses from near to far. A sign that would cover another one stays away.
        signs.Clear();
        foreach (var b in bosses.OrderBy(b => b.name == "Boss Curse").ThenBy(b => Far(b.at, me))) Sign(b.at, b.name, b.icon, b.tone, me);
    }

    static readonly List<(float x, float y)> signs = new();
    static float Far(V3 a, V3 b) { float x = a.x - b.x, y = a.y - b.y, z = a.z - b.z; return MathF.Sqrt(x * x + y * y + z * z); }

    static void Sign(V3 at, string name, string icon, Tone tone, V3 me)
    {
        var far = $"{Far(at, me):0} m";
        float w = 62f + MathF.Max(Letters.Width(Face.Text, name), Letters.Width(Face.Info, far)) + 16f; const float h = 54f;
        Place(at, out float x, out float y);
        float cx = Ui.W / 2f, cy = Ui.H / 2f, ox = x - cx, oy = y - cy, ry = cy - h / 2f - 130f;
        float rx = cx - w / 2f - (ox > 0f && (Visuals.List || Visuals.Fps || Visuals.Speedo) ? 270f : 50f);       // the list of names is on the right
        float over = MathF.Max(MathF.Abs(ox) / rx, MathF.Abs(oy) / ry);
        if (over > 1f) { ox /= over; oy /= over; }
        foreach (var (sx, sy) in signs) if (MathF.Abs(sx - ox) < w + 12f && MathF.Abs(sy - oy) < h + 10f) return;
        signs.Add((ox, oy));
        if (over > 1f)
        {
            // An arrow that points out of the picture
            float l = MathF.Max(1f, MathF.Sqrt(ox * ox + oy * oy)), ax = ox / l, ay = oy / l, reach = MathF.Min(w / 2f / MathF.Max(0.01f, MathF.Abs(ax)), h / 2f / MathF.Max(0.01f, MathF.Abs(ay))) + 24f, tx = cx + ox + ax * reach, ty = cy + oy + ay * reach;
            Ui.Ray(Ui.Behind, tx, ty, tx - ax * 14f - ay * 12f, ty - ay * 14f + ax * 12f, 9f, tone, 1f, 1f, 1f); Ui.Ray(Ui.Behind, tx, ty, tx - ax * 14f + ay * 12f, ty - ay * 14f - ax * 12f, 9f, tone, 1f, 1f, 1f);
        }
        float left = cx + ox - w / 2f, top = cy + oy - h / 2f, mid = top + h / 2f;
        Ui.Box(Ui.Plate, left, top, w, h, 14, Night, 0.88f); Ui.Edge(Ui.Plate, left, top, w, h, 14, 2, tone, 0.9f);
        Ui.Picture(icon, left + 32f, mid, 38f);
        Ui.Text(Ui.Plate, Face.Text, name, left + 60f, mid - 12f + Letters.Cap(Face.Text) / 2f, White);
        Ui.Text(Ui.Plate, Face.Info, far, left + 60f, mid + 12f + Letters.Cap(Face.Info) / 2f, tone);
    }
}