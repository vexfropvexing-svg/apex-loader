-- The editor, laid out like Unity: Hierarchy, Scene, Inspector, Project and Console, with arrows you can drag.
-- The camera itself (hold right mouse and fly) is in main.lua; everything you place and click is here.
-- ED holds what both need: cam (camera position), yaw, pitch, sel (selected object), tool 1 move / 2 rotate / 3 scale,
-- placing (asset stuck to the mouse), held (object being carried), hover (mouse is over a panel).
return function(A)
local S, UI, live, ED, OPTIONS, rgba, clamp = A.S, A.UI, A.live, A.ED, A.OPTIONS, A.rgba, A.clamp
local new, color, pad, fill, button, valid, theme = A.new, A.color, A.pad, A.fill, A.button, A.valid, A.theme
local ui = live.ui
local hex, image, slice, sized, over, place = ui.hex, ui.image, ui.slice, ui.sized, ui.over, ui.place
local VISIBLE, COLLAPSED, HTI, SELF_HTI = 0, 1, 3, 4
local function say(m) A.say(m) end
local function isDown(pc, k) return A.isDown(pc, k) end
local function pressed(pc, k) return A.justPressed(pc, k) end

-- Unity's dark colours
local BG, HEAD, BAR, FIELD, BTN, LINE = hex("383838"), hex("282828"), hex("1E1E1E"), hex("242424"), hex("515151"), hex("191919")
local SEL, TEXT, DIM, RED, PLAY = hex("2C5D87"), hex("D8D8D8"), hex("8E8E8E"), hex("7A2E2E"), hex("3A79BB")
local AX = { hex("E8503A"), hex("8BDC4A"), hex("4A8CFF") } -- X red, Y green, Z blue
local HOT = hex("FFE84A")
local TOP, LEFT, RIGHT, BOTTOM, STATUS = 60, 280, 350, 282, 22
local HIER_ROWS, TILE_POOL, DIR_ROWS = 40, 42, 18
local GRID_SIZES = { 10, 25, 50, 100, 200 }
local TOOLS = { { "move", "Move tool  (W)" }, { "rotate", "Rotate tool  (E)" }, { "scale", "Scale tool  (R)" } }
local SHAPE_ICONS = { "cube", "ball", "tube", "cone", "plane" }
local HELP = { "Hold RIGHT mouse and use WASD to fly, Q / E down and up, Shift faster, scroll while holding = speed",
               "Scroll without a button zooms, MIDDLE mouse drags the view, hold Alt + LEFT mouse to circle the selected object",
               "W move, E rotate, R scale: drag the coloured arrows. F jumps to the selected object",
               "Ctrl+Z undo, Ctrl+Y redo, Ctrl+D duplicate, Ctrl+S save, Del delete, G carry, Backspace stops placing",
               "While placing something, R turns it. Arrow keys nudge what's selected" }
live.EDITOR_HELP = HELP

local E, tree -- this level's editor widgets (forgotten together with the rest of the menu)
local slide = { x = 0, v = 0 }
local function parts() return ED.parts end
local function changed() ED.v = (ED.v or 0) + 1 end

---------------------------------------------------------------- small widgets
local function txt(s, size, c, face) return ui.text(tree, s, size or 10, c or TEXT, 0, face or "Regular") end
local function flat(c, p) local b = new("/Script/UMG.Border", tree); b:SetBrushColor(c); b:SetPadding(p or pad(0, 0, 0, 0)); return b end
local function round(c, p) return slice(tree, "rr4", c, p) end
local function hbox() return new("/Script/UMG.HorizontalBox", tree) end
local function vbox() return new("/Script/UMG.VerticalBox", tree) end
local function hadd(row, w, p, v) local s = row:AddChildToHorizontalBox(w); s:SetVerticalAlignment(v or 2); if p then s:SetPadding(p) end; return s end
local function vadd(col, w, p) local s = col:AddChildToVerticalBox(w); if p then s:SetPadding(p) end; return s end
local function stretch(slot) slot:SetSize({ SizeRule = 1, Value = 1 }) return slot end
local function btn(content, run, tip, c, p, h)
    local b = button(tree, content, run, "ed")
    live.roundButton(b, 4)
    b:SetBackgroundColor(c or BTN)
    pcall(function()
        local s = b:GetChildAt(0).Slot
        s:SetPadding(p or pad(8, 2, 8, 2)); s:SetHorizontalAlignment(h or 2); s:SetVerticalAlignment(2)
    end)
    if tip then E.tips[#E.tips + 1] = { b, tip } end
    return b
end
local function iconBtn(name, tip, run, c, w)
    local im = image(tree, "is_" .. name, TEXT)
    local b = btn(sized(tree, 15, 15, im), run, tip, c, pad(0, 0, 0, 0))
    return sized(tree, w or 30, 24, b), b, im
end
local function field(hint, w)
    local wrap, box = ui.field(tree, hint, FIELD, 10)
    E.boxes[#E.boxes + 1] = box
    return sized(tree, w, 22, wrap), box
end
local function show(w, on, how) w:SetVisibility(on and (how or VISIBLE) or COLLAPSED) end
local function setText(t, s) -- only when it's different: text is the slow part
    if t.s ~= s then t.s = s; t.w:SetText(FText(s)) end
end
local function T(w) return { w = w } end

---------------------------------------------------------------- the asset browser
local browse = { path = nil, page = 1, search = "", view = {}, dirty = true }
local catalog -- nil = not loaded yet, false = none for this game
local FOLDER_COL, BP_COL, MESH_COL, CHAR_COL, SHAPE_COL = hex("D9C27A"), hex("6FB3F2"), hex("B8BEC6"), hex("F08A9A"), hex("F2A65A")
local function pretty(file) return (file:gsub("^BP_", ""):gsub("^SM_", ""):gsub("^S_", ""):gsub("_", " ")) end
-- "BlueprintGeneratedClass /Game/X/BP_Y.BP_Y_C" -> "/Game/X/BP_Y" (nil for engine / temporary objects)
function live.catalogPath(full)
    local path = full:match("^%S+ (/[^%.:]+)%.")
    if path and not path:find("^/Engine/") and not path:find("^/Script/") and not path:find("^/Temp/") then return path end
end
-- "B/Game/X/BP_Y" / "M/Game/X/SM_Y" lines for every actor blueprint and 3D model loaded right now
local function runtimeCatalog()
    local lines, seen = {}, {}
    local actor = StaticFindObject("/Script/Engine.Actor")
    local function add(kind, obj)
        local ok, full = pcall(function() return obj:GetFullName() end)
        local path = ok and live.catalogPath(tostring(full))
        if path and not seen[path] then seen[path] = true; lines[#lines + 1] = kind .. path end
    end
    for _, c in ipairs(FindAllOf("BlueprintGeneratedClass") or {}) do
        local isActor = true
        pcall(function() isActor = c:IsChildOf(actor) end)
        if isActor then add("B", c) end
    end
    for _, m in ipairs(FindAllOf("StaticMesh") or {}) do add("M", m) end
    return table.concat(lines, "\n")
end
local function loadCatalog()
    if catalog ~= nil then return catalog end
    catalog = false
    local ok, list = pcall(require, "catalog_" .. tostring(live.chapter))
    local runtime = not ok or type(list) ~= "string"
    if runtime then -- no file list for this chapter (1, 2, other games): use what's loaded in this level
        ok, list = pcall(runtimeCatalog)
        if not ok or list == "" then return catalog end
    end
    local dirs, all = { [""] = { subs = {}, items = {} } }, {}
    local function dir(path)
        if dirs[path] then return dirs[path] end
        local d = { subs = {}, items = {}, path = path }
        dirs[path] = d
        local parent, nm = path:match("^(.*)/([^/]+)$")
        table.insert(dir(parent).subs, { name = nm, folder = path, icon = "folder", col = FOLDER_COL })
        return d
    end
    for line in list:gmatch("[^\r\n]+") do
        local kind, path = line:sub(1, 1), line:sub(2)
        local folder, file = path:match("^(.*)/([^/]+)$")
        if folder and (kind == "B" or kind == "M") then
            local nm = pretty(file)
            local it = kind == "B" and { name = nm, icon = "cube", col = BP_COL, asset = { kind = "spawn", entry = { nm, path } } }
                or { name = nm, icon = "cube", col = MESH_COL, asset = { kind = "mesh", path = path, name = nm } }
            it.low = nm:lower()
            table.insert(dir(folder).items, it); table.insert(all, it)
        end
    end
    local function byName(a, b) return a.name:lower() < b.name:lower() end
    for _, d in pairs(dirs) do table.sort(d.subs, byName); table.sort(d.items, byName) end
    catalog = { dirs = dirs, all = all, runtime = runtime }
    return catalog
end
local shapeItems, spawnItems
local function baseItems()
    if not shapeItems then
        shapeItems, spawnItems = {}, {}
        for i, nm in ipairs(OPTIONS.partShape.labels) do
            table.insert(shapeItems, { name = nm, low = nm:lower(), icon = SHAPE_ICONS[i], col = SHAPE_COL, asset = { kind = "shape", shape = i } })
        end
        for _, e in ipairs(A.spawnList()) do
            table.insert(spawnItems, { name = e[1], low = e[1]:lower(), icon = "11", col = CHAR_COL, asset = { kind = "spawn", entry = e } })
        end
    end
    return shapeItems, spawnItems
end
local function go(path)
    browse.path, browse.page, browse.dirty = path, 1, true
    if browse.search ~= "" then browse.search = ""; E.lastSearch = ""; pcall(function() E.search:SetText(FText("")) end) end
end
local function goUp()
    local p = browse.path
    if p == nil then return end
    if p == "" or p:sub(1, 1) == "#" then go(nil) else go(p:match("^(.*)/[^/]+$")) end
end
local function buildView()
    local shapes, spawns = baseItems()
    local cat = loadCatalog()
    local view, title = {}, "Assets"
    if browse.search ~= "" then
        title = "Search:  " .. browse.search
        local function scan(list)
            for _, it in ipairs(list) do
                if #view >= 900 then return end
                if it.low:find(browse.search, 1, true) then table.insert(view, it) end
            end
        end
        scan(shapes); scan(spawns)
        if cat then scan(cat.all) end
    elseif browse.path == nil then
        view = { { name = "3D Objects", folder = "#shapes", icon = "folder", col = SHAPE_COL },
                 { name = "Characters", folder = "#spawns", icon = "folder", col = CHAR_COL } }
        if cat then table.insert(view, { name = cat.runtime and "In this level" or "Game files", folder = "", icon = "folder", col = FOLDER_COL }) end
    elseif browse.path == "#shapes" then title, view = "Assets  >  3D Objects", shapes
    elseif browse.path == "#spawns" then title, view = "Assets  >  Characters", spawns
    else
        local d = cat and cat.dirs[browse.path]
        title = "Assets" .. browse.path:gsub("/", "  >  ")
        if browse.path == "" then title = "Assets  >  " .. (cat and cat.runtime and "In this level" or "Game files") end
        if d then
            for _, f in ipairs(d.subs) do table.insert(view, f) end
            for _, it in ipairs(d.items) do table.insert(view, it) end
        end
    end
    browse.view, browse.title = view, title
    browse.pages = math.max(1, math.ceil(#view / TILE_POOL))
    browse.page = math.min(browse.page, browse.pages)
end
local function pick(it)
    if not it then return end
    if it.folder then go(it.folder); return end
    if ED.placing == it.asset then ED.placing = nil -- click it again to put it away
    else
        ED.placing = it.asset
        if it.asset.kind == "shape" then S.partShape = it.asset.shape end
    end
    changed()
end
local function setIcon(im, holder, name, c)
    if holder.icon ~= name then
        holder.icon = name
        local t = ui.T("ic_" .. name)
        if t then im:SetBrushFromTexture(t, false) end
    end
    im:SetColorAndOpacity(c)
end
local function showBrowser()
    buildView()
    browse.dirty = false
    local first = (browse.page - 1) * TILE_POOL
    for i, t in ipairs(E.tiles) do
        local it = browse.view[first + i]
        t.item = it
        show(t.box, it ~= nil)
        if it then
            setIcon(t.im, t, it.icon, it.col)
            local nm = it.name
            setText(t.name, #nm > 14 and (nm:sub(1, 13) .. "..") or nm)
        end
    end
    -- folders on the left: the three roots, then what's inside the folder you're in
    local cat = catalog
    local rows = { { "Assets", nil, 0 }, { "3D Objects", "#shapes", 1 }, { "Characters", "#spawns", 1 } }
    if cat then
        rows[#rows + 1] = { cat.runtime and "In this level" or "Game files", "", 1 }
        if browse.path and browse.path:sub(1, 1) ~= "#" then
            local depth, walk = 2, ""
            for piece in browse.path:gmatch("/([^/]+)") do
                walk = walk .. "/" .. piece
                rows[#rows + 1] = { piece, walk, math.min(depth, 6) }; depth = depth + 1
            end
            for _, f in ipairs((cat.dirs[browse.path] or { subs = {} }).subs) do rows[#rows + 1] = { f.name, f.folder, math.min(depth, 6) } end
        end
    end
    for i, r in ipairs(E.dirs) do
        local d = rows[i]
        r.dir = d
        show(r.btn, d ~= nil)
        if d then
            setText(r.text, d[1])
            r.gap:SetWidthOverride(4 + d[3] * 11)
            r.btn:SetBackgroundColor(d[2] == browse.path and SEL or BG)
        end
    end
    setText(E.pathT, browse.title)
    setText(E.pageT, #browse.view .. " items    " .. browse.page .. " / " .. browse.pages)
    changed()
end

---------------------------------------------------------------- objects
local FIELDS = { "x", "y", "z", "yaw", "pitch", "roll", "size", "kx", "ky", "kz" }
local function snapOf(r) local h = {}; for _, k in ipairs(FIELDS) do h[k] = r[k] end; return h end
local function apply(r)
    if not r.actor:IsValid() then return end
    r.actor:K2_SetActorLocationAndRotation({ X = r.x, Y = r.y, Z = r.z }, { Pitch = r.pitch or 0, Yaw = r.yaw or 0, Roll = r.roll or 0 }, false, {}, true)
    local sz = r.size or 1
    r.actor:SetActorScale3D({ X = sz * (r.kx or 1), Y = sz * (r.ky or 1), Z = sz * (r.kz or 1) })
    changed()
end
local function snap(v) return S.grid and math.floor(v / live.grid + 0.5) * live.grid or v end
local function opt(name) return OPTIONS[name].values[S[name]] end
local function setHidden(r, on) if r.actor:IsValid() then r.actor:SetActorHiddenInGame(on) end end

-- what an asset is: { kind = "shape", shape, color } | { kind = "mesh", path, name } | { kind = "spawn", entry }
local function makeActor(pc, asset, at, yaw, size)
    if asset.kind == "shape" then return A.makePart(pc, at, yaw, false, asset.shape, asset.color or S.partColor, size) end
    if asset.kind == "mesh" then return A.makePart(pc, at, yaw, false, nil, nil, size, asset.path) end
    return A.spawnEntry(pc, asset.entry, at, nil)
end
local function makeObject(pc, asset, at, yaw, size, more)
    local a, err = makeActor(pc, asset, at, yaw, size)
    if not a then if err then say(err) end; return nil end
    local r = { actor = a, asset = asset, name = asset.kind == "shape" and OPTIONS.partShape.labels[asset.shape] or asset.name or asset.entry[1],
                x = at.X, y = at.Y, z = at.Z, yaw = yaw or 0, size = size or 1 }
    for k, v in pairs(more or {}) do r[k] = v end
    if asset.kind == "spawn" or more then pcall(apply, r) end -- turn / size it like the preview showed
    if S.partPhysics and asset.kind ~= "spawn" then
        r.physics = true
        pcall(function() a.StaticMeshComponent:SetSimulatePhysics(true) end)
    end
    table.insert(parts(), r)
    changed()
    return r
end
local function removeRecord(r)
    for i, p in ipairs(parts()) do if p == r then table.remove(parts(), i); break end end
    if ED.held == r then ED.held = nil end
    if ED.sel == r then ED.sel = nil end
    if r.actor:IsValid() then r.actor:K2_DestroyActor() end
    changed()
end
local function select(r) if ED.sel ~= r then ED.sel = r; ED.drag = nil; changed() end end
live.selectObj = select

-- undo and redo: undoing something gives back the way to redo it
live.history, live.redone = {}, {}
local function pushUndo(h)
    table.insert(live.history, h)
    if #live.history > 200 then table.remove(live.history, 1) end
    live.redone = {}
end
local function revert(pc, h)
    local r = h.rec
    if h.type == "add" then
        removeRecord(r)
        return { type = "del", rec = r }, "removed " .. (r.name or "object")
    elseif h.type == "del" then -- the same record gets a new body, so older undo steps still know it
        if not r.asset then return nil, "this one can't come back" end
        local a = makeActor(pc, r.asset, { X = r.x, Y = r.y, Z = r.z }, r.yaw, r.size)
        if not a then return nil, "couldn't bring it back" end
        r.actor = a
        table.insert(parts(), r)
        apply(r); select(r)
        if r.off then setHidden(r, true) end
        if r.physics then pcall(function() a.StaticMeshComponent:SetSimulatePhysics(true) end) end
        return { type = "add", rec = r }, "brought back " .. r.name
    elseif r.actor:IsValid() then
        local now = snapOf(r)
        for _, k in ipairs(FIELDS) do r[k] = h.was[k] end
        apply(r)
        return { type = "move", rec = r, was = now }, "moved back"
    end
end
function live.undo(pc)
    local h = table.remove(live.history)
    if not h then say("Nothing to undo"); return end
    local back, what = revert(pc, h)
    if back then table.insert(live.redone, back) end
    if what then say("Undo: " .. what) end
end
function live.redo(pc)
    local h = table.remove(live.redone)
    if not h then say("Nothing to redo"); return end
    local back = revert(pc, h)
    if back then table.insert(live.history, back) end
    say("Redo")
end
function live.pushAdd(r) pushUndo({ type = "add", rec = r }) end

-- scenes: everything you built, saved to a file per chapter (3 slots)
function live.sceneFile(slot) return A.MOD_DIR .. "scene_" .. (live.chapter or "game") .. "_" .. slot .. ".txt" end
function live.saveScene(slot)
    local ok, n = pcall(function()
        local f = assert(io.open(live.sceneFile(slot), "w"))
        local n = 0
        for _, r in ipairs(parts()) do
            local a = r.asset
            if a and r.x and r.actor:IsValid() then
                local p1, p2
                if a.kind == "shape" then p1, p2 = a.shape, a.color or 1
                elseif a.kind == "mesh" then p1, p2 = a.path, a.name
                else p1, p2 = a.entry[2], a.entry[1] end
                f:write(string.format("%s|%s|%s|%.1f|%.1f|%.1f|%.1f|%.3f|%.1f|%.1f|%.3f|%.3f|%.3f|%s\n", a.kind, p1, p2, r.x, r.y, r.z,
                    r.yaw or 0, r.size or 1, r.pitch or 0, r.roll or 0, r.kx or 1, r.ky or 1, r.kz or 1, (r.name or ""):gsub("|", "")))
                n = n + 1
            end
        end
        f:close()
        return n
    end)
    say(ok and ("Scene " .. slot .. " saved (" .. n .. " objects)") or "Couldn't save the scene")
end
function live.loadScene(pc, slot)
    local f = io.open(live.sceneFile(slot), "r")
    if not f then say("Scene " .. slot .. " is empty"); return end
    local n = 0
    for line in f:lines() do
        local v = {}
        for piece in (line .. "|"):gmatch("([^|]*)|") do v[#v + 1] = piece end
        local x, y, z = tonumber(v[4]), tonumber(v[5]), tonumber(v[6])
        if x and y and z then
            local kind, asset = v[1], nil
            if kind == "shape" then asset = { kind = "shape", shape = tonumber(v[2]) or 1, color = tonumber(v[3]) or 1 }
            elseif kind == "mesh" then asset = { kind = "mesh", path = v[2], name = v[3] }
            else asset = { kind = "spawn", entry = { v[3], v[2] } } end
            local r = makeObject(pc, asset, { X = x, Y = y, Z = z }, tonumber(v[7]) or 0, tonumber(v[8]) or 1,
                { pitch = tonumber(v[9]), roll = tonumber(v[10]), kx = tonumber(v[11]), ky = tonumber(v[12]), kz = tonumber(v[13]),
                  name = v[14] and v[14] ~= "" and v[14] or nil })
            if r then live.pushAdd(r); n = n + 1 end
        end
    end
    f:close()
    say("Scene " .. slot .. " loaded (" .. n .. " objects)")
end

---------------------------------------------------------------- the mouse in the world
local function mouse(pc) -- in screen pixels
    local a, b = {}, {}
    local ok = pcall(function() pc:GetMousePosition(a, b) end)
    local x, y = ok and tonumber(a.LocationX), ok and tonumber(b.LocationY)
    if x and y then return x, y end
end
-- the line from the camera through the mouse pointer (or the middle of the screen while looking around)
local function mouseRay(pc)
    if S.cursor then
        local ok, o, d = pcall(function()
            local wl, wd = {}, {}
            if ED.center then -- the middle of the Scene view, not of the whole screen
                local sh, k = E.show, live.vs or 1
                pc:DeprojectScreenPositionToWorld(((sh.left and LEFT or 0) + (live.vw or 1920) - (sh.right and RIGHT or 0)) / 2 * k,
                    (TOP + (live.vh or 1080) - (sh.bottom and BOTTOM or 0) - STATUS) / 2 * k, wl, wd)
            else pc:DeprojectMousePositionToWorld(wl, wd) end
            local function nums(t)
                local v = (type(t.X) == "number" and t) or t.WorldLocation or t.WorldDirection
                if v and type(v.X) == "number" and type(v.Y) == "number" and type(v.Z) == "number" then return { X = v.X, Y = v.Y, Z = v.Z } end
            end
            return nums(wl), nums(wd)
        end)
        if ok and o and d then return o, d end
    end
    local p, y = math.rad(ED.pitch), math.rad(ED.yaw)
    return ED.cam, { X = math.cos(p) * math.cos(y), Y = math.cos(p) * math.sin(y), Z = math.sin(p) }
end
function live.mouseDir(pc) local _, d = mouseRay(pc); return d end -- scrolling zooms this way
local function placePoint(pc, lift)
    local o, d = mouseRay(pc)
    local hit = A.trace(pc, o, { X = o.X + d.X * 20000, Y = o.Y + d.Y * 20000, Z = o.Z + d.Z * 20000 })
    if hit and ED.center and (hit.X - o.X) ^ 2 + (hit.Y - o.Y) ^ 2 + (hit.Z - o.Z) ^ 2 > S.editDist ^ 2 then hit = nil end -- a new object stays close enough to see
    local at = hit or { X = o.X + d.X * S.editDist, Y = o.Y + d.Y * S.editDist, Z = o.Z + d.Z * S.editDist }
    return { X = snap(at.X), Y = snap(at.Y), Z = (hit and at.Z + lift) or snap(at.Z) }
end
local function pickAt(pc) -- the placed object closest to the pointer line
    local o, d = mouseRay(pc)
    local best, bestD
    for _, r in ipairs(parts()) do
        if r.x and not r.off and r.actor:IsValid() then
            local vx, vy, vz = r.x - o.X, r.y - o.Y, r.z - o.Z
            local t = vx * d.X + vy * d.Y + vz * d.Z
            if t > 0 then
                local dx, dy, dz = vx - d.X * t, vy - d.Y * t, vz - d.Z * t
                local dist = math.sqrt(dx * dx + dy * dy + dz * dz) / math.max(1, t / 1500) -- far away things are easier to hit
                if dist < math.max(80 * (r.size or 1), r.reach or 0) and (not bestD or t < bestD) then best, bestD = r, t end
            end
        end
    end
    return best
end
local function project(pc, x, y, z) -- a point in the world -> where it is on the menu's canvas
    local o = {}
    local ok, seen = pcall(function() return pc:ProjectWorldLocationToScreen({ X = x, Y = y, Z = z }, o, false) end)
    if not (ok and seen) then return nil end
    local s = type(o.X) == "number" and o or o.ScreenLocation
    if not s or type(s.X) ~= "number" or type(s.Y) ~= "number" then return nil end
    local k = live.vs or 1
    return s.X / k, s.Y / k
end

---------------------------------------------------------------- placing and carrying
local ghost, ghostKey
local function clearGhost()
    if ghost and ghost:IsValid() then
        pcall(function() if valid(ghost.Controller) then ghost.Controller:K2_DestroyActor() end end) -- a preview character's brain
        ghost:K2_DestroyActor()
    end
    ghost, ghostKey = nil, nil
end
local function drop()
    local r = ED.held
    ED.held = nil
    if r and r.actor:IsValid() then pcall(function() r.actor:SetActorEnableCollision(true) end) end
    changed()
end
local function carry(r)
    ED.held, ED.placing = r, nil
    pushUndo({ type = "move", rec = r, was = snapOf(r) })
    pcall(function() r.actor:SetActorEnableCollision(false) end) -- or the pointer would hit the thing you're carrying
    changed()
end
local function placeAsset(pc, at)
    local asset = ED.placing
    if asset.kind == "shape" then asset = { kind = "shape", shape = asset.shape, color = S.partColor } end
    local size = asset.kind == "spawn" and 1 or asset.kind == "mesh" and live.meshSize or opt("partSize")
    local r = makeObject(pc, asset, at, S.editYaw, size)
    if r then live.pushAdd(r) end
    return r
end
function live.resetEditorWorld() -- a new level: everything placed went with the old one
    ghost, ghostKey = nil, nil
    ED.sel, ED.held, ED.placing, ED.drag = nil, nil, nil, nil
    live.history, live.redone = {}, {}
    changed()
end

-- buttons and keys ask for these through ED.action
local function doAction(pc, act)
    local r = ED.sel
    if not r or not r.actor:IsValid() or not r.x then say("Select something first"); return end
    local step = S.grid and live.grid or 25
    if act == "focus" then
        local reach = math.max(180, (r.reach or 60 * (r.size or 1)) * 3.2)
        local p, y = math.rad(ED.pitch), math.rad(ED.yaw)
        live.focusTo = { X = r.x - math.cos(p) * math.cos(y) * reach, Y = r.y - math.cos(p) * math.sin(y) * reach, Z = r.z - math.sin(p) * reach }
    elseif act == "dup" then
        if not r.asset then say("This one can't be duplicated"); return end
        local copy = makeObject(pc, r.asset, { X = r.x + step * 2, Y = r.y, Z = r.z }, r.yaw or 0, r.size,
            { pitch = r.pitch, roll = r.roll, kx = r.kx, ky = r.ky, kz = r.kz, name = r.name })
        if copy then live.pushAdd(copy); select(copy); say("Duplicated " .. r.name) end
    elseif act == "del" then
        pushUndo({ type = "del", rec = r })
        removeRecord(r); say("Deleted " .. (r.name or "object"))
    elseif act == "physics" then
        r.physics = not r.physics
        pcall(function() r.actor.StaticMeshComponent:SetSimulatePhysics(r.physics) end)
        changed()
    elseif act == "collide" then
        r.ghosted = not r.ghosted
        r.actor:SetActorEnableCollision(not r.ghosted)
        changed()
    elseif act == "hide" then r.off = not r.off; setHidden(r, r.off); changed()
    elseif act == "grab" then carry(r); say("Carrying " .. r.name .. " - left click to drop it")
    elseif act == "reset" then
        pushUndo({ type = "move", rec = r, was = snapOf(r) })
        r.yaw, r.pitch, r.roll, r.size, r.kx, r.ky, r.kz = 0, 0, 0, 1, 1, 1, 1
        apply(r)
    elseif act:sub(1, 5) == "color" and r.asset and r.asset.kind == "shape" then
        local c = tonumber(act:sub(6))
        r.asset = { kind = "shape", shape = r.asset.shape, color = c }
        A.tintPart(r.actor, c); changed()
    end
end

---------------------------------------------------------------- the arrows
local AXES = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } }
local function line(im, slot, x1, y1, x2, y2, w)
    local dx, dy = x2 - x1, y2 - y1
    slot:SetPosition({ X = x1, Y = y1 })
    slot:SetSize({ X = math.max(1, math.sqrt(dx * dx + dy * dy)), Y = w })
    im:SetRenderTransformAngle(math.deg(math.atan2 and math.atan2(dy, dx) or math.atan(dy, dx)))
end
local function segDist(px, py, x1, y1, x2, y2)
    local dx, dy = x2 - x1, y2 - y1
    local t = clamp(((px - x1) * dx + (py - y1) * dy) / math.max(1, dx * dx + dy * dy), 0.12, 1.08)
    return math.sqrt((px - x1 - dx * t) ^ 2 + (py - y1 - dy * t) ^ 2)
end
-- how far along an axis through the object the mouse is pointing (closest points of two lines)
local function alongAxis(pc, r, a)
    local o, d = mouseRay(pc)
    local wx, wy, wz = r.x - o.X, r.y - o.Y, r.z - o.Z
    local b = a[1] * d.X + a[2] * d.Y + a[3] * d.Z
    local e, f = d.X * wx + d.Y * wy + d.Z * wz, a[1] * wx + a[2] * wy + a[3] * wz
    local n = 1 - b * b
    if n < 0.0005 then return nil end -- looking straight along it
    return (b * e - f) / n
end
local function gizmo(pc)
    local G = E.gz
    local r = ED.sel
    local on = r and r.x and r.actor:IsValid() and not ED.held and not ED.placing and not r.off
    local x0, y0
    if on then x0, y0 = project(pc, r.x, r.y, r.z) end
    if (x0 ~= nil) ~= G.on then G.on = x0 ~= nil; show(G.root, G.on, HTI) end
    ED.hotAxis = nil
    if not x0 then return end
    -- orange frame around it, like Unity's outline
    pcall(function()
        local o, ext = {}, {}
        r.actor:GetActorBounds(false, o, ext, false)
        local x1, y1, x2, y2, seen = 1e9, 1e9, -1e9, -1e9, 0
        r.reach = math.min(4000, math.sqrt(ext.X ^ 2 + ext.Y ^ 2 + ext.Z ^ 2))
        for i = 0, 7 do
            local px, py = project(pc, o.X + (i % 2 * 2 - 1) * ext.X, o.Y + (math.floor(i / 2) % 2 * 2 - 1) * ext.Y, o.Z + (math.floor(i / 4) * 2 - 1) * ext.Z)
            if px then seen = seen + 1; x1, y1, x2, y2 = math.min(x1, px), math.min(y1, py), math.max(x2, px), math.max(y2, py) end
        end
        local ok = seen == 8
        if ok ~= G.framed then G.framed = ok; show(G.frame, ok, HTI) end
        if ok then G.frameSlot:SetPosition({ X = x1 - 4, Y = y1 - 4 }); G.frameSlot:SetSize({ X = x2 - x1 + 8, Y = y2 - y1 + 8 }) end
    end)
    local dist = math.sqrt((r.x - ED.cam.X) ^ 2 + (r.y - ED.cam.Y) ^ 2 + (r.z - ED.cam.Z) ^ 2)
    local mx, my = mouse(pc)
    if mx then mx, my = mx / (live.vs or 1), my / (live.vs or 1) end
    local grab = ED.drag and ED.drag.what
    local best, bestD = nil, 13
    local rot = ED.tool == 2
    for i, a in ipairs(AXES) do
        local L = dist * 0.17
        local x, y = project(pc, r.x + a[1] * L, r.y + a[2] * L, r.z + a[3] * L)
        local g = G.axis[i]
        local vis = x ~= nil and not rot
        if vis ~= g.on then g.on = vis; show(g.line, vis, HTI); show(g.tip, vis, HTI) end
        if vis then
            line(g.line, g.slot, x0, y0, x, y, (grab == i or G.hot == i) and 5 or 3.5)
            g.tipSlot:SetPosition({ X = x, Y = y })
            g.tip:SetRenderTransformAngle(math.deg(math.atan2 and math.atan2(y - y0, x - x0) or math.atan(y - y0, x - x0)))
            if mx and not grab then local q = segDist(mx, my, x0, y0, x, y); if q < bestD then best, bestD = i, q end end
        end
    end
    if mx and not grab then
        local q = math.sqrt((mx - x0) ^ 2 + (my - y0) ^ 2)
        if rot then if math.abs(q - 62) < 16 then best = "ring" end elseif q < 12 then best = "hub" end
    end
    G.hubSlot:SetPosition({ X = x0, Y = y0 }); G.ringSlot:SetPosition({ X = x0, Y = y0 })
    local hot = grab or (not ED.hover and best) or nil
    if hot ~= G.hot or ED.tool ~= G.tool then
        G.hot = hot
        for i, g in ipairs(G.axis) do local c = hot == i and HOT or AX[i]; g.line:SetBrushColor(c); g.tip:SetColorAndOpacity(c) end
        G.hub:SetBrushColor(hot == "hub" and HOT or hex("F2F2F2", 0.9)); G.ring:SetColorAndOpacity(hot == "ring" and HOT or AX[3])
        if ED.tool ~= G.tool then
            G.tool = ED.tool
            show(G.ring, rot, HTI); show(G.hub, not rot, HTI)
            for _, g in ipairs(G.axis) do local t = ui.T(ED.tool == 3 and "rr4" or "tri"); if t then g.tip:SetBrushFromTexture(t, false) end end
        end
    end
    ED.hotAxis = hot
end
local function startDrag(pc)
    local r, what = ED.sel, ED.hotAxis
    if what == "hub" and ED.tool == 1 then carry(r); ED.held.release = true; return end -- let go of the mouse to drop it
    local mx, my = mouse(pc)
    local d = { what = what, was = snapOf(r), mx = mx, my = my, from = type(what) == "number" and alongAxis(pc, r, AXES[what]) }
    if type(what) == "number" and not d.from then return end
    ED.drag = d
end
local AXIS_KEY, STRETCH_KEY = { "x", "y", "z" }, { "kx", "ky", "kz" }
local function drag(pc)
    local d, r = ED.drag, ED.sel
    if not r or not r.actor:IsValid() then ED.drag = nil; return end
    if not isDown(pc, "LMB") then
        ED.drag = nil
        if d.moved then pushUndo({ type = "move", rec = r, was = d.was }) end
        changed(); return
    end
    local mx, my = mouse(pc)
    if not mx or not d.mx then return end
    if d.what == "ring" then
        local yaw = d.was.yaw + (mx - d.mx) * 0.6
        if S.grid then yaw = math.floor(yaw / 15 + 0.5) * 15 end
        r.yaw = yaw % 360
    elseif d.what == "hub" then r.size = clamp(d.was.size * math.exp((mx - d.mx + d.my - my) * 0.006), 0.02, 60)
    else
        -- measured from where it was when you grabbed it, so it never drifts
        local now = alongAxis(pc, { x = d.was.x, y = d.was.y, z = d.was.z }, AXES[d.what])
        if not now then return end
        if ED.tool == 3 then
            local reach = math.max(20, math.abs(d.from))
            r[STRETCH_KEY[d.what]] = clamp((d.was[STRETCH_KEY[d.what]] or 1) * clamp(1 + (now - d.from) / reach, 0.05, 50), 0.02, 60)
        else
            local k = AXIS_KEY[d.what]
            local v = d.was[k] + now - d.from
            if S.grid then v = d.was[k] + math.floor((now - d.from) / live.grid + 0.5) * live.grid end
            if math.abs(now - d.from) < 50000 then r[k] = v end
        end
    end
    d.moved = true
    apply(r)
end

---------------------------------------------------------------- the panels
local function cycleGrid()
    if not S.grid then S.grid, live.grid = true, GRID_SIZES[1]
    else
        local nxt
        for i, g in ipairs(GRID_SIZES) do if g == live.grid then nxt = GRID_SIZES[i + 1] end end
        if nxt then live.grid = nxt else S.grid = false end
    end
    changed()
end
local function tabs(names, onTab) -- the strip on top of a panel; the open tab has the theme's colour above it
    local strip = flat(HEAD, pad(3, 2, 3, 0))
    local row = hbox()
    strip:SetContent(row)
    local out = {}
    for i, n in ipairs(names) do
        local col = vbox()
        local top = flat(theme().accent)
        vadd(col, sized(tree, nil, 2, top))
        local inner = hbox()
        hadd(inner, sized(tree, 12, 12, image(tree, "is_" .. n[2], TEXT)), pad(0, 0, 6, 0))
        local t = txt(n[1], 10)
        hadd(inner, t)
        local b = btn(inner, function() if onTab then onTab(i) end end, nil, BG, pad(9, 3, 12, 4))
        vadd(col, b)
        row:AddChildToHorizontalBox(col):SetPadding(pad(0, 0, 2, 0))
        out[i] = { top = top, btn = b }
        E.accents[#E.accents + 1] = top
    end
    local gap = hadd(row, txt("", 9)); stretch(gap)
    return strip, row, out
end
local function dock(canvas, names, onTab)
    local p = flat(LINE, pad(1, 1, 1, 1))
    p:SetVisibility(COLLAPSED)
    local slot = canvas:AddChildToCanvas(p)
    local col = vbox()
    p:SetContent(col)
    local strip, row, list = tabs(names, onTab)
    vadd(col, strip)
    local body = flat(BG)
    local s = stretch(vadd(col, body)); s:SetVerticalAlignment(0)
    return p, slot, body, list, row
end
local function component(parent, icon, name) -- an Inspector section header
    local h = flat(hex("3E3E3E"), pad(8, 5, 8, 5))
    local row = hbox()
    hadd(row, sized(tree, 13, 13, image(tree, "is_" .. icon, TEXT)), pad(0, 0, 8, 0))
    hadd(row, txt(name, 10.5, TEXT, "Bold"))
    h:SetContent(row)
    vadd(parent, sized(tree, nil, 1, flat(LINE)), pad(0, 8, 0, 0))
    vadd(parent, h)
    vadd(parent, sized(tree, nil, 1, flat(LINE)), pad(0, 0, 0, 5))
end

local function buildMenus(canvas)
    local function create(i) return function() live.create = i end end
    local MENUS = {
        { "File", { { "New Scene", "", function() live.ask({ title = "Start a new scene?", sub = "Everything you placed disappears.\nSaved scenes stay.", yes = "New scene", danger = true, run = function() S.clearParts = true end }) end },
            { "Save Scene", "Ctrl+S", function() live.request = "save" .. live.sceneSlot end },
            { "Open Scene", "", function() live.request = "load" .. live.sceneSlot end },
            { "Use scene slot 1", "", function() live.sceneSlot = 1; changed() end }, { "Use scene slot 2", "", function() live.sceneSlot = 2; changed() end },
            { "Use scene slot 3", "", function() live.sceneSlot = 3; changed() end },
            { "Exit Editor", "", function() S.editor = false end } } },
        { "Edit", { { "Undo", "Ctrl+Z", function() S.undoPart = true end }, { "Redo", "Ctrl+Y", function() live.redoReq = true end },
            { "Duplicate", "Ctrl+D", function() ED.action = "dup" end }, { "Delete", "Del", function() ED.action = "del" end },
            { "Frame Selected", "F", function() ED.action = "focus" end }, { "Carry", "G", function() ED.action = "grab" end },
            { "Grid Snapping", "", cycleGrid } } },
        { "GameObject", { { "Cube", "", create(1) }, { "Sphere", "", create(2) }, { "Cylinder", "", create(3) }, { "Cone", "", create(4) }, { "Plane", "", create(5) },
            { "Characters...", "", function() E.show.bottom, E.tab = true, 1; go("#spawns"); changed() end },
            { "Physics on new objects", "", function() S.partPhysics = not S.partPhysics end } } },
        { "Window", { { "Hierarchy", "", function() E.show.left = not E.show.left; changed() end }, { "Inspector", "", function() E.show.right = not E.show.right; changed() end },
            { "Project", "", function() E.show.bottom, E.tab = not (E.show.bottom and E.tab == 1), 1; changed() end },
            { "Console", "", function() E.show.bottom, E.tab = not (E.show.bottom and E.tab == 2), 2; changed() end },
            { "Only the scene", "", function() E.show = {}; changed() end },
            { "Reset Layout", "", function() E.show = { left = true, right = true, bottom = true }; E.tab = 1; changed() end } } },
        { "Help", { { "Show the controls", "", function()
            for _, l in ipairs(HELP) do live.addLog(l, "help") end
            E.show.bottom, E.tab = true, 2; changed()
        end } } },
    }
    E.menu = flat(BAR, pad(4, 1, 8, 1))
    E.menuSlot = canvas:AddChildToCanvas(E.menu)
    local row = hbox()
    E.menu:SetContent(row)
    E.drop = slice(tree, "rr8", hex("2B2B2B"), pad(4, 5, 4, 5))
    E.drop:SetVisibility(COLLAPSED)
    E.dropSlot = canvas:AddChildToCanvas(E.drop); E.dropSlot:SetZOrder(4); E.dropSlot:SetAutoSize(true)
    local list = vbox()
    E.drop:SetContent(list)
    E.dropRows, E.dropItems = {}, {}
    function E.closeMenu() E.openMenu = nil; E.drop:SetVisibility(COLLAPSED) end
    for k = 1, 8 do
        local r = hbox()
        local t, key = txt("", 10), txt("", 9, DIM)
        hadd(r, sized(tree, 170, nil, t)); hadd(r, sized(tree, 46, nil, key))
        local b = btn(r, function() local it = E.dropItems[k]; E.closeMenu(); if it then it[3]() end end, nil, hex("2B2B2B"), pad(8, 3, 8, 3), 0)
        vadd(list, b)
        E.dropRows[k] = { btn = b, text = t, key = key }
    end
    E.logo = image(tree, "is_7", theme().accent)
    hadd(row, sized(tree, 14, 14, E.logo), pad(6, 0, 6, 0))
    local x = 30
    for i, m in ipairs(MENUS) do
        local w = #m[1] * 7 + 18
        local at = x
        x = x + w
        hadd(row, sized(tree, w, 22, btn(txt(m[1], 10), function()
            if E.openMenu == i then E.closeMenu(); return end
            E.openMenu, E.dropItems = i, m[2]
            for k, r in ipairs(E.dropRows) do
                local it = m[2][k]
                show(r.btn, it ~= nil)
                if it then r.text:SetText(FText(it[1])); r.key:SetText(FText(it[2])) end
            end
            E.dropSlot:SetPosition({ X = at, Y = 24 })
            E.dropT = live.clock
            E.drop:SetVisibility(VISIBLE)
        end, nil, BAR, pad(0, 0, 0, 0))))
    end
    stretch(hadd(row, txt("", 9)))
    E.title = T(txt("", 9.5, DIM))
    hadd(row, E.title.w)
end
local function buildToolbar(canvas)
    E.bar = flat(HEAD, pad(8, 5, 8, 5))
    E.barSlot = canvas:AddChildToCanvas(E.bar)
    local ov = new("/Script/UMG.Overlay", tree)
    E.bar:SetContent(ov)
    local l, m, r = hbox(), hbox(), hbox()
    over(ov, l, 1, 2); over(ov, m, 2, 2); over(ov, r, 3, 2)
    E.tools = {}
    for i, t in ipairs(TOOLS) do
        local w, b, im = iconBtn(t[1], t[2], function() ED.tool = i; changed() end)
        hadd(l, w, pad(0, 0, 2, 0))
        E.tools[i] = { b, im }
    end
    local function wide(tip, run)
        local t = T(txt("", 10))
        local b = btn(t.w, run, tip, BTN, pad(10, 0, 10, 0))
        hadd(l, sized(tree, nil, 24, b), pad(6, 0, 0, 0))
        return b, t
    end
    E.gridB, E.gridT = wide("Snaps things to a grid. Click for the next size", cycleGrid)
    E.physB, E.physT = wide("New objects fall and can be pushed", function() S.partPhysics = not S.partPhysics; changed() end)
    E.sizeB, E.sizeT = wide("How big new shapes are", function() S.partSize = S.partSize % #OPTIONS.partSize.values + 1; changed() end)
    E.colorB, E.colorT = wide("What colour new shapes are", function() S.partColor = S.partColor % #OPTIONS.partColor.values + 1; changed() end)
    E.colorDot = image(tree, "dot", TEXT)
    hadd(l, sized(tree, 13, 13, E.colorDot), pad(7, 0, 0, 0))
    hadd(m, (iconBtn("play", "Play: leave the editor and walk around in what you built", function()
        S.editor = false; say("Play mode - open the editor again to go back")
    end, BTN, 36)), pad(0, 0, 2, 0))
    local pw, pb = iconBtn("pause", "Pause: freezes the world", function() S.timeStop = not S.timeStop; changed() end, BTN, 36)
    hadd(m, pw, pad(0, 0, 2, 0)); E.pause = pb
    hadd(m, (iconBtn("step", "Step: lets a paused world move for a moment", function() if S.timeStop then live.stepT = 6; S.timeStop = false else say("Pause first") end end, BTN, 36)))
    hadd(r, (iconBtn("undo", "Undo  (Ctrl+Z)", function() S.undoPart = true end)), pad(0, 0, 2, 0))
    hadd(r, (iconBtn("redo", "Redo  (Ctrl+Y)", function() live.redoReq = true end)), pad(0, 0, 8, 0))
    hadd(r, (iconBtn("save", "Save the scene  (Ctrl+S)", function() live.request = "save" .. live.sceneSlot end)), pad(0, 0, 2, 0))
    hadd(r, (iconBtn("term", "Open the console here", function() E.show.bottom, E.tab = true, 2; changed() end)), pad(0, 0, 8, 0))
    hadd(r, sized(tree, nil, 24, btn(txt("Exit", 10), function() S.editor = false end, "Leave the editor. What you built stays", RED, pad(14, 0, 14, 0))))
end
local function buildHierarchy(canvas)
    local body
    E.left, E.leftSlot, body = dock(canvas, { { "Hierarchy", "9" } })
    local col = vbox()
    body:SetContent(col)
    local head = hbox()
    hadd(head, (iconBtn("plus", "Add the shape you used last", function() live.create = S.partShape end, BG, 26)), pad(2, 0, 4, 0))
    local w
    w, E.hSearch = field("Search", nil)
    stretch(hadd(head, w))
    vadd(col, head, pad(2, 4, 6, 4))
    local sc = hbox()
    hadd(sc, sized(tree, 13, 13, image(tree, "is_7", TEXT)), pad(8, 0, 7, 0))
    E.sceneT = T(txt("", 10, TEXT, "Bold")); hadd(sc, E.sceneT.w)
    local sb = flat(hex("3E3E3E"), pad(0, 3, 0, 3)); sb:SetContent(sc)
    vadd(col, sb)
    local scroll = new("/Script/UMG.ScrollBox", tree)
    ui.smoothScroll(scroll)
    stretch(vadd(col, scroll))
    local list = vbox()
    scroll:AddChild(list)
    E.hRows, E.folded = {}, {}
    for i = 1, HIER_ROWS do
        local r = { }
        local inner = hbox()
        r.gap = sized(tree, 6, 14, txt("", 8)); hadd(inner, r.gap)
        r.arrow = image(tree, "is_down", DIM); hadd(inner, sized(tree, 10, 10, r.arrow), pad(0, 0, 4, 0))
        r.im = image(tree, "ic_cube", TEXT); hadd(inner, sized(tree, 14, 14, r.im), pad(0, 0, 6, 0))
        r.text = T(txt("", 10)); hadd(inner, r.text.w)
        r.btn = btn(inner, function()
            if r.sec then E.folded[r.sec] = not E.folded[r.sec]; changed()
            elseif r.rec then
                if ED.sel == r.rec and live.clock - (r.at or -9) < 0.45 then ED.action = "focus" end -- double click: go there
                r.at = live.clock
                select(r.rec)
            end
        end, nil, BG, pad(2, 2, 2, 2), 1)
        local line_ = hbox()
        stretch(hadd(line_, r.btn))
        local ew, eb, ei = iconBtn("12", "Show or hide this object", function() if r.rec then r.rec.off = not r.rec.off; setHidden(r.rec, r.rec.off); changed() end end, BG, 24)
        r.eye, r.eyeBox = ei, ew
        hadd(line_, ew)
        r.box = line_
        vadd(list, line_)
        E.hRows[i] = r
    end
    E.hEmpty = txt("Nothing here yet.\nPick something in Project below,\nthen left click in the scene.", 10, DIM)
    vadd(col, E.hEmpty, pad(14, 12, 8, 14))
end
local function buildInspector(canvas)
    local body
    E.right, E.rightSlot, body = dock(canvas, { { "Inspector", "10" } })
    local scroll = new("/Script/UMG.ScrollBox", tree)
    ui.smoothScroll(scroll)
    body:SetContent(scroll)
    local col = vbox()
    scroll:AddChild(col)
    E.insp = vbox()
    vadd(col, E.insp)
    local head = hbox()
    E.selIcon = { im = image(tree, "ic_cube", TEXT) }
    hadd(head, sized(tree, 30, 30, E.selIcon.im), pad(10, 0, 8, 0))
    local _, cb, ci = iconBtn("check", "Show or hide it", function() ED.action = "hide" end, FIELD, 22)
    E.active = ci
    hadd(head, sized(tree, 20, 20, cb), pad(0, 0, 6, 0))
    local w
    w, E.nameBox = field("Name", nil)
    stretch(hadd(head, w, pad(0, 0, 10, 0)))
    vadd(E.insp, head, pad(0, 10, 0, 6))
    E.selKind = T(txt("", 9.5, DIM)); vadd(E.insp, E.selKind.w, pad(12, 0, 0, 2))
    component(E.insp, "move", "Transform")
    E.fields = {}
    for _, f in ipairs({ { "Position", "x", "y", "z" }, { "Rotation", "roll", "pitch", "yaw" }, { "Scale", "sx", "sy", "sz" } }) do
        local row = hbox()
        hadd(row, sized(tree, 62, nil, txt(f[1], 10)), pad(12, 0, 0, 0))
        for i = 1, 3 do
            hadd(row, txt(({ "X", "Y", "Z" })[i], 10, AX[i], "Bold"), pad(6, 0, 4, 0))
            local fw, box = field("", nil)
            stretch(hadd(row, fw))
            E.fields[f[i + 1]] = { box = box }
        end
        hadd(row, sized(tree, 10, 1, txt("", 8)))
        vadd(E.insp, row, pad(0, 2, 0, 2))
    end
    E.insp2 = vbox()
    vadd(E.insp, E.insp2)
    component(E.insp2, "ball", "Material")
    local sw = hbox()
    E.swatches = {}
    for i, c in ipairs(A.PART_COLORS) do
        local ov = new("/Script/UMG.Overlay", tree)
        local ring = image(tree, "orbring", TEXT)
        over(ov, image(tree, "dot", c), 0, 0, pad(3, 3, 3, 3)); over(ov, ring)
        local b = ui.clear(tree, sized(tree, 26, 26, ov), function() ED.action = "color" .. i end, "ed")
        E.tips[#E.tips + 1] = { b, OPTIONS.partColor.labels[i] }
        hadd(sw, b, pad(i == 1 and 12 or 6, 0, 0, 0))
        E.swatches[i] = ring
    end
    vadd(E.insp2, sw, pad(0, 2, 0, 2))
    component(E.insp, "8", "Physics")
    local function check(name, tip, act)
        local row = hbox()
        local bw, b, im = iconBtn("check", tip, function() ED.action = act end, FIELD, 20)
        hadd(row, txt(name, 10), pad(12, 0, 0, 0)); stretch(hadd(row, txt("", 8)))
        hadd(row, sized(tree, 20, 20, b), pad(0, 0, 12, 0))
        vadd(E.insp, row, pad(0, 2, 0, 2))
        return im
    end
    E.gravity = check("Falls and can be pushed", "Gravity on or off", "physics")
    E.solid = check("Solid", "Off: you walk right through it", "collide")
    vadd(E.insp, sized(tree, nil, 1, flat(LINE)), pad(0, 10, 0, 10))
    local acts = new("/Script/UMG.UniformGridPanel", tree)
    acts:SetSlotPadding(pad(3, 3, 3, 3))
    for i, a in ipairs({ { "Look at it", "focus", "F" }, { "Carry it", "grab", "G" }, { "Duplicate", "dup", "Ctrl+D" }, { "Reset", "reset", "Turn and size back to normal" }, { "Delete", "del", "Del" } }) do
        local s = acts:AddChildToUniformGrid(btn(txt(a[1], 10), function() ED.action = a[2] end, a[1] .. "  (" .. a[3] .. ")", a[2] == "del" and RED or BTN, pad(8, 4, 8, 4)), math.floor((i - 1) / 2), (i - 1) % 2)
        s:SetHorizontalAlignment(0)
    end
    vadd(E.insp, acts, pad(9, 0, 9, 10))
    E.noSel = vbox()
    vadd(E.noSel, txt("Nothing selected", 12, TEXT), pad(0, 0, 0, 6))
    vadd(E.noSel, txt("Click something you placed,\nin the scene or in the Hierarchy.", 10, DIM), pad(0, 0, 0, 16))
    for _, l in ipairs({ "RIGHT mouse + WASD    fly", "Scroll    zoom", "MIDDLE mouse    slide the view", "Alt + LEFT mouse    circle around it", "W  E  R    move, rotate, scale", "F    look at the selected object" }) do
        vadd(E.noSel, txt(l, 10, DIM), pad(0, 0, 0, 5))
    end
    vadd(col, E.noSel, pad(14, 14, 10, 0))
end
local function buildProject(canvas)
    local body
    E.bottom, E.bottomSlot, body, E.bTabs = dock(canvas, { { "Project", "folder" }, { "Console", "term" } }, function(i) E.tab = i; changed() end)
    local stack = new("/Script/UMG.Overlay", tree)
    body:SetContent(stack)
    local col = vbox()
    over(stack, col)
    E.project = col
    local head = hbox()
    hadd(head, (iconBtn("up", "Up one folder", goUp, BG, 26)), pad(4, 0, 2, 0))
    E.pathT = T(txt("", 10, DIM)); stretch(hadd(head, E.pathT.w, pad(4, 0, 0, 0)))
    E.placeT = T(txt("", 10, theme().accent)); hadd(head, E.placeT.w, pad(8, 0, 12, 0))
    local w
    w, E.search = field("Search every asset", 240)
    hadd(head, w)
    hadd(head, (iconBtn("left", "Previous page", function() if browse.page > 1 then browse.page, browse.dirty = browse.page - 1, true end end, BG, 24)), pad(8, 0, 0, 0))
    E.pageT = T(txt("", 10, DIM)); hadd(head, E.pageT.w, pad(4, 0, 4, 0))
    hadd(head, (iconBtn("right", "Next page", function() if browse.page < (browse.pages or 1) then browse.page, browse.dirty = browse.page + 1, true end end, BG, 24)), pad(0, 0, 6, 0))
    vadd(col, head, pad(0, 3, 0, 3))
    vadd(col, sized(tree, nil, 1, flat(LINE)))
    local split = hbox()
    stretch(vadd(col, split))
    local dirScroll = new("/Script/UMG.ScrollBox", tree)
    ui.smoothScroll(dirScroll)
    local dirList = vbox()
    dirScroll:AddChild(dirList)
    E.dirs = {}
    for i = 1, DIR_ROWS do
        local r = {}
        local inner = hbox()
        r.gap = sized(tree, 4, 12, txt("", 8)); hadd(inner, r.gap)
        hadd(inner, sized(tree, 13, 13, image(tree, "is_folder", FOLDER_COL)), pad(0, 0, 6, 0))
        r.text = T(txt("", 10)); hadd(inner, r.text.w)
        r.btn = btn(inner, function() if r.dir then go(r.dir[2]) end end, nil, BG, pad(2, 2, 2, 2), 1)
        vadd(dirList, r.btn)
        E.dirs[i] = r
    end
    hadd(split, sized(tree, 210, nil, dirScroll), pad(0, 2, 0, 0), 0)
    hadd(split, sized(tree, 1, nil, flat(LINE)), nil, 0)
    local scroll = new("/Script/UMG.ScrollBox", tree)
    ui.smoothScroll(scroll)
    stretch(hadd(split, scroll, pad(8, 6, 0, 0), 0))
    local wrap = new("/Script/UMG.WrapBox", tree)
    wrap:SetInnerSlotPadding({ X = 6, Y = 6 })
    scroll:AddChild(wrap)
    E.tiles = {}
    for i = 1, TILE_POOL do
        local t = {}
        local v = vbox()
        t.im = image(tree, "ic_cube", TEXT); t.icon = "cube"
        t.scale = sized(tree, 46, 46, t.im); t.scale:SetRenderTransformPivot({ X = 0.5, Y = 0.5 })
        vadd(v, t.scale, pad(0, 4, 0, 5)):SetHorizontalAlignment(2)
        t.name = T(txt("", 9)); vadd(v, t.name.w):SetHorizontalAlignment(2)
        t.btn = btn(v, function() pick(t.item) end, nil, BG, pad(2, 2, 2, 4), 0)
        t.box = sized(tree, 94, nil, t.btn)
        t.h = { x = 0, v = 0 }
        wrap:AddChildToWrapBox(t.box)
        E.tiles[i] = t
    end
    -- the console tab is the same console as the big one
    E.con = live.makeConsole(tree, "ed", 60)
    over(stack, E.con.root, 0, 0, pad(8, 6, 8, 6))
    E.boxes[#E.boxes + 1] = E.con.box
end
local function buildScene(canvas)
    -- arrows and frame around the selected object: underneath every panel
    local G = { axis = {} }
    E.gz = G
    G.root = new("/Script/UMG.CanvasPanel", tree)
    G.root:SetVisibility(COLLAPSED)
    local gs = canvas:AddChildToCanvas(G.root)
    gs:SetAnchors({ Minimum = { X = 0, Y = 0 }, Maximum = { X = 1, Y = 1 } }); gs:SetOffsets(pad(0, 0, 0, 0))
    G.frame = slice(tree, "ro8", hex("FF8A1E", 0.95)); G.frameSlot = place(G.root, G.frame, 0, 0, 10, 10, 0, 0)
    G.ring = image(tree, "ring", AX[3]); G.ringSlot = place(G.root, G.ring, 0, 0, 130, 130)
    for i = 1, 3 do
        local g = { on = true }
        g.line = flat(AX[i]); g.line:SetRenderTransformPivot({ X = 0, Y = 0.5 })
        g.slot = place(G.root, g.line, 0, 0, 10, 3, 0, 0.5)
        g.tip = image(tree, "tri", AX[i]); g.tipSlot = place(G.root, g.tip, 0, 0, 17, 17)
        G.axis[i] = g
    end
    G.hub = round(hex("F2F2F2", 0.9)); G.hubSlot = place(G.root, G.hub, 0, 0, 13, 13)
    G.framed = true
    -- "Scene" tab above the view, and the little axes in its corner
    E.scene = flat(HEAD, pad(3, 2, 8, 0))
    E.sceneSlot = canvas:AddChildToCanvas(E.scene)
    local strip, row, list = tabs({ { "Scene", "grid" } })
    E.scene:SetContent(strip)
    E.camT = T(txt("", 9.5, DIM)); hadd(row, E.camT.w)
    E.triad = new("/Script/UMG.CanvasPanel", tree)
    E.triad:SetVisibility(COLLAPSED)
    E.triadSlot = canvas:AddChildToCanvas(E.triad); E.triadSlot:SetSize({ X = 110, Y = 110 })
    place(E.triad, image(tree, "orb", hex("1E1E1E", 0.45)), 55, 55, 104, 104)
    E.tri = {}
    for i = 1, 3 do
        local g = { line = flat(AX[i]) }
        g.line:SetRenderTransformPivot({ X = 0, Y = 0.5 })
        g.slot = place(E.triad, g.line, 55, 55, 10, 3, 0, 0.5)
        g.dot = image(tree, "dot", AX[i]); g.dotSlot = place(E.triad, g.dot, 55, 55, 17, 17)
        g.name = ui.text(tree, ({ "X", "Y", "Z" })[i], 8.5, hex("101010"), 0, "Bold"); g.nameSlot = place(E.triad, g.name, 55, 55)
        E.tri[i] = g
    end
    E.status = flat(BAR, pad(10, 2, 10, 2))
    E.statusSlot = canvas:AddChildToCanvas(E.status)
    local sr = hbox()
    E.status:SetContent(sr)
    E.tipT = T(txt("", 9.5, DIM)); stretch(hadd(sr, E.tipT.w))
    E.statT = T(txt("", 9.5, DIM)); hadd(sr, E.statT.w)
end
function live.buildEditor(tr, canvas)
    tree = tr
    E = { tips = {}, boxes = {}, accents = {}, show = { left = true, right = true, bottom = true }, tab = 1, folded = {} }
    UI.ed = E
    browse.dirty = true
    buildScene(canvas)
    buildHierarchy(canvas); buildInspector(canvas); buildProject(canvas)
    buildToolbar(canvas); buildMenus(canvas)
    for _, w in ipairs({ E.menu, E.bar, E.scene, E.status }) do w:SetVisibility(COLLAPSED) end
end
local function layout()
    local l, r, b = E.show.left and LEFT or 0, E.show.right and RIGHT or 0, E.show.bottom and BOTTOM or 0
    local function at(slot, x1, y1, x2, y2, o) slot:SetAnchors({ Minimum = { X = x1, Y = y1 }, Maximum = { X = x2, Y = y2 } }); slot:SetOffsets(o) end
    at(E.menuSlot, 0, 0, 1, 0, pad(0, 0, 0, 24)); at(E.barSlot, 0, 0, 1, 0, pad(0, 24, 0, 36))
    at(E.leftSlot, 0, 0, 0, 1, pad(0, TOP, LEFT, b + STATUS)); at(E.rightSlot, 1, 0, 1, 1, pad(-RIGHT, TOP, RIGHT, STATUS))
    at(E.bottomSlot, 0, 1, 1, 1, pad(0, -BOTTOM - STATUS, r, BOTTOM)); at(E.statusSlot, 0, 1, 1, 1, pad(0, -STATUS, 0, STATUS))
    at(E.sceneSlot, 0, 0, 1, 0, pad(l, TOP, r, 26))
    at(E.triadSlot, 1, 0, 1, 0, pad(-r - 122, TOP + 36, 110, 110))
end

---------------------------------------------------------------- redraw (only when something changed)
local KIND = { shape = "Shape", mesh = "Game model", spawn = "Character or object" }
local function iconOf(r)
    local a = r.asset or { kind = "shape", shape = 1 }
    if a.kind == "shape" then return SHAPE_ICONS[a.shape] or "cube", SHAPE_COL end
    if a.kind == "mesh" then return "cube", MESH_COL end
    return "11", CHAR_COL
end
local function num(v, digits) return (string.format("%." .. digits .. "f", v):gsub("(%..-)0+$", "%1"):gsub("%.$", "")) end
function live.refreshEditor()
    if not E or UI.ed ~= E then return end
    E.v = ED.v
    local th = theme()
    layout()
    for _, a in ipairs(E.accents) do a:SetBrushColor(th.accent) end
    E.logo:SetColorAndOpacity(th.accent)
    for i, t in ipairs(E.tools) do t[1]:SetBackgroundColor(i == ED.tool and SEL or BTN) end
    E.gridB:SetBackgroundColor(S.grid and SEL or BTN); setText(E.gridT, S.grid and ("Grid " .. num(live.grid / 100, 2) .. " m") or "Grid off")
    E.physB:SetBackgroundColor(S.partPhysics and SEL or BTN); setText(E.physT, S.partPhysics and "Physics on" or "Physics off")
    setText(E.sizeT, "Size: " .. OPTIONS.partSize.labels[S.partSize]); setText(E.colorT, "Colour: " .. OPTIONS.partColor.labels[S.partColor])
    E.colorDot:SetColorAndOpacity(A.PART_COLORS[S.partColor])
    E.pause:SetBackgroundColor(S.timeStop and PLAY or BTN)
    -- hierarchy: folders you can fold, newest first
    local filter, n = E.hFilter or "", 0
    for _, sec in ipairs({ { "Shapes", "shape" }, { "Game models", "mesh" }, { "Characters and objects", "spawn" } }) do
        local list = {}
        for i = #parts(), 1, -1 do
            local r = parts()[i]
            if r.x and ((r.asset and r.asset.kind) or "shape") == sec[2] and (filter == "" or (r.name or "Part"):lower():find(filter, 1, true)) then list[#list + 1] = r end
        end
        if #list > 0 and n < HIER_ROWS then
            n = n + 1
            local h = E.hRows[n]
            h.rec, h.sec = nil, sec[2]
            local shut = E.folded[sec[2]]
            h.gap:SetWidthOverride(6)
            h.arrow:SetVisibility(HTI); h.arrow:SetRenderTransformAngle(shut and -90 or 0)
            setIcon(h.im, h, "folder", FOLDER_COL); setText(h.text, sec[1] .. "  (" .. #list .. ")"); color(h.text.w, TEXT)
            h.btn:SetBackgroundColor(BG); show(h.eyeBox, false); show(h.box, true)
            for _, r in ipairs(shut and {} or list) do
                if n >= HIER_ROWS then break end
                n = n + 1
                local q = E.hRows[n]
                q.rec, q.sec = r, nil
                q.gap:SetWidthOverride(20); q.arrow:SetVisibility(COLLAPSED)
                local ic, c = iconOf(r)
                setIcon(q.im, q, ic, c); setText(q.text, r.name or "Part"); color(q.text.w, r.off and DIM or TEXT)
                q.btn:SetBackgroundColor(r == ED.sel and SEL or BG)
                q.eye:SetColorAndOpacity(r.off and hex("8E8E8E", 0.35) or DIM)
                show(q.eyeBox, true); show(q.box, true)
            end
        end
    end
    for i = n + 1, HIER_ROWS do E.hRows[i].rec, E.hRows[i].sec = nil, nil; show(E.hRows[i].box, false) end
    show(E.hEmpty, n == 0, HTI)
    setText(E.sceneT, "Scene " .. live.sceneSlot .. "    " .. #parts() .. (#parts() == 1 and " object" or " objects"))
    -- inspector
    local r = ED.sel
    local has = r ~= nil and r.x ~= nil
    show(E.insp, has); show(E.noSel, not has, HTI)
    if has then
        local ic, c = iconOf(r)
        setIcon(E.selIcon.im, E.selIcon, ic, c)
        setText(E.selKind, KIND[(r.asset and r.asset.kind) or "shape"])
        show(E.active, not r.off, HTI); show(E.gravity, r.physics == true, HTI); show(E.solid, not r.ghosted, HTI)
        show(E.insp2, r.asset ~= nil and r.asset.kind == "shape")
        for i, ring in ipairs(E.swatches) do ring:SetRenderOpacity(r.asset and r.asset.color == i and 1 or 0) end
        if E.nameFor ~= r or E.nameShown ~= r.name then E.nameFor, E.nameShown = r, r.name; E.nameBox:SetText(FText(r.name or "Part")) end
        local sz = r.size or 1
        for k, v in pairs({ x = r.x / 100, y = r.y / 100, z = r.z / 100, yaw = r.yaw or 0, pitch = r.pitch or 0, roll = r.roll or 0,
                            sx = sz * (r.kx or 1), sy = sz * (r.ky or 1), sz = sz * (r.kz or 1) }) do
            local f = E.fields[k]
            local s = num(v, 2)
            local typing = false
            pcall(function() typing = f.box:HasKeyboardFocus() == true end)
            if not typing and f.shown ~= s then f.box:SetText(FText(s)); f.shown = s end
        end
    end
    -- project and console
    local what = ED.placing and (ED.placing.kind == "shape" and OPTIONS.partShape.labels[ED.placing.shape] or ED.placing.name or ED.placing.entry and ED.placing.entry[1])
    setText(E.placeT, what and ("Placing " .. what .. ":  click in the scene, Backspace stops") or ED.held and "Carrying:  left click drops it" or "")
    color(E.placeT.w, th.accent)
    for _, t in ipairs(E.tiles) do t.btn:SetBackgroundColor((t.item and ED.placing and t.item.asset == ED.placing) and SEL or BG) end
    show(E.project, E.tab == 1, SELF_HTI); show(E.con.root, E.tab == 2, SELF_HTI)
    for i, t in ipairs(E.bTabs) do t.btn:SetBackgroundColor(i == E.tab and BG or HEAD); t.top:SetRenderOpacity(i == E.tab and 1 or 0) end
end

---------------------------------------------------------------- every frame
local lastT
function live.animateEditor()
    if not E or UI.ed ~= E then return end
    local t = live.rtime or 0
    local dt = clamp(t - (lastT or t), 0, 0.05)
    lastT = t
    local x = ui.spring(slide, S.editor and 1 or 0, S.editor and 120 or 200, 0.95, dt)
    local vis = x > 0.004 or S.editor
    if not vis then
        if E.shown then
            E.shown = false
            for _, w in ipairs({ E.menu, E.bar, E.left, E.right, E.bottom, E.scene, E.status, E.triad, E.gz.root }) do w:SetVisibility(COLLAPSED) end
            E.gz.on = false; E.closeMenu()
        end
        return
    end
    if not E.shown or E.v ~= ED.v then live.refreshEditor() end
    E.shown = true
    if x ~= E.lastX or E.lastV ~= E.v then -- panels slide in one after another
        E.lastX, E.lastV = x, E.v
        local function k(i) return ui.out(clamp(x * 1.5 - i * 0.1, 0, 1)) end
        for i, d in ipairs({ { E.menu, true, 0, -40 }, { E.bar, true, 0, -90 }, { E.left, E.show.left, -LEFT - 20, 0 }, { E.right, E.show.right, RIGHT + 20, 0 },
                             { E.bottom, E.show.bottom, 0, BOTTOM + 30 }, { E.scene, true, 0, -50 }, { E.status, true, 0, 30 }, { E.triad, true, 30, 0 } }) do
            show(d[1], d[2] or false, d[1] == E.triad and HTI or VISIBLE)
            local q = 1 - k(i - 1)
            d[1]:SetRenderTranslation({ X = d[3] * q, Y = d[4] * q }); d[1]:SetRenderOpacity(1 - q)
        end
    end
    if E.openMenu then
        local q = ui.out((live.clock - (E.dropT or 0)) / 0.14)
        E.drop:SetRenderOpacity(q); E.drop:SetRenderTranslation({ X = 0, Y = -8 * (1 - q) })
    end
    -- tiles grow a little under the mouse
    if E.tab == 1 and E.show.bottom and S.cursor then
        for _, c in ipairs(E.tiles) do
            if c.item then
                local h = ui.spring(c.h, c.btn:IsHovered() and 1 or 0, 420, 0.5, dt)
                if h ~= c.lastH then c.lastH = h; local s = 1 + 0.14 * h; c.scale:SetRenderScale({ X = s, Y = s }) end
            end
        end
    end
    -- the little axes
    if ED.yaw ~= E.triY or ED.pitch ~= E.triP then
        E.triY, E.triP = ED.yaw, ED.pitch
        local p, y = math.rad(ED.pitch), math.rad(ED.yaw)
        local cp, spi, cy, sy = math.cos(p), math.sin(p), math.cos(y), math.sin(y)
        for i, a in ipairs(AXES) do
            local g = E.tri[i]
            local sx = -a[1] * sy + a[2] * cy
            local up = -a[1] * spi * cy - a[2] * spi * sy + a[3] * cp
            local ex, ey = 55 + sx * 38, 55 - up * 38
            line(g.line, g.slot, 55, 55, ex, ey, 3)
            g.dotSlot:SetPosition({ X = ex, Y = ey }); g.nameSlot:SetPosition({ X = ex, Y = ey })
        end
    end
end

local frames, fpsT = 0, nil
local function boxText(box)
    local ok, t = pcall(function() return box:GetText():ToString() end)
    return ok and tostring(t) or ""
end
function live.pollEditor(pc)
    if not (E and UI.ed == E and S.editor) then
        ED.hover = false
        if catalog and catalog.runtime then catalog = nil; browse.dirty = true end -- re-read the level next time
        return
    end
    if live.stepT then live.stepT = live.stepT - 1; if live.stepT <= 0 then live.stepT = nil; S.timeStop = true end end
    local overMenu = E.openMenu and (E.drop:IsHovered() or E.menu:IsHovered())
    ED.hover = overMenu or E.menu:IsHovered() or E.bar:IsHovered() or E.scene:IsHovered() or E.status:IsHovered()
        or (E.show.left and E.left:IsHovered()) or (E.show.right and E.right:IsHovered()) or (E.show.bottom and E.bottom:IsHovered()) or S.menu or S.console
    if E.openMenu and not overMenu and isDown(pc, "LMB") then E.closeMenu(); ED.hover = true end -- that click only closes the menu
    frames = frames + 1
    if frames % 6 ~= 0 then return end
    local tip
    for _, c in ipairs(E.tips) do if c[1]:IsHovered() then tip = c[2]; break end end
    if not tip and ED.placing then tip = "Left click places it   -   R turns it   -   Backspace stops" end
    setText(E.tipT, tip or "Hold RIGHT mouse and use WASD to fly     W move   E rotate   R scale   F look at it     Help > Show the controls")
    local now = live.rtime or 0
    if not fpsT or now - fpsT > 0.5 then
        if fpsT then setText(E.statT, math.floor((frames - (E.f0 or frames)) / math.max(0.01, now - fpsT) + 0.5) .. " fps") end
        fpsT, E.f0 = now, frames
    end
    setText(E.title, "Apex Editor   -   Scene " .. live.sceneSlot)
    if ED.cam then setText(E.camT, string.format("camera  %.1f  %.1f  %.1f      speed %.1fx", ED.cam.X / 100, ED.cam.Y / 100, ED.cam.Z / 100, live.camMul or 1)) end
    local s = boxText(E.search):lower()
    if s ~= (E.lastSearch or "") then E.lastSearch, browse.search, browse.page, browse.dirty = s, s, 1, true end
    local f = boxText(E.hSearch):lower()
    if f ~= (E.hFilter or "") then E.hFilter = f; changed() end
    -- a number or name typed into the Inspector
    local r = ED.sel
    if r and r.x and E.nameFor == r then
        local nm = boxText(E.nameBox)
        if nm ~= "" and nm ~= (r.name or "Part") then r.name, E.nameShown = nm, nm; changed() end
        for k, fd in pairs(E.fields) do
            local t = boxText(fd.box)
            local v = tonumber(t)
            if v and fd.shown and t ~= fd.shown and v ~= tonumber(fd.shown) then fd.shown = t; live.setField = { k = k, v = v, rec = r } end
        end
    end
    if browse.dirty then showBrowser() end
end

local typedAt
local function setField(f)
    local r = f.rec
    if r ~= ED.sel then return end
    if not (typedAt and typedAt.rec == r and typedAt.k == f.k and (live.rtime or 0) - typedAt.t < 2) then pushUndo({ type = "move", rec = r, was = snapOf(r) }) end
    typedAt = { rec = r, k = f.k, t = live.rtime or 0 } -- typing "125" is one undo step, not three
    if f.k == "x" or f.k == "y" or f.k == "z" then r[f.k] = clamp(f.v, -20000, 20000) * 100 -- meters
    elseif f.k == "sx" or f.k == "sy" or f.k == "sz" then r["k" .. f.k:sub(2)] = clamp(f.v, 0.01, 100) / (r.size or 1)
    else r[f.k] = f.v % 360 end
    apply(r)
end

local wasOn = false
function live.syncEditor(pc)
    -- these work from the menu too, with or without the editor
    if S.placePart and not (S.editor and ED.cam) then S.placePart = false; A.placeInFront(pc) end
    if S.undoPart then S.undoPart = false; live.undo(pc) end
    if live.redoReq then live.redoReq = nil; live.redo(pc) end
    if live.request then
        local r = live.request; live.request = nil
        local slot = tonumber(r:sub(-1))
        if r:find("^save") then live.saveScene(slot) elseif r:find("^load") then live.loadScene(pc, slot) end
    end
    if S.clearParts then
        S.clearParts = false
        for i = #parts(), 1, -1 do removeRecord(parts()[i]) end
        live.history, live.redone = {}, {}
        say("Everything placed was deleted")
    end
    if not (S.editor and ED.cam) then
        if wasOn then wasOn = false; drop(); clearGhost(); select(nil); ED.placing, ED.drag = nil, nil end
        return
    end
    wasOn = true
    if ED.sel and not ED.sel.actor:IsValid() then removeRecord(ED.sel) end

    if not live.typing() then
        local ctrl = isDown(pc, "DOWN")
        if not ED.looking and not ctrl then
            if pressed(pc, "W") or pressed(pc, "ONE") then ED.tool = 1; changed() end
            if pressed(pc, "E") or pressed(pc, "TWO") then ED.tool = 2; changed() end
            if pressed(pc, "R") then if ED.placing then S.editYaw = (S.editYaw + 45) % 360 else ED.tool = 3; changed() end end
            if pressed(pc, "THREE") then ED.tool = 3; changed() end
        end
        if pressed(pc, "ESC") then
            if ED.placing then ED.placing = nil; clearGhost(); changed() elseif ED.held then drop() else select(nil) end
        end
        if pressed(pc, "DEL") then ED.action = "del" end
        if pressed(pc, "F") then ED.action = "focus" end
        if pressed(pc, "G") and ED.sel then ED.action = "grab" end
        if ctrl then
            if pressed(pc, "Z") then live.undo(pc) end
            if pressed(pc, "Y") then live.redo(pc) end
            if pressed(pc, "D") then ED.action = "dup" end
            if pressed(pc, "S") then live.saveScene(live.sceneSlot) end
        end
        local r = ED.sel
        if r and r.x and not ED.looking then -- arrow keys push it the way you're looking, along the nearest axis
            local f = (pressed(pc, "LOOK_U") and 1 or 0) - (pressed(pc, "LOOK_D") and 1 or 0)
            local s = (pressed(pc, "LOOK_R") and 1 or 0) - (pressed(pc, "LOOK_L") and 1 or 0)
            local u = (pressed(pc, "PGUP") and 1 or 0) - (pressed(pc, "PGDN") and 1 or 0)
            if f ~= 0 or s ~= 0 or u ~= 0 then
                pushUndo({ type = "move", rec = r, was = snapOf(r) })
                local y = math.rad(ED.yaw)
                local fx, fy = math.cos(y), math.sin(y)
                if math.abs(fx) > math.abs(fy) then fx, fy = fx > 0 and 1 or -1, 0 else fx, fy = 0, fy > 0 and 1 or -1 end
                local step = S.grid and live.grid or 25
                if ED.tool == 2 then r.yaw = ((r.yaw or 0) + s * 15) % 360
                elseif ED.tool == 3 then r.size = clamp((r.size or 1) * 1.1 ^ (f + u), 0.02, 60)
                else r.x, r.y, r.z = r.x + (fx * f - fy * s) * step, r.y + (fy * f + fx * s) * step, r.z + u * step end
                apply(r)
            end
        end
    end
    if live.setField then setField(live.setField); live.setField = nil end
    if live.create then -- GameObject > Cube: made where the camera looks, like Unity
        local i, keep = live.create, ED.placing
        live.create = nil
        ED.placing, ED.center = { kind = "shape", shape = i }, true
        local r = placeAsset(pc, placePoint(pc, 50 * opt("partSize")))
        ED.placing, ED.center = keep, nil
        if r then select(r); say("Created " .. r.name) end
    end
    if ED.action then local act = ED.action; ED.action = nil; doAction(pc, act) end

    -- the thing stuck to the mouse
    local P = ED.placing
    local key = P and (P.kind == "shape" and ("s" .. P.shape .. "/" .. S.partSize .. "/" .. S.partColor) or P.kind == "mesh" and ("m" .. P.path) or "c" .. P.entry[2]) or nil
    if ghost and (not ghost:IsValid() or ghostKey ~= key) then clearGhost() end
    local lift = P and P.kind == "mesh" and live.meshLift or P and P.kind == "spawn" and 110 or 50 * opt("partSize")
    if ED.held then lift = ED.held.lift or lift end
    local at
    if P or ED.held then at = placePoint(pc, lift) end
    if P and not ghost then
        if P.kind == "shape" then ghost = A.makePart(pc, at, S.editYaw, true, P.shape, S.partColor, opt("partSize"))
        elseif P.kind == "mesh" then
            local err
            ghost, err = A.makePart(pc, at, S.editYaw, true, nil, nil, live.meshSize, P.path)
            if not ghost then say(err); ED.placing, P = nil, nil; changed() end
            live.meshLift = 0
            if ghost then -- lift it so its bottom sits on the floor, whatever its pivot is
                pcall(function()
                    local o, e = {}, {}
                    ghost:GetActorBounds(false, o, e, false)
                    if o.Z and e.Z then live.meshLift = clamp(at.Z - (o.Z - e.Z), -2000, 2000) end
                end)
            end
        else -- characters: the real thing, frozen and see-through to clicks
            ghost = live.previewSpawn(pc, P.entry, at)
            if not ghost then ghost = A.makePart(pc, at, 0, true, 2, 4, 0.5) end -- couldn't load it: a marker instead
        end
        ghostKey = key
    end
    if ghost and at then
        -- it glides after the mouse instead of jumping from square to square
        local g = ED.glide or at
        local k = 0.35
        g = { X = g.X + (at.X - g.X) * k, Y = g.Y + (at.Y - g.Y) * k, Z = g.Z + (at.Z - g.Z) * k }
        ED.glide = g
        ghost:K2_SetActorLocationAndRotation(g, { Pitch = 0, Yaw = S.editYaw, Roll = 0 }, false, {}, true)
    else ED.glide = nil end
    local h = ED.held
    if h then
        if not h.actor:IsValid() then ED.held = nil
        else
            if h.release and not isDown(pc, "LMB") then h.release = nil; drop()
            elseif at then h.x, h.y, h.z = at.X, at.Y, at.Z; apply(h) end
        end
    end

    gizmo(pc)
    if ED.drag then drag(pc) end
    -- left click in the world (not on a panel, not while circling)
    if pressed(pc, "LMB") and S.cursor and not ED.hover and not ED.orbiting then
        if ED.held and not ED.held.release then drop(); say("Dropped")
        elseif ED.placing then
            local r = placeAsset(pc, at)
            if r then ED.sel = r; changed(); say("Placed " .. r.name) end
        elseif ED.hotAxis then startDrag(pc)
        else select(pickAt(pc)) end
    end
    if S.placePart then -- "Place part in front" while editing: the current shape at the pointer
        S.placePart = false
        local keep = ED.placing
        ED.placing = { kind = "shape", shape = S.partShape }
        local r = placeAsset(pc, placePoint(pc, 50 * opt("partSize")))
        ED.placing = keep
        if r then select(r) end
    end
end
end
