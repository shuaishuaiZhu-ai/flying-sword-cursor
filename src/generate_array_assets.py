"""Bake the images used by the sword arrays.

cursors/<key>/array_swords.png  one row of ROLL_FRAMES views, the sword rolled about its axis over 180 degrees.
                                Smaller copies follow below, one row per entry of LEVELS.
effects/*.png                   grayscale masks, coloured at run time with the theme colours
effects/dageng_{rim,ring}.png   shaded solids: gray is the light on the surface, alpha is the shape
effects/petals.png              one row of PETAL_FRAMES tumbling petals

FlyingSwordTrail.cs hardcodes ROLL_FRAMES, LEVELS, HALF_WIDTH, PETAL_FRAMES, BOLT_ROWS and DISC_FILL. Change both sides together.
"""
import math
import os
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

import sword_model

BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CURSORS_ROOT = os.path.join(BASE_DIR, "cursors")
EFFECTS_DIR = os.path.join(BASE_DIR, "effects")
PREVIEW_DIR = os.path.join(BASE_DIR, "preview")

ROLL_FRAMES = 16
FRAME_H = 720
LEVELS = (720, 540, 400, 300, 220, 160)  # frame heights. WPF has no mipmaps, so small swords would flicker.
HALF_WIDTH = 0.105
SLIM = 0.80
PETAL_FRAMES = 8
BOLT_ROWS = 8
DISC_FILL = 0.94      # the rest is margin for the glow of the outermost ring
LANCZOS = Image.Resampling.LANCZOS


# ---------------------------------------------------------------- swords

def render_roll(job):
    style, i = job
    model = sword_model.build(style, SLIM, HALF_WIDTH, array=True)
    # White light on one edge, gold on the other. The program mirrors the views to keep the light in one place.
    sides = (sword_model.lin(225, 255, 240) * 1.5, sword_model.lin(255, 190, 80) * 1.5)
    col, cov, emis = sword_model.render(model, style, FRAME_H, HALF_WIDTH, i * 180.0 / ROLL_FRAMES, sides=sides)
    return sword_model.to_image(col * 0.8, cov, emis, style, aura=0.0, bloom=0.45)


# ---------------------------------------------------------------- discs

class Disc:
    """Draws in polar units: radius 1 is DISC_FILL of the half image, angle 0 is up, clockwise."""

    def __init__(self, px=1024):
        self.px = px
        self.n = px * 2
        self.unit = self.n / 2 * DISC_FILL
        self.im = Image.new("L", (self.n, self.n), 0)
        self.d = ImageDraw.Draw(self.im)

    def pt(self, r, deg):
        a = math.radians(deg - 90)
        c = self.n / 2
        return (c + math.cos(a) * r * self.unit, c + math.sin(a) * r * self.unit)

    def w(self, v):
        return max(1, int(round(v * self.unit)))

    def ring(self, r, width, v=255):
        c, q = self.n / 2, (r + width / 2) * self.unit
        self.d.ellipse((c - q, c - q, c + q, c + q), outline=v, width=self.w(width))

    def dot(self, r, deg, rad, v=255):
        x, y = self.pt(r, deg)
        q = rad * self.unit
        self.d.ellipse((x - q, y - q, x + q, y + q), fill=v)

    def line(self, r0, a0, r1, a1, width, v=255):
        self.d.line([self.pt(r0, a0), self.pt(r1, a1)], fill=v, width=self.w(width))

    def ticks(self, r0, r1, count, width, v=255, off=0.0):
        for i in range(count):
            self.line(r0, off + i * 360.0 / count, r1, off + i * 360.0 / count, width, v)

    def needles(self, r0, r1, count, half_deg, v=255, off=0.0):
        for i in range(count):
            a = off + i * 360.0 / count
            mid = r0 + (r1 - r0) * 0.22
            self.d.polygon([self.pt(r0, a), self.pt(mid, a - half_deg), self.pt(r1, a), self.pt(mid, a + half_deg)], fill=v)

    def diamond(self, r, deg, rad, tang, v=255):
        da = math.degrees(tang / r)
        self.d.polygon([self.pt(r - rad, deg), self.pt(r, deg - da), self.pt(r + rad, deg), self.pt(r, deg + da)], fill=v)

    def star(self, r, points, skip, width, v=255, off=0.0):
        p = [self.pt(r, off + i * 360.0 / points) for i in range(points)]
        for i in range(points):
            self.d.line([p[i], p[(i + skip) % points]], fill=v, width=self.w(width))

    def petals(self, r0, r1, count, spread, width, v=255, off=0.0):
        for i in range(count):
            a = off + i * 360.0 / count
            for sg in (1, -1):
                pts = []
                for j in range(25):
                    t = j / 24.0
                    pts.append(self.pt(r0 + (r1 - r0) * t, a + sg * spread * math.sin(math.pi * t ** 0.75) * (1 - 0.25 * t)))
                self.d.line(pts, fill=v, width=self.w(width), joint="curve")

    def text(self, chars, r, size, v=255, off=0.0):
        font = sword_model.cjk_font(self.w(size))
        if font is None:
            return
        q = self.w(size) * 2
        for i, ch in enumerate(chars):
            a = off + i * 360.0 / len(chars)
            g = Image.new("L", (q, q), 0)
            ImageDraw.Draw(g).text((q // 2, q // 2), ch, font=font, fill=v, anchor="mm")
            g = g.rotate(-a, Image.Resampling.BICUBIC)
            x, y = self.pt(r, a)
            box = (int(x - q / 2), int(y - q / 2))
            self.im.paste(ImageChops.lighter(self.im.crop(box + (box[0] + q, box[1] + q)), g), box)

    def trigram(self, bits, r, deg, width, gap, thick, v=255):
        """bits: 3 lines from the inside out, 1 = solid, 0 = broken."""
        for i in range(3):
            rr = r + (i - 1) * gap
            half = math.degrees(width / 2 / rr)
            spans = ((-half, half),) if (bits >> i) & 1 else ((-half, -half * 0.18), (half * 0.18, half))
            for s0, s1 in spans:
                self.line(rr, deg + s0, rr, deg + s1, thick, v)

    def taiji(self, r):
        c, R = self.n / 2, r * self.unit
        yang = Image.new("L", self.im.size, 0)
        d = ImageDraw.Draw(yang)
        box = lambda x, y, q: (x - q, y - q, x + q, y + q)
        d.pieslice(box(c, c, R), -90, 90, fill=215)
        d.ellipse(box(c, c - R / 2, R / 2), fill=215)
        d.ellipse(box(c, c + R / 2, R / 2), fill=36)
        d.pieslice(box(c, c, R), 90, 270, fill=36)
        d.ellipse(box(c, c - R / 2, R / 2), fill=215)
        d.ellipse(box(c, c - R / 2, R * 0.13), fill=20)
        d.ellipse(box(c, c + R / 2, R * 0.13), fill=255)
        m = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(m).ellipse(box(c, c, R), fill=255)
        self.im.paste(yang, (0, 0), m)
        self.ring(r, 0.010)

    def save(self, name):
        im = self.im.resize((self.px, self.px), LANCZOS)
        glow = ImageChops.add(im.filter(ImageFilter.GaussianBlur(self.px * 0.004)).point(lambda p: int(min(255, p * 0.9))),
                              im.filter(ImageFilter.GaussianBlur(self.px * 0.016)).point(lambda p: int(min(255, p * 1.1))))
        ImageChops.add(im, glow).save(os.path.join(EFFECTS_DIR, name), optimize=True)


def make_discs():
    d = Disc(768)
    d.ring(0.965, 0.014)
    d.ring(0.930, 0.004, 180)
    d.text("子丑寅卯辰巳午未申酉戌亥", 0.835, 0.140)
    d.ticks(0.775, 0.895, 12, 0.006, 200, off=15)
    d.ring(0.735, 0.010)
    d.needles(0.300, 0.715, 72, 0.95, 235)
    d.ring(0.275, 0.012)
    d.star(0.255, 8, 3, 0.006, 220)
    d.save("dageng_inner.png")

    d = Disc()
    d.ring(0.972, 0.011)
    d.ring(0.948, 0.003, 180)
    d.ticks(0.925, 0.946, 144, 0.002, 150)
    d.text("角亢氐房心尾箕斗牛女虛危室壁奎婁胃昴畢觜參井鬼柳星張翼軫", 0.880, 0.066, 225)
    d.ring(0.832, 0.005)
    # Early-heaven order, clockwise from the top.
    for i, bits in enumerate((7, 6, 2, 4, 0, 1, 5, 3)):
        a = i * 45
        d.trigram(bits, 0.752, a, 0.150, 0.036, 0.018)
        d.line(0.700, a + 22.5, 0.815, a + 22.5, 0.004, 200)
        d.diamond(0.757, a + 22.5, 0.034, 0.018)
    d.text("乾巽坎艮坤震離兌", 0.640, 0.070)
    d.ring(0.690, 0.003, 150)
    d.ring(0.585, 0.007)
    d.save("bagua_outer.png")

    d = Disc(768)
    d.ring(0.965, 0.012)
    d.star(0.950, 8, 2, 0.009, 235)
    d.star(0.950, 8, 3, 0.004, 150)
    d.ring(0.670, 0.004, 170)
    for i in range(8):
        d.dot(0.950, i * 45, 0.026)
        d.dot(0.670, i * 45 + 22.5, 0.014, 220)
    d.ring(0.460, 0.012)
    d.save("bagua_inner.png")

    d = Disc(384)
    d.ring(0.965, 0.020)
    d.needles(0.780, 0.930, 48, 1.5, 200)
    d.ring(0.760, 0.020)
    d.taiji(0.700)
    d.save("taiji.png")

    d = Disc()
    d.ring(0.972, 0.011)
    d.ring(0.948, 0.003, 180)
    d.text("甲子乙丑丙寅丁卯戊辰己巳庚午辛未壬申癸酉甲戌乙亥", 0.890, 0.068, 225)
    d.ring(0.835, 0.005)
    d.petals(0.560, 0.825, 20, 10.5, 0.005, 200)
    d.petals(0.560, 0.730, 20, 6.5, 0.003, 120, off=9)
    d.ring(0.548, 0.006)
    d.save("five_outer.png")

    d = Disc(768)
    d.ring(0.965, 0.010, 220)
    d.star(0.800, 5, 2, 0.013)
    d.star(0.800, 5, 1, 0.005, 170)
    for i, ch in enumerate("木火雷冰金"):
        x, y = d.pt(0.800, i * 72)
        q = 0.150 * d.unit
        d.d.ellipse((x - q, y - q, x + q, y + q), fill=0)
        for rad, wd, v in ((0.150, 0.012, 255), (0.122, 0.004, 170)):
            q = rad * d.unit
            d.d.ellipse((x - q, y - q, x + q, y + q), outline=v, width=d.w(wd))
    d.text("木火雷冰金", 0.800, 0.150)
    d.ring(0.300, 0.010)
    d.star(0.285, 5, 2, 0.006, 200, off=36)
    d.save("five_inner.png")


def save_gray(name, v):
    Image.fromarray((np.clip(v, 0, 1) * 255 + 0.5).astype(np.uint8), "L").save(os.path.join(EFFECTS_DIR, name), optimize=True)


def grid(n, m=None):
    y, x = np.meshgrid((np.arange(m or n) + 0.5) / (m or n) * 2 - 1, (np.arange(n) + 0.5) / n * 2 - 1, indexing="ij")
    return x, y


def fbm(x, y, rng, octaves=6, freq=2.5):
    """Smooth noise, roughly 0..1, sampled at any coordinates."""
    out, amp, total = 0.0, 1.0, 0.0
    for _ in range(octaves):
        lat = rng.random((64, 64))
        fx, fy = (x * freq + 100) % 64, (y * freq + 100) % 64
        ix, iy = fx.astype(int), fy.astype(int)
        tx, ty = fx - ix, fy - iy
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        jx, jy = (ix + 1) % 64, (iy + 1) % 64
        out = out + amp * ((lat[iy, ix] * (1 - tx) + lat[iy, jx] * tx) * (1 - ty) + (lat[jy, ix] * (1 - tx) + lat[jy, jx] * tx) * ty)
        total += amp
        amp *= 0.55
        freq *= 2.03
    return out / total


def make_light():
    """Glow shapes: spark, core flare, light rays, swirling mist, sword streak, shock ring."""
    x, y = grid(96)
    r = np.hypot(x, y)
    g = np.exp(-(r / 0.10) ** 2) + 0.30 * np.exp(-(r / 0.30) ** 2)
    g += 0.85 * (np.exp(-(np.abs(y) / 0.022) - np.abs(x) / 0.26) + np.exp(-(np.abs(x) / 0.022) - np.abs(y) / 0.26))
    save_gray("spark.png", g * np.clip((1 - r) * 4, 0, 1))

    x, y = grid(512)
    r = np.hypot(x, y)
    g = 1.3 * np.exp(-(r / 0.13) ** 2) + 0.55 * np.exp(-(r / 0.30) ** 2) + 0.20 * np.exp(-(r / 0.55) ** 2)
    g += 0.7 * np.exp(-(np.abs(y) / 0.012) - np.abs(x) / 0.30)
    save_gray("core.png", g * np.clip((1 - r) * 3, 0, 1))

    # Rays: sharp random spokes that fade outwards.
    x, y = grid(1024)
    r, a = np.hypot(x, y), np.arctan2(y, x)
    rng = np.random.RandomState(3)
    spokes = np.zeros_like(r)
    for i in range(46):
        c, w, reach = rng.uniform(-math.pi, math.pi), rng.uniform(0.006, 0.045), rng.uniform(0.45, 1.0)
        d = np.abs((a - c + math.pi) % (2 * math.pi) - math.pi)
        spokes += rng.uniform(0.35, 1.0) * np.exp(-(d / w) ** 2) * np.clip(1 - r / reach, 0, 1) ** 1.3
    save_gray("rays.png", 1.35 * spokes * np.clip(r / 0.08, 0, 1))

    # Mist: noise dragged around the centre into spiral arms.
    rng = np.random.default_rng(11)
    tw = 2.6 * np.log(r + 0.12)
    sx, sy = r * np.cos(a + tw), r * np.sin(a + tw)
    wx, wy = fbm(sx, sy, rng, 4, 2.2), fbm(sx + 7, sy - 3, rng, 4, 2.2)
    m = fbm(sx + 0.9 * wx, sy + 0.9 * wy, rng, 7, 2.6)
    arms = 0.55 + 0.45 * np.cos(3 * (a + tw) + 5 * wx)
    m = 1.35 * np.clip((m - 0.32) / 0.34, 0, 1) ** 1.4 * (0.35 + 0.65 * arms)
    env = np.clip((r - 0.05) / 0.22, 0, 1) * np.clip((1 - r) / 0.55, 0, 1) ** 1.2
    save_gray("mist.png", m * env)

    # Streak: head at the right end.
    x, y = grid(256, 48)
    u = (x + 1) / 2
    w = 0.10 + 0.55 * u ** 1.5
    save_gray("streak.png", (0.9 * np.exp(-(y / (w * 0.22)) ** 2) + 0.42 * np.exp(-(y / (w * 0.75)) ** 2) * (1 - y * y))
              * u ** 1.7 * np.clip((1 - u) / 0.03, 0, 1))

    # Shock ring: soft front, short tail towards the centre, broken up by noise.
    x, y = grid(768)
    r, a = np.hypot(x, y), np.arctan2(y, x)
    n = fbm(3 * np.cos(a) + 0.4 * r, 3 * np.sin(a), np.random.default_rng(5), 5, 3.0)
    d = 0.94 - r
    g = np.where(d > 0, np.exp(-d / 0.055) * (0.15 + 1.5 * n), (0.15 + 1.5 * n) * np.exp(-(d / 0.016) ** 2))
    save_gray("shock.png", g)


def save_solid(name, lum, alpha):
    im = np.dstack([np.clip(lum, 0, 1), np.clip(alpha, 0, 1)])
    Image.fromarray((im * 255 + 0.5).astype(np.uint8), "LA").save(os.path.join(EFFECTS_DIR, name), optimize=True)


def torus(r, centre, half, a, light=-2.2):
    """Shading of a ring with a round cross-section, lit from the upper left."""
    q = np.clip((r - centre) / half, -1, 1)
    nz = np.sqrt(1 - q * q)
    side = q * np.cos(a - light)
    diff = np.clip(0.55 * side + 0.75 * nz, 0, 1)
    spec = np.exp(-((side - 0.55) / 0.16) ** 2) + 0.35 * np.exp(-((side + 0.75) / 0.12) ** 2)
    return diff, spec, np.clip((half - np.abs(r - centre)) * r.shape[0] * DISC_FILL / 2 + 0.5, 0, 1)


def make_wheel():
    """Parts of the 72-sword wheel, and the dusk clouds behind every array."""
    # Dusk clouds: long torn layers with a bright gap, fading out at the border.
    x, y = np.meshgrid(np.linspace(-1.78, 1.78, 1280, dtype=np.float32), np.linspace(-1, 1, 720, dtype=np.float32))
    rng = np.random.default_rng(23)
    sx, sy = x * 0.8 + 0.25 * y, y * 2.1 - 0.35 * x
    wx, wy = fbm(sx, sy, rng, 5, 1.3), fbm(sx + 9, sy + 4, rng, 5, 1.3)
    m = fbm(sx + 1.5 * wx, sy + 1.1 * wy, rng, 8, 1.5)
    m = np.clip((m - 0.34) / 0.36, 0, 1)
    gap = np.exp(-(((x - 0.75) / 0.95) ** 2 + ((y - 0.30 + 0.25 * x) / 0.42) ** 2))
    g = (0.24 + 0.60 * m ** 1.2) * (0.62 + 0.75 * gap) + 0.08 * gap
    g = 1.6 * g / (1 + g)     # soft shoulder, so the bright gap keeps its texture
    border = np.clip((1 - np.maximum(np.abs(x) / 1.78, np.abs(y))) / 0.30, 0, 1)
    save_gray("clouds.png", g * border * border * (3 - 2 * border))

    n = 1024
    x, y = grid(n)
    r, a = np.hypot(x, y) / DISC_FILL, np.arctan2(y, x)

    # Jade rim around the opening: a thick turned ring between two thin ones.
    lum, alpha = np.zeros_like(r), np.zeros_like(r)
    for centre, half, base in ((0.875, 0.070, 0.34), (0.965, 0.026, 0.42), (0.797, 0.016, 0.55)):
        diff, spec, cov = torus(r, centre, half, a)
        lum = np.where(cov > 0, base * diff + 0.62 * spec, lum)
        alpha = np.maximum(alpha, cov)
    lum += 0.35 * np.exp(-((r - 0.842) / 0.0035) ** 2) + 0.30 * np.exp(-((r - 0.905) / 0.003) ** 2)
    save_solid("dageng_rim.png", lum, alpha)

    # Gold ring over the guards, with a dark groove on each side.
    diff, spec, cov = torus(r, 0.965, 0.0155, a)
    groove = np.clip((0.027 - np.abs(r - 0.965)) * n * DISC_FILL / 2, 0, 1) * 0.8
    save_solid("dageng_ring.png", cov * (0.42 + 0.22 * diff + 0.45 * spec) + (1 - cov) * 0.02, np.maximum(cov, groove))

    # Seven vajra spikes of golden fire joined by a burning rune ring.
    rng = np.random.RandomState(12)
    big = 1536
    im = Image.new("L", (big, big), 0)
    d = ImageDraw.Draw(im)
    unit = big / 2 * DISC_FILL

    def flame(r0, a0, r1, a1, w, v, rough=0.16, depth=5):
        pts = [(r0, a0), (r1, a1)]
        for _ in range(depth):
            q = [pts[0]]
            for (ra, ta), (rb, tb) in zip(pts, pts[1:]):
                L = math.hypot(rb - ra, (tb - ta) * (ra + rb) / 2)
                q += [((ra + rb) / 2 + rng.uniform(-1, 1) * rough * L, (ta + tb) / 2 + rng.uniform(-1, 1) * rough * L / max(0.1, (ra + rb) / 2)), (rb, tb)]
            pts = q
        xy = [(big / 2 + math.cos(t) * q * unit, big / 2 + math.sin(t) * q * unit) for q, t in pts]
        for i in range(len(xy) - 1):
            f = i / (len(xy) - 1)
            d.line([xy[i], xy[i + 1]], fill=int(v), width=max(1, int(round(w * (0.35 + 1.3 * math.sin(math.pi * min(1, f + 0.12)))))))

    for i in range(7):
        t = i * 2 * math.pi / 7 - math.pi / 2
        for _ in range(7):
            flame(rng.uniform(0.14, 0.24), t + rng.uniform(-0.05, 0.05), rng.uniform(0.80, 0.97), t + rng.uniform(-0.03, 0.03), rng.uniform(2, 7), rng.uniform(150, 255), 0.05)
        for sg in (-1, 1):
            for _ in range(3):      # the crossbar flares of each vajra
                flame(0.60, t, rng.uniform(0.50, 0.72), t + sg * rng.uniform(0.10, 0.20), rng.uniform(3, 7), 235, 0.12)
                flame(0.84, t, rng.uniform(0.76, 0.93), t + sg * rng.uniform(0.04, 0.09), rng.uniform(3, 6), 235, 0.12)
        q, c = 0.034 * unit, (big / 2 + math.cos(t) * 0.60 * unit, big / 2 + math.sin(t) * 0.60 * unit)
        d.ellipse((c[0] - q, c[1] - q, c[0] + q, c[1] + q), fill=255)
        for _ in range(9):          # rune ring between two spikes, in broken strokes
            t0 = t + rng.uniform(0.05, 0.75)
            r0 = 0.60 + rng.choice((-0.030, 0.0, 0.030))
            flame(r0, t0, r0 + rng.uniform(-0.03, 0.03), t0 + rng.uniform(0.06, 0.22), rng.uniform(3, 7), rng.uniform(140, 255), 0.22, 4)
    im = im.resize((768, 768), LANCZOS)
    blurred = lambda s: np.asarray(im.filter(ImageFilter.GaussianBlur(s)), np.float32) / 255
    save_gray("dageng_wheel.png", np.asarray(im, np.float32) / 255 + 0.8 * blurred(2.5) + 1.1 * blurred(8) + 0.9 * blurred(20))

    # Sheets of light sweeping round the wheel: many thin arcs that brighten and die along their length.
    rng = np.random.RandomState(5)
    g = np.zeros_like(r)
    for _ in range(120):
        c, w = rng.uniform(0.28, 0.97), rng.choice((0.0016, 0.003, 0.006, 0.014), p=(0.4, 0.3, 0.2, 0.1))
        t0, span = rng.uniform(-math.pi, math.pi), rng.uniform(0.3, 1.5)
        off = (a - t0 + math.pi) % (2 * math.pi) - math.pi
        g += rng.uniform(0.15, 0.7) * (0.0045 / (w + 0.003)) * np.exp(-((r - c) / w) ** 2) * np.exp(-(off / span) ** 2 * 2)
    save_gray("dageng_arcs.png", 2.6 * g)

    # Rune band that crosses the blades.
    d = Disc()
    for q, w, v in ((0.985, 0.006, 210), (0.972, 0.002, 150), (0.885, 0.005, 190), (0.898, 0.002, 130)):
        d.ring(q, w, v)
    d.text("大庚劍陣青竹蜂雲辟邪神雷萬劍歸宗" * 4, 0.935, 0.052, 200)
    d.save("dageng_outer.png")

    # Gold pin between two blades: an open loop at the left end, then a long taper.
    im = Image.new("L", (2048, 256), 0)
    d = ImageDraw.Draw(im)
    d.polygon([(250, 128 - 26), (250, 128 + 26), (2030, 130), (2030, 126)], fill=235)
    d.ellipse((60, 128 - 84, 330, 128 + 84), fill=255)
    d.ellipse((110, 128 - 46, 270, 128 + 46), fill=0)
    im = im.resize((512, 64), LANCZOS)
    glow = np.asarray(im.filter(ImageFilter.GaussianBlur(5)), np.float32) / 255
    save_gray("needle.png", np.asarray(im, np.float32) / 255 + 0.6 * glow)


def make_bolts():
    """Eight lightning bolts from left to right, one per row, with branches and glow."""
    n, h = 768, 128
    sheet = Image.new("L", (n, h * BOLT_ROWS))
    for row in range(BOLT_ROWS):
        rng = np.random.RandomState(40 + row)
        im = Image.new("L", (n * 2, h * 2), 0)
        d = ImageDraw.Draw(im)

        def path(p0, p1, rough, depth):
            pts = [p0, p1]
            for _ in range(depth):
                q = [pts[0]]
                for (ax, ay), (bx, by) in zip(pts, pts[1:]):
                    L = math.hypot(bx - ax, by - ay)
                    o = rng.uniform(-1, 1) * rough * L
                    q += [((ax + bx) / 2 - (by - ay) / L * o, (ay + by) / 2 + (bx - ax) / L * o), (bx, by)]
                pts = q
            return pts

        def stroke(pts, w0, w1, v):
            for i in range(len(pts) - 1):
                f = i / (len(pts) - 1)
                d.line([pts[i], pts[i + 1]], fill=v, width=max(1, int(round(w0 + (w1 - w0) * f))))

        main = path((14, h), (2 * n - 14, h), 0.17, 6)
        # Squash the bolt into its row. Clamping would leave flat stretches.
        reach = max(abs(y - h) for _, y in main)
        main = [(x, h + (y - h) * min(1.0, 0.60 * h / reach)) for x, y in main]
        for _ in range(7):
            i = rng.randint(4, len(main) - 12)
            bx, by = main[i]
            L = rng.uniform(70, 260)
            ang = rng.choice((-1, 1)) * rng.uniform(0.3, 0.8)
            stroke(path((bx, by), (bx + L * math.cos(ang), min(max(by + L * math.sin(ang), 20), 2 * h - 20)), 0.2, 4), 3, 1, 150)
        stroke(main, 7, 4, 255)
        im = im.resize((n, h), LANCZOS)
        g = np.asarray(im, np.float32) / 255
        glow = sum(k * np.asarray(im.filter(ImageFilter.GaussianBlur(s)), np.float32) / 255 for k, s in ((1.1, 2.2), (1.5, 6), (1.8, 14)))
        yy = np.abs((np.arange(h) + 0.5) / h * 2 - 1)[:, None]
        v = np.clip(g + glow * np.clip((1 - yy) * 4, 0, 1), 0, 1)
        sheet.paste(Image.fromarray((v * 255).astype(np.uint8), "L"), (0, row * h))
    sheet.save(os.path.join(EFFECTS_DIR, "bolts.png"), optimize=True)


def make_petals():
    """A cupped petal tumbling about its long axis. Rays are intersected with z = bend(x, y)."""
    n = 96
    sheet = Image.new("RGBA", (n * PETAL_FRAMES, n))
    s = 3
    v = ((np.arange(n * s) + 0.5) / (n * s) * 2 - 1) * 1.15
    X, Y = np.meshgrid(v, v)
    for f in range(PETAL_FRAMES):
        th = math.pi * (f + 0.5) / PETAL_FRAMES
        c, q = math.cos(th), math.sin(th)
        rgb = np.zeros(X.shape + (3,))
        alpha = np.zeros(X.shape)
        depth = np.full(X.shape, -9.0)
        for z in np.linspace(-1.1, 1.1, 260):
            lx = X * c + z * q
            lz = -X * q + z * c
            t = np.clip((Y + 1) / 2, 0, 1)
            half = 0.74 * np.sin(math.pi * t ** 0.62) ** 0.55 * (1 - t) ** 0.22
            notch = 0.10 * np.exp(-(lx / 0.10) ** 2)
            bend = 0.55 * lx * lx + 0.28 * (Y * 0.9) ** 2 - 0.2
            hit = (np.abs(lx) < half) & (Y > -0.95 + notch) & (Y < 1.0) & (np.abs(lz - bend) < 0.012 / max(abs(c), 0.25)) & (z > depth)
            nx, nz = -1.1 * lx, 1.0
            ny = -0.45 * Y
            vx, vz = nx * c - nz * q, nx * q + nz * c
            L = np.sqrt(nx * nx + ny * ny + nz * nz)
            lam = np.abs((-0.45 * vx - 0.65 * ny + 0.62 * vz) / L)
            vein = 0.93 + 0.07 * np.cos(lx / np.maximum(half, 0.05) * 16)
            base = np.stack([0.62 + 0.36 * (1 - t), 0.26 + 0.42 * (1 - t) ** 1.5, 0.90 + 0.10 * (1 - t)], -1)
            col = base * (0.42 + 0.75 * lam * vein)[..., None] + 0.35 * np.clip(lam - 0.8, 0, 1)[..., None]
            rgb[hit], alpha[hit], depth[hit] = np.clip(col, 0, 1)[hit], 1, z
        im = np.dstack([rgb * alpha[..., None], alpha]).reshape(n, s, n, s, 4).mean((1, 3))
        a = im[..., 3:]
        im[..., :3] /= np.maximum(a, 1e-4)
        sheet.paste(Image.fromarray((im * 255 + 0.5).astype(np.uint8), "RGBA"), (f * n, 0))
    sheet.save(os.path.join(EFFECTS_DIR, "petals.png"), optimize=True)


def main():
    os.makedirs(EFFECTS_DIR, exist_ok=True)
    print("Baking array discs, spark and petals...")
    make_discs()
    make_light()
    make_wheel()
    make_bolts()
    make_petals()

    print(f"Rendering {len(sword_model.STYLES)} x {ROLL_FRAMES} sword views...")
    jobs = [(s, i) for s in sword_model.STYLES for i in range(ROLL_FRAMES)]
    with ProcessPoolExecutor(max_workers=min(16, os.cpu_count() or 4)) as ex:
        views = list(ex.map(render_roll, jobs))

    w = views[0].width
    preview = Image.new("RGBA", (5 * (w * 3 + 24) + 24, FRAME_H + 40), (12, 16, 24, 255))
    for si, style in enumerate(sword_model.STYLES):
        row = views[si * ROLL_FRAMES:(si + 1) * ROLL_FRAMES]
        sheet = Image.new("RGBA", (w * ROLL_FRAMES, sum(LEVELS)))
        y = 0
        for h in LEVELS:
            lw = w * h // FRAME_H
            for i, im in enumerate(row):
                small = im if h == FRAME_H else im.convert("RGBa").resize((lw, h), LANCZOS).convert("RGBA")
                sheet.paste(small, (i * lw, y))
            y += h
        sheet.save(os.path.join(CURSORS_ROOT, style, "array_swords.png"), optimize=True)
        for j, i in enumerate((0, 4, 7)):
            preview.alpha_composite(row[i], (24 + si * (w * 3 + 24) + j * w, 20))
    preview.save(os.path.join(PREVIEW_DIR, "array_swords_preview.png"), optimize=True)
    print("Array assets ready.")


if __name__ == "__main__":
    main()
