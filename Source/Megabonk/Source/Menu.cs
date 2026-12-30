using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ApexMods;

/// <summary>
/// The menu: a calm panel on the left, and next to it the stage where your own character shows what you point at.
/// Everything is drawn anew each frame, so opening it costs nothing.
/// </summary>
static class Menu
{
    // Places inside the panel, in pixels of a screen with 1080 lines
    const float PanelX = 40f, PanelW = 1120f, PanelH = 1000f, Left = 276f, Wide = 818f, Divider = 149f, First = 172f;
    const float CardW = 190f, CardH = 206f, CardX = 209.33f, CardY = 224f, RowH = 70f, RowY = 79f;
    const float OpenSeconds = 0.2f, CloseSeconds = 0.12f;
    const int Columns = 4;

    static readonly Tone Accent = Tone.Hex(0x7FDCFF), White = Tone.Hex(0xF3F8FC), Soft = Tone.Hex(0x9DB4CA), Dim = Tone.Hex(0x8AA2BA), Dark = Tone.Hex(0x06121F), Night = Tone.Hex(0x030814),
        Plate = Tone.Hex(0x131F31), PlateHover = Tone.Hex(0x1E2C40), Line = Tone.Hex(0x1C2B3F), Track = Tone.Hex(0x2A3B52), Bad = Tone.Hex(0xFF9A8F), Good = Tone.Hex(0x5FF0B0);

    enum Kind { Cards, Rows, Progress }

    static int page;
    static readonly int[] section = new int[Modules.Pages.Length];
    static string typed = "";
    static List<Module> list = new();
    static Kind kind;
    static int tops;                    // rows that stand above the cards
    static float scroll, scrollTo, soft, listT, openT, closeT, navY = -1f, lineX, lineW, barT;
    static int bindFrame, closedFrame = -10;
    static bool hadNavigation, pausedByUs;

    static Module dragging, binding, pointed, before;
    static (string section, string name, string gets) caption, note;
    static float captionT, awayT;
    static bool turning;

    // The mouse in this frame
    static float X, Y, mx, my, lastX;
    static bool click, held, bind, star;

    static readonly Dictionary<Look, Tile> tiles = new();

    public static bool IsOpen { get; private set; }
    /// <summary>The Escape that closes this menu must not open the game's pause screen as well.</summary>
    public static bool HoldsPause => IsOpen || Time.frameCount <= closedFrame + 1;
    /// <summary>The middle of the free part of the screen, where your character stands.</summary>
    public static float StageMiddle => 1160f + (Ui.W - 1160f) / 2f;

    static string Section { get { var all = Modules.Sections(Modules.Pages[page]); return all.Length == 0 ? "" : all[Math.Min(section[page], all.Length - 1)]; } }

    // ---------- Open and close ----------

    public static void Tick()
    {
        if (binding == null && Input.GetKeyDown(Plugin.MenuKey.Value)) Toggle();
        if (IsOpen) Keys();
    }

    /// <summary>What the menu key does.</summary>
    public static void Toggle()
    {
        SetOpen(!IsOpen);
    }

    /// <summary>One piece of the preparations per frame while the game loads. Nothing is left to do when you press the key.</summary>
    public static void Prepare()
    {
        if (!Art.Next() || Art.Failed) return;
        if (!Ui.Built) { Ui.Build(); return; }
        if (!Glass.Fits) { Glass.Build(); return; }
        Dress.Build(); Stage.Build();
        if (Every.Seconds("stage", 0.5f)) Stage.Prepare();
        Modules.AddItems();
    }

    public static void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        if (open)
        {
            if (DataManager.Instance == null || Art.Failed) return;    // the game is still loading
            Lap(null); EndRehearsal(); Art.Finish(); Ui.Build(); Glass.Build(); Dress.Build(); Stage.Build(); Modules.AddItems(); Lap("ready");
        }
        IsOpen = open;
        dragging = binding = pointed = before = null; turning = false;
        var events = EventSystem.current;
        if (open)
        {
            openT = closeT = 0f; captionT = 0f; awayT = 9f; navY = -1f;
            typed = ""; Fill();
            Lap("fill"); Glass.Open(); Lap("glass"); Stage.Open(Glass.View); Lap("stage open");
            // The game's own windows must not react to keys meant for this menu
            if (events != null) { hadNavigation = events.sendNavigationEvents; events.sendNavigationEvents = false; }
            if (Mods.InRun && !MyTime.paused) { MyTime.Pause(); pausedByUs = true; } Lap("pause");
        }
        else
        {
            closeT = CloseSeconds;
            Stage.Close(); Glass.Close(); tiles.Clear();
            if (events != null) events.sendNavigationEvents = hadNavigation;
            if (pausedByUs && MyTime.paused) MyTime.Unpause();
            pausedByUs = false;
            closedFrame = Time.frameCount;
            WindowManager.RefreshCursor();
        }
    }

    public static void GoTo(string pageName, string sectionName = null)
    {
        page = Math.Max(0, Array.IndexOf(Modules.Pages, pageName)); typed = "";
        if (sectionName != null) section[page] = Math.Max(0, Array.IndexOf(Modules.Sections(pageName), sectionName));
        Fill();
    }

    // ---------- Rehearsal ----------

    static int rehearsed;                       // sections drawn so far, below 0 when it is over
    static bool rehearsing;

    /// <summary>
    /// Draws one section per frame into a picture nobody sees while the game's main menu comes up. The graphics card has then
    /// met every picture and every kind of drawing, else the first time you open the menu would take a tenth of a second.
    /// </summary>
    static void Rehearse()
    {
        if (rehearsed < 0 || !Stage.HasPerson || !Glass.Fits || Mods.InRun || !MapController.IsMainMenu()) return;
        int n = rehearsed++, p = 0;
        for (; p < Modules.Pages.Length; p++) { int own = Math.Max(1, Modules.Sections(Modules.Pages[p]).Length); if (n < own) break; n -= own; }
        if (p == Modules.Pages.Length) { EndRehearsal(); return; }
        rehearsing = true;
        try
        {
            page = p; section[p] = n; Fill();
            listT = openT = 9f; awayT = 0f; before = list.Count > 0 ? list[0] : null;
            Stage.Rehearse(Glass.View); Draw(0.016f); Ui.Rehearse(Glass.View);
        }
        finally { rehearsing = false; }
    }

    static void EndRehearsal()
    {
        bool begun = rehearsed > 0; rehearsed = -1;
        if (!begun) return;
        page = 0; Array.Clear(section, 0, section.Length); before = null; caption = default;
        Fill(); Stage.Close();
    }

    static void Fill()
    {
        scroll = scrollTo = soft = 0f; listT = 0f; tiles.Clear();
        if (typed != "")
        {
            int Rank(Module m) => m.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? 0 : m.Name.Contains(typed, StringComparison.OrdinalIgnoreCase) ? 1 : m.Gets.Contains(typed, StringComparison.OrdinalIgnoreCase) ? 2 : 3;
            list = Modules.All.Where(m => Rank(m) < 3).OrderBy(Rank).ToList(); kind = Kind.Rows;
            return;
        }
        string p = Modules.Pages[page], s = Section;
        list = Modules.In(p, s); tops = 0;
        kind = p == "Saves" && s == "Progress" ? Kind.Progress : p == "Home" || p == "Mods" || p == "Saves" || s == "Screen" ? Kind.Rows : Kind.Cards;
        if (kind == Kind.Cards) while (tops < list.Count && list[tops].Row) tops++;
    }

    // ---------- Keys ----------

    static readonly KeyCode[] Bindable = ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Where(k => k != KeyCode.None && k < KeyCode.Mouse0).Distinct().ToArray();

    static void Keys()
    {
        if (binding != null)
        {
            if (Time.frameCount <= bindFrame) return;
            foreach (var k in Bindable)
            {
                if (!Input.GetKeyDown(k)) continue;
                // Escape, Backspace and Delete take the key away. The menu key cannot be used twice.
                if (k == KeyCode.Escape || k == KeyCode.Backspace || k == KeyCode.Delete) binding.Key.Value = KeyCode.None;
                else if (k != Plugin.MenuKey.Value) binding.Key.Value = k;
                binding = null;
                return;
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { SetOpen(false); return; }
        int side = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0, down = Input.GetKeyDown(KeyCode.DownArrow) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0;
        if (side != 0 && typed == "") { int n = Modules.Sections(Modules.Pages[page]).Length; if (n > 0) { section[page] = (section[page] + side + n) % n; Fill(); Click(); } }
        if (down != 0) { page = (page + down + Modules.Pages.Length) % Modules.Pages.Length; typed = ""; Fill(); Click(); }
        var text = typed;
        foreach (var c in Input.inputString)
        {
            if (c == '\b') { if (text.Length > 0) text = text.Substring(0, text.Length - 1); }
            else if (c >= ' ' && c != 127 && text.Length < 22 && !(c == ' ' && text.Length == 0)) text += c;
        }
        if (text != typed) { typed = text; Fill(); }
    }

    static void Click() { try { AudioManager.Instance?.PlayButtonEnter(); } catch { } }

    // ---------- Every frame ----------

    public static void LateTick()
    {
        if (!Ui.Built) return;
        float dt = MathF.Min(Time.unscaledDeltaTime, 0.05f);
        if (!Glass.Fits) { Glass.Build(); if (IsOpen) Stage.Open(Glass.View); }
        if (IsOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            openT += dt;
            Lap(null); Stage.Tick(dt); Lap("STAGE");
            Draw(dt); Lap("DRAW");
            Ui.Finish(Glass.View); Lap("FINISH");
            return;
        }
        if (closeT > 0f) { closeT -= dt; Glass.Fade(Num.Clamp(closeT / CloseSeconds)); }
        else Rehearse();
        Hud.Draw(dt);
        Ui.Finish(null);
    }

    static bool Over(float x, float y, float w, float h) => mx >= x && mx < x + w && my >= y && my < y + h && dragging == null && !turning;
    /// <summary>The base line for text whose capitals should stand in the middle of a line.</summary>
    static float Mid(Face f, float y) => y + Letters.Cap(f) / 2f;
    static string Capital(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);

    static void Draw(float dt)
    {
        mx = Input.mousePosition.x / Ui.S; my = Ui.H - Input.mousePosition.y / Ui.S;
        click = Input.GetMouseButtonDown(0); held = Input.GetMouseButton(0); bind = Input.GetMouseButtonDown(2); star = Input.GetMouseButtonDown(1);
#if SELFTEST
        if (Mouse is { } spot) { mx = spot.x / Ui.S; my = spot.y / Ui.S; click = Clicked; held = Held > 0; bind = false; Clicked = false; Held = Math.Max(0, Held - 1); }
#endif
        if (rehearsing) { mx = my = -9999f; click = held = bind = star = false; }
        if (!held) { dragging = null; turning = false; }
        float e = Num.Out(openT / OpenSeconds);
        X = PanelX - 40f * (1f - e); Y = (Ui.H - PanelH) / 2f;
        pointed = null; note = default;

        // Dark behind the panel and the words, so everything is easy to read
        Ui.Side(Ui.Plate, 0f, 0f, 900f, Ui.H, Night, 0.84f, 0.62f); Ui.Side(Ui.Plate, 900f, 0f, 560f, Ui.H, Night, 0.62f, 0f);
        Ui.Fill(Ui.Plate, 0f, Ui.H - 360f, Ui.W, 360f, Night, Night, 0f, 0.94f);

        Ui.Fade = e;
        Ui.Shadow(Ui.Plate, X, Y, PanelW, PanelH, 0.7f);
        Ui.Box(Ui.Plate, X, Y, PanelW, PanelH, 30, Tone.Hex(0x0D182A), Tone.Hex(0x08101E), 0.95f, 0.965f);
        Ui.Edge(Ui.Plate, X, Y, PanelW, PanelH, 30, 1, Line, 0.95f);
        Ui.Fill(Ui.Plate, X + 248f, Y + 1f, 1f, PanelH - 2f, Line, 0.8f);
        Side(dt);
        Head(dt);
        List(dt, e);
        Ui.Fade = e;
        Caption(dt);
        Ui.Fade = 1f;
        Flights(dt);
        // The scene comes out of the dark, quicker than a blink
        if (openT < 0.16f) Ui.Fill(Ui.Plate3, 0f, 0f, Ui.W, Ui.H, Night, 1f - openT / 0.16f);
        binding = binding != null && click && pointed != binding ? null : binding;
        lastX = mx;
    }

    // ---------- Left side ----------

    static readonly string[] PageIcon = { "icon:star_gold", "pic:sword", "icon:monster", "pic:crown_royal", "icon:person", "icon:chest", "icon:floppy" };

    static void Side(float dt)
    {
        Ui.Logo(Ui.Plate, X + 26f, Y + 34f, 1f, Accent);
        Ui.Text(Ui.Plate, Face.Head, "Apex Mods", X + 84f, Mid(Face.Head, Y + 54f), White);

        float want = Y + 118f + page * 62f; navY = navY < 0f ? want : Num.Toward(navY, want, 20f, dt);
        Ui.Box(Ui.Plate, X + 18f, navY, 212f, 54f, 14, Tone.Hex(0x1A2F44), typed == "" ? 1f : 0.35f);
        for (int i = 0; i < Modules.Pages.Length; i++)
        {
            float y = Y + 118f + i * 62f; bool here = i == page && typed == "", over = Over(X + 18f, y, 212f, 54f);
            if (over && !here) Ui.Box(Ui.Plate, X + 18f, y, 212f, 54f, 14, Plate, 0.8f);
            Mark("page " + Modules.Pages[i], X + 124f, y + 27f);
            Ui.Picture(PageIcon[i], X + 50f, y + 27f, PageIcon[i][0] == 'p' ? 42f : 34f, here || over ? 1f : 0.85f);
            Ui.Text(Ui.Plate, Face.Name, Modules.Pages[i], X + 82f, Mid(Face.Name, y + 27f), here || over ? White : Soft);
            int on = Modules.OnCount(Modules.Pages[i]);
            if (on > 0) Ui.Right(Ui.Plate, Face.Info, on.ToString(), X + 214f, Mid(Face.Info, y + 27f), Accent);
            if (over && click) { page = i; typed = ""; Fill(); Click(); }
        }

        bool ghost = Plugin.GhostMode.Value;
        Ui.Sign(Ui.Plate, "dot", X + 36f, Y + 929f, 9f, 9f, ghost ? Good : Bad);
        Ui.Text(Ui.Plate, Face.Info, ghost ? "Ghost mode on" : "Ghost mode off", X + 50f, Mid(Face.Info, Y + 929f), White, 0.92f);
        Ui.Text(Ui.Plate, Face.Tiny, ghost ? "No score leaves this PC" : "Scores without mods are sent", X + 50f, Mid(Face.Tiny, Y + 952f), Dim);
    }

    // ---------- Title, search and tabs ----------

    static void Head(float dt)
    {
        var name = Modules.Pages[page];
        Ui.Text(Ui.Plate, Face.Title, typed == "" ? name : "Search", X + Left, Mid(Face.Title, Y + 54f), White);

        float sx = X + PanelW - 26f - 236f, sy = Y + 32f;
        Ui.Box(Ui.Plate, sx, sy, 236f, 44f, 14, typed != "" ? PlateHover : Plate);
        Ui.Sign(Ui.Plate, "lens", sx + 25f, sy + 22f, 18f, 18f, typed != "" ? Accent : Dim);
        Mark("search", sx + 100f, sy + 22f);
        if (typed == "") Ui.Text(Ui.Plate, Face.Info, "Search", sx + 44f, Mid(Face.Info, sy + 22f), Dim);
        else
        {
            var shown = typed; while (shown.Length > 1 && Letters.Width(Face.Info, shown) > 150f) shown = shown.Substring(1);
            float w = Ui.Text(Ui.Plate, Face.Info, shown, sx + 44f, Mid(Face.Info, sy + 22f), White) + (shown.EndsWith(' ') ? 4f : 0f);
            if (Time.unscaledTime % 1f < 0.55f) Ui.Fill(Ui.Plate, sx + 46f + w, sy + 13f, 2f, 18f, Accent);
            bool over = Over(sx + 200f, sy, 36f, 44f);
            Ui.Sign(Ui.Plate, "cross", sx + 214f, sy + 22f, 13f, 13f, over ? White : Dim);
            if (over && click) { typed = ""; Fill(); }
        }

        Ui.Fill(Ui.Plate, X + Left, Y + Divider, Wide, 1f, Line);
        if (typed != "") { Ui.Text(Ui.Plate, Face.Text, list.Count == 1 ? "1 thing found" : list.Count + " things found", X + Left, Mid(Face.Text, Y + 123f), Dim); return; }
        float x = X + Left; var all = Modules.Sections(name); float toX = x, toW = 0f;
        for (int i = 0; i < all.Length; i++)
        {
            float w = Letters.Width(Face.Text, all[i]); bool here = all[i] == Section, over = Over(x - 13f, Y + 100f, w + 27f, 49f);
            Ui.Text(Ui.Plate, Face.Text, all[i], x, Mid(Face.Text, Y + 123f), here ? White : over ? Soft : Dim);
            Mark("tab " + all[i], x + w / 2f, Y + 123f);
            if (here) { toX = x - X; toW = w; }
            if (over && click && !here) { section[page] = i; Fill(); Click(); }
            x += w + 27f;
        }
        if (toW <= 0f) return;
        lineX = lineW <= 0f || openT < 0.05f ? toX : Num.Toward(lineX, toX, 20f, dt); lineW = lineW <= 0f || openT < 0.05f ? toW : Num.Toward(lineW, toW, 20f, dt);
        Ui.Box(Ui.Plate, X + lineX, Y + Divider - 2f, lineW, 4f, 6, Accent);
    }

    // ---------- The list ----------

    static float Tall => kind switch { Kind.Cards => tops * RowY + (list.Count - tops + Columns - 1) / Columns * CardY - (CardY - CardH), Kind.Rows => list.Count * RowY - (RowY - RowH), _ => 260f + Saves.Slots.Count * RowY + 2 * RowY };

    static void List(float dt, float e)
    {
        listT += dt;
        float view = PanelH - First - 22f, most = MathF.Max(0f, Tall - view), wheel = Input.mouseScrollDelta.y;
        bool inside = mx > X + 248f && mx < X + PanelW && my > Y + Divider && my < Y + PanelH;
        if (wheel != 0f && mx > X && mx < X + PanelW && my > Y && my < Y + PanelH) { scrollTo -= wheel * (kind == Kind.Cards ? CardY * 0.75f : RowY * 1.5f); barT = 1.2f; }
        scrollTo = Math.Clamp(scrollTo, 0f, most); scroll = Num.Toward(scroll, scrollTo, 16f, dt);
        soft = Num.Toward(soft, most - scroll > 3f ? 84f : 0f, 14f, dt);

        Ui.Top = Y + Divider + 1f; Ui.Bottom = Y + PanelH - 1f; Ui.SoftTop = MathF.Min(18f, scroll); Ui.SoftLow = soft < 1f ? 0f : soft;
        float top = Y + First - scroll;
        if (kind == Kind.Progress) Progress(top, dt, e, inside);
        else for (int i = 0; i < list.Count; i++)
        {
            float x = X + Left, y; bool cards = kind == Kind.Cards && i >= tops; int n = i - tops;
            if (cards) { x += n % Columns * CardX; y = top + tops * RowY + n / Columns * CardY; } else y = top + i * RowY;
            if (y > Ui.Bottom || y + (cards ? CardH : RowH) < Ui.Top) { list[i].HoverT = 0f; continue; }
            float come = Enter(cards ? tops + n / Columns * 1.6f + n % Columns * 0.7f : i, e); Ui.Fade = e * come; y += (1f - come) * 16f;
            if (cards) Card(list[i], x, y, dt, inside); else Row(list[i], x, y, dt, inside);
        }
        if (list.Count == 0 && kind != Kind.Progress) Ui.Middle(Ui.Plate, Face.Lead, typed != "" ? "Nothing found" : Section == "Favorites" ? "Right-click anything in the menu to put it here" : Section == "On now" ? "No mod is on right now" : "Nothing here yet", X + Left + Wide / 2f, Y + 420f, Dim);
        Ui.Fade = e; Ui.Top = -1e6f; Ui.Bottom = 1e6f; Ui.SoftTop = Ui.SoftLow = 0f;

        // A thin bar while you scroll
        barT = inside && mx > X + PanelW - 40f ? 1f : barT - dt;
        if (most > 0f && barT > 0f) { float h = MathF.Max(60f, view * view / (view + most)); Ui.Box(Ui.Plate, X + PanelW - 13f, Y + First + (view - h) * scroll / most, 5f, h, 6, Track, Num.Clamp(barT * 2f)); }
    }

    /// <summary>Things come in one after the other, but quickly.</summary>
    static float Enter(float order, float e) => Num.Out((listT - MathF.Min(order, 9f) * 0.012f) / 0.16f);

    static void Step(Module m, bool over, float dt)
    {
        m.HoverT = Num.Toward(m.HoverT, over || dragging == m ? 1f : 0f, 18f, dt);
        m.OnT = m.Choice && !m.Active ? 0f : Num.Toward(m.OnT, m.Active ? 1f : 0f, 15f, dt);
        if (!over && dragging != m) return;
        pointed = m;
        if (over && star) { Modules.Like(m); Click(); }
        if (over && bind && m.Key != null) { binding = m; bindFrame = Time.frameCount; }
    }

    static void Use(Module m, float x, float y)
    {
        m.Use(); Click();
        if (m.On != null ? m.Active && !m.Quiet : m.FlashOk) flights.Add(new Flight { X = x, Y = y, Tone = Tone.Hex(m.Color), Seed = Num.Roll(0f, 6.28f) });
    }

    static string Why => Mods.InRun ? "Not possible right now" : "Start a run first";
    static bool Failed(Module m) => m.Flash > 0f && !m.FlashOk;

    static void Card(Module m, float x, float y, float dt, bool inside)
    {
        bool over = inside && Over(x, y, CardW, CardH);
        Step(m, over, dt);
        float hover = m.HoverT, cx = x + CardW / 2f, cy = y + 80f - 5f * hover;
        Ui.Box(Ui.Plate, x, y, CardW, CardH, 18, Tone.Lerp(Plate, PlateHover, hover), 0.96f);
        if (m.OnT > 0.02f)
        {
            Ui.Halo(Ui.Plate, x, y, CardW, CardH, 18, Accent, 0.10f * m.OnT);
            Ui.Edge(Ui.Plate, x, y, CardW, CardH, 18, 2, Accent, m.OnT);
            float k = 24f * Num.Back(m.OnT);
            Ui.Sign(Ui.Plate2, "dot", x + CardW - 22f, y + 22f, k, k, Accent, m.OnT); Ui.Sign(Ui.Plate2, "tick", x + CardW - 22f, y + 22f, k * 0.62f, k * 0.62f, Dark, m.OnT, 2f);
        }
        if (m.Look is { Live: true })
        {
            if (!tiles.TryGetValue(m.Look, out var tile)) tiles[m.Look] = tile = new Tile(m.Look);
            tile.Draw(x, y, dt, hover);
        }
        else if (m.Picture is { } photo) Ui.Photo(photo, cx, cy, (m.Paint != null ? 138f : 92f) * (1f + 0.13f * hover));
        else Ui.Picture(m.Icon, cx, cy, (m.Icon[0] == 'i' ? 112f : 144f) * (1f + 0.13f * hover));

        bool failed = Failed(m), waits = binding == m; var face = CardFace(m.Name);
        Ui.Middle(Ui.Plate, waits || failed ? Face.Info : face, waits ? "Press a key" : failed ? Why : Letters.Fit(face, m.Name, CardW - 12f), cx, Mid(Face.Text, y + 173f), waits ? Accent : failed ? Bad : Tone.Lerp(Tone.Hex(0xDBE7F2), White, hover));
        if (m.Key != null && m.Key.Value != KeyCode.None) Chip(Ui.Plate2, KeyName(m.Key.Value), x + 10f, y + 11f);
        if (m.On == null && m.Flash > 0f && m.FlashOk) Ui.Middle(Ui.Plate2, Face.Head, "+1", cx + 44f, y + 46f - 26f * (1f - m.Flash), White, Num.Clamp(m.Flash * 2f));
        if (m.Liked) Ui.Picture("icon:star_gold", x + 22f, y + 146f, 22f);
        Mark(m.Page + " " + m.Name, cx, y + CardH / 2f);
        if (over && click) Use(m, cx, cy);
    }

    /// <summary>Long names are written a bit smaller.</summary>
    static Face CardFace(string name) => Letters.Width(Face.Text, name) <= CardW - 22f ? Face.Text : Face.Info;
    public static bool CardFits(string name) => Letters.Width(CardFace(name), name) <= CardW - 12f;

    static void Icon(Module m, float x, float y, float size) { if (m.Picture is { } photo) Ui.Photo(photo, x, y, size * (m.Paint != null ? 1.2f : 0.86f)); else if (m.Icon != null) Ui.Picture(m.Icon, x, y, m.Icon[0] == 'p' ? size * 1.16f : size); else Ui.Picture(m.Look.Group == "Trails" ? "pic:run" : m.Look.Group is "Hits" or "Kills" ? "icon:monster" : "pic:stand", x, y, size); }

    static void Row(Module m, float x, float y, float dt, bool inside)
    {
        bool over = inside && Over(x, y, Wide, RowH);
        Step(m, over, dt);
        float hover = m.HoverT, room = Wide - 82f - 100f;
        Ui.Box(Ui.Plate, x, y, Wide, RowH, 16, Tone.Lerp(Plate, PlateHover, hover), 0.92f);
        Icon(m, x + 40f, y + RowH / 2f, 52f + 5f * hover);
        if (m.Liked) Ui.Picture("icon:star_gold", x + 62f, y + 54f, 20f, 1f, true);

        // Slider in the middle
        bool slid = false;
        if (m.Slider != null)
        {
            const float at = 462f, wide = 190f; float sx = x + at, sy = y + RowH / 2f, fill = m.Slider.Fill; room = at - 82f - 22f;
            bool near = over && mx > sx - 14f && mx < sx + wide + 14f || dragging == m;
            if (near && click) { dragging = m; binding = null; }
            if (dragging == m) { m.Slider.Put((mx - sx) / wide); fill = m.Slider.Fill; }
            slid = near;
            float lit = m.On == null ? 1f : m.OnT, knob = near ? 21f : 17f;
            Ui.Box(Ui.Plate, sx, sy - 3f, wide, 6f, 6, Track);
            Ui.Box(Ui.Plate, sx, sy - 3f, MathF.Max(6f, wide * fill), 6f, 6, Tone.Lerp(Tone.Hex(0x7C95AD), Accent, lit));
            Ui.Sign(Ui.Plate, "dot", sx + wide * fill, sy, knob, knob, White);
            Ui.Right(Ui.Plate, Face.Info, m.Slider.Text, x + Wide - 86f, Mid(Face.Info, sy), Tone.Lerp(Soft, White, lit));
            Mark("slider " + m.Name, sx + wide * 0.8f, sy);
        }

        // Switch or button on the right
        float bx, by = y + RowH / 2f;
        if (m.On != null)
        {
            bx = x + Wide - 43f;
            Ui.Box(Ui.Plate, bx - 25f, by - 15f, 50f, 30f, 14, Tone.Lerp(Track, Accent, m.OnT));
            Ui.Sign(Ui.Plate, "dot", bx - 10f + 20f * m.OnT, by, 22f, 22f, Tone.Lerp(Tone.Hex(0xB9CBDB), White, m.OnT));
        }
        else if (m.Press == null) bx = x + Wide - 43f;
        else { bx = x + Wide - 50f; Push(m.Photo != null ? "Get" : "Use", bx, by, 64f, over && !slid, m.Flash > 0f && m.FlashOk ? m.Flash : 0f); }

        float w = Ui.Text(Ui.Plate, Face.Name, Letters.Fit(Face.Name, m.Name, room), x + 82f, Mid(Face.Name, y + 24f), White);
        bool failed = Failed(m), waits = binding == m;
        Ui.Text(Ui.Plate, Face.Info, Letters.Fit(Face.Info, waits ? "Press a key" : failed ? Why : Capital(m.Gets), room), x + 82f, Mid(Face.Info, y + 48f), waits ? Accent : failed ? Bad : Dim);
        if (m.Key != null && m.Key.Value != KeyCode.None) Chip(Ui.Plate, KeyName(m.Key.Value), x + 82f + w + 10f, y + 13f);
        Mark(m.Page + " " + m.Name, bx, by);
        if (over && click && !slid) Use(m, x + 40f, y + RowH / 2f);
    }

    /// <summary>A button. done goes from 1 to 0 after it was pressed.</summary>
    static void Push(string text, float cx, float cy, float w, bool over, float done, float h = 38f)
    {
        float lit = Num.Clamp(done * 3f);
        Ui.Box(Ui.Plate, cx - w / 2f, cy - h / 2f, w, h, 11, Tone.Lerp(over ? Tone.Hex(0x2C4B66) : Tone.Hex(0x1F364C), Accent, lit));
        if (lit > 0.3f) Ui.Sign(Ui.Plate, "tick", cx, cy, 18f, 18f, Dark, 1f, 2f); else Ui.Middle(Ui.Plate, Face.Info, text, cx, Mid(Face.Info, cy), Tone.Hex(0xC9EFFF));
    }

    static string KeyName(KeyCode k) { var s = k.ToString(); return s.StartsWith("Alpha") ? s.Substring(5) : s.StartsWith("Keypad") ? "Num " + s.Substring(6) : s.Replace("Left", "Left ").Replace("Right", "Right ").Replace("Control", "Ctrl"); }

    static void Chip(Sheet s, string text, float x, float y)
    {
        float w = MathF.Max(22f, Letters.Width(Face.Tiny, text) + 14f);
        Ui.Box(s, x, y, w, 22f, 6, Tone.Hex(0x2C4B66)); Ui.Middle(s, Face.Tiny, text, x + w / 2f, Mid(Face.Tiny, y + 11f), Tone.Hex(0xC9EFFF));
    }

    // ---------- Saves ----------

    static Saves.Slot holding;
    static float holdT, savedT, modsT, looksT, wentT;
    static bool released = true;

    static void Progress(float top, float dt, float e, bool inside)
    {
        savedT -= dt; modsT -= dt; looksT -= dt; wentT -= dt;
        if (!held) released = true;
        float x = X + Left, y = top; int n = 0;
        void Come() { float c = Enter(n++, e); Ui.Fade = e * c; y += (1f - c) * 16f; }

        // What you have now
        Come();
        bool over = inside && Over(x, y, Wide, 112f), push = inside && Over(x + Wide - 164f, y + 31f, 140f, 50f);
        Ui.Box(Ui.Plate, x, y, Wide, 112f, 18, Tone.Hex(0x19304A), Tone.Hex(0x14263C), 1f, 1f);
        Ui.Picture("icon:floppy", x + 58f, y + 56f, 74f);
        Ui.Text(Ui.Plate, Face.Head, "Save my progress", x + 114f, Mid(Face.Head, y + 41f), White);
        Ui.Text(Ui.Plate, Face.Info, Saves.Ready ? "Now: " + Saves.Now : "The game is still loading", x + 114f, Mid(Face.Info, y + 73f), Tone.Hex(0xA9C2D8));
        Ui.Box(Ui.Plate, x + Wide - 164f, y + 31f, 140f, 50f, 14, push ? Tone.Lerp(Accent, White, 0.35f) : Accent);
        if (savedT > 0f) Ui.Sign(Ui.Plate, "tick", x + Wide - 137f, y + 56f, 18f, 18f, Dark, 1f, 2f);
        Ui.Middle(Ui.Plate, Face.Text, savedT > 0f ? "Saved" : "Save now", x + Wide - 94f + (savedT > 0f ? 12f : 0f), Mid(Face.Text, y + 56f), Dark, 1f, 2f);
        Mark("save now", x + Wide - 94f, y + 56f);
        if (over) note = ("Saves", "Save my progress", "You get a copy of everything you have right now");
        if (push && click && savedT <= 0f && Saves.SaveNow()) { savedT = 1.6f; Click(); }

        // The old ones
        y = top + 138f; Come();
        Ui.Text(Ui.Plate, Face.Info, "Go back to", x, Mid(Face.Info, y + 10f), Soft);
        var trouble = Saves.Trouble;
        if (Saves.Slots.Count > 0 && (trouble != null || wentT > 0f)) Ui.Right(Ui.Plate, Face.Info, wentT > 0f ? Saves.Hold ? "Restart the game to finish" : "Done, your progress is back" : trouble, x + Wide, Mid(Face.Info, y + 10f), wentT > 0f ? Good : Dim);
        y = top + 170f; bool anyHold = false; Saves.Slot chosen = null;
        for (int i = 0; i < Saves.Slots.Count; i++, y = top + 170f + i * RowY)
        {
            var s = Saves.Slots[i]; Come();
            if (y > Ui.Bottom) continue;
            bool row = inside && Over(x, y, Wide, RowH), can = trouble == null, button = row && mx > x + Wide - 184f;
            Ui.Box(Ui.Plate, x, y, Wide, RowH, 16, row ? PlateHover : Plate, 0.92f);
            Ui.Picture(s.Icon, x + 40f, y + 35f, 50f);
            Ui.Text(Ui.Plate, Face.Name, s.Title, x + 82f, Mid(Face.Name, y + 24f), White); Ui.Text(Ui.Plate, Face.Info, s.About, x + 82f, Mid(Face.Info, y + 48f), Dim);
            if (button && held && released && can) { if (holding != s) { holding = s; holdT = 0f; } anyHold = true; holdT += dt / 0.9f; if (holdT >= 1f) chosen = s; }
            float fill = holding == s ? Num.Clamp(holdT) : 0f, bx = x + Wide - 184f;
            Ui.Box(Ui.Plate, bx, y + 16f, 166f, 38f, 11, button && can ? Tone.Hex(0x2C4B66) : Tone.Hex(0x1F364C), can ? 1f : 0.5f);
            if (fill > 0.02f) Ui.Box(Ui.Plate, bx, y + 16f, MathF.Max(24f, 166f * fill), 38f, 11, Accent);
            Ui.Middle(Ui.Plate, Face.Info, "Hold to go back", bx + 83f, Mid(Face.Info, y + 35f), fill > 0.55f ? Dark : Tone.Hex(0xC9EFFF), can ? 1f : 0.5f, fill > 0.55f ? 2f : 1f);
            Mark("slot " + i, bx + 83f, y + 35f);
            if (row) note = ("Go back to", s.Title, "You get your old progress back. What you have now is kept too");
        }
        if (!anyHold) { holding = null; holdT = 0f; }
        if (chosen != null) { released = false; holding = null; holdT = 0f; if (Saves.GoBack(chosen)) { wentT = 6f; Click(); } }

        // Everything back to normal
        float clean = top + 170f + Saves.Slots.Count * RowY + 16f; y = clean; Come();
        Ui.Text(Ui.Plate, Face.Info, "Start clean", x, Mid(Face.Info, y + 10f), Soft);
        for (int i = 0; i < 2; i++)
        {
            y = clean + 32f + i * RowY; Come();
            bool row = inside && Over(x, y, Wide, RowH), button = row && mx > x + Wide - 160f; float done = i == 0 ? modsT : looksT;
            string title = i == 0 ? "Turn every mod off" : "Take everything off", about = i == 0 ? "Every switch and slider like on day one" : "No crown, no wings, no effects";
            Ui.Box(Ui.Plate, x, y, Wide, RowH, 16, row ? PlateHover : Plate, 0.92f);
            Ui.Picture(i == 0 ? "icon:broom" : "icon:soap", x + 40f, y + 35f, 52f);
            Ui.Text(Ui.Plate, Face.Name, title, x + 82f, Mid(Face.Name, y + 24f), White); Ui.Text(Ui.Plate, Face.Info, about, x + 82f, Mid(Face.Info, y + 48f), Dim);
            Push(i == 0 ? "Reset mods" : "Reset visuals", x + Wide - 88f, y + 35f, 140f, button, done);
            Mark(i == 0 ? "reset mods" : "reset visuals", x + Wide - 88f, y + 35f);
            if (row) note = ("Start clean", title, i == 0 ? "You get the normal game back, every mod is off" : "You get your plain character back");
            if (button && click) { if (i == 0) { Modules.ResetMods(); modsT = 1f; } else { Looks.Clear(); looksT = 1f; } Click(); }
        }
    }

    // ---------- Next to the panel: what you point at ----------

    static void Caption(float dt)
    {
        bool stage = mx > X + PanelW;
        if (stage && click) turning = true;
        if (turning && held) Stage.Turn(mx - lastX);
        Mark("stage", StageMiddle, Ui.H / 2f);

        if (pointed != null) { before = pointed; awayT = 0f; } else awayT += dt;
        var m = note.name != null || before == null || awayT > (stage ? 0.35f : 1.6f) ? null : before;
        if (m == null) Stage.Point("", null, "", 0x7FDCFF, null); else Stage.Point(m.Page + m.Name, m.Look, m.Demo, m.Color, m.Who);

        var want = note.name != null ? note : m != null ? (m.Section, m.Name, m.Line) : ("You", Stage.Person, Looks.Worn);
        if (want.Item2 != caption.name || want.Item1 != caption.section || want.Item3 != caption.gets) { if (want.Item2 != caption.name) captionT = 0f; caption = want; }
        captionT += dt;

        float come = Num.Out(captionT / 0.22f), room = MathF.Min(740f, Ui.W - 1160f - 60f), low = Ui.H - 98f + (1f - come) * 10f;
        Ui.Fade *= come;
        var lines = Letters.Wrap(Face.Lead, caption.gets, room, 2);
        if (lines.Length > 1) low -= 16f;
        Ui.Sign(Ui.Plate, "soft", StageMiddle, low - 66f, 860f, 250f, Night, 0.75f);        // calm behind the words, whatever glows there
        for (int i = 0; i < lines.Length; i++) Ui.Middle(Ui.Plate, Face.Lead, lines[i], StageMiddle, Mid(Face.Lead, low + i * 30f), Tone.Hex(0xC4D5E4));
        var face = Letters.Width(Face.Big, caption.name) <= room ? Face.Big : Face.Title;
        Ui.Middle(Ui.Plate, face, Letters.Fit(face, caption.name, room), StageMiddle, Mid(face, low - 52f), Tone.White);
        Ui.Middle(Ui.Plate, Face.Text, caption.section, StageMiddle, Mid(Face.Text, low - 100f), Accent);
    }

    // ---------- Sparks from the thing you took to your character ----------

    struct Flight { public float X, Y, T, Seed; public Tone Tone; }
    static readonly List<Flight> flights = new();

    static void Flights(float dt)
    {
        for (int f = flights.Count - 1; f >= 0; f--)
        {
            var a = flights[f]; a.T += dt / 0.46f; flights[f] = a;
            float toX = Stage.ChestX, toY = Stage.ChestY, midX = (a.X + toX) / 2f, midY = MathF.Min(a.Y, toY) - 170f;
            (float x, float y) At(float t) { float r = 1f - t; return (r * r * a.X + 2f * r * t * midX + t * t * toX, r * r * a.Y + 2f * r * t * midY + t * t * toY); }
            for (int i = 0; i < 16; i++)
            {
                float t = a.T - i * 0.022f; if (t <= 0f || t >= 1f) continue;
                t = t * t * (3f - 2f * t); var (x, y) = At(t); float wide = MathF.Sin(t * MathF.PI) * 26f, turn = a.Seed + i * 2.4f;
                x += MathF.Sin(turn) * wide; y += MathF.Cos(turn * 1.3f) * wide;
                Ui.Bit(Ui.Over2, i % 3 == 0 ? Spr.Star : Spr.Spark, x, y, i % 3 == 0 ? 15f : 34f, i % 3 == 0 ? 15f : 34f, Tone.Lerp(a.Tone, Tone.White, 0.35f) * 1.6f, 1f - i / 18f, turn + a.T * 5f);
            }
            if (a.T < 1f) { var (x, y) = At(a.T * a.T * (3f - 2f * a.T)); Ui.Bit(Ui.Over2, Spr.Glow, x, y, 130f, 130f, a.Tone, 0.7f); }
            if (a.T >= 1f && a.T - dt / 0.46f < 1f) Stage.Cheer(true);
            if (a.T >= 1.4f) flights.RemoveAt(f);
        }
    }

    // ---------- For the test ----------

#if SELFTEST
    public static readonly Dictionary<string, Vector2> Spots = new();
    public static string Shown => string.Join(" | ", list.Select(m => m.Name));
    public static string Said => caption.section + " / " + caption.name + " / " + caption.gets;
    public static string Typed => typed;
    public static float Scrolled => scroll;
    public static int Found => list.Count;
    public static void Search(string what) { typed = what; Fill(); }
    public static Vector2? Mouse; public static bool Clicked; public static int Held;
#endif
    /// <summary>How long each part takes, only in the test.</summary>
    [System.Diagnostics.Conditional("SELFTEST")]
    static void Lap(string name)
    {
#if SELFTEST
        double now = watch.Elapsed.TotalMilliseconds;
        if (name != null) { Laps.TryGetValue(name, out var l); Laps[name] = (l.sum + now - last, Math.Max(l.most, now - last), l.n + 1); }
        last = watch.Elapsed.TotalMilliseconds;
#endif
    }
#if SELFTEST
    static readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew(); static double last;
    public static readonly Dictionary<string, (double sum, double most, int n)> Laps = new();
    public static string Times { get { var t = string.Join(", ", Laps.Select(l => $"{l.Key} {l.Value.sum / l.Value.n:0.00}/{l.Value.most:0.0}")); Laps.Clear(); return t; } }
#endif

    /// <summary>Remembers where something is on the screen, only in the test.</summary>
    [System.Diagnostics.Conditional("SELFTEST")]
    static void Mark(string name, float x, float y)
    {
#if SELFTEST
        Spots[name] = new Vector2(x * Ui.S, y * Ui.S);
#endif
    }
}

/// <summary>The picture the whole menu is drawn into. It lies above everything the game shows and catches every click.</summary>
static class Glass
{
    public static RenderTexture View { get; private set; }
    static GameObject go;
    static RawImage image;
    static readonly List<(Camera cam, int mask)> blind = new();

    public static bool Fits => View != null && View.width == Screen.width && View.height == Screen.height;

    public static void Build()
    {
        if (Fits) return;
        if (View != null) { View.Release(); UnityEngine.Object.Destroy(View); }
        View = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.RGB111110Float) { name = "Apex view", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
        View.Create();
        Ui.Fit();
        if (go == null)
        {
            go = new GameObject("Apex Screen"); UnityEngine.Object.DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30000;
            go.AddComponent<GraphicRaycaster>();
            var rt = new GameObject("View").AddComponent<RectTransform>(); rt.SetParent(go.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            image = rt.gameObject.AddComponent<RawImage>(); image.raycastTarget = true;
            go.SetActive(false);
        }
        image.texture = View;
    }

    public static void Open()
    {
        go.SetActive(true); image.raycastTarget = true; image.color = Color.white;
        // The game goes on behind it, but there is no need to draw it
        foreach (var c in Camera.allCameras)
        {
            if (c.targetTexture != null || c.cullingMask == 0 || c.name.StartsWith("Apex")) continue;
            blind.Add((c, c.cullingMask)); c.cullingMask = 0;
        }
    }

    public static void Close()
    {
        image.raycastTarget = false;
        foreach (var (c, mask) in blind) if (c != null && c.cullingMask == 0) c.cullingMask = mask;
        blind.Clear();
    }

    /// <summary>The last picture of the menu fades over the game.</summary>
    public static void Fade(float k)
    {
        if (k <= 0f) { if (go.activeSelf) go.SetActive(false); return; }
        image.color = new Color(1f, 1f, 1f, k);
    }
}
