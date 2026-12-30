-- Apex's menu: a round home screen with orbs around a clock, and glass pages with switches and pills.
-- Every shape is a white picture from the ui folder that gets tinted here (make_art.ps1 draws them).
-- All movement goes through springs that run on real time, so it's equally smooth at any frame rate.
return function(A)
local S, UI, live, UEHelpers = A.S, A.UI, A.live, A.UEHelpers
local new, color, label, pad, fill, button, valid = A.new, A.color, A.label, A.pad, A.fill, A.button, A.valid
local rgba, clamp, theme = A.rgba, A.clamp, A.theme
local TABS, MODULES, OPTIONS, DEFAULTS = A.TABS, A.MODULES, A.OPTIONS, A.DEFAULTS
local SEARCH, PLAYAS, SECRETS, SPAWN = A.SEARCH_TAB, A.PLAYAS_TAB, A.SECRETS_TAB, 8

local VISIBLE, COLLAPSED, HTI, SELF_HTI = 0, 1, 3, 4
local W, H = 1060, 640            -- the space the menu moves in
local CX, CY = W / 2, H / 2
local ORBIT = 238                 -- how far the orbs sit from the middle
local PANEL_H = 620

-- "#RRGGBB" as seen on screen -> the linear colour the engine wants
local function hex(h, a)
    local function lin(i)
        local v = tonumber(h:sub(i, i + 1), 16) / 255
        return v <= 0.04045 and v / 12.92 or ((v + 0.055) / 1.055) ^ 2.4
    end
    return rgba(lin(1), lin(3), lin(5), a or 1)
end
local WHITE, SOFT, DIM = hex("F4F7FF"), hex("B9C2DA"), hex("7F89A6")
local INK = hex("0A0D18")
-- A look: the picture behind the menu, the colour of its cards, what drifts through it, and one colour per app
-- (same order as TABS, then Search). Frost, Cherry blossom and Cotton candy have their own; other themes share "space".
local LOOKS = {
    space = { art = "", card = "1B2036", hot = "2E3758", off = "3A4260", orb = "151A30", deep = "0C1022", pop = "12172C", pill = "10142A",
        app = { "4DA3FF", "B07CFF", "37E0B8", "FF5470", "FF8A4C", "FF6FC4", "FFC24A", "5BE878", "48D7FF", "C4CEE8", "FF9F6B", "FFE066", "8E9BFF", "8FEBFF" } },
    frost = { art = "_frost", card = "18304E", hot = "2A4E78", off = "3C5A7C", orb = "122844", deep = "0A1A30", pop = "102440", pill = "0E2038",
        fall = "flake", colors = { "FFFFFF", "D8ECFF" }, size = { 9, 20 }, speed = { 16, 42 }, spin = 40,
        app = { "7CC4FF", "A9B8FF", "7FE8E0", "FF9DB0", "FFC29A", "E6B8FF", "FFE0A0", "A0F0C8", "9CE4FF", "E4EEFF", "FFCDB0", "FFF0B0", "B4C0FF", "C4F4FF" } },
    blossom = { art = "_blossom", card = "42203C", hot = "6A3458", off = "6E4866", orb = "381A36", deep = "240F24", pop = "34162F", pill = "2C1228",
        fall = "petal", colors = { "FFC4D8", "FFA6C6", "FFE4EE" }, size = { 9, 17 }, speed = { 20, 46 }, spin = 90,
        app = { "FF8FB8", "FFB3CF", "FFC9A8", "FF6F91", "FFA07A", "FF9AD5", "FFD58A", "C8E6A0", "F5B5FF", "FFE3EC", "FFBFA3", "FFE08A", "E0A8FF", "FFD6E6" } },
    cotton = { art = "_cotton", card = "343052", hot = "564E80", off = "5E5A82", orb = "2C2850", deep = "1C1836", pop = "2A2548", pill = "221E40",
        fall = "heart", colors = { "FFB4DC", "A8DCFF", "FFFFFF" }, size = { 9, 17 }, speed = { -34, -14 }, spin = 14,
        app = { "7ECBFF", "FF9CD8", "9CE8E0", "FF8FB0", "FFB8A0", "FF8FE0", "FFE08F", "B0F0B0", "8FDCFF", "F4F0FF", "FFC0D8", "FFF0A0", "B8A8FF", "C8ECFF" } },
}
local APP, L = {}, nil
local CARD, CARD_HOT, OFF, ORB, DEEP, POP, PILL
live.APP = APP
local function setLook(name)
    L = LOOKS[name] or LOOKS.space
    CARD, CARD_HOT, OFF = hex(L.card, 0.74), hex(L.hot, 0.92), hex(L.off)
    ORB, DEEP, POP, PILL = hex(L.orb, 0.95), hex(L.deep, 0.72), hex(L.pop, 0.97), hex(L.pill, 0.92)
    for i, c in ipairs(L.app) do APP[i] = hex(c) end
    live.look = { pop = POP }
end
setLook("space")
local function fade(c, a) return rgba(c.R, c.G, c.B, a) end
local function mix(a, b, t) return rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t) end

live.clock = 0 -- seconds the menu has been running (the game's own clock starts over in every level)
local lastReal

---------------------------------------------------------------- building blocks
local function T(name)
    local t = UI.tex[name]
    if t == nil then
        t = false
        pcall(function()
            local x = UI.krl:ImportFileAsTexture2D(UI.gi, UI.dir .. name .. ".png")
            if valid(x) then t = x end
        end)
        if not t and not live.artSaid then live.artSaid = true; print("[Apex] couldn't load picture " .. name .. "\n") end
        UI.tex[name] = t
    end
    return t
end
local function image(tree, name, c)
    local im = new("/Script/UMG.Image", tree)
    local t = T(name)
    if t then im:SetBrushFromTexture(t, false) end
    im:SetColorAndOpacity(t and (c or WHITE) or rgba(0, 0, 0, 0))
    im:SetVisibility(HTI)
    return im
end
-- a rounded box that stretches without squashing its corners. name: rr8..rr22 (filled), ro8..ro22 (outline)
local function asBox(brush, r)
    brush.DrawAs = 1
    local k = r / (2 * r + 2)
    brush.Margin.Left, brush.Margin.Top, brush.Margin.Right, brush.Margin.Bottom = k, k, k, k
end
local function slice(tree, name, c, p)
    local b = new("/Script/UMG.Border", tree)
    local t = T(name)
    if t then
        b:SetBrushFromTexture(t)
        pcall(function() asBox(b.Background, tonumber(name:match("%d+"))) end)
    end
    b:SetBrushColor(c)
    b:SetPadding(p or pad(0, 0, 0, 0))
    return b
end
local function sized(tree, w, h, child)
    local b = new("/Script/UMG.SizeBox", tree)
    if w then b:SetWidthOverride(w) end
    if h then b:SetHeightOverride(h) end
    if child then b:SetContent(child) end
    return b
end
-- put a widget on a canvas, centred on x, y. Unreal draws canvas children with the same order number mixed together,
-- so everything gets its own: later ones are on top
local zNext = 0
local function place(canvas, w, x, y, wd, ht, ax, ay)
    local s = canvas:AddChildToCanvas(w)
    zNext = zNext + 1
    s:SetZOrder(zNext)
    s:SetAlignment({ X = ax or 0.5, Y = ay or 0.5 })
    if wd then s:SetSize({ X = wd, Y = ht }) else s:SetAutoSize(true) end
    s:SetPosition({ X = x, Y = y })
    return s
end
local function over(ov, w, h, v, p) -- alignment: 0 fill, 1 left/top, 2 middle, 3 right/bottom
    local s = ov:AddChildToOverlay(w)
    s:SetHorizontalAlignment(h or 0); s:SetVerticalAlignment(v or 0)
    if p then s:SetPadding(p) end
    return s
end
local function text(tree, str, size, c, spacing, face)
    local t = label(tree, str, size, c)
    pcall(function() t.Font.LetterSpacing = spacing or 0 end)
    if face then pcall(function() t.Font.TypefaceFontName = FName(face) end) end
    return t
end
local function clear(tree, content, run, scope) -- a button you can't see: its content is the button
    local b = button(tree, content, run, scope)
    b:SetBackgroundColor(rgba(0, 0, 0, 0))
    pcall(function() b:GetChildAt(0).Slot:SetPadding(pad(0, 0, 0, 0)) end)
    return b
end
-- rounded look for ordinary buttons (editor, console)
function live.roundButton(b, r)
    r = r or 8
    local t = UI.tex and T("rr" .. r)
    if not t then return end
    pcall(function()
        for _, k in ipairs({ "Normal", "Hovered", "Pressed" }) do
            local br = b.WidgetStyle[k]
            br.ResourceObject = t
            asBox(br, r)
            local v = k == "Normal" and 1 or k == "Hovered" and 1.7 or 0.75
            br.TintColor = { SpecifiedColor = rgba(v, v, v, 1), ColorUseRule = 0 }
        end
    end)
    pcall(function() b.WidgetStyle.NormalPadding, b.WidgetStyle.PressedPadding = pad(0, 0, 0, 0), pad(0, 1, 0, -1) end) -- the engine's own padding squashes icons
end
-- typing box without the grey frame, inside a pill
-- text boxes start at a different size in every engine version (UE5 keeps the font one level deeper)
function live.inputSize(box, size)
    pcall(function() live.fontSize(box.WidgetStyle.Font, size) end)
    pcall(function() live.fontSize(box.WidgetStyle.TextStyle.Font, size) end)
end
local function plainBox(tree, hint, size)
    local box = new("/Script/UMG.EditableTextBox", tree)
    box:SetHintText(FText(hint))
    live.inputSize(box, size or 11)
    pcall(function()
        for _, k in ipairs({ "BackgroundImageNormal", "BackgroundImageHovered", "BackgroundImageFocused", "BackgroundImageReadOnly" }) do
            box.WidgetStyle[k].DrawAs = 0
        end
    end)
    pcall(function() box.WidgetStyle.ForegroundColor = { SpecifiedColor = WHITE, ColorUseRule = 0 } end)
    pcall(function() box.WidgetStyle.FocusedForegroundColor = { SpecifiedColor = WHITE, ColorUseRule = 0 } end)
    pcall(function() box.WidgetStyle.TextStyle.ColorAndOpacity = { SpecifiedColor = WHITE, ColorUseRule = 0 } end)
    pcall(function() box:SetForegroundColor(WHITE) end)
    return box
end
-- a box with square-ish corners (Inspector numbers, search in the editor)
local function field(tree, hint, c, size)
    local box = plainBox(tree, hint, size)
    pcall(function() box.WidgetStyle.Padding = pad(0, 0, 0, 0) end)
    local wrap = slice(tree, "rr4", c, pad(6, 0, 4, 0))
    wrap:SetVerticalAlignment(2)
    wrap:SetContent(box)
    return wrap, box
end
local function smoothScroll(s)
    pcall(function() s:SetScrollbarThickness({ X = 4, Y = 4 }) end)
    pcall(function() s:SetAnimateWheelScrolling(true) end)
    pcall(function() s.bAnimateWheelScrolling = true end)
    pcall(function()
        for k, a in pairs({ NormalThumbImage = 0.28, HoveredThumbImage = 0.5, DraggedThumbImage = 0.7 }) do
            s.WidgetBarStyle[k].TintColor = { SpecifiedColor = rgba(1, 1, 1, a), ColorUseRule = 0 }
        end
    end)
end
local function searchBox(tree, hint, w, icon)
    local box = plainBox(tree, hint)
    local row = new("/Script/UMG.HorizontalBox", tree)
    row:AddChildToHorizontalBox(sized(tree, 18, 18, image(tree, "is_" .. (icon or "search"), SOFT))):SetVerticalAlignment(2)
    fill(row:AddChildToHorizontalBox(box))
    local pill = slice(tree, "rr16", PILL, pad(14, 2, 10, 2))
    pill:SetContent(row)
    pill:SetVerticalAlignment(2)
    return sized(tree, w, 34, pill), box
end

---------------------------------------------------------------- springs
-- a spring: x follows its target, overshoots a little when soft < 1
local function spring(s, target, k, soft, dt)
    local c = 2 * math.sqrt(k) * soft
    for _ = 1, 3 do
        local h = dt / 3
        s.v = s.v + (k * (target - s.x) - c * s.v) * h
        s.x = s.x + s.v * h
    end
    if math.abs(target - s.x) < 0.0005 and math.abs(s.v) < 0.005 then s.x, s.v = target, 0 end
    return s.x
end
local function sp(x) return { x = x or 0, v = 0 } end
local function out(t) t = clamp(t, 0, 1); return 1 - (1 - t) ^ 3 end
local function pop(t) t = clamp(t, 0, 1) - 1; return 1 + t * t * (2.6 * t + 1.6) end -- goes a bit past, then settles

live.ui = { hex = hex, image = image, slice = slice, sized = sized, over = over, place = place, T = T, text = text, clear = clear, field = field,
            spring = spring, out = out, pop = pop, smoothScroll = smoothScroll, fade = fade, mix = mix }

---------------------------------------------------------------- things that drift: snow, petals, hearts
local function rnd(a, b) return a + math.random() * (b - a) end
-- n sprites on a canvas of w x h. clip(x, y) says how visible one is at that spot.
local function makeFall(canvas, look, n, w, h, tree)
    local f = { w = w, h = h, look = look }
    for i = 1, n do
        local s = rnd(look.size[1], look.size[2])
        local im = image(tree, look.fall, hex(look.colors[i % #look.colors + 1]))
        place(canvas, im, 0, 0, s, s)
        f[i] = { w = im, x = rnd(0, w), y = rnd(0, h), vy = rnd(look.speed[1], look.speed[2]), a = rnd(0, 360), va = rnd(-1, 1) * look.spin, ph = rnd(0, 6.28), sway = rnd(8, 26), o = rnd(0.45, 1) }
    end
    return f
end
local function animFall(f, t, dt, clip)
    for _, s in ipairs(f) do
        s.y, s.a = s.y + s.vy * dt, s.a + s.va * dt
        if s.y > f.h + 20 then s.y, s.x = -20, rnd(0, f.w) elseif s.y < -20 then s.y, s.x = f.h + 20, rnd(0, f.w) end
        local x = s.x + math.sin(t * 0.8 + s.ph) * s.sway
        local o = s.o * clip(x, s.y)
        if o ~= s.lo then s.lo = o; s.w:SetRenderOpacity(o) end
        if o > 0.01 then s.w:SetRenderTranslation({ X = x, Y = s.y }); s.w:SetRenderTransformAngle(s.a + math.sin(t + s.ph) * 12) end
    end
end
-- the whole screen: Extras > Screen weather
local WEATHER = { nil, LOOKS.frost, LOOKS.blossom, LOOKS.cotton }
local function everywhere() return 0.85 end
local function animWeather(t, dt)
    local on = WEATHER[S.weather or 1]
    if (UI.weather and UI.weather.look) ~= on then
        if UI.weather then UI.weather.canvas:RemoveFromParent(); UI.weather = nil end
        if not on then return end
        local c = new("/Script/UMG.CanvasPanel", UI.tree)
        c:SetVisibility(HTI)
        local sl = UI.canvas:AddChildToCanvas(c)
        sl:SetAnchors({ Minimum = { X = 0, Y = 0 }, Maximum = { X = 1, Y = 1 } }); sl:SetOffsets(pad(0, 0, 0, 0))
        UI.weather = makeFall(c, on, 46, live.vw or 1920, live.vh or 1080, UI.tree)
        UI.weather.canvas = c
    end
    if UI.weather then UI.weather.w, UI.weather.h = live.vw or 1920, live.vh or 1080; animFall(UI.weather, t, dt, everywhere) end
end
-- a handful of hearts that fly up from the middle of the screen
function live.hearts(n) live.heartsNow = n or 12 end
local function animHearts(dt)
    if live.heartsNow then
        if not UI.hearts then
            local c = new("/Script/UMG.CanvasPanel", UI.tree)
            c:SetVisibility(HTI)
            local sl = UI.canvas:AddChildToCanvas(c); sl:SetZOrder(25)
            sl:SetAnchors({ Minimum = { X = 0.5, Y = 0.5 }, Maximum = { X = 0.5, Y = 0.5 } }); sl:SetOffsets(pad(0, 0, 0, 0))
            UI.hearts = {}
            for i = 1, 20 do
                local im = image(UI.tree, "heart", hex(({ "FF8FC4", "FFB4DC", "A8DCFF", "FFFFFF" })[i % 4 + 1]))
                local s = rnd(16, 34)
                place(c, im, 0, 0, s, s); im:SetRenderOpacity(0)
                UI.hearts[i] = { w = im, life = 0 }
            end
        end
        for i = 1, math.min(live.heartsNow, #UI.hearts) do
            local h = UI.hearts[i]
            h.x, h.y, h.vx, h.vy, h.life, h.a = rnd(-60, 60), rnd(20, 90), rnd(-260, 260), rnd(-520, -240), rnd(1, 1.7), rnd(-25, 25)
        end
        live.heartsNow = nil
    end
    for _, h in ipairs(UI.hearts or {}) do
        if h.life > 0 then
            h.life = h.life - dt
            h.vx, h.vy = h.vx * math.exp(-1.6 * dt), h.vy + 260 * dt
            h.x, h.y = h.x + h.vx * dt, h.y + h.vy * dt
            h.w:SetRenderTranslation({ X = h.x, Y = h.y }); h.w:SetRenderTransformAngle(h.a)
            h.w:SetRenderOpacity(clamp(h.life * 1.6, 0, 1))
        end
    end
end

---------------------------------------------------------------- messages and popups
local toast = { text = "", t = -99, secs = 3.4 }
local CUTE = { "  :3", "  ~", "  uwu", "  >w<", "  ^w^", "  nya~", "", "" }
function live.say(msg, secs)
    msg = tostring(msg)
    if S.cute and not msg:find(":3", 1, true) and not msg:lower():find("couldn't") and #msg < 60 then msg = msg .. CUTE[math.random(#CUTE)] end
    toast.text, toast.t, toast.secs, toast.dirty = msg, live.clock, secs or 3.4, true
end
-- the keys for the camera you're flying: bottom of the screen for a few seconds
function live.camHint(msg) live.camText, live.camT, live.camNew = msg, live.clock, true end

-- live.ask{ title, sub, yes, run }: a popup with two buttons. live.askKey(id, name): a popup that waits for a key.
function live.ask(p)
    p.kind = p.kind or "ask"
    live.popup = p
    live.popDirty = true
end
function live.closePopup() if live.popup then live.lastPopup = live.popup; live.popup = nil end end

---------------------------------------------------------------- pages
local function rowName(m) return m.name end
function live.openPage(i)
    if i == S.tab then return end
    S.tab = i
    live.pageT, live.filter = live.clock, nil
    if i ~= 0 then live.homeIn = nil else live.homeIn = live.clock end
    if UI.search then pcall(function() UI.search:SetText(FText("")) end) end
    if i == SEARCH then live.focusSearch = 2 end
    if valid(UI.scroll) then pcall(function() UI.scroll:ScrollToStart() end) end
    if valid(UI.info) then UI.info:SetText(FText(live.NO_INFO)) end
end
live.NO_INFO = "Hover anything to see what it does.   + gives it your own key."
-- take a page apart so it's built again with its new rows
function live.rebuildPage(t)
    if not (UI.pages and valid(UI.root) and UI.pages[t]) then return end
    pcall(function() UI.pages[t]:RemoveFromParent() end)
    UI.pages[t], UI.pageRows[t] = nil, nil
    UI.queue = {}
    for i = #UI.clicks, 1, -1 do if UI.clicks[i].scope == t then table.remove(UI.clicks, i) end end
    UI.sig = nil
end

local function buildSwitch(tree, r)
    local ov = new("/Script/UMG.Overlay", tree)
    r.track = image(tree, "track", OFF)
    over(ov, r.track)
    r.knob = image(tree, "dot", WHITE)
    over(ov, sized(tree, 18, 18, r.knob), 2, 2)
    return sized(tree, 46, 24, ov)
end

local function buildRow(tree, m, t)
    local r = { module = m, tab = t, h = sp(), k = sp(m.toggle and S[m.toggle] and 1 or 0), flash = 0 }
    r.card = slice(tree, "rr16", CARD, pad(16, 0, 12, 0))
    r.card:SetVerticalAlignment(2)
    local line = new("/Script/UMG.HorizontalBox", tree)
    r.card:SetContent(line)
    if m.icon then
        local ov = new("/Script/UMG.Overlay", tree)
        over(ov, image(tree, "dot", m.iconColor))
        over(ov, text(tree, m.icon, 9, WHITE), 2, 2)
        local s = line:AddChildToHorizontalBox(sized(tree, 26, 26, ov))
        s:SetVerticalAlignment(2); s:SetPadding(pad(-4, 0, 10, 0))
    elseif m.pic then
        local ov = new("/Script/UMG.Overlay", tree)
        over(ov, image(tree, "orb", fade(APP[t] or WHITE, 0.16)))
        over(ov, sized(tree, 17, 17, image(tree, "is_" .. m.pic, APP[tonumber(m.pic)] or WHITE)), 2, 2)
        local s = line:AddChildToHorizontalBox(sized(tree, 36, 36, ov))
        s:SetVerticalAlignment(2); s:SetPadding(pad(-4, 0, 12, 0))
    elseif t == SECRETS then -- lit once you've used this secret
        r.seen = image(tree, "dot", OFF)
        local s = line:AddChildToHorizontalBox(sized(tree, 8, 8, r.seen))
        s:SetVerticalAlignment(2); s:SetPadding(pad(0, 0, 10, 0))
    end
    local names = text(tree, m.name, 13, WHITE, 10, "Regular")
    if m.sub then
        local col = new("/Script/UMG.VerticalBox", tree)
        col:AddChildToVerticalBox(names)
        col:AddChildToVerticalBox(text(tree, m.sub, 10, SOFT, 0, "Regular")):SetPadding(pad(0, 3, 0, 0))
        names = col
    end
    local nameBox = sized(tree, nil, nil, names)
    pcall(function() nameBox:SetClipping(1) end)
    fill(line:AddChildToHorizontalBox(nameBox))
    if m.id then -- the round "+": click it, press a key, done
        r.keyCard = slice(tree, "rr12", hex("FFFFFF", 0.07), pad(8, 0, 8, 1))
        r.keyCard:SetHorizontalAlignment(2); r.keyCard:SetVerticalAlignment(2)
        r.keyText = text(tree, "+", 11, SOFT)
        r.keyCard:SetContent(r.keyText)
        local kb = sized(tree, nil, 26, r.keyCard)
        kb:SetMinDesiredWidth(26)
        r.keyBtn = clear(tree, kb, function() live.askKey(m.id, m.name) end, t)
        local s = line:AddChildToHorizontalBox(r.keyBtn)
        s:SetVerticalAlignment(2); s:SetPadding(pad(8, 0, 10, 0))
    end
    local ctl
    if m.toggle then ctl = buildSwitch(tree, r)
    else
        r.pill = slice(tree, "rr12", fade(APP[t] or WHITE, 0.16), pad(12, 0, 12, 1))
        r.pill:SetHorizontalAlignment(2); r.pill:SetVerticalAlignment(2)
        r.value = text(tree, m.hint or "", 11, m.hint and APP[t] or WHITE, m.hint and 60 or 0)
        r.pill:SetContent(r.value)
        ctl = sized(tree, nil, 26, r.pill)
        ctl:SetMinDesiredWidth(58)
    end
    for _, a in ipairs(m.acts or {}) do -- small round buttons of its own (Configs: overwrite, load at start, delete)
        local ov = new("/Script/UMG.Overlay", tree)
        local bg = image(tree, "orb", hex("FFFFFF", 0.07)); over(ov, bg)
        over(ov, sized(tree, 14, 14, image(tree, "is_" .. a[1], WHITE)), 2, 2)
        local b = clear(tree, sized(tree, 28, 28, ov), a[3], t)
        r.acts = r.acts or {}
        r.acts[#r.acts + 1] = { b, bg, a[2] }
        local s = line:AddChildToHorizontalBox(b)
        s:SetVerticalAlignment(2); s:SetPadding(pad(0, 0, 6, 0))
    end
    line:AddChildToHorizontalBox(ctl):SetVerticalAlignment(2)
    r.widget = clear(tree, sized(tree, nil, m.sub and 58 or 44, r.card), function() r.flash = 1; m.run() end, t)
    r.widget:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    return r
end

local function twoCols(tree)
    local pg = new("/Script/UMG.HorizontalBox", tree)
    local cs = { new("/Script/UMG.VerticalBox", tree), new("/Script/UMG.VerticalBox", tree) }
    for c = 1, 2 do
        local sl = pg:AddChildToHorizontalBox(cs[c])
        sl:SetSize({ SizeRule = 1, Value = 1 })
        sl:SetPadding(pad(c == 1 and 2 or 6, 0, c == 1 and 6 or 10, 0))
    end
    return pg, cs
end

-- what a row shows right now; only what changed is redrawn
local function dress(r, accent)
    local m = r.module
    local v = m.option and tostring(OPTIONS[m.option].labels[S[m.option]]) or m.value and tostring(m.value()) or nil
    if v and v ~= r.v then r.v = v; r.value:SetText(FText(v)) end
    if r.keyText then
        local k = live.keyOf(m.id)
        if k ~= r.k0 or S.theme ~= r.k1 then
            r.k0, r.k1 = k, S.theme
            r.keyText:SetText(FText(k and live.keyLabel(k) or "+"))
            color(r.keyText, k and INK or SOFT)
            r.keyCard:SetBrushColor(k and accent or hex("FFFFFF", 0.07))
        end
    end
    if r.seen then
        local f = live.found[m.name] or false
        if f ~= r.f0 then r.f0 = f; r.seen:SetColorAndOpacity(f and APP[SECRETS] or OFF) end
    end
end

local SECTIONS = { { "map", "MAPS" }, { "item", "ITEMS" }, { "video", "VIDEOS" }, { "proto", "PROTOTYPE" }, { "here", "ON THIS MAP" } }

-- Pages are built the first time you open them, so loading into a level stays quick.
local function buildPage(t)
    if UI.pages[t] then return end
    local tree = UI.tree
    local rows = {}
    UI.pageRows[t] = rows
    local wrap = new("/Script/UMG.VerticalBox", tree)
    UI.pages[t] = wrap
    local page, cols = twoCols(tree)
    local secs
    if t == SECRETS then
        secs = {}
        local top = new("/Script/UMG.Overlay", tree) -- how many you've found
        UI.foundBar = slice(tree, "rr8", APP[SECRETS])
        UI.foundBar:SetRenderTransformPivot({ X = 0, Y = 0.5 })
        over(top, slice(tree, "rr8", hex("FFFFFF", 0.08)))
        over(top, UI.foundBar)
        UI.foundText = text(tree, "", 12, SOFT, 20)
        wrap:AddChildToVerticalBox(UI.foundText):SetPadding(pad(4, 0, 0, 5))
        wrap:AddChildToVerticalBox(sized(tree, nil, 6, top)):SetPadding(pad(2, 0, 10, 10))
        local bar = new("/Script/UMG.HorizontalBox", tree)
        wrap:AddChildToVerticalBox(bar):SetPadding(pad(2, 0, 0, 10))
        UI.chips = {}
        for _, d in ipairs(SECTIONS) do
            local pg, cs = twoCols(tree)
            local n = 0
            for _, m in ipairs(MODULES) do if m.tab == SECRETS and (m.sec or "map") == d[1] then n = n + 1 end end
            secs[d[1]] = { page = pg, cols = cs, n = 0 }
            if n > 0 then
                local card = slice(tree, "rr16", CARD, pad(16, 0, 16, 1))
                card:SetVerticalAlignment(2)
                local txt = text(tree, d[2] .. "  " .. n, 11, WHITE, 60)
                card:SetContent(txt)
                local b = clear(tree, sized(tree, nil, 32, card), function() S.secretSec = d[1]; live.pageT = live.clock end, t)
                bar:AddChildToHorizontalBox(b):SetPadding(pad(0, 0, 8, 0))
                table.insert(UI.chips, { key = d[1], card = card, text = txt, page = pg, h = sp() })
            end
        end
    elseif t == PLAYAS then
        local hero = slice(tree, "rr22", CARD, pad(18, 12, 18, 12))
        local row = new("/Script/UMG.HorizontalBox", tree)
        hero:SetContent(row)
        local ov = new("/Script/UMG.Overlay", tree)
        over(ov, image(tree, "glow", fade(APP[PLAYAS], 0.7)))
        over(ov, sized(tree, 32, 32, image(tree, "ic_11", APP[PLAYAS])), 2, 2)
        row:AddChildToHorizontalBox(sized(tree, 58, 58, ov)):SetPadding(pad(0, 0, 14, 0))
        local col = new("/Script/UMG.VerticalBox", tree)
        col:AddChildToVerticalBox(text(tree, "Become anyone", 17, WHITE, 0, "Regular"))
        UI.heroStatus = text(tree, "", 12, SOFT)
        col:AddChildToVerticalBox(UI.heroStatus):SetPadding(pad(0, 4, 0, 0))
        row:AddChildToHorizontalBox(col):SetVerticalAlignment(2)
        wrap:AddChildToVerticalBox(hero):SetPadding(pad(2, 0, 10, 8))
    elseif t == 10 then
        local note = text(tree, "Only this menu has a key. Want more? Click the round + next to anything, then press the key you want.", 12, SOFT)
        wrap:AddChildToVerticalBox(note):SetPadding(pad(4, 0, 0, 10))
        -- every theme as a dot
        UI.swName = text(tree, "", 13, WHITE, 10, "Regular")
        wrap:AddChildToVerticalBox(UI.swName):SetPadding(pad(4, 0, 0, 6))
        local dots = new("/Script/UMG.WrapBox", tree)
        dots:SetInnerSlotPadding({ X = 7, Y = 7 })
        UI.swatches = {}
        for i = #A.THEMES, 1, -1 do -- newest first
            local th = A.THEMES[i]
            local ov = new("/Script/UMG.Overlay", tree)
            local ring = image(tree, "orbring", WHITE); over(ov, ring)
            local dot = image(tree, "orb", th.accent); over(ov, dot, 0, 0, pad(5, 5, 5, 5))
            if th.accent2 or th.rainbow then over(ov, sized(tree, 13, 13, image(tree, "orb", th.accent2 or hex("FF6FC4"))), 3, 3, pad(0, 0, 5, 5)) end
            if th.look then over(ov, sized(tree, 14, 14, image(tree, LOOKS[th.look].fall, WHITE)), 2, 2) end
            local body = sized(tree, 38, 38, ov); body:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
            local b = clear(tree, body, function() S.theme = i; A.saveSettings() end, t)
            dots:AddChildToWrapBox(b)
            UI.swatches[#UI.swatches + 1] = { i = i, btn = b, body = body, ring = ring, h = sp() }
        end
        wrap:AddChildToVerticalBox(dots):SetPadding(pad(2, 0, 10, 12))
    elseif t == 9 then
        local bar = new("/Script/UMG.HorizontalBox", tree)
        local box
        box, UI.setupName = searchBox(tree, "Name what you have on right now, then Save", nil, "save")
        fill(bar:AddChildToHorizontalBox(box))
        local card = slice(tree, "rr16", APP[9], pad(26, 0, 26, 1)); card:SetVerticalAlignment(2)
        card:SetContent(text(tree, "Save", 12, INK, 20))
        local b = clear(tree, sized(tree, nil, 34, card), function()
            local ok, s = pcall(function() return UI.setupName:GetText():ToString() end)
            UI.setupName:SetText(FText(""))
            live.saveSetup(ok and s or "")
        end, t)
        bar:AddChildToHorizontalBox(b):SetPadding(pad(8, 0, 10, 0))
        wrap:AddChildToVerticalBox(bar):SetPadding(pad(2, 0, 0, 10))
        secs = {}
        for _, g in ipairs({ { "top" }, { "mine", "YOUR SETUPS" }, { "ready", "READY-MADE" } }) do
            local pg, cs = twoCols(tree)
            if g[1] == "mine" then pg = new("/Script/UMG.VerticalBox", tree); cs = { pg, pg } end -- one wide row each: name plus four buttons
            secs[g[1]] = { page = pg, cols = cs, n = 0, open = true }
            local any = false
            for _, m in ipairs(MODULES) do if m.tab == 9 and m.grp == g[1] then any = true end end
            if g[2] then wrap:AddChildToVerticalBox(text(tree, g[2] .. (any and "" or "   -   none yet: switch things on, then Save them here"), 11, SOFT, 80)):SetPadding(pad(6, 10, 0, 4)) end
            wrap:AddChildToVerticalBox(pg)
        end
    end
    local n, todo = 0, {}
    for _, m in ipairs(MODULES) do
        -- search: every cheat and setting, but not the long character and secret lists
        if m.tab == t or (t == SEARCH and m.tab ~= SPAWN and m.tab ~= SECRETS and not (m.tab == PLAYAS and m.icon)) then
            todo[#todo + 1] = function()
                local r = buildRow(tree, m, t)
                local sec = secs and secs[m.grp or m.sec or "map"]
                if sec then sec.n = sec.n + 1; r.sec = not sec.open and (m.sec or "map") or nil; r.i = sec.n
                    sec.cols[(sec.n - 1) % 2 + 1]:AddChildToVerticalBox(r.widget):SetPadding(m.grp == "mine" and pad(8, 4, 10, 4) or pad(0, 4, 0, 4))
                else n = n + 1; r.i = n
                    cols[(n - 1) % 2 + 1]:AddChildToVerticalBox(r.widget):SetPadding(pad(0, 4, 0, 4))
                end
                rows[#rows + 1] = r
                dress(r, theme().accent)
            end
        end
    end
    -- the rows you see first now, the rest a few per frame: opening a long page doesn't hang the game
    UI.queue = {}
    for i, f in ipairs(todo) do if i <= 16 then f() else UI.queue[#UI.queue + 1] = f end end
    UI.rowsOf = UI.rowsOf or {}; UI.rowsOf[t] = #todo
    if t == 9 then -- its groups are already in place
    elseif secs then for _, c in ipairs(UI.chips) do wrap:AddChildToVerticalBox(c.page) end
    else wrap:AddChildToVerticalBox(page) end
    UI.pagesBox:AddChildToVerticalBox(wrap)
    live.pageT = live.clock
end

---------------------------------------------------------------- the home screen
local function buildHome(tree, box)
    local home = new("/Script/UMG.CanvasPanel", tree)
    home:SetVisibility(SELF_HTI)
    over(box, home)
    UI.home = home
    UI.homeGlow = image(tree, "glow", WHITE); place(home, UI.homeGlow, CX, CY, 980, 980)
    -- cat ears, behind the disc (cute mode)
    UI.ears = {}
    for i, side in ipairs({ -1, 1 }) do
        local ov = new("/Script/UMG.Overlay", tree)
        over(ov, image(tree, "ear", mix(hex(L.hot), theme().accent, 0.25))); over(ov, image(tree, "earin", hex("FF9CC8")))
        ov:SetVisibility(HTI)
        ov:SetRenderTransformPivot({ X = 0.5, Y = 0.9 })
        ov:SetRenderScale({ X = side == 1 and -1 or 1, Y = 1 })
        place(home, ov, CX + side * 196, CY - 288, 132, 132)
        UI.ears[i] = { w = ov, side = side }
    end
    UI.disc = image(tree, "disc" .. L.art); place(home, UI.disc, CX, CY, 628, 628)
    UI.halo = image(tree, "halo", WHITE); place(home, UI.halo, CX, CY, 786, 786)
    UI.stars = {}
    if L.fall then
        local c = new("/Script/UMG.CanvasPanel", tree); c:SetVisibility(HTI)
        place(home, c, 0, 0, W, H, 0, 0)
        UI.homeFall = makeFall(c, L, 26, W, H, tree)
    end
    for i = 1, L.fall and 0 or 26 do
        local st = image(tree, "glow", i % 4 == 0 and hex("FFC9F0") or hex("CFE4FF"))
        local a, d = math.random() * 6.283, 40 + math.random() * 255
        local s = 4 + math.random() * 7
        place(home, st, CX + math.cos(a) * d, CY + math.sin(a) * d, s, s)
        UI.stars[i] = { w = st, ph = math.random() * 6.28, sp = 0.5 + math.random() * 1.8 }
    end
    UI.orbitRing = image(tree, "orbit", WHITE); place(home, UI.orbitRing, CX, CY, 636, 636)
    UI.ticks = image(tree, "ticks", WHITE); place(home, UI.ticks, CX, CY, 330, 330)
    UI.arcs = image(tree, "arcs", WHITE); place(home, UI.arcs, CX, CY, 294, 294)
    UI.pulse = image(tree, "orbring", WHITE); place(home, UI.pulse, CX, CY, 300, 300)

    -- the middle: clock (drag it to move the menu), name of the orb you're on, search
    local mid = new("/Script/UMG.VerticalBox", tree)
    UI.brand = text(tree, "APEX", 13, WHITE, 620)
    mid:AddChildToVerticalBox(UI.brand):SetHorizontalAlignment(2)
    UI.clockText = text(tree, "", 46, WHITE, 0, "Light")
    mid:AddChildToVerticalBox(UI.clockText):SetHorizontalAlignment(2)
    UI.hoverText = text(tree, "", 13, SOFT, 40, "Regular")
    mid:AddChildToVerticalBox(UI.hoverText):SetHorizontalAlignment(2)
    UI.drag1 = clear(tree, sized(tree, 210, 124, mid), function() live.coreClick() end, 0)
    place(home, UI.drag1, CX, CY - 14)
    local spill = slice(tree, "rr16", PILL, pad(14, 0, 18, 1))
    spill:SetVerticalAlignment(2)
    local srow = new("/Script/UMG.HorizontalBox", tree)
    srow:AddChildToHorizontalBox(sized(tree, 16, 16, image(tree, "is_search", SOFT))):SetVerticalAlignment(2)
    local st = srow:AddChildToHorizontalBox(text(tree, "Search", 12, SOFT))
    st:SetPadding(pad(8, 0, 0, 0)); st:SetVerticalAlignment(2)
    spill:SetContent(srow)
    UI.searchPill = spill
    UI.searchBtn = clear(tree, sized(tree, nil, 34, spill), function() live.openPage(SEARCH) end, 0)
    place(home, UI.searchBtn, CX, CY + 74)
    -- the editor and the console, one click away
    UI.quick = {}
    for i, q in ipairs({ { "7", -84, 7, "Open the editor", function() A.openEditor(true) end }, { "term", 84, 9, "Open the console", function() live.toggleConsole() end } }) do
        local ov = new("/Script/UMG.Overlay", tree)
        local o = { h = sp(), app = q[3], tip = q[4] }
        o.fill = image(tree, "orb", PILL); over(ov, o.fill)
        o.icon = image(tree, "is_" .. q[1], APP[q[3]]); over(ov, sized(tree, 18, 18, o.icon), 2, 2)
        o.body = sized(tree, 38, 38, ov); o.body:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
        o.btn = clear(tree, o.body, q[5], 0)
        place(home, o.btn, CX + q[2], CY + 74)
        UI.quick[i] = o
    end

    UI.orbs = {}
    local n = #TABS
    for i, name in ipairs(TABS) do
        local a = -math.pi / 2 + (i - 1) * 2 * math.pi / n
        local col = new("/Script/UMG.VerticalBox", tree)
        local ov = new("/Script/UMG.Overlay", tree)
        local o = { a = a, h = sp(), i = i }
        o.glow = image(tree, "glow", fade(APP[i], 0))
        o.glow:SetRenderScale({ X = 1.9, Y = 1.9 })
        over(ov, o.glow)
        o.fill = image(tree, "orb", ORB); over(ov, o.fill)
        over(ov, image(tree, "gloss", hex("FFFFFF", 0.55)))
        o.ring = image(tree, "orbring", fade(APP[i], 0.55)); over(ov, o.ring)
        o.icon = image(tree, "ic_" .. i, APP[i]); over(ov, sized(tree, 34, 34, o.icon), 2, 2)
        o.body = sized(tree, 74, 74, ov)
        o.body:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
        col:AddChildToVerticalBox(o.body):SetHorizontalAlignment(2)
        o.text = text(tree, name, 11, L.fall and hex("EEF2FF") or SOFT, 30, "Regular")
        pcall(function() o.text:SetShadowOffset({ X = 0, Y = 1.5 }); o.text:SetShadowColorAndOpacity(fade(DEEP, 0.9)) end) -- readable over trees and blossoms
        local tag = o.text
        if L.fall == "petal" then tag = slice(tree, "rr8", fade(DEEP, 0.72), pad(7, 1, 7, 2)); tag:SetContent(o.text) end -- white on blossoms can't be read
        local ts = col:AddChildToVerticalBox(tag)
        ts:SetHorizontalAlignment(2); ts:SetPadding(pad(0, 5, 0, 0))
        o.btn = clear(tree, sized(tree, 92, 96, col), function() o.h.v = -14; live.burst = { t = live.clock, i = i }; live.openPage(i) end, 0)
        place(home, o.btn, CX + math.cos(a) * ORBIT, CY + math.sin(a) * ORBIT + 6)
        UI.orbs[i] = o
    end
end

---------------------------------------------------------------- the page panel
local function buildPanel(tree, box)
    local ov = new("/Script/UMG.Overlay", tree)
    local holder = sized(tree, W, PANEL_H, ov)
    holder:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    over(box, holder, 2, 2)
    UI.panel = holder
    UI.panelGlow = image(tree, "glow", WHITE)
    UI.panelGlow:SetRenderScale({ X = 1.5, Y = 1.7 })
    over(ov, UI.panelGlow)
    over(ov, image(tree, "panel" .. L.art))
    UI.pstars = {}
    local sky = new("/Script/UMG.CanvasPanel", tree)
    sky:SetVisibility(HTI)
    over(ov, sky)
    if L.fall then UI.panelFall = makeFall(sky, L, 20, W, PANEL_H, tree) end
    for i = 1, L.fall and 0 or 22 do
        local st = image(tree, "glow", hex("CFE4FF"))
        local s = 4 + math.random() * 6
        place(sky, st, 90 + math.random() * (W - 120), 16 + math.random() * (PANEL_H - 32), s, s)
        UI.pstars[i] = { w = st, ph = math.random() * 6.28, sp = 0.5 + math.random() * 1.8 }
    end

    local row = new("/Script/UMG.HorizontalBox", tree)
    over(ov, row, 0, 0, pad(14, 14, 18, 14))
    -- dock: every app, always one click away
    local dockCard = slice(tree, "rr22", DEEP, pad(7, 8, 7, 8))
    dockCard:SetVerticalAlignment(2)
    local dock = new("/Script/UMG.VerticalBox", tree)
    dockCard:SetContent(dock)
    row:AddChildToHorizontalBox(dockCard)
    UI.dock = {}
    for i = 0, #TABS do
        local d = { i = i, h = sp() }
        local o2 = new("/Script/UMG.Overlay", tree)
        d.fill = image(tree, "orb", hex("FFFFFF", 0.05)); over(o2, d.fill)
        d.icon = image(tree, "is_" .. (i == 0 and "home" or i), SOFT); over(o2, sized(tree, 18, 18, d.icon), 2, 2)
        d.body = sized(tree, 34, 34, o2)
        d.body:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
        d.btn = clear(tree, d.body, function() d.h.v = -10; live.openPage(i) end, "page")
        local s = dock:AddChildToVerticalBox(d.btn)
        s:SetHorizontalAlignment(2); s:SetPadding(pad(0, 1.5, 0, 1.5))
        UI.dock[#UI.dock + 1] = d
    end

    local main = new("/Script/UMG.VerticalBox", tree)
    local ms = row:AddChildToHorizontalBox(main)
    ms:SetSize({ SizeRule = 1, Value = 1 }); ms:SetPadding(pad(20, 4, 0, 0))
    -- header
    local head = new("/Script/UMG.HorizontalBox", tree)
    local io = new("/Script/UMG.Overlay", tree)
    UI.headGlow = image(tree, "glow", WHITE)
    UI.headGlow:SetRenderScale({ X = 1.6, Y = 1.6 })
    over(io, UI.headGlow)
    over(io, image(tree, "orb", ORB))
    UI.headRing = image(tree, "orbring", WHITE); over(io, UI.headRing)
    UI.headIcons = {}
    for i = 1, SEARCH do
        UI.headIcons[i] = image(tree, "ic_" .. i, APP[i])
        over(io, sized(tree, 24, 24, UI.headIcons[i]), 2, 2)
        UI.headIcons[i]:SetVisibility(COLLAPSED)
    end
    UI.headOrb = sized(tree, 46, 46, io)
    UI.headOrb:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    local hs = head:AddChildToHorizontalBox(UI.headOrb)
    hs:SetPadding(pad(0, 0, 14, 0)); hs:SetVerticalAlignment(2)
    local tcol = new("/Script/UMG.VerticalBox", tree)
    UI.title = text(tree, "", 22, WHITE, 0, "Regular")
    tcol:AddChildToVerticalBox(UI.title)
    UI.sub = text(tree, "", 11, DIM, 20)
    tcol:AddChildToVerticalBox(UI.sub)
    local tb = sized(tree, nil, 48, tcol)
    UI.drag2 = clear(tree, tb, function() end, "page") -- hold the title and move the mouse: the menu follows
    fill(head:AddChildToHorizontalBox(UI.drag2))
    local spill
    spill, UI.search = searchBox(tree, "Search this page", 250)
    head:AddChildToHorizontalBox(spill):SetVerticalAlignment(2)
    local xo = new("/Script/UMG.Overlay", tree)
    UI.xFill = image(tree, "orb", hex("FFFFFF", 0.08)); over(xo, UI.xFill)
    over(xo, sized(tree, 18, 18, image(tree, "is_close", WHITE)), 2, 2)
    UI.xBody = sized(tree, 34, 34, xo)
    UI.xBody:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    UI.xBtn = clear(tree, UI.xBody, function() A.setMenu(false) end, "page")
    local xs = head:AddChildToHorizontalBox(UI.xBtn)
    xs:SetVerticalAlignment(2); xs:SetPadding(pad(12, 0, 0, 0))
    main:AddChildToVerticalBox(head):SetPadding(pad(0, 0, 0, 12))
    -- the list
    UI.scroll = new("/Script/UMG.ScrollBox", tree)
    smoothScroll(UI.scroll)
    UI.pagesBox = new("/Script/UMG.VerticalBox", tree)
    UI.scroll:AddChild(UI.pagesBox)
    UI.listBox = sized(tree, nil, PANEL_H - 142, UI.scroll)
    main:AddChildToVerticalBox(UI.listBox)
    local info = slice(tree, "rr16", DEEP, pad(16, 0, 16, 1))
    info:SetVerticalAlignment(2)
    UI.info = text(tree, live.NO_INFO, 12, SOFT, 0, "Regular")
    pcall(function() UI.info:SetAutoWrapText(true) end)
    info:SetContent(UI.info)
    main:AddChildToVerticalBox(sized(tree, nil, 40, info)):SetPadding(pad(0, 10, 0, 0))
end

---------------------------------------------------------------- popup, message pill, little screens
local function anchor(slot, x, y)
    slot:SetAnchors({ Minimum = { X = x, Y = y }, Maximum = { X = x, Y = y } })
end
local function buildPopup(tree, canvas)
    UI.dim = new("/Script/UMG.Border", tree)
    UI.dim:SetBrushColor(rgba(0, 0, 0.01, 0.6))
    UI.dim:SetVisibility(COLLAPSED)
    local ds = canvas:AddChildToCanvas(UI.dim)
    ds:SetZOrder(20)
    ds:SetAnchors({ Minimum = { X = 0, Y = 0 }, Maximum = { X = 1, Y = 1 } })
    ds:SetOffsets(pad(0, 0, 0, 0))

    local ov = new("/Script/UMG.Overlay", tree)
    UI.popGlow = image(tree, "glow", WHITE)
    UI.popGlow:SetRenderScale({ X = 1.7, Y = 2.1 })
    over(ov, UI.popGlow)
    local card = slice(tree, "rr22", POP, pad(30, 24, 30, 24))
    over(ov, card)
    UI.popEdge = slice(tree, "ro22", WHITE); UI.popEdge:SetVisibility(HTI)
    over(ov, UI.popEdge)
    local col = new("/Script/UMG.VerticalBox", tree)
    card:SetContent(col)
    local io = new("/Script/UMG.Overlay", tree)
    UI.popRing = image(tree, "ticks", WHITE); over(io, UI.popRing)
    UI.popKeyIcon = image(tree, "ic_key", WHITE); over(io, sized(tree, 36, 36, UI.popKeyIcon), 2, 2)
    UI.popAskIcon = image(tree, "ic_ask", WHITE); over(io, sized(tree, 36, 36, UI.popAskIcon), 2, 2)
    col:AddChildToVerticalBox(sized(tree, 92, 92, io)):SetHorizontalAlignment(2)
    UI.popTitle = text(tree, "", 19, WHITE, 0, "Regular")
    local s1 = col:AddChildToVerticalBox(UI.popTitle)
    s1:SetHorizontalAlignment(2); s1:SetPadding(pad(0, 12, 0, 0))
    UI.popSub = text(tree, "", 12, SOFT, 0, "Regular")
    pcall(function() UI.popSub:SetJustification(1) end)
    local s2 = col:AddChildToVerticalBox(UI.popSub)
    s2:SetHorizontalAlignment(2); s2:SetPadding(pad(0, 7, 0, 0))
    UI.popRow = new("/Script/UMG.HorizontalBox", tree)
    local function pill(c)
        local p = slice(tree, "rr16", c, pad(26, 0, 26, 1))
        p:SetVerticalAlignment(2)
        local t = text(tree, "", 12, WHITE, 40)
        p:SetContent(t)
        return p, t
    end
    UI.popNo, UI.popNoText = pill(hex("FFFFFF", 0.10))
    UI.popYes, UI.popYesText = pill(WHITE)
    UI.popNoBtn = clear(tree, sized(tree, nil, 36, UI.popNo), function() local p = live.popup; live.closePopup(); if p and p.no then p.no() end end, "pop")
    UI.popYesBtn = clear(tree, sized(tree, nil, 36, UI.popYes), function() local p = live.popup; live.closePopup(); if p and p.run then p.run() end end, "pop")
    UI.popRow:AddChildToHorizontalBox(UI.popNoBtn):SetPadding(pad(0, 0, 10, 0))
    UI.popRow:AddChildToHorizontalBox(UI.popYesBtn)
    local s3 = col:AddChildToVerticalBox(UI.popRow)
    s3:SetHorizontalAlignment(2); s3:SetPadding(pad(0, 18, 0, 0))
    UI.pop = sized(tree, nil, nil, ov)
    UI.pop:SetMinDesiredWidth(430)
    UI.pop:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    UI.pop:SetVisibility(COLLAPSED)
    UI.popSlot = canvas:AddChildToCanvas(UI.pop)
    UI.popSlot:SetZOrder(21)
    anchor(UI.popSlot, 0.5, 0.5)
    UI.popSlot:SetAlignment({ X = 0.5, Y = 0.5 }); UI.popSlot:SetAutoSize(true)
end
local function buildToast(tree, canvas)
    local card = slice(tree, "rr22", POP, pad(20, 0, 24, 1))
    card:SetVerticalAlignment(2)
    local row = new("/Script/UMG.HorizontalBox", tree)
    card:SetContent(row)
    UI.toastDot = image(tree, "dot", WHITE)
    row:AddChildToHorizontalBox(sized(tree, 9, 9, UI.toastDot)):SetVerticalAlignment(2)
    UI.toastText = text(tree, "", 14, WHITE, 10, "Regular")
    local s = row:AddChildToHorizontalBox(UI.toastText)
    s:SetVerticalAlignment(2); s:SetPadding(pad(12, 0, 0, 0))
    UI.toast = sized(tree, nil, 44, card)
    UI.toast:SetVisibility(COLLAPSED)
    UI.toast:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    local sl = canvas:AddChildToCanvas(UI.toast)
    sl:SetZOrder(22)
    anchor(sl, 0.5, 0); sl:SetAlignment({ X = 0.5, Y = 0 }); sl:SetAutoSize(true); sl:SetPosition({ X = 0, Y = 22 })
end
local function buildHud(tree, canvas)
    -- speed / FPS / position / stopwatch, top right
    UI.hudBox = slice(tree, "rr16", fade(POP, 0.8), pad(16, 9, 16, 10))
    UI.hudBox:SetVisibility(COLLAPSED)
    UI.hud = text(tree, "", 13, WHITE, 10)
    UI.hudBox:SetContent(UI.hud)
    local h = canvas:AddChildToCanvas(UI.hudBox)
    anchor(h, 1, 0); h:SetAlignment({ X = 1, Y = 0 }); h:SetAutoSize(true); h:SetPosition({ X = -18, Y = 18 })
    -- cheats that are on, top left
    UI.cheatBox = slice(tree, "rr16", fade(POP, 0.8), pad(16, 10, 18, 12))
    UI.cheatBox:SetVisibility(COLLAPSED)
    local col = new("/Script/UMG.VerticalBox", tree)
    UI.cheatBox:SetContent(col)
    UI.cheatHead = text(tree, "ACTIVE", 10, WHITE, 200)
    col:AddChildToVerticalBox(UI.cheatHead)
    UI.cheatList = text(tree, "", 13, WHITE)
    col:AddChildToVerticalBox(UI.cheatList):SetPadding(pad(0, 4, 0, 0))
    local c = canvas:AddChildToCanvas(UI.cheatBox)
    c:SetAutoSize(true); c:SetPosition({ X = 18, Y = 18 })
    -- monster radar, bottom right
    local rad = new("/Script/UMG.CanvasPanel", tree)
    place(rad, image(tree, "orb", DEEP), 90, 90, 180, 180)
    UI.radarRing = image(tree, "radar", WHITE); place(rad, UI.radarRing, 90, 90, 180, 180)
    UI.radarSweep = image(tree, "orbring", WHITE); place(rad, UI.radarSweep, 90, 90, 176, 176)
    UI.radarDots = {}
    for i = 1, 14 do
        local d = image(tree, "dot", hex("FF5470"))
        UI.radarDots[i] = { w = d, slot = place(rad, d, 90, 90, 9, 9) }
        d:SetVisibility(COLLAPSED)
    end
    place(rad, image(tree, "dot", WHITE), 90, 90, 7, 7)
    UI.radar = sized(tree, 180, 180, rad)
    UI.radar:SetVisibility(COLLAPSED)
    local r = canvas:AddChildToCanvas(UI.radar)
    anchor(r, 1, 1); r:SetAlignment({ X = 1, Y = 1 }); r:SetAutoSize(true); r:SetPosition({ X = -26, Y = -26 })
    -- the keys while you fly a camera
    UI.camPill = slice(tree, "rr16", fade(POP, 0.85), pad(20, 9, 20, 10))
    UI.camPill:SetVisibility(COLLAPSED)
    UI.camLine = text(tree, "", 12, WHITE, 10, "Regular")
    UI.camPill:SetContent(UI.camLine)
    local k = canvas:AddChildToCanvas(UI.camPill)
    anchor(k, 0.5, 1); k:SetAlignment({ X = 0.5, Y = 1 }); k:SetAutoSize(true); k:SetPosition({ X = 0, Y = -34 })
end

-- Everything on screen except the editor and console. canvas covers the whole screen.
function live.prepareArt(gi)
    UI.gi, UI.tex = gi, {}
    UI.dir = UEHelpers.GetKismetSystemLibrary():GetProjectDirectory():ToString() .. "Binaries/Win64/" .. A.MOD_DIR .. "ui/"
    UI.krl = StaticFindObject("/Script/Engine.Default__KismetRenderingLibrary")
    UI.look = A.THEMES[S.theme].look or "space"
    setLook(UI.look)
end
function live.buildUnder(tree, canvas)
    UI.tree, UI.canvas = tree, canvas
    toast.dirty = toast.text ~= "" and live.clock - toast.t < toast.secs -- still showing one: write it again
    UI.danger = image(tree, "vignette", rgba(1, 0.02, 0.02, 0))
    UI.danger:SetVisibility(COLLAPSED)
    local d = canvas:AddChildToCanvas(UI.danger)
    d:SetAnchors({ Minimum = { X = 0, Y = 0 }, Maximum = { X = 1, Y = 1 } }); d:SetOffsets(pad(0, 0, 0, 0))
    buildHud(tree, canvas)
end
function live.buildMenu(tree, canvas)
    UI.tree, UI.pages, UI.pageRows, UI.fx = tree, {}, {}, { open = sp(), home = sp(S.tab == 0 and 1 or 0), pop = sp(), toast = sp() }
    local box = new("/Script/UMG.Overlay", tree)
    box:SetVisibility(SELF_HTI)
    UI.window = sized(tree, W, H, box)
    UI.window:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
    buildPanel(tree, box)
    buildHome(tree, box)
    UI.wSlot = canvas:AddChildToCanvas(UI.window)
    UI.wSlot:SetZOrder(10)
    anchor(UI.wSlot, 0.5, 0.5)
    UI.wSlot:SetAlignment({ X = 0.5, Y = 0.5 }); UI.wSlot:SetAutoSize(true)
    UI.wSlot:SetPosition({ X = S.menuX, Y = S.menuY })
    UI.window:SetVisibility(COLLAPSED)
    UI.home:SetVisibility(COLLAPSED); UI.panel:SetVisibility(COLLAPSED)
    buildToast(tree, canvas)
    buildPopup(tree, canvas)
    live.popDirty = true
end

---------------------------------------------------------------- redraw (only when something changed)
local function show(w, on, how) w:SetVisibility(on and (how or VISIBLE) or COLLAPSED) end
function live.refreshMenu()
    if (A.THEMES[S.theme].look or "space") ~= UI.look then live.rebuild(); return end -- another look: build it all again
    local th = theme()
    for _, e in ipairs(UI.ears) do show(e.w, S.cute, HTI) end
    UI.wSlot:SetPosition({ X = S.menuX, Y = S.menuY })
    UI.clockText:SetText(FText(live.clockNow()))
    show(UI.hudBox, S.speedometer or S.fps or S.position or S.stopwatch or S.trip, HTI)
    color(UI.hud, WHITE)
    show(UI.cheatBox, S.cheatHud, HTI)
    show(UI.radar, S.radar, HTI)
    if S.cheatHud then -- every cheat that's on, and every setting that isn't normal
        local active = {}
        for _, m in ipairs(MODULES) do
            if m.toggle and m.toggle ~= "cheatHud" and S[m.toggle] == true and DEFAULTS[m.toggle] == false then active[#active + 1] = m.name
            elseif m.option and (m.tab <= 6 or m.tab == 13) and DEFAULTS[m.option] ~= nil and S[m.option] ~= DEFAULTS[m.option] then
                active[#active + 1] = m.name .. ": " .. tostring(OPTIONS[m.option].labels[S[m.option]])
            end
        end
        UI.cheatList:SetText(FText(#active > 0 and table.concat(active, "\n") or "nothing on"))
        color(UI.cheatHead, th.accent)
    end
    local t = S.tab
    if t == 0 then return end
    buildPage(t)
    for i, pg in pairs(UI.pages) do show(pg, i == t) end
    for i, ic in ipairs(UI.headIcons) do show(ic, i == t, HTI) end
    UI.title:SetText(FText(TABS[t] or "Search"))
    UI.headRing:SetColorAndOpacity(fade(APP[t], 0.8))
    UI.headGlow:SetColorAndOpacity(fade(APP[t], 0.4))
    local rows, on = UI.pageRows[t], 0
    for _, r in ipairs(rows) do
        local m = r.module
        if m.toggle and S[m.toggle] then on = on + 1 end
        dress(r, th.accent)
    end
    local many = UI.rowsOf[t] or #rows
    UI.sub:SetText(FText(t == SECRETS and "Real leftovers from this chapter's own files" or t == PLAYAS and many .. " bodies to borrow"
        or t == SPAWN and many .. " things to spawn" or t == 9 and "Everything you have on, saved under a name" or many .. (on > 0 and ("  things     " .. on .. " on") or "  things")))
    if t == SECRETS then
        local total, got = 0, 0
        for _, m in ipairs(MODULES) do if m.tab == SECRETS and m.secret then total = total + 1; if live.found[m.name] then got = got + 1 end end end
        UI.foundText:SetText(FText(got .. " of " .. total .. " discovered      " .. live.codesFound() .. " of " .. live.CODE_COUNT .. " hidden codes cracked (type them in Search)"))
        live.foundPart = total > 0 and got / total or 0
        live.secSel = UI.chips[1] and UI.chips[1].key
        for _, c in ipairs(UI.chips) do if c.key == S.secretSec then live.secSel = c.key end end
        for _, c in ipairs(UI.chips) do
            local sel = c.key == live.secSel
            show(c.page, sel)
            c.card:SetBrushColor(sel and APP[SECRETS] or CARD)
            color(c.text, sel and INK or WHITE)
        end
    elseif t == PLAYAS then
        UI.heroStatus:SetText(FText(live.morph and ("You are " .. live.morph.name .. " right now.") or "Pick a body below. WASD moves, the mouse looks, Space jumps, Shift runs."))
    end
    live.filter = nil -- the rows are fresh: apply what's typed again
end

---------------------------------------------------------------- every frame
local function animHome(dt, th, hv, t)
    local age = t - (live.homeIn or t)
    local c = th.accent
    UI.home:SetRenderOpacity(clamp(hv * 1.25 - 0.1, 0, 1))
    local breathe = 0.5 + 0.5 * math.sin(t * 1.3)
    UI.homeGlow:SetColorAndOpacity(fade(c, 0.13 + 0.05 * breathe))
    UI.halo:SetColorAndOpacity(fade(c, 0.24 + 0.12 * breathe))
    local d = pop(age / 0.55)
    local z = 0.55 + 0.45 * d + 0.18 * (1 - clamp(hv, 0, 1)) * (S.tab ~= 0 and 1 or 0) -- leaving: it grows past you
    for _, w in ipairs({ UI.disc, UI.halo, UI.homeGlow }) do w:SetRenderScale({ X = z, Y = z }) end
    local spinIn = (1 - out(age / 1.1)) * 140
    UI.orbitRing:SetRenderScale({ X = z, Y = z }); UI.orbitRing:SetRenderTransformAngle(t * 5 - spinIn)
    UI.orbitRing:SetColorAndOpacity(fade(c, 0.75))
    UI.ticks:SetRenderTransformAngle(-t * 4 + spinIn); UI.ticks:SetColorAndOpacity(fade(WHITE, 0.32))
    UI.arcs:SetRenderTransformAngle(t * 16 + spinIn * 2); UI.arcs:SetColorAndOpacity(fade(c, 0.8))
    local rz = 0.3 + 0.7 * pop((age - 0.08) / 0.6)
    UI.ticks:SetRenderScale({ X = rz, Y = rz }); UI.arcs:SetRenderScale({ X = rz, Y = rz })
    color(UI.brand, c)
    -- a ring that runs outward when it opens
    local pt = clamp(age / 0.9, 0, 1)
    UI.pulse:SetRenderScale({ X = 0.4 + 2.2 * out(pt), Y = 0.4 + 2.2 * out(pt) })
    UI.pulse:SetColorAndOpacity(fade(c, 0.7 * (1 - pt)))
    -- the layers lean a little toward the mouse
    local px, py = live.leanX or 0, live.leanY or 0
    UI.disc:SetRenderTranslation({ X = -px * 5, Y = -py * 5 }); UI.halo:SetRenderTranslation({ X = -px * 5, Y = -py * 5 })
    UI.orbitRing:SetRenderTranslation({ X = px * 3, Y = py * 3 })
    if UI.homeFall then
        animFall(UI.homeFall, t, dt, function(x, y) return clamp((300 - math.sqrt((x - CX) ^ 2 + (y - CY) ^ 2)) / 40, 0, 1) * out(age / 0.8) end)
    end
    if S.cute then
        local up = pop((age - 0.25) / 0.5)
        local twitch = math.max(0, math.sin(t * 0.9) - 0.94) * 90 * math.sin(t * 38)
        for i, e in ipairs(UI.ears) do
            e.w:SetRenderTransformAngle(e.side * (31 + (i == 1 and twitch or 0)))
            e.w:SetRenderTranslation({ X = -px * 5 - e.side * 60 * (1 - up), Y = -py * 5 + 120 * (1 - up) })
            e.w:SetRenderOpacity(up > 0.05 and 1 or 0)
        end
    end
    for _, s in ipairs(UI.stars) do s.w:SetRenderOpacity(0.12 + 0.88 * (0.5 + 0.5 * math.sin(t * s.sp + s.ph)) ^ 3) end
    -- orbs spiral out of the middle one after another, then float a little
    local hoverName
    for i, o in ipairs(UI.orbs) do
        local p = clamp((age - 0.12 - i * 0.035) / 0.55, 0, 1)
        local r = ORBIT * pop(p)
        local a = o.a - (1 - out(p)) * 1.3
        local bob = 2.2 * math.sin(t * 1.1 + i * 1.7) * p
        o.btn:SetRenderTranslation({ X = math.cos(a) * r - math.cos(o.a) * ORBIT + px * 7, Y = math.sin(a) * r - math.sin(o.a) * ORBIT + bob + py * 7 })
        o.btn:SetRenderOpacity(out(p * 1.6))
        local hot = S.cursor and p >= 1 and hv > 0.9 and not live.popup and o.btn:IsHovered()
        if hot then hoverName = i end
        local h = spring(o.h, hot and 1 or 0, 420, 0.5, dt)
        local s = (0.35 + 0.65 * pop(p)) * (1 + 0.15 * h)
        o.body:SetRenderScale({ X = s, Y = s })
        if o.lastH ~= h then
            o.lastH = h
            local g = clamp(h, 0, 1)
            o.glow:SetColorAndOpacity(fade(APP[i], 0.55 * g))
            o.ring:SetColorAndOpacity(fade(APP[i], 0.5 + 0.5 * g))
            o.fill:SetColorAndOpacity(mix(ORB, fade(mix(ORB, APP[i], 0.32), 1), g))
            color(o.text, mix(SOFT, WHITE, g))
        end
    end
    local tip = hoverName and live.TAB_INFO[hoverName]
    for _, q in ipairs(UI.quick) do
        local hot = S.cursor and hv > 0.9 and not live.popup and q.btn:IsHovered() or false
        if hot then tip, hoverName = q.tip, q.app end
        local h = spring(q.h, hot and 1 or 0, 420, 0.5, dt)
        if h ~= q.lastH then
            q.lastH = h
            local s1 = 1 + 0.16 * h
            q.body:SetRenderScale({ X = s1, Y = s1 })
            q.fill:SetColorAndOpacity(mix(PILL, APP[q.app], clamp(h, 0, 1) * 0.4))
        end
        q.btn:SetRenderOpacity(out((age - 0.5) / 0.4))
    end
    tip = tip or live.greeting()
    if tip ~= UI.lastHover then
        UI.lastHover = tip
        UI.hoverText:SetText(FText(tip))
        color(UI.hoverText, hoverName and APP[hoverName] or SOFT)
    end
    local sh = S.cursor and UI.searchBtn:IsHovered() or false
    if sh ~= UI.searchHot then UI.searchHot = sh; UI.searchPill:SetBrushColor(sh and CARD_HOT or PILL) end
end

local function animPage(dt, th, hv, t)
    local pv = clamp(1 - hv, 0, 1)
    UI.panel:SetRenderOpacity(clamp(pv * 1.2, 0, 1))
    local z = 0.86 + 0.14 * (1 - hv)
    UI.panel:SetRenderScale({ X = z, Y = z })
    local app = APP[S.tab] or th.accent
    UI.panelGlow:SetColorAndOpacity(fade(th.accent, 0.14 + 0.04 * math.sin(t * 1.3)))
    if UI.panelFall then animFall(UI.panelFall, t, dt, function(x, y) return clamp(math.min(x, W - x, y, PANEL_H - y) / 30, 0, 1) * 0.55 end) end
    for _, s in ipairs(UI.pstars) do s.w:SetRenderOpacity(0.08 + 0.6 * (0.5 + 0.5 * math.sin(t * s.sp + s.ph)) ^ 3) end
    local age = t - (live.pageT or 0)
    local hz = 0.5 + 0.5 * pop(age / 0.45)
    UI.headOrb:SetRenderScale({ X = hz, Y = hz })
    UI.title:SetRenderTranslation({ X = 26 * (1 - out(age / 0.4)), Y = 0 })
    UI.title:SetRenderOpacity(out(age / 0.35))
    UI.sub:SetRenderOpacity(out((age - 0.08) / 0.4))
    local mouse = S.cursor and not live.popup
    for _, d in ipairs(UI.dock) do
        local sel, hot = d.i == S.tab, mouse and d.btn:IsHovered()
        if hot then live.dockHover = d.i end
        local h = spring(d.h, hot and 1 or 0, 460, 0.5, dt)
        if d.lastH ~= h or d.sel ~= sel or d.tab ~= S.tab then
            d.lastH, d.sel, d.tab = h, sel, S.tab
            local s = 1 + 0.16 * h
            d.body:SetRenderScale({ X = s, Y = s })
            local ac = d.i == 0 and WHITE or APP[d.i]
            d.fill:SetColorAndOpacity(sel and ac or fade(ac, 0.05 + 0.22 * clamp(h, 0, 1)))
            d.icon:SetColorAndOpacity(sel and INK or mix(SOFT, ac, clamp(h, 0, 1)))
        end
    end
    local xh = mouse and UI.xBtn:IsHovered() or false
    if xh ~= UI.xHot then UI.xHot = xh; UI.xFill:SetColorAndOpacity(xh and hex("FF5470") or hex("FFFFFF", 0.08)) end
    if S.tab == SECRETS and UI.foundBar then
        UI.foundBar:SetRenderScale({ X = math.max(0.004, (live.foundPart or 0) * out((age - 0.1) / 0.9)), Y = 1 })
    end
    if S.tab == 10 and UI.swatches then
        local nm = OPTIONS.theme.labels[S.theme]
        for _, w in ipairs(UI.swatches) do
            local hot = mouse and w.btn:IsHovered() or false
            if hot then nm = OPTIONS.theme.labels[w.i] end
            local h = spring(w.h, hot and 1 or w.i == S.theme and 0.45 or 0, 420, 0.5, dt)
            if h ~= w.lastH then w.lastH = h; local s1 = 1 + 0.2 * h; w.body:SetRenderScale({ X = s1, Y = s1 }) end
            if (w.i == S.theme) ~= w.sel then w.sel = w.i == S.theme; w.ring:SetRenderOpacity(w.sel and 1 or 0.12) end
        end
        if nm ~= UI.swNow then UI.swNow = nm; UI.swName:SetText(FText("Theme:  " .. nm)) end
    end
    -- rows float up one after another, lift under the mouse, and light up when you use them
    local info
    local rows = UI.pageRows[S.tab] or {}
    local settled = age > 1.2
    for _, r in ipairs(rows) do
        if not r.hidden and (not r.sec or r.sec == live.secSel) then
            local m = r.module
            local hot = mouse and r.widget:IsHovered() or false
            if hot then info = m.info or m.name end
            local keyHot = hot and r.keyBtn and r.keyBtn:IsHovered() or false
            if keyHot then info = live.keyOf(m.id) and "Change or remove the key for " .. m.name or "Give " .. m.name .. " its own key" end
            if keyHot ~= (r.keyHot or false) then
                r.keyHot = keyHot
                if not live.keyOf(m.id) then r.keyCard:SetBrushColor(keyHot and hex("FFFFFF", 0.3) or hex("FFFFFF", 0.07)) end
            end
            if hot or r.actHot then
                r.actHot = false
                for _, a in ipairs(r.acts or {}) do
                    local on = hot and a[1]:IsHovered() or false
                    if on then info, r.actHot = a[3], true end
                    if on ~= a.on then a.on = on; a[2]:SetColorAndOpacity(on and app or hex("FFFFFF", 0.07)) end
                end
            end
            local h = spring(r.h, hot and 1 or 0, 380, 0.62, dt)
            local on = m.toggle and S[m.toggle] and 1 or 0
            if r.on == 0 and on == 1 then r.flash = 1 end
            r.on = on
            r.flash = r.flash > 0.004 and r.flash * math.exp(-6 * dt) or 0
            local p = settled and 1 or out((age - math.min(math.floor((r.i - 1) / 2), 12) * 0.035) / 0.4)
            local moving = p < 1 or r.lastH ~= h or r.flash > 0 or r.lastP ~= p or r.lastF ~= r.flash or r.acc ~= S.theme
            if moving then
                r.lastH, r.lastP, r.lastF, r.acc = h, p, r.flash, S.theme
                r.widget:SetRenderTranslation({ X = 0, Y = 26 * (1 - p) })
                r.widget:SetRenderOpacity(p)
                local s = 1 + 0.018 * h + 0.03 * r.flash
                r.widget:SetRenderScale({ X = s, Y = s })
                r.card:SetBrushColor(mix(mix(CARD, CARD_HOT, clamp(h, 0, 1)), fade(app, 0.85), r.flash * 0.55))
            end
            if r.knob then
                local k = spring(r.k, on, 520, 0.62, dt)
                if r.lastK ~= k or r.kTheme ~= S.theme or live.livingTheme then
                    r.lastK, r.kTheme = k, S.theme
                    r.knob:SetRenderTranslation({ X = -11 + 22 * k, Y = 0 })
                    r.track:SetColorAndOpacity(mix(OFF, th.accent, clamp(k, 0, 1)))
                end
            end
        end
    end
    if info ~= UI.lastInfo then
        UI.lastInfo = info
        UI.info:SetText(FText(info or live.NO_INFO))
        color(UI.info, info and WHITE or SOFT)
    end
end

local function animPopup(dt, th, t)
    local p = live.popup
    if p and live.popDirty then
        live.popDirty = false
        UI.popTitle:SetText(FText(p.title or ""))
        UI.popSub:SetText(FText(p.sub or ""))
        show(UI.popKeyIcon, p.kind ~= "ask", HTI); show(UI.popAskIcon, p.kind == "ask", HTI)
        UI.popNoText:SetText(FText(p.noText or "Cancel"))
        UI.popYesText:SetText(FText(p.yes or "OK"))
        color(UI.popYesText, INK)
        show(UI.popYesBtn, p.yes ~= nil)
        UI.popYes:SetBrushColor(p.danger and hex("FF7A8F") or th.accent)
    end
    local f = UI.fx.pop
    local x = p and spring(f, 1, 300, 0.55, dt) or spring(f, 0, 520, 1, dt)
    local vis = x > 0.01
    if vis ~= UI.popVis then
        UI.popVis = vis
        show(UI.pop, vis)
    end
    show(UI.dim, vis)
    if not vis then return end
    UI.dim:SetRenderOpacity(clamp(x, 0, 1))
    UI.pop:SetRenderOpacity(clamp(x * 1.4, 0, 1))
    local s = 0.6 + 0.4 * x
    UI.pop:SetRenderScale({ X = s, Y = s })
    UI.pop:SetRenderTranslation({ X = 0, Y = 40 * (1 - x) })
    UI.popRing:SetRenderTransformAngle(t * 40)
    local g = 0.5 + 0.5 * math.sin(t * 4)
    UI.popRing:SetColorAndOpacity(fade(th.accent, 0.6 + 0.4 * g))
    UI.popEdge:SetBrushColor(fade(th.accent, 0.35 + 0.3 * g))
    UI.popGlow:SetColorAndOpacity(fade(th.accent, 0.20 + 0.08 * g))
    if S.cursor then
        UI.popNo:SetBrushColor(hex("FFFFFF", UI.popNoBtn:IsHovered() and 0.24 or 0.10))
        local yh = UI.popYesBtn:IsHovered() and 1.06 or 1
        UI.popYesBtn:SetRenderScale({ X = yh, Y = yh })
    end
end

function live.animateMenu(real)
    if not valid(UI.root) or not UI.fx then return end
    local dt = clamp(real - (lastReal or real), 0, 0.05)
    lastReal = real
    live.clock = live.clock + dt
    local t, th = live.clock, theme()
    -- message pill: drops in with a bounce, slides back up
    if toast.dirty then toast.dirty = false; UI.toastText:SetText(FText(toast.text)); UI.fx.toast.v = UI.fx.toast.v + 3 end
    local tOn = t - toast.t < toast.secs and not S.console -- the console shows it already
    local tx = spring(UI.fx.toast, tOn and 1 or 0, tOn and 260 or 200, tOn and 0.55 or 1, dt)
    if tx > 0.005 then
        UI.toast:SetVisibility(HTI)
        UI.toast:SetRenderTranslation({ X = 0, Y = (S.editor and not S.menu) and 72 * tx - 74 * (1 - tx) or -74 * (1 - tx) }) -- under the editor's toolbar
        UI.toast:SetRenderOpacity(clamp(tx * 1.3, 0, 1))
        local s = 0.8 + 0.2 * tx
        UI.toast:SetRenderScale({ X = s, Y = s })
        UI.toastDot:SetColorAndOpacity(th.accent)
        UI.toastUp = true
    elseif UI.toastUp then UI.toastUp = false; UI.toast:SetVisibility(COLLAPSED) end

    animPopup(dt, th, t)
    animWeather(t, dt)
    animHearts(dt)
    if live.camNew then live.camNew = nil; UI.camLine:SetText(FText(live.camText)) end
    local ca = live.camText and (S.freecam or S.cineCam) and not S.menu and clamp((9 - (t - live.camT)) / 0.8, 0, 1) * out((t - live.camT) / 0.3) or 0
    if ca ~= UI.camA then
        UI.camA = ca
        show(UI.camPill, ca > 0, HTI); UI.camPill:SetRenderOpacity(ca)
        UI.camPill:SetRenderTranslation({ X = 0, Y = 24 * (1 - ca) })
    end
    -- the rest of a long page
    if UI.queue and #UI.queue > 0 then
        for _ = 1, 5 do local f = table.remove(UI.queue, 1); if not f then break end; f() end
        if #UI.queue == 0 then UI.sig = nil end
    end

    -- opening and closing
    local open = UI.fx.open
    if S.menu and open.x <= 0.02 and not UI.wasOpen then live.homeIn = t; live.pageT = t; UI.fx.home.x = S.tab == 0 and 1 or 0; UI.fx.home.v = 0 end
    UI.wasOpen = S.menu
    local o = S.menu and spring(open, 1, 300, 0.7, dt) or spring(open, 0, 420, 1, dt)
    local vis = o > 0.01
    if vis ~= UI.winVis then UI.winVis = vis; show(UI.window, vis, SELF_HTI) end
    if not vis then return end
    UI.window:SetRenderOpacity(clamp(o * 1.2, 0, 1))
    local s = S.menuScale * (0.88 + 0.12 * o)
    UI.window:SetRenderScale({ X = s, Y = s })
    local hv = spring(UI.fx.home, S.tab == 0 and 1 or 0, 170, 0.85, dt)
    local homeVis, pageVis = hv > 0.02, hv < 0.98 and S.tab ~= 0 or hv < 0.9
    if homeVis ~= UI.homeVis then UI.homeVis = homeVis; show(UI.home, homeVis, SELF_HTI) end
    if pageVis ~= UI.pageVis then UI.pageVis = pageVis; show(UI.panel, pageVis) end
    if homeVis then animHome(dt, th, hv, t) end
    if pageVis then animPage(dt, th, hv, t) end
end

---------------------------------------------------------------- typing in the search box
local searchTick = 0
function live.pollSearch(pc)
    if not (valid(UI.root) and S.menu and S.tab ~= 0 and UI.search and UI.pageRows[S.tab]) then return end
    if live.focusSearch then -- the box has to be on screen for a moment before it can take the keyboard
        live.focusSearch = live.focusSearch - 1
        if live.focusSearch <= 0 then
            live.focusSearch = nil
            pcall(function() UI.search:SetUserFocus(pc) end)
            pcall(function() UI.search:SetKeyboardFocus() end)
        end
    end
    searchTick = searchTick + 1
    if searchTick % 4 ~= 0 then return end
    local ok, txt = pcall(function() return UI.search:GetText():ToString() end)
    txt = ok and tostring(txt):lower() or ""
    if txt == live.filter then return end
    live.filter = txt
    if live.tryCode(txt) then return end
    for _, r in ipairs(UI.pageRows[S.tab]) do
        local m = r.module
        local hit = txt == "" or m.name:lower():find(txt, 1, true) or (m.info and m.info:lower():find(txt, 1, true))
        r.hidden = not hit
        r.widget:SetVisibility(hit and VISIBLE or COLLAPSED)
    end
end
function live.typing()
    local boxes = S.menu and S.tab ~= 0 and { UI.search, S.tab == 9 and UI.setupName or nil } or S.editor and UI.ed and UI.ed.boxes or {}
    for _, b in ipairs(boxes) do
        local ok, f = pcall(function() return b:HasKeyboardFocus() end)
        if ok and f == true then return true end
    end
    return false
end
end
