-- The console: one that drops down from the top of the screen, and the same one in the editor's Console tab.
-- Type a command and press Enter. Apex's own commands come first; anything else goes to the game's console.
return function(A)
local S, UI, live, OPTIONS, MODULES, rgba, clamp = A.S, A.UI, A.live, A.OPTIONS, A.MODULES, A.rgba, A.clamp
local new, color, pad, fill, theme = A.new, A.color, A.pad, A.fill, A.theme
local ui = live.ui
local hex, image, slice, sized, over = ui.hex, ui.image, ui.slice, ui.sized, ui.over
local VISIBLE, COLLAPSED, HTI = 0, 1, 3
local MAX_LINES = 200
local CHIPS = 6

---------------------------------------------------------------- what has been said
-- { time, text, kind }   kinds: say (Apex's messages), cmd (what you typed), out (answers), help, err
live.log, live.logV = {}, 0
local PROBLEM = { "couldn't", "can't", "doesn't", "wouldn't", "won't", "^nothing called", "^nobody", "^use:", "refused", " is empty$", "not in this chapter", "isn't in" }
function live.addLog(s, kind)
    s = tostring(s)
    if not kind or kind == "out" then
        local low = s:lower()
        for _, w in ipairs(PROBLEM) do if low:find(w) then kind = "err"; break end end
    end
    table.insert(live.log, { os.date("%H:%M:%S"), s, kind or "say" })
    if #live.log > MAX_LINES then table.remove(live.log, 1) end
    live.logV = live.logV + 1
end
local function out(s) live.addLog(s, "out") end

---------------------------------------------------------------- commands
local function norm(s) return (s:lower():gsub("[^%w]", "")) end
local HELP = {
    "god   fly   noclip   bhop         any cheat or button by its name",
    "find <word>                       every cheat with that word in it",
    "spawn <name>    playas <name>     playas off  gives you your body back",
    "tp <x> <y> <z>  pos               teleport, or see where you are",
    "scale <n>                         your size: 0.3 is tiny, 4 is giant",
    "theme <name>    setup <name>      e.g.  theme frost    setup explorer",
    "set <setting> <n>                 choice n of a setting, e.g.  set flySpeed 3",
    "editor    scene save 1    scene load 1",
    "clear    close    !!              !! repeats the last command",
    "Anything else goes to the game's own console, e.g.  slomo 0.5",
}
local COMMANDS = { "help", "find ", "spawn ", "playas ", "tp ", "pos", "scale ", "theme ", "setup ", "set ", "editor", "scene save ", "scene load ", "clear", "close" }
local STARTERS = { "help", "god", "fly", "full bright", "editor", "theme frost" }
live.recent = {}

local function byName(list, want, get) -- exact first, then anything that contains it
    for _, e in ipairs(list) do if norm(get(e)) == want then return e end end
    for _, e in ipairs(list) do if norm(get(e)):find(want, 1, true) then return e end end
end
local DO = {}
function DO.help() for _, l in ipairs(HELP) do live.addLog(l, "help") end end
DO["?"] = DO.help
function DO.clear() live.log = {}; live.logV = live.logV + 1 end
DO.cls = DO.clear
function DO.close() S.console = false end
DO.exit = DO.close
function DO.find(rest)
    local want, n = norm(rest), 0
    if want == "" then out("use:  find <word>   e.g.  find gravity"); return end
    for _, m in ipairs(MODULES) do
        if m.run and not m.secret and m.tab ~= 8 and not m.icon and (norm(m.name):find(want, 1, true) or norm(m.info or ""):find(want, 1, true)) then
            n = n + 1
            if n <= 12 then live.addLog(m.name .. (m.toggle and (S[m.toggle] and "   (on)" or "   (off)") or "") .. "     " .. (m.info or ""), "help") end
        end
    end
    out(n == 0 and "nothing called '" .. rest .. "'" or n .. " found")
end
function DO.playas(rest)
    local want = norm(rest)
    if want == "" or want == "off" or want == "stop" then S.stopPlayAs = true; return end
    local e = byName(A.spawnList(), want, function(x) return x[1] end)
    if e then S.playAsReq = e; out("becoming " .. e[1]) else out("nobody called '" .. rest .. "' in this chapter") end
end
DO.become = DO.playas
function DO.spawn(rest)
    local want = norm(rest)
    if want == "" then out("use:  spawn <name>"); return end
    local e = byName(A.spawnList(), want, function(x) return x[1] end)
    if e then S.spawnReq = e; out("spawning " .. e[1]) else out("nothing called '" .. rest .. "' in this chapter") end
end
function DO.scale(rest)
    local n = tonumber(rest)
    if not n or n <= 0 then out("use:  scale <number>   e.g.  scale 2.5   (1 = normal)"); return end
    live.scale = clamp(n, 0.05, 30); live.sizeIdx = S.size
    out(string.format("size %.2fx", live.scale))
end
DO.size = DO.scale
function DO.editor() A.openEditor(not S.editor) end
function DO.pos(_, _, pawn)
    if not A.valid(pawn) then out("no body to measure"); return end
    local x, y, z = {}, {}, {}
    A.UEHelpers.GetKismetMathLibrary():BreakVector(pawn:K2_GetActorLocation(), x, y, z)
    out(string.format("you are at  %.0f  %.0f  %.0f", tonumber(x.X) or 0, tonumber(y.Y) or 0, tonumber(z.Z) or 0))
end
function DO.tp(rest, _, pawn)
    local x, y, z = rest:match("^(%-?[%d%.]+)%s+(%-?[%d%.]+)%s+(%-?[%d%.]+)$")
    x, y, z = tonumber(x), tonumber(y), tonumber(z)
    if not (x and y and z and A.valid(pawn)) then out("use:  tp <x> <y> <z>   (try  pos  first)"); return end
    pawn:K2_SetActorLocation({ X = x, Y = y, Z = z }, false, {}, true)
    out("teleported")
end
function DO.theme(rest)
    local want = norm(rest)
    if want == "" then out("themes:  " .. table.concat(OPTIONS.theme.labels, ", ")); return end
    for i, l in ipairs(OPTIONS.theme.labels) do
        if norm(l):find(want, 1, true) then S.theme = i; A.saveSettings(); out("theme: " .. l); return end
    end
    out("nothing called '" .. rest .. "'.  Type  theme  for the list")
end
function DO.setup(rest)
    local want = norm(rest)
    local e = want ~= "" and byName(live.allSetups(), want, function(x) return x.name end)
    if e then live.loadSetup(e)
    else
        local names = {}
        for _, x in ipairs(live.allSetups()) do names[#names + 1] = x.name end
        out((want ~= "" and "nothing called '" .. rest .. "'.  " or "") .. "setups:  " .. table.concat(names, ", "))
    end
end
DO.config = DO.setup
function DO.set(rest)
    local name, n = rest:match("^(%S+)%s+(%d+)$")
    local o, key = nil, nil
    for k, v in pairs(OPTIONS) do if name and k:lower() == name:lower() then o, key = v, k end end
    if not o then
        local names = {}
        for k in pairs(OPTIONS) do names[#names + 1] = k end
        table.sort(names)
        out("use:  set <setting> <n>   settings: " .. table.concat(names, ", ")); return
    end
    n = tonumber(n)
    if n < 1 or n > #o.labels then out(key .. " has choices 1 to " .. #o.labels); return end
    S[key] = n
    out(key .. " = " .. tostring(o.labels[n]))
end
function DO.scene(rest)
    local what, slot = rest:match("^(%a+)%s+([123])$")
    if what == "save" or what == "load" then live.request = what .. slot
    else out("use:  scene save 1   or   scene load 1") end
end

function live.runCommand(pc, pawn, text)
    if text:match("^%s*!!%s*$") then -- repeat the last command
        if not live.recent[1] then out("nothing to repeat yet"); return end
        text = live.recent[1]
    end
    text = text:match("^%s*(.-)%s*$")
    if text == "" then return end
    for i = #live.recent, 1, -1 do if live.recent[i] == text then table.remove(live.recent, i) end end
    table.insert(live.recent, 1, text); live.recent[21] = nil
    live.addLog(text, "cmd")
    -- a cheat or button from the menu, by its full name (spaces and capitals don't matter)
    local want = norm(text)
    for _, m in ipairs(MODULES) do
        if m.run and want ~= "" and (norm(m.name) == want or (m.toggle and m.toggle:lower() == want)) and not DO[text:lower()] then
            m.run()
            if m.toggle then out(m.name .. (S[m.toggle] and "  on" or "  off"))
            elseif m.option then out(m.name .. ":  " .. tostring(OPTIONS[m.option].labels[S[m.option]]))
            else out(m.name .. "  done") end
            return
        end
    end
    local cmd, rest = text:match("^(%S+)%s*(.-)$")
    local f = DO[cmd:lower()]
    if f then f(rest, pc, pawn); return end
    if live.tryWord and live.tryWord(text:lower()) then return end -- the hidden codes work here too
    local ok = pcall(function() A.UEHelpers.GetKismetSystemLibrary():ExecuteConsoleCommand(pc, text, pc) end)
    out(ok and ("sent to the game: " .. text) or "the game refused that command")
end

-- up to 6 things you might want to type next
local function suggest(txt)
    local hits = {}
    local function add(s) if #hits < CHIPS then for _, h in ipairs(hits) do if h == s then return end end; hits[#hits + 1] = s end end
    local low = txt:lower()
    if not low:match("%S") then
        for _, r in ipairs(live.recent) do add(r) end
        for _, s in ipairs(STARTERS) do add(s) end
        return hits
    end
    local cmd, rest = low:match("^%s*(%S+)%s+(.*)$")
    local lists = { spawn = A.spawnList(), playas = A.spawnList(), setup = live.allSetups(), theme = OPTIONS.theme.labels }
    if cmd and lists[cmd] then
        for pass = 1, 2 do -- names that start with it first
            for _, e in ipairs(lists[cmd]) do
                local nm = type(e) == "string" and e or e.name or e[1]
                local at = norm(nm):find(norm(rest), 1, true)
                if at and (pass == 2 or at == 1) then add(cmd .. " " .. nm:lower()) end
            end
        end
        return hits
    end
    local want = norm(low)
    for _, c in ipairs(COMMANDS) do if want ~= "" and norm(c):find(want, 1, true) == 1 and c ~= low then add(c) end end
    for pass = 1, 2 do
        for _, m in ipairs(MODULES) do
            if #hits >= CHIPS then break end
            local at = want ~= "" and m.run and not m.secret and not m.icon and m.sec ~= "here" and norm(m.name):find(want, 1, true)
            if at and (pass == 2 or at == 1) then add(m.name:lower()) end
        end
    end
    return hits
end

---------------------------------------------------------------- drawing it
local KINDS = { say = hex("D5DBEA"), out = hex("9FE8C2"), help = hex("A9B4CE"), err = hex("FF8C98") }
local FILTERS = { { "All" }, { "Commands", cmd = true, out = true, help = true }, { "Problems", err = true } }

-- scope: which clicks count ("con" the drop-down one, "ed" the editor's tab)
function live.makeConsole(tree, scope, count)
    local K = { rows = {}, chips = {}, tabs = {}, filter = 1, back = 0 }
    local function txt(s, size, c, face) return ui.text(tree, s, size, c, 0, face or "Regular") end
    local function vbox() return new("/Script/UMG.VerticalBox", tree) end
    local function hbox() return new("/Script/UMG.HorizontalBox", tree) end
    local function hadd(row, w, p) local s = row:AddChildToHorizontalBox(w); s:SetVerticalAlignment(2); if p then s:SetPadding(p) end; return s end
    local function pill(s, run, tip)
        local t = txt(s, 11, hex("D5DBEA"))
        local card = slice(tree, "rr12", hex("FFFFFF", 0.07), pad(12, 0, 12, 1))
        card:SetVerticalAlignment(2); card:SetContent(t)
        local b = ui.clear(tree, sized(tree, nil, 26, card), run, scope)
        return b, card, t
    end
    local function round(icon, run)
        local ov = new("/Script/UMG.Overlay", tree)
        local bg = image(tree, "orb", hex("FFFFFF", 0.08)); over(ov, bg)
        over(ov, sized(tree, 14, 14, image(tree, "is_" .. icon, hex("D5DBEA"))), 2, 2)
        local b = ui.clear(tree, sized(tree, 28, 28, ov), run, scope)
        K.hot = K.hot or {}
        table.insert(K.hot, { b, bg, 0.08, true })
        return b
    end
    local col = vbox()
    K.root = col
    local head = hbox()
    if scope == "con" then
        K.icon = image(tree, "ic_term", theme().accent)
        hadd(head, sized(tree, 24, 24, K.icon), pad(2, 0, 10, 0))
        hadd(head, txt("Console", 17, hex("F4F7FF")), pad(0, 0, 18, 0))
    end
    for i, f in ipairs(FILTERS) do
        local b, card, t = pill(f[1], function() K.filter = i; K.v = nil end)
        hadd(head, b, pad(0, 0, 6, 0))
        K.tabs[i] = { btn = b, card = card, text = t }
    end
    fill(hadd(head, txt("", 9)))
    local cb, cc = pill("Clear", function() DO.clear() end)
    hadd(head, cb, pad(6, 0, 0, 0))
    K.hot = K.hot or {}; table.insert(K.hot, { cb, cc, 0.07 })
    if scope == "con" then hadd(head, round("close", function() live.toggleConsole() end), pad(8, 0, 0, 0)) end
    col:AddChildToVerticalBox(head):SetPadding(pad(0, 0, 0, 8))

    K.scroll = new("/Script/UMG.ScrollBox", tree)
    ui.smoothScroll(K.scroll)
    local list = vbox()
    K.scroll:AddChild(list)
    for i = 1, count do
        local r = { row = hbox() }
        r.time = txt("", 9.5, hex("7F89A6")); hadd(r.row, sized(tree, 62, nil, r.time))
        r.text = txt("", 11.5, KINDS.say); hadd(r.row, r.text)
        r.row:SetVisibility(COLLAPSED)
        list:AddChildToVerticalBox(r.row):SetPadding(pad(4, 1, 4, 1))
        K.rows[i] = r
    end
    local back = slice(tree, "rr12", hex("000000", 0.28), pad(8, 6, 4, 6))
    back:SetContent(K.scroll)
    local bs = col:AddChildToVerticalBox(back)
    bs:SetSize({ SizeRule = 1, Value = 1 })

    local line = hbox()
    for i = 1, CHIPS do
        local c = {}
        c.btn, c.card, c.text = pill("", function() if c.cmd then live.pickChip(K, c.cmd) end end)
        hadd(line, c.btn, pad(0, 0, 6, 0))
        table.insert(K.hot, { c.btn, c.card, 0.07 })
        K.chips[i] = c
    end
    col:AddChildToVerticalBox(line):SetPadding(pad(0, 8, 0, 8))

    local inRow = hbox()
    K.edge = image(tree, "is_right", theme().accent)
    hadd(inRow, sized(tree, 14, 14, K.edge), pad(4, 0, 6, 0))
    local wrap
    wrap, K.box = ui.field(tree, "Type a command, then press Enter", hex("10142A", 0.0), 12.5)
    fill(hadd(inRow, wrap))
    hadd(inRow, round("up", function() live.stepBack(K, 1) end), pad(6, 0, 0, 0))
    hadd(inRow, round("down", function() live.stepBack(K, -1) end), pad(4, 0, 0, 0))
    K.runCard = slice(tree, "rr12", theme().accent, pad(16, 0, 16, 1)); K.runCard:SetVerticalAlignment(2)
    K.runCard:SetContent(txt("Run", 11, hex("0A0D18"), "Bold"))
    hadd(inRow, ui.clear(tree, sized(tree, nil, 28, K.runCard), function() K.run = true end, scope), pad(8, 0, 0, 0))
    local input = slice(tree, "rr16", hex("05070F", 0.6), pad(10, 4, 6, 4))
    input:SetContent(inRow)
    col:AddChildToVerticalBox(input)
    return K
end
local function setBox(K, s) K.box:SetText(FText(s)); K.focus = 2; K.shown = nil end
function live.pickChip(K, cmd) -- complete commands run at once; ones that need a name wait for it
    setBox(K, cmd)
    if cmd:sub(-1) ~= " " then K.run = true end
end
function live.stepBack(K, by)
    if #live.recent == 0 then return end
    K.back = clamp(K.back + by, 0, #live.recent)
    setBox(K, live.recent[K.back] or "")
end

local slide = { x = 0, v = 0 }
function live.buildConsole(tree, canvas)
    local ov = new("/Script/UMG.Overlay", tree)
    ov:SetVisibility(COLLAPSED)
    local card = slice(tree, "rr22", live.look.pop, pad(20, 14, 20, 16))
    over(ov, card)
    local edge = slice(tree, "ro22", theme().accent); edge:SetVisibility(HTI)
    over(ov, edge)
    local sl = canvas:AddChildToCanvas(ov); sl:SetZOrder(8)
    sl:SetAnchors({ Minimum = { X = 0.04, Y = 0 }, Maximum = { X = 0.96, Y = 0 } })
    sl:SetOffsets(pad(0, 18, 0, 430))
    local K = live.makeConsole(tree, "con", 80)
    card:SetContent(K.root)
    K.wrap, K.line = ov, edge
    UI.con = K
end
function live.toggleConsole()
    S.console = not S.console
    if S.console and S.menu then A.setMenu(false); S.cursor = true end -- the menu would cover it
end

local function boxText(box)
    local ok, t = pcall(function() return box:GetText():ToString() end)
    return ok and tostring(t) or ""
end
local function poll(K, pc, pawn, grabKeys)
    if K.focus then -- the box has to be on screen for a moment before it can take the keyboard
        K.focus = K.focus - 1
        if K.focus <= 0 then
            K.focus = nil
            pcall(function() K.box:SetUserFocus(pc) end)
            pcall(function() K.box:SetKeyboardFocus() end)
        end
    end
    local focused = false
    pcall(function() focused = K.box:HasKeyboardFocus() == true end)
    local txt = boxText(K.box)
    -- Enter makes the box let go of the keyboard. Clicking somewhere else does too, and that must not run anything
    local enter = K.hadFocus and not focused and not live.mouseBusy and not A.isDown(pc, "LMB")
    if (K.run or enter) and txt:match("%S") then
        K.back = 0
        K.box:SetText(FText(""))
        live.runCommand(pc, pawn, txt)
        K.focus, K.shown, txt = 2, nil, "" -- ready for the next one
    end
    K.run = nil
    K.hadFocus = focused
    if grabKeys and not focused and not K.focus then K.focus = 3 end
    if txt ~= K.shown then
        K.shown = txt
        local hits = suggest(txt)
        for i, c in ipairs(K.chips) do
            c.cmd = hits[i]
            c.btn:SetVisibility(hits[i] and VISIBLE or COLLAPSED)
            if hits[i] then c.text:SetText(FText(hits[i])) end
        end
    end
    for _, h in ipairs(K.hot) do
        local on = h[1]:IsHovered()
        if on ~= h.on then
            h.on = on
            local c = hex("FFFFFF", on and 0.22 or h[3])
            if h[4] then h[2]:SetColorAndOpacity(c) else h[2]:SetBrushColor(c) end
        end
    end
    if K.toEnd then K.toEnd = K.toEnd - 1; if K.toEnd <= 0 then K.toEnd = nil; K.scroll:ScrollToEnd() end end
    if K.v == live.logV and K.theme == S.theme then return end
    K.v, K.theme = live.logV, S.theme
    local accent = theme().accent
    local f, lines, problems = FILTERS[K.filter], {}, 0
    for _, l in ipairs(live.log) do
        if l[3] == "err" then problems = problems + 1 end
        if K.filter == 1 or f[l[3]] then lines[#lines + 1] = l end
    end
    local first = math.max(0, #lines - #K.rows)
    for i, r in ipairs(K.rows) do
        local l = lines[first + i]
        if l ~= r.line then
            r.line = l
            if l then
                r.time:SetText(FText(l[1])); r.text:SetText(FText((l[3] == "cmd" and ">  " or "") .. l[2]))
                color(r.text, l[3] == "cmd" and accent or KINDS[l[3]] or KINDS.say)
            end
        end
        if (l ~= nil) ~= r.on then r.on = l ~= nil; r.row:SetVisibility(l and VISIBLE or COLLAPSED) end
    end
    for i, t in ipairs(K.tabs) do
        t.card:SetBrushColor(i == K.filter and accent or hex("FFFFFF", 0.07))
        color(t.text, i == K.filter and hex("0A0D18") or hex("D5DBEA"))
    end
    K.tabs[3].text:SetText(FText("Problems" .. (problems > 0 and "  " .. problems or "")))
    K.runCard:SetBrushColor(accent); K.edge:SetColorAndOpacity(accent)
    if K.icon then K.icon:SetColorAndOpacity(accent) end
    K.toEnd = 2
end

local lastT
function live.pollConsole(pc, pawn)
    local K = UI.con
    if not K then return end
    local t = live.rtime or 0
    local dt = clamp(t - (lastT or t), 0, 0.05)
    lastT = t
    local x = ui.spring(slide, S.console and 1 or 0, S.console and 210 or 300, S.console and 0.72 or 1, dt)
    local vis = x > 0.004 or S.console
    if vis ~= K.on then K.on = vis; K.wrap:SetVisibility(vis and VISIBLE or COLLAPSED) end
    if vis and x ~= K.lastX then
        K.lastX = x
        K.wrap:SetRenderTranslation({ X = 0, Y = -470 * (1 - x) })
        K.wrap:SetRenderOpacity(clamp(x * 1.5, 0, 1))
        local a = theme().accent
        K.line:SetBrushColor(rgba(a.R, a.G, a.B, 0.35))
    end
    if S.console then
        if not K.was then K.was, K.focus = true, 2 end
        poll(K, pc, pawn, true)
    else K.was, K.hadFocus = nil, false end
    local E = UI.ed
    if E and E.con and S.editor and E.tab == 2 and E.show.bottom and not S.console then poll(E.con, pc, pawn, false) end
end
end
