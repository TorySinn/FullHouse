import math, os, sys
import numpy as np

# Run: blender -b --factory-startup --python settings_build.py -- <work folder>
# Settings window and pause menu art (#37): a croupier's table. Green felt, padded leather rail, brass inlay, chips.
work = sys.argv[sys.argv.index("--") + 1]
sys.path.insert(0, work)
from uiart import *  # noqa: E402,F403

out = os.path.join(work, "export"); os.makedirs(out, exist_ok=True)
GOLD = np.array((1., .84, .59), np.float32)
BRASS = np.array((.66, .49, .24), np.float32)


def felt(h, w, seed, base=(.045, .092, .064)):
    n = fbm(h, w, 6, 3, seed) * .07 + fbm(h, w, 180, 3, seed + 1) * .10
    return np.array(base, np.float32) * (1 + n)[..., None]


def table(w, h, rail, seed, margin=20, lamp=(.5, -.15)):
    """Felt inside a padded leather rail with a brass inlay, brass studs at the corners, soft shadow outside."""
    x, y = grid(h, w); img = np.zeros((h, w, 4), np.float32)
    x0, y0, x1, y1 = margin, margin, w - margin, h - margin
    d = rrect(x, y, x0, y0, x1, y1, 40); a = ramp(-d, -.7, .7)
    img = over(img, np.zeros((h, w, 3), np.float32), blur(a, 14) * .75)
    t = np.clip(-d / rail, 0, 1)                                            # 0 at the outer edge, 1 at the felt
    bulge = np.sin(np.pi * np.clip(t, 0, 1))
    up = ramp(-(y - (y0 + y1) / 2) / ((y1 - y0) / 2), -1, 1)               # rail catches the light on its upper side
    leather = np.array((.105, .062, .046), np.float32) * (1 + .10 * fbm(h, w, 5, 3, seed + 2) + .08 * fbm(h, w, 120, 2, seed + 3))[..., None]
    leather = leather * (.55 + .75 * bulge * (.7 + .3 * up))[..., None]
    spec = ramp(bulge - .82, 0, .18) * (.4 + .6 * up)
    leather = leather + (np.array((.42, .30, .22)) - leather) * (spec * .35)[..., None]
    fe = felt(h, w, seed)
    lx, ly = lamp
    pool = np.exp(-(((x / w - lx) / .55) ** 2 + ((y / h - ly) / .75) ** 2))
    fe = fe * (.6 + .9 * pool)[..., None] * np.array((1.06, 1.0, .9), np.float32)
    inner = d + rail                                                       # 0 on the rail's inner edge
    fe = fe * (1 - .45 * ramp(18 - (-inner), 0, 18))[..., None]            # the rail's shadow on the felt
    col = np.where((t < 1)[..., None], leather, fe)
    inlay = ramp(3.2 - np.abs(inner + 10), 0, 1.2)                         # brass inlay line just inside the rail
    shade = .65 + .5 * ramp(-(inner + 10), -3, 3)
    col = col + (BRASS * shade[..., None] * (.8 + .4 * pool[..., None]) - col) * inlay[..., None]
    for cx, cy in ((x0 + rail * .5, y0 + rail * .5), (x1 - rail * .5, y0 + rail * .5), (x0 + rail * .5, y1 - rail * .5), (x1 - rail * .5, y1 - rail * .5)):
        r = np.hypot(x - cx, y - cy); s = ramp(9 - r, 0, 1.5)
        dome = np.clip(1 - (r / 9) ** 2, 0, 1) ** .5 * (.6 + .4 * ramp(-(x - cx + y - cy) / 9, -1, 1))
        col = col + (BRASS * (.5 + .9 * dome)[..., None] - col) * s[..., None]
    return over(img, col, a)


def plaque(w, h, selected, seed):
    """A tab: worn leather plaque; the selected one is a lit felt plate with a brass rim."""
    x, y = grid(h, w); img = np.zeros((h, w, 4), np.float32); m = 10
    d = rrect(x, y, m, m, w - m, h - m, 22); a = ramp(-d, -.7, .7)
    img = over(img, np.zeros((h, w, 3), np.float32), blur(a, 5) * .6)
    if selected:
        col = felt(h, w, seed, (.07, .135, .092)) * (1.25 - .45 * (y / h))[..., None]
        rim = ramp(6 - (-d), 0, 1.5)
        rimc = BRASS * (.8 + .6 * ramp(1 - y / h, 0, 1))[..., None]
        col = col + (rimc - col) * rim[..., None]
        glow = np.exp(-(((x / w - .5) / .45) ** 2 + ((y / h) / .5) ** 2)) * .35
        col = col + (GOLD * .3 - col) * (glow * (rim < .5))[..., None]
    else:
        col = np.array((.085, .058, .044), np.float32) * (1 + .10 * fbm(h, w, 5, 3, seed) + .1 * fbm(h, w, 80, 2, seed + 1))[..., None]
        col = col * (1.15 - .35 * (y / h))[..., None]
        stitch = (np.abs(d + 9) < 1.1) & ((((x + y) // 7) % 2) == 0)
        col = col * (1 + .6 * stitch[..., None])
        edge = ramp(3 - (-d), 0, 3)
        col = col + (np.array((.22, .15, .10)) - col) * (edge * .5)[..., None]
    return over(img, col, a)


def divider(w, h):
    x, y = grid(h, w); img = np.zeros((h, w, 4), np.float32)
    fade = ramp(np.minimum(x, w - x), 0, 140)
    groove = ramp(2.6 - np.abs(y - h / 2 + 1), 0, 1.2)
    lip = ramp(1.6 - np.abs(y - h / 2 - 2.5), 0, 1.)
    img = over(img, np.zeros((h, w, 3), np.float32) + .01, groove * fade * .8)
    img = over(img, np.broadcast_to(BRASS * 1.15, (h, w, 3)).copy(), lip * fade)
    return img


def chip(w, h, R, seed, arrow=0, lit=False):
    """A casino chip seen from above; arrow = -1 (left), +1 (right) or 0 (plain, for the slider knob)."""
    x, y = grid(h, w); cx, cy = w / 2, h / 2; img = np.zeros((h, w, 4), np.float32)
    r = np.hypot(x - cx, y - cy); ang = np.arctan2(y - cy, x - cx)
    a = ramp(R - r, -.7, .7)
    img = over(img, np.zeros((h, w, 3), np.float32), blur(ramp(R - np.hypot(x - cx - 3, y - cy - 6), -.7, .7), 6) * .7)
    red = np.array((.52, .075, .065), np.float32) * (1 + .05 * fbm(h, w, 6, 2, seed))[..., None]
    ivory = np.array((.86, .82, .70), np.float32)
    col = red.copy()
    insert = (r > R * .74) & (np.abs(((ang / (2 * np.pi) * 6) % 1) - .5) < .16)          # six edge spots
    col = np.where(insert[..., None], ivory, col)
    ring = np.abs(r - R * .62) < R * .035
    col = np.where(ring[..., None], ivory * .95, col)
    inner = r < R * .55
    col = np.where(inner[..., None], red * .82, col)
    if arrow:
        u = (x - cx) * arrow; v = y - cy                                    # triangle pointing to `arrow`
        tri = (u < R * .26) & (u > -R * .22) & (np.abs(v) < (R * .26 - u) * .95)
        sh = ((u - 2) < R * .26) & ((u - 2) > -R * .22) & (np.abs(v - 3) < (R * .26 - (u - 2)) * .95)
        col = col * (1 - .35 * (sh & ~tri))[..., None]
        col = np.where(tri[..., None], (GOLD if lit else ivory) * (.9 + .15 * ramp(-v / R, -.3, .3))[..., None], col)
    else:
        k = ramp(R * .1 - np.abs(r - R * .3), 0, R * .05)
        col = col + (ivory - col) * (k * .9)[..., None]
    dome = .82 + .3 * ramp(-((x - cx) + (y - cy)) / R, -1, 1)               # light from the upper left
    col = col * dome[..., None]
    edge = ramp(R * .07 - (R - r), 0, R * .07)
    col = col * (1 - .35 * edge)[..., None]
    if lit:
        col = col * 1.18
        rim = ramp(3.2 - np.abs(r - R + 1.5), 0, 2.)
        col = col + (GOLD - col) * (rim * .85)[..., None]
        halo = blur(a, 6) * (1 - a) * .55
        img = over(img, np.broadcast_to(GOLD, (h, w, 3)).copy(), halo)
    return over(img, col, a)


def track(w, h, filled):
    x, y = grid(h, w); img = np.zeros((h, w, 4), np.float32); m = 8
    d = rrect(x, y, m, m, w - m, h - m, (h - 2 * m) / 2); a = ramp(-d, -.7, .7)
    if filled:
        col = np.broadcast_to(BRASS, (h, w, 3)) * (1.25 - .55 * (y / h))[..., None]
        col = col * (1 + .05 * fbm(h, w, 30, 2, 3))[..., None]
        img = over(img, np.broadcast_to(GOLD, (h, w, 3)).copy(), blur(a, 5) * (1 - a) * .4)
    else:
        col = np.array((.012, .02, .016), np.float32) * np.ones((h, w, 1), np.float32)
        col = col + .06 * ramp(y - (h - m - 5), 0, 4)[..., None] * np.array((.9, .7, .4))   # lit lower lip of the groove
        inner_sh = ramp(8 - (-d), 0, 8) * ramp(-(y - h / 2), -h, h)
        col = col * (1 - .5 * inner_sh)[..., None]
    return over(img, np.ascontiguousarray(col, np.float32), a)


S = {}
S["SettingsWindow"] = table(2200, 1240, 60, 1, lamp=(.5, -.2))
S["PauseWindow"] = table(1400, 1200, 60, 2, lamp=(.5, -.25))
S["Tab"] = plaque(520, 140, False, 3)
S["Tab_Selected"] = plaque(520, 140, True, 4)
S["Divider"] = divider(2040, 12)
for name, ar in (("Arrow_Left", -1), ("Arrow_Right", 1)):
    S[name] = chip(140, 160, 56, 5, ar, False); S[name + "_Hover"] = chip(140, 160, 56, 5, ar, True)
S["Slider_Track"] = track(1200, 56, False)
S["Slider_Fill"] = track(1200, 56, True)
S["Slider_Knob"] = chip(128, 128, 50, 6, 0, False)
S["Slider_Knob_Hover"] = chip(128, 128, 50, 6, 0, True)
for k, v in S.items():
    save(v, os.path.join(out, k + ".png"))
print("SETTINGS DONE")
