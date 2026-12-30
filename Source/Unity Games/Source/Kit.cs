// Apex menus for Unity games - made by Apex Studios
// One source for several games. It is built twice: for games with normal .NET code (BepInEx 5) and for games turned into C++ (BepInEx 6, define IL2CPP).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace ApexUnity
{
    [BepInPlugin("apexstudios.unity", "Apex Unity Games", Version)]
#if IL2CPP
    public class Plugin : BepInEx.Unity.IL2CPP.BasePlugin
    {
        public const string Version = "1.0.0";
        public override void Load() { Core.Info = Log.LogInfo; Core.Error = Log.LogError; Core.Start(); AddComponent<Runner>(); }
    }
    public class Runner : MonoBehaviour
    {
        public Runner(IntPtr p) : base(p) { }
#else
    public class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.0.0";
        void Awake()
        {
            Core.Info = Logger.LogInfo; Core.Error = Logger.LogError; Core.Start();
            // Some games clear away what the mod loader made, so the menu gets an object of its own
            var go = new GameObject("Apex") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go); go.AddComponent<Runner>();
        }
    }
    public class Runner : MonoBehaviour
    {
#endif
        void Update() { Core.Safe("keys", Keys.Tick); Core.Safe("menu", Menu.Tick); Core.Safe("mods", Mods.Tick); if (Own.Tick != null) Core.Safe("game", Own.Tick); Core.Safe("values", Values.Tick); }
        void LateUpdate() { Core.Safe("late", Mods.Late); Core.Safe("mouse", Menu.Mouse); }
        void OnGUI() { Core.Safe("draw", Paint); }
        void Paint() { if (Event.current.type != EventType.Repaint) return; GUI.depth = -1000; D.Fit(); Finder.Draw(); Menu.Draw(); }
#if TEST
        // Opens every page once and takes a picture of it. Never part of what people get
        int page = -1; float at = 25; readonly string to = Environment.GetEnvironmentVariable("APEX_OUT");
        void FixedUpdate()
        {
#if PRISON
            Prison.Test(); return;
#endif
            if (Time.unscaledTime < at) return; at = Time.unscaledTime + 1.2f; var all = Menu.Pages().ToList(); if (page < 0) Menu.Toggle(true); else if (shot) UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(to, "kit_" + all[page] + ".png")); at += 0.3f; if (page >= 0 && shot) { shot = false; return; }
            shot = true; if (++page >= all.Count) { Menu.Toggle(false); Mods.Things.On = Mods.Speed.Value == 1; File.WriteAllText(Path.Combine(to, "log_kit.txt"), "body " + Mods.Body() + ", values " + Values.Found.Count + "\n" + string.Join("\n", Values.Found.Take(25).Select(v => v.Name + " = " + v.Text + "   " + v.Where).ToArray())); Application.Quit(); at = 1e9f; return; }
            Menu.Go(all[page]);
        }
        bool shot;
#endif
        void OnApplicationQuit() { Core.Safe("settings", Store.Save); }
    }

    class Find { public Transform At; public string Name; public Color Color; }
    /// <summary>What one game brings on its own. Empty in a game that nobody took apart yet.</summary>
    static class Own
    {
        public static bool Tested; public static Action Tick, Build; public static Func<Transform> Me; public static Action<Vector3> Go; public static Func<List<string>> Things; public static Action<string> Spawn; public static Func<IEnumerable<Find>> Finds; public static string[] Kinds; 
        public static string Kind(string thing)
        {
#if PRISON
            return Prison.Kind(thing);
#else
            return "";
#endif
        }
    }

    static class Core
    {
        public static Action<object> Info, Error; static readonly HashSet<string> said = new HashSet<string>();
        public static string Game = "This game";
        public static void Start()
        {
            Game = Process.GetCurrentProcess().ProcessName; Valheim.Find(); if (Valheim.Is) { Game = "Valheim"; Own.Me = Valheim.Me; Own.Go = Valheim.Go; Own.Tick = Valheim.Tick; Own.Build = Valheim.Build; Own.Things = () => Valheim.Things; Own.Spawn = Valheim.Spawn; } else { try { if (!string.IsNullOrEmpty(Application.productName)) Game = Application.productName; } catch (Exception) { } }
#if PRISON
            Prison.Start();
#if TEST
            Prison.NoSteam();
#endif
#endif
            Mods.Build(); Store.Load(); Info("Apex for " + Game + " " + Plugin.Version + ", made by Apex Studios: " + Mods.Rows.Count + " rows");
        }
        public static void Safe(string what, Action a) { try { a(); } catch (Exception e) { var m = what + ": " + e.GetType().Name + " " + e.Message; if (said.Add(m)) Error(what + ": " + e); } }
        public static bool Try(string what, Action a) { try { a(); return true; } catch (Exception e) { var m = what + ": " + e.Message; if (said.Add(m)) Error(what + ": " + e); return false; } }
    }

    /// <summary>Keys and mouse straight from Windows, because every game has its own way to read them.</summary>
    static class Keys
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint id);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out P p);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr w, ref P p);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w, out Box r);
        struct P { public int X, Y; }
        struct Box { public int L, T, R, B; }
        static readonly bool[] now = new bool[256], was = new bool[256]; static readonly uint me = (uint)Process.GetCurrentProcess().Id;
        public static Vector2 Mouse; public static bool Front;
        public static bool Held(int k) => now[k];
        public static bool Down(int k) => now[k] && !was[k];
        public static void Tick()
        {
            var w = GetForegroundWindow(); GetWindowThreadProcessId(w, out var id); Front = id == me;
            for (int i = 1; i < 256; i++) { was[i] = now[i]; now[i] = Front && (GetAsyncKeyState(i) & 0x8000) != 0; }
            if (Front && GetCursorPos(out var p) && ScreenToClient(w, ref p) && GetClientRect(w, out var r) && r.R > 0 && r.B > 0) Mouse = new Vector2(p.X * (float)Screen.width / r.R, p.Y * (float)Screen.height / r.B) / Mathf.Max(0.01f, D.S);
        }
        public static string Name(int k) => k == 0 ? "" : k >= 48 && k <= 90 ? ((char)k).ToString() : k >= 112 && k <= 123 ? "F" + (k - 111) : k == 161 ? "Right Shift" : k == 160 ? "Left Shift" : k == 45 ? "Insert" : k == 36 ? "Home" : k == 35 ? "End" : k == 163 ? "Right Ctrl" : k == 165 ? "Right Alt" : k == 164 ? "Left Alt" : k == 162 ? "Left Ctrl" : k == 9 ? "Tab" : k >= 96 && k <= 105 ? "Num " + (k - 96) : "Key " + k;
        public const int Menu = 161, Esc = 27, Space = 32, Ctrl = 162, Shift = 160, Left = 1;
    }

    /// <summary>Plates and words. All places are in units of a screen with 1080 lines.</summary>
    static class D
    {
        public static float S = 1, W = 1920, H = 1080, Fade = 1; static Texture2D white; static bool plain; static float ox, oy; static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        public static readonly Color Back = Hex(0x0A1220), Side = Hex(0x0C1728), Plate = Hex(0x14233A), Lift = Hex(0x1C3150), Line = Hex(0x223A5C), White = Hex(0xF4FAFF), Soft = Hex(0xB4C6DC), Dim = Hex(0x8096B2), Good = Hex(0x5CE8A8), Bad = Hex(0xFF7A85), Gold = Hex(0xFFD166), Accent = Hex(0x7FDBFF);
        public static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static Color With(this Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
        public static void Fit() { S = Mathf.Min(Screen.height / 1080f, Screen.width / 1500f); W = Screen.width / S; H = Screen.height / S; if (white == null) { white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; white.SetPixel(0, 0, Color.white); white.Apply(); } }
        static Rect R(float x, float y, float w, float h) => new Rect(Mathf.Round((x - ox) * S), Mathf.Round((y - oy) * S), Mathf.Round(w * S), Mathf.Round(h * S));
        public static void Fill(float x, float y, float w, float h, float r, Color c)
        {
            c = c.With(Fade); if (c.a < 0.004f) return; if (!plain) try { Round(R(x, y, w, h), r * S, 0, c); return; } catch (Exception e) { plain = true; Core.Info("No round corners in this game: " + e.GetType().Name); }
            var k = GUI.color; GUI.color = c; GUI.DrawTexture(R(x, y, w, h), white); GUI.color = k;
        }
        public static void Edge(float x, float y, float w, float h, float r, Color c, float thick = 1.5f) { c = c.With(Fade); if (c.a < 0.004f || plain) return; try { Round(R(x, y, w, h), r * S, Mathf.Max(1, thick * S), c); } catch (Exception) { plain = true; } }
        // Not every game still has this way of drawing. In a function of its own a missing one can be caught
        [MethodImpl(MethodImplOptions.NoInlining)] static void Round(Rect at, float r, float edge, Color c) => GUI.DrawTexture(at, white, ScaleMode.StretchToFill, true, 0, c, Vector4.one * edge, Vector4.one * r);
        static void Words(string t, float x, float y, float w, float size, Color c, TextAnchor at, bool heavy)
        {
            c = c.With(Fade); if (string.IsNullOrEmpty(t) || c.a < 0.004f) return; int px = Mathf.Max(8, Mathf.RoundToInt(size * S)), key = px * 32 + (int)at * 2 + (heavy ? 1 : 0);
            if (!styles.TryGetValue(key, out var s)) { if (styles.Count > 300) styles.Clear(); s = new GUIStyle(); s.fontSize = px; s.fontStyle = heavy ? FontStyle.Bold : FontStyle.Normal; s.alignment = at; s.wordWrap = false; s.clipping = TextClipping.Overflow; s.richText = false; s.normal.textColor = Color.white; styles[key] = s; }
            s.normal.textColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.gamma : c; GUI.Label(R(x, y - size * 0.75f, w, size * 1.5f), t, s);
        }
        public static void Text(string t, float x, float y, float size, Color c, bool heavy = false) => Words(t, x, y, 10, size, c, TextAnchor.MiddleLeft, heavy);
        public static void Mid(string t, float x, float y, float size, Color c, bool heavy = false) => Words(t, x - 100, y, 200, size, c, TextAnchor.MiddleCenter, heavy);
        public static void Right(string t, float x, float y, float size, Color c, bool heavy = false) => Words(t, x - 10, y, 10, size, c, TextAnchor.MiddleRight, heavy);
        public static string Cut(string t, int most) => t.Length <= most ? t : t.Substring(0, most - 2).TrimEnd() + "..";
        public static void Clip(float x, float y, float w, float h) { GUI.BeginGroup(R(x, y, w, h)); ox = x; oy = y; }
        public static void Unclip() { GUI.EndGroup(); ox = oy = 0; }
        public static void Ray(float x0, float y0, float x1, float y1, Color c, float thick)
        {
            var a = new Vector2(x0, y0) * S; var b = new Vector2(x1, y1) * S; float l = (b - a).magnitude; if (l < 1) return; var keep = GUI.matrix; var k = GUI.color; GUI.color = c.With(Fade);
            GUI.matrix = Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg), Vector3.one) * keep; GUI.DrawTexture(new Rect(0, -thick * S / 2, l, Mathf.Max(1, thick * S)), white); GUI.matrix = keep; GUI.color = k;
        }
    }

    enum Page { Home, Player, Valheim, Money, Digging, Guards, Prison, Spawn, World, Finder, Values, Settings }
    class Row { public string Name, Hint, Group; public Page Page; public int Key; public Action Do; public virtual void Press() { if (Do == null) return; string why = null; if (!Core.Try(Name, () => { try { Do(); } catch (InvalidOperationException e) { why = e.Message; } })) Menu.Say(Name + " does not work in this game", D.Bad); else if (why != null) Menu.Say(Name + ": " + why, D.Gold); } public virtual string Keep => ""; public virtual void Load(string v) { } }
    class Switch : Row { public bool On; public override void Press() { On = !On; Menu.Say(Name + (On ? " on" : " off"), On ? D.Good : D.Dim); } public override string Keep => On ? "1" : "0"; public override void Load(string v) { On = v == "1"; } }
    class Slider : Row
    {
        public float Min, Max, Step, Normal, Value; public string Unit; public bool Changed => Mathf.Abs(Value - Normal) > 0.0001f;
        public string Text => Value.ToString(Step >= 1 ? "0" : "0.0", CultureInfo.InvariantCulture) + Unit;
        public override void Press() { Value = Changed ? Normal : Max; } public override string Keep => Value.ToString(CultureInfo.InvariantCulture);
        public override void Load(string v) { if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) Value = Mathf.Clamp(f, Min, Max); }
    }

    /// <summary>The same menu as in the other Apex mods: pages on the left, plates on the right, everything glides.</summary>
    static class Menu
    {
        const float PW = 1180, PH = 740, SideW = 220, RowH = 64, Gap = 10; public static bool Open; public static Page Now = Page.Home; static float shown, fresh = 1, scroll, to, most, sideY = -1; static Slider drag; static Row bind; public static string Search = ""; static bool wasLocked, wasSeen;
        static readonly Dictionary<object, float> glide = new Dictionary<object, float>(); static readonly List<KeyValuePair<string, Color>> says = new List<KeyValuePair<string, Color>>(); static readonly List<float> until = new List<float>();
        static float Glide(object k, float v, float speed = 14) { glide.TryGetValue(k, out var x); x = Mathf.Lerp(x, v, 1 - Mathf.Exp(-speed * Time.unscaledDeltaTime)); if (Mathf.Abs(x - v) < 0.002f) x = v; glide[k] = x; return x; }
        public static void Say(string t, Color c) { says.Add(new KeyValuePair<string, Color>(t, c)); until.Add(Time.unscaledTime + 2.5f); if (says.Count > 5) { says.RemoveAt(0); until.RemoveAt(0); } }
        public static IEnumerable<Page> Pages() { foreach (Page p in Enum.GetValues(typeof(Page))) if (p == Page.Home || p == Page.Values || Mods.Rows.Any(r => r.Page == p)) yield return p; }
        static string Title(Page p) => p == Page.Valheim ? "Powers" : p.ToString();
        public static void Toggle(bool on)
        {
            if (Open == on) return; Open = on; bind = null; drag = null; if (on) { wasLocked = Cursor.lockState != CursorLockMode.None; wasSeen = Cursor.visible; if (Now == Page.Values) Values.Look(); }
            else { Cursor.lockState = wasLocked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = wasSeen; Store.Save(); }
        }
        public static void Go(Page p) { Now = p; fresh = 0; scroll = to = 0; Search = ""; if (p == Page.Values) Values.Look(); }
        public static void Mouse() { if (Open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
        public static bool Typing => Open && (Now == Page.Spawn || Now == Page.Values);
        public static void Tick()
        {
            if (bind != null) { for (int k = 8; k < 190; k++) if (Keys.Down(k) && k != 16 && k != 17 && k != 18) { bind.Key = k == Keys.Esc || k == 8 || k == Keys.Menu ? 0 : k; bind = null; break; } }
            else if (Keys.Down(Keys.Menu) || Keys.Down(45)) Toggle(!Open); else if (Open && Keys.Down(Keys.Esc)) Toggle(false);
            else if (!Open) { foreach (var r in Mods.Rows) if (r.Key != 0 && Keys.Down(r.Key)) r.Press(); }
            else if (Typing) { for (int k = 48; k <= 90; k++) if (Keys.Down(k) && (k < 58 || k > 64) && Search.Length < 24) { Search += ((char)k).ToString().ToLowerInvariant(); to = 0; } if (Keys.Down(32)) Search += " "; if (Keys.Down(8) && Search.Length > 0) Search = Search.Substring(0, Search.Length - 1); }
            if (!Keys.Held(Keys.Left)) drag = null; if (Open) { if (Keys.Held(34) || Keys.Held(40)) to += 900 * Time.unscaledDeltaTime; if (Keys.Held(33) || Keys.Held(38)) to -= 900 * Time.unscaledDeltaTime; }
            shown = Mathf.MoveTowards(shown, Open ? 1 : 0, Time.unscaledDeltaTime * 6); fresh = Mathf.MoveTowards(fresh, 1, Time.unscaledDeltaTime * 5); click |= Keys.Down(Keys.Left); right |= Keys.Down(2);
        }
        static bool click, right; static float clipT, clipB;
        static bool Over(float x, float y, float w, float h) { var m = Keys.Mouse; return Open && bind == null && m.x >= x && m.x < x + w && m.y >= y && m.y < y + h && m.y >= clipT && m.y < clipB; }
        static bool Hit(float x, float y, float w, float h) { if (!click || !Over(x, y, w, h)) return false; click = false; return true; }

        public static void Draw()
        {
            D.Fade = 1; for (int i = says.Count - 1; i >= 0; i--) if (Time.unscaledTime > until[i]) { says.RemoveAt(i); until.RemoveAt(i); }
            for (int i = 0; i < says.Count; i++) { D.Fade = Mathf.Clamp01((until[i] - Time.unscaledTime) * 3); float w = says[i].Key.Length * 9 + 40, y = 40 + i * 46; D.Fill(D.W / 2 - w / 2, y, w, 38, 12, D.Back.With(0.92f)); D.Mid(says[i].Key, D.W / 2, y + 19, 15, says[i].Value, true); }
            D.Fade = 1; if (!Open && shown <= 0) { D.Right("Apex", D.W - 16, D.H - 34, 14, D.Accent.With(0.7f), true); D.Right("made by Apex Studios", D.W - 16, D.H - 16, 11, D.White.With(0.5f)); click = right = false; return; }
            float e = 1 - Mathf.Pow(1 - shown, 3), x = (D.W - PW) / 2, y0 = (D.H - PH) / 2 + (1 - e) * 26; D.Fade = e; clipT = 0; clipB = 99999;
            D.Fill(0, 0, D.W, D.H, 0, Color.black.With(0.35f)); D.Fill(x, y0, PW, PH, 22, D.Back.With(0.97f)); D.Fill(x, y0, SideW, PH, 22, D.Side); D.Edge(x, y0, PW, PH, 22, D.Line);
            D.Text("APEX", x + 26, y0 + 40, 25, D.White, true); D.Text(D.Cut(Core.Game, 24), x + 26, y0 + 66, 13, D.Accent);
            float py = y0 + 104; int row = Pages().ToList().IndexOf(Now); sideY = sideY < 0 ? 104 + row * 46 : Mathf.Lerp(sideY, 104 + row * 46, 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime)); D.Fill(x + 14, y0 + sideY, SideW - 28, 42, 12, D.Lift); D.Fill(x + 14, y0 + sideY + 11, 4, 20, 2, D.Accent); foreach (var p in Pages())
            {
                float g = Glide(p, Over(x + 14, py, SideW - 28, 42) ? 1 : 0); 
                D.Text(Title(p), x + 34 + g * 4, py + 21, 16, p == Now ? D.White : Color.Lerp(D.Soft, D.White, g), p == Now); if (Hit(x + 14, py, SideW - 28, 42) && p != Now) Go(p); py += 46;
            }
            D.Text("made by Apex Studios", x + 26, y0 + PH - 44, 12, D.Dim); D.Text(Own.Tested ? "Right Shift closes the menu" : "Not tested in this game yet", x + 26, y0 + PH - 24, 12, Own.Tested ? D.Dim : D.Gold);
            float cx = x + SideW + 26, cw = PW - SideW - 52, top = y0 + 84, high = PH - 104; D.Text(Title(Now), cx, y0 + 42, 26, D.White, true); if (Typing) D.Right(Search == "" ? "Type to search" : Search + (Mathf.Repeat(Time.unscaledTime, 1) < 0.5f ? "|" : ""), cx + cw, y0 + 42, 16, Search == "" ? D.Dim : D.Accent);
            to = Mathf.Clamp(to - (Over(cx, top, cw, high) ? Wheel() : 0), 0, Mathf.Max(0, most - high)); scroll = Mathf.Lerp(scroll, to, 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime)); D.Clip(cx, top, cw, high); clipT = top; clipB = top + high; D.Fade = e * fresh; float at = top - scroll + (1 - fresh) * 14, from = at;
            try { at = Now == Page.Home ? Home(cx, at, cw) : Now == Page.Values ? Numbers(cx, at, cw) : List(Mods.Rows.Where(r => r.Page == Now), cx, at, cw); if (Now == Page.Spawn) at = Things(cx, at + 10, cw); } finally { D.Unclip(); }
            most = at - from; D.Fade = 1; click = right = false;
        }
        static float Wheel() { try { return Input.mouseScrollDelta.y * 90; } catch (Exception) { return 0; } }

        static float List(IEnumerable<Row> rows, float x, float y, float w)
        {
            string g = null; int col = 0; float cw = (w - Gap) / 2; foreach (var r in rows) { if (r.Group != g) { if (col == 1) { y += RowH + Gap; col = 0; } if (g != null) y += 10; g = r.Group; D.Text(g, x + 2, y + 13, 14.5f, D.Accent, true); y += 32; } One(r, x + col * (cw + Gap), y, cw); if (++col == 2) { col = 0; y += RowH + Gap; } }
            return col == 1 ? y + RowH + Gap : y;
        }
        static void One(Row r, float x, float y, float w)
        {
            if (y > clipB || y + RowH < clipT) return; bool over = Over(x, y, w, RowH), lit = r is Switch q && q.On || r is Slider z && z.Changed; float g = Glide(r, over ? 1 : 0), on = Glide(r.Name, lit ? 1 : 0);
            D.Fill(x, y, w, RowH, 14, Color.Lerp(D.Plate, D.Lift, g * 0.7f)); if (on > 0) D.Edge(x, y, w, RowH, 14, D.Accent.With(0.42f * on));
            D.Text(r.Name, x + 18, y + 23, 16, D.White, true); D.Text(bind == r ? "Press a key, Esc for none" : r.Hint, x + 18, y + 44, 12.5f, bind == r ? D.Gold : D.Dim); if (r.Key != 0) D.Right(Keys.Name(r.Key), x + w - 72, y + 44, 12, D.Accent);
            if (over && right) { bind = r; right = false; return; }
            if (r is Switch s) { float tx = x + w - 62, ty = y + RowH / 2 - 13; D.Fill(tx, ty, 46, 26, 13, Color.Lerp(D.Line, D.Accent, on)); D.Fill(tx + 3 + 20 * on, ty + 3, 20, 20, 10, D.White); if (Hit(x, y, w, RowH)) s.Press(); }
            else if (r is Slider l)
            {
                float bw = 120, bx = x + w - bw - 74, by = y + RowH / 2, f = Mathf.InverseLerp(l.Min, l.Max, l.Value); if (Hit(bx - 8, y + 8, bw + 16, RowH - 16)) drag = l; if (drag == l) l.Value = Mathf.Clamp(Mathf.Round(Mathf.Lerp(l.Min, l.Max, Mathf.Clamp01((Keys.Mouse.x - bx) / bw)) / l.Step) * l.Step, l.Min, l.Max);
                D.Fill(bx, by - 3, bw, 6, 3, D.Line); D.Fill(bx, by - 3, bw * f, 6, 3, D.Accent); D.Fill(bx + bw * f - 8, by - 8, 16, 16, 8, D.White); D.Right(l.Text, x + w - 14, by, 14, l.Changed ? D.Accent : D.Soft, true); if (Hit(x + w - 66, y, 66, RowH)) l.Value = l.Normal;
            }
            else { D.Right("Run", x + w - 20, y + RowH / 2, 13, Color.Lerp(D.Dim, D.Accent, g), true); if (Hit(x, y, w, RowH)) r.Press(); }
        }
        static float Home(float x, float y, float w)
        {
            if (Own.Tested) { D.Fill(x, y, w, 92, 16, D.Plate); D.Text(D.Cut(Core.Game, 40), x + 22, y + 32, 20, D.White, true); D.Text(Mods.Rows.Count + " mods" + (Own.Things != null && Own.Things().Count > 0 ? " and " + Own.Things().Count + " things to spawn." : ". Load a game to see what you can spawn.") + " Your scores are not sent to the leaderboards.", x + 22, y + 62, 14, D.Soft); y += 110; }
            else { D.Fill(x, y, w, 118, 16, D.Plate); D.Text("Not tested in " + D.Cut(Core.Game, 30) + " yet", x + 22, y + 30, 18, D.Gold, true); D.Text("This menu was written without the game. Some things may do nothing, or not fit.", x + 22, y + 58, 14, D.Soft); D.Text("Back up your saves first, play alone, and tell us with Feedback in Apex Loader what does not work.", x + 22, y + 82, 14, D.Soft); y += 136; }
            D.Text("Right Shift or Insert opens the menu. A right click on a plate gives it a key. Page Up and Page Down scroll.", x + 2, y, 13, D.Dim); y += 28; var on = Mods.Rows.Where(r => r is Switch s && s.On).ToList(); D.Text(on.Count == 0 ? "Nothing is on" : "On right now", x + 2, y, 14.5f, D.Accent, true); y += 24; float cw = (w - Gap) / 2; for (int i = 0; i < on.Count; i++) One(on[i], x + i % 2 * (cw + Gap), y + i / 2 * (RowH + Gap), cw); return y + (on.Count + 1) / 2 * (RowH + Gap);
        }
        static float Numbers(float x, float y, float w)
        {
            D.Text("Numbers the game keeps, like money or health. Change one and see what it does.", x + 2, y + 16, 14, D.Soft); if (Button("Look again", x + w - 120, y, 120)) Values.Look(); y += 44; var l = Values.Found.Where(v => Search == "" || v.Name.ToLowerInvariant().Contains(Search)).Take(80).ToList(); if (l.Count == 0) { D.Text(Search == "" ? "Nothing found here. Load a game first, then look again" : "No number with that name", x + 2, y + 10, 15, D.Gold); return y + 40; }
            foreach (var v in l)
            {
                if (y < clipB && y + 52 > clipT)
                {
                    D.Fill(x, y, w, 50, 12, v.Locked ? D.Lift : D.Plate); D.Text(D.Cut(v.Name, 46), x + 16, y + 16, 14.5f, D.White, true); D.Text(D.Cut(v.Where, 60), x + 16, y + 36, 11.5f, D.Dim); D.Right(v.Text, x + w - 372, y + 25, 15, D.Accent, true); float bx = x + w - 360;
                    if (Button("- 10%", bx, y + 9, 66)) v.Set(v.Get() * 0.9); if (Button("+ 10%", bx + 72, y + 9, 66)) v.Set(v.Get() * 1.1 + (v.Whole ? 1 : 0)); if (Button("x 10", bx + 144, y + 9, 58)) v.Set(v.Get() * 10); if (Button("+ 1000", bx + 208, y + 9, 66)) v.Set(v.Get() + 1000); if (Button(v.Locked ? "Held" : "Hold", bx + 280, y + 9, 68)) v.Hold();
                }
                y += 56;
            }
            return y;
        }
        static bool Button(string t, float x, float y, float w) { D.Fill(x, y, w, 32, 9, Over(x, y, w, 32) ? D.Line : D.Lift); D.Mid(t, x + w / 2, y + 16, 13, D.White, true); return Hit(x, y, w, 32); }
        static string kind = "";
        static float Things(float x, float y, float w)
        {
            var all = Own.Things(); if (Own.Kinds != null && all.Count > 0) { float kx = x, kw = (w - 6 * Own.Kinds.Length) / (Own.Kinds.Length + 1); for (int i = -1; i < Own.Kinds.Length; i++) { var k = i < 0 ? "" : Own.Kinds[i]; bool on = kind == k; D.Fill(kx, y, kw, 36, 10, on ? D.Accent : Over(kx, y, kw, 36) ? D.Lift : D.Plate); D.Mid(i < 0 ? "All" : k, kx + kw / 2, y + 18, 13, on ? D.Back : D.White, true); if (Hit(kx, y, kw, 36)) kind = k; kx += kw + 6; } y += 48; }
            var l = all.Where(t => (Search == "" || t.ToLowerInvariant().Contains(Search)) && (kind == "" || Own.Kind(t) == kind)).Take(600).ToList(); if (l.Count == 0) { D.Text(all.Count == 0 ? "Load a game first" : "Nothing with that name", x + 2, y + 10, 15, D.Gold); return y + 40; } float cw = (w - Gap * 2) / 3;
            for (int i = 0; i < l.Count; i++) { float px = x + i % 3 * (cw + Gap), py = y + i / 3 * 46; if (py > clipB || py + 40 < clipT) continue; D.Fill(px, py, cw, 40, 11, Color.Lerp(D.Plate, D.Lift, Over(px, py, cw, 40) ? 1 : 0)); D.Text(D.Cut(l[i], 28), px + 14, py + 20, 13.5f, D.White); var n = l[i]; if (Hit(px, py, cw, 40)) { if (!Core.Try("spawn " + n, () => Own.Spawn(n))) Say(n + " could not be spawned", D.Bad); } }
            return y + (l.Count + 2) / 3 * 46;
        }
    }

    static class Store
    {
        static string Place => Path.Combine(Paths.ConfigPath, "Apex " + string.Concat(Core.Game.Split(Path.GetInvalidFileNameChars())) + ".txt");
        public static void Save() { File.WriteAllLines(Place, Mods.Rows.Select(r => r.Name + "|" + r.Keep + "|" + r.Key).ToArray()); }
        public static void Load()
        {
            if (!File.Exists(Place)) return; var by = new Dictionary<string, string[]>(); foreach (var l in File.ReadAllLines(Place)) { var p = l.Split('|'); if (p.Length == 3) by[p[0]] = p; } bool keep = by.TryGetValue(Mods.Remember.Name, out var m) && m[1] == "1";
            foreach (var r in Mods.Rows) if (by.TryGetValue(r.Name, out var p)) { if (keep || r == Mods.Remember) r.Load(p[1]); int.TryParse(p[2], out r.Key); }
        }
    }
}
