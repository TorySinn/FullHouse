import bpy, math, os
import numpy as np

# Shared 2D painting helpers for the menu art (#36, #37). Images are y down, RGBA float.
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


