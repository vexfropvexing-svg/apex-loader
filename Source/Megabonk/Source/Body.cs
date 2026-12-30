using System;
using System.Collections.Generic;
using Assets.Scripts.Utility;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ApexMods;

/// <summary>The outside of a body as plain numbers.</summary>
sealed class Shape
{
    public readonly List<V3> Points = new();
    public readonly List<int> Corners = new();

    public struct Box { public float X0, X1, Z0, Z1; public bool Any; public float X => (X0 + X1) / 2f; public float Z => (Z0 + Z1) / 2f; public float R => MathF.Max(X1 - X0, Z1 - Z0) / 2f; }

    /// <summary>Cuts through the body at one height and tells how wide it is there, not further than far from the middle.</summary>
    public Box Cut(float y, float cx, float cz, float farX, float farZ)
    {
        var b = new Box { X0 = 1e9f, X1 = -1e9f, Z0 = 1e9f, Z1 = -1e9f };
        Span<V3> hit = stackalloc V3[3];
        for (int i = 0; i + 2 < Corners.Count; i += 3)
        {
            int n = 0;
            for (int e = 0; e < 3; e++)
            {
                V3 p = Points[Corners[i + e]], q = Points[Corners[i + (e + 1) % 3]];
                if (p.y <= y == q.y <= y) continue;
                hit[n++] = V3.Lerp(p, q, (y - p.y) / (q.y - p.y));
            }
            if (n < 2) continue;
            for (int s = 0; s <= 4; s++)
            {
                var p = V3.Lerp(hit[0], hit[1], s / 4f);
                if (MathF.Abs(p.x - cx) > farX || MathF.Abs(p.z - cz) > farZ) continue;
                b.X0 = MathF.Min(b.X0, p.x); b.X1 = MathF.Max(b.X1, p.x); b.Z0 = MathF.Min(b.Z0, p.z); b.Z1 = MathF.Max(b.Z1, p.z); b.Any = true;
            }
        }
        return b;
    }

    /// <summary>The highest place close to an upright line.</summary>
    public float Top(float cx, float cz, float far)
    {
        float top = -1e9f; far *= far;
        for (int i = 0; i + 2 < Corners.Count; i += 3)
            for (int e = 0; e < 3; e++)
            {
                V3 p = Points[Corners[i + e]], q = Points[Corners[i + (e + 1) % 3]];
                for (int s = 0; s < 6; s++) { var a = V3.Lerp(p, q, s / 6f); if (a.y > top && (a.x - cx) * (a.x - cx) + (a.z - cz) * (a.z - cz) <= far) top = a.y; }
            }
        return top;
    }
}

/// <summary>Where the head and the back of a body are and how big it is, so what you wear sits right on everybody.</summary>
sealed class Fit
{
    public V3 Top, Back;                         // measured standing straight, from the feet
    public float Head = 1f, K, Low, Tall;        // size of the crown, units in a meter, lowest point, height
    // The same places as seen from the bones that carry them
    public V3 TopIn, BackIn;
    public Quaternion TopTurn = Quaternion.identity, BackTurn = Quaternion.identity;
    public float Scale = 1f;                     // how big the body was when it was measured

    public static Fit Measure(Shape s, V3 head, float shoulders)
    {
        float low = 1e9f, high = -1e9f;
        foreach (int c in s.Corners) { float y = s.Points[c].y; low = MathF.Min(low, y); high = MathF.Max(high, y); }
        foreach (var p in s.Points) low = MathF.Min(low, p.y);
        var f = new Fit { Low = low, Tall = high - low, K = MathF.Max(0.01f, (high - low) / 1.8f) };
        float k = f.K;

        // The middle of the head, halfway up. A snout or a beak should not pull the crown forward.
        // Something held up next to the head does not count, so the cut gets smaller until both sides are the same.
        float crest = s.Top(head.x, head.z, 0.2f * k); if (crest < head.y + 0.05f * k) crest = high;
        var mid = s.Cut(Num.Lerp(head.y, crest, 0.5f), head.x, head.z, 0.7f * k, 0.7f * k);
        for (float far = 0.6f; far > 0.15f && mid.Any && MathF.Abs(mid.X - head.x) > 0.07f * k; far -= 0.05f) mid = s.Cut(Num.Lerp(head.y, crest, 0.5f), head.x, head.z, far * k, far * k);
        float cx = mid.Any ? mid.X : head.x, cz = mid.Any ? Num.Lerp(mid.Z, head.z, 0.4f) : head.z, r = mid.Any ? Math.Clamp(mid.R, 0.08f * k, 0.6f * k) : 0.2f * k;
        if (MathF.Abs(cx) < 0.06f * k) cx = 0f;
        float top = s.Top(cx, cz, r * 0.5f);
        if (top < head.y) top = high;

        // The smallest crown that goes around the head, but never much smaller than the head itself
        float size = 0.5f, least = Math.Clamp(0.66f * r / (0.205f * k), 0.5f, 2.2f); float x = cx, z = cz;
        for (float at = least; at <= 2.6f; at += 0.04f)
        {
            var ring = s.Cut(top - 0.085f * at * k, cx, cz, 1.7f * r, 1.7f * r);
            size = at;
            if (!ring.Any) break;
            x = ring.X; z = ring.Z;
            if (ring.R <= 0.195f * at * k) break;
        }
        if (MathF.Abs(x) < 0.05f * k) x = 0f;
        f.Head = size; f.Top = new V3(x, top, z);

        // The back, between the shoulders
        float back = 1e9f;
        for (int i = 0; i < 4; i++) { var cut = s.Cut(shoulders - 0.05f * i * k, 0f, 0f, 0.12f * k, 1.2f * k); if (cut.Any) back = MathF.Min(back, cut.Z0); }
        f.Back = new V3(0f, shoulders - 0.03f * k, back > 1e8f ? -0.15f * k : back);
        return f;
    }

    // ---------- Characters of the game ----------

    static readonly Dictionary<ECharacter, Fit> known = new();

    public static Fit For(ECharacter who)
    {
        if (known.TryGetValue(who, out var fit)) return fit;
        var data = DataManager.Instance == null ? null : DataManager.Instance.GetCharacterData(who);
        if (data == null || data.prefab == null) return null;
        var go = UnityEngine.Object.Instantiate(data.prefab);
        try { fit = Read(go); }
        catch (Exception e) { Plugin.Log.LogWarning($"Could not measure {who}: {e.Message}"); }
        finally { UnityEngine.Object.Destroy(go); }
        fit ??= new Fit { K = 2.4f, Tall = 4.35f, Top = new V3(0, 4.3f, 0), Back = new V3(0, 2.6f, -0.4f) };
        return known[who] = fit;
    }

    public static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    /// <summary>The bone that carries the head. Half of the characters call it neck.</summary>
    public static Transform HeadOf(Transform root) => Find(root, "Head") ?? Find(root, "Neck");

    static unsafe Fit Read(GameObject go)
    {
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var skin = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Transform head = HeadOf(go.transform), torso = Find(go.transform, "Torso") ?? head, left = Find(go.transform, "Shoulder.L"), right = Find(go.transform, "Shoulder.R");
        if (skin == null || head == null) return null;
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var shape = new Shape();
        var m = skin.transform.localToWorldMatrix;
        float[] a = { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 };
        var points = mesh.vertices; float* p = (float*)Sheet.At(points);
        for (int i = 0; i < points.Length; i++)
        {
            float x = p[i * 3], y = p[i * 3 + 1], z = p[i * 3 + 2];
            shape.Points.Add(new V3(a[0] * x + a[1] * y + a[2] * z + a[3], a[4] * x + a[5] * y + a[6] * z + a[7], a[8] * x + a[9] * y + a[10] * z + a[11]));
        }
        var corners = mesh.triangles; for (int i = 0; i < corners.Length; i++) shape.Corners.Add(corners[i]);
        UnityEngine.Object.Destroy(mesh);

        V3 h = head.position, t = torso.position;
        float shoulders = left != null && right != null ? (left.position.y + right.position.y) / 2f : Num.Lerp(t.y, h.y, 0.75f);
        var fit = Measure(shape, h, shoulders);
        fit.TopIn = head.InverseTransformPoint(fit.Top); fit.TopTurn = Quaternion.Inverse(head.rotation);
        fit.BackIn = torso.InverseTransformPoint(fit.Back); fit.BackTurn = Quaternion.Inverse(torso.rotation);
        fit.Scale = MathF.Max(0.001f, go.transform.lossyScale.y);
        return fit;
    }
}

/// <summary>Cloth that hangs from the shoulders, trails behind when you run and never goes through your back.</summary>
sealed unsafe class Cape
{
    const int U = 9, V = 13, N = U * V;
    readonly GameObject go;
    readonly Mesh mesh;
    readonly Material look;
    readonly V3[] p = new V3[N], v = new V3[N], was = new V3[N], pins = new V3[U];
    readonly Il2CppStructArray<Vector3> pos = new(N * 2), nrm = new(N * 2);
    float time; bool fresh = true;

    public Cape(string picture, int layer)
    {
        go = new GameObject("Apex cape") { layer = layer };
        UnityEngine.Object.DontDestroyOnLoad(go);
        mesh = new Mesh { name = "Apex cape", hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        var uv = new Il2CppStructArray<Vector2>(N * 2); float* t = (float*)Sheet.At(uv);
        for (int i = 0; i < N * 2; i++) { t[i * 2] = i % N % U / (U - 1f); t[i * 2 + 1] = 1f - i % N / U / (V - 1f); }
        var idx = new Il2CppStructArray<int>((U - 1) * (V - 1) * 12); int* q = Sheet.At(idx); int n = 0;
        for (int j = 0; j < V - 1; j++)
            for (int i = 0; i < U - 1; i++)
            {
                int a = j * U + i, b = a + 1, c = a + U, d = c + 1;
                q[n++] = a; q[n++] = b; q[n++] = d; q[n++] = a; q[n++] = d; q[n++] = c;                                     // one side
                q[n++] = a + N; q[n++] = d + N; q[n++] = b + N; q[n++] = a + N; q[n++] = c + N; q[n++] = d + N;             // and the other
            }
        mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetUVs(0, uv); mesh.SetIndices(idx, MeshTopology.Triangles, 0);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        look = Art.ToonFrom(Art.Toon, Art.Tex[picture]);
        go.AddComponent<MeshRenderer>().sharedMaterial = look;
    }

    public void Kill() { if (go != null) UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(look); }

    /// <summary>o is the place between the shoulders, air the way the wind goes.</summary>
    public void Step(Pose o, Rig r, V3 air, float dt)
    {
        float k = r.K, drop = Math.Clamp((o.P.y - r.Feet.y) / k - 0.07f, 0.45f, 1.12f);
        V3 Rest(int i, int j)
        {
            float a = i / (U - 1f), b = j / (V - 1f), w = (0.23f + 0.25f * b) * 2f;
            return o[(a - 0.5f) * w, 0.01f - drop * b, -0.035f - 0.20f * MathF.Pow(b, 1.6f) - 0.03f * b * MathF.Sin(23f * a)];
        }
        if (fresh || (p[0] - Rest(0, 0)).Length > 3f * k) { fresh = false; for (int j = 0; j < V; j++) for (int i = 0; i < U; i++) { p[j * U + i] = Rest(i, j); v[j * U + i] = default; } for (int i = 0; i < U; i++) pins[i] = p[i]; }

        dt = MathF.Min(dt, 0.05f); int steps = Math.Max(1, (int)MathF.Ceiling(dt * 100f)); float h = dt / steps;
        V3 ahead = new V3(0, 0, 1).Turn(r.Yaw), side = new V3(1, 0, 0).Turn(r.Yaw);
        float back = V3.Dot(o.P - r.Feet, ahead), wind = MathF.Min(1f, r.Speed / 9f), high = MathF.Max(0.1f, o.P.y - r.Feet.y);
        if (h > 0f)
            for (int s = 1; s <= steps; s++)
            {
                time += h;
                float slow = 1f - MathF.Exp(-1.9f * h), near = s / (float)steps;
                for (int i = 0; i < N; i++)
                {
                    was[i] = p[i];
                    if (i < U) { p[i] = V3.Lerp(pins[i], Rest(i, 0), near); continue; }
                    int a = i % U, b = i / U;
                    v[i] += (air - v[i]) * slow; v[i].y -= 9.8f * k * h;
                    float wave = MathF.Sin(time * (5f + 4f * wind) + a * 0.9f - b * 0.75f) * (0.5f + 3.2f * wind) * k * h * (b / (float)V);
                    v[i] += side * (wave * 0.6f) + ahead * wave;
                    p[i] += v[i] * h;
                }
                for (int round = 0; round < 4; round++)
                    for (int j = 0; j < V; j++)
                    {
                        float w = (0.23f + 0.25f * j / (V - 1f)) * 2f * k / (U - 1), l = drop * 1.02f * k / (V - 1);
                        for (int i = 0; i < U; i++)
                        {
                            int n = j * U + i;
                            if (i + 1 < U) Pull(n, n + 1, w, 1f);
                            if (j + 1 < V) Pull(n, n + U, l, 1f);
                            if (i + 1 < U && j + 1 < V) { float d = MathF.Sqrt(w * w + l * l); Pull(n, n + U + 1, d, 0.35f); Pull(n + 1, n + U, d, 0.35f); }
                            if (j + 2 < V) Pull(n, n + 2 * U, 2 * l, 0.12f);
                            if (i + 2 < U) Pull(n, n + 2, 2 * w, 0.12f);
                        }
                    }
                for (int i = U; i < N; i++)
                {
                    // Stays behind the back and above the ground
                    var d = p[i] - r.Feet; float z = V3.Dot(d, ahead), most = Num.Lerp(-0.17f * k, back, Num.Clamp(d.y / high)) - 0.02f * k;
                    if (z > most && MathF.Abs(V3.Dot(d, side)) < 0.6f * k) p[i] += ahead * (most - z);
                    if (p[i].y < r.Feet.y + 0.02f * k) p[i].y = r.Feet.y + 0.02f * k;
                    v[i] = (p[i] - was[i]) * (1f / h);
                }
            }
        for (int i = 0; i < U; i++) pins[i] = p[i];

        float* a0 = (float*)Sheet.At(pos), n0 = (float*)Sheet.At(nrm);
        for (int j = 0; j < V; j++)
            for (int i = 0; i < U; i++)
            {
                int n = j * U + i;
                V3 du = p[j * U + Math.Min(U - 1, i + 1)] - p[j * U + Math.Max(0, i - 1)], dv = p[Math.Min(V - 1, j + 1) * U + i] - p[Math.Max(0, j - 1) * U + i];
                var out1 = V3.Cross(du, -dv).Unit;
                Write(a0, n, p[n]); Write(a0, n + N, p[n]); Write(n0, n, out1 * -1f); Write(n0, n + N, out1);
            }
        mesh.SetVertices(pos); mesh.SetNormals(nrm);
        mesh.bounds = new Bounds(p[N / 2], new V3(4 * k, 4 * k, 4 * k));
    }

    static void Write(float* a, int i, V3 w) { a[i * 3] = w.x; a[i * 3 + 1] = w.y; a[i * 3 + 2] = w.z; }

    void Pull(int a, int b, float rest, float strong)
    {
        var d = p[b] - p[a]; float l = d.Length; if (l < 1e-5f) return;
        float ka = a < U ? 0f : 1f, kb = b < U ? 0f : 1f, sum = ka + kb; if (sum == 0f) return;
        d = d * ((l - rest) / l * strong / sum);
        p[a] += d * ka; p[b] -= d * kb;
    }
}

/// <summary>Everything one person wears: crown, wings, pet, aura and trail. There is one for the game and one for the stage in the menu.</summary>
sealed class Wearer
{
    sealed class Worn
    {
        public Look Look; public Prop Prop; public Memo Memo = new(); public Cape Cape; public Puppet Mini;
        public Rig Rig; public V3 At; public float Yaw; public bool Fresh = true;
        public void Kill() { Prop?.Kill(); Cape?.Kill(); Mini?.Kill(); Memo.Kill(); }
    }

    public readonly Rig Rig = new();
    public readonly Field Field;
    readonly int layer;
    readonly Dictionary<string, Worn> worn = new();
    static readonly string[] Stays = { "Crowns", "Wings", "Pets", "Auras", "Trails" };

    // Set by the owner every frame
    public V3 Top, Back;
    public Quaternion TopTurn = Quaternion.identity, BackTurn = Quaternion.identity;
    public float Head = 1f;
    /// <summary>How high the ground is at a place, for pets that walk.</summary>
    public Func<V3, float> Floor;
    /// <summary>Pets look this way when nothing happens. Radians.</summary>
    public float? Watch;
    /// <summary>How far to the side pets keep, 1 in the game, less on the narrow stage.</summary>
    public float Aside = 1f;
    /// <summary>Wings are a bit smaller in the game, where the camera sits right behind them.</summary>
    public float WingSize = 1f;

    public Wearer(Field field, int layer) { Field = field; this.layer = layer; Rig.Layer = layer; }

    // ---------- Whose body it is ----------

    Transform body, head, torso;
    V3 headPivot, bodyPivot;

    /// <summary>A character of the game. Crown and wings follow its bones.</summary>
    public void Stand(Transform root, Fit fit, V3 feet)
    {
        if (body != root) { body = root; head = Fit.HeadOf(root) ?? root; torso = Fit.Find(root, "Torso") ?? head; }
        Rig.K = fit.K * root.lossyScale.y / fit.Scale;
        Rig.Feet = feet; Rig.Yaw = root.eulerAngles.y * 0.0174533f; Rig.Tall = 1.8f;
        Top = head.TransformPoint(fit.TopIn); TopTurn = head.rotation * fit.TopTurn;
        Back = torso.TransformPoint(fit.BackIn); BackTurn = torso.rotation * fit.BackTurn;
        Head = fit.Head;
    }

    /// <summary>One of our own characters.</summary>
    public void Stand(Puppet p, V3 feet)
    {
        var fit = p.Who.Fit;
        if (body != p.T)
        {
            body = p.T; torso = p["body"]; head = null;
            foreach (var part in p.Who.Parts) { if (part.Name == "head") { head = p["head"]; headPivot = part.Pivot; } if (part.Name == "body") bodyPivot = part.Pivot; }
            if (head == null) { head = torso; headPivot = bodyPivot; }
        }
        Rig.K = fit.K * p.T.localScale.x;
        Rig.Feet = feet; Rig.Yaw = p.T.eulerAngles.y * 0.0174533f; Rig.Tall = 1.8f;
        Top = head.TransformPoint(fit.Top - headPivot); TopTurn = head.rotation;
        Back = torso.TransformPoint(fit.Back - bodyPivot); BackTurn = torso.rotation;
        Head = fit.Head;
    }

    public bool Has(string group) => worn.ContainsKey(group);
    public void Clear() { foreach (var w in worn.Values) w.Kill(); worn.Clear(); Rig.Reset(); }

    /// <summary>The place of a crown, wings or pet, for the camera of the stage.</summary>
    public V3? Where(string group) => worn.TryGetValue(group, out var w) && group == "Pets" ? w.At : null;

    public void Step(float dt, V3 slide, Func<string, Look> which)
    {
        foreach (var g in Stays)
        {
            var look = which(g);
            worn.TryGetValue(g, out var w);
            if (w != null && (w.Look != look || w.Prop != null && !w.Prop.Alive)) { w.Kill(); worn.Remove(g); w = null; }
            if (look == null || w != null) continue;
            if (!Art.EnsureToon()) continue;
            w = worn[g] = new Worn { Look = look };
            if (look.Model != null) w.Prop = new Prop(look.Model, layer);
            if (look.Cloth != null) w.Cape = new Cape(look.Cloth, layer);
            if (look.Mini != null) w.Mini = new Puppet(look.Mini, layer);
        }

        Field.Carry = Rig.Moved; Field.Slide = slide;
        Rig.Step(dt, slide);
        foreach (var (g, w) in worn)
        {
            w.Memo.T += dt;
            switch (g)
            {
                case "Crowns": Wear(w, Top, TopTurn, Rig.K * Head, dt); break;
                case "Wings": Wear(w, Back, BackTurn, w.Look.Model != null && w.Look.Model.StartsWith("wings_") ? Rig.K * WingSize : Rig.K, dt); w.Cape?.Step(Pose.Of(Back, BackTurn, Rig.K), Rig, slide, dt); break;
                case "Pets": Follow(w, dt, slide); break;
                default: w.Look.Flow?.Invoke(Rig, Field, dt, w.Memo); break;
            }
        }
    }

    void Wear(Worn w, V3 at, Quaternion turn, float scale, float dt)
    {
        w.Prop?.Put(at, turn, scale);
        w.Look.Motion?.Invoke(w.Prop, Pose.Of(at, turn, scale), Rig, Field, dt, w.Memo);
    }

    void Follow(Worn w, float dt, V3 slide)
    {
        float k = Rig.K; var look = w.Look;
        var want = look.Walks ? Rig.At(0.95f * Aside, 0f, -0.25f) : Rig.At(0.88f * Aside, 1.42f + 0.07f * MathF.Sin(w.Memo.T * 2.1f), -0.12f);
        if (look.Walks) { float floor = Floor?.Invoke(want) ?? Rig.Feet.y; want.y = Rig.Ground ? floor : MathF.Max(floor, Rig.Feet.y); }
        if (w.Fresh || (want - w.At).Length > 14f * k) { w.At = want; w.Yaw = Rig.Yaw; w.Rig = new Rig { Layer = layer }; w.Fresh = false; }
        var before = w.At; float pull = look.Walks ? 6f : 4.5f;
        w.At = new V3(Num.Toward(w.At.x, want.x, pull, dt), Num.Toward(w.At.y, want.y, pull * 1.6f, dt), Num.Toward(w.At.z, want.z, pull, dt));

        // Looks where it goes, or at whoever watches
        var go = dt > 0f ? (w.At - before) * (1f / dt) - slide : default;
        float yaw = go.Flat > 1.2f * k ? MathF.Atan2(go.x, go.z) : Watch ?? Rig.Yaw;
        w.Yaw += MathF.IEEERemainder(yaw - w.Yaw, MathF.PI * 2f) * (1f - MathF.Exp(-7f * dt));

        var r = w.Rig; r.Feet = w.At; r.Yaw = w.Yaw; r.K = k; r.Ground = !look.Walks || Rig.Ground || w.At.y - want.y < 0.1f * k && !(Rig.Feet.y > want.y + 0.1f * k); r.Step(dt, slide);
        float deg = w.Yaw * 57.29578f, size = look.Walks ? 1.15f : 1.25f;
        if (w.Mini != null) { w.Mini.Step(w.At, deg, 0.85f * k / w.Mini.Who.Height, r.Speed / 2.6f, r.Ground, dt); return; }
        var turn = Quaternion.Euler(0f, deg, 0f);
        w.Prop?.Put(w.At, turn, k * size);
        look.Motion?.Invoke(w.Prop, Pose.Of(w.At, turn, k * size), r, Field, dt, w.Memo);
    }

    public void Hop(bool land, Look look) => look?.Hop?.Invoke(Rig, Field, land);
}

/// <summary>See-through copies of a body that stand still and fade. A few are kept and used again, so making one costs nothing.</summary>
sealed class Clones
{
    sealed class Clone { public GameObject Go; public Transform[] Bones; public Material Look; public float Age, Life; public Tone Tone; }
    readonly List<Clone> all = new();
    readonly int layer;
    GameObject source; Transform[] from;
    const int Most = 7;

    public Clones(int layer) => this.layer = layer;

    public void Clear() { foreach (var c in all) { if (c.Go != null) UnityEngine.Object.Destroy(c.Go); if (c.Look != null) UnityEngine.Object.Destroy(c.Look); } all.Clear(); source = null; }

    public void Make(GameObject body, Tone tone, float life)
    {
        if (body == null) return;
        if (source != body) { Clear(); source = body; from = body.GetComponentsInChildren<Transform>(true); }
        Clone use = null;
        foreach (var c in all) if (c.Age >= c.Life) { use = c; break; }
        if (use == null) { if (all.Count >= Most) return; all.Add(use = New(body)); }
        for (int i = 0; i < from.Length && i < use.Bones.Length; i++)
        {
            if (from[i] == null || use.Bones[i] == null) continue;
            if (i == 0) { use.Bones[0].SetPositionAndRotation(from[0].position, from[0].rotation); use.Bones[0].localScale = from[0].lossyScale; continue; }
            use.Bones[i].localPosition = from[i].localPosition; use.Bones[i].localRotation = from[i].localRotation;
        }
        use.Tone = tone; use.Age = 0f; use.Life = life; use.Go.SetActive(true);
    }

    Clone New(GameObject body)
    {
        var go = Copies.Plain(body, layer);
        var look = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3050 };
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var list = new Il2CppReferenceArray<Material>(Math.Max(1, r.sharedMaterials.Length)); for (int i = 0; i < list.Length; i++) list[i] = look;
            r.sharedMaterials = list; r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return new Clone { Go = go, Look = look, Bones = go.GetComponentsInChildren<Transform>(true) };
    }

    public void Step(float dt, V3 slide)
    {
        foreach (var c in all)
        {
            if (c.Age >= c.Life || c.Go == null) continue;
            c.Age += dt;
            if (c.Age >= c.Life) { c.Go.SetActive(false); continue; }
            var tone = c.Tone.ToColor(0.42f * (1f - c.Age / c.Life));
            c.Look.color = tone;
            if (slide.x != 0f || slide.z != 0f) c.Go.transform.position = (V3)c.Go.transform.position + slide * dt;
        }
    }
}

static class Copies
{
    static GameObject box;
    /// <summary>A copy of a body of the game that only looks like it: no scripts, no sounds, nothing that touches the game.</summary>
    public static GameObject Plain(GameObject body, int layer, bool animator = false)
    {
        if (box == null) { box = new GameObject("Apex box"); UnityEngine.Object.DontDestroyOnLoad(box); box.SetActive(false); }
        // Inside a switched off box the scripts of the copy never wake up
        var go = UnityEngine.Object.Instantiate(body, box.transform);
        foreach (var c in go.GetComponentsInChildren<Component>(true))
        {
            if (c == null || c.TryCast<Transform>() != null || c.TryCast<Renderer>() != null && c.TryCast<ParticleSystemRenderer>() == null && c.TryCast<TrailRenderer>() == null || c.TryCast<MeshFilter>() != null) continue;
            if (animator && c.TryCast<Animator>() != null) continue;
            if (c.TryCast<ParticleSystem>() != null) { c.gameObject.SetActive(false); continue; }
            UnityEngine.Object.DestroyImmediate(c);
        }
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        go.transform.SetParent(null, false);
        UnityEngine.Object.DontDestroyOnLoad(go);
        return go;
    }
}
