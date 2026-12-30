# Collects every finished picture and model into one file, apex.art, that the game can hand to the graphics card without any work of its own.
# Run hidden:  blender-launcher -b --factory-startup -P pack_art.py -- <out folder> pack <stage> <sprites> <looks> <icons> <characters> <font> <frost.bin>
import bpy, glob, gzip, os, struct, sys, traceback, zlib
import numpy as np
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import blur, save_png

args = sys.argv[sys.argv.index("--") + 1:]
OUT, JOB, STAGE, SPRITES, LOOKS, ICONS, CHARS, FONT, FROST = args[:9]
os.makedirs(OUT, exist_ok=True)
LOG = open(os.path.join(OUT, f"log-{JOB}.txt"), "w")
def log(s): LOG.write(str(s) + "\n"); LOG.flush()
E = np.exp

def load(path):
    """(h, w, 4) floats, top row first, the numbers as they are in the file."""
    im = bpy.data.images.load(path); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)[::-1].copy()
def lin(v): return np.where(v <= .04045, v / 12.92, ((np.maximum(v, 0) + .055) / 1.055) ** 2.4)
def srgb(v): return np.where(v <= .0031308, v * 12.92, 1.055 * np.maximum(v, 1e-9) ** (1 / 2.4) - .055)
def to8(a): return (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
def premul(rgb, a):
    """Stored so that the graphics card, which blends in linear light, gets colour times coverage."""
    return np.dstack([srgb(lin(rgb) * a[..., None]), a])
def half(a): h, w = a.shape[0] // 2, a.shape[1] // 2; return a[:h * 2, :w * 2].reshape(h, 2, w, 2, -1).mean((1, 3))
def resize(a, n):
    """Clean shrinking of a square picture by averaging."""
    s = a.shape[0]
    if s == n: return a
    e = np.arange(n + 1) * s / n; i = np.minimum(e.astype(int), s - 1); f = e - i
    for axis in (0, 1):
        a = np.moveaxis(a, axis, 0); c = np.concatenate([np.zeros((1,) + a.shape[1:]), np.cumsum(a, 0, dtype=np.float64)]); v = c[i] + (c[i + 1] - c[i]) * f[:, None, None]; a = np.moveaxis((v[1:] - v[:-1]) * n / s, 0, axis)
    return a

MIPS, CLAMP, LINEAR, COVER, MIRROR = 1, 2, 4, 8, 16
files, index = [], []
def texture(name, a, flags=CLAMP):
    """a: (h, w, 4) or (h, w) bytes, top row first. Kept bottom row first, the way Unity wants it. One channel is pure light, or with COVER the shape of white things."""
    h, w = a.shape[:2]; n = 1 if a.ndim == 2 else a.shape[2]; raw = a[::-1].reshape(h, w * n)
    up = raw.copy(); up[1:] = raw[1:] - raw[:-1]                       # the difference to the row below squeezes much better
    files.append((name, struct.pack("<iiiB", w, h, n, flags), up.tobytes())); log(f"{name} {w}x{h}x{n}")

# ---------------------------------------------------------------- shapes of the menu, drawn at double size, white, tinted in the game
def seg(x, y, ax, ay, bx, by):
    t = np.clip(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1); return np.hypot(x - ax - t * (bx - ax), y - ay - t * (by - ay))
def inside(x, y, pts):
    c = np.zeros(x.shape, bool)
    for (x1, y1), (x2, y2) in zip(pts, pts[1:] + pts[:1]): c ^= ((y1 > y) != (y2 > y)) & (x < (x2 - x1) * (y - y1) / (y2 - y1 + 1e-12) + x1)
    return c.astype(np.float32)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def corner(r, spread=0, k=2):
    """Distance to a small box with round corners, negative inside. Just big enough to be stretched to any size: the middle 4 pixels repeat."""
    n = int(round((2 * (r + spread) + 4) * k)); q = (np.arange(n) + .5) / k - n / k / 2; x, y = np.meshgrid(q, q); h = r + 2
    cx, cy = np.abs(x) - h + r, np.abs(y) - h + r; return np.hypot(np.maximum(cx, 0), np.maximum(cy, 0)) + np.minimum(np.maximum(cx, cy), 0) - r
def cover(d, k=2): return np.clip(.5 - d * k, 0, 1)
def mono(n, f, m=4):
    s = n * m; x, y = np.meshgrid((np.arange(s) + .5) / s * 2 - 1, 1 - (np.arange(s) + .5) / s * 2); return (f(x, y) * 1.0).reshape(n, m, n, m).mean((1, 3))
def poly(w, h, pts, m=4):
    x, y = np.meshgrid((np.arange(w * 2 * m) + .5) / 2 / m, (np.arange(h * 2 * m) + .5) / 2 / m); return inside(x, y, pts).reshape(h * 2, m, w * 2, m).mean((1, 3))

def shapes():
    s = {}
    for r in (6, 8, 11, 14, 16, 18, 22, 30): s[f"round{r}"] = cover(corner(r))
    for r, t in ((8, 1), (11, 1), (13, 1), (14, 1), (16, 1), (18, 1), (30, 1), (14, 2), (16, 2), (18, 2)): d = corner(r); s[f"line{r}-{t}"] = np.clip(cover(d) - cover(d + t), 0, 1)
    for r, w in ((14, 22), (18, 26)): d = corner(r, w); s[f"glow{r}"] = np.clip(E(-np.clip(d, 0, 99) / (w * .30)) - E(-1 / .30), 0, 1) * step(w, w * .45, d)
    d = corner(30, 64, 1); s["shadow30"] = np.clip(E(-(np.clip(d + 10, 0, 200) / 34) ** 2) - E(-(74 / 34) ** 2), 0, 1)
    s["dot"] = mono(96, lambda x, y: np.hypot(x, y) < .96); s["hoop"] = mono(96, lambda x, y: np.abs(np.hypot(x, y) - .86) < .075)
    s["soft"] = mono(128, lambda x, y: np.clip((E(-(x * x + y * y) * 4.2) - E(-4.2)) / (1 - E(-4.2)), 0, 1), 1)
    s["tick"] = mono(48, lambda x, y: np.minimum(seg(x, y, -.56, -.04, -.17, -.44), seg(x, y, -.17, -.44, .60, .44)) < .135)
    s["cross"] = mono(48, lambda x, y: np.minimum(seg(x, y, -.5, -.5, .5, .5), seg(x, y, -.5, .5, .5, -.5)) < .13)
    s["lens"] = mono(48, lambda x, y: (np.abs(np.hypot(x + .16, y - .16) - .50) < .095) | (seg(x, y, .22, -.22, .72, -.72) < .105))
    s["next"] = mono(48, lambda x, y: np.minimum(seg(x, y, -.22, .5, .28, 0), seg(x, y, .28, 0, -.22, -.5)) < .125)
    s["mark"] = poly(44, 40, [(22, 2), (42, 38), (29.5, 38), (22, 23.5), (14.5, 38), (2, 38)]); s["cap"] = poly(44, 40, [(22, 2), (30.6, 17.5), (25.4, 14.6), (22, 18.2), (18.4, 14.4), (13.4, 17.5)])
    s["white"] = np.ones((16, 16)); s["fade"] = np.repeat(np.linspace(1, 0, 128)[:, None] ** 1.6, 16, 1)
    raw = gzip.open(FROST, "rb").read(); w, h = struct.unpack("<ii", raw[:8]); f = np.frombuffer(raw, np.uint8, w * h, 8).reshape(h, w); s["fern"] = f[h - 256:h, w - 256:w][::-1].astype(np.float32) / 255
    return s

def shelf(rects, W, H, top=0, gap=4):
    """Places rectangles in rows, tallest first."""
    out, x, y, row = {}, gap, top + gap, 0
    for name, w, h in sorted(rects, key=lambda r: (-r[2], -r[1])):
        if x + w + gap > W: x, y, row = gap, y + row + gap, 0
        if y + h + gap > H: raise Exception(f"{name} does not fit, {W}x{H} is full")
        out[name] = (x, y); x += (w + gap + 1) // 2 * 2; row = max(row, (h + 1) // 2 * 2)
    return out, y + row

def cutout(path, n):
    a = load(path); return resize(np.dstack([lin(a[..., :3]) * a[..., 3:], a[..., 3]]), n)
def board(name, prefix, paths, n, cols, H):
    """Many small pictures on one sheet."""
    W = 2048; b = np.zeros((H, W, 4))
    for i, p in enumerate(paths):
        r, c = divmod(i, cols); y, x = r * n, c * n
        if y + n > H: raise Exception(f"{name} is full")
        b[y:y + n, x:x + n] = cutout(p, n); index.append(f"{prefix}:{os.path.basename(p)[:-4]} {x} {y} {n} {n} {W} {H}")
    b[..., :3] = srgb(b[..., :3]); texture(name, to8(b), MIPS | CLAMP); log(f"{name}: {len(paths)} of {cols * (H // n)} places used")

try:
    # The place. The far land is out of focus on purpose, so it stays quiet behind the menu. Light is only a strength, the menu gives it a colour.
    def calm(rgb, sat, bright): g = rgb @ np.array([.2126, .7152, .0722]); return np.clip(g[..., None] + (rgb - g[..., None]) * sat, 0, 1) * bright
    a = load(f"{STAGE}/land-base.png"); c = calm(a[..., :3], .85, .80); a = blur(half(np.dstack([lin(c) * a[..., 3:], a[..., 3]])), 4); texture("land", to8(np.dstack([srgb(a[..., :3]), a[..., 3]])), CLAMP | MIRROR)
    g = load(f"{STAGE}/land-glow.png"); texture("land-light", to8(srgb(blur(half(lin(g[..., :3]).mean(-1)[..., None]), 4)[..., 0])), CLAMP | MIRROR)
    a = load(f"{STAGE}/ledge-base.png"); g = lin(load(f"{STAGE}/ledge-glow.png")[..., :3]).mean(-1); y0 = int(min(np.argmax(a[..., 3].max(1) > .01), np.argmax(g.max(1) > .004))) // 8 * 8
    texture("ledge", to8(premul(calm(a[..., :3], .90, .95), a[..., 3])[y0:]), CLAMP | MIRROR); texture("ledge-light", to8(srgb(g[y0:])), CLAMP | MIRROR); index.append(f"ledge-top {y0} 0 0 0 2048 1152")

    # Effects: colours are already multiplied, but in screen values. Bring the covered parts over to linear light.
    sheet = []
    for n in ("fx", "floor"):
        a = load(f"{SPRITES}/{n}.png"); c = a[..., 3:]; plain = np.where(c > .004, a[..., :3] / np.maximum(c, .004), 0); solid = srgb(lin(np.clip(plain, 0, 1)) * c); light = np.clip(a[..., :3], 0, 1)
        sheet.append(np.dstack([np.where(c > .004, np.maximum(solid, np.where(c < .5, light * .6, 0)), light), a[..., 3]]))
    texture("fx", to8(np.hstack(sheet)), MIPS | CLAMP)
    texture("aurora", to8(load(f"{SPRITES}/aurora.png")[..., 0]), 0)

    # Letters and shapes share one sheet, so the menu is drawn in one go
    font = load(f"{FONT}/font.png")[..., 0]; lines = open(f"{FONT}/font.txt", encoding="utf-8").read().replace("&amp;", "&").split("\n"); used = (int(lines[-1].split()[1]) + 1) // 2 * 2; W, H = 2048, 2560
    ui = np.zeros((H, W), np.float32); ui[:used] = font[:used]; s = shapes(); spots, end = shelf([(n, a.shape[1], a.shape[0]) for n, a in s.items()], W, H, used + 4)
    for n, (x, y) in spots.items(): a = s[n]; ui[y:y + a.shape[0], x:x + a.shape[1]] = a; index.append(f"ui:{n} {x} {y} {a.shape[1]} {a.shape[0]} {W} {H}")
    texture("ui", to8(ui), MIPS | CLAMP | COVER); log(f"letters use {used}, with shapes {end} of {H} rows"); save_png(os.path.join(OUT, "ui.png"), to8(np.dstack([ui] * 3)))

    board("pics", "pic", sorted(glob.glob(f"{LOOKS}/*.png")) + sorted(glob.glob(f"{CHARS}/*.png")) + [f"{ICONS}/stand.png", f"{ICONS}/run.png"], 256, 8, 2048)
    board("icons", "icon", [p for p in sorted(glob.glob(f"{ICONS}/*.png")) if os.path.basename(p)[:-4] not in ("stand", "run")], 112, 18, 1024)
    for p in sorted(glob.glob(f"{SPRITES}/cape-*.png")):
        a = load(p); texture(os.path.basename(p)[:-4], to8(a), MIPS | CLAMP)

    with open(os.path.join(OUT, "apex.art"), "wb") as f:
        models = [gzip.open(p, "rb").read() for p in sorted(glob.glob(f"{LOOKS}/*.bin"))]; total = 0
        def words(s): b = s.encode(); f.write(struct.pack("<i", len(b)) + b)
        def block(data):
            global total
            z = zlib.compress(data, 7)[2:-4]; f.write(struct.pack("<ii", len(data), len(z)) + z); total += len(data)
        f.write(b"APX4" + struct.pack("<ii", len(files), len(models))); words("\n".join(index)); words("\n".join(lines[:-1]))
        for name, info, data in files: words(name); f.write(info); block(data)
        for m in models: block(m)
    log(f"{total / 1e6:.1f} MB of art, {os.path.getsize(os.path.join(OUT, 'apex.art')) / 1e6:.1f} MB on disk, {len(models)} model files"); log("DONE")
except Exception: log(traceback.format_exc()); log("FAILED")
LOG.close()
