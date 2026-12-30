-- A strict stand-in for Teardown: only documented functions, right side only, right number of arguments
local out, fails, calls, side, inDraw = {}, 0, {}, "", false
local function say(s) out[#out + 1] = s end
local function check(name, ok, more) if not ok then fails = fails + 1 end; say((ok and "PASS " or "FAIL ") .. name .. (more ~= nil and " (" .. tostring(more) .. ")" or "")) end
local api = {}
local function def(where, name, lo, hi, f)
	api[name] = function(...)
		local n = select("#", ...); if where ~= "" and where ~= side then error(name .. " is " .. where .. " only", 2) end
		if string.sub(name, 1, 2) == "Ui" and not inDraw then error(name .. " outside draw", 2) end
		if n < lo or n > hi then error(name .. " got " .. n .. " arguments", 2) end
		for i = 1, n do local v = select(i, ...); if v == nil then error(name .. " argument " .. i .. " is nil", 2) end; if type(v) == "number" and v ~= v then error(name .. " argument " .. i .. " is not a number", 2) end end
		calls[name] = (calls[name] or 0) + 1; if f then return f(...) end
	end
end
local function V3(x, y, z) return { x or 0, y or 0, z or 0 } end
local function copy(v) return { unpack(v) } end
local w = { time = 0, pos = V3(), vel = V3(), hp = 0.4, down = {}, hit = {}, key = "", wheel = 0, mx = 0, my = 0, car = 0, reg = {}, bodies = {}, walk = 7, next = 500, tags = {}, params = {},
	ammo = { gun = 5, sledge = 0, rocket = 2 }, on = { gun = true, sledge = true, rocket = false }, grounded = true,
	env = { rain = { 0 }, wetness = { 0 }, puddleamount = { 0 }, sunBrightness = { 2 }, sunColorTint = { 1, 1, 1 }, skyboxbrightness = { 1 }, ambient = { 1 }, nightlight = { false }, fogColor = { 1, 1, 1 }, fogParams = { 0, 100, 1, 4 }, snowamount = { 0, 0 }, snowdir = { 0, -1, 0, 0 }, slippery = { 0 } },
	post = { colorbalance = { 1, 1, 1 }, saturation = { 1 }, bloom = { 1 } } }
local function crates() for i = 1, 6 do w.bodies[i] = { p = V3(i * 1.5, 1, -4), v = V3(), a = V3(), dyn = true } end end
crates(); w.bodies[7] = { p = V3(3, 1, 9), v = V3(), a = V3(), dyn = true, car = 70 }; w.bodies[99] = { p = V3(), v = V3(), a = V3() }
local function flat4(v) return table.concat({ tostring(v[1]), tostring(v[2]), tostring(v[3]), tostring(v[4]) }, ",") end
local envStart = {}; for k, v in pairs(w.env) do envStart[k] = flat4(v) end
local function B(h) return w.bodies[h] or error("body " .. tostring(h) .. " is gone", 3) end
local function T(p, r) return { pos = p or V3(), rot = r or { 0, 0, 0, 1 } } end
local function len(a) return math.sqrt(a[1] ^ 2 + a[2] ^ 2 + a[3] ^ 2) end
local function eye() return T(V3(w.pos[1], w.pos[2] + 1.7, w.pos[3])) end
def("", "Vec", 0, 3, V3)
def("", "VecAdd", 2, 2, function(a, b) return V3(a[1] + b[1], a[2] + b[2], a[3] + b[3]) end)
def("", "VecSub", 2, 2, function(a, b) return V3(a[1] - b[1], a[2] - b[2], a[3] - b[3]) end)
def("", "VecScale", 2, 2, function(a, k) return V3(a[1] * k, a[2] * k, a[3] * k) end)
def("", "VecLength", 1, 1, len)
def("", "VecNormalize", 1, 1, function(a) local l = len(a); if l == 0 then return V3() end; return V3(a[1] / l, a[2] / l, a[3] / l) end)
def("", "VecCross", 2, 2, function(a, b) return V3(a[2] * b[3] - a[3] * b[2], a[3] * b[1] - a[1] * b[3], a[1] * b[2] - a[2] * b[1]) end)
def("", "VecLerp", 3, 3, function(a, b, t) return V3(a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t) end)
def("", "Transform", 0, 2, T); def("", "TransformCopy", 1, 1, function(t) return T(copy(t.pos), copy(t.rot)) end)
def("", "TransformToParentVec", 2, 2, function(t, v) return copy(v) end); def("", "TransformToParentPoint", 2, 2, function(t, v) return V3(t.pos[1] + v[1], t.pos[2] + v[2], t.pos[3] + v[3]) end); def("", "QuatLookAt", 2, 2, function() return { 0, 0, 0, 1 } end)
def("", "GetTime", 0, 0, function() return w.time end); def("", "GetFps", 0, 0, function() return 60 end); def("", "GetRandomDirection", 0, 1, function(l) return V3(0, l or 1, 0) end)
def("", "GetPlayerWalkingSpeed", 0, 1, function() return w.walk end); def("server", "SetPlayerWalkingSpeed", 1, 2, function(v) w.walk = v end)
def("", "GetPlayerParam", 1, 2, function(n) return ({ jumpSpeed = 4.5, CollisionMask = 255 })[n] end); def("server", "SetPlayerParam", 2, 3, function(n, v) w.params[n] = v end)
def("", "GetPlayerPos", 0, 1, function() return copy(w.pos) end); def("", "GetPlayerTransform", 0, 1, function() return T(copy(w.pos)) end); def("server", "SetPlayerTransform", 1, 2, function(t) w.pos = copy(t.pos) end)
def("", "GetPlayerCameraTransform", 0, 1, eye); def("client", "GetCameraTransform", 0, 0, eye)
def("", "GetPlayerVelocity", 0, 1, function() return copy(w.vel) end); def("server", "SetPlayerVelocity", 1, 2, function(v) w.vel = copy(v) end)
def("", "GetPlayerHealth", 0, 1, function() return w.hp end); def("server", "SetPlayerHealth", 1, 2, function(v) w.hp = v end); def("server", "DisablePlayerDamage", 1, 1); def("", "IsPlayerGrounded", 0, 1, function() return w.grounded end)
def("", "IsPlayerHost", 0, 1, function() return true end); def("", "GetLocalPlayer", 0, 0, function() return 1 end); def("", "GetPlayerVehicle", 0, 1, function() return w.car end); def("server", "SetPlayerVehicle", 1, 2, function(v) w.car = v end); def("", "GetToolBody", 0, 1, function() return 99 end)
def("", "GetVehicleBody", 1, 1, function() return 7 end); def("", "GetVehicleTransform", 1, 1, function() return T(copy(w.bodies[7].p)) end); def("", "FindVehicles", 0, 2, function() return { 70 } end)
def("", "FindBodies", 0, 2, function(t) local l = {}; if t == "valuable" or t == "target" then for h = (t == "target" and 3 or 1), (t == "target" and 3 or 2) do if w.bodies[h] then l[#l + 1] = h end end; return l end; for h, g in pairs(w.tags) do if g == t and w.bodies[h] then l[#l + 1] = h end end; return l end)
def("", "GetBodyTransform", 1, 1, function(h) return T(copy(B(h).p)) end); def("", "SetBodyTransform", 2, 2, function(h, t) B(h).p = copy(t.pos) end); def("", "GetBodyCenterOfMass", 1, 1, function(h) B(h); return V3() end)
def("", "GetBodyVelocity", 1, 1, function(h) return copy(B(h).v) end); def("", "SetBodyVelocity", 2, 2, function(h, v) B(h).v = copy(v) end); def("", "GetBodyAngularVelocity", 1, 1, function(h) return copy(B(h).a) end); def("", "SetBodyAngularVelocity", 2, 2, function(h, v) B(h).a = copy(v) end)
def("", "IsBodyDynamic", 1, 1, function(h) return B(h).dyn == true end); def("", "GetBodyPlayer", 1, 1, function() return 0 end); def("", "GetBodyVehicle", 1, 1, function(h) return B(h).car or 0 end); def("", "GetShapeBody", 1, 1, function(s) return s end)
def("", "GetBodyBounds", 1, 1, function(h) local p = B(h).p; return V3(p[1] - .5, p[2] - .5, p[3] - .5), V3(p[1] + .5, p[2] + .5, p[3] + .5) end); def("", "DrawBodyOutline", 1, 5, function(h) B(h) end)
def("", "IsHandleValid", 1, 1, function(h) return w.bodies[h] ~= nil end); def("", "Delete", 1, 1, function(h) B(h); w.bodies[h] = nil end); def("", "GetEntityType", 1, 1, function(h) return w.bodies[h] and "body" or "shape" end); def("", "SetTag", 2, 3, function(h, t) w.tags[h] = t end)
for _, n in ipairs({ "QueryRequire", "QueryRejectVehicle", "QueryRejectBody" }) do def("", n, 1, 1) end; def("", "QueryRejectPlayer", 0, 1); def("", "QueryRaycast", 3, 5, function() return true, 5, V3(0, 1, 0), w.bodies[1] and 1 or 0 end)
def("", "QueryAabbBodies", 2, 2, function(a, b) local l = {}; for h, o in pairs(w.bodies) do local p, inside = o.p, true; for i = 1, 3 do if p[i] < a[i] or p[i] > b[i] then inside = false end end; if inside then l[#l + 1] = h end end; return l end)
def("server", "SetGravity", 1, 1, function(v) w.grav = v[2] end); def("server", "SetTimeScale", 1, 1, function(v) assert(v >= 0 and v <= 2) end); def("server", "Explosion", 2, 3, function(p, z) assert(z >= 0.5 and z <= 4, "explosion size") end)
def("server", "Shoot", 2, 6, function(o, d, t) assert(({ bullet = 1, rocket = 1, gun = 1, shotgun = 1 })[t]) end); def("server", "MakeHole", 2, 5, function(p, a, b, c) assert(b <= a and c <= b) end)
def("server", "SpawnFire", 1, 1); def("server", "RemoveAabbFires", 2, 2); def("server", "PaintRGBA", 5, 7, function(p, r) assert(r <= 5) end)
def("", "ListKeys", 1, 1, function() return { "gun", "sledge", "rocket" } end); def("server", "SetToolEnabled", 2, 3, function(t, v) w.on[t] = v end); def("", "IsToolEnabled", 1, 2, function(t) return w.on[t] end); def("server", "SetToolAmmo", 2, 3, function(t, v) w.ammo[t] = v end); def("", "GetToolAmmo", 1, 2, function(t) return w.ammo[t] end)
def("", "GetEnvironmentProperty", 1, 1, function(n) if not w.env[n] then error("sky has no " .. n) end; return unpack(w.env[n]) end)
def("server", "SetEnvironmentProperty", 2, 5, function(n, ...) local a = { ... }; for i = 1, #a do assert(type(a[i]) == type(w.env[n][i]), n .. " value " .. i) end; w.env[n] = a end)
def("", "GetPostProcessingProperty", 1, 1, function(n) return unpack(w.post[n]) end); def("", "SetPostProcessingProperty", 2, 4, function(n, ...) w.post[n] = { ... } end)
def("", "Spawn", 2, 4, function(xml)
	local l, o, c = {}, select(2, string.gsub(xml, "<body", "")), select(2, string.gsub(xml, "</body>", "")); assert(o == c and o > 0, "bad xml " .. xml)
	for z in string.gmatch(xml, "size='([^']+)'") do for q in string.gmatch(z, "%S+") do assert(tonumber(q) >= 1 and tonumber(q) == math.floor(tonumber(q)), "size " .. z) end end
	for i = 1, o do w.next = w.next + 1; w.bodies[w.next] = { p = V3(i, 1, -5), v = V3(), a = V3(), dyn = string.find(xml, "dynamic") ~= nil }; l[#l + 1] = w.next; l[#l + 1] = 100000 + w.next end
	return l
end)
def("", "InputPressed", 1, 2, function(k) return w.hit[k] == true end); def("", "InputDown", 1, 2, function(k) return w.down[k] == true end); def("", "InputValue", 1, 2, function(k) return k == "mousewheel" and w.wheel or 0 end); def("", "InputLastPressedKey", 0, 1, function() return w.key end)
local function key(k) if not string.match(k, "^[a-z0-9%.%-_]+$") then error("bad registry name " .. k, 3) end end
for n, d in pairs({ Bool = false, Float = 0, String = "" }) do
	def("", "Get" .. n, 1, 1, function(k) key(k); local v = w.reg[k]; if v == nil then return d end; return v end)
	def("", "Set" .. n, 2, 3, function(k, v) key(k); assert(type(v) == type(d), k); w.reg[k] = v end)
end
def("", "HasKey", 1, 1, function(k) key(k); return w.reg[k] ~= nil end)
def("", "PauseMenuButton", 1, 3, function() return false end); def("", "SetPaused", 1, 1); def("client", "SetCameraFov", 1, 1, function(v) assert(v >= 10 and v <= 170) end); def("client", "RequestThirdPerson", 1, 1, function(v) assert(type(v) == "boolean") end); def("", "PointLight", 4, 5)
def("", "ParticleReset", 0, 0); def("", "ParticleType", 1, 1, function(t) assert(t == "smoke" or t == "plain") end); def("", "ParticleColor", 3, 6); for _, n in ipairs({ "Radius", "Alpha", "Emissive", "Gravity", "Collide" }) do def("", "Particle" .. n, 1, 5) end; def("", "SpawnParticle", 3, 3)

-- Menu drawing, written down so it can be turned into a picture
local st, stack, pic = nil, {}, {}
local function fresh() return { x = 0, y = 0, rot = 0, c = { 1, 1, 1, 1 }, f = 1, al = "left top", size = 20, font = "", w = 1920, h = 1080, clip = { 0, 0, 1920, 1080 } } end
local function rec(kind, a, b, r, s) local c = st.c; pic[#pic + 1] = { kind, st.x, st.y, a, b, r, st.rot, c[1], c[2], c[3], c[4] * st.f, st.clip[1], st.clip[2], st.clip[3], st.clip[4], st.al, st.size, st.font, s or "" } end
def("", "UiPush", 0, 0, function() local n = {}; for k, v in pairs(st) do n[k] = v end; stack[#stack + 1] = st; st = n end); def("", "UiPop", 0, 0, function() st = table.remove(stack) or error("too many UiPop") end)
def("", "UiTranslate", 2, 2, function(x, y) local a = -math.rad(st.rot); st.x, st.y = st.x + x * math.cos(a) - y * math.sin(a), st.y + x * math.sin(a) + y * math.cos(a) end); def("", "UiRotate", 1, 1, function(a) st.rot = st.rot + a end); def("", "UiAlign", 1, 1, function(a) st.al = a end)
def("", "UiColor", 3, 4, function(r, g, b, a) st.c = { r, g, b, a or 1 } end); def("", "UiColorFilter", 3, 4, function(r, g, b, a) st.f = st.f * (a or 1) end); def("", "UiFont", 2, 2, function(f, z) assert(z >= 10 and z <= 100, "font size " .. z); st.font = f; st.size = z end)
def("", "UiRect", 2, 2, function(a, b) rec("box", a, b, 0) end); def("", "UiRoundedRect", 3, 3, function(a, b, r) rec("box", a, b, r) end); def("", "UiRoundedRectOutline", 4, 4, function(a, b, r) rec("edge", a, b, r) end); def("", "UiCircle", 1, 1, function(r) rec("box", r * 2, r * 2, r) end); def("", "UiCircleOutline", 2, 2, function(r) rec("edge", r * 2, r * 2, r) end)
def("", "UiText", 1, 3, function(s) rec("text", 0, 0, 0, s) end); def("", "UiGetTextSize", 1, 1, function(s) return #s * st.size * 0.5, st.size end); def("", "UiBackgroundBlur", 1, 1); def("", "UiMakeInteractive", 0, 0); def("", "UiGetMousePos", 0, 0, function() return w.mx, w.my end)
def("", "UiWidth", 0, 0, function() return st.w end); def("", "UiHeight", 0, 0, function() return st.h end); def("", "UiCenter", 0, 0, function() return st.w / 2 end); def("", "UiMiddle", 0, 0, function() return st.h / 2 end)
def("", "UiWindow", 2, 4, function(a, b, c) st.w, st.h = a, b; if c then st.clip = { st.x, st.y, a, b } end end); def("", "UiWorldToPixel", 1, 1, function(p) return 960 + p[1] * 70, 540 - p[2] * 40, 9 end)

local shared = {}
local function sideEnv()
	return setmetatable({ shared = shared, server = {}, client = {} }, { __index = function(_, k) if api[k] then return api[k] end; local g = _G[k]; if g ~= nil then return g end; error("unknown name " .. tostring(k), 2) end })
end
local S, C = sideEnv(), sideEnv()
def("client", "ServerCall", 1, 12, function(n, ...) local f = S.server[string.match(n, "^server%.(%w+)$")] or error("no " .. n); side = "server"; f(...); side = "client" end)
for _, e in ipairs({ S, C }) do side = e == S and "server" or "client"; local f = assert(loadstring(SOURCE, "main.lua")); setfenv(f, e); f() end
local function draw() side = "client"; st = fresh(); stack = {}; pic = {}; inDraw = true; C.client.draw(); inDraw = false; assert(#stack == 0, "UiPush left open") end
local function frame(n) for i = 1, n or 1 do w.time = w.time + 1 / 60; side = "server"; S.server.tick(1 / 60); S.server.update(1 / 60); side = "client"; C.client.tick(1 / 60); draw(); w.hit = {}; w.key = ""; w.wheel = 0 end end
local shots = {}
local function shot(name) shots[#shots + 1] = "#" .. name; for _, c in ipairs(pic) do shots[#shots + 1] = table.concat(c, "|") end end
-- Finds a text by its size: 19 = page, 20 = mod, 17 = thing, 16 = label in the world
local function place(s, size) for _, f in ipairs(pic) do if f[1] == "text" and f[19] == s and f[17] == size then return f[2], f[3], f[3] > f[13] + 8 and f[3] < f[13] + f[15] - 20 end end end
local function click(x, y, b) b = b or "lmb"; w.mx, w.my = x, y; w.hit[b] = true; w.down[b] = true; frame(); w.down = {}; frame(2) end
local function go(p) local x, y = place(p, 19); click(x + 20, y) end
local function reach(name, size) size = size or 20; w.mx, w.my = 1000, 600; w.wheel = 100; frame(2); for i = 1, 80 do local x, y, ok = place(name, size); if x and ok then return x, y end; w.wheel = -1; frame() end; error("cannot find " .. name) end
local function try(what, f, ...) local ok, e = pcall(f, ...); if not ok then side = "client"; inDraw = false; w.down = {}; w.hit = {}; check(what, false, e) end end

side = "server"; S.server.init(); side = "client"; C.client.init(); frame(3)
check("menu starts closed", not place("Player", 19)); w.hit.insert = true; frame(20); check("Insert opens the menu", place("Player", 19) ~= nil); shot("home")
local rows = C.rows; say(#rows .. " mods, " .. #C.THINGS .. " things to spawn")
local seen = {}; for _, r in ipairs(rows) do assert(not seen[r.id], "twice: " .. r.id); seen[r.id] = true; assert(string.match(r.id, "^[a-z]+$")) end
local wrong = {}
local function rowtest(r)
	local x, y = reach(r.name); local left = x - 18
	local function want(v, how) if S.V[r.id] ~= v then wrong[#wrong + 1] = r.id .. " " .. how .. " " .. tostring(S.V[r.id]) end end
	if r.kind == "switch" then click(x + 30, y); want(not r.def, "on"); frame(40); click(x + 30, y); want(r.def, "off")
	elseif r.kind == "choice" then for i = 1, #r.list do click(left + 440, y + 8); want(i % #r.list + 1, "step"); frame(6) end
	elseif r.kind == "slider" then local bx = left + 472 - 198; w.mx, w.my = bx + 60, y; w.hit.lmb = true; w.down.lmb = true; frame(2); w.mx = bx + 400; frame(2); want(r.hi, "top"); frame(10); w.mx = bx - 300; frame(2); want(r.lo, "low"); frame(10); w.down = {}; frame(2)
	elseif r.id ~= "menukey" and r.id ~= "off" then click(x + 30, y); frame(200) end
end
for _, p in ipairs(C.PAGES) do if p ~= "Home" then
	go(p); frame(20); shot(string.lower(p))
	for _, r in ipairs(rows) do if r.page == p then w.car = p == "Vehicles" and 70 or 0; crates(); try("row " .. r.id, rowtest, r) end end
end end
check("every switch, slider and choice reached the server", #wrong == 0, table.concat(wrong, ", "))
w.car = 0; go("Settings"); local x, y = reach("Switch everything off"); click(x, y); frame(10)
local left = {}; for _, r in ipairs(rows) do if r.kind ~= "button" and r.page ~= "Settings" and S.V[r.id] ~= r.def then left[#left + 1] = r.id end end; check("switch everything off", #left == 0, table.concat(left, ", "))
local off = {}; for k, v in pairs(w.env) do if flat4(v) ~= envStart[k] then off[#off + 1] = k end end; check("the level's own sky is back", #off == 0, table.concat(off, ", ")); check("gravity is back", w.grav == -10, w.grav); check("colors are back", w.post.saturation[1] == 1 and w.post.bloom[1] == 1 and w.post.colorbalance[1] == 1)
-- Spawning by clicking
crates(); go("Spawn"); calls.Spawn = 0; for _, t in ipairs(C.THINGS) do try("thing " .. t.name, function() local x, y = reach(t.name, 17); click(x, y); frame(4) end) end; check("every thing spawns", calls.Spawn == #C.THINGS, calls.Spawn); frame(20); shot("things")
local e0 = calls.Explosion or 0; x, y = reach("Set off all bombs"); click(x, y); frame(120); check("bombs go off", (calls.Explosion or 0) - e0 == 7, (calls.Explosion or 0) - e0)
x, y = reach("Remove what I spawned"); click(x, y); frame(5); local n = 0; for h in pairs(w.bodies) do if h > 500 then n = n + 1 end end; check("spawned things are removed", n == 0, n)
-- Search, favorites, keys
click(1300, 200); for k in string.gmatch("grav", ".") do w.key = k; frame() end; frame(3); check("search finds gravity", place("Gravity", 20) ~= nil and not place("Fly", 20)); shot("search"); w.hit.insert = true; frame(3); w.key = "esc"; w.hit.esc = true; frame(3); check("Esc leaves the search first", place("Player", 19) ~= nil)
go("Player"); x, y = reach("Heal"); click(x, y, "rmb"); check("right click makes a favorite", w.reg["savegame.mod.apex.f.heal"] == true)
x, y = reach("God mode"); click(x, y, "mmb"); w.key = "g"; frame(2); w.hit.esc = true; frame(20); check("Esc closes the menu", not place("Player", 19)); w.hit.g = true; frame(3); check("a key switches a mod", S.V.god == true); w.hp = 0.2; frame(2); check("god mode heals", w.hp == 1); w.hit.g = true; frame(2)
-- Effects with the menu closed
local function set(id, v) side = "server"; S.server.set(id, v); C.V[id] = v; side = "client" end
set("fly", true); w.down = { up = true, shift = true }; frame(2); check("flying forward", math.abs(w.vel[3] + 45) < 0.1, w.vel[3]); w.down = {}; frame(2); check("flying holds still", len(w.vel) == 0); set("ghost", true); check("walls off", w.params.CollisionMask == 0); set("fly", false); check("walls on again", w.params.CollisionMask == 255); set("ghost", false)
for i, p in ipairs(C.byId.power.list) do if i > 1 then crates(); set("power", i); w.hit.mmb = true; try("power " .. p, frame, 5) end end; set("power", 1); check("black hole is there", shared.hole ~= false); frame(420); check("and closes with a bang", shared.hole == false)
crates(); for _, id in ipairs({ "fvehicle", "fvalue", "ftarget", "fbomb", "lines", "outline" }) do set(id, true) end; for _, id in ipairs({ "trail", "ring", "fall", "cross" }) do set(id, 2) end; set("god", true); w.vel = V3(3, 0, 0); frame(60); shot("hud"); check("finder draws names", place("Vehicle", 16) ~= nil and place("Valuable", 16) ~= nil)
check("nothing remembered without asking", w.reg["savegame.mod.apex.v.god"] == nil)
local t0 = os.clock(); w.hit.insert = true; frame(300); say(string.format("300 frames with the menu open: %.1f ms each", (os.clock() - t0) / 300 * 1000))
say(fails .. " failed"); REPORT = table.concat(out, "\n"); SHOTS = table.concat(shots, "\n")
