# Paints the frozen place behind the menu. Run hidden with Blender:
#   blender-launcher -b --factory-startup -P build_stage.py -- <out folder> <land|ledge> [scale percent] [samples]
# Every picture is made twice: with the moon (base) and with only the coloured light (glow, white, tinted in the game).
import bpy, bmesh, math, os, random, sys, traceback
import numpy as np
from mathutils import Vector, Matrix, Euler

args = sys.argv[sys.argv.index("--") + 1:]
OUT, PART = args[0], args[1]
SCALE = int(args[2]) if len(args) > 2 else 50
SAMPLES = int(args[3]) if len(args) > 3 else 32
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{PART}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()

# The same view as the camera in the game: the character stands at the origin, on the right side of the picture.
EYE, PITCH, FOV = Vector((-1.36, -5.4, 1.15)), -4.0, 32.0

# ---------------------------------------------------------------- noise
rng = np.random.default_rng(5)
PERM = rng.permutation(512).astype(np.int64)
ANG = rng.uniform(0, 2 * np.pi, 512)
def grad(ix, iy):
    h = ANG[PERM[(PERM[ix & 511] + iy) & 511]]
    return np.cos(h), np.sin(h)
def noise(x, y):
    """Gradient noise with its slope."""
    ix, iy = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64)
    fx, fy = x - ix, y - iy
    ux, uy = fx**3 * (fx * (fx * 6 - 15) + 10), fy**3 * (fy * (fy * 6 - 15) + 10)
    dux, duy = 30 * fx**2 * (fx * (fx - 2) + 1), 30 * fy**2 * (fy * (fy - 2) + 1)
    ga, gb, gc, gd = grad(ix, iy), grad(ix + 1, iy), grad(ix, iy + 1), grad(ix + 1, iy + 1)
    va = ga[0] * fx + ga[1] * fy; vb = gb[0] * (fx - 1) + gb[1] * fy
    vc = gc[0] * fx + gc[1] * (fy - 1); vd = gd[0] * (fx - 1) + gd[1] * (fy - 1)
    v = va + ux * (vb - va) + uy * (vc - va) + ux * uy * (va - vb - vc + vd)
    dx = ga[0] + ux * (gb[0] - ga[0]) + uy * (gc[0] - ga[0]) + ux * uy * (ga[0] - gb[0] - gc[0] + gd[0]) + dux * (uy * (va - vb - vc + vd) + vb - va)
    dy = ga[1] + ux * (gb[1] - ga[1]) + uy * (gc[1] - ga[1]) + ux * uy * (ga[1] - gb[1] - gc[1] + gd[1]) + duy * (ux * (va - vb - vc + vd) + vc - va)
    return v, dx, dy
def ridges(x, y, octaves=8):
    """Sharp crests with calmer valleys: steep places get less small detail, like worn rock."""
    total = np.zeros_like(x); amp = 1.0; sx = np.zeros_like(x); sy = np.zeros_like(x); weight = np.ones_like(x)
    for _ in range(octaves):
        v, dx, dy = noise(x, y)
        r = 1 - np.abs(v) * 1.9; r = np.clip(r, 0, 1) ** 2
        sx += dx * amp; sy += dy * amp
        total += amp * r * weight / (1 + .35 * (sx * sx + sy * sy))
        weight = np.clip(r * 1.6, 0, 1)
        x, y = 1.62 * x + 1.18 * y + 7.3, -1.18 * x + 1.62 * y + 3.1
        amp *= .47
    return total
def fbm(x, y, octaves=5):
    t = np.zeros_like(x); a = .5
    for _ in range(octaves): t += a * noise(x, y)[0]; x, y, a = x * 2.03 + 5.1, y * 2.03 + 1.7, a * .5
    return t

# ---------------------------------------------------------------- scene helpers
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    r = sc.render; r.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SAMPLES
    sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .03
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception as e: log(e)
    sc.cycles.max_bounces = 6; sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False
    r.threads_mode = 'FIXED'; r.threads = 3
    r.film_transparent = True; r.resolution_x, r.resolution_y, r.resolution_percentage = 2048, 1152, SCALE
    sc.view_settings.view_transform = 'Standard'
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'; r.image_settings.color_depth = '8'
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam)
    cam.location = EYE; cam.rotation_euler = (math.radians(90 + PITCH), 0, 0)
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(FOV); cam.data.clip_end = 2000; sc.camera = cam
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
    return sc

def link(me, name="o"):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def material(name, build):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(build(nt), out.inputs["Surface"])
    return m

class N:
    """Short way to write shader nodes."""
    def __init__(self, nt): self.nt = nt
    def __call__(self, kind, inputs=None, out=0, **props):
        n = self.nt.nodes.new("ShaderNode" + kind)
        for k, v in props.items(): setattr(n, k, v)
        for k, v in (inputs or {}).items():
            s = n.inputs[k]
            if isinstance(v, bpy.types.NodeSocket): self.nt.links.new(v, s)
            else: s.default_value = v
        return n.outputs[out]
    def ramp(self, fac, stops):
        n = self.nt.nodes.new("ShaderNodeValToRGB"); self.nt.links.new(fac, n.inputs[0])
        e = n.color_ramp.elements
        while len(e) > 1: e.remove(e[-1])
        e[0].position, e[0].color = stops[0][0], (*stops[0][1], 1)
        for p, c in stops[1:]: k = e.new(p); k.color = (*c, 1)
        return n.outputs[0]
    def math(self, op, a, b=0.0): return self("Math", {0: a, 1: b}, operation=op)

def lamp(kind, loc, energy, color, size=1.0, at=(0, 0, 0), group="base"):
    l = bpy.data.lights.new("l", kind); l.energy = energy; l.color = color
    if kind == 'AREA': l.size = size
    if kind == 'SUN': l.angle = size
    if kind == 'POINT': l.shadow_soft_size = size
    o = bpy.data.objects.new("l", l); o.location = loc
    o.rotation_euler = (Vector(at) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    o["group"] = group; bpy.context.scene.collection.objects.link(o)
    return o

def world(group):
    """The sky that lights the scene: a night gradient, or only the northern lights."""
    w = bpy.context.scene.world; nt = w.node_tree; nt.nodes.clear(); n = N(nt)
    d = n("TexCoord", out=0); sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(d, sep.inputs[0]); z = sep.outputs[2]
    if group == "base":
        c = n.ramp(z, [(0, (.055, .12, .24)), (.12, (.040, .095, .21)), (.45, (.014, .034, .10)), (1, (.006, .014, .05))]); s = 1.0
    else:
        wob = n("TexNoise", {"Vector": d, "Scale": 2.2, "Detail": 3.0}, 0)
        zz = n.math('ADD', z, n.math('MULTIPLY', n.math('SUBTRACT', wob, .5), .30))
        band = n.ramp(zz, [(0, (0, 0, 0)), (.10, (.10, .10, .10)), (.20, (1, 1, 1)), (.30, (.45, .45, .45)), (.62, (0, 0, 0))])
        c = band; s = 1.5
    bg = n("Background", {"Color": c, "Strength": s})
    out = nt.nodes.new("ShaderNodeOutputWorld"); nt.links.new(bg, out.inputs[0])

def shoot(name):
    sc = bpy.context.scene
    for group in ("base", "glow"):
        for o in sc.objects:
            if o.type == 'LIGHT': o.hide_render = o.get("group") != group
            elif o.get("group"): o.hide_render = False
        for m in bpy.data.materials:
            for node in (m.node_tree.nodes if m.use_nodes else []):
                if node.name.startswith("only-"): node.inputs[1].default_value = 1.0 if node.name == "only-" + group else 0.0
        world(group)
        sc.render.filepath = os.path.join(OUT, f"{name}-{group}.png")
        bpy.ops.render.render(write_still=True)
        log(f"{name}-{group} done")

def only(n, group, strength):
    """A number that is `strength` in one of the two pictures and zero in the other."""
    node = n.nt.nodes.new("ShaderNodeMath"); node.operation = 'MULTIPLY'; node.name = "only-" + group
    node.inputs[0].default_value = strength
    return node.outputs[0]

def hazed(n, shader, near, far, most, color=(.045, .105, .215)):
    """Far things fade into the night air. In the coloured picture the air shines a little instead."""
    depth = n("CameraData", out=1)
    f = n("MapRange", {"Value": depth, "From Min": near, "From Max": far, "To Min": 0.0, "To Max": most})
    air = n("Emission", {"Color": (*color, 1), "Strength": only(n, "base", 1.0)})
    shine = n("Emission", {"Color": (1, 1, 1, 1), "Strength": only(n, "glow", .055)})
    both = n("AddShader", {0: air, 1: shine})
    return n("MixShader", {0: f, 1: shader, 2: both})

# ---------------------------------------------------------------- the land far behind: mountains, trees, a frozen lake
def land():
    def ground(nt):
        n = N(nt)
        geo = nt.nodes.new("ShaderNodeNewGeometry"); sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], sep.inputs[0])
        pos = geo.outputs["Position"]
        rough = n("TexNoise", {"Vector": pos, "Scale": .55, "Detail": 9.0, "Roughness": .62}, 0)
        steep = n.math('ADD', sep.outputs[2], n.math('MULTIPLY', n.math('SUBTRACT', rough, .5), .85))
        cliff = n("MapRange", {"Value": n("CameraData", out=1), "From Min": 60.0, "From Max": 85.0, "To Min": 0.0, "To Max": .19})
        snow = n.ramp(n.math('SUBTRACT', steep, cliff), [(.53, (0, 0, 0)), (.58, (1, 1, 1))])
        rock = n.ramp(rough, [(.25, (.012, .020, .036)), (.75, (.070, .095, .135))])
        col = n("Mix", {0: snow, 6: rock, 7: (.72, .82, .93, 1)}, 2, data_type='RGBA')
        bump = n("Bump", {"Strength": .5, "Distance": .4, "Height": rough})
        b = n("BsdfPrincipled", {"Base Color": col, "Roughness": .75, "Normal": bump, "Specular IOR Level": .25})
        return hazed(n, b, 40, 210, .66)
    mat = material("land", ground)
    # A fan in front of the camera, so near and far get the same number of points on screen.
    A, R = 1100, 620
    a = np.radians(np.linspace(-34, 34, A)); r = 20 * (175 / 20) ** np.linspace(0, 1, R)
    aa, rr = np.meshgrid(a, r); x, y = EYE.x + np.sin(aa) * rr, EYE.y + np.cos(aa) * rr
    deg = np.degrees(aa)
    valley = 1 - .82 * np.exp(-((deg - 13.5) / 5.8) ** 2) - .18 * np.exp(-((deg + 6) / 4) ** 2)     # open view behind the character
    far = np.clip((rr - 62) / 46, 0, 1); far = far * far * (3 - 2 * far) * np.clip((176 - rr) / 34, 0, 1) ** .7
    near = np.exp(-((rr - 40) / 11) ** 2) * (1 - .96 * np.exp(-((deg - 14) / 8.5) ** 2))
    detail = ridges(x * .034 + 3.7, y * .034 + 9.2, 9)
    peaks = np.zeros_like(x)
    for ang, dist, up, wide in ((21.0, 108, 9.6, 36), (24.5, 96, 7.4, 26), (31, 92, 7.0, 32), (17.6, 128, 6.0, 26), (4.5, 126, 8.4, 40), (-3.5, 108, 6.6, 30), (-12, 104, 8.4, 36), (-22, 112, 9.0, 42), (12.4, 168, 4.6, 36), (9.0, 150, 5.4, 28)):
        q = math.radians(ang); px, py = EYE.x + math.sin(q) * dist, EYE.y + math.cos(q) * dist
        away = np.hypot(x - px, (y - py) * .8) * (1 + .30 * fbm(x * .05 + ang, y * .05, 4))
        peaks = np.maximum(peaks, dist * math.tan(math.radians(up)) * np.clip(1 - away / wide, 0, 1) ** 1.25)
    hills = fbm(x * .075, y * .075) + .42
    h = peaks * (.52 + .46 * detail) + detail * far * 2.4 * valley + np.clip(hills, 0, 2) * near * 5.6 + ridges(x * .07, y * .07, 5) * near * 1.3
    h += fbm(x * .5, y * .5, 3) * .14
    shore = np.clip((h - .10) * 2.2, 0, 1)
    z = -.55 + h * shore - .25 * (1 - shore)
    v = np.stack([x, y, z], -1).reshape(-1, 3)
    i = np.arange(A * R).reshape(R, A); f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
    me = bpy.data.meshes.new("land"); me.vertices.add(len(v)); me.vertices.foreach_set("co", v.ravel())
    me.loops.add(f.size); me.loops.foreach_set("vertex_index", f.ravel()); me.polygons.add(len(f)); me.polygons.foreach_set("loop_start", np.arange(0, f.size, 4))
    me.update(); me.validate(); me.polygons.foreach_set("use_smooth", np.ones(len(f), bool)); me.materials.append(mat); link(me)

    def lake(nt):
        n = N(nt); pos = nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"]
        stretch = n("Mapping", {"Vector": pos, "Scale": (.55, .16, 1)})
        drift = n("TexNoise", {"Vector": stretch, "Scale": .9, "Detail": 6.0}, 0)
        dust = n.ramp(drift, [(.50, (0, 0, 0)), (.66, (1, 1, 1))])
        crack = n("TexVoronoi", {"Vector": n("Mapping", {"Vector": pos, "Scale": (.5, .5, 1)}), "Scale": .55}, 0, feature='DISTANCE_TO_EDGE')
        line = n.ramp(crack, [(.0, (1, 1, 1)), (.012, (0, 0, 0))])
        ice = n("BsdfPrincipled", {"Base Color": (.020, .055, .095, 1), "Roughness": .10, "IOR": 1.31, "Specular IOR Level": .9})
        snow = n("BsdfDiffuse", {"Color": (.55, .68, .82, 1)})
        cover = n("Mix", {0: .35, 2: dust, 3: line}, 0, data_type='FLOAT')
        return hazed(n, n("MixShader", {0: n.math('MULTIPLY', n.math('MAXIMUM', dust, n.math('MULTIPLY', line, .35)), .75), 1: ice, 2: snow}), 30, 200, .80)
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=2, y_segments=2, size=260); me = bpy.data.meshes.new("lake"); bm.to_mesh(me); bm.free()
    me.materials.append(material("lake", lake)); link(me).location = (0, 200, -.62)

    # Snowy firs on the near hills
    def fir(nt):
        n = N(nt); nor = nt.nodes.new("ShaderNodeNewGeometry").outputs["Normal"]; sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(nor, sep.inputs[0])
        patch = n("TexNoise", {"Vector": nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"], "Scale": 5.5, "Detail": 3.0}, 0)
        s = n.ramp(n.math('ADD', sep.outputs[2], n.math('MULTIPLY', n.math('SUBTRACT', patch, .5), 1.5)), [(.58, (0, 0, 0)), (.72, (1, 1, 1))])
        col = n("Mix", {0: s, 6: (.008, .026, .036, 1), 7: (.62, .74, .87, 1)}, 2, data_type='RGBA')
        return hazed(n, n("BsdfPrincipled", {"Base Color": col, "Roughness": .8}), 26, 190, .80)
    fm = material("fir", fir); shapes = []
    pick = random.Random(3)
    for k in range(5):
        bm = bmesh.new()
        for j in range(6):
            t = j / 6; w = (1 - t) ** 1.1 * .23 + .035
            ring = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=w, radius2=w * .10, depth=w * .95 + .05, matrix=Matrix.Translation((pick.uniform(-.01, .01), pick.uniform(-.01, .01), .16 + t * .90)) @ Matrix.Rotation(pick.uniform(0, 6), 4, 'Z'))
            for q in ring["verts"]: q.co.z += pick.uniform(-.035, .02); q.co.x *= pick.uniform(.9, 1.12); q.co.y *= pick.uniform(.9, 1.12)
        me = bpy.data.meshes.new("fir"); bm.to_mesh(me); bm.free(); me.materials.append(fm); shapes.append(me)
    count = 0; flat = z.reshape(R, A)
    for _ in range(6000):
        ri, ai = pick.randrange(20, 300), pick.randrange(20, A - 20)
        if near[ri, ai] < .10 or flat[ri, ai] < -.25 or rr[ri, 0] > 62: continue
        if noise(np.array([x[ri, ai] * .16]), np.array([y[ri, ai] * .16]))[0][0] < -.10: continue
        o = link(pick.choice(shapes)); o.location = (x[ri, ai], y[ri, ai], flat[ri, ai] - .05); s = pick.uniform(1.0, 2.3)
        o.scale = (s, s, s * pick.uniform(.9, 1.35)); o.rotation_euler = (0, 0, pick.uniform(0, 6)); count += 1
        if count > 1100: break
    log(f"{count} firs")
    def plain(name, color, warm=0.0):
        def build(nt):
            n = N(nt)
            b = n("BsdfPrincipled", {"Base Color": (*color, 1), "Roughness": .8})
            if warm: b = n("Emission", {"Color": (1, .50, .16, 1), "Strength": only(n, "base", warm)})
            return hazed(n, b, 26, 190, .80)
        return material(name, build)
    wood, white, glowing = plain("wood", (.050, .028, .018)), plain("white", (.74, .84, .95)), plain("window", (0, 0, 0), 7.0)
    q = math.radians(9.2); at = Vector((EYE.x + math.sin(q) * 33, EYE.y + math.cos(q) * 33, 0))
    k = np.argmin((x - at.x) ** 2 + (y - at.y) ** 2); at.z = max(-.5, z.ravel()[k])
    def block(mat, size, loc, turn=0.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(turn, 3, 'Y'))
        me = bpy.data.meshes.new("b"); bm.to_mesh(me); bm.free(); me.materials.append(mat); o = link(me); o.location = at + Vector(loc); return o
    block(wood, (1.7, 1.4, .95), (0, 0, .45))
    for s in (-1, 1): block(white, (1.32, 1.75, .13), (s * .50, 0, 1.22), s * .72)
    block(wood, (.22, .22, .7), (.45, .2, 1.65)); block(white, (.28, .28, .08), (.45, .2, 2.03))
    for wx in (-.45, .38): block(glowing, (.30, .05, .34), (wx, -.71, .52))
    lamp('POINT', at + Vector((0, -1.6, .5)), 34, (1, .52, .18), .3)
    lamp('SUN', (-60, 40, 46), 2.6, (.66, .80, 1), .02)
    lamp('SUN', (40, -60, 40), .35, (.45, .62, 1), .4)
    lamp('SUN', (30, 90, 50), .55, (1, 1, 1), .8, group="glow")

# ---------------------------------------------------------------- the place the character stands on
def ice_look(name, tint=(.10, .36, .62), inner=.0, cracked=.5):
    """Clear blue ice: dark inside, white along the edges, a few thin cracks."""
    def build(nt):
        n = N(nt); obj = nt.nodes.new("ShaderNodeTexCoord").outputs["Object"]
        bend = n("TexNoise", {"Vector": obj, "Scale": 1.7, "Detail": 3.0}, 1)
        mixv = n("Mix", {0: .42, 4: obj, 5: bend}, 1, data_type='VECTOR')
        cell = n("TexVoronoi", {"Vector": mixv, "Scale": 2.1}, 0, feature='DISTANCE_TO_EDGE')
        some = n.ramp(n("TexNoise", {"Vector": obj, "Scale": 1.3, "Detail": 2.0}, 0), [(.47, (0, 0, 0)), (.60, (1, 1, 1))])
        line = n.math('MULTIPLY', n.ramp(cell, [(0, (1, 1, 1)), (.012, (.25, .25, .25)), (.05, (0, 0, 0))]), some)
        cloud = n("TexNoise", {"Vector": obj, "Scale": 2.0, "Detail": 8.0, "Roughness": .62}, 0)
        frost = n.ramp(cloud, [(.50, (0, 0, 0)), (.78, (1, 1, 1))])
        geo = nt.nodes.new("ShaderNodeNewGeometry"); soft = nt.nodes.new("ShaderNodeBevel"); soft.samples = 6; soft.inputs[0].default_value = .035
        dot = n("VectorMath", {0: geo.outputs["Normal"], 1: soft.outputs[0]}, 1, operation='DOT_PRODUCT')
        rim = n.ramp(dot, [(.86, (1, 1, 1)), (.985, (0, 0, 0))])
        face = n("LayerWeight", {"Blend": .30}, 1)
        c = n("Mix", {0: face, 6: (tint[0] * .22, tint[1] * .30, tint[2] * .42, 1), 7: (tint[0] * 2.2, tint[1] * 1.55, tint[2] * 1.25, 1)}, 2, data_type='RGBA')
        c = n("Mix", {0: n.math('MULTIPLY', frost, .30), 6: c, 7: (.62, .82, .95, 1)}, 2, data_type='RGBA')
        c = n("Mix", {0: n.math('MULTIPLY', line, cracked), 6: c, 7: (.86, .95, 1, 1)}, 2, data_type='RGBA')
        c = n("Mix", {0: n.math('MULTIPLY', rim, .80), 6: c, 7: (.88, .97, 1, 1)}, 2, data_type='RGBA')
        bump = n("Bump", {"Strength": .22, "Distance": .03, "Height": cloud})
        b = n("BsdfPrincipled", {"Base Color": c, "Roughness": .13, "IOR": 1.31, "Subsurface Weight": .6, "Subsurface Radius": (.10, .28, .42), "Subsurface Scale": .25,
                                 "Coat Weight": .7, "Coat Roughness": .04, "Normal": bump})
        if inner <= 0: return b
        # Lit from the ground: strong at the foot, fading to the tip, brighter where one looks through more ice
        sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(nt.nodes.new("ShaderNodeTexCoord").outputs["Generated"], sep.inputs[0])
        up = n.ramp(sep.outputs[2], [(.10, (1, 1, 1)), (.45, (.34, .34, .34)), (1, (.07, .07, .07))])
        thick = n.ramp(face, [(0, (1, 1, 1)), (.8, (.25, .25, .25))])
        shine = n("Emission", {"Color": (1, 1, 1, 1), "Strength": n.math('MULTIPLY', only(n, "glow", inner), n.math('ADD', n.math('MULTIPLY', up, thick), n.math('MULTIPLY', rim, .35)))})
        return n("AddShader", {0: b, 1: shine})
    return material(name, build)
def crystal(mat, base, height, radius, lean, turn, seed):
    pick = random.Random(seed); bm = bmesh.new(); sides = pick.choice((5, 6, 6)); rings = []
    for t, w in ((-.25, .86), (.0, 1.0), (.55, .92), (.80, .66)):
        rings.append([bm.verts.new((math.cos(a) * radius * w * j, math.sin(a) * radius * w * j, height * t + (pick.uniform(-.05, .05) * height if t > .5 else 0)))
                      for a, j in [(2 * math.pi * k / sides, .84 + .16 * math.sin(k * 2.4 + seed)) for k in range(sides)]])
    tip = bm.verts.new((radius * pick.uniform(-.25, .25), radius * pick.uniform(-.25, .25), height))
    for p, q in zip(rings, rings[1:]):
        for k in range(sides): bm.faces.new((p[k], p[(k + 1) % sides], q[(k + 1) % sides], q[k]))
    for k in range(sides): bm.faces.new((rings[-1][k], rings[-1][(k + 1) % sides], tip))
    bm.faces.new(rings[0][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.is_manifold], offset=radius * .045, segments=2, affect='EDGES', profile=.6)
    me = bpy.data.meshes.new("crystal"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = link(me); o.location = base; o.rotation_euler = (math.radians(lean) * math.cos(turn), math.radians(lean) * math.sin(turn), pick.uniform(0, 6))
    return o

def ledge():
    ice, bright = ice_look("ice", cracked=.45), ice_look("crystal", (.10, .40, .70), .60, .25)
    # Snow all around, with soft waves, falling away behind the platform
    def snow(nt):
        n = N(nt); pos = nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"]
        grain = n("TexNoise", {"Vector": pos, "Scale": 42.0, "Detail": 4.0}, 0); soft = n("TexNoise", {"Vector": pos, "Scale": 5.0, "Detail": 5.0}, 0)
        bump = n("Bump", {"Strength": .35, "Distance": .02, "Height": n.math('ADD', n.math('MULTIPLY', grain, .25), soft)})
        return n("BsdfPrincipled", {"Base Color": (.50, .62, .78, 1), "Roughness": .62, "Subsurface Weight": .35, "Subsurface Radius": (.2, .35, .5), "Subsurface Scale": .08, "Normal": bump})
    sm = material("snow", snow)
    W = 420; gx, gy = np.meshgrid(np.linspace(-7.5, 7.5, W), np.linspace(-4.6, 3.4, W)); d = np.hypot(gx, gy)
    hz = -.36 + fbm(gx * .55 + 2, gy * .55 + 8, 4) * .34 + fbm(gx * 2.3, gy * 2.3, 3) * .05
    hz += .16 * np.exp(-((d - 1.36) / .16) ** 2) * (.75 + fbm(gx * 2.1 + 9, gy * 2.1, 2) * 1.4)                      # snow pushed up against the platform
    hz += .20 * np.exp(-((gx - 2.7) / 1.1) ** 2 - ((gy - .9) / .8) ** 2) + .16 * np.exp(-((gx + 2.6) / 1.3) ** 2 - ((gy - .7) / .9) ** 2)
    hz -= np.clip((gy - 1.55 - fbm(gx * .9, gx * 0 + 4, 3) * .9), 0, 9) ** 1.6 * 1.1                                       # the edge of the cliff
    v = np.stack([gx, gy, hz], -1).reshape(-1, 3); i = np.arange(W * W).reshape(W, W)
    f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
    me = bpy.data.meshes.new("snow"); me.vertices.add(len(v)); me.vertices.foreach_set("co", v.ravel()); me.loops.add(f.size); me.loops.foreach_set("vertex_index", f.ravel())
    me.polygons.add(len(f)); me.polygons.foreach_set("loop_start", np.arange(0, f.size, 4)); me.update(); me.validate(); me.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
    me.materials.append(sm); link(me)

    # The platform: two carved steps of ice with a light ring sunk into the top one
    def disc(profile, mat, seg=120, chips=0.0):
        bm = bmesh.new(); rings = []; pick = random.Random(8); nudge = [pick.uniform(-1, 1) for _ in range(seg)]
        for r, z in profile: rings.append([bm.verts.new((r * math.cos(2 * math.pi * k / seg) * (1 + chips * nudge[k] * (z < -.02)), r * math.sin(2 * math.pi * k / seg) * (1 + chips * nudge[k] * (z < -.02)), z)) for k in range(seg)])
        for p, q in zip(rings, rings[1:]):
            for k in range(seg): bm.faces.new((p[k], p[(k + 1) % seg], q[(k + 1) % seg], q[k]))
        bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for q in bm.faces: q.smooth = True
        me = bpy.data.meshes.new("disc"); bm.to_mesh(me); bm.free(); me.materials.append(mat); return link(me)
    disc([(1.05, -.45), (1.08, -.05), (1.065, -.012), (1.04, 0), (.905, 0), (.900, -.006), (.898, -.030), (.842, -.030), (.840, -.006), (.835, 0), (.30, 0)], ice, chips=.012)
    disc([(1.30, -.55), (1.34, -.20), (1.325, -.165), (1.29, -.150), (1.0, -.150)], ice, chips=.016)
    def lit(nt):
        n = N(nt); return n("AddShader", {0: n("BsdfPrincipled", {"Base Color": (.70, .90, 1, 1), "Roughness": .3}), 1: n("Emission", {"Color": (1, 1, 1, 1), "Strength": n.math('ADD', only(n, "glow", 5.0), only(n, "base", .15))})})
    lm = material("lit", lit)
    bm = bmesh.new(); seg = 120
    lo = [bm.verts.new((.895 * math.cos(2 * math.pi * k / seg), .895 * math.sin(2 * math.pi * k / seg), -.022)) for k in range(seg)]
    hi = [bm.verts.new((.845 * math.cos(2 * math.pi * k / seg), .845 * math.sin(2 * math.pi * k / seg), -.022)) for k in range(seg)]
    for k in range(seg): bm.faces.new((lo[k], lo[(k + 1) % seg], hi[(k + 1) % seg], hi[k]))
    me = bpy.data.meshes.new("ring"); bm.to_mesh(me); bm.free(); me.materials.append(lm); link(me)
    # Marks cut into the ice between the ring and the middle
    for k in range(24):
        a = 2 * math.pi * k / 24; long = k % 6 == 0
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(.15 if long else .06, .020 if long else .012, .006), verts=bm.verts)
        me = bpy.data.meshes.new("mark"); bm.to_mesh(me); bm.free(); me.materials.append(lm); o = link(me)
        r = .735 if long else .775; o.location = (math.cos(a) * r, math.sin(a) * r, .0); o.rotation_euler = (0, 0, a)

    # Crystals behind the character on both sides, high outside, low towards the middle
    pick = random.Random(21)
    for side, spots in ((1, ((1.62, .92, 1.95), (1.98, .62, 1.30), (1.36, 1.22, 1.10), (2.30, .95, 2.60), (1.78, .30, .62), (2.55, .45, 1.15), (2.15, .10, .40), (2.9, 1.0, 1.9))),
                        (-1, ((1.66, 1.02, 1.55), (1.98, .74, 1.05), (1.36, 1.26, .90), (2.32, 1.08, 2.05), (1.80, .40, .50), (2.45, .42, .62), (2.9, 1.2, 1.1), (3.9, 1.0, .7), (4.6, 1.3, 1.0)))):
        for k, (px, py, h) in enumerate(spots):
            crystal(bright, (side * px, py, -.40), h, .13 + h * .085, pick.uniform(6, 17), math.radians(90) if side > 0 else math.radians(-90), 40 + k * 7 + side)
    for k in range(18):
        a = pick.uniform(.12, math.pi - .12); r = pick.uniform(1.42, 1.75)
        crystal(bright, (math.cos(a) * r, math.sin(a) * r, -.34), pick.uniform(.16, .42), pick.uniform(.030, .062), pick.uniform(8, 26), a + math.pi / 2, 200 + k)
    # Snow lying on the back of the lower step
    lamp('SUN', (-5, 3.5, 6), 1.7, (.62, .79, 1), .05)
    lamp('AREA', (1.2, -5.0, 3.8), 46, (.72, .86, 1), 2.4, at=(.2, 0, .3))
    lamp('AREA', (3.6, 2.6, 2.6), 60, (.55, .78, 1), 1.6, at=(0, 0, .2))
    lamp('POINT', (0, 0, .55), 9, (1, 1, 1), .5, group="glow")
    for x in (-2.0, 2.0): lamp('POINT', (x, 1.45, .25), 20, (1, 1, 1), .25, group="glow")
    lamp('AREA', (0, 4.5, 3.4), 90, (1, 1, 1), 3.5, at=(0, 0, 0), group="glow")

try:
    reset()
    {"land": land, "ledge": ledge}[PART]()
    log("built")
    shoot(PART)
    log("DONE")
except Exception:
    log(traceback.format_exc()); log("FAILED")
LOG.close()
