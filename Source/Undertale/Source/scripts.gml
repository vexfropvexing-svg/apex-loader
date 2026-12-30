//# ax_add
// page, key, kind, name, description, start value, min, max, step
// kinds: 0 switch, 1 slider, 2 button, 3 choice (names split by |), 4 character tile
var n = global.ax_n;
global.ax_page[n] = argument0;
global.ax_key[n] = argument1;
global.ax_kind[n] = argument2;
global.ax_name[n] = argument3;
global.ax_desc[n] = argument4;
global.ax_val[n] = argument5;
global.ax_first[n] = argument5;
global.ax_min[n] = argument6;
global.ax_max[n] = argument7;
global.ax_step[n] = argument8;
global.ax_list[n] = "";
global.ax_fav[n] = 0;
global.ax_anim[n] = 0;
ds_map_add(global.ax_map, argument1, n);
global.ax_n = n + 1;
return n;

//# ax_choice
var n = ax_add(argument0, argument1, 3, argument2, argument3, 0, 0, string_count("|", argument4), 1);
global.ax_list[n] = argument4;
return n;

//# ax_part
// Part number argument1 of a text split by |
var s = argument0 + "|";
var k = argument1;
while (k > 0)
{
    s = string_delete(s, 1, string_pos("|", s));
    k -= 1;
}
return string_copy(s, 1, string_pos("|", s) - 1);

//# ax_get
if (!ds_map_exists(global.ax_map, argument0))
{
    return 0;
}
return global.ax_val[ds_map_find_value(global.ax_map, argument0)];

//# ax_set
if (ds_map_exists(global.ax_map, argument0))
{
    global.ax_val[ds_map_find_value(global.ax_map, argument0)] = argument1;
}

//# ax_toast
global.ax_toast = argument0;
global.ax_toastt = 110;

//# ax_char
// name, down, right, up, left, frames per step, height it floats, attack picture
var n = global.ax_chars;
global.ax_cname[n] = argument0;
global.ax_cspr[n, 0] = argument1;
global.ax_cspr[n, 1] = argument2;
global.ax_cspr[n, 2] = argument3;
global.ax_cspr[n, 3] = argument4;
global.ax_cspd[n] = argument5;
global.ax_cfloat[n] = argument6;
global.ax_cshot[n] = argument7;
global.ax_chars = n + 1;

//# ax_spark
// x, y, how many, colour, speed
repeat (argument2)
{
    var k = global.ax_sp;
    var a = random(360);
    var v = argument4 * (0.3 + random(0.7));
    global.ax_sx[k] = argument0;
    global.ax_sy[k] = argument1;
    global.ax_svx[k] = lengthdir_x(v, a);
    global.ax_svy[k] = lengthdir_y(v, a);
    global.ax_sl[k] = 1;
    global.ax_sc[k] = argument3;
    global.ax_sp = (k + 1) % 160;
}

//# ax_colour
// The accent colour picked in the settings
switch (ax_get("accent"))
{
    case 1: return make_color_rgb(255, 214, 92);
    case 2: return make_color_rgb(255, 104, 104);
    case 3: return make_color_rgb(186, 140, 255);
    case 4: return make_color_rgb(110, 235, 160);
    case 5: return make_color_hsv((current_time / 20) % 255, 130, 255);
}
return make_color_rgb(127, 219, 255);

//# ax_sprite
// Picture of character argument0 looking in direction argument1
if (argument0 == -1)
{
    return clamp(round(ax_get("anysprite")), 0, 2582);
}
return global.ax_cspr[argument0, argument1];

//# ax_drawchar
// who, direction, frame, middle x, feet y, size, turn, colour, alpha
var s = ax_sprite(argument0, argument1);
if (!sprite_exists(s))
{
    return 0;
}
var up = 0;
if (argument0 >= 0)
{
    if (global.ax_cfloat[argument0] > 0)
    {
        up = global.ax_cfloat[argument0] + (sin(current_time / 300) * 2);
    }
}
var ss = argument5;
var xs = ss;
if (argument6 == 999)
{
    // Spinning around its own axis
    xs = ss * dcos(current_time / 2);
}
var w = sprite_get_width(s);
var h = sprite_get_height(s);
var turn = argument6;
if (turn == 999)
{
    turn = 0;
}
var ox = (sprite_get_xoffset(s) - (w / 2)) * xs;
var oy = (sprite_get_yoffset(s) - (h / 2)) * ss;
var cx = argument3;
var cy = argument4 - up - ((h / 2) * ss);
draw_sprite_ext(s, floor(argument2) % max(1, sprite_get_number(s)), cx + lengthdir_x(ox, turn) + lengthdir_x(oy, turn - 90), cy + lengthdir_y(ox, turn) + lengthdir_y(oy, turn - 90), xs, ss, turn, argument7, argument8);

//# ax_who
// Who the player is: 0 the normal character, -1 any picture
if (ax_get("any") == 1)
{
    return -1;
}
return ax_get("char");

//# ax_player
// Called by the player's own draw event. Returns 1 when the normal picture should not be drawn
if (!variable_global_exists("ax_ready"))
{
    return 0;
}
var who = ax_who();
var size = ax_get("size");
var fx = x + 10;
var fy = y + 30 - global.ax_jump;
var a = image_alpha * ax_get("ghost");
var col = image_blend;
if (ax_get("rainbow") == 1)
{
    col = make_color_hsv((current_time / 8) % 255, 150, 255);
}
if (room == room_water_waterfall3)
{
    col = c_black;
}
var accent = ax_colour();
var turn = 0;
if (ax_get("spin") == 1)
{
    turn = 999;
}
if (ax_get("flip") == 1)
{
    turn = 180;
}
if (ax_get("dance") == 1)
{
    turn = sin(current_time / 110) * 14;
}
// Friends behind the player
for (var f = 1; f <= 3; f += 1)
{
    var fr = ax_get("friend" + string(f));
    if (fr > 0)
    {
        var k = (global.ax_hp - (f * 9) + 120) % 120;
        if (global.ax_hy[k] <= y)
        {
            ax_drawchar(fr, global.ax_hf[k], global.ax_ha[k], global.ax_hx[k] + 10, global.ax_hy[k] + 30, 1, 0, c_white, image_alpha);
        }
    }
}
// Shadow while jumping
if (global.ax_jump > 1)
{
    draw_set_alpha(0.35);
    draw_set_color(c_black);
    draw_ellipse(fx - 8, y + 26, fx + 8, y + 31, false);
    draw_set_alpha(1);
}
var aura = ax_get("aura");
if (aura > 0)
{
    var ac = accent;
    if (aura == 2) { ac = make_color_rgb(255, 70, 50); }
    if (aura == 3) { ac = make_color_rgb(70, 130, 255); }
    if (aura == 4) { ac = make_color_rgb(255, 210, 70); }
    if (aura == 5) { ac = make_color_hsv((current_time / 10) % 255, 200, 255); }
    draw_set_blend_mode(1);
    for (var q = 3; q >= 1; q -= 1)
    {
        var rr = (12 + (q * 6) + (sin((current_time / 170) + q) * 2)) * size;
        draw_set_alpha(0.16);
        draw_circle_color(fx, fy - 15, rr, ac, c_black, false);
    }
    draw_set_alpha(1);
    draw_set_blend_mode(0);
}
var trail = ax_get("trail");
if (trail > 0)
{
    for (var q = 5; q >= 1; q -= 1)
    {
        var k = (global.ax_hp - (q * 2) + 120) % 120;
        if (abs(global.ax_hx[k] - x) + abs(global.ax_hy[k] - y) > 2)
        {
            var tc = accent;
            if (trail == 2) { tc = make_color_hsv(((current_time / 10) + (q * 30)) % 255, 200, 255); }
            if (trail == 3) { tc = c_black; }
            ax_drawchar(who, global.ax_hf[k], global.ax_ha[k], global.ax_hx[k] + 10, global.ax_hy[k] + 30, size, turn, tc, 0.42 - (q * 0.07));
        }
    }
}
if (inwater == 1 && who == 0 && size == 1 && turn == 0)
{
    return 0;
}
if (inwater == 1 && (image_index == 1 || image_index == 3))
{
    snd_play(snd_splash);
}
if (ax_get("outline") == 1)
{
    d3d_set_fog(true, accent, 0, 0);
    ax_drawchar(who, global.facing, global.ax_walk, fx - 1, fy, size, turn, c_white, a);
    ax_drawchar(who, global.facing, global.ax_walk, fx + 1, fy, size, turn, c_white, a);
    ax_drawchar(who, global.facing, global.ax_walk, fx, fy - 1, size, turn, c_white, a);
    ax_drawchar(who, global.facing, global.ax_walk, fx, fy + 1, size, turn, c_white, a);
    d3d_set_fog(false, c_white, 0, 0);
}
if (who == 0 && size == 1 && turn == 0)
{
    // The game's own picture, so cutscene poses stay right
    draw_sprite_ext(sprite_index, image_index, x, y - global.ax_jump, 1, 1, image_angle, col, a);
}
else
{
    ax_drawchar(who, global.facing, global.ax_walk, fx, fy, size, turn, col, a);
}
if (ax_get("eye") == 1 && global.facing != 2)
{
    var top = fy - (sprite_get_height(ax_sprite(who, global.facing)) * size * 0.68);
    var ex = fx + 4;
    if (global.facing == 3) { ex = fx - 5; }
    draw_set_blend_mode(1);
    draw_set_alpha(0.55 + (random(0.35)));
    draw_circle_color(ex, top, 6, accent, c_black, false);
    draw_set_alpha(1);
    draw_circle_color(ex, top, 2, c_white, accent, false);
    draw_set_blend_mode(0);
}
// Friends in front of the player
for (var f = 1; f <= 3; f += 1)
{
    var fr = ax_get("friend" + string(f));
    if (fr > 0)
    {
        var k = (global.ax_hp - (f * 9) + 120) % 120;
        if (global.ax_hy[k] > y)
        {
            ax_drawchar(fr, global.ax_hf[k], global.ax_ha[k], global.ax_hx[k] + 10, global.ax_hy[k] + 30, 1, 0, c_white, image_alpha);
        }
    }
}
if (inwater == 1)
{
    draw_sprite(spr_waterripple, 0, x, y);
}
return 1;

//# ax_extrasteps
// Runs in the player: the faster walking, in the game's own steps of 3 so doors and walls keep working
if (!variable_global_exists("ax_ready"))
{
    return 0;
}
if (movement != 1 || global.interact != 0)
{
    return 0;
}
var dx = (obj_time.right && !obj_time.left) - obj_time.left;
var dy = (obj_time.down && !obj_time.up) - obj_time.up;
if (dx == 0 && dy == 0)
{
    return 0;
}
global.ax_more += ax_get("speed") - 1;
while (global.ax_more >= 1)
{
    global.ax_more -= 1;
    if (collision_rectangle(bbox_left, bbox_top, bbox_right, bbox_bottom, obj_doorparent, 0, 0) != -4)
    {
        return 0;
    }
    if (dx != 0)
    {
        if (global.phasing == 1 || !ax_wall(x + (dx * 3), y))
        {
            x += dx * 3;
        }
    }
    if (dy != 0)
    {
        if (global.phasing == 1 || !ax_wall(x, y + (dy * 3)))
        {
            y += dy * 3;
        }
    }
}

//# ax_wall
return place_meeting(argument0, argument1, obj_solidparent) || place_meeting(argument0, argument1, obj_solidnpcparent) || place_meeting(argument0, argument1, obj_diagoparent);

//# ax_filter
// Which rows are on the page or match the search
global.ax_vn = 0;
var find = string_lower(global.ax_find);
for (var i = 0; i < global.ax_n; i += 1)
{
    var on = 0;
    if (find != "")
    {
        on = string_pos(find, string_lower(global.ax_name[i])) > 0;
    }
    else if (global.ax_tab == 0)
    {
        on = global.ax_fav[i];
    }
    else
    {
        on = global.ax_page[i] == global.ax_tab;
    }
    if (on)
    {
        global.ax_vis[global.ax_vn] = i;
        global.ax_vn += 1;
    }
}
global.ax_cols = 1;
if (find == "" && global.ax_tab == 1)
{
    global.ax_cols = 4;
}
global.ax_sel = clamp(global.ax_sel, 0, max(0, global.ax_vn - 1));

//# ax_tabto
global.ax_tab = (argument0 + global.ax_tabs) % global.ax_tabs;
global.ax_find = "";
global.ax_typing = 0;
global.ax_sel = 0;
global.ax_scroll = 0;
global.ax_scrollto = 0;
global.ax_paget = 0;
ax_filter();

//# ax_open
if (global.ax_open == 1)
{
    return 0;
}
global.ax_open = 1;
snd_play(snd_squeak);
// A frosted picture of the game stands behind the menu while everything holds still
if (global.ax_shot != -1)
{
    sprite_delete(global.ax_shot);
    sprite_delete(global.ax_frost);
}
var w = surface_get_width(application_surface);
var h = surface_get_height(application_surface);
global.ax_shot = sprite_create_from_surface(application_surface, 0, 0, w, h, false, false, 0, 0);
var small = surface_create(80, 60);
surface_set_target(small);
draw_clear(c_black);
texture_set_interpolation(true);
draw_sprite_stretched(global.ax_shot, 0, 0, 0, 80, 60);
texture_set_interpolation(false);
surface_reset_target();
global.ax_frost = sprite_create_from_surface(small, 0, 0, 80, 60, false, false, 0, 0);
surface_free(small);
ds_list_clear(global.ax_held);
var me = id;
with (all)
{
    if (id != me)
    {
        ds_list_add(global.ax_held, id);
    }
}
instance_deactivate_all(true);
global.ax_cursor = window_get_cursor();
window_set_cursor(cr_default);
keyboard_string = "";
ax_filter();

//# ax_close
if (global.ax_open == 0)
{
    return 0;
}
global.ax_open = 0;
global.ax_typing = 0;
for (var i = 0; i < ds_list_size(global.ax_held); i += 1)
{
    instance_activate_object(ds_list_find_value(global.ax_held, i));
}
ds_list_clear(global.ax_held);
window_set_cursor(global.ax_cursor);
for (var i = 0; i < 3; i += 1)
{
    global.control_state[i] = 1;
    global.control_pressed[i] = 0;
}
keyboard_clear(vk_enter);
keyboard_clear(ord("Z"));
keyboard_clear(ord("X"));
keyboard_clear(vk_escape);
io_clear();
ax_store();

//# ax_store
ini_open("apex_mods.ini");
for (var i = 0; i < global.ax_n; i += 1)
{
    if (global.ax_kind[i] != 2 && global.ax_kind[i] != 4)
    {
        ini_write_real("values", global.ax_key[i], global.ax_val[i]);
    }
    if (global.ax_fav[i] != ini_read_real("favorites", global.ax_key[i], 0))
    {
        ini_write_real("favorites", global.ax_key[i], global.ax_fav[i]);
    }
}
ini_close();

//# ax_recall
ini_open("apex_mods.ini");
for (var i = 0; i < global.ax_n; i += 1)
{
    if (global.ax_kind[i] != 2 && global.ax_kind[i] != 4)
    {
        global.ax_val[i] = clamp(ini_read_real("values", global.ax_key[i], global.ax_val[i]), global.ax_min[i], global.ax_max[i]);
    }
    global.ax_fav[i] = ini_read_real("favorites", global.ax_key[i], global.ax_fav[i]);
}
ini_close();

//# ax_change
// Left or right on a slider or a choice
var i = argument0;
var v = global.ax_val[i] + (argument1 * global.ax_step[i]);
if (global.ax_kind[i] == 3)
{
    var span = global.ax_max[i] + 1;
    v = (v + span) % span;
}
global.ax_val[i] = clamp(v, global.ax_min[i], global.ax_max[i]);
ax_changed(i);

//# ax_changed
var k = global.ax_key[argument0];
if (k == "love" && global.ax_val[argument0] > 0)
{
    ax_love(global.ax_val[argument0]);
}
if (k == "anysprite")
{
    ax_set("any", 1);
}

//# ax_press
// Enter or a click on row argument0
var i = argument0;
var kind = global.ax_kind[i];
if (kind == 0)
{
    global.ax_val[i] = 1 - global.ax_val[i];
    snd_play(snd_squeak);
}
if (kind == 1 || kind == 3)
{
    ax_change(i, 1);
    snd_play(snd_squeak);
}
if (kind == 4)
{
    ax_set("char", real(string_delete(global.ax_key[i], 1, 5)));
    ax_set("any", 0);
    snd_play(snd_select);
    ax_toast("You are now " + global.ax_name[i]);
}
if (kind == 2)
{
    snd_play(snd_select);
    var k = global.ax_key[i];
    // These work on numbers only, so the menu can stay open
    if (string_copy(k, 1, 5) == "item:" || string_copy(k, 1, 5) == "stat:" || string_copy(k, 1, 5) == "song:")
    {
        ax_run(k);
    }
    else
    {
        global.ax_do = k;
        ax_close();
    }
}

//# ax_love
// Sets LOVE with the matching EXP, the way the game counts them itself
var need = "0|10|30|70|120|200|300|500|800|1200|1700|2500|3500|5000|7000|10000|15000|25000|50000|99999";
global.lv = argument0;
global.xp = real(ax_part(need, argument0 - 1));
global.maxhp = 16 + (global.lv * 4);
global.at = 8 + (global.lv * 2);
global.df = 9 + ceil(global.lv / 4);
if (global.lv == 20)
{
    global.maxhp = 99;
    global.at = 99;
    global.df = 99;
}
global.hp = global.maxhp;

//# ax_copyall
// Copies the save files from one name ending to another
var names = "file0|file9|undertale.ini";
var done = 0;
for (var i = 0; i < 3; i += 1)
{
    var a = ax_part(names, i) + argument0;
    var b = ax_part(names, i) + argument1;
    if (file_exists(a))
    {
        if (file_exists(b))
        {
            file_delete(b);
        }
        file_copy(a, b);
        done += 1;
    }
}
return done;

//# ax_run
var k = argument0;
var what = string_copy(k, 1, 5);
var rest = string_delete(k, 1, 5);
var walking = instance_exists(obj_mainchara) && global.inbattle == 0;
if (what == "item:")
{
    for (var i = 0; i < 8; i += 1)
    {
        if (global.item[i] == 0)
        {
            global.item[i] = real(rest);
            ax_toast("Got: " + global.ax_name[ds_map_find_value(global.ax_map, k)]);
            return 1;
        }
    }
    ax_toast("Your bag is full. Use or drop something first");
    return 0;
}
if (what == "song:")
{
    audio_stop_sound(global.ax_song);
    if (global.ax_stream != -1)
    {
        audio_destroy_stream(global.ax_stream);
        global.ax_stream = -1;
    }
    if (rest == "stop")
    {
        audio_resume_sound(global.currentsong);
        ax_toast("Back to the game's music");
        return 1;
    }
    global.ax_stream = audio_create_stream("mus_" + rest + ".ogg");
    global.ax_song = audio_play_sound(global.ax_stream, 90, true);
    if (audio_is_playing(global.currentsong))
    {
        audio_pause_sound(global.currentsong);
    }
    ax_toast("Playing " + global.ax_name[ds_map_find_value(global.ax_map, k)]);
    return 1;
}
if (what == "stat:")
{
    if (rest == "gold100") { global.gold += 100; }
    if (rest == "gold1000") { global.gold += 1000; }
    if (rest == "goldmax") { global.gold = 9999; }
    if (rest == "gold0") { global.gold = 0; }
    if (rest == "heal") { global.hp = global.maxhp; }
    if (rest == "gear")
    {
        global.weapon = 52;
        global.wstrength = 99;
        global.armor = 53;
        global.adef = 99;
    }
    if (rest == "clean")
    {
        global.kills = 0;
        global.flag[202] = 0;
        global.flag[203] = 0;
        global.flag[204] = 0;
        global.flag[205] = 0;
        ax_love(1);
        ax_set("love", 0);
    }
    if (rest == "clearbag")
    {
        for (var i = 0; i < 8; i += 1) { global.item[i] = 0; }
    }
    ax_toast("Done");
    return 1;
}
if (k == "slot1save" || k == "slot2save" || k == "slot3save")
{
    if (ax_copyall("", ".apex" + string_copy(k, 5, 1)) > 0)
    {
        ax_toast("Progress copied to slot " + string_copy(k, 5, 1));
    }
    else
    {
        ax_toast("There is no saved game to copy yet");
    }
    return 1;
}
if (k == "slot1load" || k == "slot2load" || k == "slot3load" || k == "slot0load")
{
    var from = ".apex" + string_copy(k, 5, 1);
    if (!file_exists("file0" + from))
    {
        ax_toast("That slot is empty");
        return 0;
    }
    if (global.inbattle == 1 || !instance_exists(obj_mainchara))
    {
        ax_toast("Walk around in the game first, then load a slot");
        return 0;
    }
    ax_copyall("", ".apexundo");
    ax_copyall(from, "");
    global.filechoice = 0;
    caster_free(all);
    scr_load();
    ax_toast("Slot loaded");
    return 1;
}
if (k == "unstick")
{
    if (walking)
    {
        global.interact = 0;
        global.phasing = 0;
        with (obj_mainchara) { cutscene = 0; uncan = 0; visible = true; }
        ax_toast("You can move again");
    }
    return 1;
}
if (k == "winfight")
{
    if (!instance_exists(obj_battlecontroller))
    {
        ax_toast("You are not in a fight");
        return 0;
    }
    for (var i = 0; i < 3; i += 1)
    {
        if (global.monster[i] == 1)
        {
            global.monster[i] = 0;
            with (global.monsterinstance[i]) { instance_destroy(); }
        }
    }
    with (obj_base_writer) { instance_destroy(); }
    global.myfight = 0;
    global.mnfight = 0;
    ax_toast("Fight over");
    return 1;
}
if (!walking)
{
    ax_toast("Load your game and walk around first");
    return 0;
}
if (global.interact != 0 || instance_exists(obj_battler) || instance_exists(obj_battleblcon))
{
    ax_toast("Finish the talk or scene first");
    return 0;
}
if (k == "save")
{
    scr_save();
    ax_toast("Saved");
    return 1;
}
if (what == "figh:")
{
    global.battlegroup = real(rest);
    global.border = 0;
    global.specialbattle = 0;
    global.flag[15] = 0;
    global.flag[16] = 0;
    global.mercy = 0;
    instance_create(0, 0, obj_battleblcon);
    return 1;
}
if (what == "room:")
{
    room_persistent = false;
    global.entrance = 0;
    global.interact = 0;
    caster_free(all);
    room_goto(real(rest));
    ax_toast(global.ax_name[ds_map_find_value(global.ax_map, k)]);
    return 1;
}

//# ax_blast
// x, y, direction, size, kind (0 blaster, 1 shot), picture, wait before it starts
var n = global.ax_bn;
global.ax_bx[n] = argument0;
global.ax_by[n] = argument1;
global.ax_bd[n] = argument2;
global.ax_bs[n] = argument3;
global.ax_bk[n] = argument4;
global.ax_bp[n] = argument5;
global.ax_bt[n] = -argument6;
global.ax_bn = (n + 1) % 24;

//# ax_power
// 0 the quick attack, 1 the big one
if (global.ax_wait > 0)
{
    return 0;
}
var who = max(0, ax_who());
var shot = global.ax_cshot[who];
if (instance_exists(obj_battlecontroller))
{
    if (global.mnfight != 0 || global.myfight != 0 || !instance_exists(obj_heart))
    {
        return 0;
    }
    var t = -1;
    for (var i = 2; i >= 0; i -= 1)
    {
        if (global.monster[i] == 1) { t = i; }
    }
    if (t == -1)
    {
        return 0;
    }
    var m = global.monsterinstance[t];
    if (!instance_exists(m))
    {
        return 0;
    }
    global.ax_wait = 70;
    global.ax_hit = t;
    global.ax_hitt = 26;
    global.ax_hitd = (global.at + global.wstrength) * (2 + (argument0 * 2));
    if (ax_get("onehit") == 1)
    {
        global.ax_hitd = 9999;
    }
    var mx = m.x + (m.sprite_width / 2);
    var my = m.y + (m.sprite_height / 2);
    with (obj_base_writer) { instance_destroy(); }
    // The turn counts as a normal attack
    global.mytarget = t;
    global.myfight = 1;
    obj_heart.x = -200;
    if (argument0 == 1)
    {
        ax_blast(mx - 130, my - 40, point_direction(mx - 130, my - 40, mx, my), 1.6, 0, spr_gasterblaster, 0);
        ax_blast(mx + 130, my - 40, point_direction(mx + 130, my - 40, mx, my), 1.6, 0, spr_gasterblaster, 5);
        snd_play(mus_sfx_segapower);
    }
    else
    {
        for (var i = 0; i < 6; i += 1)
        {
            var a = i * 60;
            ax_blast(mx + lengthdir_x(120, a), my + lengthdir_y(120, a), a + 180, 1, 1, shot, i * 3);
        }
        snd_play(snd_spearappear);
    }
    return 1;
}
if (!instance_exists(obj_mainchara) || global.interact != 0)
{
    return 0;
}
global.ax_wait = 20;
var px = obj_mainchara.x + 10;
var py = obj_mainchara.y + 12;
var d = 270;
if (global.facing == 1) { d = 0; }
if (global.facing == 2) { d = 90; }
if (global.facing == 3) { d = 180; }
if (argument0 == 1)
{
    global.ax_wait = 45;
    ax_blast(px + lengthdir_x(24, d + 90), py + lengthdir_y(24, d + 90), d, 0.6, 0, spr_gasterblaster, 0);
    ax_blast(px + lengthdir_x(24, d - 90), py + lengthdir_y(24, d - 90), d, 0.6, 0, spr_gasterblaster, 0);
    snd_play(mus_sfx_segapower);
}
else
{
    for (var i = -1; i <= 1; i += 1)
    {
        ax_blast(px + lengthdir_x(14, d) + lengthdir_x(12 * i, d + 90), py + lengthdir_y(14, d) + lengthdir_y(12 * i, d + 90), d, 0.6, 1, shot, (i + 1) * 2);
    }
    snd_play(snd_spearappear);
}
return 1;

//# ax_blink
// Teleports the player a few steps ahead, never into a wall
if (global.ax_wait > 0 || !instance_exists(obj_mainchara) || global.interact != 0 || global.inbattle == 1)
{
    return 0;
}
global.ax_wait = 10;
var accent = ax_colour();
with (obj_mainchara)
{
    ax_spark(x + 10, y + 16, 18, accent, 3);
    var dx = (global.facing == 1) - (global.facing == 3);
    var dy = (global.facing == 0) - (global.facing == 2);
    var best = 0;
    for (var i = 1; i <= 24; i += 1)
    {
        var nx = x + (dx * 3 * i);
        var ny = y + (dy * 3 * i);
        if (nx < 0 || ny < 0 || nx > room_width - 20 || ny > room_height - 30)
        {
            break;
        }
        if (!ax_wall(nx, ny))
        {
            best = i;
        }
        else if (global.phasing == 0)
        {
            break;
        }
    }
    x += dx * 3 * best;
    y += dy * 3 * best;
    ax_spark(x + 10, y + 16, 18, accent, 3);
}
snd_play(snd_noise);
return 1;

//# ax_text
// x, y, text, colour, alpha, how far across it sits (0 left, 1 middle, 2 right)
draw_set_halign(argument5);
draw_set_color(argument3);
draw_set_alpha(argument4);
draw_text(argument0, argument1, argument2);
draw_set_alpha(1);
draw_set_halign(0);

//# ax_box
// x1, y1, x2, y2, colour, alpha, roundness
draw_set_color(argument4);
draw_set_alpha(argument5);
draw_roundrect_ext(argument0, argument1, argument2, argument3, argument6, argument6, false);
draw_set_alpha(1);

//# ax_camera
// Runs in the player right after the game has centered the camera: never past the edge of the room, small rooms sit in the middle
if (!variable_global_exists("ax_ready"))
{
    return 0;
}
if (ax_get("zoom") >= 1 && global.ax_follow != -4)
{
    view_object[0] = global.ax_follow;
    global.ax_follow = -4;
}
if (ax_get("zoom") < 1 && cutscene == 0 && view_wport[0] == 640)
{
    // GameMaker follows the player by itself and would undo this, so it rests while zoomed out
    if (view_object[0] != -4)
    {
        global.ax_follow = view_object[0];
        view_object[0] = -4;
    }
    if (room_width > view_wview[0]) { view_xview[0] = clamp(view_xview[0], 0, room_width - view_wview[0]); } else { view_xview[0] = round((room_width - view_wview[0]) / 2); }
    if (room_height > view_hview[0]) { view_yview[0] = clamp(view_yview[0], 0, room_height - view_hview[0]); } else { view_yview[0] = round((room_height - view_hview[0]) / 2); }
}