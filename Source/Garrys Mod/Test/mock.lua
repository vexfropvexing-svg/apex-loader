-- A strict stand-in for Garry's Mod: anything not listed here is an error, so a wrong name shows up. It is not the game.
local out, fails = {}, 0
local function check(name, ok, more) if not ok then fails = fails + 1 end; out[#out + 1] = (ok and "PASS " or "FAIL ") .. name .. (more ~= nil and " (" .. tostring(more) .. ")" or "") end
local shots = {}
local real = { pairs = pairs, ipairs = ipairs, type = type, tostring = tostring, tonumber = tonumber, setmetatable = setmetatable, select = select, unpack = unpack, pcall = pcall, error = error, next = next }
local function strict(name, t) return setmetatable(t, { __index = function(_, k) error(name .. " has no " .. tostring(k), 2) end }) end
function string.StartWith(s, x) return s:sub(1, #x) == x end
function string.Trim(s) return (s:gsub("^%s+", ""):gsub("%s+$", "")) end

local VM = {}; VM.__index = VM
local function Vector(x, y, z) return setmetatable({ x = x or 0, y = y or 0, z = z or 0 }, VM) end
VM.__add = function(a, b) return Vector(a.x + b.x, a.y + b.y, a.z + b.z) end; VM.__sub = function(a, b) return Vector(a.x - b.x, a.y - b.y, a.z - b.z) end; VM.__mul = function(a, k) return Vector(a.x * k, a.y * k, a.z * k) end
function VM:Length() return math.sqrt(self.x ^ 2 + self.y ^ 2 + self.z ^ 2) end; function VM:Normalize() local l = self:Length(); if l > 0 then self.x, self.y, self.z = self.x / l, self.y / l, self.z / l end end
function VM:Cross(b) return Vector(self.y * b.z - self.z * b.y, self.z * b.x - self.x * b.z, self.x * b.y - self.y * b.x) end; function VM:DistToSqr(b) return (self - b):Length() ^ 2 end; function VM:Distance(b) return (self - b):Length() end; function VM:ToScreen() return { x = 900 + self.x, y = 500 + self.y, visible = true } end
local function Angle(p, y, r) return { p = p, y = y, r = r, Forward = function() return Vector(1, 0, 0) end, Right = function() return Vector(0, 1, 0) end } end

local now, world, net_q = 1, {}, {}
local PM = {}; PM.__index = PM; for _, n in ipairs({ "EnableMotion", "EnableGravity", "Wake", "SetVelocity", "AddAngleVelocity" }) do PM[n] = function(s, v) s[n] = v == nil and true or v end end
function PM:GetVelocity() return Vector() end; function PM:IsMotionEnabled() return self.EnableMotion ~= false and rawget(self, "EnableMotion") ~= false end
local EM = {}
EM.__index = function(e, k) local f = EM[k]; if f then return f end error("entities have no " .. tostring(k), 2) end
local function ent(class, t) local e = t or {}; e.class = class; e.pos = e.pos or Vector(100, 0, 0); e.hp = e.hp or 0; e.kv = {}; e.ok = true; e.log = {}; setmetatable(e, EM); if class:StartWith("prop_physics") then e.phys = setmetatable({}, PM) end; world[#world + 1] = e; return e end
function EM:IsValid() return self.ok end; function EM:GetClass() return self.class end; function EM:IsNPC() return self.class:StartWith("npc_") end; function EM:IsPlayer() return self.class == "player" end; function EM:IsWeapon() return self.class:StartWith("weapon_") end
function EM:Health() return self.hp end; function EM:SetHealth(v) self.hp = v end; function EM:GetMaxHealth() return 100 end; function EM:GetPos() return self.pos end; function EM:SetPos(v) assert(v.x); self.pos = v end; function EM:WorldSpaceCenter() return self.pos + Vector(0, 0, 10) end; function EM:OBBMins() return Vector(-5, -5, -5) end
function EM:GetPhysicsObject() return rawget(self, "phys") or { IsValid = function() return false end } end; function EM:Remove() self.ok = false end; function EM:GetOwner() return rawget(self, "owner") or { IsValid = function() return false end } end
function EM:TakeDamageInfo(d) self.hp = self.hp - d.dmg; if self.hp <= 0 then self.hp = 0 end end; function EM:SetKeyValue(k, v) assert(type(v) == "string", "key values are text"); self.kv[k] = v end; function EM:Disposition() return rawget(self, "likes") and 3 or 1 end; function EM:AddEntityRelationship(_, d) self.likes = d == 3 end; function EM:Classify() return 0 end; function EM:GetModelScale() return rawget(self, "scale") or 1 end
function EM:SetModelScale(v) assert(type(v) == "number"); self.scale = v end; function EM:Fire(a) self.log[#self.log + 1] = a end
for _, n in ipairs({ "SetOwner", "Spawn", "Activate", "SetAngles", "SetModel", "Ignite", "SetVelocity", "GodEnable", "GodDisable", "SetNoTarget", "SetWalkSpeed", "SetRunSpeed", "SetJumpPower", "SetGravity", "SetMoveType", "SetViewOffset", "SetViewOffsetDucked", "SetWeaponColor", "SetArmor", "StripWeapons", "SetViewPunchAngles", "SetClip1", "SetNextPrimaryFire" }) do EM[n] = function(s, v) assert(s ~= nil); rawset(s, "_" .. n, v == nil and true or v) end end
function EM:Alive() return true end; function EM:OnGround() return true end; function EM:WaterLevel() return 0 end; function EM:InVehicle() return false end; function EM:GetMoveType() return 2 end; function EM:GetWalkSpeed() return 200 end; function EM:GetRunSpeed() return 400 end; function EM:GetJumpPower() return 200 end; function EM:GetVelocity() return Vector() end; function EM:KeyDown() return true end; function EM:EyeAngles() return Angle(0, 90, 0) end; function EM:EyePos() return Vector(0, 0, 64) end; function EM:GetAimVector() return Vector(1, 0, 0) end
function EM:GetEyeTrace() return { HitPos = Vector(300, 0, 0), HitNormal = Vector(0, 0, 1), HitSky = false, Entity = world[2] } end; function EM:GetActiveWeapon() return rawget(self, "gun") or { IsValid = function() return false end } end; function EM:Give(n) self.log[#self.log + 1] = n end; function EM:GiveAmmo(n, a) assert(type(a) == "string") end
function EM:GetMaxClip1() return 30 end; function EM:GetPrimaryAmmoType() return 1 end; function EM:GetSecondaryAmmoType() return -1 end; function EM:GetAmmoCount() return 3 end; function EM:SetAmmo(n, a) assert(a >= 0); self._ammo = n end; function EM:GetNextPrimaryFire() return now + 1 end

local player = ent("player", { pos = Vector(0, 0, 0), hp = 50 }); player.gun = ent("weapon_smg1", { owner = player })
local W, H, clip = 1920, 1080, nil
local fontsMade, mouse, down, trapped, clicker = {}, { 0, 0 }, {}, nil, false
local function realm(server)
	local hooks, timers, receive, files, cvars, cmds, made = {}, {}, {}, {}, { sv_gravity = 600 }, {}, {}
	local g = {}; for k, v in pairs(real) do g[k] = v end; g._G = g
	g.math = strict("math", setmetatable({ Clamp = function(v, a, b) return math.max(a, math.min(b, v)) end, Round = function(v, d) local m = 10 ^ (d or 0); return math.floor(v * m + 0.5) / m end, Rand = function(a, b) return a + (b - a) * 0.5 end, Approach = function(a, b, s) return a < b and math.min(b, a + s) or math.max(b, a - s) end, ease = strict("math.ease", { OutCubic = function(x) return 1 - (1 - x) ^ 3 end }) }, nil)); for k, v in pairs(math) do g.math[k] = v end
	g.string, g.table = string, setmetatable({}, { __index = table }); g.Vector, g.Angle, g.CurTime, g.RealTime, g.SERVER, g.CLIENT = Vector, Angle, function() return now end, function() return now end, server, not server
	g.VectorRand = function() return Vector(0.5, 0.5, 0.5) end; g.Color = function(r, gg, b, a) return { r = r, g = gg, b = b, a = a or 255 } end; g.HSVToColor = function() return g.Color(255, 0, 0) end; g.color_black = g.Color(0, 0, 0); g.Lerp = function(t, a, b) return a + (b - a) * t end
	g.IsValid = function(o) return o ~= nil and o ~= false and type(o) == "table" and o.IsValid ~= nil and o:IsValid() end
	g.game = strict("game", { SinglePlayer = function() return true end, SetTimeScale = function(v) g.scale = v end, CleanUpMap = function() end })
	g.hook = strict("hook", { Add = function(e, n, f) assert(type(f) == "function", e); hooks[e] = hooks[e] or {}; hooks[e][n] = f end })
	g.timer = strict("timer", { Simple = function(_, f) timers[#timers + 1] = f end, Create = function(_, _, n, f) for _ = 1, n do timers[#timers + 1] = f end end })
	g.ents = strict("ents", { FindInSphere = function() local l = {}; for _, e in ipairs(world) do if e.ok then l[#l + 1] = e end end return l end, GetAll = function() return g.ents.FindInSphere() end, FindByClass = function(c) local l = {}; for _, e in ipairs(world) do if e.ok and e.class == c then l[#l + 1] = e end end return l end, Create = function(c) local e = ent(c, { hp = c:StartWith("npc_") and 40 or 0 }); made[#made + 1] = e; return e end })
	g.Entity = function() return player end; g.LocalPlayer = function() return player end
	local seq, reading = {}, {}
	g.net = strict("net", { Receive = function(n, f) receive[n] = f end, Start = function(n) seq = { n = n } end, WriteString = function(s) assert(type(s) == "string"); seq[#seq + 1] = s end, WriteFloat = function(v) assert(type(v) == "number"); seq[#seq + 1] = v end, WriteUInt = function(v, b) assert(v < 2 ^ b, "too big to send"); seq[#seq + 1] = v end, SendToServer = function() net_q[#net_q + 1] = seq end,
		ReadString = function() return table.remove(reading, 1) end, ReadFloat = function() return table.remove(reading, 1) end, ReadUInt = function() return table.remove(reading, 1) end })
	g.concrete = function(q) reading = q; receive[q.n](0, player) end
	g.RunConsoleCommand = function(a, b) assert(type(b) == "string"); cmds[a] = b end; g.GetConVar = function(n) return { GetFloat = function() return cvars[n] end } end
	for i, n in ipairs({ "MOVETYPE_WALK", "MOVETYPE_NOCLIP", "DMG_GENERIC", "D_HT", "D_LI", "CLASS_PLAYER_ALLY", "MASK_SOLID_BRUSHONLY", "IN_JUMP", "IN_ATTACK", "TEXT_ALIGN_LEFT", "TEXT_ALIGN_CENTER", "TEXT_ALIGN_RIGHT", "MOUSE_LEFT", "MOUSE_RIGHT", "MOUSE_MIDDLE", "KEY_RSHIFT", "KEY_ESCAPE", "MOUSE_FIRST" }) do g[n] = i end
	g.MOVETYPE_WALK, g.D_LI, g.D_HT, g.TEXT_ALIGN_LEFT, g.TEXT_ALIGN_CENTER, g.TEXT_ALIGN_RIGHT, g.KEY_RSHIFT, g.KEY_ESCAPE, g.MOUSE_FIRST, g.MOUSE_LEFT, g.MOUSE_RIGHT, g.MOUSE_MIDDLE = 2, 3, 1, 0, 1, 2, 80, 70, 107, 107, 108, 109
	if server then
		g.AddCSLuaFile = function() end; g.physenv = strict("physenv", { SetGravity = function(v) assert(v.z) end }); g.undo = strict("undo", { Create = function() end, AddEntity = function(e) assert(e.ok) end, SetPlayer = function() end, Finish = function() end })
		g.util = strict("util", { AddNetworkString = function() end, IsValidModel = function(m) return m:sub(1, 7) == "models/" end, SpriteTrail = function() return ent("env_spritetrail") end, TraceLine = function(t) assert(t.start and t.endpos); return { HitPos = t.endpos } end })
		g.DamageInfo = function() local d = { dmg = 0 }; for _, n in ipairs({ "SetAttacker", "SetInflictor", "SetDamageType", "SetDamageForce", "SetDamagePosition" }) do d[n] = function(_, v) assert(v ~= nil) end end; d.SetDamage = function(s, v) s.dmg = v end; d.GetAttacker = function() return player end; d.ScaleDamage = function(s, k) s.dmg = s.dmg * k end; return strict("damage", d) end
	else
		local function shot(kind, x, y, w, h, r, c, al, size, font, s) local q = clip or { 0, 0, W, H }; shots[#shots + 1] = table.concat({ kind, x, y, w, h, r, 0, c.r / 255, c.g / 255, c.b / 255, (c.a or 255) / 255, q[1], q[2], q[3] - q[1], q[4] - q[2], al, size, font, s }, "|") end
		local colour, face = g.Color(255, 255, 255), nil
		local function say(s, f, x, y, c, ax) assert(fontsMade[f], "no font " .. tostring(f)); assert(s ~= nil, "no text"); shot("text", x, y, 0, 0, 0, c, ax == 1 and "center" or ax == 2 and "right" or "left", fontsMade[f].size, fontsMade[f].weight > 550 and "bold" or "regular", tostring(s)) end
		g.draw = strict("draw", { RoundedBox = function(r, x, y, w, h, c) shot("box", x, y, w, h, r, c, "left", 0, "", "") end, SimpleText = say, SimpleTextOutlined = function(s, f, x, y, c, ax, ay, o, oc) assert(oc); say(s, f, x, y, c, ax) end, NoTexture = function() end })
		g.surface = strict("surface", { CreateFont = function(n, t) assert(t.size and t.weight and t.font); fontsMade[n] = t end, SetMaterial = function(m) assert(m) end, SetDrawColor = function(r, gg, b, a) colour = type(r) == "table" and r or g.Color(r, gg, b, a) end, DrawTexturedRect = function(x, y, w, h) if w < 500 then shot("box", x, y, w, h, 6, g.Color(90, 120, 150, 255), "left", 0, "", "") end end, DrawRect = function(x, y, w, h) shot("box", x, y, w, h, 0, colour, "left", 0, "", "") end, DrawPoly = function(v) assert(#v >= 3) end, DrawLine = function(a, b, c, d) assert(a and b and c and d) end, DrawCircle = function(a, b, r, c) assert(r and c) end, SetFont = function(f) face = f; assert(fontsMade[f]) end, GetTextSize = function(s) return #s * 8, 16 end })
		g.render = strict("render", { UpdateScreenEffectTexture = function() end, SetScissorRect = function(a, b, c, d, on) clip = on and { a, b, c, d } or nil end, SetLightingMode = function(m) g.mode = m end }); g.halo = strict("halo", { Add = function(l, c) assert(#l > 0 and c) end })
		g.Material = function() return { SetFloat = function() end, Recompute = function() end, IsError = function() return false end } end
		g.input = strict("input", { IsKeyDown = function(k) assert(type(k) == "number"); return down[k] or false end, IsMouseDown = function(b) return down[b] or false end, StartKeyTrapping = function() trapped = false end, CheckKeyTrapping = function() local k = trapped; if k then trapped = nil; return k end end, GetKeyName = function(k) return k == 80 and "rshift" or "k" .. k end })
		g.gui = strict("gui", { IsGameUIVisible = function() return false end, IsConsoleVisible = function() return false end, EnableScreenClicker = function(v) clicker = v end }); g.language = strict("language", { GetPhrase = function(s) return s end })
		local PAN = {}; PAN.__index = function(_, k) if k:sub(1, 2) == "On" or k == "Paint" or k == "find" then return nil end return PAN[k] or error("panels have no " .. tostring(k), 2) end
		for _, n in ipairs({ "SetSize", "SetPos", "SetAlpha", "SetMouseInputEnabled", "SetKeyboardInputEnabled", "MakePopup", "KillFocus", "SetFont", "SetPaintBackground", "SetTextColor", "SetCursorColor", "SetUpdateOnType", "SetText" }) do PAN[n] = function(s, v) assert(s); rawset(s, "_" .. n, v) end end
		function PAN:CursorPos() return mouse[1], mouse[2] end; function PAN:HasFocus() return false end; function PAN:Remove() self.gone = true end; function PAN:IsValid() return not rawget(self, "gone") end
		g.vgui = strict("vgui", { Create = function(c, parent) local p = setmetatable({ class = c }, PAN); if not parent then g.top = p end; return p end, GetKeyboardFocus = function() return nil end })
		g.file = strict("file", { Write = function(n, s) assert(type(s) == "string"); files[n] = s end, Read = function(n) return files[n] end }); local jar = {}
		g.util = strict("util", { TableToJSON = function(t) local c = {}; for k, v in pairs(t) do if type(v) == "table" then c[k] = {}; for a, b in pairs(v) do c[k][a] = b end else c[k] = v end end; jar[#jar + 1] = c; return tostring(#jar) end, JSONToTable = function(s) return jar[tonumber(s)] end, TraceHull = function(t) assert(t.mins and t.maxs); return { HitPos = t.endpos } end })
		g.ScrW, g.ScrH, g.RealFrameTime = function() return W end, function() return H end, function() return 0.03 end; g.DrawColorModify = function(t) for _, v in pairs(t) do assert(type(v) == "number") end end
	end
	strict("the game", g)
	local f = assert(loadstring(SOURCE, "apex")); setfenv(f, g); f()
	return { g = g, hooks = hooks, cmds = cmds, files = files, made = made, run = function(e, ...) assert(hooks[e], "no hook " .. e); for _, h in pairs(hooks[e]) do local r = h(...); if r ~= nil then return r end end end, tick = function() local t = timers; timers = {}; for _, x in ipairs(t) do x() end end }
end

local ok, why = pcall(function()
	-- With other people around nothing may load
	local alone = realm; local quiet = { game = { SinglePlayer = function() return false end } }; local f = assert(loadstring(SOURCE)); setfenv(f, setmetatable(quiet, { __index = function(_, k) error("touched " .. k) end })); check("does nothing when others play too", pcall(f))
	local zombie = ent("npc_zombie", { hp = 50 }); local barrel = ent("prop_physics"); local door = ent("prop_door_rotating"); ent("item_healthkit")
	local sv = alone(true); local cl = alone(false); check("both sides load", true)
	local function pump() local q = net_q; net_q = {}; for _, m in ipairs(q) do sv.g.concrete(m) end; sv.tick(); return #q end
	cl.run("InitPostEntity"); local function frame(n) for _ = 1, n or 1 do now = now + 0.03; cl.run("Think"); if rawget(cl.g, "top") and not rawget(cl.g.top, "gone") and cl.g.top.Paint then shots = {}; cl.g.top.Paint(cl.g.top, W, H) end; cl.run("HUDPaint") end end
	frame(2); down[80] = true; frame(1); down[80] = nil; frame(12); check("the menu key opens it", rawget(cl.g, "top") ~= nil and #shots > 40, #shots)
	local pictures = {}; local function shoot(n) shots = {}; cl.g.top.Paint(cl.g.top, W, H); pictures[#pictures + 1] = "#" .. n .. "\n" .. table.concat(shots, "\n") end
	local K = math.min(H / 1080, W / 1400); local X, Y = (W - 1240 * K) / 2, (H - 780 * K) / 2; local function go(x, y) mouse = { X + x * K, Y + y * K } end; local function clickAt(x, y) go(x, y); frame(1); cl.g.top.OnMousePressed(cl.g.top, 107); frame(1) end
	shoot("home"); clickAt(100, 98 + 48 + 20); frame(20); shoot("player")
	clickAt(258 + 472 - 40, 104 + 34 + 33); check("a click switches god mode on", rawget(player, "_GodEnable") == nil and pump() == 1 and rawget(player, "_GodEnable") == true)
	frame(1); local spoken = {}; for _, s in ipairs(shots) do spoken[#spoken + 1] = s:match("|([^|]*)$") end; check("it says one runs", table.concat(spoken, ";"):find("1 mod is running", 1, true) ~= nil)
	-- Every page, scrolled through, with every row clicked once or more
	local clicked = 0; for i = 2, 9 do clickAt(100, 98 + (i - 1) * 48 + 20); frame(14); if i == 3 then shoot("weapons") elseif i == 5 then shoot("spawn") elseif i == 7 then shoot("visuals") end
		for s = 0, 14 do for y = 150, 740, 38 do for _, x in ipairs({ 258 + 432, 740 + 432, 258 + 100, 740 + 100 }) do if not (i == 9) then go(x, y); cl.g.top.OnMousePressed(cl.g.top, 107); frame(1); clicked = clicked + pump() end end end; cl.g.top.OnMouseWheeled(cl.g.top, -4); frame(6); now = now + 0.2; sv.run("Think") end end
	check("all pages can be clicked through", clicked > 60, clicked)
	-- Each mod by itself, both ends of it, and the game running with it
	local seen, wrong = 0, {}
	for id, kind, lo, hi in SOURCE:gmatch('(%l+)%("(%l+)", "[^"]+", "[^"]+"') do if kind == "switch" then end end
	for kind, id in SOURCE:gmatch('(%l+)%("(%l+)", "[^"]+", "[^"]+"') do if kind == "switch" or kind == "slider" or kind == "choice" then
		seen = seen + 1; for _, v in ipairs({ 1, 99999, -5, 0 }) do local good, e = pcall(function() sv.g.concrete({ n = "apex.set", id, v }); sv.tick(); now = now + 0.2; sv.run("Think") end); if not good then wrong[#wrong + 1] = id .. ": " .. e end end
	elseif kind == "button" and id ~= "off" and id ~= "menukey" then seen = seen + 1; local good, e = pcall(function() barrel.ok, zombie.ok, zombie.hp, barrel.class = true, true, 50, "prop_physics"; sv.g.concrete({ n = "apex.act", id }); sv.tick(); now = now + 0.2; sv.run("Think") end); if not good then wrong[#wrong + 1] = id .. ": " .. e end end end
	check("every mod runs", #wrong == 0 and seen == 68, #wrong == 0 and seen or table.concat(wrong, "; "))
	check("nonsense from outside is ignored", pcall(function() sv.g.concrete({ n = "apex.set", "nothere", 1 }); sv.g.concrete({ n = "apex.act", "nothere" }); sv.g.concrete({ n = "apex.spawn", 15, 60 }) end))
	local bad = {}; for n = 1, 4 do for i = 1, 18 do local good, e = pcall(sv.g.concrete, { n = "apex.spawn", n, i }); if not good then bad[#bad + 1] = n .. "." .. i .. e end end end; check("everything on the spawn page spawns", #bad == 0 and #sv.made > 40, #bad == 0 and #sv.made or bad[1])
	zombie.ok, zombie.hp, zombie.likes = true, 50, false; sv.g.concrete({ n = "apex.set", "friends", 0 }); sv.g.concrete({ n = "apex.set", "aura", 1 }); zombie.likes = false; now = now + 0.2; sv.run("Think"); check("the kill aura works", zombie.hp == 0, zombie.hp)
	sv.g.concrete({ n = "apex.set", "time", 1 }); sv.g.concrete({ n = "apex.set", "gravity", 1 }); check("gravity goes back to what it was", sv.cmds.sv_gravity == "600", sv.cmds.sv_gravity)
	sv.g.concrete({ n = "apex.set", "nofall", 1 }); check("no fall damage", sv.run("GetFallDamage") == 0); local d = sv.g.DamageInfo(); d.dmg = 10; sv.g.concrete({ n = "apex.set", "damage", 5 }); sv.run("EntityTakeDamage", zombie, d); check("damage is multiplied", d.dmg == 50, d.dmg)
	sv.run("PlayerSpawn", player); player._SetWalkSpeed = nil; sv.g.concrete({ n = "apex.set", "speed", 3 }); sv.run("PlayerSpawn", player); player._SetWalkSpeed = nil; sv.tick(); check("a new life keeps the mods", rawget(player, "_SetWalkSpeed") == 600, rawget(player, "_SetWalkSpeed"))
	local b = {}; sv.g.concrete({ n = "apex.set", "boom", 1 }); sv.run("EntityFireBullets", player, b); b.Callback(player, { HitPos = Vector() }, {}); sv.tick(); check("exploding bullets", sv.made[#sv.made].class == "env_explosion")
	-- What only the client does
	for _, n in ipairs({ "PreRender", "PostRender", "PreDrawHUD", "PreDrawHalos", "RenderScreenspaceEffects" }) do cl.run(n) end; cl.run("CalcView", player, Vector(), Angle(0, 0, 0), 90); cl.run("CreateMove", { KeyDown = function() return true end, RemoveKey = function() end }); check("picture, view and jump hooks run", true)
	cl.g.top.find.OnValueChange(cl.g.top.find, "  Gravity "); frame(4); shoot("search"); cl.g.top.find.OnValueChange(cl.g.top.find, "")
	down[80] = true; frame(1); down[80] = nil; frame(12); check("the key closes it and frees the mouse", cl.g.top.gone == true and clicker == false)
	SHOTS = table.concat(pictures, "\n")
end)
if not ok then check("the test ran through", false, why) end
SHOTS = SHOTS or ""; out[#out + 1] = fails .. " failed"; REPORT = table.concat(out, "\n")
