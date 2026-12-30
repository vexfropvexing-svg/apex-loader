#if SELFTEST
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Assets.Scripts._Data.MapsAndStages;
using Assets.Scripts.Game.Other;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>Plays the game by itself, muted, and writes what worked to BepInEx\selftest. Not in the normal build.</summary>
public partial class SelfTest : MonoBehaviour
{
    public SelfTest(IntPtr p) : base(p) { }

    static readonly string Dir = Path.Combine(BepInEx.Paths.BepInExRootPath, "selftest");
    readonly Queue<(float wait, string name, Action run, Func<bool> ready)> steps = new();
    float next = -1f;
    bool started;

    static void Log(string s) { File.AppendAllText(Path.Combine(Dir, "result.txt"), s + "\n"); Plugin.Log.LogInfo("[test] " + s); }
    static void Check(string name, bool ok, object info) => Log($"{(ok ? "PASS" : "FAIL")} {name}: {info}");
    void Step(float wait, string name, Action run) => steps.Enqueue((wait, name, run, null));
    void Until(float most, Func<bool> ready, string name, Action run) => steps.Enqueue((most, name, run, ready));

    // ---------- Pictures ----------

    static string shot;
    static void Shot(string name) => shot = name;

    void OnGUI()
    {
        if (shot == null || Event.current.type != EventType.Repaint) return;
        var name = shot;
        shot = null;
        try
        {
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            SaveShot(tex, name);
            Destroy(tex);
        }
        catch (Exception e) { Log($"FAIL shot {name}: {e.Message}"); }
    }

    /// <summary>Plain 24-bit BMP, because the game has no image encoders built in.</summary>
    static void SaveShot(Texture2D tex, string name)
    {
        Color32[] px = tex.GetPixels32();
        int w = tex.width, h = tex.height, stride = (w * 3 + 3) & ~3;
        var data = new byte[54 + stride * h];
        data[0] = (byte)'B'; data[1] = (byte)'M'; data[10] = 54; data[14] = 40; data[26] = 1; data[28] = 24;
        BitConverter.GetBytes(data.Length).CopyTo(data, 2);
        BitConverter.GetBytes(w).CopyTo(data, 18);
        BitConverter.GetBytes(h).CopyTo(data, 22);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int o = 54 + y * stride + x * 3;
                var p = px[y * w + x];
                data[o] = p.b; data[o + 1] = p.g; data[o + 2] = p.r;
            }
        File.WriteAllBytes(Path.Combine(Dir, name + ".bmp"), data);
    }

    // ---------- How long frames take ----------

    static readonly List<float> frames = new();
    static int watching;
    static string watchName;

    static void Watch(string name, int count) { watchName = name; watching = count; frames.Clear(); }

    static void WatchTick()
    {
        if (watching <= 0) return;
        frames.Add(Time.unscaledDeltaTime * 1000f);
        if (--watching > 0) return;
        var ms = frames.Skip(1).ToList();
        Log($"  frames, {watchName}: worst {ms.Max():0.0} ms, average {ms.Average():0.0} ms, slow ones {string.Join(" ", ms.Select((v, i) => (v, i)).Where(p => p.v > 40f).Select(p => $"{p.v:0}@{p.i}"))}, enemies {Mods.Enemies().Length}, first ones {string.Join(" ", ms.Take(14).Select(v => v.ToString("0")))}");
    }

    static void Took(string what, Action run) { var w = Stopwatch.StartNew(); run(); Log($"  {what} took {w.Elapsed.TotalMilliseconds:0.0} ms"); }

    // ---------- Every frame ----------

    static float? turn; static float pitch = 14f;

    void Update()
    {
        AudioListener.volume = 0f;
        WatchTick();
        if (started && Input.GetKeyDown(KeyCode.RightShift)) Log("  real Right Shift key seen");
        if (!started)
        {
            if (!SaveManager.loaded || DataManager.Instance == null || !MapController.IsMainMenu() || Time.unscaledTime < 4f) return;
            started = true;
            Directory.CreateDirectory(Dir);
            Log($"main menu after {Time.realtimeSinceStartup:0.0} s, {Runner.Errors} errors so far");
            bool Mode(string m) => File.Exists(Path.Combine(Dir, m));
            if (Mode("spawn")) PlanSpawn(); else if (Mode("open")) PlanOpen(); else if (Mode("hop")) PlanHop(); else if (Mode("look")) PlanLook(); else if (Mode("wear")) PlanWear(); else if (Mode("quick")) PlanKeys(); else if (Mode("fit")) PlanFit(); else PlanMods();
            next = Time.unscaledTime;
        }
        if (Mods.InRun)
        {
            peak = MathF.Max(peak, Mods.Player.playerMovement.GetSpeedHorizontal());
            // Turns the game's own camera, so pictures show what a player sees
            if (turn is { } degrees && Mods.Player.playerInput != null)
            {
                float yaw = Mods.Player.playerRenderer.rendererObject.transform.eulerAngles.y + degrees;
                Mods.Player.playerInput.cameraRotation = Mods.Player.playerInput.desiredCameraRotation = new Vector3(pitch, yaw, 0f);
            }
        }
        if (steps.Count == 0) return;
        var (wait, _, _, ready) = steps.Peek();
        if (Time.unscaledTime < next + wait && (ready == null || Time.unscaledTime < next + 0.1f || !ready())) return;
        var (_, name, run, _) = steps.Dequeue();
        next = Time.unscaledTime;
        try { run(); } catch (Exception e) { Log($"FAIL {name}: threw {e}"); }
        if (steps.Count == 0) { Check("no errors", Runner.Errors == 0, Runner.Errors); Log("END"); }
    }

    // ---------- A mouse that is not there ----------

    static void Aim(string spot) { if (Menu.Spots.TryGetValue(spot, out var p)) Menu.Mouse = p; else Log($"FAIL nothing called '{spot}' is on the screen"); }
    static void Tap(string spot) { Aim(spot); Menu.Clicked = true; Menu.Held = 3; }

    void See(string page, string section, string target, string picture, float wait = 1.25f)
    {
        Step(0.05f, "go to " + section, () => { Menu.Mouse = new Vector2(0, 0); Menu.GoTo(page, section); });
        Step(0.45f, "aim", () => { if (target != null) Aim(page + " " + target); });
        Step(wait, "picture", () => Shot(picture));
        Step(0.05f, "picture done", () => { });
    }

    // ---------- The menu, from the main menu of the game ----------

    void PlanLook()
    {
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson && Saves.Ready, "ready", () =>
        {
            Check("everything is loaded", Art.Ready && !Art.Failed && Stage.HasPerson, $"{Time.realtimeSinceStartup:0.0} s after the start of the game");
            Names();
            masks = Masks();
        });
        Step(1.5f, "first open", () => { Watch("first opening", 90); Menu.Toggle(); });
        Step(2.2f, "opened", () => Check("menu opens", Menu.IsOpen, Menu.Said));
        Step(0.1f, "close", () => { Watch("closing", 40); Menu.Toggle(); });
        Step(1f, "second open", () => { Watch("second opening", 60); Menu.Toggle(); });
        Step(1.5f, "close", () => Menu.Toggle());
        Step(0.7f, "game again", () => { Check("cameras of the game are back", Masks() == masks, Masks()); Shot("a0-closed"); });
        Step(0.6f, "open for pictures", () => Menu.Toggle());
        for (int i = 1; i <= 4; i++) { int n = i; Step(0.06f, "opening", () => Shot("a" + n + "-opening")); }
        Step(1.2f, "idle", () => Shot("b0-idle"));
        See("Mods", "Combat", "Kill Aura", "b1-combat");
        See("Mods", "Movement", "Speed Mode", "b2-movement");
        See("Visuals", "Crowns", "Ice Crown", "c0-ice");
        See("Visuals", "Crowns", "Royal Crown", "c1-crowns");
        Step(0.1f, "wear it", () => Tap("Visuals Royal Crown"));
        Step(0.35f, "sparks", () => Shot("c2-taking"));
        See("Visuals", "Wings", "Angel Wings", "c3-wings");
        Step(0.1f, "wear them", () => Tap("Visuals Angel Wings"));
        See("Visuals", "Auras", "Fire Aura", "c4-auras");
        See("Visuals", "Pets", "Ice Dragon", "c5-pets");
        See("Visuals", "Trails", "Rainbow", "c6-trails", 1.8f);
        See("Visuals", "Jumps", "Ice Spikes", "c7-jumps", 1.1f);
        See("Visuals", "Hits", "Bonk Words", "c8-hits", 1.1f);
        See("Visuals", "Kills", "Black Hole Kill", "c9-kills", 0.9f);
        See("Visuals", "Skies", "Sunset", "d1-skies");
        See("Visuals", "Screen", "Frost Edges", "d2-screen");
        See("Characters", "Ours", Models.All[3].Name, "d3-characters");
        See("Items", null, null, "d4-items");
        See("Saves", "Progress", null, "d5-saves");
        Step(0.1f, "search", () => { Menu.Search("gold"); Check("search finds things", Menu.Found >= 2, Menu.Shown); });
        Step(0.8f, "picture", () => Shot("d6-search"));
        SaveTest();
        Step(0.5f, "close", () => { Menu.Mouse = null; if (Menu.IsOpen) Menu.Toggle(); });
        Step(0.6f, "closed", () => { Check("cameras of the game are back at the end", Camera.allCameras.All(c => c.cullingMask != 0), Masks()); Shot("e-closed"); });
        Step(0.3f, "done", () => { });
    }

    static string masks;
    static string Masks() => string.Join(",", Camera.allCameras.Select(c => c.name + ":" + c.cullingMask.ToString("X")).OrderBy(c => c));

    /// <summary>Saving and going back, with copies of the real files.</summary>
    void SaveTest()
    {
        int slots = 0; string live = null, fair = null; byte[] good = null; Saves.Slot own = null;
        bool Window() => ConfigWarning.Instance != null && ConfigWarning.Instance.overlay != null && ConfigWarning.Instance.overlay.activeInHierarchy;
        Step(0.2f, "saves", () => { Menu.GoTo("Saves", "Progress"); live = Saves.Instead(0); good = File.ReadAllBytes(live); slots = Saves.Slots.Count; Check("a copy was made when the game started", Saves.Slots.Any(s => s.Kind == "auto") || slots > 0, string.Join(" | ", Saves.Slots.Select(s => $"{s.Title}: {s.About}"))); });
        Step(0.5f, "save now", () => Tap("save now"));
        Step(0.4f, "saved", () =>
        {
            own = Saves.Slots.FirstOrDefault(s => s.Kind == "own"); fair = Saves.Now;
            Check("save now makes one more", Saves.Slots.Count == slots + 1 && own != null, $"{slots} -> {Saves.Slots.Count}, now {fair}");
            // Somebody hacks a lot of silver, in the running game and in its file
            var text = SimpleEncryptor.Decrypt(File.ReadAllText(live)); var rich = System.Text.RegularExpressions.Regex.Replace(text, "\"silver\"\\s*:\\s*\\d+", "\"silver\":54321");
            File.WriteAllText(live, SimpleEncryptor.Encrypt(rich)); SaveManager.Instance.progression.silver = 54321;
            Check("the test save can be changed", rich != text, $"{text.Length} letters, starts {text.Substring(0, Math.Min(60, text.Length)).Replace('\n', ' ')}");
        });
        Step(1.2f, "hold", () => { Check("shows what you have now", Saves.Now.StartsWith("54,321 silver"), Saves.Now); Aim("slot " + Saves.Slots.ToList().IndexOf(own)); Menu.Clicked = true; Menu.Held = 100000; });
        Step(0.45f, "holding", () => { Check("nothing happens before the button is full", !File.ReadAllBytes(live).AsSpan().SequenceEqual(good), "half way"); Shot("d7-holding"); });
        Step(1.2f, "went back", () =>
        {
            Menu.Held = 0;
            Check("going back brings the old file", File.ReadAllBytes(live).AsSpan().SequenceEqual(good), $"{File.ReadAllBytes(live).Length} bytes");
            Check("the running game knows it at once", Saves.Now == fair && !Saves.Hold, $"{Saves.Now}, restart needed {Saves.Hold}, the game asked {Saves.Asked} times where its files are");
            Check("what you had is kept", Saves.Slots.Any(s => s.Kind == "back" && s.Silver == 54321), string.Join(" | ", Saves.Slots.Select(s => $"{s.Kind} {s.Silver}")));
        });
        Until(10f, () => MapController.IsMainMenu() && Stage.HasPerson, "main menu again", () => { });
        Step(1.5f, "picture", () => { Check("menu stays open after going back", Menu.IsOpen, Menu.Said); Check("no error window of the game", !Window(), Window()); Shot("d8-back"); });
        // Forward again to the rich one, and once to the state before the first mod
        Step(0.3f, "forward", () => { bool ok = Saves.GoBack(Saves.Slots.First(s => s.Kind == "back")); Check("the kept state can be loaded too", ok && Saves.Now.StartsWith("54,321") && !Saves.Hold, Saves.Now); Menu.Toggle(); });
        Step(2f, "picture", () => { Check("no error window of the game", !Window(), Window()); Shot("d9-rich"); });
        Step(0.3f, "first", () => { bool ok = Saves.GoBack(Saves.Slots.First(s => s.Kind == "first")); Check("before the first mod can be loaded", ok && !Saves.Hold, Saves.Now); });
        Step(1.5f, "own again", () => { Check("no error window of the game", !Window(), Window()); bool ok = Saves.GoBack(own); Check("and back to the fair one", ok && Saves.Now == fair, Saves.Now); Menu.Toggle(); });
        Step(1.5f, "page", () => Menu.GoTo("Saves", "Progress"));
        Step(0.3f, "reset", () => { Mods.God = true; Move.SpeedValue = 90f; Tap("reset mods"); });
        Step(0.3f, "reset", () => { Check("reset turns mods off", !Mods.God && Move.SpeedValue == 45f, $"god {Mods.God}, speed {Move.SpeedValue}"); Tap("reset visuals"); });
        Step(0.3f, "reset", () => Check("reset takes visuals off", Looks.Groups.All(g => Looks.On(g) == null), Looks.Worn));
    }

    /// <summary>Every name and text has to fit its place, and every icon has to exist.</summary>
    static void Names()
    {
        var icons = Modules.All.Where(m => m.Icon != null && !Art.Spot.ContainsKey(m.Icon)).Select(m => m.Name + "=" + m.Icon).ToList();
        Check("every icon is there", icons.Count == 0, string.Join(", ", icons));
        Check("everything has a name and says what you get", Modules.All.All(m => !string.IsNullOrWhiteSpace(m.Name) && !string.IsNullOrWhiteSpace(m.Gets)), Modules.All.Count);
        var twice = Modules.All.Where(m => m.Page != "Items").GroupBy(m => (m.Page, m.Section, m.Name)).Where(g => g.Count() > 1).Select(g => g.Key.Name).ToList();
        Check("nothing is listed twice", twice.Count == 0, string.Join(", ", twice));
        var signs = Modules.All.Where(m => !Letters.Knows(m.Name) || !Letters.Knows(m.Gets)).Select(m => m.Name).ToList();
        Check("the font has every letter", signs.Count == 0, string.Join(", ", signs));
        var wide = new List<string>();
        foreach (var m in Modules.All)
        {
            bool row = m.Row || m.Page == "Mods" || m.Page == "Saves" || m.Section == "Screen"; float room = m.Slider != null ? 358f : 636f;
            if (row ? Letters.Width(Face.Name, m.Name) > room : !Menu.CardFits(m.Name)) wide.Add($"{m.Name} (name)");
            if (row && Letters.Width(Face.Info, m.Gets) > room) wide.Add($"{m.Name} (text {Letters.Width(Face.Info, m.Gets):0} of {room:0})");
            if (m.Page != "Items" && Letters.Wrap(Face.Lead, m.Line, 700f, 3).Length > 2) wide.Add($"{m.Name} (line)");
        }
        Check("every text fits", wide.Count == 0, string.Join(", ", wide));
        var demos = Modules.All.Where(m => m.Demo != null && m.Demo.Contains(':') && Looks.All.All(l => l.Name != m.Demo.Substring(m.Demo.IndexOf(':') + 1))).Select(m => m.Name + "=" + m.Demo).ToList();
        Check("every demo exists", demos.Count == 0, string.Join(", ", demos));
        Log($"  {Modules.Count} things in the menu: {string.Join(", ", Modules.Pages.Select(p => $"{p} {Modules.All.Count(m => m.Page == p)}"))}; {Looks.All.Count} looks");
    }

    // ---------- Real keys and clicks, sent by the script that started the game ----------

    static string At(string spot) { var p = Menu.Spots[spot]; return $"{p.x:0} {p.y:0}"; }

    void PlanKeys()
    {
        float before = 0f;
        Until(30f, () => Art.Ready && Ui.Built && Stage.HasPerson, "ready", () => { });
        Step(1f, "first press", () => Log("DO KEY"));
        Until(3f, () => Menu.IsOpen, "pressed", () => { if (!Menu.IsOpen) Log("  the first press did not arrive, once more"); });
        Step(0.1f, "again", () => { if (!Menu.IsOpen) Log("DO KEY"); var m = Modules.All.First(q => q.Name == "Bhop"); Modules.Like(m); bool there = Modules.In("Home", "Favorites").Contains(m); Modules.Like(m); Check("favorites come and go", there && !Modules.In("Home", "Favorites").Contains(m), there); });
        Until(4f, () => Menu.IsOpen, "opened", () => Check("real Right Shift opens the menu", Menu.IsOpen, $"open {Menu.IsOpen}, in front {Application.isFocused}"));
        Step(0.8f, "page", () => Log("DO CLICK " + At("page Mods")));
        Step(0.5f, "tab", () => Log("DO CLICK " + At("tab Movement")));
        Until(3f, () => Menu.Shown.StartsWith("Bhop"), "tab clicked", () => Check("click on a tab", Menu.Shown.StartsWith("Bhop"), Menu.Shown));
        Step(0.5f, "switch", () => Log("DO CLICK " + At("Mods Bhop")));
        Until(3f, () => Move.Bhop, "switched", () => { Check("click on a switch", Move.Bhop, Move.Bhop); before = Move.SpeedValue; });
        Step(0.4f, "slider", () => { var p = Menu.Spots["slider Speed Mode"]; Log($"DO DRAG {p.x - 100f * Ui.S:0} {p.y:0} {p.x:0} {p.y:0}"); });
        Until(3f, () => Move.SpeedValue > before + 20f, "slider dragged", () => Check("drag a slider", Move.SpeedValue > before + 20f && !Move.SpeedMode, $"{before} -> {Move.SpeedValue}, switched on by accident {Move.SpeedMode}"));
        Step(0.3f, "wheel", () => Log("DO WHEEL " + At("Mods Speed Mode") + " -3"));
        Until(3f, () => Menu.Scrolled > 50f, "scrolled", () => Check("the wheel scrolls", Menu.Scrolled > 50f, Menu.Scrolled));
        Step(0.4f, "wheel back", () => Log("DO WHEEL " + At("tab Movement") + " 9"));
        Until(3f, () => Menu.Scrolled < 1f, "scrolled back", () => { });
        Step(0.5f, "middle click", () => Log("DO MIDDLE " + At("Mods Speed Mode")));
        Step(0.7f, "key", () => Log("DO PRESS 75"));
        Until(3f, () => Modules.Find("Speed Mode").Key.Value == KeyCode.K, "bound", () => Check("middle click gives it a key", Modules.Find("Speed Mode").Key.Value == KeyCode.K, Modules.Find("Speed Mode").Key.Value));
        Step(0.3f, "type", () => Log("DO TYPE fly"));
        Until(3f, () => Menu.Typed == "fly", "typed", () => { Check("typing searches", Menu.Typed == "fly" && Menu.Shown.Contains("Fly"), $"'{Menu.Typed}' finds {Menu.Shown}"); });
        Step(0.4f, "picture", () => Shot("k1-search"));
        Step(0.4f, "escape", () => Log("DO PRESS 27"));
        Until(3f, () => !Menu.IsOpen, "closed", () => Check("real Escape closes the menu", !Menu.IsOpen, Menu.IsOpen));
        Step(0.6f, "use the key", () => Log("DO PRESS 75"));
        Until(3f, () => Move.SpeedMode, "used", () => Check("the key switches it", Move.SpeedMode, Move.SpeedMode));
        Step(0.3f, "picture", () => Shot("k2-notice"));
        Step(0.3f, "ask", () => Log("DO KEY"));
        Until(4f, () => Menu.IsOpen, "opened", () => { });
        Step(0.6f, "ask", () => Log("DO KEY"));
        Until(4f, () => !Menu.IsOpen, "closed", () => Check("real Right Shift closes the menu", !Menu.IsOpen, Menu.IsOpen));
        Step(0.5f, "done", () => { });
    }

    // ---------- Every character of the game with a crown and wings ----------

    void PlanFit()
    {
        const int layer = 31;
        var all = new List<(Wearer w, Transform t, Fit fit, V3 at)>(); Camera eye = null; float around = 0f;
        Until(30f, () => Art.Ready && Ui.Built && Art.EnsureToon(), "ready", () =>
        {
            var go = new GameObject("test eye"); foreach (var cv in UnityEngine.Object.FindObjectsOfType<Canvas>()) cv.enabled = false; eye = go.AddComponent<Camera>(); eye.cullingMask = 1 << layer; eye.depth = 90; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.16f, 0.2f, 0.27f); eye.orthographic = true; eye.orthographicSize = 5.1f; eye.farClipPlane = 200f;
            eye.transform.position = new Vector3(0, 505, -60);
            var lamp = new GameObject("test lamp").AddComponent<Light>(); lamp.type = LightType.Directional; lamp.cullingMask = 1 << layer; lamp.transform.rotation = Quaternion.Euler(40, 20, 0);
            var dummy = new Field(50, new Sheet("test fx", 60, Art.Fx, layer, 1));
            int i = 0;
            foreach (var c in DataManager.Instance.unsortedCharacterData)
            {
                if (c.prefab == null) continue;
                var fit = Fit.For(c.eCharacter); var body = Copies.Plain(c.prefab, layer);
                float s = 1.8f / fit.Tall; var at = new V3((i % 7 - 3) * 2.45f, 501.2f + (2 - i / 7) * 3.1f - 1.2f, 0);
                body.transform.localScale = new Vector3(s, s, s) * fit.Scale; body.transform.position = at;
                all.Add((new Wearer(dummy, layer), body.transform, fit, at));
                Log($"  {c.eCharacter}: tall {fit.Tall:0.00}, crown x{fit.Head:0.00} at {fit.Top.x:0.00} {fit.Top.y:0.00} {fit.Top.z:0.00}, back {fit.Back.y:0.00} {fit.Back.z:0.00}");
                if (Fit.HeadOf(body.transform) == null || Fit.Find(body.transform, "Torso") == null) { var sm = body.GetComponentInChildren<SkinnedMeshRenderer>(true); Log($"    bones of {c.eCharacter}: {(sm == null ? "no skin" : string.Join(" ", sm.bones.Select(b => b == null ? "-" : b.name)))}"); }
                i++;
            }
            foreach (var c in Models.All)
            {
                float s = 1.72f / c.Height; var at = new V3((i % 7 - 3) * 2.45f, 501.2f + (2 - i / 7) * 3.1f - 1.2f, 0); var p = new Puppet(c, layer); var w = new Wearer(dummy, layer);
                p.Step(at, 200f, s, 0f, true, 0.01f); w.Stand(p, at); w.Step(0.01f, default, g => g is "Crowns" ? Looks.All.Find(l => l.Name == "Royal Crown") : g is "Wings" ? Looks.All.Find(l => l.Name == "Angel Wings") : null); i++;
            }
        });
        void Dress(string crown, string back, float angle) => Step(0.2f, "dress", () =>
        {
            foreach (var (w, t, fit, at) in all) { t.rotation = Quaternion.Euler(0, angle, 0); w.Clear(); w.Stand(t, fit, at); w.Step(0.01f, default, g => g == "Crowns" ? Looks.All.Find(l => l.Name == crown) : g == "Wings" ? Looks.All.Find(l => l.Name == back) : null); }
        });
        Dress("Royal Crown", "Turtle Shell", 200f); Step(0.3f, "picture", () => Shot("f1-front"));
        Dress("Party Hat", "Angel Wings", 30f); Step(0.3f, "picture", () => Shot("f2-back"));
        Dress("Royal Crown", "Turtle Shell", 270f); Step(0.3f, "picture", () => Shot("f3-side"));
        Step(0.4f, "done", () => { });
    }
}
#endif
