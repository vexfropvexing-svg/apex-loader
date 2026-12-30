// The game plays itself: menu pictures, looks, every place and every fight
t += 1;
var say = "";
if (part != "keys") { window_set_position(-3000, 100); }
if (stage == 0)
{
    if (obj_time.started == 1 && t > 20)
    {
        global.charname = "TEST";
        global.filechoice = 0;
        global.plot = 200;
        global.interact = 0;
        global.lv = 10; global.maxhp = 56; global.hp = 56; global.at = 28; global.df = 12;
        room_goto(room_tundra1);
        stage = 1; t = 0;
        say = "started, rows " + string(global.ax_n);
    }
}
else if (part == "menu")
{
    if (stage == 1 && t == 30)
    {
        with (obj_apex) { ax_tabto(1); ax_open(); }
        global.ax_find = "";
        stage = 2; t = 0; n = 0;
        say = "open, held " + string(ds_list_size(global.ax_held));
    }
    else if (stage == 2)
    {
        // The test object stays awake: it is asked for by the menu to hold still like all others
        if (t == 1) { with (obj_apex) { ax_tabto(other.n); } global.ax_sel = min(2, max(0, global.ax_vn - 1)); }
        if (t == 25) { shot = ("menu_" + string(n) + ".png"); say = "page " + string(n) + " rows " + string(global.ax_vn); n += 1; t = 0; if (n == 11) { stage = 3; } }
    }
    else if (stage == 3)
    {
        if (t == 1) { global.ax_find = "sans"; global.ax_tab = 1; ax_filter(); }
        if (t == 20) { shot = ("menu_search.png"); say = "search rows " + string(global.ax_vn); with (obj_apex) { ax_close(); } global.ax_find = ""; }
        if (t == 40)
        {
            say = "closed, player there " + string(instance_exists(obj_mainchara)) + ", instances " + string(instance_count);
            stage = 4; t = 0;
            ax_set("char", 1); ax_set("trail", 1); ax_set("aura", 1); ax_set("eye", 1); ax_set("weather", 1);
            ax_set("friend1", 2); ax_set("friend2", 3); ax_set("friend3", 19); ax_set("info", 1); ax_set("speed", 2);
        }
    }
    else if (stage == 4)
    {
        if (t < 30) { pr = 1; }
        if (t == 24) { with (obj_apex) { ax_power(1); } }
        if (t == 30) { pr = 0; }
        if (t == 48) { shot = ("look_sans.png"); say = "x " + string(obj_mainchara.x); }
        if (t == 90) { with (obj_apex) { global.ax_wait = 0; ax_power(0); } }
        if (t == 102) { shot = ("look_bones.png"); ax_set("filter", 4); ax_set("vignette", 1); ax_set("weather", 5); ax_set("zoom", 0.5); ax_set("char", 4); ax_set("outline", 1); ax_set("size", 1.5); }
        if (t == 130) { shot = ("look_undyne.png"); global.ax_wait = 0; var x0 = obj_mainchara.x; ax_blink(); say = "blink moved " + string(obj_mainchara.x - x0); }
        if (t == 140)
        {
            ax_set("zoom", 1); ax_set("filter", 0); ax_set("size", 1); ax_set("weather", 0); ax_set("char", 1);
            global.item[0] = 0; ax_run("item:11"); ax_run("stat:gold1000"); ax_run("stat:gear"); ax_love(7);
            say = "item " + string(global.item[0]) + " gold " + string(global.gold) + " weapon " + string(global.weapon) + " lv " + string(global.lv) + " xp " + string(global.xp);
            ax_run("save");
        }
        if (t == 150) { say = "save file " + string(file_exists("file0")); ax_run("slot1save"); global.gold = 5; }
        if (t == 155) { ax_run("slot1load"); }
        if (t == 185) { say = "after loading gold " + string(global.gold) + " player " + string(instance_exists(obj_mainchara)); ax_set("god", 1); global.hp = 1; }
        if (t == 188) { say = "god hp " + string(global.hp); ax_set("god", 0); with (obj_apex) { ax_run("figh:95"); } }
        if (t == 330) { shot = ("fight_sans.png"); say = "in fight " + string(instance_exists(obj_battlecontroller)); ax_set("powers", 1); with (obj_apex) { global.ax_wait = 0; ax_power(1); } }
        if (t == 350) { shot = ("fight_blaster.png"); }
        if (t == 420) { ax_run("winfight"); }
        if (t == 600) { say = "after the fight in " + room_get_name(room); with (obj_apex) { ax_run("song:zz_megalovania"); } }
        if (t == 620) { say = "song plays " + string(audio_is_playing(global.ax_song)); ax_run("song:stop"); say += ", stopped " + string(!audio_is_playing(global.ax_song)) + " END"; }
        if (t == 630) { game_end(); }
    }
}
else if (part == "keys")
{
    // Real keys from outside: only writes down what they do
    window_set_position(200, 150);
    if (seen != global.ax_open) { seen = global.ax_open; say = "menu open " + string(seen); }
    if (good != global.ax_sel) { good = global.ax_sel; say = "row " + string(good); }
    if (n != ax_get("char")) { n = ax_get("char"); say = "character " + string(n); }
    if (t > 600) { say = "END"; game_end(); }
}
else if (part == "hits")
{
    // A blaster has to hurt, one hit has to win, and dying has to be impossible with god mode
    room_speed = 120;
    if (stage == 1 && t == 40) { ax_set("char", 1); ax_run("figh:4"); }
    if (stage == 1 && t == 250) { seen = global.monsterhp[0]; global.ax_wait = 0; ax_power(1); say = "attack from menu " + string(global.ax_hit) + ", monster hp " + string(seen); }
    if (stage == 1 && t == 420) { say = "monster hp " + string(global.monsterhp[0]) + ", still there " + string(global.monster[0]) + ", turn " + string(global.mnfight); }
    if (stage == 1 && t == 1400)
    {
        say = "room " + room_get_name(room) + ", gold " + string(global.gold) + ", in battle " + string(global.inbattle);
        ax_set("god", 1);
        if (instance_exists(obj_mainchara)) { ax_run("figh:22"); } else { ax_run("winfight"); }
    }
    if (stage == 1 && t > 1500) { with (obj_heart) { if ((other.t % 40) == 0) { dmg = 50; scr_damagestandard(0, 0, 0, 0, 0); global.hp -= 60; } } }
    if (stage == 1 && t == 2100) { say = "god mode under fire: hp " + string(global.hp) + " room " + room_get_name(room) + " END"; game_end(); }
    if (stage == 1 && t > 300 && t < 1400 && (t % 25) == 0) { pz = 1; }
    if (stage == 1 && t > 300 && t < 1405 && (t % 25) == 5) { pz = 0; }
}
else if (part == "rooms")
{
    room_speed = 240;
    if (stage == 1 && t > 30) { stage = 2; t = 0; n = 0; }
    if (stage == 2)
    {
        while (n < global.ax_n && string_copy(global.ax_key[n], 1, 5) != "room:") { n += 1; }
        if (n >= global.ax_n) { say = "END"; game_end(); }
        else
        {
            if (t == 1) { say = "to " + global.ax_name[n]; global.interact = 0; global.inbattle = 0; ax_run(global.ax_key[n]); }
            if (t == 40)
            {
                say = "  " + room_get_name(room) + " player " + string(instance_exists(obj_mainchara)) + " interact " + string(global.interact);
                n += 1; t = 0;
            }
        }
    }
}
else if (string_copy(part, 1, 6) == "fights")
{
    room_speed = 240;
    ax_set("god", 1);
    var lane = real(string_copy(part, 7, 1));
    if (stage == 1 && t > 30) { stage = 2; t = 0; n = 0; good = real("0" + environment_get_variable("APEX_FROM")); while (n < global.ax_n && global.ax_key[n] != "figh:" + string(good)) { n += 1; } if (good == 0) { n = 0; } }
    if (stage == 2)
    {
        while (n < global.ax_n && string_copy(global.ax_key[n], 1, 5) != "figh:") { n += 1; }
        if (n < global.ax_n && (n % 4) != lane) { n += 1; t = 0; }
        else if (n >= global.ax_n) { say = "END"; game_end(); }
        else
        {
            if (t == 1)
            {
                say = "fight " + global.ax_key[n] + " " + global.ax_name[n];
                if (!instance_exists(obj_mainchara)) { global.inbattle = 0; room_goto(room_tundra1); t = -30; say = "  back to the start"; }
                else { global.interact = 0; ax_run(global.ax_key[n]); }
            }
            if (t == 230) { say = "  in fight " + string(instance_exists(obj_battlecontroller)) + " heart " + string(instance_exists(obj_heart)) + " monster " + string(global.monster[0]) + " hp " + string(global.monsterhp[0]); ax_run("winfight"); }
            if (t > 240 && (t % 12) == 0) { pz = 1; }
            if (t > 240 && (t % 12) == 4) { pz = 0; }
            if (t == 520) { say = "  back in " + room_get_name(room) + " player " + string(instance_exists(obj_mainchara)) + " inbattle " + string(global.inbattle); n += 1; t = 0; }
        }
    }
}
if (say != "")
{
    var f = file_text_open_append(logname);
    file_text_write_string(f, say);
    file_text_writeln(f);
    file_text_close(f);
}
