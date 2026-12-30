using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Inventory__Items__Pickups.Pickups;
using Assets.Scripts.Menu.Shop;
using BepInEx.Configuration;
using UnityEngine;

namespace ApexMods;

/// <summary>A slider that belongs to a module.</summary>
class Option
{
    public string Format;
    public float Min, Max, Step, Start;
    public Func<float> Get;
    public Action<float> Set;

    public string Text => string.Format(CultureInfo.InvariantCulture, Format, Get());
    public float Fill => Num.Clamp((Get() - Min) / (Max - Min));
    public void Put(float fill) => Set(Math.Clamp(MathF.Round((Max - Min) * Num.Clamp(fill) / Step) * Step + Min, Min, Max));
}

/// <summary>One thing the menu can do: a switch, or a button when On is empty.</summary>
class Module
{
    public string Page, Section, Name;
    public string Gets;                 // goes after "You get"
    public string Icon;                 // a picture from our own sheet
    public Func<Texture> Paint;         // or one that is made when it is needed
    public Texture Picture => Photo ?? Paint?.Invoke();
    public bool Row;                    // a row above the cards of its section
    public bool Choice;                 // one of many, like the character you play: starting over leaves it alone
    public bool Liked;                  // on the home page
    public Texture Photo;               // or one that belongs to the game
    public string Demo;                 // what your character does on the stage meanwhile
    public int Color = 0x7FDCFF;        // the light on the stage
    public Look Look;
    public Character Who;

    public Func<bool> On;
    public Action<bool> Set;
    public Func<bool> Press;
    public bool Start;                  // how it is when the game starts, for going back
    public bool Harmless;               // only changes looks, so the run still counts
    public bool Bundle;                 // gives many items at once
    public bool Quiet;                  // a setting, not a mod: never marks a run and stays out of the list
    public Option Slider;
    public ConfigEntry<KeyCode> Key;

    // For the menu
    public float OnT, HoverT, Flash;
    public bool FlashOk;

    public bool Active => On != null && On();
    public string Line => Page == "Items" ? Gets : "You get " + Gets;

    public Module AsRow() { Row = true; Quiet = true; return this; }

    public void Use()
    {
        if (On != null) { Set(!On()); FlashOk = true; if (!Quiet) Hud.Notice(this, On()); }
        else if (Press != null) { FlashOk = Press(); if (FlashOk && !Harmless) Ghost.MarkCheated(); if (FlashOk) Hud.Notice(this, null); }
        else return;
        Flash = 1f;
    }
}

static class Modules
{
    public static readonly string[] Pages = { "Home", "Mods", "Spawn", "Visuals", "Characters", "Items", "Saves" };
    static readonly string[] ModSections = { "Combat", "Movement", "Player", "Loot", "Finder", "World", "Troll" };
    static readonly string[] LookSections = Looks.Groups.Append("Screen").ToArray();
    static readonly string[] HomeSections = { "Favorites", "On now" }, SpawnSections = { "Enemies", "Bosses", "Objects", "Power-Ups" }, CharacterSections = { "The game's", "Ours", "Enemies" }, SaveSections = { "Progress", "Ghost mode" };
    static string[] rarities = Array.Empty<string>();

    public static readonly List<Module> All = new();
    static readonly Dictionary<(string, string), List<Module>> sorted = new();
    static bool itemsAdded;

    /// <summary>A slider that only sets something.</summary>
    static void Setting(string name, string icon, string gets, int color, Option slider) => Add(new Module { Name = name, Icon = icon, Gets = gets, Demo = "foe", Color = color, Slider = slider, Row = true, Harmless = true, Quiet = true });

    /// <summary>The game's characters and enemies, once it has loaded them.</summary>
    static void AddPeople()
    {
        page = "Characters"; section = "The game's";
        foreach (var c in DataManager.Instance.unsortedCharacterData)
        {
            if (!c.isEnabled) continue;
            Roster.Learn(c); var who = c; var id = c.eCharacter; var name = Plain(c.GetName()); if (name == "" || !Letters.Knows(name)) name = Spaced(id.ToString());
            Add(new Module { Name = name, Icon = "icon:person", Photo = c.icon, Gets = "to play as " + name + " in your next run", Demo = "self:Light Beam", Color = 0x7FDCFF, Harmless = true, Quiet = true, Choice = true,
                On = () => Roster.Chosen == id, Set = v => { if (!Roster.Everyone && !Roster.Owned(who)) Roster.Everyone = true; Roster.Chosen = id; } });
        }
        page = "Spawn"; var names = new HashSet<string>();
        foreach (var e in DataManager.Instance.unsortedEnemies)
        {
            var kind = e.enemyName.ToString(); if (kind.StartsWith("Test")) continue;
            bool boss = kind.StartsWith("Miniboss") || kind.StartsWith("Pharaoh") || kind.StartsWith("Ent") || kind.StartsWith("GhostGrave") || kind is "GhostKing" or "CalciumDad" or "Head";
            var data = e; string name = ""; try { name = Plain(e.GetName()); } catch { }
            if (name == "" || name.StartsWith("Missing") || !Letters.Knows(name) || names.Contains(name)) name = Spaced(kind).Replace("Miniboss", "Mini Boss");
            if (!names.Add(name)) continue;
            section = boss ? "Bosses" : "Enemies";
            Add(new Module { Name = name, Icon = boss ? "pic:horns_demon" : "icon:monster", Paint = () => Portraits.Of(data), Gets = (boss ? "this boss" : "these enemies") + " right in front of you", Demo = "foe", Color = boss ? 0xFF5F6A : 0xB07BFF, Press = () => Spawner.Enemy(data, boss) });
        }
    }

    public static string[] Sections(string page) => page switch { "Home" => HomeSections, "Spawn" => SpawnSections, "Mods" => ModSections, "Visuals" => LookSections, "Characters" => CharacterSections, "Items" => rarities, _ => SaveSections };

    public static List<Module> In(string page, string section)
    {
        if (page == "Home") return section == "Favorites" ? All.Where(m => m.Liked).ToList() : All.Where(m => m.Active && !m.Quiet).ToList();
        if (!sorted.TryGetValue((page, section), out var list)) sorted[(page, section)] = list = All.Where(m => m.Page == page && (m.Section == section || page == "Items" && section == "All" && !m.Bundle)).ToList();
        return list;
    }

    public static Module Find(string name) => All.Find(m => m.Name == name);
    /// <summary>Everything except the game's items, which are not ours.</summary>
    public static int Count => All.Count(m => m.Page != "Items");
    public static int OnCount(string page) { int n = 0; foreach (var m in All) if (m.Page == page && !m.Quiet && m.Active) n++; return n; }

    // ---------- Short ways to write a module ----------

    static string page, section;

    static Module Add(Module m)
    {
        m.Page ??= page; m.Section ??= section;
        if (m.On != null) m.Start = m.On();
        if (m.Slider != null) m.Slider.Start = m.Slider.Get();
        m.Liked = liked.Contains(Id(m));
        All.Add(m); sorted.Clear();
        return m;
    }

    static Module Switch(string name, string icon, string gets, string demo, int color, Func<bool> get, Action<bool> set, Option slider = null) =>
        Add(new Module { Name = name, Icon = icon, Gets = gets, Demo = demo, Color = color, On = get, Set = set, Slider = slider });

    static Module Button(string name, string icon, string gets, string demo, int color, Func<bool> press, Option slider = null) =>
        Add(new Module { Name = name, Icon = icon, Gets = gets, Demo = demo, Color = color, Press = press, Slider = slider });

    /// <summary>Only for the eyes: the run still counts.</summary>
    static Module Show(string name, string icon, string gets, string demo, int color, Func<bool> get, Action<bool> set, Option slider = null)
    {
        var m = Switch(name, icon, gets, demo, color, get, set, slider);
        m.Harmless = true;
        return m;
    }

    static Option Slide(float min, float max, float step, Func<float> get, Action<float> set, string format = "{0:0}") => new() { Min = min, Max = max, Step = step, Get = get, Set = set, Format = format };

    /// <summary>Multiplies a stat. The slider keeps its place while the module is off.</summary>
    static Module Times(string name, string icon, string gets, string demo, int color, EStat stat, float min, float max, float step, float start)
    {
        float value = start; bool on = false;
        void Apply() => Mods.SetBoost(stat, on ? value : 1f);
        return Switch(name, icon, gets, demo, color, () => on, v => { on = v; Apply(); }, Slide(min, max, step, () => value, v => { value = v; Apply(); }, "x{0:0.##}"));
    }

    /// <summary>Adds to a stat, for the ones that start at zero.</summary>
    static Module Plus(string name, string icon, string gets, string demo, int color, EStat stat, float max, float step, float start, string format)
    {
        float value = start; bool on = false;
        void Apply() => Mods.SetExtra(stat, on ? value : 0f);
        return Switch(name, icon, gets, demo, color, () => on, v => { on = v; Apply(); }, Slide(step, max, step, () => value, v => { value = v; Apply(); }, format));
    }

    // ---------- The list ----------

    public static void Build()
    {
        const int red = 0xFF5F6A, orange = 0xFF9A4A, gold = 0xFFC93C, green = 0x5FE08A, ice = 0x7FDCFF, blue = 0x5F9BFF, violet = 0xB07BFF, pink = 0xFF7AB8;

        page = "Mods"; section = "Combat";
        Switch("Kill Aura", "icon:skull", "an aura that kills everything close to you", "kill:Light Beam", red, () => Mods.KillAura, v => Mods.KillAura = v, Slide(10, 300, 10, () => Mods.AuraRadius, v => Mods.AuraRadius = v, "{0:0} m"));
        Switch("Whole Map Aura", "icon:globe", "an aura that reaches every enemy on the map", "kill:Lightning Strike", blue, () => Mods.AuraWholeMap, v => Mods.AuraWholeMap = v);
        Switch("Aura Hits Bosses", "pic:crown_skull", "an aura that kills bosses too", "kill:Black Hole Kill", violet, () => Mods.AuraBosses, v => Mods.AuraBosses = v).Quiet = true;
        Switch("Aura Ring", "pic:halo_rings", "a ring that shows how far your aura reaches", "wear:Magic Circle", ice, () => Mods.AuraRing, v => Mods.AuraRing = v).Quiet = true;
        Button("Kill Everything", "icon:bomb", "an empty map, every enemy dies at once", "kill:Firework", orange, Mods.KillAll);
        Switch("One Hit Kills", "icon:target", "weapons that kill with a single hit", "kill:Ice Shatter", ice, () => Combat.OneHit, v => Combat.OneHit = v);
        Times("Damage", "pic:sword", "much stronger weapons", "hit:Sword Slash", ice, EStat.DamageMultiplier, 1, 100, 1, 10);
        Times("Attack Speed", "icon:bolt", "weapons that fire much faster", "hit:Sparks", gold, EStat.AttackSpeed, 1, 10, 0.5f, 3);
        Times("Attack Size", "icon:arrow_up", "bigger swings and bigger shots", "hit:Sword Slash", green, EStat.SizeMultiplier, 1, 10, 0.5f, 3);
        Plus("Crit Chance", "icon:crosshair", "more critical hits", "hit:Bonk Words", red, EStat.CritChance, 5, 0.25f, 1, "+{0:0%}");
        Times("Crit Damage", "icon:star_gold", "critical hits that hurt a lot more", "hit:Bonk Words", gold, EStat.CritDamage, 1, 20, 1, 5);
        Plus("More Projectiles", "icon:shots", "extra shots with every attack", "hit:Sparks", orange, EStat.Projectiles, 30, 1, 5, "+{0:0}");
        Plus("Bouncing Shots", "icon:bounce", "shots that jump from enemy to enemy", "hit:Zap Hits", orange, EStat.ProjectileBounces, 20, 1, 5, "+{0:0}");
        Times("Shot Speed", "icon:rocket", "faster shots", "hit:Sparks", red, EStat.ProjectileSpeedMultiplier, 0.25f, 10, 0.25f, 3);
        Times("Long Attacks", "icon:hourglass", "attacks that stay out longer", "hit:Sword Slash", gold, EStat.DurationMultiplier, 1, 10, 0.5f, 3);
        Times("Knockback", "icon:glove", "hits that send enemies flying", "hit:Dizzy Stars", red, EStat.KnockbackMultiplier, 0, 30, 1, 10);
        Times("Elite Damage", "pic:katanas", "more damage against elites and bosses", "hit:Sword Slash", violet, EStat.EliteDamageMultiplier, 1, 50, 1, 10);
        Times("Fire Damage", "icon:flame", "fire that burns much hotter", "wear:Fire Aura", orange, EStat.FireDamage, 1, 20, 1, 5);
        Times("Ice Damage", "icon:snowflake", "ice that hurts much more", "hit:Snow Hits", ice, EStat.IceDamage, 1, 20, 1, 5);
        Times("Lightning Damage", "icon:bolt", "lightning that hits much harder", "hit:Zap Hits", blue, EStat.LightningDamage, 1, 20, 1, 5);
        Times("Poison Damage", "icon:potion", "poison that hurts much more", "hit:Dizzy Stars", green, EStat.PoisonDamageMultiplier, 1, 20, 1, 5);
        Plus("Lifesteal", "icon:drop", "health back with every hit", "hit:Love Hits", red, EStat.Lifesteal, 5, 0.25f, 1, "+{0:0%}");
        Plus("Thorns", "pic:spikes", "spikes that hurt everybody who touches you", "jump:Ice Spikes", ice, EStat.Thorns, 1000, 25, 200, "+{0:0}");
        Switch("Rocket Rain", "icon:rocket", "rockets that fire by themselves", "kill:Firework", orange, () => Combat.Rockets, v => Combat.Rockets = v, Slide(1, 20, 1, () => Combat.RocketCount, v => Combat.RocketCount = v));
        Switch("Force Field", "pic:bubble", "a field that pushes enemies away", "jump:Shockwave", blue, () => Combat.ForceField, v => Combat.ForceField = v, Slide(4, 40, 2, () => Combat.FieldRadius, v => Combat.FieldRadius = v, "{0:0} m"));
        Switch("Black Hole", "icon:black_hole", "a black hole that pulls enemies together", "kill:Black Hole Kill", violet, () => Combat.BlackHole, v => Combat.BlackHole = v, Slide(10, 100, 5, () => Combat.HoleRange, v => Combat.HoleRange = v, "{0:0} m"));
        Button("Tornado Storm", "icon:tornado", "eight tornadoes on the map", "wear:Cloud Walk", ice, () => Combat.Storm(8));

        section = "Movement";
        Switch("Bhop", "icon:bunny", "hops that get faster while you hold jump", "hops", pink, () => Move.Bhop, v => Move.Bhop = v, Slide(2, 30, 2, () => Move.BhopGain, v => Move.BhopGain = v, "+{0:0} a hop"));
        Switch("Speed Mode", "icon:dash", "one exact speed, and you stop on the spot", "fast", ice, () => Move.SpeedMode, v => Move.SpeedMode = v, Slide(15, 200, 5, () => Move.SpeedValue, v => Move.SpeedValue = v, "{0:0} m/s"));
        Times("Run Speed", "icon:shoe", "much faster legs", "fast", orange, EStat.MoveSpeedMultiplier, 1, 10, 0.5f, 3);
        Times("Jump Height", "icon:spring", "much higher jumps", "jump:Jump Circle", green, EStat.JumpHeight, 1, 10, 0.5f, 3);
        Switch("Endless Jumps", "icon:cloud", "jumps in the air, as many as you like", "jump:Cloud Jump", ice, () => Mods.InfiniteJumps, v => { Mods.InfiniteJumps = v; Mods.RefreshStat(EStat.ExtraJumps); });
        Switch("Fly", "pic:wings_angel", "flying, you go where you look", "float", ice, () => Mods.Fly, v => Mods.Fly = v, Slide(10, 200, 10, () => Mods.FlySpeed, v => Mods.FlySpeed = v, "{0:0} m/s"));
        Switch("Jetpack", "pic:jetpack", "a jetpack, hold jump to go up", "float", orange, () => Move.Jetpack, v => Move.Jetpack = v);
        Switch("Glide", "icon:umbrella", "a soft fall while you hold jump", "float", red, () => Move.Glide, v => Move.Glide = v);
        Switch("Moon Gravity", "icon:moon", "gravity like on the moon", "float", 0xC8D4FF, () => Move.Moon, v => Move.Moon = v, Slide(0.05f, 0.95f, 0.05f, () => Move.Gravity, v => Move.Gravity = v, "{0:0%}"));
        Switch("Super Slide", "icon:skateboard", "slides that push much harder", "fast", violet, () => Move.SuperSlide, v => Move.SuperSlide = v, Slide(1.5f, 10, 0.5f, () => Move.SlidePower, v => Move.SlidePower = v, "x{0:0.#}"));
        Switch("No Fall Damage", "icon:parachute", "a safe landing from any height", "jump:Star Pop", green, () => Move.NoFall, v => Move.NoFall = v);
        Button("Dash", "icon:wind", "a quick burst in the way you run", "fast", ice, Move.Dash, Slide(30, 200, 10, () => Move.DashPower, v => Move.DashPower = v, "{0:0} m/s"));
        Button("Blink", "icon:portal", "a teleport straight ahead", "self:Black Hole Kill", violet, Move.Blink, Slide(5, 60, 5, () => Move.BlinkRange, v => Move.BlinkRange = v, "{0:0} m"));
        Button("Launch Me", "icon:cannon", "a shot straight up into the sky", "jump:Meteor Landing", orange, Move.Launch);
        Button("Remember Spot", "icon:pin", "a saved spot you can come back to", "wear:Magic Circle", red, Move.SaveSpot);
        Button("Go Back", "icon:flag", "a trip back to your saved spot", "self:Light Beam", red, Move.LoadSpot);
        Button("Go to Chest", "icon:chest", "a trip to the nearest closed chest", "self:Coin Burst", gold, () => Move.ToNearest<InteractableChest>(c => !c.opening));
        Button("Go to Shrine", "icon:shrine", "a trip to the nearest shrine", "self:Light Beam", ice, () => Move.ToNearest<ChargeShrine>(s => !s.completed));
        Button("Go to Boss Portal", "icon:portal", "a trip to the place where the boss waits", "self:Light Beam", violet, () => Move.ToNearest<InteractableBossSpawner>(_ => true));

        section = "Player";
        Switch("God Mode", "icon:halo_off", "a body that nothing can hurt", "wear:Power Up", gold, () => Mods.God, v => Mods.God = v);
        Times("Max Health", "icon:heart", "a much bigger health bar", "wear:Love Aura", red, EStat.MaxHealth, 1, 50, 1, 5);
        Plus("Health Regen", "icon:medkit", "health that comes back all the time", "wear:Love Aura", green, EStat.HealthRegen, 5000, 100, 1000, "+{0:0}");
        Plus("Shield", "icon:shield", "an extra shield on top of your health", "wear:Magic Circle", blue, EStat.Shield, 2000, 50, 200, "+{0:0}");
        Plus("Armor", "icon:helmet", "armor, so every hit hurts less", "wear:Orbit Blades", ice, EStat.Armor, 2, 0.1f, 0.5f, "+{0:0%}");
        Plus("Evasion", "pic:ghost", "more hits that miss you", "wear:Glitch", violet, EStat.Evasion, 2, 0.1f, 0.5f, "+{0:0%}");
        Switch("Auto Heal", "icon:medkit", "a full heal as soon as you get low", "wear:Love Aura", red, () => Combat.AutoHeal, v => Combat.AutoHeal = v, Slide(0.1f, 0.9f, 0.1f, () => Combat.HealBelow, v => Combat.HealBelow = v, "below {0:0%}"));
        Switch("No Debuffs", "icon:pill", "no more slow, freeze, bleed or poison", "wear:Fireflies", green, () => Combat.NoDebuffs, v => Combat.NoDebuffs = v);
        Switch("Endless Rage", "icon:chili", "rage that never ends", "wear:Fire Aura", red, () => Combat.Rage, v => Combat.Rage = v);
        Switch("Endless Haste", "icon:soda", "haste that never ends", "fast", blue, () => Combat.Haste, v => Combat.Haste = v);
        Switch("Endless Shield", "icon:shield", "a shield power-up that never ends", "wear:Magic Circle", blue, () => Combat.ShieldUp, v => Combat.ShieldUp = v);
        Switch("Endless Stonks", "icon:chart", "stonks that only go up", "wear:Money Rain", green, () => Combat.Stonks, v => Combat.Stonks = v);
        Button("Full Heal", "icon:heart", "all your health back right now", "self:Pillow Fight", red, Mods.Heal);
        Button("Level Up", "icon:arrow_up", "one level", "self:Light Beam", gold, () => Mods.AddLevels(1));
        Button("Ten Levels", "icon:trophy", "ten levels in a row", "self:Firework", gold, () => Mods.AddLevels(10));
        Button("XP Burst", "icon:gem", "5,000 XP", "self:Ice Shatter", blue, () => Loot.Xp(5000));
        Button("Give Up", "pic:tomb", "the end of this run, but not with God Mode on", "self:Tombstone", 0xA8B4C4, Combat.GiveUp);

        section = "Loot";
        Switch("Only Legendaries", "icon:star_gold", "only legendary upgrades, chests and shops", "self:Firework", gold, () => Mods.OnlyLegendaries, v => Mods.OnlyLegendaries = v);
        Switch("Auto Pick", "icon:robot", "upgrades picked for you at every level", "wear:Pixel Trail", ice, () => Mods.AutoPick, v => Mods.AutoPick = v);
        Switch("Free Chests", "icon:chest", "chests that cost nothing", "self:Coin Burst", gold, () => Mods.FreeChests, v => Mods.FreeChests = v);
        Switch("Endless Rerolls", "icon:dice", "endless rerolls, skips and banishes", "self:Confetti Party", red, () => Mods.InfiniteRerolls, v => Mods.InfiniteRerolls = v);
        Switch("XP Magnet", "icon:magnet", "all the XP on the map, it flies to you", "wear:Star Dust", blue, () => Mods.AutoXp, v => Mods.AutoXp = v);
        Switch("Instant Shrines", "icon:shrine", "shrines that charge at once", "self:Light Beam", ice, () => Loot.FastShrines, v => Loot.FastShrines = v);
        Switch("Pot Smasher", "icon:pot", "every pot on the map broken for you", "self:Coin Burst", orange, () => Loot.BreakPots, v => Loot.BreakPots = v);
        Switch("Long Reach", "icon:hand", "longer arms, you open things from far away", "", orange, () => Loot.LongReach, v => Loot.LongReach = v, Slide(2, 20, 1, () => Loot.ReachFactor, v => Loot.ReachFactor = v, "x{0:0}"));
        Switch("Power-Up Rain", "icon:gift", "power-ups that fall around you", "self:Confetti Party", violet, () => Loot.PowerupRain, v => Loot.PowerupRain = v);
        Times("Luck", "icon:clover", "better luck with every roll", "wear:Fireflies", green, EStat.Luck, 1, 20, 1, 5);
        Times("XP Gain", "icon:gem", "more XP from everything", "self:Ice Shatter", blue, EStat.XpIncreaseMultiplier, 1, 20, 1, 5);
        Times("Gold Gain", "pic:coin", "more gold from everything", "wear:Money Rain", gold, EStat.GoldIncreaseMultiplier, 1, 20, 1, 5);
        Times("Silver Gain", "icon:coin_silver", "more silver from everything", "self:Coin Burst", 0xC8D8E8, EStat.SilverIncreaseMultiplier, 1, 20, 1, 5);
        Times("Pickup Range", "icon:magnet", "XP and gold from further away", "wear:Star Dust", red, EStat.PickupRange, 1, 20, 1, 5);
        Times("Power-Up Chance", "icon:gift", "more power-ups from enemies", "self:Confetti Party", violet, EStat.PowerupChance, 1, 20, 1, 5);
        Times("Power-Up Strength", "icon:battery", "power-ups that do more", "wear:Power Up", green, EStat.PowerupBoostMultiplier, 1, 10, 0.5f, 3);
        Button("Open a Chest", "icon:key", "the nearest chest, opened from here", "self:Coin Burst", gold, Loot.OpenNearestChest);
        Button("Gold +10,000", "pic:lootbag", "10,000 gold", "self:Coin Burst", gold, () => Mods.AddGold(10000));
        Button("Random Item", "icon:gift", "one surprise item", "self:Confetti Party", violet, () => Loot.RandomItems(1));
        Button("Ten Random Items", "icon:crate", "ten surprise items", "self:Confetti Party", orange, () => Loot.RandomItems(10));
        Button("Every Legendary", "icon:trophy", "one of each legendary item", "self:Firework", gold, Mods.GiveAllLegendaries);
        Button("One of Everything", "icon:backpack", "every item in the game", "self:Firework", green, () => Mods.GiveAll());
        Button("Upgrade Weapons", "icon:hammer", "a legendary upgrade for every weapon you have", "wear:Orbit Blades", ice, Mods.UpgradeWeapons);
        Button("Upgrade Tomes", "icon:book", "a legendary upgrade for every tome you have", "wear:Magic Circle", violet, Mods.UpgradeTomes);

        section = "Finder";
        Switch("Boss Shrine Finder", "icon:shrine", "a line and a sign to the boss, with the distance", "self:Light Beam", violet, () => Finder.Boss, v => Finder.Boss = v);
        Switch("Enemy Tracers", "icon:crosshair", "a line from you to every enemy", "foe", ice, () => Finder.Enemies, v => Finder.Enemies = v, Slide(20, 300, 10, () => Finder.Range, v => Finder.Range = v, "{0:0} m"));
        Switch("Chest Tracers", "icon:chest", "a gold line to every closed chest", "self:Coin Burst", gold, () => Finder.Chests, v => Finder.Chests = v);
        Switch("Shrine Tracers", "icon:flag", "a green line to every shrine you have not used", "self:Light Beam", green, () => Finder.Shrines, v => Finder.Shrines = v);
        Switch("Enemy Glow", "icon:monster", "enemies that glow, so you see them everywhere", "foe", violet, () => Screens.EnemyGlow, v => Screens.EnemyGlow = v);
        Switch("Chest Beams", "icon:chest", "a gold light over every chest", "self:Light Beam", gold, () => Visuals.ChestBeams, v => Visuals.ChestBeams = v);
        Switch("Boss Beam", "icon:portal", "a purple light over the boss shrine", "self:Light Beam", violet, () => Visuals.PortalBeam, v => Visuals.PortalBeam = v);

        section = "World";
        Switch("Game Speed", "icon:clock", "slow motion or fast forward", "run", ice, () => Mods.SpeedOn, v => Mods.SpeedOn = v, Slide(0.25f, 5, 0.25f, () => Mods.GameSpeed, v => Mods.GameSpeed = v, "x{0:0.##}"));
        Switch("Freeze Enemies", "icon:ice_cube", "enemies that stand still", "hit:Snow Hits", ice, () => Mods.FreezeEnemies, v => Mods.FreezeEnemies = v);
        Switch("Stop Spawns", "icon:no_entry", "a map without new enemies", "foe", red, () => Mods.NoSpawns, v => Mods.NoSpawns = v);
        Switch("Stop the Clock", "icon:hourglass", "a stage timer that stands still", "", gold, () => World.StopClock, v => World.StopClock = v);
        Times("More Enemies", "icon:monster", "bigger waves", "foe", violet, EStat.EnemyAmountMultiplier, 1, 10, 1, 3);
        Times("Enemy Size", "icon:ruler", "tiny or giant enemies", "foe", gold, EStat.EnemySizeMultiplier, 0.25f, 5, 0.25f, 2);
        Times("Enemy Speed", "icon:snail", "lazy or crazy enemies", "foe", green, EStat.EnemySpeedMultiplier, 0, 5, 0.25f, 0.5f);
        Times("Enemy Health", "icon:heart", "enemies made of glass, or tanks", "hit:Love Hits", red, EStat.EnemyHpMultiplier, 0.1f, 10, 0.1f, 0.5f);
        Times("Enemy Damage", "icon:mace", "enemies that hit softer or harder", "foe", 0xA8B4C4, EStat.EnemyDamageMultiplier, 0, 10, 0.25f, 0.5f);
        Times("More Elites", "pic:horns_demon", "more elite enemies, with better loot", "foe", red, EStat.EliteSpawnIncrease, 1, 20, 1, 5);
        Times("Difficulty", "icon:gauge", "an easier or a harder game", "foe", orange, EStat.Difficulty, 0, 10, 0.5f, 3);
        Button("Spawn a Horde", "icon:monster", "fifty enemies at once", "foe", violet, () => World.Horde(50));
        Button("Spawn a Boss", "pic:horns_demon", "a boss right in front of you", "foe", red, World.Boss);
        Button("Kill Bosses", "pic:crown_skull", "all bosses dead, nobody else", "kill:Black Hole Kill", violet, World.KillBosses);
        Button("Next Stage", "icon:door", "the next stage right now", "self:Light Beam", ice, Mods.NextStage);

        section = "Troll";
        Show("My Size", "icon:ruler", "a body from ant to giant", "size", gold, () => Troll.Resize, v => Troll.Resize = v, Slide(0.2f, 10, 0.2f, () => Troll.MySize, v => Troll.MySize = v, "x{0:0.#}"));
        Show("Spin Bot", "icon:spinner", "a body that never stops spinning", "spin", blue, () => Troll.Spin, v => Troll.Spin = v, Slide(180, 3600, 180, () => Troll.SpinSpeed, v => Troll.SpinSpeed = v, "{0:0}"));
        Show("Rainbow Me", "icon:rainbow", "a body in all colors", "disco", pink, () => Troll.RainbowMe, v => Troll.RainbowMe = v);
        Show("Pancake Enemies", "icon:pancakes", "enemies that are flat as a pancake", "foe", orange, () => Troll.Pancakes, v => Troll.Pancakes = v, Slide(0.05f, 0.8f, 0.05f, () => Troll.PancakeHeight, v => Troll.PancakeHeight = v, "{0:0%}"));
        Switch("Popcorn Enemies", "icon:popcorn", "enemies that cannot stop jumping", "foe", red, () => Troll.Popcorn, v => Troll.Popcorn = v);
        Show("Meme Words", "icon:speech", "silly words instead of damage numbers", "hit:Bonk Words", ice, () => Troll.MemeWords, v => Troll.MemeWords = v);
        Show("Drunk Camera", "icon:mug", "a camera that had a few too many", "zoom", orange, () => Troll.Drunk, v => Troll.Drunk = v);
        Show("Upside Down", "icon:bat", "a camera that hangs from the ceiling", "zoom", violet, () => Troll.UpsideDown, v => Troll.UpsideDown = v);
        Show("Disco", "icon:disco", "party lights everywhere", "disco", pink, () => Troll.Disco, v => Troll.Disco = v);
        Show("Music Speed", "icon:note", "music like a chipmunk, or very slow", "wear:Music Aura", pink, () => Troll.MusicWarp, v => Troll.MusicWarp = v, Slide(0.4f, 2.5f, 0.1f, () => Troll.MusicSpeed, v => Troll.MusicSpeed = v, "x{0:0.#}"));

        page = "Visuals";
        foreach (var look in Looks.All)
        {
            var l = look; section = l.Group;
            var m = Add(new Module { Name = l.Name, Gets = l.Gets, Icon = l.Picture, Color = l.Color, Look = l, Harmless = true, On = () => l.On, Set = v => Looks.Put(l.Group, v ? l : null) });
            m.Start = false;
        }

        section = "Screen";
        Show("Crosshair", "icon:crosshair", "a crosshair in the middle of the screen", "", red, () => Screens.Crosshair, v => Screens.Crosshair = v);
        Show("Names List", "icon:clipboard", "the names of everything that is on", "", ice, () => Visuals.List, v => Visuals.List = v).Quiet = true;
        Show("Notices", "icon:bell", "a message that names what you switch on or off", "", gold, () => Screens.Notices, v => Screens.Notices = v).Quiet = true;
        Show("Speedometer", "icon:gauge", "your speed on the screen", "fast", green, () => Visuals.Speedo, v => Visuals.Speedo = v);
        Show("FPS Counter", "icon:monitor", "your frames per second on the screen", "", ice, () => Visuals.Fps, v => Visuals.Fps = v);
        Show("Keystrokes", "icon:keycap", "the keys you press on the screen", "run", ice, () => Screens.Keystrokes, v => Screens.Keystrokes = v);
        Show("Watermark", "icon:peak", "the Apex Mods sign in the corner", "", ice, () => Screens.Watermark, v => Screens.Watermark = v);
        Show("Frost Edges", "icon:snowflake", "ice that grows on the edges of the screen", "wear:Frost Aura", ice, () => Screens.Frost, v => Screens.Frost = v);
        Show("Speed Lines", "icon:wind", "wind lines when you are fast", "fast", ice, () => Screens.Lines, v => Screens.Lines = v);
        Show("Cinematic Bars", "icon:clapper", "black bars like in a film", "", 0xA8B4C4, () => Screens.Bars, v => Screens.Bars = v);
        Show("Vivid Colors", "icon:palette", "strong and bright colors", "disco", pink, () => Screens.Mood == 1, v => Screens.Mood = v ? 1 : 0);
        Show("Warm Colors", "icon:sky_sunset", "a warm evening look", "", orange, () => Screens.Mood == 2, v => Screens.Mood = v ? 2 : 0);
        Show("Cold Colors", "icon:peak", "a cold winter look", "", blue, () => Screens.Mood == 3, v => Screens.Mood = v ? 3 : 0);
        Show("Old Film", "icon:clapper", "a black and white film", "", 0xC0C8D0, () => Screens.Mood == 4, v => Screens.Mood = v ? 4 : 0);
        Show("Wide View", "icon:eye", "a wider view, so you see more at once", "zoom", blue, () => Visuals.WideView, v => Visuals.WideView = v, Slide(60, 150, 5, () => Visuals.Fov, v => Visuals.Fov = v, "{0:0}°"));
        Show("Far Camera", "icon:camera", "a camera that is further away", "zoom", ice, () => Visuals.FarCamera, v => Visuals.FarCamera = v, Slide(0.5f, 5, 0.25f, () => Visuals.CameraDistance, v => Visuals.CameraDistance = v, "x{0:0.##}"));
        Show("First Person", "icon:person", "a view through your own eyes", "zoom", blue, () => Visuals.FirstPerson, v => Visuals.FirstPerson = v);
        Show("No Fog", "icon:cloud", "a clear view to the edge of the map", "", ice, () => Visuals.NoFog, v => Visuals.NoFog = v);
        Show("Full Bright", "icon:bulb", "light everywhere, no dark corners", "", gold, () => Visuals.FullBright, v => Visuals.FullBright = v);
        Show("No Damage Numbers", "icon:speech", "a calm screen without damage numbers", "", ice, () => Visuals.NoNumbers, v => Visuals.NoNumbers = v);
        Show("Hide Game HUD", "icon:monitor", "a clean screen for nice pictures", "", ice, () => Visuals.HideHud, v => Visuals.HideHud = v);

        page = "Spawn"; section = "Enemies";
        Setting("How Many", "icon:monster", "this many enemies with one click", violet, Slide(1, 100, 1, () => Spawner.Count, v => Spawner.Count = v));
        Switch("Elites", "pic:horns_demon", "stronger enemies with better loot", "foe", red, () => Spawner.Elites, v => Spawner.Elites = v).AsRow();
        section = "Bosses";
        Setting("How Many Bosses", "pic:crown_skull", "this many bosses with one click", red, Slide(1, 10, 1, () => Spawner.Bosses, v => Spawner.Bosses = v));
        Setting("Boss Size", "icon:ruler", "small bosses or giants", gold, Slide(0.5f, 5, 0.1f, () => Spawner.Size, v => Spawner.Size = v, "x{0:0.0}"));
        section = "Objects";
        Button("Chest", "icon:chest", "a chest in front of you", "self:Coin Burst", gold, () => Spawner.Chest(false));
        Button("Free Chest", "icon:gift", "a chest that costs nothing", "self:Coin Burst", green, () => Spawner.Chest(true));
        Button("Charge Shrine", "icon:shrine", "a shrine you charge by standing in it", "self:Light Beam", ice, Spawner.Thing<ChargeShrine>);
        Button("Greed Shrine", "icon:coin_silver", "more difficulty, but more reward", "self:Light Beam", gold, Spawner.Thing<InteractableShrineGreed>);
        Button("Challenge Shrine", "icon:trophy", "a fight for a reward", "self:Light Beam", violet, Spawner.Thing<InteractableShrineChallenge>);
        Button("Boss Curse", "icon:skull", "one more boss in the boss fight", "self:Light Beam", red, Spawner.Thing<InteractableShrineCursed>);
        Button("Magnet Shrine", "icon:magnet", "a shrine that pulls all XP to you", "self:Light Beam", red, Spawner.Thing<InteractableShrineMagnet>);
        Button("Moai", "icon:mace", "a stone head with an offer for you", "self:Light Beam", 0xA8B4C4, Spawner.Thing<InteractableShrineMoai>);
        Button("Shady Guy", "icon:person", "a dealer who sells items", "self:Coin Burst", violet, Spawner.Thing<InteractableShadyGuy>);
        Button("Microwave", "icon:battery", "a microwave that copies items", "self:Sparks", orange, Spawner.Thing<InteractableMicrowave>);
        Button("Pot", "icon:pot", "a pot to smash", "self:Coin Burst", orange, Spawner.Thing<Assets.Scripts.Inventory__Items__Pickups.Interactables.InteractablePot>);
        Button("Boss Portal", "icon:portal", "the place where you call the boss", "self:Light Beam", violet, Spawner.Thing<InteractableBossSpawner>);
        section = "Power-Ups";
        Button("Drop Nuke", "icon:nuke", "a nuke at your feet", "kill:Firework", orange, () => Mods.Drop(EPickup.Nuke));
        Button("Drop Rage", "icon:chili", "a rage power-up at your feet", "wear:Fire Aura", red, () => Mods.Drop(EPickup.Rage));
        Button("Drop Shield", "icon:shield", "a shield power-up at your feet", "wear:Magic Circle", blue, () => Mods.Drop(EPickup.Shield));
        Button("Drop Magnet", "icon:magnet", "a magnet at your feet", "wear:Star Dust", red, () => Mods.Drop(EPickup.Magnet));
        Button("Drop Stonks", "icon:chart", "a stonks power-up at your feet", "wear:Money Rain", green, () => Mods.Drop(EPickup.Stonks));
        Button("Drop Time Freeze", "icon:clock", "a time freeze at your feet", "hit:Snow Hits", ice, () => Mods.Drop(EPickup.Time));
        Button("Drop Haste", "icon:soda", "a haste power-up at your feet", "fast", blue, () => Mods.Drop(EPickup.Haste));
        Button("Drop Health", "icon:heart", "health at your feet", "wear:Love Aura", red, () => Mods.Drop(EPickup.Health));

        page = "Characters";
        section = "The game's";
        var every = Switch("Every Character", "icon:key", "all characters of the game, your save stays as it is", "self:Confetti Party", gold, () => Roster.Everyone, v => Roster.Everyone = v); every.AsRow(); every.Quiet = true;
        for (int i = 0; i < Models.All.Count; i++)
        {
            int n = i; var c = Models.All[i];
            section = "Ours";
            Show(c.Name, c.Picture, "to play as " + c.Gets, "", c.Light, () => Models.Me == n, v => Models.Me = v ? n : -1).Who = c;
        }
        section = "Enemies";
        for (int i = 0; i < Models.All.Count; i++)
        {
            int n = i; var c = Models.All[i];
            Show(c.Name + " Army", c.Picture, "enemies that all look like " + c.Name, "", c.Light, () => Models.Crowd == n, v => Models.Crowd = v ? n : -1).Who = c;
        }

        page = "Saves"; section = "Ghost mode";
        Show("Ghost Mode", "pic:ghost", "a PC that never sends a score to the leaderboards", "", ice, () => Plugin.GhostMode.Value, v => Plugin.GhostMode.Value = v).Quiet = true;
        Show("Keep Save Clean", "icon:soap", "a save file that stays as it is while you use mods", "", ice, () => Plugin.CleanSave.Value, v => Plugin.CleanSave.Value = v).Quiet = true;
    }

    // ---------- The game's own items ----------

    /// <summary>Once the game has loaded them. Best ones first.</summary>
    public static void AddItems()
    {
        if (itemsAdded || !Art.Ready || DataManager.Instance == null || DataManager.Instance.unsortedItems == null) return;
        itemsAdded = true;
        AddPeople();
        var items = new List<(EItemRarity rarity, Module m)>();
        foreach (var item in DataManager.Instance.unsortedItems)
        {
            var id = item.eItem; var tone = Assets.Scripts.Utility.MyColorUtility.GetItemRarityColor(item.rarity);
            var name = Plain(item.GetName()); if (name == "" || !Letters.Knows(name)) name = Spaced(id.ToString());
            var about = Plain(item.GetDescription()); if (about == "" || !Letters.Knows(about)) about = "One " + name;
            items.Add((item.rarity, new Module
            {
                Page = "Items", Section = Spaced(item.rarity.ToString()), Name = name, Gets = about, Press = () => Mods.GiveItem(id), Photo = item.GetIcon(), Demo = "",
                Color = (int)(tone.r * 255f) << 16 | (int)(tone.g * 255f) << 8 | (int)(tone.b * 255f),
            }));
        }
        items = items.OrderBy(r => r.rarity <= EItemRarity.Legendary ? 3 - (int)r.rarity : 10 + (int)r.rarity).ThenBy(r => r.m.Name, StringComparer.Ordinal).ToList();
        rarities = items.Select(i => i.m.Section).Distinct().Prepend("All").ToArray();
        Add(new Module { Page = "Items", Section = "All", Name = "Get Everything", Gets = "One of every item in the game", Icon = "icon:backpack", Demo = "self:Firework", Color = 0x5FE08A, Press = () => Mods.GiveAll() });
        foreach (var group in items.GroupBy(i => i.rarity))
        {
            var first = group.First().m; var rarity = group.Key;
            Add(new Module { Page = "Items", Section = first.Section, Name = "All " + first.Section, Gets = "One of each item on this tab", Icon = "icon:trophy", Demo = "self:Firework", Color = first.Color, Bundle = true, Press = () => Mods.GiveAll(rarity) });
        }
        foreach (var (_, m) in items) Add(m);
    }

    /// <summary>Without the marks the game uses for colors and icons.</summary>
    static string Plain(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var t = new StringBuilder(); int deep = 0;
        foreach (char c in s) { if (c == '<') deep++; else if (c == '>') deep = Math.Max(0, deep - 1); else if (deep == 0) t.Append(c == '\n' || c == '\r' || c == '\t' ? ' ' : c == '\u2019' ? '\'' : c); }
        return string.Join(" ", t.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    static string Spaced(string s)
    {
        var t = new StringBuilder();
        for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i]) && !char.IsUpper(s[i - 1])) t.Append(' '); t.Append(s[i]); }
        return t.ToString();
    }

    // ---------- Start over ----------

    /// <summary>Every mod off and every slider back where it was. What you wear stays.</summary>
    public static void ResetMods()
    {
        foreach (var m in All)
        {
            if (m.Look != null || m.Page == "Saves" || m.Choice || m.Name == "Every Character") continue;
            if (m.On != null && m.On() != m.Start) m.Set(m.Start);
            if (m.Slider != null) m.Slider.Set(m.Slider.Start);
        }
    }

    // ---------- Favorites ----------

    static readonly HashSet<string> liked = new();
    static string Id(Module m) => m.Page + "/" + m.Section + "/" + m.Name;
    public static void LoadLiked() { liked.Clear(); foreach (var id in Plugin.Favorites.Value.Split('|', StringSplitOptions.RemoveEmptyEntries)) liked.Add(id); foreach (var m in All) m.Liked = liked.Contains(Id(m)); }
    public static void Like(Module m)
    {
        m.Liked = !m.Liked; if (m.Liked) liked.Add(Id(m)); else liked.Remove(Id(m));
        Plugin.Favorites.Value = string.Join("|", liked);
    }

    // ---------- Keys ----------

    public static void LoadKeys(ConfigFile config)
    {
        foreach (var m in All)
        {
            var name = m.Look != null ? m.Look.Group + " " + m.Name : m.Name;
            m.Key = config.Bind("Keys", name.Replace('+', ' ').Replace(',', ' ').Trim(), KeyCode.None, "You get " + m.Gets);
        }
    }

    public static void Tick()
    {
        float dt = Time.unscaledDeltaTime; bool open = Menu.IsOpen, check = Mods.InRun && !Ghost.RunCheated;
        foreach (var m in All)
        {
            if (m.Flash > 0f) m.Flash -= dt;
            if (!open && m.Key != null && m.Key.Value != KeyCode.None && Input.GetKeyDown(m.Key.Value)) m.Use();
            if (check && !m.Harmless && !m.Quiet && m.Active) Ghost.MarkCheated();
        }
    }
}
