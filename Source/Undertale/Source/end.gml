// The mods themselves. Runs after the game has moved everything
if (global.ax_toastt > 0) { global.ax_toastt -= 1; }
for (var i = 0; i < global.ax_n; i += 1)
{
    if (global.ax_kind[i] == 0)
    {
        global.ax_anim[i] += (global.ax_val[i] - global.ax_anim[i]) * 0.35;
    }
}
if (global.ax_open == 1) { exit; }
if (global.ax_wait > 0) { global.ax_wait -= 1; }

if (ax_get("god") == 1 && global.hp < global.maxhp) { global.hp = global.maxhp; }
if (ax_get("nofight") == 1) { global.encounter = 0; }

// Game speed, only touched while it is not normal
var sp = ax_get("time");
if (sp != 1)
{
    room_speed = round(30 * sp);
    global.ax_wasspeed = 1;
}
else if (global.ax_wasspeed == 1)
{
    room_speed = 30;
    global.ax_wasspeed = 0;
}
if (ax_get("fast") == 1)
{
    with (obj_base_writer)
    {
        if (halt == 0 && string_length(originalstring) - stringpos > 1) { stringpos = string_length(originalstring) - 1; }
    }
}
if (instance_exists(obj_mainchara))
{
    var here = obj_mainchara.id;
    if (ax_get("noclip") == 1)
    {
        global.phasing = 1;
        global.ax_wasclip = 1;
    }
    else if (global.ax_wasclip == 1)
    {
        global.phasing = 0;
        global.ax_wasclip = 0;
    }
    var walking = here.moving == 1;
    if (walking) { global.ax_walk += global.ax_cspd[max(0, ax_who())]; } else { global.ax_walk = 0; }
    var last = (global.ax_hp + 119) % 120;
    if (abs(global.ax_hx[last] - here.x) > 60 || abs(global.ax_hy[last] - here.y) > 60)
    {
        // A new room or a teleport: friends come along at once
        for (var i = 0; i < 120; i += 1) { global.ax_hx[i] = here.x; global.ax_hy[i] = here.y; global.ax_hf[i] = global.facing; }
    }
    if (global.ax_hx[last] != here.x || global.ax_hy[last] != here.y)
    {
        global.ax_hx[global.ax_hp] = here.x;
        global.ax_hy[global.ax_hp] = here.y;
        global.ax_hf[global.ax_hp] = global.facing;
        global.ax_ha[global.ax_hp] = global.ax_walk;
        global.ax_hp = (global.ax_hp + 1) % 120;
        if (ax_get("steps") == 1) { ax_spark(here.x + 10, here.y + 29, 1, ax_colour(), 1.2); }
    }
    if (ax_get("jump") == 1 && keyboard_check_pressed(ord("J")) && global.ax_jump == 0 && global.interact == 0) { global.ax_jumpv = 4.5; }
    if (ax_get("blink") == 1 && keyboard_check_pressed(ord("V"))) { ax_blink(); }
    global.ax_jump += global.ax_jumpv;
    global.ax_jumpv -= 0.55;
    if (global.ax_jump <= 0) { global.ax_jump = 0; global.ax_jumpv = 0; }
    // Camera
    var z = ax_get("zoom");
    if (z != 1 || global.ax_waszoom == 1)
    {
        if (view_enabled && here.cutscene == 0 && view_wport[0] == 640)
        {
            view_wview[0] = round(320 / z);
            view_hview[0] = round(240 / z);
            view_xview[0] = round((here.x - (view_wview[0] / 2)) + 10);
            view_yview[0] = round((here.y - (view_hview[0] / 2)) + 10);
}
        global.ax_waszoom = (z != 1);
    }
}
if (ax_get("powers") == 1)
{
    if (keyboard_check_pressed(ord("B"))) { ax_power(0); }
    if (keyboard_check_pressed(ord("G"))) { ax_power(1); }
}

// Fights
if (instance_exists(obj_battlecontroller))
{
    var hs = ax_get("heart");
    if (hs != 1) { global.sp = 4 * hs; }
    if (ax_get("shortturn") == 1 && global.mnfight == 2 && global.turntimer > 20) { global.turntimer = 20; }
    if (global.ax_hitt > 0)
    {
        global.ax_hitt -= 1;
        if (global.ax_hitt == 0 && global.monster[global.ax_hit] == 1)
        {
            var m = global.monsterinstance[global.ax_hit];
            if (instance_exists(m))
            {
                global.damage = round(global.ax_hitd);
                m.takedamage = global.damage;
                global.damagetimer = 6;
                global.hurtanim[global.ax_hit] = 1;
                ax_spark(m.x + (m.sprite_width / 2), m.y + (m.sprite_height / 2), 40, ax_colour(), 7);
                global.ax_shaket = 10;
            }
        }
    }
    for (var i = 0; i < 3; i += 1)
    {
        if (global.monsterhp[i] < global.ax_mhp[i] && global.monster[i] == 1 && ax_get("sparks") == 1)
        {
            var m = global.monsterinstance[i];
            if (instance_exists(m))
            {
                ax_spark(m.x + (m.sprite_width / 2), m.y + (m.sprite_height / 2), 24, make_color_rgb(255, 90, 90), 5);
                global.ax_shaket = 6;
            }
        }
        global.ax_mhp[i] = global.monsterhp[i];
    }
    if (instance_exists(obj_heart))
    {
        global.ax_hhx[global.ax_hn] = obj_heart.x;
        global.ax_hhy[global.ax_hn] = obj_heart.y;
        global.ax_hn = (global.ax_hn + 1) % 16;
    }
}
else
{
    global.ax_hitt = -1;
}

// Everything that flies
for (var i = 0; i < 160; i += 1)
{
    if (global.ax_sl[i] > 0)
    {
        global.ax_sx[i] += global.ax_svx[i];
        global.ax_sy[i] += global.ax_svy[i];
        global.ax_svx[i] *= 0.93;
        global.ax_svy[i] = (global.ax_svy[i] * 0.93) + 0.06;
        global.ax_sl[i] -= 0.04;
    }
}
for (var i = 0; i < 24; i += 1)
{
    if (global.ax_bt[i] < 60)
    {
        global.ax_bt[i] += 1;
        if (global.ax_bk[i] == 0 && global.ax_bt[i] == 16)
        {
            snd_play(mus_sfx_rainbowbeam_1);
            global.ax_shaket = 14;
        }
        if (global.ax_bk[i] == 1 && global.ax_bt[i] > 6)
        {
            global.ax_bx[i] += lengthdir_x(9 * global.ax_bs[i], global.ax_bd[i]);
            global.ax_by[i] += lengthdir_y(9 * global.ax_bs[i], global.ax_bd[i]);
        }
    }
}
if (global.ax_shaket > 0) { global.ax_shaket -= 1; }
var wind = ax_get("weather");
if (wind > 0)
{
    for (var i = 0; i < 120; i += 1)
    {
        var z = global.ax_wz[i];
        switch (wind)
        {
            case 1: global.ax_wy[i] += 2.2 * z; global.ax_wx[i] += sin((current_time / 700) + i) * 0.8; break;
            case 2: global.ax_wy[i] += 16 * z; global.ax_wx[i] -= 3 * z; break;
            case 3: global.ax_wy[i] -= 2.4 * z; global.ax_wx[i] += sin((current_time / 400) + i) * 1.4; break;
            case 4: global.ax_wy[i] += 1.8 * z; global.ax_wx[i] += 1.6 * z + sin((current_time / 500) + i); break;
            case 5: global.ax_wy[i] += cos((current_time / 900) + (i * 2)) * 0.9; global.ax_wx[i] += sin((current_time / 1100) + i) * 0.9; break;
            case 6: global.ax_wx[i] -= 0.4 * z; break;
        }
        global.ax_wx[i] = (global.ax_wx[i] + 640) % 640;
        global.ax_wy[i] = (global.ax_wy[i] + 480) % 480;
    }
}
