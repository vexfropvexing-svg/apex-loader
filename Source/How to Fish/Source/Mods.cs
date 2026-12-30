// Apex How to Fish - made by Apex Studios
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ApexFish;

// ---------- Kinds of rows ----------
class Row
{
    public string Name, Hint, Group; public Page Page; public Key Key; public bool Star; public Action Do;
    public virtual void Press()
    {
        if (Page != Page.Settings && Page != Page.Visuals && !Game.Ready) { Hud.Say(Game.Playing ? "Only the host can use this" : "Load a world first", D.Gold); return; }
        if (Page != Page.Settings && Page != Page.Visuals) Game.Used = true;
        try { Do?.Invoke(); } catch (Exception e) { Plugin.Log.LogError(Name + ": " + e); Hud.Say(Name + " did not work", D.Bad); }
    }
    public virtual string Keep => ""; public virtual void Load(string v) { }
}
class Switch : Row
{
    public bool On; public override void Press() { On = !On; }
    public override string Keep => On ? "1" : "0"; public override void Load(string v) => On = v == "1";
}
class Slider : Row
{
    public float Min, Max, Step, Normal, Value; public string Unit;
    public bool Changed => Mathf.Abs(Value - Normal) > 0.0001f;
    public string Text => Value.ToString(Step >= 1 ? "0" : Step >= 0.1f ? "0.0" : "0.00", CultureInfo.InvariantCulture) + Unit;
    public override void Press() => Value = Changed ? Normal : Max;
    public override string Keep => Value.ToString(CultureInfo.InvariantCulture); public override void Load(string v) { if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) Value = Mathf.Clamp(f, Min, Max); }
}
class Choice : Row
{
    public Func<IReadOnlyList<string>> List; public int Index;
    public string Text { get { var l = List(); return l.Count == 0 ? "" : l[Mathf.Clamp(Index, 0, l.Count - 1)]; } }
    public void Move(int by) { int n = List().Count; if (n > 0) Index = (Index + by + n) % n; }
    public override void Press() => Move(1);
    public override string Keep => Index.ToString(); public override void Load(string v) { if (int.TryParse(v, out var i) && i >= 0) Index = i; }
}

/// <summary>What the game is doing right now.</summary>
static class Game
{
    public static Player Me => Player.LocalPlayer;
    public static bool Playing => Player.LocalPlayer != null;
    /// <summary>Mods only work in your own world: alone or as the host.</summary>
    public static bool Ready => Playing && Server.Instance != null && Server.Instance.IsServerInitialized;
    public static bool Alone => PlayerManager.Players == null || PlayerManager.Players.Count <= 1;
    /// <summary>A mod that changes the game ran since the start. From then on no Steam achievements are unlocked.</summary>
    public static bool Used;
    /// <summary>Everything lying around, each thing once. The game keeps one entry for every body part, so one fish is in its list several times.</summary>
    public static IEnumerable<Item> Items => ItemManager.Items.Values.Where(i => i != null).Distinct();
    public static IEnumerable<Creature> Living() => Game.Items.Where(i => i != null && i.Creature != null && !i.Creature.IsDead && !i.IsDestroying).Select(i => i.Creature);
    public static Vector3 Here => Me.Transform.position;
    public static Camera Cam => Me.CurCam != null ? Me.CurCam : Camera.main;
    public static void Kill(Creature c, int damage = 999999) => c.LocalHit(c.transform, c.transform.position, Vector3.up, Me, damage, false, Vector3.zero, false, false, false);
    /// <summary>The place you look at: the ground or the water.</summary>
    public static Vector3 Aim(float far = 600f)
    {
        var t = Cam.transform; float d = far;
        foreach (var h in Physics.RaycastAll(t.position, t.forward, far, ~0, QueryTriggerInteraction.Ignore)) if (h.distance < d && h.distance > 0.5f && !h.transform.IsChildOf(Me.transform)) d = h.distance;
        if (t.forward.y < -0.01f) { float w = (WaterManager._waterLevel - t.position.y) / t.forward.y; if (w > 0 && w < d) d = w; }
        return t.position + t.forward * d;
    }
}

static class Mods
{
    public static readonly List<Row> Rows = new();
    static Page page; static string group;

    static Switch S(string n, string h, bool on = false) => Add(new Switch { Name = n, Hint = h, On = on });
    static Slider V(string n, string h, float min, float max, float step, float normal = 1f, string unit = "x") => Add(new Slider { Name = n, Hint = h, Min = min, Max = max, Step = step, Normal = normal, Value = normal, Unit = unit });
    static Row B(string n, string h, Action a) => Add(new Row { Name = n, Hint = h, Do = a });
    static Choice C(string n, string h, params string[] list) => Add(new Choice { Name = n, Hint = h, List = () => list });
    static T Add<T>(T r) where T : Row { r.Page = page; r.Group = group; Rows.Add(r); return r; }
    static void At(Page p, string g) { page = p; group = g; }

    public static Switch God, Fed, Clean, Air, Fly, Ghost, Dry, WaterWalk, Bite, KeepBait, Knock, Magnet, OneHit, Ammo, NoRecoil, Auto, Magic, Boom, Aura, Freeze, BoatFly, BoatUp, Shiny, Dead, Free, Disco, NoHud, Beams, Bursts, Mark, ListOn, Honest, Remember,
        SeeCreatures, SeeBosses, SeeItems, SeeBoat, Lines, Rainbow, AutoFish, FishLines, IslandLines, AimLock, AimShots, AimWalls, AimRing, Trigger;
    public static Slider Speed, Jump, FlySpeed, Lucky, Reel, Cast, Pull, Weight, Price, Damage, Fire, Spread, Pellets, AuraFar, BoatSpeed, Count, Gravity, Time_, Fog, Fov, Colour, Bloom, See, Hue, Throw, Many, AimCircle, AimSpeed;
    public static Choice After, Catch, Weather, Trail, Ring, Filter, Sky, Cross, Difficulty_, AimWhen, AimAt, TriggerAt;
    public static Row MenuKeyRow, TeleportRow;
    static Vector3? spot;

    public static void Build()
    {
        At(Page.Player, "Stay alive");
        God = S("God mode", "Nothing can hurt you"); Fed = S("Never hungry", "Your food stays full"); Clean = S("No poison or fire", "Both go away at once"); Dry = S("No drowning", "Swim as long as you like");
        B("Heal", "Full health and full food", () => { Game.Me.Vitals.Heal(100); Game.Me.Vitals.RestoreFullness(100); });
        At(Page.Player, "Move");
        Speed = V("Walk speed", "Walking and running", 1, 10, 0.1f); Jump = V("Jump height", "How hard you jump", 1, 6, 0.1f); Air = S("Endless jumps", "Jump again in the air"); WaterWalk = S("Walk on water", "The sea holds you");
        Fly = S("Fly", "WASD, Space up, Ctrl down, Shift fast"); FlySpeed = V("Fly speed", "How fast you fly", 5, 80, 1, 20, ""); Ghost = S("Fly through walls", "Works while you fly");
        At(Page.Player, "Places");
        TeleportRow = B("Teleport where you look", "Land or water", () => Go(Game.Aim() + Vector3.up * 1.5f)); TeleportRow.Key = Key.V;
        B("Remember this spot", "Keeps where you stand", () => { spot = Game.Here; Hud.Say("Spot remembered"); }); B("Back to the spot", "Goes to the remembered place", () => { if (spot is Vector3 p) Go(p); else Hud.Say("No spot remembered yet", D.Gold); });
        B("Back to the island", "The start of this island", () => Go(SpawnManager.GetPlayerSpawnPos(Game.Here))); B("Go to the boat", "Puts you on top of it", () => { var b = BoatManager.Boat; if (b != null) Go(b.VisualBoat.position + Vector3.up * 3f); });

        At(Page.Fishing, "Auto fish");
        AutoFish = S("Auto fish", "Throws, waits and pulls by itself"); After = C("With the catch", "What auto fish does with it", "Keep them", "Keep them alive", "Sell them", "Cook and sell");
        Many = V("Fish per catch", "More fish with every bite", 1, 20, 1, 1, ""); Throw = V("Throw distance", "How far auto fish throws", 6, 60, 1, 18, " m");
        At(Page.Fishing, "Tracers");
        FishLines = S("Fish tracers", "A line to every fish out there"); IslandLines = S("Island tracers", "A line to every island");
        At(Page.Fishing, "Bites");
        Bite = S("Instant bite", "A fish takes the bait at once"); KeepBait = S("Bait never runs out", "Using bait costs nothing"); Lucky = V("Shiny chance", "How many catches are shiny", 0, 100, 1, 0, "%");
        Catch = Add(new Choice { Name = "Always catch", Hint = "Pick what bites", List = () => Spawner.Fish });
        At(Page.Fishing, "Rod");
        Reel = V("Reel speed", "How fast the line comes in", 1, 8, 0.1f); Cast = V("Cast distance", "How far the bait flies", 1, 6, 0.1f); Pull = V("Pull damage", "Pulling hurts the fish", 1, 50, 1); Knock = S("Catches come up dead", "No fight with the fish"); B("Get a fishing rod", "Lies down in front of you", Rod); B("Pull it in now", "What is on the hook comes to you", Now);
        At(Page.Fishing, "Catch");
        Weight = V("Fish weight", "Heavier fish sell for more", 1, 20, 0.5f); Price = V("Sell price", "For everything you sell", 1, 100, 1); Magnet = S("Fish magnet", "Dead fish nearby come to you");
        B("Bring all fish to me", "Every dead fish in the world", () => { int n = 0; foreach (var i in Loose()) { Pull2(i, n++); } Hud.Say(n + " brought to you"); });
        B("Cook all fish", "Cooked for the best price", () => { float best = Best(); int n = 0; foreach (var i in Loose()) { i._cookness.Value = best; n++; } Hud.Say(n + " cooked"); });
        B("Sell all fish", "Every dead fish that nobody holds", Sell);

        At(Page.Combat, "Aim");
        AimLock = S("Aim lock", "Your view stays on the target"); AimWhen = C("Lock on with", "Hold it, or always", Aimer.When); AimAt = C("Aim at", "What the lock and shots go for", Aimer.Kinds); AimShots = S("Shots find the target", "Bullets and arrows fly to it");
        AimCircle = V("Aim circle", "How close to your crosshair", 3, 180, 1, 30, "\u00b0"); AimSpeed = V("Aim speed", "Full is at once", 2, 30, 1, 14, ""); AimRing = S("Show the aim circle", "On your screen"); AimWalls = S("Aim through walls", "Also what you cannot see");
        At(Page.Combat, "Trigger bot");
        Trigger = S("Trigger bot", "Shoots when your aim is on something"); TriggerAt = C("Shoot at", "What sets it off", Aimer.Kinds);
        At(Page.Combat, "Weapons");
        OneHit = S("One hit kills", "Bosses too"); Damage = V("Damage", "For everything you hit with", 1, 50, 0.5f); Ammo = S("Endless ammo", "The magazine stays full"); NoRecoil = S("No recoil", "The gun stays still");
        Fire = V("Fire rate", "Time between shots", 1, 10, 0.5f); Auto = S("Every gun automatic", "Hold to keep shooting"); Spread = V("Spread", "0 is perfectly straight", 0, 5, 0.1f); Pellets = V("Bullets per shot", "More bullets each time", 1, 20, 1, 1, "");
        Magic = S("Magic bullets", "Shots hit what is closest to your aim"); Boom = S("Exploding hits", "What you hit blows up");
        At(Page.Combat, "Creatures");
        Aura = S("Kill aura", "Kills what is near, not your hook"); AuraFar = V("Aura size", "How far it reaches", 3, 100, 1, 15, " m"); Freeze = S("Freeze creatures", "Nothing alive moves");
        B("Kill everything", "All living creatures", () => { int n = 0; foreach (var c in Game.Living().Where(Angler.Loose).ToList()) { Game.Kill(c); n++; } Hud.Say(n + " killed"); }); B("Kill the boss", "Ends the boss fight", () => { if (BossManager.Boss != null) Game.Kill(BossManager.Boss); else Hud.Say("No boss right now", D.Gold); });
        B("Explosion where you look", "Keep some distance", () => Blast(Game.Aim(200f)));

        At(Page.Boat, "Drive");
        BoatSpeed = V("Boat speed", "Power of the motor", 1, 15, 0.5f); BoatFly = S("Flying boat", "While you drive: Space up, Ctrl down"); BoatUp = S("Never flips over", "Keeps the boat upright");
        B("Boat jump", "Throws the boat into the air", () => { var b = BoatManager.Boat; if (b != null) b.HiddenPhysicsRig.linearVelocity += Vector3.up * 14f; }); B("Bring the boat here", "In front of you, on the water", () => { var f = Game.Cam.transform.forward; f.y = 0; var p = Game.Here + f.normalized * 9f; p.y = WaterManager.GetWaterHeight(p) + 1f; BoatManager.Instance.TryMoveBoat(p, Quaternion.LookRotation(f)); });
        At(Page.Boat, "Unlock");
        B("Unlock the boat", "It is yours at once", () => BoatManager.Boat?.UnlockBoat()); B("Unlock the radar", "Shows islands around you", () => BoatManager.Boat?.UnlockBoatRadar()); B("Best motor", "The strongest one there is", () => { var b = BoatManager.Boat; if (b != null) b.SetMotor((byte)(b._motors.Count - 1)); });
        B("Next boat skin", "Goes through all skins", () => { var b = BoatManager.Boat; if (b != null) b.ServerSetSkin((byte)((b.CurSkin + 1) % b.SkinPreset.Skins.Count)); });

        At(Page.Spawn, "How it spawns");
        Count = V("How many", "With each click", 1, 20, 1, 1, ""); Shiny = S("Shiny", "Creatures come out shiny"); Dead = S("Dead", "Creatures come out dead"); B("Remove loose creatures", "All that nobody holds, bosses stay", () => { int n = 0; foreach (var i in Game.Items.ToList()) if (i != null && !i.HasPlayerHolder && !i.IsInInventory && !i.IsQuestItem && i.Creature != null && i.Creature.BossType == 0) { i.DespawnItemOnServer(); n++; } Hud.Say(n + " removed"); });

        At(Page.World, "Rules");
        Gravity = V("Gravity", "0.1 is like the moon", 0.1f, 3, 0.1f); Time_ = V("Game speed", "Slow motion or fast", 0.1f, 5, 0.1f); Difficulty_ = Add(new Choice { Name = "Difficulty", Hint = "Changes this world", List = () => Hard });
        At(Page.World, "Islands");
        for (int i = 1; i <= 5; i++) { int n = i; B("Island " + i, "Travels there, the story may jump", () => Travel("Island" + n)); }
        B("Small island", "One of five, by chance", Small); B("Test island", "Left over from the makers", () => Travel("DevIsland")); B("Unlock all islands", "You can sail to each of them", () => OnlineIslandManager.Instance.UnlockIsland(4));
        B("Unlock the grill", "Cook on every island", NPCManager.UnlockGrill);

        At(Page.Money, "Money");
        foreach (int n in new[] { 1000, 10000, 100000, 1000000 }) { int k = n; B("Get $" + n.ToString("N0", CultureInfo.InvariantCulture), "Goes to your world's money", () => MoneyManager.AddMoney(k, Game.Me, Currency.Dollar)); }
        B("Get 1,000 euro", "The second kind of money", () => MoneyManager.AddMoney(1000, Game.Me, (Currency)1)); Free = S("Everything is free", "Shops take no money");
        At(Page.Money, "Unlock");
        B("All pockets", "Every slot for your things", () => Game.Me.Inventory.UnlockExtraPocket((byte)Game.Me.Inventory._extraSlotCosts.Length)); B("Best wishbone", "More shiny creatures for good", () => Game.Me.Inventory._syncedWishboneIndex.Value = (byte)(Game.Me.Inventory._wishboneUpgrades.Length - 1));
        B("20 of every bait", "All kinds", () => { var b = Game.Me.Inventory._ownedBaits; for (int i = 0; i < b.Count; i++) b[i] += 20; }); B("All weapon and boat skins", "Pick them with the skin key", DazedCommands.UseUnlockAllSkinsCommand);
        B("All outfits", "Wear them from the main menu", () => { foreach (var m in typeof(SkinManager).GetMethods().Where(m => m.IsStatic && m.Name.StartsWith("Unlock") && m.Name != "UnlockOutfit" && m.GetParameters().Length == 0)) m.Invoke(null, null); });
        B("Fill the journal", "All creatures, normal and shiny", () => { GameInfo.ToggleAllCreaturesKilled(true, false); GameInfo.ToggleAllCreaturesKilled(true, true); });

        At(Page.Visuals, "Around you");
        Weather = C("Weather", "Falls and floats around you", "Off", "Snow", "Fireflies", "Bubbles", "Embers", "Petals", "Stars"); Trail = C("Trail", "Follows you", "Off", "Frost", "Fire", "Rainbow", "Gold", "Toxic"); Ring = C("Lights", "Circle around you", "Off", "Orbit", "Halo", "Spiral", "Storm"); Bursts = S("Kill bursts", "Light when a creature dies"); Beams = S("Shot beams", "Every shot draws a line"); Disco = S("Disco skins", "The thing in your hand changes its look");
        At(Page.Visuals, "Picture");
        Filter = C("Filter", "Changes all colors", "Off", "Frost", "Sunset", "Dream", "Noir", "Toxic", "Vapor", "Old film"); Sky = C("Light", "Time of day", "Normal", "Sunset", "Night", "Disco"); Colour = V("Color strength", "0 is black and white", 0, 2, 0.05f); Bloom = V("Glow", "Bright things shine", 0, 5, 0.1f, 0, ""); Rainbow = S("Rainbow world", "All colors turn around"); Hue = V("Color shift", "Turns every color", -180, 180, 5, 0, ""); Fog = V("Fog", "0 is a clear view", 0, 5, 0.1f); Fov = V("View width", "Of the camera", 0.5f, 1.7f, 0.05f);
        At(Page.Visuals, "Screen");
        Cross = C("Crosshair", "In the middle of the screen", "Off", "Dot", "Cross", "Circle", "Arrow"); NoHud = S("Hide the game's display", "For clean pictures"); Mark = S("Name in the corner", "Apex, made by Apex Studios", true); ListOn = S("List of running mods", "At the top right");

        At(Page.Finder, "Show");
        SeeCreatures = S("Creatures", "Name, health and distance"); SeeBosses = S("Bosses", "From any distance"); SeeItems = S("Things", "Weapons and other items"); SeeBoat = S("Boat", "Where you left it"); Lines = S("Lines", "From you to each of them"); See = V("How far", "Things beyond are hidden", 20, 1000, 10, 200, " m");

        At(Page.Settings, "Menu");
        MenuKeyRow = B("Menu key", "Opens and closes the menu", null); B("Turn everything off", "All mods back to normal", () => { foreach (var r in Rows.Where(r => r.Page != Page.Settings)) { if (r is Switch s) s.On = s == Mark; if (r is Slider v) v.Value = v.Normal; if (r is Choice c) c.Index = 0; } Hud.Say("Everything is off"); });
        Remember = S("Remember what was on", "Also after you restart the game", true);
        At(Page.Settings, "Safety");
        Honest = S("Hold back achievements", "None unlock after you used a mod", true); B("Back up my worlds", "Keeps the last 10 copies", () => Hud.Say(Backup.Make() ? "Worlds backed up" : "No worlds found", D.Good));
        foreach (var r in new Row[] { God, Speed, Bite, Fly, OneHit }) r.Star = true;
    }

    static readonly string[] Hard = { "Leave it", "Easy", "Normal", "Hard" };
    static void Go(Vector3 p) => Game.Me.LocalTeleport(p, Game.Me.CamObject.eulerAngles.y, true);
    static void Travel(string scene)
    {
        for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++) if (Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == scene) { DazedCommands.UseTpToIslandCommand(scene.ToLowerInvariant()); Menu.Toggle(false); return; }
        Hud.Say("This island is not in the game", D.Gold);
    }
    static void Small()
    {
        int n = UnityEngine.Random.Range(1, 6); for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++) if (Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == "Mini" + n)
        {
            // Well away from the big islands, or the game refuses the place
            var from = Island.IslandPos; var at = Vector2.zero; for (int k = 0; k < 60; k++) { var d = UnityEngine.Random.insideUnitCircle.normalized * (600f + k * 20f); at = new Vector2(from.x + d.x, from.z + d.y); if (!IslandManager.IsNearMainIsland(at, 300f, -1)) break; }
            OnlineIslandManager.ToggleTeleportPlayers(true, true); OnlineIslandManager.Instance.SpawnIsland((byte)(i - 1), true, Game.Me, at); Menu.Toggle(false); return;
        }
    }
    static IEnumerable<Item> Loose() => Game.Items.Where(i => i != null && i.Creature != null && i.Creature.IsDead && !i.HasPlayerHolder && !i.IsInInventory && !i.IsQuestItem && !i.IsDestroying && i.BirdHolder == null && i.AttachedRod == null).ToList();
    public static void Pull2(Item i, int n) { var f = Game.Cam.transform.forward; f.y = 0; i.Rig.position = Game.Here + f.normalized * 2.2f + Vector3.up * (0.6f + n % 12 * 0.35f) + UnityEngine.Random.insideUnitSphere * 0.5f; i.Rig.linearVelocity = Vector3.zero; }
    public static float Best() { float at = 1f, top = -1f; for (float c = 0; c <= 2f; c += 0.02f) { float v = GameInfo.CooknessWorthCurve.Evaluate(c); if (v > top) { top = v; at = c; } } return at; }
    static void Sell() { int n = 0, before = MoneyManager.Money; foreach (var i in Loose()) { MoneyManager.SellItem(i); i.DespawnItemOnServer(); n++; } Hud.Say(n + " sold for $" + (MoneyManager.Money - before).ToString("N0")); }
    static void Rod()
    {
        var best = Spawner.All.Select(t => t.Prefab).Where(p => p.GetComponent<FishingRod>() != null).OrderByDescending(p => p.Cost).FirstOrDefault(); if (best == null) { Hud.Say("No fishing rod found", D.Bad); return; }
        var f = Game.Cam.transform.forward; f.y = 0; Spawner.Put(best, Game.Here + f.normalized * 1.5f + Vector3.up, false, false); Hud.Say(best.GetName());
    }
    static void Now()
    {
        var i = Game.Me.Holding.HeldItem; var rod = i != null ? i.FishingRod : null; var on = rod != null ? rod.Bait.ItemOnBait : null; if (on == null) { Hud.Say("Nothing is on the hook", D.Gold); return; }
        rod._curLineLengthMulti = 0; rod.ReleaseItem(on); Plugin.Me.StartCoroutine(Later(() => { if (on != null) Pull2(on, 0); }));
    }
    static float nextBlast;
    public static void Blast(Vector3 at)
    {
        if (Time.unscaledTime < nextBlast) return; nextBlast = Time.unscaledTime + 0.12f;
        var bomb = GameInfo._idToSpawnable.Values.FirstOrDefault(i => i != null && i.GetComponent<Explosive>() != null && i.GetComponent<Creature>() == null); if (bomb == null) return;
        var made = Spawner.Put(bomb, at, false, false); Plugin.Me.StartCoroutine(Later(() => { if (made != null && made.Explosive != null) made.Explosive.ForceExplode(Game.Me, true); }));
    }
    static System.Collections.IEnumerator Later(Action a) { yield return null; yield return null; a(); }

    // ---------- Values of the game that a slider multiplies ----------
    static readonly Dictionary<(UnityEngine.Object, string), float> first = new();
    static void Scale(UnityEngine.Object o, string id, ref float v, float by)
    {
        var key = (o, id); if (!first.TryGetValue(key, out var was)) { if (Mathf.Approximately(by, 1f)) return; first[key] = was = v; }
        v = was * by; if (Mathf.Approximately(by, 1f)) first.Remove(key);
    }
    static readonly Dictionary<Weapon, (bool auto, int pellets)> guns = new();
    static float gravity; static bool god, timed, hid; static int hard;

    public static void Tick()
    {
        if (!Game.Ready) { if (god) { god = false; PlayerManager.InGodMode = false; } if (timed) { timed = false; Time.timeScale = 1f; } if (gravity != 0) { Physics.gravity = Vector3.down * gravity; gravity = 0; } first.Clear(); guns.Clear(); return; }
        if (!Game.Used) Game.Used = Rows.Any(r => r.Page != Page.Settings && r.Page != Page.Visuals && r.Page != Page.Finder && r.Page != Page.Spawn && r != FishLines && r != IslandLines && (r is Switch { On: true } || r is Slider { Changed: true } || r is Choice { Index: > 0 }));
        var me = Game.Me; var move = me.Movement; var life = me.Vitals;
        if (God.On) PlayerManager.InGodMode = god = true; else if (god) { god = false; PlayerManager.InGodMode = false; }
        if (Fed.On && life.Fullness < 95) life.RestoreFullness(100); if (Clean.On) { if (life._syncedPoison.Value != 0) life._syncedPoison.Value = 0; if (life._syncedFire.Value != 0) life._syncedFire.Value = 0; }
        if (Dry.On) move._timeWentUnderWater = Time.time;
        Scale(move, "walk", ref move._walkSpeed, Speed.Value); Scale(move, "run", ref move._sprintSpeed, Speed.Value); Scale(move, "jump", ref move._jumpForce, Jump.Value); Scale(move, "pull", ref move._extraGravityForce, Gravity.Value);
        if (Gravity.Changed) { if (gravity == 0) gravity = -Physics.gravity.y; Physics.gravity = Vector3.down * gravity * Gravity.Value; } else if (gravity != 0) { Physics.gravity = Vector3.down * gravity; gravity = 0; }
        if (Time_.Changed) { Time.timeScale = Time_.Value; timed = true; } else if (timed) { timed = false; Time.timeScale = 1f; }
        if (Difficulty_.Index != hard) { hard = Difficulty_.Index; if (hard > 0) ServerSettings.Instance.SetDifficulty((Difficulty)(hard - 1)); }

        var item = me.Holding.HeldItem; var rod = item != null ? item.FishingRod : null; var gun = item != null ? item.Weapon : null;
        if (rod != null) { Scale(rod, "reel", ref rod._holdReelSpeed, Reel.Value); Scale(rod, "cast", ref rod._lineThrowSpeed, Cast.Value); Scale(rod, "line", ref rod._maxLineLength, Cast.Value); Scale(rod, "hurt", ref rod._velDamageMulti, Pull.Value); }
        if (Bite.On) foreach (var b in Bait.BaitsUnderWater) if (b != null && b.ServerItemOnBait == null && b.FishingRod != null && b.FishingRod.Holder == me) b.TimeUnderWater = 999f;
        if (gun != null)
        {
            if (Ammo.On && gun.Ammo < gun.Attachments.AmmoPerMag) gun.Ammo = gun.Attachments.AmmoPerMag;
            Scale(gun, "wait", ref gun._timeBetweenShots, 1f / Fire.Value); Scale(gun, "wide", ref gun._spread, Spread.Value);
            if (!guns.TryGetValue(gun, out var was)) guns[gun] = was = (gun._fullAuto, gun._projectileCountPerShot); gun._fullAuto = was.auto || Auto.On; gun._projectileCountPerShot = was.pellets * (int)Pellets.Value;
        }
        Angler.Aura(); Angler.Tick(); Aimer.Tick();
        if (NoHud.On != hid) { hid = NoHud.On; PlayerUI.ToggleMainCanvas(!hid); }
        var boat = BoatManager.Boat; if (boat != null) Scale(boat, "fast", ref boat._maxVelocity, BoatSpeed.Value);
    }

    public static void Physic()
    {
        if (!Game.Ready) return;
        if (Magnet.On) { int n = 0; foreach (var i in Loose()) { var d = Game.Here + Vector3.up - i.Rig.position; if (d.sqrMagnitude < 900f && d.sqrMagnitude > 5f && n++ < 30) i.Rig.linearVelocity = d.normalized * 14f; } }
        if (Freeze.On) foreach (var c in Game.Living()) if (c.Rig != null && !c.Rig.isKinematic) { c.Rig.linearVelocity = Vector3.zero; c.Rig.angularVelocity = Vector3.zero; }
        var b = BoatManager.Boat; if (b == null) return; var rig = b.HiddenPhysicsRig; if (rig == null) return;
        if (BoatUp.On) { var up = Vector3.Cross(rig.rotation * Vector3.up, Vector3.up); rig.AddTorque(up * 14f, ForceMode.Acceleration); }
        if (BoatFly.On && Boat.IsDrivingLocally && !Menu.Open)
        {
            var k = Keyboard.current; float y = (k.spaceKey.isPressed ? 1 : 0) - (k.leftCtrlKey.isPressed ? 1 : 0); var fwd = Vector3.ProjectOnPlane(Game.Cam.transform.forward, Vector3.up).normalized; float go = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            bool air = rig.position.y > WaterManager._waterLevel + 1.5f; if (y == 0 && !air) return; var v = rig.linearVelocity; if (air) { var flat = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), fwd * go * 22f * Mathf.Max(1f, BoatSpeed.Value * 0.5f), 0.9f); v = new Vector3(flat.x, v.y, flat.z); }
            v.y = y * 12f; rig.linearVelocity = v;
        }
    }
}

/// <summary>Keeps your choices between two starts of the game.</summary>
static class Settings
{
    public static Key MenuKey = Key.RightShift;
    static string Place => Path.Combine(BepInEx.Paths.ConfigPath, "Apex How to Fish.txt");
    public static void Save()
    {
        try { File.WriteAllLines(Place, new[] { "menu=" + MenuKey }.Concat(Mods.Rows.Select(r => string.Join("|", r.Name, r.Keep, r.Star ? "1" : "0", r.Key.ToString())))); } catch (Exception e) { Plugin.Log.LogWarning("Settings not saved: " + e.Message); }
    }
    public static void Load()
    {
        if (!File.Exists(Place)) return; var lines = File.ReadAllLines(Place); var by = lines.Where(l => l.Contains("|")).Select(l => l.Split('|')).Where(p => p.Length == 4).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.First());
        foreach (var l in lines) if (l.StartsWith("menu=") && Enum.TryParse(l.Substring(5), out Key k) && k != Key.None) MenuKey = k;
        bool keep = !by.TryGetValue(Mods.Remember.Name, out var m) || m[1] == "1";
        foreach (var r in Mods.Rows) if (by.TryGetValue(r.Name, out var p)) { if (keep || r.Page == Page.Settings) r.Load(p[1]); r.Star = p[2] == "1"; r.Key = Enum.TryParse(p[3], out Key q) ? q : Key.None; }
        Mods.Difficulty_.Index = 0;
    }
}

/// <summary>Copies of the worlds, next to the game's own saves.</summary>
static class Backup
{
    public static bool Make()
    {
        var from = SaveSystem._saveFolder; if (string.IsNullOrEmpty(from) || !Directory.Exists(from) || Directory.GetFiles(from).Length == 0) return false;
        var root = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(from))!, "Apex backups"); var to = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss")); Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (var old in Directory.GetDirectories(root).OrderByDescending(d => d, StringComparer.Ordinal).Skip(10)) Directory.Delete(old, true);
        return true;
    }
}
