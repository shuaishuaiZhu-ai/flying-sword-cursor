import math
import os
import struct
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from PIL import Image, ImageDraw, ImageFilter

import sword_model

BASE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CURSORS_ROOT = os.path.join(BASE_DIR, "cursors")
PREVIEW_DIR = os.path.join(BASE_DIR, "preview")

os.makedirs(CURSORS_ROOT, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

# Windows shows a pointer at CursorBaseSize x display scale.
# - .ani: one size per file. Windows refuses animated pointers with several bitmap sizes.
#   160 is pixel-sharp for CursorBaseSize=128 at 125%. The app uses the 256 px files above that.
# - .cur: Windows picks the best of the embedded sizes.
ANI_SIZE = 160
LARGE_ANI_SIZE = 256
LARGE_ROOT = os.path.join(BASE_DIR, "large", "cursors")
CUR_SIZES = [256, 192, 160, 128, 96, 80, 64]
MASTER_SIZE = 768  # 3x supersampling over 256px
CURSOR_WIDTH = 1.95       # cursors are small, so the sword is stockier than in the array
CURSOR_HALF_WIDTH = 0.125


SWORD_STYLES = {
    "qingming": {
        "name": "青冥绝影剑",
        "en": "Qingming Jade",
        "aura_outer": (0, 232, 142, 132),
        "aura_inner": (35, 255, 175, 218),
        "edge_hi": (235, 255, 246, 255),
        "lit_mid": (38, 250, 160, 255),
        "shd_mid": (0, 134, 86, 255),
        "rim": (3, 34, 25, 255),
        "metal_hi": (255, 226, 118, 255),
        "metal_deep": (46, 27, 5, 255),
        "gem_mid": (42, 255, 178, 255),
        "tassel_c0": (220, 255, 245),
        "tassel_c1": (12, 240, 160),
        "tassel_s0": (62, 255, 195),
        "tassel_s1": (0, 195, 120),
        "link_arc_a": (255, 240, 130),
        "link_arc_b": (65, 255, 222),
        "ring_a": (0, 205, 125),
        "ring_b": (225, 255, 245),
        "mote_gold": (255, 248, 178),
        "mote_main": (188, 255, 230),
    },
    "chixiao": {
        "name": "焚天赤霄剑",
        "en": "Chixiao Crimson",
        "aura_outer": (255, 62, 22, 140),
        "aura_inner": (255, 152, 35, 225),
        "edge_hi": (255, 245, 210, 255),
        "lit_mid": (255, 108, 36, 255),
        "shd_mid": (175, 24, 18, 255),
        "rim": (42, 8, 6, 255),
        "metal_hi": (255, 218, 92, 255),
        "metal_deep": (48, 16, 4, 255),
        "gem_mid": (255, 118, 28, 255),
        "tassel_c0": (255, 246, 195),
        "tassel_c1": (255, 82, 24),
        "tassel_s0": (255, 175, 48),
        "tassel_s1": (215, 28, 16),
        "link_arc_a": (255, 246, 165),
        "link_arc_b": (255, 86, 32),
        "ring_a": (245, 68, 22),
        "ring_b": (255, 242, 185),
        "mote_gold": (255, 235, 130),
        "mote_main": (255, 155, 85),
    },
    "zidian": {
        "name": "紫电雷鸣剑",
        "en": "Zidian Thunder",
        "aura_outer": (148, 52, 255, 142),
        "aura_inner": (195, 128, 255, 225),
        "edge_hi": (232, 250, 255, 255),
        "lit_mid": (176, 92, 255, 255),
        "shd_mid": (82, 28, 175, 255),
        "rim": (20, 8, 44, 255),
        "metal_hi": (212, 222, 245, 255),
        "metal_deep": (26, 22, 48, 255),
        "gem_mid": (190, 118, 255, 255),
        "tassel_c0": (230, 248, 255),
        "tassel_c1": (162, 68, 255),
        "tassel_s0": (122, 235, 255),
        "tassel_s1": (122, 42, 235),
        "link_arc_a": (120, 242, 255),
        "link_arc_b": (205, 130, 255),
        "ring_a": (148, 56, 255),
        "ring_b": (215, 248, 255),
        "mote_gold": (140, 245, 255),
        "mote_main": (218, 172, 255),
    },
    "shuanghua": {
        "name": "霜华寒冰剑",
        "en": "Shuanghua Frost",
        "aura_outer": (22, 195, 255, 136),
        "aura_inner": (125, 238, 255, 222),
        "edge_hi": (245, 253, 255, 255),
        "lit_mid": (102, 232, 255, 255),
        "shd_mid": (14, 128, 202, 255),
        "rim": (6, 28, 52, 255),
        "metal_hi": (220, 242, 255, 255),
        "metal_deep": (18, 36, 62, 255),
        "gem_mid": (92, 232, 255, 255),
        "tassel_c0": (245, 254, 255),
        "tassel_c1": (45, 210, 255),
        "tassel_s0": (175, 246, 255),
        "tassel_s1": (22, 155, 238),
        "link_arc_a": (240, 253, 255),
        "link_arc_b": (65, 222, 255),
        "ring_a": (28, 188, 252),
        "ring_b": (235, 253, 255),
        "mote_gold": (245, 254, 255),
        "mote_main": (148, 240, 255),
    },
    "xuanyuan": {
        "name": "轩辕金龙剑",
        "en": "Xuanyuan Gold",
        "aura_outer": (255, 192, 28, 138),
        "aura_inner": (255, 236, 118, 225),
        "edge_hi": (255, 254, 236, 255),
        "lit_mid": (255, 222, 92, 255),
        "shd_mid": (188, 124, 18, 255),
        "rim": (46, 24, 4, 255),
        "metal_hi": (255, 232, 132, 255),
        "metal_deep": (52, 24, 4, 255),
        "gem_mid": (255, 228, 92, 255),
        "tassel_c0": (255, 254, 232),
        "tassel_c1": (255, 192, 36),
        "tassel_s0": (255, 238, 145),
        "tassel_s1": (228, 138, 18),
        "link_arc_a": (255, 252, 215),
        "link_arc_b": (255, 188, 36),
        "ring_a": (248, 186, 28),
        "ring_b": (255, 253, 224),
        "mote_gold": (255, 252, 208),
        "mote_main": (255, 218, 98),
    },
}

STYLE_ORDER = ["qingming", "chixiao", "zidian", "shuanghua", "xuanyuan"]


def lerp(a, b, t):
    return a + (b - a) * t


def lerp_color(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(round(lerp(a, b, t))) for a, b in zip(c1, c2))


def clamp(v, lo, hi):
    return max(lo, min(hi, v))


def make_sword_transform(tip_x, tip_y, length, angle_deg):
    rad = math.radians(angle_deg)
    ux, uy = math.cos(rad), math.sin(rad)
    vx, vy = uy, -ux

    def pt(u, v):
        return (
            tip_x + (u * ux + v * vx) * length,
            tip_y + (u * uy + v * vy) * length,
        )

    return pt


def add_glow_layer(canvas, layer, radius, strength=1.0):
    blurred = layer.filter(ImageFilter.GaussianBlur(radius=radius))
    if strength != 1.0:
        r, g, b, a = blurred.split()
        a = a.point(lambda p: int(clamp(p * strength, 0, 255)))
        blurred = Image.merge("RGBA", (r, g, b, a))
    return Image.alpha_composite(canvas, blurred)


def draw_four_point_star(draw, cx, cy, r_outer, r_inner, color, angle_offset=0.0):
    pts = []
    for i in range(8):
        ang = angle_offset + i * math.pi / 4.0
        r = r_outer if i % 2 == 0 else r_inner
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    draw.polygon(pts, fill=color)


@lru_cache(maxsize=None)
def cursor_model(style_key, k):
    return sword_model.build(style_key, k, CURSOR_HALF_WIDTH * k)


def draw_sword_body(img, style_key, tip_x, tip_y, length, angle_deg, phase, mode, scale_width, wave_u):
    """Render the 3D sword upright, then place it with its tip exactly on (tip_x, tip_y)."""
    ux, uy = math.cos(math.radians(angle_deg)), math.sin(math.radians(angle_deg))
    vx, vy = uy, -ux
    is_link = (mode == "link")

    # The light stays overhead on screen no matter where the sword points.
    lx, ly = 0.10, -1.0
    light = (lx * vx + ly * vy, lx * ux + ly * uy)
    # A slow sway around the sword's own axis moves the reflections along the blade.
    roll = (20.0 if is_link else 13.0) * math.sin(phase * 2.0 * math.pi)

    k = CURSOR_WIDTH * scale_width
    hw = CURSOR_HALF_WIDTH * k
    scale = length * 0.965
    height = int(round(scale * (sword_model.U1 - sword_model.U0)))
    col, cov, emis = sword_model.render(cursor_model(style_key, k), style_key, height, hw, roll, light=light, ss=1, wave=wave_u)
    body = sword_model.to_image(
        col, cov, emis, style_key,
        aura=0.85 if is_link else 0.55,
        bloom=0.75 if is_link else 0.45,
        outline=0.85, outline_r=0.0045,
        aura_color=(255, 60, 78) if mode == "no" else None,
    )
    ox, oy = body.width / 2.0, -sword_model.U0 * scale
    inverse = (vx, vy, ox - vx * tip_x - vy * tip_y, ux, uy, oy - ux * tip_x - uy * tip_y)
    return Image.alpha_composite(img, body.transform(img.size, Image.Transform.AFFINE, inverse, Image.Resampling.BICUBIC))


def draw_legendary_sword(
    img,
    style_key,
    tip_x,
    tip_y,
    length,
    angle_deg=44.0,
    phase=0.0,
    mode="normal",
    scale_width=1.0,
):
    st = SWORD_STYLES[style_key]
    S = img.size[0]
    pt = make_sword_transform(tip_x, tip_y, length, angle_deg)
    is_mini = (mode == "mini")
    is_link = (mode == "link")
    wave_u = 0.68 - ((phase * 1.15) % 1.0) * 0.74

    # --- LAYER 1: Silky 3-Strand Qi Tassel ---
    if not is_mini:
        tassel_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        td = ImageDraw.Draw(tassel_layer)
        strands = [
            (-1.0, 0.042, 0.013, st["tassel_s0"], st["tassel_s1"], 212),
            (0.0,  0.000, 0.018, st["tassel_c0"], st["tassel_c1"], 245),
            (1.0,  0.042, 0.013, st["tassel_s0"], st["tassel_s1"], 212),
        ]
        for sgn, spread_m, base_w, c0, c1, max_a in strands:
            pts_r = []
            for i in range(20):
                t = i / 19.0
                u = 0.935 + t * 0.140
                freq = 7.0 if style_key == "zidian" else (6.0 if style_key == "chixiao" else 5.0)
                wave = math.sin(t * freq - phase * 2.0 * math.pi + sgn * 1.15) * 0.021 * (0.2 + t)
                sp = sgn * (0.006 + t * spread_m)
                pts_r.append(pt(u, sp + wave))
            for i in range(len(pts_r) - 1):
                t = i / (len(pts_r) - 1)
                al = int(((1.0 - t) ** 1.1) * (max_a if is_link else int(max_a * 0.94)))
                col = lerp_color(c0, c1, t) + (al,)
                wpx = max(1, int(length * base_w * (1.0 - t * 0.72)))
                td.line([pts_r[i], pts_r[i + 1]], fill=col, width=wpx)
                if sgn == 0 and t < 0.75:
                    td.line([pts_r[i], pts_r[i + 1]], fill=(250, 254, 255, int(al * 0.85)), width=max(1, wpx // 3))
        img = add_glow_layer(img, tassel_layer, radius=max(1.5, length * 0.016), strength=0.92)
        img = Image.alpha_composite(img, tassel_layer)

    # --- LAYER 2: 3D sword ---
    img = draw_sword_body(img, style_key, tip_x, tip_y, length, angle_deg, phase, mode, scale_width, wave_u)

    # --- LAYER 3: Animated Elemental Sparkles, Lightning/Flame Arcs & Spirit Motes ---
    spark_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(spark_layer)

    # Style-specific animated blade effect (even in normal mode for Zidian lightning / Chixiao flame!)
    if not is_mini and (is_link or style_key == "zidian"):
        for sign in (-1, 1):
            arc_pts = []
            n_arc = 18 if style_key == "zidian" else 22
            for i in range(n_arc):
                t = i / float(n_arc - 1)
                uu = 0.07 + t * 0.56
                if style_key == "zidian":
                    # Crisp crackling jagged lightning arc!
                    jag = (((i * 7 + int(phase * 12) * 3) % 5) - 2) * 0.012
                    vv = sign * (0.052 * scale_width + 0.022 + jag)
                else:
                    vv = sign * (0.052 * scale_width + 0.022 + 0.020 * math.sin(t * 10.0 - phase * 2.0 * math.pi))
                arc_pts.append(pt(uu, vv))
            for i in range(len(arc_pts) - 1):
                t = i / float(len(arc_pts) - 1)
                al = int(math.sin(t * math.pi) * (235 if is_link else 175))
                col = lerp_color(st["link_arc_a"], st["link_arc_b"], t) + (al,)
                sd.line([arc_pts[i], arc_pts[i + 1]], fill=col, width=max(1, int(length * (0.0072 if is_link else 0.0055))))

    # Unclipped needle-tip star glint
    tip_wave = math.exp(-((max(0.0, wave_u) / 0.10) ** 2))
    tip_intensity = (0.88 + 0.12 * math.sin(phase * 4.0 * math.pi)) if is_link else (0.35 + 0.65 * tip_wave)
    if not is_mini:
        tx, ty = pt(0.004, 0.0)
        r_out = length * (0.048 if is_link else 0.038) * tip_intensity
        r_in = r_out * 0.20
        draw_four_point_star(
            sd, tx, ty, r_out, r_in,
            (252, 255, 254, int(clamp(245 * tip_intensity, 0, 255))),
            angle_offset=math.radians(angle_deg) + phase * 0.4,
        )

    if not is_mini:
        mote_specs = [
            (0.22, 0.112, 0.00, 0.015, False),
            (0.45, -0.122, 0.33, 0.014, True),
            (0.16, -0.095, 0.67, 0.012, False),
            (0.79, 0.132, 0.50, 0.013, True),
        ]
        if is_link:
            mote_specs.extend([(0.34, 0.140, 0.18, 0.017, True), (0.56, -0.150, 0.82, 0.016, False)])
        for mu, mv, moff, msz, is_gold in mote_specs:
            t = (phase + moff) % 1.0
            u_cur = mu + t * 0.10
            v_cur = mv + math.sin(t * 2.0 * math.pi) * 0.018
            alpha = int(math.sin(t * math.pi) * (245 if is_link else 205))
            if alpha > 8:
                mx, my = pt(u_cur, v_cur)
                mr = length * msz * (0.62 + 0.48 * math.sin(t * math.pi))
                mcol = (st["mote_gold"] if is_gold else st["mote_main"]) + (alpha,)
                draw_four_point_star(sd, mx, my, mr * 1.45, mr * 0.34, mcol, angle_offset=t * 1.6)

    img = add_glow_layer(img, spark_layer, radius=max(1.5, length * 0.013), strength=0.88)
    img = Image.alpha_composite(img, spark_layer)
    return img


def render_normal_frame(style_key, phase, mode="normal", canvas_size=MASTER_SIZE):
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    tip = canvas_size * 0.048
    length = canvas_size * 1.105
    img = draw_legendary_sword(img, style_key, tip, tip, length, angle_deg=44.0, phase=phase, mode=mode)
    return img, (0.048, 0.048)


def render_working_frame(style_key, phase, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    tip = canvas_size * 0.048
    img = draw_legendary_sword(img, style_key, tip, tip, canvas_size * 1.03, angle_deg=43.0, phase=phase, mode="normal")

    cx, cy = canvas_size * 0.77, canvas_size * 0.24
    r = canvas_size * 0.145
    ring_layer = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring_layer)
    rd.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(st["rim"][0], st["rim"][1], st["rim"][2], 155), width=int(canvas_size * 0.030))

    n_seg = 24
    base_ang = phase * 2.0 * math.pi
    for k in range(2):
        start_a = base_ang + k * math.pi
        for i in range(n_seg):
            t = i / float(n_seg)
            a0 = start_a + t * math.pi * 0.78
            a1 = start_a + (t + 1.0 / n_seg) * math.pi * 0.78
            p0 = (cx + math.cos(a0) * r, cy + math.sin(a0) * r)
            p1 = (cx + math.cos(a1) * r, cy + math.sin(a1) * r)
            alpha = int((0.28 + 0.72 * (t ** 1.15)) * 255)
            col = lerp_color(st["ring_a"], st["ring_b"], t) + (alpha,)
            rd.line([p0, p1], fill=col, width=max(2, int(canvas_size * (0.013 + 0.016 * t))))
        ha = start_a + math.pi * 0.78
        draw_four_point_star(rd, cx + math.cos(ha) * r, cy + math.sin(ha) * r, canvas_size * 0.046, canvas_size * 0.013, (252, 255, 254, 255), ha)

    img = add_glow_layer(img, ring_layer, radius=canvas_size * 0.020, strength=0.95)
    img = Image.alpha_composite(img, ring_layer)
    return img, (0.048, 0.048)


def render_busy_frame(style_key, phase, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    cx, cy = canvas_size * 0.5, canvas_size * 0.5
    orbit_r = canvas_size * 0.345

    ring_layer = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring_layer)
    base_ang = phase * 2.0 * math.pi

    bb = (cx - orbit_r, cy - orbit_r, cx + orbit_r, cy + orbit_r)
    rd.ellipse(bb, outline=(st["rim"][0], st["rim"][1], st["rim"][2], 155), width=int(canvas_size * 0.028))

    inner_r = canvas_size * 0.165
    oct_a = -base_ang * 0.5
    oct_pts = [(cx + math.cos(oct_a + k * math.pi / 4.0) * inner_r, cy + math.sin(oct_a + k * math.pi / 4.0) * inner_r) for k in range(8)]
    rd.polygon(oct_pts, outline=(st["rim"][0], st["rim"][1], st["rim"][2], 170), width=int(canvas_size * 0.016))
    rd.polygon(oct_pts, outline=(st["ring_a"][0], st["ring_a"][1], st["ring_a"][2], 215), width=int(canvas_size * 0.007))
    for vx, vy in oct_pts:
        vr = canvas_size * 0.012
        rd.ellipse((vx - vr, vy - vr, vx + vr, vy + vr), fill=st["metal_hi"])

    for k in range(3):
        head_a = base_ang + k * (2.0 * math.pi / 3.0) - 0.10
        segs = 24
        arc_span = 1.78
        for i in range(segs):
            t = i / float(segs)
            a0 = head_a - arc_span * (1.0 - t)
            a1 = head_a - arc_span * (1.0 - (i + 1) / float(segs))
            p0 = (cx + math.cos(a0) * orbit_r, cy + math.sin(a0) * orbit_r)
            p1 = (cx + math.cos(a1) * orbit_r, cy + math.sin(a1) * orbit_r)
            alpha = int((t ** 1.3) * 245)
            col = lerp_color(st["ring_a"], st["ring_b"], t) + (alpha,)
            rd.line([p0, p1], fill=col, width=max(2, int(canvas_size * (0.010 + 0.024 * t))))

    core_r = canvas_size * 0.068
    rd.ellipse((cx - core_r, cy - core_r, cx + core_r, cy + core_r), outline=(st["rim"][0], st["rim"][1], st["rim"][2], 175), width=int(canvas_size * 0.016))
    rd.ellipse((cx - core_r, cy - core_r, cx + core_r, cy + core_r), outline=(st["ring_a"][0], st["ring_a"][1], st["ring_a"][2], 235), width=int(canvas_size * 0.008))
    draw_four_point_star(rd, cx, cy, canvas_size * 0.078, canvas_size * 0.020, (248, 253, 255, 248), -base_ang * 1.5)

    img = add_glow_layer(img, ring_layer, radius=canvas_size * 0.022, strength=0.95)
    img = Image.alpha_composite(img, ring_layer)

    for k in range(3):
        ang = base_ang + k * (2.0 * math.pi / 3.0)
        tip_ang = ang + 0.38
        tx = cx + math.cos(tip_ang) * orbit_r
        ty = cy + math.sin(tip_ang) * orbit_r
        back_deg = math.degrees(ang - math.pi / 2.0)
        img = draw_legendary_sword(img, style_key, tx, ty, canvas_size * 0.39, angle_deg=back_deg, phase=(phase + k / 3.0) % 1.0, mode="mini", scale_width=1.22)

    return img, (0.5, 0.5)


def render_ibeam(style_key, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    cx = canvas_size * 0.5
    top_y, bot_y = canvas_size * 0.09, canvas_size * 0.91

    glow = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.line([(cx, top_y), (cx, bot_y)], fill=st["aura_inner"], width=int(canvas_size * 0.044))
    img = add_glow_layer(img, glow, radius=canvas_size * 0.022, strength=0.88)

    body = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    bd.line([(cx, top_y - canvas_size * 0.02), (cx, bot_y + canvas_size * 0.02)], fill=st["rim"], width=int(canvas_size * 0.044))
    for y_end, sgn in ((top_y, 1), (bot_y, -1)):
        bd.polygon([
            (cx - canvas_size * 0.145, y_end - sgn * canvas_size * 0.022),
            (cx, y_end + sgn * canvas_size * 0.032),
            (cx + canvas_size * 0.145, y_end - sgn * canvas_size * 0.022),
            (cx + canvas_size * 0.11, y_end + sgn * canvas_size * 0.028),
            (cx, y_end + sgn * canvas_size * 0.056),
            (cx - canvas_size * 0.11, y_end + sgn * canvas_size * 0.028),
        ], fill=st["metal_deep"])
        bd.polygon([
            (cx - canvas_size * 0.125, y_end - sgn * canvas_size * 0.008),
            (cx, y_end + sgn * canvas_size * 0.036),
            (cx + canvas_size * 0.125, y_end - sgn * canvas_size * 0.008),
            (cx, y_end + sgn * canvas_size * 0.014),
        ], fill=st["metal_hi"])
    bd.line([(cx, top_y), (cx, bot_y)], fill=st["lit_mid"], width=int(canvas_size * 0.025))
    bd.line([(cx, top_y), (cx, bot_y)], fill=st["edge_hi"], width=int(canvas_size * 0.011))
    cy = canvas_size * 0.5
    dr = canvas_size * 0.036
    bd.polygon([(cx, cy - dr), (cx + dr * 0.72, cy), (cx, cy + dr), (cx - dr * 0.72, cy)], fill=st["metal_deep"])
    dr2 = canvas_size * 0.026
    bd.polygon([(cx, cy - dr2), (cx + dr2 * 0.72, cy), (cx, cy + dr2), (cx - dr2 * 0.72, cy)], fill=st["metal_hi"])
    img = Image.alpha_composite(img, body)
    return img, (0.5, 0.5)


def render_crosshair(style_key, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    cx = cy = canvas_size * 0.5
    glow = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    r_ring = canvas_size * 0.24
    gd.ellipse((cx - r_ring, cy - r_ring, cx + r_ring, cy + r_ring), outline=st["aura_inner"], width=int(canvas_size * 0.022))
    img = add_glow_layer(img, glow, radius=canvas_size * 0.020, strength=0.9)

    body = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    bd.ellipse((cx - r_ring, cy - r_ring, cx + r_ring, cy + r_ring), outline=st["rim"], width=int(canvas_size * 0.024))
    bd.ellipse((cx - r_ring, cy - r_ring, cx + r_ring, cy + r_ring), outline=st["lit_mid"], width=int(canvas_size * 0.010))
    for k in range(4):
        ang = k * math.pi / 2.0
        ux, uy = math.cos(ang), math.sin(ang)
        vx, vy = -uy, ux
        p_in = (cx + ux * canvas_size * 0.085, cy + uy * canvas_size * 0.085)
        p_out = (cx + ux * canvas_size * 0.44, cy + uy * canvas_size * 0.44)
        p_m1 = (cx + ux * canvas_size * 0.34 + vx * canvas_size * 0.048, cy + uy * canvas_size * 0.34 + vy * canvas_size * 0.048)
        p_m2 = (cx + ux * canvas_size * 0.34 - vx * canvas_size * 0.048, cy + uy * canvas_size * 0.34 - vy * canvas_size * 0.048)
        bd.polygon([p_in, p_m1, p_out, p_m2], fill=st["rim"])
        p_in2 = (cx + ux * canvas_size * 0.11, cy + uy * canvas_size * 0.11)
        p_out2 = (cx + ux * canvas_size * 0.41, cy + uy * canvas_size * 0.41)
        p_m1b = (cx + ux * canvas_size * 0.335 + vx * canvas_size * 0.030, cy + uy * canvas_size * 0.335 + vy * canvas_size * 0.030)
        p_m2b = (cx + ux * canvas_size * 0.335 - vx * canvas_size * 0.030, cy + uy * canvas_size * 0.335 - vy * canvas_size * 0.030)
        bd.polygon([p_in2, p_m1b, p_out2], fill=st["lit_mid"])
        bd.polygon([p_in2, p_out2, p_m2b], fill=st["shd_mid"])
        bd.line([p_in2, p_out2], fill=st["edge_hi"], width=max(2, int(canvas_size * 0.009)))
    pr = canvas_size * 0.022
    bd.ellipse((cx - pr, cy - pr, cx + pr, cy + pr), fill=(255, 255, 255, 255), outline=st["rim"], width=max(3, int(canvas_size * 0.008)))
    img = Image.alpha_composite(img, body)
    return img, (0.5, 0.5)


def render_resize_blades(style_key, angles_deg, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    cx = cy = canvas_size * 0.5
    glow = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    body = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)

    reach = canvas_size * (0.44 if len(angles_deg) == 2 else 0.43)
    shaft_w = canvas_size * (0.040 if len(angles_deg) == 2 else 0.034)
    head_w = canvas_size * (0.122 if len(angles_deg) == 2 else 0.104)
    head_base = canvas_size * (0.245 if len(angles_deg) == 2 else 0.255)

    for ang_d in angles_deg:
        rad = math.radians(ang_d)
        ux, uy = math.cos(rad), math.sin(rad)
        vx, vy = -uy, ux

        def q(u, v):
            return (cx + ux * u + vx * v, cy + uy * u + vy * v)

        gd.polygon([q(0, shaft_w * 1.4), q(head_base, head_w * 1.25), q(reach * 1.05, 0), q(head_base, -head_w * 1.25), q(0, -shaft_w * 1.4)], fill=st["aura_outer"])
        pad = canvas_size * 0.020
        bd.polygon([
            q(0, shaft_w + pad), q(head_base - pad * 0.6, shaft_w + pad),
            q(head_base - pad, head_w + pad), q(reach + pad, 0),
            q(head_base - pad, -(head_w + pad)), q(head_base - pad * 0.6, -(shaft_w + pad)), q(0, -(shaft_w + pad)),
        ], fill=st["rim"])
        bd.polygon([q(0, 0), q(0, shaft_w), q(head_base, shaft_w), q(head_base, head_w), q(reach, 0)], fill=st["lit_mid"])
        bd.polygon([q(0, 0), q(0, -shaft_w), q(head_base, -shaft_w), q(head_base, -head_w), q(reach, 0)], fill=st["shd_mid"])
        bd.line([q(0, 0), q(reach * 0.94, 0)], fill=st["edge_hi"], width=max(2, int(canvas_size * 0.013)))

    hr = canvas_size * 0.088
    bd.polygon([(cx, cy - hr), (cx + hr, cy), (cx, cy + hr), (cx - hr, cy)], fill=st["metal_deep"])
    hr2 = canvas_size * 0.068
    bd.polygon([(cx, cy - hr2), (cx + hr2, cy), (cx, cy + hr2), (cx - hr2, cy)], fill=st["metal_hi"])
    hr3 = canvas_size * 0.034
    bd.ellipse((cx - hr3, cy - hr3, cx + hr3, cy + hr3), fill=st["gem_mid"])
    img = add_glow_layer(img, glow, radius=canvas_size * 0.022, strength=0.85)
    img = Image.alpha_composite(img, body)
    return img, (0.5, 0.5)


def render_up_arrow(style_key, canvas_size=MASTER_SIZE):
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    img = draw_legendary_sword(img, style_key, canvas_size * 0.5, canvas_size * 0.04, canvas_size * 0.88, angle_deg=90.0, phase=0.25, mode="normal", scale_width=1.08)
    return img, (0.5, 0.04)


def render_no_cursor(style_key, canvas_size=MASTER_SIZE):
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    cx = cy = canvas_size * 0.5
    img = draw_legendary_sword(img, style_key, canvas_size * 0.19, canvas_size * 0.19, canvas_size * 0.68, angle_deg=45.0, phase=0.0, mode="no", scale_width=1.04)
    overlay = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    r = canvas_size * 0.35
    od.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(45, 10, 15, 240), width=int(canvas_size * 0.090))
    od.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(255, 78, 92, 248), width=int(canvas_size * 0.048))
    d = r * 0.68
    od.line([(cx + d, cy - d), (cx - d, cy + d)], fill=(45, 10, 15, 240), width=int(canvas_size * 0.088))
    od.line([(cx + d, cy - d), (cx - d, cy + d)], fill=(255, 88, 100, 248), width=int(canvas_size * 0.045))
    img = add_glow_layer(img, overlay, radius=canvas_size * 0.016, strength=0.58)
    img = Image.alpha_composite(img, overlay)
    return img, (0.5, 0.5)


def render_help_frame(style_key, phase, canvas_size=MASTER_SIZE):
    st = SWORD_STYLES[style_key]
    img = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    tip = canvas_size * 0.048
    img = draw_legendary_sword(img, style_key, tip, tip, canvas_size * 1.03, angle_deg=43.0, phase=phase, mode="normal")

    cx, cy = canvas_size * 0.77, canvas_size * 0.25
    badge = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    bd = ImageDraw.Draw(badge)
    r = canvas_size * 0.145
    bd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(st["rim"][0], st["rim"][1], st["rim"][2], 238), outline=st["lit_mid"], width=int(canvas_size * 0.018))
    ar = canvas_size * 0.055
    bd.arc((cx - ar, cy - ar * 1.55, cx + ar, cy + ar * 0.35), start=190, end=50, fill=(255, 248, 200, 255), width=int(canvas_size * 0.025))
    bd.line([(cx + ar * 0.45, cy - ar * 0.2), (cx, cy + ar * 0.45)], fill=(255, 248, 200, 255), width=int(canvas_size * 0.023))
    bd.line([(cx, cy + ar * 0.42), (cx, cy + ar * 0.85)], fill=(255, 248, 200, 255), width=int(canvas_size * 0.023))
    dr = canvas_size * 0.018
    bd.ellipse((cx - dr, cy + ar * 1.32 - dr, cx + dr, cy + ar * 1.32 + dr), fill=(255, 248, 200, 255))
    img = add_glow_layer(img, badge, radius=canvas_size * 0.015, strength=0.72)
    img = Image.alpha_composite(img, badge)
    return img, (0.048, 0.048)


def image_to_dib_cursor_entry(img_rgba):
    w, h = img_rgba.size
    rgba = img_rgba.tobytes("raw", "RGBA")
    row_stride = w * 4
    bgra_rows = []
    for y in range(h - 1, -1, -1):
        row = bytearray(row_stride)
        base = y * row_stride
        for x in range(w):
            i = base + x * 4
            j = x * 4
            row[j] = rgba[i + 2]
            row[j + 1] = rgba[i + 1]
            row[j + 2] = rgba[i]
            row[j + 3] = rgba[i + 3]
        bgra_rows.append(bytes(row))
    xor_data = b"".join(bgra_rows)

    and_row_bytes = ((w + 31) // 32) * 4
    and_rows = []
    for y in range(h - 1, -1, -1):
        row = bytearray(and_row_bytes)
        base = y * row_stride
        for x in range(w):
            if rgba[base + x * 4 + 3] == 0:
                row[x // 8] |= 1 << (7 - (x % 8))
        and_rows.append(bytes(row))
    and_data = b"".join(and_rows)

    bih = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, len(xor_data) + len(and_data), 0, 0, 0, 0)
    return bih + xor_data + and_data


def build_cur_bytes(master_img, hotspot_norm, sizes, is_icon=False):
    entries, payloads = [], []
    hx_n, hy_n = hotspot_norm
    for sz in sizes:
        resized = master_img.resize((sz, sz), Image.Resampling.LANCZOS)
        dib = image_to_dib_cursor_entry(resized)
        hx = int(round(hx_n * (sz - 1)))
        hy = int(round(hy_n * (sz - 1)))
        entries.append((sz, hx, hy, len(dib)))
        payloads.append(dib)

    header = struct.pack("<HHH", 0, 1 if is_icon else 2, len(entries))
    offset = 6 + 16 * len(entries)
    dir_bytes = bytearray()
    for sz, hx, hy, length in entries:
        wb = 0 if sz == 256 else sz
        hb = 0 if sz == 256 else sz
        if is_icon:
            dir_bytes += struct.pack("<BBBBHHII", wb, hb, 0, 0, 1, 32, length, offset)
        else:
            dir_bytes += struct.pack("<BBBBHHII", wb, hb, 0, 0, hx, hy, length, offset)
        offset += length
    return header + bytes(dir_bytes) + b"".join(payloads)


def build_ani_bytes(frame_cur_blobs, jiffies=4):
    n = len(frame_cur_blobs)
    anih_payload = struct.pack("<9I", 36, n, n, 0, 0, 32, 1, jiffies, 1)
    anih_chunk = b"anih" + struct.pack("<I", len(anih_payload)) + anih_payload
    icon_chunks = bytearray()
    for blob in frame_cur_blobs:
        icon_chunks += b"icon" + struct.pack("<I", len(blob)) + blob
        if len(blob) % 2 == 1:
            icon_chunks += b"\x00"
    fram_list = b"LIST" + struct.pack("<I", 4 + len(icon_chunks)) + b"fram" + bytes(icon_chunks)
    riff_body = b"ACON" + anih_chunk + fram_list
    return b"RIFF" + struct.pack("<I", len(riff_body)) + riff_body


def generate_one_style(style_key):
    out_dir = os.path.join(CURSORS_ROOT, style_key)
    os.makedirs(out_dir, exist_ok=True)

    def save_cur(fn, img, hs, sizes=CUR_SIZES, is_icon=False):
        with open(os.path.join(out_dir, fn), "wb") as f:
            f.write(build_cur_bytes(img, hs, sizes=sizes, is_icon=is_icon))

    large_dir = os.path.join(LARGE_ROOT, style_key)
    os.makedirs(large_dir, exist_ok=True)

    def save_ani(fn, render_fn, n_frames, jiffies):
        blobs, large_blobs = [], []
        mid_img = None
        for i in range(n_frames):
            img, hs = render_fn(i / float(n_frames))
            blobs.append(build_cur_bytes(img, hs, sizes=[ANI_SIZE]))
            large_blobs.append(build_cur_bytes(img, hs, sizes=[LARGE_ANI_SIZE]))
            if i == n_frames // 3:
                mid_img = img
        with open(os.path.join(out_dir, fn), "wb") as f:
            f.write(build_ani_bytes(blobs, jiffies=jiffies))
        with open(os.path.join(large_dir, fn), "wb") as f:
            f.write(build_ani_bytes(large_blobs, jiffies=jiffies))
        return mid_img

    norm_img = save_ani("normal.ani", lambda p: render_normal_frame(style_key, p, "normal"), 12, 4)
    link_img = save_ani("link.ani", lambda p: render_normal_frame(style_key, p, "link"), 10, 3)
    busy_img = save_ani("busy.ani", lambda p: render_busy_frame(style_key, p), 14, 3)
    save_ani("working.ani", lambda p: render_working_frame(style_key, p), 10, 3)
    save_ani("help.ani", lambda p: render_help_frame(style_key, p), 8, 4)

    for fn, fn_render in [
        ("ibeam.cur", lambda: render_ibeam(style_key)),
        ("cross.cur", lambda: render_crosshair(style_key)),
        ("ns.cur", lambda: render_resize_blades(style_key, [90, 270])),
        ("we.cur", lambda: render_resize_blades(style_key, [0, 180])),
        ("nwse.cur", lambda: render_resize_blades(style_key, [45, 225])),
        ("nesw.cur", lambda: render_resize_blades(style_key, [135, 315])),
        ("move.cur", lambda: render_resize_blades(style_key, [0, 90, 180, 270])),
        ("up.cur", lambda: render_up_arrow(style_key)),
        ("no.cur", lambda: render_no_cursor(style_key)),
    ]:
        img, hs = fn_render()
        save_cur(fn, img, hs)

    # App/Tray icon (.ico)
    save_cur("sword.ico", norm_img, (0.5, 0.5), sizes=[16, 24, 32, 48, 64, 96], is_icon=True)
    # Also save 160x160 diagonal preview PNG for trail preview / UI
    norm_img.resize((160, 160), Image.Resampling.LANCZOS).save(os.path.join(out_dir, "cursor_160.png"))
    link_img.resize((256, 256), Image.Resampling.LANCZOS).save(os.path.join(out_dir, "preview_link.png"))
    busy_img.resize((192, 192), Image.Resampling.LANCZOS).save(os.path.join(out_dir, "preview_busy.png"))

    return style_key


def build_gallery_preview():
    W, H = 1520, 860
    sheet = Image.new("RGBA", (W, H), (12, 15, 22, 255))
    d = ImageDraw.Draw(sheet)

    # Dark showcase top (0..540)
    d.rectangle((0, 0, W, 540), fill=(13, 16, 23, 255))
    for x in range(0, W, 32):
        d.line([(x, 0), (x, 540)], fill=(22, 28, 38, 255), width=1)
    for y in range(0, 540, 32):
        d.line([(0, y), (W, y)], fill=(22, 28, 38, 255), width=1)

    # Light showcase bottom (540..860) — actual 160px 2x size on pure white!
    d.rectangle((0, 540, W, H), fill=(248, 251, 254, 255))
    d.line([(0, 540), (W, 540)], fill=(0, 230, 150, 255), width=3)

    col_w = W // 5
    for idx, key in enumerate(STYLE_ORDER):
        st = SWORD_STYLES[key]
        x_center = idx * col_w + col_w // 2
        sdir = os.path.join(CURSORS_ROOT, key)

        # Awakened 256px close-up on dark
        link_p = Image.open(os.path.join(sdir, "preview_link.png"))
        sheet.alpha_composite(link_p, (x_center - 128, 18))

        # Busy sword array 160px on dark
        busy_p = Image.open(os.path.join(sdir, "preview_busy.png")).resize((150, 150), Image.Resampling.LANCZOS)
        sheet.alpha_composite(busy_p, (x_center - 75, 312))

        d.text((x_center - 82, 282), f"{st['en']} ({key})", fill=(230, 245, 255, 255))
        d.text((x_center - 68, 474), "Sword Array (Busy)", fill=(165, 190, 210, 255))

        # Exact 1:1 native 160x160 2x cursor on pure white background!
        c160 = Image.open(os.path.join(sdir, "cursor_160.png"))
        sheet.alpha_composite(c160, (x_center - 80, 588))
        d.text((x_center - 72, 766), f"{st['en']} (160px 2x)", fill=(24, 34, 42, 255))

    out_path = os.path.join(PREVIEW_DIR, "swords_gallery.png")
    sheet.save(out_path)
    print(f"Gallery saved to {out_path}")


def main():
    print("Forging 5 Legendary Xianxia Flying Sword Suites (.ani and .cur up to 256px)...")
    with ProcessPoolExecutor(max_workers=min(5, os.cpu_count() or 4)) as ex:
        for style_key in ex.map(generate_one_style, STYLE_ORDER):
            print(f"  [DONE] {style_key} ({SWORD_STYLES[style_key]['name']})")
    build_gallery_preview()
    print("All 5 legendary sword suites forged successfully!")


if __name__ == "__main__":
    main()
