using System;
using System.Collections.Generic;

namespace ApexMods;

/// <summary>The inside of one card on the visuals page: a little person that shows the effect live, so you see what you get before you take it.</summary>
sealed class Tile
{
    const float Meter = 57f, Ground = 142f, Slope = 0.26f;       // pixels in a meter, where the feet are, and how far we look down
    const float Stay = 1.3f, Away = 0.8f;                        // seconds a monster stands there, and is gone
    static readonly Eye eye = new() { Right = new V3(1, 0, 0), Up = new V3(0, MathF.Cos(Slope), MathF.Sin(Slope)), Ahead = new V3(0, -MathF.Sin(Slope), MathF.Cos(Slope)) };

    readonly Look look;
    readonly Field field;
    readonly Rig rig = new();
    readonly Memo memo = new();
    readonly List<(float x, float age, float life, Tone tone)> ghosts = new();
    readonly bool runs, victim;
    float t = Num.Roll(0f, 0.5f), hop = -1f, wait = 0.25f + Num.Roll(0f, 0.7f), gone, hurt;

    public Tile(Look look)
    {
        this.look = look;
        runs = look.Group == "Trails"; victim = look.Group is "Hits" or "Kills";
        field = new Field(260, Ui.Over, Ui.Behind) { Window = true, Eye = eye, AllBehind = runs };
        rig.Yaw = runs ? -1.5708f : 0f;
        rig.Copy = (tone, life) => { if (ghosts.Count < 6) ghosts.Add((0f, 0f, life, tone)); };
    }

    public void Draw(float x, float y, float dt, float hover)
    {
        t += dt; wait -= dt; hurt = MathF.Max(0f, hurt - dt * 4f);
        float zoom = Meter * (1f + 0.08f * hover), cx = x + 95f + (runs ? -44f : 0f), ground = y + Ground;
        field.X = cx; field.Y = ground; field.Zoom = zoom;
        field.X0 = x + 3f; field.X1 = x + 187f; field.Y0 = y + 3f; field.Y1 = y + 160f;

        var slide = runs ? new V3(3.6f, 0f, 0f) : default; float high = 0f;
        switch (look.Group)
        {
            case "Jumps":
                if (hop < 0f && wait <= 0f) { hop = 0f; look.Hop?.Invoke(rig, field, false); }
                if (hop >= 0f)
                {
                    hop += dt / 0.7f;
                    if (hop >= 1f) { hop = -1f; wait = 0.9f; look.Hop?.Invoke(rig, field, true); } else high = 4f * hop * (1f - hop) * 0.5f;
                }
                break;
            case "Hits":
                if (wait <= 0f) { wait = 0.95f; hurt = 1f; look.Burst?.Invoke(field, new V3(0f, 0.62f, -0.15f), 1.2f, new V3(1, 0, 0)); }
                break;
            case "Kills":
                bool was = gone > 0f; gone -= dt; if (was && gone <= 0f) { hurt = 0f; wait = Stay; }
                if (wait <= 0f && gone <= 0f) { gone = Away; wait = 9f; look.Burst?.Invoke(field, default, 1.2f, new V3(1, 0, 0)); }
                break;
        }

        rig.Feet = new V3(0f, high, 0f); rig.Ground = hop < 0f;
        field.Carry = rig.Moved; field.Slide = slide;
        rig.Step(dt, slide); memo.T += dt;
        look.Flow?.Invoke(rig, field, dt, memo);
        field.Step(dt); field.Draw();

        // The person or the monster between what is behind and what is in front
        Ui.Bit(Ui.Behind, Spr.Glow, cx, ground, 96f, 24f, Tone.Hex(0x9FC4E8), 0.10f);
        if (victim)
        {
            // Killed it shrinks away in a flash, and a new one pops up soon after
            float pop = look.Group == "Hits" ? 1f : gone > 0f ? 1f - (Away - gone) / 0.12f : Num.Back((Stay - Num.Clamp(wait / Stay) * Stay) / 0.3f), size = 92f * pop * (1f - 0.12f * MathF.Sin(hurt * MathF.PI)) * (1f + 0.08f * hover);
            if (size > 2f) Ui.Picture("icon:monster", cx + 5f * MathF.Sin(hurt * MathF.PI), ground + 4f - size / 2f, size, 1f, false, hurt > 0.6f || gone > 0f ? Tone.White * 1.6f : null);
            return;
        }
        float side = 1.8f * zoom * MathF.Cos(Slope) * 256f / 237f, foot = ground - high * zoom * MathF.Cos(Slope), bob = runs ? MathF.Abs(MathF.Sin(t * 11f)) * 4f : 0f;
        for (int i = ghosts.Count - 1; i >= 0; i--)
        {
            var g = ghosts[i]; g.age += dt; g.x += slide.x * dt; ghosts[i] = g;
            if (g.age >= g.life || g.x * zoom > 120f) { ghosts.RemoveAt(i); continue; }
            Ui.Picture("pic:run", cx + g.x * zoom, foot - side * (250f / 256f - 0.5f), side, 0.55f * (1f - g.age / g.life), false, g.tone);
        }
        Ui.Picture(runs ? "pic:run" : "pic:stand", cx, foot - bob - side * (250f / 256f - 0.5f), side);
    }
}
