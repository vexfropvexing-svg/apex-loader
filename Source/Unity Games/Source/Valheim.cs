// Apex menus for Unity games - made by Apex Studios
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ApexUnity
{
    /// <summary>What only Valheim has. Its code is reached by name, so a change in the game takes away one row and not the whole menu. Works in your own world only: alone or as the host.</summary>
    static class Valheim
    {
        public static bool Is; static Type player, character, znet, scene, env, map, drop; public static readonly List<string> Things = new List<string>();
        static Switch God, Hidden, Stamina, Eitr, Fed, Light, Build_, Strong; static Slider Time_, Amount, Stars; static float next, thingsAt; static bool god, ghost, free, held, clock; static float carry = -1;

        public static void Find()
        {
            player = AccessTools.TypeByName("Player"); znet = AccessTools.TypeByName("ZNet"); scene = AccessTools.TypeByName("ZNetScene"); Is = player != null && znet != null && scene != null; if (!Is) return;
            character = AccessTools.TypeByName("Character"); env = AccessTools.TypeByName("EnvMan"); map = AccessTools.TypeByName("Minimap"); drop = AccessTools.TypeByName("ItemDrop");
            Core.Try("menu keys", () => { var h = new Harmony("apexstudios.valheim"); var no = new HarmonyMethod(AccessTools.Method(typeof(Valheim), "NoKeys")); var take = AccessTools.Method(player, "TakeInput"); if (take != null) h.Patch(take, null, no); var mouse = AccessTools.Method(AccessTools.TypeByName("GameCamera"), "UpdateMouseCapture"); if (mouse != null) h.Patch(mouse, new HarmonyMethod(AccessTools.Method(typeof(Valheim), "OwnMouse"))); });
        }
        static void NoKeys(ref bool __result) { if (Menu.Open) __result = false; }
        static bool OwnMouse() => !Menu.Open;

        static object Local => player == null ? null : AccessTools.Field(player, "m_localPlayer")?.GetValue(null);
        static object One(Type t) { if (t == null) return null; var p = AccessTools.Property(t, "instance"); if (p != null) return p.GetValue(null, null); return (AccessTools.Field(t, "instance") ?? AccessTools.Field(t, "m_instance"))?.GetValue(null); }
        static bool There(object o) => o is UnityEngine.Object u && u != null;
        public static bool Mine { get { var z = One(znet); return There(z) && There(Local) && (bool)AccessTools.Method(znet, "IsServer").Invoke(z, null); } }
        public static Transform Me() => Mine ? ((Component)Local).transform : null;
        static object Need() { if (!There(Local)) throw new InvalidOperationException("no world is loaded"); if (!Mine) throw new InvalidOperationException("only the host can use this"); return Local; }
        /// <summary>Calls a function of the game by its name. Left out values get their normal ones.</summary>
        static object Call(object on, string name, params object[] a)
        {
            var kind = on.GetType(); System.Reflection.MethodInfo best = null; for (var t = kind; t != null && best == null; t = t.BaseType) best = AccessTools.GetDeclaredMethods(t).Where(m => m.Name == name && m.GetParameters().Length >= a.Length && !m.IsGenericMethod).OrderBy(m => m.GetParameters().Length).FirstOrDefault(m => m.GetParameters().Take(a.Length).Select((p, i) => a[i] == null || p.ParameterType.IsInstanceOfType(a[i])).All(x => x) && m.GetParameters().Skip(a.Length).All(p => p.IsOptional));
            if (best == null) throw new MissingMethodException(kind.Name, name); return best.Invoke(best.IsStatic ? null : on, a.Concat(best.GetParameters().Skip(a.Length).Select(p => p.DefaultValue)).ToArray());
        }
        static Traverse F(object on, string field) { var t = Traverse.Create(on).Field(field); if (!t.FieldExists()) throw new MissingFieldException(on.GetType().Name, field); return t; }
        static void Say(string t) => Menu.Say(t, D.Good);

        public static void Build()
        {
            Mods.At(Page.Valheim, "Stay alive"); God = Mods.S("God mode", "Nothing can hurt you"); Hidden = Mods.S("Enemies ignore you", "They do not see you"); Stamina = Mods.S("Endless stamina", "Run and swing forever"); Eitr = Mods.S("Endless eitr", "Magic never runs out"); Fed = Mods.S("Food never ends", "What you ate stays"); Mods.B("Heal", "Full health", () => { var p = Need(); Call(p, "Heal", (float)Call(p, "GetMaxHealth")); Say("Healed"); });
            Mods.At(Page.Valheim, "Build and carry"); Build_ = Mods.S("Free building", "No materials needed"); Strong = Mods.S("Carry everything", "No weight limit"); Light = Mods.S("Tools never break", "Repairs what you carry"); Mods.B("Repair everything", "All you carry", () => { Need(); Repair(); Say("Repaired"); });
            Mods.At(Page.Valheim, "Skills and secrets");
            Mods.B("All skills to 100", "Every skill there is", () => { var s = Call(Need(), "GetSkills"); foreach (var k in (IEnumerable)F(s, "m_skills").GetValue()) Call(s, "CheatRaiseSkill", F(k, "m_skill").GetValue().ToString(), 100f, false); Say("Skills raised"); });
            Mods.B("Show the whole map", "Takes the fog off the map", () => { Need(); Call(One(map), "ExploreAll"); Say("Map uncovered"); }); Mods.B("Learn all recipes", "Also what you have not found", Learn);
            Mods.At(Page.Valheim, "Creatures"); Mods.B("Kill what is near", "Enemies within 40 m", () => Say(Hurt() + " killed")); Mods.B("Tame what is near", "Animals within 30 m", () => { Need(); int n = 0; foreach (var c in Near(30)) { var t = c.GetComponent("Tameable"); if (t != null) { Call(t, "Tame"); n++; } } Say(n + " tamed"); });
            Mods.At(Page.Spawn, "How it spawns"); Amount = Mods.V("How many", "With each click", 1, 50, 1, 1, ""); Stars = Mods.V("Stars", "For creatures", 0, 2, 1, 0, "");
            Mods.At(Page.World, "Time of day"); Time_ = Mods.V("Clock", "0 leaves the clock alone, 12 is noon", 0, 24, 1, 0, " h"); foreach (var w in new[] { "Clear", "Rain", "ThunderStorm", "Snow", "Misty" }) { var name = w; Mods.B("Weather: " + (w == "ThunderStorm" ? "Storm" : w), "Stays until you change it", () => { Need(); F(One(env), "m_debugEnv").SetValue(name); Say("The weather changes soon"); }); }
            Mods.B("Weather: normal", "The game decides again", () => { Need(); F(One(env), "m_debugEnv").SetValue(""); });
        }

        static void Learn()
        {
            var p = Need(); var db = One(AccessTools.TypeByName("ObjectDB")); int n = 0; var known = F(p, "m_knownRecipes").GetValue(); var add = AccessTools.Method(known.GetType(), "Add");
            foreach (var r in (IEnumerable)F(db, "m_recipes").GetValue()) { var item = Traverse.Create(r).Field("m_item").GetValue(); if (!There(item) || !Traverse.Create(r).Field("m_enabled").GetValue<bool>()) continue; var name = Traverse.Create(item).Field("m_itemData").Field("m_shared").Field("m_name").GetValue<string>(); if (name != null) { add.Invoke(known, new object[] { name }); n++; } }
            Core.Try("building pieces", () => Call(p, "UpdateAvailablePiecesList")); Say(n + " recipes learned");
        }
        static void Repair() { foreach (var i in (IEnumerable)Call(Call(Need(), "GetInventory"), "GetAllItems")) F(i, "m_durability").SetValue((float)Call(i, "GetMaxDurability")); }
        static IEnumerable<Component> All() { if (character == null) yield break; var l = AccessTools.Method(character, "GetAllCharacters")?.Invoke(null, null) as IEnumerable; if (l == null) yield break; foreach (var c in l) if (There(c) && !player.IsInstanceOfType(c)) yield return (Component)c; }
        static List<Component> Near(float far) { var me = Me(); return All().Where(c => (c.transform.position - me.position).sqrMagnitude < far * far).ToList(); }
        public static List<Transform> Others() => Mine ? All().Select(c => c.transform).ToList() : new List<Transform>();
        static int Hurt()
        {
            Need(); int n = 0; var kind = AccessTools.TypeByName("HitData"); foreach (var c in Near(40)) { if ((bool)Call(c, "IsTamed")) continue; var hit = Activator.CreateInstance(kind); var d = F(hit, "m_damage"); var v = d.GetValue(); AccessTools.Field(v.GetType(), "m_damage").SetValue(v, 1e6f); d.SetValue(v); F(hit, "m_point").SetValue(c.transform.position); Call(c, "Damage", hit); n++; }
            return n;
        }
        public static void Go(Vector3 p) { var me = Need(); Call(me, "TeleportTo", p, ((Component)me).transform.rotation, false); }

        public static void Spawn(string name)
        {
            var me = (Component)Need(); var z = One(scene); var prefab = (GameObject)Call(z, "GetPrefab", name); if (prefab == null) throw new InvalidOperationException("no " + name); bool live = prefab.GetComponent("Character") != null; int n = (int)Amount.Value; var at = me.transform.position + me.transform.forward * (live ? 4 : 2) + Vector3.up;
            if (live) for (int i = 0; i < n; i++) { var c = UnityEngine.Object.Instantiate(prefab, at + UnityEngine.Random.insideUnitSphere * 1.5f, Quaternion.identity).GetComponent("Character"); if (Stars.Value > 0) Call(c, "SetLevel", (int)Stars.Value + 1); }
            else
            {
                var item = prefab.GetComponent("ItemDrop"); int max = item == null ? 1 : Traverse.Create(item).Field("m_itemData").Field("m_shared").Field("m_maxStackSize").GetValue<int>(); for (int left = n; left > 0;) { int k = Mathf.Clamp(left, 1, Mathf.Max(1, max)); left -= k; var o = UnityEngine.Object.Instantiate(prefab, at + UnityEngine.Random.insideUnitSphere * 0.5f, Quaternion.identity); var d = o.GetComponent("ItemDrop"); if (d != null) { if (AccessTools.Method(d.GetType(), "SetStack") != null) Call(d, "SetStack", k); else Traverse.Create(d).Field("m_itemData").Field("m_stack").SetValue(k); } }
            }
            Say((n > 1 ? n + " x " : "") + name);
        }

        static void Set(string what, Action a) { Core.Try(what, a); }
        public static void Tick()
        {
            if (!Mine) { god = ghost = free = held = clock = false; carry = -1; return; } var p = Local;
            if (Things.Count == 0 && Time.unscaledTime > thingsAt) { thingsAt = Time.unscaledTime + 3; Set("list of things", () => { foreach (var o in ((IEnumerable)F(One(scene), "m_prefabs").GetValue()).Cast<GameObject>()) if (o != null && (o.GetComponent("ItemDrop") != null || o.GetComponent("Character") != null) && o.GetComponent("Player") == null) Things.Add(o.name); Things.Sort(StringComparer.OrdinalIgnoreCase); }); }
            if (God.On != god) { god = God.On; Set("god mode", () => Call(p, "SetGodMode", god)); } if (Hidden.On != ghost) { ghost = Hidden.On; Set("hidden", () => Call(p, "SetGhostMode", ghost)); } if (Build_.On != free) { free = Build_.On; Set("free building", () => { F(p, "m_noPlacementCost").SetValue(free); Call(p, "UpdateAvailablePiecesList"); }); }
            if (Stamina.On) Set("stamina", () => F(p, "m_stamina").SetValue((float)Call(p, "GetMaxStamina"))); if (Eitr.On) Set("eitr", () => F(p, "m_eitr").SetValue((float)Call(p, "GetMaxEitr")));
            if (Strong.On != held) { held = Strong.On; Set("weight", () => { var w = F(p, "m_maxCarryWeight"); if (held) { carry = w.GetValue<float>(); w.SetValue(99999f); } else if (carry > 0) w.SetValue(carry); }); }
            if (Time_.Changed || clock) Set("clock", () => { clock = Time_.Changed; F(One(env), "m_debugTimeOfDay").SetValue(clock); if (clock) F(One(env), "m_debugTime").SetValue(Time_.Value / 24f % 1f); });
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1; if (Light.On) Set("repair", Repair); if (Fed.On) Set("food", () => { foreach (var f in (IEnumerable)Call(p, "GetFoods")) F(f, "m_time").SetValue(F(F(F(f, "m_item").GetValue(), "m_shared").GetValue(), "m_foodBurnTime").GetValue<float>()); });
        }
    }
}
