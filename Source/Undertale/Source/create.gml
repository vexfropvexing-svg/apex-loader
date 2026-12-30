global.ax_n = 0;
global.ax_map = ds_map_create();
global.ax_chars = 0;
global.ax_tabs = 11;
global.ax_tab = 1;
global.ax_find = "";
global.ax_typing = 0;
global.ax_open = 0;
global.ax_t = 0;
global.ax_paget = 0;
global.ax_sel = 0;
global.ax_vn = 0;
global.ax_cols = 1;
global.ax_scroll = 0;
global.ax_scrollto = 0;
global.ax_hl = 0;
global.ax_tabhl = 0;
global.ax_shot = -1;
global.ax_frost = -1;
global.ax_held = ds_list_create();
global.ax_cursor = cr_none;
global.ax_do = "";
global.ax_toast = "";
global.ax_toastt = 0;
global.ax_jump = 0;
global.ax_jumpv = 0;
global.ax_walk = 0;
global.ax_more = 0;
global.ax_wait = 0;
global.ax_hit = -1;
global.ax_hitt = -1;
global.ax_hitd = 0;
global.ax_song = -1;
global.ax_stream = -1;
global.ax_repeat = 0;
global.ax_mx = 0;
global.ax_my = 0;
global.ax_hp = 0;
global.ax_wasclip = 0;
global.ax_waszoom = 0;
global.ax_follow = -4;
global.ax_wasspeed = 0;
global.ax_shaket = 0;
for (var i = 0; i < 120; i += 1)
{
    global.ax_hx[i] = -999;
    global.ax_hy[i] = -999;
    global.ax_hf[i] = 0;
    global.ax_ha[i] = 0;
    global.ax_wx[i] = random(640);
    global.ax_wy[i] = random(480);
    global.ax_wz[i] = 0.3 + random(0.7);
}
global.ax_sp = 0;
for (var i = 0; i < 160; i += 1) { global.ax_sl[i] = 0; }
global.ax_bn = 0;
for (var i = 0; i < 24; i += 1) { global.ax_bt[i] = 999; }
global.ax_hn = 0;
for (var i = 0; i < 16; i += 1) { global.ax_hhx[i] = -999; global.ax_hhy[i] = -999; }
for (var i = 0; i < 3; i += 1) { global.ax_mhp[i] = 0; }
global.ax_tabname = "Favorites|Play as|Battle|World|Travel|Fights|Items|Stats|Visuals|Music|Saves";

// Everyone you can be. The pictures are the ones already in the game
ax_char("Normal", spr_maincharad, spr_maincharar, spr_maincharau, spr_maincharal, 0.2, 0, spr_knifebullet_AX);
ax_char("Sans", spr_sans_d, spr_sans_r, spr_sans_u, spr_sans_l, 0.2, 0, spr_s_boneloop);
ax_char("Papyrus", spr_papyrus_d, spr_papyrus_r, spr_papyrus_u, spr_papyrus_l, 0.2, 0, spr_s_boneloop);
ax_char("Toriel", spr_toriel_d, spr_toriel_r, spr_toriel_u, spr_toriel_l, 0.2, 0, spr_firebullet);
ax_char("Undyne", spr_undyne_d, spr_undyne_r, spr_undyne_u, spr_undyne_l, 0.2, 0, spr_undynespear);
ax_char("Undyne in armor", spr_undyne_helmet_d, spr_undyne_helmet_r, spr_undyne_helmet_u, spr_undyne_helmet_l, 0.2, 0, spr_undynespear);
ax_char("Alphys", spr_alphys_d, spr_alphys_r, spr_alphys_u, spr_alphys_l, 0.2, 0, spr_stardrop);
ax_char("Asgore", spr_asgore_d, spr_asgore_r, spr_asgore_u, spr_asgore_l, 0.15, 0, spr_firebullet);
ax_char("Asriel", spr_asriel_d, spr_asriel_r, spr_asriel_u, spr_asriel_l, 0.2, 0, spr_stardrop);
ax_char("Chara", spr_charad, spr_charar, spr_charau, spr_charal, 0.2, 0, spr_knifebullet_AX);
ax_char("Flowey", spr_flowey, spr_flowey, spr_flowey, spr_flowey, 0.1, 0, spr_stardrop);
ax_char("Mettaton", spr_mettaton_talk, spr_mettaton_talk, spr_mettaton_silent_behind, spr_mettaton_talk, 0.15, 0, spr_stardrop);
ax_char("Napstablook", spr_napstablook_d, spr_napstablook_r, spr_napstablook_u, spr_napstablook_l, 0.1, 5, spr_stardrop);
ax_char("Muffet", spr_muffet_overworld, spr_muffet_overworld, spr_muffet_overworld, spr_muffet_overworld, 0.2, 0, spr_spiderbullet1);
ax_char("Monster Kid", spr_mkid_d, spr_mkid_r, spr_mkid_u, spr_mkid_l, 0.2, 0, spr_stardrop);
ax_char("Temmie", spr_temmie_l, spr_temmie_r, spr_temmie_r, spr_temmie_l, 0.2, 0, spr_stardrop);
ax_char("Grillby", spr_grillby_d, spr_grillby_r, spr_grillby_u, spr_grillby_l, 0.2, 0, spr_firebullet);
ax_char("Mystery Man", spr_mysteryman, spr_mysteryman, spr_mysteryman, spr_mysteryman, 0.05, 3, spr_s_boneloop);
ax_char("Dark Man", spr_darkman_d, spr_darkman_r, spr_darkman_d, spr_darkman_l, 0.2, 0, spr_s_boneloop);
ax_char("Annoying Dog", spr_tobydogscoot_small, spr_tobydogscoot_small, spr_tobydogscoot_small, spr_tobydogscoot_small, 0.2, 0, spr_s_boneloop);
ax_char("Greater Dog", spr_dogbuttwalk, spr_dogboredwalk, spr_dogbuttwalk, spr_dogboredwalk, 0.2, 0, spr_dogspear);
ax_char("Ice Wolf", spr_icewolf, spr_icewolf, spr_icewolf, spr_icewolf, 0.1, 0, spr_stardrop);
ax_char("Gyftrot", spr_gyftrotnpc, spr_gyftrotnpc, spr_gyftrotnpc, spr_gyftrotnpc, 0.1, 0, spr_stardrop);
ax_char("DJ Napstablook", spr_napstablook_d_headphone, spr_napstablook_r_headphone, spr_napstablook_u_headphone, spr_napstablook_l_headphone, 0.1, 5, spr_stardrop);

var names = "";
for (var i = 0; i < global.ax_chars; i += 1)
{
    ax_add(1, "char:" + string(i), 4, global.ax_cname[i], "Walk around the whole game as this character", 0, 0, 0, 0);
    if (i == 0) { names = "Nobody"; } else { names += "|" + global.ax_cname[i]; }
}
ax_choice(99, "char", "Character", "", names);

ax_add(2, "god", 0, "God mode", "Nothing can take your HP", 0, 0, 1, 1);
ax_add(2, "onehit", 0, "One hit wins", "Your attacks hit for 9999", 0, 0, 1, 1);
ax_add(2, "perfect", 0, "Perfect hits", "Every attack lands right in the middle of the bar", 0, 0, 1, 1);
ax_add(2, "spare", 0, "Everyone can be spared", "Normal monsters are ready to be spared right away", 0, 0, 1, 1);
ax_add(2, "shortturn", 0, "Short enemy turns", "Enemies attack for only a moment", 0, 0, 1, 1);
ax_add(2, "powers", 0, "Special attacks", "B throws your character's attack, G calls two blasters. Works in fights and outside", 1, 0, 1, 1);
ax_add(2, "heart", 1, "Heart speed", "How fast your heart moves in a fight", 1, 0.5, 3, 0.25);
ax_add(2, "goldx", 1, "Gold from fights", "Multiplies the gold you win", 1, 1, 10, 1);
ax_add(2, "expx", 1, "EXP from fights", "Multiplies the EXP you win. EXP changes your ending", 1, 0, 10, 1);
ax_add(2, "winfight", 2, "End this fight now", "The fight is over at once and nobody is hurt", 0, 0, 0, 0);

ax_add(3, "speed", 1, "Walking speed", "Up to six times as fast", 1, 1, 6, 0.5);
ax_add(3, "noclip", 0, "Walk through walls", "Nothing blocks your way", 0, 0, 1, 1);
ax_add(3, "nofight", 0, "No random fights", "Only story fights still start", 0, 0, 1, 1);
ax_add(3, "fast", 0, "Instant text", "Talking shows up all at once", 0, 0, 1, 1);
ax_add(3, "time", 1, "Game speed", "Slow motion or fast forward for the whole game", 1, 0.5, 3, 0.25);
ax_add(3, "zoom", 1, "Camera zoom", "See more of the room or get closer", 1, 0.5, 3, 0.25);
ax_add(3, "blink", 0, "Teleport key", "V jumps you ahead the way you are looking", 1, 0, 1, 1);
ax_add(3, "jump", 0, "Jump key", "J makes you hop", 1, 0, 1, 1);
ax_add(3, "info", 0, "Info bar", "Shows HP, gold, the room and your place in it", 0, 0, 1, 1);
ax_add(3, "unstick", 2, "Get me unstuck", "Lets you move again if a scene got stuck", 0, 0, 0, 0);

//ROOMS
//FIGHTS
//ITEMS

ax_add(7, "love", 1, "LOVE", "Sets your level, with matching HP, attack and EXP. This changes your ending", 0, 0, 20, 1);
ax_add(7, "stat:heal", 2, "Heal to full", "Fills your HP", 0, 0, 0, 0);
ax_add(7, "stat:gear", 2, "Wear the strongest gear", "The best weapon and armor in the game", 0, 0, 0, 0);
ax_add(7, "stat:gold100", 2, "100 more gold", "", 0, 0, 0, 0);
ax_add(7, "stat:gold1000", 2, "1000 more gold", "", 0, 0, 0, 0);
ax_add(7, "stat:goldmax", 2, "9999 gold", "", 0, 0, 0, 0);
ax_add(7, "stat:gold0", 2, "No gold", "", 0, 0, 0, 0);
ax_add(7, "stat:clean", 2, "Clean slate", "LOVE, EXP and the kill count go back to the start", 0, 0, 0, 0);

ax_choice(8, "trail", "Trail", "Pictures of you that fade out behind you", "Off|Accent color|Rainbow|Shadow");
ax_choice(8, "aura", "Aura", "A glow around you", "Off|Accent color|Fire|Deep blue|Gold|Rainbow");
ax_add(8, "eye", 0, "Glowing eye", "One eye burns in the accent color", 0, 0, 1, 1);
ax_add(8, "outline", 0, "Outline", "A thin line around you in the accent color", 0, 0, 1, 1);
ax_add(8, "rainbow", 0, "Rainbow body", "You change color all the time", 0, 0, 1, 1);
ax_add(8, "steps", 0, "Sparkling steps", "Sparks fly where you walk", 0, 0, 1, 1);
ax_choice(8, "weather", "Weather", "Falls over the whole screen", "Off|Snow|Rain|Embers|Petals|Fireflies|Stars");
ax_choice(8, "filter", "Color filter", "Tints the whole screen", "Off|Frost|Blood red|Golden hour|Night|Purple|Disco|Upside-down colors");
ax_add(8, "lines", 0, "Old TV lines", "Thin dark lines over the screen", 0, 0, 1, 1);
ax_add(8, "vignette", 0, "Dark edges", "The corners of the screen fade to black", 0, 0, 1, 1);
ax_choice(8, "soul", "Heart color", "The look of your heart in fights", "Normal|Yellow|Orange|Green|Light blue|Blue|Purple|Rainbow");
ax_add(8, "hearttrail", 0, "Heart trail", "Your heart leaves a trail in fights", 0, 0, 1, 1);
ax_add(8, "sparks", 0, "Hit sparks", "Sparks and a shake when a monster is hit", 1, 0, 1, 1);
ax_add(8, "size", 1, "Your size", "From tiny to giant. Doors still work", 1, 0.5, 4, 0.25);
ax_add(8, "ghost", 1, "See-through", "Lower is more like a ghost", 1, 0.2, 1, 0.1);
ax_add(8, "spin", 0, "Spin", "You turn around like a coin", 0, 0, 1, 1);
ax_add(8, "dance", 0, "Dance", "You sway to the music", 0, 0, 1, 1);
ax_add(8, "flip", 0, "Upside down", "You walk on your head", 0, 0, 1, 1);
ax_choice(8, "friend1", "Friend 1", "Walks behind you", names);
ax_choice(8, "friend2", "Friend 2", "Walks behind the first friend", names);
ax_choice(8, "friend3", "Friend 3", "Walks behind the second friend", names);
ax_add(8, "any", 0, "Be any picture", "Uses the picture picked below, even bosses and objects", 0, 0, 1, 1);
ax_add(8, "anysprite", 1, "Which picture", "All 2583 pictures in the game. Hold right to go faster", 0, 0, 2582, 1);
ax_choice(8, "accent", "Accent color", "For the menu, trails and glows", "Frost|Gold|Red|Purple|Green|Rainbow");

//SONGS

ax_add(10, "save", 2, "Save right here", "Saves the game without a save point", 0, 0, 0, 0);
for (var i = 1; i <= 3; i += 1)
{
    ax_add(10, "slot" + string(i) + "save", 2, "Copy my progress to slot " + string(i), "Keeps a copy of your last save", 0, 0, 0, 0);
    ax_add(10, "slot" + string(i) + "load", 2, "Go back to slot " + string(i), "Replaces your save with the copy", 0, 0, 0, 0);
}
ax_add(10, "slot0load", 2, "Go back to before the mod", "Loads the copy made the first time the mod started", 0, 0, 0, 0);

ax_recall();
if (file_exists("file0") && !file_exists("file0.apex0"))
{
    ax_copyall("", ".apex0");
}
ax_filter();
global.ax_ready = 1;
ax_toast("Apex Mods is on. Press Right Shift for the menu");
global.ax_toastt = 210;
