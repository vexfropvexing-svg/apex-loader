# Builds the Apex Mods art. Run hidden with Blender:  blender-launcher -b --factory-startup -P build_art.py -- <out folder> all | <model names>
# Writes models.bin (the meshes) and one cut-out picture per model for the menu.
import bpy, bmesh, gzip, math, os, struct, sys, traceback
import numpy as np
from mathutils import Vector, Matrix, Euler
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import kit

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
JOB = args[1] if len(args) > 1 else "all"
ONLY = [a for a in args[1:] if a != "all"]
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{JOB}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()

def rgb(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

# ---------------------------------------------------------------- modelling helpers
# Models face +Y, feet at z = 0. Every piece belongs to one moving part.
class Model:
    def __init__(self, name, title):
        self.name, self.title, self.parts, self.colors = name, title, {}, []
    def part(self, name, pivot):
        self.parts[name] = dict(pivot=Vector(pivot), objs=[])
        self.cur = name
        return self
    def color(self, h):
        if h not in self.colors: self.colors.append(h)
        return self.colors.index(h)
    def add(self, bm, color, smooth=True, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
        m = Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
        bm.transform(m)
        if m.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        for f in bm.faces: f.smooth = smooth
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me); bm.free()
        self.parts[self.cur]["objs"].append((me, self.color(color)))
    def ball(self, c, loc, r, rot=(0, 0, 0), seg=16, rings=10):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
        self.add(bm, c, True, loc, rot, r if isinstance(r, tuple) else (r, r, r))
    def box(self, c, loc, size, rot=(0, 0, 0), bevel=0.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=size, verts=bm.verts)
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', profile=0.5)
        self.add(bm, c, False, loc, rot)
    def tube(self, c, pts, radii, seg=10, squash=1.0, cap=True):
        """A smooth round tube through points, one radius per point."""
        bm = bmesh.new(); rings = []
        pts = [Vector(p) for p in pts]
        if not isinstance(radii, (list, tuple)): radii = [radii] * len(pts)
        side = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None: side = d.orthogonal().normalized()
            side = (side - d * side.dot(d)).normalized()
            up = d.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(a) + up * math.sin(a) * squash) * max(radii[i], 1e-4))
                          for a in [2 * math.pi * k / seg for k in range(seg)]])
        for a, b in zip(rings, rings[1:]):
            for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
        if cap: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, c)
    def lathe(self, c, profile, loc=(0, 0, 0), rot=(0, 0, 0), seg=24, scale=(1, 1, 1), smooth=True, wave=0.0, waves=0):
        """Spins a (radius, height) outline around z. wave ruffles the edge, for skirts and tutus."""
        bm = bmesh.new(); rings = []
        rmax = max(r for r, _ in profile)
        for r, z in profile:
            rings.append([bm.verts.new((max(r, 1e-4) * math.cos(a), max(r, 1e-4) * math.sin(a),
                          z + (wave * math.sin(a * waves) * (r / rmax) ** 2 if waves else 0)))
                          for a in [2 * math.pi * k / seg for k in range(seg)]])
        for a, b in zip(rings, rings[1:]):
            for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
        bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-4)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, c, smooth, loc, rot, scale)
    def plate(self, c, outline, thick, loc=(0, 0, 0), rot=(0, 0, 0)):
        """A flat outline in x/z with thickness along y (fins, wings, bangs)."""
        bm = bmesh.new()
        a = [bm.verts.new((x, -thick / 2, z)) for x, z in outline]
        b = [bm.verts.new((x, thick / 2, z)) for x, z in outline]
        n = len(outline)
        bm.faces.new(a); bm.faces.new(b[::-1])
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, c, False, loc, rot)
    def eye(self, loc, r, iris=None, look=(0, 0), white="F7F4EA", dark="15120F", tall=1.0, face=(0, 1, 0)):
        self.ball(white, loc, (r, r * .45, r * tall))
        y = loc[1] + r * .30
        if iris: self.ball(iris, (loc[0] + look[0], y, loc[2] + look[1]), (r * .68, r * .30, r * .72 * tall))
        self.ball(dark, (loc[0] + look[0], y + r * .10, loc[2] + look[1]), (r * .40, r * .27, r * .44 * tall))
        self.ball("FFFFFF", (loc[0] + look[0] - r * .2, y + r * .33, loc[2] + look[1] + r * .24 * tall), r * .13, seg=8, rings=6)

def legs(m, x, top, color, r, shoe, foot=(.10, .19, .07), bare=False):
    for s, n in ((-1, "legL"), (1, "legR")):
        m.part(n, (s * x, 0, top))
        m.tube(color, [(s * x, 0, top), (s * x, .015, top * .5), (s * x, 0, .07)], [r, r * .92, r * .85])
        m.ball(shoe, (s * x, .07, foot[2]), foot)
        if bare:
            for k in range(4): m.ball(shoe, (s * x + (k - 1.5) * .045, .07 + foot[1] * .92, .035), (.027, .045, .03), seg=8, rings=6)

# ---------------------------------------------------------------- the models (all original characters)
def clock():
    m = Model("clock", "WAKEY WAKEY")
    red, dred, cream, brass, dark, steel, slip = "E4572E", "A93A1E", "FFF4DC", "E0B04A", "2A2320", "8E979E", "6C5BA8"
    m.part("body", (0, 0, .62))
    m.lathe(red, [(0, -.17), (.38, -.17), (.44, -.11), (.44, .10), (.39, .16), (0, .16)], (0, 0, 1.05), (-90, 0, 0), seg=36)
    m.lathe(brass, [(.35, .155), (.40, .155), (.40, .185), (.35, .185)], (0, 0, 1.05), (-90, 0, 0), seg=36)
    m.lathe(cream, [(0, .155), (.355, .155), (.355, .168), (0, .170)], (0, 0, 1.05), (-90, 0, 0), seg=36)
    for k in range(12):
        a = math.radians(k * 30); big = k % 3 == 0
        m.box(dark, (math.sin(a) * .305, .175, 1.05 + math.cos(a) * .305), (.030 if big else .016, .012, .062 if big else .036), (0, k * 30, 0))
    for s in (-1, 1):
        m.eye((s * .115, .185, 1.135), .085, "3C8D6E", (-s * .012, .0))
        m.tube(dark, [(s * .20, .20, 1.255), (s * .12, .23, 1.265), (s * .045, .23, 1.215)], [.010, .020, .012], seg=8)
        m.tube(dark, [(0, .195, 1.005), (s * .10, .205, .985), (s * .215, .195, .925)], [.026, .024, .004], seg=8)
        m.ball(brass, (s * .24, 0, 1.52), (.165, .165, .120), (0, s * 28, 0), seg=20, rings=12)
        m.tube(steel, [(s * .20, 0, 1.40), (s * .235, 0, 1.50)], .022, seg=8)
        m.ball(dred, (s * .30, 0, 1.635), .030, seg=10, rings=8)
    m.ball(brass, (0, .200, 1.005), .032, seg=12, rings=8)
    m.ball("5A1F1A", (0, .180, .885), (.070, .020, .045), seg=14, rings=8)
    m.tube(steel, [(0, 0, 1.46), (0, 0, 1.66)], .016, seg=8)
    m.box(steel, (0, 0, 1.67), (.15, .05, .055), (0, 0, 0), .012)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .42, 0, 1.08))
        m.tube(dred, [(s * .41, 0, 1.08), (s * .58, .03, .95), (s * .62, .14, .84)], [.045, .038, .036])
        m.ball(cream, (s * .625, .17, .82), .062, seg=14, rings=10)
        if s == 1:
            m.tube(dark, [(.625, .17, .76), (.635, .20, 1.10)], .026, seg=10)
            m.lathe(steel, [(0, -.022), (.185, -.022), (.215, .035), (.200, .035), (.175, -.004), (0, -.004)], (.645, .225, 1.31), (-84, 0, 0), seg=28)
    legs(m, .15, .66, dred, .046, slip, (.095, .18, .070))
    return m

def idol():
    m = Model("idol", "JUNI VOLT")
    skin, hair, hair2, coat, navy, white, violet, gold = "C98F6B", "F2704E", "C94E36", "FFC93C", "27305A", "F6F3EC", "7A4FD0", "FFE48A"
    m.part("body", (0, 0, .72))
    m.lathe(navy, [(0, .66), (.165, .67), (.175, .76), (.150, .84), (0, .85)], scale=(1, .78, 1))
    m.lathe(coat, [(0, .82), (.205, .82), (.235, .87), (.225, .94), (.240, 1.00), (.222, 1.07), (.200, 1.14), (.110, 1.20), (0, 1.21)], scale=(1, .76, 1), seg=28)
    m.lathe(white, [(.10, 1.165), (.150, 1.165), (.165, 1.205), (.140, 1.245), (.095, 1.235)], scale=(1, .85, 1), seg=24)
    m.box(violet, (0, .172, 1.00), (.024, .020, .30), (0, 0, 0), .006)
    m.plate(violet, [(.0, .055), (-.030, -.005), (-.004, -.005), (-.014, -.060), (.030, .010), (.004, .010)], .014, (.110, .175, 1.055), (0, 0, -14))
    m.tube(skin, [(0, 0, 1.17), (0, 0, 1.28)], .048)
    m.part("head", (0, 0, 1.24))
    m.ball(skin, (0, .01, 1.48), (.240, .225, .238), seg=24, rings=16)
    m.lathe(hair, [(0, 1.765), (.14, 1.750), (.240, 1.66), (.285, 1.52), (.300, 1.38), (.270, 1.315), (.215, 1.33)], loc=(0, -.045, 0), scale=(1, .93, 1), seg=28)
    m.ball(hair, (.02, -.06, 1.865), (.135, .130, .120), seg=18, rings=12)
    m.tube(violet, [(.02, -.06, 1.755), (.02, -.06, 1.785)], .092, seg=18)
    m.tube(hair2, [(-.07, .03, 1.865), (.03, .070, 1.895), (.12, .0, 1.850)], [.004, .018, .004], seg=8)
    m.tube(hair, [(.14, .13, 1.71), (-.02, .232, 1.665), (-.17, .196, 1.575), (-.235, .115, 1.46)], [.050, .078, .070, .006], seg=10, squash=.5)
    m.tube(hair, [(.12, .13, 1.71), (.18, .185, 1.63), (.235, .125, 1.50)], [.045, .055, .005], seg=8, squash=.5)
    for s in (-1, 1):
        m.eye((s * .092, .202, 1.460), .050, violet, (0, 0), tall=1.25)
        m.tube(hair2, [(s * .145, .195, 1.548), (s * .095, .228, 1.560), (s * .045, .235, 1.548)], [.005, .010, .005], seg=6)
        m.ball("E0785E", (s * .145, .175, 1.395), (.030, .012, .015), seg=10, rings=6)
        m.box(gold, (s * .278, .02, 1.335), (.030, .030, .030), (0, 45, 0), .004)
    m.tube("8E3B34", [(-.045, .226, 1.375), (0, .236, 1.352), (.055, .222, 1.385)], [.005, .015, .005], seg=8)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .19, 0, 1.12))
        m.tube(coat, [(s * .175, 0, 1.12), (s * .285, .01, 1.01), (s * .325, .05, .885)], [.072, .080, .070], seg=14)
        m.tube(white, [(s * .323, .048, .895), (s * .330, .056, .862)], .074, seg=14)
        m.ball(skin, (s * .338, .072, .820), (.040, .044, .048), seg=12, rings=8)
        if s == 1:
            m.tube(navy, [(.338, .095, .77), (.342, .165, .94)], [.020, .028], seg=10)
            m.ball(gold, (.343, .185, .985), .050, seg=14, rings=10)
    for s, n in ((-1, "legL"), (1, "legR")):
        m.part(n, (s * .085, 0, .70))
        m.tube(navy, [(s * .085, 0, .72), (s * .095, 0, .56)], [.088, .092], seg=14)
        m.tube(skin, [(s * .095, 0, .58), (s * .095, 0, .28)], [.060, .050], seg=12)
        m.tube(white, [(s * .095, 0, .33), (s * .095, 0, .08)], [.080, .072], seg=14)
        m.ball(white, (s * .095, .055, .085), (.082, .145, .070), seg=16, rings=10)
        m.box(violet, (s * .095, .045, .026), (.165, .300, .052), (0, 0, 0), .018)
        for z in (.17, .24): m.tube(violet, [(s * .095, 0, z - .008), (s * .095, 0, z + .008)], .082, seg=14)
    return m

def pigeon():
    m = Model("pigeon", "PIGEON BOSS")
    grey, lgrey, dgrey, teal, plum, beak, gold, boot, sole = "8C96A3", "B9C1CA", "4B5360", "2F8F7A", "7B4C8C", "D98E4A", "F2C230", "8A4B27", "3A2417"
    m.part("body", (0, 0, .62))
    m.ball(grey, (0, -.06, .93), (.335, .450, .350), (14, 0, 0), seg=24, rings=16)
    m.ball(lgrey, (0, .13, .87), (.265, .280, .275), seg=20, rings=12)
    for k, x in enumerate((-.12, 0, .12)): m.plate(dgrey, [(-.06, 0), (.06, 0), (.075, .44), (-.075, .44)], .028, (x * .6, -.42, .90), (68, 0, -x * 130))
    m.part("head", (0, .12, 1.12))
    m.tube(plum, [(0, .10, 1.06), (0, .125, 1.22)], [.225, .172], seg=20)
    m.tube(teal, [(0, .125, 1.20), (0, .13, 1.36)], [.178, .150], seg=20)
    m.ball(grey, (0, .15, 1.49), (.185, .195, .180), seg=22, rings=14)
    m.tube(gold, [(math.sin(a) * .205, .125 + math.cos(a) * .200, 1.165 - .055 * math.cos(a)) for a in [math.radians(20 * k) for k in range(19)]], .024, seg=8)
    m.lathe(gold, [(0, -.016), (.070, -.016), (.070, .016), (0, .016)], (0, .345, 1.045), (-90, 0, 0), seg=20)
    m.box(boot, (0, .366, 1.045), (.020, .010, .070), (0, 0, 0))
    m.tube(beak, [(0, .31, 1.475), (0, .40, 1.455), (0, .465, 1.415)], [.050, .036, .004], seg=10)
    m.ball("F1EDE4", (0, .335, 1.510), (.044, .030, .026), seg=10, rings=8)
    m.box("14161B", (0, .318, 1.552), (.30, .030, .024), (0, 0, 0), .006)
    for s in (-1, 1):
        m.box("14161B", (s * .088, .322, 1.520), (.135, .034, .082), (0, 0, -s * 14), .014)
        m.box("FFFFFF", (s * .088 - .030, .341, 1.535), (.030, .006, .014), (0, 30, 0))
        m.box("14161B", (s * .175, .215, 1.550), (.016, .220, .020), (0, 0, 0))
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .29, .04, 1.06))
        m.ball(dgrey, (s * .345, -.08, .92), (.065, .330, .215), (20, 0, s * 8), seg=18, rings=10)
        for k in range(2): m.ball(lgrey, (s * .392, -.10 - k * .10, .955 - k * .075), (.026, .170, .028), (24, 0, s * 8), seg=12, rings=6)
    for s, n in ((-1, "legL"), (1, "legR")):
        m.part(n, (s * .13, 0, .64))
        m.tube(beak, [(s * .13, 0, .66), (s * .13, 0, .34)], .036, seg=10)
        m.tube(boot, [(s * .13, 0, .42), (s * .13, 0, .26), (s * .13, .005, .09)], [.098, .076, .070], seg=16)
        m.tube(gold, [(s * .13, 0, .405), (s * .13, 0, .428)], .101, seg=16)
        m.tube(boot, [(s * .13, -.02, .085), (s * .13, .12, .080), (s * .13, .235, .095)], [.075, .070, .018], seg=14)
        m.box(sole, (s * .13, -.045, .025), (.105, .085, .050), (0, 0, 0), .008)
        m.box(sole, (s * .13, .110, .020), (.110, .190, .022), (0, 0, 0), .008)
    return m

def toaster():
    m = Model("toaster", "DISCO TOASTER")
    mint, dmint, chrome, dark, bread, crust, pink, purple = "7FD6B8", "4FA58A", "C9D1D6", "23282D", "F0CE92", "A8672F", "FF5FA2", "7D4BD6"
    m.part("body", (0, 0, .70))
    m.box(mint, (0, 0, 1.02), (.78, .46, .60), (0, 0, 0), .085)
    m.box(chrome, (0, 0, .735), (.72, .42, .070), (0, 0, 0), .020)
    m.box(chrome, (0, 0, 1.315), (.62, .34, .022), (0, 0, 0), .008)
    for y in (-.08, .08): m.box(dark, (0, y, 1.324), (.52, .085, .012))
    m.box(dark, (.395, .03, 1.03), (.012, .040, .32))
    m.box(chrome, (.430, .03, 1.13), (.075, .110, .050), (0, 0, 0), .014)
    for s in (-1, 1):
        m.eye((s * .150, .232, 1.115), .082, pink, (0, 0))
        m.ball(pink, (s * .270, .228, .985), (.046, .012, .026), seg=12, rings=6)
        m.ball(dmint, (s * .150, .236, 1.180), (.094, .036, .044), seg=16, rings=8)
    m.tube(dark, [(-.115, .232, .965), (-.055, .242, .905), (.055, .242, .905), (.115, .232, .965)], [.008, .030, .030, .008], seg=10)
    m.box("FFFFFF", (0, .264, .920), (.105, .012, .026), (0, 0, 0), .004)
    m.lathe(chrome, [(0, -.02), (.034, -.02), (.034, .02), (0, .02)], (-.29, .235, .845), (-90, 0, 0), seg=14)
    m.lathe(pink, [(0, -.02), (.034, -.02), (.034, .02), (0, .02)], (.29, .235, .845), (-90, 0, 0), seg=14)
    m.part("head", (0, 0, 1.28))
    for y, z, t in ((.08, 1.46, 5), (-.08, 1.42, -7)):
        m.plate(crust, [(-.215, -.20), (.215, -.20), (.215, .08), (.245, .13), (.200, .20), (-.200, .20), (-.245, .13), (-.215, .08)], .060, (0, y, z), (0, t, 0))
        m.plate(bread, [(-.185, -.19), (.185, -.19), (.185, .07), (.208, .12), (.175, .172), (-.175, .172), (-.208, .12), (-.185, .07)], .070, (0, y, z), (0, t, 0))
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .39, 0, 1.04))
        pts = [(s * .39, 0, 1.04), (s * .55, .03, .98), (s * .62, .06, 1.12), (s * .66, .08, 1.30)] if s == 1 else [(s * .39, 0, 1.04), (s * .54, .03, .94), (s * .60, .08, .78)]
        m.tube(chrome, pts, .032, seg=10)
        e = pts[-1]; m.ball("FFFFFF", (e[0], e[1], e[2]), (.066, .056, .066), seg=14, rings=10)
        if s == 1: m.tube("FFFFFF", [(e[0], e[1], e[2] + .03), (e[0] + .02, e[1], e[2] + .145)], [.024, .020], seg=8)
    for s, n in ((-1, "legL"), (1, "legR")):
        m.part(n, (s * .17, 0, .72))
        m.tube(purple, [(s * .17, 0, .74), (s * .17, .0, .46), (s * .175, 0, .20)], [.075, .066, .135], seg=16)
        m.ball(pink, (s * .175, .055, .175), (.085, .150, .060), seg=16, rings=8)
        m.box(chrome, (s * .175, .045, .070), (.165, .290, .140), (0, 0, 0), .022)
        m.box(pink, (s * .175, .045, .070), (.172, .297, .034), (0, 0, 0), .006)
    return m

def cactus():
    m = Model("cactus", "GYM CACTUS")
    green, dgreen, spine, band, white, iron, flower, short = "4FA05A", "357A43", "F3F0C8", "E23D4B", "F5F5F0", "3A3F46", "FF7DB0", "2C5FD0"
    m.part("body", (0, 0, .58))
    m.lathe(green, [(0, .52), (.16, .53), (.215, .62), (.245, .85), (.330, 1.08), (.345, 1.24), (.285, 1.38), (.240, 1.50), (.235, 1.70), (.190, 1.86), (.100, 1.945), (0, 1.96)], seg=28)
    for k in range(10):
        a = math.radians(k * 36 + 18); d = Vector((math.cos(a), math.sin(a), 0))
        if d.y > .75: continue
        m.tube(dgreen, [d * .218 + Vector((0, 0, .64)), d * .328 + Vector((0, 0, 1.08)), d * .338 + Vector((0, 0, 1.24)), d * .236 + Vector((0, 0, 1.50)), d * .230 + Vector((0, 0, 1.70)), d * .11 + Vector((0, 0, 1.93))], [.006, .018, .018, .016, .016, .005], seg=6)
    for a, z, r in ((20, .80, .238), (160, .92, .270), (70, .74, .232), (110, .84, .243), (200, 1.15, .336), (340, 1.20, .342), (250, 1.0, .300), (290, 1.65, .236), (230, 1.6, .236), (10, 1.42, .265), (172, 1.44, .258)):
        q = math.radians(a); d = Vector((math.cos(q), math.sin(q), 0)); b = d * (r - .01) + Vector((0, 0, z))
        for dz in (-.03, 0, .03): m.tube(spine, [b, b + d * .065 + Vector((0, 0, dz))], [.006, .001], seg=5)
    for s in (-1, 1):
        m.ball(green, (s * .135, .225, 1.185), (.150, .115, .105), seg=18, rings=10)
        m.eye((s * .088, .205, 1.625), .062, None, (-s * .006, -.004))
        m.tube(dgreen, [(s * .160, .185, 1.700), (s * .085, .245, 1.690), (s * .025, .250, 1.655)], [.014, .026, .016], seg=8)
        for k in range(2): m.ball(dgreen, (s * .062, .243 - k * .006, .960 - k * .115), (.052, .020, .045), seg=12, rings=8)
    m.lathe(band, [(.232, 1.735), (.243, 1.735), (.236, 1.800), (.222, 1.800)], seg=28)
    m.tube(band, [(0, -.225, 1.765), (.05, -.30, 1.70), (.03, -.33, 1.60)], [.022, .030, .010], seg=8, squash=.4)
    m.tube(white, [(-.070, .232, 1.510), (0, .250, 1.495), (.070, .232, 1.510)], [.010, .026, .010], seg=8)
    for k in range(5): m.ball(flower, (.10 + math.cos(k * 1.2566) * .052, -.02 + math.sin(k * 1.2566) * .052, 1.945), (.036, .036, .020), seg=10, rings=6)
    m.ball("FFD84A", (.10, -.02, 1.955), .028, seg=10, rings=6)
    m.lathe(short, [(0, .50), (.190, .51), (.226, .60), (.232, .70), (.222, .705), (0, .70)], seg=28)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .32, 0, 1.24))
        m.tube(green, [(s * .28, 0, 1.24), (s * .43, .01, 1.27), (s * .57, .04, 1.17), (s * .60, .12, 1.32), (s * .585, .15, 1.46)], [.110, .118, .098, .105, .062], seg=16)
        m.ball(green, (s * .47, .035, 1.345), (.095, .080, .070), seg=14, rings=10)
        m.ball(dgreen, (s * .585, .16, 1.50), (.066, .066, .062), seg=14, rings=10)
        if s == 1:
            m.tube("AEB6BD", [(.585, -.12, 1.535), (.585, .44, 1.535)], .020, seg=10)
            for y in (-.13, .45):
                for k, r in ((0, .125), (1, .095)):
                    q = y + (k * .055 if y > 0 else -k * .055)
                    m.tube(iron, [(.585, q - .024, 1.535), (.585, q + .024, 1.535)], r, seg=18)
    legs(m, .11, .56, green, .082, white, (.092, .165, .072))
    return m

def onion():
    m = Model("onion", "SAD ONION")
    skin, line, pale, sprout, dsprout, tear, sock = "C46A9B", "8F3F6D", "F3DDE8", "7FBF4D", "5A9436", "66C3F0", "F0EAD8"
    m.part("body", (0, 0, .40))
    prof = [(0, .34), (.16, .35), (.33, .46), (.430, .66), (.440, .84), (.370, 1.03), (.230, 1.17), (.115, 1.27), (.075, 1.38), (0, 1.40)]
    m.lathe(skin, prof, seg=32)
    for k in range(12):
        a = math.radians(k * 30 + 15); d = Vector((math.cos(a), math.sin(a), 0))
        if d.y > .80: continue
        m.tube(line, [d * (r + .001) + Vector((0, 0, z)) for r, z in prof[1:-1]], [.003, .008, .011, .011, .010, .008, .006, .003], seg=6)
    m.ball(pale, (0, .215, .775), (.290, .235, .235), seg=24, rings=14)
    for s in (-1, 1):
        m.eye((s * .118, .425, .850), .088, "4A7FC4", (s * .004, -.018), tall=1.12)
        m.tube(line, [(s * .220, .375, .955), (s * .135, .435, .995), (s * .050, .445, 1.030)], [.010, .018, .010], seg=8)
        m.ball(tear, (s * .140, .468, .742), (.036, .020, .058), seg=12, rings=8)
        m.ball(tear, (s * .168, .440, .635), (.026, .018, .042), seg=12, rings=8)
    m.tube("7A2E4C", [(-.085, .425, .640), (0, .452, .685), (.085, .425, .640)], [.008, .022, .008], seg=8)
    for a, l, w in ((10, .50, .034), (95, .40, .030), (170, .56, .036), (250, .44, .030), (320, .36, .028)):
        q = math.radians(a); d = Vector((math.cos(q), math.sin(q), 0))
        m.tube(sprout if a % 20 else dsprout, [d * .030 + Vector((0, 0, 1.34)), d * .075 + Vector((0, 0, 1.34 + l * .55)), d * .200 + Vector((0, 0, 1.34 + l * .92)), d * .300 + Vector((0, 0, 1.34 + l * .80))], [w, w * .95, w * .7, .003], seg=8)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .42, .02, .78))
        m.tube(line, [(s * .41, .02, .78), (s * .53, .07, .66), (s * .55, .15, .55)], [.038, .032, .030])
        m.ball(pale, (s * .552, .175, .525), .056, seg=14, rings=10)
        if s == 1: m.plate("FFFFFF", [(-.085, -.11), (.055, -.125), (.090, .035), (.030, .010), (-.030, .060), (-.075, .020)], .014, (.560, .235, .440), (0, 0, 12))
    legs(m, .15, .42, line, .044, sock, (.090, .155, .062))
    return m

def wizard():
    m = Model("wizard", "CONE WIZARD")
    orange, white, robe, drobe, skin, beard, wood, black = "FF7A1F", "F7F7F2", "3E4A9E", "2B3474", "EFC2A0", "E4E6EA", "7A5230", "1E2126"
    m.part("body", (0, 0, .55))
    m.lathe(robe, [(0, .16), (.330, .16), (.345, .19), (.285, .50), (.225, .82), (.215, 1.00), (.120, 1.12), (0, 1.13)], seg=30, wave=.012, waves=9)
    m.lathe("FFD23E", [(.336, .165), (.352, .175), (.348, .215), (.330, .215)], seg=30)
    m.lathe(wood, [(.232, .725), (.248, .725), (.240, .785), (.226, .785)], seg=28)
    m.box("FFD23E", (0, .245, .755), (.090, .024, .075), (0, 0, 0), .010)
    for x, z, r in ((-.17, .42, .034), (.14, .54, .028), (.18, .32, .036), (-.09, .28, .024)):
        y = math.sqrt(max(0, (.36 - z * .165) ** 2 - x * x)) - .004
        m.plate("FFD23E", [(math.sin(k * math.pi / 5) * r * (1 if k % 2 == 0 else .45), math.cos(k * math.pi / 5) * r * (1 if k % 2 == 0 else .45)) for k in range(10)], .020, (x, y, z), (0, 0, -math.degrees(math.atan2(x, y))))
    m.part("head", (0, 0, 1.12))
    m.ball(skin, (0, .02, 1.30), (.205, .195, .200), seg=24, rings=16)
    m.box(orange, (0, 0, 1.435), (.62, .62, .045), (0, 0, 0), .016)
    m.lathe(orange, [(0, 1.45), (.225, 1.45), (.050, 2.12), (.034, 2.14), (0, 2.14)], seg=28)
    for z0, z1 in ((1.60, 1.72), (1.86, 1.95)):
        r = lambda z: .225 - (z - 1.45) * .2612 + .005
        m.lathe(white, [(r(z0) - .02, z0), (r(z0), z0), (r(z1), z1), (r(z1) - .02, z1)], seg=28)
    for s in (-1, 1):
        m.eye((s * .078, .190, 1.330), .046, "3B8EDB", (0, 0))
        m.tube(beard, [(s * .150, .170, 1.392), (s * .085, .222, 1.408), (s * .025, .222, 1.380)], [.012, .024, .014], seg=8)
        m.tube(beard, [(0, .232, 1.245), (s * .085, .230, 1.225), (s * .170, .190, 1.255)], [.030, .030, .004], seg=8)
    m.tube(beard, [(0, .115, 1.235), (0, .195, 1.08), (0, .245, .92), (0, .262, .74)], [.165, .150, .095, .006], seg=16, squash=.62)
    m.ball(skin, (0, .232, 1.285), (.036, .044, .036), seg=12, rings=8)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .19, 0, 1.03))
        m.tube(robe, [(s * .165, 0, 1.03), (s * .325, .04, .92), (s * .420, .12, .84)], [.066, .078, .105], seg=14)
        m.tube(drobe, [(s * .412, .113, .846), (s * .424, .124, .836)], .108, seg=14)
        m.ball(skin, (s * .452, .155, .815), .050, seg=12, rings=8)
        if s == 1:
            m.tube(wood, [(.462, .165, .10), (.462, .165, 1.36)], .024, seg=10)
            m.box(black, (.462, .165, 1.50), (.130, .110, .340), (0, 0, 0), .022)
            for z, c in ((1.605, "FF3B30"), (1.500, "FFC400"), (1.395, "35D04F")): m.ball(c, (.462, .220, z), (.042, .022, .042), seg=14, rings=8)
    legs(m, .12, .30, drobe, .060, black, (.090, .175, .062))
    return m

MODELS = [clock, idol, pigeon, toaster, cactus, onion, wizard]
# ---------------------------------------------------------------- export and pictures
def corners(me):
    """Unique (position, normal) corners and triangles, already in Unity's axes."""
    me.calc_loop_triangles()
    normals = me.corner_normals
    seen, verts, tris = {}, [], []
    for t in me.loop_triangles:
        ids = []
        for li in t.loops:
            p = me.vertices[me.loops[li].vertex_index].co; n = normals[li].vector
            key = (round(p.x, 5), round(p.y, 5), round(p.z, 5), round(n.x, 3), round(n.y, 3), round(n.z, 3))
            if key not in seen:
                seen[key] = len(verts); verts.append((p.x, p.z, p.y, n.x, n.z, n.y))
            ids.append(seen[key])
        tris += [ids[0], ids[2], ids[1]]
    return verts, tris

def text(s): b = s.encode(); return struct.pack("<i", len(b)) + b

def export(models):
    out = [struct.pack("<i", len(models))]
    for m in models:
        total = 0
        body = [text(m.name), text(m.title), struct.pack("<i", len(m.colors))]
        for c in m.colors: body.append(bytes(int(c[i:i + 2], 16) for i in (0, 2, 4)))
        body.append(struct.pack("<i", len(m.parts)))
        for name, p in m.parts.items():
            V, T, C = [], [], []
            for me, c in p["objs"]:
                v, t = corners(me); T += [i + len(V) for i in t]; V += v; C += [c] * len(v)
            pv = p["pivot"]; arr = np.array(V, dtype="<f4"); arr[:, 0:3] -= (pv.x, pv.z, pv.y)
            body += [text(name), struct.pack("<3f", pv.x, pv.z, pv.y), struct.pack("<ii", len(V), len(T)), arr.tobytes(),
                     np.array(C, dtype=np.uint8).tobytes(), np.array(T, dtype="<i4").tobytes()]
            total += len(T) // 3
        m.view, m.zoom = (.50, 1, .16), 1.04; kit.save_png(os.path.join(OUT, m.name + ".png"), kit.cut(kit.render(m, 256, OUT, 20)))
        out += body
        log(f"{m.name}: {total} triangles, {len(m.parts)} parts, {len(m.colors)} colors")
    with gzip.open(os.path.join(OUT, "models.bin"), "wb", 6) as f: f.write(b"".join(out))

try:
    chosen = [f() for f in MODELS if not ONLY or f.__name__ in ONLY]
    if chosen: export(chosen)
    log("DONE")
except Exception:
    log(traceback.format_exc()); log("FAILED")
LOG.close()
