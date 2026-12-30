using System;
using System.Collections.Generic;
using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Utility;
using UnityEngine;

namespace ApexMods;

/// <summary>What you wear in the game itself, and what happens when you jump, hit and kill.</summary>
static class Dress
{
    public const int Layer = 7;
    public static Field Fx { get; private set; }

    static Sheet sheet;
    static Wearer me;
    static Clones clones;
    static bool hatHidden, wasGround = true, worn;
    static float air;
    static int jumps;
#if SELFTEST
    public static bool Landed;
#endif

    struct Blow { public Look Look; public V3 At, Dir; public float Size; }
    static readonly Queue<Blow> hits = new(), kills = new();

    /// <summary>Done while the game loads, so nothing has to be made in the middle of a run.</summary>
    public static void Build()
    {
        if (me != null || !Art.Ready) return;
        sheet = new Sheet("Apex effects", 8000, Art.Fx, Layer, 10);
        Fx = new Field(6000, sheet);
        clones = new Clones(Layer);
        me = new Wearer(Fx, Layer) { Floor = Floor, WingSize = 0.78f };
        me.Rig.Copy = (tone, life) =>
        {
            var look = Mods.InRun ? Mods.Player.playerRenderer : null;
            clones.Make(Models.Body != null ? Models.Body.Go : look == null ? null : look.rendererObject, tone, life);
        };
    }

    static float Floor(V3 at)
    {
        float k = me.Rig.K; Vector3 from = at + new V3(0, 2.2f * k, 0);
        return Physics.Raycast(from, Vector3.down, out var hit, 9f * k, Mods.Player.playerMovement.whatIsGround) ? hit.point.y : me.Rig.Feet.y;
    }

    static Look Which(string group) => Visuals.FirstPerson && group != "Trails" ? null : Looks.On(group);

    public static void LateTick()
    {
        if (me == null) return;
        var player = Mods.InRun ? Mods.Player : null;
        var look = player == null ? null : player.playerRenderer;
        var cam = PlayerCamera.Instance == null ? null : PlayerCamera.Instance.camera;
        if (look == null || look.rendererObject == null || look.renderer == null || cam == null)
        {
            if (!worn) return;
            worn = false; hatHidden = false; me.Clear(); Fx.Clear(); clones.Clear(); hits.Clear(); kills.Clear(); sheet.Hide();
            return;
        }
        if (Stage.Showing) return;             // the game is not drawn behind the menu
        worn = true;

        float dt = MyTime.paused ? 0f : MathF.Min(Time.deltaTime, 0.1f);
        Fx.Eye = Eye.Of(cam.transform);
        V3 feet = player.GetFeetPosition();
        if (Models.Body != null && Models.Body.Alive) me.Stand(Models.Body, feet);
        else
        {
            var fit = Fit.For(player.character);
            if (fit == null) return;
            me.Stand(look.rendererObject.transform, fit, feet);
        }
        Fx.K = me.Rig.K;
        me.Rig.Ground = player.playerMovement.grounded;
        me.Step(dt, default, Which);

        // The game's own hat would stick through the crown
        bool hide = me.Has("Crowns") && Models.Body == null;
        if ((hide || hatHidden) && look.hatRenderer != null) { look.hatRenderer.enabled = !hide; hatHidden = hide; }

        if (dt > 0f) { Hops(player.playerMovement, dt); Play(kills, 5, true); Play(hits, 8, false); }
        Graves.Step(dt);
        clones.Step(dt, default);
        Fx.Step(dt);
        Fx.Draw();
        sheet.Show();
    }

    static void Hops(PlayerMovement move, float dt)
    {
        var look = Looks.On("Jumps");
        bool ground = move.grounded; int used = move.usedJumps;
        if (look != null)
        {
            if (!ground && (wasGround && move.rb != null && move.rb.velocity.y > 2f || !wasGround && used > jumps)) me.Hop(false, look);
            else if (ground && !wasGround && air > 0.15f)
            {
                me.Hop(true, look);
#if SELFTEST
                Landed = true;
#endif
            }
        }
        air = ground ? 0f : air + dt; wasGround = ground; jumps = used;
    }

    static void Play(Queue<Blow> queue, int most, bool kill)
    {
        for (int i = 0; i < most && queue.Count > 0; i++) { var b = queue.Dequeue(); b.Look.Burst?.Invoke(Fx, b.At, b.Size, b.Dir); }
        while (queue.Count > 30) queue.Dequeue();
    }

    /// <summary>A hit or kill effect is on.</summary>
    public static bool Watches => worn && (Looks.On("Hits") != null || Looks.On("Kills") != null);

    /// <summary>Somebody was hit. Comes from the game for every single hit, so it has to be quick.</summary>
    public static void Hit(Enemy e, bool died)
    {
        if (me == null || !worn) return;
        var look = Looks.On(died ? "Kills" : "Hits");
        if (look == null) return;
        float k = me.Rig.K;
        V3 at = died ? e.GetFeetPosition() : e.GetCenterPosition(), way = at - me.Rig.Feet;
        if (way.Flat > 60f * k) return;
        var dir = new V3(way.x, 0, way.z).Unit;
        (died ? kills : hits).Enqueue(new Blow { Look = look, At = died ? at : at - dir * (0.25f * k), Dir = dir, Size = Math.Clamp(e.GetHeight() / k, 0.5f, 7f) });
    }
}
