#version 2
-- Apex Teardown 1.0.0
-- Made by Apex Studios. Do not sell it, rename it or take this mark out.
-- The host decides: the menu only opens for the player who runs the game. Server parts change the world, client parts draw.

VERSION = "1.0.0"
PAGES = { "Home", "Player", "Tools", "Destroy", "Physics", "Vehicles", "Spawn", "World", "Visuals", "Finder", "Settings" }
-- Settings of another mod: they do nothing alone, so they do not count as running
QUIET = { flyspeed = true, ghost = true, size = true, rapid = true, reach = true, boostpower = true, lines = true, outline = true, frange = true }
rows, byId, V = {}, {}, {}

---------------------------------------------------------------- the list of mods, the same on both sides
local page, group = "Player", ""
local function at(p, g) page, group = p, g end
local function add(r) r.page = page; r.group = group; rows[#rows + 1] = r; byId[r.id] = r; if r.kind ~= "button" then V[r.id] = r.def end end
local function switch(id, name, hint, def) add({ id = id, kind = "switch", name = name, hint = hint, def = def or false }) end
local function slider(id, name, hint, lo, hi, step, def, unit) add({ id = id, kind = "slider", name = name, hint = hint, lo = lo, hi = hi, step = step, def = def, unit = unit or "" }) end
local function choice(id, name, hint, list) add({ id = id, kind = "choice", name = name, hint = hint, list = list, def = 1 }) end
local function button(id, name, hint) add({ id = id, kind = "button", name = name, hint = hint }) end

at("Player", "Stay alive")
switch("god", "God mode", "Nothing can hurt you")
button("heal", "Heal", "Full health")
at("Player", "Move")
slider("speed", "Walk speed", "Walking and running", 1, 8, 0.1, 1, "x")
slider("jump", "Jump height", "How hard you jump", 1, 5, 0.1, 1, "x")
switch("airjump", "Endless jumps", "Jump again in the air")
switch("fly", "Fly", "WASD, Space up, Ctrl down, Shift fast")
slider("flyspeed", "Fly speed", "How fast you fly", 5, 80, 1, 18)
switch("ghost", "Fly through walls", "Works while you fly")
at("Player", "Places")
button("look", "Teleport where you look", "Up to 300 meters away")
button("spot", "Remember this spot", "For the button next to it")
button("back", "Back to the spot", "Where you pressed remember")

at("Tools", "Your tools")
switch("ammo", "Endless ammo", "Every tool you own stays full")
button("alltools", "Get every tool", "For this level, mod tools too")
at("Tools", "Power")
choice("power", "Middle click power", "Aim and press the middle mouse button", { "Off", "Explosion", "Rocket", "Shotgun", "Hole", "Fire", "Push", "Pull", "Delete", "Black hole", "Paint", "Launch" })
slider("size", "Power strength", "How big or strong it is", 0.5, 4, 0.1, 1.5)
switch("rapid", "Hold to repeat", "Ten times a second")

at("Destroy", "Big ones")
button("nuke", "Nuke", "Rings of explosions where you look")
button("strike", "Air strike", "Rockets fall where you look")
button("line", "Bomb line", "Explosions from you to where you look")
button("dig", "Giant hole", "A clean hole where you look")
at("Destroy", "Keeps going")
switch("rain", "Rocket rain", "Rockets fall around you")
switch("boomwalk", "Explosive steps", "Use God mode with it")
switch("firewalk", "Fire trail", "You leave fire behind")
at("Destroy", "Fire")
button("burn", "Set fire around me", "A ring of fire")
button("calm", "Put out all fires", "Within 200 meters")

at("Physics", "World")
slider("gravity", "Gravity", "0 is space", -1, 4, 0.1, 1, "x")
slider("time", "Game speed", "Below 1 is slow motion", 0.1, 2, 0.05, 1, "x")
at("Physics", "Loose things near you")
slider("reach", "Reach", "How far these work", 5, 60, 1, 25, " m")
switch("freeze", "Freeze", "Loose things hang still")
switch("float", "Float", "Loose things rise slowly")
switch("magnet", "Magnet", "Loose things come to you")
switch("spin", "Spin", "Loose things turn around")
switch("shield", "Shield", "Loose things are pushed away")
button("push", "Shockwave", "One big push away from you")
button("lift", "Throw everything up", "One big push up")
button("clean", "Remove loose things", "Vehicles stay")

at("Vehicles", "The one you drive")
switch("boost", "Boost with Shift", "Pushes you forward")
slider("boostpower", "Boost strength", "How hard it pushes", 10, 120, 1, 40)
switch("carfly", "Flying cars", "Space up, Ctrl down")
button("hop", "Car jump", "Straight up")
button("flip", "Turn it upright", "When you lie on the roof")
button("halt", "Stop at once", "From any speed")
at("Vehicles", "Around you")
button("enter", "Get into the closest", "Vehicle near you")
button("fetch", "Bring the closest to me", "It lands in front of you")

at("Spawn", "How it spawns")
choice("material", "Material", "For the building blocks", { "Wood", "Glass", "Metal", "Hard metal", "Plastic", "Plaster", "Masonry", "Rock", "Ice", "Foliage" })
slider("scale", "Size", "Of the building blocks", 0.5, 3, 0.1, 1, "x")
slider("many", "How many", "With each click", 1, 10, 1, 1)
switch("solid", "Fixed in place", "Off: they can fall and roll")
button("bombs", "Set off all bombs", "The ones you spawned")
button("undo", "Remove what I spawned", "All of it")

at("World", "Sky")
choice("light", "Light", "Time of day", { "Normal", "Morning", "Bright", "Sunset", "Night", "Blood moon" })
choice("weather", "Weather", "Changes the whole level", { "Normal", "Clear", "Rain", "Storm", "Fog", "Snow" })
at("World", "Ground")
slider("wet", "Wet ground", "0 leaves it alone", 0, 1, 0.05, 0)
switch("slip", "Slippery ground", "Everything slides")

at("Visuals", "Around you")
choice("trail", "Trail", "Follows you", { "Off", "Frost", "Fire", "Gold", "Rainbow", "Smoke" })
choice("fall", "Falling", "Only you see it", { "Off", "Snowflakes", "Petals", "Embers", "Stars" })
choice("ring", "Lights", "Circle around you", { "Off", "Frost", "Fire", "Gold", "Rainbow" })
at("Visuals", "Picture")
choice("filter", "Filter", "Changes all colors", { "Off", "Frost", "Warm", "Noir", "Vapor", "Neon", "Old film", "Toxic" })
slider("color", "Color strength", "0 is black and white", 0, 2, 0.05, 1, "x")
slider("bloom", "Glow", "Bright things shine", 1, 6, 0.1, 1, "x")
switch("rainbow", "Rainbow world", "All colors turn around")
at("Visuals", "Camera")
slider("fov", "View width", "90 is normal", 50, 140, 1, 90)
switch("third", "Third person", "See yourself")
choice("cross", "Crosshair", "In the middle", { "Off", "Circle", "Dot", "Cross" })

at("Finder", "Show with names")
switch("fvehicle", "Vehicles", "All in the level")
switch("fvalue", "Valuables", "Things worth money")
switch("ftarget", "Mission targets", "What the mission wants")
switch("fbomb", "Your bombs", "The ones you spawned")
at("Finder", "How")
switch("lines", "Lines", "From you to each one")
switch("outline", "Glowing edges", "Seen through walls")
slider("frange", "Range", "How far away", 20, 500, 10, 200, " m")

at("Settings", "On the screen")
switch("mark", "Name at the top", "Apex, made by Apex Studios", true)
switch("list", "List of running mods", "At the right edge", true)
at("Settings", "Menu")
button("menukey", "Menu key", "Click, then press the new key")
button("off", "Switch everything off", "All mods back to normal")
switch("keep", "Remember my mods", "They are on again next time")

-- Things to spawn: boxes with a place, a size in voxels (ten are one meter) and a color. {x, y, z, w, h, d, color, material}
local W, D, L, F, M, R = "0.62 0.44 0.28", "0.30 0.20 0.13", "0.85 0.93 1", "0.30 0.62 0.32", "0.45 0.5 0.56", "0.75 0.2 0.2"
THINGS = {
	{ name = "Block", block = true, { 0, 0, 0, 10, 10, 10 } }, { name = "Plank", block = true, { 0, 0, 0, 30, 2, 6 } }, { name = "Pillar", block = true, { 0, 0, 0, 5, 40, 5 } }, { name = "Wall", block = true, { 0, 0, 0, 40, 25, 2 } },
	{ name = "Floor", block = true, { 0, 0, 0, 50, 2, 50 } }, { name = "Tiny cube", block = true, { 0, 0, 0, 3, 3, 3 } }, { name = "Big cube", block = true, { 0, 0, 0, 30, 30, 30 } },
	{ name = "Stairs", block = true, { 0, 0, 0, 14, 3, 4 }, { 0, 3, 4, 14, 3, 4 }, { 0, 6, 8, 14, 3, 4 }, { 0, 9, 12, 14, 3, 4 }, { 0, 12, 16, 14, 3, 4 }, { 0, 0, 4, 14, 3, 16 }, { 0, 3, 8, 14, 3, 12 }, { 0, 6, 12, 14, 3, 8 }, { 0, 9, 16, 14, 3, 4 } },
	{ name = "Table", { 0, 7, 0, 16, 1, 10, W }, { 0, 0, 0, 1, 7, 1, D }, { 15, 0, 0, 1, 7, 1, D }, { 0, 0, 9, 1, 7, 1, D }, { 15, 0, 9, 1, 7, 1, D } },
	{ name = "Chair", { 0, 4, 0, 5, 1, 5, W }, { 0, 5, 4, 5, 6, 1, W }, { 0, 0, 0, 1, 4, 1, D }, { 4, 0, 0, 1, 4, 1, D }, { 0, 0, 4, 1, 4, 1, D }, { 4, 0, 4, 1, 4, 1, D } },
	{ name = "Tree", { 6, 0, 6, 3, 18, 3, D }, { 0, 16, 0, 15, 9, 15, F, "foliage" }, { 3, 25, 3, 9, 6, 9, F, "foliage" } },
	{ name = "Snowman", { 0, 0, 0, 12, 10, 12, "0.93 0.96 1", "plaster" }, { 2, 10, 2, 8, 7, 8, "0.93 0.96 1", "plaster" }, { 3, 17, 3, 6, 6, 6, "0.93 0.96 1", "plaster" }, { 5, 19, 1, 2, 1, 2, "0.95 0.5 0.15", "plaster" }, { 2, 23, 2, 8, 1, 8, "0.1 0.1 0.12", "plaster" }, { 4, 24, 4, 4, 4, 4, "0.1 0.1 0.12", "plaster" } },
	{ name = "Hut", { 0, 0, 0, 40, 1, 36, D }, { 0, 1, 0, 2, 22, 36, W }, { 38, 1, 0, 2, 22, 36, W }, { 2, 1, 34, 36, 22, 2, W }, { 2, 1, 0, 13, 22, 2, W }, { 25, 1, 0, 13, 22, 2, W }, { 15, 19, 0, 10, 4, 2, W }, { -2, 23, -2, 44, 2, 40, R } },
	{ name = "Glass house", { 0, 0, 0, 40, 1, 40, M, "metal" }, { 0, 1, 0, 1, 24, 40, L, "glass" }, { 39, 1, 0, 1, 24, 40, L, "glass" }, { 1, 1, 39, 38, 24, 1, L, "glass" }, { 1, 1, 0, 14, 24, 1, L, "glass" }, { 25, 1, 0, 14, 24, 1, L, "glass" }, { 0, 25, 0, 40, 1, 40, M, "metal" } },
	{ name = "Tower", { 0, 0, 0, 24, 2, 24, M, "masonry" }, { 0, 2, 0, 3, 90, 3, M, "masonry" }, { 21, 2, 0, 3, 90, 3, M, "masonry" }, { 0, 2, 21, 3, 90, 3, M, "masonry" }, { 21, 2, 21, 3, 90, 3, M, "masonry" }, { 0, 30, 0, 24, 2, 24, W }, { 0, 60, 0, 24, 2, 24, W }, { 0, 92, 0, 24, 2, 24, R } },
	{ name = "Dominoes", apart = true, { 0, 0, 0, 10, 20, 2, R }, { 0, 0, 10, 10, 20, 2, W }, { 0, 0, 20, 10, 20, 2, R }, { 0, 0, 30, 10, 20, 2, W }, { 0, 0, 40, 10, 20, 2, R }, { 0, 0, 50, 10, 20, 2, W }, { 0, 0, 60, 10, 20, 2, R }, { 0, 0, 70, 10, 20, 2, W } },
	{ name = "Bomb", bomb = true, { 0, 0, 0, 6, 8, 6, R, "metal" }, { 1, 8, 1, 4, 1, 4, "0.12 0.12 0.14", "metal" }, { 2, 9, 2, 2, 2, 2, "1 0.8 0.2", "plastic" } },
	{ name = "Bomb wall", bomb = true, apart = true, { 0, 0, 0, 6, 8, 6, R, "metal" }, { 12, 0, 0, 6, 8, 6, R, "metal" }, { 24, 0, 0, 6, 8, 6, R, "metal" }, { 0, 8, 0, 6, 8, 6, R, "metal" }, { 12, 8, 0, 6, 8, 6, R, "metal" }, { 24, 8, 0, 6, 8, 6, R, "metal" } },
}

local function clamp(x, a, b) return math.max(a, math.min(b, x)) end
local function num(x, other) if type(x) == "number" then return x end return other end
local function rnd(a, b) return a + (b - a) * math.random() end

---------------------------------------------------------------- server: changes the world
local host, spot, jobs, made, near, nearAt, base, clock = 0, nil, {}, {}, {}, 0, nil, 0
local hole, rocketAt, stepAt, env, envOn = nil, 0, 0, {}, false

function server.init()
	base = { walk = num(GetPlayerWalkingSpeed(), 7), jump = num(GetPlayerParam("jumpSpeed"), 0), mask = num(GetPlayerParam("CollisionMask"), 255) }
	if base.walk < 1 then base.walk = 7 end
	if base.jump < 1 then base.jump = 4 end
	shared.hole = false
end

function server.hello(id) host = id end

local function later(t, f) jobs[#jobs + 1] = { t = clock + t, f = f } end
local function eye() return VecAdd(GetPlayerPos(), Vec(0, 1, 0)) end

-- Loose things around the player. Looking for them every frame would be slow, so the list is a quarter of a second old at most.
local function loose()
	if clock < nearAt then return near end
	nearAt = clock + 0.25; near = {}
	local p, r, car, tool = GetPlayerPos(), V.reach, GetPlayerVehicle(), GetToolBody()
	local own = car ~= 0 and GetVehicleBody(car) or 0
	QueryRequire("physical dynamic")
	local list = QueryAabbBodies(VecSub(p, Vec(r, r, r)), VecAdd(p, Vec(r, r, r)))
	for i = 1, #list do local b = list[i]; if b ~= own and b ~= tool and IsBodyDynamic(b) and GetBodyPlayer(b) == 0 then near[#near + 1] = b end end
	return near
end
local function middle(b) return TransformToParentPoint(GetBodyTransform(b), GetBodyCenterOfMass(b)) end
local function shove(b, dir, speed) SetBodyVelocity(b, VecAdd(GetBodyVelocity(b), VecScale(dir, speed))) end
local function away(b, from, d) local v = VecSub(middle(b), from); local n = VecLength(v); if n < 0.05 then return Vec(0, 1, 0), n end return VecScale(v, (d or 1) / n), n end

-- The level's own sky is read once, so "Normal" brings back exactly what was there
local function sky(name, ...)
	if not env[name] then env[name] = { GetEnvironmentProperty(name) } end
	if #env[name] > 0 then SetEnvironmentProperty(name, ...) end
end
local function paintSky()
	for name, was in pairs(env) do if #was > 0 then SetEnvironmentProperty(name, unpack(was, 1, math.min(4, #was))) end end
	local l, w = byId.light.list[V.light], byId.weather.list[V.weather]
	if l == "Morning" then sky("sunBrightness", 3); sky("sunColorTint", 1, 0.8, 0.6); sky("skyboxbrightness", 0.8); sky("fogColor", 0.8, 0.7, 0.6)
	elseif l == "Bright" then sky("sunBrightness", 6); sky("sunColorTint", 1, 1, 0.95); sky("skyboxbrightness", 1.2); sky("ambient", 1.3); sky("nightlight", false)
	elseif l == "Sunset" then sky("sunBrightness", 4); sky("sunColorTint", 1, 0.45, 0.2); sky("skyboxbrightness", 0.5); sky("fogColor", 0.9, 0.4, 0.2)
	elseif l == "Night" then sky("sunBrightness", 0); sky("skyboxbrightness", 0.03); sky("ambient", 0.5); sky("fogColor", 0.02, 0.03, 0.06); sky("nightlight", true)
	elseif l == "Blood moon" then sky("sunBrightness", 0.6); sky("sunColorTint", 1, 0.1, 0.08); sky("skyboxbrightness", 0.05); sky("fogColor", 0.3, 0.02, 0.02); sky("nightlight", true) end
	if w == "Clear" then sky("rain", 0); sky("wetness", 0); sky("puddleamount", 0); sky("snowamount", 0, 0)
	elseif w == "Rain" then sky("rain", 0.5); sky("wetness", 0.7); sky("puddleamount", 0.4)
	elseif w == "Storm" then sky("rain", 1); sky("wetness", 1); sky("puddleamount", 0.8); sky("fogParams", 10, 120, 0.9, 4)
	elseif w == "Fog" then sky("fogParams", 0, 40, 1, 2)
	elseif w == "Snow" then sky("snowamount", 0.6, 0.6); sky("snowdir", 0, -1, 0.2, 0.2); sky("fogParams", 10, 150, 0.8, 4) end
	if V.wet > 0 then sky("wetness", V.wet); sky("puddleamount", V.wet) end
	if V.slip then sky("slippery", 1) end
end

local changed = {}
function changed.light() paintSky() end
changed.weather, changed.wet, changed.slip = changed.light, changed.light, changed.light
function changed.gravity() SetGravity(Vec(0, -10 * V.gravity, 0)) end
local function walls() SetPlayerParam("CollisionMask", (V.fly and V.ghost) and 0 or base.mask) end
changed.fly, changed.ghost = walls, walls

function server.set(id, value)
	local r = byId[id]; if not r or r.kind == "button" or type(value) ~= type(r.def) then return end
	if V[id] == value then return end
	V[id] = value; if changed[id] then changed[id]() end
end

local function boom(p, size) Explosion(p, clamp(size, 0.5, 4), host) end
local function look(ox, oy, oz, dx, dy, dz)
	local o, d = Vec(ox, oy, oz), Vec(dx, dy, dz); local car = GetPlayerVehicle()
	if car ~= 0 then QueryRejectVehicle(car) end
	QueryRejectPlayer(host); local tool = GetToolBody(); if tool ~= 0 then QueryRejectBody(tool) end
	local hit, dist, normal, shape = QueryRaycast(o, d, 300)
	if not hit then return VecAdd(o, VecScale(d, 60)), Vec(0, 1, 0), 0, o, d end
	return VecAdd(o, VecScale(d, dist)), normal, shape, o, d
end

local powers = {}
powers["Explosion"] = function(p, n, s, o, d) boom(p, V.size) end
powers["Rocket"] = function(p, n, s, o, d) Shoot(VecAdd(o, VecScale(d, 1.5)), d, "rocket", V.size, 300, host) end
powers["Shotgun"] = function(p, n, s, o, d) Shoot(VecAdd(o, VecScale(d, 1)), d, "shotgun", V.size, 300, host) end
powers["Hole"] = function(p) local r = V.size; MakeHole(p, r, r, r) end
powers["Fire"] = function(p) for i = 1, 12 do SpawnFire(VecAdd(p, Vec(rnd(-1, 1) * V.size * 0.5, rnd(0, 0.4), rnd(-1, 1) * V.size * 0.5))) end end
powers["Paint"] = function(p) PaintRGBA(p, clamp(V.size, 0.5, 5), 0.5, 0.86, 1, 1, 1) end
powers["Black hole"] = function(p, n) if hole then return end hole = { p = VecAdd(p, VecScale(n, 2.5)), t = clock + 6 }; shared.hole = { hole.p[1], hole.p[2], hole.p[3] } end
local function moving(s) if s == 0 then return nil end local b = GetShapeBody(s); if b ~= 0 and IsBodyDynamic(b) then return b end end
powers["Push"] = function(p, n, s, o, d) local b = moving(s); if b then shove(b, d, 10 * V.size) end end
powers["Pull"] = function(p, n, s, o, d) local b = moving(s); if b then shove(b, d, -8 * V.size) end end
powers["Launch"] = function(p, n, s) local b = moving(s); if b then shove(b, Vec(0, 1, 0), 12 * V.size) end end
powers["Delete"] = function(p, n, s) local b = moving(s); if b then Delete(b); nearAt = 0 else MakeHole(p, V.size, V.size, V.size, true) end end

function server.power(ox, oy, oz, dx, dy, dz) local f = powers[byId.power.list[V.power]]; if f then f(look(ox, oy, oz, dx, dy, dz)) end end

local function closest()
	local p, best, far = GetPlayerPos(), 0, 1e9; local mine = GetPlayerVehicle(); local list = FindVehicles("", true)
	for i = 1, #list do if list[i] ~= mine then local d = VecLength(VecSub(GetVehicleTransform(list[i]).pos, p)); if d < far then best, far = list[i], d end end end
	return best
end
local function driven() local car = GetPlayerVehicle(); if car ~= 0 then return GetVehicleBody(car) end return 0 end
local function flat(d) local f = Vec(d[1], 0, d[3]); if VecLength(f) < 0.01 then return Vec(0, 0, -1) end return VecNormalize(f) end

local acts = {}
function acts.heal() SetPlayerHealth(1) end
function acts.look(p, n) SetPlayerTransform(Transform(VecAdd(p, VecScale(n, 0.6)), GetPlayerTransform().rot)) end
function acts.spot() spot = TransformCopy(GetPlayerTransform()) end
function acts.back() if spot then SetPlayerTransform(spot) end end
function acts.alltools() local t = ListKeys("game.tool"); for i = 1, #t do SetToolEnabled(t[i], true); SetToolAmmo(t[i], 999) end end
function acts.nuke(p)
	boom(p, 4)
	for ring = 1, 4 do for i = 1, ring * 5 do later(ring * 0.22 + i * 0.01, function() local a = i / (ring * 5) * math.pi * 2; boom(VecAdd(p, Vec(math.cos(a) * ring * 4.5, rnd(0, 2), math.sin(a) * ring * 4.5)), 3.5) end) end end
end
function acts.strike(p) for i = 1, 16 do later(i * 0.12, function() Shoot(VecAdd(p, Vec(rnd(-7, 7), 45, rnd(-7, 7))), Vec(0, -1, 0), "rocket", 1.5, 200, host) end) end end
function acts.line(p) local from = GetPlayerPos(); local n = math.max(1, math.min(24, math.floor(VecLength(VecSub(p, from)) / 3))); for i = 2, n do later(i * 0.06, function() boom(VecLerp(from, p, i / n), 2) end) end end
function acts.dig(p) MakeHole(p, 6, 6, 6, true) end
function acts.burn() local p = GetPlayerPos(); for i = 1, 40 do local a = i / 40 * math.pi * 2; SpawnFire(VecAdd(p, Vec(math.cos(a) * 4, 0.1, math.sin(a) * 4))) end end
function acts.calm() local p = GetPlayerPos(); RemoveAabbFires(VecSub(p, Vec(200, 200, 200)), VecAdd(p, Vec(200, 200, 200))) end
function acts.push() local c = eye(); nearAt = 0; for _, b in ipairs(loose()) do local d = away(b, c); shove(b, VecNormalize(VecAdd(d, Vec(0, 0.3, 0))), 18) end end
function acts.lift() nearAt = 0; for _, b in ipairs(loose()) do shove(b, Vec(0, 1, 0), 12) end end
function acts.clean() nearAt = 0; for _, b in ipairs(loose()) do if GetBodyVehicle(b) == 0 then Delete(b) end end nearAt = 0 end
function acts.hop() local b = driven(); if b ~= 0 then shove(b, Vec(0, 1, 0), 9) end end
function acts.halt() local b = driven(); if b ~= 0 then SetBodyVelocity(b, Vec()); SetBodyAngularVelocity(b, Vec()) end end
function acts.flip()
	local b = driven(); if b == 0 then return end
	local t = GetBodyTransform(b); local f = flat(TransformToParentVec(t, Vec(0, 0, -1))); local pos = VecAdd(t.pos, Vec(0, 1.2, 0))
	SetBodyTransform(b, Transform(pos, QuatLookAt(pos, VecAdd(pos, f)))); SetBodyVelocity(b, Vec()); SetBodyAngularVelocity(b, Vec())
end
function acts.enter() local v = closest(); if v ~= 0 then SetPlayerVehicle(v) end end
function acts.fetch(p, n, s, o, d) local v = closest(); if v == 0 then return end local b = GetVehicleBody(v); local f = flat(d); local pos = VecAdd(VecAdd(GetPlayerPos(), VecScale(f, 6)), Vec(0, 1.5, 0)); SetBodyTransform(b, Transform(pos, QuatLookAt(pos, VecAdd(pos, f)))); SetBodyVelocity(b, Vec()); SetBodyAngularVelocity(b, Vec()) end
function acts.bombs()
	local n = 0; for _, m in ipairs(made) do if m.bomb and IsHandleValid(m.h) then local h = m.h; n = n + 1; later(n * 0.08, function() if IsHandleValid(h) then local p = middle(h); Delete(h); boom(p, 2.5) end end) end end
end
function acts.undo() for _, m in ipairs(made) do if IsHandleValid(m.h) then Delete(m.h) end end made = {}; nearAt = 0 end

function server.act(id, ox, oy, oz, dx, dy, dz) if acts[id] then acts[id](look(ox, oy, oz, dx, dy, dz)) end end

local kinds = { "wood", "glass", "metal", "hardmetal", "plastic", "plaster", "masonry", "rock", "ice", "foliage" }
local shades = { W, L, M, "0.3 0.33 0.38", "0.2 0.55 0.85", "0.9 0.88 0.84", "0.6 0.35 0.28", "0.5 0.5 0.48", "0.75 0.9 1", F }
function server.spawn(n, ox, oy, oz, dx, dy, dz)
	local t = THINGS[n]; if not t then return end
	local p, normal, _, _, d = look(ox, oy, oz, dx, dy, dz); local k = t.block and V.scale or 1; local wide, deep = 0, 0
	for _, b in ipairs(t) do wide = math.max(wide, (b[1] + b[4]) * k); deep = math.max(deep, (b[3] + b[6]) * k) end
	local f = flat(d); local fixed = V.solid and not t.bomb
	local rot = QuatLookAt(Vec(), f)
	for i = 1, V.many do
		local parts, xml = {}, nil
		for _, b in ipairs(t) do
			local s = {}; for q = 1, 6 do s[q] = b[q] * k; if q > 3 then s[q] = math.max(1, math.floor(s[q] + 0.5)) end end
			-- The box is centered left and right and starts at the point you aim at
			parts[#parts + 1] = string.format("<voxbox pos='%.2f %.2f %.2f' size='%d %d %d' material='%s' color='%s'/>", (s[1] - wide / 2) / 10, s[2] / 10, (s[3] - deep / 2) / 10, s[4], s[5], s[6], t.block and kinds[V.material] or b[8] or "wood", t.block and shades[V.material] or b[7])
		end
		local open = fixed and "<body>" or "<body dynamic='true'>"
		if t.apart then xml = "<group>" .. open .. table.concat(parts, "</body>" .. open) .. "</body></group>" else xml = open .. table.concat(parts) .. "</body>" end
		local high = (i - 1) * 0.3; for _, b in ipairs(t) do high = math.max(high, (i - 1) * (b[2] + b[5]) * k / 10 + 0.05) end
		local got = Spawn(xml, Transform(VecAdd(VecAdd(p, VecScale(normal, 0.05)), Vec(0, high, 0)), rot), fixed)
		for _, h in ipairs(got) do if GetEntityType(h) == "body" then if t.bomb then SetTag(h, "apexbomb") end made[#made + 1] = { h = h, bomb = t.bomb } end end
	end
	nearAt = 0
end

function server.tick(dt)
	clock = clock + dt
	for i = #jobs, 1, -1 do if jobs[i].t <= clock then local f = jobs[i].f; table.remove(jobs, i); f() end end
	if V.god then DisablePlayerDamage(host); if GetPlayerHealth() < 1 then SetPlayerHealth(1) end end
	if V.speed > 1 then SetPlayerWalkingSpeed(base.walk * V.speed) end
	if V.jump > 1 then SetPlayerParam("jumpSpeed", base.jump * V.jump) end
	if V.time ~= 1 then SetTimeScale(V.time) end
	local car = GetPlayerVehicle()
	if V.airjump and not V.fly and car == 0 and InputPressed("jump", 0) and not IsPlayerGrounded() then local v = GetPlayerVelocity(); SetPlayerVelocity(Vec(v[1], base.jump * 1.4 * V.jump, v[3])) end
	if V.ammo then local t = ListKeys("game.tool"); for i = 1, #t do if IsToolEnabled(t[i]) and GetToolAmmo(t[i]) < 99 then SetToolAmmo(t[i], 999) end end end
	local p = GetPlayerPos()
	if V.rain and clock > rocketAt then rocketAt = clock + 0.35; local a, r = rnd(0, 6.28), rnd(8, 35); Shoot(VecAdd(p, Vec(math.cos(a) * r, 45, math.sin(a) * r)), Vec(0, -1, 0), "rocket", 1, 200, host) end
	if (V.boomwalk or V.firewalk) and clock > stepAt and VecLength(GetPlayerVelocity()) > 1.5 then
		stepAt = clock + (V.boomwalk and 0.4 or 0.15); if V.firewalk then SpawnFire(p) end; if V.boomwalk then boom(p, 1) end
	end
	if hole and clock > hole.t then boom(hole.p, 3); hole = nil; shared.hole = false end
end

function server.update(dt)
	local car = GetPlayerVehicle()
	if V.fly and car == 0 then
		local t, v = GetPlayerCameraTransform(), Vec(); local function go(key, x, y, z) if InputDown(key, 0) then v = VecAdd(v, TransformToParentVec(t, Vec(x, y, z))) end end
		go("up", 0, 0, -1); go("down", 0, 0, 1); go("left", -1, 0, 0); go("right", 1, 0, 0)
		if InputDown("jump", 0) then v = VecAdd(v, Vec(0, 1, 0)) end; if InputDown("ctrl", 0) then v = VecAdd(v, Vec(0, -1, 0)) end
		if VecLength(v) > 0.01 then v = VecScale(VecNormalize(v), V.flyspeed * (InputDown("shift", 0) and 2.5 or 1)) end
		SetPlayerVelocity(v)
	end
	if car ~= 0 and (V.boost or V.carfly) then
		local b = GetVehicleBody(car); local t = GetVehicleTransform(car)
		if V.boost and InputDown("shift", 0) then shove(b, TransformToParentVec(t, Vec(0, 0, -1)), V.boostpower * dt) end
		if V.carfly then
			local v = GetBodyVelocity(b); local up = 0; if InputDown("jump", 0) then up = 12 elseif InputDown("ctrl", 0) then up = -12 end
			v[2] = v[2] + (up - v[2]) * math.min(1, dt * 5); SetBodyVelocity(b, v); SetBodyAngularVelocity(b, VecScale(GetBodyAngularVelocity(b), 0.96))
			local steer = 0; if InputDown("left", 0) then steer = 1 elseif InputDown("right", 0) then steer = -1 end
			if InputDown("up", 0) then shove(b, TransformToParentVec(t, Vec(0, 0, -1)), 14 * dt) end; if steer ~= 0 then SetBodyAngularVelocity(b, Vec(0, steer * 1.2, 0)) end
		end
	end
	if V.freeze or V.float or V.magnet or V.spin or V.shield then
		local c = eye()
		for _, b in ipairs(loose()) do if IsHandleValid(b) then
			if V.freeze then SetBodyVelocity(b, Vec()); SetBodyAngularVelocity(b, Vec())
			else
				if V.float then local v = GetBodyVelocity(b); v[2] = v[2] + (1.2 - v[2]) * math.min(1, dt * 4); SetBodyVelocity(b, v) end
				if V.spin then SetBodyAngularVelocity(b, Vec(0, 4, 0)) end
				if V.magnet then local d, n = away(b, c); if n > 3 then SetBodyVelocity(b, VecScale(d, -math.min(14, n * 1.5))) end end
				if V.shield then local d, n = away(b, c); if n < 5 then SetBodyVelocity(b, VecScale(d, 10)) end end
			end
		end end
	end
	if hole then
		local r = Vec(18, 18, 18); QueryRequire("physical dynamic"); local list = QueryAabbBodies(VecSub(hole.p, r), VecAdd(hole.p, r))
		for i = 1, #list do local b = list[i]; if IsBodyDynamic(b) and GetBodyPlayer(b) == 0 then local d, n = away(b, hole.p); local v = VecScale(d, -math.min(16, 40 / (n + 1))); SetBodyVelocity(b, VecLerp(GetBodyVelocity(b), VecAdd(v, VecCross(d, Vec(0, 5, 0))), 0.15)) end end
	end
end

---------------------------------------------------------------- client: the menu and everything only you see
local open, fade, tab, scroll, search, typing, bind, notes, favs, keys = false, 0, "Home", 0, "", false, nil, {}, {}, {}
local anim, found, foundAt, shot, drag, menuKey, post, last, hx, slow, mine = {}, {}, 0, 0, nil, "insert", {}, {}, 0, 0, false
local ICE, WHITE, SOFT, BACK, CARD, UP, GREEN, GOLD = { 0.5, 0.86, 1 }, { 0.95, 0.98, 1 }, { 0.55, 0.65, 0.78 }, { 0.03, 0.05, 0.09 }, { 0.075, 0.115, 0.19 }, { 0.12, 0.19, 0.3 }, { 0.37, 0.94, 0.69 }, { 1, 0.84, 0.3 }
local SAVE = "savegame.mod.apex."

local function ray() local t = GetCameraTransform(); local d = TransformToParentVec(t, Vec(0, 0, -1)); return t.pos[1], t.pos[2], t.pos[3], d[1], d[2], d[3] end
local function note(s) table.insert(notes, 1, { s = s, t = 2.6 }); if #notes > 4 then table.remove(notes) end end
local function pretty(r) if r.kind == "choice" then return r.list[V[r.id]] end if r.step < 0.1 then return string.format("%.2f", V[r.id]) .. r.unit end if r.step < 1 then return string.format("%.1f", V[r.id]) .. r.unit end return string.format("%d", V[r.id]) .. r.unit end
local function running(r) return r.kind ~= "button" and V[r.id] ~= r.def and r.page ~= "Settings" and r.group ~= "How it spawns" and not QUIET[r.id] end

local picture = { ["Frost"] = { 0.85, 1, 1.2, 0.9 }, ["Warm"] = { 1.2, 1, 0.8, 1.1 }, ["Noir"] = { 1, 1, 1, 0 }, ["Vapor"] = { 1.25, 0.8, 1.35, 1.4 }, ["Neon"] = { 0.9, 1.15, 1.25, 1.9 }, ["Old film"] = { 1.2, 1, 0.75, 0.35 }, ["Toxic"] = { 0.8, 1.3, 0.7, 1.2 } }
local function paint()
	local f = picture[byId.filter.list[V.filter]] or { 1, 1, 1, 1 }; local r, g, b = f[1], f[2], f[3]
	if V.rainbow then local t = GetTime() * 0.8; r = r * (1 + 0.5 * math.sin(t)); g = g * (1 + 0.5 * math.sin(t + 2.09)); b = b * (1 + 0.5 * math.sin(t + 4.19)) end
	local c, s, w = post.colorbalance, post.saturation, post.bloom
	SetPostProcessingProperty("colorbalance", num(c[1], 1) * r, num(c[2], 1) * g, num(c[3], 1) * b); SetPostProcessingProperty("saturation", num(s[1], 1) * f[4] * V.color); SetPostProcessingProperty("bloom", num(w[1], 1) * V.bloom)
end

local function put(id, value)
	V[id] = value; ServerCall("server.set", id, value)
	if V.keep or id == "keep" then local r = byId[id]; if r.kind == "switch" then SetBool(SAVE .. "v." .. id, value) else SetFloat(SAVE .. "v." .. id, value) end end
	if id == "filter" or id == "color" or id == "bloom" or id == "rainbow" then paint() end
end
local function allOff() for _, r in ipairs(rows) do if r.kind ~= "button" and r.page ~= "Settings" and V[r.id] ~= r.def then put(r.id, r.def) end end end
local function press(r)
	if r.kind == "switch" then put(r.id, not V[r.id]); note(r.name .. (V[r.id] and " on" or " off"))
	elseif r.kind == "choice" then put(r.id, V[r.id] % #r.list + 1); note(r.name .. ": " .. pretty(r))
	elseif r.kind == "button" then
		if r.id == "off" then allOff(); note("Everything is off") elseif r.id == "menukey" then bind = "menu" else ServerCall("server.act", r.id, ray()); note(r.name) end
	end
end

function client.init()
	mine = IsPlayerHost(); if not mine then return end
	for _, n in ipairs({ "colorbalance", "saturation", "bloom" }) do post[n] = { GetPostProcessingProperty(n) } end
	ServerCall("server.hello", GetLocalPlayer())
	if HasKey(SAVE .. "menukey") then menuKey = GetString(SAVE .. "menukey") end
	V.keep = GetBool(SAVE .. "v.keep")
	for _, r in ipairs(rows) do
		favs[r.id] = GetBool(SAVE .. "f." .. r.id); if HasKey(SAVE .. "k." .. r.id) then local k = GetString(SAVE .. "k." .. r.id); if k ~= "" then keys[r.id] = k end end
		if r.kind ~= "button" and HasKey(SAVE .. "v." .. r.id) and (V.keep or r.page == "Settings") then
			local v; if r.kind == "switch" then v = GetBool(SAVE .. "v." .. r.id) else v = GetFloat(SAVE .. "v." .. r.id); if r.kind == "choice" then v = clamp(math.floor(v + 0.5), 1, #r.list) else v = clamp(v, r.lo, r.hi) end end
			V[r.id] = v; ServerCall("server.set", r.id, v)
		end
	end
	if not HasKey(SAVE .. "seen") then SetBool(SAVE .. "seen", true); for _, id in ipairs({ "god", "fly", "speed", "power", "gravity", "time" }) do favs[id] = true; SetBool(SAVE .. "f." .. id, true) end end
	if V.filter > 1 or V.color ~= 1 or V.bloom ~= 1 or V.rainbow then paint() end
	note("Apex is ready. Press " .. string.upper(menuKey))
end

local function find()
	local list, eyePos, far = {}, GetCameraTransform().pos, V.frange
	local function take(all, name, color, body) for i = 1, #all do local b = body and body(all[i]) or all[i]; if b ~= 0 and VecLength(VecSub(GetBodyTransform(b).pos, eyePos)) < far and #list < 60 then list[#list + 1] = { b = b, name = name, c = color } end end end
	if V.fvehicle then take(FindVehicles("", true), "Vehicle", ICE, GetVehicleBody) end
	if V.fvalue then take(FindBodies("valuable", true), "Valuable", GOLD) end
	if V.ftarget then take(FindBodies("target", true), "Target", GREEN) end
	if V.fbomb then take(FindBodies("apexbomb", true), "Bomb", { 1, 0.4, 0.35 }) end
	return list
end

local tints = { Frost = { 0.5, 0.86, 1 }, Fire = { 1, 0.45, 0.12 }, Gold = { 1, 0.8, 0.25 }, Smoke = { 0.35, 0.35, 0.38 }, Snowflakes = { 1, 1, 1 }, Petals = { 1, 0.6, 0.78 }, Embers = { 1, 0.4, 0.1 }, Stars = { 1, 0.95, 0.6 } }
local function tint(name) if name == "Rainbow" then local t = GetTime() * 2; return { 0.5 + 0.5 * math.sin(t), 0.5 + 0.5 * math.sin(t + 2.09), 0.5 + 0.5 * math.sin(t + 4.19) } end return tints[name] end
local function speck(pos, vel, c, size, life, glow, weight) ParticleReset(); ParticleType(glow > 0 and "plain" or "smoke"); ParticleColor(c[1], c[2], c[3]); ParticleRadius(size, 0); ParticleAlpha(0.9, 0); ParticleEmissive(glow, 0); ParticleGravity(weight); ParticleCollide(0); SpawnParticle(pos, vel, life) end

function client.tick(dt)
	if not mine then return end
	local real = 1 / math.max(20, num(GetFps(), 60)); slow = real       -- slow motion must not slow the menu
	if bind then
		local k = InputLastPressedKey()
		if k ~= "" and k ~= "lmb" and k ~= "mmb" and k ~= "rmb" then
			if bind == "menu" then if k ~= "esc" then menuKey = k; SetString(SAVE .. "menukey", k); note("Menu key: " .. string.upper(k)) end
			else if k == "esc" or k == "backspace" then keys[bind] = nil else keys[bind] = k end; SetString(SAVE .. "k." .. bind, keys[bind] or ""); note(keys[bind] and (byId[bind].name .. ": " .. string.upper(k)) or "Key removed") end
			bind = nil
		end
	elseif not typing or not open then
		if InputPressed(menuKey) then open = not open; typing = false elseif open and InputPressed("esc") then open = false end
		if not open then for id, k in pairs(keys) do if InputPressed(k) then press(byId[id]) end end end
	end
	if PauseMenuButton("Apex mods") then open = true; SetPaused(false) end
	fade = clamp(fade + (open and real or -real) * 7, 0, 1)
	for i = #notes, 1, -1 do notes[i].t = notes[i].t - real; if notes[i].t <= 0 then table.remove(notes, i) end end
	if not open and V.power > 1 then
		shot = shot - real; if InputPressed("mmb") or (V.rapid and InputDown("mmb") and shot <= 0) then shot = 0.1; ServerCall("server.power", ray()) end
	end
	if V.rainbow then paint() end
	if V.fov ~= 90 then SetCameraFov(V.fov) end
	if V.third then RequestThirdPerson(true) end
	if V.fvehicle or V.fvalue or V.ftarget or V.fbomb then if GetTime() > foundAt or GetTime() < foundAt - 5 then foundAt = GetTime() + 0.5; found = find() end else found = {} end
	if V.outline then for _, f in ipairs(found) do if IsHandleValid(f.b) then DrawBodyOutline(f.b, f.c[1], f.c[2], f.c[3], 0.9) end end end
	local p = GetPlayerPos()
	local c = tint(byId.trail.list[V.trail]); if c and VecLength(GetPlayerVelocity()) > 1 then for i = 1, 2 do speck(VecAdd(p, Vec(rnd(-0.2, 0.2), rnd(0.1, 1), rnd(-0.2, 0.2))), Vec(rnd(-0.3, 0.3), rnd(0, 0.5), rnd(-0.3, 0.3)), c, rnd(0.05, 0.13), 1, V.trail == 6 and 0 or 3, 0) end end
	c = tint(byId.fall.list[V.fall]); if c then local up = V.fall == 4 and 1 or -1; for i = 1, 3 do speck(VecAdd(p, Vec(rnd(-9, 9), up > 0 and rnd(-0.5, 1) or rnd(4, 8), rnd(-9, 9))), Vec(rnd(-0.5, 0.5), up * rnd(0.8, 1.6), rnd(-0.5, 0.5)), c, rnd(0.02, 0.05), 5, V.fall == 3 and 0.5 or 2.5, 0) end end
	c = tint(byId.ring.list[V.ring]); if c then for i = 0, 2 do local a = GetTime() * 1.6 + i * 2.094; local q = VecAdd(p, Vec(math.cos(a) * 1.4, 1, math.sin(a) * 1.4)); PointLight(q, c[1], c[2], c[3], 1.5); speck(q, Vec(), c, 0.07, 0.25, 5, 0) end end
	local h = shared.hole; if h then local q = Vec(h[1], h[2], h[3]); PointLight(q, 0.5, 0.3, 1, 6); for i = 1, 6 do local d = GetRandomDirection(rnd(1.5, 4)); speck(VecAdd(q, d), VecScale(d, -2.5), i % 2 == 0 and ICE or { 0.6, 0.3, 1 }, 0.12, 0.4, 4, 0) end end
end

-- Drawing. All places are in the 1920 x 1080 space Teardown gives to menus.
local ox, oy, mx, my, view = 0, 0, 0, 0, nil
local function box(x, y, w, h, r, c, a) UiPush(); UiAlign("left top"); UiTranslate(x - ox, y - oy); UiColor(c[1], c[2], c[3], a or 1); UiRoundedRect(w, h, r); UiPop() end
local function edge(x, y, w, h, r, c, a) UiPush(); UiAlign("left top"); UiTranslate(x - ox, y - oy); UiColor(c[1], c[2], c[3], a or 1); UiRoundedRectOutline(w, h, r, 1); UiPop() end
local function text(s, x, y, size, c, how, bold, a) UiPush(); UiTranslate(x - ox, y - oy); UiAlign(how or "left middle"); UiFont(bold and "bold.ttf" or "regular.ttf", size); UiColor(c[1], c[2], c[3], a or 1); UiText(s); UiPop() end
local function over(x, y, w, h) if not open or drag then return false end if view and (my < view[1] or my > view[2]) then return false end return mx >= x and mx < x + w and my >= y and my < y + h end
local function glide(key, to) local v = anim[key]; if not v then v = to end v = v + (to - v) * math.min(1, slow * 14); anim[key] = v; return v end
local function mix(a, b, t) return { a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t } end

local function card(r, x, y, w)
	local h, hot, live = 66, over(x, y, w, 66), over(x, y, w, 66); local g = glide("h" .. r.id, hot and 1 or 0); local click = live and InputPressed("lmb")
	box(x, y, w, h, 12, mix(CARD, UP, g * 0.6)); if running(r) then edge(x, y, w, h, 12, ICE, 0.35) end
	text(r.name, x + 18, y + 24, 20, WHITE, nil, true); text(bind == r.id and "Press a key, Esc for none" or r.hint, x + 18, y + 46, 16, bind == r.id and GOLD or SOFT)
	if favs[r.id] then UiPush(); UiTranslate(x + w - 12 - ox, y + 12 - oy); UiAlign("center middle"); UiRotate(45); UiColor(GOLD[1], GOLD[2], GOLD[3]); UiRect(7, 7); UiPop() end
	if r.kind == "switch" then
		local t = glide("s" .. r.id, V[r.id] and 1 or 0); box(x + w - 66, y + 20, 48, 26, 13, mix({ 0.14, 0.23, 0.37 }, ICE, t)); box(x + w - 63 + 22 * t, y + 23, 20, 20, 10, mix({ 0.7, 0.78, 0.88 }, WHITE, t)); if click then press(r) end
	elseif r.kind == "slider" then
		local bx, bw = x + w - 198, 126; local k = clamp((V[r.id] - r.lo) / (r.hi - r.lo), 0, 1); box(bx, y + 30, bw, 6, 3, { 0.14, 0.23, 0.37 }); if k > 0.03 then box(bx, y + 30, bw * k, 6, 3, ICE) end
		box(bx + bw * k - 9, y + 24, 18, 18, 9, WHITE); text(pretty(r), x + w - 18, y + 33, 17, WHITE, "right middle", true)
		if click and mx > bx - 14 and mx < bx + bw + 14 then drag = { r = r, x = bx, w = bw } end
	elseif r.kind == "choice" then
		local bx = x + w - 196; box(bx, y + 15, 178, 36, 9, UP); text("<", bx + 18, y + 33, 18, SOFT, "center middle", true); text(">", bx + 160, y + 33, 18, SOFT, "center middle", true); text(pretty(r), bx + 89, y + 33, 17, WHITE, "center middle", true)
		if click and mx > bx then if mx < bx + 60 then put(r.id, (V[r.id] - 2) % #r.list + 1) else put(r.id, V[r.id] % #r.list + 1) end end
	else
		if r.id == "menukey" then text(bind == "menu" and "Press it now" or string.upper(menuKey), x + w - 18, y + 33, 17, ICE, "right middle", true) else text(">", x + w - 26, y + 33, 22, mix(SOFT, ICE, g), "center middle", true) end
		if click then press(r) end
	end
	if keys[r.id] and r.kind ~= "choice" then text(string.upper(keys[r.id]), x + w - (r.kind == "slider" and 212 or 78), y + 24, 14, ICE, "right middle", true) end
	if live and InputPressed("rmb") then favs[r.id] = not favs[r.id]; SetBool(SAVE .. "f." .. r.id, favs[r.id]) end
	if live and InputPressed("mmb") and r.kind ~= "slider" and r.id ~= "menukey" then bind = r.id end
end

local function thing(n, t, x, y, w)
	local hot = over(x, y, w, 128); local g = glide("t" .. n, hot and 1 or 0); box(x, y, w, 128, 12, mix(CARD, UP, g * 0.8))
	-- A small drawing made of the same boxes: seen from the front, near parts last
	local lo, hi, top = 1e9, -1e9, 0; for _, b in ipairs(t) do local z = t.apart and b[3] * 0.5 or b[3] * 0.25; lo = math.min(lo, b[1] + z); hi = math.max(hi, b[1] + b[4] + z); top = math.max(top, b[2] + b[5] + z) end
	local k = math.min(90 / (hi - lo), 70 / top, 6); local order = {}; for i, b in ipairs(t) do order[i] = b end; table.sort(order, function(a, b) if a[3] ~= b[3] then return a[3] > b[3] end return a[2] < b[2] end)
	for _, b in ipairs(order) do
		local z = t.apart and b[3] * 0.5 or b[3] * 0.25; local c = { 0.62, 0.44, 0.28 }; if t.block then c = { 0.5, 0.75, 0.9 } elseif b[7] then local r, gg, bb = string.match(b[7], "([%d%.]+) ([%d%.]+) ([%d%.]+)"); c = { tonumber(r), tonumber(gg), tonumber(bb) } end
		local far = 1 - math.min(0.35, b[3] * 0.012); box(x + w / 2 + ((b[1] + z) - (lo + hi) / 2) * k, y + 90 - (b[2] + b[5] + z) * k, math.max(2, b[4] * k), math.max(2, b[5] * k), 1, { c[1] * far, c[2] * far, c[3] * far }, b[8] == "glass" and 0.35 or 1)
	end
	text(t.name, x + w / 2, y + 110, 17, WHITE, "center middle", true)
	if hot and InputPressed("lmb") then ServerCall("server.spawn", n, ray()); note(t.name .. " spawned") end
end

local letters = "abcdefghijklmnopqrstuvwxyz0123456789"
local function menu()
	UiMakeInteractive(); UiPush(); UiColor(0, 0, 0, 0.35 * fade); UiAlign("left top"); UiRect(UiWidth(), UiHeight()); UiPop()
	UiPush(); UiColorFilter(1, 1, 1, fade)
	local x, y = UiCenter() - 620, UiMiddle() - 390 + (1 - fade) * 24; mx, my = UiGetMousePos()
	UiPush(); UiAlign("left top"); UiTranslate(x, y); UiColor(1, 1, 1, fade); UiBackgroundBlur(0.8); UiRoundedRect(1240, 780, 24); UiPop()
	box(x, y, 1240, 780, 24, BACK, 0.9); edge(x, y, 1240, 780, 24, ICE, 0.25); box(x + 12, y + 12, 220, 756, 18, { 0.045, 0.075, 0.13 }, 0.9)
	-- The mountain
	UiPush(); UiTranslate(x + 52, y + 50); UiAlign("center middle"); UiPush(); UiTranslate(-8, 0); UiRotate(-28); UiColor(1, 1, 1); UiRoundedRect(8, 36, 3); UiPop(); UiPush(); UiTranslate(8, 0); UiRotate(28); UiColor(ICE[1], ICE[2], ICE[3]); UiRoundedRect(8, 36, 3); UiPop(); UiPop()
	text("Apex", x + 82, y + 42, 26, WHITE, nil, true); text("Teardown", x + 82, y + 64, 16, SOFT)
	for i, p in ipairs(PAGES) do
		local py = y + 98 + (i - 1) * 48; local here = tab == p and search == ""; local g = glide("p" .. p, (here or over(x + 22, py, 200, 42)) and 1 or 0); if g > 0.02 then box(x + 22, py, 200, 42, 10, UP, g * (here and 0.9 or 0.5)) end
		if here then box(x + 22, py + 11, 4, 20, 2, ICE) end; text(p, x + 44, py + 21, 19, mix(SOFT, WHITE, here and 1 or g * 0.7), nil, here)
		if over(x + 22, py, 200, 42) and InputPressed("lmb") then tab = p; scroll = 0; search = ""; typing = false end
	end
	text("Made by Apex Studios", x + 34, y + 726, 16, ICE, nil, true); text("Version " .. VERSION, x + 34, y + 746, 14, SOFT)
	text(search ~= "" and "Search" or tab, x + 260, y + 48, 34, WHITE, nil, true)
	local on = 0; for _, r in ipairs(rows) do if running(r) then on = on + 1 end end; box(x + 261, y + 74, 8, 8, 4, on > 0 and GREEN or SOFT); text(on == 0 and "Nothing is running" or on == 1 and "1 mod is running" or on .. " mods are running", x + 278, y + 78, 16, SOFT)
	-- Search
	local sx = x + 934; box(sx, y + 30, 280, 42, 12, CARD); edge(sx, y + 30, 280, 42, 12, ICE, typing and 0.7 or 0.2); text(search == "" and (typing and "Type a name" or "Search all mods") or search .. (typing and "_" or ""), sx + 18, y + 51, 17, search == "" and SOFT or WHITE)
	if InputPressed("lmb") then typing = over(sx, y + 30, 280, 42) end
	if typing then
		local k = InputLastPressedKey()
		if k == "esc" then search = ""; typing = false elseif k == "return" then typing = false elseif k == "backspace" then search = string.sub(search, 1, -2) elseif k == "space" then search = search .. " "
		elseif #k == 1 and string.find(letters, string.lower(k), 1, true) and #search < 24 then search = search .. string.lower(k); scroll = 0 end
	end
	-- The mods
	local top, high, wide = y + 104, 652, 472; view = { top, top + high }; UiPush(); UiTranslate(x + 258, top); UiAlign("left top"); UiWindow(960, high, true); ox, oy = x + 258, top
	local cy, col, lastGroup = top - scroll, 0, nil
	local function row(r) card(r, x + 258 + col * (wide + 10), cy, wide); col = col + 1; if col == 2 then col = 0; cy = cy + 76 end end
	local function head(s) if col == 1 then col = 0; cy = cy + 76 end; if lastGroup then cy = cy + 12 end; text(s, x + 260, cy + 14, 18, ICE, nil, true); cy = cy + 34; lastGroup = s end
	if search ~= "" then
		local n = 0; for _, r in ipairs(rows) do if string.find(string.lower(r.name .. " " .. r.hint .. " " .. r.page), search, 1, true) then n = n + 1; row(r) end end; if n == 0 then text("Nothing is called that", x + 260, cy + 14, 18, SOFT) end
	elseif tab == "Home" then
		head("Favorites"); for _, r in ipairs(rows) do if favs[r.id] then row(r) end end
		head("Running now"); local n = 0; for _, r in ipairs(rows) do if running(r) and not favs[r.id] then n = n + 1; row(r) end end; if n == 0 then text("Nothing besides your favorites", x + 260, cy + 10, 17, SOFT); cy = cy + 34 end
		head("How it works"); for _, s in ipairs({ "Right click a mod to make it a favorite.", "Middle click a mod to give it a key.", string.upper(menuKey) .. " opens and closes this menu." }) do text(s, x + 260, cy + 10, 17, SOFT); cy = cy + 28 end
	else
		for _, r in ipairs(rows) do if r.page == tab then if r.group ~= lastGroup then head(r.group) end; row(r) end end
		if tab == "Spawn" then head("Click to spawn where you look"); local tw = 151; for n, t in ipairs(THINGS) do local i = (n - 1) % 6; thing(n, t, x + 258 + i * (tw + 9.6), cy, tw); if i == 5 or n == #THINGS then cy = cy + 138 end end end
	end
	if col == 1 then cy = cy + 76 end; UiPop(); ox, oy, view = 0, 0, nil
	local most = math.max(0, cy + scroll - top - high + 6); if over(x + 240, top, 1000, high) then scroll = scroll - InputValue("mousewheel") * 60 end; scroll = clamp(scroll, 0, most)
	if most > 0 then box(x + 1224, top + (high - high * high / (high + most)) * scroll / most, 4, high * high / (high + most), 2, ICE, 0.5) end
	if drag then
		if InputDown("lmb") then local r = drag.r; local v = r.lo + clamp((mx - drag.x) / drag.w, 0, 1) * (r.hi - r.lo); v = r.lo + math.floor((v - r.lo) / r.step + 0.5) * r.step; v = math.floor(v * 1000 + 0.5) / 1000; if v ~= V[r.id] then put(r.id, v) end else drag = nil end
	end
	UiPop()
end

local function hud()
	local w, h = UiWidth(), UiHeight()
	for _, f in ipairs(found) do if IsHandleValid(f.b) then
		local a, b = GetBodyBounds(f.b); local q = VecLerp(a, b, 0.5); local x, y, d = UiWorldToPixel(q)
		if d > 0 and x > 0 and x < w and y > 0 and y < h then
			text(f.name, x, y - 8, 16, f.c, "center middle", true); text(string.format("%d m", d), x, y + 8, 13, WHITE, "center middle")
			if V.lines then local dx, dy = x - w / 2, y - h; UiPush(); UiTranslate(w / 2, h); UiRotate(-math.deg(math.atan2(dy, dx))); UiAlign("left middle"); UiColor(f.c[1], f.c[2], f.c[3], 0.5); UiRect(math.sqrt(dx * dx + dy * dy), 1.5); UiPop() end
		end
	end end
	local c = V.cross; if c > 1 then UiPush(); UiTranslate(w / 2, h / 2); UiAlign("center middle"); UiColor(ICE[1], ICE[2], ICE[3]); if c == 2 then UiCircleOutline(11, 2) elseif c == 3 then UiCircle(3) else UiRect(18, 2); UiRect(2, 18) end; UiPop() end
	if V.mark then text("Apex, made by Apex Studios", w / 2, 20, 16, ICE, "center middle", true, 0.75) end
	if V.list then local i = 0; for _, r in ipairs(rows) do if running(r) and i < 24 then text(r.name .. (r.kind == "switch" and "" or "  " .. pretty(r)), w - 22, 60 + i * 21, 16, GREEN, "right middle", true, 0.9); i = i + 1 end end end
	for i, n in ipairs(notes) do local a = math.min(1, n.t * 3); UiPush(); UiFont("bold.ttf", 18); local tw = UiGetTextSize(n.s); UiPop(); box(w / 2 - tw / 2 - 20, 44 + (i - 1) * 46, tw + 40, 38, 12, BACK, 0.85 * a); text(n.s, w / 2, 63 + (i - 1) * 46, 18, WHITE, "center middle", true, a) end
end

function client.draw() if not mine then return end; ox, oy, view = 0, 0, nil; hud(); if fade > 0.01 then menu() end end
