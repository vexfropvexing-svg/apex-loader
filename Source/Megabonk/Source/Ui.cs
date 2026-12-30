using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexMods;

/// <summary>
/// Draws the menu and everything on the game screen. Nothing here is an object of the game: each frame a few big meshes are filled
/// with rectangles, which takes well under a millisecond and never has to be built up first.
/// All places are in pixels of a screen with 1080 lines, counted from the top left.
/// </summary>
static class Ui
{
    public const int Layer = 29;
    public static float W = 1920f, H = 1080f, S = 1f;

    // From back to front. The same four kinds twice, so a tick can sit on a picture.
    public static Sheet Plate, Behind, Pics, Icons, Over, Plate2, Pics2, Icons2, Over2, Plate3, Ice, Shine;
    static readonly List<(Sheet sheet, Material look)> photos = new();     // pictures of the game, one mesh each
    static int photosUsed;
    static Sheet[] all;
    static Camera camera;
    static Transform root;

    /// <summary>Nothing is drawn above or below these lines.</summary>
    public static float Top = -1e6f, Bottom = 1e6f;
    /// <summary>How far from those lines things begin to fade out.</summary>
    public static float SoftTop, SoftLow;
    public static float Near(float y) => (SoftTop > 0f && y < Top + SoftTop ? Num.Clamp((y - Top) / SoftTop) : 1f) * (SoftLow > 0f && y > Bottom - SoftLow ? Num.Clamp((Bottom - y) / SoftLow) : 1f);
    /// <summary>Everything that is drawn becomes this much lighter, for things that come and go.</summary>
    public static float Fade = 1f;

    public static bool Built => all != null;

    public static void Build()
    {
        if (Built) return;
        root = new GameObject("Apex Ui").transform;
        UnityEngine.Object.DontDestroyOnLoad(root.gameObject);
        const string ui = "ui", fx = "fx", pics = "pics", icons = "icons";
        int order = 0;
        Sheet New(string name, int most, string tex) => new("Apex " + name, most, Art.Light(Art.Tex[tex], 3000 + order), Layer, order++, root);
        Plate = New("plate", 3000, ui); Behind = New("behind", 3000, fx); Pics = New("pictures", 64, pics); Icons = New("icons", 192, icons); order += 40; Over = New("over", 5000, fx);
        Plate2 = New("plate 2", 2000, ui); Pics2 = New("pictures 2", 64, pics); Icons2 = New("icons 2", 64, icons); Over2 = New("over 2", 1500, fx); Plate3 = New("plate 3", 800, ui);
        Ice = new Sheet("Apex ice", 256, Art.Light(null, 3000 + order), Layer, order++, root); Shine = New("shine", 512, fx);
        all = new[] { Plate, Behind, Pics, Icons, Over, Plate2, Pics2, Icons2, Over2, Plate3, Ice, Shine };

        var go = new GameObject("Apex Ui Camera");
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(0f, 0f, -10f);
        camera = go.AddComponent<Camera>();
        camera.orthographic = true; camera.nearClipPlane = 1f; camera.farClipPlane = 20f;
        camera.cullingMask = 1 << Layer; camera.clearFlags = CameraClearFlags.Depth; camera.depth = 60f;
        camera.allowHDR = false; camera.allowMSAA = false; camera.useOcclusionCulling = false; camera.enabled = false;
        Fit();
    }

    /// <summary>Follows the size of the window. On narrow screens everything gets a bit smaller.</summary>
    public static void Fit()
    {
        S = MathF.Min(Screen.height / 1080f, Screen.width / 1720f);
        W = Screen.width / S; H = Screen.height / S;
        camera.orthographicSize = H / 2f;
    }

    /// <summary>Hands all drawings to the game. Into a texture while the menu is open, else straight onto the screen.</summary>
    public static void Finish(RenderTexture into)
    {
        bool any = false;
        foreach (var s in all) { any |= s.Count > 0; s.Show(); }
        for (int i = 0; i < photos.Count; i++) { if (i < photosUsed) { any = true; photos[i].sheet.Show(); } else photos[i].sheet.Hide(); }
        photosUsed = 0;
        if (camera.targetTexture != into) camera.targetTexture = into;
        if (camera.enabled != any) camera.enabled = any;
        Top = -1e6f; Bottom = 1e6f; SoftTop = SoftLow = 0f; Fade = 1f;
    }

    /// <summary>The same, but at once and only into the texture.</summary>
    public static void Rehearse(RenderTexture into) { Finish(into); camera.Render(); }

    // ---------- Shapes ----------

    /// <summary>Half pixels: letters are painted at double size, so on these places they stay sharp.</summary>
    public static float Half(float v) => MathF.Round(v * S * 2f) / (S * 2f);
    public static float Whole(float v) => MathF.Round(v * S) / S;

    public static void Put(Sheet s, float x0, float y0, float x1, float y1, Uv uv, Tone top, Tone low, float fadeTop, float fadeLow, float cover = 1f)
    {
        if (y1 <= Top || y0 >= Bottom || y1 <= y0) return;
        float h = y1 - y0;
        if (y0 < Top) { float t = (Top - y0) / h; uv.v1 += (uv.v0 - uv.v1) * t; top = Tone.Lerp(top, low, t); fadeTop += (fadeLow - fadeTop) * t; y0 = Top; h = y1 - y0; }
        if (y1 > Bottom) { float t = (y1 - Bottom) / h; uv.v0 += (uv.v1 - uv.v0) * t; low = Tone.Lerp(low, top, t); fadeLow += (fadeTop - fadeLow) * t; y1 = Bottom; }
        if (SoftTop > 0f || SoftLow > 0f) { fadeTop *= Near(y0); fadeLow *= Near(y1); }
        float l = x0 - W / 2f, r = x1 - W / 2f, a = H / 2f - y0, b = H / 2f - y1;
        s.Quad(new V3(l, a, 0), new V3(r, a, 0), new V3(r, b, 0), new V3(l, b, 0), uv, top, low, fadeTop * Fade, fadeLow * Fade, cover);
    }

    public static Uv Shape(string name) => Art.Spot.TryGetValue("ui:" + name, out var uv) ? uv : default;
    static readonly Dictionary<(string, int), Uv> shapes = new();
    static Uv Round(string kind, int r) { if (!shapes.TryGetValue((kind, r), out var uv)) shapes[(kind, r)] = uv = Shape(kind.Replace("#", r.ToString())); return uv; }

    /// <summary>A picture whose corners stay as they are while the middle is pulled to any size.</summary>
    static void Nine(Sheet s, float x, float y, float w, float h, Uv uv, float edge, float side, Tone top, Tone low, float fadeTop, float fadeLow, float cover)
    {
        float k = edge / side, m = MathF.Min(edge, MathF.Min(w, h) / 2f);
        Span<float> xs = stackalloc float[] { x, x + m, x + w - m, x + w }, ys = stackalloc float[] { y, y + m, y + h - m, y + h }, q = stackalloc float[] { 0f, k * m / edge, 1f - k * m / edge, 1f };
        for (int j = 0; j < 3; j++)
        {
            float a = (ys[j] - y) / h, b = (ys[j + 1] - y) / h;
            for (int i = 0; i < 3; i++)
                Put(s, xs[i], ys[j], xs[i + 1], ys[j + 1], uv.Part(q[i], q[j], q[i + 1], q[j + 1]), Tone.Lerp(top, low, a), Tone.Lerp(top, low, b), Num.Lerp(fadeTop, fadeLow, a), Num.Lerp(fadeTop, fadeLow, b), cover);
        }
    }

    /// <summary>A plate with round corners. r is one of 6 8 11 14 16 18 22 30.</summary>
    public static void Box(Sheet s, float x, float y, float w, float h, int r, Tone tone, float fade = 1f, float cover = 1f) => Box(s, x, y, w, h, r, tone, tone, fade, fade, cover);
    public static void Box(Sheet s, float x, float y, float w, float h, int r, Tone top, Tone low, float fadeTop, float fadeLow, float cover = 1f) =>
        Nine(s, Whole(x), Whole(y), Whole(w), Whole(h), Round("round#", r), r + 1f, 2 * r + 4f, top, low, fadeTop, fadeLow, cover);
    /// <summary>Only the edge of such a plate.</summary>
    public static void Edge(Sheet s, float x, float y, float w, float h, int r, int thick, Tone tone, float fade = 1f) =>
        Nine(s, Whole(x), Whole(y), Whole(w), Whole(h), Round("line#-" + thick, r), r + 1f, 2 * r + 4f, tone, tone, fade, fade, 1f);
    /// <summary>Light around a plate, r 14 or 18.</summary>
    public static void Halo(Sheet s, float x, float y, float w, float h, int r, Tone tone, float fade)
    {
        float far = r == 14 ? 22f : 26f;
        Nine(s, x - far, y - far, w + far * 2, h + far * 2, Round("glow#", r), r + far + 1f, 2 * (r + far) + 4f, tone, tone, fade, fade, 0f);
    }
    public static void Shadow(Sheet s, float x, float y, float w, float h, float fade) => Nine(s, x - 64, y - 64, w + 128, h + 128, Shape("shadow30"), 95f, 192f, Tone.Black, Tone.Black, fade, fade, 1f);
    /// <summary>A plain bar without round corners.</summary>
    public static void Fill(Sheet s, float x, float y, float w, float h, Tone tone, float fade = 1f, float cover = 1f) => Fill(s, x, y, w, h, tone, tone, fade, fade, cover);
    public static void Fill(Sheet s, float x, float y, float w, float h, Tone top, Tone low, float fadeTop, float fadeLow, float cover = 1f)
    {
        var u = Round("white", 0); u = u.Part(0.25f, 0.25f, 0.75f, 0.75f);
        Put(s, Whole(x), Whole(y), Whole(x + w), Whole(y + h), u, top, low, fadeTop, fadeLow, cover);
    }
    /// <summary>A place on the screen as the sheets count it.</summary>
    public static V3 Spot(float x, float y) => new(x - W / 2f, H / 2f - y, 0f);
    /// <summary>A bar that changes from left to right.</summary>
    public static void Side(Sheet s, float x, float y, float w, float h, Tone tone, float fadeLeft, float fadeRight, float cover = 1f)
    {
        var u = Round("white", 0); u = u.Part(0.25f, 0.25f, 0.75f, 0.75f);
        s.Quad(Spot(x, y + h), Spot(x, y), Spot(x + w, y), Spot(x + w, y + h), u, tone, tone, fadeLeft * Fade, fadeRight * Fade, cover);
    }
    /// <summary>A streak of light from one place to another, for the effects sheets.</summary>
    public static void Ray(Sheet s, float x0, float y0, float x1, float y1, float wide, Tone tone, float fade0, float fade1, float cover = 0f)
    {
        float dx = x1 - x0, dy = y1 - y0, l = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy)); dx *= wide * 0.5f / l; dy *= wide * 0.5f / l;
        s.Quad(Spot(x0 + dy, y0 - dx), Spot(x0 - dy, y0 + dx), Spot(x1 - dy, y1 + dx), Spot(x1 + dy, y1 - dx), FxSprites.At(Spr.Beam).Part(0f, 0.4f, 1f, 0.6f), tone, tone, fade0 * Fade, fade1 * Fade, cover);
    }
    /// <summary>One picture of the effects sheet, turned.</summary>
    public static void Bit(Sheet s, Spr spr, float x, float y, float w, float h, Tone tone, float fade, float turn = 0f, float cover = 0f)
    {
        if (y < Top || y > Bottom) return;
        float c = MathF.Cos(turn) * 0.5f, n = MathF.Sin(turn) * 0.5f; V3 m = Spot(x, y), r = new(c * w, n * w, 0f), u = new(-n * h, c * h, 0f);
        s.Quad(m - r + u, m + r + u, m + r - u, m - r - u, FxSprites.At(spr), tone, fade * Fade * Near(y), cover);
    }

    /// <summary>One of the small signs: dot hoop soft tick cross lens next mark cap. x and y are the middle.</summary>
    public static void Sign(Sheet s, string name, float x, float y, float w, float h, Tone tone, float fade = 1f, float cover = 1f) =>
        Put(s, Half(x - w / 2), Half(y - h / 2), Half(x - w / 2) + w, Half(y - h / 2) + h, Round(name, 0), tone, tone, fade, fade, cover);

    // ---------- Pictures ----------

    /// <summary>A crown, a character or any other cut-out picture ("pic:crown_ice") or icon ("icon:bolt"). x and y are the middle.</summary>
    public static bool Picture(string name, float x, float y, float size, float fade = 1f, bool front = false, Tone? tint = null)
    {
        if (name == null || !Art.Spot.TryGetValue(name, out var uv)) return false;
        bool pic = name[0] == 'p';
        float l = Half(x - size / 2), t = Half(y - size / 2);
        var tone = tint ?? Tone.White;
        Put(front ? pic ? Pics2 : Icons2 : pic ? Pics : Icons, l, t, l + size, t + size, uv, tone, tone, fade, fade);
        return true;
    }

    /// <summary>A picture that belongs to the game, like the icon of an item.</summary>
    public static void Photo(Texture tex, float x, float y, float size, float fade = 1f)
    {
        if (tex == null) return;
        if (photosUsed == photos.Count)
        {
            int at = 5 + photos.Count % 38;
            var look = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 + at };
            photos.Add((new Sheet("Apex photo", 1, look, Layer, at, root), look));
        }
        var (sheet, m) = photos[photosUsed++];
        if (m.mainTexture != tex) m.mainTexture = tex;
        float w = size, h = size, a = tex.width / (float)Math.Max(1, tex.height);
        if (a > 1f) h /= a; else w *= a;
        Put(sheet, x - w / 2, y - h / 2, x + w / 2, y + h / 2, new Uv(0, 0, 1, 1), Tone.White, Tone.White, fade, fade);
    }

    // ---------- Words ----------

    /// <summary>x is the left end, y the base line. Returns the width.</summary>
    public static float Text(Sheet s, Face face, string text, float x, float y, Tone tone, float fade = 1f, float cover = 1f) => Letters.Walk(s, face, text, x, y, tone, fade, cover);
    public static void Middle(Sheet s, Face face, string text, float x, float y, Tone tone, float fade = 1f, float cover = 1f) => Letters.Walk(s, face, text, x - Letters.Width(face, text) / 2f, y, tone, fade, cover);
    public static float Right(Sheet s, Face face, string text, float x, float y, Tone tone, float fade = 1f, float cover = 1f) { float w = Letters.Width(face, text); Letters.Walk(s, face, text, x - w, y, tone, fade, cover); return w; }

    /// <summary>The mountain sign of the mod.</summary>
    public static void Logo(Sheet s, float x, float y, float k, Tone snow, float fade = 1f) { Sign(s, "mark", x + 22 * k, y + 20 * k, 44 * k, 40 * k, Tone.White, fade); Sign(s, "cap", x + 22 * k, y + 20 * k, 44 * k, 40 * k, snow, fade); }
}
