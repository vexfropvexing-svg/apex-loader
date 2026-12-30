// Puts Apex Mods into a copy of Undertale 1.08. Run by build.ps1 through UndertaleModCli
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UndertaleModLib.Models;

EnsureDataLoaded();
string here = Environment.GetEnvironmentVariable("APEX_SOURCE");
string test = Environment.GetEnvironmentVariable("APEX_TEST");
string Text(string n) => File.ReadAllText(Path.Combine(here, n));
var english = new Dictionary<string, string>();
foreach (Match m in Regex.Matches(GetDecompiledText("gml_Script_textdata_en"), "\"(item_name_\\d+)\", \"([^\"]*)\"")) english[m.Groups[1].Value] = m.Groups[2].Value;

// Lists that come from the game itself
string Add(int page, string key, string name, string what) => $"ax_add({page}, \"{key}\", 2, \"{name}\", \"{what}\", 0, 0, 0, 0);\n";
var rooms = new StringBuilder(); var fights = new StringBuilder(); var items = new StringBuilder(); var songs = new StringBuilder();
foreach (var l in File.ReadAllLines(Path.Combine(here, "rooms.txt")).Where(l => l.Contains('=')))
{
    var p = l.Split('=', 2); var room = Data.Rooms.ByName(p[0].Trim()) ?? throw new Exception("no room " + p[0]);
    rooms.Append(Add(4, "room:" + Data.Rooms.IndexOf(room), p[1].Trim(), "Takes you there. Story scenes can start, so copy your progress first"));
}
foreach (var l in File.ReadAllLines(Path.Combine(here, "fights.txt")).Where(l => l.Contains('=')))
{
    var p = l.Split('=', 2); fights.Append(Add(5, "figh:" + int.Parse(p[0].Trim()), p[1].Trim(), "Starts this fight right where you stand"));
}
items.Append(Add(6, "stat:clearbag", "Empty my bag", "Throws everything in your bag away"));
for (int i = 1; i <= 64; i++)
    if (i != 27 && (i < 30 || i > 34) && english.TryGetValue("item_name_" + i, out var name)) items.Append(Add(6, "item:" + i, char.ToUpper(name[0]) + name.Substring(1), "Puts one in your bag"));
songs.Append(Add(9, "song:stop", "Stop and play the game's music", "The music of the room comes back"));
foreach (var l in File.ReadAllLines(Path.Combine(here, "songs.txt")).Where(l => l.Contains('=')))
{
    var p = l.Split('=', 2); songs.Append(Add(9, "song:" + p[0].Trim(), p[1].Trim(), "Plays while you walk around"));
}

// A picture for the thrown knife, or the plainest one there is
string knife = new[] { "spr_knifebullet", "spr_realknife", "spr_smallknife", "spr_strike", "spr_heartbullet" }.First(n => Data.Sprites.ByName(n) != null);
string create = Text("create.gml").Replace("spr_knifebullet_AX", knife).Replace("//ROOMS", rooms.ToString()).Replace("//FIGHTS", fights.ToString()).Replace("//ITEMS", items.ToString()).Replace("//SONGS", songs.ToString());
foreach (Match m in Regex.Matches(create + Text("scripts.gml") + Text("world.gml"), @"\bspr_\w+")) if (Data.Sprites.ByName(m.Value) == null) throw new Exception("no sprite " + m.Value);

var apex = new UndertaleGameObject { Name = Data.Strings.MakeString("obj_apex"), Persistent = true, Visible = true, Depth = -100000 };
Data.GameObjects.Add(apex);
var g = new UndertaleModLib.Compiler.CodeImportGroup(Data);
foreach (Match m in Regex.Matches(Text("scripts.gml"), @"^//# (\w+)\r?\n([\s\S]*?)(?=^//# |\z)", RegexOptions.Multiline))
{
    // The names must exist before anything that uses them is compiled
    var code = new UndertaleCode { Name = Data.Strings.MakeString("gml_Script_" + m.Groups[1].Value), LocalsCount = 1 };
    Data.Code.Add(code);
    UndertaleCodeLocals.CreateEmptyEntry(Data, code.Name);
    Data.Scripts.Add(new UndertaleScript { Name = Data.Strings.MakeString(m.Groups[1].Value), Code = code });
    g.QueueReplace(code.Name.Content, m.Groups[2].Value);
}
g.QueueReplace("gml_Object_obj_apex_Create_0", "shiftheld = 0;\n" + create);
g.QueueReplace("gml_Object_obj_apex_Step_1", Text("begin.gml"));
g.QueueReplace("gml_Object_obj_apex_Step_2", Text("end.gml"));
g.QueueReplace("gml_Object_obj_apex_Draw_0", Text("world.gml"));
g.QueueReplace("gml_Object_obj_apex_Draw_64", Text("screen.gml"));

// The few places in the game that have to know about the mod
void Swap(string code, string old, string now)
{
    var t = GetDecompiledText(code).Replace("\r\n", "\n");
    if (t.Split(new[] { old }, StringSplitOptions.None).Length != 2) throw new Exception("not found once in " + code + ": " + old);
    g.QueueReplace(code, t.Replace(old, now));
}
g.QueueAppend("gml_Object_obj_time_Other_2", "instance_create(0, 0, obj_apex);\n" + (test == null ? "" : "instance_create(0, 0, obj_apextest);\n"));
Swap("gml_Script_control_update", "keyboard_check(vk_shift)", "(keyboard_check(vk_shift) && !keyboard_check_direct(vk_rshift))");
g.QueuePrepend("gml_Object_obj_mainchara_Draw_0", "if (ax_player() == 1)\n{\n    exit;\n}\n");
g.QueueAppend("gml_Object_obj_mainchara_Step_0", "ax_extrasteps();\n");
g.QueueAppend("gml_Object_obj_mainchara_Step_2", "ax_camera();\n");
g.QueuePrepend("gml_Script_scr_gameoverb", "if (ax_get(\"god\") == 1)\n{\n    global.hp = global.maxhp;\n    exit;\n}\n");
g.QueuePrepend("gml_Script_scr_damagestandard", "if (ax_get(\"god\") == 1)\n{\n    exit;\n}\n");
g.QueueAppend("gml_Script_scr_attackcalc", "if (ax_get(\"onehit\") == 1)\n{\n    damage = 9999;\n}\n");
g.QueueAppend("gml_Script_scr_mercystandard", "if (ax_get(\"spare\") == 1)\n{\n    mercy = -1;\n}\n");
g.QueuePrepend("gml_Object_obj_targetchoice_Step_0", "if (ax_get(\"perfect\") == 1 && image_speed == 0 && control_check_pressed(0))\n{\n    x = (obj_target.x + (obj_target.sprite_width / 2)) - (sprite_width / 2);\n}\n");
g.QueuePrepend("gml_Object_obj_battlecontroller_Step_0", "if (won == 0 && global.monster[0] == 0 && global.monster[1] == 0 && global.monster[2] == 0)\n{\n    global.goldreward[3] *= ax_get(\"goldx\");\n    global.xpreward[3] *= ax_get(\"expx\");\n}\n");

if (test != null)
{
    // Its own name gives the test its own save folder, far away from the real progress
    Data.GeneralInfo.Name = Data.Strings.MakeString("APEXTEST");
    Data.GameObjects.Add(new UndertaleGameObject { Name = Data.Strings.MakeString("obj_apextest"), Persistent = true, Visible = true, Depth = -100001 });
    g.QueueReplace("gml_Object_obj_apextest_Create_0", Text("test_create.gml"));
    g.QueueReplace("gml_Object_obj_apextest_Step_0", Text("test_step.gml"));
    g.QueueReplace("gml_Object_obj_apextest_Step_1", Text("test_begin.gml"));
    g.QueueReplace("gml_Object_obj_apextest_Draw_64", Text("test_shot.gml"));
    g.QueueAppend("gml_Script_ax_open", "instance_activate_object(obj_apextest);\n");
}
g.Import();
ScriptMessage("Apex Mods is in: " + Data.Scripts.Count + " scripts, " + Data.GameObjects.Count + " objects");
