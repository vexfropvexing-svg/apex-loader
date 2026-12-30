// Apex menus for Unity games - made by Apex Studios
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace ApexUnity
{
    /// <summary>Things that work the same way in most games made with Unity.</summary>
    static class Mods
    {
        public static readonly List<Row> Rows = new List<Row>(); static Page page; static string group;
        static T Add<T>(T r) where T : Row { r.Page = page; r.Group = group; Rows.Add(r); return r; }
        public static void At(Page p, string g) { page = p; group = g; }
        public static Switch S(string n, string h, bool on = false) => Add(new Switch { Name = n, Hint = h, On = on });
        public static Slider V(string n, string h, float min, float max, float step, float normal, string unit) => Add(new Slider { Name = n, Hint = h, Min = min, Max = max, Step = step, Normal = normal, Value = normal, Unit = unit });
        public static Row B(string n, string h, Action a) => Add(new Row { Name = n, Hint = h, Do = a });

        public static Switch Fly, Ghost, Float, Bright, NoFog, Still, People, Things, Lines, Remember; public static Slider FlySpeed, Boost, Speed, Gravity, Fov, Far;
        static Vector3? spot;

        public static void Build()
        {
            At(Page.Player, "Move");
            Fly = S("Fly", "WASD, Space up, Ctrl down, Shift fast"); FlySpeed = V("Fly speed", "How fast you fly", 3, 80, 1, 12, ""); Ghost = S("Fly through walls", "Works while you fly"); Boost = V("Extra speed", "Pushes you while you walk", 0, 30, 1, 0, ""); Float = S("Rise with Space", "Hold Space to go up");
            At(Page.Player, "Places");
            B("Teleport where you look", "To the ground or wall you look at", Aim); B("Remember this spot", "Keeps where you stand", () => { spot = Need().position; Menu.Say("Spot remembered", D.Good); }); B("Back to the spot", "Goes to the remembered place", () => { if (spot is Vector3 p) Go(p); else Menu.Say("No spot remembered yet", D.Gold); });
            Own.Build?.Invoke();
            At(Page.World, "Time and weight");
            Speed = V("Game speed", "Slow motion or fast", 0.1f, 5, 0.1f, 1, "x"); Gravity = V("Gravity", "0.1 is like the moon", 0.1f, 3, 0.1f, 1, "x"); if (!Valheim.Is) Still = S("Freeze everybody", "Characters that walk by themselves stop");
            At(Page.World, "Light and view");
            Bright = S("Bright everywhere", "No dark corners"); NoFog = S("No fog", "See far"); Fov = V("View width", "Of the camera", 0.5f, 1.7f, 0.1f, 1, "x");
            At(Page.Finder, "Show"); People = S("Characters", "Who walks by themselves"); Things = S("Loose things", "What can be moved"); Lines = S("Tracers", "Lines to each of them", true); Far = V("How far", "Things beyond are hidden", 10, 300, 10, 80, " m");
            At(Page.Settings, "Menu"); Remember = S("Remember what was on", "Also after a restart"); B("Turn everything off", "All mods back to normal", () => { foreach (var r in Rows) { if (r is Switch s && s != Remember) s.On = s == Lines; if (r is Slider v) v.Value = v.Normal; } foreach (var v in Values.Found) v.Locked = false; Menu.Say("Everything is off", D.Dim); });
        }

        // ---------- You ----------
        static Transform body; static float looked; static CharacterController cc; static Rigidbody rig; static bool flying, ghost, ccWas, kinWas, gravWas;
        /// <summary>The object that is you: what Valheim says, what is tagged as the player, or what carries the camera.</summary>
        public static Transform Body()
        {
            if (body != null) return body; if (Time.unscaledTime < looked) return null; looked = Time.unscaledTime + 1; flying = ghost = false; cc = null; rig = null; Transform t = Own.Me?.Invoke();
            if (t == null && Own.Me == null) { GameObject g = null; try { g = GameObject.FindGameObjectWithTag("Player"); } catch (Exception) { } if (g != null) t = g.transform; else { var c = Camera.main; if (c != null) { var h = c.GetComponentInParent<CharacterController>(); if (h != null) t = h.transform; else { var r = c.GetComponentInParent<Rigidbody>(); if (r != null) t = r.transform; } } } }
            if (t == null) return null; cc = t.GetComponent<CharacterController>(); if (cc == null) cc = t.GetComponentInChildren<CharacterController>(); if (cc != null) t = cc.transform; rig = t.GetComponent<Rigidbody>(); return body = t;
        }
        static Transform Need() => Body() ?? throw new InvalidOperationException("no player here");
        static void Go(Vector3 p) { var t = Need(); if (Own.Go != null) { Own.Go(p); return; } bool on = cc != null && cc.enabled; if (on) cc.enabled = false; t.position = p; if (rig != null) rig.position = p; if (on) cc.enabled = true; }
        static void Aim()
        {
            var c = Camera.main.transform; var me = Need(); float best = 1000; bool any = false; foreach (var h in Physics.RaycastAll(c.position, c.forward, 1000)) if (h.distance < best && h.distance > 0.3f && !h.collider.isTrigger && !h.collider.transform.IsChildOf(me)) { best = h.distance; any = true; }
            if (any) Go(c.position + c.forward * (best - 0.6f) + Vector3.up * 1.1f); else Menu.Say("Nothing there to stand on", D.Gold);
        }

        static float gravity, timeWas; static bool timed; static readonly Dictionary<Camera, float> views = new Dictionary<Camera, float>(); static bool lit, foggy; static Color ambient; static UnityEngine.Rendering.AmbientMode mode; static float power;
        /// <summary>In Valheim only your own world counts, not the server of somebody else.</summary>
        public static bool Allowed => !Valheim.Is || Valheim.Mine;
        public static void Tick()
        {
            bool ok = Allowed; if (ok && Speed.Changed) { if (!timed) { timed = true; timeWas = Time.timeScale; } if (Time.timeScale > 0) Time.timeScale = Speed.Value; } else if (timed) { timed = false; Time.timeScale = timeWas > 0 ? timeWas : 1; }
            if (ok && Gravity.Changed) { if (gravity == 0) gravity = Physics.gravity.y; Physics.gravity = new Vector3(0, gravity * Gravity.Value, 0); } else if (gravity != 0) { Physics.gravity = new Vector3(0, gravity, 0); gravity = 0; }
            if (Still != null) Core.Safe("freeze", Freeze); Move();
        }
        static void Move()
        {
            bool want = Fly.On; if (!want && !flying && !Float.On && !Boost.Changed) return; var t = Body(); if (t == null) return;
            if (want != flying) { flying = want; if (rig != null) { if (want) { kinWas = rig.isKinematic; gravWas = rig.useGravity; rig.useGravity = false; } else { rig.isKinematic = kinWas; rig.useGravity = gravWas; } } if (!want && ghost) { ghost = false; if (cc != null) cc.enabled = ccWas; Solid(t, true); } }
            var cam = Camera.main; if (cam == null || Menu.Open) return; var f = cam.transform.forward; var r = cam.transform.right; float dt = Time.unscaledDeltaTime; var d = Vector3.zero; if (Keys.Held('W')) d += f; if (Keys.Held('S')) d -= f; if (Keys.Held('D')) d += r; if (Keys.Held('A')) d -= r;
            if (flying)
            {
                if (Ghost.On != ghost) { ghost = Ghost.On; if (cc != null) { if (ghost) { ccWas = cc.enabled; cc.enabled = false; } else cc.enabled = ccWas; } Solid(t, !ghost); }
                if (Keys.Held(Keys.Space)) d += Vector3.up; if (Keys.Held(Keys.Ctrl)) d += Vector3.down; d = d.normalized * FlySpeed.Value * (Keys.Held(Keys.Shift) ? 2.5f : 1) * dt; if (cc != null && cc.enabled) { Steady(d); } else { t.position += d; if (rig != null) { rig.position = t.position; Stop(rig); } }
                return;
            }
            d.y = 0; d = d.normalized * Boost.Value * dt; if (Float.On && Keys.Held(Keys.Space)) d += Vector3.up * 9 * dt; if (d == Vector3.zero) return; if (cc != null && cc.enabled) cc.Move(d); else if (rig != null) { rig.position += d; if (d.y > 0) Stop(rig); } else t.position += d;
        }
        // The game's own falling pulls a little each frame. A place of our own that both agree on holds you still
        static Vector3 hold; static int heldAt; static void Steady(Vector3 d) { var p = cc.transform.position; if (heldAt != Time.frameCount - 1 || (p - hold).sqrMagnitude > 9) hold = p; heldAt = Time.frameCount; cc.Move(hold + d - p); hold = cc.transform.position; }
        static void Stop(Rigidbody r) { if (!r.isKinematic) { r.angularVelocity = Vector3.zero; Slow(r); } }
        // Newer games call it linearVelocity
        static PropertyInfo speed; static void Slow(Rigidbody r) { if (speed == null) speed = typeof(Rigidbody).GetProperty("linearVelocity") ?? typeof(Rigidbody).GetProperty("velocity"); if (speed != null) speed.SetValue(r, Vector3.zero, null); }
        static readonly List<Collider> soft = new List<Collider>();
        static void Solid(Transform t, bool on) { if (on) { foreach (var c in soft) if (c != null) c.enabled = true; soft.Clear(); return; } foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger && c.TryCast2() == null) { c.enabled = false; soft.Add(c); } }
        static CharacterController TryCast2(this Collider c) => cc != null && c.GetInstanceID() == cc.GetInstanceID() ? cc : null;

        public static void Late()
        {
            if (Fov.Changed) { var c = Camera.main; if (c != null) { if (!views.ContainsKey(c)) views[c] = c.fieldOfView; c.fieldOfView = Mathf.Clamp(views[c] * Fov.Value, 10, 160); } } else if (views.Count > 0) { foreach (var v in views) if (v.Key != null) v.Key.fieldOfView = v.Value; views.Clear(); }
            if (Bright.On) { if (!lit) { lit = true; ambient = RenderSettings.ambientLight; mode = RenderSettings.ambientMode; power = RenderSettings.ambientIntensity; } RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.white; RenderSettings.ambientIntensity = 1.6f; } else if (lit) { lit = false; RenderSettings.ambientMode = mode; RenderSettings.ambientLight = ambient; RenderSettings.ambientIntensity = power; }
            if (NoFog.On) { if (!foggy && RenderSettings.fog) foggy = true; RenderSettings.fog = false; } else if (foggy) { foggy = false; RenderSettings.fog = true; }
        }

        // ---------- Others ----------
        static readonly List<UnityEngine.AI.NavMeshAgent> stopped = new List<UnityEngine.AI.NavMeshAgent>(); static float next;
        [MethodImpl(MethodImplOptions.NoInlining)] static void Freeze()
        {
            if (!Still.On) { if (stopped.Count > 0) { foreach (var a in stopped) if (a != null) a.enabled = true; stopped.Clear(); } return; }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1; foreach (var a in UnityEngine.Object.FindObjectsOfType<UnityEngine.AI.NavMeshAgent>()) if (a.enabled) { a.enabled = false; stopped.Add(a); }
        }
    }

    /// <summary>Names and lines over what is around you.</summary>
    static class Finder
    {
        static readonly List<KeyValuePair<Transform, string>> found = new List<KeyValuePair<Transform, string>>(); static readonly List<Color> tint = new List<Color>(); static readonly List<bool> alive = new List<bool>(); static float next;
        static string Clean(string n) { int i = n.IndexOf('('); if (i > 0) n = n.Substring(0, i); return D.Cut(n.Replace('_', ' ').Trim(), 26); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void People() { foreach (var a in UnityEngine.Object.FindObjectsOfType<UnityEngine.AI.NavMeshAgent>()) { found.Add(new KeyValuePair<Transform, string>(a.transform, Clean(a.name))); alive.Add(true); } }
        public static void Draw()
        {
            if (Menu.Open || !Mods.People.On && !Mods.Things.On && Own.Finds == null || !Mods.Allowed) return; var cam = Camera.main; if (cam == null) return; var me = Mods.Body();
            if (Time.unscaledTime > next)
            {
                next = Time.unscaledTime + 0.7f; found.Clear(); alive.Clear(); tint.Clear(); if (Own.Finds != null) foreach (var f in Own.Finds()) { found.Add(new KeyValuePair<Transform, string>(f.At, f.Name)); alive.Add(false); tint.Add(f.Color); } if (Mods.People.On) { if (Valheim.Is) foreach (var c in Valheim.Others()) { found.Add(new KeyValuePair<Transform, string>(c, Clean(c.name))); alive.Add(true); } else Core.Safe("characters", People); }
                if (Mods.Things.On) { var at = cam.transform.position; float far = Mods.Far.Value * Mods.Far.Value; foreach (var r in UnityEngine.Object.FindObjectsOfType<Rigidbody>()) { if (r.isKinematic || (r.transform.position - at).sqrMagnitude > far || me != null && r.transform.IsChildOf(me)) continue; found.Add(new KeyValuePair<Transform, string>(r.transform, Clean(r.name))); alive.Add(false); if (found.Count > 150) break; } }
            }
            for (int i = 0; i < found.Count; i++)
            {
                var t = found[i].Key; if (t == null) continue; float d = (t.position - cam.transform.position).magnitude; if (d > Mods.Far.Value) continue; var p = cam.WorldToScreenPoint(t.position + Vector3.up * (alive[i] ? 1.2f : 0.2f)); if (p.z < 0.3f) continue; float x = p.x / Screen.width * D.W, y = D.H - p.y / Screen.height * D.H; if (x < -50 || x > D.W + 50 || y < -50 || y > D.H + 50) continue; var c = i < tint.Count ? tint[i] : alive[i] ? D.Bad : D.Good; float a = Mathf.Lerp(1, 0.4f, d / Mods.Far.Value);
                if (Mods.Lines.On) D.Ray(D.W / 2, D.H - 40, x, y, c.With(0.4f * a), 1.2f); D.Mid(found[i].Value, x + 1, y - 13, 13.5f, Color.black.With(0.7f * a), true); D.Mid(found[i].Value, x, y - 14, 13.5f, c.With(a), true); D.Mid(Mathf.RoundToInt(d) + " m", x, y + 3, 12, D.White.With(0.8f * a));
            }
        }
    }

    /// <summary>One number in the game's own code.</summary>
    class Number
    {
        public string Name, Where; public object On; public MemberInfo Member; public Type Kind; public bool Locked; double held;
        public bool Whole => Kind == typeof(int) || Kind == typeof(long);
        public double Get() { var v = Member is FieldInfo f ? f.GetValue(On) : ((PropertyInfo)Member).GetValue(On, null); return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        void Write(double v) { if (Kind == typeof(int)) v = Math.Max(int.MinValue, Math.Min(int.MaxValue, v)); object o = Kind == typeof(int) ? (object)(int)v : Kind == typeof(long) ? (long)v : Kind == typeof(float) ? (object)(float)v : v; if (Member is FieldInfo f) f.SetValue(On, o); else ((PropertyInfo)Member).SetValue(On, o, null); }
        public void Set(double v) { if (!Core.Try("set " + Name, () => Write(v))) Menu.Say(Name + " cannot be changed", D.Bad); held = v; }
        public void Hold() { held = Get(); Locked = !Locked; }
        public void Keep() { if (Get() != held) Write(held); }
        public string Text { get { try { return Get().ToString(Whole ? "#,0" : "0.##", CultureInfo.InvariantCulture); } catch (Exception) { return "gone"; } } }
    }

    /// <summary>Looks through the game's own code for numbers with names like money or health. So a game that nobody took apart yet still has something to change.</summary>
    static class Values
    {
        public static List<Number> Found = new List<Number>();
        static readonly string[] words = { "money", "cash", "coin", "gold", "gem", "currency", "balance", "credit", "dollar", "health", "stamina", "energy", "hunger", "thirst", "oxygen", "battery", "fuel", "ammo", "xp", "exp", "experience", "level", "point", "reputation", "rating", "speed", "jump", "strength", "damage", "capacity", "slots", "price", "reward", "suspicion", "alert", "timer", "durability", "scrap", "dirt", "dig", "radius", "range" };
        static readonly string[] first = { "money", "cash", "coin", "currency", "balance", "health", "stamina", "energy", "experience", "xp", "speed" };
        static readonly string[] notOurs = { "UnityEngine", "Unity.", "TMPro", "System", "mscorlib", "Cinemachine", "DG.Tweening", "FMOD", "Steamworks", "ApexUnity", "BepInEx" };
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static float next;
        public static void Tick() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.1f; if (!Mods.Allowed) { if (Found.Count > 0) Found.Clear(); return; } foreach (var v in Found) if (v.Locked) try { v.Keep(); } catch (Exception) { v.Locked = false; } }
        static bool Fits(Type t) => t == typeof(int) || t == typeof(float) || t == typeof(double) || t == typeof(long);
        static bool Ours(Type t) { var n = t.Assembly.GetName().Name + "|" + t.FullName; return !notOurs.Any(x => n.StartsWith(x, StringComparison.Ordinal) || n.Contains("|" + x) || n.Contains("|Il2Cpp" + x)); }

        public static void Look()
        {
            if (!Mods.Allowed) { Found.Clear(); return; }
            var held = Found.Where(v => v.Locked).ToList(); var list = new List<Number>(held); var seen = new HashSet<string>(held.Select(v => v.Where + v.Name)); var count = new Dictionary<Type, int>();
            foreach (var m in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
            {
                object o = m; if (o == null) continue; try { o = Real(m); } catch (Exception) { continue; } if (o == null || !Ours(o.GetType())) continue; count.TryGetValue(o.GetType(), out var n); if (n >= 3) continue; count[o.GetType()] = n + 1;       // many of one kind are things in the world, not you
                for (var t = o.GetType(); t != null && t != typeof(MonoBehaviour) && Ours(t); t = t.BaseType) Members(o, t, m.name, list, seen); if (list.Count > 1500) break;
            }
            Found = list.OrderBy(v => v.Locked ? 0 : first.Any(w => v.Name.ToLowerInvariant().Contains(w)) ? 1 : 2).ThenBy(v => v.Name.Length).ThenBy(v => v.Where).ToList(); if (Menu.Open) Menu.Say(Found.Count + " numbers found", D.Accent);
        }
        static void Members(object o, Type t, string owner, List<Number> list, HashSet<string> seen)
        {
#if IL2CPP
            foreach (var p in t.GetProperties(all)) if (p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0) One(o, p, p.PropertyType, t, owner, list, seen);
#else
            foreach (var f in t.GetFields(all)) if (!f.IsLiteral && !f.IsInitOnly) One(o, f, f.FieldType, t, owner, list, seen);
#endif
        }
        static void One(object o, MemberInfo m, Type kind, Type t, string owner, List<Number> list, HashSet<string> seen)
        {
            if (!Fits(kind)) return; var low = m.Name.ToLowerInvariant(); if (low.Contains("hash") || low.Contains("animation") || low.Contains("layer") || !words.Any(low.Contains)) return; int a = m.Name.IndexOf('<'), b = m.Name.IndexOf('>'); var name = a == 0 && b > 1 ? m.Name.Substring(1, b - 1) : m.Name.TrimStart('_'); if (name.StartsWith("m_")) name = name.Substring(2);
            var where = t.Name + " on " + owner; if (seen.Add(where + name)) list.Add(new Number { Name = name, Where = where, On = o, Member = m, Kind = kind });
        }
#if IL2CPP
        // What the game hands out is only known as "some script". Its real kind has to be looked up by name
        static readonly Dictionary<string, Type> kinds = new Dictionary<string, Type>();
        static object Real(MonoBehaviour m)
        {
            var n = m.GetIl2CppType().FullName; if (!kinds.TryGetValue(n, out var t)) kinds[n] = t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n) ?? a.GetType("Il2Cpp" + n) ?? a.GetType("Il2Cpp." + n)).FirstOrDefault(x => x != null); return t == null ? null : Activator.CreateInstance(t, m.Pointer);
        }
#else
        static object Real(MonoBehaviour m) => m;
#endif
    }
}
