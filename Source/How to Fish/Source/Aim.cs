// Apex How to Fish - made by Apex Studios
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexFish;

/// <summary>Aim lock, shots that find their target and the trigger bot. Works on fish, creatures and things, never on other players.</summary>
static class Aimer
{
    // Same order as the choices in the menu
    const int Alive = 0, OnlyFish = 1, OnlyBosses = 2, All = 3;
    public static readonly string[] Kinds = { "Anything alive", "Only fish", "Only bosses", "Everything" }, When = { "Right mouse", "Always", "Left mouse" };

    static readonly List<Item> near = new(); static readonly Dictionary<Item, Collider[]> bodies = new(); static float next;
    static Item locked; static Bow drawn;
    /// <summary>What the lock holds on to right now.</summary>
    public static Item Locked => locked;
    /// <summary>How often the trigger bot fired.</summary>
    public static int Fired;

    static bool Active => Game.Ready && !Menu.Open && !Game.Me.BlockInputs && !Boat.IsDrivingLocally;
    static Weapon Gun => Game.Me.Holding.HeldItem != null ? Game.Me.Holding.HeldItem.Weapon : null;
    static Melee Blade => Game.Me.Holding.HeldItem != null ? Game.Me.Holding.HeldItem.Melee : null;

    static bool Fits(Item i, int kind)
    {
        if (i == null || i.IsDestroying || i.HasPlayerHolder || i.IsInInventory) return false; var c = i.Creature; if (c == null || c.IsDead) return kind == All;
        return kind switch { OnlyFish => c is Fish, OnlyBosses => c.BossType != 0, _ => true };
    }

    static List<Item> Near()
    {
        if (Time.unscaledTime < next) return near; next = Time.unscaledTime + 0.15f; near.Clear(); near.AddRange(Game.Items); if (bodies.Count > 400) bodies.Clear(); return near;
    }

    static readonly List<(float d, Bounds b)> parts = new();
    /// <summary>The part closest to the middle of the body that can be seen from there, and how big it is. A fish lying on the ground is often half hidden by an edge.</summary>
    static bool See(Vector3 from, Item i, out Vector3 at, out float size)
    {
        if (!bodies.TryGetValue(i, out var all)) bodies[i] = all = i.GetComponentsInChildren<Collider>(true);
        at = i.transform.position; size = 0.15f; parts.Clear(); Bounds whole = default; foreach (var c in all) if (c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy) { var b = c.bounds; if (parts.Count == 0) whole = b; else whole.Encapsulate(b); parts.Add((0f, b)); }
        if (parts.Count == 0) return Clear(from, at); for (int n = 0; n < parts.Count; n++) parts[n] = ((parts[n].b.center - whole.center).sqrMagnitude, parts[n].b); parts.Sort((a, b) => a.d.CompareTo(b.d));
        for (int n = 0; n < parts.Count && n < 6; n++)
        {
            var b = parts[n].b; at = b.center; size = Mathf.Max(0.08f, Mathf.Min(b.extents.x, Mathf.Min(b.extents.y, b.extents.z))); if (Clear(from, at)) return true;
            var top = at + Vector3.up * (b.extents.y * 0.7f); if (Clear(from, top)) { at = top; return true; }
        }
        at = parts[0].b.center; return false;
    }

    /// <summary>As wide as a bullet, so it does not get caught on an edge. Stops just before the target, which may lie on the ground.</summary>
    static bool Clear(Vector3 from, Vector3 to) { if (Mods.AimWalls.On) return true; var d = to - from; float far = d.magnitude - 0.12f; return far <= 0f || !Physics.SphereCast(from, 0.06f, d, out _, far, GameInfo.LevelLayer, QueryTriggerInteraction.Ignore); }

    /// <summary>Where to aim so that a shot arrives together with the target: it swims on, and arrows drop.</summary>
    static Vector3 Lead(Vector3 from, Vector3 at, Item i, Weapon gun, float speed)
    {
        if (gun == null || speed < 1f || ProjectileManager.Instance == null) return at; var type = ProjectileManager.Instance.GetType(gun.Attachments.ProjectileType); if (type != null && type.IsHitScan) return at;
        var v = i.Rig != null && !i.Rig.isKinematic ? i.Rig.linearVelocity : Vector3.zero; if (v.sqrMagnitude > 900f || v.sqrMagnitude < 2.2f) v = Vector3.zero; float fall = gun._weaponInfo != null ? gun._weaponInfo.ProjectileGravity : 0f; var aim = at;
        for (int k = 0; k < 3; k++) { float t = (aim - from).magnitude / speed; if (t > 4f) return at; aim = at + v * t + Vector3.up * (0.5f * fall * t * Mathf.Max(0f, t - Time.fixedDeltaTime)); }        // the game moves arrows in steps, that makes them drop a little less
        return aim;
    }
    /// <summary>A bow that is only half drawn is slow, so aim for the full draw. The shot itself is corrected when it leaves.</summary>
    static float Pace(Weapon gun) => gun == null ? 0f : gun is Bow b ? b._projSpeed * (b._projectileSpeedCurve != null && b._projectileSpeedCurve.length > 0 ? b._projectileSpeedCurve.Evaluate(1f) : 1f) : gun.GetProjectileSpeed();

    /// <summary>The target closest to the middle of the screen.</summary>
    static Item Best(int kind, float circle, Vector3 look, out Vector3 aim)
    {
        aim = default; var cam = Game.Cam.transform; var gun = Gun; float speed = Pace(gun), low = circle; Item best = null;
        foreach (var i in Near())
        {
            if (!Fits(i, kind)) continue; if ((i.transform.position - cam.position).sqrMagnitude > 90000f || Vector3.Angle(look, i.transform.position - cam.position) > circle + 25f) continue;
            if (!See(cam.position, i, out var at, out _)) continue; float a = Vector3.Angle(look, at - cam.position); if (a > circle) continue; if (i == locked) a *= 0.6f;        // stay with the one we have
            if (a >= low) continue; low = a; best = i; aim = Lead(cam.position, at, i, gun, speed);
        }
        return best;
    }

    // ---------- Aim lock ----------
    static bool Wanted()
    {
        if (!Mods.AimLock.On || !Active || Gun == null && Blade == null) return false; if (Mods.AimWhen.Index == 1) return true;
        var m = Mouse.current; return m != null && (Mods.AimWhen.Index == 0 ? m.rightButton.isPressed : m.leftButton.isPressed);
    }
    /// <summary>Turns the view. Runs right after the game has read the mouse.</summary>
    public static void Turn(PlayerCamera cam)
    {
        if (!Wanted()) { locked = null; return; } locked = Best(Mods.AimAt.Index, Mods.AimCircle.Value, Quaternion.Euler(cam._rot) * Vector3.forward, out var aim); if (locked == null) return;
        var want = Quaternion.LookRotation(aim - cam.CamTransform.position).eulerAngles; float x = want.x > 180f ? want.x - 360f : want.x, by = Mods.AimSpeed.Value >= Mods.AimSpeed.Max ? 1f : 1f - Mathf.Exp(-Mods.AimSpeed.Value * Time.unscaledDeltaTime);
        var r = cam._rot; r.x += (Mathf.Clamp(x - cam._moveRot.x, -90f, 90f) - r.x) * by; r.y += Mathf.DeltaAngle(r.y, want.y) * by; cam._rot = r;
    }

    // ---------- Shots that find the target ----------
    static readonly Dictionary<uint, Item> chase = new(); static Item aimed;
    /// <summary>Remembers what an arrow is after. Bullets are too fast to need it.</summary>
    public static void Follow(uint id) { if (aimed == null) return; if (chase.Count > 60) chase.Clear(); chase[id] = aimed; aimed = null; }
    /// <summary>A fish wriggles while an arrow is on its way, so the arrow is corrected as it flies.</summary>
    public static void Chase(Projectile p)
    {
        if (chase.Count == 0 || !p.IsLocal || p.Owner != Game.Me || !chase.TryGetValue(p.Id, out var i)) return; if (i == null || i.IsDestroying || i.HasPlayerHolder || i.IsInInventory) { chase.Remove(p.Id); return; }
        if (!See(p.Position, i, out var at, out _)) return; float speed = p.Velocity.magnitude; var to = Lead(p.Position, at, i, Gun, speed) - p.Position; if (Vector3.Angle(to, p.Velocity) > 60f) { chase.Remove(p.Id); return; } p.Velocity = to.normalized * speed;
    }
    static Item pulled;       // what the trigger bot is shooting at in this moment
    /// <summary>Which way a shot from there has to go, or false when it should fly as it is.</summary>
    public static bool Steer(Player owner, bool local, ref Vector3 from, float speed, out Vector3 dir)
    {
        dir = default; aimed = null; if (!local || owner != Game.Me || !Game.Ready || from.y < -5000f) return false; var i = pulled != null ? pulled : locked != null ? locked : Mods.AimShots.On ? Best(Mods.AimAt.Index, Mods.AimCircle.Value, Game.Cam.transform.forward, out _) : null; if (i == null) return false;
        // An edge right in front of the gun: start at the eyes, like the game does with a scope
        if (!See(from, i, out var at, out _)) { var eye = Game.Cam.transform.position; if (!See(eye, i, out at, out _)) return false; from = eye + (at - eye).normalized * Mathf.Min(0.6f, (at - eye).magnitude * 0.5f); }
        dir = (Lead(from, at, i, Gun, speed) - from).normalized; if (dir == Vector3.zero) return false; aimed = speed < 200f ? i : null; return true;
    }

#if TEST
    public static string Now() { var i = Under(Mods.TriggerAt.Index); var g = Gun; var c = Game.Cam.transform; return "under " + (i == null ? "nothing" : i.GetName()) + ", locked " + (locked == null ? "nothing" : locked.GetName() + " at " + (locked.transform.position - c.position) + " " + Vector3.Angle(c.forward, locked.transform.position - c.position) + " degrees") + ", active " + Active + (g is Bow b ? ", charging " + b._isCharging + " " + b._curCharge + ", mine " + (drawn == b) + ", can shoot " + b.CanShoot + ", reload " + b.HasPendingOrActiveReload + ", ammo " + b.Ammo : ""); }
    public static string Why(Item f)
    {
        var c = Game.Cam.transform; bool see = See(c.position, f, out var at, out _); var b = Best(Mods.AimAt.Index, Mods.AimCircle.Value, Game.Cam.transform.forward, out _);
        return "why: shots " + Mods.AimShots.On + ", fits " + Fits(f, Mods.AimAt.Index) + ", in list " + Near().Contains(f) + " of " + near.Count + ", sees " + see + " parts " + parts.Count + "/" + bodies[f].Length + ", angle " + Vector3.Angle(c.forward, at - c.position) + ", best " + (b == null ? "none" : b.GetName() + (b == f ? "" : " (another) at " + (b.transform.position - c.position)));
    }
#endif

    // ---------- Trigger bot ----------
    /// <summary>What lies under the crosshair, with a little room around small and far things.</summary>
    static Item Under(int kind)
    {
        var cam = Game.Cam.transform; var gun = Gun; float speed = Pace(gun), low = float.MaxValue; Item best = null;
        foreach (var i in Near())
        {
            if (!Fits(i, kind)) continue; var to = i.transform.position - cam.position; if (to.sqrMagnitude > 90000f || Vector3.Angle(cam.forward, to) > 40f) continue;
            if (!See(cam.position, i, out var at, out var size)) continue; float far = Mathf.Max(0.3f, (at - cam.position).magnitude), room = Mathf.Max(1f, Mathf.Atan(size * 1.3f / far) * Mathf.Rad2Deg);
            float a = Mathf.Min(Vector3.Angle(cam.forward, at - cam.position), Vector3.Angle(cam.forward, Lead(cam.position, at, i, gun, speed) - cam.position)); if (a > room || a >= low) continue; low = a; best = i;
        }
        return best;
    }

    public static void Tick()
    {
        if (!Mods.Trigger.On || !Active) { if (drawn != null) { if (drawn._isCharging) drawn.CancelCharge(true); drawn = null; } return; }
        var gun = Gun; var blade = Blade; if (gun == null && blade == null) { drawn = null; return; } var it = Under(Mods.TriggerAt.Index);
        if (gun is Bow bow)
        {
            // A bow needs to be drawn first, and is let go once it is ready
            if (it != null && !bow._isCharging && bow.CanShoot && !bow.HasPendingOrActiveReload) { bow.PrimaryInput(default); drawn = bow; }
            else if (drawn == bow && bow._isCharging && bow._curCharge >= 0.97f && it != null) Fire(it, () => bow.PrimaryInputCancel(default));
            return;
        }
        drawn = null; if (it == null) return;
        if (gun != null) { if (gun.CanShoot && !gun.HasCooldown()) Fire(it, gun.Shoot); }
        else if (blade.CanAttack() && blade._hands.All(h => h != null)) { /* the game has an unfinished weapon without hands */ See(Game.Cam.transform.position, it, out var at, out var size); if ((at - Game.Cam.transform.position).magnitude - size < blade._range) { blade.PrimaryInput(default); blade.PrimaryInputCancel(default); Fired++; } }
    }
    static void Fire(Item at, System.Action shoot) { pulled = at; try { shoot(); Fired++; } finally { pulled = null; } }

    // ---------- On the screen ----------
    public static void Draw()
    {
        if (!Game.Ready || Menu.Open) return; var cam = Game.Cam; if (cam == null) return;
        if (Mods.AimRing.On && (Mods.AimLock.On || Mods.AimShots.On) && Mods.AimCircle.Value < cam.fieldOfView * 0.75f) { float r = Mathf.Tan(Mods.AimCircle.Value * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * D.H / 2f; D.Edge(D.W / 2 - r, D.H / 2 - r, r * 2, r * 2, r, D.Accent.With(0.45f), 1.5f); }
        if (locked == null) return; See(cam.transform.position, locked, out var at, out _); var p = cam.WorldToScreenPoint(at); if (p.z < 0.3f) return; float x = p.x / Screen.width * D.W, y = D.H - p.y / Screen.height * D.H; D.Edge(x - 13, y - 13, 26, 26, 13, D.Bad, 2f); D.Box(x - 2, y - 2, 4, 4, 2, D.Bad);
    }
}

static class AimPatches
{
    [HarmonyPatch(typeof(PlayerCamera), "MouseMovement")]
    public static class Turn { static void Postfix(PlayerCamera __instance) { if (Game.Ready && __instance._player == Game.Me) Aimer.Turn(__instance); } }

    [HarmonyPatch(typeof(ProjectileManager), nameof(ProjectileManager.AddProjectile))]
    public static class One { static void Prefix(Player owner, bool isLocal, bool fromNpc, ref Vector3 pos, ref Vector3 velocity) { if (!fromNpc && Aimer.Steer(owner, isLocal, ref pos, velocity.magnitude, out var d)) velocity = d * velocity.magnitude; } static void Postfix(ProjectileManager __instance, bool isLocal, bool fromNpc) { if (isLocal && !fromNpc) Aimer.Follow(__instance._nextId - 1); } }

    [HarmonyPatch(typeof(ProjectileManager), "UpdateProjectileScan")]
    public static class Fly { static void Prefix(Projectile projectile) => Aimer.Chase(projectile); }

    /// <summary>A shotgun keeps its spread, the whole cloud turns.</summary>
    [HarmonyPatch(typeof(ProjectileManager), nameof(ProjectileManager.AddProjectiles))]
    public static class Many
    {
        static void Prefix(Player owner, bool isLocal, ref Vector3 pos, Vector3[] velocities)
        {
            if (velocities == null || velocities.Length == 0) return; var mid = Vector3.zero; foreach (var v in velocities) mid += v; if (!Aimer.Steer(owner, isLocal, ref pos, velocities[0].magnitude, out var d)) return;
            var q = Quaternion.FromToRotation(mid, d); for (int i = 0; i < velocities.Length; i++) velocities[i] = q * velocities[i];
        }
    }
}
