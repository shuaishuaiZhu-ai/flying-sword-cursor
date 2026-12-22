import math
import os
from PIL import Image, ImageDraw, ImageFilter

BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CURSORS_ROOT = os.path.join(BASE_DIR, "cursors")
PREVIEW_DIR = os.path.join(BASE_DIR, "preview")

BLADE_THEMES = {
    "qingming": {
        "aura_outer": (0, 215, 130, 125),
        "aura_inner": (45, 255, 175, 210),
        "blade_lit": (145, 255, 212, 245),
        "blade_mid": (22, 218, 138, 232),
        "blade_deep": (4, 108, 72, 225),
        "edge_hi": (232, 255, 246, 255),
        "spine_core": (250, 255, 252, 255),
        "gold_hi": (255, 238, 145, 255),
        "gold_mid": (222, 172, 48, 255),
        "gold_dark": (96, 62, 12, 255),
        "node_glow": (180, 255, 220, 235),
    },
    "chixiao": {
        "aura_outer": (255, 65, 22, 135),
        "aura_inner": (255, 158, 42, 215),
        "blade_lit": (255, 228, 152, 245),
        "blade_mid": (255, 92, 32, 235),
        "blade_deep": (148, 18, 14, 228),
        "edge_hi": (255, 248, 218, 255),
        "spine_core": (255, 254, 244, 255),
        "gold_hi": (255, 244, 165, 255),
        "gold_mid": (232, 156, 32, 255),
        "gold_dark": (108, 44, 8, 255),
        "node_glow": (255, 215, 115, 235),
    },
    "zidian": {
        "aura_outer": (142, 48, 255, 135),
        "aura_inner": (195, 125, 255, 218),
        "blade_lit": (222, 188, 255, 245),
        "blade_mid": (152, 68, 252, 235),
        "blade_deep": (62, 18, 145, 228),
        "edge_hi": (218, 248, 255, 255),
        "spine_core": (250, 253, 255, 255),
        "gold_hi": (218, 242, 255, 255),
        "gold_mid": (156, 172, 222, 255),
        "gold_dark": (54, 52, 98, 255),
        "node_glow": (145, 240, 255, 235),
    },
    "shuanghua": {
        "aura_outer": (22, 188, 255, 132),
        "aura_inner": (122, 238, 255, 215),
        "blade_lit": (228, 250, 255, 245),
        "blade_mid": (62, 208, 255, 234),
        "blade_deep": (12, 92, 168, 226),
        "edge_hi": (248, 254, 255, 255),
        "spine_core": (255, 255, 255, 255),
        "gold_hi": (240, 250, 255, 255),
        "gold_mid": (165, 212, 242, 255),
        "gold_dark": (48, 86, 128, 255),
        "node_glow": (215, 250, 255, 235),
    },
    "xuanyuan": {
        "aura_outer": (255, 188, 28, 135),
        "aura_inner": (255, 235, 118, 218),
        "blade_lit": (255, 248, 188, 245),
        "blade_mid": (245, 194, 48, 235),
        "blade_deep": (148, 92, 12, 228),
        "edge_hi": (255, 254, 236, 255),
        "spine_core": (255, 255, 248, 255),
        "gold_hi": (255, 248, 182, 255),
        "gold_mid": (228, 162, 28, 255),
        "gold_dark": (102, 54, 8, 255),
        "node_glow": (255, 246, 175, 235),
    },
}


def lerp(a, b, t):
    return a + (b - a) * t


def lerp_c(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(round(lerp(a, b, t))) for a, b in zip(c1, c2))


def add_glow(canvas, layer, radius, strength=1.0):
    bl = layer.filter(ImageFilter.GaussianBlur(radius=radius))
    if strength != 1.0:
        r, g, b, a = bl.split()
        a = a.point(lambda p: int(min(255, max(0, p * strength))))
        bl = Image.merge("RGBA", (r, g, b, a))
    return Image.alpha_composite(canvas, bl)


def generate_blade_sprite(style_key):
    """
    Generate an ultra-slender, razor-sharp, translucent crystalline Qingzhu Fengyun Jian (青竹蜂云剑)
    elongated sprite (rendered at 320x1280 and downsampled to 160x640):
      - Tip pointing STRAIGHT UP at y = 0.035 * H (needle crystal spear tip!)
      - Sleek translucent emerald-jade faceted bamboo-leaf blade (y = 0.035 -> 0.78)
      - Subtle bamboo-node crystal ridges & delicate ancient rune veins along the blade!
      - Compact refined ancient Xianxia bamboo-gold guard & slender wrapped hilt (y = 0.78 -> 0.96)
    """
    th = BLADE_THEMES[style_key]
    W, H = 320, 1280
    cx = W * 0.5
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    tip_y = H * 0.035
    guard_y = H * 0.785
    blade_len = guard_y - tip_y

    def half_w(u):
        """u in [0..1] along blade from tip (0) to collar (1). Authentic Mortal Cultivation Qingzhu Fengyun Jian!"""
        if u <= 0.24:
            # Long lethal tapered crystal spear-needle tip!
            t = u / 0.24
            return W * 0.112 * (t ** 0.85)
        elif u <= 0.80:
            t = (u - 0.24) / 0.56
            seg = 0.006 * math.sin(t * math.pi * 4.0)
            return W * (0.112 + 0.036 * t + seg)
        else:
            # Slight bamboo-sleeve flare near base
            t = (u - 0.80) / 0.20
            return W * (0.148 + 0.018 * (t ** 1.1))

    # --- LAYER 1: Feathered Translucent Luminous Jade Outer Aura ---
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    al_pts, ar_pts = [], []
    for i in range(44):
        u = i / 43.0
        y = tip_y + u * blade_len
        hw = half_w(u) + W * 0.055
        al_pts.append((cx - hw, y))
        ar_pts.append((cx + hw, y))
    gd.polygon([(cx, tip_y - H * 0.015)] + ar_pts + list(reversed(al_pts)), fill=th["aura_outer"])
    # Inner bright spine glow
    gd.line([(cx, tip_y + H * 0.02), (cx, guard_y)], fill=th["aura_inner"], width=int(W * 0.11))

    img = add_glow(img, glow, radius=W * 0.11, strength=0.95)
    img = add_glow(img, glow, radius=W * 0.04, strength=0.72)

    # --- LAYER 2: Translucent 4-Faceted Crystalline Blade Body ---
    body = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)

    # Very subtle translucent dark-crystal rim (NOT thick black cartoon outline — ethereal glowing cinema look!)
    rl_pts, rr_pts = [], []
    for i in range(56):
        u = i / 55.0
        y = tip_y + u * blade_len
        hw = half_w(u) + 3.5
        rl_pts.append((cx - hw, y))
        rr_pts.append((cx + hw, y))
    bd.polygon([(cx, tip_y - 4.0)] + rr_pts + list(reversed(rl_pts)), fill=(th["blade_deep"][0], th["blade_deep"][1], th["blade_deep"][2], 185))

    segs = 64
    for i in range(segs):
        u0 = i / float(segs)
        u1 = (i + 1) / float(segs)
        um = (u0 + u1) * 0.5
        y0 = tip_y + u0 * blade_len
        y1 = tip_y + u1 * blade_len
        hw0 = half_w(u0)
        hw1 = half_w(u1)

        # Crystalline translucency: brighter white-jade near tip & mid-shine, richer deep crystal near guard!
        tip_glow = math.exp(-((um / 0.22) ** 2)) * 0.52
        mid_glint = math.exp(-(((um - 0.45) / 0.18) ** 2)) * 0.28
        boost = min(0.82, tip_glow + mid_glint)

        c_lit = lerp_c(th["blade_lit"], th["blade_mid"], um * 0.72)
        c_lit = lerp_c(c_lit, th["edge_hi"], boost)
        c_shd = lerp_c(th["blade_mid"], th["blade_deep"], um * 0.85)
        c_shd = lerp_c(c_shd, th["blade_lit"], boost * 0.55)

        # 4 Crystal Bevel Planes: left outer razor bevel, left slope, right slope, right outer razor bevel
        b = 0.62
        bd.polygon([(cx, y0), (cx, y1), (cx - hw1 * b, y1), (cx - hw0 * b, y0)], fill=c_lit)
        bd.polygon([(cx - hw0 * b, y0), (cx - hw1 * b, y1), (cx - hw1, y1), (cx - hw0, y0)], fill=lerp_c(c_lit, th["edge_hi"], 0.65))
        bd.polygon([(cx, y0), (cx, y1), (cx + hw1 * b, y1), (cx + hw0 * b, y0)], fill=c_shd)
        bd.polygon([(cx + hw0 * b, y0), (cx + hw1 * b, y1), (cx + hw1, y1), (cx + hw0, y0)], fill=lerp_c(c_shd, th["edge_hi"], 0.48))

        # Razor luminous crystal edges on BOTH sides
        bd.line([(cx - hw0 * 0.96, y0), (cx - hw1 * 0.96, y1)], fill=th["edge_hi"], width=3)
        bd.line([(cx + hw0 * 0.96, y0), (cx + hw1 * 0.96, y1)], fill=lerp_c(th["blade_lit"], th["edge_hi"], 0.7), width=2)

    # Subtle recessed spirit channel & bamboo-node engraved crystal chevrons (青竹竹节灵纹!)
    for node_u in (0.28, 0.46, 0.64, 0.79):
        ny = tip_y + node_u * blade_len
        nhw = half_w(node_u) * 0.78
        # Delicate V-chevron bamboo joint shimmer across the crystal blade
        bd.line([(cx, ny - 16), (cx - nhw, ny + 8)], fill=th["node_glow"], width=3)
        bd.line([(cx, ny - 16), (cx + nhw, ny + 8)], fill=th["node_glow"], width=3)
        bd.line([(cx, ny - 6), (cx - nhw * 0.65, ny + 14)], fill=(th["gold_hi"][0], th["gold_hi"][1], th["gold_hi"][2], 185), width=2)
        bd.line([(cx, ny - 6), (cx + nhw * 0.65, ny + 14)], fill=(th["gold_hi"][0], th["gold_hi"][1], th["gold_hi"][2], 185), width=2)

    # Blazing incandescent central white-jade spine vein running full length of blade!
    for i in range(40):
        u0 = i / 40.0
        u1 = (i + 1) / 40.0
        y0 = tip_y + u0 * blade_len
        y1 = tip_y + u1 * blade_len
        w_core = max(2, int(W * (0.018 + 0.022 * math.sin(u0 * math.pi))))
        bd.line([(cx, y0), (cx, y1)], fill=th["spine_core"], width=w_core)

    # --- LAYER 3: Sleek Stepped Jade-Bamboo Sleeve Collar & Slender Hilt (青竹蜂云剑竹节护手!) ---
    # Authentic slim stepped cylindrical collar matching the anime reference frame (no bulky crossguard!)
    sleeve_top = guard_y - 38
    sleeve_bot = guard_y + 42
    sw1 = W * 0.172
    sw2 = W * 0.140
    # Outer metallic-jade stepped bamboo collar
    bd.polygon([
        (cx - sw2, sleeve_top), (cx + sw2, sleeve_top),
        (cx + sw1, guard_y - 4), (cx + sw1, guard_y + 18),
        (cx + sw2 * 0.85, sleeve_bot), (cx - sw2 * 0.85, sleeve_bot),
        (cx - sw1, guard_y + 18), (cx - sw1, guard_y - 4),
    ], fill=th["blade_deep"])
    bd.polygon([
        (cx - sw2 * 0.85, sleeve_top + 6), (cx, sleeve_top + 6),
        (cx, sleeve_bot - 6), (cx - sw2 * 0.75, sleeve_bot - 6),
        (cx - sw1 * 0.90, guard_y + 16), (cx - sw1 * 0.90, guard_y - 2),
    ], fill=th["blade_mid"])
    # Subtle golden-jade twin bamboo collar rings
    bd.line([(cx - sw1, guard_y - 2), (cx + sw1, guard_y - 2)], fill=th["gold_hi"], width=6)
    bd.line([(cx - sw1 * 0.94, guard_y + 18), (cx + sw1 * 0.94, guard_y + 18)], fill=th["edge_hi"], width=4)
    # Glowing emerald spirit node at collar center
    gr = W * 0.055
    bd.ellipse((cx - gr, guard_y + 8 - gr, cx + gr, guard_y + 8 + gr), fill=th["aura_inner"])
    bd.ellipse((cx - gr * 0.5, guard_y + 8 - gr * 0.5, cx + gr * 0.5, guard_y + 8 + gr * 0.5), fill=th["spine_core"])

    # Slender glowing jade-bamboo hilt (y = guard_y + 42 -> H * 0.965)
    hilt_top = guard_y + 42
    hilt_bot = H * 0.965
    hw_h = W * 0.095
    bd.polygon([(cx - hw_h, hilt_top), (cx + hw_h, hilt_top), (cx + hw_h * 0.82, hilt_bot), (cx - hw_h * 0.82, hilt_bot)], fill=th["blade_deep"])
    bd.polygon([(cx - hw_h, hilt_top), (cx, hilt_top), (cx, hilt_bot), (cx - hw_h * 0.82, hilt_bot)], fill=th["blade_mid"])
    for f in (0.24, 0.52, 0.78, 0.96):
        hy = lerp(hilt_top, hilt_bot, f)
        bd.line([(cx - hw_h * 0.95, hy), (cx + hw_h * 0.95, hy)], fill=th["gold_hi"], width=5)

    # Tip sparkle flare
    img = Image.alpha_composite(img, body)
    tip_flare = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    td = ImageDraw.Draw(tip_flare)
    td.ellipse((cx - 18, tip_y - 12, cx + 18, tip_y + 48), fill=th["spine_core"])
    img = add_glow(img, tip_flare, radius=14, strength=0.85)

    out_img = img.resize((160, 640), Image.Resampling.LANCZOS)
    out_path = os.path.join(CURSORS_ROOT, style_key, "array_blade.png")
    out_img.save(out_path)
    print(f"  Generated {out_path} ({os.path.getsize(out_path):,} bytes)")
    return out_img


def main():
    print("Forging 5 ultra-slender crystalline array blade sprites (160x640, Qingzhu Fengyun Jian style)...")
    imgs = []
    for k in ("qingming", "chixiao", "zidian", "shuanghua", "xuanyuan"):
        imgs.append((k, generate_blade_sprite(k)))

    # Quick side-by-side preview of all 5 elongated blades on dark background
    sheet = Image.new("RGBA", (900, 680), (8, 12, 18, 255))
    for i, (k, im) in enumerate(imgs):
        sheet.alpha_composite(im, (20 + i * 175, 20))
    sheet.save(os.path.join(PREVIEW_DIR, "array_blades_preview.png"))
    print("Saved array_blades_preview.png")


if __name__ == "__main__":
    main()
