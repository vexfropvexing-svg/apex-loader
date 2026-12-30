// Effects inside the game world
if (global.ax_open == 1) { exit; }
var accent = ax_colour();
if (ax_get("zoom") < 1 && instance_exists(obj_mainchara))
{
    // Leftover tiles outside the room stay hidden
    draw_set_color(c_black);
    draw_rectangle(-2000, -2000, -1, room_height + 2000, false);
    draw_rectangle(room_width, -2000, room_width + 2000, room_height + 2000, false);
    draw_rectangle(-2000, -2000, room_width + 2000, -1, false);
    draw_rectangle(-2000, room_height, room_width + 2000, room_height + 2000, false);
}
if (instance_exists(obj_heart) && instance_exists(obj_battlecontroller) && obj_heart.x > -100)
{
    var soul = ax_get("soul");
    var s = obj_heart.sprite_index;
    if (soul == 1) { s = spr_heartyellow; }
    if (soul == 2) { s = spr_heartorange; }
    if (soul == 3) { s = spr_heartgreen; }
    if (soul == 4) { s = spr_heartaqua; }
    if (soul == 5) { s = spr_heartblue; }
    if (soul == 6) { s = spr_heartpurple; }
    if (soul == 7)
    {
        var r = floor(current_time / 160) % 6;
        if (r == 0) { s = spr_heart; }
        if (r == 1) { s = spr_heartorange; }
        if (r == 2) { s = spr_heartyellow; }
        if (r == 3) { s = spr_heartgreen; }
        if (r == 4) { s = spr_heartblue; }
        if (r == 5) { s = spr_heartpurple; }
    }
    if (ax_get("hearttrail") == 1)
    {
        for (var q = 8; q >= 1; q -= 1)
        {
            var k = (global.ax_hn - q + 15) % 16;
            draw_sprite_ext(s, 0, global.ax_hhx[k], global.ax_hhy[k], 1, 1, 0, c_white, 0.4 - (q * 0.045));
        }
    }
    if (soul > 0 && obj_heart.visible && obj_heart.image_angle == 0)
    {
        draw_sprite_ext(s, obj_heart.image_index, obj_heart.x, obj_heart.y, 1, 1, 0, c_white, obj_heart.image_alpha);
    }
}
for (var i = 0; i < 24; i += 1)
{
    var t = global.ax_bt[i];
    if (t >= 0 && t < 50)
    {
        var z = global.ax_bs[i];
        var d = global.ax_bd[i];
        var px = global.ax_bx[i];
        var py = global.ax_by[i];
        if (global.ax_bk[i] == 1)
        {
            var a = min(1, t / 5);
            if (t > 26) { a = max(0, 1 - ((t - 26) / 8)); }
            draw_sprite_ext(global.ax_bp[i], floor(t / 3), px, py, z, z, d + 90, c_white, a);
        }
        else
        {
            // Slides in, opens, fires and leaves backwards
            var ease = min(1, t / 12);
            ease = 1 - ((1 - ease) * (1 - ease));
            var back = (1 - ease) * 70;
            if (t > 30) { back = (t - 30) * (t - 30) * 0.5; }
            var bx = px - lengthdir_x(back * z, d);
            var by = py - lengthdir_y(back * z, d);
            if (t >= 16 && t < 40)
            {
                var wide = 15 * z;
                if (t < 20) { wide = wide * ((t - 15) / 5); }
                if (t > 30) { wide = wide * (1 - ((t - 30) / 10)); }
                wide += sin(t) * z;
                var sx = bx + lengthdir_x(20 * z, d);
                var sy = by + lengthdir_y(20 * z, d);
                var ex = sx + lengthdir_x(900, d);
                var ey = sy + lengthdir_y(900, d);
                draw_set_blend_mode(1);
                draw_set_alpha(0.35);
                draw_line_width_color(sx, sy, ex, ey, wide * 3, accent, accent);
                draw_set_blend_mode(0);
                draw_set_alpha(0.95);
                draw_line_width_color(sx, sy, ex, ey, wide * 2, c_white, c_white);
                draw_set_alpha(1);
            }
            var f = 0;
            if (t > 12) { f = min(5, floor((t - 12) / 2) + 1); }
            if (t >= 16) { f = 4 + (floor(t / 2) % 2); }
            draw_sprite_ext(spr_gasterblaster, f, bx, by, z, z, d + 90 + ((1 - ease) * 180), c_white, ease);
        }
    }
}
draw_set_blend_mode(1);
for (var i = 0; i < 160; i += 1)
{
    if (global.ax_sl[i] > 0)
    {
        draw_set_alpha(min(1, global.ax_sl[i] * 1.5));
        draw_circle_color(global.ax_sx[i], global.ax_sy[i], 1 + (global.ax_sl[i] * 1.6), global.ax_sc[i], global.ax_sc[i], false);
    }
}
draw_set_alpha(1);
draw_set_blend_mode(0);
draw_set_color(c_white);
