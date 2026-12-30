# One small 3D picture for every mod in the Apex Mods menu. All designs are our own.
# Run hidden:  blender-launcher -b --factory-startup -P build_icons.py -- <out folder> <job name> <picture size> <part/parts> [icon names]
import bpy, bmesh, math, os, random, sys, traceback
import numpy as np
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT, JOB, SIZE, SHARE, ONLY = args[0], args[1], int(args[2]), args[3], args[4:]
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{JOB}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()

ICONS = {}
def icon(view=None):
    def keep(f): ICONS[f.__name__] = (f, view); return f
    return keep
FLAT = (.34, 1, .16)
GOLD, GOLD2, STEEL, WOOD = "FFC22E^", "FFDF7A^", "B4BECC^", "A8713F"
RED, BLUE, ICE, GREEN, PURPLE, ORANGE, WHITE, DARK, PINK, YELLOW = "EE4455", "3F95F5", "8FE3FF", "56CF6A", "9A68FF", "FF962A", "F5F8FC", "252E3D", "FF78B0", "FFD23E"

def star(n, R, r, turn=0.0): return [(math.sin(k * math.pi / n + turn) * (R if k % 2 == 0 else r), math.cos(k * math.pi / n + turn) * (R if k % 2 == 0 else r)) for k in range(2 * n)]
def disc(R, n=36): return [(math.cos(2 * math.pi * k / n) * R, math.sin(2 * math.pi * k / n) * R) for k in range(n)]
def slab(w, h, r, n=6):
    out = []
    for cx, cz, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        out += [(cx + math.cos(math.radians(a0 + 90 * k / n)) * r, cz + math.sin(math.radians(a0 + 90 * k / n)) * r) for k in range(n + 1)]
    return out
def heart_pts(s, n=40): return [(s * .062 * 16 * math.sin(t) ** 3, s * .062 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in [2 * math.pi * k / n for k in range(n)]]
def puffy(m, c, pts, thick, loc=(0, 0, 0), rot=(0, 0, 0), edge=.16, steps=4):
    """A flat outline with soft, pillow-like edges."""
    bm = bmesh.new(); n = len(pts); cx = sum(p[0] for p in pts) / n; cz = sum(p[1] for p in pts) / n; rings = []
    for j in range(-steps, steps + 1):
        a = j / steps * math.pi / 2; k = 1 - edge * (1 - math.cos(a)); rings.append([bm.verts.new((cx + (x - cx) * k, math.sin(a) * thick / 2, cz + (z - cz) * k)) for x, z in pts])
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); m.add(bm, c, True, loc, rot)
def dome(m, c, R, loc=(0, 0, 0), rot=(0, 0, 0), H=None, seg=30, paint=None, low=0.0):
    H = H or R; m.lathe(c, [(R * math.cos(a), low + H * math.sin(a)) for a in [math.radians(90 * k / 9) for k in range(10)]], loc, rot, seg=seg, paint=paint)
def flat(m, c, R, y, thick=.03, x=0, z=0, seg=36): m.lathe(c, [(0, -thick / 2), (R, -thick / 2), (R, thick / 2), (0, thick / 2)], (x, y, z), (90, 0, 0), seg=seg)
def pebbles(m, c, spots):
    for x, y, z, r in spots: m.ball(c, (x, y, z), r, seg=18, rings=12)

# ---------------------------------------------------------------- fighting
@icon(FLAT)
def skull(m):
    m.ball(WHITE, (0, 0, .14), (.44, .42, .40), seg=30, rings=20); m.box(WHITE, (0, .10, -.24), (.46, .44, .26), (0, 0, 0), .07)
    for s in (-1, 1): m.ball("2B2140", (s * .165, .335, .08), (.125, .11, .13)); m.ball("FF4A6A*3", (s * .165, .425, .075), .042); m.ball(WHITE, (s * .32, .16, -.06), (.12, .14, .10))
    m.ball("2B2140", (0, .41, -.075), (.045, .04, .065), seg=10, rings=8)
    for k in range(4): m.box("2B2140", (-.135 + k * .09, .325, -.27), (.014, .02, .15))
@icon()
def globe(m):
    m.ball("2F86E8", (0, 0, 0), .42, seg=36, rings=24)
    for x, y, z, a, b, c in ((-.14, .33, .14, .20, .12, .15), (.05, .37, .02, .10, .09, .20), (.22, .28, -.16, .13, .13, .12), (.10, .24, .30, .14, .12, .09), (-.24, .26, -.16, .10, .12, .08), (.36, .14, .12, .08, .16, .12)): m.ball(GREEN, (x, y, z), (a, b, c), seg=16, rings=12)
    m.ring("7FE4FF*2.2", .54, .018, (0, 0, 0), (24, 14, 0), seg=52, side=8)
@icon()
def bomb(m):
    m.ball("2B3242", (0, 0, 0), .42, seg=32, rings=22); m.lathe("49546A", [(0, 0), (.15, 0), (.15, .13), (0, .13)], (.20, 0, .34), (0, 30, 0), seg=22); m.ball("6D7C98", (-.15, .30, .18), (.09, .05, .07), (0, 0, 30))
    m.tube("E8D6AE", [(.27, 0, .46), (.36, 0, .60), (.50, 0, .64), (.60, 0, .56)], .026, 8); m.ball("FFB02E*4", (.61, 0, .55), .07, seg=12, rings=8)
    for a in around8(): m.tube("FFE06A*4", [(.61 + math.cos(a) * .08, 0, .55 + math.sin(a) * .08), (.61 + math.cos(a) * .17, 0, .55 + math.sin(a) * .17)], [.018, .003], 6)
def around8(n=8): return [2 * math.pi * k / n + .2 for k in range(n)]
BOLT = [(.10, .52), (-.30, -.06), (-.04, -.06), (-.16, -.54), (.30, .12), (.04, .12), (.22, .52)]
@icon(FLAT)
def bolt(m): puffy(m, "FFC21E*1.15", BOLT, .20, edge=.10); puffy(m, "FFF2A0*2", [(x * .55 + .01, z * .55) for x, z in BOLT], .225, edge=.10)
@icon(FLAT)
def arrow_up(m):
    a = [(0, .46), (-.40, .04), (-.17, .04), (-.17, -.16), (.17, -.16), (.17, .04), (.40, .04)]; puffy(m, GREEN, a, .20, edge=.12); puffy(m, "B9F7C0", slab(.34, .10, .04), .18, (0, 0, -.28), edge=.12); puffy(m, "8AE896", slab(.34, .07, .03), .16, (0, 0, -.42), edge=.12)
@icon()
def target(m):
    for k, (R, c) in enumerate(((.46, RED), (.355, WHITE), (.25, RED), (.145, WHITE), (.06, RED))): flat(m, c, R, k * .018, .07, seg=44)
    d = Vector((-.60, .42, .52)).normalized(); p = Vector((0, .06, 0)); e = p + d * .72; m.tube(WOOD, [p, e], .024, 8); s = d.cross(Vector((0, 1, 0))).normalized(); u = d.cross(s)
    for v in (s, -s, u, -u): bm = bmesh.new(); f = bm.faces.new([bm.verts.new(q) for q in (e - d * .20, e - d * .12 + v * .12, e + d * .06 + v * .12, e + d * .01)]); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.014); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, "4FB4FF", False)
@icon(FLAT)
def star_gold(m): puffy(m, "FFC22E", star(5, .52, .25), .26, edge=.30, steps=5); m.ball("FFF3C0", (-.10, .115, .16), (.07, .03, .05), (0, -30, 0))
@icon((.55, 1, .30))
def shots(m):
    for k, (x, z) in enumerate(((-.26, .20), (.02, -.02), (.30, -.24))):
        d = Vector((.62, 0, .30)).normalized(); p = Vector((x, k * .10, z)); m.tube("FF9A2E" if k % 2 == 0 else GOLD, [p - d * .20, p, p + d * .10, p + d * .20, p + d * .27], [.085, .085, .075, .045, .004], 16); m.tube("FFE06A~.45*2", [p - d * .20, p - d * .56], [.07, .004], 10)
@icon()
def bounce(m):
    m.ball(ORANGE, (.10, 0, .22), .27, seg=30, rings=20); m.ring(WHITE, .268, .022, (.10, 0, .22), (70, 20, 0), seg=40, side=8)
    pts = [(-.60 + .05 * k, 0, -.42 + .62 * abs(math.sin(k * .05 * math.pi / .42))) for k in range(13)]; m.tube("FFD9A0~.6*1.4", pts, [.012 + .0022 * k for k in range(13)], 8); m.lathe("5A6B86", [(0, 0), (.34, 0), (.34, .03), (0, .03)], (.0, 0, -.50), seg=30)
@icon((.8, 1, .25))
def rocket(m):
    r = (0, 32, 0); m.lathe(WHITE, [(0, -.30), (.13, -.30), (.17, -.10), (.165, .12), (.11, .30), (0, .30)], (0, 0, 0), r, seg=26); m.lathe(RED, [(.125, .265), (.085, .38), (.03, .48), (0, .50)], (0, 0, 0), r, seg=26); m.lathe("4A5670", [(0, -.36), (.10, -.36), (.12, -.29), (0, -.29)], (0, 0, 0), r, seg=20)
    q = Matrix.Rotation(math.radians(32), 3, 'Y')
    for a in (0, 120, 240):
        e = (q @ Matrix.Rotation(math.radians(a), 3, 'Z')).to_euler(); m.plate(RED, [(.13, -.06), (.31, -.28), (.31, -.42), (.11, -.28)], .035, (0, 0, 0), [math.degrees(v) for v in e])
    w = q @ Vector((.05, .155, .10)); m.ball("6FD8FF*1.2", w, .062, seg=16, rings=10); f = [q @ Vector((0, 0, z)) for z in (-.36, -.50, -.72)]; m.tube("FF7A1E~.75*2.4", f, [.095, .085, .004], 14); m.tube("FFE48A*3", [f[0], f[1]], [.055, .006], 12)
@icon()
def hourglass(m):
    m.lathe("CFEFFF~.35", [(.24, -.36), (.24, -.24), (.10, -.07), (.045, 0), (.10, .07), (.24, .24), (.24, .36)], seg=30); m.lathe("FFC65A", [(0, -.36), (.215, -.36), (.20, -.25), (.03, -.13), (0, -.12)], seg=26); m.lathe("FFC65A", [(0, .02), (.05, .03), (.15, .15), (.15, .17), (0, .17)], seg=26); m.tube("FFC65A", [(0, 0, .03), (0, 0, -.14)], .012, 6)
    for z in (-.41, .41): m.lathe(WOOD, [(0, -.045), (.31, -.045), (.33, 0), (.31, .045), (0, .045)], (0, 0, z), seg=30)
    for a in (.4, 1.97, 3.54, 5.11): m.tube("7A4A24", [(math.cos(a) * .275, math.sin(a) * .275, -.38), (math.cos(a) * .275, math.sin(a) * .275, .38)], .026, 8)
@icon()
def glove(m):
    m.ball(RED, (.02, .06, .12), (.32, .34, .30), seg=28, rings=18); m.ball(RED, (-.02, -.02, -.10), (.25, .26, .22), seg=24, rings=16); m.ball("D93545", (-.27, .16, .06), (.115, .19, .125), (0, 20, 10), seg=20, rings=14); m.tube("B8283A", [(-.17, .33, .14), (.03, .405, .10), (.24, .32, .13)], .014, 8)
    m.lathe(WHITE, [(0, -.42), (.20, -.42), (.215, -.26), (0, -.24)], seg=28); m.ring(RED, .212, .016, (0, 0, -.345), seg=32, side=8); m.ball("FFB4BC", (.12, .33, .26), (.07, .03, .05), (0, 30, 0))
@icon(FLAT)
def flame(m):
    for c, s, y, dz in (("FF5A1E*1.3", 1.0, 0, 0), ("FFA02A*1.7", .68, .055, -.085), ("FFF0A0*2.4", .36, .10, -.17)):
        puffy(m, c, [(x * s, z * s + dz) for x, z in ((0, -.46), (-.22, -.40), (-.35, -.20), (-.33, .02), (-.22, .20), (-.20, .04), (-.12, .10), (-.10, .34), (.02, .56), (.06, .32), (.20, .14), (.24, .26), (.34, .02), (.34, -.20), (.22, -.40))], .22, (0, y, 0), edge=.20)
@icon(FLAT)
def snowflake(m):
    for k in range(6):
        a = k * math.pi / 3; d = Vector((math.sin(a), 0, math.cos(a))); s = Vector((math.cos(a), 0, -math.sin(a))); m.tube("A9ECFF*1.25", [d * .04, d * .50], .040, 8)
        for t, l in ((.24, .13), (.38, .10)):
            for q in (-1, 1): m.tube("D9F7FF*1.3", [d * t, d * (t + l * .8) + s * l * q], [.030, .022], 7)
    m.ball("FFFFFF*1.5", (0, 0, 0), .075, seg=14, rings=10)
@icon()
def potion(m):
    m.lathe("D8F2FF~.30", [(0, -.40), (.18, -.39), (.33, -.26), (.36, -.08), (.28, .10), (.12, .20), (.11, .36), (.14, .38)], seg=34); m.lathe("5BE04A*1.1", [(0, -.375), (.17, -.365), (.305, -.25), (.335, -.08), (.31, .0), (0, .0)], seg=32); m.lathe(WOOD, [(0, .33), (.10, .33), (.115, .48), (0, .49)], seg=20); m.ring("D8F2FF", .125, .022, (0, 0, .36), seg=26, side=8)
    pebbles(m, "C6FFB0*1.4", ((-.10, .20, .02, .040), (.08, .24, .05, .030), (.02, .16, .10, .024))); m.ball("FFFFFF~.8", (-.19, .24, .02), (.035, .02, .09), (0, 30, 0))
@icon()
def drop(m):
    m.lathe("E8203C", [(0, -.44), (.18, -.41), (.31, -.27), (.33, -.10), (.25, .10), (.12, .32), (0, .54)], seg=34); m.ball("FFB8C0", (-.13, .25, -.10), (.045, .03, .11), (0, 24, 0))
SHIELD = [(0, .50), (.20, .44), (.42, .40), (.42, .04), (.34, -.20), (.18, -.40), (0, -.52), (-.18, -.40), (-.34, -.20), (-.42, .04), (-.42, .40), (-.20, .44)]
@icon()
def shield(m): puffy(m, "C3CDDC^", SHIELD, .18, edge=.10); puffy(m, BLUE, [(x * .80, z * .80) for x, z in SHIELD], .23, edge=.10); puffy(m, "F3FAFF", star(5, .24, .11), .28, (0, 0, .04), edge=.10)
@icon((.2, 1, .45))
def black_hole(m):
    m.ball("08060F", (0, 0, 0), .24, seg=30, rings=20)
    for R, r, c in ((.33, .030, "FFF0C0*3"), (.42, .042, "FF9A3A*2.2"), (.53, .036, "C04AFF*1.8"), (.62, .016, "6A5AFF*2")): m.ring(c, R, r, (0, 0, 0), (8, 14, 0), seg=60, side=8, squash=.35)
    m.ring("FFE6B0*3", .275, .014, (0, 0, 0), (90, 0, 0), seg=44, side=8)
@icon()
def tornado(m):
    for k in range(8): t = k / 7; m.ring(mix("7F93B2", "E6F0FA", t), .07 + .33 * t ** 1.2, .040 + .020 * t, (math.sin(k * 1.1) * .055, 0, -.46 + t * .86), (6 * math.sin(k), 8 * math.cos(k * 1.4), 0), seg=36, side=10)
    pebbles(m, WOOD, ((.40, .10, -.10, .045), (-.34, .16, .02, .035), (.24, .22, -.34, .030)))

# ---------------------------------------------------------------- moving
@icon(FLAT)
def bunny(m):
    m.ball(WHITE, (0, 0, -.12), (.34, .30, .30), seg=30, rings=20)
    for s in (-1, 1):
        m.ball(WHITE, (s * .15, -.02, .36), (.085, .06, .27), (0, s * 10, 0), seg=18, rings=14); m.ball("FFA8C4", (s * .152, .030, .36), (.045, .03, .20), (0, s * 10, 0), seg=14, rings=12); m.ball("2A2236", (s * .125, .275, -.06), (.042, .025, .058), seg=14, rings=10); m.ball("FFFFFF", (s * .125 - .012, .302, -.035), .013); m.ball("FFA8C4", (s * .215, .235, -.17), (.050, .02, .032), seg=12, rings=8)
        m.ball(WHITE, (s * .062, .285, -.185), (.070, .04, .055), seg=14, rings=10)
    m.ball("FF7AA0", (0, .325, -.135), (.034, .022, .025), seg=12, rings=8)
@icon((1.0, 1.0, .30))
def shoe(m):
    m.box(WHITE, (.02, 0, -.26), (.92, .34, .10), (0, 0, 0), .045); m.ball(RED, (.20, 0, -.10), (.28, .165, .155), seg=26, rings=18); m.ball(RED, (-.20, 0, -.02), (.24, .165, .25), seg=26, rings=18); m.ball(WHITE, (.37, 0, -.155), (.115, .15, .085), seg=20, rings=14); m.ring("FFB0B8", .125, .030, (-.22, 0, .20), (0, -12, 0), seg=26, side=8)
    for k in range(3): m.tube(WHITE, [(.02 + k * .085, -.09, .10 - k * .035), (.02 + k * .085, .09, .10 - k * .035)], .018, 7)
    for s in (-1, 1): m.tube("FFD23E", [(-.30, s * .150, -.12), (-.10, s * .170, -.10), (.10, s * .160, .00)], [.030, .026, .010], 8, .5)
    for k in range(3): m.feather("F2FAFF", (-.34, .10 + k * .075), 158 - k * 18, .34 - k * .04, .10, y=.12, bend=-18)
@icon()
def spring(m):
    n = 96; m.tube(STEEL, [(math.cos(k * .42) * .23, math.sin(k * .42) * .23, -.30 + .62 * k / n) for k in range(n + 1)], .036, 8); m.lathe(RED, [(0, -.045), (.33, -.045), (.35, 0), (.33, .045), (0, .045)], (0, 0, .38), seg=32); m.lathe("49546A", [(0, -.045), (.35, -.045), (.35, .045), (0, .045)], (0, 0, -.38), seg=32)
@icon(FLAT)
def cloud(m): pebbles(m, WHITE, ((-.30, 0, -.08, .20), (-.08, 0, .06, .27), (.20, 0, .02, .23), (.38, 0, -.10, .16), (.04, .08, -.12, .22), (-.16, .10, -.14, .17))); m.ball("DCEBFA", (.03, .02, -.24), (.42, .17, .10), seg=24, rings=12)
@icon()
def umbrella(m):
    cs = (RED, WHITE); r = (0, 14, 0); dome(m, RED, .48, (0, 0, .02), r, H=.36, seg=32, paint=lambda a, i: cs[int(a * 8) % 2]); q = Matrix.Rotation(math.radians(14), 3, 'Y')
    m.tube(WOOD, [q @ Vector(v) for v in ((0, 0, .36), (0, 0, -.40), (.03, 0, -.49), (.10, 0, -.52), (.165, 0, -.47), (.17, 0, -.41))], .024, 8); m.ball(GOLD, q @ Vector((0, 0, .41)), .035)
@icon(FLAT)
def moon(m):
    out = [(math.cos(a) * .46, math.sin(a) * .46) for a in [math.radians(52 + 256 * k / 26) for k in range(27)]]; inn = [(.17 + math.cos(a) * .36, .06 + math.sin(a) * .36) for a in [math.radians(296 - 238 * k / 20 + 0) for k in range(21)]]
    puffy(m, "FFE9A8", out + [p for p in inn if p[0] < .34], .24, edge=.08); pebbles(m, "EFD07E", ((-.32, .10, .06, .050), (-.24, .10, -.20, .062), (-.18, .10, .26, .036)))
    for x, z, s in ((.26, .16, .10), (.36, -.14, .065)): puffy(m, "FFF6D0*2", star(4, s, s * .32), .05, (x, 0, z))
@icon((.7, 1, .5))
def skateboard(m):
    r = (0, -14, 0); q = Matrix.Rotation(math.radians(-14), 3, 'Y'); m.box(PURPLE, (0, 0, 0), (.70, .28, .045), r, .02)
    for s in (-1, 1):
        m.box(PURPLE, q @ Vector((s * .42, 0, .045)), (.20, .28, .045), (0, -14 - s * 24, 0), .02); m.tube(STEEL, [q @ Vector((s * .25, -.13, -.075)), q @ Vector((s * .25, .13, -.075))], .022, 8)
        for w in (-1, 1): m.lathe("FFE06A", [(0, -.035), (.072, -.035), (.072, .035), (0, .035)], q @ Vector((s * .25, w * .135, -.095)), (90, 0, 0), seg=18)
    m.box("2B2140", q @ Vector((0, 0, .026)), (.62, .22, .008), r)
@icon()
def parachute(m):
    cs = (ORANGE, WHITE); dome(m, ORANGE, .50, (0, 0, .10), H=.38, seg=32, paint=lambda a, i: cs[int(a * 8) % 2])
    for a in around8(): m.tube("DCE6F2", [(math.cos(a) * .49, math.sin(a) * .49, .10), (0, 0, -.32)], .008, 5)
    m.box(WOOD, (0, 0, -.42), (.24, .24, .22), (0, 0, 20), .02); m.box(GOLD, (0, 0, -.42), (.255, .255, .045), (0, 0, 20), .01)
@icon(FLAT)
def dash(m):
    for k, c in enumerate(("3FA9F5*1.1", "6FD0FF*1.4", "D8F6FF*1.9")): puffy(m, c, [(-.18, .38), (.04, .38), (.24, 0), (.04, -.38), (-.18, -.38), (.02, 0)], .18, (-.32 + k * .29, 0, 0), edge=.12)
@icon()
def portal(m):
    m.ring("A24BFF*1.8", .40, .062, (0, 0, 0), (90, 0, 0), seg=52, side=12); m.ring("F0C8FF*2.6", .345, .016, (0, .02, 0), (90, 0, 0), seg=48, side=8); flat(m, "4A1FA8*.9", .34, -.01, .02)
    for k in range(3): m.tube("D08BFF*2.2", [(math.cos(a + k * 2.09) * a * .105, .025, math.sin(a + k * 2.09) * a * .105) for a in [.25 + j * .19 for j in range(15)]], [.006 + .0014 * j for j in range(15)], 6)
    pebbles(m, "FFD0FF*3", ((.44, .10, .22, .026), (-.40, .12, .30, .020), (-.46, .08, -.18, .024), (.30, .14, -.40, .020)))
@icon((.9, 1, .3))
def cannon(m):
    q = (0, 52, 0); m.lathe("39455A", [(0, -.24), (.16, -.24), (.20, -.16), (.18, .10), (.145, .40), (.175, .41), (.175, .49), (.11, .49), (.11, .40), (0, .40)], (-.02, 0, .06), q, seg=28); m.ball("39455A", Vector((-.02, 0, .06)) + Matrix.Rotation(math.radians(52), 3, 'Y') @ Vector((0, 0, -.28)), .06)
    for y in (-.20, .20):
        m.ring(WOOD, .23, .034, (-.05, y, -.14), (90, 0, 0), seg=30, side=8); m.lathe(GOLD, [(0, -.04), (.06, -.04), (.06, .04), (0, .04)], (-.05, y, -.14), (90, 0, 0), seg=16)
        for k in range(4): a = k * math.pi / 4; m.tube(WOOD, [(-.05 + math.cos(a) * .22, y, -.14 + math.sin(a) * .22), (-.05 - math.cos(a) * .22, y, -.14 - math.sin(a) * .22)], .018, 6)
    pebbles(m, "E6ECF4~.8", ((.42, 0, .36, .10), (.52, .02, .46, .13), (.40, .04, .50, .08)))
@icon()
def pin(m): m.lathe(RED, [(0, -.52), (.05, -.42), (.20, -.10), (.30, .12), (.29, .27), (.20, .40), (0, .45)], seg=34); m.ball(WHITE, (0, .16, .17), (.15, .16, .15), seg=24, rings=16); m.ring("7FE4FF*1.6", .24, .018, (0, 0, -.50), seg=36, side=6)
@icon(FLAT)
def flag(m):
    m.tube(STEEL, [(-.26, 0, -.52), (-.26, 0, .50)], .026, 10); m.ball(GOLD, (-.26, 0, .53), .048); n = 16; top = [(-.24 + .70 * k / n, .44 + .035 * math.sin(k * .55)) for k in range(n + 1)]; low = [(x, z - .40) for x, z in top][::-1]
    puffy(m, BLUE, top + low, .06, (0, .0, 0), edge=.04); puffy(m, WHITE, star(5, .13, .06), .09, (.10, 0, .25), edge=.05); m.lathe("49546A", [(0, -.03), (.17, -.03), (.13, .03), (0, .03)], (-.26, 0, -.52), seg=24)
@icon((.55, 1, .35))
def chest(m):
    m.box(WOOD, (0, 0, -.20), (.86, .54, .36), (0, 0, 0), .02); m.lathe(WOOD, [(0, -.43), (.27, -.43), (.27, .43), (0, .43)], (0, 0, .02), (0, 90, 0), seg=28); m.box("FFF0A0*3", (0, .265, -.005), (.78, .03, .035))
    for x in (-.40, 0, .40): m.ring(GOLD, .275, .030, (x, 0, .02), (0, 90, 0), seg=36, side=6, squash=.8); m.box(GOLD, (x, .0, -.20), (.075, .565, .375), (0, 0, 0), .01)
    m.box(GOLD2, (0, .30, -.02), (.17, .05, .19), (0, 0, 0), .02); m.ball("3A2410", (0, .33, .0), (.030, .02, .030)); m.box("3A2410", (0, .328, -.045), (.022, .012, .07))
@icon()
def shrine(m):
    m.lathe("7F8CA3", [(0, -.52), (.36, -.52), (.36, -.44), (.26, -.40), (.22, -.10), (.30, -.04), (.30, .03), (0, .03)], seg=8, smooth=False); m.shard("5FE8FF*1.5", (0, 0, .10), (0, 0, .60), .13, "D8FBFF*2", seed=3, shoulder=.6); m.lathe("5FE8FF*1.5", [(0, .10), (.10, .16), (0, .16)], seg=6, smooth=False)
    m.ring("8FF0FF*2.4", .24, .014, (0, 0, .30), (14, 8, 0), seg=40, side=6)
    for a in around8(4): m.box("4FD8F5*2", (math.cos(a) * .235, math.sin(a) * .235, -.25), (.035, .035, .16))

# ---------------------------------------------------------------- staying alive
@icon(FLAT)
def heart(m): puffy(m, "F03A56", heart_pts(.52), .36, edge=.34, steps=6); m.ball("FFC0CA", (-.20, .125, .20), (.085, .03, .055), (0, -35, 0))
@icon()
def medkit(m): m.box(WHITE, (0, 0, -.05), (.82, .34, .60), (0, 0, 0), .06); m.box(RED, (0, .172, -.05), (.34, .02, .12), (0, 0, 0), .008); m.box(RED, (0, .172, -.05), (.12, .021, .34), (0, 0, 0), .008); m.tube("C9D4E2", [(-.15, 0, .24), (-.15, 0, .36), (-.11, 0, .40), (.11, 0, .40), (.15, 0, .36), (.15, 0, .24)], .032, 8); m.box("D6DEE9", (0, 0, .125), (.832, .352, .018))
@icon()
def helmet(m):
    dome(m, STEEL, .38, (0, 0, .0), H=.42, low=0); m.lathe(STEEL, [(.38, 0), (.39, -.18), (.36, -.34), (.30, -.36), (.33, -.18), (.34, 0)], seg=34); m.box("141B28", (0, .33, .02), (.52, .16, .075), (0, 0, 0), .02); m.box(GOLD, (0, .375, -.10), (.065, .07, .44), (0, 0, 0), .02); m.ring(GOLD, .385, .026, (0, 0, .085), seg=44, side=8)
    for k in range(9): a = math.radians(20 + k * 17); m.ball(RED, (0, math.cos(a) * .36, .02 + math.sin(a) * .50), (.055, .10, .10), seg=12, rings=8)
@icon()
def pill(m):
    q = Matrix.Rotation(math.radians(48), 3, 'Y'); r = (0, 48, 0); m.lathe(RED, [(0, .46), (.10, .435), (.18, .36), (.205, .26), (.205, .0)], (0, 0, 0), r, seg=30); m.lathe(WHITE, [(.205, .0), (.205, -.26), (.18, -.36), (.10, -.435), (0, -.46)], (0, 0, 0), r, seg=30); m.ball("FFD0D6", q @ Vector((-.11, .15, .26)), (.03, .02, .11), r)
@icon()
def chili(m):
    pts = [(-.30, 0, .30), (-.14, 0, .22), (.06, 0, .06), (.22, 0, -.14), (.34, 0, -.34), (.50, 0, -.42)]; m.tube("E8231E", pts, [.15, .165, .15, .11, .06, .004], 18); m.tube(GREEN, [(-.32, 0, .30), (-.42, 0, .40), (-.43, 0, .53)], [.055, .034, .040], 10); m.lathe("3FA84A", [(0, .03), (.10, .02), (.165, -.05), (.10, .0)], (-.31, 0, .315), (0, -52, 0), seg=14, wave=.03, waves=5); m.ball("FFB0A0", (-.06, .13, .20), (.10, .02, .03), (0, 38, 0))
@icon()
def soda(m):
    m.lathe("2F6FE8", [(0, -.44), (.20, -.44), (.235, -.38), (.235, .32), (.19, .42), (0, .42)], seg=36); m.lathe(STEEL, [(.19, .415), (.20, .43), (.20, .46), (.17, .46), (.16, .43), (0, .43)], seg=36); m.lathe(STEEL, [(0, -.46), (.185, -.46), (.21, -.43), (0, -.43)], seg=36); puffy(m, "FFD23E*1.4", [(x * .46, z * .46) for x, z in BOLT], .06, (0, .232, -.03)); m.lathe("8FE3FF", [(.2365, .235), (.2365, .275)], seg=36); m.lathe("8FE3FF", [(.2365, -.335), (.2365, -.295)], seg=36); m.ball(STEEL, (0, .05, .465), (.05, .09, .01))
@icon((.5, 1, .30))
def chart(m):
    for k, h in enumerate((.20, .34, .50, .70)): m.box(mix("2FAE5A", "7CF08A", k / 3), (-.36 + k * .24, 0, -.42 + h / 2), (.17, .20, h), (0, 0, 0), .02)
    p = [Vector(v) for v in ((-.44, .16, -.04), (-.18, .16, .16), (-.02, .16, .08), (.34, .16, .46))]; m.tube("FFD23E*1.3", p, .030, 8); m.lathe("FFD23E*1.3", [(0, 0), (.085, 0), (0, .16)], p[-1], (0, 43, 0), seg=12)
@icon()
def trophy(m):
    m.lathe(GOLD, [(0, -.14), (.06, -.14), (.08, -.08), (.20, .02), (.27, .20), (.29, .44), (.25, .44), (.22, .22), (0, .10)], seg=36); m.tube(GOLD, [(0, 0, -.12), (0, 0, -.32)], [.05, .07], 14); m.lathe("5A3A24", [(0, -.52), (.23, -.52), (.23, -.38), (.17, -.33), (0, -.33)], seg=30); m.ring(GOLD2, .275, .022, (0, 0, .43), seg=40, side=8)
    for s in (-1, 1): m.ring(GOLD, .13, .028, (s * .31, 0, .24), (90, 0, 0), seg=30, side=8)
    puffy(m, "FFF4C8", star(5, .11, .05), .05, (0, .245, .20))
@icon()
def gem(m): m.lathe("35D86A*.35", [(0, -.46), (.38, .10), (.25, .30), (0, .30)], (0, 0, .03), (8, 0, 12), seg=8, smooth=False); m.lathe("A6FFBE*.6", [(0, .305), (.18, .305), (.18, .31), (0, .31)], (0, 0, .03), (8, 0, 12), seg=8, smooth=False); puffy(m, "E8FFF0*2.4", star(4, .11, .03), .03, (.26, .20, .34)); puffy(m, "E8FFF0*2.4", star(4, .07, .02), .03, (-.30, .20, .14))

# ---------------------------------------------------------------- loot
@icon()
def robot(m):
    m.box("8FA4C2", (0, 0, 0), (.70, .54, .52), (0, 0, 0), .10); m.box("141D2E", (0, .265, .03), (.54, .05, .27), (0, 0, 0), .05)
    for s in (-1, 1): m.ball("6FF0FF*2.6", (s * .13, .295, .05), (.055, .02, .072)); m.lathe(ORANGE, [(0, -.05), (.11, -.05), (.11, .05), (0, .05)], (s * .39, 0, .02), (0, 90, 0), seg=20)
    m.tube(STEEL, [(0, 0, .25), (0, 0, .42)], .020, 8); m.ball("FF5A5A*2", (0, 0, .46), .060); m.box("5C6E8C", (0, .275, -.18), (.26, .02, .045), (0, 0, 0), .01)
@icon((.6, 1, .5))
def dice(m):
    m.box(WHITE, (0, 0, 0), (.64, .64, .64), (0, 0, 0), .09); d = "D9304A"
    for x, z in ((-.15, .15), (.15, -.15), (0, 0), (.15, .15), (-.15, -.15)): m.ball(d, (x, .318, z), (.058, .016, .058), seg=14, rings=8)
    for y, z in ((-.15, .15), (.15, -.15), (0, 0)): m.ball("2A3346", (.318, y, z), (.016, .058, .058), seg=14, rings=8)
    for x, y in ((-.14, 0), (.14, 0)): m.ball("2A3346", (x, y, .318), (.058, .058, .016), seg=14, rings=8)
@icon()
def magnet(m):
    r = (90, 0, 0); m.ring("E8303F", .27, .105, (0, 0, .06), r, seg=44, arc=(0, 180), side=14)
    for s in (-1, 1): m.tube("E8303F", [(s * .27, 0, .07), (s * .27, 0, -.16)], .105, 14); m.tube("E9EEF5", [(s * .27, 0, -.16), (s * .27, 0, -.36)], .107, 14); puffy(m, "6FE8FF*2", [(x * .18, z * .20) for x, z in BOLT], .03, (s * .27, 0, -.50), (0, s * 14, 0))
@icon()
def pot(m): m.lathe("C8683A", [(0, -.44), (.20, -.44), (.34, -.24), (.37, -.02), (.28, .20), (.18, .28), (.19, .36), (.25, .42), (.20, .42), (.14, .36), (0, .30)], seg=34); m.lathe("F2D9A0", [(.369, -.10), (.379, -.02), (.352, .06), (.345, .055)], seg=34); m.tube("4A2414", [(-.14, .34, .10), (-.06, .37, .02), (-.12, .37, -.08), (-.02, .37, -.18)], .011, 5); m.ring("A84E28", .235, .024, (0, 0, .415), seg=34, side=8)
@icon()
def hand(m):
    g = "FFF6EA"; m.ball(g, (0, 0, -.04), (.25, .14, .25), seg=24, rings=16)
    for x, h, a in ((-.17, .30, -10), (-.06, .38, -3), (.06, .37, 4), (.175, .28, 12)): p = Vector((x, 0, .10)); q = p + Vector((math.sin(math.radians(a)) * h, .03, math.cos(math.radians(a)) * h)); m.tube(g, [p, (p + q) / 2, q], [.068, .070, .060], 12); m.ball(g, q, .060, seg=14, rings=10)
    m.tube(g, [(-.16, .03, -.12), (-.30, .06, -.02), (-.38, .07, .10)], [.085, .078, .062], 12); m.ball(g, (-.38, .07, .10), .062); m.lathe(BLUE, [(0, -.46), (.22, -.46), (.235, -.28), (.19, -.24), (0, -.24)], seg=26); m.ring("FFD23E", .225, .020, (0, 0, -.37), seg=30, side=8)
@icon((.5, 1, .42))
def gift(m):
    m.box(PURPLE, (0, 0, -.14), (.66, .66, .52), (0, 0, 0), .03); m.box("7F4CE8", (0, 0, .16), (.74, .74, .16), (0, 0, 0), .03); m.box(GOLD, (0, 0, -.05), (.13, .755, .62), (0, 0, 0), .01); m.box(GOLD, (0, 0, -.05), (.755, .13, .62), (0, 0, 0), .01)
    for s in (-1, 1): m.ring(GOLD2, .13, .045, (s * .14, 0, .35), (90, 0, 0), seg=26, side=8, squash=.6); m.ball(GOLD, (s * .14, 0, .35), (.12, .03, .11))
    m.ball(GOLD2, (0, 0, .30), .065)
@icon(FLAT)
def clover(m):
    for k in range(4): a = 45 + k * 90; r = math.radians(a); puffy(m, mix("3FBF55", "6BE07A", k % 2 * .5), heart_pts(.27), .13, (math.sin(r) * .235, 0, math.cos(r) * .235 + .08), (0, a, 0), edge=.25)
    m.tube("2F9A45", [(0, 0, .06), (.04, 0, -.22), (.14, 0, -.46)], [.030, .028, .034], 8); m.ball("C8FFD0", (0, .05, .08), .05)
@icon((-.55, 1, .30))
def book(m):
    r = (0, 0, -8); m.box("7A4BE0", (0, .11, 0), (.66, .045, .84), r, .015); m.box("7A4BE0", (.0, -.11, 0), (.66, .045, .84), r, .015); m.box("F8F0DC", (-.015, 0, 0), (.60, .19, .78), r); m.lathe("6A3CD0", [(0, -.42), (.125, -.42), (.125, .42), (0, .42)], (.31, -.045, 0), seg=20); puffy(m, GOLD, star(5, .17, .075), .05, (-.02, .14, .03), r)
    for x, z in ((-.26, .35), (-.26, -.35), (.24, .35), (.24, -.35)): m.box(GOLD, (x, .125, z), (.10, .03, .10), (0, 45, -8), .008)
@icon()
def coin_silver(m): m.lathe("C9D3E0^", [(0, -.075), (.40, -.075), (.45, -.045), (.45, .045), (.40, .075), (0, .075)], (0, 0, 0), (90, 0, 0), seg=44); m.ring("EEF3F9^", .365, .035, (0, .06, 0), (90, 0, 0), seg=44, side=8); puffy(m, "8E9BB0^", star(5, .22, .10), .19, edge=.06)
@icon()
def battery(m): m.lathe("2B3446", [(0, -.42), (.24, -.42), (.24, .10), (0, .10)], seg=34); m.lathe(GREEN, [(0, .10), (.24, .10), (.24, .36), (.20, .40), (0, .40)], seg=34); m.lathe(STEEL, [(0, .40), (.09, .40), (.09, .48), (0, .48)], seg=20); puffy(m, "FFE05A*1.8", [(x * .50, z * .50) for x, z in BOLT], .06, (0, .235, -.13))
@icon(FLAT)
def key(m):
    q = 35; R = Matrix.Rotation(math.radians(q), 3, 'Y'); m.ring(GOLD, .16, .050, R @ Vector((0, 0, .32)), (90, q, 0), seg=34, side=10); m.tube(GOLD, [R @ Vector((0, 0, .16)), R @ Vector((0, 0, -.50))], .046, 12); m.ball(GOLD2, R @ Vector((0, 0, .14)), .066)
    for z, l in ((-.44, .17), (-.29, .13)): m.box(GOLD, R @ Vector((.02 + l / 2, 0, z)), (l, .06, .075), (0, q, 0), .012)
    m.ball("FF4A6A*1.4", R @ Vector((0, 0, .32)), .060)
@icon((.55, 1, .40))
def crate(m):
    m.box("B07A45", (0, 0, 0), (.72, .72, .66)); b = "D9A566"
    for s in (-1, 1):
        for t in (-1, 1): m.box(b, (s * .33, t * .33, 0), (.11, .11, .74), (0, 0, 0), .012); m.box(b, (0, s * .345, t * .31), (.76, .085, .11), (0, 0, 0), .012); m.box(b, (s * .345, 0, t * .31), (.085, .76, .11), (0, 0, 0), .012)
    m.box(b, (0, .365, 0), (.10, .035, .72), (0, 45, 0)); m.box(b, (.365, 0, 0), (.035, .10, .72), (45, 0, 0))
@icon(FLAT)
def hammer(m):
    q = 38; R = Matrix.Rotation(math.radians(q), 3, 'Y'); m.tube(WOOD, [R @ Vector((0, 0, .24)), R @ Vector((0, 0, -.54))], [.045, .058], 12); m.box("77859C^", R @ Vector((0, 0, .30)), (.58, .24, .26), (0, q, 0), .035)
    for s in (-1, 1): m.box(GOLD, R @ Vector((s * .22, 0, .30)), (.065, .255, .275), (0, q, 0), .015)
    m.ball("FFD23E", R @ Vector((0, .13, .30)), (.06, .02, .06))

# ---------------------------------------------------------------- the world
@icon()
def clock(m):
    m.lathe(RED, [(0, -.10), (.40, -.10), (.44, -.05), (.44, .05), (.40, .10), (0, .10)], (0, 0, -.02), (90, 0, 0), seg=44); flat(m, WHITE, .355, .085, .06, 0, -.02, seg=44); d = "2A3346"
    for k in range(12): a = k * math.pi / 6; m.box(d, (math.sin(a) * .295, .118, -.02 + math.cos(a) * .295), (.022, .012, .055 if k % 3 == 0 else .03), (0, math.degrees(a), 0))
    m.tube(d, [(0, .13, -.02), (.13, .13, .10)], .020, 8); m.tube(d, [(0, .13, -.02), (-.06, .13, .22)], .015, 8); m.ball(RED, (0, .14, -.02), .030)
    for s in (-1, 1): dome(m, GOLD, .14, (s * .27, 0, .34), (0, s * 36, 0), H=.12); m.tube(STEEL, [(s * .26, 0, -.34), (s * .34, 0, -.49)], .030, 8)
    m.tube(STEEL, [(0, 0, .40), (0, 0, .52)], .020, 8); m.ball(STEEL, (0, 0, .53), .042)
@icon((.6, 1, .45))
def ice_cube(m):
    m.ball("5AC26A", (0, 0, -.06), (.20, .20, .19), seg=20, rings=14)
    for s in (-1, 1): m.ball(WHITE, (s * .075, .17, -.01), (.052, .04, .058)); m.ball("1B2236", (s * .075, .205, -.01), .024); m.tube("3F8F4A", [(s * .10, 0, .10), (s * .16, 0, .22)], [.03, .006], 8)
    m.box("9FE4FF~.38", (0, 0, 0), (.72, .72, .72), (0, 0, 0), .06); m.box("E8FAFF", (0, 0, .355), (.62, .62, .03), (0, 0, 0), .012)
    for x, y, h in ((-.24, .35, .20), (-.05, .355, .13), (.18, .35, .24), (.35, .10, .16), (.355, -.16, .22)): m.tube("E8FAFF", [(x, y, .36), (x, y, .36 - h)], [.045, .006], 8)
@icon(FLAT)
def no_entry(m): flat(m, WHITE, .47, 0, .11, seg=44); flat(m, "E8303F", .43, .02, .11, seg=44); m.box(WHITE, (0, .07, 0), (.54, .05, .145), (0, 0, 0), .02)
@icon()
def monster(m):
    c = "57B94E"; m.ball(c, (0, 0, -.06), (.40, .34, .38), seg=30, rings=20); m.ball("3E9440", (0, .02, -.34), (.34, .30, .13), seg=24, rings=12)
    for s in (-1, 1): m.tube("F3E7C4", [(s * .22, 0, .24), (s * .32, 0, .38), (s * .30, 0, .50)], [.075, .050, .005], 12); m.ball(WHITE, (s * .135, .285, .06), (.105, .06, .115)); m.ball("1B2236", (s * .115, .340, .05), (.045, .025, .055)); m.tube("2F7A34", [(s * .05, .335, .16), (s * .24, .285, .23)], [.032, .022], 8)
    m.ball("3A1420", (0, .305, -.155), (.19, .06, .075))
    for x in (-.10, 0, .10): m.lathe(WHITE, [(0, 0), (.032, 0), (0, -.07)], (x, .352, -.105), seg=8)
@icon((-.8, 1, .25))
def snail(m):
    c = "E8B07A"; m.tube(c, [(-.42, 0, -.34), (-.10, 0, -.36), (.24, 0, -.33), (.38, 0, -.16), (.42, 0, .02)], [.04, .11, .13, .12, .115], 16); m.ball(c, (.42, 0, .06), .13)
    for s in (-1, 1): m.tube(c, [(.45, s * .05, .15), (.50, s * .09, .32)], [.022, .018], 7); m.ball(WHITE, (.505, s * .095, .35), .055); m.ball("1B2236", (.545, s * .115, .355), .026)
    m.ball("B4583A", (-.10, 0, .0), (.32, .19, .32), seg=30, rings=20); n = 30
    for s in (-1, 1): m.tube("FFD9A0", [(-.10 + math.cos(k * .42) * (.03 + .0085 * k), s * (.195 - .0045 * k), math.sin(k * .42) * (.03 + .0085 * k)) for k in range(n)], .024, 7)
@icon()
def mace(m):
    q = 36; R = Matrix.Rotation(math.radians(q), 3, 'Y'); o = R @ Vector((0, 0, .26)); m.tube(WOOD, [R @ Vector((0, 0, .10)), R @ Vector((0, 0, -.56))], [.044, .055], 12); m.ball("5D6A80^", o, .24, seg=26, rings=18)
    for v in [Vector(p).normalized() for p in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, 0, 1), (.7, .7, .1), (-.7, .7, .1), (.6, .3, .75), (-.6, .3, .75), (.6, .3, -.75), (-.6, .3, -.75), (0, .7, .7), (0, .7, -.7))]: m.tube("D5DEEA^", [o + v * .20, o + v * .37], [.055, .002], 10)
    m.ring(GOLD, .050, .018, R @ Vector((0, 0, -.44)), (0, q, 0), seg=20, side=6)
@icon(FLAT)
def gauge(m):
    flat(m, "1E283A", .47, 0, .12, seg=48); m.ring("DDE6F1^", .46, .035, (0, .03, 0), (90, 0, 0), seg=52, side=8)
    for k in range(9): a = math.radians(-120 + k * 30); m.box(hue(.36 - .36 * k / 8) + "*1.3", (math.sin(a) * .34, .075, math.cos(a) * .34), (.095, .025, .085), (0, math.degrees(a), 0), .008)
    m.tube("FFFFFF*1.2", [(0, .10, 0), (.20, .10, .20)], [.032, .006], 8); m.ball(RED, (0, .10, 0), .060)
@icon()
def nuke(m):
    pebbles(m, "FF8A2E*.8", ((0, 0, .22, .27), (-.22, .02, .14, .17), (.22, .02, .14, .17), (0, .16, .14, .18))); pebbles(m, "FFD24A*1.1", ((0, .08, .32, .20), (-.13, .12, .24, .12), (.14, .12, .24, .12))); m.lathe("F06A24*.8", [(.10, .10), (.075, -.10), (.11, -.30), (.20, -.38)], seg=24); m.ring("FFC04A*1.2", .22, .045, (0, 0, -.02), seg=34, side=8)
    pebbles(m, "8B93A5", ((-.32, 0, -.40, .13), (-.12, .08, -.42, .15), (.12, .08, -.42, .15), (.32, 0, -.40, .13), (0, -.08, -.40, .16)))
@icon((-.6, 1, .25))
def door(m):
    m.box("8391A8", (0, 0, 0), (.74, .16, 1.06), (0, 0, 0), .02); m.box("FFF3C0*2.6", (0, .03, -.03), (.54, .13, .92)); m.box("B8743C", (-.20, .30, -.03), (.04, .52, .90), (0, 0, -18), .01); m.ball(GOLD, (-.10, .52, -.04), .045); m.box("6B7890", (0, .04, -.55), (.92, .40, .07), (0, 0, 0), .01)

# ---------------------------------------------------------------- the screen
@icon(FLAT)
def eye(m): m.ball(WHITE, (0, 0, 0), (.46, .30, .30), seg=34, rings=22); m.ball("2F8FF0", (0, .205, 0), (.185, .11, .185), seg=26, rings=16); m.ball("101626", (0, .275, 0), (.095, .055, .095), seg=20, rings=12); m.ball("FFFFFF*1.4", (-.06, .325, .065), .034); m.tube("2B3448", [(math.cos(a) * .47, .05 + .06 * math.sin(a), math.sin(a) * .33) for a in [math.radians(8 + 164 * k / 20) for k in range(21)]], [.012 + .030 * math.sin(math.pi * k / 20) for k in range(21)], 8)
@icon()
def camera(m):
    m.box("2B3548", (0, 0, -.04), (.88, .32, .56), (0, 0, 0), .06); m.box("CBD5E3", (0, 0, .165), (.885, .325, .13), (0, 0, 0), .03); m.box("CBD5E3", (0, 0, .28), (.30, .24, .13), (0, 0, 0), .03); m.lathe("1A2230", [(0, 0), (.225, 0), (.225, .17), (.18, .20), (0, .17)], (0, .14, -.05), (-90, 0, 0), seg=36); m.ring(STEEL, .205, .022, (0, .335, -.05), (90, 0, 0), seg=40, side=8); m.ball("4FA8FF*.8", (0, .30, -.05), (.155, .06, .155)); m.ball("FFFFFF*1.5", (-.06, .355, .02), .026); m.ball(RED, (.31, .165, .15), .035); m.box("FFF3C0*1.6", (-.30, .168, .165), (.15, .02, .07))
@icon()
def bulb(m): m.lathe("FFE88A*1.5", [(0, .46), (.16, .43), (.29, .30), (.31, .12), (.22, -.06), (.13, -.18), (0, -.18)], seg=34); m.lathe(STEEL, [(0, -.18), (.135, -.18), (.15, -.21), (.13, -.24), (.15, -.27), (.13, -.30), (.15, -.33), (.12, -.38), (.05, -.43), (0, -.43)], seg=28); m.ball("FFFFFF*2", (-.11, .24, .24), (.04, .03, .09), (0, 26, 0))
@icon(FLAT)
def speech(m):
    puffy(m, WHITE, slab(.94, .64, .20), .20, (0, 0, .07), edge=.10); puffy(m, WHITE, [(-.26, .02), (.04, .02), (-.30, -.30)], .16, (0, 0, -.18), edge=.10)
    for k, c in enumerate((RED, ORANGE, BLUE)): m.ball(c, (-.22 + k * .22, .10, .07), (.078, .05, .078))
@icon()
def monitor(m): m.box("2B3548", (0, 0, .10), (.96, .10, .64), (0, 0, 0), .03); m.box("4FC3FF*1.1", (0, .05, .11), (.86, .02, .53)); m.box("49546A", (0, -.02, -.30), (.11, .07, .20)); m.box("2B3548", (0, 0, -.41), (.42, .26, .045), (0, 0, 0), .015); m.tube("FFFFFF*1.5", [(-.34, .066, .02), (-.16, .066, .02), (-.08, .066, .22), (.04, .066, -.06), (.12, .066, .10), (.34, .066, .10)], .017, 6)
@icon()
def clipboard(m):
    m.box(WOOD, (0, 0, 0), (.68, .06, .92), (0, 0, 0), .025); m.box(WHITE, (0, .036, -.03), (.57, .02, .76)); m.box(STEEL, (0, .055, .40), (.28, .06, .11), (0, 0, 0), .02)
    for k, c in enumerate((GREEN, GREEN, ORANGE, "B8C4D4")): z = .20 - k * .155; m.box(c, (-.19, .052, z), (.085, .015, .085), (0, 0, 0), .006); m.box("8FA0B8", (.07, .050, z), (.30, .012, .038))
@icon(FLAT)
def clapper(m):
    m.box("232C3C", (0, 0, -.13), (.92, .08, .56), (0, 0, 0), .02)
    for a, z in ((0, .20), (-14, .345)):
        m.box("232C3C", (0, 0, z), (.92, .085, .125), (0, a, 0), .015); R = Matrix.Rotation(math.radians(a), 3, 'Y')
        for k in range(4): p = R @ Vector((-.33 + k * .23, 0, 0)); m.plate(WHITE, [(-.09, -.058), (.01, -.058), (.07, .058), (-.03, .058)], .092, (p.x, 0, z + p.z), (0, a, 0))
    for z, w in ((-.03, .70), (-.17, .70), (-.31, .44)): m.box("6E7F98", ((w - .70) / 2, .044, z), (w, .01, .028))
@icon(FLAT)
def palette(m):
    puffy(m, "D9A566", [(math.cos(a) * .48 * (1 - .10 * math.sin(a * 2)), math.sin(a) * .38) for a in [2 * math.pi * k / 40 for k in range(40)]], .09, edge=.06)
    for x, z, c in ((-.28, .10, RED), (-.13, .22, ORANGE), (.06, .23, YELLOW), (.23, .13, GREEN), (.30, -.05, BLUE), (-.30, -.10, PURPLE)): m.ball(c, (x, .05, z), (.078, .045, .070))
    m.ball("151C2A", (.02, .045, -.16), (.085, .012, .062)); m.tube("5A3A24", [(.10, .12, -.50), (.36, .12, .16)], [.020, .026], 8); m.tube(STEEL, [(.36, .12, .16), (.40, .12, .26)], .030, 8); m.tube("3F95F5", [(.40, .12, .26), (.46, .12, .42)], [.036, .004], 8)
@icon((.4, 1, .75))
def keycap(m):
    m.lathe("DDE6F1", [(0, -.26), (.60, -.26), (.60, -.18), (.45, .20), (.42, .22), (0, .19)], (0, 0, 0), (0, 0, 45), seg=4, smooth=False); m.box("49546A", (0, 0, -.30), (.88, .88, .10), (0, 0, 0), .03)
    m.tube("2F6FE8", [(-.17, -.13, .215), (-.10, .14, .215), (0, -.06, .215), (.10, .14, .215), (.17, -.13, .215)], .026, 6)
@icon((.5, 1, .25))
def peak(m):
    m.lathe("3E5F8C", [(0, -.42), (.52, -.42), (.20, .16), (0, .16)], (0, 0, 0), (0, 0, 12), seg=5, smooth=False); m.lathe("EAF8FF", [(0, .14), (.215, .14), (.0, .54)], (0, 0, 0), (0, 0, 12), seg=5, smooth=False)
    for a in (.55, 1.6, 2.5): m.lathe("EAF8FF", [(0, 0), (.055, .02), (.075, .16), (0, .16)], (math.cos(a) * .20, math.sin(a) * .20, -.02), seg=6, smooth=False)
    m.lathe("2F4A70", [(0, -.42), (.30, -.42), (.0, .02)], (-.40, .10, 0), (0, 0, 30), seg=5, smooth=False); m.lathe("EAF8FF", [(0, -.10), (.085, -.10), (0, .025)], (-.40, .10, 0), (0, 0, 30), seg=5, smooth=False)
@icon()
def bell(m): m.lathe(GOLD, [(0, .40), (.09, .39), (.19, .28), (.24, .05), (.30, -.16), (.42, -.28), (.42, -.33), (.35, -.33), (0, -.26)], seg=36); m.ball(GOLD2, (0, 0, .43), .060); m.ball("C98A1E", (0, .0, -.38), .095); m.ring(GOLD2, .335, .020, (0, 0, -.21), seg=40, side=8)
@icon(FLAT)
def ruler(m):
    q = -38; R = Matrix.Rotation(math.radians(q), 3, 'Y'); m.box(YELLOW, (0, 0, 0), (1.08, .07, .30), (0, q, 0), .02)
    for k in range(9): m.box("5A4410", R @ Vector((-.46 + k * .115, .037, .09 if k % 2 else .065)), (.018, .01, .10 if k % 2 else .16), (0, q, 0))
@icon(FLAT)
def crosshair(m):
    c = "6BFF8A*2"; m.ring(c, .30, .030, (0, 0, 0), (90, 0, 0), seg=48, side=8); m.ball("FF5A6E*2.4", (0, 0, 0), .052)
    for a in range(4): t = a * math.pi / 2; d = Vector((math.sin(t), 0, math.cos(t))); m.tube(c, [d * .20, d * .50], .028, 8)
@icon(FLAT)
def wind(m):
    for z, x0, x1, r, c in ((.17, -.48, .16, .11, "DDF3FF"), (-.02, -.54, .32, .13, "8FD8FF"), (-.21, -.40, .06, -.10, "DDF3FF")):
        s = 1 if r > 0 else -1; r = abs(r); m.tube(c, [(x0, 0, z), (x1, 0, z)] + [(x1 + math.sin(a) * r, 0, z + s * (r - math.cos(a) * r)) for a in [math.radians(15 * k) for k in range(1, 16)]], .040, 10)

# ---------------------------------------------------------------- fun
@icon(FLAT)
def spinner(m):
    for k in range(3): a = math.radians(k * 120); x, z = math.sin(a) * .30, math.cos(a) * .30; m.tube(BLUE, [(0, 0, 0), (x, 0, z)], [.13, .16], 16, .55); m.ring(BLUE, .15, .055, (x, 0, z), (90, 0, 0), seg=30, side=10); m.ring(STEEL, .085, .030, (x, 0, z), (90, 0, 0), seg=26, side=8)
    flat(m, STEEL, .115, .02, .15); flat(m, WHITE, .075, .04, .15)
@icon(FLAT)
def rainbow(m):
    for k, c in enumerate(("FF4A5A", "FF962A", "FFD23E", "56CF6A", "3F95F5", "9A68FF")): m.ring(c, .50 - k * .055, .030, (0, 0, -.20), (90, 0, 0), seg=60, arc=(0, 180), side=10)
    for s in (-1, 1): pebbles(m, WHITE, ((s * .36, .02, -.24, .13), (s * .50, .0, -.27, .10), (s * .24, .03, -.28, .09), (s * .38, .08, -.30, .10)))
@icon((.4, 1, .45))
def pancakes(m):
    for k in range(4): m.lathe("E8A95A", [(0, -.05), (.36, -.05), (.41, 0), (.36, .05), (0, .05)], (.012 * (-1) ** k, 0, -.28 + k * .115), seg=36); m.lathe("C97F36", [(0, .045), (.345, .045), (.345, .055), (0, .055)], (.012 * (-1) ** k, 0, -.28 + k * .115), seg=36)
    m.lathe("8A3F12", [(0, .118), (.25, .118), (.27, .127), (.25, .140), (0, .140)], seg=30, wave=.012, waves=5); m.tube("8A3F12", [(.16, .22, .125), (.24, .33, .10), (.25, .37, -.04)], [.05, .045, .035], 10); m.tube("8A3F12", [(-.18, .20, .125), (-.24, .33, .08), (-.24, .37, -.16)], [.05, .045, .035], 10); m.box("FFE98A", (0, 0, .19), (.17, .17, .10), (6, 8, 25), .02); m.lathe(WHITE, [(0, -.38), (.38, -.38), (.52, -.33), (.52, -.315), (.36, -.345), (0, -.345)], seg=40)
@icon()
def popcorn(m):
    cs = (RED, WHITE); m.lathe(RED, [(.22, -.48), (.33, .08), (.345, .12)], seg=32, paint=lambda a, i: cs[int(a * 16) % 2]); m.ring(WHITE, .345, .020, (0, 0, .12), seg=36, side=6); pick = random.Random(5)
    for k in range(34): a, r = pick.uniform(0, 6.28), .30 * math.sqrt(pick.random()); m.ball(("FFF3CE", "FFE49A", "FFFAE8")[k % 3], (math.cos(a) * r, math.sin(a) * r, .15 + (.30 - r) * .72 + pick.uniform(-.02, .05)), pick.uniform(.058, .088), seg=12, rings=8)
    m.ball("FFF3CE", (.36, .16, .42), .055); m.ball("FFE49A", (-.32, .10, .48), .050)
@icon()
def mug(m):
    m.lathe("E8A32E~.92", [(0, -.42), (.28, -.42), (.30, -.36), (.30, .20), (0, .20)], seg=36); m.lathe("DDF0FA~.35", [(.31, -.45), (.33, -.40), (.33, .26), (.31, .26)], seg=36); m.ring("DDF0FA~.7", .17, .045, (.42, 0, -.08), (90, 0, 0), seg=34, side=10); pick = random.Random(2)
    for k in range(18): a, r = pick.uniform(0, 6.28), .27 * math.sqrt(pick.random()); m.ball("FFFDF4", (math.cos(a) * r, math.sin(a) * r, .25 + pick.uniform(0, .07)), pick.uniform(.08, .12), seg=14, rings=10)
    m.tube("FFFDF4", [(-.16, .30, .22), (-.17, .335, .05)], [.06, .035], 10)
@icon(FLAT)
def bat(m):
    c = "5A4A8C"; m.ball(c, (0, 0, -.04), (.19, .17, .22), seg=24, rings=16)
    for s in (-1, 1):
        m.lathe(c, [(0, 0), (.075, 0), (0, .19)], (s * .11, 0, -.22), (0, 180 - s * 14, 0), seg=10); m.plate("7A68B8", [(s * .12, .10), (s * .34, .24), (s * .60, .12), (s * .56, -.10), (s * .44, -.02), (s * .34, -.16), (s * .24, -.05), (s * .13, -.10)], .035); m.ball(WHITE, (s * .075, .145, -.05), (.052, .03, .058)); m.ball("1B2236", (s * .075, .172, -.045), .025); m.lathe(WHITE, [(0, 0), (.020, 0), (0, .055)], (s * .035, .165, .035), seg=8)
        m.tube("3A2F60", [(s * .06, 0, .16), (s * .06, 0, .36)], .022, 7)
    m.tube(WOOD, [(-.50, 0, .40), (.50, 0, .40)], .045, 10)
@icon()
def disco(m):
    pick = random.Random(3); cs = ["C9D6EA^", "9FB4D8^", "EAF1FA^", "7FE4FF*1.4", "FF7AD8*1.4", "FFE06A*1.4"]; tab = {}
    m.lathe("C9D6EA^", [(.38 * math.sin(a), -.38 * math.cos(a)) for a in [math.pi * k / 12 for k in range(13)]], (0, 0, -.06), seg=20, smooth=False, paint=lambda a, i: tab.setdefault((round(a * 20), i), pick.choice(cs[:3] * 4 + cs[3:]))); m.tube(STEEL, [(0, 0, .32), (0, 0, .54)], .016, 6); m.lathe(STEEL, [(0, .30), (.08, .30), (.06, .37), (0, .37)], seg=16)
    for x, z, s in ((.36, .26, .13), (-.38, .10, .09)): puffy(m, "FFFFFF*2.6", star(4, s, s * .24), .03, (x, .30, z))
@icon(FLAT)
def note(m):
    c = "FF5AA8*1.1"
    for x, z in ((-.22, -.34), (.26, -.24)): m.ball(c, (x, 0, z), (.145, .10, .110), (0, -22, 0), seg=20, rings=14)
    m.tube(c, [(-.095, 0, -.31), (-.095, 0, .32)], .034, 8); m.tube(c, [(.385, 0, -.21), (.385, 0, .42)], .034, 8); m.plate(c, [(-.13, .22), (.42, .32), (.42, .48), (-.13, .38)], .075)

# ---------------------------------------------------------------- saves and the rest
@icon()
def floppy(m): puffy(m, "2F7BEA", [(-.44, -.44), (.44, -.44), (.44, .30), (.30, .44), (-.44, .44)], .12, edge=.03); m.box("DDE6F1", (0, .062, -.17), (.62, .012, .46), (0, 0, 0), .004); m.box(STEEL, (-.02, .062, .29), (.44, .016, .27), (0, 0, 0), .005); m.box("22314A", (.09, .072, .29), (.10, .008, .19)); m.box("7F93B2", (0, .072, -.08), (.46, .006, .03)); m.box("7F93B2", (0, .072, -.18), (.46, .006, .03)); m.box("7F93B2", (-.08, .072, -.28), (.30, .006, .03))
@icon(FLAT)
def rewind(m):
    m.ring("8FE3FF*1.1", .35, .066, (0, 0, -.02), (90, 0, 0), seg=60, arc=(-40, 250), side=12); a = math.radians(-40); p = Vector((math.cos(a) * .35, 0, -.02 + math.sin(a) * .35)); a = math.radians(250); e = Vector((math.cos(a) * .35, 0, -.02 + math.sin(a) * .35))
    m.lathe("D8F6FF*1.3", [(0, 0), (.17, 0), (0, .26)], e, (0, 68, 0), seg=16); m.ball("8FE3FF*1.1", p, .066); m.tube(WHITE, [(0, 0, .16), (0, 0, -.03), (.14, 0, -.11)], .034, 8)
@icon(FLAT)
def broom(m):
    q = 34; R = Matrix.Rotation(math.radians(q), 3, 'Y'); m.tube(WOOD, [R @ Vector((0, 0, .56)), R @ Vector((0, 0, -.12))], .036, 10); m.ring(RED, .085, .036, R @ Vector((0, 0, -.14)), (0, q, 0), seg=22, side=8)
    for k in range(9): x = (k - 4) / 4; m.tube("F2C65A" if k % 2 else "E0AC3E", [R @ Vector((x * .05, 0, -.12)), R @ Vector((x * .13, .02, -.30)), R @ Vector((x * .21, .02, -.52))], [.045, .058, .052], 8, 1.3)
    for x, z, s in ((-.36, -.06, .10), (-.46, -.24, .065), (.30, -.36, .08)): puffy(m, "FFFFFF*2", star(4, s, s * .26), .03, (x, .05, z))
@icon()
def person(m):
    m.ball("FFC99A", (0, 0, .22), (.22, .21, .23), seg=26, rings=18); m.ball(BLUE, (0, -.01, -.30), (.38, .24, .30), seg=28, rings=18); m.ball("5A3A24", (0, -.05, .32), (.235, .21, .18), seg=24, rings=14); m.box(WHITE, (0, .20, -.28), (.05, .05, .24), (0, 0, 0), .01)
    for s in (-1, 1): m.ball("1B2236", (s * .080, .195, .21), (.026, .018, .036))
@icon()
def padlock(m): m.box(GOLD, (0, 0, -.18), (.66, .28, .54), (0, 0, 0), .06); m.ring(STEEL, .21, .055, (0, 0, .14), (90, 0, 0), seg=44, arc=(0, 180), side=12); [m.tube(STEEL, [(s * .21, 0, .15), (s * .21, 0, .02)], .055, 12) for s in (-1, 1)]; m.ball("3A2410", (0, .145, -.13), (.062, .02, .062)); m.box("3A2410", (0, .142, -.24), (.045, .012, .15))
@icon()
def halo_off(m): m.ball("FFC99A", (0, 0, -.16), (.27, .25, .28), seg=26, rings=18); m.ring("FFE27A*2.4", .27, .038, (0, 0, .34), (-14, 0, 0), seg=44, side=10); m.ball("6A4426", (0, -.05, -.05), (.285, .25, .22), seg=24, rings=14); [m.ball("1B2236", (s * .095, .235, -.16), (.030, .018, .042)) for s in (-1, 1)]
@icon()
def soap(m): m.box("FF9CC4", (0, 0, -.16), (.78, .46, .28), (0, 0, 8), .10); m.box("FFC4DC", (0, 0, -.018), (.46, .20, .02), (0, 0, 8), .008); [m.ball("D8F4FF~.45", p, r) for p, r in (((-.22, .05, .18), .15), ((.06, .08, .26), .20), ((.30, 0, .14), .12), ((-.02, .10, .52), .08), ((.26, .06, .44), .07))]; [m.ball("FFFFFF*1.4", p, r) for p, r in (((-.26, .17, .24), .024), ((-.01, .26, .34), .030), ((.27, .10, .19), .018))]
@icon((.4, 1, .28))
def backpack(m): m.box("E8833A", (0, 0, -.04), (.66, .38, .78), (0, 0, 0), .13); m.box("C96A26", (0, .20, -.20), (.48, .16, .36), (0, 0, 0), .06); m.box("C96A26", (0, .06, .26), (.68, .34, .20), (0, 0, 0), .08); m.ring("8A4418", .10, .026, (0, 0, .38), (90, 0, 0), seg=24, side=8); [m.box(GOLD, (s * .14, .285, -.06), (.055, .03, .10), (0, 0, 0), .008) for s in (-1, 1)]; [m.tube("8A4418", [(s * .14, .235, .24), (s * .14, .27, -.04)], .024, 6, .5) for s in (-1, 1)]

# ---------------------------------------------------------------- the dummy that shows the moving effects
SNOW, SNOW2 = "E9F1FA", "C4D3E4"
@icon((.45, 1, .10))
def stand(m):
    m.ball(SNOW, (0, 0, .64), (.255, .24, .235), seg=30, rings=20); m.tube(SNOW, [(0, 0, .40), (0, 0, .18), (0, 0, -.02)], [.13, .185, .165], 18)
    for s in (-1, 1): m.tube(SNOW, [(s * .15, 0, .33), (s * .27, .02, .14), (s * .30, .07, -.05)], [.070, .062, .056], 12); m.ball(SNOW2, (s * .30, .08, -.08), .072); m.tube(SNOW, [(s * .09, 0, -.05), (s * .115, 0, -.26), (s * .12, 0, -.46)], [.095, .080, .070], 12); m.ball(SNOW2, (s * .125, .035, -.52), (.085, .135, .070), seg=16, rings=10); m.ball("2A3A55", (s * .085, .222, .655), (.030, .016, .044), seg=12, rings=8)
    m.ring("6FD0FF", .150, .030, (0, 0, .395), seg=30, side=8)
@icon((1.0, .32, .10))
def run(m):
    m.ball(SNOW, (0, .16, .64), (.235, .25, .235), seg=30, rings=20); m.tube(SNOW, [(0, .10, .40), (0, .03, .18), (0, -.02, -.01)], [.13, .180, .160], 18)
    for s, a, l in ((-1, ((.33, .08), (.10, -.14), (.26, -.17)), ((-.04, -.02), (.26, -.20), (.24, -.47))), (1, ((.33, .08), (.12, .31), (.26, .46)), ((-.04, -.02), (-.13, -.27), (-.42, -.30)))):
        m.tube(SNOW, [(s * .16, a[0][1], a[0][0]), (s * .22, a[1][1], a[1][0]), (s * .19, a[2][1], a[2][0])], [.070, .062, .054], 12); m.ball(SNOW2, (s * .19, a[2][1] + .02, a[2][0] + .02), .070)
        p = [(s * .09, q[0], q[1]) for q in l]; m.tube(SNOW, p, [.095, .082, .068], 12); m.ball(SNOW2, (s * .09, l[2][0] + (.04 if s < 0 else -.03), l[2][1] - (.03 if s < 0 else -.03)), (.080, .125 if s < 0 else .070, .068 if s < 0 else .120), seg=16, rings=10); m.ball("2A3A55", (s * .085, .375, .655), (.030, .016, .044), seg=12, rings=8)
    m.ring("6FD0FF", .150, .030, (0, .095, .395), (-12, 0, 0), seg=30, side=8)

# ---------------------------------------------------------------- skies, each caught in a glass ball
def sky_ball(m, colours, low="2A3A52"):
    """Colours from the bottom to the top."""
    n = 22; ys = [math.pi * (.16 + .84 * k / n) for k in range(n + 1)]
    def pickc(a, i): t = i / (n - 1) * (len(colours) - 1); k = min(int(t), len(colours) - 2); return mix(colours[k], colours[k + 1], t - k) + "*.95"
    m.lathe(colours[0], [(.44 * math.sin(a), -.44 * math.cos(a)) for a in ys], (0, 0, .06), seg=40, paint=pickc); m.lathe(low, [(0, -.40), (.225, -.40), (.215, -.33), (0, -.33)], seg=36); m.lathe("3E5270", [(0, -.52), (.33, -.52), (.29, -.40), (0, -.40)], seg=36); m.ring("8FA6C4^", .235, .026, (0, 0, -.385), seg=40, side=8)
    m.ball("FFFFFF~.55*1.2", (-.20, .37, .27), (.075, .02, .045), (0, 40, 0))
def on_ball(x, z, r=.45): return (x, math.sqrt(max(.0, r * r - x * x - (z - .06) ** 2)), z)
def stars(m, n, seed, c="FFFFFF*2.4", r=.012):
    pick = random.Random(seed)
    for _ in range(n): x, z = pick.uniform(-.34, .34), pick.uniform(.0, .42); (x * x + (z - .06) ** 2 < .16) and m.ball(c, on_ball(x, z), pick.uniform(.6, 1.4) * r, seg=8, rings=6)
SKY = (.12, 1, .10)
@icon(SKY)
def sky_aurora(m):
    sky_ball(m, ["0E2A44", "123A66", "0C1E4A", "080F2C"]); stars(m, 26, 4)
    for k, c in enumerate(("3FFFB0*1.8", "4FE0FF*1.7", "9A6BFF*1.7")): m.tube(c, [on_ball(x, .02 + k * .115 + .05 * math.sin(x * 9 + k * 1.4), .452) for x in [-.36 + k * .03 + j * .045 for j in range(16 - k)]], [.004 + .034 * math.sin(math.pi * j / (15 - k)) for j in range(16 - k)], 8, .5)
@icon(SKY)
def sky_sunset(m): sky_ball(m, ["FFE08A", "FFB04A", "FF6A5A", "C0428A", "4A2A7A"]); m.ball("FFF6C8*2.6", on_ball(.02, -.10, .43), (.13, .04, .13)); [m.tube("FFD0B0*1.1", [on_ball(x, z, .45), on_ball(x + w, z, .45)], [.018, .010], 8) for x, z, w in ((-.30, .10, .22), (.10, .17, .22), (-.16, .26, .18))]
@icon(SKY)
def sky_blood(m): sky_ball(m, ["3A0A12", "7A1420", "3A0818", "12040C"]); m.ball("FF5A48*1.7", on_ball(.05, .14, .42), (.17, .05, .17)); [m.ball("C82E2E*1.2", on_ball(x, z, .468), (r, .012, r)) for x, z, r in ((.0, .19, .036), (.11, .09, .045), (.06, .22, .022))]; stars(m, 10, 8, "FFB0A0*1.6")
@icon(SKY)
def sky_space(m): sky_ball(m, ["1A0E3A", "2A1450", "140A30", "05040F"]); stars(m, 40, 5); m.ball("E8A070*.9", on_ball(-.13, .16, .43), (.10, .06, .10)); m.ring("FFE0B0*1.3", .165, .012, on_ball(-.13, .16, .43), (72, 22, 0), seg=40, side=6, squash=.4); m.ball("6FB8FF*1.1", on_ball(.19, -.04, .44), .052)
@icon(SKY)
def sky_snow(m): sky_ball(m, ["DCEBFA", "B4CDE8", "86A8CE", "5F83B0"]); stars(m, 46, 6, "FFFFFF*2", .017); m.ball("FFFFFF", (0, .10, -.20), (.33, .26, .12), seg=26, rings=14)
@icon(SKY)
def sky_rain(m):
    sky_ball(m, ["4A5C74", "3A4A62", "2A3850", "1E2A40"]); pick = random.Random(9)
    for _ in range(16): x, z = pick.uniform(-.28, .28), pick.uniform(-.20, .12); m.tube("8FCBFF*1.5", [on_ball(x, z, .455), on_ball(x - .025, z - .085, .455)], [.009, .004], 6)
    [m.ball("A8B8CC", on_ball(x, z, .42), (r, .08, r * .75)) for x, z, r in ((-.16, .22, .11), (-.02, .27, .14), (.13, .22, .11))]
@icon(SKY)
def sky_candy(m): sky_ball(m, ["FFF0C8", "FFC4E0", "D8A8FF", "9AD0FF"]); [m.ball(WHITE, on_ball(x, z, .43), (r, .07, r * .72)) for x, z, r in ((-.20, .02, .085), (-.10, .05, .10), (.02, .02, .08), (.12, .24, .075), (.21, .26, .085), (.27, .23, .06))]; stars(m, 12, 3, "FFFFFF*2", .014)

# Seen from the front, left and right swap places. These have to point to the right.
MIRROR = {"chart", "dash", "note", "gauge", "flag", "rewind", "shots", "rocket", "wind", "shoe", "cannon", "bounce", "stand", "run"}

try:
    k, n = (int(v) for v in SHARE.split("/")); names = ONLY or sorted(ICONS)[k::n]
    for name in names:
        try:
            f, view = ICONS[name]; m = Model(name, name); m.view = view; m.part("body"); f(m); m.zoom = 1.04; px = render(m, SIZE, OUT, 20, 2); save_png(os.path.join(OUT, name + ".png"), cut(px[:, ::-1] if name in MIRROR else px)); log(name)
        except Exception: log(f"PROBLEM {name}\n" + traceback.format_exc())
    log("DONE")
except Exception: log(traceback.format_exc()); log("FAILED")
LOG.close()
