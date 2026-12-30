-- The Extras app, the hidden codes, and more secrets.
-- main.lua loads this while it builds its list of buttons; the engine helpers (A.spawn ...) are filled in later.
return function(A)
local S, live, UI, OPTIONS, DEFAULTS, MODULES, SECRETS, rgba = A.S, A.live, A.UI, A.OPTIONS, A.DEFAULTS, A.MODULES, A.SECRETS, A.rgba
local EXTRAS = 13
local function valid(o) return A.valid(o) end
local function KML() return A.UEHelpers.GetKismetMathLibrary() end
live.fx = {} -- everything Extras put in the world; main.lua empties it on every level change

---------------------------------------------------------------- picture filters
local function v4(r, g, b, w) return { X = r, Y = g, Z = b, W = w or 1 } end
local FILTERS = {
    { "Off" },
    { "Noir", { ColorSaturation = v4(1, 1, 1, 0), ColorContrast = v4(1, 1, 1, 1.3), VignetteIntensity = 0.9, Grain = 0.35 } },
    { "Old film", { ColorSaturation = v4(1, 1, 1, 0.15), ColorGain = v4(1.18, 1, 0.7), VignetteIntensity = 0.8, Grain = 0.6 } },
    { "Dream", { BloomIntensity = 2.4, ColorSaturation = v4(1, 1, 1, 1.15), ColorContrast = v4(1, 1, 1, 0.88), ColorGain = v4(1.08, 1, 1.12) } },
    { "Nightmare", { ColorGain = v4(1.35, 0.55, 0.5), ColorContrast = v4(1, 1, 1, 1.3), VignetteIntensity = 1.1, SceneFringeIntensity = 3 } },
    { "Night vision", { ColorSaturation = v4(1, 1, 1, 0), ColorGain = v4(0.35, 1.7, 0.4), AutoExposureBias = 2.5, VignetteIntensity = 1, Grain = 0.5 } },
    { "Cartoon", { ColorSaturation = v4(1, 1, 1, 1.7), ColorContrast = v4(1, 1, 1, 1.25) } },
    { "Broken TV", { SceneFringeIntensity = 5, ColorSaturation = v4(1, 1, 1, 0.6), VignetteIntensity = 0.7, Grain = 1 } },
    { "Frozen", { ColorGain = v4(0.78, 1, 1.3), ColorSaturation = v4(1, 1, 1, 0.65) } },
    { "Cherry blossom", { ColorGain = v4(1.22, 0.94, 1.06), ColorSaturation = v4(1, 1, 1, 1.1), BloomIntensity = 1.3, VignetteIntensity = 0.25 } },
    { "Cotton candy", { ColorGain = v4(1.14, 0.98, 1.24), ColorSaturation = v4(1, 1, 1, 1.35), ColorContrast = v4(1, 1, 1, 0.92), BloomIntensity = 1.6 } },
}
OPTIONS.filter = { values = {}, labels = {} }
for i, f in ipairs(FILTERS) do OPTIONS.filter.values[i], OPTIONS.filter.labels[i] = i, f[1] end

OPTIONS.weather = { values = { 1, 2, 3, 4 }, labels = { "Off", "Snow", "Cherry petals", "Hearts" } }

for k, v in pairs({ filter = 1, radar = false, danger = false, drone = false, orbit = false, roulette = false,
                    stopwatch = false, trip = false, photo = false, weather = 1, socks = false }) do DEFAULTS[k] = v; S[k] = v end

---------------------------------------------------------------- cute things
local FACES = { ":3", ">w<", "^w^", "uwu", "owo", "(=^.^=)", ">:3", "x3", "^-^", "nya~" }
local NICE = { "You look great in that sweater.", "Good job surviving. Proud of you!", "Huggy would share his blanket with you.", "Your outfit is a ten out of ten.",
               "You are braver than every guard in Safe Haven.", "Poppy says you have pretty eyes.", "Stay hydrated and stretch your paws.", "You make this factory look good.",
               "Certified cutie.", "The Smiling Critters picked you as number nine." }
local BOOPS = { "Boop!", "Boop boop.", "Right on the nose.", "The snoot has been booped.", "Boop accepted." }
local PAT_FILE = A.MOD_DIR .. "headpats.txt"
live.pats = 0
pcall(function() local f = io.open(PAT_FILE, "r"); if f then live.pats = tonumber(f:read("*l")) or 0; f:close() end end)
local function pat(say_)
    live.pats = live.pats + 1
    pcall(function() local f = io.open(PAT_FILE, "w"); if f then f:write(live.pats, "\n"); f:close() end end)
    live.hearts(14)
    A.say(say_ or ("Headpat number " .. live.pats .. "  " .. FACES[live.pats % #FACES + 1]))
end

---------------------------------------------------------------- the rows
local BALL = { "Yes. But don't look behind you.", "Huggy says no.", "Ask again after the Hour of Joy.", "The Prototype already knows.",
               "Definitely. Bring your GrabPack.", "Only if you water Poppy first.", "CatNap needs to sleep on it.", "Doey thinks so!",
               "Outlook: fuzzy.", "It's in the vents.", "Absolutely not. Run.", "Yes, and Limon agrees." }
for _, m in ipairs({
    { name = "Picture filter", option = "filter", info = "Changes how the whole game looks: Noir, Old film, Dream, Nightmare, Night vision, Cartoon, Broken TV, Frozen, Cherry blossom or Cotton candy." },
    { name = "Screen weather", option = "weather", info = "Snow, cherry petals or hearts drift over your screen while you play." },
    { name = "Monster radar", toggle = "radar", info = "A round radar in the corner. Red dots are characters within 60 meters, and up is where you're looking." },
    { name = "Danger sense", toggle = "danger", info = "The edges of the screen glow red when a character gets close. The closer it is, the faster it pulses." },
    { name = "Light drone", toggle = "drone", info = "A small floating light that follows you around and lights up dark rooms." },
    { name = "Orbiting balls", toggle = "orbit", info = "Six colorful balls circle around you. Try it in third person." },
    { name = "Rewind time", hint = "REWIND", run = function() S.rewindNow = true end, info = "Slides you back through the last 5 seconds you walked. Great after a bad jump." },
    { name = "Cheat roulette", toggle = "roulette", info = "Every 20 seconds a random silly cheat turns on and the last one turns off." },
    { name = "Photo mode", toggle = "photo", info = "Time stops, movie bars slide in, and the camera is yours. Turn it off to go back.",
      run = function()
          S.photo = not S.photo
          S.freecam, S.timeStop, S.movieBars, S.hideHands = S.photo, S.photo, S.photo, S.photo
          if S.photo then S.cineCam, S.editor, S.bulletTime = false, false, false; A.setMenu(false); A.say("Photo mode: WASD and mouse move the camera") end
      end },
    { name = "Stopwatch", toggle = "stopwatch", info = "A running clock in the corner. Good for speedruns." },
    { name = "Restart stopwatch", hint = "RESET", run = function() live.watchT = 0 end, info = "Set the stopwatch back to zero." },
    { name = "Distance walked", toggle = "trip", info = "Counts how many meters you've walked." },
    { name = "Headpat", value = function() return tostring(live.pats) end, run = function() pat() end, info = "You get one headpat. It keeps count forever." },
    { name = "Pat the nearest monster", hint = "PAT", run = function() S.patNow = true end, info = "Very brave. Works up to 30 meters away, so you don't have to go there." },
    { name = "Programmer socks", toggle = "socks", info = "Striped, knee high, and they make you 20 percent faster. It's science." },
    { name = "Zoomies", hint = "ZOOM", run = function() live.zoomiesT = (live.rtime or 0) + 6; live.hearts(8); A.say("ZOOMIES!") end, info = "Six seconds of running around like a cat at 3 in the morning." },
    { name = "Compliment me", hint = "PLEASE", run = function() live.hearts(6); A.say(NICE[math.random(#NICE)]) end, info = "Something nice, just for you." },
    { name = "Boop", hint = "BOOP", run = function() live.hearts(3); A.say(BOOPS[math.random(#BOOPS)]) end, info = "Boop." },
    { name = "Make a face", hint = ":3", run = function() A.say(FACES[math.random(#FACES)]) end, info = "A random one." },
    { name = "Ask the toy box", hint = "ASK", run = function() A.say(BALL[math.random(#BALL)]) end, info = "Think of a yes or no question, then click." },
}) do m.tab = EXTRAS; table.insert(MODULES, m) end

---------------------------------------------------------------- found secrets and hidden codes
local FOUND_FILE = A.MOD_DIR .. "found.txt"
live.found, live.foundCount = {}, 0
pcall(function()
    local f = io.open(FOUND_FILE, "r")
    if not f then return end
    for line in f:lines() do if line ~= "" then live.found[line] = true end end
    f:close()
end)
function live.markFound(name)
    if live.found[name] then return false end
    live.found[name], live.foundCount = true, live.foundCount + 1
    pcall(function() local f = io.open(FOUND_FILE, "a"); if f then f:write(name, "\n"); f:close() end end)
    return true
end
-- These close the game the moment they're spawned (found by trying everything in test copies), so Apex refuses.
local CRASHES = {
    "SchoolToy/BP_Teacher",
}
function live.crashes(e)
    for _, c in ipairs(CRASHES) do
        if e[2]:sub(-#c) == c then A.say(e[1] .. " would crash the game, so Apex won't spawn it"); return true end
    end
    return false
end
-- Is this tape on this PC? (Some game versions don't ship every one: those aren't listed.)
function live.movieFile(name)
    local f = io.open("..\\..\\Content\\Movies\\" .. name, "rb")
    if f then f:close() end
    return f ~= nil
end
-- typed into the Search app. { code, what it says, riddle, what it does }
local CODES = {
    { "huggy", "He just wants a hug.", "Blue, tall, and never stops hugging.", function() S.theme, S.growMonsters, S.shrinkMonsters = 3, true, false end },
    { "poppy", "You found the flower.", "The doll in the glass case. The game is named after her.", function() S.theme, S.filter = 4, 4 end },
    { "kissy", "Pink power!", "Huggy's better half.", function() S.theme, S.partyLight = 6, true end },
    { "catnap", "Time for a nap...", "Purple, sleepy, and smells like lavender.", function() S.theme, S.filter, S.bulletTime, S.timeStop = 2, 5, true, false end },
    { "1006", "It knows you're here.", "Four numbers. The Prototype's real name.", function() S.theme, S.filter, S.radar, S.danger = 18, 8, true, true end },
    { "limon", "When life gives you Limon.", "The lemon that shows up in every chapter.", function() S.theme, S.partRain = 5, true end },
    { "playtime", "It's playtime!", "The second word of the company's name.", function() S.theme, S.partyLight, S.lowGrav, S.bouncy = 13, true, true, true end },
    { "grabpack", "Fully upgraded.", "You wear it on your back and it has two hands.", function() S.fastHands, S.longHands, S.handSpeed = true, true, 4 end },
    { "apex", "Hello, creator.", "It's written in the middle of the home screen.", function() S.theme, S.drone, S.orbit = 20, true, true end },
    { "frost", "Let it snow.", "The theme Apex starts with. Cold.", function() S.theme, S.weather = 26, 2 end },
    { "sakura", "The petals are falling.", "Cherry blossom, in Japanese.", function() S.theme, S.weather, S.filter = 27, 3, 10 end },
    { "uwu", "uwu what's this?", "Three letters that look like a very happy face.", function() S.cute, S.weather = true, 4; live.hearts(18) end },
    { "nya", "Nya~  You are a cat now.", "What a cat says in anime.", function() S.cute, S.airJump, S.superJump = true, true, true; live.hearts(12) end },
    { ":3", "You have been :3'd.", "A colon and a number. Looks like a cat.", function() S.cute = true; pat("You have been :3'd.   Headpat number " .. live.pats + 1) end },
    { "femboy", "Socks: equipped. Looking cute.", "Skirt, thigh highs, and better at coding than you.", function() S.theme, S.cute, S.socks, S.weather = 28, true, true, 4; live.hearts(20) end },
    { "blahaj", "A soft shark appears in your heart.", "The famous blue shark from the furniture store.", function() S.theme, S.cute, S.lowGrav = 24, true, true; live.hearts(10) end },
    { "argon", "That was my old name.", "What this menu was called before Apex.", function() S.theme = 1 end },
}
live.CODE_COUNT = #CODES
function live.codesFound()
    local n = 0
    for _, c in ipairs(CODES) do if live.found["code " .. c[1]] then n = n + 1 end end
    return n
end
function live.tryCode(txt) return S.tab == A.SEARCH_TAB and live.tryWord(txt) end
function live.tryWord(txt) -- from Search or the console
    for _, c in ipairs(CODES) do
        if c[1] == txt then
            local new = live.markFound("code " .. c[1])
            c[4]()
            A.flash()
            A.say((new and "Hidden code " .. live.codesFound() .. " of " .. #CODES .. ":  " or "") .. c[2])
            return true
        end
    end
    return false
end
function live.codeHint()
    local left = {}
    for _, c in ipairs(CODES) do if not live.found["code " .. c[1]] then left[#left + 1] = c end end
    if #left == 0 then A.say("You cracked every code!"); return end
    live.ask({ title = "Code hint", sub = left[math.random(#left)][3] .. "\nType the answer in Search or the console.", noText = "Got it" })
end
function live.surprise()
    local new, all = {}, {}
    for _, m in ipairs(MODULES) do
        if m.secret then all[#all + 1] = m; if not live.found[m.name] then new[#new + 1] = m end end
    end
    local list = #new > 0 and new or all
    if #list == 0 then A.say("This chapter has no secrets listed"); return end
    local m = list[math.random(#list)]
    A.say("Surprise:  " .. m.name)
    m.run()
end
local clicks, clickT = 0, -9
function live.coreClick() -- the clock on the home screen likes being clicked
    clicks = (live.clock - clickT < 1) and clicks + 1 or 1
    clickT = live.clock
    if clicks == 7 then
        clicks = 0
        live.homeIn = live.clock -- everything spins in again
        S.theme = S.theme % #OPTIONS.theme.values + 1
        live.markFound("clock")
        A.say("You found the secret button!  New theme: " .. OPTIONS.theme.labels[S.theme])
    end
end
function live.greeting()
    local h = tonumber(os.date("%H")) or 12
    if S.cute then
        local list = { "hiii  :3", "welcome back, cutie", h < 5 and "go to sleep  >:3" or h < 12 and "good morning  ^w^" or h < 18 and "good afternoon  :3" or "good evening  uwu",
                       "headpats are in Extras", "you got this  :3", "nya~" }
        return list[math.floor((live.homeIn or 0) * 10) % #list + 1] -- another one each time you open the menu
    end
    return h < 5 and "You're up late" or h < 12 and "Good morning" or h < 18 and "Good afternoon" or "Good evening"
end
live.TAB_INFO = { "Fly, run, jump, noclip", "Freecam, third person, zoom", "Size, teleports, graphics", "God mode, hands, gravity",
                  "Freeze, shrink, launch them", "Parts, party light, counters", "Build with parts", "Spawn anyone", "Save and load your setups",
                  "Theme, size, your keys", "Become any character", "What the devs left behind", "Filters, snow, radar, headpats" }

---------------------------------------------------------------- Chapter 5's tapes, played in the game on a little TV
-- (they're Bink files: Windows' own video player can't open them, but the game can)
local function closeTape(k)
    live.tape = nil
    pcall(function() k.player:Stop() end)
    pcall(function() k.player:CloseUrl() end)
    pcall(function() k.root:RemoveFromParent() end)
end
function live.playTape(pc, sc)
    if live.tape and UI.root == live.tape.ui then closeTape(live.tape) end
    live.tape = nil
    local cls, tcls = StaticFindObject("/Script/BinkMediaPlayer.BinkMediaPlayer"), StaticFindObject("/Script/BinkMediaPlayer.BinkMediaTexture")
    if not (valid(cls) and valid(tcls) and UI.canvas) then A.say("This chapter can't play that tape"); return end
    local ui, tree = live.ui, UI.tree
    local k = { name = sc[1], ui = UI.root, t0 = live.rtime or 0, player = StaticConstructObject(cls, tree) }
    k.player.BinkDrawStyle = 0 -- into a picture, not straight onto the screen
    pcall(function() k.player.BinkSoundTrack = 1 end)
    if not k.player:OpenUrl("./Movies/" .. sc[3]:gsub("\\", "/")) then A.say("Couldn't open " .. sc[1]); return end
    pcall(function() k.player:SetLooping(false) end)
    local tex = StaticConstructObject(tcls, tree)
    tex:SetMediaPlayer(k.player)
    -- the picture keeps the texture and the player alive: without that the game would clean them up while they play
    local im = A.new("/Script/UMG.Image", tree)
    im:SetBrushResourceObject(tex)
    local col = A.new("/Script/UMG.VerticalBox", tree)
    col:AddChildToVerticalBox(ui.sized(tree, 1120, 630, im))
    local line = A.new("/Script/UMG.HorizontalBox", tree)
    A.fill(line:AddChildToHorizontalBox(ui.text(tree, sc[1], 13, ui.hex("FFFFFF"), 10, "Regular")))
    line:AddChildToHorizontalBox(ui.text(tree, "Backspace closes it", 11, ui.hex("A9B4CE"), 0, "Regular"))
    col:AddChildToVerticalBox(line):SetPadding(A.pad(4, 10, 4, 0))
    k.root = ui.slice(tree, "rr22", ui.hex("05070F", 0.96), A.pad(18, 18, 18, 14))
    k.root:SetContent(col)
    k.root:SetVisibility(3)
    k.root:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    local s = UI.canvas:AddChildToCanvas(k.root); s:SetZOrder(9)
    s:SetAnchors({ Minimum = { X = 0.5, Y = 0.5 }, Maximum = { X = 0.5, Y = 0.5 } }); s:SetAlignment({ X = 0.5, Y = 0.5 }); s:SetAutoSize(true)
    if S.menu then A.setMenu(false) end
    live.tape = k
end
function live.syncTape(pc)
    local k = live.tape
    if not k then return end
    if UI.root ~= k.ui then live.tape = nil; return end -- a level change took it away
    local age = (live.rtime or 0) - k.t0
    local x = live.ui.pop(math.min(1, age / 0.4))
    if x ~= k.x then k.x = x; k.root:SetRenderScale({ X = 0.7 + 0.3 * x, Y = 0.7 + 0.3 * x }); k.root:SetRenderOpacity(math.min(1, age / 0.2)) end
    local over = false
    if age > 2 then pcall(function() over = k.player:IsStopped() == true end) end
    if over or S.menu or A.justPressed(pc, "ESC") then closeTape(k) end
end

---------------------------------------------------------------- every frame
local function xyz(v)
    if type(v.X) == "number" then return v.X, v.Y, v.Z end
    local x, y, z = {}, {}, {}
    KML():BreakVector(v, x, y, z)
    return tonumber(x.X) or 0, tonumber(y.Y) or 0, tonumber(z.Z) or 0
end
local function lookYaw(pc)
    local r, p, y = {}, {}, {}
    KML():BreakRotator(pc:GetControlRotation(), r, p, y)
    return math.rad(tonumber(y.Yaw) or 0)
end
local function destroy(a) if valid(a) then a:K2_DestroyActor() end end

local function syncFilter(pc, pawn)
    local fx = live.fx
    if (fx.filterOn or 1) == S.filter then return end
    destroy(fx.filter)
    fx.filter, fx.filterOn = nil, S.filter
    local set = FILTERS[S.filter][2]
    if not set then return end
    local v = A.spawn(pc, "/Script/Engine.PostProcessVolume", KML():MakeTransform(pawn:K2_GetActorLocation(), A.NO_ROTATION, A.ONE))
    if not v then S.filter = 1; A.say("This game wouldn't make a filter"); return end
    fx.filter = v
    v.bUnbound, v.Priority = true, 900
    for name, value in pairs(set) do
        -- film grain changed its name between engine versions: Chapters 1 and 2 use the old one
        if name == "Grain" then name = (live.chapter == "ch1" or live.chapter == "ch2") and "GrainIntensity" or "FilmGrainIntensity" end
        pcall(function() v.Settings["bOverride_" .. name] = true; v.Settings[name] = value end)
    end
end

-- the characters around you: looked up once a second, positions read every frame
local function nearby(pawn, t)
    local fx = live.fx
    if not fx.list or t > (fx.listT or 0) then fx.list, fx.listT = A.others(pawn), t + 1 end
    return fx.list
end
local function syncRadar(pc, pawn, t)
    if not (S.radar or S.danger) then
        if UI.dangerOn then UI.dangerOn = nil; UI.danger:SetVisibility(1) end
        return
    end
    local x, y, z = xyz(pawn:K2_GetActorLocation())
    local yaw, n, near = lookYaw(pc), 0, nil
    for _, c in ipairs(nearby(pawn, t)) do
        if valid(c) then
            local cx, cy, cz = xyz(c:K2_GetActorLocation())
            local dx, dy = cx - x, cy - y
            local d = math.sqrt(dx * dx + dy * dy + (cz - z) ^ 2)
            if not near or d < near then near = d end
            local dot = UI.radarDots[n + 1]
            if S.radar and dot and d < 6000 then
                n = n + 1
                local fwd = dx * math.cos(yaw) + dy * math.sin(yaw)
                local side = -dx * math.sin(yaw) + dy * math.cos(yaw)
                dot.slot:SetPosition({ X = 90 + side / 6000 * 84, Y = 90 - fwd / 6000 * 84 })
                if not dot.on then dot.on = true; dot.w:SetVisibility(3) end
            end
        end
    end
    if S.radar then
        for i = n + 1, #UI.radarDots do local d = UI.radarDots[i]; if d.on then d.on = false; d.w:SetVisibility(1) end end
        local c = A.theme().accent
        local p = (t % 2) / 2
        UI.radarSweep:SetRenderScale({ X = p, Y = p })
        UI.radarSweep:SetColorAndOpacity(rgba(c.R, c.G, c.B, 0.7 * (1 - p)))
        UI.radarRing:SetColorAndOpacity(rgba(c.R, c.G, c.B, 0.8))
    end
    local a = 0
    if S.danger and near and near < 1800 then
        local k = 1 - near / 1800
        a = k * (0.55 + 0.45 * math.sin(t * (4 + 10 * k)))
    end
    if a > 0.01 then
        if not UI.dangerOn then UI.dangerOn = true; UI.danger:SetVisibility(3) end
        UI.danger:SetColorAndOpacity(rgba(1, 0.01, 0.02, a))
    elseif UI.dangerOn then UI.dangerOn = nil; UI.danger:SetVisibility(1) end
end

local function syncDrone(pc, pawn, t, dt)
    local fx = live.fx
    if not S.drone then
        if fx.drone then destroy(fx.drone.body); destroy(fx.drone.light); fx.drone = nil end
        return
    end
    local x, y, z = xyz(pawn:K2_GetActorLocation())
    local d = fx.drone
    if not d then
        local at = { X = x, Y = y, Z = z + 120 }
        local light = A.spawn(pc, "/Script/Engine.PointLight", KML():MakeTransform(at, A.NO_ROTATION, A.ONE),
                              function(a) a.LightComponent:SetMobility(2) end)
        if not light then S.drone = false; A.say("The drone doesn't work in this game"); return end
        pcall(function()
            local l = light.LightComponent
            l:SetCastShadows(false); l:SetAttenuationRadius(2200); l:SetIntensity(5000)
            l:SetLightColor(rgba(0.75, 0.9, 1), true)
            live.cheapLight(l)
        end)
        local body = A.makePart(pc, at, 0, true, 2, 1, 0.12) -- a small white ball you can walk through
        d = { light = light, body = body, x = x, y = y, z = z + 120 }
        fx.drone = d
    end
    if not valid(d.light) then fx.drone = nil; return end
    local yaw = lookYaw(pc)
    local tx = x + math.cos(yaw) * 110 - math.sin(yaw) * 75
    local ty = y + math.sin(yaw) * 110 + math.cos(yaw) * 75
    local tz = z + 85 + 9 * math.sin(t * 2)
    local k = math.min(1, dt * 4) -- floats after you instead of being glued on
    d.x, d.y, d.z = d.x + (tx - d.x) * k, d.y + (ty - d.y) * k, d.z + (tz - d.z) * k
    local at = { X = d.x, Y = d.y, Z = d.z }
    d.light:K2_SetActorLocation(at, false, {}, true)
    if valid(d.body) then d.body:K2_SetActorLocation({ X = d.x, Y = d.y, Z = d.z + 14 }, false, {}, true) end
end

local function syncOrbit(pc, pawn, t)
    local fx = live.fx
    if not S.orbit then
        if fx.balls then for _, b in ipairs(fx.balls) do destroy(b) end; fx.balls = nil end
        return
    end
    local x, y, z = xyz(pawn:K2_GetActorLocation())
    if not fx.balls then
        fx.balls = {}
        for i = 1, 6 do
            local b = A.makePart(pc, { X = x, Y = y, Z = z }, 0, true, 2, i % 6 + 1, 0.22)
            if b then fx.balls[#fx.balls + 1] = b end
        end
        if #fx.balls == 0 then S.orbit = false; A.say("This game doesn't include the ball shape"); return end
    end
    for i, b in ipairs(fx.balls) do
        if valid(b) then
            local a = t * 1.8 + i * 2 * math.pi / #fx.balls
            b:K2_SetActorLocation({ X = x + math.cos(a) * 150, Y = y + math.sin(a) * 150, Z = z + 25 * math.sin(t * 2.4 + i) }, false, {}, true)
        end
    end
end

local function patMonster(pawn)
    local x, y, z = xyz(pawn:K2_GetActorLocation())
    local best, bestD
    for _, c in ipairs(A.others(pawn)) do
        if valid(c) then
            local cx, cy, cz = xyz(c:K2_GetActorLocation())
            local d = math.sqrt((cx - x) ^ 2 + (cy - y) ^ 2 + (cz - z) ^ 2)
            if d < 3000 and (not bestD or d < bestD) then best, bestD = c, d end
        end
    end
    if not best then A.say("Nobody close enough to pat"); return end
    local nm = best:GetClass():GetFName():ToString():gsub("^BP_", ""):gsub("_C$", ""):gsub("_", " ")
    pat("You pat " .. nm .. ". It likes you now.   Headpat number " .. live.pats + 1)
end

-- remembers where you were ten times a second; rewinding walks back along it
local function syncRewind(pawn, move, t)
    local fx = live.fx
    fx.path = fx.path or {}
    local h = fx.path
    if S.rewindNow then
        S.rewindNow = nil
        if #h < 5 then A.say("Nothing to rewind yet") else fx.rewinding = true; A.flash() end
    end
    if fx.rewinding then
        local p
        for _ = 1, 2 do p = table.remove(h) or p end
        if p then pawn:K2_SetActorLocation(p, false, {}, true); pcall(function() move:StopMovementImmediately() end) end
        if #h == 0 then fx.rewinding = nil; A.say("Rewound") end
        return
    end
    if t < (fx.pathT or 0) then return end
    fx.pathT = t + 0.1
    local x, y, z = xyz(pawn:K2_GetActorLocation())
    h[#h + 1] = { X = x, Y = y, Z = z }
    if #h > 50 then table.remove(h, 1) end
end

local WHEEL = { "superJump", "megaJump", "lowGrav", "bouncy", "drunk", "partyLight", "iceSkate", "snail", "retroPixels", "jetpack",
                "airJump", "thirdPerson", "fastCrouch", "glide", "shrinkMonsters", "growMonsters", "movieBars", "orbit", "zeroGrav" }
local function syncRoulette(t)
    if not S.roulette then
        if live.wheelOn then S[live.wheelOn] = false; live.wheelOn, live.wheelT = nil, nil end
        return
    end
    if live.wheelT and t < live.wheelT and live.wheelT - t < 21 then return end
    if live.wheelOn then S[live.wheelOn] = false; live.wheelOn = nil end
    live.wheelT = t + 20
    local free = {}
    for _, k in ipairs(WHEEL) do if not S[k] then free[#free + 1] = k end end
    local k = free[math.random(math.max(1, #free))]
    if not k then return end
    live.wheelOn, S[k] = k, true
    for _, m in ipairs(MODULES) do if m.toggle == k then A.say("Roulette:  " .. m.name); break end end
end

live.watchT, live.tripM = 0, 0
local lastT
function live.syncFx(pc, pawn, move, try)
    local t = live.rtime or 0
    local dt = math.max(0, math.min(0.1, t - (lastT or t)))
    lastT = t
    if S.stopwatch then live.watchT = live.watchT + dt end
    if S.trip then
        local x, y = xyz(pawn:K2_GetActorLocation())
        local l = live.fx.tripAt
        if l then
            local d = math.sqrt((x - l[1]) ^ 2 + (y - l[2]) ^ 2)
            if d < 300 then live.tripM = live.tripM + d / 100 end -- teleports don't count
        end
        live.fx.tripAt = { x, y }
    else live.fx.tripAt = nil end
    if not S.photo then live.photoWas = nil
    elseif live.photoWas and not S.freecam then S.photo, S.timeStop, S.movieBars, S.hideHands = false, false, false, false -- left the camera another way
    else live.photoWas = true end
    if S.patNow then S.patNow = nil; try("pat", patMonster, pawn) end
    try("filter", syncFilter, pc, pawn)
    try("radar", syncRadar, pc, pawn, t)
    try("drone", syncDrone, pc, pawn, t, dt)
    try("orbit", syncOrbit, pc, pawn, t)
    try("rewind", syncRewind, pawn, move, t)
    try("roulette", syncRoulette, t)
end
function live.statLines(lines)
    if S.stopwatch then
        local s = live.watchT
        lines[#lines + 1] = string.format("%02d:%04.1f", math.floor(s / 60), s % 60)
    end
    if S.trip then lines[#lines + 1] = string.format("%.0f m walked", live.tripM) end
end

---------------------------------------------------------------- more secrets, all from the chapters' own files
local function add(ch, name, kind, path, info) table.insert(SECRETS[ch], { name, kind, path, info }) end
SECRETS.ch1, SECRETS.ch2 = SECRETS.ch1 or {}, SECRETS.ch2 or {}
for _, ch in ipairs({ "ch1", "ch2" }) do
    for i = 1, 10 do add(ch, "Death screen " .. i, "video", "Death " .. i .. ".mp4", "One of the ten messages you get when you're caught.") end
    add(ch, "GrabPack hands effect test", "video", "playtime_grabhands_demo_fx_5.mp4", "A demo of the GrabPack effects.")
    add(ch, "Poppy intro (final)", "video", "poppy_intro_final.mp4", "The final cut of the Poppy intro.")
    add(ch, "TV static", "video", "Static.mp4", "The static that plays on empty screens.")
    add(ch, "Title screen video", "video", "Title_Screen.mp4", "The background of the title screen.")
    add(ch, "Credits (the loud version)", "video", "Poppy Playtime Chapter 1 - Loud Credits.mp4", "A second, louder mix of the credits.")
end
add("ch1", "Leith Pierre tape", "video", "VHS - Leith Pierre (Entrance).mp4", "The tape by the entrance.")
add("ch1", "Chapter 1 screen","video", "Playtime_Chapter_1_Screen.mp4", "The chapter card.")
add("ch1", "Title background", "video", "Playtime_Title_Screen_Background.mp4", "The title background without the logo.")
add("ch1", "Intro (Portuguese)", "video", "Intro\\Poppy Playtime Intro PTBR.mp4", "The intro in Portuguese.")
add("ch1", "Intro (Spanish)", "video", "Intro\\Poppy Playtime_introesp.mp4", "The intro in Spanish.")
for _, l in ipairs({ { "Spanish", "ESP\\Death_1ESP" }, { "French", "FRE\\Death_1FR" }, { "German", "GER\\Death_1DE" },
                     { "Italian", "ITA\\Death_1ITA" }, { "Portuguese", "POR\\Death_1BR" }, { "Russian", "RUS\\Death_1RU" } }) do
    add("ch1", "Death screen in " .. l[1], "video", "Death_" .. l[2] .. ".mp4", "The first death screen, translated.")
end
add("ch2", "Chapter 2 start screen", "video", "ch2_start_screen.mp4", "Plays before the menu.")
add("ch2", "Chapter 1 screen (in Chapter 2)", "video", "Chapter 1 Screen.mp4", "Chapter 1's card, still in Chapter 2's files.")
add("ch2", "Chapter 2 credits", "video", "Chapter_2_Credits.mp4", "The credits.")
add("ch2", "Musical Memory introduction", "video", "Chapter_2_Simon_Introduction.mp4", "The developers' file name calls this game 'Simon'.")
add("ch2", "Statues introduction", "video", "Chapter_2_Statues_Introduction.mp4", "How Statues is explained.")
add("ch2", "Whack-a-Wuggy introduction", "video", "Chapter_2_Whack_Introduction.mp4", "How Whack-a-Wuggy is explained.")
add("ch2", "Statues tape", "video", "Statues VHS.mp4", "The tape for the Statues game.")
add("ch2", "GrabPack hands effect test 1", "video", "playtime_grabhands_demo_fx_1.mp4", "Another take of the GrabPack effects.")
add("ch2", "GrabPack hands effect test 12", "video", "playtime_grabhands_demo_fx_12.mp4", "Take number 12.")
add("ch2", "Leith Pierre tape (left over)", "video", "VHS - Leith Pierre (Entrance).mp4", "A Chapter 1 tape, still in Chapter 2's files.")

add("ch3", "Main menu background", "video", "Ch3MainMenuBackground.mov", "The Chapter 3 menu video.")
add("ch3", "Intro tape", "video", "Intro VHS.mp4", "The tape from the start.")
add("ch3", "Hour of Joy tape", "video", "VHS_hour_of_joy.mp4", "The Hour of Joy.")
add("ch3", "Hand tutorial tape", "video", "VHS_HandTutorial.mp4", "How the hand works.")
for i = 1, 11 do add("ch3", "Chapter 3 tape " .. i, "video", "VHS_" .. i .. ".mp4", "Tape number " .. i .. " from the chapter's files.") end
local cut = "/Game/Blueprints/GameAssets/CharacterCutouts/BP_Cutout_"
for _, n in ipairs({ "Bear", "Bunny", "Cat", "Chicken", "Elephant", "Huggy", "Pig", "Unicorn" }) do
    add("ch3", "Talking cutout: " .. n, "bp", cut .. n, "One of the cardboard cutouts with a button.")
end
local a3 = "/Game/World/Environment/Assets/"
add("ch3", "Rotating statue", "bp", "/Game/Blueprints/Gameplay/Interaction/BP_RotatingStatue", "A puzzle statue you can turn.")
add("ch3", "Skeleton hands and arms", "bp", "/Game/Blueprints/Player/BP_SkeletonHandsAndArms", "The bones version of the player's arms.")
add("ch3", "Duck boat (Daniel's test)", "bp", "/Game/Developers/Daniel/Playhouse/Duckboat/BP_NewDuckBoat", "From a developer's own folder.")
for _, n in ipairs({ "Bear", "Cat", "Elephant" }) do
    add("ch3", "Old color plush: " .. n, "mesh", "/Game/World/Depricated/Geometry/Characters/ColorPlushes/Static/SM_ColorPlush" .. n,
        "From the developers' 'Depricated' folder (their spelling). Replaced before release.")
end
for _, n in ipairs({ "Chicken", "Dog", "Elephant", "Pig", "Rabbit" }) do
    add("ch3", "Dome statue: " .. n, "mesh", a3 .. "Hero/DomeCenter/Models/SM_DomeStatue_" .. n, "One of the big statues in the dome.")
end
add("ch3", "Huggy station statue", "mesh", a3 .. "Kits/TrainStation/Models/SM_HuggyStatueMain", "The big Huggy from the train station.")
add("ch3", "Pile of golden coins", "mesh", a3 .. "Kits/Playhouse/Models/SM_GoldenCoins", "Treasure from the Playhouse.")
for _, n in ipairs({ { "Baby Long Legs", "Baby_Longlegs" }, { "Boogie Bot", "Boogie_Bot" }, { "Boxy Boo", "boxy_cutout" }, { "Bron", "Bron" },
                     { "Bunzo", "Bunzo_A" }, { "Candy Cat", "Candy_Cat" }, { "Cat-Bee", "Cat_Bee" }, { "CatNap", "catnap_cutout" },
                     { "Huggy", "Huggy" }, { "Mommy Long Legs", "Mommy_A" }, { "PJ Pug-a-Pillar", "PJ" } }) do
    add("ch3", "Flat cutout: " .. n[1], "mesh", a3 .. "Kits/Cutouts/Models/SM_Cutout_Kit_" .. n[2], "A cardboard cutout you can place anywhere.")
end

add("ch4", "Chapter 4 intro", "video", "Ch4 Intro.mp4", "The intro video.")
add("ch4", "Flare hand tape", "video", "FlareHand_VHS.mp4", "The flare hand tutorial tape.")
add("ch4", "Chapter 4 menu background", "video", "PPC4_Main_Menu_Background.mp4", "The menu video.")
local p4, c4, h4 = "/Game/ch4_pro/Characters/", "/Game/ch4_pro/Enviroment/Assets/Hero/", "/Game/ch4_pro/Enviroment/Assets/Kits/"
for _, w in ipairs({ { "Fight with joy", "A_FightWithJoy" }, { "Made us", "A_MadeUs" }, { "Rejoice in him", "A_RejoiceInHim" }, { "Watched us", "A_WatchedUs" },
                     { "Let me out", "B_LetMeOut" }, { "Never in control", "B_NeverInControl" }, { "Not until the hour", "B_NotUntilTheHour" },
                     { "They keep coming back", "B_TheyKeepComingBack" } }) do
    add("ch4", "Prison wall writing: '" .. w[1] .. "'", "mesh", c4 .. "EastCellBlock/Models/SM_prisonBloodText_" .. w[2], "Written on a cell wall by the toys.")
end
add("ch4", "Cave wall writing", "mesh", c4 .. "PrisonUtilityZone/Models/SM_LV5_CaveBloodText_A", "Writing from the cave in level 5.")
for _, n in ipairs({ "1393", "1398" }) do add("ch4", "Toy experiment " .. n, "mesh", p4 .. "ToyExperiments/Meshes/SM_ToyExperiment_" .. n, "One of the numbered experiments.") end
add("ch4", "Toy from the crate", "mesh", p4 .. "DeadCrateToy/Meshes/SM_DeadCrateToy", "The broken toy inside a crate.")
add("ch4", "Broken gas mask", "mesh", p4 .. "GasMask/Meshes/SM_GasMask_Broken", "The gas mask after it breaks.")
add("ch4", "Toy graveyard pile", "mesh", c4 .. "Graveyard/Models/SM_ToyGraveyard_Pile_Left", "A whole hill of old toys.")
add("ch4", "Wilted poppy flower", "mesh", h4 .. "Plants/Models/SM_DeadPoppy_A", "A dead poppy flower.")
add("ch4", "Doctor's poster", "mesh", h4 .. "PostersNotes/Models/SM_Posters_Doctor", "A poster about the Doctor.")
add("ch4", "Doey piece", "mesh", "/Game/ch4_pro/VFX/DoeyBossFight/SawDamage/SM_DoeyBodyDebris01", "A lump of dough from the boss fight.")
add("ch4", "Cardboard cutout (with button)", "bp", "/PoppyPlugin/Blueprints/WorldSystems/Button/BP_CardboardCutout", "A cutout that works.")

add("ch5", "Outimals intro", "video", "FMS_CH5_Outimal_Intro.mp4", "The Outimals commercial.")
add("ch5", "Huggy's dance", "bp", "/Game/ch5_pro/Animation/LevelSequences/06_Conditioning/BP_L6_M2_HuggyDance", "Huggy dancing, from the Conditioning level.")
local p5, e5 = "/Game/ch5_pro/Characters/", "/Game/ch5_pro/Environment/Assets/"
for _, n in ipairs({ "B", "C", "D", "E" }) do add("ch5", "Lily cutout, pose " .. n, "bp", p5 .. "Cutouts/BP_CutOut_Ch5_Lily" .. n, "Another pose of Lily's cutout.") end
for _, n in ipairs({ { "Bindle Boogie", "BindleBoiogie", "BindleBoogieFullOutimal" }, { "Blanky Blankers", "BlankyBlankers", "BlankyBlankerzFullOutimal" },
                     { "Bubby Chumz", "BubbyChumzFish", "BubbyChumzOcto" }, { "Buzzy Brainy", "BuzzyBrainy", "BuzzyBrainyFullOutimal" },
                     { "Dizzy Boo Boo", "DizzyBooBoo", "DizzyBooBooFullOutimal" }, { "Doodle Bones", "DoodleBones", "DoodleBonesFullOutimal" },
                     { "Grumpy Gutz", "GrumpyGutz", "GrumpyGutzFullOutimal" } }) do
    add("ch5", "Outimal: " .. n[1], "mesh", p5 .. "WrongsideOutimalsCollectibles/Meshes/SM_" .. n[2], "An inside-out Outimal collectible.")
    add("ch5", "Outimal turned back: " .. n[1], "mesh", p5 .. "WrongsideOutimalsReversed/Meshes/SM_" .. n[3], "The same Outimal the right way around.")
end
for _, n in ipairs({ { "Baby Long Legs", "BabyLongLegs" }, { "Dolly Grub", "DollyGrub" }, { "Dusky", "Dusky" } }) do
    add("ch5", "Tea party figure: " .. n[1], "mesh", p5 .. "TeaPartyToyFigures/Meshes/SM_" .. n[2] .. "_Figure", "A guest at Lily's tea party.")
end
add("ch5", "Rusher (opened up)", "bp", p5 .. "Outimals/Blueprints/BP_RusherVivisected", "The Rusher from the operating table.")
add("ch5", "Starboard coin receiver", "bp", "/Game/ch5_pro/Data/Achievements/Starboard/BP_ReceiverCoin", "Where the achievement coin goes.")
add("ch5", "Secret achievement balloon", "bp", "/Game/ch5_pro/Data/Achievements/UntilHePops/BP_AchievementBalloon", "From the 'Until he pops' achievement.")
add("ch5", "Ceiling mural", "mesh", e5 .. "Hero/01_LabsChase/CeilingMural/SM_LabChase_CeilingMural_Mural", "The painting high above the labs chase.")
add("ch5", "Outimal tent", "mesh", e5 .. "Hero/03_ToyMorgue_Hero_Assets/BespokeCinematicAssets/SM_OutimalTent_Level03_Hero", "Only used in one scene.")
add("ch5", "Memory Machine", "mesh", e5 .. "Hero/06_Conditioning/MemoryMachineKit/Models/SM_MemoryMachine_A", "The machine from Conditioning.")
add("ch5", "De-plusher", "mesh", e5 .. "Hero/03_ToyMorgue_Hero_Assets/Deplusher/SM_Hero_DePlusher_01", "The machine that takes the plush off.")
add("ch5", "Dollhouse car", "mesh", e5 .. "Gameplay/Dollhouse/Models/SM_DollhouseFurniture_Car", "Lily's toy car.")
add("ch5", "Dollhouse rocking horse", "mesh", e5 .. "Kits/DollhouseFurniture/Models/SM_DollhouseFurniture_RockingHorse", "Lily's rocking horse.")
add("ch5", "Glowby's notes", "mesh", e5 .. "Gameplay/Collectibles/Models/SM_GlowbyNoteGroup_A", "All of Glowby's notes together.")

---------------------------------------------------------------- found for the Apex update
for _, v in ipairs({ { "Leith Pierre tape", "VHS - Leith Pierre (Entrance)" }, { "Rich Avery tape", "VHS - Rich Avery Conversation (Storage)" },
                     { "Scientist tape", "VHS - Scientist (Bridge Area)" }, { "Stella interview tape", "VHS - Stella Interview (Machine Room) v2" } }) do
    add("ch1", v[1] .. " (Spanish)", "video", v[2] .. " ESP.mp4", "The same tape with Spanish voices or subtitles.")
    add("ch1", v[1] .. " (Portuguese)", "video", "VHS_POR\\" .. v[2] .. " POR.mp4", "The same tape in Portuguese.")
end
for _, l in ipairs({ { "Spanish", "ESP\\Death_", "ESP" }, { "French", "FRE\\Death_", "FR" }, { "German", "GER\\Death_", "DE" },
                     { "Italian", "ITA\\Death_", "ITA" }, { "Portuguese", "POR\\Death_", "BR" }, { "Russian", "RUS\\Death_", "RU" } }) do
    for i = 2, 10 do add("ch1", "Death screen " .. i .. " in " .. l[1], "video", "Death_" .. l[2] .. i .. l[3] .. ".mp4", "Death message " .. i .. ", translated.") end
end
add("ch1", "Death screen L (Spanish only)", "video", "Death_ESP\\Death_L_ESP.mp4", "An extra death screen that only exists in Spanish.")
add("ch2", "Chapter 1 credits (in Chapter 2)", "video", "Poppy Playtime Chapter 1 - Credits.mp4", "Chapter 1's credits, left in Chapter 2's files.")
add("ch3", "Studio logo", "video", "Mob_Splashscreen.mp4", "The logo from before the menu.")
add("ch4", "Studio logo", "video", "Mob_Splashscreen_Common.mp4", "The logo from before the menu.")

for _, v in ipairs({ { "The three P's of diorama safety", "Compressed\\VHS_ThreePs_Final", "A Playtime Co. safety tape." },
                     { "Huggy's reanimation", "Compressed\\VHS_HuggyReanimation_Final", "How Huggy came back." }, { "Human maintenance", "Compressed\\VHS_HumanMaintenance_Final", "A long training tape about looking after humans." },
                     { "Master backup", "Compressed\\VHS_MasterBackup_Final", "A very short tape." }, { "Outimals commercial", "Compressed\\PP5_OutimalCommercial_1920x1080", "The commercial at full size." },
                     { "Gracie ASMR: Joy", "PP5_GracieASMR_Joy", "Gracie's relaxation video, Joy." }, { "Gracie ASMR: Slumber", "PP5_GracieASMR_Slumber", "Gracie's relaxation video, Slumber." },
                     { "Gracie ASMR: Soft", "PP5_GracieASMR_Soft_Full", "Gracie's relaxation video, Soft, all of it." }, { "Gracie ASMR: Soft, Kissy part", "PP5_GracieASMR_Soft_Kissy", "Just the part with Kissy." },
                     { "Doctor's monitor, version 1", "LS12_DoctorMonitor_v001", "The first version of the Doctor's screen." }, { "Doctor's monitor, version 4", "LS12_DoctorMonitor_v004", "A later version." },
                     { "Doctor's monitor, version 5", "LS12_DoctorMonitor_v005", "The last version." }, { "Doctor boot-up screen", "UI_DoctorBootup", "What the Doctor's computer shows when it starts." },
                     { "Memory machine: command screen 1", "UI_Memory_cmd_v001", "The memory machine's own screen." }, { "Memory machine: command screen 2", "UI_Memory_cmd_v002", "The second version of it." },
                     { "Memory machine: connecting 1", "UI_Memory_connection_monitor_v001", "The connection screen." }, { "Memory machine: connecting 2", "UI_Memory_connection_monitor_v002", "The second version of it." },
                     { "Title screen video", "UI_TitleScreen", "The background of the title screen." }, { "Main menu, draft from January 29", "MainMenu_60fps_01-29-26", "The date is in the file name." },
                     { "Main menu, draft from February 4", "MainMenu_24fps_02_04_26_v001", "The date is in the file name." }, { "Train wreck", "LS_12_Trainwreck_Part_03_HD_30fps_250k_bitrate", "The train wreck scene as one video." },
                     { "Train wreck, ultrawide", "LS_12_Trainwreck_Part_03_UW_60fps_1000k_bitrate", "The ultrawide cut shows more of the sides." },
                     { "Tea party escape", "LS_10_DollhouseEscape_TeaParty_PreRender", "The whole tea party scene as one video." } }) do
    add("ch5", "Tape: " .. v[1], "bink", v[2] .. ".bk2", v[3])
end
for i = 1, 6 do add("ch5", "Tape: Tea party, take " .. i, "bink", "LS_TeaParty_v00" .. i .. ".bk2", "Version " .. i .. " of the tea party. Compare them!") end
for set, n in ipairs({ 23, 18 }) do
    for i = 1, n do
        local nm = string.format("Compressed\\SW_DIA_Gracie_Memory%02d_Line%02d", set, i)
        add("ch5", "Tape: Gracie's memory " .. set .. ", line " .. i, "bink", nm .. (set == 1 and (i == 3 or i == 12) and "" or "_Compressed") .. ".bk2", "What Gracie says in the memory rooms.")
    end
end

local ga3, dan = "/Game/Blueprints/GameAssets/", "/Game/Developers/Daniel/"
for _, n in ipairs({ "Bear", "Chicken", "Dog", "Elephant", "Pig", "Rabbit", "Unicorn" }) do
    add("ch3", "Dome sign: " .. n, "bp", ga3 .. "CharacterCutouts/BP_DomeSign_" .. n, "The sign outside that critter's part of the dome.")
end
add("ch3", "Unfinished CatNap (final fight test)", "bp", dan .. "FinalEncounter/Blueprints/NappyCat/BP_NappyBase", "A developer's own test version. His file name is 'NappyCat'.")
add("ch3", "Unfinished CatNap (cutscene test)", "bp", dan .. "FinalEncounter/Blueprints/NappyCat/BP_NappyBase_Cutscene", "The cutscene half of that test.")
add("ch3", "CatNap's hatch (test)", "bp", dan .. "FinalEncounter/Blueprints/BP_NappyHatch2", "The hatch from the final fight test.")
add("ch3", "Target dummy", "bp", dan .. "L_PuzzleTesting_BPS/BP_TargetDummy", "From a level called PuzzleTesting.")
add("ch3", "Bentendo 75", "bp", dan .. "PneunomicTubes/InTubeActors/BP_Bentendto75", "A toy games console that travels through the pneumatic tubes.")
add("ch3", "Developer's turret", "bp", "/Game/Developers/Ben/BP_Turret", "A turret! In Poppy Playtime. From Ben's folder.")
add("ch3", "Limon (Tobias's version)", "bp", "/Game/Developers/Tobias/Blueprints/BP_Limon", "The lemon's first home, in a developer's folder.")
add("ch3", "Kit Mate", "mesh", "/Game/Developers/Tobias/Meshes/SM_KitMate", "Sits next to Limon in the same developer's folder.")
add("ch3", "Spinning light test", "bp", "/Game/Blueprints/Tests/LightSpin/BP_LightSpin", "From a folder called Tests.")
add("ch3", "CatNap blockout", "mesh", "/Game/World/Depricated/Geometry/Characters/NappyCat/TempBlockout/SM_NappyCat_Blockout", "A rough CatNap used before the real model existed.")
add("ch3", "Teacher blockout", "mesh", "/Game/World/Depricated/Geometry/Characters/Teacher/TempBlockout/SM_Teacher_Blockout", "A rough Miss Delight from early on.")
add("ch3", "Old Poppy statue", "mesh", "/Game/World/Depricated/Geometry/Characters/Poppy/Static/SM_PoppyStatic", "A Poppy the developers replaced.")
add("ch3", "Blockout GrabPack", "mesh", "/Game/Maps/Blockouts/02_GasProductionZone/_GENERATED/jiazhiliang/SM_GrabPack", "A rough GrabPack from a level blockout.")
add("ch3", "Blockout microscope", "mesh", "/Game/Maps/Blockouts/06_School/_GENERATED/jiazhiliang/SM_Microscope", "A rough microscope from the school blockout.")
add("ch3", "Plush bear statue", "mesh", a3 .. "Gameplay/Statue/Models/SM_BearStatue_Plush", "The bear from the statue puzzle.")
add("ch3", "Vending machine statue", "mesh", a3 .. "Kits/Breakroom/Models/SM_VendingMachineSnack_Statue", "A tiny statue sold as a snack.")
add("ch3", "All eight dome statues", "mesh", a3 .. "Kits/DomePark/Models/SM_Dome8Statues_A", "The whole ring of statues as one model.")
add("ch3", "Counselor's roof statues", "mesh", a3 .. "Hero/CounselorsOffice/Models/SM_StatuePediment_Statues", "The figures above the Counselor's Office.")
add("ch3", "Playhouse trophy room", "mesh", a3 .. "Kits/Playhouse/Models/SM_Playhouse_Collectable_Room", "A whole room for collectibles.")
add("ch3", "Playhouse trophy room B", "mesh", a3 .. "Kits/Playhouse/Models/SM_Playhouse_Collectable_Room_B", "The second version of it.")

local notes = "/Game/ch4_pro/Enviroment/Assets/Gameplay/PosterNotes/Models/SM_"
for _, n in ipairs({ { "Poem", "Poem_A" }, { "Diary page 1", "DiaryNotes01_A" }, { "Diary page 2", "DiaryNotes02_A" }, { "Diary page 3", "DiaryNotes03_A" },
                     { "Diary page 4", "DiaryNotes04_A" }, { "Diary page 5", "DiaryNotes05_A" }, { "Guard's note 1", "Guard_Notes01_A" }, { "Guard's note 2", "Guard_Notes02_A" },
                     { "Guard's note 3", "Guard_Notes03_A" }, { "Guard's note 4", "Guard_Notes04_A" }, { "Note to Jack's parents", "NoteJacksParents" },
                     { "Yarnaby's profile", "ProfileYarnabi" }, { "Pianosaurus's profile", "ProfilePiano" }, { "Propaganda flyer", "PropagandaFlyer_A" },
                     { "Safe Haven note", "SafeHavenNote_A" }, { "Counselor's report", "CounselorsReport" }, { "Recon report 1", "ReconReport01_A" }, { "Recon report 2", "ReconReport02_A" },
                     { "Observations 1", "Observations01_A" }, { "Observations 2", "Observations02_A" }, { "Red smoke operator's note", "RedSmokeOperator_A" },
                     { "Removal letter", "RemovalLetter_A" }, { "Secondary lab: instructions", "SecondaryLabInstructions_A" }, { "Secondary lab: purpose", "SecondaryLabPurpose_A" } }) do
    add("ch4", "Read: " .. n[1], "mesh", notes .. n[2], "One of the notes, as something you can hold up close. Use the freecam to read it.")
end
for _, n in ipairs({ { "Candy Cat", "CandyCat" }, { "Kick Me Paul", "KickMePaul" }, { "Owen the Oven", "OwenOven" }, { "Pet Stone", "PetStone" }, { "PJ Pug-a-Pillar", "PJPugapillar" },
                     { "Barry", "RuinedBarry" }, { "Sir Poops-a-Lot", "SirPoops" }, { "Shoppy and the Donep Cube", "Shoppy_DonepCube19" } }) do
    add("ch4", "Thrown away toy: " .. n[1], "mesh", c4 .. "Graveyard/Models/TrashPilesOptimized/OldToys/SM_" .. n[2] .. "_Optimized", "Buried in the toy graveyard's trash piles.")
end
add("ch4", "Elephant trunk scare", "mesh", "/Game/ch4_pro/VFX/Niagara/GraveyardScare/SM_ElephantTrunk", "What reaches out of the pile in the graveyard.")
add("ch4", "Burning toy pyre", "bp", "/Game/ch4_pro/VFX/ToyGraveyard/ToyPyres/BP_ToyPyre", "The fire from the toy graveyard.")
add("ch4", "Second wilted poppy", "mesh", h4 .. "Plants/Models/SM_DeadPoppy_B", "Another dead poppy flower.")
add("ch4", "Twin guards", "mesh", p4 .. "DeadGuard/Meshes/SM_TwinGuard_Pose01", "Two guards who didn't make it, as one model.")
add("ch4", "Fallen guard", "mesh", p4 .. "DeadGuard/Meshes/SM_DeadGuard_Pose01", "He should have stayed home.")

for _, n in ipairs({ "Circle", "Heart", "Square", "Star", "Triangle" }) do
    add("ch5", "Memory room shape: " .. n, "mesh", e5 .. "Hero/06_Conditioning/MemoryRooms/SM_ShapeToy_" .. n .. "_A", "A shape toy from the memory rooms.")
end
for _, n in ipairs({ { "body 1", "Body_1" }, { "body 2", "Body_2" }, { "head 1", "Head_1" }, { "head 2", "Head_2" }, { "head 3", "Head_3" },
                     { "Huggy hand 1", "HuggyHand_1" }, { "Huggy hand 2", "HuggyHand_2" }, { "Huggy hand 3", "HuggyHand_3" }, { "tail", "Tail_1" }, { "ear", "Ear_1" } }) do
    add("ch5", "Dethreader leftovers: " .. n[1], "mesh", p5 .. "DethreaderToys/Meshes/SM_DethreaderToy_" .. n[2], "What the Dethreader leaves behind.")
end
for i, n in ipairs({ "A", "B", "C", "D", "E", "F" }) do add("ch5", "Glowby's note " .. i, "mesh", e5 .. "Gameplay/Collectibles/Models/SM_GlowbyNote_" .. n, "One of Glowby's notes on its own.") end
for i, n in ipairs({ "A", "B", "C" }) do add("ch5", "Profile note " .. i, "mesh", e5 .. "Gameplay/Collectibles/Models/SM_ProfileNote_" .. n, "A profile you can pick up in the story.") end
for i, n in ipairs({ "A", "B", "C", "D", "E" }) do add("ch5", "Nature mural " .. i, "mesh", e5 .. "Kits/NatureMural/SM_NatureMural_4x4M_" .. n, "A four meter wide wall painting.") end
add("ch5", "ID card", "mesh", e5 .. "Gameplay/Collectibles/Models/SM_IDCard_A", "A collectible.")
add("ch5", "Audio tape", "mesh", e5 .. "Gameplay/Collectibles/Models/SM_AudioTape_A", "A collectible.")
add("ch5", "VHS tape", "mesh", e5 .. "Gameplay/Collectibles/Models/SM_VHSTape_A", "A collectible.")
add("ch5", "Mural door", "mesh", e5 .. "Hero/07_HuggyChase/SM_Level07MuralDoor_A", "The painted door from the Huggy chase.")
add("ch5", "Toy shop sign", "mesh", e5 .. "Kits/FacadeKit/Models/SM_ToySign_A", "From the street of fake houses.")
add("ch5", "Tent toy A", "mesh", e5 .. "Kits/OutimalTentInteriors/Models/SM_Toy_A", "A toy from inside the Outimal tents.")
add("ch5", "Tent toy B", "mesh", e5 .. "Kits/OutimalTentInteriors/Models/SM_Toy_B", "Another one.")
add("ch5", "Party balloon", "bp", "/Game/ch5_pro/VFX/Environment/Balloons/BP_Balloon", "Floats.")
add("ch5", "Frozen Prototype", "bp", "/Game/ch5_pro/VFX/Levels/Level12/PrototypeFrozen/BP_Level12_FreezePrototype", "The freezing effect from level 12.")
add("ch5", "Vent scare", "bp", "/WorldAssetsChapters/PlaceHolder/HorrorVent/ScareSpawns/BP_VentCorpse", "What's waiting in the vent.")
add("ch5", "Limon receiver", "bp", "/WorldAssetsChapters/PlaceHolder/Level_05/BP_ReceiverLimon", "Somewhere to put a Limon.")
add("ch5", "Test chase beast", "bp", "/Game/Developers/codycottrell/Blueprints/BP_ChaseBeast", "A developer's stand-in for a chasing monster.")
add("ch5", "Collapsing floor test", "bp", "/Game/Developers/codycottrell/Blueprints/BP_CollapsingFloor", "Don't stand on it.")
add("ch5", "Talking character test", "bp", "/Game/Developers/codycottrell/Blueprints/BP_ConversationalNPC", "A developer's test for someone you can talk to.")
add("ch5", "Pressure plate test", "bp", "/Game/Developers/codycottrell/Blueprints/BP_PressurePlate", "From the same folder.")
add("ch5", "Museum pedestal", "bp", "/Game/Developers/brandonzeff/Blueprints/BP_ItemGalleryPedestal", "The stand from a developer's item gallery.")

-- something listed twice only shows once
for _, list in pairs(SECRETS) do
    local seen = {}
    for i = #list, 1, -1 do -- same file or same name: keep the first
        for j = 1, i - 1 do if list[j][3] == list[i][3] or list[j][1] == list[i][1] then seen[i] = true; break end end
        if seen[i] then table.remove(list, i) end
    end
end
end
