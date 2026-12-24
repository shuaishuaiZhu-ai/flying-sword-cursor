"""Bake the images used by the sword arrays.

cursors/<key>/array_swords.png  one row of ROLL_FRAMES views, the sword rolled about its axis over 180 degrees.
                                Smaller copies follow below, one row per entry of LEVELS.
effects/*.png                   grayscale masks, coloured at run time with the theme colours
effects/dageng_{rim,ring}.png   shaded solids: gray is the light on the surface, alpha is the shape
effects/giant_<key>.png         views of the giant sword of the long formation, rolled from its face to its edge
effects/giant_<key>_halo.png    light around it
effects/{valley,cliffs}.png     two landscape layers for the long formation
effects/armillary.png           wide and narrow face of the gold rings around the crystal
effects/crystal.png             FACETS cuts of the crystal plates
effects/petals.png              one row of PETAL_FRAMES tumbling petals

The swords, rings, crystal and mountains are 3D models in array_models.py. Baking them needs Blender, see render_models.

FlyingSwordTrail.cs hardcodes ROLL_FRAMES, LEVELS, HALF_WIDTH, GIANT_FRAMES, PETAL_FRAMES, BOLT_ROWS, FACETS, BAND_ROWS and DISC_FILL.
array_models.py repeats the sizes of the views. Change all sides together.
"""
import math
import os
import shutil
import subprocess
import tempfile
from concurrent.futures import ProcessPoolExecutor, ThreadPoolExecutor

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
PETAL_FRAMES = 8
GIANT_FRAMES = 9
GIANT_H = 1200        # keep the blade sharp during the final charge
GIANT_PAD = 96        # room for its halo
BOLT_ROWS = 8
FACETS = 4            # cuts of the crystal plates
DISC_FILL = 0.94      # the rest is margin for the glow of the outermost ring
LANCZOS = Image.Resampling.LANCZOS


# ---------------------------------------------------------------- swords

def model_image(folder, name, exposure, bloom):
    """Tone-mapped picture of a rendered model. Its brightest parts get a soft halo."""
    a = np.load(os.path.join(folder, name + ".npy"))
    cover = np.clip(a[..., 3], 0, 1)
    col = np.maximum(a[..., :3], 0) * exposure
    hot = np.clip(col - 1.1 * cover[..., None], 0, 2.5) * 0.5
    return sword_model.to_image(col, cover, hot, "qingming", aura=0.0, bloom=bloom)


def save_sheet(im, path):
    """PNG without data that nobody can see. This saves about a quarter.
    Clear pixels lose their colour. The others are rounded to even values, an error of at most 1 in 255."""
    x = np.array(im)
    x[x[..., 3] == 0] = 0
    x[..., :3] = np.minimum((x[..., :3].astype(int) + 1) // 2 * 2, 255)
    Image.fromarray(x, "RGBA").save(path, optimize=True)


def make_swords(folder):
    """cursors/<key>/array_swords.png from the rolled views."""
    preview = None
    for si, style in enumerate(sword_model.STYLES):
        row = [model_image(folder, f"sword_{style}_{i}", 0.85, 0.45) for i in range(ROLL_FRAMES)]
        w = row[0].width
        sheet = Image.new("RGBA", (w * ROLL_FRAMES, sum(LEVELS)))
        y = 0
        for h in LEVELS:
            lw = w * h // FRAME_H
            for i, im in enumerate(row):
                small = im if h == FRAME_H else im.convert("RGBa").resize((lw, h), LANCZOS).convert("RGBA")
                sheet.paste(small, (i * lw, y))
            y += h
        save_sheet(sheet, os.path.join(CURSORS_ROOT, style, "array_swords.png"))
        preview = preview or Image.new("RGBA", (5 * (w * 3 + 24) + 24, FRAME_H + 40), (12, 16, 24, 255))
        for j, i in enumerate((0, 4, 7)):
            preview.alpha_composite(row[i], (24 + si * (w * 3 + 24) + j * w, 20))
    preview.save(os.path.join(PREVIEW_DIR, "array_swords_preview.png"), optimize=True)


def make_giants(folder):
    """effects/giant_<key>.png: views from the face to the edge. effects/giant_<key>_halo.png: light around it."""
    for style in sword_model.STYLES:
        row = [model_image(folder, f"giant_{style}_{i}", 0.90, 0.40) for i in range(GIANT_FRAMES)]
        sheet = Image.new("RGBA", (row[0].width * GIANT_FRAMES, GIANT_H))
        for i, im in enumerate(row):
            sheet.paste(im, (i * im.width, 0))
        save_sheet(sheet, os.path.join(EFFECTS_DIR, f"giant_{style}.png"))
        giant_halo(row[0].getchannel("A")).save(os.path.join(EFFECTS_DIR, f"giant_{style}_halo.png"), optimize=True)


def giant_halo(outline):
    """Soft light only. The solid sword turns inside it, so a visible outline would not fit."""
    a = Image.new("L", (outline.width + 2 * GIANT_PAD, outline.height + 2 * GIANT_PAD), 0)
    a.paste(outline, (GIANT_PAD, GIANT_PAD))
    near, wide = (np.asarray(a.filter(ImageFilter.GaussianBlur(q)), float) for q in (22, 46))
    light = near + wide
    # Full grey would turn white when it is coloured.
    halo = Image.fromarray((150 * light / light.max()).astype(np.uint8))
    return halo.resize((halo.width // 2, halo.height // 2), LANCZOS)     # it is blurred, so half the size is enough


# ---------------------------------------------------------------- models, see array_models.py

ENGRAVE = 5000        # pixels per sword length
ENGRAVE_HALF = 0.05   # half the width covered by an engraving, uv_half in array_models.blade


class Plate:
    """Drawing board for the engraving of a blade, in sword lengths. red: metal inlay, green: cut lines, blue: light."""

    def __init__(self):
        self.size = (int(2 * ENGRAVE_HALF * ENGRAVE), ENGRAVE)
        self.ch = {c: Image.new("L", self.size, 0) for c in "rgb"}
        self.d = {c: ImageDraw.Draw(im) for c, im in self.ch.items()}

    def xy(self, pts):
        return [((x + ENGRAVE_HALF) * ENGRAVE, u * ENGRAVE) for x, u in pts]

    def line(self, c, pts, width, both=False):
        for sg in (1, -1) if both else (1,):
            q = self.xy([(sg * x, u) for x, u in pts])
            for k in c:
                self.d[k].line(q, fill=255, width=max(1, int(round(width * ENGRAVE))), joint="curve")

    def shape(self, c, pts, both=False, fill=255):
        for sg in (1, -1) if both else (1,):
            for k in c:
                self.d[k].polygon(self.xy([(sg * x, u) for x, u in pts]), fill=fill)

    def disc(self, c, x, u, r, fill=255, both=False):
        for sg in (1, -1) if both else (1,):
            (x0, y0), (x1, y1) = self.xy([(sg * x - r, u - r), (sg * x + r, u + r)])
            for k in c:
                self.d[k].ellipse((x0, y0, x1, y1), fill=fill)

    def text(self, c, chars, u, step, size):
        font = sword_model.cjk_font(int(size * ENGRAVE))
        for i, ch in enumerate(chars if font else ""):
            for k in c:
                self.d[k].text(self.xy([(0, u + i * step)])[0], ch, font=font, fill=255, anchor="mm")

    def leaf(self, c, x, u, deg, length, width, both=True):
        a = math.radians(deg)
        side, tip = [], []
        for i in range(13):
            t = i / 12
            w = width * math.sin(math.pi * t ** 0.6) * (1 - 0.35 * t)
            px, pu = x + math.sin(a) * length * t, u - math.cos(a) * length * t
            side.append((px + math.cos(a) * w, pu + math.sin(a) * w))
            tip.append((px - math.cos(a) * w, pu - math.sin(a) * w))
        self.shape(c, side + tip[::-1], both)

    def save(self, folder, name):
        Image.merge("RGB", [self.ch[c].filter(ImageFilter.GaussianBlur(1.2)) for c in "rgb"]).save(os.path.join(folder, name + ".png"))


def zigzag(rng, u0, u1, reach, step):
    pts, u, sg = [], u0, 1
    while u < u1:
        pts.append((sg * reach * rng.uniform(0.35, 1.0), u))
        u += step * rng.uniform(0.5, 1.5)
        sg = -sg
    return pts


def engrave_qingming():
    p, rng = Plate(), np.random.RandomState(4)
    # The gold thunder of the bamboo sword runs down the channel. Four characters interrupt it.
    for a, b in ((0.110, 0.345), (0.620, 0.700)):
        p.line("rb", zigzag(rng, a, b, 0.0036, 0.011), 0.0016)
    for u, pair in ((0.391, "青竹"), (0.529, "蜂雲")):
        p.text("rb", pair, u, 0.0540, 0.046)
    for n0, n1 in ((0.075, 0.205), (0.205, 0.345), (0.620, 0.715)):
        x, m = 0.0205, 0.012
        p.line("r", [(x, n0 + m), (x, n1 - m)], 0.0011, both=True)
        for i in range(3):
            u = n1 - 0.022 - i * (n1 - n0 - 0.045) / 3
            p.leaf("r", 0.0125, u, 24, 0.030, 0.0030)
            p.leaf("r", 0.0125, u - 0.003, -16, 0.026, 0.0026)
            p.leaf("r", 0.0125, u - 0.006, 6, 0.036, 0.0028)
    return p


def engrave_chixiao():
    """Heat map of the flame blade. blue: the molten seam, green: where the cracks glow."""
    w, h = int(2 * ENGRAVE_HALF * ENGRAVE), ENGRAVE
    x = ((np.arange(w) + 0.5) / ENGRAVE - ENGRAVE_HALF)[None, :]
    u = ((np.arange(h) + 0.5) / ENGRAVE)[:, None]
    tm = u / 0.735
    amp = sword_model.sstep(0.04, 0.28, u) * (1 - 0.40 * tm)
    d = np.abs(x)                       # the UV map follows the ripples
    show = sword_model.sstep(0.02, 0.08, u) * sword_model.sstep(0.74, 0.70, u)
    seam = np.exp(-(d / (0.0030 + 0.0012 * np.sin(u * 150 + 3 * np.sin(u * 41)))) ** 2)
    halo = np.exp(-(d / 0.011) ** 2) * (0.30 + 0.12 * np.sin(u * 90 + 2 * np.sin(u * 23)))
    crack = np.exp(-(d / 0.030) ** 2) * (0.35 + 0.65 * tm) * (0.6 + 0.4 * amp)
    p = Plate()
    for c, v in (("b", (seam + halo) * show), ("g", crack * show)):
        p.ch[c] = Image.fromarray((np.clip(v, 0, 1) * 255).astype(np.uint8))
    return p


def engrave_zidian():
    p, rng = Plate(), np.random.RandomState(9)
    p.line("b", zigzag(rng, 0.080, 0.700, 0.0044, 0.012), 0.0015)
    p.line("b", zigzag(rng, 0.095, 0.690, 0.0034, 0.009), 0.0007)
    for u in np.arange(0.165, 0.69, 0.0175):       # forks cut into the flats
        a = rng.uniform(0.006, 0.013)
        p.line("g", [(0.0105, u), (0.0135, u - a * 0.6), (0.0175, u - a * 0.5), (0.0215, u - a * 1.6)], 0.0008, both=True)
    for u in (0.262, 0.402, 0.556):
        p.line("rb", [(0.012, u - 0.020), (0.030, u)], 0.0011, both=True)
    return p


def engrave_shuanghua():
    p, rng = Plate(), np.random.RandomState(6)
    p.line("b", [(0, 0.09), (0, 0.72)], 0.0012)
    for u in np.arange(0.110, 0.71, 0.026):        # frost ferns
        L = rng.uniform(0.014, 0.026)
        p.line("b", [(0, u), (L, u - L * 1.5)], 0.0009, both=True)
        for f in (0.35, 0.6, 0.82):
            b = L * 0.42 * (1.1 - f)
            x, y = L * f, u - L * 1.5 * f
            p.line("b", [(x, y), (x + b, y - b * 0.3)], 0.0006, both=True)
            p.line("b", [(x, y), (x, y - b * 1.4)], 0.0006, both=True)
    return p


def engrave_xuanyuan():
    p = Plate()
    p.line("r", [(0.0225, 0.115), (0.0225, 0.700)], 0.0010, both=True)
    # Sun, moon and stars, then the four characters, then cloud scrolls down to the guard.
    p.disc("rb", 0, 0.165, 0.0095)
    for i in range(12):
        a = i * math.pi / 6
        ca, sa = math.cos(a), math.sin(a)
        p.shape("r", [(ca * 0.0115 - sa * 0.0022, 0.165 + sa * 0.0115 + ca * 0.0022), (ca * 0.0185, 0.165 + sa * 0.0185), (ca * 0.0115 + sa * 0.0022, 0.165 + sa * 0.0115 - ca * 0.0022)])
    p.disc("rb", 0, 0.218, 0.0120)
    p.disc("rb", 0.0055, 0.2145, 0.0105, fill=0)
    dipper = ((-0.012, 0.252), (0.002, 0.258), (0.010, 0.270), (0.004, 0.282), (-0.009, 0.284), (-0.012, 0.298), (0.006, 0.304))
    p.line("r", dipper, 0.0007)
    for x, u in dipper:
        p.disc("rb", x, u, 0.0024)
    p.text("rb", "軒轅聖道", 0.348, 0.0540, 0.044)
    for i in range(4):
        u, sg = 0.556 + i * 0.036, 1 if i % 2 else -1
        for turn in (0, 1):
            pts = []
            for j in range(40):
                t = j / 39
                a, q = 1.2 + 9.0 * t, 0.0105 * (1 - 0.88 * t)
                x, y = 0.0075 + q * math.cos(a), 0.0085 + q * math.sin(a)
                pts.append((sg * (x if turn else -x), u + (y if turn else -y)))
            p.line("r", pts, 0.0013)
    return p


ENGRAVINGS = {"qingming": engrave_qingming, "chixiao": engrave_chixiao, "zidian": engrave_zidian, "shuanghua": engrave_shuanghua, "xuanyuan": engrave_xuanyuan}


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


def make_corona():
    """Fine streamers on the expanding front of a shock wave."""
    x, y = grid(1024)
    r, a = np.hypot(x, y), np.arctan2(y, x)
    rng = np.random.default_rng(407)
    u, v = np.cos(a), np.sin(a)
    twist = fbm(x, y, rng, 6, 5) - 0.5
    d = r - 0.76 + 0.085 * twist
    hair = fbm(u + d * 0.20 * v, v - d * 0.20 * u, rng, 5, 46)          # fine along the ring, long across it
    lick = fbm(u + 3, v, rng, 4, 9)
    plasma = fbm(x + 0.45 * twist, y + 0.45 * twist, rng, 6, 15)
    fire = np.clip((hair - 0.38) * 3.4, 0, 1) ** 2 * np.exp(-np.abs(d) / (0.030 + 0.16 * np.clip(lick - 0.30, 0, 1)))
    thread = np.exp(-(d / 0.0055) ** 2) * (0.35 + 1.0 * plasma) + 0.40 * np.exp(-((d - (plasma - 0.5) * 0.10) / 0.005) ** 2)
    save_gray("corona.png", (0.85 * thread + 0.95 * fire + 0.13 * np.exp(-np.abs(d) * 17) * plasma) * np.clip((1 - r) * 10, 0, 1))


SUN = np.array([0.26, 1.0, 0.055])     # direction of the low sun in the landscape: x right, y into the picture, z up
LAND_TAN, LAND_PITCH = 0.80, 0.030     # the camera of array_models.land_job


class Noise3:
    """Smooth lattice noise in three dimensions, about -1..1."""

    def __init__(self, seed, n=64):
        self.n, self.v = n, np.random.RandomState(seed).uniform(-1, 1, (n, n, n)).astype(np.float32)

    def __call__(self, x, y, z):
        q = []
        for c in (x, y, z):
            f = np.floor(c)
            t = (c - f).astype(np.float32)
            a = f.astype(np.int64) % self.n
            q.append((a, (a + 1) % self.n, t * t * (3 - 2 * t)))
        (x0, x1, fx), (y0, y1, fy), (z0, z1, fz) = q
        v = self.v
        a = (v[x0, y0, z0] * (1 - fx) + v[x1, y0, z0] * fx) * (1 - fy) + (v[x0, y1, z0] * (1 - fx) + v[x1, y1, z0] * fx) * fy
        b = (v[x0, y0, z1] * (1 - fx) + v[x1, y0, z1] * fx) * (1 - fy) + (v[x0, y1, z1] * (1 - fx) + v[x1, y1, z1] * fx) * fy
        return a * (1 - fz) + b * fz

    def fbm(self, x, y, z, octaves):
        out, amp, total = 0.0, 1.0, 0.0
        for k in range(octaves):
            out, total = out + amp * self(x + 17.3 * k, y - 9.1 * k, z + 4.7 * k), total + amp
            x, y, z, amp = x * 2.07, y * 2.07, z * 2.07, amp * 0.52
        return out / total


def view_rays(w, h, rows):
    """Unit view directions of the landscape camera for some picture rows."""
    x = ((np.arange(w) + 0.5) / w * 2 - 1)[None, :] * LAND_TAN
    y = -((rows + 0.5) / h * 2 - 1)[:, None] * LAND_TAN * h / w
    c, s = math.cos(LAND_PITCH), math.sin(LAND_PITCH)
    d = np.stack(np.broadcast_arrays(x, c + s * y, c * y - s), -1).astype(np.float32)
    return d / np.linalg.norm(d, axis=-1, keepdims=True)


def air_light(d):
    """Colour of the haze in a direction: gold around the sun, slate blue away from it."""
    sun = SUN / np.linalg.norm(SUN)
    near = np.clip(d @ sun, 0, 1)[..., None]
    low = np.exp(-np.clip(d[..., 2:3], 0, None) * 6.5)
    return (np.array([0.008, 0.020, 0.048]) + low * np.array([0.010, 0.022, 0.044])
            + low * near ** 9 * np.array([0.19, 0.066, 0.018]) + near ** 70 * np.array([0.52, 0.22, 0.060]) + near ** 1200 * np.array([1.6, 1.0, 0.45]))


def mist_sea(d, n, level=-1.0):
    """Billowing top of the mist in the valley, seen along the directions d. The low sun picks out the crests."""
    t = np.clip(level / np.minimum(d[..., 2], -1e-3), 0, 70)
    x, y = d[..., 0] * t, d[..., 1] * t

    def height(x, y):
        a = n.fbm(x * 0.35, y * 0.35, 0 * x, 3)
        return a + 0.55 * np.abs(n.fbm(x * 1.1 + a, y * 0.9, 0 * x + 4, 5)) ** 0.8

    h = height(x, y)
    sun = SUN / np.linalg.norm(SUN)
    face = np.clip((h - height(x + sun[0] * 0.30, y + sun[1] * 0.30)) * 2.2 + 0.25, 0, 1.6)
    near = np.clip(d @ sun, 0, 1)[..., None]
    fade = np.exp(-t / 26.0)[..., None]
    air = air_light(d)
    c = (0.35 + 0.9 * np.clip(h, -0.4, 1))[..., None] * np.array([0.013, 0.027, 0.054]) + face[..., None] * (0.05 + near ** 6) * np.array([0.150, 0.062, 0.026])
    return c * fade + air * (1 - fade)


def sky_rows(job):
    """March through a layer of cloud above the valley. It is lit from below the edge by the low sun."""
    w, h, rows = job
    d = view_rays(w, h, rows)
    out = air_light(d)
    n = Noise3(12)
    sun = SUN / np.linalg.norm(SUN)
    up = np.maximum(d[..., 2], 1e-4)
    z0, z1, steps = 1.5, 3.1, 34
    trans = np.ones(d.shape[:2] + (1,), np.float32)
    lit = np.zeros_like(out)

    def density(p, octaves):
        a, b = p[..., 0] * 0.30, p[..., 1] * 0.20
        z = (p[..., 2] - z0) / (z1 - z0)
        big = n.fbm(a * 0.55 + 3, b * 0.55, z * 0.3, 3)
        v = n.fbm(a * 1.5 + 1.3 * big, b * 1.5, p[..., 2] * 0.9, octaves) + 0.55 * big
        return np.clip(v * 2.4 + 0.10, 0, 1.3) * np.clip(z * 5, 0, 1) * np.clip((1 - z) * 2.2, 0, 1)

    for i in range(steps):
        t = (z0 + (z1 - z0) * (i + 0.5) / steps) / up
        p = d * np.minimum(t, 90.0)[..., None]
        rho = density(p, 6)
        # Two samples towards the sun stand in for the shadow that the cloud casts on itself.
        shade = density(p + sun * 0.35, 3) + 1.3 * density(p + sun * 1.1, 3)
        step = (z1 - z0) / steps * np.minimum(1 / up, 9.0)
        a = (1 - np.exp(-2.4 * rho * step))[..., None]
        near = np.clip(d @ sun, 0, 1)[..., None]
        z = ((p[..., 2] - z0) / (z1 - z0))[..., None]
        glow = np.exp(-1.7 * shade)[..., None] * (0.03 + 0.42 * near ** 8 + 1.1 * near ** 40)
        c = glow * np.array([0.82, 0.25, 0.060]) + (0.30 + 0.70 * z) * np.array([0.008, 0.019, 0.042]) + np.exp(-shade)[..., None] * np.array([0.012, 0.016, 0.030])
        far = np.exp(-np.minimum(t, 90.0) / 17.0)[..., None]
        lit += trans * a * (c * far + out * (1 - far))
        trans *= 1 - a
    return np.where(d[..., 2:3] > 1e-3, lit + trans * out, out)


def make_valley(folder, w=1920, h=960):
    """valley.png: sky and distant range. cliffs.png: the near spires, which move faster."""
    with ProcessPoolExecutor(max_workers=min(32, os.cpu_count() or 4)) as ex:
        rows = np.array_split(np.arange(h), 64)
        picture = np.concatenate(list(ex.map(sky_rows, [(w, h, r) for r in rows])))
    d = view_rays(w, h, np.arange(h))
    air = air_light(d)
    n = Noise3(40)
    sea = mist_sea(d, n)

    def load(layer, what):
        return np.load(os.path.join(folder, f"land_{layer}_{what}.npy"))

    def hazed(layer, haze, top, thick):
        """Rock behind haze and behind the mist that fills the valley floor."""
        lit, place = load(layer, "lit"), load(layer, "place")
        cover = np.clip(lit[..., 3:], 0, 1)
        rock = 0.85 * lit[..., :3] / np.maximum(cover, 1e-3)
        pos = place[..., :3] / np.maximum(np.clip(place[..., 3:], 0, 1), 1e-3) - [100, 0, 100]
        x, y, z = np.moveaxis(pos, -1, 0)
        dist = np.linalg.norm(pos, axis=-1)
        k = 3.0 if layer == "far" else 1.0
        level = top + 0.16 * k ** 0.5 * n.fbm(x / k * 0.9, y / k * 0.9, z / k * 2.5, 5)
        fall = 0.115 * k ** 0.5
        drop = np.minimum(z, -1e-3)
        tau = thick * dist / -drop * fall * (np.exp(np.clip((level - drop) / fall, -30, 6)) - np.exp(level / fall))
        tau = tau * np.exp(-np.clip(z, 0, None) / fall)
        far = 1 - np.exp(-dist / haze)
        mist = 1 - np.exp(-np.clip(tau, 0, 40))
        rgb = rock * (1 - far)[..., None] + air * far[..., None]
        rgb = rgb * (1 - mist)[..., None] + sea * mist[..., None]
        return rgb, cover, mist

    rgb, cover, _ = hazed("far", 30.0, -1.05, 0.55)
    picture = picture * (1 - cover) + rgb * cover
    # Below the far range there is only mist.
    y = np.arange(h)[:, None]
    base = np.argmax(cover[::-1, :, 0] > 0.5, axis=0)[None, :]
    floor = np.clip((y - (h - base - 40)) / 40.0, 0, 1)[..., None]
    picture = picture * (1 - floor) + sea * floor

    def store(name, rgb, alpha=None):
        v = sword_model.tonemap(rgb * 1.25)
        v = v if alpha is None else np.dstack([v, alpha])
        Image.fromarray((np.clip(v, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(EFFECTS_DIR, name), optimize=True)

    store("valley.png", picture)
    rgb, cover, mist = hazed("near", 34.0, -0.95, 0.70)
    # The mist at the foot of the near spires thins out, so the layer has no lower edge.
    alpha = cover[..., 0] * (1 - 0.92 * sword_model.sstep(0.55, 1.0, mist))
    store("cliffs.png", rgb, alpha)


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


def rounded(mask, radius, crop=1):
    """Heights 0..1 of a shape with a round edge."""
    return np.sqrt(np.clip(1 - (1 - sword_model.inner_distance(mask, radius) / radius) ** 2, 0, 1))


def rim_height(n=1536):
    """Height map of the rim in the opening of the wheel: beads, a band of meanders with eight bosses, a twisted lip."""
    x, y = grid(n)
    r, a = np.hypot(x, y) / DISC_FILL, np.arctan2(y, x)
    h = np.full_like(r, -1.0)

    def torus_part(centre, half, high, low=0.0):
        q = (r - centre) / half
        return np.where(np.abs(q) < 1, low + high * np.sqrt(np.clip(1 - q * q, 0, 1)), -1.0)

    h = np.maximum(h, np.where((r > 0.780) & (r < 0.992), 0.004, -1.0))
    h = np.maximum(h, torus_part(0.798, 0.018, 0.022) * (1 + 0.16 * np.cos(110 * a + 70 * (r - 0.798) / 0.018 * 0.03)))
    band = np.clip(1 - np.abs((r - 0.876) / 0.060) ** 8, 0, 1)
    h = np.maximum(h, np.where(band > 0, 0.016 * band ** 0.4, -1.0))
    for c in (0.823, 0.929):
        h = np.maximum(h, torus_part(c, 0.0075, 0.012, 0.012))
    # Beads on the outer edge.
    count = 132
    t = (a / (2 * math.pi) * count) % 1.0 - 0.5
    d = np.hypot(t * 2 * math.pi / count * 0.962, r - 0.962)
    h = np.maximum(h, np.where(d < 0.0205, np.sqrt(np.clip(0.0205 ** 2 - d * d, 0, None)) * 1.15, -1.0))
    h = np.maximum(h, torus_part(0.986, 0.006, 0.010))
    # Relief on the band.
    d = Disc(n)
    d.n, d.unit = n, n / 2 * DISC_FILL
    d.im = Image.new("L", (n, n), 0)
    d.d = ImageDraw.Draw(d.im)
    key = ((0.00, 0.0), (0.00, 1.0), (0.88, 1.0), (0.88, 0.22), (0.26, 0.22), (0.26, 0.72), (0.60, 0.72), (0.60, 0.48))
    cells, sweep = 5, 45.0
    for boss in range(8):
        for i in range(cells):
            a0 = boss * sweep + 7.0 + i * (sweep - 14.0) / cells
            wide = (sweep - 14.0) / cells * 0.86
            pts = [d.pt(0.841 + 0.070 * v, a0 + wide * u) for u, v in key]
            d.d.line(pts, fill=255, width=d.w(0.0085), joint="curve")
        d.dot(0.876, boss * sweep, 0.043)
    relief = rounded(np.asarray(d.im) > 127, 4) * 0.011
    h = np.where(relief > 0, np.maximum(h, 0.015 + relief), h)
    for boss in range(8):           # each boss is a small shield with a dome
        b = math.radians(boss * sweep - 90)
        q = np.hypot(x / DISC_FILL - math.cos(b) * 0.876, y / DISC_FILL - math.sin(b) * 0.876)
        h = np.where(q < 0.043, 0.024, h)
        for c, half in ((0.0375, 0.0055), (0.0255, 0.0035)):
            h = np.where(np.abs(q - c) < half, 0.024 + np.sqrt(np.clip(half ** 2 - (q - c) ** 2, 0, None)) * 1.5, h)
        h = np.where(q < 0.019, 0.024 + np.sqrt(np.clip(0.019 ** 2 - q * q, 0, None)), h)
    return h.astype(np.float32)


def ring_height(n=1536):
    """Height map of the ring over the guards: a twisted gold rope."""
    x, y = grid(n)
    r, a = np.hypot(x, y) / DISC_FILL, np.arctan2(y, x)
    q = (r - 0.965) / 0.0215
    strands = 0.5 + 0.5 * np.cos(216 * a + 2.6 * q)
    return np.where(np.abs(q) < 1, 0.0215 * np.sqrt(np.clip(1 - q * q, 0, 1)) * (0.62 + 0.38 * strands ** 0.6), -1.0).astype(np.float32)


BAND_W, BAND_ROWS = 2048, (112, 48)     # the wide and the narrow face of an armillary ring. BandSplit in FlyingSwordTrail.cs.


def band_height():
    """Height map of the armillary rings, laid flat. One copy covers half a ring."""
    w, h = BAND_W, sum(BAND_ROWS)
    k = 2
    im = Image.new("L", (w * k, h * k), 0)
    d = ImageDraw.Draw(im)
    a, b = BAND_ROWS[0] * k, h * k
    for y0, y1 in ((1, 9), (a - 9, a - 1), (a + 1, a + 7), (b - 7, b - 1)):
        d.rectangle((0, y0 * 1, w * k, y1 * 1), fill=255)
    for y in (30, a - 30):
        d.rectangle((0, y - 2, w * k, y + 2), fill=255)
    for i in range(180):            # degrees on the edges of the wide face and along the narrow one
        x = (i + 0.5) * w * k / 180
        long_ = i % 5 == 0
        d.rectangle((x - 3, 12, x + 3, 27 if long_ else 20), fill=255)
        d.rectangle((x - 3, a - (27 if long_ else 20), x + 3, a - 12), fill=255)
        if i % 3 == 0:
            q = 9 if i % 15 else 20
            y = (a + b) / 2
            d.polygon([(x - q, y), (x, y - q), (x + q, y), (x, y + q)], fill=255)
    font = sword_model.cjk_font(66)
    chars = "天乾地坤子丑寅卯辰巳午未申酉戌亥日月星辰風雷水火"
    for i, ch in enumerate(chars if font else ""):
        d.text(((i + 0.5) * w * k / len(chars), a / 2), ch, font=font, fill=255, anchor="mm")
        x = i * w * k / len(chars)
        d.ellipse((x - 8, a / 2 - 8, x + 8, a / 2 + 8), fill=255)
    m = np.asarray(im) > 127
    relief = rounded(m, 6)
    relief = relief.reshape(h, k, w, k).mean((1, 3))
    return (0.05 + 0.055 * relief).astype(np.float32)


def solid_from_model(folder, name, view, middle=0.40):
    """Gray version of a cast plate for ArrayAssets.Solid: about 0.4 shows the pure colour, 1 is white."""
    a = np.load(os.path.join(folder, name + ".npy"))
    alpha = np.clip(a[..., 3], 0, 1)
    lum = a[..., :3].mean(-1) / np.maximum(alpha, 1e-3)
    lum = lum / np.median(lum[alpha > 0.9]) * middle
    lum = lum / (1 + np.clip(lum - 0.55, 0, None))      # keep the texture of the highlights
    im = Image.fromarray((np.dstack([np.clip(lum, 0, 1) * alpha, alpha]) * 255 + 0.5).astype(np.uint8), "LA")
    if im.size != view:
        im = im.resize(view, LANCZOS)
    v = np.asarray(im, np.float32) / 255
    return v[..., 0] / np.maximum(v[..., 1], 1e-3), v[..., 1]


def make_cast(folder):
    """Rims of the wheel, bands of the armillary sphere, plates of its crystal."""
    save_solid("dageng_rim.png", *solid_from_model(folder, "plate_rim", (1024, 1024), 0.34))
    lum, alpha = solid_from_model(folder, "plate_ring", (1024, 1024), 0.46)
    x, y = grid(1024)
    r = np.hypot(x, y) / DISC_FILL
    groove = np.clip((0.0300 - np.abs(r - 0.965)) * 1024 * DISC_FILL / 2, 0, 1) * 0.8       # a dark line on each side
    save_solid("dageng_ring.png", lum * alpha + 0.02 * (1 - alpha), np.maximum(alpha, groove))
    save_solid("armillary.png", *solid_from_model(folder, "plate_band", (BAND_W, sum(BAND_ROWS)), 0.58))
    sheet = Image.new("RGBA", (256 * FACETS, 256))
    for i in range(FACETS):
        a = np.load(os.path.join(folder, f"facet_{i}.npy"))
        alpha = np.clip(a[..., 3:], 0, 1)
        rgb = sword_model.tonemap(a[..., :3] / np.maximum(alpha, 1e-3) * 1.1)
        # Thin in the middle, so the light of the core shines through.
        lum = rgb.max(-1, keepdims=True)
        im = np.dstack([rgb, alpha * np.clip(0.70 + 0.60 * lum, 0, 1)])
        im = Image.fromarray((im * 255 + 0.5).astype(np.uint8), "RGBA")
        sheet.paste(im.convert("RGBa").resize((256, 256), LANCZOS).convert("RGBA"), (i * 256, 0))
    sheet.save(os.path.join(EFFECTS_DIR, "crystal.png"), optimize=True)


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
    g = 0.09 + 0.95 * m ** 1.5 * (0.42 + 1.15 * gap) + 0.12 * gap
    g = 1.6 * g / (1 + g)     # soft shoulder, so the bright gap keeps its texture
    border = np.clip((1 - np.maximum(np.abs(x) / 1.78, np.abs(y))) / 0.30, 0, 1)
    save_gray("clouds.png", g * border * border * (3 - 2 * border))

    n = 1024
    x, y = grid(n)
    r, a = np.hypot(x, y) / DISC_FILL, np.arctan2(y, x)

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


def render_models(folder):
    """Bake every model with Blender. Several instances share the processor, one job each."""
    blender = os.environ.get("BLENDER") or shutil.which("blender")
    if not blender:
        raise SystemExit("Blender 4.5 or later is needed for the models. Put it on the PATH or set BLENDER.")
    for style, draw in ENGRAVINGS.items():
        draw().save(folder, "engrave_" + style)
    for name, height in (("rim", rim_height), ("ring", ring_height), ("band", band_height)):
        np.save(os.path.join(folder, name + "_height.npy"), height())
    jobs = [f"land:{layer}:{what}" for layer in ("far", "near") for what in ("lit", "place")]
    jobs += [f"giant:{s}:{i}" for s in ("shuanghua", "qingming", "chixiao", "zidian", "xuanyuan") for i in range(GIANT_FRAMES)]
    jobs += [f"plate:{n}" for n in ("rim", "ring", "band")] + [f"facet:{i}" for i in range(FACETS)]
    jobs += [f"sword:{s}:{i}" for s in sword_model.STYLES for i in range(ROLL_FRAMES)]
    script = os.path.join(BASE_DIR, "src", "array_models.py")
    count = max(1, (os.cpu_count() or 4) // 16)
    env = dict(os.environ, ARRAY_THREADS=str(max(1, (os.cpu_count() or 4) // count)))

    def run(job):
        done = subprocess.run([blender, "-b", "--factory-startup", "--python-exit-code", "3", "--python", script, "--", folder, job],
                              env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        if done.returncode or not os.path.exists(os.path.join(folder, job.replace(":", "_") + ".npy")):
            raise RuntimeError(job + "\n" + done.stdout[-3000:])
        print("  " + job, flush=True)

    with ThreadPoolExecutor(max_workers=count) as ex:
        list(ex.map(run, jobs))


def main():
    os.makedirs(EFFECTS_DIR, exist_ok=True)
    print("Baking array discs, spark and petals...")
    make_discs()
    make_light()
    make_corona()
    make_wheel()
    make_bolts()
    make_petals()
    print("Rendering the models...")
    with tempfile.TemporaryDirectory() as folder:
        render_models(folder)
        make_cast(folder)
        make_valley(folder)
        make_giants(folder)
        make_swords(folder)
    print("Array assets ready.")


if __name__ == "__main__":
    main()
