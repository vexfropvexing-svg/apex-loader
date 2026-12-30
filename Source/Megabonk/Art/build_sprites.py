# Paints the small pictures: effect sprites, the northern lights and the plates of the menu. Pure numbers, no 3D.
# Run hidden:  blender-launcher -b --factory-startup -P build_sprites.py -- <out folder> <fx|ui> [folder with the word pictures]
# In fx pictures the colour is already multiplied with the coverage. Alpha 0 means light that is added, alpha 1 covers what is behind.
import bpy, math, os, sys, traceback
import numpy as np
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import blur, save_png, rgb

args = sys.argv[sys.argv.index("--") + 1:]
OUT, PART = args[0], args[1]
WORDS = args[2] if len(args) > 2 else ""
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{PART}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()
E = np.exp
def lerp(a, b, t): return a + (b - a) * t
def step(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
def seg(x, y, ax, ay, bx, by):
    """Distance to a line piece, and how far along it."""
    px, py, dx, dy = x - ax, y - ay, bx - ax, by - ay; t = np.clip((px * dx + py * dy) / (dx * dx + dy * dy + 1e-9), 0, 1)
    return np.hypot(px - dx * t, py - dy * t), t
def inside(x, y, pts):
    """1 inside a polygon."""
    c = np.zeros_like(x, bool); n = len(pts)
    for i in range(n):
        (x0, y0), (x1, y1) = pts[i], pts[i - 1]; hit = ((y0 > y) != (y1 > y)) & (x < (x1 - x0) * (y - y0) / (y1 - y0 + 1e-12) + x0); c ^= hit
    return c.astype(np.float32)
_rng = np.random.default_rng(3); _P = _rng.random((64, 64))
def value(x, y):
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x - ix, y - iy; fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy); g = lambda a, b: _P[b & 63, a & 63]
    return lerp(lerp(g(ix, iy), g(ix + 1, iy), fx), lerp(g(ix, iy + 1), g(ix + 1, iy + 1), fx), fy)
def fbm(x, y, o=5):
    t, a = 0, .5
    for _ in range(o): t = t + a * value(x, y); x, y, a = x * 2.02 + 3.7, y * 2.02 + 9.1, a * .5
    return t / (1 - .5 ** o)

def cell(fn, n, ss=3):
    """fn(x, y) with x right, y up, both -1..1. Returns premultiplied (r, g, b, a)."""
    N = n * ss; v = (np.arange(N) + .5) / N * 2 - 1; x, y = np.meshgrid(v, -v); out = fn(x, y)
    if not isinstance(out, tuple): out = (out, out, out, np.zeros_like(x))                     # plain light
    a = np.stack([np.broadcast_to(c, x.shape) for c in out], -1).astype(np.float32); a = a.reshape(n, ss, n, ss, 4).mean((1, 3))
    m = max(2, n // 40); a[:m] = 0; a[-m:] = 0; a[:, :m] = 0; a[:, -m:] = 0                          # room between the pictures
    return a
def solid(cov, r, g, b): return (cov * r, cov * g, cov * b, cov)

# ---------------------------------------------------------------- effect sprites
def r_(x, y): return np.hypot(x, y)
def glow(x, y): r = r_(x, y); return np.clip((E(-r * r * 4.6) - E(-4.6)) / (1 - E(-4.6)), 0, 1)
def core(x, y): r = r_(x, y); return np.clip(E(-r * r * 70) + .42 * E(-r * r * 9) - .0002, 0, 1) * step(1, .8, r)
def spark4(x, y):
    f = lambda a, b: E(-np.abs(b) / (.030 * np.clip(1 - np.abs(a), 0, 1) ** 1.4 + 1e-4)) * np.clip(1 - np.abs(a), 0, 1) ** 1.1
    r = r_(x, y); return np.clip(f(x, y) + f(y, x) + E(-r * r * 90) + .30 * E(-r * r * 11), 0, 1.2)
def star5(x, y):
    p = [(math.sin(k * math.pi / 5) * (.90 if k % 2 == 0 else .42), math.cos(k * math.pi / 5) * (.90 if k % 2 == 0 else .42) - .06) for k in range(10)]
    c = inside(x, y, p); i = inside(x / .74, (y + .06) / .74 - .06, p); s = .80 + .20 * step(-.6, .7, y - x * .4); return solid(c, lerp(.62, 1, i) * s, lerp(.62, 1, i) * s, lerp(.62, 1, i) * s)
def flake(x, y):
    d = np.full_like(x, 9.0); a = np.arctan2(y, x); r = r_(x, y); k = np.pi / 3; t = np.abs((a + k / 2) % k - k / 2); px, py = r * np.cos(t), r * np.sin(t)
    d = np.minimum(d, seg(px, py, 0, 0, .90, 0)[0])
    for q, l in ((.34, .20), (.54, .25), (.74, .15)): d = np.minimum(d, seg(px, py, q, 0, q + l * .55, l * .83)[0])
    h = np.abs(np.maximum(px * .866 + py * .5, px) - .20); d = np.minimum(d, h + (r > .3) * 9)
    return np.clip(step(.034, .012, d) + .34 * E(-d / .055) * step(1, .75, r), 0, 1)
def heart(x, y):
    u, v = x * 1.22, y * 1.18 + .10; f = (u * u + v * v - 1) ** 3 - u * u * v ** 3; c = (f < 0).astype(np.float32); s = .74 + .26 * step(-.9, .9, y); hi = .75 * E(-(((x + .36) / .15) ** 2 + ((y - .36) / .11) ** 2))
    return solid(c, np.clip(s + hi, 0, 1.2), np.clip(s + hi, 0, 1.2), np.clip(s + hi, 0, 1.2))
def puff(seed):
    def f(x, y): r = r_(x, y); n = fbm(x * 2.1 + seed * 7.7, y * 2.1 + seed * 3.1, 6); a = np.clip(1.45 * (1 - r ** 1.5) * (.35 + 1.15 * n) - .22, 0, 1) * step(1, .72, r); s = .72 + .38 * fbm(x * 2.6 + seed, y * 2.6 + 4, 4) * step(-1, .9, y); return solid(a, s, s, s)
    return f
def flame(x, y):
    t = (y + .92) / 1.84; w = .50 * np.clip(t, 0, 1) ** .42 * np.clip(1 - t, 0, 1) ** .92 * 1.75; sway = .10 * np.sin(t * 5.2) * t; d = np.abs(x - sway) / (w + 1e-3); body = np.clip(1 - d ** 2.2, 0, 1) * (t > 0) * (t < 1)
    return np.clip(body * (.55 + .75 * (1 - t)) + .30 * np.clip(1 - (d / .52) ** 2, 0, 1) * (t > 0) * (t < .75), 0, 1.2)
def streak(x, y): return np.clip(E(-(y / .035) ** 2) + .35 * E(-(y / .14) ** 2), 0, 1) * np.clip(1 - np.abs(x), 0, 1) ** 1.6
def ring_thin(x, y): r = r_(x, y); return np.clip(E(-((r - .84) / .022) ** 2) + .34 * E(-((r - .84) / .075) ** 2), 0, 1)
def ring_wave(x, y): r = r_(x, y); return np.clip(np.where(r < .86, E(-((r - .86) / .20) ** 2) * .62 + E(-((r - .86) / .045) ** 2) * .6, E(-((r - .86) / .030) ** 2) * 1.2), 0, 1.2)
def hexa(x, y): q = np.maximum(np.abs(x) * .866 + np.abs(y) * .5, np.abs(y)); return np.clip(E(-((q - .78) / .028) ** 2) + .30 * E(-((q - .78) / .10) ** 2) + .12 * step(.78, .70, q) * q, 0, 1)
def slash(x, y):
    r = r_(x, y + .62); a = np.arctan2(x, y + .62); w = .62 * np.cos(np.clip(a / .92, -1, 1) * np.pi / 2) ** .8; t = (1.12 - r) / (w + 1e-3); return np.clip((t > 0) * np.clip(1 - t, 0, 1) ** 1.5 * 1.3 + E(-((r - 1.10) / .030) ** 2) * .7, 0, 1.25) * step(.92, .72, np.abs(a))
def shard(x, y):
    p = [(0, .92), (.30, .22), (.12, -.92), (-.26, -.12)]; c = inside(x, y, p); s = np.where(inside(x, y, [(0, .92), (.30, .22), (.12, -.92), (.02, .10)]) > 0, .72, 1.0); s = np.where(inside(x, y, [(0, .92), (.02, .10), (-.26, -.12)]) > 0, 1.12, s); return solid(c, s * .92, s, s * 1.04)
def square(x, y): c = ((np.abs(x) < .90) & (np.abs(y) < .90)).astype(np.float32); return solid(c, 1, 1, 1)
def coin(x, y):
    r = r_(x, y); c = (r < .88).astype(np.float32); p = [(math.sin(k * math.pi / 5) * (.46 if k % 2 == 0 else .21), math.cos(k * math.pi / 5) * (.46 if k % 2 == 0 else .21)) for k in range(10)]; st = inside(x, y, p)
    s = .82 + .30 * step(-.8, .8, y - x * .5); rim = step(.70, .74, r) * step(.90, .86, r); base = lerp(np.stack([s * 1.0, s * .74, s * .18], -1), np.stack([s * 1.05, s * .90, s * .46], -1), rim[..., None]); base = lerp(base, np.stack([s * .78, s * .46, s * .08], -1), st[..., None]); return solid(c, base[..., 0], base[..., 1], base[..., 2])
def bubble(x, y): r = r_(x, y); rim = np.clip(E(-((r - .82) / .055) ** 2), 0, 1); hi = E(-(((x + .34) / .16) ** 2 + ((y - .40) / .10) ** 2)); a = (r < .88) * .10; return (a * .8 + rim * .75 + hi, a * .95 + rim * .90 + hi, a + rim + hi, np.clip(a + rim * .25, 0, 1))
def note(x, y):
    c = (((x + .28) * .95 + (y + .56) * .30) ** 2 / .085 + ((y + .56) - (x + .28) * .30) ** 2 / .046 < 1); c |= (np.abs(x - .02) < .055) & (y > -.56) & (y < .80); f = (x > .02) & (x < .56) & (y < .80 - (x - .02) * .55) & (y > .36 - (x - .02) * .75 + (x - .02) ** 2 * .5); c = (c | f).astype(np.float32); return solid(c, 1, 1, 1)
def petal(x, y): t = (y + .9) / 1.8; w = .50 * np.sin(np.clip(t, 0, 1) * np.pi) ** .75; c = ((np.abs(x - .10 * np.sin(t * 3)) < w) & (t > 0) & (t < 1)).astype(np.float32); s = .78 + .30 * t - .18 * E(-(x / .05) ** 2); return solid(c, s, s, s)
def cloud(x, y):
    c = np.zeros_like(x); s = np.zeros_like(x)
    for a, b, q in ((-.46, -.16, .34), (-.10, .10, .44), (.36, .0, .38), (.62, -.24, .26), (.06, -.26, .40), (-.66, -.30, .22)):
        d = np.hypot(x - a, y - b); m = d < q; c = np.where(m, 1, c); s = np.where(m, np.maximum(s, .80 + .26 * np.clip((y - b) / q + .25, 0, 1)), s)
    c = c * (y > -.54); return solid(c.astype(np.float32), s * .97, s * .99, s)
def foot(x, y): d = np.minimum(((x + .02) / .34) ** 2 + ((y - .30) / .52) ** 2, ((x + .05) / .25) ** 2 + ((y + .58) / .28) ** 2); return np.clip(step(1.05, .80, d) * (.62 + .38 * np.sin(y * 26) ** 2) + .30 * E(-np.clip(d - 1, 0, 9) * 3.5) * step(1, .8, r_(x, y)), 0, 1)
def bolt(x, y): p = [(.18, .92), (-.46, -.06), (-.06, -.06), (-.22, -.92), (.50, .20), (.08, .20), (.34, .92)]; c = inside(x, y, p); s = .82 + .28 * step(-.7, .8, y); return solid(c, s * 1.05, s * .86, s * .22)
def beam(x, y): return np.clip(E(-(x / .16) ** 2) + .38 * E(-(x / .44) ** 2), 0, 1.2) * step(1, .80, np.abs(x))
def drop(x, y): t = (y + .95) / 1.9; return np.clip(E(-(x / (.030 + .03 * (1 - t))) ** 2), 0, 1) * np.clip(t, 0, 1) ** .6 * (t < 1) * step(1, .96, t)
def bill(x, y):
    u, v = np.abs(x) / .92, np.abs(y) / .46; c = ((u < 1) & (v < 1)).astype(np.float32); e = (np.maximum(u, v * .5 + .5) > .93) & (v < 1) & (u < 1); o = np.hypot(x, y * 1.15) < .27; i = np.hypot(x, y * 1.15) < .20; s = np.where(e, .70, 1.0); s = np.where(o, .60, s); s = np.where(i, 1.12, s); s = np.where((np.abs(x) < .035) & (np.abs(y) < .14), .55, s); return solid(c, s * .52, s * .86, s * .46)
def dust(x, y):
    g = np.random.default_rng(9); t = np.zeros_like(x)
    for _ in range(22): a, b, q = g.uniform(-.75, .75), g.uniform(-.75, .75), g.uniform(.02, .06); t = t + E(-((x - a) ** 2 + (y - b) ** 2) / (q * q)) * g.uniform(.4, 1)
    return np.clip(t, 0, 1)
def chevron(x, y): d = np.minimum(seg(x, y, -.62, .30, 0, -.34)[0], seg(x, y, 0, -.34, .62, .30)[0]); return np.clip(step(.13, .09, d) + .35 * E(-d / .10), 0, 1.1) * step(1, .8, r_(x, y))
def feather(x, y):
    u, v = (x + y) * .7071, (y - x) * .7071; t = (u + .92) / 1.84; w = .27 * np.sin(np.clip(t, 0, 1) ** .8 * np.pi) ** .7; c = ((np.abs(v) < w) & (t > .10) & (t < 1)) | ((np.abs(v) < .022) & (t > 0) & (t < .5)); s = .84 + .14 * np.sin(u * 40 - np.abs(v) * 34) - .30 * E(-(v / .022) ** 2); return solid(c.astype(np.float32), s, s, s * 1.02)
def ember(x, y): r = r_(x * 1.0, y); return np.clip(E(-r * r * 26) * 1.2 + .30 * E(-r * r * 6), 0, 1.2) * step(1, .75, r)
def smokering(x, y): r = r_(x, y); a = np.arctan2(y, x); n = fbm(np.cos(a) * 2.4 + 5 + r * 1.5, np.sin(a) * 2.4 + 5, 5); v = E(-((r - .66 - (n - .5) * .28) / .13) ** 2) * (.4 + n); return solid(np.clip(v, 0, 1) * step(1, .86, r), .9, .92, .95)
def skull(x, y):
    c = (np.hypot(x / .62, (y - .18) / .60) < 1) | ((np.abs(x) < .34) & (y > -.72) & (y < .0)); e = (np.hypot((np.abs(x) - .25) / .17, (y - .12) / .19) < 1) | (np.hypot(x / .07, (y + .20) / .10) < 1) | ((np.abs(np.abs(x) - .11) < .022) & (y < -.42)); s = np.where(e, .06, .86 + .16 * step(-.6, .7, y)); return solid(c.astype(np.float32), s, s, s)

def rays(x, y):
    r = r_(x, y); a = np.arctan2(y, x); g = np.random.default_rng(4); v = np.zeros_like(x)
    for _ in range(26): c, w, l = g.uniform(-np.pi, np.pi), g.uniform(.02, .07), g.uniform(.55, .98); d = np.abs((a - c + np.pi) % (2 * np.pi) - np.pi); v = np.maximum(v, E(-(d / w) ** 2) * np.clip(1 - r / l, 0, 1) ** .9)
    return np.clip(v + .8 * E(-r * r * 30), 0, 1.2)
def electric(x, y):
    r = r_(x, y); a = np.arctan2(y, x); v = np.zeros_like(x)
    for k, amp in ((0, .055), (1, .075), (2, .10)): n = fbm(np.cos(a) * 3.2 + 9 * k + 5, np.sin(a) * 3.2 + 3 * k + 5, 6) - .5; d = np.abs(r - .74 - n * amp * 6 * .5); v = np.maximum(v, E(-d / .010) * (1 - k * .25)) + .16 * E(-d / .07)
    return np.clip(v, 0, 1.2) * step(1, .92, r)
def swirl(x, y): r = r_(x, y); a = np.arctan2(y, x); n = fbm(np.cos(a + r * 3.4) * r * 3 + 7, np.sin(a + r * 3.4) * r * 3 + 7, 6); v = np.clip(n * 1.9 - .55, 0, 1) * step(.10, .5, r) * step(.98, .55, r); return np.clip(v, 0, 1)
def reticle(x, y):
    r = r_(x, y); a = np.arctan2(y, x); q = (a % (np.pi / 2)); gap = step(.10, .16, q) * step(.10, .16, np.pi / 2 - q); v = E(-((r - .80) / .020) ** 2) * gap + .3 * E(-((r - .80) / .06) ** 2) * gap
    dash = (np.sin(a * 24) > 0); v = v + E(-((r - .62) / .011) ** 2) * dash * .8
    for k in range(4): b = k * np.pi / 2; u, w = x * np.cos(b) + y * np.sin(b), -x * np.sin(b) + y * np.cos(b); v = v + ((u > .70 + np.abs(w) * 1.3) & (u < .96 - np.abs(w) * 0) & (np.abs(w) < .10)) * 1.0
    return np.clip(v, 0, 1.2)

def tongue(x, y, off, tall, wide, bend, seed):
    """One tongue of fire: a wide belly low down, a thin tip that licks to the side."""
    t = np.clip((y + .93) / (1.86 * tall), 0, 1.2); c = off * (1 - .35 * t) + bend * t ** 1.7 + .10 * np.sin(t * 6.0 + seed) * t
    w = wide * np.clip(t + .02, 0, 1) ** .55 * np.clip(1 - t, 0, 1) ** 1.05 * 2.1; return np.clip(1 - np.abs(x - c) / (w + 1e-3), 0, 1) * (t < 1) * (y > -.93), t
def fire(seed, bend):
    def f(x, y):
        n = fbm(x * 2.2 + seed * 5.3, y * 1.5 - seed * 2.7, 5) - .5; m = fbm(x * 5.5 + seed, y * 3.2 + 7 * seed, 4) - .5; u = x + (.42 * n + .12 * m) * np.clip((y + 1) / 1.6, 0, 1) ** 1.2
        a, t = tongue(u, y, 0, 1.0, .40, bend, seed); b, _ = tongue(u, y, -.30, .60, .26, -bend * .8, seed + 2); c, _ = tongue(u, y, .30, .72, .24, bend * .5, seed + 4); t = np.clip(t, 0, 1)
        q = np.clip(np.maximum(a, np.maximum(b, c) * .95) - (.10 + .34 * t) * np.clip(.5 + 1.3 * m + .6 * n, 0, 1), 0, 1)
        return np.clip((step(0, .34, q) * (.42 + .30 * (1 - t)) + step(.16, .62, q) * .55 * (1 - .55 * t)) * step(-.95, -.60, y), 0, 1.2)
    return f

SMALL = [glow, core, spark4, star5, flake, heart, puff(1), puff(2), fire(1.0, .20), streak, ring_thin, ring_wave, fire(2.6, -.26), slash, shard, square, coin, bubble, note, petal, cloud, foot, bolt, beam, drop, bill, dust, fire(4.4, .12), feather, ember, smokering, skull]
LARGE = [rays, electric, swirl, reticle]

# ---------------------------------------------------------------- big rings on the floor
def rune(x, y):
    r = r_(x, y); a = np.arctan2(x, y); v = np.zeros_like(x); line = lambda R, w: E(-((r - R) / w) ** 2)
    v += line(.94, .0055) + line(.90, .003) + line(.70, .004) + line(.665, .0025) + line(.40, .004) + .16 * E(-((r - .92) / .05) ** 2) + .10 * E(-((r - .69) / .05) ** 2)
    d = np.full_like(x, 9.0)
    for rot in (0, np.pi):
        p = [(math.sin(rot + k * 2 * math.pi / 3) * .665, math.cos(rot + k * 2 * math.pi / 3) * .665) for k in range(3)]
        for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]): d = np.minimum(d, seg(x, y, ax, ay, bx, by)[0])
    v += E(-(d / .0052) ** 2) + .12 * E(-d / .03)
    g = np.random.default_rng(12)
    for k in range(24):                                           # made-up letters between the two outer rings
        c = 2 * math.pi * (k + .5) / 24; u, w = (x * math.cos(c) - y * math.sin(c)) / .052, (x * math.sin(c) + y * math.cos(c) - .80) / .062; q = np.full_like(x, 9.0); pts = [(-.6, -.9), (-.6, .9), (.6, .9), (.6, -.9), (0, .1), (0, .9), (0, -.9), (.6, 0), (-.6, 0)]
        for _ in range(4): i, j = g.choice(9, 2, replace=False); q = np.minimum(q, seg(u, w, *pts[i], *pts[j])[0])
        v += step(.22, .08, q) * .95
    for k in range(6): c = 2 * math.pi * k / 6; px, py = math.sin(c) * .665, math.cos(c) * .665; q = np.hypot(x - px, y - py); v = v * step(.045, .060, q) + E(-((q - .060) / .005) ** 2) + E(-(q / .020) ** 2)
    v += E(-((r - .20 - .035 * np.cos(a * 8)) / .0045) ** 2) * .9 + .22 * E(-(r / .30) ** 2)
    return np.clip(v, 0, 1.15) * step(1, .975, r)
def frostring(x, y):
    r = r_(x, y); a = np.arctan2(y, x); g = np.random.default_rng(5); v = .20 * np.clip(fbm(x * 5 + 9, y * 5 + 9, 6) * 1.6 - .5, 0, 1) * step(.98, .5, r) * step(.1, .55, r); d = np.full_like(x, 9.0)
    for k in range(30):
        c = 2 * math.pi * k / 30 + g.uniform(-.06, .06); r0, r1 = g.uniform(.34, .50), g.uniform(.74, .97); ax, ay, bx, by = math.cos(c) * r0, math.sin(c) * r0, math.cos(c) * r1, math.sin(c) * r1; q, t = seg(x, y, ax, ay, bx, by); d = np.minimum(d, q / (1.25 - t * .8))
        for s in (-1, 1):
            for f in (.35, .60, .80): px, py, l = lerp(ax, bx, f), lerp(ay, by, f), (1 - f) * .22 + .04; d = np.minimum(d, seg(x, y, px, py, px + math.cos(c + s * 1.0) * l, py + math.sin(c + s * 1.0) * l)[0] * 1.15)
    v = v + step(.011, .003, d) * .95 + .20 * E(-d / .022); return np.clip(v, 0, 1.1) * step(1, .95, r)
def moon(x, y):
    r = r_(x, y); c = step(.60, .592, r); n = fbm(x * 3.2 + 4, y * 3.2 + 2, 6); s = .80 + .34 * (n - .5) * 1.8; g = np.random.default_rng(8)
    for _ in range(26): a, q, z = g.uniform(0, 6.28), g.uniform(0, .52) ** .8 * .9, g.uniform(.02, .085); d = np.hypot(x - math.cos(a) * q, y - math.sin(a) * q) / z; s = s - .13 * step(1, .7, d) + .10 * E(-((d - 1) / .16) ** 2)
    s = s * (.62 + .45 * step(-.6, .6, x * .6 + y * .8)); halo = .42 * E(-np.clip(r - .59, 0, 9) / .085) * step(1, .8, r); return (c * s + (1 - c) * halo, c * s * .98 + (1 - c) * halo, c * s * .93 + (1 - c) * halo, c)
def crackle(x, y):
    r = r_(x, y); g = np.random.default_rng(15); d = np.full_like(x, 9.0)
    for k in range(13):
        c = 2 * math.pi * k / 13 + g.uniform(-.18, .18); px, py, q = 0.0, 0.0, c
        for j in range(7):
            l = g.uniform(.09, .17); q += g.uniform(-.55, .55); nx, ny = px + math.cos(q) * l, py + math.sin(q) * l; w = 1 + j * .55; d = np.minimum(d, seg(x, y, px, py, nx, ny)[0] * w)
            if g.random() < .45: b = q + g.choice([-1, 1]) * g.uniform(.6, 1.1); d = np.minimum(d, seg(x, y, nx, ny, nx + math.cos(b) * l * .8, ny + math.sin(b) * l * .8)[0] * (w + 1))
            px, py = nx, ny; q = q * .7 + c * .3
    return np.clip(step(.015, .004, d) + .32 * E(-d / .035) + .30 * E(-r * r * 14), 0, 1.2) * step(1, .9, r)

def aurora(w=1024, h=256):
    """A curtain of light, tiles sideways. Bottom row is the sharp lower edge."""
    x = np.arange(w) / w; y = (np.arange(h) + .5)[:, None] / h; g = np.random.default_rng(2); rays_ = np.zeros(w)
    for k, amp in ((5, .30), (11, .28), (23, .30), (47, .26), (96, .20), (190, .13)): rays_ += amp * np.sin(2 * np.pi * (k * x + g.random()) + 1.8 * np.sin(2 * np.pi * (g.integers(1, 5) * x + g.random())))
    rays_ = np.clip(.52 + .55 * rays_, .04, 1.3); tall = np.clip(.45 + .4 * np.sin(2 * np.pi * (3 * x + .2)) + .25 * np.sin(2 * np.pi * (8 * x + .6)), .2, 1.1)
    v = step(0, .055, y) * E(-y * (3.0 + 2.6 * (1 - tall))) * 1.15 * rays_ + .55 * E(-((y - .045) / .032) ** 2) * (.5 + .5 * rays_); v = v * step(1, .75, y)
    v = np.clip(v, 0, 1)[::-1]; return np.dstack([v, v, v, np.zeros_like(v)])

def load(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1].copy(); bpy.data.images.remove(im); return a
def bytes_(a): return (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)

def fx():
    sheet = np.zeros((1024, 1024, 4), np.float32)
    for i, f in enumerate(SMALL): r, c = divmod(i, 8); sheet[r * 128:r * 128 + 128, c * 128:c * 128 + 128] = cell(f, 128)
    log("small done")
    for i in range(8):                                              # words, 256 x 128 each
        p = os.path.join(WORDS, f"word{i}.png")
        if os.path.exists(p): a = load(p); a[..., :3] *= a[..., 3:]; r, c = divmod(i, 4); sheet[512 + r * 128:640 + r * 128, c * 256:c * 256 + 256] = a[:128, :256]
        else: log(f"no {p}")
    for i, f in enumerate(LARGE): sheet[768:1024, i * 256:i * 256 + 256] = cell(f, 256, 2)
    save_png(os.path.join(OUT, "fx.png"), bytes_(sheet)); log("fx done")
    big = np.zeros((1024, 1024, 4), np.float32)
    for i, f in enumerate((rune, frostring, moon, crackle)): r, c = divmod(i, 2); big[r * 512:r * 512 + 512, c * 512:c * 512 + 512] = cell(f, 512, 2)
    save_png(os.path.join(OUT, "floor.png"), bytes_(big)); save_png(os.path.join(OUT, "aurora.png"), bytes_(aurora())); log("floor done")

# ---------------------------------------------------------------- plates of the menu, drawn at double size. White parts are tinted in the game.
def shape(w, h, radius, slant=0.0, cut=0.0, pad=0):
    """Signed distance (in menu pixels, negative inside) to a plate with round corners. slant leans it, cut clips the top right and bottom left corner."""
    W, H = (w + 2 * pad) * 2, (h + 2 * pad) * 2; x, y = np.meshgrid((np.arange(W) + .5) / 2 - pad, (np.arange(H) + .5) / 2 - pad)
    xs = x + (y - h / 2) * slant; inner = w - abs(slant) * h; cx, cy = np.abs(xs - w / 2) - inner / 2 + radius, np.abs(y - h / 2) - h / 2 + radius
    d = np.hypot(np.maximum(cx, 0), np.maximum(cy, 0)) + np.minimum(np.maximum(cx, cy), 0) - radius
    if cut: d = np.maximum(d, ((xs - w / 2) - (y - h / 2) - (w + h) / 2 + cut) * .7071); d = np.maximum(d, (-(xs - w / 2) + (y - h / 2) - (w + h) / 2 + cut) * .7071)
    return x, y, d
def cover(d): return np.clip(.5 - d * 2, 0, 1)
def rgba(r, g, b, a): return np.dstack([np.broadcast_to(c, a.shape) for c in (r, g, b)] + [a])

def ui():
    art = {}
    def plate(name, w, h, radius, slant=0.0, cut=0.0, top=(.115, .200, .330), low=(.050, .098, .185), alpha=.86):
        """Dark ice: a bit lighter at the top, a bright hair line along the upper edge, fine frost inside."""
        x, y, d = shape(w, h, radius, slant, cut); t = np.clip(y / h, 0, 1); c = cover(d); col = [lerp(a, b, t ** .8) for a, b in zip(top, low)]
        frost = np.clip(fbm(x / 26 + 3, y / 26 + 8, 5) * 1.7 - .72, 0, 1) * E(-np.clip(-d, 0, 999) / 22) * .17; edge = E(-((d + 1.1) / .8) ** 2) * lerp(.62, .14, t); inner = E(-np.clip(-d, 0, 999) / 5) * .10 * (1 - t)
        art[name] = rgba(*[np.clip(k + frost + edge * q + inner, 0, 1) for k, q in zip(col, (.72, .88, 1.0))], c * np.clip(alpha + edge * .3, 0, 1))
        art[name + "-line"] = rgba(1, 1, 1, np.clip(E(-((d + 1.6) / 1.25) ** 2) + .42 * E(-np.clip(-d - 1.6, 0, 999) / 7) * (d < -1.6), 0, 1) * c)                        # glowing rim
        art[name + "-fill"] = rgba(1, 1, 1, c * lerp(.95, .60, t) * (1 - .22 * np.clip(fbm(x / 34 + 1, y / 34 + 2, 4) * 1.6 - .5, 0, 1)))                              # lit from inside
        P = 26; x, y, d = shape(w, h, radius, slant, cut, P); art[name + "-glow"] = rgba(1, 1, 1, np.clip(E(-np.clip(d, 0, 999) / 8.5) * .85, 0, 1) * step(P, P * .5, d))              # light around it
    plate("row", 408, 92, 10, 0, 16)
    plate("tile", 196, 224, 12, 0, 18)
    plate("rail", 262, 54, 8, .16)
    plate("tab", 190, 50, 8, .20)
    plate("find", 300, 48, 8, .20)
    plate("chip", 86, 32, 6, .22)
    # Picture corners: covers what sticks out of a tile
    x, y, d = shape(196, 224, 12, 0, 18); art["tile-mask"] = rgba(1, 1, 1, cover(d + 1.0))
    # Name strip at the foot of a tile, fading up
    t = np.clip((y - 128) / 96, 0, 1); art["tile-name"] = rgba(.018, .040, .085, cover(d + 1.0) * np.clip(t * 1.35, 0, 1) ** 1.15 * .95)
    # A tick, an arrow, a lens and a lock-on corner
    def small(name, n, f): a = cell(lambda x, y: solid(f(x, y), 1, 1, 1), n, 4); art[name] = np.dstack([np.ones_like(a[..., 3])] * 3 + [a[..., 3]])
    small("tick", 64, lambda x, y: step(.17, .13, np.minimum(seg(x, y, -.58, -.02, -.16, -.46)[0], seg(x, y, -.16, -.46, .62, .48)[0])))
    small("play", 64, lambda x, y: inside(x, y, [(-.42, .66), (.66, 0), (-.42, -.66)]))
    small("lens", 64, lambda x, y: np.maximum(step(.12, .08, np.abs(np.hypot(x + .16, y - .16) - .46)), step(.13, .09, seg(x, y, .20, -.20, .70, -.70)[0])))
    small("knob", 64, lambda x, y: step(.84, .78, np.abs(x) * .82 + np.abs(y) * .82))
    small("dot", 64, lambda x, y: step(.92, .84, r_(x, y)))
    # A plain person to hang the moving tile previews on: standing, and running to the right
    def person(name, w, h, bones, head):
        W, H = w * 2, h * 2; x, y = np.meshgrid((np.arange(W) + .5) / W * w / h * 2 - w / h, 2 - (np.arange(H) + .5) / H * 2); d = np.hypot(x - head[0], y - head[1]) - head[2]
        for ax, ay, bx, by, r0, r1 in bones: q, t = seg(x, y, ax, ay, bx, by); q = q - lerp(r0, r1, t); k = .05; m = np.clip(.5 + .5 * (d - q) / k, 0, 1); d = lerp(d, q, m) - k * m * (1 - m)
        s = .52 + .30 * step(.2, 1.9, y) + .28 * E(-np.clip(-d, 0, 9) / .035); art[name] = rgba(s, s, s, np.clip(.5 - d * H / 2, 0, 1))
    person("stand", 96, 160, ((0, 1.22, 0, .84, .185, .145), (-.17, 1.26, -.33, .80, .07, .055), (.17, 1.26, .33, .80, .07, .055), (-.09, .80, -.12, .10, .095, .07), (.09, .80, .12, .10, .095, .07), (-.12, .07, -.14, .05, .085, .075), (.12, .07, .14, .05, .085, .075)), (0, 1.60, .235))
    person("run", 160, 160, ((-.02, .86, .12, 1.24, .145, .175), (.14, 1.24, .36, 1.00, .07, .06), (.36, 1.00, .56, 1.16, .06, .05), (.08, 1.22, -.18, 1.04, .07, .06), (-.18, 1.04, -.36, .84, .06, .05), (0, .84, .30, .66, .10, .08), (.30, .66, .28, .24, .08, .065), (.28, .20, .38, .19, .07, .06), (-.02, .84, -.24, .50, .10, .08), (-.24, .50, -.58, .46, .08, .06), (-.62, .46, -.66, .56, .07, .06)), (.25, 1.60, .235))
    # Long soft shades and a sweep of light
    g = lambda w, h, a: rgba(1, 1, 1, np.clip(a, 0, 1).astype(np.float32) * np.ones((h, w)))
    v = np.linspace(0, 1, 512); art["shade-left"] = g(512, 4, step(1, 0, v)[None]); art["shade-down"] = g(4, 512, (step(0, 1, v) ** 1.2)[:, None])
    xx, yy = np.meshgrid(np.linspace(-1, 1, 256), np.linspace(-1, 1, 256)); art["sweep"] = rgba(1, 1, 1, np.clip(E(-((xx + yy * .35) / .16) ** 2) * .75 + E(-((xx + yy * .35 - .42) / .05) ** 2) * .4, 0, 1) * step(1, .8, np.abs(xx)))
    xx, yy = np.meshgrid(np.linspace(-1, 1, 512), np.linspace(-1, 1, 512)); art["shadow"] = rgba(0, .01, .03, np.clip(E(-(xx * xx + yy * yy) * 3.6) - E(-3.6), 0, 1))
    for n, a in art.items(): save_png(os.path.join(OUT, "ui-" + n + ".png"), bytes_(a))
    log(f"{len(art)} plates")

def capes():
    """Cloth for the three capes. The top row is the collar."""
    W, H = 320, 400; u, v = np.meshgrid((np.arange(W) + .5) / W, (np.arange(H) + .5) / H); g = np.random.default_rng(7); one = np.ones_like(u)
    def paint(name, rgb_, a): save_png(os.path.join(OUT, name + ".png"), bytes_(np.dstack([np.broadcast_to(c, u.shape) for c in rgb_] + [a])))
    # Royal: red velvet, gold hem and little gold crowns
    fold = .5 + .5 * np.sin(u * 26 + .8 * np.sin(v * 5)); grain = fbm(u * 60, v * 75, 4) * .10; red = [lerp(a, b, fold) + grain * k for a, b, k in ((.46, .82, 1), (.03, .07, .3), (.09, .16, .4))]
    m = np.minimum(np.minimum(u, 1 - u) * .8, 1 - v); hem = step(.052, .046, m); line = step(.006, .002, np.abs(m - .066)); gold = [lerp(a, b, .5 + .5 * np.sin(v * 90 + u * 60)) for a, b in ((.86, 1.0), (.58, .80), (.10, .34))]
    cu, cv = (u * 7 + (np.floor(v * 8) % 2) * .5) % 1 - .5, (v * 8) % 1 - .5; crown = inside(cu, -cv, [(-.20, -.14), (-.24, .14), (-.11, .02), (0, .20), (.11, .02), (.24, .14), (.20, -.14)]) * (m > .10); k = np.clip(hem + line + crown, 0, 1)
    paint("cape-royal", [lerp(a, b, k) for a, b in zip(red, gold)], one)
    # Galaxy: a bright river of stars across the night
    d = np.abs((u - .5) * 1.0 + (v - .55) * .62 + .10 * np.sin(v * 8) + (fbm(u * 5, v * 6, 5) - .5) * .34); river = E(-(d / .13) ** 2); mist = np.clip(fbm(u * 7 + 3, v * 8 + 5, 6) * 1.7 - .55, 0, 1); col = [.040 + .10 * mist, .032 + .05 * mist, .15 + .30 * mist]
    col = [np.clip(c + river * (q * (.45 + .9 * mist)) + E(-(d / .035) ** 2) * w, 0, 1) for c, q, w in zip(col, (.90, .36, .95), (.45, .40, .35))]; stars = np.zeros_like(u)
    for _ in range(420): x, y, s, p = g.random(), g.random(), g.uniform(.0014, .0042) * (1 + 1.2 * (g.random() > .93)), g.uniform(.4, 1); X0, X1, Y0, Y1 = [int(np.clip(q, 0, n)) for q, n in ((x * W - 9, W), (x * W + 10, W), (y * H - 9, H), (y * H + 10, H))]; stars[Y0:Y1, X0:X1] += E(-(((u[Y0:Y1, X0:X1] - x) * .8) ** 2 + (v[Y0:Y1, X0:X1] - y) ** 2) / (s * s)) * p
    paint("cape-galaxy", [np.clip(c + stars * q, 0, 1) for c, q in zip(col, (1, .97, 1))], one)
    # Shadow: black cloth that frays into violet fire
    low = .86 + .05 * np.sin(u * 31) + .04 * np.sin(u * 73 + 2) + .05 * (fbm(u * 16, 3 * one, 4) - .5) - .10 * np.abs(np.sin(u * 9.4)) ** 3; fold = .5 + .5 * np.sin(u * 27); glowing = step(.20, .0, low - v) ** 2.2; veins = np.clip(1 - np.abs(fbm(u * 9, v * 5 + 2, 5) - .5) * 16, 0, 1) * step(.25, .8, v) * .8; k = np.clip(glowing + veins * .7, 0, 1)
    paint("cape-shadow", [lerp(a + b * fold, c, k) for a, b, c in ((.035, .050, .66), (.028, .038, .32), (.055, .075, 1.0))], (v < low) * 1.0)
    log("3 capes")

try:
    {"fx": fx, "ui": ui, "capes": capes}[PART](); log("DONE")
except Exception: log(traceback.format_exc()); log("FAILED")
LOG.close()
