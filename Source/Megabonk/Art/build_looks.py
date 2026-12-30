# Crowns, hats, wings, back pieces, pets and props for Apex Mods, plus one finished tile picture for each.
# Run hidden:  blender-launcher -b --factory-startup -P build_looks.py -- <out folder> <job name> <picture size> [model names]
# Writes <job>.bin with the meshes and one <model>.png per tile. All designs are our own.
import bpy, gzip, math, os, random, struct, sys, traceback
import numpy as np
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT, JOB, SIZE, ONLY = args[0], args[1], int(args[2]), args[3:]
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{JOB}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()

ALL = {}
def look(title, top, low, view=None, rays=.5, zoom=1.0):
    def keep(f):
        def make():
            m = Model(f.__name__, title); m.view = view; m.zoom = zoom; f(m); m.card = (top, low, rays); return m
        ALL[f.__name__] = make; return make
    return keep
def around(n, start=0.0): return [start + 2 * math.pi * k / n for k in range(n)]
def P(a, r, z): return (math.sin(a) * r, math.cos(a) * r, z)          # angle 0 is the front
def smooth(pts, n):
    """More points on a soft curve through the given ones."""
    p = [Vector(v) for v in pts]; p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]; out = []
    for i in range(1, len(p) - 2):
        for k in range(n):
            t = k / n; out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [p[-2]]
def taper(n, a, b, tip=None): return [a + (b - a) * k / (n - 1) for k in range(n - 1)] + [b if tip is None else tip]

GOLD, GOLD2, DARKGOLD = "FFC22E^", "FFDF7A^", "C98A1E^"
# ================================================================ HEAD: z = 0 is the top of a head with radius .24
@look("ROYAL CROWN", "FFE07A", "C2461E")
def crown_royal(m):
    m.part("body")
    R = .205
    m.lathe(GOLD, [(R - .012, -.085), (R + .006, -.085), (R + .012, -.066), (R + .001, -.056), (R + .003, .018), (R + .015, .028), (R + .012, .046), (R - .010, .046), (R - .012, -.085)], seg=48)
    m.lathe("9E1230", [(0, -.03), (R - .016, -.03), (R - .008, .030), (R - .030, .100), (.110, .150), (.050, .156), (0, .140)], seg=36, wave=.010, waves=8)
    for k, a in enumerate(around(12)):
        rot = (-9, 0, -math.degrees(a))
        if k % 2 == 0:
            m.plate(GOLD, [(-.052, 0), (-.046, .040), (-.030, .070), (-.050, .092), (-.044, .118), (-.018, .118), (0, .178), (.018, .118), (.044, .118), (.050, .092), (.030, .070), (.046, .040), (.052, 0)], .020, P(a, R + .004, .036), rot)
            m.ball(GOLD2, P(a, R + .036, .226), .022, seg=14, rings=10)
            m.ball(("E0163C", "1F6BE8", "12A866")[k // 2 % 3], P(a, R + .024, .112), (.017, .012, .021), (0, 0, -math.degrees(a)), seg=12, rings=8)
        else:
            m.plate(GOLD, [(-.036, 0), (-.026, .034), (0, .080), (.026, .034), (.036, 0)], .016, P(a, R + .004, .036), rot); m.ball("F6F1E6", P(a, R + .022, .124), .015, seg=12, rings=8)
        m.ball(("1F6BE8", "E0163C", "12A866", "E0163C")[k % 4], P(a, R + .008, -.019), (.024, .013, .024), (0, 0, -math.degrees(a)), seg=14, rings=8)
        m.ball(GOLD2, P(a + math.pi / 12, R + .010, -.019), .010, seg=10, rings=6)
    m.ring("F5F2EA", R + .004, .030, (0, 0, -.092), seg=44, side=12)
    for a in around(16, .1): m.ball("1B1720", P(a, R + .031, -.090), (.006, .004, .013), (0, 0, -math.degrees(a)), seg=8, rings=6)

@look("ICE CROWN", "9BEBFF", "1B4FA8")
def crown_ice(m):
    m.part("body"); pick = random.Random(4); R = .200
    m.lathe("D8F4FF", [(R - .012, -.080), (R + .012, -.080), (R + .018, -.050), (R + .010, -.012), (R - .012, -.012), (R - .012, -.080)], seg=30, smooth=False)
    m.ring("7FE4FF*1.6", R + .015, .006, (0, 0, -.046), seg=48, side=8)
    for k, a in enumerate(around(14)):
        h = (.36, .13, .22, .15)[k % 4] if k else .44; lean = .24 + pick.uniform(-.05, .08); r = .040 if h > .3 else .030 if h > .2 else .022
        b = P(a, R, -.040); m.shard("58C6F2", b, P(a + pick.uniform(-.06, .06), R + h * lean, h), r, "E4FBFF", seed=k)
        if h > .2: m.shard("A9F0FF*1.8", P(a, R + .002, -.03), P(a, R + h * lean * .66, h * .66), r * .42, seed=k + 30)
    for k in range(10):
        a = pick.uniform(0, 6.28); m.shard("E9FCFF", P(a, R + .012, -.075), P(a, R + .075, -.075 + pick.uniform(-.05, .02)), .011, seed=60 + k, sides=5)

@look("FIRE CROWN", "FFB02E", "7A1010")
def crown_fire(m):
    m.part("body"); R = .205; dark, edge = "2B2228", "50383A"
    m.lathe(dark, [(R - .012, -.080), (R + .010, -.080), (R + .016, -.060), (R + .008, .018), (R - .012, .024), (R - .012, -.080)], seg=40, smooth=False)
    m.ring("FF6A14*4", R + .010, .007, (0, 0, -.026), seg=48, side=8)
    for k, a in enumerate(around(9)):
        big = k % 3 == 0; h = .26 if big else .16
        pts = smooth([P(a, R + .002, -.03), P(a, R + .040, h * .45), P(a, R + .028, h * .8), P(a, R - .006, h)], 5)
        m.tube(dark, pts, taper(len(pts), .030 if big else .022, .002), 6, .7)
        m.tube("FF7A1F*3.4", [Vector(p) * 1.0 + Vector(P(a, .021 * (1 - i / len(pts)), 0)) for i, p in enumerate(pts)][1:-3], .0045, 6)
        m.ball("FFD04A*4", P(a, R + .012, -.026), (.014, .010, .014), seg=10, rings=6)
    m.part("_flames"); pick = random.Random(2)
    for k, a in enumerate(around(13, .2)):
        h = pick.uniform(.20, .42); r = pick.uniform(.055, .15)
        for c, s in (("FF4A12~.55*2.2", 1.0), ("FFB02E*2.6", .58)):
            pts = smooth([P(a, r, 0), P(a, r + .03, h * .35 * s), P(a + .10, r - .01, h * .7 * s), P(a + .04, r - .03, h * s)], 5); m.tube(c, pts, [.045 * s * math.sin(math.pi * min(1, .22 + .78 * i / (len(pts) - 1))) + .001 for i in range(len(pts))], 8)

@look("ROSE THORNS", "FF9BB8", "4A1230")
def crown_thorn(m):
    m.part("body"); pick = random.Random(9)
    for k, c in enumerate(("3E5A32", "2E4527", "557A3E")):
        pts = [(math.sin(t) * (.215 + .020 * math.cos(3 * t + k * 2.1)), math.cos(t) * (.215 + .020 * math.cos(3 * t + k * 2.1)), -.025 + .034 * math.sin(3 * t + k * 2.1)) for t in around(60)]
        m.tube(c, pts, .0125, 7, closed=True)
        for i in range(k, 60, 5):
            p = Vector(pts[i]); d = Vector((p.x, p.y, 0)).normalized() + Vector((pick.uniform(-.6, .6), pick.uniform(-.6, .6), pick.uniform(-.4, 1.1))); m.tube("8B6B45", [p, p + d.normalized() * .046], [.009, .0008], 6)
    def rose(at, s, turn):
        at = Vector(at); out = Vector((at.x, at.y, .10)).normalized(); q = Vector((0, 0, 1)).rotation_difference(out)
        for layer, (n, r, c) in enumerate(((6, .040, "8E0F2A"), (5, .028, "C21D3E"), (4, .015, "E8365A"))):
            for a in around(n, turn + layer * .5):
                o = Vector((math.cos(a) * r, math.sin(a) * r, .008 + layer * .012)) * s; e = (q @ Euler((0, math.radians(38 + layer * 16), a), 'XYZ').to_quaternion()).to_euler()
                m.ball(c, at + q @ o, (.010 * s, .029 * s, .029 * s), [math.degrees(v) for v in e], seg=10, rings=8)
        m.ball("F0577A", at + out * .040 * s, .012 * s, seg=10, rings=8)
        for a in (turn, turn + 2.4):
            o = q @ (Vector((math.cos(a), math.sin(a), -.1)) * .060 * s); m.ball("4F9A45", at + o, (.030 * s, .013 * s, .005 * s), [0, 0, math.degrees(math.atan2(o.y, o.x))], seg=10, rings=6)
    rose(P(.35, .232, .000), 1.35, .3); rose(P(-.55, .230, -.02), 1.0, 1.1); rose(P(2.2, .230, .0), 1.1, .7); rose(P(-2.3, .232, -.01), 1.2, 2.0)

@look("TINY CROWN", "FFE9A0", "B05A8C")
def crown_tiny(m):
    m.part("body"); q = Euler((math.radians(-6), math.radians(20), 0)).to_matrix(); at = Vector((.095, .02, .012)); R = .092
    def w(p): return at + q @ Vector(p)
    m.ring(GOLD, R, .013, w((0, 0, 0)), (-6, 20, 0), seg=30, side=8, squash=1.5); m.ring(GOLD2, R + .004, .006, w((0, 0, .022)), (-6, 20, 0), seg=30, side=6)
    for k, a in enumerate(around(6)):
        m.tube(GOLD, [w(P(a, R, 0)), w(P(a, R + .012, .060)), w(P(a, R + .020, .108))], [.030, .016, .002], 6, .45); m.ball("FF4F9A", w(P(a, R + .021, .114)), .0125, seg=10, rings=8)
        m.ball(("5AD1FF", "FFFFFF")[k % 2], w(P(a, R + .012, .010)), .0105, seg=10, rings=6)
    m.tube("E85A9A", [w((0, 0, -.01)), w((0, 0, .030)), w((0, 0, .048))], [.082, .070, .002], 16)

@look("SKULL CROWN", "C59BFF", "231338")
def crown_skull(m):
    m.part("body"); R = .205; bone, shade = "E9E0CB", "C4B79C"
    for k, a in enumerate(around(10)):
        b = a + math.pi * .2; p0, p1 = Vector(P(a, R, -.045)), Vector(P(b, R, -.045)); m.tube(shade, [p0, p1], .013, 8)
        for p in (p0, p1): m.ball(bone, p, .020, seg=10, rings=8)
        if k % 2: pts = smooth([P(a, R, -.03), P(a, R + .035, .08), P(a, R + .012, .19)], 5); m.tube(bone, pts, taper(len(pts), .022, .002), 8)
    for a in around(5):
        q = Matrix.Rotation(-a, 3, 'Z'); at = Vector(P(a, R + .012, .035))
        def w(x, y, z): return at + q @ Vector((x, y, z))
        t = -math.degrees(a)
        m.ball(bone, w(0, 0, .020), (.056, .052, .054), (0, 0, t), seg=18, rings=12); m.box(bone, w(0, .012, -.032), (.058, .052, .036), (0, 0, t), .010)
        for s in (-1, 1): m.ball("1A1024", w(s * .022, .040, .012), (.017, .016, .018), (0, 0, t), seg=12, rings=8); m.ball("B45CFF*5", w(s * .022, .049, .012), .0075, seg=8, rings=6)
        m.ball("1A1024", w(0, .050, -.010), (.006, .008, .009), (0, 0, t), seg=8, rings=6)
        for x in (-.016, -.005, .006, .017): m.box(shade, w(x, .039, -.042), (.003, .006, .018), (0, 0, t))

@look("ANGEL HALO", "FFF1B8", "D98A2B", (.35, 1, .42), .9)
def halo_angel(m):
    m.part("ring", (0, 0, .17)); m.ring("FFE28A*3.6", .250, .020, (0, 0, .17), seg=64, side=12); m.ring("FFF6D8*2.6", .300, .0055, (0, 0, .17), seg=64, side=6)
    m.ring("FFC84A~.16*1.2", .250, .052, (0, 0, .17), seg=56, side=12)
    for a in around(8): m.shard("FFF1BE*3", P(a, .296, .17), P(a, .372 if round(a / (math.pi / 4)) % 2 == 0 else .336, .17), .013, seed=1, sides=4, flat=.5)

@look("BROKEN HALO", "FF7A6B", "1A0A14", (.35, 1, .42))
def halo_broken(m):
    for k, (a0, a1, dz, r, tilt) in enumerate(((8, 74, .172, .255, (0, 4, 0)), (86, 160, .190, .262, (5, 0, 0)), (171, 214, .150, .274, (0, -9, 4)), (228, 292, .176, .252, (-4, 3, 0)), (306, 352, .206, .268, (7, 6, 0)))):
        mid = math.radians((a0 + a1) / 2); m.part(f"piece{k}", (math.cos(mid) * r, math.sin(mid) * r, dz))
        m.ring("2A1822", r, .024, (0, 0, dz), tilt, seg=60, arc=(a0, a1), side=8); m.ring("FF2A3D*3.4", r + .016, .0075, (0, 0, dz), tilt, seg=60, arc=(a0 + 4, a1 - 4), side=6)
        for e in (a0, a1): q = Euler([math.radians(v) for v in tilt]).to_matrix(); p = Vector((0, 0, dz)) + q @ Vector((math.cos(math.radians(e)) * r, math.sin(math.radians(e)) * r, 0)); m.ball("FF5A46*5", p, .0165, seg=10, rings=8)
    m.part("bits", (0, 0, .17)); pick = random.Random(3)
    for k in range(14): a = pick.uniform(0, 6.28); p = Vector(P(a, pick.uniform(.22, .32), .17 + pick.uniform(-.06, .09))); m.shard("3A222E" if k % 3 else "FF3A46*4", p, p + Vector((pick.uniform(-.03, .03), pick.uniform(-.03, .03), pick.uniform(.015, .04))), .008, seed=k, sides=4)

@look("ORBIT RINGS", "8AF4FF", "4A1E9E", (.35, 1, .42), .8)
def halo_rings(m):
    for k, (r, c, tilt) in enumerate(((.330, "4FEFFF*3", (14, 0, 0)), (.268, "A66BFF*3.4", (-18, 22, 0)), (.205, "FF6BD0*3", (10, -30, 0)))):
        m.part(f"ring{k}", (0, 0, .20)); m.ring(c, r, .0095, (0, 0, .20), tilt, seg=60, side=8); q = Euler([math.radians(v) for v in tilt]).to_matrix()
        for j in range(2 + k): a = 2 * math.pi * j / (2 + k) + k; m.ball(c, Vector((0, 0, .20)) + q @ Vector((math.cos(a) * r, math.sin(a) * r, 0)), .026 - k * .004, seg=14, rings=10)
    m.part("core", (0, 0, .20)); m.shard("DFFBFF*2.4", (0, 0, .135), (0, 0, .265), .040, seed=2, shoulder=.5)

@look("DEMON HORNS", "FF7A4A", "3A0A14")
def horns_demon(m):
    m.part("body")
    for s in (-1, 1):
        pts = smooth([(s * .105, .02, -.075), (s * .190, .04, .010), (s * .265, .03, .120), (s * .270, -.01, .250), (s * .190, -.04, .365)], 7); n = len(pts); rad = [.058 * (1 - i / (n - 1)) ** .8 + .002 for i in range(n)]
        cut = (0, 9, 18, n - 1)
        for (a, b), c in zip(zip(cut, cut[1:]), ("8E1B22", "5A1420", "22101A")): m.tube(c, pts[a:b + 1], rad[a:b + 1], 12)
        for i in range(2, n - 6, 3):
            d = (pts[i + 1] - pts[i - 1]).normalized(); e = Vector((0, 0, 1)).rotation_difference(d).to_euler(); m.ring("6E1822" if i < 9 else "3A121C", rad[i] * .98, .0085, pts[i], [math.degrees(v) for v in e], seg=16, side=6)
        m.tube("FF5A1F*4", [p + Vector((s * rad[i] * .55 * math.cos(i * .9), rad[i] * .86, rad[i] * .3 * math.sin(i * .9))) for i, p in enumerate(pts)][1:16], .0052, 6)
        m.ring("3A121C", .060, .014, pts[0] + Vector((0, 0, .006)), (0, s * 48, 0), seg=18, side=8)

@look("PROPELLER CAP", "FFE56B", "2B74D8")
def hat_propeller(m):
    m.part("body"); cols = ("E8392F", "FFC81E", "2E8BE8", "35B45A"); R = .250
    prof = [(R + .004, -.150), (R + .004, -.110)] + [(R * math.cos(t), -.110 + R * .92 * math.sin(t)) for t in [math.pi / 2 * i / 9 for i in range(1, 10)]]
    m.lathe(None, prof, seg=48, paint=lambda a, i: cols[int(a * 8) % 4]); m.ring("F4F1E8", R + .004, .012, (0, 0, -.145), seg=48, side=8)
    m.ball("2E8BE8", (0, .245, -.140), (.165, .130, .018), (-8, 0, 0), seg=24, rings=10); m.ball("FFC81E", (0, 0, .122), (.030, .030, .016), seg=14, rings=8); m.tube("8E979E^", [(0, 0, .12), (0, 0, .190)], .0085, 8)
    m.part("spin", (0, 0, .195))
    for s in (0, 180):
        m.plate("E8392F" if s else "FFC81E", [(.012, -.016), (.060, -.034), (.175, -.030), (.205, 0), (.175, .030), (.060, .034), (.012, .016)], .010, (0, 0, .195), (76, 0, s))
    m.ball("F4F1E8", (0, 0, .200), .021, seg=14, rings=10)

@look("CAT EARS", "FF9FD2", "3B2A8C")
def ears_cat(m):
    m.part("body"); R = .252
    m.ring("2A2433", R, .014, (0, .0, -.235), (90, 0, 0), seg=60, arc=(14, 166), side=8, squash=1.5)
    for s, n in ((-1, "earL"), (1, "earR")):
        m.part(n, (s * .150, 0, -.045)); a = s * 28
        shape = [(-.092, 0), (-.080, .070), (-.045, .150), (0, .205), (.045, .150), (.080, .070), (.092, 0), (.050, -.024), (-.050, -.024)]
        m.plate("2A2433", shape, .052, (s * .150, 0, -.045), (0, a, 0), True); m.plate("FF86C2*1.1", [(x * .62, z * .66 + .016) for x, z in shape], .010, (s * .150, .029, -.045), (0, a, 0))
        q = Matrix.Rotation(math.radians(a), 3, 'Y')
        m.tube("FF5CB4*3.2", [Vector((s * .150, .004, -.045)) + q @ Vector((x * 1.04, 0, z * 1.02)) for x, z in shape[:7]], .0068, 6)

@look("PARTY HAT", "FFF08A", "D8348F")
def hat_party(m):
    m.part("body"); cols = ("FF4F9A", "FFFFFF", "38C6F4", "FFFFFF", "FFD23E", "FFFFFF"); n = 22
    m.lathe(None, [(.150 * (1 - i / n) + .004, -.050 + .400 * i / n) for i in range(n + 1)], seg=48, turn=9.0, paint=lambda a, i: cols[int(a * 12) % 6])
    m.ring("FFD23E", .154, .011, (0, 0, -.050), seg=40, side=8); pick = random.Random(1)
    for k in range(34):
        v = Vector((pick.gauss(0, 1), pick.gauss(0, 1), pick.gauss(0, 1))).normalized(); p = Vector((0, 0, .365)); m.tube(("FFD23E", "FF4F9A", "38C6F4")[k % 3], [p, p + v * .066], [.013, .004], 5)

@look("TRAFFIC CONE", "FFC27A", "D0431A")
def hat_cone(m):
    m.part("body"); m.box("FF6A1A", (0, 0, -.070), (.430, .430, .034), (0, 0, 0), .012)
    r = lambda z: .172 - (z + .055) * .335
    for z0, z1, c in ((-.055, .070, "FF6A1A"), (.070, .165, "F7F7F2"), (.165, .250, "FF6A1A"), (.250, .315, "F7F7F2"), (.315, .425, "FF6A1A")): m.lathe(c, [(0, z0), (r(z0), z0), (r(z1), z1), (0, z1)], seg=36)

@look("BIG BRAIN", "FFC2D8", "8A3FB8", (.62, 1.0, .62))
def brain(m):
    m.part("body", (0, 0, .02)); pick = random.Random(12); c = Vector((0, -.005, .075)); size = Vector((.205, .235, .165))
    m.ball("D9718F", c, tuple(size * .94), seg=30, rings=20); m.ball("C9607F", (0, -.185, -.020), (.100, .070, .062), seg=18, rings=12)
    for k in range(6): m.tube("D9718F", [(math.sin(t) * .100, -.185 - math.cos(t) * .070, -.055 + k * .016) for t in [-1.4 + .28 * j for j in range(11)]], .010, 6)
    def on(lat, lon, up=1.0): return c + Vector((math.sin(lon) * math.cos(lat) * size.x, math.cos(lon) * math.cos(lat) * size.y, math.sin(lat) * size.z)) * up
    # Folds wander over each half and never cross the gap in the middle
    for s in (-1, 1):
        for row in range(8):
            lat0 = -.55 + row * .235; pts = []; n = 26
            for j in range(n):
                t = j / (n - 1); lon = .13 + t * (math.pi - .26); lat = lat0 + .105 * math.sin(t * 21 + row * 1.7 + (s > 0)) + .05 * math.sin(t * 9 + row)
                gap = .034 / max(.12, math.cos(lat)); q = on(min(1.42, lat), max(gap, lon), 1.0); pts.append((s * max(.022, abs(q.x)), q.y, q.z))
            m.tube("FF9FBE" if row % 2 else "F78FB0", smooth(pts, 2), .0205, 8)
    for a, z in ((-.9, .16), (.5, .22), (1.5, .14)): m.tube("FFF27A*4", smooth([P(a, .235, z), P(a + .10, .285, z + .05), P(a - .04, .300, z + .08), P(a + .10, .365, z + .14)], 2), .0065, 5)
@look("BANANA CROWN", "FFF19A", "3F8F3A")
def crown_banana(m):
    m.part("body"); R = .196
    for k in range(3): pts = [(math.sin(t) * (R + .010 * math.cos(4 * t + k * 2.1)), math.cos(t) * (R + .010 * math.cos(4 * t + k * 2.1)), -.055 + .016 * math.sin(4 * t + k * 2.1)) for t in around(48)]; m.tube(("6E8F3A", "4F6E2A", "8A6B3A")[k], pts, .0125, 7, closed=True)
    for k, a in enumerate(around(8)):
        h = .27 if k % 2 == 0 else .20; pts = smooth([P(a, R + .004, -.055), P(a, R + .050, h * .32), P(a, R + .052, h * .72), P(a, R + .002, h)], 5); n = len(pts)
        rad = [.012 + .024 * math.sin(math.pi * min(1, .10 + .86 * i / (n - 1))) for i in range(n)]
        m.tube("FFD633" if k % 2 == 0 else "F5C21E", pts, rad, 7); m.ball("5A3F1E", pts[-1], .014, seg=8, rings=6); m.ball("7A9A3A", pts[0], .017, seg=8, rings=6)
        m.ball("4F9A45", P(a + .39, R + .024, -.012), (.034, .012, .020), (-24, 0, -math.degrees(a + .39)), seg=10, rings=6)

@look("SPACE BUBBLE", "BFF4FF", "2A2F7A")
def bubble(m):
    m.part("body"); c = (0, 0, -.225)
    m.ball("A8ECFF~.13", c, .385, seg=36, rings=22); m.ring("E9EEF4", .270, .040, (0, 0, -.500), seg=44, side=12); m.ring("FF7A2E", .285, .014, (0, 0, -.462), seg=44, side=8)
    for a in (.5, 2.6): m.ball("39434E", P(a, .305, -.500), .018, seg=10, rings=8)
    m.tube("FFFFFF~.75*1.4", [Vector(c) + Vector((math.sin(t) * -.31, .19, math.cos(t) * .31)) for t in [.35 + .09 * k for k in range(10)]], taper(10, .014, .003), 6)
    m.tube("8E979E^", [(.18, -.05, .100), (.215, -.06, .235)], .0065, 6); m.ball("FF3B4E*4", (.217, -.061, .246), .020, seg=12, rings=8)
    m.part("_stars"); pick = random.Random(5)
    for k in range(10): m.ball("FFFFFF*4", (pick.uniform(-.25, .25), pick.uniform(-.1, .1), -.225 + pick.uniform(-.2, .25)), .006, seg=6, rings=4)

@look("UNICORN HORN", "FFD9F4", "7A6BE8")
def horn_unicorn(m):
    m.part("body"); n = 40; at = Vector((0, .115, -.050)); d = Vector((0, .42, 1)).normalized(); q = Vector((0, 0, 1)).rotation_difference(d).to_matrix()
    for k in range(8):
        a, b = k / 8, (k + 1) / 8; m.tube(hue(.92 + k * .075, .34, 1), [at + d * .46 * a, at + d * .46 * b], [.050 * (1 - a) + .002, .050 * (1 - b) + .002], 16)
    m.tube("FFE9A8*1.6", [at + d * (.46 * i / n) + q @ (Vector((math.cos(i * .62), math.sin(i * .62), 0)) * (.050 * (1 - i / n) + .002)) for i in range(n)], taper(n, .0105, .002), 6)
    for s in (-1, 1): m.ball("FFFFFF", (s * .150, .01, .020), (.030, .018, .070), (0, s * 24, 0), seg=14, rings=10); m.ball("FFB4DC", (s * .150, .022, .018), (.017, .014, .048), (0, s * 24, 0), seg=12, rings=8)
    for k in range(5): m.tube(hue(.55 + k * .10, .45, 1), smooth([(-.04 + k * .018, .06 - k * .035, .015), (.05, .02 - k * .05, .055), (.14 + k * .012, -.02 - k * .05, .010), (.20, -.02 - k * .045, -.080)], 4), taper(13, .030, .004), 8)

@look("CHICKEN", "FFF3C4", "D9632E")
def chicken(m):
    m.part("body", (0, 0, 0)); m.ball("FBF8F0", (0, -.01, .085), (.118, .150, .108), (12, 0, 0), seg=22, rings=14)
    for k, s in enumerate((-1, 0, 1)): m.feather("E9E2D2", (0, .150), 76 + s * 20, .125, .055, 0)
    for me, c in m.parts["body"]["objs"][-3:]: me.transform(Matrix.Translation((0, -.13, -.05)) @ Matrix.Rotation(math.radians(90), 4, 'Z') @ Matrix.Rotation(math.radians(0), 4, 'X'))
    for s in (-1, 1): m.ball("EFE8D8", (s * .108, -.015, .095), (.024, .085, .058), (16, 0, s * 6), seg=14, rings=8); m.tube("F2A32E", [(s * .045, .02, .01), (s * .050, .05, -.035), (s * .055, .10, -.040)], [.012, .010, .006], 6)
    m.part("head", (0, .085, .160)); m.tube("FBF8F0", [(0, .07, .13), (0, .115, .215)], [.075, .060], 16); m.ball("FBF8F0", (0, .125, .235), (.064, .064, .066), seg=18, rings=12)
    for k, (y, z) in enumerate(((.150, .300), (.122, .318), (.092, .308))): m.ball("E0252F", (0, y, z), (.013, .021, .025), seg=10, rings=8)
    m.tube("F5A623", [(0, .175, .236), (0, .232, .222)], [.023, .002], 8, .8); m.ball("E0252F", (0, .180, .196), (.012, .012, .023), seg=10, rings=8)
    for s in (-1, 1): m.ball("16120F", (s * .052, .160, .250), .0115, seg=10, rings=8); m.ball("FFFFFF", (s * .058, .168, .255), .004, seg=6, rings=4)

@look("NEON CONE", "8CF7FF", "7A2AE0", None, .9)
def cone_neon(m):
    m.part("body", (0, 0, 0)); n = 36
    for k in range(n):
        a, b = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n; c = hue(.50 + .42 * (.5 - .5 * math.cos(a)), .82, 1)
        bm = bmesh.new(); t = bm.verts.new((0, 0, .175)); p, q = bm.verts.new((math.cos(a) * .45, math.sin(a) * .45, -.105)), bm.verts.new((math.cos(b) * .45, math.sin(b) * .45, -.105)); bm.faces.new((t, p, q)); bm.faces.new((t.co and bm.verts.new((0, 0, .1745)), bm.verts.new((math.cos(b) * .4499, math.sin(b) * .4499, -.1055)), bm.verts.new((math.cos(a) * .4499, math.sin(a) * .4499, -.1055))))
        m.add(bm, c + "~.42*1.3", False); m.tube(c + "*3.2", [(math.cos(a) * .45, math.sin(a) * .45, -.105), (math.cos(b) * .45, math.sin(b) * .45, -.105)], .0075, 6)
    m.ball("FFFFFF*3", (0, 0, .176), .014, seg=10, rings=8)

# ================================================================ BACK: the origin sits on the back between the shoulders, things reach to -y
BEHIND = (.32, -1.0, .22)
def bird_wing(m, s, side, arm, layers, seed=0):
    """One wing: `arm` is a curve in x/z, every layer hangs feathers from it."""
    pick = random.Random(seed)
    curve = smooth([(x, 0, z) for x, z in arm], 8); n = len(curve)
    for part, lo, hi in (("wing", 0.0, .56), ("tip", .56, 1.01)):
        pv = curve[0] if part == "wing" else curve[int(n * .56)]; sweep = lambda x: -.035 - .20 * x * x
        m.part(part + side, (s * pv.x, sweep(pv.x), pv.z), "" if part == "wing" else "wing" + side)
        for li, (count, l0, l1, w, a0, a1, bend, y, col, tipc) in enumerate(layers):
            for i in range(count):
                t = i / (count - 1)
                if not lo <= t < hi: continue
                p = curve[min(n - 1, int(t * (n - 1)))]; ang = a0 + (a1 - a0) * t ** 1.25 + pick.uniform(-2, 2); L = (l0 + (l1 - l0) * math.sin(t * math.pi * .56)) * pick.uniform(.95, 1.04)
                before = len(m.parts[m.cur]["objs"]); c = col(t) if callable(col) else col; tc = tipc(t) if callable(tipc) else tipc
                m.feather(c, (p.x, p.z), ang, L, w * (1 + .15 * t), 0, bend, tipc=tc)
                for me, _ in m.parts[m.cur]["objs"][before:]:
                    for v in me.vertices: v.co.y += sweep(max(0, v.co.x)) + y; v.co.x *= s
                    if s < 0: me.flip_normals()
        seg = [q for i, q in enumerate(curve) if lo <= i / (n - 1) <= hi + .04]
        rad = [.046 * (1 - i / (n - 1)) + .016 for i, q in enumerate(curve) if lo <= i / (n - 1) <= hi + .04]
        c = layers[-1][8]; m.tube(c(lo) if callable(c) else c, [(s * q.x, sweep(q.x) - .012, q.z) for q in seg], rad, 10)
ARM = ((.05, -.02), (.17, .34), (.40, .68), (.72, .80), (1.02, .66))

@look("ANGEL WINGS", "DDF0FF", "3F8AE0", BEHIND, .8, 1.16)
def wings_angel(m):
    for s, n in ((-1, "L"), (1, "R")):
        bird_wing(m, s, n, ARM, ((14, .62, 1.22, .165, -98, -30, 16, .0, "E6EDF8", "FFFFFF"), (13, .44, .80, .150, -100, -38, 12, -.024, "FFFFFF", "FFEBB0"), (12, .26, .46, .130, -102, -44, 8, -.048, "F2F6FC", None), (10, .14, .25, .105, -104, -48, 6, -.066, "FFFFFF", None)), 1)

@look("PHOENIX WINGS", "FFDE6A", "A8180C", BEHIND, .8, 1.16)
def wings_phoenix(m):
    for s, n in ((-1, "L"), (1, "R")):
        bird_wing(m, s, n, ARM, ((14, .66, 1.32, .150, -98, -22, 24, .0, lambda t: mix("B8160E", "E8420E", t), lambda t: "FF9A1E*3"), (13, .46, .84, .140, -100, -32, 16, -.024, "F2600F", lambda t: "FFC23A*2.6"), (12, .27, .48, .125, -102, -40, 8, -.048, "FF8A1C", "FFE07A*2.2"), (10, .15, .26, .100, -104, -46, 6, -.066, "FFC23A", None)), 2)

@look("DEMON WINGS", "FF7A5E", "2A0A1C", BEHIND, .5, 1.10)
def wings_demon(m):
    skin, bone, claw = "8E1626", "2B141E", "D8C9B0"
    for s, n in ((-1, "L"), (1, "R")):
        sw = lambda x: -.05 - .16 * x * x
        W = Vector((.52, .56)); tips = [Vector(v) for v in ((1.30, .62), (1.26, .06), (.94, -.36), (.52, -.50))]; root = Vector((.05, -.16))
        m.part("wing" + n, (s * .05, -.05, 0)); at = lambda v, d=0.0: (s * v.x, sw(v.x) + d, v.y)
        arm = smooth([(.05, 0, .02), (.24, 0, .34), (W.x, 0, W.y)], 6); m.tube(bone, [(s * p.x, sw(p.x), p.z) for p in arm], taper(len(arm), .044, .030), 10)
        fingers = []
        for t in tips:
            bow = (W + t) / 2 + Vector((-(t - W).y, (t - W).x)).normalized() * .055 * (1 if t.y > -.2 else .6); f = smooth([(W.x, 0, W.y), (bow.x, 0, bow.y), (t.x, 0, t.y)], 7); fingers.append([Vector((p.x, p.z)) for p in f]); m.tube(bone, [(s * p.x, sw(p.x), p.z) for p in f], taper(len(f), .024, .005), 8)
        edge = [[Vector((p.x, p.y)) for p in smooth([(W.x, W.y, 0), (.36, .12, 0), (root.x, root.y, 0)], 7)]]
        for a, b in zip(fingers, fingers[1:] + edge):
            for lay, (k0, k1, c) in enumerate(((0, 1, skin),)):
                bm = bmesh.new(); N = len(a); M = 6; grid = []
                for i in range(N):
                    row = []
                    for j in range(M + 1):
                        u = j / M; p = a[i].lerp(b[min(i, len(b) - 1)], u); sag = (i / (N - 1)) ** 2 * math.sin(math.pi * u) * .24; p = p.lerp(W, sag); row.append(bm.verts.new((s * p.x, sw(p.x) + .030 * math.sin(math.pi * u) * (i / (N - 1)), p.y)))
                    grid.append(row)
                for p, q in zip(grid, grid[1:]):
                    for j in range(M): bm.faces.new((p[j], q[j], q[j + 1], p[j + 1]))
                bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); g = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.008); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, c)
        for f in fingers[:3]:
            m.tube("FF3A2A*1.8", [(s * p.x, sw(p.x) - .020, p.y) for p in f[3:-3]], .0045, 5)
        m.tube(claw, [at(W), at(W + Vector((.02, .09)), -.01), at(W + Vector((-.04, .15)), .02)], [.026, .017, .002], 8)

@look("ICE WINGS", "9AE8FF", "123A94", BEHIND, .7, 1.18)
def wings_ice(m):
    pick = random.Random(6)
    for s, n in ((-1, "L"), (1, "R")):
        for part, rng in (("wing", range(0, 5)), ("tip", range(5, 9))):
            m.part(part + n, (s * (.06 if part == "wing" else .56), -.06, .06 if part == "wing" else .42), "" if part == "wing" else "wing" + n)
            for i in rng:
                t = i / 8; b = Vector((.10 + t * .56, 0, .04 + math.sin(t * 1.9) * .62)); ang = math.radians(-92 + t * 112); L = (.62, .78, .92, 1.04, 1.12, 1.12, 1.02, .84, .60)[i]
                d = Vector((math.cos(ang), 0, math.sin(ang))); y = -.06 - t * .10 - (i % 2) * .025; w = lambda v: (s * v.x, y + v.y, v.z)
                m.shard("54BDF0" if i % 2 else "7FD6FA", w(b), w(b + d * L), .088 - t * .018, "E9FCFF", seed=i + 3, flat=.45, shoulder=.62); m.shard("B8F4FF*1.7", w(b + d * .05 + Vector((0, -.020, 0))), w(b + d * L * .60 + Vector((0, -.020, 0))), .026, seed=i + 20, flat=.6)
            for i in range(4): t = pick.uniform(.0, .5) + (.5 if part == "tip" else 0); p = Vector((.12 + t * 1.0, -.08, .30 + pick.uniform(-.35, .4))); m.shard("DDF9FF", (s * p.x, p.y, p.z), (s * (p.x + .03), p.y, p.z + pick.uniform(.05, .11)), .014, seed=i + 50, sides=4)

@look("BUTTERFLY", "FFD98A", "5A2AC8", BEHIND)
def wings_butterfly(m):
    def shape(pts, k=1.0, c=(0, 0)): return [((x - c[0]) * k + c[0], (z - c[1]) * k + c[1]) for x, z in pts]
    up = [(p.x, p.z) for p in smooth([(.03, 0, .02), (.16, 0, .36), (.52, 0, .74), (.90, 0, .80), (1.02, 0, .58), (.88, 0, .26), (.56, 0, .04), (.20, 0, -.03)], 5)]
    dn = [(p.x, p.z) for p in smooth([(.03, 0, -.02), (.26, 0, -.02), (.58, 0, -.08), (.74, 0, -.32), (.60, 0, -.62), (.40, 0, -.58), (.30, 0, -.78), (.20, 0, -.50), (.08, 0, -.26)], 5)]
    for s, n in ((-1, "L"), (1, "R")):
        for part, pts, cols, c in (("wing", up, ("FF9A1E*1.2", "FFC94A*1.3", "FFF0A8*1.4"), (.42, .30)), ("tip", dn, ("3E8BFF*1.2", "66C8FF*1.3", "C8F2FF*1.4"), (.36, -.28))):
            m.part(part + n, (s * .03, -.04, 0)); m.plate("1B1424", [(s * x, z) for x, z in pts], .014, (0, -.055, 0))
            for k, col in enumerate(cols): m.plate(col, [(s * x, z) for x, z in shape(pts, (.80, .56, .32)[k], (c[0] * (.92 - k * .06), c[1] * (.92 - k * .06)))], .018 + k * .005, (0, -.055, 0))
            for x, z in (shape(pts, .915, c)[8:26:3] if part == "wing" else shape(pts, .90, c)[10:28:3]): m.ball("FFFFFF", (s * x, -.055, z), (.017, .012, .017), seg=8, rings=6)
            mid = Vector((s * .05, -.068, 0))
            for x, z in (pts[10], pts[16], pts[22], pts[27]): m.tube("1B1424", [mid, (s * x * .86, -.068, z * .86)], [.010, .003], 6)
    m.part("body"); m.ball("1B1424", (0, -.06, -.04), (.038, .040, .24), seg=14, rings=12)
    for s in (-1, 1): m.tube("1B1424", smooth([(s * .01, -.06, .19), (s * .06, -.06, .30), (s * .14, -.06, .34)], 4), taper(9, .007, .003), 5); m.ball("FFC94A*2", (s * .145, -.06, .342), .013, seg=8, rings=6)

@look("NEON WINGS", "3A2A8A", "120A2E", BEHIND, .7, 1.14)
def wings_neon(m):
    for s, n in ((-1, "L"), (1, "R")):
        for part, rng in (("wing", range(0, 4)), ("tip", range(4, 7))):
            m.part(part + n, (s * (.06 if part == "wing" else .50), -.06, .04 if part == "wing" else .36), "" if part == "wing" else "wing" + n)
            for i in rng:
                t = i / 6; c = mix("FF2EA6", "35F0FF", t) + "*3.4"; b = Vector((.08 + t * .46, 0, .04 + math.sin(t * 1.8) * .54)); ang = math.radians(-96 + t * 116); L = (.66, .84, 1.02, 1.16, 1.20, 1.06, .80)[i]; w = .115
                d = Vector((math.cos(ang), 0, math.sin(ang))); u = Vector((-d.z, 0, d.x)); y = -.06 - t * .10
                loop = [b, b + d * L * .30 + u * w * .55, b + d * L * .72 + u * w * .60, b + d * L, b + d * L * .78 - u * w * .30, b + d * L * .30 - u * w * .45]
                m.tube(c, [(s * p.x, y, p.z) for p in loop], .0165, 7, closed=True); m.plate(mix("FF2EA6", "35F0FF", t) + "~.14*1.2", [(s * p.x, p.z) for p in loop], .004, (0, y, 0))

@look("ROYAL CAPE", "FFC2B0", "7A0F1E", BEHIND)
def cape_royal(m):
    m.part("collar"); pick = random.Random(3)
    for k in range(13): t = -1 + 2 * k / 12; m.ball("F7F4EC", (t * .245, .015 - .070 * (1 - t * t), .020 + .030 * (1 - abs(t))), (.050, .046, .046), seg=12, rings=8)
    for k in range(9): t = -1 + 2 * (k + .5) / 9; m.ball("1B1720", (t * .24, -.030 - .072 * (1 - t * t), .010 + .03 * pick.uniform(-1, 1)), (.008, .006, .017), seg=8, rings=6)
    for s in (-1, 1): m.ball(GOLD, (s * .215, .055, .010), (.036, .018, .036), seg=16, rings=10); m.ball("E0163C", (s * .215, .072, .010), .016, seg=12, rings=8)
    m.ring(GOLD, .215, .010, (0, .055, .008), (18, 0, 0), seg=40, arc=(200, 340), side=6)
    m.part("_cloth"); cape_cloth(m, lambda u, v: GOLD if v > .955 or u < .035 or u > .965 else "FFD34A" if (int(u * 6) + int(v * 9)) % 2 == 0 and abs(u * 6 % 1 - .5) < .10 and abs(v * 9 % 1 - .5) < .15 else mix("CE1834", "820A1E", step(.5 + .5 * math.sin(u * 26))))

def step(t, n=9): return round(max(0, min(1, t)) * n) / n
def cape_cloth(m, paint, W=84, H=96):
    def at(u, v): w = .23 + .27 * v; f = math.sin(u * 23) * .030 * v; return Vector(((u - .5) * 2 * w, -.035 - .20 * v ** 1.6 - f - .05 * math.sin(v * 3), .01 - 1.10 * v))
    groups = {}
    for i in range(H):
        for j in range(W): groups.setdefault(paint((j + .5) / W, (i + .5) / H), []).append((i, j))
    for c, cells in groups.items():
        bm = bmesh.new()
        for i, j in cells:
            q = [bm.verts.new(at(a / W, b / H)) for a, b in ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))]; bm.faces.new(q)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); m.add(bm, c)

@look("GALAXY CAPE", "FFB0F4", "0E0A34", BEHIND)
def cape_galaxy(m):
    m.part("collar"); pick = random.Random(8)
    for k in range(9): t = -1 + 2 * k / 8; m.shard("4B3FB8", (t * .22, .0 - .055 * (1 - t * t), -.01), (t * .29, -.01 - .10 * (1 - t * t), .085 + .05 * (1 - abs(t))), .036, "B9A8FF*1.4", seed=k, flat=.5)
    for s in (-1, 1): m.ball("8CF7FF*2.4", (s * .205, .060, .0), .024, seg=14, rings=10); m.ring(GOLD, .034, .008, (s * .205, .058, .0), (90, 0, 0), seg=20, side=6)
    m.part("_cloth")
    def night(u, v):
        d = abs((u - .5) * 1.1 + (v - .55) * .7 + .10 * math.sin(v * 9)); star = random.Random(int(u * 84) * 191 + int(v * 96) * 7).random()
        if star > .985: return "FFFFFF*3"
        return mix("F88AF4", "4030B8", step(d * 5.5)) + "*.9" if d < .18 else mix("3A2AA8", "0C0A2C", step((d - .18) * 2.6))
    cape_cloth(m, night)

@look("SHADOW CLOAK", "A68CFF", "0A0812", BEHIND)
def cape_shadow(m):
    m.part("collar")
    for k in range(11): t = -1 + 2 * k / 10; m.tube("17131F", smooth([(t * .20, .01 - .05 * (1 - t * t), -.02), (t * .27, -.01 - .09 * (1 - t * t), .070), (t * .31, .01 - .10 * (1 - t * t), .165 - abs(t) * .05)], 3), taper(7, .034, .003), 6, .5)
    m.ball("9A5CFF*4", (0, .070, -.015), (.024, .014, .030), seg=14, rings=10)
    m.part("_cloth"); cape_cloth(m, lambda u, v: mix("1A1526", "0C0912", step(.5 + .5 * math.sin(u * 26))) if v < .80 + .10 * math.sin(u * 37) + .07 * math.sin(u * 91) else "8A50F0*2" if v < .83 + .10 * math.sin(u * 37) + .07 * math.sin(u * 91) else "0E0B16~0")

@look("JETPACK", "FFD08A", "3A4A6A", BEHIND)
def jetpack(m):
    m.part("body"); red, white, steel, dark = "D93A2B", "F4F1EA", "AEB8C2^", "2A2F38"
    for s in (-1, 1):
        x = s * .135; m.lathe(red, [(0, .20), (.030, .195), (.070, .150), (.092, .080), (.096, -.17), (.080, -.235), (0, -.235)], (x, -.125, -.05), seg=26); m.lathe(white, [(.0975, -.02), (.0995, -.02), (.0995, .045), (.0975, .045)], (x, -.125, -.05), seg=26)
        m.lathe(steel, [(.050, -.235), (.055, -.255), (.082, -.330), (.074, -.332), (.045, -.258)], (x, -.125, -.05), seg=22); m.lathe("FFB23A*4", [(0, -.300), (.060, -.300), (.060, -.306), (0, -.306)], (x, -.125, -.05), seg=18)
        m.tube(dark, smooth([(s * .10, -.03, .16), (s * .19, .05, .19), (s * .20, .17, .05), (s * .15, .18, -.14)], 4), .017, 6, .6); m.plate(red, [(0, 0), (s * .135, -.115), (s * .135, -.215), (0, -.150)], .016, (s * .225, -.125, -.04))
        m.ball(GOLD, (x, -.218, .055), .014, seg=8, rings=6)
    m.box(dark, (0, -.115, -.03), (.115, .110, .260), (0, 0, 0), .018); m.box(steel, (0, -.175, .040), (.080, .014, .060), (0, 0, 0), .005)
    for k, c in enumerate(("35F08A*4", "FFD23E*4", "FF4A3A*4")): m.ball(c, (-.024 + k * .024, -.186, .040), .0085, seg=8, rings=6)
    m.part("_flames")
    for s in (-1, 1):
        for c, r, L in (("FF6A14~.5*2.4", .058, .40), ("FFD24A*3", .034, .26), ("FFFFFF*3", .018, .15)): m.tube(c, [(s * .135, -.125, -.375), (s * .135, -.125, -.375 - L * .4), (s * .135, -.125, -.375 - L)], [r, r * .9, .002], 12)

@look("TWIN KATANAS", "FFB8C4", "2A1A3E", BEHIND)
def katanas(m):
    m.part("body")
    for s in (-1, 1):
        q = Matrix.Rotation(math.radians(s * 40), 3, 'Y'); y = -.060 - (s > 0) * .040
        def w(x, d, z): return Vector((0, y + d, .02)) + q @ Vector((x, 0, z))
        n = 13; bow = lambda t: .045 * (t * t)
        m.tube("1C1A24" if s < 0 else "7A1424", [w(bow(k / 12 * 1.0), 0, .20 - .82 * k / 12) for k in range(n)], .024, 8, .72); m.tube(GOLD, [w(bow(1.0), 0, -.62), w(bow(1.03), 0, -.645)], .026, 8, .72)
        m.lathe(GOLD, [(0, -.006), (.050, -.006), (.050, .006), (0, .006)], w(0, 0, .225), (0, s * 40, 0), seg=18, scale=(1, .72, 1)); m.tube("F1EDE4", [w(0, 0, .235), w(-.006, 0, .475)], .0175, 8, .8)
        for k in range(6): z = .255 + k * .035; m.tube("B3203A" if s > 0 else "2B4FB8", [w(-.017, -.013, z), w(.017, -.013, z + .022)], .0055, 5); m.tube("B3203A" if s > 0 else "2B4FB8", [w(.017, -.014, z), w(-.017, -.014, z + .022)], .0055, 5)
        m.ball(GOLD, w(-.007, 0, .482), (.019, .016, .012), seg=10, rings=8)
        for z in (.06, -.16): m.ring("B3203A" if s < 0 else "E8C24A", .027, .0085, w(bow((.2 - z) / .82), 0, z), (0, s * 40, 0), seg=16, side=6)
    m.tube("5A3A24", smooth([(-.22, .10, .16), (-.10, -.03, .06), (.10, -.03, -.10), (.22, .10, -.22)], 4), .016, 6, .5)

@look("WIND-UP KEY", "FFE9A8", "7A4A1E", BEHIND)
def windup(m):
    m.part("spin", (0, -.10, -.06)); br, br2 = "E8B23A^", "FFD978^"
    m.tube(br, [(0, .02, -.06), (0, -.34, -.06)], .026, 12); m.tube(br2, [(0, -.05, -.06), (0, -.08, -.06)], .046, 14)
    for s in (-1, 1): m.ring(br, .108, .026, (s * .130, -.36, -.06), (90, 0, 0), seg=36, side=10)
    m.ball(br2, (0, -.36, -.06), (.040, .034, .040), seg=14, rings=10); m.part("body"); m.lathe("8A5A1E^", [(0, -.012), (.062, -.012), (.062, .010), (0, .010)], (0, -.004, -.06), (90, 0, 0), seg=22)

@look("LOOT BAG", "FFE07A", "5A3A1E", BEHIND)
def lootbag(m):
    m.part("body"); sack, rope = "A9774A", "E2C18A"; pick = random.Random(14)
    m.lathe(sack, [(0, -.42), (.13, -.41), (.215, -.33), (.235, -.20), (.195, -.06), (.110, .045), (.078, .085)], (0, -.225, .04), seg=26, wave=.012, waves=5); m.lathe(sack, [(.078, .085), (.105, .118), (.150, .160), (.135, .165), (.080, .125), (0, .115)], (0, -.225, .04), seg=26, wave=.030, waves=6)
    m.ring(rope, .086, .015, (0, -.225, .125), seg=26, side=7); m.tube(rope, smooth([(.08, -.225, .12), (.14, -.27, .05), (.10, -.31, -.02)], 4), .010, 6)
    for k in range(16):
        a, r = pick.uniform(0, 6.28), pick.uniform(0, .10); m.lathe(GOLD if k % 3 else GOLD2, [(0, -.006), (.036, -.006), (.036, .006), (0, .006)], (math.cos(a) * r, -.225 + math.sin(a) * r, .185 + pick.uniform(-.02, .05)), (pick.uniform(-60, 60), pick.uniform(-60, 60), 0), seg=16)
    m.shard("FF4F7A", (.05, -.26, .18), (.075, -.29, .275), .030, "FFB0C8", seed=2, shoulder=.5); m.shard("4FD0FF", (-.06, -.24, .18), (-.085, -.27, .262), .027, "D0F6FF", seed=3, shoulder=.5)
    m.plate("6E4726", [(-.05, -.05), (.05, -.05), (.05, .05), (-.05, .05)], .008, (.02, -.462, -.17), (0, 12, 0))

@look("BALLOONS", "BFEFFF", "E8508A", (.30, -1.0, .10))
def balloons(m):
    spots = ((-.20, -.16, .92, "FF4F6E", .165), (.20, -.20, .98, "FFC93C", .165), (0, -.30, 1.16, "3FA9F5", .175), (-.32, -.28, 1.22, "5AD06A", .150), (.33, -.24, 1.28, "B46BFF", .155))
    for k, (x, y, z, c, r) in enumerate(spots):
        m.part(f"balloon{k}", (0, -.05, 0)); m.lathe(c, [(0, -1.18), (.10, -1.12), (.45, -.78), (.82, -.25), (.97, .25), (.86, .68), (.50, .94), (0, 1.02)], (x, y, z), seg=22, scale=(r, r, r)); m.lathe(c, [(0, -1.12), (.16, -1.30), (0, -1.26)], (x, y, z), seg=10, scale=(r, r, r))
        m.ball("FFFFFF~.55", (x - r * .38, y - r * .72, z + r * .48), (r * .16, r * .08, r * .24), (0, 24, 0), seg=10, rings=8); m.tube("F1EDE4", smooth([(0, -.05, 0), (x * .25, y * .5 - .03, z * .35), (x, y, z - r * 1.28)], 6), .0032, 4)
    m.part("body"); m.ball(GOLD, (0, -.045, 0), .022, seg=12, rings=8)

@look("TURTLE SHELL", "C8F29A", "2A5A3A", BEHIND)
def turtle(m):
    m.part("body"); m.ball("3F8F4A", (0, -.055, -.17), (.285, .150, .345), seg=30, rings=20); m.ring("E9D9A0", .295, .032, (0, -.040, -.17), (90, 0, 0), seg=40, side=8, squash=1.0)
    for me, c in m.parts["body"]["objs"][-1:]: me.transform(Matrix.Translation((0, 0, -.17)) @ Matrix.Diagonal((1, 1, 1.20, 1)) @ Matrix.Translation((0, 0, .17)))
    spots = [(0, 0, 0)] + [(math.sin(a) * .155, math.cos(a) * .185, 1) for a in around(6)]
    for x, z, k in spots:
        y = -.055 - .150 * math.sqrt(max(.05, 1 - (x / .285) ** 2 - (z / .345) ** 2)); r = .098 if not k else .088
        nrm = Vector((x / .285 ** 2, (y + .055) / .150 ** 2, z / .345 ** 2)).normalized(); e = Vector((0, 0, 1)).rotation_difference(nrm).to_euler()
        m.lathe("7CC25A", [(0, .004), (r, .004), (r * .78, .026), (0, .030)], (x, y, -.17 + z), [math.degrees(v) for v in e], seg=6, smooth=False)

# ================================================================ PETS: z = 0 is where they float or stand
@look("LITTLE GHOST", "E8F4FF", "5A6BD8", (.35, 1, .12))
def ghost(m):
    m.part("body", (0, 0, .16)); m.lathe("F4F8FF*.35", [(.150, 0), (.158, .06), (.150, .17), (.128, .26), (.080, .325), (0, .345)], seg=30, wave=.030, waves=6)
    for s in (-1, 1): m.ball("1B1F33", (s * .050, .140, .205), (.020, .012, .030), seg=12, rings=8); m.ball("FFFFFF", (s * .050 - .007, .151, .216), .006, seg=6, rings=4); m.ball("FF9CB8", (s * .086, .125, .165), (.017, .008, .010), (0, 0, -s * 30), seg=10, rings=6)
    m.ball("3A2540", (0, .147, .158), (.015, .010, .020), seg=10, rings=8)
    for s, n in ((-1, "armL"), (1, "armR")): m.part(n, (s * .140, .02, .17)); m.tube("F4F8FF*.35", [(s * .135, .02, .17), (s * .185, .05, .195), (s * .215, .07, .245)], [.034, .028, .014], 10)

@look("UFO", "C8FFD8", "2A3A8A", (.35, 1, .12))
def ufo(m):
    m.part("body", (0, 0, .10)); m.lathe("AEB9C6^", [(0, .02), (.12, .02), (.235, .078), (.262, .098), (.235, .118), (.12, .150), (0, .150)], seg=44); m.ball("8CF0FF~.35*.8", (0, 0, .148), (.115, .115, .115), seg=26, rings=16)
    m.ball("7BE05A", (0, 0, .170), (.046, .044, .052), seg=16, rings=12); m.lathe("6BFFB0*2.6", [(0, .012), (.080, .012), (.080, .020), (0, .020)], seg=24)
    for s in (-1, 1): m.ball("16120F", (s * .020, .036, .182), (.012, .008, .017), (0, s * 14, 0), seg=10, rings=8)
    m.part("lights", (0, 0, .098))
    for k, a in enumerate(around(10)): m.ball(("FF4F6E*4", "FFD23E*4", "4FE0FF*4")[k % 3], P(a, .250, .098), .0155, seg=10, rings=8)
    m.part("_beam"); m.lathe("7BFFB8~.16*1.6", [(.075, .015), (.17, -.30), (.165, -.30), (.070, .015)], seg=30)

@look("ICE DRAGON", "D0F8FF", "2A66C8", (.55, 1, .22))
def dragon(m):
    main, belly, horn, dark = "5FC0EE", "E6F8FF", "FFFFFF", "2B6FB0"
    m.part("body", (0, 0, .16)); m.ball(main, (0, -.01, .150), (.095, .115, .105), (10, 0, 0), seg=22, rings=14); m.ball(belly, (0, .035, .140), (.072, .085, .084), seg=18, rings=12)
    for s in (-1, 1): m.ball(main, (s * .062, .050, .055), (.034, .052, .030), seg=14, rings=8); m.ball(main, (s * .080, .070, .150), (.022, .040, .020), (20, 0, 0), seg=12, rings=8)
    for k in range(4): m.shard("DDF7FF", (0, -.085 - k * .012, .225 - k * .045), (0, -.140 - k * .015, .262 - k * .052), .017, seed=k, sides=4, flat=.4)
    m.part("tail", (0, -.09, .11)); pts = smooth([(0, -.08, .11), (0, -.19, .085), (.02, -.29, .115), (.05, -.35, .20)], 5); m.tube(main, pts, taper(len(pts), .050, .008), 10); m.shard("DDF7FF", pts[-1], pts[-1] + Vector((.018, -.02, .095)), .030, seed=9, flat=.5, shoulder=.45)
    m.part("head", (0, .045, .245)); m.ball(main, (0, .070, .315), (.105, .105, .098), seg=24, rings=16); m.ball(belly, (0, .150, .285), (.060, .058, .045), seg=16, rings=10)
    for s in (-1, 1):
        m.eye((s * .058, .145, .345), .030, "1E5FC8", tall=1.2); m.ball("2B3F66", (s * .020, .204, .298), .006, seg=6, rings=4)
        m.tube(horn, smooth([(s * .055, .035, .395), (s * .080, -.010, .445), (s * .072, -.060, .475)], 4), taper(9, .020, .002), 8); m.ball(main, (s * .108, .040, .330), (.040, .012, .024), (0, s * -26, s * -20), seg=12, rings=8)
    m.shard("DDF7FF", (0, .060, .400), (0, .020, .462), .016, seed=3, sides=4, flat=.4)
    for s, n in ((-1, "wingL"), (1, "wingR")):
        m.part(n, (s * .060, -.050, .215)); o = Vector((s * .060, -.050, .215)); tips = ((.235, .175), (.255, .060), (.170, -.020)); prev = None
        m.tube(dark, [o, o + Vector((s * .080, -.02, .110))], [.015, .011], 8); wr = o + Vector((s * .080, -.02, .110))
        for x, z in tips:
            t = o + Vector((s * x, -.045, z)); m.tube(dark, [wr, t], [.010, .003], 6)
            if prev: mid = (prev + t) / 2; mid = mid.lerp(wr, .26); bm = bmesh.new(); f = bm.faces.new([bm.verts.new(v) for v in (wr, prev, mid, t)]); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.005); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, "A9E6FF", False)
            prev = t

@look("PENGUIN", "FFF0C0", "2F6BB8", (.40, 1, .16))
def penguin(m):
    navy, white, orange = "26324A", "F6F7F4", "FF9A2E"
    m.part("body", (0, 0, .03)); m.ball(navy, (0, 0, .165), (.118, .108, .150), seg=24, rings=16); m.ball(white, (0, .026, .150), (.092, .092, .126), seg=20, rings=14); m.ball(navy, (0, .0, .320), (.098, .094, .092), seg=22, rings=14)
    for s in (-1, 1): m.ball(white, (s * .036, .050, .318), (.044, .050, .052), seg=14, rings=10); m.ball("14161C", (s * .036, .096, .330), (.0125, .008, .016), seg=10, rings=8); m.ball("FFFFFF", (s * .036 - .004, .102, .336), .004, seg=6, rings=4); m.ball("FF9CB8", (s * .066, .082, .296), (.014, .008, .009), seg=8, rings=6)
    m.tube(orange, [(0, .088, .306), (0, .136, .298)], [.022, .003], 8, .7); m.ring("E03A46", .088, .024, (0, 0, .250), seg=30, side=8); m.tube("E03A46", smooth([(.05, .075, .245), (.07, .115, .19), (.06, .12, .12)], 3), taper(7, .024, .020), 7, .5)
    for s, n in ((-1, "wingL"), (1, "wingR")): m.part(n, (s * .108, 0, .225)); m.ball(navy, (s * .132, 0, .165), (.020, .046, .080), (0, -s * 16, 0), seg=14, rings=10)
    for s, n in ((-1, "legL"), (1, "legR")): m.part(n, (s * .048, 0, .04)); m.ball(orange, (s * .050, .040, .014), (.040, .062, .015), seg=14, rings=8)

# ================================================================ PROPS used by the effects
@look("BLADES", "FFFFFF", "3A7AE8")
def sword(m):
    m.part("body"); blade = [(-.034, .0), (-.030, .52), (0, .66), (.030, .52), (.034, .0)]
    m.plate("CFEFFF*1.1", blade, .012); m.plate("7FDCFF*3", [(x * .34, z * .90 + .01) for x, z in blade], .018); m.box(GOLD, (0, 0, -.012), (.190, .034, .034), (0, 0, 0), .008); m.tube("5A3A8A", [(0, 0, -.03), (0, 0, -.150)], .0165, 8); m.ball("6FF0FF*2.6", (0, 0, -.168), .026, seg=12, rings=8)
@look("PLANETS", "FFE0A8", "2A1E6A")
def planets(m):
    m.part("sun"); m.ball("FFC23A*3", (0, 0, 0), .060, seg=20, rings=14)
    m.part("ringed", (.3, 0, 0)); m.ball("E8B07A", (.3, 0, 0), .070, seg=20, rings=14); m.ring("F2DCB0", .112, .010, (.3, 0, 0), (18, 14, 0), seg=40, side=6, squash=.35); m.ring("C89A6A", .070, .006, (.3, 0, .01), seg=30, side=6)
    m.part("blue", (-.3, 0, 0)); m.ball("3A8BE0", (-.3, 0, 0), .052, seg=20, rings=14)
    for a, z, r in ((.4, .02, .022), (2.2, -.01, .026), (4.0, .025, .020)): m.ball("5AC26A", (-.3 + math.sin(a) * .036, math.cos(a) * .036, z), r, seg=12, rings=8)
    m.part("red", (0, 0, .3)); m.ball("D9553A", (0, 0, .3), .038, seg=16, rings=12); m.part("ice", (0, 0, -.3)); m.ball("9BE8F5", (0, 0, -.3), .046, seg=16, rings=12)
@look("COIN", "FFF0A8", "C2701E")
def coin(m):
    m.part("body"); m.lathe(GOLD, [(0, -.014), (.086, -.014), (.100, -.008), (.100, .008), (.086, .014), (0, .014)], (0, 0, 0), (90, 0, 0), seg=26); m.ring(GOLD2, .080, .008, (0, 0, 0), (90, 0, 0), seg=26, side=6, squash=2.2)
    m.plate(DARKGOLD, [(math.sin(k * math.pi / 5) * .046 * (1 if k % 2 == 0 else .45), math.cos(k * math.pi / 5) * .046 * (1 if k % 2 == 0 else .45)) for k in range(10)], .034)
@look("TOMBSTONE", "C8D4E8", "3A3E5A")
def tomb(m):
    m.part("body"); pts = [(-.20, 0), (-.20, .34)] + [(-math.cos(t) * .20, .34 + math.sin(t) * .20) for t in [math.pi * k / 10 for k in range(1, 10)]] + [(.20, .34), (.20, 0)]
    m.plate("8E98A8", pts, .110, (0, 0, 0)); m.plate("A8B2C2", [(x * .86, z * .93 + .02) for x, z in pts], .122); m.box("6E7888", (0, 0, .015), (.50, .22, .050), (0, 0, 0), .012)
    for x, w in ((-.075, 0), (0, 1), (.075, 2)): m.box("4A5262", (x, .063, .36), (.014, .008, .085));
    m.box("4A5262", (0, .063, .25), (.20, .008, .012)); m.box("4A5262", (0, .063, .215), (.14, .008, .012)); m.ball("5A9A45", (-.16, .07, .02), (.055, .030, .022), seg=10, rings=6)
@look("ICE SPIKES", "D8F8FF", "2A6AC8")
def spikes(m):
    m.part("body"); pick = random.Random(7); m.shard("5FC4F2", (0, 0, -.05), (.02, 0, .62), .085, "EFFDFF", seed=1)
    for k, a in enumerate(around(7)): h = pick.uniform(.22, .42); m.shard("7FD6FA" if k % 2 else "4FB2EA", P(a, .06, -.05), P(a, .10 + h * .55, h), .050, "EFFDFF", seed=k + 4)
@look("SNOWMAN", "FFFFFF", "3A6AB8", (.35, 1, .10))
def snowman(m):
    m.part("body", (0, 0, 0)); m.ball("F2F6FC", (0, 0, .30), (.36, .36, .33), seg=30, rings=20); m.ball("F7FAFE", (0, 0, .78), (.27, .26, .25), seg=28, rings=18)
    for z in (.70, .80, .90): m.ball("23262E", (0, .245 - abs(z - .80) * .12, z), .024, seg=10, rings=8)
    m.part("head", (0, 0, 1.00)); m.ball("FFFFFF", (0, 0, 1.17), (.205, .20, .195), seg=26, rings=18); m.tube("FF8A1E", [(0, .18, 1.16), (0, .37, 1.135)], [.034, .002], 10)
    for s in (-1, 1): m.ball("1E2026", (s * .075, .170, 1.225), .024, seg=12, rings=8); m.tube("3A2A20", [(s * .125, .165, 1.300), (s * .045, .195, 1.268)], [.011, .010], 6)
    for k in range(5): a = -.42 + k * .21; m.ball("1E2026", (math.sin(a) * .175, math.cos(a) * .175 + .010, 1.085 - (1 - (k - 2) ** 2 / 4) * .018), .0125, seg=8, rings=6)
    m.ring("D93A46", .185, .048, (0, 0, 1.000), seg=34, side=10); m.tube("D93A46", smooth([(.10, .16, .99), (.14, .25, .86), (.12, .27, .70)], 4), taper(9, .046, .040), 8, .45)
    m.lathe("2A2E3A", [(0, 1.325), (.245, 1.325), (.245, 1.350), (.150, 1.355), (.158, 1.560), (0, 1.562)], seg=30); m.lathe("D93A46", [(.151, 1.362), (.158, 1.362), (.160, 1.405), (.152, 1.405)], seg=30)
    for s, n in ((-1, "armL"), (1, "armR")):
        m.part(n, (s * .24, 0, .82)); p = [(s * .24, 0, .82), (s * .42, .04, .93), (s * .56, .06, 1.02)]; m.tube("5A3E28", p, [.020, .017, .013], 7)
        for d in ((.09, .09), (.12, .02), (.05, .12)): m.tube("5A3E28", [p[-1], (p[-1][0] + s * d[0], .07, p[-1][2] + d[1])], [.012, .005], 6)

try:
    names = ONLY or list(ALL); blob, count = [], 0
    for n in names:
        try:
            m = ALL[n](); data, tris = pack(m); blob.append(data); count += 1
            m.zoom = 1.04; px = render(m, SIZE, OUT, 20); save_png(os.path.join(OUT, n + ".png"), cut(px)); log(f"{n}: {tris} triangles, {len(m.colors)} colours")
        except Exception: log(f"PROBLEM {n}\n" + traceback.format_exc())
    with gzip.open(os.path.join(OUT, JOB + ".bin"), "wb", 6) as f: f.write(struct.pack("<i", count) + b"".join(blob))
    log("DONE")
except Exception:
    log(traceback.format_exc()); log("FAILED")
LOG.close()
