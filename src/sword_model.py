"""3D models of the five swords, rendered offline with numpy.

Model space: u runs along the sword (0 = tip, 1 = pommel), x is the width, z is the thickness.
Each sword is a solid bounded by z = +H(x, u) and z = -H(x, u).
Parts are added one by one; the thicker part wins where parts overlap.
render() looks along z after rolling the sword around its own axis.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

PPU = 1500          # model grid pixels per unit length
U0, U1 = -0.02, 1.03

STYLES = ("qingming", "chixiao", "zidian", "shuanghua", "xuanyuan")

# Windows fonts first, then Linux ones. Without any of them the inscriptions are left out.
CJK_FONTS = (
    r"C:\Windows\Fonts\STLITI.TTF",
    r"C:\Windows\Fonts\simkai.ttf",
    r"C:\Windows\Fonts\simsun.ttc",
    "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc",
)


def cjk_font(px):
    for path in CJK_FONTS:
        if os.path.exists(path):
            return ImageFont.truetype(path, px)
    return None


def lin(r, g, b):
    """sRGB 0-255 to linear."""
    return np.array([(c / 255.0) ** 2.2 for c in (r, g, b)], np.float32)


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def blur(a, r):
    """Three box passes, close to a Gaussian with sigma ~ r."""
    r = max(1, int(round(r)))
    for axis in (0, 1):
        for _ in range(3):
            p = np.concatenate([np.repeat(np.take(a, [0], axis), r + 1, axis), a,
                                np.repeat(np.take(a, [-1], axis), r, axis)], axis)
            c = np.cumsum(p, axis, dtype=np.float64)
            n = a.shape[axis]
            hi = np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis)
            lo = np.take(c, np.arange(0, n), axis)
            a = ((hi - lo) / (2 * r + 1)).astype(np.float32)
    return a


def inner_distance(mask, cap):
    """Distance in pixels from each inside pixel to the outline, capped at `cap`."""
    g = np.where(mask, np.float32(cap), np.float32(0))
    for y in range(1, g.shape[0]):
        np.minimum(g[y], g[y - 1] + 1, out=g[y])
    for y in range(g.shape[0] - 2, -1, -1):
        np.minimum(g[y], g[y + 1] + 1, out=g[y])
    g2 = g * g
    best = g2.copy()
    for dx in range(1, cap):
        best[:, dx:] = np.minimum(best[:, dx:], g2[:, :-dx] + dx * dx)
        best[:, :-dx] = np.minimum(best[:, :-dx], g2[:, dx:] + dx * dx)
    return np.sqrt(best)


def mat(alb, metal=0.0, rough=0.3, trans=0.0, emis=(0, 0, 0), glow=0.0):
    return dict(alb=lin(*alb), metal=metal, rough=rough, trans=trans, emis=lin(*emis) * glow)


class Model:
    def __init__(self, half_width):
        self.hw = half_width
        self.nx = int(round(2 * half_width * PPU)) | 1
        self.nu = int(round((U1 - U0) * PPU))
        self.x = ((np.arange(self.nx) - self.nx // 2) / PPU).astype(np.float32)[None, :]
        self.u = (U0 + np.arange(self.nu) / PPU).astype(np.float32)[:, None]
        shape = (self.nu, self.nx)
        self.h = np.zeros(shape, np.float32)
        self.alb = np.zeros(shape + (3,), np.float32)
        self.emis = np.zeros(shape + (3,), np.float32)
        self.metal = np.zeros(shape, np.float32)
        self.rough = np.full(shape, 0.3, np.float32)
        self.trans = np.zeros(shape, np.float32)

    # --- adding parts ---
    def add(self, h, m, where=None):
        """Union with a solid of half thickness h. h == 0 means empty."""
        sel = h > self.h if where is None else (h > self.h) & where
        self.h[sel] = np.broadcast_to(h, self.h.shape)[sel]
        self.paint(sel, m)

    def paint(self, sel, m):
        for k in ("alb", "emis", "metal", "rough", "trans"):
            getattr(self, k)[sel] = m[k]

    def tint(self, w, color):
        w = w[..., None]
        self.alb[:] = self.alb * (1 - w) + color * w

    def glow(self, w, color):
        self.emis += np.clip(w, 0, None)[..., None] * color

    def mask(self, polys):
        im = Image.new("L", (self.nx, self.nu), 0)
        d = ImageDraw.Draw(im)
        for p in polys:
            d.polygon([(x * PPU + self.nx // 2, (u - U0) * PPU) for x, u in p], fill=255)
        return np.asarray(im) > 127

    def relief(self, polys, thick, round_r, m, ridge=False, groove=0.0):
        """Extrude outlines. Rounded edge by default, roof-shaped if ridge.
        groove cuts a line parallel to the outline."""
        msk = self.mask(polys)
        rows = np.where(msk.any(1))[0]
        cols = np.where(msk.any(0))[0]
        if len(rows) == 0:
            return
        s = np.s_[max(0, rows[0] - 4):rows[-1] + 5, max(0, cols[0] - 4):cols[-1] + 5]
        cap = max(4, int(round_r * PPU))
        d = np.clip(blur(inner_distance(msk[s], cap), 1) / cap, 0, 1)
        prof = d if ridge else np.sqrt(1 - (1 - d) ** 2)
        if groove:
            prof = prof - groove * np.exp(-((d - 0.62) / 0.10) ** 2)
        h = np.zeros_like(self.h)
        h[s] = np.where(msk[s], thick * (0.10 + 0.90 * prof), 0)
        self.add(h, m)

    def finish(self):
        """Smooth the pixel stairs and bleed materials past the outline.
        Without the bleed, rays that graze an edge pick up the empty black material."""
        solid = self.h > 0
        self.h = np.clip(blur(self.h, 1), 0, None)
        for _ in range(5):
            for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
                src = np.roll(solid, step, axis) & ~solid
                for k in ("alb", "emis", "metal", "rough", "trans"):
                    a = getattr(self, k)
                    a[src] = np.roll(a, step, axis)[src]
                solid = solid | src

    def lathe(self, profile, m, flat=1.0, wrap=None):
        """Solid of revolution. profile = [(u, radius), ...]."""
        us, rs = zip(*profile)
        r = np.interp(self.u[:, 0], us, rs, left=0, right=0).astype(np.float32)[:, None]
        h = flat * np.sqrt(np.clip(r * r - self.x ** 2, 0, None))
        if wrap:
            turns, depth = wrap
            ang = np.arcsin(np.clip(self.x / np.maximum(r, 1e-6), -1, 1)) / math.pi
            h = np.where(h > 0, h + depth * np.abs(np.sin(math.pi * (self.u * turns + ang))), 0)
        self.add(h, m)

    def gem(self, u, r, m, bezel, x=0.0, base=0.0):
        d2 = (self.x - x) ** 2 + (self.u - u) ** 2
        ring = np.sqrt(np.clip((r * 0.30) ** 2 - (np.sqrt(d2) - r * 1.12) ** 2, 0, None))
        self.add(np.where(ring > 0, base + ring * 1.4, 0), bezel)
        ball = np.sqrt(np.clip(r * r - d2, 0, None))
        self.add(np.where(ball > 0, base + ball * 0.9, 0), m)


def horn(p0, p1, p2, w, belly=0.35, n=26):
    """Tapered blade-like stroke along a quadratic curve, pointed at p2."""
    left, right = [], []
    for i in range(n + 1):
        t = i / n
        x = (1 - t) ** 2 * p0[0] + 2 * t * (1 - t) * p1[0] + t * t * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * t * (1 - t) * p1[1] + t * t * p2[1]
        dx = 2 * (1 - t) * (p1[0] - p0[0]) + 2 * t * (p2[0] - p1[0])
        dy = 2 * (1 - t) * (p1[1] - p0[1]) + 2 * t * (p2[1] - p1[1])
        L = math.hypot(dx, dy) or 1.0
        hw = w * (1 - t) ** 0.8 * (1 + belly * math.sin(math.pi * t) * 2)
        left.append((x - dy / L * hw, y + dx / L * hw))
        right.append((x + dy / L * hw, y - dx / L * hw))
    return left + right[::-1]


def mirror(poly):
    return [(-x, u) for x, u in poly]


# ---------------------------------------------------------------- the five swords

GOLD = (255, 196, 92)
SILVER = (214, 222, 236)

LOOK = {
    # aura: soft light around the sword. rim: coloured light from behind. edge: glow along the cutting edge.
    "qingming": dict(aura=(20, 235, 150), rim=(60, 255, 190), edge=(120, 255, 205)),
    "chixiao": dict(aura=(255, 80, 24), rim=(255, 130, 40), edge=(255, 190, 90)),
    "zidian": dict(aura=(150, 70, 255), rim=(150, 120, 255), edge=(190, 170, 255)),
    "shuanghua": dict(aura=(60, 190, 255), rim=(120, 215, 255), edge=(210, 245, 255)),
    "xuanyuan": dict(aura=(255, 190, 50), rim=(255, 210, 110), edge=(255, 240, 180)),
}


def light_edges(M, ub, tip=0.0):
    """Thin lines of light along both cutting edges. render() colours each side.
    Works from the finished outline, so it fits every blade shape. The lines fade out at u < tip."""
    solid = (M.h > 0) & (M.u < ub - 0.004)
    n = np.maximum(solid.sum(1), 1)[:, None]
    mid = np.where(solid, M.x, 0).sum(1)[:, None] / n
    d = n / 2 / PPU - np.abs(M.x - mid)     # distance to the edge
    lines = np.where(solid, np.exp(-(d / 0.0021) ** 2), 0)
    M.glow(lines * sstep(0.35 * tip, tip, M.u) if tip else lines, lin(255, 255, 255))


def bamboo_sword(k, hw):
    """The plain jade sword of the arrays: straight blade, disc guard, turned grip, flared pommel."""
    M = Model(hw)
    x, u = M.x, M.u
    ub, ug = 0.735, 0.765
    tm = u / ub
    on = (u >= 0) & (u <= ub + 0.01)
    steel = mat((15, 70, 55), metal=1, rough=0.24)
    jade = mat((5, 60, 38), rough=0.10, trans=0.16)
    lip = mat((40, 150, 112), rough=0.10, trans=0.30)
    gold = mat((255, 200, 84), metal=1, rough=0.18)
    w = 0.0300 * k * np.clip(tm / 0.115, 0, 1) ** 0.62 * (0.94 + 0.06 * np.clip(tm, 0, 1))
    s = np.abs(x) / np.maximum(w, 1e-6)
    # Flat middle with a fuller, then a steep bevel.
    prof = np.where(s < 0.60, 1 - 0.10 * s, 0.94 * (1 - s) / 0.40)
    prof = prof - 0.30 * np.exp(-(s / 0.20) ** 2) * sstep(0.16, 0.26, tm)
    # The point is a plain roof: one side catches the light, the other stays dark.
    roof = 1 - sstep(0.12, 0.25, tm)
    prof = prof * (1 - roof) + 1.5 * (1 - s) * roof
    M.add(np.where((s < 1) & on, 0.0120 * k * np.clip(prof, 0.04, None) * np.clip(tm / 0.10, 0.15, 1), 0).astype(np.float32), steel)
    M.tint(0.55 * roof * ((s < 1) & on), lin(8, 34, 30))
    # Faint bamboo joints, engraved.
    for n in (0.26, 0.42, 0.58, 0.74, 0.90):
        M.h -= np.where((s < 0.95) & on, 0.0022 * k * np.exp(-((tm - n) / 0.0045) ** 2), 0)
    M.lathe([(ub - 0.012, 0.0215 * k), (ub - 0.004, 0.0265 * k), (ug - 0.008, 0.0265 * k)], gold)
    M.lathe([(ug - 0.011, 0.040 * k), (ug - 0.006, 0.052 * k), (ug + 0.005, 0.052 * k), (ug + 0.010, 0.036 * k)], jade)
    M.lathe([(ug - 0.0045, 0.0560 * k), (ug + 0.0035, 0.0560 * k)], gold)
    # Turned grip: a slim stem with close rings. It must stay slim, or the 72 grips of the wheel merge into a sheet.
    M.lathe([(ug + 0.008, 0.0165 * k), (0.86, 0.0120 * k), (0.962, 0.0128 * k)], jade)
    for i in range(12):
        ru, big = ug + 0.024 + i * 0.0152, i % 4 == 0
        q = (0.0190 if big else 0.0152) * k
        M.lathe([(ru - 0.0048, q * 0.78), (ru - 0.0014, q), (ru + 0.0014, q), (ru + 0.0048, q * 0.78)], lip if big else jade)
    M.lathe([(0.958, 0.0125 * k), (0.976, 0.0165 * k), (0.984, 0.0270 * k), (0.996, 0.0270 * k), (1.0, 0.0200 * k)], jade)
    M.lathe([(0.988, 0.0285 * k), (0.993, 0.0285 * k)], gold)
    light_edges(M, ub, 0.16)
    M.finish()
    return M


def build(style, k=1.0, hw=0.125, array=False):
    """k widens everything across the blade. Small cursors need a stockier sword than the array.
    array: the look used by the sword arrays, with lit edges and without small engravings."""
    if array and style == "qingming":
        return bamboo_sword(k, hw)
    M = Model(hw)
    x, u = M.x, M.u
    look = LOOK[style]
    edge_c = lin(*look["edge"])
    ub = 0.735                         # blade / guard joint
    ug = 0.765                         # guard centre
    tm = u / ub                        # 0 at the tip, 1 at the guard
    on = (u >= 0) & (u <= ub + 0.03)

    def blade(w, thick, prof, m, cx=0.0):
        s = np.abs(x - cx) / np.maximum(w, 1e-6)
        h = np.where((s < 1) & on, thick * np.clip(prof(s), 0.04, None), 0).astype(np.float32)
        taper = np.clip(w / np.maximum(w.max(), 1e-6), 0, 1)
        M.add(h * (0.25 + 0.75 * taper), m)
        return s

    def jian_width(w0, tip_len, waist=0.0):
        t = np.clip(tm / tip_len, 0, 1)
        body = 1 - (1 - t) ** 1.75
        return w0 * k * body * (1 - waist * np.sin(np.clip(tm, 0, 1) * math.pi) ** 2) * (0.90 + 0.10 * np.clip(tm, 0, 1))

    def edge_light(s, amount):
        M.glow(np.where((s < 1) & on, np.exp(-((1 - s) / 0.12) ** 2), 0) * amount, edge_c)

    def inscribe(text, u_from, step, size, color, amount):
        font = cjk_font(int(min(size * k, step * 0.98) * PPU))
        if font is None or array:
            return
        im = Image.new("L", (M.nx, M.nu), 0)
        d = ImageDraw.Draw(im)
        for i, ch in enumerate(text):
            d.text((M.nx // 2, (u_from + i * step - U0) * PPU), ch, font=font, fill=255, anchor="mm")
        g = np.asarray(im, np.float32) / 255
        M.h -= blur(g, 1) * 0.0010 * k
        M.glow(g * amount, color)

    if style == "qingming":
        # Green bamboo jade: five internodes, gold bands at the nodes, bamboo-leaf guard.
        jade = mat((4, 104, 66), rough=0.08, trans=0.55)
        gold = mat(GOLD, metal=1, rough=0.20)
        nodes = (0.24, 0.43, 0.61, 0.80)
        bump = sum(np.exp(-((tm - n) / 0.012) ** 2) for n in nodes)
        pinch = sum(np.exp(-((tm - n) / 0.055) ** 2) for n in nodes)
        w = jian_width(0.0275, 0.30) * (1 - 0.10 * pinch + 0.16 * bump)
        s = blade(w, 0.0150 * k, lambda s: np.where(s < 0.66, 1 - 0.62 * s, 0.591 * (1 - s) / 0.34), jade)
        ring = np.clip(bump * 1.3 - 0.45, 0, 1) * (s < 1) * on
        M.h += ring * 0.0022 * k
        M.paint((ring > 0.25) & (M.h > 0), gold)
        vein = 0.5 + 0.5 * np.sin(x / k * 900 + 3 * np.sin(u * 40)) * np.sin(u * 23 + x / k * 200)
        M.tint(np.where((s < 0.95) & (M.metal < 0.5), 0.30 * vein ** 2, 0), lin(60, 206, 140))
        M.glow(np.where((s < 1) & on & (M.metal < 0.5), np.exp(-(s / 0.07) ** 2) * 0.55, 0), lin(170, 255, 215))
        edge_light(s, 0.40)
        inscribe("青竹", 0.490, 0.045, 0.031, lin(255, 232, 140), 1.7)
        inscribe("蜂雲", 0.628, 0.045, 0.031, lin(255, 232, 140), 1.7)
        for sg in (1, -1):
            for p1, p2, wd, th in (
                ((0.045, ug + 0.018), (0.098, ug + 0.030), 0.0080, 0.0100),
                ((0.045, ug - 0.004), (0.092, ug - 0.030), 0.0085, 0.0120),
                ((0.020, ug - 0.020), (0.052, ug - 0.075), 0.0070, 0.0105),
            ):
                f = lambda p: (sg * p[0] * k, ug + (p[1] - ug) * (1 + 0.25 * (k - 1)))
                M.relief([horn(f((0.004, ug)), f(p1), f(p2), wd * k)], th * k, 0.0075 * k, gold, ridge=True)
        M.lathe([(ub - 0.022, 0.017 * k), (ub - 0.010, 0.025 * k), (ug + 0.012, 0.026 * k), (ug + 0.022, 0.016 * k)], gold, flat=0.62)
        M.gem(ug - 0.003, 0.0125 * k, mat((20, 220, 140), rough=0.05, trans=1, emis=(90, 255, 190), glow=0.9), gold, base=0.010 * k)
        grip = mat((14, 92, 62), rough=0.55, trans=0.2)
        pommel = [(0.945, 0.011 * k), (0.955, 0.019 * k), (0.972, 0.020 * k), (0.988, 0.012 * k), (1.0, 0.002)]

    elif style == "chixiao":
        # Flame blade: both edges ripple together, molten seam down the middle, fire guard.
        steel = mat((186, 44, 24), metal=0.9, rough=0.20)
        gold = mat((255, 168, 62), metal=1, rough=0.20)
        amp = sstep(0.05, 0.40, tm) * (1 - 0.45 * tm)
        cx = 0.0050 * k * amp * np.sin(tm * math.pi * 6.3)
        w = jian_width(0.0320, 0.34) * (1 + 0.17 * np.sin(tm * math.pi * 12.6 + 0.6) * amp)
        s = blade(w, 0.0155 * k, lambda s: np.where(s < 0.60, 1 - 0.60 * s, 0.64 * (1 - s) / 0.40), steel, cx)
        seam = np.abs(x - cx * 1.25) / (0.0040 * k * np.clip(tm * 1.5, 0.05, 1.1))
        body = (s < 0.9) & on & (tm > 0.03)
        M.h -= np.where(body, 0.0035 * k * np.exp(-seam ** 2), 0)
        flick = 0.75 + 0.25 * np.sin(u * 160 + 4 * np.sin(u * 37))
        M.glow(np.where(body, np.exp(-seam ** 2) * 2.6 * flick, 0), lin(255, 176, 60))
        M.glow(np.where(body, np.exp(-(seam / 2.4) ** 2) * 0.45, 0), lin(255, 60, 16))
        crack = np.abs(np.sin(u * 95 + 2.2 * np.sin(x / k * 260)) + 0.6 * np.sin(x / k * 420 + u * 60))
        M.glow(np.where(body, np.exp(-(crack / 0.10) ** 2) * (1 - s) * 1.1 * sstep(0.15, 0.5, tm), 0), lin(255, 120, 34))
        edge_light(s, 1.0)
        for sg in (1, -1):
            for p0, p1, p2, wd, th in (
                ((0.006, ug + 0.004), (0.060, ug + 0.030), (0.100, ug - 0.022), 0.0105, 0.0125),
                ((0.010, ug), (0.064, ug - 0.002), (0.066, ug - 0.062), 0.0090, 0.0115),
                ((0.010, ug - 0.006), (0.040, ug - 0.030), (0.034, ug - 0.092), 0.0075, 0.0100),
            ):
                f = lambda p: (sg * p[0] * k, p[1])
                M.relief([horn(f(p0), f(p1), f(p2), wd * k)], th * k, 0.0085 * k, gold, groove=0.35)
        M.lathe([(ub - 0.020, 0.012 * k), (ub - 0.006, 0.024 * k), (ug + 0.014, 0.025 * k), (ug + 0.024, 0.015 * k)], gold, flat=0.66)
        M.gem(ug - 0.002, 0.0140 * k, mat((230, 40, 14), rough=0.05, trans=1, emis=(255, 120, 30), glow=1.6), gold, base=0.010 * k)
        grip = mat((104, 22, 14), rough=0.55)
        pommel = [(0.945, 0.011 * k), (0.958, 0.021 * k), (0.968, 0.014 * k), (0.980, 0.013 * k), (1.0, 0.001)]

    elif style == "zidian":
        # Lightning blade: stepped barbs, split fuller filled with plasma, swept angular wings.
        steel = mat((104, 88, 190), metal=1, rough=0.17)
        alloy = mat((176, 178, 224), metal=1, rough=0.20)
        saw = np.zeros_like(tm)
        for a, b, d in ((0.20, 0.38, 0.30), (0.38, 0.57, 0.34), (0.57, 0.78, 0.36)):
            t = (tm - a) / (b - a)
            saw = saw + np.where((t >= 0) & (t < 1), d * np.clip(t, 0, 1) ** 1.5, 0)
        w = 0.0265 * k * np.clip(tm / 0.17, 0, 1) ** 0.85 * (0.72 + saw + 0.10 * sstep(0.78, 1, tm))
        s = blade(w, 0.0140 * k, lambda s: np.where(s < 0.50, 1 - 0.50 * s, 0.75 * (1 - s) / 0.50), steel)
        zig = 2 * np.abs(((u * 17) % 1.0) - 0.5) - 0.5
        bolt = np.abs(x - zig * 0.0085 * k * sstep(0.10, 0.45, tm)) / (0.0017 * k * np.clip(tm * 3, 0.1, 1))
        slot = (tm > 0.08) & (tm < 0.99) & (s < 0.62)
        M.h -= np.where(slot, 0.0036 * k * np.exp(-(bolt / 1.4) ** 2), 0)
        M.glow(np.where(slot, np.exp(-bolt ** 2) * 3.4, 0), lin(190, 215, 255))
        M.glow(np.where(slot, np.exp(-(bolt / 3.0) ** 2) * 0.9, 0), lin(140, 60, 255))
        edge_light(s, 0.8)
        for sg in (1, -1):
            pts = [(0.006, ug + 0.020), (0.052, ug + 0.024), (0.108, ug - 0.052), (0.070, ug - 0.020),
                   (0.074, ug - 0.048), (0.046, ug - 0.012), (0.042, ug - 0.040), (0.020, ug - 0.016), (0.0, ug - 0.022)]
            M.relief([[(sg * a * k, b) for a, b in pts]], 0.0125 * k, 0.0080 * k, alloy, ridge=True)
            M.relief([horn((sg * 0.012 * k, ug + 0.016), (sg * 0.045 * k, ug + 0.026), (sg * 0.066 * k, ug + 0.052), 0.006 * k)],
                     0.010 * k, 0.006 * k, alloy, ridge=True)
        M.lathe([(ub - 0.030, 0.006 * k), (ub - 0.004, 0.022 * k), (ug + 0.014, 0.023 * k), (ug + 0.024, 0.014 * k)], alloy, flat=0.66)
        M.gem(ug - 0.002, 0.0135 * k, mat((130, 50, 255), rough=0.05, trans=1, emis=(120, 60, 255), glow=1.5), alloy, base=0.010 * k)
        grip = mat((44, 28, 92), rough=0.5)
        pommel = [(0.945, 0.010 * k), (0.955, 0.018 * k), (0.975, 0.016 * k), (1.0, 0.001)]

    elif style == "shuanghua":
        # Ice crystal: flat facets cut at different angles, side shards, crystal-cluster guard.
        ice = mat((48, 140, 216), rough=0.03, trans=1.0)
        silver = mat(SILVER, metal=1, rough=0.16)
        zigw = np.interp(tm[:, 0], [0, 0.10, 0.22, 0.34, 0.50, 0.62, 0.80, 1.0],
                         [0, 0.52, 0.74, 0.88, 0.84, 1.0, 0.92, 1.02]).astype(np.float32)[:, None]
        w = 0.0295 * k * zigw
        s = np.abs(x) / np.maximum(w, 1e-6)
        # Two zigzag creases split the blade into flat facets, each with its own tilt.
        cuts = [0, 0.13, 0.24, 0.37, 0.48, 0.63, 0.76, 0.89, 1.05]
        line = lambda v: np.interp(tm[:, 0], cuts, v).astype(np.float32)[:, None]
        r1 = line([0, -0.30, 0.10, -0.34, 0.06, -0.38, 0.02, -0.30, -0.1])
        r2 = line([0, 0.16, 0.46, 0.14, 0.50, 0.10, 0.48, 0.20, 0.3])
        h1 = line([0.4, 1.0, 0.62, 1.0, 0.70, 0.95, 0.60, 1.0, 0.8])
        h2 = line([0.4, 0.66, 1.0, 0.60, 0.95, 0.66, 1.0, 0.70, 0.8])
        sx = x / np.maximum(w, 1e-6)
        h = np.where(sx < r1, h1 * (1 + sx) / (1 + r1),
                     np.where(sx > r2, h2 * (1 - sx) / (1 - r2), h1 + (h2 - h1) * (sx - r1) / np.maximum(r2 - r1, 0.05)))
        crease = np.exp(-((sx - r1) / 0.035) ** 2) + np.exp(-((sx - r2) / 0.035) ** 2)
        h = np.where((s < 1) & on, 0.0175 * k * np.clip(h, 0.05, 1), 0)
        M.add(h.astype(np.float32) * (0.3 + 0.7 * np.clip(zigw, 0, 1)), ice)
        M.tint(np.where((s < 1) & on, 0.55 * sstep(0.35, 1.05, tm), 0), lin(16, 84, 176))
        M.glow(np.where((s < 1) & on, crease * 0.55, 0), lin(170, 230, 255))
        edge_light(s, 0.6)
        for sg in (1, -1):
            for x0, u0, x1, u1, wd in (
                (0.012, ug + 0.006, 0.104, ug - 0.018, 0.0085), (0.010, ug - 0.002, 0.074, ug - 0.062, 0.0085),
                (0.010, ug + 0.012, 0.066, ug + 0.036, 0.0065), (0.012, ug - 0.010, 0.040, ug - 0.092, 0.0072),
                (0.018, 0.560 * ub, 0.041, 0.470 * ub, 0.0050), (0.016, 0.400 * ub, 0.034, 0.330 * ub, 0.0042)):
                dx, du = x1 - x0, u1 - u0
                L = math.hypot(dx, du)
                nx_, nu_ = -du / L * wd, dx / L * wd
                mid = 0.68
                pts = [(x0 - nx_ * .7, u0 - nu_ * .7), (x0 + dx * mid - nx_, u0 + du * mid - nu_), (x1, u1),
                       (x0 + dx * mid + nx_, u0 + du * mid + nu_), (x0 + nx_ * .7, u0 + nu_ * .7)]
                M.relief([[(sg * a * k, b) for a, b in pts]], 0.0115 * k * wd / 0.0085, wd * k, ice, ridge=True)
        M.lathe([(ub - 0.012, 0.018 * k), (ub - 0.004, 0.023 * k), (ug + 0.012, 0.024 * k), (ug + 0.022, 0.014 * k)], silver, flat=0.62)
        M.gem(ug - 0.002, 0.0130 * k, mat((90, 205, 255), rough=0.03, trans=1, emis=(150, 235, 255), glow=1.1), silver, base=0.010 * k)
        grip = mat((38, 84, 132), rough=0.45, trans=0.2)
        pommel = [(0.945, 0.010 * k), (0.962, 0.020 * k), (1.0, 0.001)]

    else:
        # Imperial sword: broad gold blade with twin fullers, sun, moon and stars, cloud-scroll guard.
        gold = mat((255, 190, 74), metal=1, rough=0.17)
        pale = mat((255, 226, 160), metal=1, rough=0.13)
        w = jian_width(0.0370, 0.27, waist=0.06)
        s = blade(w, 0.0150 * k, lambda s: np.where(s < 0.70, 1 - 0.36 * s, 0.748 * (1 - s) / 0.30), pale)
        M.tint(np.where((s < 0.70) & on, 0.9, 0), lin(236, 150, 40))
        full = sstep(0.13, 0.22, tm) * sstep(0.95, 0.91, tm) * (s < 1)
        M.h -= full * 0.0045 * k * np.exp(-((s - 0.44) / 0.13) ** 2)
        M.glow(full * np.exp(-((s - 0.44) / 0.06) ** 2) * 0.45, lin(255, 150, 30))
        edge_light(s, 0.45)
        inscribe("日月星辰", 0.300, 0.060, 0.032, lin(255, 70, 20), 2.2)
        for sg in (1, -1):
            f = lambda a, b: (sg * a * k, b)
            M.relief([horn(f(0.004, ug + 0.004), f(0.092, ug + 0.036), f(0.112, ug - 0.050), 0.0150 * k, belly=0.12)],
                     0.0150 * k, 0.0100 * k, gold, groove=0.40)
            M.relief([horn(f(0.030, ug + 0.006), f(0.066, ug - 0.004), f(0.062, ug - 0.050), 0.0080 * k)],
                     0.0135 * k, 0.0070 * k, gold)
            ang = np.arctan2(u - (ug + 0.017), sg * x - 0.072 * k)
            rad = np.hypot(x - sg * 0.072 * k, u - (ug + 0.017)) / k
            M.add(np.where(rad < 0.0135, 0.0150 * k + 0.0022 * k * np.sin(rad * 1500 - ang * 1.0), 0), gold)
        M.relief([[(-0.030 * k, ug - 0.030), (0, ug - 0.052), (0.030 * k, ug - 0.030), (0.034 * k, ug + 0.018), (0, ug + 0.034), (-0.034 * k, ug + 0.018)]],
                 0.0170 * k, 0.0080 * k, gold, groove=0.35)
        M.gem(ug - 0.004, 0.0150 * k, mat((220, 24, 20), rough=0.05, trans=1, emis=(255, 70, 30), glow=1.0), pale, base=0.013 * k)
        grip = mat((122, 26, 20), rough=0.5)
        pommel = [(0.943, 0.012 * k), (0.950, 0.021 * k), (0.985, 0.023 * k), (0.996, 0.016 * k), (1.0, 0.006)]

    trim = {"zidian": mat((176, 178, 224), metal=1, rough=0.2), "shuanghua": mat(SILVER, metal=1, rough=0.16)}.get(
        style, mat(GOLD, metal=1, rough=0.2))
    M.lathe([(ug + 0.012, 0.0125 * k), (0.86, 0.0135 * k), (0.950, 0.0115 * k)], grip, flat=0.85, wrap=(44, 0.0016 * k))
    for ru in (ug + 0.028, 0.862, 0.944):
        d = np.clip(1 - ((u - ru) / 0.0052) ** 2, 0, None)
        M.lathe([(ru - 0.006, 0.0135 * k), (ru, 0.0165 * k), (ru + 0.006, 0.0135 * k)], trim, flat=0.88)
    M.lathe(pommel, trim, flat=0.85)
    if array:
        light_edges(M, ub)
    M.finish()
    return M


# ---------------------------------------------------------------- rendering

def render(M, style, height, half_width, roll_deg=0.0, light=(-0.45, -0.62), ss=2, wave=None, sides=None):
    """Return premultiplied linear colour, coverage and emission as float arrays.

    Output spans u in [U0, U1] over `height` pixels and x in [-half_width, half_width].
    light: screen direction towards the key light (x right, u down).
    sides: colours that multiply the emission on the left and on the right of the axis, or None.
    wave: u position of a travelling light pulse on the blade, or None.
    """
    look = LOOK[style]
    ny = height * ss
    ppu = ny / (U1 - U0)
    nx = int(round(2 * half_width * ppu / ss)) * ss
    X = ((np.arange(nx) + 0.5 - nx / 2) / ppu).astype(np.float32)[None, :]
    uu = (U0 + (np.arange(ny) + 0.5) / ppu).astype(np.float32)
    # Rows of the model grid are independent of the roll, so sample them once.
    rf = np.clip((uu - U0) * PPU, 0, M.nu - 1.001)
    r0 = rf.astype(int)
    fr = (rf - r0).astype(np.float32)[:, None]
    H = M.h[r0] * (1 - fr) + M.h[r0 + 1] * fr
    row = np.arange(ny)[:, None]
    cx0 = M.nx // 2

    def sample(a, x):
        g = np.clip(x * PPU + cx0, 0, M.nx - 1.001)
        i = g.astype(np.int32)
        f = (g - i).astype(np.float32)
        return a[row, i] * (1 - f) + a[row, i + 1] * f

    c, s = math.cos(math.radians(roll_deg)), math.sin(math.radians(roll_deg))
    zmax = float(math.hypot(M.hw * abs(s), M.h.max() * abs(c)) + 0.004)
    # Steps finer than the thinnest guard leaf, or rays would jump over it.
    zs = np.linspace(zmax, -zmax, int(2 * zmax / 0.0006), dtype=np.float32)
    hit = np.zeros((ny, nx), bool)
    lo = np.full((ny, nx), zmax, np.float32)
    hi = np.full((ny, nx), -zmax, np.float32)

    def inside(z):
        xs = X * c + z * s
        zz = -X * s + z * c
        h = sample(H, xs)
        return (np.abs(zz) < h) & (np.abs(xs) < M.hw)

    if abs(s) < 1e-3:
        h = sample(H, X * c + np.zeros((ny, 1), np.float32))
        hit = h > 1e-5
        zhit = h
    else:
        prev = zmax
        for z in zs:
            new = inside(np.full((ny, nx), z, np.float32)) & ~hit
            hi[new] = z
            lo[new] = prev
            hit |= new
            prev = z
        for _ in range(7):
            m = (lo + hi) / 2
            ins = inside(m)
            hi = np.where(ins, m, hi)
            lo = np.where(ins, lo, m)
        zhit = hi
    xs = X * c + zhit * s
    front = np.sign(-X * s + zhit * c)

    gu, gx = np.gradient(M.h, 1.0 / PPU)
    lim = 6.0
    gx, gu = np.clip(gx, -lim, lim), np.clip(gu, -lim, lim)
    cav = np.clip((blur(M.h, 0.010 * PPU) - M.h) / 0.010, 0, 1)
    ri = np.clip(np.round(rf).astype(int), 0, M.nu - 1)
    Gx, Gu, C = sample(gx[ri], xs), sample(gu[ri], xs), sample(cav[ri], xs)
    ci = np.clip(np.round(xs * PPU + cx0).astype(int), 0, M.nx - 1)
    alb, emis = M.alb[ri[:, None], ci], M.emis[ri[:, None], ci]
    metal, rough, trans = M.metal[ri[:, None], ci], M.rough[ri[:, None], ci], M.trans[ri[:, None], ci]
    thick = sample(H, xs)

    # Normal in model space, then rolled into view space. y is the screen direction along u.
    n = np.sqrt(Gx * Gx + Gu * Gu + 1)
    mx, my, mz = -Gx / n, -Gu / n, front / n
    N = np.stack([mx * c - mz * s, my, mx * s + mz * c], -1)

    # The view vector fans out a little. Flat facets would otherwise be one flat colour.
    V = np.stack([-X * 2.2 + 0 * zhit, -(uu[:, None] - 0.45) * 0.55 + 0 * zhit, np.ones_like(zhit)], -1)
    V /= np.linalg.norm(V, axis=-1, keepdims=True)
    nv = np.clip((N * V).sum(-1), 0, 1)
    R = 2 * nv[..., None] * N - V

    L = np.array([light[0], light[1], 0.0], np.float32)
    L /= np.linalg.norm(L)
    side = np.array([-L[1], L[0], 0], np.float32)
    key = L * 0.72 + np.array([0, 0, 0.69], np.float32)
    rimc = lin(*look["rim"])

    def env(D, r):
        a, b, z = D @ L, D @ side, D[..., 2]
        w = 0.05 + 0.35 * r
        sky = 0.10 + 0.55 * sstep(-0.35, 0.9, a)[..., None] * np.array([0.92, 0.97, 1.05], np.float32)
        box = np.exp(-(((D @ key) - 1.0) / (0.10 + 0.5 * r)) ** 2)[..., None] * 4.2
        strip = np.exp(-((b - 0.42) / w) ** 2)[..., None] * sstep(-0.4, 0.3, z)[..., None] * 1.5
        strip2 = np.exp(-((b + 0.62) / (w * 1.4)) ** 2)[..., None] * 0.8
        back = sstep(0.35, -0.5, z)[..., None] * rimc * 1.6
        return sky + box + strip + strip2 + back

    E = env(R, rough)
    fres = (1 - nv)[..., None] ** 5
    ao = (1 - 0.75 * C)[..., None]
    diff = np.clip((N @ key) * 0.62 + 0.38, 0, None)[..., None]
    amb = 0.30 + 0.25 * np.clip(N @ L, -1, 1)[..., None]
    F0 = alb * metal[..., None] + 0.05 * (1 - metal[..., None])
    spec = E * (F0 + (1 - F0) * fres)
    body = alb * (diff * 1.05 + amb) * (1 - metal[..., None])
    # Thin translucent parts let light through.
    thin = np.exp(-thick / (0.006 * max(1.0, M.h.max() / 0.02)))[..., None]
    # Clear stone and ice: a second, steeper reflection stands in for light bouncing inside.
    D2 = N * np.array([-3.2, -3.2, 1.0], np.float32) + V * 0.25
    D2 /= np.linalg.norm(D2, axis=-1, keepdims=True)
    inner = np.sqrt(np.clip(alb, 0, 1)) * env(D2, 0.22 + 0 * rough) * trans[..., None] ** 2 * 0.34
    sss = inner + np.sqrt(np.clip(alb, 0, 1)) * trans[..., None] * (0.05 + 0.42 * thin)
    col = (body + sss) * ao + spec * (0.35 + 0.65 * ao)
    if sides is not None:
        m = sstep(-0.004, 0.004, X)[..., None]
        emis = emis * (sides[0] * (1 - m) + sides[1] * m)
    if wave is not None:
        pulse = np.exp(-((uu[:, None] - wave) / 0.055) ** 2) * (uu[:, None] < 0.735)
        emis = emis * (1 + 1.6 * pulse[..., None]) + pulse[..., None] * lin(*look["edge"]) * 0.30
    col = col + emis
    a = hit[..., None].astype(np.float32)
    col = col * a

    def down(v):
        return v.reshape(height, ss, nx // ss, ss, -1).mean((1, 3))

    return down(col), down(a)[..., 0], down(emis * a)


def tonemap(c):
    c = np.clip(c, 0, None)
    c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)
    return np.clip(c, 0, 1) ** (1 / 2.2)


def to_image(col, a, emis, style, aura=0.5, aura_r=0.02, bloom=0.5, outline=0.0, outline_r=0.004, aura_color=None):
    """Compose body, bloom, aura and an optional dark outline into a straight-alpha image."""
    h = a.shape[0]
    look = LOOK[style]
    rgb = tonemap(col / np.maximum(a, 1e-4)[..., None])
    out_a = np.zeros_like(a)
    out = np.zeros_like(rgb)

    def over(c, al):
        nonlocal out, out_a
        al = np.clip(al, 0, 1)
        out = c * al[..., None] + out * (1 - al)[..., None]
        out_a = al + out_a * (1 - al)

    aura_c = np.array(aura_color or look["aura"], np.float32) / 255
    if aura > 0:
        over(aura_c, np.clip(blur(a, aura_r * h) * 1.4, 0, 1) * aura * 0.55 + np.clip(blur(a, aura_r * h * 0.4), 0, 1) * aura * 0.45)
    if outline > 0:
        o = np.clip(blur(a, outline_r * h) * 2.6, 0, 1) * outline
        over(aura_c * 0.13, o)
    over(rgb, a)
    if bloom > 0:
        g = np.stack([blur(emis[..., i], 0.007 * h) for i in range(3)], -1)
        lum = g.max(-1)
        gc = tonemap(g / np.maximum(lum, 1e-4)[..., None] * 1.2)
        al = np.clip(lum * bloom, 0, 0.75)
        # Bloom adds light on the body and becomes a soft halo outside it.
        out = out + gc * al[..., None] * (1 - out * 0.8)
        out_a = np.clip(out_a + al * (1 - out_a), 0, 1)
    straight = np.clip(out / np.maximum(out_a, 1e-4)[..., None], 0, 1)
    return Image.fromarray((np.dstack([straight, out_a]) * 255 + 0.5).astype(np.uint8), "RGBA")
