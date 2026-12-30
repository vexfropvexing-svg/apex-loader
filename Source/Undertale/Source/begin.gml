// Menu input. Runs before everything else in a frame
var key = keyboard_check_direct(vk_rshift);
var press = key && !shiftheld;
shiftheld = key;
if (press && window_has_focus())
{
    if (global.ax_open == 0 && instance_exists(obj_time) && room > 0)
    {
        ax_open();
    }
    else
    {
        ax_close();
    }
}
if (global.ax_open == 1)
{
    global.ax_t += (1 - global.ax_t) * 0.35;
}
else
{
    global.ax_t += (0 - global.ax_t) * 0.45;
    if (global.ax_t < 0.01) { global.ax_t = 0; }
}
if (global.ax_open == 0 && global.ax_do != "")
{
    var doit = global.ax_do;
    global.ax_do = "";
    ax_run(doit);
}
if (global.ax_open == 0)
{
    exit;
}
global.ax_paget += (1 - global.ax_paget) * 0.3;
var up = keyboard_check(vk_up);
var down = keyboard_check(vk_down);
var left = keyboard_check(vk_left);
var right = keyboard_check(vk_right);
if (up || down || left || right) { global.ax_repeat += 1; } else { global.ax_repeat = 0; }
var go = (global.ax_repeat == 1) || (global.ax_repeat > 9 && (global.ax_repeat % 2) == 0);
var gx = (device_mouse_x_to_gui(0) * 640) / display_get_gui_width();
var gy = (device_mouse_y_to_gui(0) * 480) / display_get_gui_height();
var moved = abs(gx - global.ax_mx) + abs(gy - global.ax_my) > 1;
global.ax_mx = gx;
global.ax_my = gy;
var enter = keyboard_check_pressed(vk_enter);
if (global.ax_typing == 0)
{
    enter = enter || keyboard_check_pressed(ord("Z"));
}
// Search
if (global.ax_typing == 1)
{
    if (string_length(keyboard_string) > 20) { keyboard_string = string_copy(keyboard_string, 1, 20); }
    if (keyboard_string != global.ax_find)
    {
        global.ax_find = keyboard_string;
        global.ax_sel = 0;
        global.ax_scrollto = 0;
        ax_filter();
    }
    if (keyboard_check_pressed(vk_escape))
    {
        ax_tabto(global.ax_tab);
        keyboard_clear(vk_escape);
    }
}
else
{
    if (keyboard_check_pressed(ord("S")))
    {
        global.ax_typing = 1;
        keyboard_string = global.ax_find;
    }
    if (keyboard_check_pressed(ord("F")) && global.ax_vn > 0)
    {
        var i = global.ax_vis[global.ax_sel];
        global.ax_fav[i] = 1 - global.ax_fav[i];
        snd_play(snd_squeak);
        if (global.ax_tab == 0) { ax_filter(); }
    }
    if (keyboard_check_pressed(ord("X")) || keyboard_check_pressed(vk_escape))
    {
        ax_close();
        exit;
    }
    if (keyboard_check_pressed(ord("Q")) || keyboard_check_pressed(vk_pageup)) { ax_tabto(global.ax_tab - 1); snd_play(snd_squeak); }
    if (keyboard_check_pressed(ord("E")) || keyboard_check_pressed(vk_pagedown) || keyboard_check_pressed(vk_tab)) { ax_tabto(global.ax_tab + 1); snd_play(snd_squeak); }
}
var rowh = 30;
if (global.ax_cols == 4) { rowh = 92; }
if (global.ax_vn > 0)
{
    var kind = global.ax_kind[global.ax_vis[global.ax_sel]];
    if (go)
    {
        if (up) { global.ax_sel -= global.ax_cols; }
        if (down) { global.ax_sel += global.ax_cols; }
        if (global.ax_cols > 1)
        {
            if (left) { global.ax_sel -= 1; }
            if (right) { global.ax_sel += 1; }
        }
        else if ((left || right) && (kind == 1 || kind == 3))
        {
            var times = 1;
            if (global.ax_repeat > 60 && global.ax_key[global.ax_vis[global.ax_sel]] == "anysprite") { times = 12; }
            ax_change(global.ax_vis[global.ax_sel], (right - left) * times);
        }
        else if (left || right)
        {
            ax_tabto(global.ax_tab + right - left);
            exit;
        }
        global.ax_sel = clamp(global.ax_sel, 0, global.ax_vn - 1);
        // Keep the picked row in view
        var top = floor(global.ax_sel / global.ax_cols) * rowh;
        if (top < global.ax_scrollto) { global.ax_scrollto = top; }
        if (top + rowh > global.ax_scrollto + 276) { global.ax_scrollto = top + rowh - 276; }
    }
    if (enter) { ax_press(global.ax_vis[global.ax_sel]); }
}
if (global.ax_open == 0) { exit; }
// Mouse
if (mouse_wheel_up()) { global.ax_scrollto -= 46; }
if (mouse_wheel_down()) { global.ax_scrollto += 46; }
var tall = ceil(global.ax_vn / global.ax_cols) * rowh;
global.ax_scrollto = clamp(global.ax_scrollto, 0, max(0, tall - 276));
global.ax_scroll += (global.ax_scrollto - global.ax_scroll) * 0.4;
var click = mouse_check_button_pressed(mb_left);
if (gx > 176 && gx < 606 && gy > 98 && gy < 374 && global.ax_vn > 0)
{
    var at = floor((gy - 98 + global.ax_scroll) / rowh) * global.ax_cols;
    if (global.ax_cols == 4) { at += clamp(floor((gx - 176) / 107), 0, 3); }
    if (at >= 0 && at < global.ax_vn)
    {
        if (moved || click) { global.ax_sel = at; }
        if (click)
        {
            var i = global.ax_vis[at];
            if ((global.ax_kind[i] == 1 || global.ax_kind[i] == 3) && gx < 470) { ax_change(i, -1); snd_play(snd_squeak); }
            else { ax_press(i); }
        }
        if (mouse_check_button_pressed(mb_right))
        {
            var i = global.ax_vis[at];
            global.ax_fav[i] = 1 - global.ax_fav[i];
            snd_play(snd_squeak);
        }
    }
}
else if (click && gx > 34 && gx < 166 && gy > 98 && gy < 98 + (global.ax_tabs * 28))
{
    ax_tabto(floor((gy - 98) / 28));
    snd_play(snd_squeak);
}
else if (click && gx > 400 && gx < 606 && gy > 54 && gy < 84)
{
    global.ax_typing = 1;
    keyboard_string = global.ax_find;
}
else if (click && (gx < 20 || gx > 620 || gy < 30 || gy > 450))
{
    ax_close();
}
