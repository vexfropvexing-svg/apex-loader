using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using Assets.Scripts.Inventory__Items__Pickups.Interactables;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Inventory__Items__Pickups.Pickups;
using Assets.Scripts.Inventory__Items__Pickups.Stats;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>Remembers a value of the game while a module changes it, and puts it back afterwards.</summary>
class Held<T>
{
    readonly Func<IntPtr> owner;       // a new run brings new objects, whose own value has to be read again
    readonly Func<T> get;
    readonly Action<T> set;
    IntPtr from;
    T original;

    public Held(Func<IntPtr> owner, Func<T> get, Action<T> set) { this.owner = owner; this.get = get; this.set = set; }

    public void Run(bool on, Func<T, T> change)
    {
        var now = owner();
        if (now == IntPtr.Zero) { from = IntPtr.Zero; return; }
        if (on)
        {
            if (from != now) { original = get(); from = now; }
            set(change(original));
        }
        else if (from != IntPtr.Zero)
        {
            if (from == now) set(original);
            from = IntPtr.Zero;
        }
    }
}

static class Every
{
    static readonly Dictionary<string, float> next = new();
    public static bool Seconds(string what, float seconds)
    {
        if (next.TryGetValue(what, out var t) && Time.unscaledTime < t) return false;
        next[what] = Time.unscaledTime + seconds;
        return true;
    }
}

static class Move
{
    public static bool Bhop, SpeedMode, Moon, Glide, Jetpack, NoFall, SuperSlide;
    public static float BhopGain = 8f, BhopMax = 90f, SpeedValue = 45f, Gravity = 0.35f, SlidePower = 3f, DashPower = 70f, BlinkRange = 15f;

    const float HopStart = 12f, HopUp = 13f, HopPull = 35f;     // a hop is low and takes about half a second
    static float carried, lastY, dashUntil, groundedFor;
    static float hopped = -1f;
    static Vector3 dashDir;
    static Vector3? saved;
    static readonly Held<float> slide = new(
        () => Mods.InRun ? Mods.Player.playerMovement.movementValues.Pointer : IntPtr.Zero,
        () => Mods.Player.playerMovement.movementValues.slideForce, v => Mods.Player.playerMovement.movementValues.slideForce = v);

    public static float Carried => carried;
#if SELFTEST
    public static bool FakeJump; public static int Hops; public static System.Text.StringBuilder Trace; static int tick; static Vector3 rb0(PlayerMovement m) => m.rb.position;
    public static Vector3 FakeWish;
    static bool Jumping => FakeJump;
#else
    static bool Jumping => Input.GetKey(KeyCode.Space) || MyInputManager.GetButton(MyInputManager.Jump);
#endif

    /// <summary>Where the player wants to go, flat on the ground, from the game's own controls.</summary>
    static Vector3 Wish()
    {
#if SELFTEST
        if (FakeWish != Vector3.zero) return FakeWish;
#endif
        var cam = PlayerCamera.Instance;
        if (cam == null || Menu.IsOpen) return Vector3.zero;
        var dir = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f)
                * new Vector3(MyInputManager.GetAxis(MyInputManager.MoveHorizontal), 0f, MyInputManager.GetAxis(MyInputManager.MoveVertical));
        return dir.sqrMagnitude > 0.02f ? dir.normalized : Vector3.zero;
    }

    public static void FixedTick()
    {
        if (!Mods.InRun || MyTime.paused) { carried = 0f; return; }
        slide.Run(SuperSlide, v => v * SlidePower);
        if (Mods.Fly) return;
        var move = Mods.Player.playerMovement;
        var rb = move.rb;
        if (rb == null || rb.isKinematic) return;
        bool ground = move.grounded, jump = Jumping && !Menu.IsOpen;
        var v = rb.velocity;
        var wish = Wish();
        float dt = Time.fixedDeltaTime;

        if (Moon && !ground && v.y < lastY) v.y = lastY + (v.y - lastY) * Gravity;     // slows whatever pull the game applies
        if (Glide && jump && v.y < -4f) v.y = -4f;
        if (Jetpack && jump) v.y = Mathf.MoveTowards(v.y, 20f, 140f * dt);
        if (SpeedMode)
        {
            var flat = wish * SpeedValue;
            v.x = flat.x; v.z = flat.z;       // in the air too, so you stop where you let go
        }
        if (Bhop) Hop(move, ref v, wish, ground, jump, dt); else carried = 0f;
        if (Time.time < dashUntil) { v.x = dashDir.x * DashPower; v.z = dashDir.z * DashPower; v.y = Mathf.Max(v.y, 0f); }

        if (Moon || Glide || Jetpack || SpeedMode || Bhop || Time.time < dashUntil) rb.velocity = v;
        lastY = v.y;
#if SELFTEST
        if (Trace != null && tick++ % 4 == 0) Trace.Append($" {(ground ? "G" : "")}{rb.position.y:0.0}/{v.y:0}");
#endif
    }

    /// <summary>Hold jump: every hop leaves the ground at once and is a bit faster than the last one.</summary>
    static void Hop(PlayerMovement move, ref Vector3 v, Vector3 wish, bool ground, bool jump, float dt)
    {
        groundedFor = ground ? groundedFor + dt : 0f;
        float flat = new Vector2(v.x, v.z).magnitude;
        if (!jump || wish == Vector3.zero) { if (groundedFor > 0.1f) carried = 0f; return; }
        if (ground && groundedFor <= dt * 1.5f || ground && carried == 0f)
        {
            carried = Mathf.Min(BhopMax, Mathf.Max(carried, flat, HopStart) + BhopGain);
            move.Jump();
            v.y = HopUp; hopped = Time.time;
#if SELFTEST
            Hops++; if (Trace != null) Trace.Append($"\n  hop {Hops} at {Time.time:0.00} y {rb0(move).y:0.0}:");
#endif
        }
        else
        {
            if (!ground) v.y -= HopPull * dt;
            if (Time.time < hopped + 0.1f) v.y = Mathf.Min(v.y, HopUp);        // the game adds its own jump on top a moment later
        }
        if (carried <= 0f) return;
        // Turning in the air keeps the speed, like strafing.
        var dir = Vector3.RotateTowards(flat > 1f ? new Vector3(v.x, 0f, v.z) / flat : wish, wish, 6f * dt, 0f);
        v.x = dir.x * carried;
        v.z = dir.z * carried;
    }

    public static bool Dash()
    {
        if (!Mods.InRun) return false;
        dashDir = Wish();
        if (dashDir == Vector3.zero) dashDir = Quaternion.Euler(0f, PlayerCamera.Instance.transform.eulerAngles.y, 0f) * Vector3.forward;
        dashUntil = Time.time + 0.2f;
        return true;
    }

    public static bool Launch()
    {
        if (!Mods.InRun) return false;
        var rb = Mods.Player.playerMovement.rb;
        rb.velocity = new Vector3(rb.velocity.x, 65f, rb.velocity.z);
        return true;
    }

    public static bool Blink()
    {
        if (!Mods.InRun) return false;
        var dir = Quaternion.Euler(0f, PlayerCamera.Instance.transform.eulerAngles.y, 0f) * Vector3.forward;
        var from = Mods.Player.transform.position + Vector3.up;
        float far = BlinkRange;
        if (Physics.Raycast(from, dir, out var hit, far, Mods.Player.playerMovement.whatIsGround)) far = Mathf.Max(0f, hit.distance - 1.5f);
        return Teleport(from + dir * far);
    }

    public static bool Teleport(Vector3 to)
    {
        if (!Mods.InRun) return false;
        Mods.Player.playerMovement.TeleportPlayer(to);
        return true;
    }

    public static bool SaveSpot() { if (!Mods.InRun) return false; saved = Mods.Player.transform.position; return true; }
    public static bool LoadSpot() => saved.HasValue && Teleport(saved.Value);
    public static void NewRun() => saved = null;

    public static bool ToNearest<T>(Func<T, bool> good) where T : Component
    {
        var target = Loot.Nearest(good);
        return target != null && Teleport(target.transform.position + Vector3.up * 3f);
    }
}

static class Combat
{
    public static bool OneHit, ForceField, BlackHole, Rockets, NoDebuffs, Rage, Haste, Stonks, ShieldUp, AutoHeal;
    public static float FieldRadius = 12f, HoleRange = 45f, RocketCount = 6f, HealBelow = 0.5f;
    static readonly EStatusEffect[] Bad = { EStatusEffect.Slow, EStatusEffect.Freeze, EStatusEffect.Bleed, EStatusEffect.Poison, EStatusEffect.BossPoison };

    public static void Tick()
    {
        if (!Mods.InRun || MyTime.paused) return;
        var inv = Mods.Inventory;
        if (NoDebuffs && Every.Seconds("debuffs", 0.1f))
            foreach (var bad in Bad) if (inv.statusEffects.HasStatusEffect(bad)) inv.statusEffects.RemoveStatusEffect(bad);
        if (Every.Seconds("powers", 3f))
        {
            if (Rage) inv.statusEffects.OnPickupTriggered(EPickup.Rage);
            if (Haste) inv.statusEffects.OnPickupTriggered(EPickup.Haste);
            if (Stonks) inv.statusEffects.OnPickupTriggered(EPickup.Stonks);
            if (ShieldUp) inv.statusEffects.OnPickupTriggered(EPickup.Shield);
        }
        if (AutoHeal && Every.Seconds("heal", 0.2f) && !inv.playerHealth.IsDead() && inv.playerHealth.GetHpRatio() < HealBelow)
            inv.playerHealth.Heal(inv.playerHealth.maxHp, false);
        if (Rockets && Every.Seconds("rockets", 1.5f))
            EffectManager.Instance.SpawnRockets(Mathf.RoundToInt(RocketCount), 40f + 12f * inv.GetCharacterLevel(), 0f, "Apex rockets");
    }

    static Enemy[] around = Array.Empty<Enemy>();

    public static void FixedTick()
    {
        if (!ForceField && !BlackHole || !Mods.InRun || MyTime.paused) return;
        if (Every.Seconds("around", 0.1f)) around = Mods.Enemies();
        var me = Mods.Player.transform.position;
        var hole = me + Mods.Player.playerRenderer.transform.forward * 9f;
        if (PlayerCamera.Instance != null) hole = me + Quaternion.Euler(0f, PlayerCamera.Instance.transform.eulerAngles.y, 0f) * Vector3.forward * 11f;
        float dt = Time.fixedDeltaTime;
        foreach (var e in around)
        {
            if (e == null || e.rb == null || e.IsDeadOrDyingNextFrame()) continue;
            var pos = e.rb.position;
            var away = pos - me; away.y = 0f;
            float d = away.magnitude;
            if (ForceField && d < FieldRadius && d > 0.01f) e.rb.position = pos + away / d * (45f * dt);
            else if (BlackHole && d < HoleRange)
            {
                var to = hole - pos; to.y = 0f;
                if (to.sqrMagnitude > 4f) e.rb.position = pos + to.normalized * (28f * dt);
            }
        }
    }

    public static bool Storm(int count) { if (!Mods.InRun) return false; EffectManager.Instance.SpawnTornadoes(count); return true; }

    public static bool GiveUp()
    {
        if (!Mods.InRun || Mods.God) return false;
        Mods.Inventory.playerHealth.KillPlayer();
        return true;
    }
}

static class Loot
{
    public static bool PowerupRain, FastShrines, LongReach, BreakPots;
    public static float ReachFactor = 5f;
    static readonly EPickup[] Powers = { EPickup.Nuke, EPickup.Time, EPickup.Shield, EPickup.Rage, EPickup.Haste, EPickup.Stonks, EPickup.Magnet, EPickup.Health };
    static readonly System.Random dice = new();
    static readonly Queue<InteractablePot> pots = new();
    static ChargeShrine[] shrines = Array.Empty<ChargeShrine>();
    static readonly Held<float> reach = new(
        () => Detector == null ? IntPtr.Zero : Detector.Pointer, () => Detector.interactableRange, v => Detector.interactableRange = v);
    static DetectInteractables found;
    static DetectInteractables Detector
    {
        get
        {
            if (found == null && Mods.InRun && Every.Seconds("detector", 1f)) found = UnityEngine.Object.FindObjectOfType<DetectInteractables>();
            return found;
        }
    }

    public static void Tick()
    {
        if (!Mods.InRun || MyTime.paused) return;
        reach.Run(LongReach, v => v * ReachFactor);
        if (PowerupRain && Every.Seconds("rain", 1.2f)) RandomDrop();
        if (FastShrines)
        {
            if (Every.Seconds("shrines", 3f)) shrines = UnityEngine.Object.FindObjectsOfType<ChargeShrine>();
            foreach (var s in shrines) if (s != null && s.charging && !s.completed) s.currentChargeTime = Mathf.Max(s.currentChargeTime, s.chargeTime);
        }
        if (BreakPots && pots.Count == 0 && Every.Seconds("pots", 5f)) FindPots();
        for (int i = 0; i < 3 && pots.Count > 0; i++) { var p = pots.Dequeue(); if (p != null && !p.broken) p.Interact(); }
    }

    static void FindPots()
    {
        foreach (var p in UnityEngine.Object.FindObjectsOfType<InteractablePot>()) if (!p.broken) pots.Enqueue(p);
    }

    static void RandomDrop()
    {
        var spot = Mods.Player.transform.position + new Vector3(dice.Next(-8, 9), 2f, dice.Next(-8, 9));
        PickupManager.Instance.SpawnPickup(Powers[dice.Next(Powers.Length)], spot, 1, false, 0f);
    }

    public static T Nearest<T>(Func<T, bool> good) where T : Component
    {
        if (!Mods.InRun) return null;
        var me = Mods.Player.transform.position;
        T best = null; float at = float.MaxValue;
        foreach (var t in UnityEngine.Object.FindObjectsOfType<T>())
        {
            if (!good(t)) continue;
            float d = (t.transform.position - me).sqrMagnitude;
            if (d < at) { at = d; best = t; }
        }
        return best;
    }

    public static bool OpenNearestChest()
    {
        var chest = Nearest<InteractableChest>(c => !c.opening && c.CanInteract());
        return chest != null && chest.Interact();
    }

    public static bool RandomItems(int count)
    {
        if (!Mods.InRun) return false;
        var pool = DataManager.Instance.unsortedItems.ToArray().Where(i => i.inItemPool).ToList();
        for (int i = 0; i < count; i++) Mods.GiveItem(pool[dice.Next(pool.Count)].eItem);
        return true;
    }

    public static bool Xp(int amount) { if (!Mods.InRun) return false; Mods.Inventory.AddXp(amount); return true; }
}

static class World
{
    public static bool StopClock;
    static float stage, difficulty;
    static bool held;
    static int horde;

    public static void Tick()
    {
        if (!Mods.InRun) { held = false; horde = 0; return; }
        if (StopClock)
        {
            if (!held) { stage = MyTime.stageTimer; difficulty = MyTime.difficultyTimer; held = true; }
            MyTime.stageTimer = stage;
            MyTime.difficultyTimer = difficulty;
        }
        else held = false;
        for (int i = 0; i < 4 && horde > 0 && !MyTime.paused; i++, horde--)
        {
            var data = AnyEnemy();
            if (data == null) { horde = 0; return; }
            EnemyManager.Instance.SpawnEnemy(data, 0, true, EEnemyFlag.None, false);
        }
    }

    static EnemyData AnyEnemy()
    {
        var alive = Mods.Enemies().Where(e => e != null && !e.IsDeadOrDyingNextFrame() && !e.IsBoss()).ToArray();
        return alive.Length == 0 ? EnemyManager.Instance.testEnemy : alive[UnityEngine.Random.Range(0, alive.Length)].enemyData;
    }

    public static bool Horde(int count) { if (!Mods.InRun) return false; horde += count; return true; }

    public static bool Boss()
    {
        var data = Mods.InRun ? AnyEnemy() : null;
        if (data == null) return false;
        var at = Mods.Player.transform.position + Mods.Player.playerRenderer.transform.forward * 14f;
        EnemyManager.Instance.SpawnBoss(data.enemyName, 0, EEnemyFlag.Boss, at, 1.6f);
        return true;
    }

    public static bool KillBosses()
    {
        if (!Mods.InRun) return false;
        foreach (var e in Mods.Enemies()) if (e != null && !e.IsDeadOrDyingNextFrame() && e.IsBoss() && e.CanTakeDamage()) Mods.Hit(e);
        return true;
    }
}

static class Visuals
{
    public static bool WideView, FirstPerson, FarCamera, NoFog, FullBright, HideHud, NoNumbers, ChestBeams, PortalBeam, List = true, Speedo, Fps;
    public static float Fov = 110f, CameraDistance = 2f;

    static bool first, hud;
    static float normalFov;

    static readonly Held<Vector3> offset = new(
        () => PlayerCamera.Instance == null ? IntPtr.Zero : PlayerCamera.Instance.Pointer,
        () => PlayerCamera.Instance.offset3rdPerson, v => PlayerCamera.Instance.offset3rdPerson = v);
    static readonly List<LineRenderer> beams = new();
    static Vector3[] chestSpots = Array.Empty<Vector3>(), portalSpots = Array.Empty<Vector3>();

    public static void LateTick()
    {
        if (Menu.IsOpen) return;            // the cameras of the game are switched off behind the menu
        offset.Run(FarCamera, v => v * CameraDistance);

        var cam = PlayerCamera.Instance;
        if (cam != null && Mods.InRun)
        {
            if (WideView && cam.camera != null)
            {
                if (normalFov == 0f) normalFov = cam.camera.fieldOfView;
                cam.camera.fieldOfView = Fov;
            }
            else if (normalFov != 0f) { cam.camera.fieldOfView = normalFov; normalFov = 0f; }
            if (FirstPerson != first)
            {
                cam.SetCameraState(FirstPerson ? PlayerCamera.ECameraState.Player1st : PlayerCamera.ECameraState.Player3rd);
                first = FirstPerson;
            }
        }
        else { normalFov = 0f; first = false; }

        var ui = UiManager.Instance;
        if (ui != null && ui.hudGroup != null && (HideHud || hud)) { ui.hudGroup.alpha = HideHud ? 0f : 1f; hud = HideHud; }
        Beams();
    }

    static void Beams()
    {
        bool any = (ChestBeams || PortalBeam) && Mods.InRun;
        if (any && Every.Seconds("beams", 1f))
        {
            chestSpots = ChestBeams ? UnityEngine.Object.FindObjectsOfType<InteractableChest>().Where(c => !c.opening).Select(c => c.transform.position).ToArray() : Array.Empty<Vector3>();
            portalSpots = PortalBeam ? UnityEngine.Object.FindObjectsOfType<InteractableBossSpawner>().Select(c => c.transform.position).ToArray() : Array.Empty<Vector3>();
        }
        int want = any ? chestSpots.Length + portalSpots.Length : 0;
        while (beams.Count < want)
        {
            var line = Ring.NewLine("Apex Beam", 2);
            if (line == null) return;
            beams.Add(line);
        }
        for (int i = 0; i < beams.Count; i++)
        {
            if (beams[i] == null) continue;
            if (beams[i].gameObject.activeSelf != i < want) beams[i].gameObject.SetActive(i < want);
            if (i >= want) continue;
            bool chest = i < chestSpots.Length;
            var at = chest ? chestSpots[i] : portalSpots[i - chestSpots.Length];
            beams[i].SetPosition(0, at);
            beams[i].SetPosition(1, at + Vector3.up * (chest ? 45f : 120f));
            beams[i].startWidth = chest ? 0.5f : 1.6f;
            beams[i].endWidth = 0.1f;
            beams[i].startColor = beams[i].endColor = chest ? new Color(1f, 0.82f, 0.25f, 0.8f) : new Color(0.75f, 0.35f, 1f, 0.85f);
        }
    }
}

static class Troll
{
    public static bool Spin, Resize, RainbowMe, Drunk, UpsideDown, Pancakes, Popcorn, MemeWords, MusicWarp, Disco;
    public static float SpinSpeed = 720f, MySize = 3f, MusicSpeed = 1.4f, PancakeHeight = 0.2f;
    public static float SpinAngle { get; private set; }

    static readonly string[] Words = { "BONK", "OOF", "SKILL ISSUE", "GET REKT", "YOINK", "BRUH", "NOPE", "BYE BYE", "SHEESH", "ERROR 404", "SLIPPED", "MOM CALLED" };
    static readonly Dictionary<int, (Transform t, Vector3 scale)> flattened = new();
    static bool rim, warped;
    static readonly Held<Vector3> size = new(
        () => Body == null ? IntPtr.Zero : Body.Pointer, () => Body.localScale, v => Body.localScale = v);
    static Transform Body
    {
        get { var p = Mods.InRun ? Mods.Player.playerRenderer : null; return p == null || p.rendererObject == null ? null : p.rendererObject.transform; }
    }

    public static string Word() => Words[UnityEngine.Random.Range(0, Words.Length)];

    public static void LateTick()
    {
        SpinAngle = Spin ? (SpinAngle + SpinSpeed * Time.deltaTime) % 360f : 0f;
        Models.Size = Resize ? MySize : 1f;
        size.Run(Resize, v => v * MySize);
        if (Spin && Body != null) Body.Rotate(0f, SpinAngle, 0f, Space.World);

        if (Mods.InRun && (RainbowMe || rim))
        {
            var look = Mods.Player.playerRenderer;
            if (RainbowMe) look.SetRim(Color.HSVToRGB(Time.unscaledTime * 0.8f % 1f, 0.9f, 1f), 1f); else look.SetRimOff();
            rim = RainbowMe;
        }

        var cam = PlayerCamera.Instance;
        if (cam != null && Mods.InRun && (Drunk || UpsideDown))
        {
            float t = Time.unscaledTime;
            float roll = (UpsideDown ? 180f : 0f) + (Drunk ? Mathf.Sin(t * 1.3f) * 14f : 0f);
            cam.transform.rotation *= Quaternion.Euler(Drunk ? Mathf.Sin(t * 0.9f) * 4f : 0f, Drunk ? Mathf.Sin(t * 1.7f) * 5f : 0f, roll);
        }

        var music = MusicController.Instance;
        if (music != null && music.musicSource != null && (MusicWarp || warped))
        {
            music.musicSource.pitch = MusicWarp ? MusicSpeed : music.defaultPitch;
            warped = MusicWarp;
        }
        Flatten();
        if (Popcorn && Mods.InRun && !MyTime.paused && Every.Seconds("popcorn", 0.15f))
            foreach (var e in Mods.Enemies())
                if (e != null && e.rb != null && !e.rb.isKinematic && !e.IsDeadOrDyingNextFrame() && UnityEngine.Random.value < 0.12f)
                    e.rb.velocity = new Vector3(e.rb.velocity.x, 16f, e.rb.velocity.z);
    }

    static void Flatten()
    {
        if (Pancakes && Mods.InRun)
        {
            foreach (var e in Mods.Enemies())
            {
                if (e == null || e.renderer == null) continue;
                var t = e.renderer.transform;
                int id = t.GetInstanceID();
                if (!flattened.TryGetValue(id, out var f)) flattened[id] = f = (t, t.localScale);
                t.localScale = new Vector3(f.scale.x * 1.5f, f.scale.y * PancakeHeight, f.scale.z * 1.5f);
            }
        }
        else if (flattened.Count > 0)
        {
            foreach (var f in flattened.Values) if (f.t != null) f.t.localScale = f.scale;
            flattened.Clear();
        }
    }
}
