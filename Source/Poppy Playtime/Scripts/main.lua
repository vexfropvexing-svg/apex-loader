-- APEX for Poppy Playtime (UE4SS v4 Lua mod) - works in any Unreal Engine 4/5 game with a normal player character
-- Right Shift opens the menu until you pick another key; nothing else has a key until you give it one (apex_keys.lua).
-- The look lives in apex_ui.lua, the editor in apex_editor.lua, the console in apex_console.lua, the configs in
-- apex_setups.lua, the Extras app and the hidden codes in apex_extras.lua.
--
-- Everything runs on the game thread through one per-frame loop. The old FlyMod used
-- LoopAsync + RegisterKeyBind, which run Lua on other threads at the same time and crashed.

local UEHelpers = require("UEHelpers")

local MOVE_NONE, MOVE_FALLING, MOVE_FLYING = 0, 3, 5                 -- EMovementMode
local VISIBLE, COLLAPSED, HIT_TEST_INVISIBLE, SELF_HIT_TEST_INVISIBLE = 0, 1, 3, 4 -- ESlateVisibility
local HALIGN_FILL, VALIGN_CENTER = 0, 2
local SIZE_FILL = 1                                                   -- ESlateSizeRule
local SPAWN_ALWAYS, SCALE_MULTIPLY = 1, 1                             -- spawn enums

---------------------------------------------------------------- state
local OPTIONS = {
    flySpeed  = { values = { 600, 1200, 2500, 5000 }, labels = { "Slow", "Normal", "Fast", "Turbo" } },
    runSpeed  = { values = { 1, 1.5, 2, 3, 5, 10 },   labels = { "Normal", "1.5x", "2x", "3x", "5x", "10x" } },
    handSpeed = { values = { 2, 3, 5, 10 },           labels = { "2x", "3x", "5x", "10x" } },
    crouchSpeed = { values = { 1.5, 2, 3, 5 },        labels = { "1.5x", "2x", "3x", "5x" } },
    fov       = { values = { 1, 1.2, 1.4, 0.5 },      labels = { "Normal", "Wide", "Ultra wide", "Zoom" } },
    gameSpeed = { values = { 1, 0.5, 0.25, 2, 4 },    labels = { "Normal", "Slow-mo", "Super slow", "Fast", "Turbo 4x" } },
    theme     = { values = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28 },
                  labels = { "Neon", "Purple", "Blue", "Red", "Gold", "Pink", "Ocean", "Sunset", "Mint",
                             "Ice", "Lava", "Mono", "Rainbow", "Cyberpunk", "Matrix", "Synthwave", "Toxic",
                             "Blood moon", "Hologram", "Aurora", "Plasma", "Nebula", "Solar", "Deep sea", "Prism", "Frost", "Cherry blossom", "Cotton candy" } },
    camSpeed  = { values = { 900, 300, 2500, 6000 },  labels = { "Normal", "Slow", "Fast", "Turbo" } },
    camSmooth = { values = { 9, 40, 2.6 },            labels = { "Smooth", "Snappy", "Cinematic" } },
    size      = { values = { 1, 0.1, 0.25, 0.5, 0.75, 1.5, 2, 3, 5, 10 },
                  labels = { "Normal", "Bug (0.1x)", "Mini (0.25x)", "Tiny (0.5x)", "Small (0.75x)", "Big (1.5x)",
                             "Giant (2x)", "Huge (3x)", "Titan (5x)", "Colossal (10x)" } },
    light     = { values = { 1500, 6000, 25000 },     labels = { "Low", "Medium", "High" } },
    partShape = { values = { 1, 2, 3, 4, 5 },         labels = { "Cube", "Sphere", "Cylinder", "Cone", "Floor tile" } },
    partSize  = { values = { 0.5, 1, 2, 5 },          labels = { "Small", "Normal", "Big", "Huge" } },
    partColor = { values = { 1, 2, 3, 4, 5, 6, 7 },   labels = { "White", "Red", "Green", "Blue", "Yellow", "Purple", "Black" } },
}
local SHAPE_PATHS = { "/Engine/BasicShapes/Cube.Cube", "/Engine/BasicShapes/Sphere.Sphere",
                      "/Engine/BasicShapes/Cylinder.Cylinder", "/Engine/BasicShapes/Cone.Cone",
                      "/Engine/BasicShapes/Plane.Plane" }
local SHAPE_MATERIAL = "/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"

-- Theme colors, same order as OPTIONS.theme. accent = title/ON text/messages, on = enabled button color.
local function rgba(r, g, b, a) return { R = r, G = g, B = b, A = a or 1 } end
local THEMES = {
    { accent = rgba(0.24, 0.92, 0.59), on = rgba(0.04, 0.36, 0.24) },  -- Neon (default)
    { accent = rgba(0.72, 0.48, 1),   on = rgba(0.36, 0.18, 0.6) },
    { accent = rgba(0.3, 0.72, 1),    on = rgba(0.1, 0.34, 0.62) },
    { accent = rgba(1, 0.34, 0.34),   on = rgba(0.58, 0.12, 0.12) },
    { accent = rgba(1, 0.8, 0.25),    on = rgba(0.58, 0.43, 0.06) },
    { accent = rgba(1, 0.46, 0.76),   on = rgba(0.6, 0.2, 0.44) },
    { accent = rgba(0.15, 0.85, 0.85), on = rgba(0.05, 0.42, 0.45) },  -- Ocean
    { accent = rgba(1, 0.55, 0.2),    on = rgba(0.62, 0.26, 0.08) },   -- Sunset
    { accent = rgba(0.55, 1, 0.75),   on = rgba(0.2, 0.52, 0.36) },    -- Mint
    { accent = rgba(0.7, 0.9, 1),     on = rgba(0.3, 0.45, 0.6) },     -- Ice
    { accent = rgba(1, 0.25, 0.05),   on = rgba(0.55, 0.1, 0.02) },    -- Lava
    { accent = rgba(0.92, 0.92, 0.92), on = rgba(0.32, 0.32, 0.34) },  -- Mono
    { accent = rgba(1, 1, 1),         on = rgba(0.4, 0.4, 0.4), rainbow = true }, -- Rainbow (colors cycle)
    { accent = rgba(1, 0.1, 0.75),    on = rgba(0.02, 0.38, 0.55) },   -- Cyberpunk: hot pink on cyan
    { accent = rgba(0.15, 1, 0.2),    on = rgba(0.02, 0.28, 0.04) },   -- Matrix
    { accent = rgba(1, 0.35, 0.85),   on = rgba(0.32, 0.08, 0.55) },   -- Synthwave
    { accent = rgba(0.75, 1, 0),      on = rgba(0.26, 0.4, 0) },       -- Toxic
    { accent = rgba(1, 0.06, 0.06),   on = rgba(0.32, 0.01, 0.03) },   -- Blood moon
    { accent = rgba(0.45, 0.95, 1),   on = rgba(0.1, 0.3, 0.45) },     -- Hologram
    -- living themes: the color drifts between accent and accent2
    { accent = rgba(0.1, 0.95, 1),    accent2 = rgba(0.62, 0.35, 1),  on = rgba(0.12, 0.16, 0.48) },  -- Aurora
    { accent = rgba(1, 0.2, 0.8),     accent2 = rgba(1, 0.55, 0.1),   on = rgba(0.45, 0.08, 0.3) },   -- Plasma
    { accent = rgba(0.6, 0.3, 1),     accent2 = rgba(1, 0.35, 0.75),  on = rgba(0.28, 0.1, 0.5) },    -- Nebula
    { accent = rgba(1, 0.85, 0.15),   accent2 = rgba(1, 0.3, 0.1),    on = rgba(0.5, 0.2, 0.04) },    -- Solar
    { accent = rgba(0.05, 0.9, 0.75), accent2 = rgba(0.15, 0.45, 1),  on = rgba(0.03, 0.25, 0.38) },  -- Deep sea
    { accent = rgba(0.2, 1, 0.95),    accent2 = rgba(1, 0.3, 0.9),    on = rgba(0.2, 0.15, 0.45) },   -- Prism
    -- these have their own backgrounds and something falling through the menu (LOOKS in apex_ui.lua)
    { accent = rgba(0.42, 0.78, 1),   accent2 = rgba(0.75, 0.95, 1),  on = rgba(0.12, 0.3, 0.5), look = "frost" },
    { accent = rgba(1, 0.38, 0.6),    accent2 = rgba(1, 0.62, 0.76),  on = rgba(0.5, 0.14, 0.28), look = "blossom" },
    { accent = rgba(1, 0.45, 0.78),   accent2 = rgba(0.35, 0.74, 1),  on = rgba(0.4, 0.18, 0.42), look = "cotton" },
}
local PART_COLORS = { rgba(0.9, 0.9, 0.9), rgba(0.9, 0.1, 0.1), rgba(0.1, 0.8, 0.2), rgba(0.1, 0.3, 0.95),
                      rgba(1, 0.85, 0.1), rgba(0.55, 0.15, 0.9), rgba(0.03, 0.03, 0.03) }
-- Saved between sessions. UE4SS runs with the ue4ss folder as its working directory.
-- The game runs from Binaries/Win64, and UE4SS keeps mods in ue4ss/Mods there (older UE4SS: Mods).
local MOD_DIR = "Mods/ApexPoppyPlaytime/"
do
    local f = io.open("ue4ss/Mods/ApexPoppyPlaytime/enabled.txt", "r")
    if f then f:close(); MOD_DIR = "ue4ss/Mods/ApexPoppyPlaytime/" end
end
local SETTINGS_FILE = MOD_DIR .. "settings.txt"
local OLD_THEME_FILE = MOD_DIR .. "theme.txt"

local function loadSettings()
    local out = {}
    pcall(function()
        local f = io.open(SETTINGS_FILE, "r")
        if f then
            for line in f:lines() do
                local k, v = line:match("^(%w+)=([%d%.%-]+)$")
                if k then out[k] = tonumber(v) end
            end
            f:close()
        else -- older Apex kept only the theme, in its own file
            f = io.open(OLD_THEME_FILE, "r")
            if f then out.theme = tonumber(f:read("*l")); f:close() end
        end
    end)
    return out
end
local saved = loadSettings()

local DEFAULTS = { morphAnims = true, playAsMode = false, fly = false, noclip = false, flySpeed = 2, runSpeed = 1, fastCrouch = false, crouchSpeed = 2, cheatHud = false,
                   sameSpeedCrouch = false, snail = false, airControl = false, fastSwim = false, superBrakes = false,
                   autoRun = false, parachute = false, fastHands = false, handSpeed = 2, longHands = false,
                   cinematicDOF = false, potatoTex = false, noAA = false, noParticles = false, noVolFog = false,
                   ultraShadows = false, blockyShadows = false, noSSR = false, noLightShafts = false, maxDetail = false,
                   lowDetail = false, noFoliage = false, fpsCap60 = false, fpsCap30 = false, statFps = false,
                   statUnit = false, statGpu = false, darkGamma = false, fineFog = false, superJump = false, airJump = false,
                   lowGrav = false, freecam = false, camSpeed = 1, camSmooth = 1, fov = 1, crosshair = false, gameSpeed = 1,
                   bulletTime = false, size = 1, bhop = false, fullbright = false, walkNoclip = false, cineCam = false,
                   light = 2, editor = false, grid = true, partShape = 1, partSize = 2, partColor = 1,
                   partPhysics = false, god = false, freeze = false, spawnSafe = true,
                   stamina = false, timeStop = false, antiGrav = false,
                   iceSkate = false, stickyFeet = false, spiderWalk = false, bigSteps = false,
                   heavy = false, zeroGrav = false, instantSpeed = false, megaJump = false, jetpack = false,
                   glide = false, bouncy = false, speedometer = false, fps = false, position = false,
                   thirdPerson = false, topDown = false, drunk = false, movieBars = false,
                   hideHands = false, partyLight = false, shrinkMonsters = false, growMonsters = false,
                   slowMonsters = false, noBlur = false, noFog = false, fpsBoost = false,
                   retroPixels = false, sharpen = false, noBloom = false, noShadows = false, cleanScreen = false,
                   farView = false, noAO = false, noFlares = false, brightGamma = false, noDOF = false, mapLights = false, lightsOff = false, maxFps = false }
local function clamp(v, lo, hi) return math.max(lo, math.min(hi, v)) end
local S = { cursor = false, menu = false, tab = 0, teleport = false, -- tab 0 = home screen
            theme = THEMES[saved.theme or 0] and saved.theme or 26, -- Frost
            cute = saved.cute ~= 0,
            menuX = clamp(saved.ox or 0, -3000, 3000), menuY = clamp(saved.oy or 0, -3000, 3000),
            menuScale = clamp(saved.scale or 1, 0.6, 1.8),
            saveSpot = nil, loadSpot = nil, -- spot slot number to save / go to placePart = false, undoPart = false, clearParts = false,
            spawnReq = nil, clearSpawned = false, wakeStatues = false, editDist = 600, editYaw = 0,
            launch = false, removeMonsters = false, teleUp = false, unstuck = false, fullHeal = false,
            shockwave = false, monstersSky = false, goNearest = false, summonNearest = false, partRain = false }
for k, v in pairs(DEFAULTS) do S[k] = v end

local function opt(name) return OPTIONS[name].values[S[name]] end

local function saveSettings()
    pcall(function()
        local f = io.open(SETTINGS_FILE, "w")
        if not f then return end
        f:write(string.format("theme=%d\nox=%d\noy=%d\nscale=%.2f\ncute=%d\n",
                              S.theme, math.floor(S.menuX), math.floor(S.menuY), S.menuScale, S.cute and 1 or 0))
        f:close()
    end)
end

local autoCursor = false -- true when opening the menu is what freed the mouse
local function setMenu(open)
    S.menu = open
    if open and not S.cursor then S.cursor, autoCursor = true, true
    elseif not open and autoCursor then S.cursor, autoCursor = false, false end
end

local function resetAll()
    for k, v in pairs(DEFAULTS) do S[k] = v end
end

local MENU_SIZES = { 0.7, 0.85, 1, 1.15 }
local function nextMenuSize()
    for _, v in ipairs(MENU_SIZES) do
        if v > S.menuScale + 0.05 then return v end
    end
    return MENU_SIZES[1]
end

local TABS = { "Move", "Camera", "World", "Cheats", "Monsters", "Fun", "Editor", "Spawn", "Configs", "Settings", "Play As",
               "Secrets", "Extras" }
local PLAYAS_TAB, SECRETS_TAB = 11, 12
-- Found in each chapter's game files: developer test levels, unfinished "blockout" versions of real levels,
-- and objects with secret in their name. { name, kind, path, info }
local SECRETS = {
    ch1 = {
        { "Leith Pierre tape (the real one)", "video", "Release chp 6.mp4", "Your copy of this tape was renamed to 'Release chp 6' - it is not a Chapter 6 leak." },
        { "Rich Avery tape", "video", "VHS - Rich Avery Conversation (Storage).mp4", "A Chapter 1 tape." },
        { "Scientist tape", "video", "VHS - Scientist (Bridge Area).mp4", "A Chapter 1 tape." },
        { "Stella interview - first version", "video", "VHS - Stella Interview (Machine Room).mp4", "The first version of Stella's tape." },
        { "Stella interview - v2", "video", "VHS - Stella Interview (Machine Room) v2.mp4", "The second version." },
        { "Death screen: \"Lemon?\" (Spanish only)", "video", "Death_ESP\\Death_L_ESP.mp4", "An extra death screen that only exists in Spanish. It just says \"¿Limón?\" - Lemon?" },
    },
    ch2 = {
        { "Message: Nobody is here by choice", "video", "01_nobody_is_here_by_choice.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: You can take it", "video", "02_you_can_take_it.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: You can die later", "video", "03_you_can_die_later.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: This isn't about you", "video", "04_this_isnt_about_you.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: We're almost there", "video", "05_were_almost_there.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: I still have plans for you", "video", "06_i_still_have_plans_for_you.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: We're just getting started", "video", "07_were_just_getting_started.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: There are fates worse than death", "video", "08_there_are_fates_worse_than_death.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: Don't let them near you", "video", "09_dont_let_them_near_you.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: It's not over", "video", "10_its_not_over.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: I never said it would be easy", "video", "11_i_never_said_it_would_be_easy.mp4", "Hidden message video. Watch the very end for the faint line: Get up." },
        { "Message: Symbols (secret code)", "video", "12_symbols.mp4", "Written in symbols - a letter-swap code. Decoded it says THEY'RE HURT HUNGRY. Faint line at the end: GET UP." },
        { "Message: The Prototype has saved us!", "video", "13_the_prototype_has_saved_us.mp4", "Hidden message video. Watch the very end for the faint line: Isn't he wonderful?." },
        { "Message: HE IS LOOSE", "video", "14_he_is_loose.mp4", "Hidden message video. Watch the very end for the faint line: THIS IS AN EMERGENCY LOCKDOWN." },
        { "Message: INNOVATION IS KEY", "video", "15_innovation_is_key.mp4", "Hidden message video. Watch the very end for the faint line: MAY WE FORGET DEATH." },
        { "Green hand demo - FIRST DRAFT", "video", "NewNew_Green_Hand_Demo.mp4", "February 2022 draft with different text (\"At 0, the electricity runs out\", misspells receivers, ends with Thank you)." },
        { "Green hand demo - final", "video", "Green_Hand_Demo.mp4", "The final version, to compare with the first draft." },
        { "Mommy commercial - draft 1", "video", "mommy_commerical.mp4", "March 30, 2022." },
        { "Mommy commercial - draft 2", "video", "new_mommy_commercial.mp4", "March 31, 2022." },
        { "Mommy commercial - final", "video", "Mommy Commercial.mp4", "April 1, 2022 - the only one with the VHS glitch effect." },
        { "Ch1 GrabPack video - early draft", "video", "GrabPack Intro.mp4", "July 2021, kept inside Chapter 2's files." },
        { "Ch1 GrabPack video - final", "video", "GrabpackVideoFinal.mp4", "August 2021." },
        { "Manager tape", "video", "manager_VHS.mp4", "A Chapter 2 tape." },
        { "Jimmy Roth tape", "video", "Jimmy Roth Tape.mp4", "A Chapter 2 tape." },
        { "Marcus Brickley tape", "video", "Marcus Brickley Tape.mp4", "A Chapter 2 tape." },
        { "Elliot Ludwig biography tape", "video", "Elliot Ludwig Biography Tape.mp4", "A Chapter 2 tape." },
        { "Scientist tape (Ch2)", "video", "Scientist VHS.mp4", "Chapter 2's scientist tape." },
        { "Rich tape (Ch2)", "video", "Rich VHS.mp4", "Chapter 2's Rich tape." },
    },
    ch3 = {
        { "Dev Notes level", "map", "/Game/Maps/Dev/Dev_Notes", "A developer level called Dev_Notes." },
        { "Dome (debug version)", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Environment_debug", "The Dome's debug copy." },
        { "Gas zone VFX debug", "map", "/Game/Maps/GasProductionZone/Sublevel/MP_GasProduction_VFX_Debug", "Where the gas effects were tested." },
        { "Gas zone blockout (proto 3)", "map", "/Game/Maps/Blockouts/02_GasProductionZone/Proto3/2_Blockout_GasProductionZone_Proto3", "An early grey-box version of the gas zone." },
        { "Dream One blockout (archived)", "map", "/Game/Maps/ARCHIVE/DreamOne/MP_DreamOne_Blockout", "From the developers' ARCHIVE folder." },
        { "Intro tunnels blockout (archived)", "map", "/Game/Maps/ARCHIVE/IntroTunnels/MP_IntroTunnels_Blockout", "From the ARCHIVE folder." },
        { "Final encounter blockout", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Blockout", "Grey-box version of the ending." },
        { "CatNap hidden pose (model)", "mesh", "/Game/World/Environment/Assets/Kits/DomePark/Models/SM_CatNapHiddenPose", "A model named 'hidden pose'. Places it with the editor." },
        { "Secret moving panel", "bp", "/Game/Maps/Blockouts/Blockout_Blueprints/Blockout_SecretMovingPanel_BP", "A blockout secret panel." },
        { "Dream 1 (developer map)", "map", "/Game/Developers/Isaac/Dream1", "A developer's own early dream level." },
        { "Old CatNap (version 2)", "bp", "/Game/Developers/MichaelBaldridge/FX/Blueprints/BP_NappyCatVersion2", "An older CatNap from an artist's test folder." },
        { "CatNap encounter manager", "bp", "/Game/Developers/Daniel/FinalEncounter/Blueprints/BP_NappyCatEncounterManager", "A developer's version of the final fight's controller." },
        { "Target dummy", "bp", "/Game/Developers/Daniel/L_PuzzleTesting_BPS/BP_TargetDummy", "Used to test puzzles." },
        { "Developer turret", "bp", "/Game/Developers/Ben/BP_Turret", "A test turret from a developer's folder." },
        { "Developer hoist", "bp", "/Game/Developers/Ben/BP_Hoist", "A test lifting machine." },
        { "Instant respawn point", "bp", "/Game/Developers/Ben/BP_InstantRespawn", "A developer testing tool." },
        { "Broken toy shelf", "bp", "/Game/Developers/Daniel/School/BP_BrokenToyShelf", "A school prop from a developer's folder." },
        { "Small torch ammo box", "bp", "/Game/Developers/pascu/BP_SmolTorchAmmoBox", "From an unused torch prototype." },
        { "Prototype statue", "mesh", "/Game/World/Environment/Assets/Kits/Statue/SM_PrototypeStatue", "A statue of the Prototype hidden in the statue kit. Places it with the editor." },
        { "Roman Candle (test weapon)", "bp", "/Game/Blueprints/Pawn/Prototypes/RomanCandle/BP_Proto_RomanCandle", "A firework weapon from the developers' prototype folder, with its own test character." },
        { "Wired hand (dev prototype)", "bp", "/Game/Developers/pablo/Prototypes/Wire/BP_DreamWiredHand", "A GrabPack hand with a wire, from a developer's prototype folder." },
        { "Swing handle (prototype)", "bp", "/Game/Blueprints/Pawn/Prototypes/Generic/BP_SwingHandle", "A handle for swinging that was being prototyped." },
        { "DogDay jumpscare", "bp", "/Game/Blueprints/Jumpscares/BP_Jumpscare_FurDogDay", "The jumpscare actor for DogDay. Turn on God mode first." },
        { "CatNap jumpscare", "bp", "/Game/Blueprints/Jumpscares/BP_Jumpscare_FurNappyCat", "The jumpscare actor for CatNap. Turn on God mode first." },
        { "Nightmare Huggy jumpscare", "bp", "/Game/Blueprints/Jumpscares/BP_Jumpscare_FurNightmareHuggy", "The jumpscare actor for Nightmare Huggy. Turn on God mode first." },
        { "VHS tape", "bp", "/Game/Blueprints/GameAssets/VHS/BP_VHS_Tape", "A VHS tape pickup. The game also has a developer test tape file (FMS_VHS_Test)." },
        { "Old Dome (archived)", "map", "/Game/Maps/ARCHIVE/TheDome/MP_Dome_Environment", "An older version of the Dome kept in the ARCHIVE folder." },
        { "Gas zone prototype 3 (gameplay)", "map", "/Game/Maps/Blockouts/02_GasProductionZone/Proto3/1_Functionality_GasProductionZone_Proto3", "The gameplay layer of the gas zone's third prototype." },
        { "Home Sweet Home room in Dream One", "map", "/Game/Maps/DreamOne/Sublevels/MP_HomeSweetHome_Sub1_DreamOne", "A Home Sweet Home room copied into the dream level." },
        { "Shader warm-up level", "map", "/Game/Maps/Menus/ShaderCompilation/Level_ShaderCompilation", "A hidden level the game uses to prepare graphics." },
        { "Secret Vent Boys scene", "seq", "/Game/Animation/Cinematics/HomeSweetHome/LS_HomeSweetHome_NappyCat_06SecretVentBoys", "A CatNap scene named 'Secret Vent Boys'.", "/Game/Maps/HomeSweetHome/MP_HomeSweetHome_Main" },
        { "Hidden door (Home Sweet Home)", "mesh", "/Game/World/Environment/Assets/Kits/HomeSweetHomeWalls/Models/SM_HSH_HiddenDoor_2x4m", "A hidden door model." },
        { "Secret moving panel", "bp", "/Game/Blueprints/GameAssets/Generic/BP_SecretMovingPanel", "A wall panel that slides away." },
        { "Old power receiver (LEGACY)", "bp", "/Game/Blueprints/GameAssets/EnhancedElectrical/BP_EnhancedElectricalReceiver_LEGACY", "An old version of the power receiver marked LEGACY." },
        { "Book test model", "mesh", "/Game/World/Environment/Assets/Kits/Books/Models/SM_BookTest", "A test book." },
        { "Ch1 hub: Huggy statue pedestal", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_HuggyPedestal", "Chapter 1's hub, rebuilt inside Chapter 3's files." },
        { "Ch1 hub: Playtime sign", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_CHP1Hub_PlaytimeSign", "The big Playtime Co. sign from Chapter 1's hub." },
        { "Ch1 hub: Huggy sign", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_HuggySign", "The Huggy sign from Chapter 1's hub." },
        { "Ch1 hub: Huggy cutout", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_Cutout_Huggy_A", "A cardboard Huggy cutout from Chapter 1's hub." },
        { "Ch1 hub: Huggy toybox", "bp", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/BP_Toybox_Huggy", "A Huggy toybox from Chapter 1's hub." },
        { "Ch1 hub: Huggy toy", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_ToyHuggy_A", "A small Huggy toy." },
        { "Ch1 hub: Testing sign", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_SignTesting", "The 'Testing' wing sign." },
        { "Ch1 hub: door", "bp", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/BP_CHP1Hub_Door", "A Chapter 1 hub door." },
        { "Chapter 2 trailer (hidden in Ch3)", "video", "Chapter 2 Trailer FINAL.mp4", "The full Chapter 2 trailer, left in Chapter 3's video folder." },
        { "Loading zone: bridge to Playhouse", "map", "/Game/Maps/LoadingZones/LVL_Load_BridgeToPlayhouse", "A hidden in-between area that loads the next level." },
        { "Loading zone: school to bridge", "map", "/Game/Maps/LoadingZones/LVL_Load_SchoolToBridge", "A hidden in-between area." },
        { "Loading zone: Playhouse to Dome", "map", "/Game/Maps/LoadingZones/LVL_Load_PlayHouseToDome", "A hidden in-between area." },
        { "Transition: Dome to gas zone", "map", "/Game/Maps/LoadingZones/MP_Transistion_DometoGPZ", "The tunnel between the Dome and the gas zone." },
        { "Post-process level", "map", "/Game/Maps/Persistents/PersistentPostProcess", "The level that holds the chapter's whole look." },
        { "Limon (the lemon!)", "bp", "/Game/Developers/Tobias/Blueprints/BP_Limon", "A developer's 'Limon' - the same lemon joke as Chapter 1's Spanish death screen. Chapter 5 even has a golden Limon trophy." },
        { "Limon model", "mesh", "/Game/Developers/Tobias/Meshes/SM_Limon", "The Limon model on its own." },
        { "KitMate (dev model)", "mesh", "/Game/Developers/Tobias/Meshes/SM_KitMate", "A model from the same developer's folder as Limon." },
        { "Poppy statue", "mesh", "/Game/World/Environment/Assets/Hero/PoppyFountain/Models/SM_PoppyStatue", "The statue from Poppy's fountain." },
        { "Broken bear statue", "mesh", "/Game/World/Environment/Assets/Gameplay/Statue/Models/SM_BearStatue_Broken", "A broken statue." },
        { "Dome statue: bear", "mesh", "/Game/World/Environment/Assets/Hero/DomeCenter/Models/SM_DomeStatue_Bear", "One of the Dome's animal statues." },
        { "Dome statue: cat", "mesh", "/Game/World/Environment/Assets/Hero/DomeCenter/Models/SM_DomeStatue_Cat", "One of the Dome's animal statues." },
        { "Dome statue: unicorn", "mesh", "/Game/World/Environment/Assets/Hero/DomeCenter/Models/SM_DomeStatue_Unicorn", "One of the Dome's animal statues." },
        { "Cutout: Mommy", "bp", "/Game/Blueprints/GameAssets/CharacterCutouts/BP_Cutout_Mommy", "A cardboard cutout." },
        { "Cutout: Daddy", "bp", "/Game/Blueprints/GameAssets/CharacterCutouts/BP_Cutout_Daddy", "A cardboard cutout." },
        { "Cutout: Teacher", "bp", "/Game/Blueprints/GameAssets/CharacterCutouts/BP_Cutout_Teacher", "A cardboard cutout." },
        { "Cutout: DogDay", "bp", "/Game/Blueprints/GameAssets/CharacterCutouts/BP_Cutout_DogDay", "A cardboard cutout." },
        { "Ch1 hub: Bron cutout", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_Cutout_Bron", "From the rebuilt Chapter 1 hub." },
        { "Ch1 hub: Catbee cutout", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_Cutout_Catbee", "From the rebuilt Chapter 1 hub." },
        { "Ch1 hub: Boogie Bot cutout", "mesh", "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/SM_Cutout_BoogieBot", "From the rebuilt Chapter 1 hub." },
        { "Wire prototype model", "mesh", "/Game/Developers/pablo/Prototypes/Wire/SM_WireProto", "A developer's test model for the wire hand." },
        { "Dev map: Final fight, all lights OFF", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Lighting_ALL_OFF", "One of five lighting states the developers built for the CatNap fight. This one is pitch black." },
        { "Dev map: Final fight, all lights ON", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Lighting_ALL_ON", "The CatNap arena with every light on - you never see it like this in the game." },
        { "Dev map: CatNap death lighting", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Lighting_CatNap_Death", "Its own lighting just for the moment CatNap dies." },
        { "Dev map: Perimeter off, panic room off", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Lighting_Perimeter_OFF_PanicRoom_OFF", "A lighting test for the panic room area." },
        { "Dev map: Perimeter off, panic room on", "map", "/Game/Maps/FinalEncounter/Sublevels/MP_FinalEncounter_Lighting_Perimeter_OFF_PanicRoom_ON", "Only the panic room lit - a mood the developers tried out." },
        { "Dev map: Dome at night", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Lighting_Night", "Playcare's Dome has six lighting versions. This is night." },
        { "Dev map: Dome at sunset", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Lighting_Sunset", "The Dome lit like a sunset. Never used in the story." },
        { "Dev map: Dome 'Ligthing' Day", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Ligthing_Day", "The developers spelled Lighting wrong in this file name - it shipped that way." },
        { "Dev map: Dome lights off", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Lighting_Off", "The Dome with the power cut." },
        { "Dev map: Dome outside", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Lighting_Outside", "Lighting for outside the Dome." },
        { "Dev map: Dome fog", "map", "/Game/Maps/TheDome/Sublevels/MP_Dome_Lighting_TransitionalFog", "The red smoke fog version of the Dome." },
        { "Dev map: Gas zone lights-off sequence 1", "map", "/Game/Maps/GasProductionZone/Sublevel/MP_GasProductionZone_Lighting_OFF_Sequence1", "The gas zone during a blackout scene." },
        { "Dev map: Gas zone lights-off sequence 2", "map", "/Game/Maps/GasProductionZone/Sublevel/MP_GasProductionZone_Lighting_OFF_Sequence2", "A second blackout version." },
        { "Dev map: Gas zone elevator (final)", "map", "/Game/Maps/GasProductionZone/Sublevel/MP_GasProductionZone_Elevator1_Final", "Named 'Final', so there was an older elevator." },
        { "Dev map: Gas zone elevator (old)", "map", "/Game/Maps/GasProductionZone/Sublevel/MP_GasProductionZone_Elevator", "The elevator before the 'Final' one." },
        { "Dev map: 'Transistion' Dome to gas zone", "map", "/Game/Maps/LoadingZones/MP_Transistion_DometoGPZ1_GPZ", "Another developer typo that shipped: Transistion." },
        { "ARCHIVED: Dream One (empty)", "map", "/Game/Maps/ARCHIVE/DreamOne/MP_DreamOne_Null", "From a folder called ARCHIVE - an old version of the first nightmare." },
        { "ARCHIVED: Home Sweet Home (empty)", "map", "/Game/Maps/ARCHIVE/HomeSweetHome/MP_HomeSweetHome_Null", "Also in the ARCHIVE folder - an old Home Sweet Home." },
        { "Dev map: Unnamed tunnel piece '9_'", "map", "/Game/Maps/IntroTunnels/Sublevels/Environments/MP_IntroTunnels_Environment_9_", "A tunnel piece whose name was never finished." },
        { "Dev map: Bridge procedural props", "map", "/Game/Maps/Bridge/Sublevels/MP_Bridge_HDAs", "Props made by a tool (Houdini) - the raw version." },
        { "Dev map: Entry (startup map)", "map", "/Game/Maps/Entry", "The tiny map the game loads before the menu." },
    },
    ch4 = {
        { "Toy graveyard blockout", "map", "/Game/ch4_pro/Maps/02_ToyGraveyard/02_ToyGraveyard_Blockout", "Grey-box version of the level." },
        { "Safe haven blockout", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_Blockout", "Grey-box version of the level." },
        { "Sewers blockout", "map", "/Game/ch4_pro/Maps/07_Sewers/07_Sewers_Blockout", "Grey-box version of the level." },
        { "Doctor's domain blockout", "map", "/Game/ch4_pro/Maps/12_DoctorsDomain/12_DoctorsDomain_Blockout", "Grey-box version of the level." },
        { "Doey boss pit blockout", "map", "/Game/ch4_pro/Maps/15_DoeyBossPit/15_DoeyBossPit_Blockout", "Grey-box version of the boss fight." },
        { "Labs entrance blockout", "map", "/Game/ch4_pro/Maps/16_TheLabsEntrance/16_TheLabsEntrance_Blockout", "Grey-box version of the level." },
        { "Office + secret passageway", "map", "/Game/ch4_pro/Maps/05_PrisonUtilityZone/05_PrisonUtilityZone_Functionality_OfficeAndSecretPassageway", "A work-in-progress map with a secret passageway." },
        { "Lift room (alternate start)", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/01_LiftControlRoom_AltStartBlockout", "A different start for the chapter." },
        { "Top secret VHS tape (model)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_TopSecretTape", "Places it with the editor." },
        { "Secret floor (model)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Hero/DoctorsHeadquarters/Models/SM_LV13MainRoomSecretFloor_A", "Places it with the editor." },
        { "Toy graveyard (blockout lighting)", "map", "/Game/ch4_pro/Maps/02_ToyGraveyard/02_ToyGraveyard_BlockoutLighting", "The grey-box level with its first lighting pass." },
        { "Toy graveyard (dev comments)", "map", "/Game/ch4_pro/Maps/02_ToyGraveyard/02_ToyGraveyard_Comments", "A layer the developers used for notes." },
        { "Lift room profiler", "map", "/Game/ch4_pro/Tools/Profiler/Maps/01_LiftControlRoom_Profiler", "A speed-test copy of the first level." },
        { "Sewers vista (temp)", "map", "/Game/ch4_pro/Maps/07_Sewers/Sublevel/07_Sewers_Vista_Temp", "A temporary background piece." },
        { "Kitchen jumpscare", "seq", "/Game/ch4_pro/Animation/LevelSequences/Level_06/LS_KitchenJumpScare", "Plays the kitchen jumpscare scene.", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_Main" },
        { "Morgue critter jumpscare", "seq", "/Game/ch4_pro/Animation/LevelSequences/Level_12/LS_SmilingCritterRuined_MorgueJumpScare", "Plays the ruined Smiling Critter morgue jumpscare.", "/Game/ch4_pro/Maps/12_DoctorsDomain/12_DoctorsDomain_Main" },
        { "Doctor TV jumpscare", "bp", "/PoppyPlugin/Blueprints/AI/Characters/Doctor/Encounter/BP_Level13_DoctorTVJumpscare", "The Doctor's TV jumpscare from level 13.", "/Game/ch4_pro/Maps/13_DoctorsHeadquarters/13_DoctorsHeadquarters_Functionality" },
        { "Yarnaby jumpscare", "bp", "/PoppyPlugin/Blueprints/AI/Characters/Yarnabee/BP_Yarnabee_Lv4_Jumpscare", "Yarnaby's jumpscare from level 4. Turn on God mode first.", "/Game/ch4_pro/Maps/04_ContainmentZone/04_ContainmentZone_Main" },
        { "Toy experiment (VHS pose)", "mesh", "/Game/ch4_pro/Characters/ToyExperiments/Meshes/SM_ToyExperiment_VHSPose", "A toy experiment posed for a VHS tape." },
        { "Toy experiment 1395", "mesh", "/Game/ch4_pro/Characters/ToyExperiments/Meshes/SM_ToyExperiment_1395", "One of the numbered experiments from the CCTV system." },
        { "Experiment cage", "mesh", "/Game/ch4_pro/Enviroment/Assets/Hero/ExperimentCage/Models/SM_ExperimentCage_A", "A cage for experiments." },
        { "Prototype: Safe Haven (Poppy hides from him)", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_Main", "Safe Haven, where Poppy and Kissy avoid the Prototype." },
        { "Prototype: Labs entrance (he talks to Poppy)", "map", "/Game/ch4_pro/Maps/16_TheLabsEntrance/16_TheLabsEntrance_Functionality", "The level with the Prototype's lines and his leg reveal video. This one is only part of the level, so it may look empty." },
        { "Cut level 10: Abandoned Production Area", "map", "/Game/ch4_pro/Tools/Profiler/Maps/10_AbandonedProductionArea_Profiler", "Chapter 4 has no level 10 any more - this speed-test map is all that's left. It may be empty." },
        { "Cut level 11: Critter Tunnels", "map", "/Game/ch4_pro/Tools/Profiler/Maps/11_CritterTunnels_Profiler", "Chapter 4 has no level 11 any more - only this speed-test map. It may be empty." },
        { "Lift control room blockout", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/01_LiftControlRoom_Blockout", "Grey-box version of level 1." },
        { "Lift control room layout (TMP)", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/Sublevel/01_LiftControlRoom_Layout_TMP", "A temporary layout." },
        { "Lift control room vista (TMP 2)", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/Sublevel/01_LiftControlRoom_Vista_TMP_2", "A temporary view." },
        { "Toy graveyard blockout", "map", "/Game/ch4_pro/Maps/02_ToyGraveyard/02_ToyGraveyard_Blockout_Baked", "Grey-box version of level 2." },
        { "Prison cell blocks blockout", "map", "/Game/ch4_pro/Maps/03_PrisonCellBlocks/03_PrisonCellBlocks_Blockout", "Grey-box version of level 3." },
        { "Containment zone blockout", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/04_ContainmentZone_Blockout", "Grey-box version of level 4." },
        { "Containment zone layout (TMP)", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/Sublevel/04_ContainmentZone_Layout_TMP", "A temporary layout." },
        { "Containment archives", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/Sublevel/04_ContainmentZone_Functionality_Archives", "The archives room on its own." },
        { "Prison utility zone blockout", "map", "/Game/ch4_pro/Maps/05_PrisonUtilityZone/05_PrisonUtilityZone_Blockout", "Grey-box version of level 5." },
        { "Safe Haven blockout", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_Blockout_Baked", "Grey-box version of Safe Haven." },
        { "Safe Haven layout (TMP)", "map", "/Game/ch4_pro/Maps/06_SafeHaven/Sublevel/06_SafeHaven_Layout_TMP", "A temporary layout." },
        { "Sewers layout (temp)", "map", "/Game/ch4_pro/Maps/07_Sewers/Sublevel/07_Sewers_Layout_Temp", "A temporary layout of the sewers." },
        { "Waste water plant blockout", "map", "/Game/ch4_pro/Maps/08_WasteWaterPlant/08_WasteWaterPlant_Blockout", "Grey-box version of level 8." },
        { "Waste water cave wall (TMP)", "map", "/Game/ch4_pro/Maps/08_WasteWaterPlant/Sublevel/08_WasteWaterPlant_CaveWall_TMP", "A temporary cave wall." },
        { "No Man's Land blockout", "map", "/Game/ch4_pro/Maps/09_NoMansLand/09_NoMansLand_Blockout", "Grey-box version of level 9." },
        { "No Man's Land cave (TMP)", "map", "/Game/ch4_pro/Maps/09_NoMansLand/Sublevels/09_NoMansLand_Cave_TMP", "A temporary cave." },
        { "Doctor's HQ blockout", "map", "/Game/ch4_pro/Maps/13_DoctorsHeadquarters/13_DoctorsHeadquarters_Blockout", "Grey-box version of the Doctor's headquarters." },
        { "Foundation blockout", "map", "/Game/ch4_pro/Maps/14_Foundation/14_Foundation_Blockout", "Grey-box version of level 14." },
        { "Animation speed test", "map", "/Game/ch4_pro/Tools/Profiler/Tests/Animation/Animation_Profiler", "A developer test room for animations." },
        { "Character speed test", "map", "/Game/ch4_pro/Tools/Profiler/Tests/Character/Character_Profiler", "A developer test room full of characters." },
        { "Environment speed test", "map", "/Game/ch4_pro/Tools/Profiler/Tests/Environment/Environment_Profiler", "A developer test room." },
        { "Effects speed test", "map", "/Game/ch4_pro/Tools/Profiler/Tests/VFX/VFX_Profiler", "A developer test room for effects." },
        { "Teleport test", "bp", "/Game/ch4_pro/Blueprints/Testing/BP_TeleportTest", "A developer teleporter from the Testing folder." },
        { "AI test pawn", "bp", "/PoppyPlugin/Blueprints/AI/EQS/BP_EQSTestingPawn", "The pawn developers used to test monster AI." },
        { "Smiling Critter pose test", "mesh", "/Game/ch4_pro/Characters/SmilingCritters/Meshes/SM_PoseTest", "A Smiling Critter posing test model." },
        { "Level 15 test model", "mesh", "/Game/ch4_pro/Enviroment/EnvironmentArt_Testing/Assets/SM_TestStaticMesh_Level15", "A test model for Doey's level." },
        { "Old TV", "mesh", "/Game/ch4_pro/Enviroment/Assets/Kits/Screens/Models/SM_OldTV", "An old TV." },
        { "Oil spill test", "mesh", "/Game/ch4_pro/VFX/FlareHand/Burnables/SM_OilSpill_Test", "A test oil spill for the flare hand." },
        { "Safe Haven trailer (\"Yeah\")", "video", "Yeah.mp4", "A 2-minute VHS-style trailer ending on SAFE HAVEN, saved as Yeah.mp4 a week before Chapter 4 came out." },
        { "Prototype reveal", "video", "PrototypeReveal.mp4", "The Prototype's claw reaching in, as an ultrawide silhouette." },
        { "Doctor's eye: line 1", "video", "SW_DIA_Doctor_S13_L13_Line01.mp4", "The Doctor's eye on a monitor, with his voice." },
        { "Doctor's eye: 'not even the ground'", "video", "SW_DIA_Doctor_S13_L13_Line02_Nt_Even_The_Ground.mp4", "A short Doctor clip named 'Nt Even The Ground'." },
        { "Doctor's eye: 'audioless' (it has sound)", "video", "SW_DIA_Doctor_Audioless.mp4", "Named audioless, but it has sound." },
        { "Flare hand tape - square version", "video", "FlareHand_VHS1x1.mp4", "A square copy of the Flare Hand tape, made a day after the normal one." },
        { "Dev notes: Lift control room", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/01_LiftControlRoom_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Containment zone", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/04_ContainmentZone_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Prison utility zone", "map", "/Game/ch4_pro/Maps/05_PrisonUtilityZone/05_PrisonUtilityZone_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Sewers", "map", "/Game/ch4_pro/Maps/07_Sewers/07_Sewers_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Waste water plant", "map", "/Game/ch4_pro/Maps/08_WasteWaterPlant/08_WasteWaterPlant_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: No Man's Land", "map", "/Game/ch4_pro/Maps/09_NoMansLand/09_NoMansLand_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Doctor's HQ", "map", "/Game/ch4_pro/Maps/13_DoctorsHeadquarters/13_DoctorsHeadquarters_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Doey's boss pit", "map", "/Game/ch4_pro/Maps/15_DoeyBossPit/15_DoeyBossPit_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Dev notes: Labs entrance", "map", "/Game/ch4_pro/Maps/16_TheLabsEntrance/16_TheLabsEntrance_Comments", "The developers' own notes layer for this level. Notes may float in the air where they left them." },
        { "Editor-only main map", "map", "/Game/ch4_pro/Maps/00_Persistent/00_Persistent_Editor", "The main map the developers used inside their editor, not the game." },
        { "Lift control room blockout (baked)", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/01_LiftControlRoom_Blockout_Baked", "A grey-box with baked lighting." },
        { "Prison utility blockout (baked)", "map", "/Game/ch4_pro/Maps/05_PrisonUtilityZone/05_PrisonUtilityZone_Blockout_Baked", "A grey-box with baked lighting." },
        { "No Man's Land: Monti's version", "map", "/Game/ch4_pro/Maps/09_NoMansLand/Sublevels/09_NoMansLand_EnvironmentMonti", "An art layer named after one of the artists." },
        { "No Man's Land: backtrack blocker", "map", "/Game/ch4_pro/Maps/09_NoMansLand/09_NoMansLand_BacktrackBlocker", "The level the developers made to stop you going back." },
        { "Safe Haven: backtrack prevention", "map", "/Game/ch4_pro/Maps/06_SafeHaven/Sublevel/06_SafeHaven_TunnelBacktrackPrevention", "Another level just for blocking the way back." },
        { "Safe Haven: damaged version", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_AlwaysLoaded_DMG", "The damaged Safe Haven on its own." },
        { "Safe Haven: clean version", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06_SafeHaven_AlwaysLoaded_Clean", "Safe Haven before it gets wrecked." },
        { "Doctor's HQ: lower room", "map", "/Game/ch4_pro/Maps/13_DoctorsHeadquarters/13_DoctorsHeadquarters_LowerRoom", "A room of the HQ on its own." },
        { "Yarnaby chase (on its own)", "map", "/Game/ch4_pro/Maps/09_NoMansLand/09-2_YarnabyChase/09-2_YarnabyChase_Env", "The chase area by itself." },
        { "Profiler background", "map", "/Game/ch4_pro/Tools/Profiler/BaseBackground", "The empty backdrop the speed-test maps use." },
        { "Audio test room", "map", "/Game/ch4_pro/Tools/Profiler/Tests/Audio/Audio_Profiler", "A developer room for testing sound." },
        { "Tech art test room", "map", "/Game/ch4_pro/Tools/Profiler/Tests/TA/TA_Profiler", "A developer room for tech art." },
        { "Effects test room 2", "map", "/Game/ch4_pro/Tools/Profiler/Tests/VFX/VFX_Profiler2", "More effects tests." },
        { "Effects test room 3", "map", "/Game/ch4_pro/Tools/Profiler/Tests/VFX/VFX_Profiler3", "More effects tests." },
        { "Speed test: Toy graveyard", "map", "/Game/ch4_pro/Tools/Profiler/Maps/02_ToyGraveyard_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Prison cell blocks", "map", "/Game/ch4_pro/Tools/Profiler/Maps/03_PrisonCellBlocks_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Containment zone", "map", "/Game/ch4_pro/Tools/Profiler/Maps/04_ContainmentZone_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Prison utility zone", "map", "/Game/ch4_pro/Tools/Profiler/Maps/05_PrisonUtilityZone_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Safe Haven", "map", "/Game/ch4_pro/Tools/Profiler/Maps/06_SafeHaven_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Sewers", "map", "/Game/ch4_pro/Tools/Profiler/Maps/07_Sewers_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Waste water plant", "map", "/Game/ch4_pro/Tools/Profiler/Maps/08_WasteWaterPlant_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: No Man's Land", "map", "/Game/ch4_pro/Tools/Profiler/Maps/09_NoMansLand_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Doctor's Domain", "map", "/Game/ch4_pro/Tools/Profiler/Maps/12_DoctorsDomain_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Doctor's HQ", "map", "/Game/ch4_pro/Tools/Profiler/Maps/13_DoctorsHeadquarters_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Foundation", "map", "/Game/ch4_pro/Tools/Profiler/Maps/14_Foundation_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Doey's boss pit", "map", "/Game/ch4_pro/Tools/Profiler/Maps/15_DoeyBossPit_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Labs entrance", "map", "/Game/ch4_pro/Tools/Profiler/Maps/16_TheLabsEntrance_Profiler", "The developers' speed-test copy of this level." },
        { "Tape model: 'Jack' (no tape uses it)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_JackTape", "A tape model with no matching tape in the game - maybe a cut tape." },
        { "Tape model: 'Reminder' (no tape uses it)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_ReminderTape", "A tape model with no matching tape in the game." },
        { "Tape model: 'Time' (no tape uses it)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_TimeTape", "A tape model with no matching tape in the game." },
        { "Tape model: 'Construction' (no tape uses it)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_ConstructionTape", "A tape model with no matching tape in the game." },
        { "Tape model: 'Break Time' (no tape uses it)", "mesh", "/Game/ch4_pro/Enviroment/Assets/Gameplay/VHS/Inventory/Models/SM_VHS_I_BreakTimeTape", "A tape model with no matching tape in the game." },
        { "Cutout: Doey", "mesh", "/Game/ch4_pro/Enviroment/Assets/Kits/Cutouts/Models/SM_Cutout_Doey", "A cardboard cutout." },
        { "Cutout: Yarnaby", "mesh", "/Game/ch4_pro/Enviroment/Assets/Kits/Cutouts/Models/SM_Cutout_Yarnaby", "A cardboard cutout." },
        { "Cutout: Pianosaurus", "mesh", "/Game/ch4_pro/Enviroment/Assets/Kits/Cutouts/Models/SM_Cutout_Pianosaurus", "A cardboard cutout." },
        { "Toy experiment 1391", "mesh", "/Game/ch4_pro/Characters/ToyExperiments/Meshes/SM_ToyExperiment_1391", "One of the numbered experiments." },
        { "Toy experiment 1399", "mesh", "/Game/ch4_pro/Characters/ToyExperiments/Meshes/SM_ToyExperiment_1399", "One of the numbered experiments." },
        { "Dev map: DAMAGED Safe Haven", "map", "/Game/ch4_pro/Maps/06_SafeHaven/Sublevel/06_SafeHaven_Environment_DMG", "DMG = damaged. A wrecked version of Safe Haven." },
        { "Dev map: DAMAGED Safe Haven lighting", "map", "/Game/ch4_pro/Maps/06_SafeHaven/Sublevel/06_SafeHaven_Lighting_DMG", "The lights for the wrecked Safe Haven." },
        { "Dev map: DAMAGED cable car station", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06-3_CableCarStation/06-3_CableCarStation_Functionality_DMG", "The cable car station after it's been damaged." },
        { "Dev map: DAMAGED cable car lighting", "map", "/Game/ch4_pro/Maps/06_SafeHaven/06-3_CableCarStation/06-3_CableCarStation_Lighting_DMG", "Lighting for the damaged station." },
        { "Dev map: Seth's temp lighting", "map", "/Game/ch4_pro/Maps/12_DoctorsDomain/Sublevels/12_DoctorsDomain_Lighting_Seth_TMP", "A developer named Seth left his temporary lighting for the Doctor's level." },
        { "Dev map: Waste plant temp layout", "map", "/Game/ch4_pro/Maps/08_WasteWaterPlant/Sublevel/08_WasteWaterPlant_Layout_TMP", "TMP = temporary. The rough layout before the art." },
        { "Dev map: Lift room new VFX", "map", "/Game/ch4_pro/Maps/01_LiftControlRoom/01_LiftControlRoom_VFX_new", "The '_new' effects - the old ones were replaced." },
        { "Dev map: Bigger Bodies containment", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/Sublevel/04_ContainmentZone_Functionality_BiggerBodiesContainmentBlock", "A block named after the Bigger Bodies Initiative." },
        { "Dev map: Containment reflections only", "map", "/Game/ch4_pro/Maps/04_ContainmentZone/Sublevel/04_ContainmentZone_ReflectionOnly", "A layer that only holds shiny reflections." },
        { "Dev map: Cell blocks 'AllwaysLoaded'", "map", "/Game/ch4_pro/Maps/03_PrisonCellBlocks/03_PrisonCellBlocks_AllwaysLoaded", "Typo in the file name: Allways." },
        { "Profiler: Lift room transition", "map", "/Game/ch4_pro/Tools/Profiler/Maps/01_LiftControlRoom_Transition_Profiler", "A speed-test copy of the lift room exit." },
        { "Profiler: Toy graveyard transition", "map", "/Game/ch4_pro/Tools/Profiler/Maps/02_ToyGraveyard_Transition_Profiler", "Speed test for the graveyard exit." },
        { "Profiler: Cell blocks transition", "map", "/Game/ch4_pro/Tools/Profiler/Maps/03_PrisonCellBlocks_Transition_Profiler", "Speed test for the cell block exit." },
        { "Profiler: Safe Haven 2", "map", "/Game/ch4_pro/Tools/Profiler/Maps/06_SafeHaven_Profiler_02", "A second speed test of Safe Haven." },
        { "Profiler: Safe Haven 3", "map", "/Game/ch4_pro/Tools/Profiler/Maps/06_SafeHaven_Profiler_03", "And a third." },
    },
    ch5 = {
        { "Design gym (dev test level)", "map", "/Game/Developers/DesignGym/DesignGym_Main", "The developers' main test level." },
        { "Gym: pickups", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_Pickups", "Developer test room." },
        { "Gym: navigation", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_Navigation", "Developer test room." },
        { "Gym: conductive hand", "map", "/Game/Developers/DesignGym/SubLevels/Hands/DesignGym_ConductiveHand", "Where a hand was tested." },
        { "Gym: pressure hand", "map", "/Game/Developers/DesignGym/SubLevels/Hands/DesignGym_PressureHand", "Where a hand was tested." },
        { "Gym: hook hand", "map", "/Game/Developers/DesignGym/SubLevels/Hands/DesignGym_HookHand", "A hand that isn't in the game." },
        { "World metrics gym", "map", "/Game/Developers/andreapennati/WorldMetrics_Gym/WorldMetrics_Gym_Spaces", "Size test spaces." },
        { "Prototype sequences test", "map", "/Game/Developers/evreligioso/Maps/TEST_Lev_12_Prototype_Sequences", "Test level for Prototype scenes." },
        { "Blackout demo", "map", "/Game/ch5_pro/Maps/Level_09/09-BlackoutDemo", "A demo map." },
        { "Huggy chase blockout", "map", "/Game/ch5_pro/Maps/Level_07/07_HuggyChase_Blockout", "Grey-box version of the chase." },
        { "Dollhouse blockout", "map", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Blockout", "Grey-box version of the level." },
        { "Train blockout", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_Blockout", "Grey-box version of the level." },
        { "Secret teacup", "bp", "/WorldAssetsChapters/PlaceHolder/Level_09/BP_SecretTeacup", "Spawns it in front of you." },
        { "Gym: narrative", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_Narrative", "Story test room." },
        { "Gym: interactions", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_Interactions", "Button / lever test room." },
        { "Gym: scenario testing", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_ScenarioTesting", "Test room." },
        { "Gym: metrics", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_Metrics", "Jump and size measurements." },
        { "Trigger sequences test", "map", "/Game/Developers/evreligioso/Maps/Test_Trigger_Sequences", "A developer's test level." },
        { "Train wreck VFX map", "map", "/Game/Developers/tooge/Maps/VFX_Map_LS_12_TrainWreck_Part_3", "Where the train crash effects were made." },
        { "Chase beast (test)", "bp", "/Game/Developers/codycottrell/Blueprints/BP_ChaseBeast", "A chase monster from a developer's test folder." },
        { "Talking NPC (test)", "bp", "/Game/Developers/codycottrell/Blueprints/BP_ConversationalNPC", "A test character for conversations." },
        { "Item gallery pedestal", "bp", "/Game/Developers/brandonzeff/Blueprints/BP_ItemGalleryPedestal", "A display stand from a test folder." },
        { "Collapsing floor (test)", "bp", "/Game/Developers/codycottrell/Blueprints/BP_CollapsingFloor", "Careful where you stand." },
        { "Stitchery arm control (test)", "bp", "/Game/Developers/evreligioso/BP_Test_StitcheryArmControl", "A test machine arm." },
        { "Music room secret door", "bp", "/WorldAssetsChapters/Door/BP_InteractableDoor_MusicRoomSecret2_Blueprint", "Spawns it in front of you." },
        { "Prototype jumpscare: Bite", "seq", "/Game/ch5_pro/Animation/LevelSequences/Jumpscares/LS_Prototype_Jumpscare_Bite", "The Prototype's bite jumpscare.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype jumpscare: Stab", "seq", "/Game/ch5_pro/Animation/LevelSequences/Jumpscares/LS_Prototype_Jumpscare_Stab", "The Prototype's stab jumpscare.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype jumpscare: Random", "seq", "/Game/ch5_pro/Animation/LevelSequences/Jumpscares/LS_Prototype_Jumpscare_Random", "The Prototype's random jumpscare.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype final form scene", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_12_Final_Prototype_Transform", "The Prototype's transform scene from the train.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype test: puncture crates", "seq", "/Game/ch5_pro/Animation/LevelSequences/TestAnim/LS_PrototypePunctureCrates", "From the developers' TestAnim folder.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype test: stuck in place", "seq", "/Game/ch5_pro/Animation/LevelSequences/TestAnim/LS_PrototypeStuckinPlace", "From the developers' TestAnim folder.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype test: final train", "seq", "/Game/ch5_pro/Animation/LevelSequences/TestAnim/LS_PrototypeFinalTrainScene", "From the developers' TestAnim folder.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Huggy jumpscare: OG remake", "seq", "/Game/ch5_pro/Animation/LevelSequences/Jumpscares/LS_Huggy_Jumpscare_OG_Remake_03", "A remake of the original Chapter 1 Huggy jumpscare (version 3).", "/Game/ch5_pro/Maps/Level_07/07_HuggyChase_Main" },
        { "Lily jumpscare: hair stab", "seq", "/Game/ch5_pro/Animation/LevelSequences/Jumpscares/LS_Lily_Jumpscare_HairStab", "Lily's hair stab jumpscare.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Conditioning jumpscare (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/06_Conditioning/LS_06_Conditioning_3AJumpscare_TEMP", "A temporary jumpscare the developers left in.", "/Game/ch5_pro/Maps/Level_06/06_Conditioning_Main" },
        { "Dollhouse Lily jumpscare (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_LilyJumpscare_Temp", "A temporary Lily jumpscare.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Prototype (walking body)", "bp", "/PoppyCore/Characters/NPC/Prototype/BP_Prototype_loco", "The Prototype's walking character." },
        { "Prototype perched (placeholder)", "bp", "/WorldAssetsChapters/PlaceHolder/Level_12/BP_PrototypePerched", "A placeholder of the Prototype perched, from level 12." },
        { "Golden Prototype trophy", "mesh", "/Game/ch5_pro/Characters/GoldenTrophies/Meshes/SM_GoldenTrophy_Prototype", "The golden trophy collectible of the Prototype." },
        { "Prototype: his first encounter (level 3)", "map", "/Game/ch5_pro/Maps/Level_03/03_ToyMorgue_Main", "The Toy Morgue, where the Prototype first shows up in Chapter 5." },
        { "Prototype: tease in the labs (level 5)", "map", "/Game/ch5_pro/Maps/Level_05/05_LabsRAD_Main", "The labs where he teases you twice and his missing hands are noted." },
        { "Prototype: tea party (level 10)", "map", "/Game/ch5_pro/Maps/Level_10/10_DollhouseEscape_Main", "The tea party where he makes his red-gas entrance." },
        { "Prototype: reanimation (level 11)", "map", "/Game/ch5_pro/Maps/Level_11/11_Reanimation_Main", "Reanimation, with two Prototype tease scenes." },
        { "Prototype: train chase + final form (level 12)", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_Main", "The train where he chases you, stabs through the roof and transforms." },
        { "Conditioning labs blockout", "map", "/Game/ch5_pro/Maps/Level_06/06_ConditioningLabs_Blockout", "Grey-box version of the Conditioning labs." },
        { "Conditioning art blockout", "map", "/Game/ch5_pro/Maps/Level_06/06_Conditioning_EnvironmentArt_Blockout", "The art team's grey-box." },
        { "Sweet Street blockout", "map", "/Game/ch5_pro/Maps/Level_08/08_SweetStreet_Blockout", "Grey-box version of Sweet Street." },
        { "Dollhouse blockout (whole level)", "map", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_BlockoutPersistent", "The whole Dollhouse in grey-box." },
        { "Dollhouse escape blockout", "map", "/Game/ch5_pro/Maps/Level_10/10_DollhouseEscape_Blockout", "Grey-box version of the escape." },
        { "Reanimation blockout", "map", "/Game/ch5_pro/Maps/Level_11/11_Reanimation_Blockout", "Grey-box version of Reanimation." },
        { "Design Gym: Layne's room", "map", "/Game/Developers/DesignGym/SubLevels/DesignGym_LDKLayne", "A level designer's own test room." },
        { "World metrics gym", "map", "/Game/Developers/andreapennati/WorldMetrics_Gym/WorldMetrics_Gym_BlockoutKit", "A developer's room for measuring jumps and gaps." },
        { "Every collectible in one room", "map", "/Game/ch5_pro/Environment/Assets/Gameplay/Collectibles/Collectibles_ActorPalette", "A palette map with the chapter's collectibles laid out." },
        { "Profiler sample", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Profiler_Sample", "A developer speed-test map." },
        { "Effects test room", "map", "/Game/ch5_pro/Tools/Profiler/Maps/VFX/Profiling_VFX_00", "A developer room for testing effects." },
        { "Prototype move test", "seq", "/Game/Developers/evreligioso/Sequences/LS_Prototype_Move_Test", "A developer test of the Prototype moving.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype move test (dynamic)", "seq", "/Game/Developers/evreligioso/LS_Prototype_Move_Dynamic_Position_Test", "A developer test of the Prototype moving to where you are.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Huggy chase test", "seq", "/Game/Developers/evreligioso/Sequences/LS_Level01_Huggy_Chase_Test", "A developer's test of the level 1 Huggy chase.", "/Game/ch5_pro/Maps/Level_01/01_LabsChase_Main" },
        { "Glowby animation test", "seq", "/Game/Developers/evreligioso/Sequences/LS_Test_Glowby_Animation_Activate", "A developer test animation." },
        { "Glowby face test", "seq", "/Game/Developers/evreligioso/Sequences/LS_Test_Glowby_Animation_Face_00", "A developer face animation test." },
        { "Gesture test", "seq", "/Game/Developers/evreligioso/Sequences/LS_Test_Gestures", "A developer test of hand gestures." },
        { "Dollhouse 'lights out' DEMO version", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_MainHall_LightsOutDemoVersion_Temp", "The main hall lights-out scene from a demo build.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Lily intro (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_Lily_Intro_Temp", "An unfinished version of Lily's intro.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Lily captures you (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_LilyCaptures_Cine_Temp", "An unfinished capture scene.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Poppy in prison (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_PoppyPrison_Cine_Temp", "An unfinished Poppy prison scene.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Lily's party prep (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_Lily_FinalPartyPrep_Temp", "An unfinished scene of Lily getting ready.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Lily cloud drop (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/10_DollhouseEscape/LS_10_DollhouseEscape_LilyCloudDrop_Temp", "An unfinished escape scene.", "/Game/ch5_pro/Maps/Level_10/10_DollhouseEscape_Main" },
        { "Attic braid whip (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/10_DollhouseEscape/LS_10_DollhouseEscape_AtticBraidWhip_Temp", "An unfinished hair-whip scene.", "/Game/ch5_pro/Maps/Level_10/10_DollhouseEscape_Main" },
        { "Playtest room: playground", "mesh", "/Game/ch5_pro/Environment/Assets/Hero/06_Conditioning/PlaytestRooms/SM_PlaytestRoom_Playground_A", "From a hidden 'playtest room' set." },
        { "Playtest room: teeter totter", "mesh", "/Game/ch5_pro/Environment/Assets/Hero/06_Conditioning/PlaytestRooms/SM_PlaytestRoom_Playground_C_TeeterTotter", "From the playtest room set." },
        { "Playtest room: inflated pool", "mesh", "/Game/ch5_pro/Environment/Assets/Hero/06_Conditioning/PlaytestRooms/SM_PlaytestRoom_Backyard_InflatedPool", "From the playtest room set." },
        { "Lab door test", "bp", "/WorldAssetsChapters/PlaceHolder/BP_LabDoorTest", "A placeholder lab door." },
        { "Hook wall test", "bp", "/WorldAssetsChapters/HookObject/BP_TestHookWall", "A test wall for the hook hand." },
        { "Strike monitor (TEMP)", "bp", "/Game/LDToolkit/Proxy/Unsorted/BP_Strike_Monitor_TEMP", "A temporary monitor from the level design toolkit." },
        { "Dollhouse 'Open PLA' layout", "map", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Open_PLA", "A different, open version of the Dollhouse layout." },
        { "Train: baked Poppy gel", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_PoppyGelBaked_", "A baked lighting map for Poppy's gel scene." },
        { "Train section 1", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_Section1", "One piece of the train on its own." },
        { "Train section 2", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_Section2", "One piece of the train on its own." },
        { "Train section 3", "map", "/Game/ch5_pro/Maps/Level_12/12_Train_Section3", "One piece of the train on its own." },
        { "Graphics warm-up level", "map", "/Game/ch5_pro/Tools/PSO/PSO_Cacher", "A hidden level that prepares graphics." },
        { "Profiler default", "map", "/Game/ch5_pro/Tools/Profiler/Profiler_Default", "The default speed-test map." },
        { "Speed test: Labs chase", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_01_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Toy Morgue", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_03_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Charnel Pit", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_04_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Labs RAD", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_05_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Conditioning", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_06_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Huggy chase", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_07_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Sweet Street", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_08_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Dollhouse", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_09_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Dollhouse escape", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_10_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Reanimation", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_11_Profiler", "The developers' speed-test copy of this level." },
        { "Speed test: Train", "map", "/Game/ch5_pro/Tools/Profiler/Maps/Levels/Level_12_Profiler", "The developers' speed-test copy of this level." },
        { "Golden Limon trophy", "mesh", "/Game/ch5_pro/Characters/GoldenTrophies/Meshes/SM_GoldenTrophy_Limon", "Limon again - a golden trophy of the lemon from Chapters 1 and 3." },
        { "Golden Lily trophy", "mesh", "/Game/ch5_pro/Characters/GoldenTrophies/Meshes/SM_GoldenTrophy_Lily", "A golden trophy collectible." },
        { "Golden Chum trophy", "mesh", "/Game/ch5_pro/Characters/GoldenTrophies/Meshes/SM_GoldenTrophy_Chum", "A golden trophy collectible." },
        { "Golden Giblet trophy", "mesh", "/Game/ch5_pro/Characters/GoldenTrophies/Meshes/SM_GoldenTrophy_Giblet", "A golden trophy collectible." },
        { "Prototype model", "mesh", "/Game/ch5_pro/Characters/Prototype/Meshes/SM_Prototype", "The Prototype's own model, as a statue you can place." },
        { "Prototype first encounter scene", "seq", "/Game/ch5_pro/Animation/LevelSequences/03_ToyMorgue/LS_Level_03_PrototypeEncounter", "The Prototype's first encounter.", "/Game/ch5_pro/Maps/Level_03/03_ToyMorgue_Main" },
        { "Prototype tease 1 (labs)", "seq", "/Game/ch5_pro/Animation/LevelSequences/05_LabsRAD/LS_05_PrototypeTease_01", "A Prototype tease scene.", "/Game/ch5_pro/Maps/Level_05/05_LabsRAD_Main" },
        { "Prototype tease 2 (labs)", "seq", "/Game/ch5_pro/Animation/LevelSequences/05_LabsRAD/LS_05_PrototypeTease_02", "A Prototype tease scene.", "/Game/ch5_pro/Maps/Level_05/05_LabsRAD_Main" },
        { "Prototype tease (reanimation 1)", "seq", "/Game/ch5_pro/Animation/LevelSequences/11_Reanimation/LS_PrototypeTease_11_01", "A Prototype tease scene.", "/Game/ch5_pro/Maps/Level_11/11_Reanimation_Main" },
        { "Prototype tease (reanimation 3)", "seq", "/Game/ch5_pro/Animation/LevelSequences/11_Reanimation/LS_PrototypeTease_11_03", "A Prototype tease scene.", "/Game/ch5_pro/Maps/Level_11/11_Reanimation_Main" },
        { "Prototype stab (sideways)", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_12_Prototype_Stab_Horizontal", "The Prototype stabbing sideways.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype frozen (car 4)", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_PrototypeFreeze_Car4", "The Prototype being frozen.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype stunned by a shock trap", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_PrototypeStun_ShockTrap", "The Prototype hit by a shock trap.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype gel run", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_PrototypeGelRun_Car4", "The Prototype running through gel.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype movement (car 1)", "seq", "/Game/ch5_pro/Animation/LevelSequences/12_Train/LS_Car1_Proto_Movement", "The Prototype moving through the first car.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype test: car 8 movement", "seq", "/Game/ch5_pro/Animation/LevelSequences/TestAnim/LS_PrototypeMovement_Car8", "From the developers' TestAnim folder.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Prototype smashes a wood wall", "seq", "/Game/ch5_pro/VFX/Levels/Level12/WoodWall/LS_Level12_PrototypeAttack_WoodWall_01", "The wall-smash effect scene.", "/Game/ch5_pro/Maps/Level_12/12_Train_Main" },
        { "Lily glimpse in the attic (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_Glimpse_Attic_Temp", "An unfinished Lily glimpse.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Lily caught warning (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/09_Dollhouse/LS_09_Dollhouse_Lily_CaughtWarning_Temp", "An unfinished warning scene.", "/Game/ch5_pro/Maps/Level_09/09_Dollhouse_Main" },
        { "Blood sample (TEMP)", "seq", "/Game/ch5_pro/Animation/LevelSequences/11_Reanimation/LS_TEMP_BloodSampleDispensed", "An unfinished scene.", "/Game/ch5_pro/Maps/Level_11/11_Reanimation_Main" },
        { "Dev scene: street performers", "seq", "/Game/Developers/codycottrell/Level_Sequences/LS_StreetPerformersP0", "From a developer's own folder." },
        { "Dev scene: walk and talk", "seq", "/Game/Developers/codycottrell/Level_Sequences/LS_WalkandTalkP0", "From a developer's own folder." },
        { "Dev scene: Doey idle", "seq", "/Game/Developers/codycottrell/Level_Sequences/LS_DoeyIdle", "Doey in Chapter 5's files, in a developer's folder." },
        { "Dev scene: time-sensitive branch B", "seq", "/Game/Developers/codycottrell/Level_Sequences/LS_TimeSensitive_BranchB", "A choice branch test." },
        { "Bad Toy Box (alpha)", "bp", "/WorldAssetsChapters/PlaceHolder/Level_06/BP_BadToyBoxAlpha", "An early 'alpha' version." },
        { "Memory Machine (alpha)", "bp", "/WorldAssetsChapters/PlaceHolder/Level_06/BP_MemoryMachineAlpha", "An early 'alpha' version." },
        { "Pullable crane test", "bp", "/WorldAssetsChapters/PlaceHolder/BP_PullableCrane_SplineBased_Test", "A test crane." },
        { "Cutout: Lily", "bp", "/Game/ch5_pro/Characters/Cutouts/BP_CutOut_Ch5_LilyA", "A cardboard cutout." },
        { "Cutout: Chum", "bp", "/Game/ch5_pro/Characters/Cutouts/BP_CutOut_Ch5_Chum", "A cardboard cutout." },
        { "Cutout: Giblet", "bp", "/Game/ch5_pro/Characters/Cutouts/BP_CutOut_Ch5_Gibblet", "A cardboard cutout." },
        { "'Third attempt' main hall mesh", "mesh", "/Game/PlaceHolder/Meshes/SM_ThirdAttemptAtMainHallReferenceMesh", "A placeholder literally named 'third attempt at main hall'." },
        { "Profiler: VFX test room 1", "map", "/Game/ch5_pro/Tools/Profiler/Maps/VFX/Profiling_VFX_01", "A developer room for testing effects." },
        { "Profiler: VFX test room 2", "map", "/Game/ch5_pro/Tools/Profiler/Maps/VFX/Profiling_VFX_02", "A second effects test room." },
        { "Dev map: Conditioning lighting blockout", "map", "/Game/ch5_pro/Maps/Level_06/06_Conditioning_Lighting_Blockout", "Lighting for the grey early version of Conditioning." },
        { "Dev map: Dollhouse lights ON", "map", "/Game/ch5_pro/Maps/Level_09/09-L1_Dollhouse_LightsOn", "Lily's Dollhouse fully lit." },
        { "Dev map: Dollhouse lights OFF", "map", "/Game/ch5_pro/Maps/Level_09/09-L2_Dollhouse_LightsOff", "The Dollhouse in the dark." },
        { "Dev map: RAD lab", "map", "/Game/ch5_pro/Maps/Level_05/05-08_LabsRAD_Lab", "One room of the radiation labs on its own." },
        { "Dev map: Vent reflections", "map", "/Game/ch5_pro/Maps/Level_01/01-5A_LabsChase_VentReflections", "A layer that only holds reflections." },
        { "Dev map: Toy morgue reflections", "map", "/Game/ch5_pro/Maps/Level_03/03-5A_ToyMorgue_Reflections", "Reflection-only layer." },
        { "Dev map: Train car outside", "map", "/Game/ch5_pro/Maps/Level_12/12-4A_Train_TransitionCarExterior", "The outside of a train car." },
        { "Dev map: Mortician's office", "map", "/Game/ch5_pro/Maps/Level_04/04-3_CharnelPit_MorticiansOffice", "The mortician's office on its own - look for notes." },
    },
}
local SEARCH_TAB = #TABS + 1 -- a hidden page with every cheat and setting, filtered by the home search bar
local UI, live, A, say = {}, nil, nil, nil -- live: small shared values, A: what the other files use (both filled in below)
-- every row: tab, name, info (shown when you hover it), and toggle / option / hint+run / value+run
local MODULES = {
    -- Move
    { tab = 1, name = "Fly", toggle = "fly", info = "Fly anywhere. Space up, Left Ctrl down." },
    { tab = 1, name = "Noclip (fly)", toggle = "noclip", info = "Fly straight through walls, floors and doors." },
    { tab = 1, name = "Walk noclip", toggle = "walkNoclip", info = "Walk through walls at your current height, no flying." },
    { tab = 1, name = "Fly speed", option = "flySpeed", info = "How fast you fly." },
    { tab = 1, name = "Run speed", option = "runSpeed", info = "Walk, sprint and crouch-walk faster. Follows the game's own sprinting." },
    { tab = 1, name = "Fast crouch", toggle = "fastCrouch", info = "Move fast while crouching (on top of Run speed)." },
    { tab = 1, name = "Crouch speed", option = "crouchSpeed", info = "How much faster Fast crouch makes you." },
    { tab = 1, name = "Same speed crouch", toggle = "sameSpeedCrouch", info = "Crouching doesn't slow you down: same speed as walking." },
    { tab = 1, name = "Snail mode", toggle = "snail", info = "Walk super slowly (sneaky)." },
    { tab = 1, name = "Full air control", toggle = "airControl", info = "Steer freely while jumping and falling." },
    { tab = 1, name = "Fast swim", toggle = "fastSwim", info = "Swim 3x faster." },
    { tab = 1, name = "Super brakes", toggle = "superBrakes", info = "Stop instantly when you let go of the keys." },
    { tab = 1, name = "Auto run", toggle = "autoRun", info = "Keep running forward on your own." },
    { tab = 1, name = "Parachute", toggle = "parachute", info = "Fall slowly from any height, no buttons needed." },
    { tab = 1, name = "Rocket jump", hint = "GO", run = function() S.rocketJump = true end, info = "Blast forward and up." },
    { tab = 1, name = "Stop all momentum", hint = "STOP", run = function() S.stopNow = true end, info = "Freeze your movement instantly." },
    { tab = 1, name = "Super jump", toggle = "superJump", info = "Jump 2.5x higher." },
    { tab = 1, name = "Mega jump", toggle = "megaJump", info = "Jump 6x higher. Land with God mode on!" },
    { tab = 1, name = "Air jump", toggle = "airJump", info = "Jump again in mid-air, as many times as you like." },
    { tab = 1, name = "Bhop (hold Space)", toggle = "bhop", info = "Keep hopping the moment you land; every hop is a bit faster." },
    { tab = 1, name = "Jetpack (hold Space)", toggle = "jetpack", info = "Hold Space in the air to rocket upward." },
    { tab = 1, name = "Glide (hold Space)", toggle = "glide", info = "Hold Space while falling to float down slowly." },
    { tab = 1, name = "Dash", hint = "DASH", run = function() S.dashNow = true end, info = "Burst forward. Made for a key: click the round + to pick one." },
    { tab = 1, name = "Blink", hint = "BLINK", run = function() S.blinkNow = true end, info = "Zap 8 meters forward, stops at walls. Made for a key: click the round +." },
    { tab = 1, name = "Instant speed", toggle = "instantSpeed", info = "Reach full speed instantly and stop on a dime." },
    { tab = 1, name = "Ice skating", toggle = "iceSkate", info = "Slide around like the floor is ice." },
    { tab = 1, name = "Sticky feet", toggle = "stickyFeet", info = "Extra grip: no sliding at all." },
    { tab = 1, name = "Spider walk", toggle = "spiderWalk", info = "Walk up very steep slopes." },
    { tab = 1, name = "Big steps", toggle = "bigSteps", info = "Step up onto tall ledges without jumping." },
    -- Camera
    { tab = 2, name = "Freecam", toggle = "freecam", info = "Leave your body and fly the camera around. Scroll changes the speed, hold right mouse and scroll to zoom.",
      run = function() S.freecam = not S.freecam; if S.freecam then S.cineCam, S.editor = false, false; if S.menu then setMenu(false) end end end },
    { tab = 2, name = "Freecam speed", option = "camSpeed", info = "How fast the freecam starts out. Scrolling while you fly changes it too." },
    { tab = 2, name = "Freecam feel", option = "camSmooth", info = "Smooth glides to a stop, Snappy stops at once, Cinematic drifts like a film camera." },
    { tab = 2, name = "Teleport to freecam", hint = "GO", run = function() S.teleport = true end,
      info = "Move your body to where the freecam is." },
    { tab = 2, name = "Cutscene freecam", toggle = "cineCam", info = "A freecam that also works during cutscenes. Look with mouse or arrows.",
      run = function() S.cineCam = not S.cineCam; if S.cineCam then S.freecam, S.editor = false, false; if S.menu then setMenu(false) end end end },
    { tab = 2, name = "Third person", toggle = "thirdPerson", info = "See your character from behind.",
      run = function() S.thirdPerson = not S.thirdPerson; if S.thirdPerson then S.topDown = false end end },
    { tab = 2, name = "Top-down view", toggle = "topDown", info = "Look down at yourself from high above.",
      run = function() S.topDown = not S.topDown; if S.topDown then S.thirdPerson = false end end },
    { tab = 2, name = "Field of view", option = "fov", info = "How wide the camera sees." },
    { tab = 2, name = "Zoom (hold a key)", id = "zoom", hold = true, value = function() local k = live.keyOf("zoom"); return k and "READY" or "PICK KEY" end,
      run = function() live.askKey("zoom", "Zoom (hold a key)") end, info = "Pick a key, then hold it to zoom in like binoculars." },
    { tab = 2, name = "Crosshair", toggle = "crosshair", info = "A small aiming dot in the middle of the screen." },
    { tab = 2, name = "Fullbright", toggle = "fullbright", info = "A big light follows you so dark places are bright." },
    { tab = 2, name = "Fullbright power", option = "light", info = "How bright Fullbright is." },
    { tab = 2, name = "Movie bars", toggle = "movieBars", info = "Black cinema bars at the top and bottom." },
    { tab = 2, name = "Hide my hands", toggle = "hideHands", info = "Hide your own body and hands - great for screenshots." },
    -- World
    { tab = 3, name = "Game speed", option = "gameSpeed", info = "Slow the whole game down or speed it up." },
    { tab = 3, name = "Player size", option = "size", info = "Become tiny or giant (works on characters you play as too)." },
    { tab = 3, name = "Bigger", hint = "+", run = function() S.scaleStep = 1.25 end, info = "Grow a little (any size, step by step)." },
    { tab = 3, name = "Smaller", hint = "-", run = function() S.scaleStep = 0.8 end, info = "Shrink a little." },
    { tab = 3, name = "Save spot 1", hint = "SAVE", run = function() S.saveSpot = 1 end, info = "Remember where you're standing." },
    { tab = 3, name = "Go to spot 1", hint = "GO", run = function() S.loadSpot = 1 end, info = "Teleport back to spot 1." },
    { tab = 3, name = "Save spot 2", hint = "SAVE", run = function() S.saveSpot = 2 end, info = "A second saved spot." },
    { tab = 3, name = "Go to spot 2", hint = "GO", run = function() S.loadSpot = 2 end, info = "Teleport back to spot 2." },
    { tab = 3, name = "Save spot 3", hint = "SAVE", run = function() S.saveSpot = 3 end, info = "A third saved spot." },
    { tab = 3, name = "Go to spot 3", hint = "GO", run = function() S.loadSpot = 3 end, info = "Teleport back to spot 3." },
    { tab = 3, name = "Save spot 4", hint = "SAVE", run = function() S.saveSpot = 4 end, info = "A fourth saved spot." },
    { tab = 3, name = "Go to spot 4", hint = "GO", run = function() S.loadSpot = 4 end, info = "Teleport back to spot 4." },
    { tab = 3, name = "Save spot 5", hint = "SAVE", run = function() S.saveSpot = 5 end, info = "A fifth saved spot." },
    { tab = 3, name = "Go to spot 5", hint = "GO", run = function() S.loadSpot = 5 end, info = "Teleport back to spot 5." },
    { tab = 3, name = "Teleport forward", hint = "GO", run = function() S.tpForward = true end, info = "Jump 10 meters ahead (stops at walls)." },
    { tab = 3, name = "Teleport down", hint = "DOWN", run = function() S.tpDown = true end, info = "Drop 6 meters straight down, through floors." },
    { tab = 3, name = "Teleport up", hint = "UP", run = function() S.teleUp = true end, info = "Jump 6 meters straight up." },
    { tab = 3, name = "Unstuck me", hint = "FIX", run = function() S.unstuck = true end, info = "Stuck in a wall? Pops you out and turns collision back on." },
    { tab = 3, name = "FPS boost", toggle = "fpsBoost", info = "Lower render resolution for more frames per second." },
    { tab = 3, name = "No motion blur", toggle = "noBlur", info = "Turn off motion blur." },
    { tab = 3, name = "No fog", toggle = "noFog", info = "Remove fog so you can see further (if the game allows it)." },
    -- visual mods: the game's own graphics settings
    { tab = 3, name = "Retro low-res", toggle = "retroPixels", info = "Old-school blocky low resolution look." },
    { tab = 3, name = "Super sharp", toggle = "sharpen", info = "Extra crisp, sharpened picture." },
    { tab = 3, name = "No bloom", toggle = "noBloom", info = "Turn off the glow around bright lights." },
    { tab = 3, name = "No shadows", toggle = "noShadows", info = "Remove shadows (spooky flat look, more FPS)." },
    { tab = 3, name = "Clean screen", toggle = "cleanScreen", info = "Remove vignette and film grain from the picture." },
    { tab = 3, name = "Far view", toggle = "farView", info = "Draw far-away objects and detail at full quality." },
    { tab = 3, name = "No ambient shading", toggle = "noAO", info = "Turn off ambient occlusion (soft corner shadows)." },
    { tab = 3, name = "No lens flares", toggle = "noFlares", info = "Remove lens flares from bright lights." },
    { tab = 3, name = "Lag fix: turn off game lights", toggle = "lightsOff", info = "Switches off the game's moving lights (they cost frames every second). Baked lighting stays, so rooms aren't pitch black. Big help in Chapter 3." },
    { tab = 3, name = "Max FPS mode", toggle = "maxFps", info = "Turns off shadows, glowing fog, ambient shading, reflections and light shafts. Your own settings come back when you switch it off." },
    { tab = 3, name = "Light up dark maps", toggle = "mapLights", info = "Three big lights and brighter exposure for maps with no lights (blockouts, dev maps). Stays on in every level until you turn it off." },
    { tab = 3, name = "Bright gamma", toggle = "brightGamma", info = "Brighten the whole picture (works with Full bright too)." },
    { tab = 3, name = "No depth blur", toggle = "noDOF", info = "Turn off depth of field so the background stays sharp." },
    { tab = 3, name = "Cinematic depth", toggle = "cinematicDOF", info = "Strong movie-style background blur." },
    { tab = 3, name = "Potato textures", toggle = "potatoTex", info = "Super blurry low-quality textures (funny)." },
    { tab = 3, name = "No anti-aliasing", toggle = "noAA", info = "Sharp, jaggy edges and more FPS." },
    { tab = 3, name = "No particles", toggle = "noParticles", info = "Remove sparks, smoke and dust (if the game allows it)." },
    { tab = 3, name = "No volumetric fog", toggle = "noVolFog", info = "Remove the thick light-catching fog." },
    { tab = 3, name = "Fine fog", toggle = "fineFog", info = "Sharper, higher-detail fog." },
    { tab = 3, name = "Ultra shadows", toggle = "ultraShadows", info = "Extra sharp shadows." },
    { tab = 3, name = "Blocky shadows", toggle = "blockyShadows", info = "Low-res pixel shadows." },
    { tab = 3, name = "No reflections", toggle = "noSSR", info = "Turn off shiny screen reflections." },
    { tab = 3, name = "No light shafts", toggle = "noLightShafts", info = "Remove god rays." },
    { tab = 3, name = "Max detail", toggle = "maxDetail", info = "Keep objects detailed even far away." },
    { tab = 3, name = "Low detail", toggle = "lowDetail", info = "Simpler far-away objects, more FPS." },
    { tab = 3, name = "No foliage", toggle = "noFoliage", info = "Remove grass and plants (if the chapter has any)." },
    { tab = 3, name = "FPS cap 60", toggle = "fpsCap60", info = "Limit the game to 60 frames per second." },
    { tab = 3, name = "FPS cap 30", toggle = "fpsCap30", info = "Limit the game to 30 frames per second." },
    { tab = 3, name = "Dark gamma", toggle = "darkGamma", info = "A darker, scarier picture." },
    { tab = 3, name = "Game stats: FPS", toggle = "statFps", info = "The engine's own FPS readout (if the game allows it)." },
    { tab = 3, name = "Game stats: timings", toggle = "statUnit", info = "Frame / game / draw / GPU times (if allowed)." },
    { tab = 3, name = "Game stats: GPU", toggle = "statGpu", info = "Detailed GPU timings (if allowed)." },
    -- Cheats
    { tab = 4, name = "Fast hands", toggle = "fastHands", info = "Your GrabPack hands shoot out and come back much faster." },
    { tab = 4, name = "Hand speed", option = "handSpeed", info = "How much faster Fast hands makes your GrabPack." },
    { tab = 4, name = "Long reach hands", toggle = "longHands", info = "Your GrabPack reaches 3x further (if the chapter allows it)." },
    { tab = 4, name = "God mode (no damage)", toggle = "god", info = "No damage and health stays full. Pair with Freeze monsters for grabs." },
    { tab = 4, name = "Full heal", hint = "HEAL", run = function() S.fullHeal = true end, info = "Fill your health up once." },
    { tab = 4, name = "Infinite stamina", toggle = "stamina", info = "Stamina never runs out (if this chapter has stamina)." },
    { tab = 4, name = "Time stop (only you move)", toggle = "timeStop", info = "The world almost stops; you move at normal speed.",
      run = function() S.timeStop = not S.timeStop; if S.timeStop then S.bulletTime = false end end },
    { tab = 4, name = "Bullet time", toggle = "bulletTime", info = "Everything moves in slow motion except you.",
      run = function() S.bulletTime = not S.bulletTime; if S.bulletTime then S.timeStop = false end end },
    { tab = 4, name = "Low gravity", toggle = "lowGrav", info = "Floaty jumps, like on the moon." },
    { tab = 4, name = "Moon gravity (float up)", toggle = "antiGrav", info = "Gravity pulls you up instead of down." },
    { tab = 4, name = "Zero gravity", toggle = "zeroGrav", info = "No gravity: jump and drift." },
    { tab = 4, name = "Heavy gravity", toggle = "heavy", info = "Fall fast and hard." },
    { tab = 4, name = "Bouncy floor", toggle = "bouncy", info = "Bounce back up when you land from a fall." },
    { tab = 4, name = "Launch me into the sky", hint = "LAUNCH", run = function() S.launch = true end, info = "Rocket straight up." },
    -- Monsters
    { tab = 5, name = "Freeze monsters", toggle = "freeze", info = "Every other character stops in place and can't reach you." },
    { tab = 5, name = "Slow monsters", toggle = "slowMonsters", info = "Monsters move at a third of their speed." },
    { tab = 5, name = "Shrink monsters", toggle = "shrinkMonsters", info = "Make every monster tiny.",
      run = function() S.shrinkMonsters = not S.shrinkMonsters; if S.shrinkMonsters then S.growMonsters = false end end },
    { tab = 5, name = "Giant monsters", toggle = "growMonsters", info = "Make every monster huge.",
      run = function() S.growMonsters = not S.growMonsters; if S.growMonsters then S.shrinkMonsters = false end end },
    { tab = 5, name = "Shockwave", hint = "BOOM", run = function() S.shockwave = true end, info = "Blast every monster away from you." },
    { tab = 5, name = "Send monsters to the sky", hint = "LAUNCH", run = function() S.monstersSky = true end, info = "Launch every monster straight up." },
    { tab = 5, name = "Turn monsters around", hint = "TURN", run = function() S.turnMonsters = true end, info = "Every monster faces the other way." },
    { tab = 5, name = "Look at nearest monster", hint = "LOOK", run = function() S.lookMonster = true end, info = "Turn your view to the closest monster." },
    { tab = 5, name = "Go to nearest monster", hint = "GO", run = function() S.goNearest = true end, info = "Teleport next to the closest monster. Careful!" },
    { tab = 5, name = "Summon nearest monster", hint = "COME", run = function() S.summonNearest = true end, info = "Bring the closest monster in front of you." },
    { tab = 5, name = "Remove all monsters", hint = "REMOVE", run = function() S.removeMonsters = true end, info = "Delete every other character nearby. Can break the story here." },
    -- Fun
    { tab = 6, name = "Party light", toggle = "partyLight", info = "Fullbright, but it cycles through colors." },
    { tab = 6, name = "Drunk camera", toggle = "drunk", info = "The view wobbles in and out." },
    { tab = 6, name = "Part rain", hint = "RAIN", run = function() S.partRain = true end, info = "Drop a shower of colorful parts from the sky." },
    { tab = 6, name = "Turn around", hint = "TURN", run = function() S.turnAround = true end, info = "Spin 180 degrees instantly." },
    { tab = 6, name = "Look straight ahead", hint = "LOOK", run = function() S.lookAhead = true end, info = "Level your view." },
    { tab = 6, name = "Camera flash", hint = "FLASH", run = function() S.flashReq = true end, info = "A bright flash on screen." },
    { tab = 6, name = "Speedometer", toggle = "speedometer", info = "Show how fast you're moving." },
    { tab = 6, name = "Active cheats HUD", toggle = "cheatHud", info = "A list in the corner of every cheat you have turned on." },
    { tab = 6, name = "FPS counter", toggle = "fps", info = "Show frames per second." },
    { tab = 6, name = "Show position", toggle = "position", info = "Show your X / Y / Z position in the world." },
    -- Editor
    { tab = 7, name = "Editor mode", id = "editormode", toggle = "editor", info = "Build with shapes, characters and the game's own models. Laid out like Unity.",
      run = function() A.openEditor(not S.editor) end },
    { tab = 7, name = "Shape", option = "partShape", info = "Shape of the next part." },
    { tab = 7, name = "Part size", option = "partSize", info = "Size of the next part." },
    { tab = 7, name = "Part color", option = "partColor", info = "Color of the next part." },
    { tab = 7, name = "Snap to grid", toggle = "grid", info = "Line parts up neatly on a grid." },
    { tab = 7, name = "Physics on new parts", toggle = "partPhysics", info = "New parts fall and can be pushed around." },
    { tab = 7, name = "Place part in front", hint = "PLACE", run = function() S.placePart = true end, info = "Place a part in front of you without the editor." },
    { tab = 7, name = "Undo", hint = "UNDO", run = function() S.undoPart = true end, info = "Takes back the last thing you did in the editor." },
    { tab = 7, name = "Redo", hint = "REDO", run = function() live.redoReq = true end, info = "Does it again after an undo." },
    { tab = 7, name = "Delete all parts", hint = "DELETE", run = function() S.clearParts = true end, info = "Remove every part you placed." },
    { tab = 7, name = "Console", id = "console", hint = "OPEN", run = function() live.toggleConsole() end, info = "Type commands: cheat names, tp, spawn, set, or the game's own console." },
    -- tab 8 (Spawn) is filled in for the chapter you're playing, see SPAWNS below
    -- tab 9 (Configs) is filled in by apex_setups.lua
    -- Settings
    { tab = 10, name = "Key that opens this menu", id = "menu", value = function() local k = live.keyOf("menu"); return k and live.keyLabel(k) or "none" end,
      run = function() live.askKey("menu", "Open the menu") end, info = "Right Shift until you change it. Click, then press the key you want." },
    { tab = 10, name = "Remove every key", value = function() return live.keyCount() .. " set" end, run = function() live.clearKeys() end,
      info = "Starts over: only the menu key is left, and it's Right Shift again." },
    { tab = 10, name = "Theme", option = "theme", info = "The next theme. Or click one of the dots above: the ones with a symbol have their own background." },
    { tab = 10, name = "Cute mode  :3", toggle = "cute", run = function() S.cute = not S.cute; saveSettings() end, info = "Cat ears on the menu, and Apex talks like :3" },
    { tab = 10, name = "Menu size", value = function() return math.floor(S.menuScale * 100 + 0.5) .. "%" end,
      run = function() S.menuScale = nextMenuSize(); saveSettings() end, info = "Make the menu smaller or bigger." },
    { tab = 10, name = "Center the menu", hint = "CENTER",
      run = function() S.menuX, S.menuY, S.menuScale = 0, 0, 1; saveSettings() end, info = "Put the menu back in the middle. Drag it by the clock or by a page's title." },
    { tab = 10, name = "Replay the intro", hint = "PLAY", run = function() live.openPage(0); live.homeIn = live.clock end, info = "Watch the home screen spin together again." },
    { tab = 10, name = "Turn every cheat off", hint = "RESET", info = "Everything back to normal. Your keys, theme and saved spots stay.",
      run = function()
          live.ask({ title = "Turn everything off?", sub = "Every cheat and setting goes back to normal.\nYour keys and theme stay.", yes = "Turn off", danger = true,
                     run = function() resetAll(); say("Everything is back to normal") end })
      end },
}

-- Characters and objects that each chapter ships with (paths read from the game's own files).
-- { menu name, package path } - the class is <package>.<name>_C
local SPAWNS = {
    ch5 = {
        { "Huggy Wuggy (hunts you)", "/WorldAssetsChapters/PlaceHolder/Level_07/BP_Huggy_Loco_AI" },
        { "Huggy Wuggy",          "/PoppyCore/Characters/NPC/Huggy/BP_Huggy_loco" },
        { "Huggy Wuggy (chase)",  "/WorldAssetsChapters/PlaceHolder/Level_07/BP_HuggyChase_Temp" },
        { "Kissy Missy",          "/PoppyCore/Characters/NPC/Kissy/BP_Kissy_loco" },
        { "The Prototype",        "/PoppyCore/Characters/NPC/Prototype/BP_Prototype_loco" },
        { "Poppy",                "/PoppyCore/Characters/NPC/Poppy/BP_Poppy_Broken_Loco" },
        { "Lily Lovebraids",      "/PoppyCore/Characters/NPC/LilyLovebraids/BP_Lily_loco" },
        { "Giblet",               "/PoppyCore/Characters/NPC/Giblet/BP_Giblet_loco" },
        { "Chum",                 "/PoppyCore/Characters/NPC/Chum/BP_Chum_loco" },
        { "Rusher",               "/PoppyCore/Characters/NPC/Rusher/BP_Rusher_loco" },
        { "Roamer",               "/PoppyCore/Characters/NPC/Roamer/BP_Roamer_loco" },
        { "Hazmat suit",          "/PoppyCore/Characters/NPC/HazmatSuit/BP_HazmatSuit_loco" },
        { "Big Bodied Bron",      "/Game/ch5_pro/Characters/BigBodiedBron/BP_BigBodiedBron" },
        { "Vent critter",         "/WorldAssetsChapters/PlaceHolder/HorrorVent/ScareSpawns/BP_VentCritter" },
        { "Glowby",               "/WorldAssetsChapters/Glowby/BP_Glowby" },
        { "Battery",              "/WorldAssetsChapters/Carriables-Receivers/Battery/BP_Carriable_Battery" },
        { "Poppy (pigtail)",      "/PoppyCore/Characters/NPC/Poppy/BP_Broken_Pigtail_Loco" },
        { "Hand: Blue",           "/PoppyCore/PoppyGrabPack/Hands/BP_BlueHand" },
        { "Hand: Red",            "/PoppyCore/PoppyGrabPack/Hands/BP_RedHand" },
        { "Hand: Purple",         "/PoppyCore/PoppyGrabPack/Hands/BP_PurpleHand" },
        { "Hand: Flare",          "/PoppyCore/PoppyGrabPack/Hands/BP_FlareHand" },
        { "Hand: Conductive",     "/PoppyCore/PoppyGrabPack/Hands/BP_ConductiveHand" },
        { "Hand: Pressurized",    "/PoppyCore/PoppyGrabPack/Hands/BP_PressuizedHand" },
        { "Hand: Huggy",          "/PoppyCore/PoppyGrabPack/Hands/BP_HuggyHand" },
        { "Physics object",       "/WorldAssetsChapters/PhysicsObjects/BP_GenericPhysicsObject" },
        { "Crate (small)",        "/WorldAssetsChapters/PlaceHolder/MoveableCrates/BP_MoveableCrate_Small" },
        { "Crate (medium)",       "/WorldAssetsChapters/PlaceHolder/MoveableCrates/BP_MoveableCrate_Medium" },
        { "Crate (large)",        "/WorldAssetsChapters/PlaceHolder/MoveableCrates/BP_MoveableCrate_Large" },
        { "Ball",                 "/WorldAssetsChapters/PlaceHolder/MoveableCrates/SmallerMoveables/BP_MoveableBall" },
        { "Vent cover",           "/WorldAssetsChapters/PlaceHolder/HorrorVent/ScareSpawns/BP_HorrorVent_CarriableCover" },
        { "Keypad",               "/WorldAssetsChapters/Interactables/Keypad/BP_Keypad" },
        { "Coin",                 "/Game/ch5_pro/Data/Achievements/Starboard/BP_Carriable_Coin" },
        { "Balloon",              "/Game/ch5_pro/Data/Achievements/UntilHePops/BP_AchievementBalloon" },
        { "Limon",                "/Game/ch5_pro/Characters/Limon/BP_Carriable_Limon" },
        { "Dish set",             "/Game/ch5_pro/Environment/Assets/Kits/DollhouseFurniture/Models/BP_DishSetting" },
        { "Vanity",               "/Game/ch5_pro/Environment/Assets/Gameplay/Dollhouse/Models/BP_Vanity" },
    },
    ch4 = {
        { "Doey",                 "/PoppyPlugin/Blueprints/AI/Characters/Doey/BP_Doey" },
        { "Yarnaby",              "/PoppyPlugin/Blueprints/AI/Characters/Yarnabee/BP_Yarnabee" },
        { "The Doctor",           "/PoppyPlugin/Blueprints/AI/Characters/Doctor/BP_Doctor" },
        { "Smiling Critter",      "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/Roaming/BP_SmilingCritter_Roaming" },
        { "Huggy Wuggy (cutscene)", "/Game/ch4_pro/Characters/HuggyWuggy/Blueprints/BP_Huggy_Cinematic" },
        { "Kissy Missy (cutscene)", "/Game/ch4_pro/Characters/KissyMissy/Blueprints/BP_Kissy_Cinematic" },
        { "Mini Kissy",           "/Game/ch4_pro/Characters/KissyMissy/Blueprints/BP_MiniKissy_Lvl6" },
        { "Poppy (cutscene)",     "/Game/ch4_pro/Characters/Poppy/Blueprints/BP_Poppy_Cinematic" },
        { "Doey (cutscene)",      "/Game/ch4_pro/Characters/Doey/Blueprints/BP_Doey_Cinematic" },
        { "Yarnaby (cutscene)",   "/Game/ch4_pro/Characters/Yarnabee/Blueprints/BP_Yarnaby_Cinematic" },
        { "Boogie Bot (cutscene)", "/Game/ch4_pro/Characters/BoogieBot/Blueprints/BP_BoogieBot_Cinematic" },
        { "Nightmare Critters (cutscene)", "/Game/ch4_pro/Characters/NightmareCritters/Blueprints/BP_Critters_Cinematic" },
        { "Smiling Critter (horde)", "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/Horde/BP_SmilingCritter_Horde" },
        { "Smiling Critter (L2)", "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/Horde/BP_SmilingCritter_Level2" },
        { "Smiling Critter (L6)", "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/L6/BP_SmilingCritter_L6" },
        { "Smiling Critter (L7)", "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/Horde/BP_SmilingCritter_L7" },
        { "Smiling Critter (L14)", "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/L14/BP_SmilingCritter_L14" },
        { "Bouncy ball",          "/Game/ch4_pro/Blueprints/BP_BouncyBall" },
        { "Limon",                "/Game/ch4_pro/Enviroment/Assets/Gameplay/Limon/Blueprints/BP_Carriable_Limon" },
        { "Battery",              "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_Battery" },
        { "Blue hand",            "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_BlueHand" },
        { "Handle",               "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_Handle" },
        { "Valve",                "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_Valve" },
        { "Resistor",             "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_ExternalResistor" },
        { "Surge protector",      "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_SurgeProtector" },
        { "Medallion",            "/PoppyPlugin/Blueprints/WorldSystems/Carriable/BP_Carriable_Medallion" },
        { "Plug",                 "/PoppyPlugin/Blueprints/WorldSystems/OrganTerminal/BP_Carriable_Plug" },
        { "Bait",                 "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Bait/BP_Carriable_Bait" },
        { "Chain hook",           "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Chain/BP_Carriable_ChainHook" },
        { "Wire hook",            "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Wire/BP_Carriable_WireHook" },
        { "Gear (small)",         "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Gear/Variants/BP_CarriableActor_Gear_S" },
        { "Gear (medium)",        "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Gear/Variants/BP_CarriableActor_Gear_M" },
        { "Gear (large)",         "/PoppyPlugin/Blueprints/WorldSystems/Carriable/Gear/Variants/BP_CarriableActor_Gear_L" },
        { "Breakable crate",      "/PoppyPlugin/Blueprints/WorldSystems/Breakable/BP_Breakable_Crate_Battery" },
        { "Burnable crate",       "/PoppyPlugin/Blueprints/WorldSystems/Burnable/BP_Burnable_Crate" },
        { "Critter barricade",    "/PoppyPlugin/Blueprints/AI/Characters/SmilingCritters/BP_SC_Barricade" },
        { "Debris",               "/PoppyPlugin/Blueprints/WorldSystems/GasPipePuzzle/BP_SpawnableDebris" },
    },
    ch3 = {
        { "Nightmare Huggy",      "/Game/Blueprints/GameAssets/Characters/NightmareHuggy/BP_NightmareHuggyChaseUpdated" },
        { "CatNap",               "/Game/Blueprints/GameAssets/Characters/NappyCat/BP_CatNap_Chase" },
        { "DogDay",               "/Game/Blueprints/GameAssets/Characters/DogDay/BP_DogDay_Chase" },
        { "Critter",              "/Game/Blueprints/Critters/BP_CritterEnemy" },
        { "Miss Delight",         "/Game/Blueprints/GameAssets/Characters/MissDelight/BP_Cutscene_MissDelight" },
        { "Kissy Missy (cutscene)", "/Game/Blueprints/GameAssets/Characters/Kissy/BP_Cutscene_Kissy" },
        { "Poppy (cutscene)",     "/Game/Blueprints/GameAssets/Characters/Poppy/BP_Cutscene_Poppy" },
        { "Bunzo (cutscene)",     "/Game/Blueprints/GameAssets/Characters/Bunzo/BP_CutsceneBunzo" },
        { "CatNap (cutscene)",    "/Game/Blueprints/GameAssets/Characters/NappyCat/BP_Cutscene_CatNap" },
        { "Huggy toybox",         "/Game/World/Environment/Assets/Hero/Chapter1Hub/Models/BP_Toybox_Huggy" },
        { "Flare gun capsule",    "/Game/World/Environment/Assets/Hero/Capsule/Models/BP_FlareGun_Capsule" },
        { "Battery",              "/Game/Blueprints/GameAssets/Battery/BP_PickUpBattery" },
        { "Battery (intense)",    "/Game/Blueprints/GameAssets/Battery/BP_PickUpBattery_Intense" },
        { "Key: Office",          "/Game/Blueprints/GameAssets/Keys/BP_OfficeKey" },
        { "Key: School",          "/Game/Blueprints/GameAssets/Keys/BP_SCHKey" },
        { "Key: Playground",      "/Game/Blueprints/GameAssets/Keys/BP_GPZKey" },
        { "Key: Dome",            "/Game/Blueprints/GameAssets/Keys/BP_DomeKey" },
        { "Key: Home sweet home", "/Game/Blueprints/GameAssets/Keys/BP_HSHKey" },
        { "Barrel",               "/Game/Blueprints/GameAssets/PullableObjects/BP_Pull_Barrel" },
        { "Barrel (red)",         "/Game/Blueprints/GameAssets/PullableObjects/BP_Pull_BarrelRed" },
        { "Barrel (yellow)",      "/Game/Blueprints/GameAssets/PullableObjects/BP_Pull_BarrelYellow" },
        { "Office chair",         "/Game/Blueprints/GameAssets/PullableObjects/BP_Pull_OfficeChair" },
        { "Student chair",        "/Game/Blueprints/GameAssets/PullableObjects/BP_Pull_StudentChairA" },
        { "Gas mask",             "/Game/Blueprints/Prototypes/Interactables/BP_GasMaskPickUp" },
        { "Grabbable barrel",     "/Game/Blueprints/Prototypes/Interactables/BP_GrabbableBarrel" },
        { "Grabbable chair",      "/Game/Blueprints/Prototypes/Interactables/BP_GrabbableChair" },
        { "Torch ammo box",       "/Game/Developers/pascu/BP_TorchAmmoBox" },
        { "Small torch ammo",     "/Game/Developers/pascu/BP_SmolTorchAmmoBox" },
        { "Broken toy shelf",     "/Game/Developers/Daniel/School/BP_BrokenToyShelf" },
        { "Door key",             "/Game/Blueprints/GameAssets/Generic/BP_DoorKey" },
    },
}

local function spawnIcon(e)
    local n, path = e[1]:lower(), e[2]:lower()
    local col
    if n:find("hand") then col = rgba(0.15, 0.4, 0.95)
    elseif n:find("key") then col = rgba(0.9, 0.75, 0.1)
    elseif n:find("battery") or n:find("plug") or n:find("resistor") or n:find("surge") then col = rgba(0.15, 0.7, 0.3)
    elseif path:find("/characters/") or path:find("/ai/") or n:find("critter") or path:find("cutscene") then col = rgba(0.8, 0.15, 0.2)
    else col = rgba(0.45, 0.47, 0.52) end
    local letters = e[1]:gsub("^Hand: ", ""):gsub("^Key: ", ""):gsub("[^%a ]", "")
    local a, b = letters:match("^(%a)%a*%s+(%a)")
    local glyph = a and (a .. b):upper() or letters:sub(1, 2):upper()
    return glyph, col
end

-- what the other files need from here; the engine helpers are added further down as they're made
live = { grid = 50, meshSize = 1, meshLift = 0, sceneSlot = 1, rtime = 0, camMul = 1 }
-- the editor's state, shared by the camera (here) and apex_editor.lua. parts: everything you placed in this level
local ED = { tool = 1, yaw = 0, pitch = 0, parts = {}, v = 0 }
A = { S = S, UI = UI, live = live, UEHelpers = UEHelpers, rgba = rgba, clamp = clamp, TABS = TABS, MODULES = MODULES, OPTIONS = OPTIONS,
      DEFAULTS = DEFAULTS, SECRETS = SECRETS, SEARCH_TAB = SEARCH_TAB, PLAYAS_TAB = PLAYAS_TAB, SECRETS_TAB = SECRETS_TAB, MOD_DIR = MOD_DIR,
      ED = ED, THEMES = THEMES, PART_COLORS = PART_COLORS, resetAll = resetAll, saveSettings = saveSettings, setMenu = setMenu, valid = function(o) return o ~= nil and o:IsValid() end }
require("apex_extras")(A)

-- Every row that does something gets a name its key is saved under. The long secrets list doesn't take keys.
function live.giveIds()
    local used = {}
    for _, m in ipairs(MODULES) do if m.id then used[m.id] = m end end
    for _, m in ipairs(MODULES) do
        if not m.id and not m.secret and m.sec ~= "here" then
            local id = m.toggle or m.option or ((m.tab == 8 and m.icon and "spawn" or m.tab == PLAYAS_TAB and "be" or "") .. m.name:gsub("[^%w]", ""))
            if id == "" then id = "row" .. #m.name end -- a name without any plain letters
            if used[id] and not m.toggle then id = "t" .. m.tab .. id end
            m.id, used[id] = id, m
        end
    end
end

for _, m in ipairs(MODULES) do
    if m.tab ~= 9 and not m.run and m.toggle then m.run = function() S[m.toggle] = not S[m.toggle] end end
    if m.option then
        m.run = function()
            S[m.option] = S[m.option] % #OPTIONS[m.option].values + 1
            if m.option == "theme" then saveSettings() end
        end
    end
end

---------------------------------------------------------------- helpers
local lastErr = {}
local function try(tag, fn, ...)
    local ok, err = pcall(fn, ...)
    if not ok and lastErr[tag] ~= tostring(err) then
        lastErr[tag] = tostring(err)
        print("[Apex] error in " .. tag .. ": " .. tostring(err) .. "\n")
    end
    return ok
end

local function fname(s) return FName(s, EFindName.FNAME_Add) end
local function key(name) return { KeyName = fname(name) } end
local K = { ESC = key("BackSpace"), CANCEL = key("Escape"), W = key("W"), A = key("A"), S = key("S"),
            WHEEL_UP = key("MouseScrollUp"), WHEEL_DOWN = key("MouseScrollDown"),
            PGUP = key("PageUp"), PGDN = key("PageDown"), DEL = key("Delete"), F = key("F"),
            ONE = key("One"), TWO = key("Two"), THREE = key("Three"),
            LMB = key("LeftMouseButton"), RMB = key("RightMouseButton"), R = key("R"), X = key("X"), Z = key("Z"),
            C = key("C"), G = key("G"), Q = key("Q"), E = key("E"), Y = key("Y"), MMB = key("MiddleMouseButton"), ALT = key("LeftAlt"),
            LOOK_L = key("Left"), LOOK_R = key("Right"), LOOK_U = key("Up"), LOOK_D = key("Down"),
            D = key("D"), UP = key("SpaceBar"), DOWN = key("LeftControl"), FAST = key("LeftShift") }

local function valid(o) return o ~= nil and type(o) ~= "number" and o:IsValid() end

-- The local player's controller, but only once it is fully set up (has its LocalPlayer).
-- During level travel the old controller is being torn down; calling into it crashes the game.
local function getPC()
    local all = FindAllOf("PlayerController")
    if not all then return nil end
    for _, pc in ipairs(all) do
        if pc:IsValid() and pc:IsLocalController() and valid(pc.Player) then return pc end
    end
end

local function getPlayer()
    local pc = getPC()
    if not pc then return nil end
    local pawn = pc.Pawn
    if not valid(pawn) then return pc end
    -- pcall: menus/cutscenes can use a pawn that has no CharacterMovement
    local ok, move = pcall(function() return pawn.CharacterMovement end)
    if not ok or not valid(move) then return pc end
    return pc, pawn, move
end

-- Keys are polled on the game thread.
local wasDown, pollBroken = {}, false
local function isDown(pc, k)
    if pollBroken then return false end
    local ok, down = pcall(function() return pc:IsInputKeyDown(K[k]) end)
    if not ok then
        pollBroken = true
        print("[Apex] reading keys failed: " .. tostring(down) .. "\n")
        return false
    end
    return down == true
end
local function justPressed(pc, k)
    local down = isDown(pc, k)
    local p = down and not wasDown[k]
    wasDown[k] = down
    return p
end
local function axis(pc, plus, minus) return (isDown(pc, plus) and 1 or 0) - (isDown(pc, minus) and 1 or 0) end

-- Multiply an engine value but follow changes the game makes itself (sprinting, crouching, respawn).
local scaled = {}
local function scaleProp(obj, prop, mul)
    local s = scaled[prop]
    if not s then
        if mul == 1 then return end
        s = {}; scaled[prop] = s
    end
    local cur = obj[prop]
    if type(cur) ~= "number" then return end -- this game doesn't have that value
    if s.set == nil or math.abs(cur - s.set) > 0.01 then s.base = cur end
    local want = s.base * mul
    if math.abs(cur - want) > 0.01 then obj[prop] = want end
    s.set = want
    if mul == 1 then scaled[prop] = nil end
end

---------------------------------------------------------------- UI
-- declared here because the menu shows them; filled in further down
local addSpawnRows, spawnEntry
local spawnList = {} -- the Spawn list for the chapter you're playing (filled in by addSpawnRows)
local rainbowT = 0
local function theme()
    local th = THEMES[S.theme]
    if th.accent2 then -- living theme: drift slowly between its two colors
        local t = 0.5 + 0.5 * math.sin(rainbowT * 0.9)
        local a, b = th.accent, th.accent2
        return { accent = rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t), on = th.on }
    end
    if not th.rainbow then return th end
    local h = (rainbowT * 0.15) % 1 -- slowly walk around the color wheel
    local r, g, b = math.abs(h * 6 - 3) - 1, 2 - math.abs(h * 6 - 2), 2 - math.abs(h * 6 - 4)
    r, g, b = math.max(0, math.min(1, r)), math.max(0, math.min(1, g)), math.max(0, math.min(1, b))
    return { accent = rgba(0.35 + 0.65 * r, 0.35 + 0.65 * g, 0.35 + 0.65 * b), on = rgba(0.45 * r, 0.45 * g, 0.45 * b) }
end

local function new(class, outer) return StaticConstructObject(StaticFindObject(class), outer, NAME_None) end
local function color(t, c) t:SetColorAndOpacity({ SpecifiedColor = c, ColorUseRule = 0 }) end
-- older engines (Chapters 1-3) only know whole text sizes: 11.5 would become 0
function live.fontSize(font, size)
    font.Size = size
    if size % 1 ~= 0 and font.Size ~= size then font.Size = math.floor(size) end
end
local function label(tree, str, size, c)
    local t = new("/Script/UMG.TextBlock", tree)
    pcall(live.fontSize, t.Font, size)
    color(t, c)
    t:SetText(FText(str))
    return t
end
local function pad(l, t, r, b) return { Left = l, Top = t, Right = r, Bottom = b } end
local function fill(slot)
    slot:SetSize({ SizeRule = SIZE_FILL, Value = 1 })
    slot:SetVerticalAlignment(VALIGN_CENTER)
end
-- scope says when a button can be clicked: a tab number (0 = home), "page" = any page, "pop" = a popup, "ed" = the editor, "con" = the console
local function button(tree, content, onClick, scope)
    local b = new("/Script/UMG.Button", tree)
    local slot = b:SetContent(content)
    slot:SetHorizontalAlignment(HALIGN_FILL)
    slot:SetPadding(pad(10, 5, 10, 5))
    pcall(function() b.IsFocusable = false end) -- or Space presses the last button you clicked again
    table.insert(UI.clicks, { widget = b, run = onClick, scope = scope })
    return b
end

local rtime = 0 -- real seconds, updated every frame (for wobble / rainbow / fps)
function say(msg, secs) -- a small message at the top of the screen, also kept for the console
    live.say(msg, secs)
    live.addLog(msg)
end
local flashFrames, flashColor = 0, nil
local FLASH_FRAMES = 14
local function flash(c) flashFrames, flashColor = FLASH_FRAMES, c end -- quick screen flash effect

function live.clockNow()
    local ok, t = pcall(os.date, "%I:%M")
    return ok and (tostring(t):gsub("^0", "")) or ""
end

A.new, A.color, A.label, A.pad, A.fill, A.button, A.theme, A.say, A.key, A.flash = new, color, label, pad, fill, button, theme, say, key, flash
A.isDown, A.justPressed, A.spawnList = isDown, justPressed, function() return spawnList end
require("apex_ui")(A)
require("apex_console")(A)
require("apex_setups")(A)
require("apex_editor")(A)
require("apex_keys")(A)
live.loadKeys()
function A.openEditor(on)
    S.editor = on
    if on then S.freecam, S.cineCam, S.console = false, false, false; if S.menu then setMenu(false) end; S.cursor = true end
end

-- Redraw everything that depends on settings (only runs when something changed).
local function refreshUI()
    if not valid(UI.root) then return end
    local th = theme()
    live.livingTheme = THEMES[S.theme].accent2 ~= nil or THEMES[S.theme].rainbow
    UI.cross:SetVisibility(S.crosshair and HIT_TEST_INVISIBLE or COLLAPSED)
    color(UI.cross, th.accent)
    UI.barTop:SetVisibility(S.movieBars and HIT_TEST_INVISIBLE or COLLAPSED)
    UI.barBottom:SetVisibility(S.movieBars and HIT_TEST_INVISIBLE or COLLAPSED)
    live.refreshEditor()
    live.refreshMenu()
end

-- Everything that moves: the menu (apex_ui.lua) and screen flashes.
local function animate()
    if not valid(UI.root) then return end
    live.animateMenu(rtime)
    if flashFrames > 0 then
        flashFrames = flashFrames - 1
        local c = flashColor or theme().accent
        UI.flash:SetBrushColor(rgba(c.R, c.G, c.B, 0.35 * flashFrames / FLASH_FRAMES))
        UI.flash:SetVisibility(flashFrames > 0 and HIT_TEST_INVISIBLE or COLLAPSED)
    end
end


-- A full-screen colored layer (used for movie bars and flashes).
local function layer(tree, canvas, c, minY, maxY)
    local b = new("/Script/UMG.Border", tree)
    b:SetBrushColor(c)
    b:SetVisibility(COLLAPSED)
    local sl = canvas:AddChildToCanvas(b)
    sl:SetAnchors({ Minimum = { X = 0, Y = minY }, Maximum = { X = 1, Y = maxY } })
    sl:SetOffsets(pad(0, 0, 0, 0))
    return b
end

local function buildUI()
    local gi = UEHelpers.GetGameInstance()
    if not valid(gi) then return end
    addSpawnRows()
    live.giveIds()
    UI.clicks = {}

    local root = new("/Script/UMG.UserWidget", gi)
    local tree = new("/Script/UMG.WidgetTree", root)
    root.WidgetTree = tree
    local canvas = new("/Script/UMG.CanvasPanel", tree)
    tree.RootWidget = canvas
    canvas:SetVisibility(SELF_HIT_TEST_INVISIBLE)
    live.prepareArt(gi)

    -- effects behind everything else: movie bars, screen flash, danger glow, corner readouts
    UI.barTop = layer(tree, canvas, rgba(0, 0, 0, 1), 0, 0.11)
    UI.barBottom = layer(tree, canvas, rgba(0, 0, 0, 1), 0.89, 1)
    UI.flash = layer(tree, canvas, rgba(1, 1, 1, 0), 0, 1)
    live.buildUnder(tree, canvas)

    -- crosshair in the middle of the screen
    local cross = label(tree, "+", 22, theme().accent)
    cross:SetVisibility(HIT_TEST_INVISIBLE)
    local cSlot = canvas:AddChildToCanvas(cross)
    cSlot:SetAnchors({ Minimum = { X = 0.5, Y = 0.5 }, Maximum = { X = 0.5, Y = 0.5 } })
    cSlot:SetAlignment({ X = 0.5, Y = 0.5 })
    cSlot:SetAutoSize(true)

    UI.cross = cross

    live.buildEditor(tree, canvas)
    live.buildConsole(tree, canvas)
    live.buildMenu(tree, canvas) -- last, so it's on top

    root:AddToViewport(10000) -- high Z-order so it sits on top of game screens
    UI.root = root
    refreshUI()
end

local buildWait = 0
-- Chapter 4 clears every menu on screen now and then and frees them; a game widget can then take the
-- freed spot, so our handle looks valid but points at something else (touching it crashed the game).
-- Ours is a plain UserWidget (game menus are their own subclasses) and its first button is a Button.
function live.menuStillOurs()
    if not valid(UI.root) then return false end
    local ok, same = pcall(function()
        if UI.root:GetClass():GetFName():ToString() ~= "UserWidget" then return false end
        local c = UI.clicks and UI.clicks[1]
        return not c or (valid(c.widget) and c.widget:GetClass():GetFName():ToString() == "Button")
    end)
    return ok and same and UI.root:IsInViewport()
end

function live.rebuild() pcall(function() UI.root:RemoveFromParent() end); buildWait = 0 end -- new rows or another look
local function ensureUI()
    if live.menuStillOurs() then return end
    -- A level change destroyed our widgets: forget all of them at once so nothing touches them again.
    -- (the table itself stays: apex_ui.lua holds on to it)
    if UI.root ~= nil then for k in pairs(UI) do UI[k] = nil end end
    if buildWait > 0 then buildWait = buildWait - 1; return end
    buildWait = 60 -- if this build fails, don't retry every frame
    local ok, err = pcall(buildUI)
    if not valid(UI.root) then for k in pairs(UI) do UI[k] = nil end end
    if not ok then error(err, 0) end
end

local function pollClicks()
    if not (valid(UI.root) and S.cursor) then return end
    local pop, busy = live.popup, false
    for _, c in ipairs(UI.clicks) do
        local sc, on = c.scope, nil
        if pop then on = sc == "pop"
        elseif sc == "con" then on = S.console
        elseif sc == "ed" then on = S.editor and not S.menu
        else on = S.menu and (sc == S.tab or sc == "page" and S.tab ~= 0) end
        if on then
            local pressed = c.widget:IsPressed()
            local click = c.wasPressed and not pressed and c.widget:IsHovered()
            busy = busy or pressed or c.wasPressed
            c.wasPressed = pressed
            if click then live.mouseBusy = true; c.run(); return end
        else c.wasPressed = false end
    end
    live.mouseBusy = busy -- the console must know a click from an Enter
end
-- Moving the menu: while the clock or a page title is held, follow the mouse.
local drag
local function pollDrag(pc)
    if not (valid(UI.root) and S.menu and S.cursor) then drag = nil; return end
    local mode = (UI.drag1:IsPressed() or UI.drag2:IsPressed()) and "move" or nil
    if not mode then
        if drag then drag = nil; saveSettings() end -- remember where you left it
        return
    end
    local tx, ty = {}, {}
    pc:GetMousePosition(tx, ty)
    local mx, my = tonumber(tx.LocationX), tonumber(ty.LocationY)
    if not mx or not my then return end
    if drag and drag.mode == mode then
        -- mouse is in screen pixels, the menu in UI units: convert with the UI scale
        local sc = StaticFindObject("/Script/UMG.Default__WidgetLayoutLibrary"):GetViewportScale(pc)
        sc = (type(sc) == "number" and sc > 0) and sc or 1
        local dx, dy = (mx - drag.mx) / sc, (my - drag.my) / sc
        S.menuX, S.menuY = clamp(S.menuX + dx, -3000, 3000), clamp(S.menuY + dy, -3000, 3000)
    end
    drag = { mode = mode, mx = mx, my = my }
end

---------------------------------------------------------------- game effects
local lastWant, lastNoclip, savedSpots, lamp, lampPawn = nil, nil, {}, nil, nil
local ccam, prevView, heldPlayers = nil, nil, {} -- cutscene freecam / editor camera
local vcam                       -- third person / top-down camera
local wasFalling, lastFallZ = false, 0
local flySnap                    -- the game's own flying values before Apex changed them
local spiderSnap                 -- the game's own walkable slope before Spider walk
local spawned = {}
local godPawn, godProps, godDamageOff, frozen = nil, nil, nil, {}
local statues = {} -- spawned characters kept frozen and harmless, by address
local applied, lastPC = {}, nil -- what we already applied to the current controller/world
local SETTLE_FRAMES = 120          -- ~2 seconds: let the game finish loading before we touch anything
local settle = SETTLE_FRAMES

-- Returns true while a level is still loading / the player was just (re)spawned.
local function settling(pc)
    local addr = pc:GetAddress()
    if addr ~= lastPC then -- new level or respawned controller: wait, then re-apply settings
        -- assume engine defaults so we only touch what the player actually changed
        lastPC, applied, wasDown, settle = addr, { cursor = false, gameSpeed = 1 }, {}, SETTLE_FRAMES
        buildWait = 0
        lastWant, lastNoclip, savedSpots, lamp, lampPawn = nil, nil, {}, nil, nil
        ED.parts, ED.grab = {}, nil
        live.resetEditorWorld()
        vcam, wasFalling, flySnap, spiderSnap = nil, false, nil, nil
        ccam, prevView, heldPlayers, ED.cam = nil, nil, {}, nil
        spawned = {}
        live.fx = {} -- what Extras put in the old level is gone with it
        godPawn, godProps, godDamageOff, frozen, statues = nil, nil, nil, {}, {}
    end
    if settle > 0 then settle = settle - 1; return true end
    return false
end

local function syncCursor(pc)
    if applied.cursor == S.cursor then return end
    applied.cursor = S.cursor
    local wbl = StaticFindObject("/Script/UMG.Default__WidgetBlueprintLibrary")
    pc:SetIgnoreLookInput(S.cursor) -- so the view doesn't spin while you click
    if S.cursor then
        applied.gameHadCursor = pc.bShowMouseCursor -- e.g. the title screen already shows one
        pc.bShowMouseCursor = true
        if not pcall(function() wbl:SetInputMode_GameAndUIEx(pc, CreateInvalidObject(), 0, false, false) end) then
            wbl:SetInputMode_GameAndUIEx(pc, CreateInvalidObject(), 0, false) -- older engine (Chapters 1-2)
        end
    elseif not applied.gameHadCursor then
        pc.bShowMouseCursor = false
        if not pcall(function() wbl:SetInputMode_GameOnly(pc, false) end) then wbl:SetInputMode_GameOnly(pc) end
    end -- else leave the game's own menu cursor alone
end

local syncTime, syncMovement, syncSize, syncSpots, doBlink -- defined in this block
do
local BULLET_TIME, TIME_STOP = 0.3, 0.02
function syncTime(pc, pawn)
    local slow = (S.timeStop and TIME_STOP) or (S.bulletTime and BULLET_TIME) or nil
    local v = slow or opt("gameSpeed")
    if applied.gameSpeed ~= v then
        applied.gameSpeed = v
        UEHelpers.GetGameplayStatics():SetGlobalTimeDilation(pc, v)
    end
    if not pawn then return end
    -- bullet time / time stop: you move at normal speed while everything else is slowed
    local d = slow and (1 / slow) or 1
    local addr = pawn:GetAddress()
    if applied.pawnDil ~= d or applied.pawnDilAddr ~= addr then
        if d ~= 1 or applied.pawnDil ~= nil then pawn.CustomTimeDilation = d end
        applied.pawnDil, applied.pawnDilAddr = d, addr
    end
end

-- Up/down while flying: set the vertical speed directly every frame. This is smooth at any frame
-- rate and holds you perfectly still when no key is held. Falls back to movement input if the
-- engine value can't be written in this game.
local velMode = "try" -- "try" -> "yes" | "no"
local function setVertical(pawn, move, z)
    if velMode ~= "no" then
        local want = z * opt("flySpeed")
        local ok = pcall(function() move.Velocity.Z = want end)
        if ok and velMode == "try" and z ~= 0 then
            local ok2, back = pcall(function() return move.Velocity.Z end)
            velMode = (ok2 and type(back) == "number" and math.abs(back - want) < 1) and "yes" or "no"
            if velMode == "no" then print("[Apex] using input-based up/down flying in this game\n") end
        end
        if ok and velMode ~= "no" then return end
        velMode = "no"
    end
    if z ~= 0 then pawn:AddMovementInput({ X = 0, Y = 0, Z = z }, 1.0, false) end
end

local BHOP_GAIN, BHOP_MAX = 1.08, 2.5 -- each hop adds 8% speed, up to 2.5x your run speed
local bhopBoost = false

-- After a bhop jump has left the ground, add a little horizontal speed (once per hop).
local function bhopKick(move)
    local v = move.Velocity
    local vx, vy, max = v.X, v.Y, move.MaxWalkSpeed
    if type(vx) ~= "number" or type(vy) ~= "number" or type(max) ~= "number" then return end
    local speed = math.sqrt(vx * vx + vy * vy)
    if speed < 50 then return end -- standing still: nothing to boost
    local mul = math.min(BHOP_GAIN, max * BHOP_MAX / speed)
    if mul > 1 then
        move.Velocity.X = vx * mul
        move.Velocity.Y = vy * mul
    end
end

function syncMovement(pc, pawn, move)
    -- walk noclip: through walls at your current height, no flying up/down
    local walkOnly = S.walkNoclip and not S.fly and not S.noclip
    local want = nil
    if S.freecam or S.cineCam or S.editor then want = MOVE_NONE -- body stays put while the camera roams
    elseif S.fly or S.noclip or S.walkNoclip then want = MOVE_FLYING end

    if want then
        -- the grabpack grapple uses these same flying values, so remember the game's own ones
        -- and put them back when we stop (otherwise grappling breaks after flying)
        local maddr = move:GetAddress()
        if not flySnap or flySnap.addr ~= maddr then
            flySnap = { addr = maddr, speed = move.MaxFlySpeed, brake = move.BrakingDecelerationFlying }
        end
        local speed = opt("flySpeed")
        if walkOnly and type(move.MaxWalkSpeed) == "number" then speed = move.MaxWalkSpeed end
        move.MaxFlySpeed = speed
        move.BrakingDecelerationFlying = 4000
        if move.MovementMode ~= want then move:SetMovementMode(want, 0) end
    elseif lastWant then
        move:SetMovementMode(MOVE_FALLING, 0)     -- drop and land normally
    end
    if not want and flySnap then
        if flySnap.addr == move:GetAddress() then
            move.MaxFlySpeed = flySnap.speed
            move.BrakingDecelerationFlying = flySnap.brake
        end
        flySnap = nil
    end
    lastWant = want

    if want == MOVE_FLYING then setVertical(pawn, move, walkOnly and 0 or axis(pc, "UP", "DOWN")) end

    local ghost = S.noclip or S.walkNoclip
    if ghost then
        if pawn:GetActorEnableCollision() then pawn:SetActorEnableCollision(false) end
    elseif lastNoclip then
        pawn:SetActorEnableCollision(true)
    end
    lastNoclip = ghost

    local walkMul = opt("runSpeed") * (S.snail and 0.35 or 1) * (S.socks and 1.2 or 1) * (rtime < (live.zoomiesT or 0) and 2.6 or 1) * ((live.morph and isDown(pc, "FAST")) and 1.8 or 1)
    scaleProp(move, "MaxWalkSpeed", walkMul)
    -- crouch-walking gets Run speed too, Fast crouch on top; Same speed crouch makes it match walking
    local crouchMul = walkMul * (S.fastCrouch and opt("crouchSpeed") or 1)
    if S.sameSpeedCrouch then
        local wb = scaled.MaxWalkSpeed and scaled.MaxWalkSpeed.base or move.MaxWalkSpeed
        local cb = scaled.MaxWalkSpeedCrouched and scaled.MaxWalkSpeedCrouched.base or move.MaxWalkSpeedCrouched
        if type(wb) == "number" and type(cb) == "number" and cb > 1 then crouchMul = crouchMul * wb / cb end
    end
    scaleProp(move, "MaxWalkSpeedCrouched", crouchMul)
    scaleProp(move, "AirControl", S.airControl and 8 or 1)
    scaleProp(move, "MaxSwimSpeed", S.fastSwim and 3 or 1)
    scaleProp(move, "JumpZVelocity", (S.megaJump and 6) or (S.superJump and 2.5) or 1)
    scaleProp(move, "GravityScale", (S.zeroGrav and 0) or (S.antiGrav and -0.3) or (S.heavy and 2.5)
                                    or (S.lowGrav and 0.35) or 1)
    scaleProp(move, "MaxAcceleration", math.max(want == MOVE_FLYING and 4 or 1, S.instantSpeed and 5 or 1))
    scaleProp(move, "GroundFriction", (S.iceSkate and 0.05) or (S.stickyFeet and 3) or 1)
    scaleProp(move, "BrakingDecelerationWalking", (S.iceSkate and 0.05) or (S.instantSpeed and 4) or (S.superBrakes and 6) or 1)
    scaleProp(move, "MaxStepHeight", S.bigSteps and 4 or 1)
    -- spider walk: the game keeps the steepness as an angle; set it with the engine's own function
    if S.spiderWalk and not spiderSnap then
        spiderSnap = { addr = move:GetAddress(), angle = move.WalkableFloorAngle }
        move:SetWalkableFloorAngle(89)
    elseif not S.spiderWalk and spiderSnap then
        if spiderSnap.addr == move:GetAddress() and type(spiderSnap.angle) == "number" then
            move:SetWalkableFloorAngle(spiderSnap.angle)
        end
        spiderSnap = nil
    end
    -- bhop: holding Space jumps again the moment you land, every hop is a bit faster,
    -- and you can steer in the air
    if S.bhop and not want then
        local onGround = move:IsMovingOnGround()
        if onGround and isDown(pc, "UP") then pawn:Jump(); bhopBoost = true
        elseif bhopBoost and not onGround then bhopBoost = false; pcall(bhopKick, move) end
    else
        bhopBoost = false
    end
    scaleProp(move, "AirControl", S.bhop and 4 or 1)
    scaleProp(pawn, "JumpMaxCount", S.airJump and 1000 or 1)           -- jump again in mid-air
end

local sizeTouched = false
function syncSize(pawn)
    -- the menu's sizes; Bigger / Smaller and the console's  scale <n>  go in between
    if S.size ~= live.sizeIdx then live.sizeIdx, live.scale = S.size, nil end
    if S.scaleStep then live.scale = math.max(0.05, math.min(30, (live.scale or opt("size")) * S.scaleStep)); S.scaleStep = nil end
    local v, addr = live.scale or opt("size"), pawn:GetAddress()
    if applied.size == v and applied.sizePawn == addr then return end
    applied.size, applied.sizePawn = v, addr
    if v == 1 and not sizeTouched then return end -- never changed: leave the game's own scale alone
    sizeTouched = true
    pawn:SetActorScale3D({ X = v, Y = v, Z = v })
    if live.scale then say(string.format("Size %.2fx", v)) end
end

-- Saved spot is kept as plain numbers (read from the root component), never as an engine object.
function syncSpots(pawn)
    if S.saveSpot then
        local slot = S.saveSpot
        S.saveSpot = nil
        local l = pawn.RootComponent.RelativeLocation
        local x, y, z = l.X, l.Y, l.Z
        if type(x) == "number" and type(y) == "number" and type(z) == "number" then
            savedSpots[slot] = { X = x, Y = y, Z = z }
            say("Spot " .. slot .. " saved")
        else
            say("Can't save spots in this game")
        end
    end
    if S.loadSpot then
        local slot = S.loadSpot
        S.loadSpot = nil
        if savedSpots[slot] then
            pawn:K2_TeleportTo(savedSpots[slot], pawn:K2_GetActorRotation())
            flash()
        else
            say("Spot " .. slot .. " isn't saved yet")
        end
    end
end

local BLINK_DISTANCE = 800
function doBlink(pc, pawn)
    local KML = UEHelpers.GetKismetMathLibrary()
    local step = KML:Multiply_VectorFloat(KML:GetForwardVector(pc:GetControlRotation()), BLINK_DISTANCE)
    -- sweep = true: stop at the first wall instead of ending up inside it (noclip ignores walls)
    pawn:K2_SetActorLocation(KML:Add_VectorVector(pawn:K2_GetActorLocation(), step), true, {}, false)
end
end

local NO_ROTATION, ONE = { Pitch = 0, Yaw = 0, Roll = 0 }, { X = 1, Y = 1, Z = 1 }
local MOVABLE = 2 -- EComponentMobility

-- Spawn an actor of a class (object or path) at a transform; setup(actor) runs before it appears.
local function spawn(pc, class, xf, setup, collisionMethod, owner)
    local GS = UEHelpers.GetGameplayStatics()
    if type(class) == "string" then class = StaticFindObject(class) end
    local ok, a = pcall(function()
        return GS:BeginDeferredActorSpawnFromClass(pc, class, xf, collisionMethod or SPAWN_ALWAYS, owner or pc, SCALE_MULTIPLY)
    end)
    if not ok then -- older engine (Chapter 3): the same call without the scale setting
        a = GS:BeginDeferredActorSpawnFromClass(pc, class, xf, collisionMethod or SPAWN_ALWAYS, owner or pc)
    end
    if not valid(a) then return nil end
    if setup then setup(a) end
    if not pcall(function() GS:FinishSpawningActor(a, xf, SCALE_MULTIPLY) end) then
        GS:FinishSpawningActor(a, xf) -- older engine (Chapters 1-2)
    end
    return a
end

-- Extra lights cost the most in fog, glass/see-through effects, the sky and bounce lighting (Chapter 3 has
-- lots of all four), not in plain lighting. Keep Apex's lights out of those so they don't lag the game.
function live.cheapLight(l, sun)
    for _, f in ipairs({
        function() l:SetVolumetricScatteringIntensity(0) end, -- no glowing fog around the light
        function() l:SetAffectTranslucentLighting(false) end, -- see-through effects skip it
        function() l:SetIndirectLightingIntensity(0) end,     -- no bounce light to work out
        function() l.bCastVolumetricShadow = false end,
        function() if sun then l:SetAtmosphereSunLight(false) end end, -- the sky doesn't redraw for it
    }) do pcall(f) end
end

-- Fullbright: real "unlit" mode is removed from shipping games, so carry a big shadowless light.
local function syncFullbright(pc, pawn)
    if lamp and not lamp:IsValid() then lamp = nil end
    local addr = pawn:GetAddress()
    local wantLamp = S.fullbright or S.partyLight
    if lamp and (not wantLamp or lampPawn ~= addr) then lamp:K2_DestroyActor(); lamp = nil end
    if wantLamp and not lamp then
        local KML = UEHelpers.GetKismetMathLibrary()
        local xf = KML:MakeTransform(pawn:K2_GetActorLocation(), NO_ROTATION, ONE)
        lamp = spawn(pc, "/Script/Engine.PointLight", xf, function(a) a.LightComponent:SetMobility(MOVABLE) end)
        if not lamp then S.fullbright, S.partyLight = false, false; say("Fullbright doesn't work in this game"); return end
        local l = lamp.LightComponent
        l:SetCastShadows(false)
        l:SetAttenuationRadius(8000)
        live.cheapLight(l)
        lamp:K2_AttachToActor(pawn, NAME_None, 2, 2, 2, false) -- snap onto the player and follow them
        lampPawn, applied.light = addr, nil
    end
    if lamp and applied.light ~= opt("light") then
        applied.light = opt("light")
        lamp.LightComponent:SetIntensity(applied.light)
    end
    -- party light: cycle through the rainbow; back to white when it's switched off
    if lamp and S.partyLight then
        local h = (rtime * 0.5) % 1
        local r, g, b = math.abs(h * 6 - 3) - 1, 2 - math.abs(h * 6 - 2), 2 - math.abs(h * 6 - 4)
        lamp.LightComponent:SetLightColor(rgba(clamp(r, 0, 1), clamp(g, 0, 1), clamp(b, 0, 1)), true)
        applied.partyColor = true
    elseif lamp and applied.partyColor then
        lamp.LightComponent:SetLightColor(rgba(1, 1, 1), true)
        applied.partyColor = nil
    end
end

-- Light up dark maps: blockout and dev maps have no lights at all, so one lamp isn't enough.
-- Three shadowless suns from different sides + a brighter exposure over the whole map.
-- Level changes destroy them; they come back in the next level while the toggle is on.
function live.syncMapLights(pc, pawn)
    local ml = live.mapLightActors or {}
    local alive = ml[1] and ml[1]:IsValid()
    if not S.mapLights then
        if alive then for _, a in ipairs(ml) do pcall(function() a:K2_DestroyActor() end) end end
        live.mapLightActors = nil
        return
    end
    if alive then return end
    ml = {}
    local KML = UEHelpers.GetKismetMathLibrary()
    local at = pawn:K2_GetActorLocation()
    for _, d in ipairs({ { -55, 30, 6 }, { -55, 210, 4 }, { 35, 120, 2 } }) do
        local a = spawn(pc, "/Script/Engine.DirectionalLight", KML:MakeTransform(at, { Pitch = d[1], Yaw = d[2], Roll = 0 }, ONE),
            function(x) x.LightComponent:SetMobility(MOVABLE) end)
        if a then
            pcall(function() local l = a.LightComponent; l:SetCastShadows(false); l:SetIntensity(d[3]); live.cheapLight(l, true) end)
            table.insert(ml, a)
        end
    end
    local v = spawn(pc, "/Script/Engine.PostProcessVolume", KML:MakeTransform(at, NO_ROTATION, ONE))
    if v then
        pcall(function()
            v.bUnbound, v.Priority = true, 1000
            v.Settings.bOverride_AutoExposureBias = true
            v.Settings.AutoExposureBias = 1.5
        end)
        table.insert(ml, v)
    end
    if #ml == 0 then S.mapLights = false; say("This game wouldn't make map lights"); return end
    live.mapLightActors = ml
end

-- Lag fix: the game's moving lights are redrawn every frame (baked ones are free), so switch those off.
-- Rechecked every 2 seconds because Chapter 3 streams new rooms in as you walk. Apex's own lights stay on.
live.LIGHT_CLASSES = { "PointLightComponent", "SpotLightComponent", "RectLightComponent" }
function live.syncLightsOff()
    live.lightsOffList = live.lightsOffList or {}
    if not S.lightsOff then
        if next(live.lightsOffList) then
            for _, l in pairs(live.lightsOffList) do pcall(function() if l:IsValid() then l:SetVisibility(true, false) end end) end
            live.lightsOffList = {}
        end
        return
    end
    if (rtime or 0) < (live.lightsOffT or 0) then return end
    live.lightsOffT = (rtime or 0) + 2
    local mine = {}
    if lamp and lamp:IsValid() then mine[lamp:GetAddress()] = true end
    for _, a in ipairs(live.mapLightActors or {}) do pcall(function() mine[a:GetAddress()] = true end) end
    local n = 0
    for _, cls in ipairs(live.LIGHT_CLASSES) do
        for _, l in ipairs(FindAllOf(cls) or {}) do
            pcall(function()
                if not l:IsValid() or live.lightsOffList[l:GetAddress()] or l.Mobility == 0 then return end -- 0 = baked
                local o = l:GetOwner()
                if o and o:IsValid() and mine[o:GetAddress()] then return end
                if l:IsVisible() then l:SetVisibility(false, false); live.lightsOffList[l:GetAddress()] = l; n = n + 1 end
            end)
        end
    end
    if n > 0 and not live.lightsOffSaid then live.lightsOffSaid = true; say("Turned off " .. n .. " game lights (Fullbright helps if it's too dark)") end
end

-- Max FPS mode: the heavy effects off. Each setting is read first and put back exactly as it was.
live.FPS_CVARS = { { "r.ShadowQuality", 0 }, { "r.VolumetricFog", 0 }, { "r.AmbientOcclusionLevels", 0 }, { "r.SSR.Quality", 0 },
                    { "r.LightShaftQuality", 0 }, { "r.MotionBlurQuality", 0 }, { "r.DynamicGlobalIlluminationMethod", 0 },
                    { "r.ReflectionMethod", 0 }, { "r.Shadow.Virtual.Enable", 0 } }
function live.syncMaxFps(pc)
    if (live.maxFpsOn or false) == S.maxFps then return end
    live.maxFpsOn = S.maxFps
    local KSL = UEHelpers.GetKismetSystemLibrary()
    if S.maxFps then
        live.fpsSaved = {}
        for _, c in ipairs(live.FPS_CVARS) do
            pcall(function() local v = KSL:GetConsoleVariableIntValue(c[1]); if type(v) == "number" then live.fpsSaved[c[1]] = v end end)
            pcall(function() KSL:ExecuteConsoleCommand(pc, c[1] .. " " .. c[2], pc) end)
        end
        say("Max FPS mode on")
    else
        for name, v in pairs(live.fpsSaved or {}) do
            pcall(function() KSL:ExecuteConsoleCommand(pc, name .. " " .. tostring(math.floor(v)), pc) end)
        end
        live.fpsSaved = nil
    end
end

local function findAsset(path)
    local o = StaticFindObject(path)
    if valid(o) then return o end
    pcall(LoadAsset, path) -- not loaded yet: load it from the game's files
    o = StaticFindObject(path)
    if valid(o) then return o end
end

-- Make one part with the current shape/size/color. A ghost is the see-through preview: no collision.
local function makePart(pc, loc, yaw, ghost, shape, colorIdx, size, meshPath)
    local mesh
    if meshPath then
        local nm = meshPath:match("([^/]+)$")
        mesh = findAsset(meshPath .. "." .. nm)
        if not mesh then return nil, "Couldn't load that model" end
    else
        mesh = findAsset(SHAPE_PATHS[shape or S.partShape])
        if not mesh then return nil, "This game doesn't include that shape" end
    end
    local KML = UEHelpers.GetKismetMathLibrary()
    local sz = size or opt("partSize")
    local xf = KML:MakeTransform(loc, { Pitch = 0, Yaw = yaw, Roll = 0 }, { X = sz, Y = sz, Z = sz })
    local part = spawn(pc, "/Script/Engine.StaticMeshActor", xf, function(a)
        a.StaticMeshComponent:SetMobility(MOVABLE)
        a.StaticMeshComponent:SetStaticMesh(mesh)
    end)
    if not part then return nil, "Couldn't place a part here" end
    local comp = part.StaticMeshComponent
    local mat = not meshPath and findAsset(SHAPE_MATERIAL) -- game models keep their own look
    if mat then
        pcall(function()
            local mi = comp:CreateDynamicMaterialInstance(0, mat, NAME_None)
            mi:SetVectorParameterValue(fname("Color"), PART_COLORS[colorIdx or S.partColor])
        end)
    end
    if ghost then part:SetActorEnableCollision(false)
    elseif S.partPhysics then comp:SetSimulatePhysics(true) end
    return part
end

-- another colour for a part that's already there
function A.tintPart(part, c)
    local mat = findAsset(SHAPE_MATERIAL)
    if mat then pcall(function() part.StaticMeshComponent:CreateDynamicMaterialInstance(0, mat, NAME_None):SetVectorParameterValue(fname("Color"), PART_COLORS[c]) end) end
end
-- remember a part so the editor can pick it up later
local function keepPart(part, loc, name)
    local x, y, z = {}, {}, {}
    pcall(function() UEHelpers.GetKismetMathLibrary():BreakVector(loc, x, y, z) end)
    table.insert(ED.parts, { actor = part, size = opt("partSize"), name = name or OPTIONS.partShape.labels[S.partShape], x = tonumber(x.X), y = tonumber(y.Y), z = tonumber(z.Z),
                             asset = { kind = "shape", shape = S.partShape, color = S.partColor }, physics = S.partPhysics })
    ED.v = ED.v + 1
    return ED.parts[#ED.parts]
end

-- Without the editor camera: put a part a little in front of wherever the camera looks.
function A.placeInFront(pc)
    local KML = UEHelpers.GetKismetMathLibrary()
    local mgr = pc.PlayerCameraManager
    local dist = 250 + 100 * opt("partSize") -- bigger parts appear further away so they don't land on you
    local loc = KML:Add_VectorVector(mgr:GetCameraLocation(),
                                     KML:Multiply_VectorFloat(KML:GetForwardVector(mgr:GetCameraRotation()), dist))
    local part, err = makePart(pc, loc, 0, false)
    if not part then say(err); return end
    live.pushAdd(keepPart(part, loc))
    say("Placed (" .. #ED.parts .. ")")
end

local function syncFov(pc, pawn)
    local mul = opt("fov")
    if live.zoomHeld and not S.editor then mul = mul * 0.35 end
    if S.drunk then mul = mul * (1 + 0.12 * math.sin(rtime * 2.2)) end
    if mul == 1 and not scaled.FieldOfView then return end
    local cam = pawn:GetComponentByClass(StaticFindObject("/Script/Engine.CameraComponent"))
    if valid(cam) then scaleProp(cam, "FieldOfView", mul) end
end

-- Freecam: spawn a separate camera and look through it. The body stays frozen where it was.
local function syncFreecam(pc, pawn)
    if S.teleport then
        S.teleport = false
        if ccam and ccam:IsValid() then
            pawn:K2_TeleportTo(ccam:K2_GetActorLocation(), pawn:K2_GetActorRotation())
            S.freecam, S.cineCam = false, false
            flash()
        else
            say("Turn on a freecam first")
        end
    end
end

local trace, groundBelow, syncCineCam -- defined in the block below
do
-- Cutscene freecam: a camera that works even while a cutscene runs. Cutscenes switch the view to
-- their own camera and block normal mouse look, so this one (1) tells the cutscene players to stop
-- taking over the camera and (2) reads the mouse itself (arrow keys also work).
local LOOK_SENS, KEY_LOOK_SPEED = 2.5, 90
local camVel = { X = 0, Y = 0, Z = 0 }
local smYaw, smPitch, fov, wantFov, baseFov, roll, wantRoll, held = 0, 0, 90, 90, 90, 0, 0, 0
local CAM_KEYS = "WASD  move     Space / Ctrl  up, down     Shift  faster     Scroll  speed     Right mouse + scroll  zoom     Z / C  tilt     R  reset"
-- the wheel is pressed and let go within one frame, so asking whether it's "down" never sees it
local function wheel(pc)
    local function hit(k)
        local ok, w = pcall(function() return pc:WasInputKeyJustPressed(K[k]) end)
        return (ok and w == true) or justPressed(pc, k)
    end
    return (hit("WHEEL_UP") and 1 or 0) - (hit("WHEEL_DOWN") and 1 or 0)
end
local function follow(rate, dt) return 1 - math.exp(-rate * dt) end
local lastReal, mouseBroken, cineFrames = nil, false, 0

local function holdCuts(on)
    if not on then
        for _, p in pairs(heldPlayers) do
            if p:IsValid() then pcall(function() p:SetDisableCameraCuts(false) end) end
        end
        heldPlayers = {}
        return
    end
    for _, cls in ipairs({ "LevelSequencePlayer", "MovieSceneSequencePlayer" }) do
        for _, p in ipairs(FindAllOf(cls) or {}) do
            if p:IsValid() then
                local addr = p:GetAddress()
                if not heldPlayers[addr] then
                    local ok, already = pcall(function() return p:GetDisableCameraCuts() end)
                    if not (ok and already == true) then -- leave sequences that already disable cuts alone
                        if pcall(function() p:SetDisableCameraCuts(true) end) then heldPlayers[addr] = p end
                    end
                end
            end
        end
    end
end

-- Read an engine vector as three plain numbers (nil if this game won't give them to us).
local function breakVec(v)
    local KML = UEHelpers.GetKismetMathLibrary()
    local ok, x, y, z = pcall(function()
        local tx, ty, tz = {}, {}, {}
        KML:BreakVector(v, tx, ty, tz)
        return tx.X, ty.Y, tz.Z
    end)
    if ok and type(x) == "number" and type(y) == "number" and type(z) == "number" then
        return { X = x, Y = y, Z = z }
    end
end

local NO_COLOR = { R = 0, G = 0, B = 0, A = 0 }
function trace(pc, from, to)
    local hit = {}
    local ok, wasHit = pcall(function()
        return UEHelpers.GetKismetSystemLibrary():LineTraceSingle(pc.Pawn, from, to, 0, false, {}, 0, hit, true,
                                                                  NO_COLOR, NO_COLOR, 0.0)
    end)
    if not (ok and wasHit) then return nil end
    local ok2, x, y, z = pcall(function() local p = hit.ImpactPoint; return p.X, p.Y, p.Z end)
    if ok2 and type(x) == "number" and type(y) == "number" and type(z) == "number" then
        return { X = x, Y = y, Z = z }
    end
end

-- The floor under a point (looks from a bit above it down to 50 m below).
function groundBelow(pc, at)
    local KML = UEHelpers.GetKismetMathLibrary()
    return trace(pc, KML:Add_VectorVector(at, { X = 0, Y = 0, Z = 300 }), KML:Add_VectorVector(at, { X = 0, Y = 0, Z = -5000 }))
end

function syncCineCam(pc)
    local GS, KML = UEHelpers.GetGameplayStatics(), UEHelpers.GetKismetMathLibrary()
    if ccam and not ccam:IsValid() then ccam = nil end
    local active = S.cineCam or S.editor or S.freecam

    if active and not ccam then
        local mgr = pc.PlayerCameraManager
        local rot = mgr:GetCameraRotation()
        ED.yaw, ED.pitch = 0, 0
        pcall(function() -- start looking the same way as the current camera
            local r, p, y = {}, {}, {}
            KML:BreakRotator(rot, r, p, y)
            if type(p.Pitch) == "number" then ED.pitch = p.Pitch end
            if type(y.Yaw) == "number" then ED.yaw = y.Yaw end
        end)
        local xf = KML:MakeTransform(mgr:GetCameraLocation(), { Pitch = ED.pitch, Yaw = ED.yaw, Roll = 0 }, ONE)
        prevView = pc:GetViewTarget()
        ccam = spawn(pc, "/Script/Engine.CameraActor", xf)
        if not ccam then S.cineCam, S.editor, S.freecam = false, false, false; say("This camera doesn't work here"); return end
        ED.cam = breakVec(mgr:GetCameraLocation()) or breakVec(ccam:K2_GetActorLocation())
        if ED.pitch > 180 then ED.pitch = ED.pitch - 360 end
        smYaw, smPitch, roll, wantRoll, held = ED.yaw, ED.pitch, 0, 0, 0
        baseFov = tonumber(mgr:GetFOVAngle()) or 90
        fov, wantFov = baseFov, baseFov
        pcall(function()
            ccam.CameraComponent.bConstrainAspectRatio = false
            ccam.CameraComponent.FieldOfView = mgr:GetFOVAngle()
        end)
        if S.cineCam then holdCuts(true) end
        pc:SetViewTargetWithBlend(ccam, 0, 0, 0, false)
        lastReal, cineFrames = nil, 0
        camVel = { X = 0, Y = 0, Z = 0 }
        if not S.editor then live.camHint(CAM_KEYS) end
    elseif not active and ccam then
        holdCuts(false)
        local back = (prevView and prevView:IsValid()) and prevView or pc.Pawn
        if valid(back) then pc:SetViewTargetWithBlend(back, 0, 0, 0, false) end
        ccam:K2_DestroyActor()
        ccam, prevView, ED.cam = nil, nil, nil
    end
    if not ccam then return end
    if not S.cineCam and next(heldPlayers) then holdCuts(false) end -- editor alone doesn't block cutscenes

    -- keep our camera in charge, also for cutscenes that start later
    cineFrames = cineFrames + 1
    if S.cineCam and cineFrames % 30 == 0 then holdCuts(true) end
    local vt = pc:GetViewTarget()
    if not valid(vt) or vt:GetAddress() ~= ccam:GetAddress() then pc:SetViewTargetWithBlend(ccam, 0, 0, 0, false) end

    -- real time, so it still moves smoothly when the game is slowed down
    local now = GS:GetRealTimeSeconds(pc)
    local dt = lastReal and math.max(0, math.min(now - lastReal, 0.1)) or 0
    lastReal = now

    local grab = S.editor and ED.grab or nil                    -- "look" right mouse, "pan" middle mouse, "orbit" Alt + left
    local busy = S.console or live.popup ~= nil or live.typing() -- those keys are for typing

    -- where it looks
    local usedControl = false
    if S.freecam then -- the game's own mouse look
        local ok, p, y = pcall(function()
            local r, pp, yy = {}, {}, {}
            KML:BreakRotator(pc:GetControlRotation(), r, pp, yy)
            return pp.Pitch, yy.Yaw
        end)
        if ok and type(p) == "number" and type(y) == "number" then
            if p > 180 then p = p - 360 end -- engine gives 0..360, we want -90..90
            ED.pitch, ED.yaw, usedControl = clamp(p, -89, 89), y, true
        end
    end
    local mdx, mdy = 0, 0
    if not usedControl and not mouseBroken and not S.cursor then -- no mouse look while clicking the menu
        local ok = pcall(function()
            local dx, dy = {}, {}
            pc:GetInputMouseDelta(dx, dy)
            mdx, mdy = tonumber(dx.DeltaX) or 0, tonumber(dy.DeltaY) or 0
        end)
        if not ok then mouseBroken = true; say("Use the arrow keys to look around") end
    end
    local p0, y0 = math.rad(ED.pitch), math.rad(ED.yaw)
    if grab == "pan" and ED.cam then -- the scene sticks to the mouse
        local d = ED.sel and ED.sel.x and math.sqrt((ED.sel.x - ED.cam.X) ^ 2 + (ED.sel.y - ED.cam.Y) ^ 2 + (ED.sel.z - ED.cam.Z) ^ 2) or 700
        local k = clamp(d, 150, 6000) * 0.015
        ED.cam = { X = ED.cam.X + (math.sin(y0) * mdx + math.sin(p0) * math.cos(y0) * mdy) * k,
                   Y = ED.cam.Y + (-math.cos(y0) * mdx + math.sin(p0) * math.sin(y0) * mdy) * k, Z = ED.cam.Z - math.cos(p0) * mdy * k }
        ccam:K2_SetActorLocation(ED.cam, false, {}, false)
        live.focusTo = nil
    elseif not usedControl then
        local arrows = S.cineCam and not busy
        local sens = LOOK_SENS * fov / baseFov -- zoomed in: finer
        ED.yaw = (ED.yaw + mdx * sens + (arrows and axis(pc, "LOOK_R", "LOOK_L") or 0) * KEY_LOOK_SPEED * dt) % 360
        ED.pitch = clamp(ED.pitch + mdy * sens + (arrows and axis(pc, "LOOK_U", "LOOK_D") or 0) * KEY_LOOK_SPEED * dt, -89, 89)
    end
    local rate = opt("camSmooth")
    local k2 = follow(S.editor and 26 or rate * 2.2, dt)
    smYaw = (smYaw + (((ED.yaw - smYaw + 540) % 360) - 180) * k2) % 360
    smPitch = smPitch + (ED.pitch - smPitch) * k2
    local p, y = math.rad(ED.pitch), math.rad(ED.yaw)
    local fx, fy, fz = math.cos(p) * math.cos(y), math.cos(p) * math.sin(y), math.sin(p)
    local rx, ry = -math.sin(y), math.cos(y)

    if grab == "orbit" and ED.cam then -- circle around the selected object, or what's in the middle of the view
        if not ED.pivot then
            local r = ED.sel
            ED.pivot = r and r.x and { X = r.x, Y = r.y, Z = r.z } or { X = ED.cam.X + fx * 600, Y = ED.cam.Y + fy * 600, Z = ED.cam.Z + fz * 600 }
            ED.pivotD = math.max(60, math.sqrt((ED.pivot.X - ED.cam.X) ^ 2 + (ED.pivot.Y - ED.cam.Y) ^ 2 + (ED.pivot.Z - ED.cam.Z) ^ 2))
        end
        local want = { X = ED.pivot.X - fx * ED.pivotD, Y = ED.pivot.Y - fy * ED.pivotD, Z = ED.pivot.Z - fz * ED.pivotD }
        local k3 = follow(26, dt)
        ED.cam = { X = ED.cam.X + (want.X - ED.cam.X) * k3, Y = ED.cam.Y + (want.Y - ED.cam.Y) * k3, Z = ED.cam.Z + (want.Z - ED.cam.Z) * k3 }
        ccam:K2_SetActorLocation(ED.cam, false, {}, false)
        live.focusTo, camVel = nil, { X = 0, Y = 0, Z = 0 }
    else ED.pivot = nil end

    -- scroll: speed, zoom, or (editor, no button held) a step closer to what you point at
    local w = (busy or S.menu or (S.editor and ED.hover)) and 0 or wheel(pc)
    local moveRate = S.editor and 11 or rate
    if w ~= 0 then
        if S.editor and not grab then
            local d = live.mouseDir(pc)
            local far = ED.sel and ED.sel.x and ED.cam and math.sqrt((ED.sel.x - ED.cam.X) ^ 2 + (ED.sel.y - ED.cam.Y) ^ 2 + (ED.sel.z - ED.cam.Z) ^ 2) or 700
            local v = w * clamp(far * 0.18, 25, 900) * moveRate
            camVel = { X = camVel.X + d.X * v, Y = camVel.Y + d.Y * v, Z = camVel.Z + d.Z * v }
            live.focusTo = nil
        elseif not S.editor and isDown(pc, "RMB") then
            wantFov = clamp(wantFov * 0.87 ^ w, 6, 120)
            live.camHint(string.format("Zoom  %.1fx", baseFov / wantFov))
        else
            live.camMul = clamp(live.camMul * 1.25 ^ w, 0.05, 12)
            if not S.editor then live.camHint(string.format("Camera speed  %.1fx", live.camMul)) end
        end
    end
    local f, sd, u = 0, 0, 0
    if not busy and (not S.editor or grab == "look") then
        f, sd = axis(pc, "W", "S"), axis(pc, "D", "A")
        u = S.editor and axis(pc, "E", "Q") or clamp(axis(pc, "UP", "DOWN") + axis(pc, "E", "Q"), -1, 1)
    end
    if not S.editor and not busy then
        wantRoll = clamp(wantRoll + axis(pc, "C", "Z") * 45 * dt, -90, 90)
        if justPressed(pc, "R") then wantRoll, wantFov, live.camMul = 0, baseFov, 1; live.camHint(CAM_KEYS) end
    end
    local len = math.sqrt(f * f + sd * sd + u * u)
    if len > 1 then f, sd, u = f / len, sd / len, u / len end -- diagonal isn't faster
    -- Shift is faster at once and keeps gaining while you hold it
    held = (len > 0 and isDown(pc, "FAST")) and math.min(held + dt, 4) or 0
    local speed = (S.editor and 750 or opt("camSpeed")) * live.camMul * (held > 0 and 2.4 + held * 1.3 or 1)
    local k = follow(moveRate, dt)
    camVel.X = camVel.X + ((fx * f + rx * sd) * speed - camVel.X) * k
    camVel.Y = camVel.Y + ((fy * f + ry * sd) * speed - camVel.Y) * k
    camVel.Z = camVel.Z + ((fz * f + u) * speed - camVel.Z) * k
    local to = live.focusTo
    if to and (len > 0 or not S.editor or not ED.cam) then to, live.focusTo = nil, nil end
    if to then -- F: glide to the selected object
        local g = follow(8, dt)
        ED.cam = { X = ED.cam.X + (to.X - ED.cam.X) * g, Y = ED.cam.Y + (to.Y - ED.cam.Y) * g, Z = ED.cam.Z + (to.Z - ED.cam.Z) * g }
        ccam:K2_SetActorLocation(ED.cam, false, {}, false)
        camVel = { X = 0, Y = 0, Z = 0 }
        if math.abs(to.X - ED.cam.X) + math.abs(to.Y - ED.cam.Y) + math.abs(to.Z - ED.cam.Z) < 2 then live.focusTo = nil end
    elseif math.abs(camVel.X) + math.abs(camVel.Y) + math.abs(camVel.Z) > 0.5 then
        local d = { X = camVel.X * dt, Y = camVel.Y * dt, Z = camVel.Z * dt }
        if ED.cam then -- we know where the camera is: keep it as numbers (the editor needs them)
            ED.cam = { X = ED.cam.X + d.X, Y = ED.cam.Y + d.Y, Z = ED.cam.Z + d.Z }
            ccam:K2_SetActorLocation(ED.cam, false, {}, false)
        else
            ccam:K2_SetActorLocation(KML:Add_VectorVector(ccam:K2_GetActorLocation(), d), false, {}, false)
        end
    end
    roll = roll + (wantRoll - roll) * follow(8, dt)
    ccam:K2_SetActorRotation({ Pitch = smPitch, Yaw = smYaw, Roll = roll }, false)
    if math.abs(wantFov - fov) > 0.01 then
        fov = fov + (wantFov - fov) * follow(9, dt)
        pcall(function() ccam.CameraComponent.FieldOfView = fov end)
    end
end

end
---------------------------------------------------------------- god mode / freeze monsters
-- Values on the player's own class whose name has `word` in it (e.g. "Health", "CurrentStamina"),
-- with their value right now. Values named Max... are left alone.
local function scanProps(pawn, word)
    local found = {}
    pcall(function()
        local cls, guard = pawn:GetClass(), 0
        while cls and cls:IsValid() and guard < 40 do -- walk up the class chain
            guard = guard + 1
            cls:ForEachProperty(function(p)
                local n = p:GetFName():ToString()
                local l = n:lower()
                if l:find(word) and not l:find("max") then
                    local v = pawn[n]
                    if type(v) == "number" and v > 0 then found[n] = v end
                end
            end)
            cls = cls:GetSuperStruct()
        end
    end)
    return found
end

-- God mode: the engine's damage is switched off and any health value is kept full.
-- shortcut: scripted grabs/jumpscares aren't damage and still happen; Freeze monsters covers those.
local function syncGod(pawn)
    if S.god then
        local addr = pawn:GetAddress()
        if godPawn ~= addr then godPawn, godProps = addr, scanProps(pawn, "health") end
        if pawn.bCanBeDamaged then pawn.bCanBeDamaged = false; godDamageOff = true end
        for n, full in pairs(godProps) do
            local v = pawn[n]
            if type(v) == "number" and v < full then pawn[n] = full end
        end
    elseif godPawn then
        -- whichever body you're in now (Play as swaps bodies) can be hurt again
        if godDamageOff then pawn.bCanBeDamaged = true end
        godPawn, godProps, godDamageOff = nil, nil, nil
    end
end

-- Infinite stamina: same idea as the health refill, for values named like "Stamina".
local stamPawn, stamProps
local function syncStamina(pawn)
    if not S.stamina then stamPawn, stamProps = nil, nil; return end
    local addr = pawn:GetAddress()
    if stamPawn ~= addr then
        stamPawn, stamProps = addr, scanProps(pawn, "stamina")
        if not next(stamProps) then say("No stamina found on your player in this chapter") end
    end
    for n, full in pairs(stamProps) do
        local v = pawn[n]
        if type(v) == "number" and v < full then pawn[n] = full end
    end
end

-- One-shot cheats from the Cheats app.
local function syncCheatButtons(pawn)
    if S.launch then
        S.launch = false
        pawn:LaunchCharacter({ X = 0, Y = 0, Z = 2500 }, false, true)
    end
    if S.removeMonsters then
        S.removeMonsters = false
        local me, n = pawn:GetAddress(), 0
        for _, c in ipairs(FindAllOf("Character") or {}) do
            if c:IsValid() and c:GetAddress() ~= me then
                pcall(function() if valid(c.Controller) then c.Controller:K2_DestroyActor() end end)
                c:K2_DestroyActor()
                n = n + 1
            end
        end
        say(n > 0 and ("Removed " .. n .. " characters") or "No monsters around")
    end
end

local syncMonsters, syncAirTricks, syncViewCam, syncButtons, syncHide, syncCvars -- defined in the block below
do
-- Monsters: freeze / slow (their clock) and shrink / grow (their size). Rechecked twice a second
-- so new monsters are caught; everything is put back when switched off. Statues are left alone.
local monFrames, lastMonDil, lastMonScl = 0, 1, 1
function syncMonsters(pawn)
    local dil = (S.freeze and 0) or (S.slowMonsters and 0.33) or 1
    local scl = (S.shrinkMonsters and 0.4) or (S.growMonsters and 2.2) or 1
    if dil == 1 and scl == 1 then
        for _, r in pairs(frozen) do
            if r.c:IsValid() then
                if r.dil ~= 1 then r.c.CustomTimeDilation = 1 end
                if r.scl ~= 1 then r.c:SetActorScale3D(ONE) end
            end
        end
        frozen, lastMonDil, lastMonScl = {}, 1, 1
        return
    end
    monFrames = monFrames + 1
    if lastMonDil == dil and lastMonScl == scl and monFrames % 30 ~= 1 then return end
    lastMonDil, lastMonScl = dil, scl
    local me = pawn:GetAddress()
    for _, c in ipairs(FindAllOf("Character") or {}) do
        if c:IsValid() then
            local addr = c:GetAddress()
            if addr ~= me and not statues[addr] then
                local r = frozen[addr] or { c = c, dil = 1, scl = 1 }
                if r.dil ~= dil then c.CustomTimeDilation = dil; r.dil = dil end
                if r.scl ~= scl then c:SetActorScale3D({ X = scl, Y = scl, Z = scl }); r.scl = scl end
                frozen[addr] = r
            end
        end
    end
end

-- Every other character that is alive right now.
local function others(pawn)
    local me, out = pawn:GetAddress(), {}
    for _, c in ipairs(FindAllOf("Character") or {}) do
        if c:IsValid() and c:GetAddress() ~= me then table.insert(out, c) end
    end
    return out
end

local function nearestOther(pawn)
    local KML = UEHelpers.GetKismetMathLibrary()
    local me, best, bestD = pawn:K2_GetActorLocation(), nil, nil
    for _, c in ipairs(others(pawn)) do
        local d = KML:Vector_Distance(me, c:K2_GetActorLocation())
        if type(d) == "number" and (not bestD or d < bestD) then best, bestD = c, d end
    end
    return best
end
A.spawn, A.others, A.makePart, A.NO_ROTATION, A.ONE = spawn, others, makePart, NO_ROTATION, ONE
do
-- Extra cheats that act once (teleports, turning, flash) or every frame (auto run, parachute),
-- and Fast hands / Long reach hands, which find the GrabPack hands and speed up their own values.
local HAND_CLASSES = { "BP_Hand_C", "BP_WiredHand_C", "BP_Hand_Blue_C", "BP_Hand_Red_C", "BP_Hand_Purple_C",
    "BP_Hand_Flare_C", "BP_Hand_Omni_C", "BP_LaunchableHand_Base_C", "BP_ProjectileHand_Base_C", "BP_BlueHand_C",
    "BP_RedHand_C", "BP_PurpleHand_C", "BP_FlareHand_C", "BP_ConductiveHand_C", "BP_PressuizedHand_C",
    "BP_OmniHand_Ch5Start_C", "BP_HuggyHand_C", "BP_HuggyHandLeft_C", "BP_HuggyHandRight_C", "BP_NewGrabpack_C" }
local handOrig = {}   -- "address/prop" -> { obj, prop, original value, kind }
local propCache = {}  -- class name + kind -> number properties that match
local handFrames = 0
local function matchingProps(obj, kind)
    local okC, cname = pcall(function() return obj:GetClass():GetFName():ToString() end)
    if not okC then return {} end
    local key = cname .. "/" .. kind
    if propCache[key] then return propCache[key] end
    local found = {}
    pcall(function()
        local cls, guard = obj:GetClass(), 0
        while cls and cls:IsValid() and guard < 40 do
            guard = guard + 1
            cls:ForEachProperty(function(p)
                local n = p:GetFName():ToString()
                local l = n:lower()
                local hit = kind == "speed" and (l:find("speed") or l:find("velocity"))
                    or kind == "range" and (l:find("range") or l:find("distance") or l:find("length") or l:find("reach"))
                if hit and not l:find("min") and type(obj[n]) == "number" then found[#found + 1] = n end
            end)
            cls = cls:GetSuperStruct()
        end
    end)
    propCache[key] = found
    return found
end
local function handObjects(pawn)
    local list = {}
    for _, cn in ipairs(HAND_CLASSES) do
        for _, h in ipairs(FindAllOf(cn) or {}) do
            if valid(h) then
                list[#list + 1] = h
                pcall(function() -- a hand's parts (e.g. its projectile movement) hold speeds too
                    local comps = h:K2_GetComponentsByClass(StaticFindObject("/Script/Engine.ActorComponent"))
                    comps:ForEach(function(_, c) local o = c:get(); if valid(o) then list[#list + 1] = o end end)
                end)
            end
        end
    end
    pcall(function() -- the player's own GrabPack parts (Chapter 3 keeps them on the player)
        local comps = pawn:K2_GetComponentsByClass(StaticFindObject("/Script/Engine.ActorComponent"))
        comps:ForEach(function(_, c)
            local o = c:get()
            local n = valid(o) and o:GetClass():GetFName():ToString():lower() or ""
            if n:find("grab") or n:find("hand") then list[#list + 1] = o end
        end)
    end)
    return list
end
-- your GrabPack hands are separate objects hanging on your body
function live.hideHands(pawn, on)
    for _, cn in ipairs(HAND_CLASSES) do
        for _, h in ipairs(FindAllOf(cn) or {}) do
            pcall(function()
                local p = h:GetAttachParentActor()
                if valid(p) and p:GetAddress() == pawn:GetAddress() then h:SetActorHiddenInGame(on) end
            end)
        end
    end
end
local function syncHands(pawn)
    handFrames = handFrames + 1
    if handFrames % 30 ~= 0 then return end -- twice a second is plenty (new hands appear when you pick them up)
    local want = { speed = S.fastHands and opt("handSpeed") or nil, range = S.longHands and 3 or nil }
    -- put back values for whatever was switched off
    for k, e in pairs(handOrig) do
        if not want[e[4]] then
            pcall(function() if valid(e[1]) then e[1][e[2]] = e[3] end end)
            handOrig[k] = nil
        end
    end
    if not (want.speed or want.range) then return end
    for _, o in ipairs(handObjects(pawn)) do
        local addr = o:GetAddress()
        for kind, mul in pairs(want) do
            for _, prop in ipairs(matchingProps(o, kind)) do
                local k = addr .. "/" .. prop
                local cur = o[prop]
                if type(cur) == "number" then
                    if not handOrig[k] then handOrig[k] = { o, prop, cur, kind } end
                    local target = handOrig[k][3] * mul
                    if math.abs(cur - target) > 0.01 then o[prop] = target end
                end
            end
        end
    end
end

-- Play a scene (jumpscare, cutscene) from the game's files. Characters made by the scene show up;
-- ones it expects to find already in the level only show up in the level it was made for.
function live.playSeq(pc, sc)
    local path = sc[3] .. "." .. sc[3]:match("([^/]+)$")
    pcall(LoadAsset, path)
    local seq = StaticFindObject(path)
    if not valid(seq) then say("Couldn't load " .. sc[1] .. " in this chapter"); return end
    if sc[3]:lower():find("jumpscare") and not S.god then S.god = true end
    local ok = pcall(function()
        local LSP = StaticFindObject("/Script/LevelSequence.Default__LevelSequencePlayer")
        local player = LSP:CreateLevelSequencePlayer(pc, seq, {}, {})
        player:Play()
    end)
    say(ok and ("Playing " .. sc[1] .. (S.god and "  (God mode is on)" or "")) or ("This game wouldn't play " .. sc[1]))
end

-- Find secrets in the chapter's own file list (works for every chapter, Chapters 1 and 2 too, because the
-- game reads its own files). New finds are added to the Secrets app and saved to secrets_found.txt.
local SCAN_WORDS = { "test", "debug", "proto", "blockout", "archive", "temp", "unused", "secret", "hidden",
                     "jumpscare", "jump_scare", "scare", "vhs", "tape", "experiment", "1006", "wip", "old_", "_old", "dev" }
function live.scanSecrets()
    local reg
    pcall(function() reg = StaticFindObject("/Script/AssetRegistry.Default__AssetRegistryImpl") end)
    if not valid(reg) then
        pcall(function() reg = StaticFindObject("/Script/AssetRegistry.Default__AssetRegistryHelpers"):GetAssetRegistry() end)
    end
    local out = {}
    local ok = reg and pcall(function() reg:GetAssetsByPath(FName("/Game"), out, true, true) end) -- true: only the list on disk. Walking everything in memory can crash while things are loading
    local list = out.OutAssetData or out -- the loader hands the list back either way
    if not ok or #list == 0 then say("This chapter didn't let Apex read its file list"); return end
    local known = {}
    for _, m in ipairs(MODULES) do if m.tab == SECRETS_TAB then known[m.name] = true end end
    for _, sc in ipairs(SECRETS[live.chapter] or {}) do known[sc[3]] = true end
    local found, maps, items = {}, 0, 0
    local loose = live.chapter == "ch1" or live.chapter == "ch2" -- few maps there: list them all
    for _, e in ipairs(list) do
        pcall(function()
            local ad = e
            if type(e) == "userdata" then pcall(function() ad = e:get() end) end
            local pkg = ad.PackageName:ToString()
            if known[pkg] then return end
            local nm = pkg:match("([^/]+)$")
            local low, path = nm:lower(), pkg:lower()
            local byName, byPath = false, loose
            for _, w in ipairs(SCAN_WORDS) do
                if low:find(w, 1, true) then byName = true; break end
                byPath = byPath or path:find(w, 1, true) ~= nil
            end
            if not (byName or byPath) or path:find("_builtdata", 1, true) then return end
            local cls = ""
            pcall(function() cls = ad.AssetClass:ToString() end)
            if cls == "" or cls == "None" then pcall(function() cls = ad.AssetClassPath.AssetName:ToString() end) end
            local kind = (cls == "World" and "map") or (cls == "LevelSequence" and "seq") or ((cls == "Blueprint" or cls == "BlueprintGeneratedClass") and "bp")
                         or (cls == "StaticMesh" and "mesh")
            if not kind or not byName and kind ~= "map" then return end -- items: only the name counts (whole folders are "Developers")
            if kind == "map" then if maps >= 80 then return end; maps = maps + 1
            else if items >= 80 then return end; items = items + 1 end
            known[pkg] = true
            table.insert(found, { nm, kind, pkg, "Found by the scanner in " .. pkg })
        end)
    end
    table.sort(found, function(a, b) return a[1]:lower() < b[1]:lower() end)
    local f = io.open(MOD_DIR .. "secrets_found.txt", "w")
    for _, sc in ipairs(found) do
        live.addSecretRow(sc)
        if f then f:write(sc[2], "  ", sc[3], "\n") end
    end
    if f then f:close() end
    if #found > 0 then live.rebuild() end
    say(#found > 0 and ("Found " .. maps .. " maps and " .. items .. " items - they're in Secrets now")
        or "Nothing new found in this chapter")
end

-- Find secrets on this map: every actor in the level whose class sounds like a secret or collectible.
live.MAP_WORDS = { "vhs", "tape", "collect", "secret", "hidden", "easter", "trophy", "statue", "note", "document",
                   "poster", "gamepiece", "figurine", "bonus", "unlock", "pickup" }
-- Developer notes: Chapters 4-5 ship the Noted Pro sticky-note plugin, and devs also leave floating 3D text.
live.NOTE_WORDS = { "noted_pro", "note", "textrender", "comment", "todo" }
-- Every piece of text a note actor holds (its blueprint's text values, one struct/array deep).
function live.noteText(a)
    local out, seen = {}, {}
    local function add(v)
        local ok, txt = pcall(function() return v:ToString() end)
        if not ok or type(txt) ~= "string" then return end
        txt = txt:gsub("^%s+", ""):gsub("%s+$", "")
        if #txt > 1 and txt ~= "None" and not seen[txt] and not txt:find("^/Game/") then seen[txt] = true; out[#out + 1] = txt end
    end
    local function walk(obj, st, depth)
        st:ForEachProperty(function(p)
            pcall(function()
                local n, ty = p:GetFName():ToString(), p:GetClass():GetFName():ToString()
                if ty == "StrProperty" or ty == "TextProperty" then add(obj[n])
                elseif ty == "StructProperty" and depth < 2 then walk(obj[n], p:GetStruct(), depth + 1)
                elseif ty == "ArrayProperty" and depth < 2 then obj[n]:ForEach(function(_, e) add(e:get()) end) end
            end)
        end)
    end
    pcall(function() add(a.TextRender.Text) end) -- plain floating 3D text
    pcall(function()
        local cls, guard = a:GetClass(), 0
        while cls and cls:IsValid() and guard < 6 and cls:GetFName():ToString():find("_C$") do -- blueprint classes only
            guard = guard + 1; walk(a, cls, 0); cls = cls:GetSuperStruct()
        end
    end)
    return table.concat(out, "  |  ")
end

function live.scanMap(pawn, notesOnly)
    for i = #MODULES, 1, -1 do if MODULES[i].sec == "here" then table.remove(MODULES, i) end end
    local me = pawn:K2_GetActorLocation()
    local found = {}
    for _, a in ipairs(FindAllOf("Actor") or {}) do
        pcall(function()
            if not a:IsValid() or a:GetAddress() == pawn:GetAddress() then return end
            local cls = a:GetClass():GetFName():ToString()
            local low = cls:lower()
            for _, w in ipairs(notesOnly and live.NOTE_WORDS or live.MAP_WORDS) do
                if low:find(w, 1, true) then
                    local text = ""
                    for _, nw in ipairs(live.NOTE_WORDS) do if low:find(nw, 1, true) then text = live.noteText(a); break end end
                    local p = a:K2_GetActorLocation()
                    local d = math.sqrt((p.X - me.X) ^ 2 + (p.Y - me.Y) ^ 2 + (p.Z - me.Z) ^ 2) / 100
                    local name = cls:gsub("^BP_", ""):gsub("_C$", ""):gsub("_", " ")
                    table.insert(found, { name = name, actor = a, d = d, text = text })
                    return
                end
            end
        end)
    end
    table.sort(found, function(x, y) return x.d < y.d end)
    local notes, f = 0, nil
    for i = 1, math.min(#found, 60) do
        local fd = found[i]
        local label, info = fd.name, "Found in this level. GO teleports you right to it."
        if fd.text ~= "" then
            notes = notes + 1
            label = "NOTE: " .. (#fd.text > 40 and fd.text:sub(1, 38) .. ".." or fd.text)
            info = "Developer note: " .. fd.text
            f = f or io.open(MOD_DIR .. "dev_notes.txt", "a")
            if f then f:write(live.chapter or "?", "  ", fd.name, ":  ", fd.text, "\n") end
        end
        local sc = { label .. string.format("  (%dm)", math.floor(fd.d)), "here", fd.actor }
        table.insert(MODULES, { tab = SECRETS_TAB, sec = "here", name = sc[1], hint = "GO",
            run = function() S.secretReq = sc end, info = info })
    end
    if f then f:close() end
    S.secretSec = "here"
    live.rebuild()
    if notesOnly then
        say(notes > 0 and ("Found " .. notes .. " dev notes - top of Secrets, also saved to dev_notes.txt")
            or (#found > 0 and ("Found " .. #found .. " note objects but no text in them") or "No dev notes on this map"))
    else
        say(#found > 0 and ("Found " .. #found .. " things on this map (" .. notes .. " notes) - they're at the top of Secrets") or "Nothing secret-looking found on this map")
    end
end

function live.syncExtras(pc, pawn, move)
    local KML = UEHelpers.GetKismetMathLibrary()
    try("hands", syncHands, pawn)
    if S.flashReq then S.flashReq = nil; flash() end
    -- just arrived in a secret map: most have no lights or sky (black screen) and no floor where you start
    if live.secretArrive and pc:GetAddress() ~= live.secretFromPC then
        local name = live.secretArrive
        live.secretArrive = nil
        if live.pendingScare then
            S.god, S.mapLights = true, true
            live.scareAt = (rtime or 0) + 3 -- let the level's rooms and characters load first
        else
            S.fullbright, S.brightGamma, S.fly, S.mapLights = true, true, true, true
        end
        local here = pawn:K2_GetActorLocation()
        if not groundBelow(pc, here) then
            -- nothing under you: fly to the middle of the level's objects
            local sx, sy, sz, n = 0, 0, 0, 0
            for i, a in ipairs(FindAllOf("StaticMeshActor") or {}) do
                if i > 3000 then break end
                pcall(function()
                    local x, y, z = {}, {}, {}
                    KML:BreakVector(a:K2_GetActorLocation(), x, y, z)
                    if type(x.X) == "number" then sx, sy, sz, n = sx + x.X, sy + y.Y, sz + z.Z, n + 1 end
                end)
            end
            if n > 0 then pawn:K2_SetActorLocation({ X = sx / n, Y = sy / n, Z = sz / n + 300 }, false, {}, true) end
        end
        if live.notesNext then live.notesNext = nil; live.notesAt = (rtime or 0) + 2 end -- notes layer: read them once it loads
        say(live.pendingScare and (name .. " in 3...  (God mode + lights on)")
            or (name .. ": lights + flying on so you can see it (Move > Fly stops the flying)"))
    end
    if live.pendingScare and live.scareAt and (rtime or 0) >= live.scareAt then
        local sc = live.pendingScare
        live.pendingScare, live.scareAt = nil, nil
        if sc[2] == "seq" then live.playSeq(pc, sc) else S.spawnReq = { sc[1], sc[3] } end
    end
    if S.secretReq then
        local sc = S.secretReq
        S.secretReq = nil
        local dest = sc[2] == "map" and sc[3] or sc[5] -- jumpscares go to their own level first
        if sc[2] == "here" then
            local a = sc[3]
            if a and a:IsValid() then
                local KML = UEHelpers.GetKismetMathLibrary()
                pawn:K2_TeleportTo(KML:Add_VectorVector(a:K2_GetActorLocation(), { X = 0, Y = 0, Z = 120 }), pawn:K2_GetActorRotation())
                flash(); say("Teleported to " .. sc[1])
            else say(sc[1] .. " is gone (the level changed) - press Find again") end
        elseif sc[2] == "video" then
            local path = "..\\..\\Content\\Movies\\" .. sc[3]
            local f = io.open(path, "rb")
            if not f then say("Couldn't find " .. sc[3] .. " in this chapter's Movies folder")
            else
                f:close()
                local ok = pcall(os.execute, 'start "" "' .. path .. '"')
                say(ok and ("Opening " .. sc[1] .. " in your video player") or "Open it yourself: Content > Movies > " .. sc[3])
            end
        elseif sc[2] == "bink" then live.playTape(pc, sc)
        elseif dest then
            -- loading a level throws away where you are: ask first
            live.ask({ title = "Go to this level?", sub = sc[1] .. "\nYou leave the level you're in. Save your game first!", yes = "Load it",
                       run = function() live.goTo = { sc, dest } end })
        elseif sc[2] == "seq" then
            live.playSeq(pc, sc)
        elseif sc[2] == "mesh" then
            ED.placing = { kind = "mesh", path = sc[3], name = sc[1] }
            A.openEditor(true)
            say("Left click to place " .. sc[1] .. "  (Exit, top right, leaves the editor)")
        else
            if sc[3]:lower():find("jumpscare") and not S.god then S.god = true; say("God mode on so the jumpscare can't kill you") end
            S.spawnReq = { sc[1], sc[3] }
        end
    end
    if live.goTo then
        local sc, dest = live.goTo[1], live.goTo[2]
        live.goTo = nil
        live.secretFromPC = pc:GetAddress()
        say("Loading " .. sc[1] .. "...  (dev maps can be empty or broken)")
        live.secretArrive = sc[1] -- once there: lights, brightness, flying (see above)
        live.notesNext = dest:find("Comments", 1, true) ~= nil
        live.pendingScare = sc[2] ~= "map" and sc or nil
        pcall(function() UEHelpers.GetKismetSystemLibrary():ExecuteConsoleCommand(pc, "open " .. dest, pc) end)
    end
    if S.scanSecrets then S.scanSecrets = false; live.scanSecrets() end
    if S.scanMap then S.scanMap = false; live.scanMap(pawn) end
    if S.scanNotes then S.scanNotes = false; live.scanMap(pawn, true) end
    if live.notesAt and (rtime or 0) >= live.notesAt then live.notesAt = nil; live.scanMap(pawn, true) end
    if S.autoRun then pawn:AddMovementInput(pawn:GetActorForwardVector(), 1, false) end
    if S.parachute and move:IsFalling() then
        local vz = move.Velocity.Z
        if type(vz) == "number" and vz < -350 then move.Velocity.Z = -350 end
    end
    if S.rocketJump then
        S.rocketJump = nil
        pawn:LaunchCharacter(KML:Add_VectorVector(KML:Multiply_VectorFloat(pawn:GetActorForwardVector(), 1500),
                                                  { X = 0, Y = 0, Z = 900 }), true, true)
    end
    if S.stopNow then S.stopNow = nil; move:StopMovementImmediately(); say("Stopped") end
    if S.tpForward then
        S.tpForward = nil
        pawn:K2_SetActorLocation(KML:Add_VectorVector(pawn:K2_GetActorLocation(),
            KML:Multiply_VectorFloat(pawn:GetActorForwardVector(), 1000)), true, {}, true)
        flash()
    end
    if S.tpDown then
        S.tpDown = nil
        pawn:K2_SetActorLocation(KML:Add_VectorVector(pawn:K2_GetActorLocation(), { X = 0, Y = 0, Z = -600 }), false, {}, true)
    end
    local function viewYawPitch()
        local r, p, y = {}, {}, {}
        KML:BreakRotator(pc:GetControlRotation(), r, p, y)
        return tonumber(y.Yaw) or 0, tonumber(p.Pitch) or 0
    end
    if S.turnAround then
        S.turnAround = nil
        local y, p = viewYawPitch()
        pc:SetControlRotation({ Pitch = p, Yaw = y + 180, Roll = 0 })
    end
    if S.lookAhead then
        S.lookAhead = nil
        local y = viewYawPitch()
        pc:SetControlRotation({ Pitch = 0, Yaw = y, Roll = 0 })
    end
    if S.lookMonster then
        S.lookMonster = nil
        local m = nearestOther(pawn)
        if m then pc:SetControlRotation(KML:FindLookAtRotation(pc.PlayerCameraManager:GetCameraLocation(), m:K2_GetActorLocation()))
        else say("No monsters around") end
    end
    if S.turnMonsters then
        S.turnMonsters = nil
        local n = 0
        for _, c in ipairs(others(pawn)) do
            pcall(function()
                local r, p, y = {}, {}, {}
                KML:BreakRotator(c:K2_GetActorRotation(), r, p, y)
                c:K2_SetActorRotation({ Pitch = 0, Yaw = (tonumber(y.Yaw) or 0) + 180, Roll = 0 }, false)
                n = n + 1
            end)
        end
        say(n > 0 and ("Turned " .. n .. " monster(s) around") or "No monsters around")
    end
end
end

-- In-air tricks: jetpack, glide, bouncy landings, dash.
local function velZ(move)
    local ok, z = pcall(function() return move.Velocity.Z end)
    return ok and type(z) == "number" and z or nil
end
function syncAirTricks(pc, pawn, move)
    local falling = move.MovementMode == MOVE_FALLING
    local z = falling and velZ(move) or nil
    if z then
        local dt = UEHelpers.GetGameplayStatics():GetWorldDeltaSeconds(pc)
        dt = type(dt) == "number" and dt or 0.016
        if S.jetpack and isDown(pc, "UP") then
            pcall(function() move.Velocity.Z = math.min(z + 2600 * dt, 900) end)
        elseif S.glide and isDown(pc, "UP") and z < -180 then
            pcall(function() move.Velocity.Z = -180 end)
        end
        lastFallZ = z
    end
    if S.bouncy and wasFalling and not falling and move.MovementMode ~= MOVE_FLYING and lastFallZ < -500 then
        pawn:LaunchCharacter({ X = 0, Y = 0, Z = -lastFallZ * 0.8 }, false, true)
    end
    wasFalling = falling
    if S.dashNow then
        local KML = UEHelpers.GetKismetMathLibrary()
        local push = KML:Add_VectorVector(KML:Multiply_VectorFloat(pawn:GetActorForwardVector(), 2600), { X = 0, Y = 0, Z = 250 })
        pawn:LaunchCharacter(push, true, true)
        flash()
    end
end

-- Third person / top-down: a camera that follows you; your normal mouse look still steers.
function syncViewCam(pc, pawn)
    local mode = (S.thirdPerson and 1) or (S.topDown and 2) or nil
    if S.freecam or S.cineCam or S.editor then mode = nil end -- the other cameras win
    if vcam and not vcam:IsValid() then vcam = nil end
    local KML = UEHelpers.GetKismetMathLibrary()
    if mode and not vcam then
        local mgr = pc.PlayerCameraManager
        vcam = spawn(pc, "/Script/Engine.CameraActor", KML:MakeTransform(mgr:GetCameraLocation(), NO_ROTATION, ONE))
        if not vcam then S.thirdPerson, S.topDown = false, false; say("That view doesn't work here"); return end
        pcall(function()
            vcam.CameraComponent.bConstrainAspectRatio = false
            vcam.CameraComponent.FieldOfView = mgr:GetFOVAngle()
        end)
    elseif not mode and vcam then
        if not (S.freecam or S.cineCam or S.editor) then pc:SetViewTargetWithBlend(pawn, 0.25, 0, 0, false) end
        vcam:K2_DestroyActor()
        vcam = nil
    end
    if not vcam then return end
    local me = pawn:K2_GetActorLocation()
    if mode == 1 then
        local rot = pc:GetControlRotation()
        local far = (live.morph and live.morph.dist or 1) * math.max(1, live.scale or 1)
        -- sit straight behind your eyes, on the line you're looking along: the middle of the screen is then
        -- exactly where your hands (and GrabPack) aim. A small lift keeps your head out of the way.
        local eye = me
        pcall(function() eye = pawn:GetPawnViewLocation() end)
        local back = KML:Subtract_VectorVector(eye, KML:Multiply_VectorFloat(KML:GetForwardVector(rot), 330 * far))
        local loc = KML:Add_VectorVector(back, KML:Multiply_VectorFloat(KML:GetUpVector(rot), 25 * far))
        vcam:K2_SetActorLocationAndRotation(loc, rot, false, {}, true)
    else
        vcam:K2_SetActorLocationAndRotation(KML:Add_VectorVector(me, { X = 0, Y = 0, Z = 1400 }),
                                            { Pitch = -89, Yaw = 0, Roll = 0 }, false, {}, true)
    end
    local vt = pc:GetViewTarget()
    if not valid(vt) or vt:GetAddress() ~= vcam:GetAddress() then pc:SetViewTargetWithBlend(vcam, 0.25, 0, 0, false) end
end

-- One-shot buttons from the Cheats / Monsters / World / Fun apps.
local function fullHeal(pawn)
    local n = 0
    for name in pairs(scanProps(pawn, "health")) do
        local max = pawn["Max" .. name:gsub("^Current", "")]
        if type(max) ~= "number" then max = pawn.MaxHealth end
        if type(max) == "number" and max > 0 then pawn[name] = max; n = n + 1 end
    end
    say(n > 0 and "Healed!" or "No health bar found on your player here")
end

local function partRain(pc, pawn)
    local KML = UEHelpers.GetKismetMathLibrary()
    local me = pawn:K2_GetActorLocation()
    local keep = { S.partShape, S.partColor, S.partPhysics }
    S.partPhysics = true
    for _ = 1, 12 do
        S.partShape = math.random(1, 4)
        S.partColor = math.random(1, #PART_COLORS)
        local loc = KML:Add_VectorVector(me, { X = math.random(-600, 600), Y = math.random(-600, 600), Z = math.random(700, 1200) })
        local part = makePart(pc, loc, math.random(0, 359), false)
        if part then keepPart(part, loc) end
    end
    S.partShape, S.partColor, S.partPhysics = keep[1], keep[2], keep[3]
    say("Part rain!")
end

function syncButtons(pc, pawn, move)
    local KML = UEHelpers.GetKismetMathLibrary()
    if S.teleUp then
        S.teleUp = false
        pawn:K2_SetActorLocation(KML:Add_VectorVector(pawn:K2_GetActorLocation(), { X = 0, Y = 0, Z = 600 }), false, {}, true)
        flash()
    end
    if S.unstuck then
        S.unstuck, S.noclip, S.walkNoclip = false, false, false
        pawn:SetActorEnableCollision(true)
        pawn:K2_SetActorLocation(KML:Add_VectorVector(pawn:K2_GetActorLocation(), { X = 0, Y = 0, Z = 150 }), false, {}, true)
        move:SetMovementMode(MOVE_FALLING, 0)
        say("Unstuck!")
    end
    if S.fullHeal then S.fullHeal = false; fullHeal(pawn) end
    if S.partRain then S.partRain = false; partRain(pc, pawn) end
    if S.shockwave then
        S.shockwave = false
        local me = pawn:K2_GetActorLocation()
        for _, c in ipairs(others(pawn)) do
            local dir = KML:Normal(KML:Subtract_VectorVector(c:K2_GetActorLocation(), me), 0.0001)
            pcall(function() c:LaunchCharacter(KML:Add_VectorVector(KML:Multiply_VectorFloat(dir, 2500), { X = 0, Y = 0, Z = 900 }), true, true) end)
        end
        flash(rgba(1, 1, 1, 1))
        say("BOOM!")
    end
    if S.monstersSky then
        S.monstersSky = false
        for _, c in ipairs(others(pawn)) do pcall(function() c:LaunchCharacter({ X = 0, Y = 0, Z = 3500 }, false, true) end) end
        say("Up they go!")
    end
    if S.goNearest or S.summonNearest then
        local go = S.goNearest
        S.goNearest, S.summonNearest = false, false
        local c = nearestOther(pawn)
        if not c then say("No monsters around"); return end
        if go then
            pawn:K2_TeleportTo(KML:Add_VectorVector(c:K2_GetActorLocation(), { X = 250, Y = 0, Z = 60 }), pawn:K2_GetActorRotation())
        else
            local spot = KML:Add_VectorVector(pawn:K2_GetActorLocation(), KML:Multiply_VectorFloat(pawn:GetActorForwardVector(), 500))
            c:K2_TeleportTo(spot, c:K2_GetActorRotation())
        end
        flash()
    end
end

-- Hide my hands: hide your own body/hands (and show them again).
function syncHide(pawn)
    local addr = pawn:GetAddress()
    local hide = S.hideHands or S.editor or S.freecam -- your own hands would float in front of the flying camera
    if (applied.hidden or false) == hide and applied.hiddenPawn == addr then return end
    if hide or applied.hidden then pawn:SetActorHiddenInGame(hide); live.hideHands(pawn, hide) end
    applied.hidden, applied.hiddenPawn = hide, addr
end

-- Graphics switches use the engine's own settings (some games lock a few of them).
local CVARS = { fpsBoost = { "r.ScreenPercentage 70", "r.ScreenPercentage 100" },
                noBlur = { "r.MotionBlurQuality 0", "r.MotionBlurQuality 4" },
                noFog = { "r.Fog 0", "r.Fog 1" },
                -- visual mods: { on, off } with "off" = the engine default
                retroPixels = { "r.ScreenPercentage 25", "r.ScreenPercentage 100" },
                sharpen = { "r.Tonemapper.Sharpen 2", "r.Tonemapper.Sharpen 0" },
                noBloom = { "r.BloomQuality 0", "r.BloomQuality 5" },
                noShadows = { "r.ShadowQuality 0", "r.ShadowQuality 5" },
                cleanScreen = { "r.Tonemapper.Quality 0", "r.Tonemapper.Quality 5" },
                farView = { "r.ViewDistanceScale 10", "r.ViewDistanceScale 1" },
                noAO = { "r.AmbientOcclusionLevels 0", "r.AmbientOcclusionLevels -1" },
                noFlares = { "r.LensFlareQuality 0", "r.LensFlareQuality 2" },
                brightGamma = { "gamma 3.2", "gamma 2.2" },
                noDOF = { "r.DepthOfFieldQuality 0", "r.DepthOfFieldQuality 2" },
                cinematicDOF = { "r.DepthOfFieldQuality 4", "r.DepthOfFieldQuality 2" },
                potatoTex = { "r.MipMapLODBias 6", "r.MipMapLODBias 0" },
                noAA = { "r.PostProcessAAQuality 0", "r.PostProcessAAQuality 4" },
                noParticles = { "r.EmitterSpawnRateScale 0", "r.EmitterSpawnRateScale 1" },
                noVolFog = { "r.VolumetricFog 0", "r.VolumetricFog 1" },
                fineFog = { "r.VolumetricFog.GridPixelSize 4", "r.VolumetricFog.GridPixelSize 16" },
                ultraShadows = { "r.Shadow.MaxResolution 4096", "r.Shadow.MaxResolution 2048" },
                blockyShadows = { "r.Shadow.MaxResolution 128", "r.Shadow.MaxResolution 2048" },
                noSSR = { "r.SSR.Quality 0", "r.SSR.Quality 3" },
                noLightShafts = { "r.LightShaftQuality 0", "r.LightShaftQuality 1" },
                maxDetail = { "r.StaticMeshLODDistanceScale 0.25", "r.StaticMeshLODDistanceScale 1" },
                lowDetail = { "r.StaticMeshLODDistanceScale 8", "r.StaticMeshLODDistanceScale 1" },
                noFoliage = { "foliage.DensityScale 0", "foliage.DensityScale 1" },
                fpsCap60 = { "t.MaxFPS 60", "t.MaxFPS 0" },
                fpsCap30 = { "t.MaxFPS 30", "t.MaxFPS 0" },
                darkGamma = { "gamma 1.4", "gamma 2.2" },
                statFps = { "stat fps", "stat fps" },     -- stat commands switch on and off with the same line
                statUnit = { "stat unit", "stat unit" },
                statGpu = { "stat gpu", "stat gpu" } }
-- shortcut: fpsBoost and retroPixels share r.ScreenPercentage; turning one off resets it to 100 even if the other is on.
local cvarState = {}
function syncCvars(pc)
    for k, cmds in pairs(CVARS) do
        if (cvarState[k] or false) ~= S[k] then
            cvarState[k] = S[k]
            StaticFindObject("/Script/Engine.Default__KismetSystemLibrary"):ExecuteConsoleCommand(pc, S[k] and cmds[1] or cmds[2], pc)
        end
    end
end


end

---------------------------------------------------------------- spawn
local syncSpawn -- defined in the block below
do
local function detectChapter()
    local ok, name = pcall(function()
        return StaticFindObject("/Script/Engine.Default__KismetSystemLibrary"):GetGameName():ToString()
    end)
    name = ok and tostring(name):lower() or ""
    if name:find("ch5") then return "ch5" end
    if name:find("ch4") then return "ch4" end
    if name:find("chapter3") then return "ch3" end
    if name:find("prototype4") then return "ch2" end
    if name:find("poppy_playtime") then return "ch1" end
end

local spawnRowsAdded = false
function addSpawnRows() -- assigns the local declared near the top
    if spawnRowsAdded then return end
    spawnRowsAdded = true
    live.chapter = detectChapter()
    local list = SPAWNS[live.chapter]
    if live.chapter == "ch1" or live.chapter == "ch2" then -- the later chapters' characters don't exist here
        list = {}
        table.insert(MODULES, { tab = 8, name = "Characters: use the editor", hint = "HOW",
                                run = function() say("Turn on Editor mode, then Project > In this level: everything loaded here") end,
                                info = "Chapter 1 and 2: the editor lists the characters and objects in the level you're in." })
    end
    if not list then -- unknown game: offer everything, missing ones just say so
        list = {}
        for _, ch in ipairs({ "ch5", "ch4", "ch3" }) do for _, e in ipairs(SPAWNS[ch]) do table.insert(list, e) end end
    end
    -- added after the generic setup loop ran, so it needs its own click action
    table.insert(MODULES, { tab = 8, name = "Spawn as statue (safe)", toggle = "spawnSafe",
                            run = function() S.spawnSafe = not S.spawnSafe end })
    table.insert(MODULES, { tab = 8, name = "Wake up statues", hint = "WAKE", run = function() S.wakeStatues = true end })
    spawnList = list
    for _, e in ipairs(list) do
        local glyph, col = spawnIcon(e)
        table.insert(MODULES, { tab = 8, name = e[1], icon = glyph, iconColor = col, hint = "SPAWN", run = function() S.spawnReq = e end,
                                info = "Spawn " .. e[1] .. " in front of you." })
    end
    local secrets = SECRETS[live.chapter]
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Surprise me", hint = "GO", run = function() live.surprise() end,
        info = "Opens a random secret you haven't seen yet. If it's in another level, it asks before taking you there." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Hidden code hint", hint = "HINT", run = function() live.codeHint() end,
        info = "Apex has hidden codes. This gives you a riddle for one you haven't cracked." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Find secrets on this map", hint = "FIND",
        run = function() S.scanMap = true end,
        info = "Looks through the level you're in for tapes, collectibles, notes, trophies, statues and anything hidden or secret. Each find gets a GO button." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Read dev notes on this map", hint = "READ",
        run = function() S.scanNotes = true end,
        info = "Finds the sticky notes and floating text the developers left in the level and shows what they say. Works best in the 'Dev notes' maps. Also saved to dev_notes.txt." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Scan this chapter's files", hint = "SCAN",
        run = function() S.scanSecrets = true end,
        info = "Searches the game's own file list for test maps, jumpscares, tapes and prototypes and adds what it finds here." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "map", name = "Light up dark maps", toggle = "mapLights",
        run = function() S.mapLights = not S.mapLights end,
        info = "Big lights + brighter exposure in every level until you turn it off." })
    table.insert(MODULES, { tab = SECRETS_TAB, sec = "proto", name = "Find more Prototype files", hint = "SCAN",
        run = function() S.scanSecrets = true end,
        info = "Scans this chapter's own files (Chapters 1 and 2 too) and puts anything named Prototype or 1006 here." })
    for _, sc in ipairs(secrets or {}) do if sc[2] ~= "video" and sc[2] ~= "bink" or live.movieFile(sc[3]) then live.addSecretRow(sc) end end
    table.insert(MODULES, { tab = PLAYAS_TAB, name = "Walk animations", toggle = "morphAnims",
        run = function() S.morphAnims = not S.morphAnims end,
        info = "Plays the character's own walk, run and idle clips as you move. Turn off if a character looks wrong." })
    table.insert(MODULES, { tab = PLAYAS_TAB, name = "Be yourself again", hint = "STOP", run = function() S.stopPlayAs = true end,
        info = "Go back to your own body, where the character is standing." })
    for _, e in ipairs(list) do
        local glyph, col = spawnIcon(e)
        table.insert(MODULES, { tab = PLAYAS_TAB, name = e[1], icon = glyph, iconColor = col, hint = "PLAY",
                                run = function() S.playAsReq = e end,
                                info = "Become " .. e[1] .. ": WASD move, mouse look, Space jump, Shift run." })
    end
    table.insert(MODULES, { tab = 8, name = "Delete everything I spawned", hint = "DELETE",
                            run = function() S.clearSpawned = true end })
end

function live.addSecretRow(sc)
    local kind = sc[2]
    local proto = sc[1]:find("Prototype") or sc[1]:find("1006") -- the Prototype himself (not the devs' "prototype" tests)
    table.insert(MODULES, { secret = true, tab = SECRETS_TAB, name = sc[1],
        sec = (kind == "video" or kind == "bink") and "video" or proto and "proto" or kind == "map" and "map" or "item",
        hint = kind == "map" and "LOAD" or kind == "seq" and "PLAY" or (kind == "video" or kind == "bink") and "WATCH" or "GET",
        run = function() live.markFound(sc[1]); S.secretReq = sc end,
        info = sc[4] .. ((kind == "map" or sc[5]) and "  This leaves your level: save first." or "")
                       .. (sc[5] and "  Takes you to its level, then plays it there." or "") })
end

local SPAWN_ADJUST = 2 -- ESpawnActorCollisionHandlingMethod: move it out of walls if needed

function syncSpawn(pc, pawn)
    if S.clearSpawned then
        S.clearSpawned = false
        for _, a in ipairs(spawned) do
            if a:IsValid() then
                pcall(function() if valid(a.Controller) then a.Controller:K2_DestroyActor() end end)
                a:K2_DestroyActor()
            end
        end
        spawned = {}
        say("Deleted everything you spawned")
    end
    if S.wakeStatues then
        S.wakeStatues = false
        local n = 0
        for _, a in pairs(statues) do
            if a:IsValid() then
                a.CustomTimeDilation = 1
                a:SetActorTickEnabled(true)
                pcall(function() if not valid(a.Controller) then a:SpawnDefaultController() end end)
                n = n + 1
            end
        end
        statues = {}
        say(n > 0 and ("Woke up " .. n .. " - run!") or "No statues to wake up")
    end
    local e = S.spawnReq
    if not e then return end
    S.spawnReq = nil
    if S.playAsMode then S.playAsReq = e; return end -- Play as mode: become it instead of spawning it
    local KML = UEHelpers.GetKismetMathLibrary()
    local me = pawn:K2_GetActorLocation()
    -- a spot in front of you, put down on the floor so nothing falls through the map
    local front = KML:Add_VectorVector(me, KML:Multiply_VectorFloat(pawn:GetActorForwardVector(), 700))
    local ground = groundBelow(pc, front)
    local loc = ground and { X = ground.X, Y = ground.Y, Z = ground.Z + 110 } or front
    spawnEntry(pc, e, loc, me)
end

-- Lift a just-spawned actor so its lowest point is on the floor, not inside it (things inside the floor
-- fall through the map). groundZ comes from a trace done before the actor existed.
function live.sitOnGround(a, groundZ)
    if not groundZ then return end
    pcall(function()
        local o, ext = {}, {}
        a:GetActorBounds(true, o, ext, false) -- only the parts that collide
        if type(o.Z) == "number" and type(ext.Z) == "number" and ext.Z > 1 then
            local bottom = o.Z - ext.Z
            if bottom < groundZ + 2 then
                a:K2_SetActorLocation(UEHelpers.GetKismetMathLibrary():Add_VectorVector(a:K2_GetActorLocation(),
                    { X = 0, Y = 0, Z = groundZ + 2 - bottom }), false, {}, true)
            end
        end
    end)
end

-- Spawn one Spawn-list entry at loc, turned to face faceTo (a position). Returns the actor or nil.
-- a frozen copy of a Spawn-list entry for the editor to show while placing: no ticking, no collision
function live.previewSpawn(pc, e, loc)
    if live.crashes(e) then return nil end; local name = e[2]:match("([^/]+)$")
    local cls = findAsset(e[2] .. "." .. name .. "_C")
    if not cls then
        pcall(LoadAsset, e[2] .. "." .. name)
        cls = StaticFindObject(e[2] .. "." .. name .. "_C")
        if not valid(cls) then return nil end
    end
    local KML = UEHelpers.GetKismetMathLibrary()
    return spawn(pc, cls, KML:MakeTransform(loc, NO_ROTATION, ONE), function(x)
        x.CustomTimeDilation = 0
        x:SetActorTickEnabled(false)
        x:SetActorEnableCollision(false)
    end, SPAWN_ALWAYS, CreateInvalidObject())
end


-- Play as: become any character from the Spawn list. Apex spawns it, takes control of it and drives it
-- itself (WASD, mouse, Space, Shift) because monsters don't listen to the keyboard on their own.
-- Your real body waits hidden and comes back where the character stands when you stop.
local function KML_add(a, b) return UEHelpers.GetKismetMathLibrary():Add_VectorVector(a, b) end
local function morphStop(pc, quiet)
    local m = live.morph
    live.morph = nil
    if not m then return end
    if valid(m.body) then
        pcall(function()
            if valid(m.as) then
                m.body:K2_SetActorLocation(KML_add(m.as:K2_GetActorLocation(), { X = 0, Y = 0, Z = 60 }), false, {}, true)
            end
        end)
        m.body:SetActorHiddenInGame(false)
        m.body:SetActorEnableCollision(true)
        -- back to normal; if God mode is on it switches it off again itself (and remembers to undo that)
        pcall(function() m.body.bCanBeDamaged = true end)
        pcall(function() pc:Possess(m.body) end)
    end
    if valid(m.as) then m.as:K2_DestroyActor() end; if valid(m.skin) then m.skin:K2_DestroyActor() end
    S.thirdPerson, S.topDown = m.hadThird, m.hadTop
    if not quiet then say("Back to normal") end
end
-- Walk animations: many monsters only animate when their own (switched-off) logic says so. Find the walk /
-- run / idle clips already loaded for this body and play the one that fits how fast you're moving.
function live.findMoveAnims(a)
    local mesh = a.Mesh
    if not valid(mesh) then return nil end
    pcall(function() mesh:SetComponentTickEnabled(true); mesh.VisibilityBasedAnimTickOption = 0 end)
    local skel
    pcall(function() skel = mesh.SkeletalMesh.Skeleton end)
    if not valid(skel) then pcall(function() skel = mesh.SkinnedAsset.Skeleton end) end
    if not valid(skel) then return nil end
    local sk = skel:GetAddress()
    local WORDS = { walk = { "walk" }, run = { "run", "sprint", "chase" }, idle = { "idle" } }
    local best = {}
    for _, s in ipairs(FindAllOf("AnimSequence") or {}) do
        pcall(function()
            if s.Skeleton:GetAddress() ~= sk then return end
            local n = s:GetFName():ToString():lower()
            for _, bad in ipairs({ "turn", "start", "stop", "attack", "additive", "_to_", "jump", "death" }) do
                if n:find(bad, 1, true) then return end
            end
            for kind, words in pairs(WORDS) do
                for _, w in ipairs(words) do -- the shortest matching name is the plain loop (Walk over Walk_Angry_Left)
                    if n:find(w, 1, true) and (not best[kind] or #n < best[kind].len) then best[kind] = { anim = s, len = #n } end
                end
            end
        end)
    end
    local walk = (best.walk or best.run or {}).anim
    if not walk then return nil end
    return { mesh = mesh, walk = walk, run = (best.run or best.walk).anim, idle = best.idle and best.idle.anim }
end

local function morphStart(pc, pawn, e)
    local body = pawn
    if live.morph then body = live.morph.body; morphStop(pc, true) end -- switching characters keeps your real body
    if not valid(body) then return end
    local KML = UEHelpers.GetKismetMathLibrary()
    local at = KML:Add_VectorVector(KML:Add_VectorVector(body:K2_GetActorLocation(),
        KML:Multiply_VectorFloat(body:GetActorForwardVector(), 250)), { X = 0, Y = 0, Z = 80 })
    local floor = groundBelow(pc, at)
    local a = live.previewSpawn(pc, e[2]:find("BP_CatNap_Chase", 1, true) and { e[1], (e[2]:gsub("BP_CatNap_Chase", "BP_Cutscene_CatNap")) } or e, at) -- the real CatNap kills you from his own script
    if not valid(a) then say("Couldn't load " .. e[1] .. " in this chapter"); return end
    -- wake up its body (the preview starts frozen) but NOT its own logic: monsters like the Prototype kill the
    -- player from their own script. Walking and animation keep working: those parts update themselves.
    a.CustomTimeDilation = 1
    -- (touching is switched off before the collision comes on: CatNap grabs you in between otherwise)
    pcall(function()
        local comps = a:K2_GetComponentsByClass(StaticFindObject("/Script/Engine.PrimitiveComponent"))
        comps:ForEach(function(_, c) -- no touch-to-kill: nothing it touches gets told
            local o = c:get()
            if valid(o) then o:SetGenerateOverlapEvents(false) end
        end)
    end)
    a:SetActorEnableCollision(true); live.sitOnGround(a, floor and floor.Z)
    pcall(function() a.bCanBeDamaged = false end)
    pcall(function() if valid(a.Controller) then a.Controller:K2_DestroyActor() end end)
    -- Chapter 3's monsters close the game when a player takes them over, and an object like a barrel can't be taken
    -- over at all. For those you control an invisible plain body and the character is attached to it.
    local skin
    if live.chapter == "ch3" or not a:IsA(StaticFindObject("/Script/Engine.Pawn")) then
        skin = a
        a:SetActorEnableCollision(false)
        pcall(function() a.CharacterMovement:DisableMovement() end)
        pcall(function() a.CharacterMovement.GravityScale = 0; a.CharacterMovement:SetComponentTickEnabled(false) end) -- or it falls off by itself
        pcall(function() a.RootComponent:SetMobility(2) end)
        pcall(function() a.RootComponent:SetSimulatePhysics(false) end)
        a = spawn(pc, "/Script/Engine.Character", KML:MakeTransform({ X = at.X, Y = at.Y, Z = floor and floor.Z + 92 or at.Z }, NO_ROTATION, ONE), nil, SPAWN_ALWAYS, CreateInvalidObject())
        if not a then skin:K2_DestroyActor(); say("Can't play as " .. e[1]); return end
        pcall(function() skin:K2_AttachToActor(a, NAME_None, 1, 1, 1, false) end) -- 1: stays where it is, then moves along
        pcall(function() a.bCanBeDamaged = false end)
    end
    local ok = pcall(function() pc:Possess(a) end)
    if not ok then a:K2_DestroyActor(); if skin then skin:K2_DestroyActor() end; say("Can't play as " .. e[1]); return end
    body:SetActorHiddenInGame(true)
    body:SetActorEnableCollision(false)
    local hadDamage = nil
    pcall(function()
        if type(body.bCanBeDamaged) == "boolean" then hadDamage = body.bCanBeDamaged end
        body.bCanBeDamaged = false -- your real body can't be hurt meanwhile
    end)
    pcall(function()
        a.CharacterMovement.bOrientRotationToMovement = true -- turns to face where it walks
        a.bUseControllerRotationYaw = false
    end)
    -- camera distance from the character's height (the Prototype needs more room than a toy)
    local dist = 1
    pcall(function()
        local o, ext = {}, {}
        (skin or a):GetActorBounds(false, o, ext, false)
        if type(ext.Z) == "number" then dist = math.max(1, math.min(5, ext.Z / 90)) end
    end)
    live.morph = { body = body, as = a, skin = skin, name = e[1], pc = pc:GetAddress(), dist = dist, hadDamage = hadDamage,
                   hadThird = S.thirdPerson, hadTop = S.topDown }
    S.thirdPerson, S.topDown = true, false
    live.morph.anims = live.findMoveAnims(skin or a)
    flash()
    say("You are " .. e[1] .. "!  WASD move, Space jump, Shift run  -  'Be yourself again' to go back")
end

function live.syncMorph(pc, pawn)
    if S.stopPlayAs then S.stopPlayAs = nil; morphStop(pc) end
    live.morphWait = (live.morphWait or 0) - 1 -- half a second between bodies: switching faster can crash the game
    if S.playAsReq and live.morphWait <= 0 then
        live.morphWait = 30
        local e = S.playAsReq
        S.playAsReq = nil
        morphStart(pc, pawn, e)
    end
    local m = live.morph
    if not m then return end
    -- the level changed, or the character was destroyed: let it go
    if m.pc ~= pc:GetAddress() then live.morph = nil; return end
    if not valid(m.as) then morphStop(pc); return end
    local now = pc.Pawn
    if not (valid(now) and now:GetAddress() == m.as:GetAddress()) then return end
    if S.freecam or S.editor or S.console then return end
    local KML = UEHelpers.GetKismetMathLibrary()
    local r, p, y = {}, {}, {}
    KML:BreakRotator(pc:GetControlRotation(), r, p, y)
    local flat = { Pitch = 0, Yaw = tonumber(y.Yaw) or 0, Roll = 0 }
    local fwd = (isDown(pc, "W") and 1 or 0) - (isDown(pc, "S") and 1 or 0)
    local side = (isDown(pc, "D") and 1 or 0) - (isDown(pc, "A") and 1 or 0)
    if fwd ~= 0 then m.as:AddMovementInput(KML:GetForwardVector(flat), fwd, false) end
    if side ~= 0 then m.as:AddMovementInput(KML:GetRightVector(flat), side, false) end
    if not S.cursor then -- mouse look (not while the menu has the mouse)
        local dx, dy = {}, {}
        pcall(function()
            pc:GetInputMouseDelta(dx, dy)
            pc:AddYawInput(tonumber(dx.DeltaX) or 0)
            pc:AddPitchInput(-(tonumber(dy.DeltaY) or 0))
        end)
    end
    if not S.fly then
        if isDown(pc, "UP") then m.as:Jump() else m.as:StopJumping() end
    end
    local an = m.anims
    if an and S.morphAnims then
        local v = m.as:GetVelocity()
        local speed = math.sqrt((tonumber(v.X) or 0) ^ 2 + (tonumber(v.Y) or 0) ^ 2)
        local want = speed > 420 and "run" or speed > 20 and "walk" or "idle"
        if want ~= m.animState then
            m.animState = want
            pcall(function()
                if an[want] then an.mesh:PlayAnimation(an[want], true)
                else an.mesh:SetAnimationMode(0) end -- standing still with no idle clip: its own animations again
            end)
        end
    elseif an and m.animState then
        m.animState = nil
        pcall(function() an.mesh:SetAnimationMode(0) end)
    end
end

spawnEntry = function(pc, e, loc, faceTo)
    if live.crashes(e) then return nil end; local name = e[2]:match("([^/]+)$")
    local cls = findAsset(e[2] .. "." .. name .. "_C")
    if not cls then
        pcall(LoadAsset, e[2] .. "." .. name)
        cls = StaticFindObject(e[2] .. "." .. name .. "_C")
        if not valid(cls) then say(e[1] .. " isn't in this chapter"); return nil end
    end
    local KML = UEHelpers.GetKismetMathLibrary()
    local rot = faceTo and KML:FindLookAtRotation(loc, faceTo) or NO_ROTATION
    local xf = KML:MakeTransform(loc, rot, ONE)
    local pawnClass = StaticFindObject("/Script/Engine.Pawn")
    local safe = false
    local floor = groundBelow(pc, loc) -- measured before it exists, so the trace can't hit the thing itself
    -- a statue is a character frozen before it even starts (some, like the Prototype, kill on sight);
    -- it keeps its collision so it stands on the floor. Objects spawn normally.
    local a = spawn(pc, cls, xf, function(x)
        if S.spawnSafe and x:IsA(pawnClass) then
            safe = true
            x.CustomTimeDilation = 0
            x:SetActorTickEnabled(false)
        end
    end, SPAWN_ADJUST, CreateInvalidObject())
    if not a then say("Couldn't spawn " .. e[1] .. " here"); return nil end
    live.sitOnGround(a, floor and floor.Z)
    table.insert(spawned, a)
    flash()
    if safe then
        statues[a:GetAddress()] = a
        say("Spawned " .. e[1] .. " as a statue")
    else
        -- characters that only get a brain when placed in a level: give them one
        pcall(function() if not valid(a.Controller) then a:SpawnDefaultController() end end)
        say("Spawned " .. e[1])
    end
    return a
end

end

A.spawnEntry, A.trace = spawnEntry, trace

---------------------------------------------------------------- main loop (game thread only)
local tick -- defined in this block
do
-- everything shown in the menu: all cheat settings plus the menu's own state
local SIG_KEYS = { "cursor", "menu", "tab", "secretSec", "theme", "cute", "menuX", "menuY", "menuScale", "spawnSafe" }
for k in pairs(DEFAULTS) do table.insert(SIG_KEYS, k) end
table.sort(SIG_KEYS)


-- Speedometer / FPS / position readout (updated 4 times a second).
local statFrames, statT0 = 0, nil
local function updateStats(pc, pawn, move)
    if not (S.speedometer or S.fps or S.position or S.stopwatch or S.trip) or not valid(UI.root) then statT0 = nil; return end
    statFrames = statFrames + 1
    if not statT0 then statT0, statFrames = rtime, 0; return end
    local span = rtime - statT0
    if span < 0.25 then return end
    local lines = {}
    if S.fps then table.insert(lines, string.format("%d FPS", math.floor(statFrames / span + 0.5))) end
    if S.speedometer and move then
        local ok, v = pcall(function() local x = move.Velocity; return math.sqrt(x.X ^ 2 + x.Y ^ 2 + x.Z ^ 2) end)
        if ok and type(v) == "number" then table.insert(lines, string.format("%.1f m/s", v / 100)) end
    end
    if S.position and pawn then
        local ok, l = pcall(function() local r = pawn.RootComponent.RelativeLocation; return { r.X, r.Y, r.Z } end)
        if ok and type(l[1]) == "number" then
            table.insert(lines, string.format("X %.0f  Y %.0f  Z %.0f", l[1] / 100, l[2] / 100, l[3] / 100))
        end
    end
    live.statLines(lines)
    UI.hud:SetText(FText(table.concat(lines, "\n")))
    statT0, statFrames = rtime, 0
end

local edWasOn, conWasOn, screenN = false, false, 0
-- how big the screen is in menu units, and which way the mouse leans the home screen
function live.syncScreen(pc)
    screenN = screenN + 1
    if screenN % 30 == 1 then
        local sc = StaticFindObject("/Script/UMG.Default__WidgetLayoutLibrary"):GetViewportScale(pc)
        live.vs = type(sc) == "number" and sc > 0 and sc or 1
        local a, b = {}, {}
        pc:GetViewportSize(a, b)
        live.vw, live.vh = (tonumber(a.SizeX) or 1920) / live.vs, (tonumber(b.SizeY) or 1080) / live.vs
    end
    if not (S.menu and S.cursor and S.tab == 0) then return end
    local a, b = {}, {}
    pc:GetMousePosition(a, b)
    local x, y = tonumber(a.LocationX), tonumber(b.LocationY)
    if not (x and y) then return end
    x, y = clamp(x / live.vs / live.vw * 2 - 1, -1, 1), clamp(y / live.vs / live.vh * 2 - 1, -1, 1)
    live.leanX, live.leanY = (live.leanX or 0) + (x - (live.leanX or 0)) * 0.08, (live.leanY or 0) + (y - (live.leanY or 0)) * 0.08
end
function tick()
    local pc, pawn, move = getPlayer()
    if not pc then return end -- loading screen: nothing to do
    local ok, busy = pcall(settling, pc)
    if not ok or busy then return end
    try("ui", ensureUI)

    local okT, t = pcall(function() return UEHelpers.GetGameplayStatics():GetRealTimeSeconds(pc) end)
    if okT and type(t) == "number" then rtime, live.rtime = t, t end
    try("screen", live.syncScreen, pc)
    if not live.hello then
        live.hello = true
        if not live.runStart() then say("Apex is ready.   " .. live.keyLabel(live.keyOf("menu")) .. " opens it", 7) end
    end
    try("keys", live.pollKeys, pc)
    -- a popup needs the mouse even when a key opened it; Esc closes it
    if live.popup then
        if not S.cursor then S.cursor, live.popCursor = true, true end
        if live.popup.kind == "ask" and justPressed(pc, "CANCEL") then live.closePopup() end
    elseif live.popCursor then
        live.popCursor, S.cursor = nil, S.menu or S.editor or S.console or false
    end
    try("graphics", syncCvars, pc)
    if S.editor and not edWasOn then S.freecam, S.cineCam = false, false end
    if S.editor then
        if not edWasOn then pcall(function() pc:SetIgnoreMoveInput(true) end) end -- WASD flies the camera, not your body
        if not edWasOn then ED.grab = nil; if S.menu then setMenu(false) end end
        -- hold a mouse button in the scene to move the view; the mouse comes back when you let go
        local g = ED.grab
        if g and not isDown(pc, g == "look" and "RMB" or g == "pan" and "MMB" or "LMB") then g = nil
        elseif not g and not ED.hover and not ED.drag and not live.popup then
            g = isDown(pc, "RMB") and "look" or isDown(pc, "MMB") and "pan" or isDown(pc, "ALT") and isDown(pc, "LMB") and "orbit" or nil
        end
        ED.grab, ED.looking, ED.orbiting = g, g == "look", g == "orbit"
        S.cursor = not g
        edWasOn = true
    elseif edWasOn then
        pcall(function() pc:ResetIgnoreMoveInput() end)
        ED.grab, ED.looking, ED.orbiting = nil, nil, nil
        edWasOn, S.cursor = false, S.menu -- leaving the editor: mouse back to how the menu wants it
    end
    if S.console then S.cursor, conWasOn = true, true elseif conWasOn then conWasOn = false; S.cursor = S.menu or S.editor or live.popup ~= nil end
    try("editor panels", live.pollEditor, pc)
    try("clicks", pollClicks)
    try("console", live.pollConsole, pc, pawn)
    try("drag", pollDrag, pc)

    try("cursor", syncCursor, pc)
    try("time", syncTime, pc, move and pawn or nil)
    try("cutscene freecam", syncCineCam, pc) -- works even when there's no controllable body
    if move then
        try("movement", syncMovement, pc, pawn, move)
        try("size", syncSize, pawn)
        try("spots", syncSpots, pawn)
        if S.blinkNow and not S.freecam then try("blink", doBlink, pc, pawn) end
        try("fov", syncFov, pc, pawn)
        try("fullbright", syncFullbright, pc, pawn)
        try("mapLights", live.syncMapLights, pc, pawn)
        try("lightsOff", live.syncLightsOff)
        try("maxFps", live.syncMaxFps, pc)
        try("editor", live.syncEditor, pc)
        try("spawn", syncSpawn, pc, pawn)
        try("god mode", syncGod, pawn)
        try("monsters", syncMonsters, pawn)
        try("air tricks", syncAirTricks, pc, pawn, move)
        try("view", syncViewCam, pc, pawn)
        try("buttons", syncButtons, pc, pawn, move)
        try("hide", syncHide, pawn)
        try("stamina", syncStamina, pawn)
        try("cheats", syncCheatButtons, pawn)
        try("play as", live.syncMorph, pc, pawn)
        try("freecam", syncFreecam, pc, pawn)
        try("extras", live.syncExtras, pc, pawn, move)
        try("fx", live.syncFx, pc, pawn, move, try)
    end
    S.blinkNow, S.dashNow = nil, nil
    -- only redraw the menu when something changed
    rainbowT = rtime
    local parts_ = {}
    for _, k in ipairs(SIG_KEYS) do parts_[#parts_ + 1] = tostring(S[k]) end
    local sig = table.concat(parts_, ",") .. live.clockNow()
        .. tostring(live.morph and live.morph.name) .. "k" .. live.keysVersion .. "f" .. live.foundCount
    if sig ~= UI.sig or UI.sigRoot ~= UI.root then
        if try("menu", refreshUI) then UI.sig, UI.sigRoot = sig, UI.root end
    end
    try("animate", animate)
    try("animate editor", live.animateEditor)
    try("search", live.pollSearch, pc)
    try("stats", updateStats, pc, pawn, move)
    try("tape", live.syncTape, pc)
end
end

if EngineTickAvailable then
    LoopInGameThreadAfterFrames(1, function() try("tick", tick) end)
else
    LoopInGameThreadWithDelay(10, function() try("tick", tick) end)
end

print("[Apex] loaded\n")
