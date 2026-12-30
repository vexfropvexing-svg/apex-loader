-- Your own keys. Right Shift opens the menu until you pick another key. Nothing else has a key until you give it
-- one: every cheat, setting, config and button can have one. Saved in my_keys.txt as  thing=Key .
return function(A)
local S, live, MODULES = A.S, A.live, A.MODULES
local FILE = A.MOD_DIR .. "my_keys.txt"
local MENU_KEY = "RightShift"

local map = {}   -- thing -> key name
local byId = {}  -- thing -> its row
local down = {}  -- key name -> was it down last frame
local names = {} -- key name -> engine key
live.keysVersion = 0

local KEYS = {}
for c in ("ABCDEFGHIJKLMNOPQRSTUVWXYZ"):gmatch(".") do KEYS[#KEYS + 1] = c end
for _, n in ipairs({ "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Zero",
                     "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
                     "Tab", "CapsLock", "SpaceBar", "LeftAlt", "RightAlt", "LeftControl", "RightControl", "LeftShift", "RightShift",
                     "Insert", "Home", "End", "PageUp", "PageDown", "Up", "Down", "Left", "Right", "Tilde", "Hyphen", "Equals",
                     "LeftBracket", "RightBracket", "Semicolon", "Apostrophe", "Backslash", "Comma", "Period", "Slash",
                     "MiddleMouseButton", "ThumbMouseButton", "ThumbMouseButton2",
                     "NumPadZero", "NumPadOne", "NumPadTwo", "NumPadThree", "NumPadFour", "NumPadFive", "NumPadSix",
                     "NumPadSeven", "NumPadEight", "NumPadNine", "Multiply", "Add", "Subtract", "Decimal", "Divide" }) do KEYS[#KEYS + 1] = n end

local SHORT = { SpaceBar = "Space", LeftAlt = "L Alt", RightAlt = "R Alt", LeftControl = "L Ctrl", RightControl = "R Ctrl",
                LeftShift = "L Shift", RightShift = "R Shift", MiddleMouseButton = "Mouse 3", ThumbMouseButton = "Mouse 4",
                ThumbMouseButton2 = "Mouse 5", CapsLock = "Caps", LeftBracket = "[", RightBracket = "]", Hyphen = "-", Equals = "=",
                Semicolon = ";", Apostrophe = "'", Backslash = "\\", Comma = ",", Period = ".", Slash = "/", Tilde = "`",
                One = "1", Two = "2", Three = "3", Four = "4", Five = "5", Six = "6", Seven = "7", Eight = "8", Nine = "9", Zero = "0" }
function live.keyLabel(k) return SHORT[k] or (k:gsub("^NumPad", "Num ")) end
function live.keyOf(id) return map[id] end
function live.keyCount() local n = 0; for _ in pairs(map) do n = n + 1 end; return n end

local function save()
    live.keysVersion = live.keysVersion + 1
    pcall(function()
        local f = io.open(FILE, "w")
        if not f then return end
        for id, k in pairs(map) do f:write(id, "=", k, "\n") end
        f:close()
    end)
end
function live.loadKeys()
    pcall(function()
        local f = io.open(FILE, "r")
        if not f then return end
        for line in f:lines() do
            local id, k = line:match("^(%w+)=(%w+)")
            if id then map[id] = k end
        end
        f:close()
    end)
    if not map.menu then map.menu = MENU_KEY end
end
function live.forgetRows() byId = {} end -- the Configs page was filled in again
local function moduleOf(id)
    if not byId[id] then for _, m in ipairs(MODULES) do if m.id then byId[m.id] = m end end end
    return byId[id]
end
local function nameOf(id) return id == "menu" and "Open the menu" or (moduleOf(id) or { name = id }).name end

-- the skateboard mod reads its own keys at the same time: say so if you pick one of them
local function otherMod(k)
    local hit
    pcall(function()
        local f = io.open(A.MOD_DIR .. "../PoppySkateboard/Scripts/config.lua", "r")
        if not f then return end
        local keys = f:read("*a"):match("keys%s*=%s*(%b{})") or ""
        f:close()
        for what, key in keys:gmatch('(%w+)%s*=%s*"(%w+)"') do if key == k then hit = what end end
    end)
    return hit
end

local function isDown(pc, n)
    names[n] = names[n] or A.key(n)
    local ok, d = pcall(function() return pc:IsInputKeyDown(names[n]) end)
    return ok and d == true
end
local function snapshot(pc) for _, n in ipairs(KEYS) do down[n] = isDown(pc, n) end end

function live.askKey(id, name)
    local k = map[id]
    live.capture = { id = id }
    live.ask({ kind = "key", title = "Press a key", noText = "Cancel",
               sub = "for  " .. name .. (k and ("\nNow: " .. live.keyLabel(k)) or "") .. "\nEsc cancels",
               yes = id ~= "menu" and k and "Remove key" or id == "menu" and k ~= MENU_KEY and "Back to Right Shift" or nil, danger = id ~= "menu",
               run = function()
                   live.capture = nil
                   if id == "menu" then for other, key in pairs(map) do if key == MENU_KEY then map[other] = nil end end end
                   map[id] = id == "menu" and MENU_KEY or nil -- the menu always has a key, or you couldn't get back in
                   save(); A.say(id == "menu" and "Right Shift opens the menu again" or name .. " has no key now")
               end,
               no = function() live.capture = nil end })
end
function live.clearKeys()
    live.ask({ title = "Remove every key?", sub = "Only the menu key stays, and it's Right Shift again.", yes = "Remove all", danger = true,
               run = function() map = { menu = MENU_KEY }; save(); A.say("All keys removed. Right Shift opens the menu") end })
end

local function finish(k)
    local id = live.capture.id
    if id ~= "menu" and k == map.menu then A.say(live.keyLabel(k) .. " already opens the menu, pick another one"); return end
    live.capture = nil
    live.closePopup()
    local moved
    for other, key in pairs(map) do if key == k and other ~= id then moved = other end end
    if moved then map[moved] = nil end
    map[id] = k
    save()
    local other = otherMod(k)
    A.say(live.keyLabel(k) .. "  is now  " .. nameOf(id) .. (moved and ("   (taken from " .. nameOf(moved) .. ")") or "")
          .. (other and ("   Your skateboard mod uses it too: " .. other) or ""))
end

local tap -- when Shift went down while typing
-- Runs every frame before anything else reads keys.
function live.pollKeys(pc)
    local c = live.capture
    if c then
        if not c.ready then c.ready = true; snapshot(pc); return end
        if isDown(pc, "Escape") then live.capture = nil; live.closePopup(); return end
        for _, n in ipairs(KEYS) do
            local d = isDown(pc, n)
            if d and not down[n] then down[n] = true; finish(n); return end
            down[n] = d
        end
        return
    end
    live.zoomHeld = false
    local typing = live.typing()
    local busy = S.console or live.popup or typing
    local now = {}
    for id, k in pairs(map) do
        local d = isDown(pc, k)
        local m = id ~= "menu" and moduleOf(id) or nil
        -- menu, console and editor keys always work, except while that letter is being typed somewhere
        local letter = typing or S.console
        -- Shift while typing makes a capital letter: only a tap on its own opens or closes the menu
        if id == "menu" and letter and k:find("Shift") then
            if d and not down[k] then tap = live.rtime or 0
            elseif d and tap then for _, n in ipairs(KEYS) do if n ~= k and isDown(pc, n) then tap = nil; break end end
            elseif not d and tap then
                if (live.rtime or 0) - tap < 0.5 then A.setMenu(not S.menu) end
                tap = nil
            end
        end
        if m and m.hold then live.zoomHeld = d and not busy and not S.editor
        elseif d and not down[k] then
            if id == "menu" then if not letter then A.setMenu(not S.menu) end
            elseif m and ((id == "console" or id == "editormode") and not letter or not (busy or S.editor)) then
                m.run()
                if m.toggle then A.say(m.name .. (S[m.toggle] and "  on" or "  off"))
                elseif m.option then A.say(m.name .. ":  " .. tostring(A.OPTIONS[m.option].labels[S[m.option]])) end
            end
        end
        now[k] = d
    end
    for k, d in pairs(now) do down[k] = d end
end
end
