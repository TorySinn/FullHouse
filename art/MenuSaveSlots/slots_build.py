import bpy, math, os, sys
import numpy as np

# Run: blender -b --factory-startup --python slots_build.py -- <work folder>
# Save slot art for the main menu (#36): dossier folders, room photos, panel. Painted 2D (numpy), images y down.
work = sys.argv[sys.argv.index("--") + 1]
out = os.path.join(work, "export"); os.makedirs(out, exist_ok=True)
R = np.random.default_rng(36)


# ---------------- image helpers ----------------
def load(path):
    im = bpy.data.images.load(path); w, h = im.size
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1].copy(); bpy.data.images.remove(im)
    return a


def save(a, path):
    h, w = a.shape[:2]
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=True); im.alpha_mode = "STRAIGHT"
    im.pixels.foreach_set(np.clip(a[::-1], 0, 1).astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = "PNG"; im.save(); bpy.data.images.remove(im)


def fbm(h, w, cell, octaves=4, seed=0, aspect=1.):
    rng = np.random.default_rng(seed); out = np.zeros((h, w), np.float32); amp, tot = 1., 0.
    for o in range(octaves):
        cy, cx = max(2, int(h / (cell / aspect)) + 2), max(2, int(w / cell) + 2)
        g = rng.random((cy + 1, cx + 1)).astype(np.float32)
        y = np.linspace(0, cy - 1.001, h)[:, None]; x = np.linspace(0, cx - 1.001, w)[None, :]
        y0, x0 = y.astype(int), x.astype(int); fy, fx = y - y0, x - x0
        fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
        v = (g[y0, x0] * (1 - fx) + g[y0, x0 + 1] * fx) * (1 - fy) + (g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x0 + 1] * fx) * fy
        out += amp * (v - .5); tot += amp; amp *= .5; cell = max(cell / 2, 1.5)
    return out / tot * 2                                                   # about -1..1


def blur(a, r):
    r = int(r)
    if r < 1:
        return a
    for _ in range(3):
        for ax in (0, 1):
            c = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(a.ndim)], mode="edge"), axis=ax)
            a = (np.take(c, range(2 * r + 1, c.shape[ax]), axis=ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), axis=ax)) / (2 * r + 1)
    return a


def ramp(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def grid(h, w):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); return x + .5, y + .5


def rrect(x, y, x0, y0, x1, y1, r):
    """Signed distance to a rounded rectangle (negative inside)."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; hx, hy = (x1 - x0) / 2 - r, (y1 - y0) / 2 - r
    dx, dy = np.abs(x - cx) - hx, np.abs(y - cy) - hy
    return np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - r


def segs_dist(x, y, pts):
    d = np.full(x.shape, 1e9, np.float32)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        vx, vy = bx - ax, by - ay; L = vx * vx + vy * vy or 1e-9
        t = np.clip(((x - ax) * vx + (y - ay) * vy) / L, 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * vx, y - ay - t * vy))
    return d


def over(dst, rgb, alpha):
    """Paint rgb with coverage alpha over an RGBA canvas."""
    a = alpha[..., None]; da = dst[..., 3:4]
    oa = a + da * (1 - a)
    dst[..., :3] = np.where(oa > 1e-6, (rgb * a + dst[..., :3] * da * (1 - a)) / np.maximum(oa, 1e-6), dst[..., :3]); dst[..., 3:4] = oa
    return dst


def shadow(dst, alpha, dx, dy, r, k):
    s = blur(np.roll(np.roll(alpha, dy, 0), dx, 1), r) * k
    return over(dst, np.zeros(dst.shape[:2] + (3,), np.float32), s)


def warp(img, angle, scale, oh, ow, cx, cy):
    """Rotate/scale img (RGBA) about its centre and place its centre at (cx, cy) in an oh x ow canvas, bilinear."""
    h, w = img.shape[:2]; x, y = grid(oh, ow); c, s = math.cos(angle), math.sin(angle)
    u = ((x - cx) * c + (y - cy) * s) / scale + w / 2; v = (-(x - cx) * s + (y - cy) * c) / scale + h / 2
    inside = ((u >= 0) & (u < w - 1) & (v >= 0) & (v < h - 1)).astype(np.float32)
    u, v = np.clip(u, 0, w - 1.001), np.clip(v, 0, h - 1.001); u0, v0 = u.astype(int), v.astype(int); fu, fv = (u - u0)[..., None], (v - v0)[..., None]
    o = (img[v0, u0] * (1 - fu) + img[v0, u0 + 1] * fu) * (1 - fv) + (img[v0 + 1, u0] * (1 - fu) + img[v0 + 1, u0 + 1] * fu) * fv
    o[..., 3] *= inside
    return o


# ---------------- dossier folder ----------------
W, H = 2200, 250
BODY = (6, 12, 2194, 236)
SPINE = 150
GOLD = np.array((1., .84, .59), np.float32)


def stamp_mask(x, y, cx, cy, r, ang, seed):
    """Round office stamp: two rings, a K in the middle, four stars. No words: the game is in two languages."""
    c, s = math.cos(ang), math.sin(ang); u = (x - cx) * c + (y - cy) * s; v = -(x - cx) * s + (y - cy) * c
    rr = np.hypot(u, v)
    m = (np.abs(rr - r) < r * .06) | (np.abs(rr - r * .78) < r * .03)
    k = r * .36
    m |= segs_dist(u, v, [(-k * .45, -k), (-k * .45, k)]) < r * .055
    m |= segs_dist(u, v, [(k * .55, -k), (-k * .4, k * .05), (k * .6, k)]) < r * .05
    for a in range(4):
        t = a * math.pi / 2 + math.pi / 4; px, py = math.cos(t) * r * .89, math.sin(t) * r * .89
        m |= np.hypot(u - px, v - py) < r * .045
    ink = ramp(fbm(*x.shape, 18, 3, seed) + .25, 0, .5)                   # uneven pressure
    return m.astype(np.float32) * (.35 + .65 * ink)


def folder(kind):
    """kind: 'full' (a dossier with papers), 'empty' (a clean folder)."""
    x, y = grid(H, W); img = np.zeros((H, W, 4), np.float32)
    full = kind == "full"
    if full:                                                              # papers sticking out of the top edge
        for k, (x0, x1, top, tilt, col) in enumerate(((640, 1720, 3, .004, (.70, .66, .55)), (1180, 2020, 6, -.003, (.76, .72, .60)), (300, 900, 8, .002, (.66, .62, .52)))):
            yy = top + tilt * (x - x0)
            m = ((x > x0) & (x < x1) & (y > yy) & (y < 60)).astype(np.float32)
            m *= ramp(np.minimum(x - x0, x1 - x), 0, 1.5)
            pc = np.array(col, np.float32) * (1 + .05 * fbm(H, W, 40, 3, 10 + k))[..., None]
            edge = ramp(1.6 - np.abs(y - yy), 0, 1.6)                        # the torn, darker top edge
            pc = pc * (1 - .25 * edge[..., None])
            img = shadow(img, m, 0, 2, 2, .5); img = over(img, pc, m)
    d = rrect(x, y, *BODY, 9)
    body = ramp(-d, -.7, .7)
    img = shadow(img, body, 0, 6, 7, .7)
    base = np.array((.175, .123, .080) if full else (.200, .145, .095), np.float32)
    n1 = fbm(H, W, 220, 4, 1); n2 = fbm(H, W, 30, 3, 2); fib = fbm(H, W, 3, 2, 3)
    blot = ramp(fbm(H, W, 90, 3, 8), .15, .6)
    col = base * (1 + .12 * n1 + .07 * n2 + .04 * fib - .12 * blot)[..., None]
    edge = -d
    wear = ramp(6 - edge, 0, 6) * ramp(fbm(H, W, 40, 3, 4) + (.2 if full else 0), 0, .7)       # scuffed, lighter rim
    col = col + (np.array((.36, .28, .19)) - col) * (wear * (.55 if full else .35))[..., None]
    corner = np.minimum(np.hypot(x - BODY[0], y - BODY[1]), np.hypot(x - BODY[2], y - BODY[3]))
    col = col + (np.array((.40, .31, .21)) - col) * (ramp(50 - corner, 0, 50) * .4)[..., None]   # rubbed corners
    spine = ramp(SPINE - x, -1, 1)                                          # cloth binding tape on the left
    weave = .5 + .25 * np.sin(x * 1.9) + .25 * np.sin(y * 1.9)
    tape = np.array((.115, .088, .068), np.float32) * (.88 + .22 * weave + .06 * n2)[..., None]
    col = col * (1 - spine[..., None]) + tape * spine[..., None]
    col = col * (1 - .35 * ramp(2.2 - np.abs(x - SPINE), 0, 2.2))[..., None] + .06 * ramp(1.5 - np.abs(x - SPINE - 3), 0, 1.5)[..., None]
    for dy in (0, 7):                                                      # faded printed double frame
        fr = np.abs(rrect(x, y, SPINE + 22 + dy, 26 + dy, BODY[2] - 22 - dy, BODY[3] - 16 - dy, 4)) < (1.3 if dy == 0 else .8)
        col = col * (1 - (fr * (.28 if full else .2) * ramp(fbm(H, W, 60, 2, 5 + dy) + .6, 0, .5))[..., None])
    if full:
        crease = np.abs(x - 880 - 25 * np.sin(y / 40)) < 1.2                 # a soft fold across the cover
        col = col * (1 - .12 * crease[..., None]) + .03 * (np.abs(x - 882 - 25 * np.sin(y / 40)) < 1.)[..., None]
        st = stamp_mask(x, y, 1395, 128, 74, -.21, 7)
        col = col + (np.array((.50, .09, .07)) - col) * (st * .45)[..., None]
    light = .88 + .16 * ramp(x / W, 0, 1) + .06 * ramp(1 - y / H, 0, 1)    # the menu lamp is up and to the right
    col = col * light[..., None]
    img = over(img, col, body)
    return img


def hover(img):
    """Warmer and lighter, as if pulled under the lamp, with a thin gold rim."""
    x, y = grid(H, W); o = img.copy()
    glow = .25 + .12 * np.exp(-((x - W * .55) / (W * .45)) ** 2)
    o[..., :3] = o[..., :3] * (1 + glow)[..., None] * np.array((1.12, 1.02, .86), np.float32)
    d = rrect(x, y, *BODY, 9)
    rim = ramp(1.8 - np.abs(d + 1.5), 0, 1.8) * (img[..., 3] > .5)
    o[..., :3] = o[..., :3] + (GOLD - o[..., :3]) * (rim * .55)[..., None]
    halo = blur(ramp(-d, -.7, .7), 9) * (1 - ramp(-d, -.7, .7)) * .35
    o = over(o, np.broadcast_to(GOLD, o.shape[:2] + (3,)).copy(), halo * (img[..., 3] < .99))
    return o


# ---------------- room photos ----------------
def clip_paint(img, x, y, cx, cy, ang, s):
    """A steel paper clip, standing upright over the photo's top edge."""
    c, sn = math.cos(ang), math.sin(ang)
    def P(u, v):
        return (cx + (u * c - v * sn) * s, cy + (u * sn + v * c) * s)
    outer = [P(-7, 40), P(-7, -26), P(0, -33), P(7, -26), P(7, 32)]
    inner = [P(-3.2, 32), P(-3.2, -18), P(0, -21), P(3.2, -18), P(3.2, 20)]
    d = np.minimum(segs_dist(x, y, outer), segs_dist(x, y, inner))
    d = np.minimum(d, segs_dist(x, y, [P(7, 32), P(5.5, 38), P(1, 39.5), P(-3.2, 36), P(-3.2, 32)]))
    w = 1.35 * s
    m = ramp(w - d, -.6, .6)
    img = shadow(img, m, 2, 3, 2, .55)
    sh = ramp(w - d, 0, w)                                                  # rounder wire: bright in the middle
    col = np.array((.42, .42, .44), np.float32) + (np.array((.92, .92, .9)) - .42) * (sh ** 1.5)[..., None]
    return over(img, col, m)


def photo(src, ang, seed):
    S = 256; ph = load(src)[..., :3]; h, w = ph.shape[:2]
    side = min(h, w); ph = ph[(h - side) // 2:(h + side) // 2, (w - side) // 2:(w + side) // 2]
    lum = (ph @ np.array((.3, .59, .11), np.float32))[..., None]
    ph = ph + (lum - ph) * .35                                              # faded colour print
    ph = ph * np.array((1.06, 1.0, .86), np.float32) * .9 + .05
    px, py = grid(side, side); r = np.hypot(px / side - .5, py / side - .5)
    ph = ph * (1 - .45 * ramp(r, .3, .75))[..., None]
    ph = ph * (1 + .06 * fbm(side, side, 3, 1, seed))[..., None]
    P = 210; B = 11                                                          # print size with its white border
    pr = np.zeros((P, P, 4), np.float32)
    k = side / (P - 2 * B); xx, yy = grid(P - 2 * B, P - 2 * B)
    sx = np.clip((xx * k).astype(int), 0, side - 1); sy = np.clip((yy * k).astype(int), 0, side - 1)
    small = blur(ph, max(1, int(k / 2)))[sy, sx]
    pr[..., :3] = np.array((.86, .83, .74), np.float32) * (1 + .04 * fbm(P, P, 20, 2, seed + 1))[..., None]
    pr[B:P - B, B:P - B, :3] = small; pr[..., 3] = 1
    gx, gy = grid(P, P); pr[..., :3] *= (1 - .12 * ramp(4 - np.minimum(np.minimum(gx, P - gx), np.minimum(gy, P - gy)), 0, 4))[..., None]
    img = np.zeros((S, S, 4), np.float32)
    placed = warp(pr, ang, 1., S, S, S / 2, S / 2 + 10)
    img = shadow(img, placed[..., 3], 3, 5, 5, .6); img = over(img, placed[..., :3], placed[..., 3])
    x, y = grid(S, S)
    return clip_paint(img, x, y, S / 2 - 62, S / 2 - 88, -.05 + ang * .5, 1.05)


# ---------------- panel ----------------
def panel():
    PW, PH = 2360, 1520; x, y = grid(PH, PW); img = np.zeros((PH, PW, 4), np.float32)
    d = rrect(x, y, 0, 0, PW, PH, 18); a = ramp(-d, -.7, .7)
    g = fbm(PH, PW, 40, 4, 20, aspect=.08); g2 = fbm(PH, PW, 300, 3, 21)
    wood = np.array((.085, .058, .040), np.float32) * (1 + .22 * g + .12 * g2)[..., None]
    img = over(img, wood, a)
    M = 44; bd = rrect(x, y, M, M, PW - M, PH - M, 6); ba = ramp(-bd, -.7, .7)
    img = shadow(img, ba, 0, 4, 6, .6)
    leather = np.array((.050, .085, .062), np.float32) * (1 + .10 * fbm(PH, PW, 8, 3, 22) + .12 * fbm(PH, PW, 260, 3, 23))[..., None]
    img = over(img, leather, ba)
    for cx, cy, sx, sy in ((M, M, 1, 1), (PW - M, M, -1, 1), (M, PH - M, 1, -1), (PW - M, PH - M, -1, -1)):   # leather corner pockets
        u, v = (x - cx) * sx, (y - cy) * sy
        tri = ((u + v) < 190) & (u > 0) & (v > 0)
        ta = tri.astype(np.float32)
        img = shadow(img, ta, 0, 3, 4, .5)
        cc = np.array((.13, .075, .05), np.float32) * (1 + .1 * fbm(PH, PW, 8, 2, 24))[..., None]
        cc = cc * (1 + .5 * ramp(3 - np.abs(u + v - 186), 0, 3))[..., None]
        img = over(img, cc, ta)
    stitch = (np.abs(bd + 14) < 1.1) & (((x + y) // 9) % 2 == 0)
    img[..., :3] = img[..., :3] * (1 + .35 * stitch[..., None])
    lamp = np.exp(-(((x - PW * .92) / (PW * .55)) ** 2 + ((y + PH * .1) / (PH * .75)) ** 2))
    img[..., :3] = img[..., :3] * (.55 + .85 * lamp)[..., None] * np.array((1.08, 1.0, .88), np.float32)
    rim = ramp(2.5 - np.abs(d + 3), 0, 2.5)
    img[..., :3] = img[..., :3] + (np.array((.55, .42, .22)) - img[..., :3]) * (rim * .35 * (.4 + lamp))[..., None]
    return img


full = folder("full"); empty = folder("empty")
save(full, os.path.join(out, "SaveSlot.png")); save(hover(full), os.path.join(out, "SaveSlot_Hover.png"))
save(empty, os.path.join(out, "SaveSlot_Empty.png")); save(hover(empty), os.path.join(out, "SaveSlot_Empty_Hover.png"))
for k, ang in ((1, -.06), (2, .045), (3, -.03), (4, .06)):
    save(photo(os.path.join(work, "room%d.png" % k), ang, k), os.path.join(out, "SaveIcon_Room%d.png" % k))
save(panel(), os.path.join(out, "SaveSlotsPanel.png"))
print("SLOTS DONE")
