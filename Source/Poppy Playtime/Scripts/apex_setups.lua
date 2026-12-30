-- Configs: ready-made setups, and your own ones with a name. Yours are kept in setups.txt:
--   start=Name            (optional: loaded when the game starts)
--   [Name]
--   fly=true              (only what isn't normal is written down)
return function(A)
local S, live, UI, DEFAULTS, MODULES, OPTIONS = A.S, A.live, A.UI, A.DEFAULTS, A.MODULES, A.OPTIONS
local TAB = 9
local FILE = A.MOD_DIR .. "setups.txt"
-- cameras aren't part of a setup: loading one shouldn't throw you out of your body
local SKIP = { editor = true, freecam = true, cineCam = true, photo = true, playAsMode = true }
local mine = {}      -- { name, set }
local before         -- what was on before the last setup was loaded
live.startSetup = nil

local READY = {
    { name = "Explorer", icon = "2", set = { fly = true, noclip = true, fullbright = true, god = true, flySpeed = 3, crosshair = true }, info = "Fly through everything, with light and safety: see every corner." },
    { name = "Speedrunner", icon = "1", set = { runSpeed = 4, bhop = true, airJump = true, superJump = true, instantSpeed = true, stopwatch = true }, info = "Fast running, bhop, air jumps, and a stopwatch." },
    { name = "Safe mode", icon = "4", set = { god = true, freeze = true, stamina = true }, info = "Nothing can hurt you." },
    { name = "Ghost", icon = "5", set = { walkNoclip = true, hideHands = true, god = true, slowMonsters = true }, info = "Walk through walls with invisible hands." },
    { name = "Builder", icon = "7", set = { grid = true, fullbright = true, god = true, freeze = true }, info = "Good light and frozen monsters. Then open the editor." },
    { name = "Movie maker", icon = "2", set = { movieBars = true, fov = 2, camSmooth = 3, noBlur = true }, info = "Movie bars, a wide view and a slow, cinematic freecam." },
    { name = "Chaos", icon = "6", set = { bouncy = true, megaJump = true, partyLight = true, drunk = true, lowGrav = true }, info = "Bouncy floors, mega jumps, party lights, drunk camera." },
    { name = "Superhero", icon = "4", set = { fly = true, flySpeed = 4, size = 3, god = true, jetpack = true }, info = "Fly fast, big and unbreakable." },
    { name = "Night watch", icon = "5", set = { drone = true, radar = true, danger = true, stamina = true }, info = "A light drone, the monster radar and danger sense." },
    { name = "Snow day", icon = "3", set = { weather = 2, filter = 9, iceSkate = true }, info = "It's snowing, everything is frosty and the floor is ice." },
    { name = "Cherry blossom walk", icon = "13", set = { weather = 3, filter = 10, glide = true }, info = "Petals in the air. Hold Space to float down with them." },
    { name = "Zoomies", icon = "14", set = { socks = true, runSpeed = 3, airJump = true, weather = 4 }, info = "Programmer socks on, hearts everywhere, very fast. :3" },
}

---------------------------------------------------------------- reading and writing
local function clean(vals) -- only settings that exist, with values that make sense
    local out_ = {}
    for k, v in pairs(vals) do
        local d = DEFAULTS[k]
        if d ~= nil and not SKIP[k] and type(v) == type(d) and (not OPTIONS[k] or OPTIONS[k].values[v] ~= nil) then out_[k] = v end
    end
    return out_
end
local function snapshot()
    local t = {}
    for k, d in pairs(DEFAULTS) do if S[k] ~= d and not SKIP[k] then t[k] = S[k] end end
    return t
end
local function save()
    local ok = pcall(function()
        local f = assert(io.open(FILE, "w"))
        if live.startSetup then f:write("start=", live.startSetup, "\n") end
        for _, m in ipairs(mine) do
            f:write("[", m.name, "]\n")
            for k, v in pairs(m.set) do f:write(k, "=", tostring(v), "\n") end
        end
        f:close()
    end)
    if not ok then A.say("Couldn't save your setups") end
    return ok
end
pcall(function()
    local f = io.open(FILE, "r")
    if not f then return end
    local cur
    for line in f:lines() do
        line = line:gsub("%s+$", "")
        local name = line:match("^%[(.+)%]$")
        local k, v = line:match("^(%w+)=(.*)$")
        if name then cur = { name = name, set = {} }; mine[#mine + 1] = cur
        elseif k == "start" and not cur then live.startSetup = v
        elseif k and cur then
            if v == "true" then cur.set[k] = true elseif v == "false" then cur.set[k] = false else cur.set[k] = tonumber(v) end
        end
    end
    f:close()
    for _, m in ipairs(mine) do m.set = clean(m.set) end
end)

---------------------------------------------------------------- using them
local function isOn(set)
    for k, d in pairs(DEFAULTS) do
        if not SKIP[k] then
            local want = set[k]
            if want == nil then want = d end
            if S[k] ~= want then return false end
        end
    end
    return true
end
local function apply(set)
    before = snapshot()
    for k, d in pairs(DEFAULTS) do if not SKIP[k] then S[k] = d end end
    for k, v in pairs(set) do S[k] = v end
    A.flash()
end
-- "Fly, Noclip, God mode and 3 more"
local function describe(set, room)
    local t = {}
    for _, m in ipairs(MODULES) do
        local k = m.toggle or m.option
        if k and set[k] ~= nil and not t[k] then
            t[k] = true
            local nm = m.name:gsub("%s*%b()", "")
            if m.toggle then if set[k] ~= DEFAULTS[k] then t[#t + 1] = nm end
            else t[#t + 1] = nm .. " " .. tostring(OPTIONS[k].labels[set[k]]):lower() end
        end
    end
    if #t == 0 then return "Everything normal" end
    local n, len = 1, #t[1] -- as many as fit on one line
    while t[n + 1] and len + #t[n + 1] < (room or 24) do n = n + 1; len = len + #t[n] end
    return table.concat(t, ", ", 1, n) .. (#t > n and "  +" .. #t - n or "")
end
function live.allSetups()
    local all = {}
    for _, m in ipairs(mine) do all[#all + 1] = m end
    for _, m in ipairs(READY) do all[#all + 1] = m end
    return all
end
function live.loadSetup(m)
    apply(clean(m.set))
    A.say(m.name .. "  is on")
end

---------------------------------------------------------------- the rows on the Configs page
local function refreshRows()
    for i = #MODULES, 1, -1 do if MODULES[i].mine then table.remove(MODULES, i) end end
    for _, m in ipairs(mine) do
        table.insert(MODULES, { tab = TAB, grp = "mine", mine = true, name = m.name, sub = describe(m.set, 60) .. (live.startSetup == m.name and "   (on at start)" or ""),
            value = function() return isOn(m.set) and "ON" or "LOAD" end, run = function() live.loadSetup(m) end,
            info = "Loads " .. m.name .. ". The + gives it its own key.",
            acts = { { "save", "Overwrite " .. m.name .. " with what's on right now", function()
                           live.ask({ title = "Overwrite " .. m.name .. "?", sub = "It becomes what you have on right now:\n" .. describe(snapshot()), yes = "Overwrite",
                                      run = function() m.set = snapshot(); save(); refreshRows(); A.say(m.name .. " updated") end })
                       end },
                     { "boot", live.startSetup == m.name and "Stop loading it when the game starts" or "Load " .. m.name .. " every time the game starts", function()
                           live.startSetup = live.startSetup ~= m.name and m.name or nil
                           save(); refreshRows(); A.say(live.startSetup and m.name .. " loads by itself from now on" or "Nothing loads by itself now")
                       end },
                     { "trash", "Delete " .. m.name, function()
                           live.ask({ title = "Delete " .. m.name .. "?", sub = "You can't get it back.", yes = "Delete", danger = true, run = function()
                               for i, x in ipairs(mine) do if x == m then table.remove(mine, i); break end end
                               if live.startSetup == m.name then live.startSetup = nil end
                               save(); refreshRows(); A.say(m.name .. " deleted")
                           end })
                       end } } })
    end
    if live.forgetRows then live.giveIds(); live.forgetRows() end
    if live.rebuildPage then live.rebuildPage(TAB); live.rebuildPage(A.SEARCH_TAB) end
end
function live.saveSetup(name)
    name = tostring(name or ""):gsub("[%[%]=|\r\n]", ""):gsub("^%s+", ""):gsub("%s+$", ""):sub(1, 24)
    if name == "" then -- no name typed: "Setup 1", "Setup 2" ...
        local n, taken = 1, {}
        for _, m in ipairs(mine) do taken[m.name] = true end
        while taken["Setup " .. n] do n = n + 1 end
        name = "Setup " .. n
    end
    local function put(m)
        if not m then m = { name = name }; mine[#mine + 1] = m end
        m.set = snapshot()
        if save() then A.say("Saved " .. m.name) end
        refreshRows()
    end
    for _, m in ipairs(mine) do
        if m.name:lower() == name:lower() then
            live.ask({ title = "Overwrite " .. m.name .. "?", sub = "You already have a setup with that name.", yes = "Overwrite", run = function() put(m) end })
            return
        end
    end
    put()
end
table.insert(MODULES, { tab = TAB, grp = "top", name = "Go back to what I had before", value = function() return before and "UNDO" or "-" end,
    run = function()
        if not before then A.say("You haven't loaded a setup yet"); return end
        local old = before
        apply(old); A.say("Back to what you had before")
    end, info = "Undoes the last setup you loaded. Click again to switch back." })
table.insert(MODULES, { tab = TAB, grp = "top", name = "Everything normal", value = function() return next(snapshot()) and "RESET" or "ON" end,
    run = function() apply({}); A.say("Everything is back to normal") end, info = "Switches every cheat off. 'Go back to what I had before' brings them back." })
for _, m in ipairs(READY) do
    table.insert(MODULES, { tab = TAB, grp = "ready", name = m.name, pic = m.icon, sub = describe(clean(m.set)), value = function() return isOn(m.set) and "ON" or "LOAD" end,
        run = function() live.loadSetup(m) end, info = m.info })
end
refreshRows()

-- once, when the first level has loaded
function live.runStart()
    if live.started then return end
    live.started = true
    for _, m in ipairs(mine) do if m.name == live.startSetup then live.loadSetup(m); return true end end
end
end
