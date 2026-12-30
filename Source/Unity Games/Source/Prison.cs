// Apex menus for Unity games - made by Apex Studios
#if PRISON
using System;
using System.Collections.Generic;
using System.Linq;
using Digger.Modules.Core.Sources;
using Digger.Modules.Runtime.Sources;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Obj = UnityEngine.Object;
using Agent = UnityEngine.AI.NavMeshAgent;

namespace ApexUnity
{
    /// <summary>What only Prison Escape Simulator: Dig Out has. Built against the game's own code, so this build is for that game alone.</summary>
    static partial class Prison
    {
        // ---------- What the game keeps ----------
        static PlayerManager PM => PlayerManager.Instance;
        static PlayerObject P { get { var m = PM; return m == null ? null : m.GetPlayerObject(); } }
        static PlayerObject Need() => P ?? throw new InvalidOperationException("no prison is loaded");
        static PrisonBuilding Jail { get { var e = EnvironmentManager.Instance; var w = e == null ? null : e.GetWorldEnvironment(); return w == null ? null : w.GetPrisonBuilding(); } }
        static PrisonBuilding Block() { Need(); return Jail ?? throw new InvalidOperationException("no prison here"); }
        static PlayerInventory Bag => PM.GetPlayerInventory();
        static OreHandler Ores => EntitiesManager.Instance.GetOreHandler();
        static ResourcesSystem Data => ResourcesSystem.Instance;
        static T[] All<T>(bool hidden = false) where T : Component => Obj.FindObjectsOfType<T>(hidden).ToArray();
        static T One<T>() where T : Component { var o = Obj.FindObjectOfType<T>(true); return o != null ? o : throw new InvalidOperationException("not in this prison"); }
        static void Say(string t) => Menu.Say(t, D.Good);
        static IEnumerable<T> Each<T>(Il2CppSystem.Collections.Generic.List<T> l) { if (l != null) for (int i = 0; i < l.Count; i++) yield return l[i]; }

        // ---------- The rows ----------
        static Switch Endless, FreeDig, Safe, Jump, Free, LotsMoney, LotsTools, Drill, Blast, Finds, Vacuum, Blind, NoTimer, NoDirt, NoCameras, Follow, NoSave, StopTime, Rain, ToBag, Loose, SafeCar, ShowItems, ShowChests, ShowDoors, NoClog, NoWait;
        static Slider Walk, JumpHigh, Worth, Pockets, Power, Reach, Ball, Luck, PeopleSize, Clock, Amount, ThingSize, Jackpot;

        public static void Start()
        {
            Own.Tested = true; Own.Me = () => { var p = P; return p == null ? null : p.transform; }; Own.Go = Go; Own.Tick = Tick; Own.Build = Build; Own.Things = List; Own.Spawn = Spawn; Own.Finds = Seen; Own.Kinds = new[] { "Items", "Furniture", "Food", "Tools", "People", "Objects", "Build", "Effects", "Sounds" };
            var h = new Harmony("apexstudios.prison"); void Fix(Type t, string name, string before, string after = null) => Core.Try("patch " + t.Name + "." + name, () => { var m = AccessTools.Method(t, name) ?? throw new MissingMethodException(t.Name, name); h.Patch(m, before == null ? null : new HarmonyMethod(typeof(Prison), before), after == null ? null : new HarmonyMethod(typeof(Prison), after)); });
            foreach (var n in new[] { "CheckForTrigger", "CheckForHole", "CheckForDirt", "CheckForTool", "HandlePlayerBusted" }) Fix(typeof(PolicemanNpc), n, nameof(Sees)); Fix(typeof(PolicewomanNpc), "HandleCheckForRestrictedActivictions", nameof(Sees)); Fix(typeof(OutsideCatchArea), "HandleCatch", nameof(Sees));
            Fix(typeof(PlayerManager), "HandlePlayerGameOver", nameof(Ends)); Fix(typeof(PlayerManager), "CanPlayerBuy", null, nameof(Buys)); Fix(typeof(PlayerManager), "RemovePlayerCurrency", nameof(Pays));
            Fix(typeof(ShovelTool), "GetToolDigPower", null, nameof(Digs)); Fix(typeof(PlayerInventory), "GetInventoryMaxSlots", null, nameof(Holds)); Fix(typeof(CarObject), "TakeDamage", nameof(Hurts)); Fix(typeof(SlotMachineObject), "GetMultiplier", null, nameof(Wins)); Fix(typeof(ToiletObject), "HandleClog", nameof(Clogs));
            // Scores made with a mod menu do not belong next to those of other people
            Fix(typeof(LeaderboardsManager), "UploadScore", nameof(NoScore));
        }
        static bool Sees() => !Blind.On;
        static bool Ends() => !Safe.On;
        static void Buys(ref bool __result) { if (Free.On) __result = true; }
        static bool Pays() => !Free.On;
        static void Digs(ref float __result) => __result *= Power.Value;
        static void Holds(ref int __result) => __result += (int)Pockets.Value;
        static bool Hurts() => !SafeCar.On;
        static void Wins(ref int __result) => __result = Mathf.RoundToInt(__result * Jackpot.Value);
        static bool Clogs() => !NoClog.On;
        static bool NoScore(ref Il2CppSystem.Threading.Tasks.Task __result) { __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask; return false; }

        static void Build()
        {
            Mods.At(Page.Player, "You"); Walk = Mods.V("Walking speed", "How fast you walk", 0.5f, 6, 0.1f, 1, "x"); Endless = Mods.S("Endless energy", "You never get tired"); Jump = Mods.S("Jump with Space", "The game has no jump of its own"); JumpHigh = Mods.V("Jump height", "How strong you jump", 2, 20, 1, 5, ""); Safe = Mods.S("Never caught", "Being caught does not end the day"); Mods.B("Fill energy", "Full right now", () => { var e = Need().GetEnergyHandler(); e.ForceEnergy(e.GetBaseEnergyValue(false)); Say("Energy is full"); });
            Mods.At(Page.Player, "Go to"); void To(string n, string hint, Func<Transform> where) => Mods.B(n, hint, () => { Need(); var t = where(); if (t == null) throw new InvalidOperationException("not in this prison"); Go(t.position + t.forward * 1.2f + Vector3.up * 0.3f); Say(n); });
            Mods.B("My cell", "Where you wake up", () => { Need(); PM.ResetPlayerPosToDefaultPoint(); Say("My cell"); }); Mods.B("The digging spot", "The loose floor in your cell", () => { Go(Tiles() + Vector3.up * 1.1f); Say("The digging spot"); }); To("The guard", "Right in front of the policeman", () => Block().GetPolicemanNpc().transform); To("The seller", "The man in the warehouse", () => Block().GetWarehouseNpc().transform); To("The rich prisoner", "He gives you missions", () => Block().GetRichPrisonerNpc().transform); To("The canteen", "Where dinner is", () => Block().GetPrisonCanteen().GetCookWomanNpc().transform); To("The yard", "Outside, with the bench", () => Block().GetPrisonYard().GetBenchPress().transform); To("The escape car", "In the garage", () => One<CarObject>().transform); To("Next chest", "One that is still closed", () => All<ChestObject>().Where(c => !c.IsDestroyed).Select(c => c.transform).OrderBy(Far).FirstOrDefault());

            Mods.At(Page.Money, "Dollars"); foreach (var n in new[] { 100, 1000, 10000, 100000 }) { int k = n; Mods.B("+" + k.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " dollars", "Into your pocket", () => { Need(); PM.AddPlayerCurrency(PlayerCurrencyType.Premium, k); Say(k + " dollars"); }); }
            Mods.At(Page.Money, "Toilet paper"); foreach (var n in new[] { 10, 100, 1000, 10000 }) { int k = n; Mods.B("+" + k.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " paper", "The money of the prison", () => { Need(); PM.AddPlayerCurrency(PlayerCurrencyType.ToiletPaper, k); Say(k + " toilet paper"); }); }
            Mods.At(Page.Money, "Buying and selling"); Free = Mods.S("Everything is free", "Nothing you buy costs money"); LotsMoney = Mods.S("Never run out", "Fills up when you have little"); Worth = Mods.V("Items are worth", "When you sell them", 1, 100, 1, 1, "x"); Jackpot = Mods.V("Slot machine pays", "When you win", 1, 100, 1, 1, "x");
            Mods.B("Sell all I carry", "Pays the full price", () => { Need(); float sum = 0; int c = 0; foreach (var i in Each(Bag.ItemsInInventory)) { sum += Data.GetItemDataById(i.ItemId).GetOreCost(); c++; } Bag.ClearInventory(); PM.AddPlayerCurrency(PlayerCurrencyType.Premium, sum); Say(c + " items for " + Mathf.RoundToInt(sum)); });
            Mods.At(Page.Money, "Upgrades"); Mods.B("Max every upgrade", "All of them at once", () => { Need(); int c = 0; foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType))) Core.Try("upgrade " + t, () => { var u = PM.GetUpgradeByType(t); if (u == null) return; int top = Top(u); if (u.UpgradeLevel < top) { u.ChangeUpgradeLevel(top, true); c++; } }); Say(c + " upgrades are at the top"); }); Mods.B("Best cell", "All upgrades of your cell", () => { var b = Block(); int c = 0; while (!b.IsMaxCellUpgradeLevel() && c++ < 20) b.HandlePlayerCellUpgrade(); Say("Cell level " + b.GetPlayerCellUpgradeLevel()); });
            foreach (var u in new[] { (UpgradeType.ToolUpgrade, "Better shovel"), (UpgradeType.SlotsUpgrade, "Bigger pockets"), (UpgradeType.EnergyUpgrade, "More energy"), (UpgradeType.MovementRateUpgrade, "Faster legs"), (UpgradeType.PricesUpgrade, "Better prices"), (UpgradeType.CarpetUpgrade, "Better carpet"), (UpgradeType.ToiletUpgrade, "Better toilet"), (UpgradeType.PullUpDigPowerUpgrade, "Stronger arms"), (UpgradeType.ArmWrestlingRespect, "More respect"), (UpgradeType.BasketballAgility, "More agility") }) { var kind = u.Item1; var name = u.Item2; Mods.B(name, "One level up, then back to the start", () => { Need(); var g = PM.GetUpgradeByType(kind) ?? throw new InvalidOperationException("not in this prison"); if (Top(g) <= 0) throw new InvalidOperationException("not in this prison"); int next = g.UpgradeLevel >= Top(g) ? 0 : g.UpgradeLevel + 1; g.ChangeUpgradeLevel(next, true); Say(name + ": level " + next + " of " + Top(g)); }); }
            Mods.At(Page.Money, "Pockets and tools"); Pockets = Mods.V("More pockets", "Extra places for items", 0, 200, 5, 0, ""); LotsTools = Mods.S("Endless throwables", "Dynamite, glowsticks, energy drinks"); Mods.B("Give every tool", "Compass, flashlight and magnet", () => { Need(); PM.ActivateCompass(); PM.ActivateFlashlight(); PM.ActivateMagnet(); Say("You have every tool"); }); Mods.B("Fill throwables", "As many as you can carry", () => { Fill(); Say("Filled up"); }); Mods.B("Give both keys", "Warehouse and yard", () => { Need(); foreach (KeyType k in Enum.GetValues(typeof(KeyType))) if (!PM.HasKey(k)) PM.AddPlayerKey(k); Say("You have the keys"); }); Mods.B("Empty my pockets", "Throws all items away", () => { Need(); Bag.ClearInventory(); Say("Pockets are empty"); });

            Mods.At(Page.Digging, "Your shovel"); Power = Mods.V("Dig power", "Bigger holes with each hit", 1, 8, 0.5f, 1, "x"); Reach = Mods.V("Dig reach", "Dig from further away", 1, 10, 0.5f, 1, "x"); FreeDig = Mods.S("Digging costs nothing", "No energy for a hit"); NoWait = Mods.S("Dig faster", "No break between hits"); Luck = Mods.V("Item luck", "How often you find something", 1, 20, 1, 1, "x");
            Mods.At(Page.Digging, "Big holes"); Ball = Mods.V("Hole size", "For everything below", 1, 8, 0.5f, 2, " m"); Drill = Mods.S("Drill", "Hold E to eat through the ground"); Finds = Mods.S("Drill finds items", "Like digging by hand", true); Blast = Mods.S("Go through rocks", "They come back when you load the game", true); Mods.B("Hole where I look", "One big ball of nothing", () => { var h = Hit(60); if (!Hole(h, Ball.Value, ActionType.Dig)) tunnel.Enqueue(h); Say("Hole made"); }); Mods.B("Fill where I look", "Puts the ground back", () => { if (Hole(Hit(60), Ball.Value, ActionType.Add)) Say("Filled"); else Menu.Say("Still digging, try again", D.Gold); }); Mods.B("Tunnel ahead", "20 m straight where you look", () => { Need(); var c = Cam; var f = c.forward; tunnel.Clear(); for (float d = 1; d < 20; d += Mathf.Max(0.5f, Ball.Value * 0.5f)) tunnel.Enqueue(c.position + f * d); Say("Digging a tunnel"); }); Mods.B("Pit under me", "10 m straight down", () => { var p = Need().transform.position; Core.Try("way down", () => Clear(p)); tunnel.Clear(); for (float d = 0; d < 10; d += Mathf.Max(0.5f, Ball.Value * 0.5f)) tunnel.Enqueue(p + Vector3.down * d); Say("Going down"); });
            Mods.At(Page.Digging, "Break and open"); Mods.B("Break all rocks", "The big ones in the way", () => Many(All<RockObject>(), r => r.HandleDestroy(false), "rocks broken")); Mods.B("Break the cell floor", "All tiles in your cell", () => Many(All<CellTile>().Where(t => !t.IsDestroyed), t => t.HandleTileDestroy(false), "tiles broken")); Mods.B("Open all chests", "Under the ground", () => Many(All<ChestObject>().Where(c => !c.IsDestroyed), c => c.HandleChestDestroy(), "chests open")); Mods.B("Open all coffins", "Keys are in some", () => Many(All<CoffinObject>().Where(c => !c.IsDestroyed), c => c.HandleCoffinDestroy(), "coffins open"));
            Mods.At(Page.Digging, "Items around"); Vacuum = Mods.S("Pick up what is near", "Within 5 m, into your pockets"); Mods.B("Bring all items here", "Everything that lies around", () => { var at = Front(1.5f); Many(All<OreEntity>().Where(o => !o.IsDummy()), o => o.transform.position = at + UnityEngine.Random.insideUnitSphere * 0.6f, "items brought"); });

            Mods.At(Page.Guards, "What they do"); Blind = Mods.S("Blind guards", "Holes, dirt and tools are fine"); NoTimer = Mods.S("No checks", "The guard never comes by himself"); NoDirt = Mods.S("No dirt pile", "Always clean in your cell"); Follow = Mods.S("Everybody follows me", "Guards and prisoners walk to you"); PeopleSize = Mods.V("Size of people", "Tiny or huge", 0.2f, 5, 0.1f, 1, "x"); NoCameras = Mods.S("Power stays off", "No lights and cameras in the Soviet prison");
            Mods.At(Page.Guards, "Tell them"); Mods.B("Call the guard", "He comes to your cell", () => { Block().ForceCallGuard(); Say("He is coming"); }); Mods.B("Send the guard away", "Back to his place", () => { Block().GetPolicemanNpc().ResetPoliceman(); Say("He is gone"); }); Mods.B("+ 5 minutes", "Until the next check", () => { var b = Block(); b.UpdateGuardTimeout(b.GetCurrentGuardTimeout() + 300); Say("5 more minutes"); }); Mods.B("Prisoners: to bed", "All of them sleep", () => { Block().SetPrisonersState(PrisonerState.Sleeping); Say("Good night"); }); Mods.B("Prisoners: sell", "They show what they have", () => { Block().SetPrisonersState(PrisonerState.Selling); Say("They sell now"); }); Mods.B("Bring everybody here", "All people around you", () => { var me = Need().transform.position; Many(People(), n => Put(n, me + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * UnityEngine.Random.Range(1.5f, 3.5f)), "people here"); });

            Mods.At(Page.Prison, "Doors"); Mods.B("Open every door", "Cells, yard, warehouse and more", () => { int c = Doors(true); Say(c + " doors open"); }); Mods.B("Close the cells", "Yours and theirs", () => { var b = Block(); b.HandleCellDoors(false); b.GetPlayerCellDoors().HandleDoorsState(false); Say("Closed"); }); Mods.B("Open my cell", "Only yours", () => { Block().GetPlayerCellDoors().HandleDoorsState(true); Say("Your cell is open"); }); Mods.B("Open all vents", "In the Soviet prison", () => Many(All<VentObject>().Where(v => !v.IsOpened()), v => v.HandleVentOpen(false), "vents open")); Mods.B("Cut the fence", "In the Soviet prison", () => Many(All<BrokenFenceObject>().Where(f => !f.IsHoleCutted()), f => f.HandleHoleCut(), "holes cut"));
            Mods.At(Page.Prison, "Day"); StopTime = Mods.S("Stop the clock", "The day stands still"); Clock = Mods.V("Clock", "Set the time here, then press Set the time", 5, 21, 1, 12, " h"); Mods.B("Set the time", "To what the clock says", () => { Need(); GameTimeManager.Instance.ForceTime((int)(Clock.Value * Hour)); Say("It is " + (int)Clock.Value + ":00"); }); Mods.B("Next day", "Skips to the morning", () => { Need(); GameTimeManager.Instance.HandleNextDay(true); Say("Day " + GameTimeManager.Instance.CurrentDayNumber); }); Mods.B("Dinner now", "Everybody goes to eat", () => { Block().ForceDinnerTime(); Say("Dinner"); }); Mods.B("End dinner", "Back to the cells", () => { Block().StartCellTime(); Say("Back to the cells"); });
            Mods.At(Page.Prison, "Help"); NoClog = Mods.S("Toilet never clogs", "Flush all the dirt"); Mods.B("Unclog the toilet", "Right away", () => { var t = Block().GetCurrentToilet(); t.ForceUnclog(); Say("It flushes again"); }); Mods.B("Finish this task", "Jumps to the next one", () => { Need(); var t = TutorialManager.Instance; if (t == null || t.IsTutorialFinished()) { Menu.Say("No task left", D.Gold); return; } t.HandleNextObjective(); Say("Next task"); }); Mods.B("Finish the mission", "Of the rich prisoner", () => { var r = Block().GetRichPrisonerNpc(); if (!r.IsMissionAccepted()) r.HandleMissionAccept(); r.FinishMission(); Say("Mission done"); }); Mods.B("Read the whole journal", "Unlocks all pages", () => { var j = Block().GetJournalObject(); j.ForceUpdateEntries(999); Say("Journal unlocked"); }); SafeCar = Mods.S("Car never breaks", "During the escape");
            Mods.At(Page.Prison, "Saving"); NoSave = Mods.S("Do not save", "Try things out, nothing is kept"); Mods.B("Save now", "Writes your game", () => { Need(); if (NoSave.On) { Menu.Say("Do not save is on", D.Gold); return; } GameSerializationSystem.Instance.SaveData(true); Say("Saved"); });

            Mods.At(Page.Spawn, "How it spawns"); Amount = Mods.V("How many", "With each click", 1, 50, 1, 1, ""); ThingSize = Mods.V("Size", "Of what you spawn", 0.2f, 8, 0.1f, 1, "x"); ToBag = Mods.S("Items into my pockets", "Not on the ground"); Loose = Mods.S("Objects can fall", "Off: they stay in the air"); Rain = Mods.S("Item rain", "Random items from the sky");
            Mods.B("Copy what I look at", "Makes another one", () => { var o = Look(); var c = Copy(o, Front(2)); Say(Clean(o.name) + " copied"); }); Mods.B("Remove what I look at", "Until you load the game again", () => { var o = Look(); var n = Clean(o.name); o.SetActive(false); Say(n + " is gone"); }); Mods.B("Remove the last one", "What you spawned last", () => { Drop(1); }); Mods.B("Remove all I spawned", "Cleans up everything", () => { Drop(int.MaxValue); });
            Mods.At(Page.Finder, "Only here"); ShowItems = Mods.S("Items and prices", "What lies around, with its worth"); ShowChests = Mods.S("Chests and coffins", "The closed ones"); ShowDoors = Mods.S("Keys and doors", "Ways out");
        }
        static int Top(PlayerUpgrade u) { bool any = false; foreach (var x in Each(Data._upgradeDatas)) if (x.GetUpgradeType() == u.UpgradeType) any = true; var d = any ? u.GetUpgradeData() : null; return d == null ? u.UpgradeLevel : d.GetUpgradeLevelDatas().Max(l => l.UpgradeLevel); }
        static void Many<T>(IEnumerable<T> l, Action<T> a, string what) where T : Component { Need(); int c = 0; foreach (var x in l.ToList()) if (Core.Try(what, () => a(x))) c++; Menu.Say(c + " " + what, c > 0 ? D.Good : D.Gold); }
        static void Fill() { var p = Need(); p.GetDynamiteHandler().SetFull(); p.GetGlowstickHandler().SetFull(); p.GetEnergyDrinkHandler().SetFull(); }
        static int Doors(bool open)
        {
            var b = Block(); int c = 0; void T(string n, Action a) { if (Core.Try("door " + n, a)) c++; } T("cells", () => b.HandleCellDoors(open)); T("mine", () => b.GetPlayerCellDoors().HandleDoorsState(open)); foreach (var d in All<PrisonDoors>()) T("prison", () => d.OpenDoors(true));
            foreach (var d in All<YardDoors>().Where(d => !d.AreDoorsOpened)) T("yard", () => d.HandleDoorsOpen()); foreach (var d in All<WarehouseDoors>().Where(d => !d.AreDoorsOpened)) T("warehouse", () => d.HandleDoorsOpen()); foreach (var d in All<CasinoDoors>()) T("casino", () => d.HandleDoorsState(true)); return c;
        }

        // ---------- Places ----------
        /// <summary>The tile in the middle of the loose ones in your cell. One can lie somewhere else. The hole begins below them.</summary>
        static Vector3 Tiles() { var l = Block()._playerCellTiles; var at = new List<Vector3>(); if (l != null) foreach (var t in l) if (t != null) at.Add(t._tileCollider != null && t._tileCollider.enabled ? t._tileCollider.bounds.center : t.transform.position); if (at.Count == 0) throw new InvalidOperationException("not in this prison"); return at.OrderBy(p => at.Sum(q => (q - p).magnitude)).First(); }
        static float fall; static void Rescue(PlayerObject p) { if (p._rigidbody.linearVelocity.y > -25 || Mods.Fly.On) { fall = 0; return; } fall += Time.deltaTime; if (fall < 3) return; fall = 0; p._rigidbody.linearVelocity = Vector3.zero; PM.ResetPlayerPosToDefaultPoint(); Menu.Say("You fell out of the world, back to your cell", D.Gold); }
        static Transform Cam => Need().GetCameraTransform();
        static float Far(Transform t) => (t.position - Need().transform.position).sqrMagnitude;
        static void Go(Vector3 p) { var me = Need(); PM.SetPlayerPositionAndRotation(p, me.transform.rotation); }
        static Vector3 Front(float far) { var c = Cam; var me = P.transform; float d = far; foreach (var h in Physics.RaycastAll(c.position, c.forward, far + 0.5f)) if (!h.collider.isTrigger && !h.collider.transform.IsChildOf(me)) d = Mathf.Min(d, Mathf.Max(0.4f, h.distance - 0.4f)); return c.position + c.forward * d; }
        static bool Ray(float far, out RaycastHit best) { best = default; float d = far; bool any = false; var c = Cam; var me = P.transform; foreach (var h in Physics.RaycastAll(c.position, c.forward, far)) if (h.distance < d && !h.collider.isTrigger && !h.collider.transform.IsChildOf(me)) { d = h.distance; best = h; any = true; } return any; }
        static Vector3 Hit(float far) => Ray(far, out var h) ? h.point : throw new InvalidOperationException("nothing there");
        /// <summary>The whole thing you look at, not one plank of it. Never the prison itself.</summary>
        static GameObject Look()
        {
            if (!Ray(40, out var h)) throw new InvalidOperationException("nothing there"); var t = h.collider.transform; var i = t.GetComponentInParent<BaseInteractableObject>(); if (i != null) return i.gameObject; var r = t.GetComponentInParent<Rigidbody>(); if (r != null) return r.gameObject;
            if (t.GetComponent<Terrain>() != null || t.GetComponentInParent<DiggerSystem>() != null || h.collider.bounds.size.magnitude > 14) throw new InvalidOperationException("too big"); return t.gameObject;
        }

        // ---------- Digging ----------
        static readonly Queue<Vector3> tunnel = new Queue<Vector3>(); static float digAt, luckAt;
        static bool Hole(Vector3 at, float size, ActionType what) { var m = DiggerMasterRuntime.Instance; if (m == null) throw new InvalidOperationException("no ground to dig here"); if (m.IsRunningAsync) return false; return m.ModifyAsyncBuffured(at, BrushType.Sphere, what, P.GetDigHandler()._textureIndex, 100f, size, 0f, false, false, null); }

        /// <summary>The carpet and the tiles in your cell would hold you up, even over a hole.</summary>
        static void Clear(Vector3 at) { foreach (var t in All<CellTile>()) if (!t.IsDestroyed && (t.transform.position - at).magnitude < Ball.Value + 1.5f) t.HandleTileDestroy(false); foreach (var c in All<CarpetObject>()) if (!c.IsOpened && (c.transform.position - at).magnitude < Ball.Value + 2.5f) c.HandleCarpet(true); }

        // ---------- People ----------
        static IEnumerable<NpcBaseObject> People() => All<NpcBaseObject>();
        static void Put(Component n, Vector3 at) { at = Floor(at); var a = n.GetComponent<Agent>(); if (a != null && a.enabled && a.isOnNavMesh) a.Warp(at); else n.transform.position = at; }

        // ---------- Spawning ----------
        class Thing { public string Kind; public Action<Vector3> Do; }
        static readonly Dictionary<string, Thing> things = new Dictionary<string, Thing>(); static List<string> names = new List<string>(); static float listAt; static int listFor;
        static readonly List<Action> undo = new List<Action>(); static readonly List<KeyValuePair<Func<bool>, Action>> waiting = new List<KeyValuePair<Func<bool>, Action>>();
        public static string Kind(string n) => things.TryGetValue(n, out var t) ? t.Kind : "";
        static string Clean(string n) { int i = n.IndexOf('('); if (i > 0) n = n.Substring(0, i); n = System.Text.RegularExpressions.Regex.Replace(n.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " "); n = System.Text.RegularExpressions.Regex.Replace(n, @"^\s*(SM|HP|ui)\s|\b(LOD\s?\d|ue5)\b", "").Trim(); n = System.Text.RegularExpressions.Regex.Replace(n, @"\s+(00\d+|\d\d|[a-f])$|\s{2,}", " ").Trim(); return n.Length == 0 ? "Thing" : char.ToUpperInvariant(n[0]) + n.Substring(1); }
        static void Add(string kind, string name, Action<Vector3> a) { name = Clean(name ?? ""); var n = name; for (int i = 2; things.ContainsKey(n); i++) n = name + " " + i; things[n] = new Thing { Kind = kind, Do = a }; }
        static List<string> List()
        {
            if (P == null) { if (things.Count > 0) { things.Clear(); names = new List<string>(); listFor = 0; } return names; } int me = P.GetInstanceID(); if (listFor == me && Time.unscaledTime < listAt) return names; bool fresh = listFor != me; listFor = me; listAt = Time.unscaledTime + 60; if (!fresh) return names;
            things.Clear(); Core.Try("items", Items); Core.Try("furniture", Furnish); Core.Try("food", Foods); Core.Try("tools", Tools); Core.Try("people", Bodies); Core.Try("objects", Objects); Core.Try("shapes", Shapes); Core.Try("effects", Effects); Core.Try("sounds", Sounds); return names = things.Keys.ToList();
        }
        public static void Spawn(string name)
        {
            Need(); if (!things.TryGetValue(name, out var t)) throw new InvalidOperationException("no " + name); int n = t.Kind == "Effects" || t.Kind == "Sounds" ? 1 : (int)Amount.Value; float far = t.Kind == "Build" ? 3 + ThingSize.Value : 1.6f; for (int i = 0; i < n; i++) t.Do(Front(far) + (n > 1 ? UnityEngine.Random.insideUnitSphere * 0.5f + Vector3.up * i * 0.06f : Vector3.zero)); Say((n > 1 ? n + " x " : "") + name);
        }
        static void Drop(int many) { int c = 0; while (undo.Count > 0 && c < many) { var u = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); Core.Try("remove", u); c++; } Menu.Say(c == 0 ? "Nothing left to remove" : c == 1 ? "Removed" : c + " removed", c == 0 ? D.Gold : D.Good); }
        static void Size(Transform t) { if (ThingSize.Changed) t.localScale *= ThingSize.Value; }
        /// <summary>The game loads its things over a few frames. This runs the rest once it is there.</summary>
        static void Then(Il2CppSystem.Threading.Tasks.Task t, Action a) => waiting.Add(new KeyValuePair<Func<bool>, Action>(() => t.IsCompleted, () => { if (t.IsFaulted) throw new InvalidOperationException("the game could not load it"); a(); }));

        static void Item(int id, Vector3 at) { var t = Ores.SpawnOreEntity(id); Then(t, () => { var o = t.Result; if (o == null) return; o.transform.position = at; Size(o.transform); undo.Add(() => { if (o != null) { Ores.RemoveOre(o); if (o != null) Obj.Destroy(o.gameObject); } }); }); }
        static void Items() { foreach (var d in Each(Data.GetItemDatas()).OrderBy(d => d.GetOreCost())) { int id = d.GetOreId(); Add("Items", d.GetOreName(), at => { if (ToBag.On) { if (!Bag.TryAddOreToInventory(id)) throw new InvalidOperationException("pockets are full"); } else Item(id, at); }); } }
        static void Furnish()
        {
            foreach (var d in Each(Data._furnitureDatas)) { var data = d; Add("Furniture", d.GetFurnitureName(), at => {
                var h = EntitiesManager.Instance.GetFurnitureHandler(); var op = data.GetFurniturePrefabReference().InstantiateAsync(at, Quaternion.Euler(0, Cam.eulerAngles.y + 180, 0), h.GetFurnituresParent());
                waiting.Add(new KeyValuePair<Func<bool>, Action>(() => op.IsDone, () => { var g = op.Result; if (g == null) throw new InvalidOperationException("the game could not load it"); if (Physics.Raycast(at, Vector3.down, out var f, 6)) g.transform.position = f.point; Size(g.transform); var o = g.GetComponent<FurnitureObject>(); if (o != null) h.RegisterFurniture(o); undo.Add(() => { if (g == null) return; if (o != null) h.RemoveFurniture(o); if (g != null) Obj.Destroy(g); }); })); }); }
        }
        static void Foods() { foreach (var d in Each(Data._foodDatas)) { int id = d.GetFoodId(); Add("Food", d.GetFoodName(), at => { var h = EntitiesManager.Instance.GetFoodHandler(); var t = h.CreateFood(id, true); Then(t, () => { var o = t.Result; if (o == null) return; o.transform.position = at; o.SetCanBeGrabbed(true); Size(o.transform); undo.Add(() => { if (o != null) h.DestroyFood(o, 0); }); }); }); } }
        static GameObject Made(GameObject g) { undo.Add(() => { if (g != null) Obj.Destroy(g); }); return g; }
        static void Tools()
        {
            var p = P; Add("Tools", "Lit dynamite", at => { var g = Made(Obj.Instantiate(p.GetDynamiteHandler()._dynamitePrefab.gameObject, at, Quaternion.identity)); Size(g.transform); var r = g.GetComponent<Rigidbody>(); if (r != null) r.AddForce(Cam.forward * 6, ForceMode.VelocityChange); }); Add("Tools", "Glowstick", at => Size(Made(Obj.Instantiate(p.GetGlowstickHandler()._glowstickPrefab.gameObject, at, Quaternion.identity)).transform));
            var m = Obj.FindObjectOfType<EnergyDrinkMachineObject>(true); if (m != null) Add("Tools", "Energy drink can", at => Size(Made(Obj.Instantiate(m._energyDrinkPrefab.gameObject, at, Quaternion.identity)).transform));
            Add("Tools", "10 dynamite", at => p.GetDynamiteHandler().ChangeDynamitesCount(p.GetDynamiteHandler().GetDynamitesCount() + 10)); Add("Tools", "10 glowsticks", at => p.GetGlowstickHandler().ChangeGlowsticksCount(p.GetGlowstickHandler().GetGlowsticksCount() + 10)); Add("Tools", "10 energy drinks", at => p.GetEnergyDrinkHandler().ChangeEnergyDrinksCount(p.GetEnergyDrinkHandler().GetEnergyDrinksCount() + 10));
            Add("Tools", "Compass", at => PM.ActivateCompass()); Add("Tools", "Flashlight", at => PM.ActivateFlashlight()); Add("Tools", "Magnet", at => PM.ActivateMagnet());
        }
        /// <summary>A copy that only looks like the thing. The game's own code is taken out before it wakes up, so nothing of it ends up in your save.</summary>
        static GameObject Copy(GameObject from, Vector3 at, bool person = false)
        {
            var box = new GameObject("Apex box"); box.SetActive(false); var g = Obj.Instantiate(from, box.transform); g.name = Clean(from.name) + " (Apex)"; for (int round = 0; round < 3; round++) foreach (var s in g.GetComponentsInChildren<MonoBehaviour>(true)) { if (s == null) continue; var n = s.GetIl2CppType(); if ((n.Namespace ?? "").StartsWith("TMPro") || (n.Namespace ?? "").StartsWith("UnityEngine")) continue; Obj.DestroyImmediate(s); }
            foreach (var c in g.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false); g.transform.localScale = from.transform.lossyScale; g.transform.position = at; g.transform.rotation = person ? Quaternion.Euler(0, Cam.eulerAngles.y + 180, 0) : from.transform.rotation; Size(g.transform); g.SetActive(true); g.transform.SetParent(null, true); Obj.Destroy(box);
            var agent = g.GetComponent<Agent>(); if (agent != null) { agent.enabled = true; copies.Add(agent); } else if (!person) Heavy(g); return Made(g);
        }
        static void Heavy(GameObject g) { var r = g.GetComponent<Rigidbody>(); if (!Loose.On) { if (r != null) r.isKinematic = true; return; } foreach (var m in g.GetComponentsInChildren<MeshCollider>()) m.convex = true; if (r == null) r = g.AddComponent<Rigidbody>(); r.isKinematic = false; r.useGravity = true; }
        static readonly List<Agent> copies = new List<Agent>();
        /// <summary>The ground below, not the head of somebody who stands there.</summary>
        static Vector3 Floor(Vector3 at) { float d = 8; var me = P.transform; foreach (var h in Physics.RaycastAll(at + Vector3.up * 0.3f, Vector3.down, 8)) if (!h.collider.isTrigger && h.distance < d && !h.collider.transform.IsChildOf(me) && h.collider.GetComponentInParent<Agent>() == null && h.collider.GetComponentInParent<NpcBaseObject>() == null && !h.collider.transform.root.name.EndsWith("(Apex)")) d = h.distance; return d < 8 ? at + Vector3.up * (0.3f - d) : at; }
        static void Bodies()
        {
            var seen = new HashSet<string>(); foreach (var n in All<NpcBaseObject>(true)) { var g = n.gameObject; var name = n.GetIl2CppType().Name.Replace("Npc", ""); name = name == "Policeman" ? "Guard" : name == "Policewoman" ? "Guard woman" : name == "CookWoman" ? "Cook" : name == "Warehouse" ? "Seller" : name == "RichPrisoner" ? "Rich prisoner" : "Prisoner"; if (name != "Prisoner" && !seen.Add(name)) continue; if (seen.Count(s => s.StartsWith("Prisoner")) >= 8) continue; if (name == "Prisoner") seen.Add("Prisoner" + seen.Count); Add("People", name, at => { if (g == null) throw new InvalidOperationException("not there any more"); var side = UnityEngine.Random.insideUnitCircle * 0.9f; Copy(g, Floor(at + Flat(Cam.forward) + new Vector3(side.x, 0, side.y)), true); }); }
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }
        static void Objects()
        {
            var seen = new HashSet<string>(); foreach (var b in All<BaseInteractableObject>(true).Where(b => b.TryCast<NpcBaseObject>() == null && b.TryCast<OreEntity>() == null && b.TryCast<FurnitureObject>() == null && b.TryCast<FoodObject>() == null && b.TryCast<GroundObject>() == null && b.TryCast<BaseShopDummyObject>() == null && b.TryCast<PriceLabelObjectBase>() == null)) { var g = b.gameObject; if (g.GetComponentInChildren<Renderer>(true) == null || !seen.Add(b.GetIl2CppType().Name)) continue; Add("Objects", b.GetIl2CppType().Name.Replace("Object", ""), at => { if (g == null) throw new InvalidOperationException("not there any more"); Copy(g, at + Flat(Cam.forward) * 0.8f); }); }
            // Loose props and lamps that have no code of their own
            foreach (var r in All<MeshRenderer>()) { if (seen.Count > 150) break; var g = r.gameObject; var s = r.bounds.size; float big = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); if (big < 0.15f || big > 4 || g.GetComponentInParent<BaseInteractableObject>() != null || g.GetComponentInParent<PlayerObject>() != null || g.GetComponent<Collider>() == null || !seen.Add(Clean(g.name).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' '))) continue; Add("Objects", g.name, at => { if (g == null) throw new InvalidOperationException("not there any more"); Copy(g, at + Flat(Cam.forward) * 0.8f); }); }
        }

        // ---------- Building ----------
        static Material paint; static Material Paint(Color c) { if (paint == null) { var s = Shader.Find("Universal Render Pipeline/Lit"); if (s == null) s = Shader.Find("HDRP/Lit"); if (s != null) paint = new Material(s); else foreach (var r in All<MeshRenderer>()) if (r.sharedMaterial != null) { paint = new Material(r.sharedMaterial); paint.mainTexture = null; break; } } var m = new Material(paint); m.color = c; return m; }
        static GameObject Shape(PrimitiveType t, Vector3 at, Vector3 size, Color c, bool loose = false, float tilt = 0) { var g = Made(GameObject.CreatePrimitive(t)); g.name = "Apex " + t; g.transform.position = at; g.transform.rotation = Quaternion.Euler(tilt, Cam.eulerAngles.y, 0); g.transform.localScale = size * ThingSize.Value; g.GetComponent<Renderer>().sharedMaterial = Paint(c); if (loose) { var r = g.AddComponent<Rigidbody>(); r.mass = 5; } return g; }
        static readonly List<GameObject> springs = new List<GameObject>();
        static void Lamp(Vector3 at, Color c) { var g = Shape(PrimitiveType.Sphere, at, Vector3.one * 0.25f, c); Obj.Destroy(g.GetComponent<Collider>()); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 14 * ThingSize.Value; l.intensity = 1; }
        static void Shapes()
        {
            var ice = D.Hex(0x7FDBFF); Add("Build", "Block", at => Shape(PrimitiveType.Cube, at, Vector3.one, ice)); Add("Build", "Loose block", at => Shape(PrimitiveType.Cube, at, Vector3.one * 0.6f, D.Gold, true)); Add("Build", "Loose ball", at => Shape(PrimitiveType.Sphere, at, Vector3.one * 0.6f, D.Bad, true)); Add("Build", "Wall", at => Shape(PrimitiveType.Cube, Floor(at) + Vector3.up * 1.2f * ThingSize.Value, new Vector3(3, 2.4f, 0.2f), ice)); Add("Build", "Platform", at => Shape(PrimitiveType.Cube, at + Vector3.down, new Vector3(3, 0.2f, 3), ice)); Add("Build", "Ramp", at => Shape(PrimitiveType.Cube, Floor(at) + Vector3.up * 0.9f * ThingSize.Value, new Vector3(2, 0.2f, 5), ice, false, -25)); Add("Build", "Pillar", at => Shape(PrimitiveType.Cylinder, Floor(at) + Vector3.up * 1.5f * ThingSize.Value, new Vector3(0.5f, 1.5f, 0.5f), ice));
            Add("Build", "Stairs", at => { var f = Floor(at); var fw = Flat(Cam.forward); for (int i = 0; i < 12; i++) Shape(PrimitiveType.Cube, f + (fw * i * 0.4f + Vector3.up * (0.12f + i * 0.24f)) * ThingSize.Value, new Vector3(1.6f, 0.24f, 0.45f), ice); }); Add("Build", "Trampoline", at => springs.Add(Shape(PrimitiveType.Cylinder, Floor(at) + Vector3.up * 0.1f, new Vector3(1.8f, 0.1f, 1.8f), D.Good)));
            Add("Build", "White lamp", at => Lamp(at, Color.white)); Add("Build", "Blue lamp", at => Lamp(at, ice)); Add("Build", "Red lamp", at => Lamp(at, D.Bad)); Add("Build", "Green lamp", at => Lamp(at, D.Good)); Add("Build", "Gold lamp", at => Lamp(at, D.Gold));
        }
        const VfxEffectType Missing = VfxEffectType.MoneyBlast;
        static void Effects() { // Not every effect and sound in the game's lists is really there
            foreach (VfxEffectType t in Enum.GetValues(typeof(VfxEffectType))) { var k = t; if (k == Missing) continue; Add("Effects", k.ToString(), at => VfxEffectsManager.Instance.SpawnEffectAtPosition(k, at + Cam.forward, Quaternion.identity)); } Add("Effects", "Firework", at => { for (int i = 0; i < 6; i++) VfxEffectsManager.Instance.SpawnEffectAtPosition(i % 2 == 0 ? VfxEffectType.Confetti : VfxEffectType.Explosion, at + Cam.forward * 2 + UnityEngine.Random.insideUnitSphere * 2, Quaternion.identity); }); }
        static void Sounds() { var have = new HashSet<SoundType>(Each(Data._soundDatas).Select(x => x._soundType)); foreach (SoundType t in Enum.GetValues(typeof(SoundType))) { var k = t; if (!have.Contains(k)) continue; var n = k.ToString(); if (n.Contains("Music")) Add("Sounds", n, at => AudioManager.Instance.PlayMusic(k, false)); else Add("Sounds", n, at => AudioManager.Instance.PlaySound(k, true, false, true)); } }

        // ---------- What stays on ----------
        const float Hour = 3600f; static readonly Dictionary<string, float> normal = new Dictionary<string, float>(); static float slow, near, rainAt, followAt; static bool block, wasInput, stopped, timerOff, digFree, noSave; static readonly Dictionary<int, Vector3> sizes = new Dictionary<int, Vector3>();
        /// <summary>Multiplies a number of the game and remembers what it was.</summary>
        static void Times(string key, float now, float f, Action<float> set) { if (!normal.TryGetValue(key, out var b)) { if (f == 1) return; normal[key] = b = now; } set(b * f); if (f == 1) normal.Remove(key); }
        static void Tick()
        {
            for (int i = waiting.Count - 1; i >= 0; i--) { var w = waiting[i]; bool there; try { there = w.Key(); } catch (Exception) { waiting.RemoveAt(i); continue; } if (there) { waiting.RemoveAt(i); if (!Core.Try("spawn", w.Value)) Menu.Say("The game could not load it", D.Bad); } }
            var s = PlayerInputSystem.Instance; if (s != null && Menu.Open != block) { if (Menu.Open) { wasInput = s._areInputsEnabled; if (wasInput) s.HandleInputs(false); } else if (wasInput) s.HandleInputs(true); block = Menu.Open; }
            var p = P; if (p == null) { undo.Clear(); waiting.Clear(); copies.Clear(); springs.Clear(); tunnel.Clear(); sizes.Clear(); stopped = timerOff = digFree = noSave = false; return; }
            int id = p.GetInstanceID(); Times("walk" + id, p._playerBaseSpeed, Walk.Value, v => p._playerBaseSpeed = v); var dig = p.GetDigHandler(); var en = p.GetEnergyHandler(); Times("reach" + id, dig._digRange, Reach.Value, v => dig._digRange = v); if (NoWait.On && dig._currentDigCheckTimeout > 0) dig._currentDigCheckTimeout = 0;
            if (FreeDig.On != digFree || FreeDig.On && !dig.IsNoEnergyCostEnabled) { digFree = FreeDig.On; dig.HandleNoEnergyCost(digFree); } if (Endless.On) { float full = en.GetBaseEnergyValue(false); if (en.CurrentEnergyValue < full * 0.98f) en.ForceEnergy(full); }
            if (Jump.On && !Mods.Fly.On && !Menu.Open && Keys.Down(Keys.Space) && p._groundChecker.IsGrounded()) { var v = p._rigidbody.linearVelocity; v.y = JumpHigh.Value; p._rigidbody.linearVelocity = v; }
            foreach (var g in springs) if (g != null) { var d = p.transform.position - g.transform.position; if (new Vector2(d.x, d.z).magnitude < 1 * ThingSize.Value && Mathf.Abs(d.y) < 1.4f && p._rigidbody.linearVelocity.y < 1) { var v = p._rigidbody.linearVelocity; v.y = 12; p._rigidbody.linearVelocity = v; } }
            Core.Safe("rescue", () => Rescue(p)); Core.Safe("drill", Dig); var time = GameTimeManager.Instance; if (time != null && (StopTime.On != stopped)) { stopped = StopTime.On; time.HandleTimeBlock(stopped); }
            var save = GameSerializationSystem.Instance; if (save != null && NoSave.On != noSave) { noSave = NoSave.On; save.HandleSavingBlock(noSave); }
            if (Rain.On && Time.unscaledTime > rainAt) { rainAt = Time.unscaledTime + 0.35f; var l = Data.GetItemDatas(); if (All<OreEntity>().Length < 150) Item(l[UnityEngine.Random.Range(0, l.Count)].GetOreId(), p.transform.position + Vector3.up * 2.2f + UnityEngine.Random.insideUnitSphere * 1.5f); }
            if (Vacuum.On && Time.unscaledTime > near) { near = Time.unscaledTime + 0.3f; var at = p.transform.position; foreach (var o in All<OreEntity>()) if (!o.IsDummy() && !o._isPickedUp && (o.transform.position - at).sqrMagnitude < 25) { if (Bag.IsFull()) break; o.Interact(InteractionActionType.Take); } }
            if (Follow.On && Time.unscaledTime > followAt) { followAt = Time.unscaledTime + 0.5f; foreach (var a in All<Agent>()) if (a.enabled && a.isOnNavMesh) { a.isStopped = false; a.stoppingDistance = 1.5f; a.SetDestination(p.transform.position); } }
            if (Time.unscaledTime < slow) return; slow = Time.unscaledTime + 0.5f; Core.Safe("once in a while", Slowly);
        }
        static void Dig()
        {
            if (Time.unscaledTime < digAt || Menu.Open && tunnel.Count == 0) return; var m = DiggerMasterRuntime.Instance; if (m == null || m.IsRunningAsync) return; Vector3 at; if (tunnel.Count > 0) at = tunnel.Peek(); else if (Drill.On && Keys.Held('E')) at = Cam.position + Cam.forward * (Ball.Value * 0.6f + 0.4f); else return;
            digAt = Time.unscaledTime + 0.05f; if (!Hole(at, Ball.Value, ActionType.Dig)) return; if (tunnel.Count > 0) tunnel.Dequeue(); if (Blast.On) Core.Safe("rocks", () => { foreach (var c in Physics.OverlapSphere(at, Ball.Value)) if (c != null && c.name.IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0) { var r = c.GetComponentInParent<RockObject>(); if (r != null) r.HandleDestroy(false); else c.gameObject.SetActive(false); } }); if (Finds.On && Time.unscaledTime > luckAt) { luckAt = Time.unscaledTime + 0.4f; Ores.TrySpawnOre(P.transform, at, true, GameManager.Instance.GetGameData().GetBaseItemSpawnRate()); }
        }
        static void Slowly()
        {
            var p = P; if (LotsTools.On) Fill(); if (LotsMoney.On) foreach (PlayerCurrencyType c in Enum.GetValues(typeof(PlayerCurrencyType))) if (PM.GetPlayerCurrencyValue(c) < 5000) PM.AddPlayerCurrency(c, 9999);
            if (Worth.Changed || normal.Keys.Any(k => k.StartsWith("worth"))) foreach (var d in Each(Data.GetItemDatas())) Times("worth" + d.GetInstanceID(), d._oreCost, Worth.Value, v => d._oreCost = v); var data = GameManager.Instance.GetGameData(); Times("luck" + data.GetInstanceID(), data._baseItemSpawnRate, Luck.Value, v => data._baseItemSpawnRate = v);
            var j = Jail; if (j != null) { if (NoTimer.On != timerOff || NoTimer.On && !j.IsGuardTimerDisabled) { timerOff = NoTimer.On; j.HandleGuardTimer(timerOff); } if (NoDirt.On) { var d = j.GetDirtMoundObject(); if (d != null && d.CurrentDirtMoundLevel > 0) d.UpdateDirtMoundLevel(0); } }
            if (NoCameras.On) { var e = SovietPrisonManager.Instance; var h = e == null ? null : e.GetElectricityHandler(); if (h != null && h.IsElectricityEnabled()) h.HandleElectricity(false); }
            if (PeopleSize.Changed || sizes.Count > 0) { foreach (var n in People()) { int i = n.GetInstanceID(); if (!sizes.TryGetValue(i, out var b)) sizes[i] = b = n.transform.localScale; n.transform.localScale = b * PeopleSize.Value; } if (!PeopleSize.Changed) sizes.Clear(); }
        }

        // ---------- Finder ----------
        static IEnumerable<Find> Seen()
        {
            if (P == null) yield break; if (ShowItems.On) foreach (var o in All<OreEntity>()) { if (o.IsDummy() || o._isPickedUp) continue; var d = o.GetOreData(); if (d != null) yield return new Find { At = o.transform, Name = Clean(d.GetOreName()) + "  " + Mathf.RoundToInt(d.GetOreCost()), Color = D.Good }; }
            if (ShowChests.On) { foreach (var c in All<ChestObject>()) if (!c.IsDestroyed) yield return new Find { At = c.transform, Name = "Chest", Color = D.Gold }; foreach (var c in All<CoffinObject>()) if (!c.IsDestroyed) yield return new Find { At = c.transform, Name = "Coffin", Color = D.Gold }; }
            if (ShowDoors.On) { foreach (var k in All<KeyObject>()) yield return new Find { At = k.transform, Name = k._keyType == KeyType.YardKey ? "Yard key" : "Warehouse key", Color = D.Accent }; foreach (var v in All<VentObject>()) yield return new Find { At = v.transform, Name = "Vent", Color = D.Accent }; foreach (var v in All<BrokenFenceObject>()) yield return new Find { At = v.transform, Name = "Fence", Color = D.Accent }; foreach (var v in All<YardDoors>()) yield return new Find { At = v.transform, Name = "Yard door", Color = D.Accent }; foreach (var v in All<WarehouseDoors>()) yield return new Find { At = v.transform, Name = "Warehouse door", Color = D.Accent }; foreach (var v in All<CarObject>()) yield return new Find { At = v.transform, Name = "Escape car", Color = D.Accent }; }
        }
    }
}
#endif
