using System;
using Assets.Scripts.Utility;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Halo = UnityEngine.Rendering.PostProcessing.Bloom;

namespace ApexMods;

/// <summary>
/// The icy ledge next to the menu. Your own character stands there with everything you wear and shows what you point at.
/// The mountains are painted, the character and all effects are real. Meters here are the game's meters for a person of 1.8 m.
/// </summary>
static class Stage
{
    public const int Layer = 30;
    public const string LightName = "Apex stage light";
    public static Field Fx { get; private set; }
    /// <summary>The menu is on the screen, also while it fades away.</summary>
    public static bool Showing;
    /// <summary>The light in the shadows.</summary>
    public static Color Shade { get; private set; } = Color.gray;
    /// <summary>The color of the thing you point at, everything on the stage is lit by it.</summary>
    public static Tone Glow = Tone.Hex(0x7FDCFF);
    /// <summary>The name of who stands there.</summary>
    public static string Person => Models.Me >= 0 && Models.Me < Models.All.Count ? Models.All[Models.Me].Name : name;
    static string name = "Your character";
    public static bool HasPerson => person != null;
    /// <summary>Where the person's chest is on the screen, for sparks that fly there.</summary>
    public static float ChestX, ChestY;

    const float Fov = 30.1f, Tan = 0.26889f, Z = 50f, Facing = 208f, Small = 0.86f, Foe = 0.48f;
    static float wide = 1920f, middle = 1540f;      // the screen in pixels with 1080 lines, and where the character stands

    static GameObject root, person;
    static Camera camera;
    static Light sun;
    static Sheet sky, curtain, land, landLight, ledge, ledgeLight, fx;
    static Wearer me;
    static Clones clones;
    static Prop victim;
    static Puppet puppet;
    static Animator animator;
    static Fit fit;
    static CharacterDisplay display;
    static Renderer hat;
    static (IntPtr body, IntPtr skin, IntPtr hat) made;
    static bool post, moving, lifted;

    // What it shows
    static string subject = "";
    static Look demo;
    static string act = "";
    static Character who;
    static int color = 0x7FDCFF;
    static float t, x, yaw = Facing, run, up, hop = -1f, size = 1f, zoom = 1f, spin, spinSpeed, hurt, gone, time;
    static bool dragged;

    static float R(float a, float b) => Num.Roll(a, b);

    // ---------- Building, while the game loads ----------

    public static void Build()
    {
        if (camera != null || !Art.Ready) return;
        root = new GameObject("Apex Stage"); UnityEngine.Object.DontDestroyOnLoad(root);
        var go = new GameObject("Apex Stage Camera"); go.transform.SetParent(root.transform, false);
        camera = go.AddComponent<Camera>();
        camera.enabled = false; camera.cullingMask = 1 << Layer; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        camera.fieldOfView = Fov; camera.nearClipPlane = 0.5f; camera.farClipPlane = 60f; camera.depth = 50f;
        camera.allowHDR = true; camera.allowMSAA = false; camera.useOcclusionCulling = false; camera.eventMask = 0;

        Sheet Back(string name, int most, string tex, int queue) => new("Apex " + name, most, Art.Light(Art.Tex[tex], queue), Layer, 0, go.transform);
        sky = Back("back", 400, "fx", 1000); curtain = Back("curtain", 200, "aurora", 1001); land = Back("land", 64, "land", 1002); landLight = Back("land light", 64, "land-light", 1003);
        ledge = Back("ledge", 64, "ledge", 1004); ledgeLight = Back("ledge light", 64, "ledge-light", 1005);
        fx = new Sheet("Apex stage effects", 4500, Art.Fx, Layer, 5, root.transform);
        Fx = new Field(3500, fx);

        var lamp = new GameObject(LightName); lamp.transform.SetParent(root.transform, false);
        lamp.transform.rotation = Quaternion.LookRotation(new V3(0.52f, -0.62f, 0.66f));
        sun = lamp.AddComponent<Light>(); sun.type = LightType.Directional; sun.cullingMask = 1 << Layer; sun.shadows = LightShadows.None; sun.intensity = 0.72f; sun.enabled = false;

        me = new Wearer(Fx, Layer) { Floor = _ => 0f, Aside = 0.76f };
        clones = new Clones(Layer);
        me.Rig.Copy = (tone, life) => clones.Make(puppet != null ? puppet.Go : person, tone, life);
    }

    /// <summary>Glow and smooth edges, with the game's own tools. Without them the stage still works, only plainer.</summary>
    static void AddPost()
    {
        if (post || camera == null) return;
        var game = UnityEngine.Object.FindObjectOfType<PostProcessLayer>();
        if (game == null || game.m_Resources == null) return;
        post = true;
        try
        {
            var go = camera.gameObject; go.SetActive(false);
            var layer = go.AddComponent<PostProcessLayer>();
            layer.Init(game.m_Resources);
            layer.volumeTrigger = go.transform; layer.volumeLayer = 1 << Layer;
            layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            layer.finalBlitToCameraTarget = game.finalBlitToCameraTarget; layer.stopNaNPropagation = true;
            go.SetActive(true);

            var bloom = ScriptableObject.CreateInstance<Halo>();
            bloom.enabled.Override(true); bloom.intensity.Override(2.2f); bloom.threshold.Override(1.05f); bloom.softKnee.Override(0.45f); bloom.diffusion.Override(5.6f); bloom.clamp.Override(8f); bloom.fastMode.Override(true);
            var list = new Il2CppReferenceArray<PostProcessEffectSettings>(1); list[0] = bloom;
            var volume = PostProcessManager.instance.QuickVolume(Layer, 100f, list);
            UnityEngine.Object.DontDestroyOnLoad(volume.gameObject); volume.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }
        catch (Exception e) { Plugin.Log.LogWarning($"No glow on the stage: {e.Message}"); camera.gameObject.SetActive(true); }
    }

    static PlayerRenderer Source()
    {
        if (Mods.InRun) return Mods.Player.playerRenderer;
        if (display == null && Every.Seconds("display", 0.7f)) display = UnityEngine.Object.FindObjectOfType<CharacterDisplay>();
        return display == null ? null : display.playerRenderer;
    }

    /// <summary>Keeps a copy of your character ready, long before the menu opens.</summary>
    public static void Prepare()
    {
        if (camera == null) return;
        AddPost();
        // The lamps of the game must not shine on the stage
        if (Every.Seconds("lamps", 3f))
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional && l != sun && (l.cullingMask & 1 << Layer) != 0) l.cullingMask &= ~(1 << Layer);
        var src = Source();
        if (src != null && src.rendererObject != null && src.renderer != null && src.characterData != null)
        {
            if (!src.isDamageFlash) Double(src.characterData, src.rendererObject, null, src.hatRenderer, (src.rendererObject.Pointer, Id(src.renderer.sharedMaterial), Id(src.currentHat)));
            return;
        }
        if (Mods.InRun) return;
        // Nobody stands around in the main menu, so the double is made from the character you chose last
        var data = DataManager.Instance; var save = SaveManager.loaded ? SaveManager.Instance : null;
        var chosen = save == null || save.config == null ? null : save.config.preferences;
        if (data == null || chosen == null) return;
        var character = data.GetCharacterData(chosen.selectedCharacter);
        if (character == null || character.prefab == null) return;
        int number = chosen.characterSkins != null && chosen.characterSkins.TryGetValue(character.eCharacter, out var saved) ? saved : 0;
        var skin = data.GetSkin(character.eCharacter, number);
        // The list of the game is not always sorted, number 0 means the normal clothes
        if (number == 0) foreach (var normal in data.GetSkins(character.eCharacter)) if ((int)normal.skinType == 0) { skin = normal; break; }
        Double(character, character.prefab, skin, null, (character.prefab.Pointer, Id(skin), IntPtr.Zero));
    }

    static IntPtr Id(UnityEngine.Object o) => o == null ? IntPtr.Zero : o.Pointer;

    static void Double(CharacterData who, GameObject body, SkinData skin, MeshRenderer hatOf, (IntPtr, IntPtr, IntPtr) key)
    {
        if (person != null && key == made) return;
        made = key;
        if (person != null) { UnityEngine.Object.Destroy(person); clones.Clear(); }
        fit = Fit.For(who.eCharacter);
        name = who.GetName();
        person = Copies.Plain(body, Layer, true);
        person.name = "Apex double";
        if (skin != null && skin.materials != null && skin.materials.Length > 0) { var look = person.GetComponentInChildren<SkinnedMeshRenderer>(true); if (look != null) look.sharedMaterials = skin.materials; }
        var hatIn = hatOf == null ? null : Fit.Find(person.transform, hatOf.name);
        hat = hatIn == null ? null : hatIn.GetComponent<Renderer>();
        animator = person.GetComponentInChildren<Animator>();
        if (animator != null) { animator.updateMode = AnimatorUpdateMode.UnscaledTime; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.applyRootMotion = false; animator.fireEvents = false; animator.speed = 1f; }
        person.SetActive(Showing && puppet == null);
        moving = lifted = false; SetPose(false, false, true);
    }

    static void SetPose(bool running, bool flying, bool force = false)
    {
        if (animator == null || !force && running == moving && flying == lifted) return;
        moving = running; lifted = flying;
        animator.SetBool("moving", running && !flying); animator.SetBool("idle", !running && !flying); animator.SetBool("grounded", !flying); animator.SetBool("jumping", flying);
    }

    // ---------- What it shows ----------

    /// <summary>key says what it is, so nothing starts over while the mouse stays on the same thing.</summary>
    public static void Point(string key, Look look, string show, int light, Character as_)
    {
        color = light; who = as_;
        if (key == subject) return;
        subject = key; t = 0f; hop = -1f; gone = 0f; spinSpeed = 0f; dragged = false;
        demo = look; act = "";
        if (look != null || string.IsNullOrEmpty(show)) return;
        int at = show.IndexOf(':');
        act = at < 0 ? show : show.Substring(0, at);
        demo = at < 0 ? null : Looks.All.Find(l => l.Name == show.Substring(at + 1));
    }

    /// <summary>Turns the person with the mouse.</summary>
    public static void Turn(float pixels) { spin -= pixels * 0.45f; spinSpeed = -pixels * 0.45f / MathF.Max(0.004f, Time.unscaledDeltaTime); dragged = true; }

    static Look Which(string group) => demo != null && demo.Group == group && act is "" or "wear" ? demo : Looks.On(group);

    // ---------- Every frame ----------

    public static void Open(RenderTexture into)
    {
        Prepare();
        Showing = true;
        camera.targetTexture = into; camera.enabled = true; sun.enabled = true;
        if (person != null) person.SetActive(puppet == null);
        moving = !moving; SetPose(!moving, lifted, true);
        me.Rig.Reset(); time = 0f; yaw = Facing; spin = 0f;
    }

    /// <summary>One picture of the stage that nobody sees.</summary>
    public static void Rehearse(RenderTexture into)
    {
        sun.enabled = true; if (person != null) person.SetActive(puppet == null);
        Tick(0.016f);
        camera.targetTexture = into; camera.Render(); camera.targetTexture = null;
        sun.enabled = false; if (person != null) person.SetActive(false);
    }

    public static void Close()
    {
        Showing = false;
        camera.enabled = false; sun.enabled = false; camera.targetTexture = null;
        me.Clear(); Fx.Clear(); clones.Clear(); fx.Hide();
        if (person != null) person.SetActive(false);
        puppet?.Kill(); puppet = null; victim?.Show(false); subject = "";
    }

    public static void Tick(float dt)
    {
        t += dt; time += dt;
        wide = 1080f * Screen.width / Screen.height;
        middle = Menu.StageMiddle * 1080f / Ui.H;
        Glow = Tone.Lerp(Glow, Tone.Hex(color), 1f - MathF.Exp(-7f * dt));

        // Whose body it is
        var body = who ?? (Models.Me >= 0 && Models.Me < Models.All.Count ? Models.All[Models.Me] : null);
        if (puppet != null && puppet.Who != body) { puppet.Kill(); puppet = null; clones.Clear(); if (body == null && person != null) person.SetActive(true); }
        if (puppet == null && body != null && Art.EnsureToon()) { puppet = new Puppet(body, Layer); if (person != null) person.SetActive(false); clones.Clear(); Pop(new V3(x, 0.9f, 0)); }

        Acting(dt);
        Place(dt);
        Lights();
        var slide = run > 0.05f ? new V3(MathF.Sin(yaw * 0.0174533f), 0, MathF.Cos(yaw * 0.0174533f)) * (-run) : default;
        Fx.Eye = Eye.Of(camera.transform); Fx.K = 1f;
        // The shadow under the feet gets smaller and lighter in the air
        float off = Num.Clamp((up + jump) / 0.9f);
        Fx.Shade(new V3(x, -0.02f, 0f), (1.05f - 0.35f * off) * size, 0.62f * (1f - 0.55f * off));
        if (victim != null && victim.Alive && victim.Go.activeSelf) Fx.Shade(new V3(Foe, -0.02f, 0f), 0.8f, 0.5f);
        me.Watch = Facing * 0.0174533f;
        me.Step(dt, slide, Which);
        if (hat != null) { bool free = !me.Has("Crowns"); if (hat.enabled != free) hat.enabled = free; }       // else the game's own hat sticks through the crown
        Graves.Step(dt);
        clones.Step(dt, slide);
        Snow(dt);
        Fx.Step(dt); Fx.Draw(); fx.Show();
        Backdrop();
    }

    /// <summary>A little burst when the person changes.</summary>
    static void Pop(V3 at)
    {
        for (int i = 0; i < 26; i++) { ref var b = ref Fx.Add(i % 3 == 0 ? Spr.Star : Spr.Spark, at, R(0.5f, 0.9f), R(0.08f, 0.3f), Tone.Lerp(Glow, Tone.White, 0.4f) * 2f); b.v = Num.Ball() * R(1.2f, 3f); b.drag = 2.5f; b.spin = R(-4f, 4f); }
        for (int i = 0; i < 9; i++) { ref var b = ref Fx.Add(Spr.Puff, at + Num.Ball() * 0.3f, R(0.5f, 0.8f), R(0.4f, 0.7f), Tone.White, 0.5f, 0.8f); b.v = Num.Ball() * 0.9f; b.grow = 1.8f; b.turn = R(0, 6); }
    }

    /// <summary>Sparks when something is switched on.</summary>
    public static void Cheer(bool on)
    {
        if (!on) return;
        ref var g = ref Fx.Add(Spr.Glow, new V3(x, 0.9f, -0.1f), 0.5f, 2.2f, Glow, 0.9f); g.grow = 1.6f; g.rise = 0.05f; g.fall = 0.9f;
        ref var w = ref Fx.Add(Spr.Wave, new V3(x, 0.05f, 0), 0.6f, 0.5f, Glow * 1.6f, 0.9f); w.how = How.Floor; w.grow = 5f; w.rise = 0.02f; w.fall = 0.8f;
    }

    static bool Beat(float every) { float before = t - Time.unscaledDeltaTime; return MathF.Floor(t / every) != MathF.Floor(before / every) || t < Time.unscaledDeltaTime * 1.5f && every > 0.3f; }

    static void Acting(float dt)
    {
        string group = demo != null && act == "" ? demo.Group : act;
        float wantX = 0f, wantRun = 0f, wantYaw = Facing, wantUp = 0f, wantSize = 1f, wantZoom = 1f; bool foe = false, fly = false;
        switch (group)
        {
            case "Wings": wantYaw = 27f; break;
            case "Trails": case "run": wantRun = 5.2f; wantYaw = 229f; break;
            case "fast":
                wantRun = 13f; wantYaw = 229f;
                for (int i = 0; i < 2; i++) { ref var b = ref Fx.Add(Spr.Streak, new V3(R(-1.4f, 1.4f), R(0.1f, 2f), R(-1f, 1.2f)), 0.25f, 0.03f, Glow * 1.6f, 0.7f); b.how = How.Fly; b.wide = 30f; b.v = new V3(9f, 0, 8f); }
                break;
            case "hops": wantRun = 7f; wantYaw = 229f; if (hop < 0f && Beat(0.62f)) { hop = 0f; } break;
            case "Jumps": case "jump": if (hop < 0f && Beat(1.8f)) { hop = 0f; Jump(false); } break;
            case "float": fly = true; wantUp = 0.42f + 0.08f * MathF.Sin(t * 2.4f); break;
            case "spin": spin += 720f * dt; break;
            case "size": wantSize = 0.72f + 0.42f * MathF.Sin(t * 2.2f); break;
            case "zoom": wantZoom = 1f + 0.16f * MathF.Sin(t * 1.4f); break;
            case "Hits": case "hit":
                foe = true; wantX = -0.5f; wantYaw = 118f; wantSize = Small;
                if (Beat(0.95f)) { hurt = 1f; demo?.Burst?.Invoke(Fx, new V3(0.24f, 0.62f, -0.25f), 1f, new V3(1, 0, 0)); }
                break;
            case "Kills": case "kill":
                foe = true; wantX = -0.5f; wantYaw = 118f; wantSize = Small;
                if (gone <= 0f && Beat(2.1f)) { gone = 1.25f; demo?.Burst?.Invoke(Fx, new V3(Foe, 0f, 0f), 1f, new V3(1, 0, 0)); }
                break;
            case "self": if (Beat(1.7f)) demo?.Burst?.Invoke(Fx, new V3(x, 0f, 0f), 1.8f, new V3(0, 0, -1)); break;
            case "foe": foe = true; wantX = -0.5f; wantYaw = 118f; wantSize = Small; break;
        }
        x = Num.Toward(x, wantX, 9f, dt); run = Num.Toward(run, wantRun, 10f, dt); if (wantRun == 0f && run < 0.3f) run = 0f;
        up = Num.Toward(up, wantUp, 6f, dt); size = Num.Toward(size, wantSize, 10f, dt); zoom = Num.Toward(zoom, wantZoom, 6f, dt);
        yaw += MathF.IEEERemainder(wantYaw - yaw, 360f) * (1f - MathF.Exp(-8f * dt));
        if (!dragged) spin = group == "spin" ? spin % 360f : Num.Toward(MathF.IEEERemainder(spin, 360f), 0f, 5f, dt);
        else if (!Input.GetMouseButton(0)) { spin += spinSpeed * dt; spinSpeed *= MathF.Exp(-3f * dt); }

        // One jump takes three quarters of a second
        float air = 0f;
        if (hop >= 0f)
        {
            float length = group == "hops" ? 0.5f : 0.78f, high = group == "hops" ? 0.42f : 0.62f;
            hop += dt; float k = hop / length;
            if (k >= 1f) { hop = -1f; if (group != "hops") Jump(true); } else { air = 4f * k * (1f - k) * high; fly = true; }
        }
        jump = air; flying = fly || up > 0.1f;

        // The snowman that has to take it
        hurt = MathF.Max(0f, hurt - dt * 3.2f);
        bool back = gone > 0f; gone = MathF.Max(0f, gone - dt); if (back && gone <= 0f) born = 0f;
        born += dt;
        if (foe && victim == null && Art.EnsureToon()) { victim = new Prop("snowman", Layer); born = 0f; }
        if (victim == null) return;
        bool see = foe && gone <= 0f; if (see && !victim.Go.activeSelf) born = 0f; victim.Show(see);
        if (!see) return;
        float pop = 0.66f * Num.Back(born / 0.35f), lean = MathF.Sin(hurt * MathF.PI) * 16f;
        victim.Put(new V3(Foe + 0.06f * MathF.Sin(hurt * 3.14f), 0f, 0f), Quaternion.Euler(0f, 214f, 0f) * Quaternion.Euler(-lean * 0.6f, 0f, lean), pop);
        victim.Turn("head", 0f, 12f * MathF.Sin(time * 1.3f), 5f * MathF.Sin(time * 2f) + hurt * 14f);
    }
    static float jump, born; static bool flying;

    static void Jump(bool land) => (demo != null && demo.Group == "Jumps" ? demo : Looks.On("Jumps"))?.Hop?.Invoke(me.Rig, Fx, land);

    static void Place(float dt)
    {
        float turn = yaw + spin; V3 feet = new(x, up + jump, 0f);
        if (puppet != null) { puppet.Step(feet, turn, 1.72f / puppet.Who.Height * size, run / 6f, !flying, dt); me.Stand(puppet, feet); }
        else if (person != null && fit != null)
        {
            float s = 1.8f / fit.Tall * size, scale = fit.Scale * s;
            SetPose(run > 0.8f, flying);
            if (animator != null) animator.speed = run > 9f ? 1.7f : 1f;
            person.transform.SetPositionAndRotation(new V3(feet.x, feet.y - fit.Low * s, feet.z), Quaternion.Euler(0f, turn, 0f));
            person.transform.localScale = new V3(scale, scale, scale);
            me.Stand(person.transform, fit, feet);
        }
        me.Rig.Ground = !flying;

        // The camera stands so that the platform is under the middle of the free part of the screen
        float breathe = MathF.Sin(time * 0.35f) * 0.012f, z = -5.4f * zoom;
        camera.transform.SetPositionAndRotation(new V3(-(middle - wide / 2f) / 540f * Tan * 5.415f * zoom, 1.15f + breathe, z), Quaternion.Euler(4f, 0f, 0f));
        var chest = camera.WorldToViewportPoint(new V3(x, 0.95f, 0));
        ChestX = chest.x * Ui.W; ChestY = (1f - chest.y) * Ui.H;
    }

    static Sky Sky => (demo != null && demo.Sky != null ? demo : Looks.On("Skies"))?.Sky ?? Skies.Night;
    static Tone top, high, low, edge, tint, sunTone = Tone.White;
    static bool colored;

    static void Lights()
    {
        var s = Sky; float k = colored ? 1f - MathF.Exp(-5f * Time.unscaledDeltaTime) : 1f; colored = true;
        void To(ref Tone now, Tone want) => now = Tone.Lerp(now, want, k);
        To(ref top, Tone.Hex(s.Top)); To(ref high, Tone.Hex(s.High)); To(ref low, Tone.Hex(s.Low)); To(ref edge, Tone.Hex(s.Edge)); To(ref tint, Tone.Hex(s.Land));
        bool party = act == "disco"; if (party) Glow = Tone.Hue(time * 0.7f, 0.85f);
        To(ref sunTone, Tone.Lerp(Tone.White, Tone.Lerp(tint, Glow, 0.5f), party ? 0.85f : 0.30f));
        sun.color = sunTone.ToColor();
        Shade = (Tone.Lerp(Tone.Hex(0xB4C2D4), Tone.Lerp(tint, Glow, 0.6f), 0.28f) * 0.55f).ToColor();
    }

    static void Snow(float dt)
    {
        var s = Sky; if (s.Weather == Weather.None) return;
        for (int i = falling.Every(0, (s.Weather == Weather.Rain ? 190f : s.Weather == Weather.Snow ? 46f : 26f) * MathF.Max(0.5f, s.Much), dt); i > 0; i--)
        {
            var at = new V3(R(-2.6f, 2.2f), R(1.4f, 3.1f), R(-1.6f, 2.6f));
            switch (s.Weather)
            {
                case Weather.Snow: { ref var b = ref Fx.Add(Num.Roll() < 0.7f ? Spr.Core : Spr.Flake, at, R(3f, 4.6f), R(0.02f, 0.055f), Tone.White, 0.85f, 0.4f); b.v = new V3(R(0f, 0.25f), -R(0.45f, 0.95f), 0); b.sway = 0.05f; b.spin = 1f; b.fall = 0.2f; break; }
                case Weather.Rain: { ref var b = ref Fx.Add(Spr.Streak, at, 0.32f, 0.012f, new Tone(0.55f, 0.7f, 0.85f), 0.6f, 0.1f); b.how = How.Fly; b.wide = 28f; b.v = new V3(-0.8f, -11f, 0); b.rise = 0.05f; b.fall = 0.1f; break; }
                case Weather.Sparkle: { ref var b = ref Fx.Add(Num.Roll() < 0.4f ? Spr.Star : Spr.Spark, at, R(1.4f, 2.4f), R(0.06f, 0.16f), Tone.Hue(R(0.75f, 1.1f), 0.45f, 1.5f), 0.9f); b.v = new V3(0.1f, -0.25f, 0); b.spin = 1f; b.rise = 0.3f; break; }
                default: { ref var b = ref Fx.Add(Spr.Ember, at - new V3(0, 1.6f, 0), R(1.8f, 3f), R(0.02f, 0.045f), Tone.Hex(0xFF5A2A, 3f)); b.v = new V3(0.1f, R(0.3f, 0.7f), 0); b.sway = 0.08f; b.rise = 0.2f; break; }
            }
        }
    }
    static readonly Memo falling = new();

    // ---------- The painting behind ----------

    static V3 Far(float px, float py) => new((px - wide / 2f) / 540f * Tan * Z, (540f - py) / 540f * Tan * Z, Z);
    static void Put(Sheet s, float x0, float y0, float x1, float y1, Uv uv, Tone a, Tone b, float fadeA, float fadeB, float cover) => s.Quad(Far(x0, y0), Far(x1, y0), Far(x1, y1), Far(x0, y1), uv, a, b, fadeA, fadeB, cover);
    static void Dot(Sheet s, Spr spr, float px, float py, float wide1, float high1, Tone tone, float fade, float cover) => Put(s, px - wide1 / 2, py - high1 / 2, px + wide1 / 2, py + high1 / 2, FxSprites.At(spr), tone, tone, fade, fade, cover);

    static void Backdrop()
    {
        var s = Sky; float mx = (Input.mousePosition.x / Screen.width - 0.5f) * -14f, my = (Input.mousePosition.y / Screen.height - 0.5f) * 8f;
        Span<float> ys = stackalloc float[] { -4f, 367f, 605f, 800f, 1084f }; Span<Tone> cs = stackalloc Tone[] { top, high, low, edge, edge };
        for (int i = 0; i < 4; i++) Put(sky, -4f, ys[i], wide + 4f, ys[i + 1], FxSprites.White, cs[i], cs[i + 1], 1f, 1f, 1f);
        for (int i = 0; i < 90 && i < s.Stars * 60f; i++)
        {
            float a = i * 0.618034f % 1f, b = i * 0.754877f % 1f, big = i % 11 == 0 ? 9f : 3.2f; float blink = 0.55f + 0.45f * MathF.Sin(time * (0.8f + i % 5 * 0.3f) + i);
            Dot(sky, i % 11 == 0 ? Spr.Spark : Spr.Core, a * wide + mx * 0.3f, b * b * 560f, big * 2f, big * 2f, Tone.White, blink * (1f - b * b), 0f);
        }
        if (s.OrbSize > 0f)
        {
            float px = middle + 200f + mx * 0.4f, py = s.Moon ? 205f : 470f, big = s.OrbSize * 1.5f; var orb = Tone.Hex(s.Orb);
            Dot(sky, Spr.Glow, px, py, big * 4f, big * 4f, orb, 0.5f * s.OrbGlow, 0f);
            Dot(sky, s.Moon ? Spr.Moon : Spr.Core, px, py, big * (s.Moon ? 1f : 1.5f), big * (s.Moon ? 1f : 1.5f), orb * (s.Moon ? 1.2f : 2.4f), 1f, s.Moon ? 1f : 0.4f);
        }
        if (s.Clouds > 0f) for (int i = 0; i < 9; i++)
        {
            float px = ((i * 0.618034f + time * 0.0016f) % 1.2f - 0.1f) * wide + mx * 0.6f, big = 260f + 60f * (i % 4);
            Dot(sky, i % 2 == 0 ? Spr.Puff : Spr.Puff2, px, 120f + i * 67f % 430f, big * 2.4f, big, Tone.Hex(s.Cloud), s.Clouds * 0.34f, s.Stars > 1.5f ? 0f : 0.8f);
        }
        sky.Show();

        for (int c = 0; c < 2 && s.Curtains > 0f; c++)
            for (int i = 0; i < 40; i++)
            {
                (float x, float y0, float y1, float u, float f) At(float k)
                {
                    float w = 26f * MathF.Sin(k * 8f + time * 0.35f + c * 2f) + 12f * MathF.Sin(k * 19f - time * 0.5f), y = 300f + c * 46f + w - 90f * k;
                    return (middle - 760f + k * 1330f + c * 60f + mx * 0.5f, y - 330f - 40f * MathF.Sin(k * 6f + c), y + 30f, k * 1.9f + time * 0.012f * (c == 0 ? 1f : -1f), Num.Step(0f, 0.25f, k) * Num.Step(1f, 0.75f, k));
                }
                var p = At(i / 40f); var q = At((i + 1) / 40f); float f = s.Curtains * 0.8f * (p.f + q.f) / 2f;
                curtain.Quad(Far(p.x, p.y0), Far(q.x, q.y0), Far(q.x, q.y1), Far(p.x, p.y1), new Uv(p.u, 0f, q.u, 1f), Tone.Hex(c == 0 ? s.Curtain1 : s.Curtain2, 1.2f), Tone.Hex(c == 0 ? s.Curtain2 : s.Curtain1, 1.5f), f, f, 0f);
            }
        curtain.Show();

        // The pictures are 2048 x 1152 with the platform 505 to the right of their middle. Wider screens see their mirror image go on.
        float left = middle - 505f - 1024f, topY = 540f - 576f;
        Uv Wide(float shift) => new((-4f - left - shift) / 2048f, 0f, (wide + 4f - left - shift) / 2048f, 1f);
        var light = tint * 0.85f;
        Put(land, -4f, topY + my, wide + 4f, topY + 1152f + my, Wide(mx), light, light, 1f, 1f, 1f); land.Show();
        Put(landLight, -4f, topY + my, wide + 4f, topY + 1152f + my, Wide(mx), Glow, Glow, 0.35f, 0.35f, 0f); landLight.Show();
        Put(ledge, -4f, topY + Art.LedgeTop, wide + 4f, topY + 1152f, Wide(0f), light, light, 1f, 1f, 1f); ledge.Show();
        Put(ledgeLight, -4f, topY + Art.LedgeTop, wide + 4f, topY + 1152f, Wide(0f), Glow, Glow, 0.62f, 0.62f, 0f); ledgeLight.Show();
    }
}
