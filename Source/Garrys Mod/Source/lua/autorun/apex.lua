-- Apex Garry's Mod, made by Apex Studios. A menu for playing alone: in a game with other people none of this loads.
if not game.SinglePlayer() then return end
if SERVER then AddCSLuaFile() end

local VERSION = "1.0"
local PAGES = { "Home", "Player", "Weapons", "World", "Spawn", "Creatures", "Visuals", "Fun", "Settings" }
local rows, byId, V = {}, {}, {}
local page, group = "", ""
local function add(r) r.page = page; r.group = group; r.def = r.def or false; rows[#rows + 1] = r; byId[r.id] = r; if r.kind ~= "button" then V[r.id] = r.def end end
local function switch(id, name, hint) add({ id = id, name = name, hint = hint, kind = "switch", def = false }) end
local function slider(id, name, hint, def, lo, hi, step, unit) add({ id = id, name = name, hint = hint, kind = "slider", def = def, lo = lo, hi = hi, step = step, unit = unit or "" }) end
local function choice(id, name, hint, list) add({ id = id, name = name, hint = hint, kind = "choice", def = 1, list = list }) end
local function button(id, name, hint) add({ id = id, name = name, hint = hint, kind = "button" }) end

page = "Player"; group = "Staying alive"
switch("god", "God mode", "Nothing hurts you"); switch("nofall", "No fall damage", "Land from any height"); switch("regen", "Fast healing", "Health comes back by itself"); switch("hidden", "Ignored by enemies", "They act as if you were not there")
button("heal", "Heal", "Full health"); button("armor", "Armor", "Full suit power")
group = "Moving"
slider("speed", "Speed", "Walking and running", 1, 0.5, 10, 0.5, "x"); slider("jump", "Jump height", "How hard you jump", 1, 0.5, 10, 0.5, "x"); slider("weight", "Your gravity", "Low makes you float", 1, 0.1, 2, 0.1, "x")
switch("fly", "Fly", "Through walls, like noclip"); switch("bhop", "Bunny hop", "Hold the jump key"); switch("airjump", "Jump in the air", "As often as you like"); slider("size", "Your size", "Tiny or huge", 1, 0.2, 5, 0.1, "x")

page = "Weapons"; group = "Shooting"
switch("ammo", "Endless ammo", "Never reload"); slider("damage", "Damage", "What your hits do", 1, 1, 50, 1, "x"); switch("rapid", "Rapid fire", "Weapons fire much faster"); switch("steady", "No recoil", "The view stays still")
switch("boom", "Exploding bullets", "Every hit is a small blast"); switch("push", "Heavy bullets", "Things fly away when hit")
group = "Getting them"
button("guns", "All weapons", "Everything from Half-Life 2, with ammo"); button("tools", "Physics and tool gun", "The two you build with"); button("strip", "Empty hands", "Takes all your weapons away")

page = "World"; group = "Time and gravity"
slider("time", "Game speed", "Slow motion or fast", 1, 0.1, 3, 0.1, "x"); slider("gravity", "World gravity", "For you and everything loose", 1, 0, 3, 0.1, "x")
group = "Loose things"
switch("freeze", "Freeze props", "They hang where they are"); switch("magnet", "Magnet", "Props come to you"); switch("shield", "Shield", "Props cannot touch you"); switch("float", "Floating props", "They rise slowly")
button("unfreeze", "Wake all props", "Loosens frozen ones"); button("cleanprops", "Remove props", "Only the loose ones"); button("cleanmap", "Clean the map", "Everything as it was at the start")
group = "Doors and buttons"
button("doors", "Open all doors", "Locked ones too"); button("breakall", "Break all glass", "Windows and boxes")

page = "Spawn"; group = "How it spawns"
slider("count", "How many", "For each click", 1, 1, 20, 1); switch("frozen", "Frozen", "Props stay where you put them"); slider("big", "Size", "Of spawned props", 1, 0.2, 5, 0.1, "x"); button("undoall", "Remove what I spawned", "Only things from this menu")

page = "Creatures"; group = "Enemies and friends"
switch("sleep", "Freeze their minds", "Nobody thinks or moves"); switch("aura", "Kill aura", "Whoever comes close falls over"); slider("reach", "Aura range", "In steps around you", 400, 100, 3000, 100); switch("friends", "Everybody likes you", "New ones too")
button("killall", "Defeat all", "Every creature on the map"); button("removeall", "Remove all", "Gone without a trace"); button("tiny", "Shrink all", "Half as big"); button("giant", "Grow all", "Twice as big")

page = "Visuals"; group = "Finding things"
switch("espnpc", "Show creatures", "Name, health and distance"); switch("espprop", "Show props", "Up to 40 near ones"); switch("espitem", "Show weapons and items", "Lying around"); switch("lines", "Tracers", "Lines to what is shown"); switch("glow", "Glow", "Outlines through walls"); slider("range", "Range", "How far it looks", 4000, 500, 20000, 500)
group = "Picture"
switch("bright", "Full bright", "No dark corners"); choice("filter", "Color filter", "A look for the whole game", { "None", "Frost", "Warm", "Noir", "Neon", "Toxic", "Old film" }); slider("fov", "View angle", "Wider or closer", 0, 0, 60, 5); switch("third", "Third person", "See yourself"); choice("cross", "Crosshair", "Drawn on top", { "Off", "Dot", "Circle", "Plus" })
group = "On you"
choice("trail", "Trail", "Follows you", { "None", "Frost", "Fire", "Gold", "Pink", "Green" }); switch("rainbow", "Rainbow physics gun", "The beam changes color")

page = "Fun"; group = "Where you look"
button("blast", "Explosion", "A big one"); button("hole", "Black hole", "Pulls everything in for 8 seconds"); button("tele", "Teleport", "Go where you look"); button("throw", "Throw a barrel", "The red kind"); button("rain", "Melon rain", "40 of them"); button("launch", "Launch everything", "Props near you go up"); button("ignite", "Set on fire", "What you look at"); button("dance", "Balloon party", "Things near you lose their weight")

page = "Settings"; group = "Menu"
switch("keep", "Remember my mods", "Switched on again next time"); switch("list", "List of running mods", "At the top right"); add({ id = "mark", name = "Show the Apex mark", hint = "Made by Apex Studios", kind = "switch", def = true }); button("menukey", "Menu key", "Click, then press a key"); button("off", "Turn everything off", "Back to the normal game")

-- What the spawn page offers: name, kind, class or model
local THINGS = {
	{ "Props", { { "Red barrel", "models/props_c17/oildrum001_explosive.mdl" }, { "Barrel", "models/props_c17/oildrum001.mdl" }, { "Crate", "models/props_junk/wood_crate001a.mdl" }, { "Big crate", "models/props_junk/wood_crate002a.mdl" }, { "Melon", "models/props_junk/watermelon01.mdl" }, { "Sofa", "models/props_c17/furniturecouch001a.mdl" }, { "Bathtub", "models/props_c17/furniturebathtub001a.mdl" }, { "Fridge", "models/props_c17/furniturefridge001a.mdl" }, { "Tire", "models/props_vehicles/carparts_wheel01a.mdl" }, { "Saw blade", "models/props_junk/sawblade001a.mdl" }, { "Dumpster", "models/props_junk/trashdumpster01a.mdl" }, { "Container", "models/props_wasteland/cargo_container01.mdl" }, { "Fence", "models/props_c17/fence01a.mdl" }, { "Traffic cone", "models/props_junk/trafficcone001a.mdl" }, { "Harpoon", "models/props_junk/harpoon002a.mdl" }, { "Concrete block", "models/props_junk/cinderblock01a.mdl" } } },
	{ "Creatures", { { "Zombie", "npc_zombie" }, { "Fast zombie", "npc_fastzombie" }, { "Poison zombie", "npc_poisonzombie" }, { "Headcrab", "npc_headcrab" }, { "Antlion", "npc_antlion" }, { "Antlion guard", "npc_antlionguard" }, { "Combine soldier", "npc_combine_s", "weapon_smg1" }, { "Metro police", "npc_metropolice", "weapon_stunstick" }, { "Manhack", "npc_manhack" }, { "Rollermine", "npc_rollermine" }, { "Hunter", "npc_hunter" }, { "Citizen", "npc_citizen" }, { "Rebel", "npc_citizen", "weapon_ar2" }, { "Alyx", "npc_alyx", "weapon_alyxgun" }, { "Barney", "npc_barney", "weapon_ar2" }, { "Vortigaunt", "npc_vortigaunt" }, { "Crow", "npc_crow" }, { "Pigeon", "npc_pigeon" } } },
	{ "Vehicles", { { "Buggy", "prop_vehicle_jeep", "models/buggy.mdl", "scripts/vehicles/jeep_test.txt" }, { "Airboat", "prop_vehicle_airboat", "models/airboat.mdl", "scripts/vehicles/airboat.txt" } } },
	{ "Items", { { "Health kit", "item_healthkit" }, { "Battery", "item_battery" }, { "Grenade", "weapon_frag" }, { "Rockets", "item_rpg_round" }, { "Shotgun shells", "item_box_buckshot" }, { "Crossbow bolts", "item_ammo_crossbow" } } },
}

if SERVER then
	util.AddNetworkString("apex.set"); util.AddNetworkString("apex.act"); util.AddNetworkString("apex.spawn")
	local spawned, hole, base, told = {}, nil, nil, {}

	local function me() local p = Entity(1); if IsValid(p) and p:IsPlayer() then return p end end
	local function loose(p, range) -- props with physics near the player
		local list = {}
		for _, e in ipairs(ents.FindInSphere(p:GetPos(), range)) do
			if e:GetClass():StartWith("prop_physics") then local o = e:GetPhysicsObject(); if IsValid(o) then list[#list + 1] = { e = e, o = o } end end
		end
		return list
	end
	local function living() local list = {}; for _, e in ipairs(ents.GetAll()) do if e:IsNPC() and e:Health() > 0 then list[#list + 1] = e end end return list end
	local function hurt(e, p, much) local d = DamageInfo(); d:SetDamage(much); d:SetAttacker(p); d:SetInflictor(p); d:SetDamageType(DMG_GENERIC); d:SetDamageForce(Vector(0, 0, 2000)); d:SetDamagePosition(e:WorldSpaceCenter()); e:TakeDamageInfo(d) end
	local function blast(pos, p, power) local e = ents.Create("env_explosion"); if not IsValid(e) then return end e:SetPos(pos); e:SetOwner(p); e:SetKeyValue("iMagnitude", tostring(power)); e:Spawn(); e:Activate(); e:Fire("Explode") end

	-- What the player had before we touched anything
	local function remember(p) if not base then base = { walk = p:GetWalkSpeed(), run = p:GetRunSpeed(), jump = p:GetJumpPower(), gravity = GetConVar("sv_gravity"):GetFloat() } end end
	local tints = { nil, Color(130, 220, 255), Color(255, 110, 30), Color(255, 205, 70), Color(255, 140, 200), Color(110, 240, 140) }
	local trail
	local function trailOn(p) if IsValid(trail) then trail:Remove() end; local c = tints[V.trail]; if c then trail = util.SpriteTrail(p, 0, c, true, 28, 0, 1.2, 1 / 14, "trails/laser.vmt") end end
	local function like(e, p) if V.friends and e:IsNPC() then e:AddEntityRelationship(p, D_LI, 99) end end

	local set = {
		god = function(p, v) if v then p:GodEnable() else p:GodDisable() end end,
		hidden = function(p, v) p:SetNoTarget(v) end,
		speed = function(p, v) p:SetWalkSpeed(base.walk * v); p:SetRunSpeed(base.run * v) end,
		jump = function(p, v) p:SetJumpPower(base.jump * v) end,
		weight = function(p, v) p:SetGravity(v) end,
		fly = function(p, v) p:SetMoveType(v and MOVETYPE_NOCLIP or MOVETYPE_WALK) end,
		size = function(p, v) p:SetModelScale(v, 0.4); p:SetViewOffset(Vector(0, 0, 64 * v)); p:SetViewOffsetDucked(Vector(0, 0, 28 * v)) end,
		time = function(p, v) game.SetTimeScale(v) end,
		gravity = function(p, v) RunConsoleCommand("sv_gravity", tostring(math.Round(base.gravity * v))); physenv.SetGravity(Vector(0, 0, -600 * v)) end,
		sleep = function(p, v) RunConsoleCommand("ai_disabled", v and "1" or "0") end,
		friends = function(p, v) for _, e in ipairs(living()) do if v then like(e, p) else e:AddEntityRelationship(p, e:Classify() == CLASS_PLAYER_ALLY and D_LI or D_HT, 0) end end end,
		freeze = function(p, v) if v then return end for _, x in ipairs(loose(p, 30000)) do x.o:EnableMotion(true); x.o:Wake() end end,
		trail = function(p) trailOn(p) end,
		rainbow = function(p, v) if not v then p:SetWeaponColor(Vector(0.3, 1.8, 2.1)) end end,
	}

	local function keep(e, p, name) spawned[#spawned + 1] = e; undo.Create(name); undo.AddEntity(e); undo.SetPlayer(p); undo.Finish() end
	local function prop(model, pos, p)
		if not util.IsValidModel(model) then return end
		local e = ents.Create("prop_physics"); if not IsValid(e) then return end
		e:SetModel(model); e:SetPos(pos); e:SetAngles(Angle(0, p:EyeAngles().y + 180, 0)); e:Spawn(); e:Activate(); return e
	end

	local act = {
		heal = function(p) p:SetHealth(math.max(p:Health(), p:GetMaxHealth())) end,
		armor = function(p) p:SetArmor(100) end,
		guns = function(p)
			for _, n in ipairs({ "weapon_crowbar", "weapon_stunstick", "weapon_pistol", "weapon_357", "weapon_smg1", "weapon_ar2", "weapon_shotgun", "weapon_crossbow", "weapon_rpg", "weapon_frag", "weapon_slam", "weapon_physcannon" }) do p:Give(n) end
			for _, a in ipairs({ "Pistol", "357", "SMG1", "SMG1_Grenade", "AR2", "AR2AltFire", "Buckshot", "XBowBolt", "RPG_Round", "Grenade", "slam" }) do p:GiveAmmo(100, a, true) end
		end,
		tools = function(p) p:Give("weapon_physgun"); p:Give("gmod_tool"); p:Give("gmod_camera") end,
		strip = function(p) p:StripWeapons() end,
		unfreeze = function(p) for _, x in ipairs(loose(p, 30000)) do x.o:EnableMotion(true); x.o:Wake() end end,
		cleanprops = function(p) for _, x in ipairs(loose(p, 30000)) do x.e:Remove() end end,
		cleanmap = function() game.CleanUpMap() end,
		doors = function() for _, n in ipairs({ "prop_door_rotating", "func_door", "func_door_rotating" }) do for _, e in ipairs(ents.FindByClass(n)) do e:Fire("Unlock"); e:Fire("Open") end end end,
		breakall = function() for _, n in ipairs({ "func_breakable", "func_breakable_surf" }) do for _, e in ipairs(ents.FindByClass(n)) do e:Fire("Break"); e:Fire("Shatter", "0.5 0.5 50") end end end,
		undoall = function() for _, e in ipairs(spawned) do if IsValid(e) then e:Remove() end end; spawned = {} end,
		killall = function(p) for _, e in ipairs(living()) do hurt(e, p, e:Health() + 1000) end end,
		removeall = function() for _, e in ipairs(living()) do e:Remove() end end,
		tiny = function() for _, e in ipairs(living()) do e:SetModelScale(math.max(0.25, e:GetModelScale() * 0.5), 0.5) end end,
		giant = function() for _, e in ipairs(living()) do e:SetModelScale(math.min(4, e:GetModelScale() * 2), 0.5) end end,
		blast = function(p) blast(p:GetEyeTrace().HitPos, p, 200) end,
		hole = function(p) hole = { pos = p:GetEyeTrace().HitPos + Vector(0, 0, 90), stop = CurTime() + 8 } end,
		tele = function(p) local t = p:GetEyeTrace(); if t.HitSky then return end p:SetPos(t.HitPos + t.HitNormal * 40) end,
		throw = function(p) local e = prop("models/props_c17/oildrum001_explosive.mdl", p:EyePos() + p:GetAimVector() * 70, p); if e then keep(e, p, "Barrel"); local o = e:GetPhysicsObject(); if IsValid(o) then o:SetVelocity(p:GetAimVector() * 1500) end end end,
		rain = function(p) local at = p:GetPos(); timer.Create("apex.rain", 0.1, 40, function() if not IsValid(p) then return end local up = util.TraceLine({ start = at + Vector(0, 0, 60), endpos = at + Vector(0, 0, 900), mask = MASK_SOLID_BRUSHONLY }).HitPos; local e = prop("models/props_junk/watermelon01.mdl", up + Vector(math.Rand(-300, 300), math.Rand(-300, 300), -30), p); if e then keep(e, p, "Melon") end end) end,
		launch = function(p) for _, x in ipairs(loose(p, 1500)) do x.o:EnableMotion(true); x.o:Wake(); x.o:SetVelocity(Vector(math.Rand(-150, 150), math.Rand(-150, 150), 900)) end end,
		ignite = function(p) local e = p:GetEyeTrace().Entity; if IsValid(e) then e:Ignite(12) end end,
		dance = function(p) for _, x in ipairs(loose(p, 1500)) do x.o:EnableMotion(true); x.o:EnableGravity(false); x.o:Wake(); x.o:SetVelocity(VectorRand() * 60 + Vector(0, 0, 50)); x.o:AddAngleVelocity(VectorRand() * 90) end end,
	}

	local function put(p, id, v)
		local r = byId[id]; if not r or r.kind == "button" then return end
		if r.kind == "switch" then v = v > 0.5 elseif r.kind == "choice" then v = math.Clamp(math.Round(v), 1, #r.list) else v = math.Clamp(v, r.lo, r.hi) end
		V[id] = v; remember(p); if set[id] then set[id](p, v) end
	end
	net.Receive("apex.set", function(_, p) local id, v = net.ReadString(), net.ReadFloat(); put(p, id, v) end)
	net.Receive("apex.act", function(_, p) local f = act[net.ReadString()]; if f and p:Alive() then f(p) end end)
	net.Receive("apex.spawn", function(_, p)
		local shelf = THINGS[net.ReadUInt(4)]; local x = shelf and shelf[2][net.ReadUInt(6)]; if not x or not p:Alive() then return end
		local t = p:GetEyeTrace()
		for i = 1, V.count do
			local pos = t.HitPos + t.HitNormal * 24 + Vector((i - 1) % 5 * 50 - (V.count > 1 and 100 or 0), math.floor((i - 1) / 5) * 50, 0); local e
			if shelf[1] == "Props" then
				e = prop(x[2], pos, p); if e then e:SetPos(pos - Vector(0, 0, e:OBBMins().z)); if V.big ~= 1 then e:SetModelScale(V.big, 0); e:Activate() end; local o = e:GetPhysicsObject(); if IsValid(o) and V.frozen then o:EnableMotion(false) end end
			else
				e = ents.Create(x[2]); if not IsValid(e) then return end
				if shelf[1] == "Vehicles" then e:SetModel(x[3]); e:SetKeyValue("vehiclescript", x[4]) elseif x[3] then e:SetKeyValue("additionalequipment", x[3]) end
				if x[1] == "Rebel" then e:SetKeyValue("citizentype", "3") end
				e:SetPos(pos + Vector(0, 0, shelf[1] == "Vehicles" and 40 or 8)); e:SetAngles(Angle(0, p:EyeAngles().y + 180, 0)); e:Spawn(); e:Activate(); like(e, p)
			end
			if IsValid(e) then keep(e, p, x[1]) end
		end
	end)

	-- A new life starts with the normal values, so ours go in again
	hook.Add("PlayerSpawn", "apex", function(p) timer.Simple(0.1, function() if not IsValid(p) or not base then return end for id, f in pairs(set) do if V[id] ~= byId[id].def then f(p, V[id]) end end end) end)
	hook.Add("OnEntityCreated", "apex", function(e) if V.friends then timer.Simple(0, function() local p = me(); if IsValid(e) and p then like(e, p) end end) end end)
	hook.Add("GetFallDamage", "apex", function() if V.nofall then return 0 end end)
	hook.Add("EntityTakeDamage", "apex", function(e, d)
		local a = d:GetAttacker(); if not IsValid(a) or not a:IsPlayer() or e == a then return end
		if V.damage > 1 then d:ScaleDamage(V.damage) end
	end)
	hook.Add("EntityFireBullets", "apex", function(e, b)
		if not IsValid(e) or not (e:IsPlayer() or IsValid(e:GetOwner()) and e:GetOwner():IsPlayer()) or not (V.boom or V.push) then return end
		local p, old = me(), b.Callback; if V.push then b.Force = (b.Force or 1) * 60 end
		b.Callback = function(a, t, d) if V.boom and p then timer.Simple(0, function() if IsValid(p) then blast(t.HitPos, p, 50) end end) end; if old then return old(a, t, d) end end
		return true
	end)
	hook.Add("KeyPress", "apex", function(p, k) if V.airjump and k == IN_JUMP and not p:OnGround() and p:GetMoveType() == MOVETYPE_WALK then local v = p:GetVelocity(); p:SetVelocity(Vector(0, 0, p:GetJumpPower() * 1.2 - v.z)) end end)

	local nextSlow = 0
	hook.Add("Think", "apex", function()
		local p = me(); if not p or not p:Alive() then return end
		local w = p:GetActiveWeapon()
		if IsValid(w) then
			if V.ammo then
				if w:GetMaxClip1() > 0 then w:SetClip1(w:GetMaxClip1()) end
				for _, a in ipairs({ w:GetPrimaryAmmoType(), w:GetSecondaryAmmoType() }) do if a >= 0 and p:GetAmmoCount(a) < 50 then p:SetAmmo(50, a) end end
			end
			if V.rapid and p:KeyDown(IN_ATTACK) and w:GetNextPrimaryFire() > CurTime() + 0.04 then w:SetNextPrimaryFire(CurTime() + 0.04) end
		end
		if V.steady then p:SetViewPunchAngles(Angle(0, 0, 0)) end
		if V.rainbow then local c = HSVToColor(CurTime() * 90 % 360, 1, 1); p:SetWeaponColor(Vector(c.r / 100, c.g / 100, c.b / 100)) end
		if hole then
			if CurTime() > hole.stop then hole = nil else
				for _, e in ipairs(ents.FindInSphere(hole.pos, 1500)) do
					local o = e:GetPhysicsObject(); local d = hole.pos - e:WorldSpaceCenter(); local n = d:Length(); d:Normalize()
					if e:IsNPC() then e:SetVelocity(d * 60) elseif not e:IsPlayer() and IsValid(o) and o:IsMotionEnabled() then o:Wake(); o:SetVelocity(d * math.min(1200, 120000 / (n + 60)) + d:Cross(Vector(0, 0, 1)) * 250) end
				end
			end
		end
		if CurTime() < nextSlow then return end; nextSlow = CurTime() + 0.1
		if V.regen and p:Health() < p:GetMaxHealth() then p:SetHealth(math.min(p:GetMaxHealth(), p:Health() + 3)) end
		if V.freeze or V.magnet or V.shield or V.float then
			for _, x in ipairs(loose(p, V.freeze and 30000 or 2500)) do
				local d = p:WorldSpaceCenter() - x.e:WorldSpaceCenter(); local n = d:Length(); d:Normalize()
				if V.freeze then x.o:EnableMotion(false)
				elseif V.shield and n < 220 then x.o:Wake(); x.o:SetVelocity(d * -500)
				elseif V.magnet and n > 160 then x.o:Wake(); x.o:SetVelocity(d * math.min(900, n * 1.5))
				elseif V.float then x.o:Wake(); local v = x.o:GetVelocity(); v.z = 45; x.o:SetVelocity(v) end
			end
		end
		if V.aura then for _, e in ipairs(ents.FindInSphere(p:GetPos(), V.reach)) do if e:IsNPC() and e:Health() > 0 and e:Disposition(p) ~= D_LI then hurt(e, p, e:Health() + 100) end end end
	end)
	return
end

---------------------------------------------------------------- the menu and what only you see
local ICE, WHITE, SOFT, BACK, SIDE, CARD, UP, OFF, GREEN, GOLD = Color(127, 220, 255), Color(243, 248, 252), Color(150, 172, 196), Color(9, 14, 24, 238), Color(13, 21, 36, 235), Color(20, 31, 50), Color(33, 51, 80), Color(38, 60, 94), Color(95, 240, 176), Color(255, 214, 77)
local FILE = "apex_menu.txt"
local favs, keys, notes, anim, found, things = {}, {}, {}, {}, {}, 1
local menuKey, bind, tab, scroll, goal, panel, held, drag, fade, open, search, was = KEY_RSHIFT, nil, "Home", 0, 0, nil, {}, nil, 0, false, "", nil

local function save()
	local on = {}; for _, r in ipairs(rows) do if r.kind ~= "button" and (V.keep or r.page == "Settings") and V[r.id] ~= r.def then on[r.id] = V[r.id] end end
	file.Write(FILE, util.TableToJSON({ favs = favs, keys = keys, menuKey = menuKey, on = on }))
end
local function note(s) table.insert(notes, 1, { s = s, stop = RealTime() + 2.6 }); notes[5] = nil end
local function pretty(r) local v = V[r.id]; if r.kind == "choice" then return r.list[v] end if r.step < 1 then return string.format("%.1f", v) .. r.unit end return string.format("%d", v) .. r.unit end
local function running(r) return r.kind ~= "button" and r.page ~= "Settings" and r.group ~= "How it spawns" and r.id ~= "reach" and r.id ~= "range" and V[r.id] ~= r.def end
local function send(id) local v = V[id]; net.Start("apex.set"); net.WriteString(id); net.WriteFloat(v == true and 1 or v == false and 0 or v); net.SendToServer() end
local function put(id, v, quiet) V[id] = v; send(id); if not quiet then save() end end
local function allOff() for _, r in ipairs(rows) do if r.kind ~= "button" and r.page ~= "Settings" and V[r.id] ~= r.def then put(r.id, r.def, true) end end save() end
local function press(r)
	if r.kind == "switch" then put(r.id, not V[r.id]); note(r.name .. (V[r.id] and " on" or " off"))
	elseif r.kind == "choice" then put(r.id, V[r.id] % #r.list + 1); note(r.name .. ": " .. pretty(r))
	elseif r.id == "off" then allOff(); note("Everything is off")
	elseif r.id == "menukey" then bind = "menu"; input.StartKeyTrapping()
	elseif r.kind == "button" then net.Start("apex.act"); net.WriteString(r.id); net.SendToServer(); note(r.name) end
end

local function fonts(k)
	for name, x in pairs({ title = { 34, 700 }, head = { 19, 700 }, name = { 20, 600 }, small = { 16, 500 }, tiny = { 14, 500 } }) do surface.CreateFont("apex." .. name, { font = "Segoe UI", size = math.max(11, math.Round(x[1] * k)), weight = x[2], antialias = true, extended = true }) end
end

-- Everything in the menu is measured for a screen 1080 high and scaled from there
local K, ox, oy, mx, my, click, right, middle, view, dt = 1, 0, 0, 0, 0, false, false, false, nil, 0
local function tint(c, a) return Color(c.r, c.g, c.b, (c.a or 255) * a * fade) end
local function mix(a, b, t) return Color(Lerp(t, a.r, b.r), Lerp(t, a.g, b.g), Lerp(t, a.b, b.b), Lerp(t, a.a or 255, b.a or 255)) end
local function box(x, y, w, h, r, c, a) draw.RoundedBox(math.Round(r * K), math.Round(ox + x * K), math.Round(oy + y * K), math.Round(w * K), math.Round(h * K), tint(c, a or 1)) end
local function text(s, x, y, font, c, how, a) draw.SimpleText(s, "apex." .. font, ox + x * K, oy + y * K, tint(c, a or 1), how == "right" and TEXT_ALIGN_RIGHT or how == "center" and TEXT_ALIGN_CENTER or TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER) end
local function over(x, y, w, h) if drag or view and (my < view[1] or my > view[2]) then return false end return mx >= x and mx < x + w and my >= y and my < y + h end
local function glide(key, to) local v = anim[key] or to; v = v + (to - v) * math.min(1, dt * 14); if math.abs(to - v) < 0.002 then v = to end; anim[key] = v; return v end

local function card(r, x, y, w)
	local hot = over(x, y, w, 66); local g = glide("h" .. r.id, hot and 1 or 0)
	if running(r) then box(x - 1, y - 1, w + 2, 68, 13, ICE, 0.4) end; box(x, y, w, 66, 12, mix(CARD, UP, g * 0.6))
	text(r.name, x + 18, y + 24, "name", WHITE); text(bind == r.id and "Press a key, Esc for none" or r.hint, x + 18, y + 46, "small", bind == r.id and GOLD or SOFT)
	if favs[r.id] then box(x + 7, y + 7, 7, 7, 3, GOLD) end
	if r.kind == "switch" then
		local t = glide("s" .. r.id, V[r.id] and 1 or 0); box(x + w - 66, y + 20, 48, 26, 13, mix(OFF, ICE, t)); box(x + w - 63 + 22 * t, y + 23, 20, 20, 10, WHITE); if hot and click then press(r) end
	elseif r.kind == "slider" then
		local bx, bw = x + w - 204, 126; local k = glide("v" .. r.id, math.Clamp((V[r.id] - r.lo) / (r.hi - r.lo), 0, 1)); box(bx, y + 30, bw, 6, 3, OFF); if k > 0.04 then box(bx, y + 30, bw * k, 6, 3, ICE) end; box(bx + bw * k - 9, y + 24, 18, 18, 9, WHITE); text(pretty(r), x + w - 16, y + 33, "small", WHITE, "right")
		if hot and click and mx > bx - 14 and mx < bx + bw + 14 then drag = { r = r, x = bx, w = bw } end
	elseif r.kind == "choice" then
		local bx = x + w - 184; box(bx, y + 15, 166, 36, 9, UP); text("<", bx + 16, y + 32, "head", SOFT, "center"); text(">", bx + 150, y + 32, "head", SOFT, "center"); text(pretty(r), bx + 83, y + 33, "small", WHITE, "center")
		if hot and click and mx > bx then if mx < bx + 55 then put(r.id, (V[r.id] - 2) % #r.list + 1) else put(r.id, V[r.id] % #r.list + 1) end end
	else
		if r.id == "menukey" then text(bind == "menu" and "Press it now" or string.upper(input.GetKeyName(menuKey) or "?"), x + w - 18, y + 33, "small", ICE, "right") else text(">", x + w - 26, y + 32, "head", mix(SOFT, ICE, g), "center") end
		if hot and click then press(r) end
	end
	if keys[r.id] and (r.kind == "switch" or r.kind == "button") then text(string.upper(input.GetKeyName(keys[r.id]) or "?"), x + w - 78, y + 33, "tiny", ICE, "right") end
	if hot and right then favs[r.id] = not favs[r.id] or nil; save() end
	if hot and middle and (r.kind == "switch" or r.kind == "button") and r.id ~= "menukey" then bind = r.id; input.StartKeyTrapping() end
end

local pics = {}
local function tile(x, n, i, px, py, w)
	local hot = over(px, py, w, 74); local g = glide("t" .. n .. "." .. i, hot and 1 or 0); box(px, py - g * 2, w, 74, 12, mix(CARD, UP, g))
	local pic = pics[x[1]]; if pic == nil then pic = false; if n == 2 or n == 4 then local m = Material("entities/" .. x[2] .. ".png", "smooth"); if not m:IsError() then pic = m end end; pics[x[1]] = pic end
	if pic then surface.SetMaterial(pic); surface.SetDrawColor(255, 255, 255, 255 * fade); surface.DrawTexturedRect(ox + (px + 10) * K, oy + (py + 11 - g * 2) * K, 52 * K, 52 * K) end
	text(x[1], pic and px + 74 or px + w / 2, py + 37 - g * 2, "small", WHITE, pic and "left" or "center")
	if hot and click then net.Start("apex.spawn"); net.WriteUInt(n, 4); net.WriteUInt(i, 6); net.SendToServer(); note(x[1] .. " spawned") end
end

local blur = Material("pp/blurscreen")
local function paint(self, sw, sh)
	dt = math.min(0.05, RealFrameTime()); fade = math.Approach(fade, open and 1 or 0, dt * 7); if fade == 0 and not open then self:Remove(); panel = nil; return end
	surface.SetDrawColor(255, 255, 255, 255); surface.SetMaterial(blur); for i = 1, 3 do blur:SetFloat("$blur", i * 1.4 * fade); blur:Recompute(); render.UpdateScreenEffectTexture(); surface.DrawTexturedRect(0, 0, sw, sh) end
	surface.SetDrawColor(0, 0, 0, 90 * fade); surface.DrawRect(0, 0, sw, sh)
	K = math.min(sh / 1080, sw / 1400); ox, oy = (sw - 1240 * K) / 2, (sh - 780 * K) / 2 + (1 - math.ease.OutCubic(fade)) * 26 * K
	local cx, cy = self:CursorPos(); mx, my = (cx - ox) / K, (cy - oy) / K; view = nil
	box(-1, -1, 1242, 782, 25, ICE, 0.22); box(0, 0, 1240, 780, 24, BACK); box(12, 12, 220, 756, 18, SIDE)
	-- The mountain
	draw.NoTexture(); local function poly(c, list) surface.SetDrawColor(tint(c, 1)); local v = {}; for i, p in ipairs(list) do v[i] = { x = ox + (32 + p[1]) * K, y = oy + (34 + p[2]) * K } end; surface.DrawPoly(v) end
	poly(WHITE, { { 20, 0 }, { 40, 34 }, { 29, 34 }, { 20, 18 } }); poly(WHITE, { { 20, 0 }, { 20, 18 }, { 11, 34 }, { 0, 34 } }); poly(ICE, { { 20, 0 }, { 26.5, 11 }, { 20, 11.5 }, { 13.5, 11 } })
	text("Apex", 84, 42, "head", WHITE); text("Garry's Mod", 84, 64, "small", SOFT)
	local at = 0; for i, p in ipairs(PAGES) do if p == tab then at = i end end; local slide = glide("page", at); if search == "" then box(22, 98 + (slide - 1) * 48, 200, 42, 10, UP, 0.9); box(22, 109 + (slide - 1) * 48, 4, 20, 2, ICE) end
	for i, p in ipairs(PAGES) do local py = 98 + (i - 1) * 48; local hot = over(22, py, 200, 42); local g = glide("p" .. p, (hot or p == tab) and 1 or 0); text(p, 44 + g * 3, py + 21, "name", mix(SOFT, WHITE, g)); if hot and click then tab = p; scroll, goal = 0, 0; anim.fresh = 0; if IsValid(self.find) then self.find:SetText("") end; search = "" end end
	text("Made by Apex Studios", 34, 726, "small", ICE); text("Version " .. VERSION, 34, 747, "tiny", SOFT)
	text(search ~= "" and "Search" or tab, 260, 48, "title", WHITE); local on = 0; for _, r in ipairs(rows) do if running(r) then on = on + 1 end end; box(261, 74, 8, 8, 4, on > 0 and GREEN or SOFT); text(on == 0 and "Nothing is running" or on == 1 and "1 mod is running" or on .. " mods are running", 278, 78, "small", SOFT)
	if IsValid(self.find) then self.find:SetPos(ox + 950 * K, oy + 32 * K); self.find:SetSize(248 * K, 38 * K); self.find:SetAlpha(255 * fade) end; box(934, 30, 280, 42, 12, CARD); if search == "" and not (IsValid(self.find) and self.find:HasFocus()) then text("Search all mods", 954, 51, "small", SOFT) end
	-- The mods
	local top, high, wide = 104, 652, 472; view = { top, top + high }; local come = glide("fresh", 1); render.SetScissorRect(ox + 240 * K, oy + top * K, ox + 1240 * K, oy + (top + high) * K, true)
	scroll = scroll + (goal - scroll) * math.min(1, dt * 16); local y, col, last = top - scroll + (1 - come) * 18, 0, nil
	local function row(r) if y > top - 80 and y < top + high then card(r, 258 + col * (wide + 10), y, wide) end; col = col + 1; if col == 2 then col = 0; y = y + 76 end end
	local function head(s) if col == 1 then col = 0; y = y + 76 end; if last then y = y + 12 end; text(s, 260, y + 14, "head", ICE); y = y + 34; last = s end
	if search ~= "" then local n = 0; for _, r in ipairs(rows) do if string.find(string.lower(r.name .. " " .. r.hint .. " " .. r.page), search, 1, true) then n = n + 1; row(r) end end; if n == 0 then text("Nothing is called that", 260, y + 14, "small", SOFT) end
	elseif tab == "Home" then
		head("Favorites"); for _, r in ipairs(rows) do if favs[r.id] then row(r) end end
		head("Running now"); local n = 0; for _, r in ipairs(rows) do if running(r) and not favs[r.id] then n = n + 1; row(r) end end; if n == 0 then text("Nothing besides your favorites", 260, y + 10, "small", SOFT); y = y + 34 end
		head("How it works"); for _, s in ipairs({ "Right click a mod to make it a favorite.", "Middle click a mod to give it a key.", string.upper(input.GetKeyName(menuKey) or "?") .. " opens and closes this menu.", "It only works when you play alone." }) do text(s, 260, y + 10, "small", SOFT); y = y + 28 end
	else
		for _, r in ipairs(rows) do if r.page == tab then if r.group ~= last then head(r.group) end; row(r) end end
		if tab == "Spawn" then for n, shelf in ipairs(THINGS) do head(shelf[1]); for i, x in ipairs(shelf[2]) do local c = (i - 1) % 4; if y > top - 90 and y < top + high then tile(x, n, i, 258 + c * 241, y, 231) end; if c == 3 or i == #shelf[2] then y = y + 84 end end end end
	end
	if col == 1 then y = y + 76 end; render.SetScissorRect(0, 0, 0, 0, false); view = nil
	local most = math.max(0, y + scroll - top - high + 6); goal = math.Clamp(goal, 0, most); if most > 0 then box(1226, top + (high - high * high / (high + most)) * math.Clamp(scroll / most, 0, 1), 4, high * high / (high + most), 2, ICE, 0.5) end
	if drag then
		if input.IsMouseDown(MOUSE_LEFT) then local r = drag.r; local v = math.Round((r.lo + math.Clamp((mx - drag.x) / drag.w, 0, 1) * (r.hi - r.lo)) / r.step) * r.step; v = math.Clamp(math.Round(v, 2), r.lo, r.hi); if v ~= V[r.id] then put(r.id, v, true) end else drag = nil; save() end
	end
	click, right, middle = false, false, false
end

local function show(on)
	open = on; if not on then bind = nil; if IsValid(panel) then panel:SetMouseInputEnabled(false); panel:SetKeyboardInputEnabled(false); if IsValid(panel.find) then panel.find:KillFocus() end end; gui.EnableScreenClicker(false); return end
	if not IsValid(panel) then
		panel = vgui.Create("EditablePanel"); panel:SetSize(ScrW(), ScrH()); K = math.min(ScrH() / 1080, ScrW() / 1400); fonts(K); panel.Paint = paint; anim.fresh = 0
		panel.OnMousePressed = function(_, b) if b == MOUSE_LEFT then click = true elseif b == MOUSE_RIGHT then right = true elseif b == MOUSE_MIDDLE then middle = true end; if IsValid(panel.find) then panel.find:KillFocus() end end
		panel.OnMouseWheeled = function(_, d) goal = goal - d * 90 end
		local f = vgui.Create("DTextEntry", panel); panel.find = f; f:SetFont("apex.small"); f:SetPaintBackground(false); f:SetTextColor(WHITE); f:SetCursorColor(ICE); f:SetUpdateOnType(true); f.OnValueChange = function(_, s) search = string.lower(string.Trim(s)); goal = 0 end
	end
	panel:MakePopup(); panel:SetKeyboardInputEnabled(true)
end

local function hit(k) local now = input.IsKeyDown(k); local before = held[k]; held[k] = now; return now and not before end
local lookAt = 0
hook.Add("Think", "apex.menu", function()
	if bind then
		local k = input.CheckKeyTrapping()
		if k then
			if bind == "menu" then if k ~= KEY_ESCAPE and k < MOUSE_FIRST then menuKey = k; note("Menu key: " .. string.upper(input.GetKeyName(k) or "?")) end
			elseif k == KEY_ESCAPE then keys[bind] = nil; note("Key removed") elseif k < MOUSE_FIRST then keys[bind] = k; note(byId[bind].name .. ": " .. string.upper(input.GetKeyName(k) or "?")) end
			held[k] = true; bind = nil; save()
		end
		return
	end
	local typing = gui.IsGameUIVisible() or gui.IsConsoleVisible() or IsValid(vgui.GetKeyboardFocus()) and vgui.GetKeyboardFocus() ~= panel
	if hit(menuKey) and (not typing or open) then show(not open) end
	for id, k in pairs(keys) do local now = hit(k); if now and not typing and not open and byId[id] then press(byId[id]) end end
	if (V.espnpc or V.espprop or V.espitem) and RealTime() > lookAt then
		lookAt = RealTime() + 0.25; found = {}; local p = LocalPlayer(); if not IsValid(p) then return end
		local all = {}; for _, e in ipairs(ents.FindInSphere(p:GetPos(), V.range)) do
			local c = e:GetClass(); if V.espnpc and e:IsNPC() and e:Health() > 0 then all[#all + 1] = { e = e, c = ICE, n = language.GetPhrase(c) } elseif V.espprop and c:StartWith("prop_physics") then all[#all + 1] = { e = e, c = GOLD, n = "Prop" } elseif V.espitem and (c:StartWith("item_") or e:IsWeapon() and not IsValid(e:GetOwner())) then all[#all + 1] = { e = e, c = GREEN, n = language.GetPhrase(c) } end
		end
		for _, x in ipairs(all) do x.d = x.e:GetPos():DistToSqr(p:GetPos()) end; table.sort(all, function(a, b) return a.d < b.d end); for i = 1, math.min(40, #all) do found[i] = all[i] end
	elseif not (V.espnpc or V.espprop or V.espitem) then found = {} end
end)

hook.Add("CreateMove", "apex.menu", function(c) local p = LocalPlayer(); if V.bhop and IsValid(p) and c:KeyDown(IN_JUMP) and not p:OnGround() and p:GetMoveType() == MOVETYPE_WALK and p:WaterLevel() < 2 then c:RemoveKey(IN_JUMP) end end)
hook.Add("CalcView", "apex.menu", function(p, pos, ang, fov)
	if not (V.third or V.fov > 0) or not p:Alive() or p:InVehicle() then return end
	if not V.third then return { origin = pos, angles = ang, fov = math.min(150, fov + V.fov) } end
	local t = util.TraceHull({ start = pos, endpos = pos - ang:Forward() * 110 * math.max(1, V.size) + ang:Right() * 18, filter = p, mins = Vector(-5, -5, -5), maxs = Vector(5, 5, 5) }); return { origin = t.HitPos, angles = ang, fov = math.min(150, fov + V.fov), drawviewer = true }
end)
hook.Add("PreRender", "apex.menu", function() if V.bright then render.SetLightingMode(1); was = true end end)
local function normal() if was then render.SetLightingMode(0); was = nil end end
hook.Add("PostRender", "apex.menu", normal); hook.Add("PreDrawHUD", "apex.menu", normal)
hook.Add("PreDrawHalos", "apex.menu", function() if not V.glow then return end local by = {}; for _, x in ipairs(found) do if IsValid(x.e) then by[x.c] = by[x.c] or {}; table.insert(by[x.c], x.e) end end; for c, list in pairs(by) do halo.Add(list, c, 2, 2, 1, true, true) end end)
local looks = { nil, { 0.02, 0.06, 0.1, 0.8, 1.1 }, { 0.08, 0.04, 0, 1.1, 1.05 }, { 0, 0, 0, 0, 1.2 }, { 0, 0, 0.03, 1.9, 1.15 }, { 0, 0.07, 0, 1.2, 1.1 }, { 0.08, 0.05, 0, 0.3, 1.1 } }
hook.Add("RenderScreenspaceEffects", "apex.menu", function() local l = looks[V.filter]; if l then DrawColorModify({ ["$pp_colour_addr"] = l[1], ["$pp_colour_addg"] = l[2], ["$pp_colour_addb"] = l[3], ["$pp_colour_brightness"] = 0, ["$pp_colour_contrast"] = l[5], ["$pp_colour_colour"] = l[4], ["$pp_colour_mulr"] = 0, ["$pp_colour_mulg"] = 0, ["$pp_colour_mulb"] = 0 }) end end)

hook.Add("HUDPaint", "apex.menu", function()
	local w, h = ScrW(), ScrH(); local p = LocalPlayer(); if not IsValid(p) then return end
	for _, x in ipairs(found) do if IsValid(x.e) then
		local s = x.e:WorldSpaceCenter():ToScreen()
		if s.visible then
			draw.SimpleTextOutlined(x.n, "apex.tiny", s.x, s.y - 8, x.c, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER, 1, color_black); draw.SimpleTextOutlined((x.e:IsNPC() and x.e:Health() .. " hp, " or "") .. math.Round(x.e:GetPos():Distance(p:GetPos()) * 0.01905) .. " m", "apex.tiny", s.x, s.y + 8, WHITE, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER, 1, color_black)
			if V.lines then surface.SetDrawColor(x.c.r, x.c.g, x.c.b, 130); surface.DrawLine(w / 2, h, s.x, s.y) end
		end
	end end
	if V.cross > 1 then surface.SetDrawColor(ICE); if V.cross == 2 then draw.RoundedBox(3, w / 2 - 3, h / 2 - 3, 6, 6, ICE) elseif V.cross == 3 then surface.DrawCircle(w / 2, h / 2, 12, ICE) else surface.DrawRect(w / 2 - 9, h / 2 - 1, 18, 2); surface.DrawRect(w / 2 - 1, h / 2 - 9, 2, 18) end end
	if V.mark then draw.SimpleText("Apex, made by Apex Studios", "apex.tiny", w / 2, 16, Color(127, 220, 255, 190), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER) end
	if V.list then local i = 0; for _, r in ipairs(rows) do if running(r) and i < 24 then draw.SimpleText(r.name .. (r.kind == "switch" and "" or "  " .. pretty(r)), "apex.small", w - 20, 40 + i * 21, GREEN, TEXT_ALIGN_RIGHT, TEXT_ALIGN_CENTER); i = i + 1 end end end
	for i = #notes, 1, -1 do local n = notes[i]; if RealTime() > n.stop then table.remove(notes, i) end end
	for i, n in ipairs(notes) do local a = math.Clamp((n.stop - RealTime()) * 3, 0, 1); surface.SetFont("apex.small"); local tw = surface.GetTextSize(n.s); draw.RoundedBox(12, w / 2 - tw / 2 - 20, 36 + (i - 1) * 46, tw + 40, 38, Color(9, 14, 24, 220 * a)); draw.SimpleText(n.s, "apex.small", w / 2, 55 + (i - 1) * 46, Color(243, 248, 252, 255 * a), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER) end
end)

fonts(math.min(ScrH() / 1080, ScrW() / 1400))
hook.Add("InitPostEntity", "apex.menu", function()
	local t = util.JSONToTable(file.Read(FILE, "DATA") or "") or { favs = { god = true, fly = true, speed = true, guns = true, ammo = true, time = true } }
	favs = t.favs or {}; menuKey = t.menuKey or menuKey; keys = {}; for id, k in pairs(t.keys or {}) do if byId[id] then keys[id] = k end end
	for id, v in pairs(t.on or {}) do local r = byId[id]; if r and type(v) == type(r.def) then if r.kind == "choice" then v = math.Clamp(math.Round(v), 1, #r.list) elseif r.kind == "slider" then v = math.Clamp(v, r.lo, r.hi) end; put(id, v, true) end end
	note("Apex is ready. Press " .. string.upper(input.GetKeyName(menuKey) or "?"))
end)
