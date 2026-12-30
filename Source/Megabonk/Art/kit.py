# Modelling, picture and export helpers shared by the Apex Mods art scripts (run inside Blender).
import bpy, bmesh, math, os, random, struct
import numpy as np
from mathutils import Vector, Matrix, Euler

def rgb(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

def spec(c):
    """'FFC93C' plain, 'FFC93C^' metal, 'FFC93C*3' glowing with strength 3, 'FFC93C~.4' see-through, '~.4*2' both."""
    glow, alpha, metal = 0.0, 1.0, "^" in c
    rest = c[6:].replace("^", "")
    if "*" in rest: rest, g = rest.split("*"); glow = float(g)
    if "~" in rest: alpha = float(rest.replace("~", ""))
    return rgb(c), glow, alpha, metal

def mix(a, b, t): return "".join(f"{int(round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t)):02X}" for i in (0, 2, 4))
def hue(h, s=1.0, v=1.0):
    import colorsys
    return "".join(f"{int(c * 255):02X}" for c in colorsys.hsv_to_rgb(h % 1, s, v))

# Models face +Y with z up, sizes are for a person 1.8 m tall. Every piece belongs to one moving part.
# Parts whose name starts with _ are only drawn in the picture.
class Model:
    def __init__(self, name, title):
        self.name, self.title, self.parts, self.colors, self.view = name, title, {}, [], None
    def part(self, name, pivot=(0, 0, 0), parent=""):
        if name not in self.parts: self.parts[name] = dict(pivot=Vector(pivot), objs=[], parent=parent)
        self.cur = name; return self
    def color(self, h):
        if h not in self.colors: self.colors.append(h)
        return self.colors.index(h)
    def add(self, bm, color, smooth=True, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
        m = Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
        bm.transform(m)
        if m.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        for f in bm.faces: f.smooth = smooth
        me = bpy.data.meshes.new(self.name); bm.to_mesh(me); bm.free()
        self.parts[self.cur]["objs"].append((me, self.color(color)))
    def ball(self, c, loc, r, rot=(0, 0, 0), seg=16, rings=10):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
        self.add(bm, c, True, loc, rot, r if isinstance(r, tuple) else (r, r, r))
    def box(self, c, loc, size, rot=(0, 0, 0), bevel=0.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', profile=0.5)
        self.add(bm, c, False, loc, rot)
    def tube(self, c, pts, radii, seg=10, squash=1.0, cap=True, closed=False):
        """A smooth round tube through points, one radius per point."""
        bm = bmesh.new(); rings = []; pts = [Vector(p) for p in pts]; n = len(pts)
        if not isinstance(radii, (list, tuple)): radii = [radii] * n
        side = None
        for i, p in enumerate(pts):
            d = (pts[(i + 1) % n] - pts[i - 1]).normalized() if closed else (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None: side = d.orthogonal().normalized()
            side = (side - d * side.dot(d)).normalized(); up = d.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(a) + up * math.sin(a) * squash) * max(radii[i], 1e-4)) for a in [2 * math.pi * k / seg for k in range(seg)]])
        pairs = list(zip(rings, rings[1:]))
        for a, b in pairs:
            for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
        if closed:      # join the last ring to the first with the smallest twist
            a, b = rings[-1], rings[0]; off = min(range(seg), key=lambda o: sum((a[k].co - b[(k + o) % seg].co).length for k in range(seg)))
            for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1 + off) % seg], b[(k + off) % seg]))
        elif cap: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, c)
    def ring(self, c, R, r, loc=(0, 0, 0), rot=(0, 0, 0), seg=40, arc=(0, 360), side=10, squash=1.0):
        full = arc[1] - arc[0] >= 360; n = seg if full else max(4, int(seg * (arc[1] - arc[0]) / 360)) + 1
        m = Euler([math.radians(a) for a in rot]).to_matrix()
        pts = [Vector(loc) + m @ Vector((R * math.cos(a), R * math.sin(a), 0)) for a in [math.radians(arc[0] + (arc[1] - arc[0]) * k / (n if full else n - 1)) for k in range(n)]]
        self.tube(c, pts, r, side, squash, closed=full)
    def lathe(self, c, profile, loc=(0, 0, 0), rot=(0, 0, 0), seg=24, scale=(1, 1, 1), smooth=True, wave=0.0, waves=0, paint=None, turn=0.0):
        """Spins a (radius, height) outline around z. paint(angle 0..1, step) picks the colour of each strip."""
        rmax = max(r for r, _ in profile)
        def point(r, z, k):
            a = 2 * math.pi * k / seg + turn * z
            return (max(r, 1e-4) * math.cos(a), max(r, 1e-4) * math.sin(a), z + (wave * math.sin(a * waves) * (r / rmax) ** 2 if waves else 0))
        groups = {}
        for i in range(len(profile) - 1):
            for k in range(seg): groups.setdefault(paint(k / seg, i) if paint else c, []).append((i, k))
        for col, cells in groups.items():
            bm = bmesh.new(); made = {}
            def v(i, k):
                key = (i, k % seg)
                if key not in made: made[key] = bm.verts.new(point(*profile[i], k % seg))
                return made[key]
            for i, k in cells: bm.faces.new((v(i, k), v(i, k + 1), v(i + 1, k + 1), v(i + 1, k)))
            if not paint:
                bm.faces.new([v(0, k) for k in range(seg)][::-1]); bm.faces.new([v(len(profile) - 1, k) for k in range(seg)])
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-4)
            if not paint: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            self.add(bm, col, smooth, loc, rot, scale)
    def plate(self, c, outline, thick, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False):
        """A flat outline in x/z with thickness along y."""
        bm = bmesh.new()
        a = [bm.verts.new((x, -thick / 2, z)) for x, z in outline]; b = [bm.verts.new((x, thick / 2, z)) for x, z in outline]; n = len(outline)
        bm.faces.new(a); bm.faces.new(b[::-1])
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        self.add(bm, c, smooth, loc, rot)
    def shard(self, c, base, tip, radius, tipc=None, sides=6, shoulder=.70, seed=0, flat=1.0):
        """A crystal from base to tip."""
        pick = random.Random(seed); base, tip = Vector(base), Vector(tip); d = tip - base; L = d.length; q = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        rings = [(0, .80), (.12, 1.0), (shoulder, .82)]
        def circle(bm, t, w): return [bm.verts.new((math.cos(a) * radius * w * j, math.sin(a) * radius * w * j * flat, L * (t + (z if t > .5 else 0)))) for a, j, z in cs]
        cs = [(2 * math.pi * k / sides + pick.uniform(-.12, .12), pick.uniform(.88, 1.1), pick.uniform(-.05, .05)) for k in range(sides)]
        bm = bmesh.new(); rr = [circle(bm, t, w) for t, w in rings]
        for a, b in zip(rr, rr[1:]):
            for k in range(sides): bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        bm.faces.new(rr[0][::-1]); bm.transform(Matrix.Translation(base) @ q); self.add(bm, c, False)
        bm = bmesh.new(); top = circle(bm, *rings[-1]); p = bm.verts.new((radius * pick.uniform(-.15, .15), radius * pick.uniform(-.15, .15) * flat, L))
        for k in range(sides): bm.faces.new((top[k], top[(k + 1) % sides], p))
        bm.transform(Matrix.Translation(base) @ q); self.add(bm, tipc or c, False)
    def feather(self, c, base, angle, length, width, y=0.0, bend=0.0, thick=.010, tipc=None, tip=.80):
        """A feather in the x/z plane. angle 0 points along +x, 90 up; bend curves it downwards."""
        N = 8; spots = []
        x, z, a = base[0], base[1], math.radians(angle)
        for i in range(N + 1):
            t = i / N; w = width * .5 * (min(1, .35 + t * 3.2) if t < .3 else 1.0) * (1.0 if t < .62 else math.sqrt(max(0, 1 - ((t - .62) / .38) ** 2)))
            spots.append((x, z, a, max(w, .0006))); a -= math.radians(bend) / N; x += math.cos(a) * length / N; z += math.sin(a) * length / N
        def piece(col, i0, i1):
            bm = bmesh.new(); f, b = [], []
            for i in range(i0, i1 + 1):
                x, z, a, w = spots[i]; nx, nz = -math.sin(a), math.cos(a)
                f.append([bm.verts.new((x + nx * w * s, y - (thick if s == 0 else thick * .3), z + nz * w * s)) for s in (-1, 0, 1)])
                b.append([bm.verts.new((x + nx * w * s, y + (thick if s == 0 else thick * .3), z + nz * w * s)) for s in (-1, 0, 1)])
            for r, flip in ((f, False), (b, True)):
                for p, q in zip(r, r[1:]):
                    for k in range(2):
                        v = (p[k], q[k], q[k + 1], p[k + 1]); bm.faces.new(v[::-1] if flip else v)
            for p, q, s, t in zip(f, f[1:], b, b[1:]):
                bm.faces.new((p[0], s[0], t[0], q[0])); bm.faces.new((p[2], q[2], t[2], s[2]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            self.add(bm, col, False)
        cut = max(1, min(N - 1, int(round(N * tip))))
        if tipc: piece(c, 0, cut); piece(tipc, cut, N)
        else: piece(c, 0, N)
    def eye(self, loc, r, iris=None, look=(0, 0), white="F7F4EA", dark="15120F", tall=1.0):
        self.ball(white, loc, (r, r * .45, r * tall))
        y = loc[1] + r * .30
        if iris: self.ball(iris, (loc[0] + look[0], y, loc[2] + look[1]), (r * .68, r * .30, r * .72 * tall))
        self.ball(dark, (loc[0] + look[0], y + r * .10, loc[2] + look[1]), (r * .40, r * .27, r * .44 * tall))
        self.ball("FFFFFF", (loc[0] + look[0] - r * .2, y + r * .33, loc[2] + look[1] + r * .24 * tall), r * .13, seg=8, rings=6)

# ---------------------------------------------------------------- pictures
def blur(a, r):
    """Soft blur of an image (h, w, c): three box blurs."""
    r = max(1, int(r)); k = 2 * r + 1
    for axis in (0, 1):
        for _ in range(3):
            pad = [(0, 0)] * a.ndim; pad[axis] = (r + 1, r)
            c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis)
            hi = np.take(c, range(k, c.shape[axis]), axis=axis); lo = np.take(c, range(0, c.shape[axis] - k), axis=axis); a = (hi - lo) / k
    return a

def material(c):
    m = bpy.data.materials.get(c)
    if m: return m
    (r, g, b), glow, alpha, metal = spec(c); lin = [v ** 2.2 for v in (r, g, b)]
    m = bpy.data.materials.new(c); m.use_nodes = True; p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = (*lin, 1)
    p.inputs["Roughness"].default_value = .24 if metal else .42
    p.inputs["Metallic"].default_value = 1.0 if metal else 0.0
    if not metal and not glow: p.inputs["Coat Weight"].default_value = .25; p.inputs["Coat Roughness"].default_value = .2
    if glow:
        p.inputs["Base Color"].default_value = (*[v * .3 for v in lin], 1)
        p.inputs["Emission Color"].default_value = (*lin, 1); p.inputs["Emission Strength"].default_value = glow * .85
    p.inputs["Alpha"].default_value = alpha
    return m

def render(m, size, out, samples=20, threads=3):
    """The model alone with see-through background. Returns linear colour (premultiplied) and coverage, top row first."""
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene
    for p in m.parts.values():
        for me, c in p["objs"]:
            o = bpy.data.objects.new("o", me); sc.collection.objects.link(o); me.materials.clear(); me.materials.append(material(m.colors[c]))
    pts = np.array([v.co for p in m.parts.values() for me, _ in p["objs"] for v in me.vertices])
    d = Vector((m.view or (.42, 1.0, .30))).normalized()
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    q = (-d).to_track_quat('-Z', 'Y'); cam.rotation_euler = q.to_euler(); r3 = np.array(q.to_matrix()); loc = pts @ r3
    lo, hi = loc.min(0), loc.max(0); span = max(hi[0] - lo[0], hi[1] - lo[1]); mid = Vector(r3 @ ((lo + hi) / 2))
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = span * 1.16 / getattr(m, "zoom", 1.0); cam.location = mid + d * 12
    s = span
    for off, e, col, sz in (((2.2, 2.6, 3.4), 190, (1, .96, .90), 1.6), ((-3.2, 1.8, 1.2), 90, (.62, .80, 1), 2.2), ((.4, -3.0, 2.8), 240, (.75, .90, 1), 1.8), ((0, 1.5, -2.6), 24, (.8, .7, 1), 2.4)):
        if m.view and m.view[1] < 0: off = (off[0], -off[1], off[2])
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", 'AREA')); l.data.energy = e * s * s * .58; l.data.size = sz * s; l.data.color = col
        l.location = mid + Vector(off) * s; l.rotation_euler = (mid - l.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(l)
    w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (.32, .42, .58, 1); bg.inputs[1].default_value = .80
    r = sc.render; r.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5
    r.threads_mode = 'FIXED'; r.threads = threads; r.film_transparent = True; r.resolution_x = r.resolution_y = size; r.resolution_percentage = 100
    sc.view_settings.view_transform = 'Raw'
    r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_mode = 'RGBA'; r.image_settings.color_depth = '16'
    r.filepath = os.path.join(out, m.name + ".exr"); bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(r.filepath); px = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)[::-1]; bpy.data.images.remove(img); os.remove(r.filepath)
    return px

def card(px, top, low, seed=0, rays=.5):
    """The finished tile: the item in front of a bright backdrop in its own colours."""
    size = px.shape[0]; yy, xx = np.mgrid[0:size, 0:size] / size
    a, b = np.array([v ** 2.2 for v in rgb(top)]), np.array([v ** 2.2 for v in rgb(low)])
    t = np.clip(yy * 1.1 + (xx - .5) * .18, 0, 1)[..., None]
    img = a * (1 - t) + b * t
    dx, dy = xx - .5, yy - .54
    halo = np.exp(-(dx * dx + dy * dy) / .055)[..., None]
    ang = np.arctan2(dy, dx); beam = (.5 + .5 * np.sin(ang * 11 + 1.3 + seed)) ** 3 * np.exp(-(dx * dx + dy * dy) / .16) * rays
    img = img * (1 + .9 * halo) + (a * .35 + b * .65) * (.85 * halo + .75 * beam[..., None])
    edge = np.clip(1.12 - 1.05 * (dx * dx + (yy - .5) ** 2), .5, 1)[..., None]; img = img * edge
    rng = np.random.default_rng(seed + 1)
    for _ in range(26):
        x, y, s = rng.uniform(0, 1), rng.uniform(0, .95), rng.uniform(.0012, .0040); img += (np.exp(-((xx - x) ** 2 + (yy - y) ** 2) / (2 * s * s)) * rng.uniform(.25, .9))[..., None] * (b * .4 + .6)
    cov = np.clip(px[..., 3:4], 0, 1); sh = blur(np.roll(np.roll(cov, int(size * .045), 0), int(size * .02), 1), size * .022)
    img = img * (1 - .55 * sh)
    light = blur(np.clip(px[..., :3] - .85, 0, 6), size * .030) * .75 + blur(np.clip(px[..., :3] - .85, 0, 6), size * .010) * .5
    img = img * (1 - cov) + px[..., :3] + light
    img = img / (1 + np.clip(img - .85, 0, None) * .45)
    return (np.clip(img, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8)

def cut(px):
    """The item alone on a see-through background, with the light it gives off and a soft shadow under it. Straight alpha, ready to save."""
    size = px.shape[0]; cov = np.clip(px[..., 3:4], 0, 1); over = np.clip(px[..., :3] - .85, 0, 6)
    light = blur(over, size * .030) * .75 + blur(over, size * .010) * .5
    col = px[..., :3] + light; col = col / (1 + np.clip(col - .85, 0, None) * .45)
    a = np.clip(cov + (1 - cov) * np.clip(light.max(-1, keepdims=True), 0, 1), 0, 1)
    pad = np.zeros_like(cov); d = int(size * .040); pad[d:] = cov[:-d]; sh = np.clip(blur(pad, size * .026), 0, 1) * .42
    whole = a + (1 - a) * sh; rgb_ = np.where(whole > 1e-4, col / np.maximum(whole, 1e-4), 0)
    return (np.dstack([np.clip(rgb_, 0, 1) ** (1 / 2.2), whole]) * 255 + .5).astype(np.uint8)

def save_png(path, a):
    """a: (h, w, 3 or 4) bytes, top row first."""
    h, w, n = a.shape; im = bpy.data.images.new("save", w, h, alpha=n == 4); f = np.ones((h, w, 4), np.float32); f[..., :n] = a[::-1].astype(np.float32) / 255
    im.pixels.foreach_set(f.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

# ---------------------------------------------------------------- export
def text(s): b = s.encode(); return struct.pack("<i", len(b)) + b

def corners(me):
    """Unique (position, normal) corners and triangles, already in Unity's axes."""
    me.calc_loop_triangles(); normals = me.corner_normals; seen, verts, tris = {}, [], []
    for t in me.loop_triangles:
        ids = []
        for li in t.loops:
            p = me.vertices[me.loops[li].vertex_index].co; n = normals[li].vector
            key = (round(p.x, 5), round(p.y, 5), round(p.z, 5), round(n.x, 3), round(n.y, 3), round(n.z, 3))
            if key not in seen: seen[key] = len(verts); verts.append((p.x, p.z, p.y, n.x, n.z, n.y))
            ids.append(seen[key])
        tris += [ids[0], ids[2], ids[1]]
    return verts, tris

def pack(m):
    """name, title, colours (r, g, b, glow x 10, alpha), parts (name, parent, pivot, vertices, colour ids, triangles sorted solid / glowing / see-through)."""
    used = sorted({c for k, p in m.parts.items() if not k.startswith('_') for _, c in p['objs']}); new = {c: i for i, c in enumerate(used)}; colors = [m.colors[c] for c in used]
    kinds = [2 if spec(c)[2] < 1 else 1 if spec(c)[1] > 0 else 0 for c in colors]
    out = [text(m.name), text(m.title), struct.pack("<i", len(colors))]
    for c in colors:
        (r, g, b), glow, alpha, _ = spec(c); out.append(bytes((round(r * 255), round(g * 255), round(b * 255), min(255, round(glow * 10)), round(alpha * 255))))
    parts = {k: p for k, p in m.parts.items() if not k.startswith("_") and p["objs"]}
    out.append(struct.pack("<i", len(parts))); total = 0
    for name, p in parts.items():
        V, C, T = [], [], ([], [], [])
        for me, c in p["objs"]:
            v, t = corners(me); T[kinds[new[c]]].extend(i + len(V) for i in t); V += v; C += [new[c]] * len(v)
        pv = p["pivot"]; arr = np.array(V, dtype="<f4"); arr[:, 0:3] -= (pv.x, pv.z, pv.y)
        out += [text(name), text(p["parent"]), struct.pack("<3f", pv.x, pv.z, pv.y), struct.pack("<iiii", len(V), *[len(t) for t in T]), arr.tobytes(),
                np.array(C, dtype=np.uint8).tobytes(), np.array(sum(T, []), dtype="<i4").tobytes()]
        total += sum(len(t) for t in T) // 3
    return b"".join(out), total
