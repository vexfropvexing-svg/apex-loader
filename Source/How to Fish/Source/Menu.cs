// Apex How to Fish - made by Apex Studios
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ApexFish;

enum Page { Home, Player, Fishing, Combat, Boat, Spawn, World, Money, Visuals, Finder, Settings }

/// <summary>The menu. It is drawn anew each frame, so nothing has to be built when it opens.</summary>
static class Menu
{
    const float PW = 1240f, PH = 780f, SideW = 232f, RowH = 66f, Gap = 10f;
    static readonly (Page page, string name, string icon)[] pages =
    {
        (Page.Home, "Home", "\uE80F"), (Page.Player, "Player", "\uE77B"), (Page.Fishing, "Fishing", "\uEB42"), (Page.Combat, "Combat", "\uE945"), (Page.Boat, "Boat", "\uE7E3"),
        (Page.Spawn, "Spawn", "\uE710"), (Page.World, "World", "\uE909"), (Page.Money, "Money and unlocks", "\uE8C7"), (Page.Visuals, "Visuals", "\uE790"), (Page.Finder, "Finder", "\uE721"), (Page.Settings, "Settings", "\uE713"),
    };

    public static bool Open;
    public static Page Now = Page.Home;
    static float shown, pageShown = 1f, sideY = -1f, scroll, scrollTo, most;
    static bool click, held, rightClick, middleClick; static float wheel; static Vector2 mouse;
    static Row dragging, binding; static string search = ""; static bool typing;
    static readonly Dictionary<object, float> glide = new();
    static RenderTexture frost; static bool frostReady;
    static EventSystem asleep;

    // ---------- Small motions ----------
    static float Glide(object key, float to, float speed = 14f)
    {
        glide.TryGetValue(key, out var v); v = Mathf.Lerp(v, to, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime)); if (Mathf.Abs(v - to) < 0.002f) v = to; glide[key] = v; return v;
    }

    public static void Toggle(bool to)
    {
        if (Open == to) return;
        Open = to; binding = null; dragging = null; typing = false;
        if (to) { frostReady = false; Plugin.Me.StartCoroutine(Frost()); }
        else { search = ""; Settings.Save(); }
        var input = GameInfo._instance != null ? GameInfo.Input : null;
        if (input != null) { if (to) input.DeactivateInput(); else input.ActivateInput(); }
        if (to) { asleep = EventSystem.current; if (asleep != null) asleep.enabled = false; } else if (asleep != null) { asleep.enabled = true; asleep = null; }
        if (!to) PlayerCamera.ToggleMouse(MainMenuManager.IsInMenu || PauseManager.IsPaused);
    }

    /// <summary>One blurred picture of the game for behind the plate.</summary>
    static IEnumerator Frost()
    {
        yield return new WaitForEndOfFrame();
        var full = RenderTexture.GetTemporary(Screen.width, Screen.height, 0); ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
        RenderTexture last = full;
        for (int i = 0, w = Screen.width / 2, h = Screen.height / 2; i < 5; i++, w = Mathf.Max(8, w / 2), h = Mathf.Max(8, h / 2)) { var next = RenderTexture.GetTemporary(w, h, 0); next.filterMode = FilterMode.Bilinear; Graphics.Blit(last, next); RenderTexture.ReleaseTemporary(last); last = next; }
        if (frost == null) frost = new RenderTexture(310, 195, 0) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        float sx = PW / D.W, sy = PH / D.H; bool flip = SystemInfo.graphicsUVStartsAtTop;
        Graphics.Blit(last, frost, new Vector2(sx, flip ? -sy : sy), new Vector2((1 - sx) / 2, flip ? (1 + sy) / 2 : (1 - sy) / 2)); RenderTexture.ReleaseTemporary(last); RenderTexture.active = null; frostReady = true;
    }

    // ---------- Keys ----------
    public static void Tick()
    {
        var k = Keyboard.current; var m = Mouse.current; if (k == null) return;
        if (binding != null) Bind(k);
        else if (k[Settings.MenuKey].wasPressedThisFrame) Toggle(!Open);
        else if (Open && k.escapeKey.wasPressedThisFrame) { if (typing || search != "") { typing = false; search = ""; } else Toggle(false); }
        else if (!Open && !ChatManager.IsTyping) foreach (var r in Mods.Rows) if (r.Key != Key.None && k[r.Key].wasPressedThisFrame) { r.Press(); if (r is Switch s) Hud.Say(r.Name + (s.On ? " on" : " off"), s.On ? D.Good : D.Dim); }
        if (m != null) { click |= m.leftButton.wasPressedThisFrame; held = m.leftButton.isPressed; rightClick |= m.rightButton.wasPressedThisFrame; middleClick |= m.middleButton.wasPressedThisFrame; wheel += m.scroll.ReadValue().y; var p = m.position.ReadValue(); mouse = new Vector2(p.x, Screen.height - p.y) / Mathf.Max(0.01f, D.S); }
        if (!held) dragging = null;
        if (Open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; PlayerCamera._mouseLocked = false; }
        shown = Mathf.MoveTowards(shown, Open ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        pageShown = Mathf.MoveTowards(pageShown, 1f, Time.unscaledDeltaTime * 5f);
    }
    static void Bind(Keyboard k)
    {
        foreach (KeyControl c in k.allKeys)
        {
            if (c == null || !c.wasPressedThisFrame) continue;
            if (binding == Mods.MenuKeyRow) { if (c.keyCode != Key.Escape) Settings.MenuKey = c.keyCode; }
            else if (c.keyCode == Key.Escape || c.keyCode == Key.Backspace) binding.Key = Key.None;
            else if (c.keyCode != Settings.MenuKey) binding.Key = c.keyCode;
            binding = null; return;
        }
    }
    public static void Typed(char c)
    {
        if (!Open || binding != null || !typing) return;
        if (c == '\b') { if (search.Length > 0) search = search.Substring(0, search.Length - 1); }
        else if (!char.IsControl(c) && search.Length < 28) search += c;
        scrollTo = 0f;
    }
    public static void Go(Page p) { if (Now != p || search != "") { Now = p; search = ""; typing = false; pageShown = 0f; scroll = scrollTo = 0f; } }

    static bool Over(float x, float y, float w, float h) => mouse.x >= x && mouse.x < x + w && mouse.y >= y && mouse.y < y + h && (clipTop <= mouse.y && mouse.y < clipLow);
    static float clipTop = -1e6f, clipLow = 1e6f;
    static bool Hit(float x, float y, float w, float h) { if (!click || !Over(x, y, w, h)) return false; click = false; return true; }

    // ---------- Drawing ----------
    public static void Draw()
    {
        if (shown <= 0f) { click = rightClick = middleClick = false; wheel = 0f; return; }
        float t = 1f - Mathf.Pow(1f - shown, 3f); D.Fade = t;
        D.Box(0, 0, D.W, D.H, 0, Color.black.With(0.38f));
        float x = Mathf.Round((D.W - PW) / 2), y = Mathf.Round((D.H - PH) / 2 + (1f - t) * 26f);
        D.Glow(x + PW / 2, y + PH / 2, PW * 1.5f, PH * 1.6f, D.Accent.With(0.10f)); D.Box(x - 1, y + 14, PW + 2, PH, 26, Color.black.With(0.35f));
        if (frostReady) D.Pic(frost, x, y, PW, PH, Color.white, 24, ScaleMode.StretchToFill);
        D.Box(x, y, PW, PH, 24, D.Back.With(frostReady ? 0.8f : 0.97f)); D.Edge(x, y, PW, PH, 24, D.Accent.With(0.22f));
        Sidebar(x, y); Head(x + SideW, y); Body(x + SideW + 26, y + 104, PW - SideW - 52, PH - 104 - 20);
        click = rightClick = middleClick = false; wheel = 0f; D.Fade = 1f;
    }

    static void Sidebar(float x, float y)
    {
        D.Box(x + 12, y + 12, SideW - 12, PH - 24, 16, D.Side.With(0.72f));
        float lx = x + 34, ly = y + 34; Mark(lx, ly, 1f);
        D.Text("Apex", lx + 46, ly + 8, 21, D.White, true); D.Text("How to Fish", lx + 46, ly + 29, 13.5f, D.Dim);
        float row = y + 98; int at = Array.FindIndex(pages, p => p.page == Now); float want = row + at * 48f; sideY = sideY < 0 || shown < 1f ? want : Mathf.Lerp(sideY, want, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        if (search == "") { D.Box(x + 22, sideY, SideW - 32, 42, 11, D.Accent.With(0.16f)); D.Box(x + 22, sideY + 11, 3.5f, 20, 1.7f, D.Accent); }
        foreach (var p in pages)
        {
            bool on = p.page == Now && search == "", over = Over(x + 22, row, SideW - 32, 44); float g = Glide(p.name, on ? 1f : over ? 0.6f : 0f);
            if (!on) D.Box(x + 22, row, SideW - 32, 42, 11, D.Lift.With(0.5f * g));
            D.Icon(p.icon, x + 48, row + 21, 17, Color.Lerp(D.Dim, D.Accent, g)); D.Text(p.name, x + 70, row + 21, 15.5f, Color.Lerp(D.Soft, D.White, g), on);
            if (Hit(x + 22, row, SideW - 32, 44)) Go(p.page); row += 48f;
        }
        D.Text("Made by Apex Studios", x + 34, y + PH - 52, 13, D.Accent, true); D.Text("Version " + Plugin.Version, x + 34, y + PH - 33, 12, D.Dim);
    }
    /// <summary>The mountain sign.</summary>
    static void Mark(float x, float y, float k)
    {
        for (int i = 0; i < 34; i++) { float f = i / 33f, half = 17f * f * k; D.Box(x + 18 * k - half, y + i * k, Mathf.Max(1f, half * 2), 1.4f * k, 0, f < 0.36f ? D.Accent : D.White); }
        for (int i = 0; i < 13; i++) { float half = 6.5f * (i / 12f) * k; D.Box(x + 18 * k - half, y + (22 + i) * k, half * 2, 1.4f * k, 0, D.Side); }
    }

    static void Head(float x, float y)
    {
        float w = PW - SideW; string title = search != "" ? "Search" : pages.First(p => p.page == Now).name;
        D.Text(title, x + 28, y + 44, 29, D.White, true);
        string state = Game.Ready ? Game.Alone ? "In your world" : "You are the host" : Game.Playing ? "Only the host can use mods" : "Load a world to use the mods";
        D.Box(x + 29, y + 72, 8, 8, 4, Game.Ready ? D.Good : D.Gold); D.Text(state, x + 45, y + 76, 13.5f, D.Dim);
        float sx = x + w - 306, sy = y + 30; bool over = Over(sx, sy, 280, 42);
        D.Box(sx, sy, 280, 42, 12, D.Plate); D.Edge(sx, sy, 280, 42, 12, typing ? D.Accent : D.Line.With(over ? 1f : 0.6f)); D.Icon("\uE721", sx + 22, sy + 21, 15, D.Dim);
        bool blink = typing && Time.unscaledTime % 1f < 0.55f; D.Text(search == "" && !typing ? "Search all mods" : search + (blink ? "|" : ""), sx + 42, sy + 21, 15, search == "" && !typing ? D.Dim : D.White);
        if (search != "") { D.Icon("\uE711", sx + 258, sy + 21, 12, D.Soft); if (Hit(sx + 240, sy, 40, 42)) { search = ""; typing = false; } }
        if (Hit(sx, sy, 280, 42)) typing = true; else if (click) typing = false;
    }

    static void Body(float x, float y, float w, float h)
    {
        clipTop = y; clipLow = y + h; if (Over(x - 20, y, w + 40, h)) scrollTo -= Mathf.Sign(wheel) * (Mathf.Abs(wheel) > 0.01f ? 92f : 0f);
        scrollTo = Mathf.Clamp(scrollTo, 0, Mathf.Max(0, most - h)); scroll = Mathf.Lerp(scroll, scrollTo, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
        float keep = D.Fade; float p = 1f - Mathf.Pow(1f - pageShown, 3f); D.Fade *= p; D.Clip(x, y, w + 14, h); float at = y - scroll + (1f - p) * 14f, start = at;
        if (search != "") at = Found(x, at, w); else if (Now == Page.Home) at = Home(x, at, w); else if (Now == Page.Spawn) at = Spawn(x, at, w); else at = List(Mods.Rows.Where(r => r.Page == Now), x, at, w, true);
        most = at - start; D.Unclip(); D.Fade = keep; clipTop = -1e6f; clipLow = 1e6f;
        if (most > h + 1) { float len = Mathf.Max(40, h * h / most); D.Box(x + w + 15, y + (h - len) * scroll / Mathf.Max(1, most - h), 4, len, 2, D.Accent.With(0.5f)); }
    }

    static float List(IEnumerable<Row> rows, float x, float y, float w, bool heads)
    {
        string group = null; int col = 0; float cw = (w - Gap) / 2;
        foreach (var r in rows)
        {
            if (heads && r.Group != group) { if (col == 1) { y += RowH + Gap; col = 0; } if (group != null) y += 12; group = r.Group; D.Text(group, x + 2, y + 13, 14.5f, D.Accent, true); y += 34; }
            One(r, x + col * (cw + Gap), y, cw); if (++col == 2) { col = 0; y += RowH + Gap; }
        }
        return col == 1 ? y + RowH + Gap : y;
    }

    static void One(Row r, float x, float y, float w)
    {
        if (y > clipLow || y + RowH < clipTop) return;
        bool over = Over(x, y, w, RowH) && dragging == null || dragging == r, lit = r is Switch { On: true } || r is Slider sl && sl.Changed; float g = Glide(r, over ? 1f : 0f), on = Glide((r, 1), lit ? 1f : 0f);
        D.Box(x, y, w, RowH, 14, Color.Lerp(D.Plate, D.Lift, g * 0.7f).With(0.82f)); if (on > 0) D.Edge(x, y, w, RowH, 14, D.Accent.With(0.42f * on));
        float room = r is Slider ? w - 236 : r is Choice ? w - 214 : r is Switch ? w - 100 : w - 60; string key = binding == r ? "Press a key" : r.Key != Key.None ? r.Key.ToString() : null;
        if (key != null) { float kw = D.Width(key, 12, true) + 14; room -= kw + 8; }
        string name = D.Cut(r.Name, 16, true, room); D.Text(name, x + 18, y + 23, 16, D.White, true);
        if (key != null) { float nx = x + 26 + D.Width(name, 16, true), kw = D.Width(key, 12, true) + 14; D.Box(nx, y + 13, kw, 20, 6, D.Accent.With(binding == r ? 0.45f : 0.2f)); D.Mid(key, nx + kw / 2, y + 23, 12, D.Accent, true); }
        D.Text(D.Cut(r.Hint, 13, false, r is Slider ? w - 236 : r is Choice ? w - 214 : w - 110), x + 18, y + 45, 13, D.Dim);
        if (r.Star) D.Icon("\uE735", x + w - 11, y + 11, 9, D.Gold);
        if (over && rightClick) { rightClick = false; r.Star = !r.Star; }
        if (over && middleClick && !(r is Slider) && !(r is Choice)) { middleClick = false; binding = r; }
        switch (r)
        {
            case Switch s:
                float k = Glide((r, 2), s.On ? 1f : 0f, 18f), tx = x + w - 66, ty = y + 20; D.Box(tx, ty, 48, 26, 13, Color.Lerp(D.Line, D.Accent, k)); if (k > 0) D.Glow(tx + 24, ty + 13, 90, 62, D.Accent.With(0.16f * k));
                D.Box(tx + 3 + 22 * k, ty + 3, 20, 20, 10, Color.Lerp(D.Soft, Color.white, k)); if (Hit(x, y, w, RowH)) s.Press(); break;
            case Slider l:
                float bw = 126, bx = x + w - bw - 72, by = y + RowH / 2, f = Mathf.InverseLerp(l.Min, l.Max, l.Value); if (Hit(bx - 10, y + 6, bw + 20, RowH - 12)) dragging = l;
                if (dragging == l) { float v = Mathf.Lerp(l.Min, l.Max, Mathf.Clamp01((mouse.x - bx) / bw)); l.Value = Mathf.Round(v / l.Step) * l.Step; }
                f = Glide((r, 3), f, 24f); D.Box(bx, by - 3, bw, 6, 3, D.Line); D.Box(bx, by - 3, Mathf.Max(6, bw * f), 6, 3, D.Accent); D.Glow(bx + bw * f, by, 46, 46, D.Accent.With(0.25f * g)); D.Box(bx + bw * f - 9, by - 9, 18, 18, 9, D.White);
                D.Right(l.Text, x + w - 18, by, 14.5f, l.Changed ? D.Accent : D.Soft, true); if (over && middleClick) { middleClick = false; l.Value = l.Normal; } break;
            case Choice c:
                float cw = 178, cx = x + w - cw - 16; D.Box(cx, y + 15, cw, 36, 10, D.Line.With(0.7f)); D.Icon("\uE76B", cx + 16, y + 33, 11, D.Soft); D.Icon("\uE76C", cx + cw - 16, y + 33, 11, D.Soft);
                D.Mid(D.Cut(c.Text, 14, true, cw - 56), cx + cw / 2, y + 33, 14, c.Index != 0 ? D.Accent : D.White, true); if (Hit(cx, y + 8, cw / 2, 50)) c.Move(-1); else if (Hit(cx + cw / 2, y + 8, cw / 2, 50)) c.Move(1); break;
            default:
                float flash = Glide((r, 4), 0f, 6f); if (flash > 0) D.Box(x, y, w, RowH, 14, D.Accent.With(0.25f * flash)); D.Icon(r == Mods.MenuKeyRow ? "\uE765" : "\uE768", x + w - 32, y + RowH / 2, 15, Color.Lerp(D.Dim, D.Accent, g));
                if (Hit(x, y, w, RowH)) { glide[(r, 4)] = 1f; if (r == Mods.MenuKeyRow) binding = r; else r.Press(); } break;
        }
    }

    static float Found(float x, float y, float w)
    {
        var words = search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var rows = Mods.Rows.Where(r => words.All(q => (r.Name + " " + r.Hint + " " + r.Group).ToLowerInvariant().Contains(q))).ToList();
        if (rows.Count > 0) y = List(rows, x, y, w, false);
        var things = Spawner.All.Where(i => words.All(q => i.Name.ToLowerInvariant().Contains(q))).ToList();
        if (things.Count > 0) { D.Text("Spawn", x + 2, y + 13, 14.5f, D.Accent, true); y = Tiles(things, x, y + 34, w); }
        if (rows.Count + things.Count == 0) D.Text("Nothing found for \"" + search + "\"", x + 2, y + 20, 16, D.Soft);
        return y;
    }

    static float Home(float x, float y, float w)
    {
        var stars = Mods.Rows.Where(r => r.Star).ToList(); var on = Mods.Rows.Where(r => !r.Star && r is Switch { On: true } && r.Page != Page.Settings).ToList();
        if (Game.Ready)
        {
            var v = Player.LocalPlayer.Vitals; var facts = new[] { ("Money", "$" + MoneyManager.Money.ToString("N0"), D.Good), ("Euro", MoneyManager.Euro.ToString("N0"), D.Gold), ("Health", v.Health + " of 100", D.Bad), ("Food", v.Fullness + " of 100", D.Accent) };
            float fw = (w - Gap * 3) / 4; for (int i = 0; i < 4; i++) { float fx = x + i * (fw + Gap); D.Box(fx, y, fw, 82, 14, D.Plate.With(0.82f)); D.Text(facts[i].Item1, fx + 18, y + 25, 13.5f, D.Dim); D.Text(facts[i].Item2, fx + 18, y + 53, 22, facts[i].Item3, true); }
            y += 82 + 22;
        }
        D.Text("Favorites", x + 2, y + 13, 14.5f, D.Accent, true); D.Right("Right-click adds one, middle-click sets a key", x + w - 4, y + 13, 13, D.Dim); y += 34; y = List(stars, x, y, w, false);
        if (on.Count > 0) { y += 12; D.Text("Also on", x + 2, y + 13, 14.5f, D.Accent, true); y = List(on, x, y + 34, w, false); }
        return y;
    }

    static int kind;
    static float Spawn(float x, float y, float w)
    {
        y = List(Mods.Rows.Where(r => r.Page == Page.Spawn), x, y, w, true) + 12;
        string[] kinds = { "Everything", "Creatures", "Bosses", "Weapons", "Things" }; float tx = x;
        for (int i = 0; i < kinds.Length; i++) { float tw = D.Width(kinds[i], 14.5f, true) + 34, g = Glide(kinds[i], kind == i ? 1f : Over(tx, y, tw, 36) ? 0.4f : 0f); D.Box(tx, y, tw, 36, 11, Color.Lerp(D.Plate, D.Accent, g)); D.Mid(kinds[i], tx + tw / 2, y + 18, 14.5f, Color.Lerp(D.Soft, D.Back, g), true); if (Hit(tx, y, tw, 36)) kind = i; tx += tw + 8; }
        y += 50; if (Spawner.All.Count == 0) { D.Text("Load a world first, then everything you can spawn shows up here.", x + 2, y + 18, 15.5f, D.Soft); return y + 50; }
        return Tiles(Spawner.All.Where(i => kind == 0 || i.Kind == kind), x, y, w);
    }
    static float Tiles(IEnumerable<Thing> things, float x, float y, float w)
    {
        const int n = 6; float tw = (w - Gap * (n - 1)) / n, th = 136; int i = 0;
        foreach (var t in things)
        {
            float tx = x + i % n * (tw + Gap), ty = y + i / n * (th + Gap); i++; if (ty > clipLow || ty + th < clipTop) continue;
            bool over = Over(tx, ty, tw, th); float g = Glide(t, over ? 1f : 0f), f = Glide((t, 1), 0f, 6f); D.Box(tx, ty, tw, th, 14, Color.Lerp(D.Plate, D.Lift, g).With(0.85f)); D.Glow(tx + tw / 2, ty + 54, 130, 110, t.Tone.With(0.12f + 0.14f * g));
            var pic = t.Picture; float size = 88 + 8 * g; if (pic != null) D.Pic(pic, tx + tw / 2 - size / 2, ty + 54 - size / 2, size, size, Color.white); if (g > 0) D.Edge(tx, ty, tw, th, 14, t.Tone.With(0.7f * g)); if (f > 0) D.Box(tx, ty, tw, th, 14, D.Accent.With(0.35f * f));
            D.Mid(D.Cut(t.Name, 14, true, tw - 16), tx + tw / 2, ty + 116, 14, D.White, true);
            if (Hit(tx, ty, tw, th)) { glide[(t, 1)] = 1f; Spawner.Make(t); }
        }
        return y + (i + n - 1) / n * (th + Gap);
    }
}

/// <summary>Short notes, the list of running mods and the finder, all on top of the game.</summary>
static class Hud
{
    static readonly List<(string text, Color tone, float born)> notes = new();
    public static void Say(string text, Color? tone = null) { notes.Add((text, tone ?? D.Accent, Time.unscaledTime)); if (notes.Count > 5) notes.RemoveAt(0); }
    public static void Draw()
    {
        notes.RemoveAll(n => Time.unscaledTime - n.born > 3f); float y = D.H - 150;
        for (int i = notes.Count - 1; i >= 0; i--)
        {
            var n = notes[i]; float age = Time.unscaledTime - n.born, a = Mathf.Clamp01(age * 6f) * Mathf.Clamp01((3f - age) * 3f), w = D.Width(n.text, 15, true) + 46, x = D.W - (w + 26) * (1f - Mathf.Pow(1f - Mathf.Clamp01(age * 5f), 3f));
            D.Fade = a; D.Box(x, y, w, 42, 12, D.Back.With(0.92f)); D.Edge(x, y, w, 42, 12, n.tone.With(0.4f)); D.Box(x + 16, y + 17, 8, 8, 4, n.tone); D.Text(n.text, x + 34, y + 21, 15, D.White, true); y -= 50;
        }
        D.Fade = 1f; if (Menu.Open || !Game.Playing) return;
        if (Mods.Mark.On) { D.Mid("Apex, made by Apex Studios", D.W / 2, 21, 13, D.Accent.With(0.75f), true); }
        if (Mods.ListOn.On)
        {
            float ly = 26; foreach (var r in Mods.Rows.OfType<Switch>().Where(r => r.On && r.Page != Page.Settings && r != Mods.Mark && r != Mods.ListOn).OrderByDescending(r => D.Width(r.Name, 14.5f, true))) { var c = Color.HSVToRGB(0.5f + 0.09f * Mathf.Sin(Time.unscaledTime * 1.4f + ly * 0.02f), 0.45f, 1f); D.Right(r.Name, D.W - 21, ly + 1, 14.5f, Color.black.With(0.6f), true); D.Right(r.Name, D.W - 22, ly, 14.5f, c, true); ly += 21; }
        }
    }
}
