// Weather, filters, the info bar, messages and the menu, over the whole screen in 640 by 480
var gw = display_get_gui_width();
var gh = display_get_gui_height();
d3d_transform_set_scaling(gw / 640, gh / 480, 1);
var accent = ax_colour();
draw_set_valign(0);
var i, a, c, q;

if (global.ax_open == 0 || global.ax_shot == -1)
{
    if (global.ax_shaket > 0 && instance_exists(obj_battlecontroller))
    {
        // A short flash stands in for a shake in fights, where the camera is fixed
        draw_set_blend_mode(1);
        draw_set_alpha(global.ax_shaket * 0.012);
        draw_set_color(accent);
        draw_rectangle(0, 0, 640, 480, false);
        draw_set_blend_mode(0);
        draw_set_alpha(1);
    }
    var w = ax_get("weather");
    if (w > 0)
    {
        for (i = 0; i < 120; i += 1)
        {
            var z = global.ax_wz[i];
            var px = global.ax_wx[i];
            var py = global.ax_wy[i];
            draw_set_alpha(0.25 + (z * 0.6));
            switch (w)
            {
                case 1: draw_set_color(c_white); draw_rectangle(px, py, px + 1 + (z * 2), py + 1 + (z * 2), false); break;
                case 2: draw_set_alpha(0.15 + (z * 0.35)); draw_set_color(make_color_rgb(150, 190, 255)); draw_line(px, py, px - (3 * z), py + (15 * z)); break;
                case 3: draw_set_color(merge_color(make_color_rgb(255, 70, 20), make_color_rgb(255, 200, 80), z)); draw_rectangle(px, py, px + (z * 3), py + (z * 3), false); break;
                case 4: draw_set_color(make_color_rgb(255, 170, 200)); draw_ellipse(px, py, px + 3 + (z * 4), py + 2 + (z * 2), false); break;
                case 5: if (i < 45) { a = 0.5 + (sin((current_time / 350) + i) * 0.5); draw_set_alpha(a * 0.25); draw_set_color(make_color_rgb(210, 255, 120)); draw_circle(px, py, 6, false); draw_set_alpha(a); draw_circle(px, py, 1.5, false); } break;
                case 6: draw_set_alpha(0.3 + (abs(sin((current_time / 600) + (i * 3))) * 0.7)); draw_set_color(c_white); draw_rectangle(px, py, px + z, py + z, false); break;
            }
        }
        draw_set_alpha(1);
    }
    var fl = ax_get("filter");
    if (fl == 7)
    {
        draw_set_blend_mode_ext(10, 1);
        draw_set_color(c_white);
        draw_rectangle(0, 0, 640, 480, false);
        draw_set_blend_mode(0);
    }
    else if (fl > 0)
    {
        a = 0.22;
        c = make_color_rgb(90, 190, 255);
        if (fl == 2) { c = make_color_rgb(220, 20, 30); }
        if (fl == 3) { c = make_color_rgb(255, 170, 60); }
        if (fl == 4) { c = make_color_rgb(8, 12, 60); a = 0.5; }
        if (fl == 5) { c = make_color_rgb(150, 60, 230); }
        if (fl == 6) { c = make_color_hsv((current_time / 6) % 255, 220, 255); }
        draw_set_alpha(a);
        draw_set_color(c);
        draw_rectangle(0, 0, 640, 480, false);
        draw_set_alpha(1);
    }
    if (ax_get("lines") == 1)
    {
        draw_set_alpha(0.22);
        draw_set_color(c_black);
        for (i = 0; i < 480; i += 4) { draw_rectangle(0, i, 640, i + 1, false); }
        draw_set_alpha(1);
    }
    if (ax_get("vignette") == 1)
    {
        for (i = 0; i < 12; i += 1)
        {
            draw_set_alpha(0.075);
            draw_set_color(c_black);
            q = (12 - i) * 9;
            draw_rectangle(0, 0, 640, q, false);
            draw_rectangle(0, 480 - q, 640, 480, false);
            draw_rectangle(0, 0, q, 480, false);
            draw_rectangle(640 - q, 0, 640, 480, false);
        }
        draw_set_alpha(1);
    }
    if (ax_get("info") == 1)
    {
        draw_set_font(fnt_maintext);
        var line = "HP " + string(global.hp) + "/" + string(global.maxhp) + "   LV " + string(global.lv) + "   Gold " + string(global.gold) + "   " + room_get_name(room) + "   " + string(fps) + " FPS";
        if (instance_exists(obj_mainchara)) { line += "   " + string(round(obj_mainchara.x)) + "," + string(round(obj_mainchara.y)); }
        ax_box(6, 6, 18 + string_width(line), 26, make_color_rgb(10, 18, 32), 0.8, 8);
        ax_text(12, 8, line, c_white, 1, 0);
    }
}

// The menu
var t = global.ax_t;
if (t > 0 && global.ax_frost != -1)
{
    var bg = make_color_rgb(11, 19, 33);
    var side = make_color_rgb(16, 28, 47);
    var row = make_color_rgb(24, 40, 65);
    var dim = make_color_rgb(143, 167, 196);
    if (global.ax_open == 1)
    {
        draw_sprite_stretched_ext(global.ax_shot, 0, 0, 0, 640, 480, c_white, 1);
        texture_set_interpolation(true);
        draw_sprite_stretched_ext(global.ax_frost, 0, 0, 0, 640, 480, make_color_rgb(150, 175, 215), t);
        texture_set_interpolation(false);
    }
    // The panel grows out of its middle
    var grow = 0.94 + (t * 0.06);
    d3d_transform_set_translation(-320, -240, 0);
    d3d_transform_add_scaling(grow, grow, 1);
    d3d_transform_add_translation(320, 240 + ((1 - t) * 14), 0);
    d3d_transform_add_scaling(gw / 640, gh / 480, 1);
    ax_box(17, 27, 623, 457, c_black, 0.35 * t, 22);
    ax_box(20, 30, 620, 450, bg, 0.96 * t, 18);
    ax_box(26, 90, 168, 444, side, 0.9 * t, 14);
    // Mountain mark and name
    draw_set_alpha(t);
    draw_set_color(accent);
    draw_triangle(36, 74, 50, 46, 64, 74, false);
    draw_set_color(bg);
    draw_triangle(43, 75, 50, 61, 57, 75, false);
    draw_set_alpha(1);
    draw_set_font(fnt_main);
    ax_text(74, 46, "Apex Mods", c_white, t, 0);
    // Search box
    var hot = row;
    if (global.ax_typing == 1) { hot = merge_color(row, accent, 0.3); }
    ax_box(400, 52, 608, 80, hot, t, 12);
    draw_set_font(fnt_maintext);
    var what = "Search (S)";
    c = dim;
    if (global.ax_typing == 1 || global.ax_find != "")
    {
        what = global.ax_find;
        c = c_white;
        if (global.ax_typing == 1 && (current_time % 900) < 450) { what += "_"; }
    }
    ax_text(412, 58, what, c, t, 0);
    // Pages
    global.ax_tabhl += (global.ax_tab - global.ax_tabhl) * 0.35;
    if (global.ax_find == "")
    {
        q = 98 + (global.ax_tabhl * 28);
        ax_box(32, q, 162, q + 26, merge_color(side, accent, 0.28), t, 10);
        ax_box(32, q + 5, 35, q + 21, accent, t, 3);
    }
    for (i = 0; i < global.ax_tabs; i += 1)
    {
        c = dim;
        if (i == global.ax_tab && global.ax_find == "") { c = c_white; }
        ax_text(44, 103 + (i * 28), ax_part(global.ax_tabname, i), c, t, 0);
    }
    // Rows
    var slide = (1 - global.ax_paget) * 18;
    var p = t * global.ax_paget;
    if (global.ax_vn == 0)
    {
        var none = "Nothing found. Try another word";
        if (global.ax_find == "" && global.ax_tab == 0) { none = "Press F on any row to keep it here"; }
        ax_text(391, 210, none, dim, p, 1);
    }
    var rowh = 30;
    if (global.ax_cols == 4) { rowh = 92; }
    global.ax_hl += (global.ax_sel - global.ax_hl) * 0.45;
    for (var v = 0; v < global.ax_vn; v += 1)
    {
        var y1 = 98 + (floor(v / global.ax_cols) * rowh) - global.ax_scroll;
        if (y1 > 98 - rowh && y1 < 374)
        {
            i = global.ax_vis[v];
            // Rows fade at both ends of the list instead of being cut
            var f = p * clamp(min((y1 - 98 + 14) / 14, (374 - (y1 + rowh) + 14) / 14), 0, 1);
            var picked = v == global.ax_sel;
            var kind = global.ax_kind[i];
            if (global.ax_cols == 4)
            {
                var x1 = 176 + ((v % 4) * 107) + slide;
                c = row;
                var me = real(string_delete(global.ax_key[i], 1, 5)) == ax_get("char") && ax_get("any") == 0;
                if (picked) { c = merge_color(row, accent, 0.25); }
                ax_box(x1, y1, x1 + 102, y1 + 87, c, f, 12);
                if (me)
                {
                    draw_set_alpha(f);
                    draw_set_color(accent);
                    draw_roundrect_ext(x1, y1, x1 + 102, y1 + 87, 12, 12, true);
                    draw_set_alpha(1);
                }
                var who = real(string_delete(global.ax_key[i], 1, 5));
                var dir = 0;
                var fr = 0;
                if (picked) { dir = floor(current_time / 900) % 4; fr = current_time / 160; }
                var big = min(1.5, 60 / sprite_get_height(ax_sprite(who, dir)), 88 / sprite_get_width(ax_sprite(who, dir)));
                ax_drawchar(who, dir, fr, x1 + 51, y1 + 66, big, 0, c_white, f);
                draw_set_font(fnt_small);
                ax_text(x1 + 51, y1 + 73, global.ax_name[i], c_white, f, 1);
                draw_set_font(fnt_maintext);
            }
            else
            {
                var x1 = 176 + slide;
                c = row;
                if (picked) { c = merge_color(row, accent, 0.25); }
                ax_box(x1, y1, x1 + 424, y1 + 26, c, f, 10);
                if (picked) { ax_box(x1, y1 + 5, x1 + 3, y1 + 21, accent, f, 3); }
                q = x1 + 12;
                if (global.ax_fav[i] == 1)
                {
                    draw_set_alpha(f);
                    draw_sprite_ext(spr_heartsmall, 0, q, y1 + 9, 1, 1, 0, c_white, f);
                    draw_set_alpha(1);
                    q += 15;
                }
                ax_text(q, y1 + 5, global.ax_name[i], c_white, f, 0);
                if (kind == 0)
                {
                    var k = global.ax_anim[i];
                    ax_box(x1 + 380, y1 + 6, x1 + 412, y1 + 20, merge_color(make_color_rgb(50, 70, 100), accent, k), f, 14);
                    draw_set_alpha(f);
                    draw_set_color(c_white);
                    draw_circle(x1 + 387 + (k * 18), y1 + 13, 5, false);
                    draw_set_alpha(1);
                }
                if (kind == 1)
                {
                    var part = (global.ax_val[i] - global.ax_min[i]) / max(0.001, global.ax_max[i] - global.ax_min[i]);
                    ax_box(x1 + 254, y1 + 11, x1 + 354, y1 + 15, make_color_rgb(50, 70, 100), f, 4);
                    ax_box(x1 + 254, y1 + 11, x1 + 256 + (part * 98), y1 + 15, accent, f, 4);
                    draw_set_alpha(f);
                    draw_set_color(c_white);
                    draw_circle(x1 + 255 + (part * 98), y1 + 13, 5, false);
                    draw_set_alpha(1);
                    var val = string(global.ax_val[i]);
                    if (global.ax_step[i] < 1) { val = string_format(global.ax_val[i], 1, 2); }
                    if (global.ax_key[i] == "love" && global.ax_val[i] == 0) { val = "Off"; }
                    ax_text(x1 + 412, y1 + 5, val, c_white, f, 2);
                }
                if (kind == 2) { ax_text(x1 + 412, y1 + 5, ">", accent, f, 2); }
                if (kind == 3) { ax_text(x1 + 412, y1 + 5, "< " + ax_part(global.ax_list[i], global.ax_val[i]) + " >", accent, f, 2); }
                if (kind == 4) { ax_text(x1 + 412, y1 + 5, "Play as", accent, f, 2); }
            }
        }
    }
    // Scroll bar
    var tall = ceil(global.ax_vn / global.ax_cols) * rowh;
    if (tall > 276)
    {
        var len = max(24, (276 * 276) / tall);
        var pos = 98 + ((global.ax_scroll / (tall - 276)) * (276 - len));
        ax_box(608, pos, 611, pos + len, accent, 0.7 * t, 4);
    }
    // What the picked row does, and the keys
    ax_box(176, 380, 608, 418, side, t, 10);
    if (global.ax_vn > 0)
    {
        i = global.ax_vis[global.ax_sel];
        what = global.ax_desc[i];
        if (what == "") { what = global.ax_name[i]; }
        if (global.ax_key[i] == "anysprite")
        {
            what = sprite_get_name(ax_sprite(-1, 0));
            var s = ax_sprite(-1, 0);
            var big = min(2, 34 / max(1, sprite_get_height(s)), 90 / max(1, sprite_get_width(s)));
            draw_sprite_stretched(s, current_time / 150, 510, 382, sprite_get_width(s) * big, sprite_get_height(s) * big);
        }
        draw_set_color(c_white);
        draw_set_alpha(t);
        draw_text_ext(188, 383, what, 16, 400);
        draw_set_alpha(1);
    }
    draw_set_font(fnt_small);
    ax_text(178, 428, "ARROWS OR MOUSE   Z USE   Q E PAGE   F FAVORITE   RIGHT SHIFT CLOSE", dim, t, 0);
    draw_set_font(fnt_maintext);
    d3d_transform_set_scaling(gw / 640, gh / 480, 1);
}
// Short messages
if (global.ax_toastt > 0)
{
    draw_set_font(fnt_maintext);
    a = min(1, global.ax_toastt / 12);
    var tw = string_width(global.ax_toast) + 28;
    var ty = 448 + ((1 - a) * 14);
    if (global.ax_open == 1) { ty = 4; }
    ax_box(320 - (tw / 2), ty, 320 + (tw / 2), ty + 24, make_color_rgb(16, 28, 47), 0.95 * a, 12);
    ax_box(320 - (tw / 2), ty + 6, 323 - (tw / 2), ty + 18, accent, a, 3);
    ax_text(320, ty + 4, global.ax_toast, c_white, a, 1);
}
draw_set_font(fnt_maintext);
draw_set_color(c_white);
draw_set_alpha(1);
draw_set_halign(0);
d3d_transform_set_identity();
