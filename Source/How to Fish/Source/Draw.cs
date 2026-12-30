// Apex How to Fish - made by Apex Studios
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexFish;

/// <summary>Draws plates, words and light on the screen. All places are in units of a screen with 1080 lines, from the top left.</summary>
static class D
{
    public static float S = 1f, W = 1920f, H = 1080f;
    /// <summary>Everything drawn becomes this much lighter.</summary>
    public static float Fade = 1f;
    static float ox, oy;
    static Texture2D white, glow;
    static Font normal, icons;
    static readonly Dictionary<(int, int, int), GUIStyle> styles = new();

    public static readonly Color Back = Hex(0x0A1220), Side = Hex(0x0C1728), Plate = Hex(0x14233A), Lift = Hex(0x1C3150), Line = Hex(0x223A5C),
        White = Hex(0xF4FAFF), Soft = Hex(0xB4C6DC), Dim = Hex(0x8096B2), Good = Hex(0x5CE8A8), Bad = Hex(0xFF7A85), Gold = Hex(0xFFD166);
    public static Color Accent = Hex(0x7FDBFF);

    public static Color Hex(int v) => new((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
    public static Color With(this Color c, float a) => new(c.r, c.g, c.b, c.a * a);

    public static void Fit()
    {
        S = Mathf.Min(Screen.height / 1080f, Screen.width / 1500f); W = Screen.width / S; H = Screen.height / S;
        if (white != null) return;
        white = Texture2D.whiteTexture;
        glow = new Texture2D(64, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Mathf.Clamp01(1f - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f); glow.SetPixel(x, y, new Color(1, 1, 1, d * d * (3 - 2 * d))); }
        glow.Apply();
        normal = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 16);
        icons = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" }, 16);
        foreach (var f in new[] { normal, icons }) f.hideFlags = HideFlags.HideAndDontSave;
    }

    static Rect R(float x, float y, float w, float h) { float l = Mathf.Round((x - ox) * S), t = Mathf.Round((y - oy) * S); return new Rect(l, t, Mathf.Round(w * S), Mathf.Round(h * S)); }

    public static void Box(float x, float y, float w, float h, float r, Color c)
    { if (c.a * Fade > 0.004f) GUI.DrawTexture(R(x, y, w, h), white, ScaleMode.StretchToFill, true, 0, c.With(Fade), Vector4.zero, Vector4.one * r * S); }
    public static void Edge(float x, float y, float w, float h, float r, Color c, float thick = 1.5f)
    { if (c.a * Fade > 0.004f) GUI.DrawTexture(R(x, y, w, h), white, ScaleMode.StretchToFill, true, 0, c.With(Fade), Vector4.one * Mathf.Max(1f, thick * S), Vector4.one * r * S); }
    public static void Pic(Texture t, float x, float y, float w, float h, Color c, float r = 0f, ScaleMode mode = ScaleMode.ScaleToFit)
    { if (t != null) GUI.DrawTexture(R(x, y, w, h), t, mode, true, 0, c.With(Fade), Vector4.zero, Vector4.one * r * S); }
    /// <summary>Soft light, x and y are the middle.</summary>
    public static void Glow(float x, float y, float w, float h, Color c) => GUI.DrawTexture(R(x - w / 2, y - h / 2, w, h), glow, ScaleMode.StretchToFill, true, 0, c.With(Fade), 0, 0);

    static GUIStyle Style(int kind, float size, TextAnchor at)
    {
        int px = Mathf.Max(8, Mathf.RoundToInt(size * S)); var key = (kind, px, (int)at);
        if (!styles.TryGetValue(key, out var s))
        {
            if (styles.Count > 300) styles.Clear();
            styles[key] = s = new GUIStyle { font = kind == 2 ? icons : normal, fontStyle = kind == 1 ? FontStyle.Bold : FontStyle.Normal, fontSize = px, alignment = at, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            s.normal.textColor = Color.white;
        }
        return s;
    }
    static readonly GUIContent content = new();
    /// <summary>The game works with linear light, and there letters come out darker than plates.</summary>
    static Color Ink(Color c) { if (QualitySettings.activeColorSpace != ColorSpace.Linear) return c; var g = c.gamma; g.a = c.a; return g; }
    static void Words(int kind, string t, float x, float y, float size, Color c, TextAnchor at, float w)
    {
        if (string.IsNullOrEmpty(t) || c.a * Fade < 0.004f) return;
        content.text = t; var s = Style(kind, size, at); s.normal.textColor = Ink(c.With(Fade));
        s.Draw(R(x, y, w, size * 1.5f), content, false, false, false, false);
    }
    /// <summary>y is the middle of the line.</summary>
    public static void Text(string t, float x, float y, float size, Color c, bool heavy = false) => Words(heavy ? 1 : 0, t, x, y - size * 0.75f, size, c, TextAnchor.MiddleLeft, 10f);
    public static void Mid(string t, float x, float y, float size, Color c, bool heavy = false) => Words(heavy ? 1 : 0, t, x - 100f, y - size * 0.75f, size, c, TextAnchor.MiddleCenter, 200f);
    public static void Right(string t, float x, float y, float size, Color c, bool heavy = false) => Words(heavy ? 1 : 0, t, x - 10f, y - size * 0.75f, size, c, TextAnchor.MiddleRight, 10f);
    public static void Icon(string t, float x, float y, float size, Color c) => Words(2, t, x - 50f, y - size * 0.75f, size, c, TextAnchor.MiddleCenter, 100f);
    public static float Width(string t, float size, bool heavy = false) { content.text = t; return Style(heavy ? 1 : 0, size, TextAnchor.MiddleLeft).CalcSize(content).x / S; }
    /// <summary>Cuts words that are too long and puts dots behind them.</summary>
    public static string Cut(string t, float size, bool heavy, float most)
    {
        if (string.IsNullOrEmpty(t) || Width(t, size, heavy) <= most) return t;
        int n = t.Length; while (n > 1 && Width(t.Substring(0, n) + "...", size, heavy) > most) n--;
        return t.Substring(0, n).TrimEnd() + "...";
    }

    public static void Clip(float x, float y, float w, float h) { GUI.BeginClip(R(x, y, w, h)); ox = x; oy = y; }
    public static void Unclip() { GUI.EndClip(); ox = oy = 0f; }
    /// <summary>A straight line, for the finder.</summary>
    public static void Ray(float x0, float y0, float x1, float y1, Color c, float thick)
    {
        var a = new Vector2(x0, y0) * S; var b = new Vector2(x1, y1) * S; var keep = GUI.matrix; float l = (b - a).magnitude; if (l < 1f) return;
        GUI.matrix = Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg), Vector3.one) * keep;
        GUI.DrawTexture(new Rect(0, -thick * S / 2, l, Mathf.Max(1f, thick * S)), white, ScaleMode.StretchToFill, true, 0, c.With(Fade), 0, 0); GUI.matrix = keep;
    }
}
