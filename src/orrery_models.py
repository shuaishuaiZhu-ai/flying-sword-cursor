"""Bake 20 textures in effects/ with python3 src/orrery_models.py.

Use Blender 4.5, NumPy, Pillow and a CJK font supported by sword_model.
Set BLENDER for a custom executable. ARRAY_THREADS defaults to the CPU count.

Keep these layouts in sync with HeavenFinale.cs.

orrery.png is a 2048x512 RGBA atlas of bronze rings.
orrery_glyph.png and orrery_spec.png are matching L masks for inscriptions and glints.
Each strip spans half a turn. Inner and Outer set the ring radii.
RowStart and RowEnd select faces at rows 0:160, 160:256, 256:336 and 432:480.
BronzeArc uses 336:384 for outer walls and 384:432 for inner walls.
The fracture strip at 480:512 repeats every 512 pixels.

shell.png is a 1024x320 RGB atlas of armour plates.
shell_hot.png is the matching L mask for hot edges and cracks.
StarShell maps three hexagons and one pentagon to four 256x256 cells.
The first corner points up. The UV radius is 121.5 pixels.
Shell samples the bottom 64 rows for walls at v = 0.806 to 0.994.

seal.png is a 2048x384 L mask for one half turn of the sword seal.
SealArc uses 16 runes per half turn. The design spans radii 1.00 to 0.70.
barrier.png is a 1024x1024 L mask. Shield places the rim at radius 0.96.

Each of the five sword themes has two images.
belly_<key>.jpg is a 1024x2048 RGB blade tile.
belly_<key>_glow.png is its 512x1024 L mask for glowing seams.
Blade and Temper repeat both every 0.154 sword lengths from 0.728.

rubble.png is a 1024x1024 RGBA atlas of tumbling fragments.
rubble_hot.png is the matching L mask for molten cuts.
Chips uses an 8x8 grid of 128x128 cells with 16 frames per fragment.
wreck.png holds two 1024x768 RGBA arcs side by side in 2048x768.
Wreckage uses a 2x1 grid. BrokenEnds samples the right arc.
"""
import math
import os
import subprocess
import sys
import tempfile
from pathlib import Path

os.environ["OPENBLAS_NUM_THREADS"] = "1"
sys.dont_write_bytecode = True
import numpy as np

HERE = Path(__file__).resolve()
EFFECTS = HERE.parents[1] / "effects"
TAU = math.tau
GRAY = np.array([.2126, .7152, .0722], np.float32)
sys.path.insert(0, str(HERE.parent))
if "bpy" in sys.modules:
    import bpy
    import array_models as model
else:
    from PIL import Image, ImageDraw, ImageFilter
    from sword_model import STYLES, cjk_font, sstep


def cycles(job):
    log = WORK / (job + ".log")
    threads = str(max(1, int(os.environ.get("ARRAY_THREADS") or os.cpu_count() or 4)))
    env = dict(os.environ, ARRAY_THREADS=threads, OMP_NUM_THREADS="1", TMPDIR=str(WORK),
               XDG_CACHE_HOME=str(WORK), PYTHONDONTWRITEBYTECODE="1")
    with log.open("w") as f:
        p = subprocess.run([os.environ.get("BLENDER") or "blender", "-b", "--factory-startup", "-t", threads,
                            "--python-exit-code", "3", "-P", str(HERE), "--", str(WORK), job],
                           stdout=f, stderr=subprocess.STDOUT, env=env)
    if p.returncode:
        raise RuntimeError(log.read_text())


def pixels(w, h):
    return np.arange(w, dtype="f")[None, :] + .5, np.arange(h, dtype="f")[:, None] + .5


def clip(x):
    return np.clip(x, 0, 1)


def gauss(x, radius):
    return np.exp(-(x / radius) ** 2)


def rgb(x):
    return np.array(x, "f")


def tint(v, color):
    return v[..., None] * rgb(color)


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def quantize(a):
    # Use one dither value per pixel so that dark neutrals stay neutral.
    noise = np.random.default_rng(618).random(a.shape[:2], dtype="f")
    return np.clip(a + (noise[..., None] if a.ndim == 3 else noise), 0, 255).astype("uint8")


def blur(v, r, wrap=None):
    pad = int(4 * r + 3)
    if wrap is not None:
        widths = [(0, 0)] * 2
        widths[wrap] = (pad, pad)
        v = np.pad(v, widths, mode="wrap")
    im = Image.fromarray(np.uint8(255 * clip(v) + .5))
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(r)), "f") / 255
    return a if wrap is None else (a[pad:-pad] if wrap == 0 else a[:, pad:-pad])


def rgba(col, alpha):
    # Propagate the closest covered colour into four transparent texels.
    a = np.uint8(clip(alpha) * 255 + .5)
    # Very low coverage is unstable after filtering premultiplied RGB.
    valid = a >= 22
    col = np.where(valid[..., None], col, 0)
    for _ in range(4):
        for axis in (0, 1):
            for d in (-1, 1):
                put = np.roll(valid, d, axis) & ~valid
                col[put] = np.roll(col, d, axis)[put]
                valid |= put
    return np.dstack((quantize(col), a))


def deliver(name, a, limit):
    path = WORK / name
    if name.endswith(".jpg"):
        quality = 95 if name == "belly_qingming.jpg" else 93
        Image.fromarray(quantize(a)).save(path, quality=quality, subsampling=0, optimize=True)
    else:
        if a.ndim == 2:
            a = quantize(a)
        Image.fromarray(a).save(path, optimize=True)
    size = path.stat().st_size
    print(f"{name} {size:,} bytes", flush=True)
    if size > limit * 1000000:
        raise ValueError(name + " exceeds its budget")
    # Stage the rename on the destination file system.
    with tempfile.NamedTemporaryFile(dir=EFFECTS, prefix="." + name, delete=False) as f:
        f.write(path.read_bytes())
    os.chmod(f.name, 0o644)
    os.replace(f.name, EFFECTS / name)


def camera(sc, position, span):
    cam = bpy.data.cameras.new("camera")
    cam.type = "ORTHO"
    cam.ortho_scale = span
    ob = bpy.data.objects.new("camera", cam)
    ob.location = position
    sc.collection.objects.link(ob)
    sc.camera = ob
    return ob


def lamp(sc, p, color, energy, radius):
    light = bpy.data.lights.new("light", "POINT")
    light.color, light.energy, light.shadow_soft_size = color, energy, radius
    ob = bpy.data.objects.new("light", light)
    ob.location = p
    sc.collection.objects.link(ob)


def sprite(light, w, h):
    a = clip(light[..., 3])
    c = np.maximum(0, light[..., :3]) / np.maximum(.001, a[..., None])
    c = (c * (1 + c * .055) / (1 + c)) ** (1 / 2.2)
    img = Image.fromarray(np.dstack((quantize(255 * c), np.uint8(255 * a + .5))))
    small = np.asarray(img.resize((w, h), Image.Resampling.LANCZOS), "f") / 255
    return small[..., :3], small[..., 3]


# A strip covers pi radians. Heights are in radial texels.
RINGS = ((1.98, 2.55, .17, 160), (1.58, 1.92, .15, 96), (1.27, 1.53, .13, 80),
         (2.685, 2.755, .055, 48))
ROWS = (0, 160, 256, 336, 384, 432, 480, 512)


def noise(w, h, nx, ny, seed, layers=1, fall=.55):
    """Bicubic periodic noise. Pad the lattice so that derivatives tile too."""
    rng = np.random.default_rng(seed)
    v = np.zeros((h, w), "f")
    for k in range(layers):
        a = np.pad(rng.standard_normal((ny, nx)).astype("f"), 3, mode="wrap")
        v += fall**k * np.asarray(Image.fromarray(a).resize((w, h), Image.Resampling.BICUBIC,
                                                            box=(3, 3, nx + 3, ny + 3)))
        nx, ny = nx * 2, ny * 2
    return v


def sample(a, x, y):
    """Bilinear lookup in a repeating texture with pixel centres at n + 0.5."""
    h, w = a.shape[:2]
    xi, yi = np.floor(x - .5).astype("i"), np.floor(y - .5).astype("i")
    u, v = (x - .5 - xi).astype("f"), (y - .5 - yi).astype("f")
    if a.ndim > 2:
        u, v = u[..., None], v[..., None]
    return ((1-v) * ((1-u) * a[yi % h, xi % w] + u * a[yi % h, (xi+1) % w]) +
            v * ((1-u) * a[(yi+1) % h, xi % w] + u * a[(yi+1) % h, (xi+1) % w]))


def repeat(x, step):
    return (x + step / 2) % step - step / 2


def inscription(draw, x, y, text, size, intensity=255):
    font = cjk_font(size)
    if font is None:
        raise RuntimeError("CJK inscriptions require a font from sword_model.cjk_font")
    for i, ch in enumerate(text):
        offset = (i - .5 * (len(text) - 1)) * size
        draw.text((x + offset, y - size * .017), ch, font=font, anchor="mm", fill=intensity)


MANSIONS = "角亢氐房心尾箕斗牛女虛危室壁奎婁胃昴畢觜參井鬼柳星張翼軫"
# Star paths within the 5 by 5 cells of the celestial band.
STARS = ("04 40", "03 11 32 40", "02 10 43 24 02", "00 12 33 44", "04 21 43",
         "00 11 12 22 23 34 44 42 31", "01 13 34 40", "04 12 21 30 41 32 21",
         "00 21 40 33 24 13 00", "00 21 40 24 00", "01 44", "04 20 43", "00 43", "03 40",
         "00 10 20 31 30 41 42 43 34 24 13 14 03 02 01 11 00", "02 20 43", "01 23 40",
         "01 12 21 31 43 24 13", "00 11 22 31 40 22 23 14 04", "03 21 43 03",
         "00 12 04 12 22 32 40 32 44", "00 10 30 40 44 34 14 04 00 10 14 34 30", "00 04 44 40 00",
         "03 14 23 32 41 40 30 20", "03 12 20 31 42 33 24", "01 10 21 32 43 14",
         "04 03 02 01 00 10 11 21 31 30 40 41 42 43 44 34 33 32 22 12 13 14", "01 13 34 40 01")
BRANCHES = "子丑寅卯辰巳午未申酉戌亥"
SOLAR = "大雪冬至小寒大寒立春雨水驚蟄春分清明穀雨立夏小滿芒種夏至小暑大暑立秋處暑白露秋分寒露霜降立冬小雪"
TRIGRAMS = "乾兌離震巽坎艮坤"


def glyphs(index):
    w, h = 2048, ROWS[index+1] - ROWS[index]
    s = 4
    img = Image.new("L", (s*w, s*h))
    ink = ImageDraw.Draw(img)
    if index == 0:
        for i, (name, path) in enumerate(zip(MANSIONS, STARS)):
            xx = (i + .5) * w / 28
            pts = [(int(s*(xx+(int(p[0])-2)*10+1.3*math.sin(int(p)*3+i))),
                    int(s*(58+(int(p[1])-2)*9+1.4*math.cos(int(p)+i)))) for p in path.split()]
            dense = len(pts)>14
            ink.line(pts, fill=157, width=8 if dense else 11, joint="curve")
            for j, (x, y) in enumerate(pts):
                r = 17 if j == 0 else (10 if dense else 12)
                ink.ellipse((x-r, y-r, x+r, y+r), 255)
            inscription(ink, xx*s, 108*s, name, 34*s)
    elif index == 1:
        for i, branch in enumerate(BRANCHES):
            x = (i + .5) * w / 12
            inscription(ink, x*s, 47*s, branch, 38*s)
            for j in (0, 1):
                n = 4*i + 2*j
                for k in (0, 1):
                    inscription(ink, (x - 60 + 120*j)*s, (34+26*k)*s, SOLAR[n+k], 23*s, 178)
    elif index == 2:
        for i, tri in enumerate(TRIGRAMS):
            x = (i+.5) * 256
            for j in range(3):
                y = 39 + (1-j)*12
                segments = [(-38, -7), (7, 38)] if i & (1 << (2-j)) else [(-38, 38)]
                for a, b in segments:
                    ink.rectangle(((x+a)*s, (y-3.4)*s, (x+b)*s, (y+3.4)*s), 237)
            for cx, label in ((x-79,tri), (x+79,"天澤火雷風水山地"[i])):
                letter = Image.new("L", (s*34,s*34))
                inscription(ImageDraw.Draw(letter), 17*s, 17*s, label, 30*s, 183)
                img.paste(letter.resize((s*50,s*34)), (int((cx-25)*s),22*s))
    return np.asarray(img.resize((w, h), Image.Resampling.LANCZOS), "f") / 255


def stud(dx, dy, r):
    d = np.hypot(dx, dy) / r
    return (.75 * np.sqrt(clip(1-d*d)) + .25 * gauss(d-1.32, .16) - .24 * gauss(d-1.04, .14)) * r


def foundry(i):
    """Relief, worn bronze and recessed enamel for a complete band."""
    h = ROWS[i+1] - ROWS[i]
    w = 512 if i == 6 else 2048
    x, y = pixels(w, h)
    glyph = glyphs(i)[:, :w].copy()
    d = np.minimum(y, h-y)
    if i < 3 or i == 5:
        inside, outside, _, _ = RINGS[min(i, 3)]
        aspect = (outside * h / (outside-inside) - y) * math.pi / w
    else:
        aspect = 1
    g = noise(w,h,56,h//20,843+i,5)
    pits = noise(w,h,300,h//5,314+i,3)
    rough = noise(w,h,17,3,8+i,6)
    # Broad dents and short dragged scars break the highlights on the exposed lips.
    cuts = Image.new("L",(w,h))
    pen = ImageDraw.Draw(cuts)
    rng = np.random.default_rng(i*68)
    for _ in range(w*h//630):
        cx, cy = rng.integers(0,w),rng.integers(0,h)
        pen.line((cx,cy,cx+rng.normal()*13,cy+rng.normal()*4.5), int(rng.uniform(40,230)), 1)
    scars = blur(np.asarray(cuts,"f")/255,.52,1)
    edge = d + .35*g + .74*scars
    z = -np.maximum(4-edge, 0) * .95 + 1.8*gauss(edge-5, 1.85) - 1.6*gauss(edge-8, 1.25)
    if i < 3:
        step = w / (28, 12, 8)[i]
        dx = repeat(x, step)
        q = np.abs(dx)
        z += .85*gauss(d-11, 1.45)
        z -= (1-sstep(1, 3, q)) * sstep(3, 10, d)*2.3
        if i == 0:
            # Outer row of crenellations, inlaid star charts and inner hour scale.
            tooth = np.abs(repeat(x, step/3))
            gear = sstep(12, 8, tooth+.21*(y-8)) * sstep(26, 21, y) * sstep(1, 4, y)
            z += (6+2*gauss(dx,11))*gear - 1.9*gauss(tooth-7,1.8)*sstep(24,14,y)
            major = abs(repeat(x, step*7))
            # Raised straps bind the seven mansions of each quadrant.
            strap = sstep(14,9,major+.12*abs(y-74))*sstep(125,111,y)*sstep(21,34,y)
            z += 4*strap + 1.8*gauss(major-11,1.5)*sstep(124,100,y)*sstep(23,39,y)
            z -= 1.55*sstep(10,20,q)*sstep(32,42,y)*sstep(84,77,y)
            z += 1.5*gauss(y-28, 1.6) - 1.4*gauss(y-31, 1.3) + 1.2*gauss(y-85, 1.5)
            z += 1.7*gauss(y-129, 1.8) - 1.4*gauss(y-132, 1.6)
            z += stud(dx*aspect, y-85, 6.2) + stud(dx*aspect, y-139, 4.3)
            z += stud(major*aspect, y-52, 8.75) + stud(major*aspect, y-113, 7.4)
            tick = gauss(repeat(x, step/8), 1.35)*sstep(133, 135, y)*sstep(146, 144, y)
            glyph += .52*tick*sstep(6,10,q) + .36*gauss(y-28, 1.25)
        elif i == 1:
            dist = np.hypot((step/2-q)*aspect, y-47)
            z += 4.7*gauss(dist-28, 2.2) - 2.3*gauss(dist-24.8, 1.2)
            z += stud(dx*aspect, y-47, 8.4)
            z += 2.8*sstep(9,5,q)*sstep(6,17,d)
            z += stud((q-56)*aspect, d-20, 3.1)
            z -= 1.9*gauss(q-6,1.5)*sstep(9,14,d)
            glyph += .43*gauss(dist-28, 1.55) + .32*gauss(d-15, 1.2)
        else:
            z += stud(dx*aspect, y-40, 10.6)
            diamond = np.abs((q-48)*aspect) + np.abs(y-40)
            z += 1.5*gauss(diamond-26, 1.6) - 2.4*gauss(q-79, 2.1)*sstep(10, 18, d)
            z += 3.1*sstep(22,15,q)*sstep(9,15,d)
            glyph += .32*gauss(d-15, 1.4)
    elif i == 3:
        q = np.abs(repeat(x, 64))
        gear = sstep(21, 16, q + .19*np.abs(y-24))
        z += 6*gear*sstep(5, 11, d) - 2*gauss(q-30, 3.2)
        key = abs(repeat(x,256))
        z += stud(key,y-24,10) + stud(key-128,y-24,6.6)
        z -= 2*gauss(abs(key-64)-7,1.7)*sstep(11,17,d)
        glyph += gauss(q-24, 1.65)*sstep(9, 14, d)*.44
    elif i == 4:
        q = repeat(x, 128)
        z += stud(q, y-24, 8)
        scroll = abs(abs(q)-42) + np.abs(y-24)*1.85
        z += 2.5*gauss(scroll-21, 3) + 2*gauss(d-12, 1.55)
        glyph += gauss(scroll-21, 1.8)*.48
    elif i == 5:
        q = repeat(x, 128)
        z += stud(q*aspect, y-24, 10)
        glyph += gauss(repeat(x, 16), 1.4)*sstep(11, 13, d)*sstep(27+9*gauss(repeat(x,64), 2), 24, y)*sstep(4,8,abs(q))*.78
    else:
        crack, crystal = cells(w,h,43,4,181,.14*g)
        z = .67*g + .43*pits + 3.1*crystal - gauss(crack,.071)
        glyph = clip((g + 1.24*rough + .44*pits - .81)*.67)*(.44+.65*gauss(crack,.18))
    glyph = clip(glyph)
    engrave = blur(clip(glyph*1.7), .77, 1)
    z += .16*g + .085*pits - .58*clip(-pits-1.2) - engrave*3.15 - .83*scars
    dx = (np.roll(z, -1, 1) - np.roll(z, 1, 1))*.5 / aspect
    dy = np.gradient(z, axis=0)
    slope = np.hypot(dx, dy)
    crest = z - (blur((z+10)/26, 2.7, 1)*26-10)
    wear = clip(.49*slope + .32*crest + .10*pits - .10)
    recess = clip((blur((z+10)/26, 6.4,1)*26-10-z)*.29)
    corrosion = clip(.39*rough + .34*g + .21*pits - .24 - .23*crest + .19*recess)
    albedo = mix(rgb([83,60,43]), rgb([32,94,84]), corrosion)
    albedo = mix(albedo, rgb([188,149,101]), wear)
    albedo *= (clip(.78 + .095*g + .08*pits + .06*rough + .1*crest - .45*engrave - .22*recess - .21*scars) + .09)[..., None]
    # Reserve glancing highlights for the moving runtime light.
    spec = clip((slope*.64 + .1*crest - .06) * (.45+.65*wear) - .46*engrave)
    spec = .68*spec + .24*blur(spec, .82,1)
    glyph = clip(glyph*(.98+.036*g-.17*scars) + .26*blur(glyph,2.1,1))
    np.savez(WORK / f"band{i}", z=z, rgb=albedo, glyph=glyph, spec=spec, dy=dy)
    if i < 6:
        casting(i,z,glyph,aspect,g,pits,rough,scars)


def horizon(z):
    """Block ambient sky below the highest adjacent ridge in eight directions."""
    h = len(z)
    shade = np.zeros_like(z)
    for u,v in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,1),(1,-1),(-1,-1)):
        high = np.zeros_like(z)
        for d in (2,5,11,23,38):
            rows = np.clip(np.arange(h)+v*d,0,h-1)
            slope = (np.roll(z[rows],u*d,axis=1)-z)/(d*math.hypot(u,v))
            np.maximum(high,slope,out=high)
        shade += high/np.sqrt(1+high*high)
    return shade/8


def casting(i,z,glyph,aspect,g,pits,rough,scars):
    """Reinforce the intact wheel over the engraved dies used by the broken arcs."""
    h,w = z.shape
    x,y = pixels(w,h)
    grain = noise(w,h,780,h//2,21+i,2)
    drift = noise(w,h,92,4,24+i,4)
    hammer = noise(w,h,117,h//13,924+i,4)
    chip = .59*g+.31*pits+.51*scars+.3*hammer
    d = np.minimum(y,h-y) + chip
    oxide_pits = clip(.51+.56*rough+.21*drift)
    damage = .32+.63*oxide_pits
    seat = sstep(10,19,d)
    z = z*.74 + 3.8*sstep(14,6,d) - 5.5*sstep(6,.3,d)
    z += (.52*hammer+.27*pits)*damage
    if i == 0:
        step = w/56
        # Flared roots carry impacts from the tooth faces.
        q = np.abs(repeat(x,step)+.53*chip)
        t = np.minimum.reduce(np.broadcast_arrays(15.9-q-.15*abs(y-26),y-1,33-y+chip))
        teeth = -4.4+14*sstep(-1,5.4,t)+3.7*sstep(4,12,t)-.24*q
        teeth -= gauss(q-7.9,1.4)*sstep(17,10,y)*1.7
        teeth += .53*g+.21*hammer-.73*scars+.11*pits + .20*(26-y)*sstep(1,5,t)
        z = z+(teeth-z)*sstep(36,30,y)
        z -= 1.9*seat*sstep(31,41,y)*sstep(131,126,y)
        q = abs(repeat(x,512)+.52*chip)
        width = 16.2+8.6*gauss(y-83,15)+5.2*gauss(d-26,13)
        flat = sstep(width+3,width-2,q)
        key = (12+4*gauss(q,11)+5*gauss(d-26,11))*flat
        key += 5*gauss(np.abs(y-83),7)*flat + 3*gauss(q-width+4,2.7)
        key -= 6*gauss(q-width-2,2.8)
        z += key*sstep(1,13,d) + 3.6*gauss(q,7)*sstep(39,30,y)
        z += 3.7*gauss(d-18,5)*sstep(127,139,y)
    elif i < 3:
        q = abs(repeat(x,w/(12 if i==1 else 8))+.45*chip)
        z += (7+2*gauss(d-15,7))*sstep(17,9,q*aspect)*sstep(4,14,d)
        z += 3.4*gauss(d-9,5)-1.7*seat
        if i == 1:
            center = np.hypot((w/24-q)*aspect,y-47)
            z += 3.2*sstep(36,27,center)-2.3*gauss(center-37,2.9)
    elif i < 5:
        z += 3.8*gauss(d-8,3.9)-1.8*seat
    # Pocked mould sand and slag break up both the enamel and its exposed bronze.
    z += damage*(.091*grain-.78*clip(-grain-1.15))-.77*scars
    occlusion = horizon(z)
    dx = (np.roll(z,-1,1)-np.roll(z,1,1))*.5/aspect
    dy = np.gradient(z,axis=0)
    slope = np.hypot(dx,dy)
    worn = clip(.49+.42*drift+.24*hammer+.14*pits+.12*grain)
    lip = sstep(15,7,d)
    worn *= 1-.91*lip*clip(.43+.54*rough+.41*g)
    convex = z-(blur((z+15)/56,3.2,1)*56-15)
    high = sstep(.5,5.6,z)*sstep(.65,.19,occlusion)
    polish = clip(.47*convex+.19*slope)*high*worn
    oxide = clip(.41*rough+.26*g+.24*pits-.54+.47*occlusion)
    metal = mix(rgb([111,88,68]),rgb([35,88,80]),oxide)
    metal = mix(metal,rgb([209,171,123]),polish)
    metal *= (.91+.14*rough+.08*g+.077*pits+.044*grain+.054*drift-.29*scars)[...,None]
    metal *= (1-.61*glyph)[...,None]
    metal = np.clip(metal,5,240)
    # The moving glint picks up just the struck facets of the crowns.
    flash = high*clip(.7*polish+.5*worn)*clip(.25*convex+.53*slope)
    spec = flash*.77+.23*blur(flash,1,1)
    np.savez(WORK/f"cast{i}",z=z,rgb=metal,dy=dy,dx=dx,ao=occlusion,spec=spec)


def relief_mesh(root, name, verts, colors, material, closed=False, reverse=False, hot=None):
    """Use a regular quad grid to keep the millions of engraved faces out of Python lists."""
    rows, cols = verts.shape[:2]
    mesh = bpy.data.meshes.new(name)
    mesh.vertices.add(rows*cols)
    mesh.vertices.foreach_set("co", np.ascontiguousarray(verts, "f").ravel())
    indices = np.arange(rows*cols, dtype="i").reshape(rows, cols)
    if closed:
        indices = np.column_stack((indices, indices[:, 0]))
    quad = np.stack((indices[:-1,:-1], indices[1:,:-1], indices[1:,1:], indices[:-1,1:]), -1)
    if reverse:
        quad = quad[..., ::-1]
    mesh.loops.add(quad.size)
    mesh.loops.foreach_set("vertex_index", quad.ravel())
    mesh.polygons.add(quad.size//4)
    mesh.polygons.foreach_set("loop_start", np.arange(0, quad.size, 4, dtype="i"))
    mesh.polygons.foreach_set("use_smooth", np.ones(quad.size//4, bool))
    rgba = np.ones((rows, cols, 4), "f")
    rgba[..., :3] = clip(colors/255) ** 2.2
    if hot is not None:
        rgba[..., 3] = hot
    mesh.color_attributes.new(name="patina", type="FLOAT_COLOR", domain="POINT").data.foreach_set("color", rgba.ravel())
    mesh.materials.append(material)
    mesh.update()
    if hot is not None:
        mesh.set_sharp_from_angle(angle=math.radians(49))
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = root
    return ob


def bronze(fracture=False):
    m = model.Mat("bronze", model.OLD_GOLD, metal=.78, rough=.39)
    src = m.node("ShaderNodeVertexColor", layer_name="patina")
    m.color = src.outputs["Color"]
    if fracture:
        heat = src.outputs["Alpha"]
        fire = m.ramp(heat, (0, model.rgb(128, 6, 1)), (.3, model.rgb(255, 58, 4)),
                      (.7, model.rgb(255, 133, 19)), (1, model.rgb(255, 237, 135)))
        m.emit(fire, m.math("MULTIPLY", heat, 5.6))
    grain = m.noise(124, 5, distortion=.26)
    m.link(m.ramp(grain,(.25,.26),(.74,.54)),m.p.inputs["Roughness"])
    m.bump(grain, .36, .009)
    return m.done()


def sky(sc, color):
    sc.world = bpy.data.worlds.new("sky")
    sc.world.color = color


SPAN = 5.56


def render_rings():
    sc, root = model.reset(3584, 3584, 16)
    sc.cycles.max_bounces = 2
    sc.cycles.adaptive_threshold = .028
    sky(sc, (.154, .175, .196))
    lamp(sc, (0, 0, .89), (1, .79, .58), 204, .31)
    camera(sc, (0, 0, 10), SPAN)
    mat = bronze()
    for i, (inner, outer, thickness, h) in zip((0,1,2,5), RINGS):
        band = np.load(WORK / f"cast{i}.npz")
        x, y = pixels(4096, h)
        angle = x * (TAU/4096)
        r = outer - (outer-inner) * y / h
        z = thickness/2 + np.tile(band["z"], (1,2)) * (outer-inner)/h
        front = np.stack((r*np.sin(angle), r*np.cos(angle), z), -1)
        bottom = front[[0,-1]].copy()
        bottom[..., 2] = -thickness/2
        verts = np.concatenate((bottom[:1], front, bottom[1:], bottom[:1]))
        col = np.tile(band["rgb"], (1,2,1))
        colors = np.concatenate((col[:1]*.5, col, col[[-1,0]]*.5))
        relief_mesh(root, "annulus", verts, colors, mat, closed=True)
    model.save(sc, "dial")


def pack_rings():
    render = np.load(WORK/"dial.npy")
    light = render[..., :3] / np.maximum(.01, render[..., 3:])
    plates, glows, highlights = [], [], []
    for i in range(len(ROWS)-1):
        die = np.load(WORK / f"band{i}.npz")
        band = np.load(WORK / f"cast{i}.npz") if i < 6 else die
        albedo, spec, glyph = band["rgb"], band["spec"], die["glyph"]
        h, w = spec.shape
        x, y = pixels(w,h)
        if i in (0,1,2,5):
            inner, outer, _, _ = RINGS[min(i,3)]
            px = len(render) / SPAN
            r = (outer + (inner-outer)*y/h) * px
            theta = x * math.pi / w
            u, v = r*np.sin(theta), -r*np.cos(theta)
            mid = len(render)/2
            lit = .5 * (sample(light, mid+u, mid+v) + sample(light, mid-u, mid-v))
            gain = (1.27,1.04,.894,0,0,1.18)[i]
            color = 255*gain*(lit/(1+lit))**(1/2.2)
            # Recover fine oxide after the orthographic pass has been resampled.
            detail = albedo @ GRAY
            color *= (1 + .0038*(detail - 255*blur(detail/255, 1.65,1)))[..., None]
        elif i < 5:
            dx,dy = band["dx"],band["dy"]
            incidence = (1+.41*dx-.83*dy)/np.sqrt(1+dx*dx+dy*dy)
            color = albedo*(.23+.40*clip(incidence))[...,None]
            color += tint(clip((incidence-.98)*2.6)**4,(62,49,37))
        else:
            color = albedo * (.33 + .36*clip(.52 - band["dy"])[..., None]) + tint(spec, (19, 14, 10))
            color += tint(glyph**2, (162, 55, 8))
        if i < 6:
            color *= (1-.88*sstep(.13,.86,band["ao"]))[...,None]
            raised = sstep(-.7,6,band["z"])
            color *= (1-.19*(1-raised)-.42*glyph)[...,None]
            # Weather the rolled lips in patches. Keep their contact shadows intact.
            lip = sstep(14,7,np.minimum(y,h-y))
            erosion = lip*sstep(.62,.08,spec)*sstep(49,135,color@GRAY)
            color *= (1-.52*erosion)[...,None]
            color += tint(spec,(44,36,23))
            value = color @ GRAY
            color += tint(value-255*blur(value/255,2.6,1),(.115,.105,.085))
            color = .924*color+.076*value[...,None]
            spec *= 1-.7*lip*sstep(.66,.19,spec)
        # Clamp each band independently before fading its coverage.
        alpha = np.broadcast_to(sstep(.5, 3.5, np.minimum(y,h-y)), (h,w)).copy()
        if i == 0:
            alpha[:2] = 0
        if i == 6:
            alpha[-2:] = 0
        plate = np.dstack((quantize(color), np.uint8(255*alpha+.5)))
        plate[:2,:,:3] = plate[2,:,:3]
        plate[-2:,:,:3] = plate[-3,:,:3]
        for dst, data in ((plates, plate), (glows, quantize(255*glyph*alpha)),
                          (highlights, quantize(252*clip((spec-.045)*1.05)*alpha))):
            dst.append(np.concatenate([data]*(2048//w), axis=1))
    deliver("orrery_glyph.png", np.vstack(glows), .5)
    deliver("orrery_spec.png", np.vstack(highlights), .6)
    deliver("orrery.png", np.vstack(plates), 1.8)


def rings():
    for i in range(7):
        foundry(i)
    cycles("rings")
    pack_rings()



# Match array_models.blade with x across the blade and y toward the guard.
# Each tile is 0.154 of the jian. The two 0.077 nodes must coincide with the runtime pulse.
PALETTES = {
    "qingming": ((1,13,22), (8,104,91), (67,223,192), (196,255,246)),
    "chixiao": ((19,2,6), (117,24,9), (255,100,18), (255,233,166)),
    "zidian": ((10,4,27), (61,45,134), (153,127,255), (240,234,255)),
    "shuanghua": ((13,43,93), (65,160,216), (109,214,255), (235,251,255)),
    "xuanyuan": ((34,11,4), (203,112,23), (255,201,71), (255,250,211)),
}


def jade_spine(x, y, fiber, clouds):
    node = repeat(y, 1024)
    joint = .74*(1-abs(node)/512)**2 + .49*gauss(node, 33.25)
    width = (.007 + .0041*joint) * (512/.035)
    t = abs(x)/width
    # The lip wraps around the cane. The tapered shoulders stay on the blade.
    arc = node - 16*t**2
    polished = t + .003*fiber
    light = .38 + .28*gauss(t-.46,.21) + .11*clouds + .08*fiber
    light += .22*gauss(t-.71,.09) + .55*gauss(arc+35,18)
    light *= (1-.73*gauss(arc-23,17))*(.91-.31*gauss(t,.32))
    bamboo = rgb([1,9,13]) + tint(light, (15,79,54))
    # Long bundles of bast under the lacquer follow the taper of the joint.
    grain = noise(512,2048,230,14,602,3)
    grain = sample(grain, t*192 + np.sign(x)*180, y)
    streak = clip(.31*grain + .08*fiber)
    bamboo += tint(streak**1.5,(24,56,27))
    bamboo += tint(gauss(x/width+.55,.065)*(.43+.11*clouds), (137,192,115))
    bamboo += tint(gauss(x/width-.39,.11)*(.38+.077*clouds), (37,114,96))
    bamboo += tint(gauss(polished-.82,.049), (42,222,152))
    bamboo += tint(gauss(polished-.78,.017), (148,238,192))
    bamboo += tint(gauss(polished-.888,.014), (33,130,95))
    arc += .46*fiber
    bamboo += tint(gauss(arc+23, 4)+.52*gauss(arc-20, 3.7), (38,139,96))
    bamboo += tint(.7*gauss(arc+31,1.9)+.41*gauss(arc-29,1.6), (166,190,94))
    bamboo *= (1-.77*gauss(abs(arc)-13,4))[..., None]
    gold = gauss(arc,10)*sstep(1,.91,t)
    bamboo += tint(gold*(1+.055*grain), (242,157,32)) + tint(gauss(arc+5, 3.4), (188,179,81))
    bamboo *= (1-.42*gauss(arc-12,2.7))[...,None]
    glow = .48*gauss(t-.817,.028) + gauss(arc,10.5) + .3*gauss(arc+21,3.8)
    return bamboo, glow, sstep(.993,.94,t), sstep(1.26, .95, t)


def interlock(x, y, colors, clouds, brushed, fiber):
    # Eight courses of nine spines span the eight bamboo internodes.
    low,mid,glint,white = colors
    t = abs(x)/512
    lane = np.clip(np.floor((t-.185)/.166),0,3)
    local = (t-.185)/.083-1-2*lane
    q = abs(local)
    length = 197 + 15*lane
    phase = repeat(y + np.take(rgb([723,336,893,511]),lane.astype("i")) + np.sign(x)*61,1024)
    # Signed distance to the leading edge keeps the highlight wide at the tip.
    point = phase - length*clip(q)**1.39
    edge = point / np.hypot(1,1.39*length*clip(q)**.39/42)
    cutting = np.where(point>0,np.minimum(edge,42*(1-q)),42*(1-q))
    # Split planes reflect strips of sky. The exposed sockets receive the tip's shadow.
    lit = .24 + .30*sstep(-.06, .04, -local) + .12*clouds + .061*brushed + .041*fiber
    lit += .29*gauss(q-.345,.26) + .21*gauss(local+.5,.073)
    lit *= .46+.54*gauss(lane-1.7,2.55)
    lit *= 1-.81*gauss(q-1,.14)
    lit *= 1-.76*gauss(edge+4,6)*sstep(1,-1,edge)
    body = mix(low,mid,clip(lit))
    blade = sstep(-.6,1,edge)
    flank = sstep(.1,3,cutting)
    shadow = sstep(0, -13, edge)*sstep(-88,-37,phase)
    body *= (1-.37*shadow-.21*gauss(edge+1,5))[...,None]
    spec = gauss(cutting-5.4,2.9) * (.21+.054*clouds) + .53*gauss(cutting-2.7,1.1)
    tip = sstep(length+56, length, abs(phase))*blade*sstep(1.04,.99,q)
    body += tint(spec*flank*(.54+.23*clip(1-clouds)+.84*tip),glint)
    body += tint((.24*gauss(edge-3.8,1.8)+.16*gauss(edge-8,4.7))*tip,white)
    body += tint(gauss(local+.041,.11)*.34 + .19*gauss(q-.57,.029),mid)
    body *= (1-.76*gauss(q-.67,.055)*(1-tip))[...,None]
    ridge = .37*gauss(local+.009,.051) + .18*gauss(q-.14,.064)
    body += tint(ridge*(1-.68*shadow),glint)
    groove = .31*gauss(q-.59,.055)*(1-tip) + .24*gauss(local,.048)
    groove += .61*gauss(edge-3,2.1)*tip + .16*gauss(cutting-2.3,1.4)
    return body, groove


def sigil(style):
    w, h = 1024, 2048
    im = Image.new("L", (w, h))
    pen = ImageDraw.Draw(im)
    rng = np.random.default_rng(457)
    if style == "zidian":
        for n in (11, 5):
            path = 512+rng.uniform(-56,56,32)
            offset = rng.uniform(-20,20,32)
            pts = [(path[j%32],j*64+17+offset[j%32]) for j in range(-1,34)]
            pen.line(pts, fill=255, width=n, joint="curve")
        for y in range(0,h,256):
            for d in (-1,1):
                k = int(rng.uniform(70,172))
                pen.line([(512+d*i,y+j) for i,j in ((110,214),(151,k),(203,k+8),(rng.uniform(230,290),16))], 115, 5)
                pen.line([(512+d*i,y+j) for i,j in ((105,218),(109,252),(138,226))], 195, 5)
    elif style == "shuanghua":
        pen.line((512,0,512,h), 233, 10)
        sizes = rng.uniform(139,251,8)
        for j in range(10):
            size, y = sizes[j%8], 256*j+104
            for d in (-1,1):
                pen.line((512,y,512+d*size,y-1.46*size), 233, 6)
                for f in (.34,.54,.78):
                    x, v, q = 512+d*size*f, y-1.46*size*f, size*(1.13-f)*.4
                    pen.line((x,v-q*1.4,x,v,x+d*q,v-q*.23), 205, 5)
    elif style == "xuanyuan":
        for i,letter in enumerate("軒轅聖道"):
            inscription(pen,512,953+250*i,letter,194)
        pen.ellipse((454,75,570,191),245)
        pen.ellipse((461,82,563,184),outline=84,width=4)
        for j in range(16):
            a = j*TAU/16
            length = 115 if j%2==0 else 96
            pen.polygon([(512+r*math.cos(a+t),133+r*math.sin(a+t)) for t,r in ((-.13,65),(0,length),(.13,65))],232)
        pen.ellipse((448,269,576,397),242)
        pen.ellipse((476,250,602,376),0)
        pts = [(365,497),(406,465),(458,454),(493,432),(541,466),(617,444),(647,506),(541,466)]
        pen.line(pts,181,5)
        for u,v in pts:
            pen.ellipse((u-10,v-10,u+10,v+10),249)
        # Cut three mountain ranges in overlapping planes, leaving a river in the valley.
        for cx,y,span,rise in ((463,589,106,88),(582,569,80,77),(522,547,124,146),
                              (416,622,72,113),(617,631,66,114)):
            for sign in (-1,1):
                knots = np.linspace(0,1,13)
                ridge = knots*span*(.85 if sign==1 else 1)
                profile = rise*(knots**.76+rng.uniform(-.083,.083,13)*np.sin(knots*math.pi))
                path = [(cx+u*sign,y+v) for u,v in zip(ridge,profile)]
                pen.polygon(path+[(cx,y+rise)],0)
                pen.line(path,228 if sign<0 else 174,5,joint="curve")
                for u,v in path[:10]:
                    run = (y+rise-v)*rng.uniform(.53,.97)
                    pen.line([(u,v),(u-sign*run*.04,v+run*.28),(u+sign*run*.09,v+run*.51),
                              (u+sign*run*.05,v+run*.75),(u+sign*run*.19,v+run)],
                             int(rng.integers(108,227)),3)
        for u,v,sign in ((442,691,-1),(587,712,1),(435,784,-1),(621,770,1)):
            sweep = [(u+sign*r*math.cos(a),v+r*math.sin(a)) for a,r in zip(np.linspace(0,TAU*1.32,45),np.linspace(3,19,45))]
            pen.line(sweep+[(u+sign*28,v+17),(u+sign*53,v+17)],181,4)
            pen.line([(u+sign*22,v+26),(u+sign*43,v+26)],147,3)
        for j in range(4):
            river = []
            for f in np.linspace(0,1,115):
                u = 500+math.sin(12*f)*f*78+(j-1)*f*12
                river.append((u,696+125*f))
            pen.line(river,197-j*26,4)
        for sign in (-1,1):
            for off,rad in ((1871,69),(1926,44),(1982,24)):
                arc = np.linspace(.23,TAU*1.55,73)
                path = [(512+sign*(rad+q*math.cos(a)),off+q*math.sin(a)) for a,q in zip(arc,np.linspace(rad,4,73))]
                pen.line(path,195,6)
            pen.line([(512+sign*u,v) for u,v in ((120,839),(160,839),(160,1080))],181,5)
            pen.line([(512+sign*u,v) for u,v in ((120,1789),(160,1789),(160,1513))],181,5)
    return blur(np.asarray(im, "f") / 255, .86, 0)


def cells(w, h, nx, ny, seed, warp):
    """Worley F1 and F2 for faceted ice, cooling seams and the broken core."""
    rng = np.random.default_rng(seed)
    points = rng.random((ny,nx,3), dtype="f")
    x,y = pixels(w,h)
    u, v = x*nx/w + warp, y*ny/h + warp*.47
    i,j = np.floor(u).astype("i"), np.floor(v).astype("i")
    best = second = np.full((h,w), 20, "f")
    val = np.zeros((h,w), "f")
    for a in (-1,0,1):
        for b in (-1,0,1):
            px,py,f = points[(j+a)%ny, (i+b)%nx].transpose(2,0,1)
            d = (u-i-b-px)**2 + (v-j-a-py)**2
            val = np.where(d < best, f, val)
            second = np.minimum(second, np.maximum(d,best))
            best = np.minimum(best,d)
    return (np.sqrt(second)-np.sqrt(best)).astype("f"), val


def blade(style):
    w,h = 1024,2048
    x,y = pixels(w,h)
    x -= w/2
    t = abs(x)/512
    low,mid,glint,white = map(rgb, PALETTES[style])
    clouds = noise(w,h,14,5,79,6)
    fiber = noise(w,h,264,17,811,3)
    brushed = noise(w,h,80,9,52,4)
    body, groove = interlock(x,y,(low,mid,glint,white),clouds,brushed,fiber)
    edge_start = {"qingming":.833,"chixiao":.70,"zidian":.75,"shuanghua":.83,"xuanyuan":.78}[style]
    e = (t-edge_start)/(1-edge_start)
    # A polished face reflects a long strip of sky. Only the final bevel reaches white.
    along = noise(w,h,5,5,108,3)
    scratch = noise(w,h,428,5,455,3)
    horizon = .655+.067*along+.009*clouds
    flash = gauss(e-horizon,.102)+.43*gauss(e-horizon+.088,.019)
    band = .086+.52*clip(e)**1.36+.035*along+.016*scratch
    band += (.28+.05*clouds)*flash+.18*gauss(e-.068,.049)
    band *= 1-.68*sstep(.87,.94,e)
    band += .22*gauss(e-.916,.026)
    scale = {"qingming":1.03,"chixiao":.91,"zidian":.731,"shuanghua":.68,"xuanyuan":.52}[style]
    edge = tint(band*scale, glint)
    reflected = .42*gauss(e-horizon,.116)*sstep(-.028,.005,e-horizon)+.11*flash
    edge += tint(reflected*scale+.42*gauss(e-.054,.012)+1.12*gauss(e-.978,.016),white)
    edge += tint(gauss(e-.986,.011)*.71,(237,246,255))
    if style != "qingming":
        # Leave room for animated lightning between individual blade tips.
        strength = {"chixiao":.67,"zidian":.708,"shuanghua":.35,"xuanyuan":.41}[style]
        body *= (strength+.27*sstep(110,246,body@GRAY))[...,None]
    body = mix(body,edge,sstep(-.03,.02,e))
    glow = groove*sstep(.02,-.02,e)+.55*gauss(e-.03,.051)+.22*gauss(e-.952,.024)
    if style == "qingming":
        bamboo, pulse, alpha, shadow = jade_spine(x, y, fiber, clouds)
        body = mix(body * (1-.68*shadow)[...,None], bamboo, alpha)
        glow = glow*(1-shadow) + pulse*alpha
    elif style == "chixiao":
        # Split the red-hot vein under floating plates of black scale.
        grain = noise(w,h,85,163,812,4)
        gap,lava = cells(w,h,9,7,871,.031*clouds+.007*grain)
        cracks,scale = cells(w,h,24,27,548,.062*clouds+.024*grain)
        channel = abs(x-8.1*along-4.8*clouds-1.2*grain)
        crust = sstep(.053,.13,cracks)*sstep(.26,.64,scale+.047*grain)
        coal = sstep(94,38,channel+12*clouds)
        fracture = gauss(cracks,.034)*clip(.48+.38*clouds+.25*scale)
        heat = gauss(channel,13.3+2.1*np.tanh(clouds))*(1-.98*crust)
        heat += .68*gauss(gap,.025)*gauss(t,.46)*(.67+.54*lava)
        heat += .64*fracture*gauss(channel,74)+.11*gauss(channel,41)*(1-crust)
        rock = tint(clip(.42+.09*grain+.35*scale+.09*fiber),(35,28,32))
        rock += tint(gauss(cracks-.09,.038)*clip(.22+.15*grain+.18*clouds),(101,57,36))
        body = mix(body,rock,coal)
        body *= (1-.59*gauss(gap-.064,.045)*gauss(t,.6))[...,None]
        body += tint(blur(heat,7,0),(94,9,1))
        body += tint(clip(heat*1.94),(217,38,3)) + tint(clip((heat-.35)*1.39),(127,133,42))
        body += tint(gauss(t-.708-.022*np.sin(y*TAU/1024),.019)*clip(.55+.27*along),(173,88,22))
        glow = (1-coal)*glow + heat
    else:
        mark = sigil(style)
        halo = blur(mark,14,0)
        groove = blur(mark,3.1,0)
        if style == "shuanghua":
            # Multiple layers of trapped fractures split the reflection of the ice fern.
            gap,value = cells(w,h,16,5,91,.005*clouds)
            split,shard = cells(w,h,23,12,148,.012*clouds+.004*fiber)
            reflect = sample(mark,x+512+57*(value-.5),y+109*(shard-.5))
            depth = clip(.59+.21*clouds+.11*brushed)
            ice = tint(.23+.49*value**3+.14*shard+.044*clouds,(34,104,164))
            body = mix(body,ice,.39*sstep(.94,.58,t))
            body *= (.49+.25*shard+.27*value)[...,None]
            body *= (1-.72*gauss(gap-.041,.043))[...,None]
            body += tint(gauss(gap,.017)*(.07+.54*depth),(157,228,255))
            body += tint(gauss(split,.024)*depth**2*.52,(111,172,218))
            body += tint(value**6*gauss(gap,.23)*depth,(46,81,133))
            body += tint(depth*gauss(split-.061,.032)*shard,(27,63,88))
            body += tint(.35*mark+.71*halo+.28*reflect+.14*groove,(92,191,250))
            body += tint(.65*mark**2,(187,242,254))
        elif style == "zidian":
            body *= (1-.72*gauss(t,.138))[...,None]
            body += tint(gauss(t-.16,.013)*.39+gauss(t-.23,.012)*.24,(137,117,193))
            body *= (1-.89*clip(groove*2.1))[...,None]
            body += tint(mark*.65+halo*1.43+groove*.32,(115,51,212))
            body += tint(mark**3*.83,white)
            body += tint(gauss(e-.18,.038)*clip(.19+.17*clouds),(145,144,179))
        else:
            # A countersunk gold tablet. Darken the cut wall opposite the light.
            pores = noise(w,h,142,227,93,3)
            verdigris = clip(.42*clouds+.23*brushed+.16*pores-.38)
            glint = gauss(t-.31+.03*along,.086)
            edge = gauss(t-.367,.009)+.69*gauss(t-.418,.015)
            mottle = .37+.068*clouds+.022*fiber+.063*pores+.036*brushed+.15*sstep(-3,2,x)
            mottle += .29*glint+.081*along+.027*noise(w,h,372,692,245,2)
            plate = mix(tint(mottle,(102,62,21)),tint(mottle,(56,64,44)),verdigris)
            plate += tint(.51*edge,(171,113,49))
            wall = .72*groove+.83*blur(mark,.94,0)
            dx = np.roll(wall,2,1)-np.roll(wall,-2,1)
            dy = np.roll(wall,3,0)-np.roll(wall,-3,0)
            bevel = .91*dy-.62*dx
            cavity = clip(1.47*groove+.51*mark)
            plate *= (1-.84*cavity)[...,None]
            floor = clip(.59+.072*clouds+.052*pores+.052*fiber+.13*along-.73*clip(-bevel))
            plate += tint(mark*floor,(177,105,43))
            plate += tint(clip(bevel)*(.84+.17*pores),(244,187,87))
            plate += tint(clip(.86*bevel-.33),(170,162,112))
            plate += tint(clip(blur(mark,5,0)-cavity)*.53,(128,88,49))
            body = mix(body,plate,sstep(.435,.415,t))
            body *= (1-.74*gauss(t-.53,.051))[...,None]
            line = gauss(abs(t-.54)-.056,.007)
            body += tint(line*.57+.34*gauss(t-.73,.012),(222,178,101))
            glow = glow*sstep(.43,.46,t)+.54*line+.31*edge
        glow += mark + halo*.6
    deliver("belly_"+style+".jpg",body,.9)
    pulse = clip(glow)*sstep(511,505,abs(x))
    # The filter needs the next tile across a joint and black margins at the cutting edges.
    padded = np.pad(pulse, ((6,6),(0,0)), mode="wrap")
    small = np.array(Image.fromarray(padded).resize((512,1030), Image.Resampling.LANCZOS))[3:-3]
    small[:,[0,1,-2,-1]] = 0
    deliver("belly_"+style+"_glow.png",255*clip(small),.25)


def seal():
    """Carve half a revolution. One horizontal texel spans 1.69 radial texels at the text."""
    w,h,s = 2048,384,3
    x,y = pixels(w,h)
    tangent = math.pi*.86*h/(.3*w)
    text = Image.new("L",(s*w,s*h))
    font = cjk_font(161*s)
    for i,c in enumerate("萬劍歸宗一劍開天九霄引雷破陣誅邪"):
        tile = Image.new("L",(204*s,204*s))
        ImageDraw.Draw(tile).text((102*s,99*s),c,font=font,fill=255,stroke_width=(2*s if c=="一" else s),anchor="mm")
        a,b,r,d = tile.getbbox()
        u = (i*128+64)*s - round((a+r)*.5/tangent)
        text.paste(tile.resize((round(204*s/tangent),204*s),Image.Resampling.LANCZOS),
                   (u,183*s-(b+d)//2))
    border = Image.new("L",text.size)
    pen = ImageDraw.Draw(border)
    # Pairs of opposed cloud scrolls share a thunderhead. The axial seals mark the four verses.
    for j in range(33):
        at = j*64
        def line(pts, width, k):
            pen.line([((at+u)*s,v*s) for u,v in pts],k,round(width*s),joint="curve")
        def shape(pts,k):
            pen.polygon([((at+u)*s,v*s) for u,v in pts],k)
        for sign in (-1,1):
            line([(sign*u,v) for u,v in ((1,54),(10,72),(10,90),(26,90),(26,61),(16,61),
                                           (16,78),(21,78),(21,70))],3.1,182)
            shape([(sign*2,78),(sign*7,88),(sign*7,94),(sign*21,98),(sign*11,99)],132)
            line([(sign*4,52),(sign*25,52),(sign*30,64),(sign*30,85)],2.1,126)
        shape([(0,59),(4,79),(0,95),(-4,79)],218)
        if j%2==0:
            if j%8==0:
                shape([(0,96),(11,158),(6,187),(0,210),(-6,187),(-11,158)],201)
                shape([(0,119),(6,160),(0,184),(-6,160)],24)
                line([(-13,189),(0,212),(13,189)],4,213)
                shape([(0,212),(4,230),(0,277),(-4,230)],185)
            else:
                line([(0,115),(0,140)],2.1,154)
                line([(0,227),(0,251)],2.1,154)
                line([(0,152),(6,182),(0,212),(-6,182),(0,152)],2.6,165)
                shape([(0,167),(2,182),(0,197),(-2,182)],238)
        # Miniature jian in the inner register.
        shape([(-2,279),(2,279),(2,296),(9,291),(6,299),(3,301),(3,324),(0,355),
               (-3,324),(-3,301),(-6,299),(-9,291),(-2,296)],229)
        line([(0,305),(0,333)],1.5,53)
        shape([(0,272),(3,280),(0,283),(-3,280)],182)
        for k in range(1,8):
            dx = k*8
            length = (13,26,16,43,16,26,13)[k-1]
            line([(dx,337-length),(dx,337)],2 if k%2 else 3,119 if k%2 else 195)
            if k in (2,4,6):
                shape([(dx,339),(dx+2,344),(dx,350),(dx-2,344)],153)
        line([(7,356),(27,356),(32,350),(37,356),(57,356)],3.3,167)
    def raster(im):
        return np.asarray(im.resize((w,h),Image.Resampling.LANCZOS),"f")/255
    coal = noise(w,h,59,7,398,5)
    grain = noise(w,h,357,47,89,3)
    arc = noise(w,h,89,2,38,5,.53)
    scoria = clip(.22*coal+.36*grain-.29)
    brush = raster(text)
    veins = raster(border)
    # Broken contact with the metal leaves narrow dark strokes and glowing burrs.
    ink = sample(brush,x+.26*grain,y+.59*grain+.36*coal)
    ink = clip(ink*(.89+.086*coal-.28*scoria))
    motifs = veins*clip(.89+.21*coal+.12*grain-.28*scoria)
    fire = np.zeros_like(ink)
    for j in range(4):
        trail = noise(w,1,44+32*j,1,90+j,5,.51)
        path = 37-4*j + (3+2*j)*trail + 2*arc
        width = 1.5+2*clip(.56+.44*trail)
        fire += gauss(y-path,width)*clip(.78-.12*j+.43*coal+.19*grain)
    fire += gauss(y-41,5)*clip(.25+.29*grain+.32*arc)
    fire = sample(fire,x+.34*y,y)*.85
    fire += .27*gauss(y-28,17)*clip(.61+.47*coal)
    # Torn, overlapping strokes reinforce the ring without enclosing it in a solid rule.
    for cy, weight in ((103,.49),(267,.68),(282,.35),(365,.88),(372,.47)):
        flame = y-cy-.74*arc-.54*grain
        fire += weight*gauss(flame,2.1+.92*clip(coal))*clip(.82+.41*coal+.28*grain)
    bed = clip(.069+.024*coal+.014*grain+.012*gauss(y-181,70))
    bed *= sstep(20,68,y)*sstep(382,345,y)
    marks = ink+.81*motifs+fire
    burn = .91*marks+bed+blur(marks,3,1)*.11+blur(marks,12,1)*.13
    deliver("seal.png",255*clip(burn)*sstep(1.5,4.5,np.minimum(y,h-y)),.7)


def divination(index):
    """Fragments of a sky map and oracle bone signs cut into the carapace."""
    chart = Image.new("L",(768,768))
    pen = ImageDraw.Draw(chart)
    cx,cy = (np.array(((104,94),(153,81),(138,148),(114,142)))[index]*3).tolist()
    for r in (147,159,241,306):
        pen.arc((cx-r,cy-r,cx+r,cy+r), 13+42*index, 270+42*index, 149, 5)
    for j in range(30):
        a = math.radians(14+42*index+8.6*j)
        pen.line([(cx+r*math.cos(a),cy+r*math.sin(a)) for r in (159,139 if j%5 else 122)],153,4)
    path = STARS[(16,5,3,17)[index]]
    pts = [(cx+(int(p[0])-2)*39,cy+(int(p[1])-2)*38) for p in path.split()]
    pen.line(pts,218,6)
    for j,(a,b) in enumerate(pts):
        r = 15 if j==0 else 10
        pen.ellipse((a-r,b-r,a+r,b+r),255)
        if j==0:
            pen.ellipse((a-24,b-24,a+24,b+24),outline=237,width=4)
    # Stroke groups for sun, mountain, rain, tree, divination, moon, water and person.
    signs = ("20 01 03 24 43 41 20/12 32", "20 24/01 03 43 41", "00 40/02 13/21 23/42 33",
             "20 24/11 21 31/03 22 43/04 23 44", "20 14/21 42", "00 21 32 23 04 43 41 00/12 22",
             "10 31 12 33 14/01 02/42 43", "30 12 04/21 34")
    for j in range(3):
        angle = (j-1)*.44 + (.56,2.39,3.86,5.55)[index]
        for path in signs[(2*index+j)%8].split("/"):
            line = []
            for p in path.split():
                u,v = (int(p[0])-2)*16, (int(p[1])-2)*21-181
                line.append((384+math.cos(angle)*u-math.sin(angle)*v,384+math.sin(angle)*u+math.cos(angle)*v))
            pen.line(line,231,8,joint="curve")
    burns = Image.new("L",chart.size)
    pen = ImageDraw.Draw(burns)
    rng = np.random.default_rng(5128+index)
    for k in range(4):
        t = k*math.pi/2+.57*index+rng.uniform(.05,.8)
        p = 384+343*np.array([math.cos(t),math.sin(t)])
        for j in range(rng.integers(8,16)):
            turn = t+rng.normal()*.52
            end = p-rng.uniform(12,34)*np.array([math.cos(turn),math.sin(turn)])
            pen.line([tuple(p),tuple(end)],int(rng.uniform(175,255)),max(3,8-j//2))
            p = end
            if rng.random() < .41:
                branch = p.copy()
                angle = turn+rng.choice([-1,1])*1.42
                for _ in range(5):
                    a = angle+rng.normal()*.42
                    end = branch+16*np.array([math.cos(a),math.sin(a)])
                    pen.line([tuple(branch),tuple(end)],144,3)
                    branch = end
    return [np.asarray(v.resize((256,256),Image.Resampling.LANCZOS),"f")/255 for v in (chart,burns)]


def armor(index):
    n = 5 if index==3 else 6
    x,y = pixels(256,256)
    x,y = x-128,y-128
    r = np.hypot(x,y)
    a = np.arctan2(y,x)
    # Signed distance to the nearest side. The first vertex is due north.
    half = math.pi/n
    delta = repeat(a+math.pi/2-half,2*half)
    radius = 122*math.cos(half)
    d = radius - r*np.cos(delta)
    vein = noise(256,256,7,6,index+508,5)
    chips = noise(256,256,24,21,index+385,4)
    grit = noise(256,256,106,119,index+6034,2)
    chart, cracks = divination(index)
    mark = chart*sstep(25,33,d)*clip(1+.39*chips+.15*vein)
    cracks = sample(cracks,x+128+.41*chips,y+128+.27*grit)
    t = d + .74*chips + .31*grit
    # A broad chamfer, a sunken gallery and a slightly crowned centre.
    z = 7*sstep(0,7,t) + 3*gauss(t-10,6) - 7.8*sstep(15,20,t)
    z += 1.8*gauss(t-24,1.7) + 6.5*sstep(28,40,t) + 8*clip(1-(r/89)**2)
    z -= 2.6*blur(mark,.74)+3.8*blur(cracks,.96)
    z += .46*vein+.20*chips+.10*grit-.75*clip(-grit-1.38)
    dy,dx = np.gradient(z)
    facing = (1+.46*dx+.68*dy)/np.sqrt(1+dx**2+dy**2)
    polish = gauss(t-8,6)+.63*gauss(t-24,3)+.26*gauss(t-36,5)
    streak = gauss(x+.78*y+34,41)
    rough = clip(.48+.34*chips+.24*vein+.22*grit)
    shade = clip(.14+.32*facing+.082*vein+.068*chips+.043*grit)
    metal = tint(shade,(44,55,67)) + tint(shade*clip(.55*vein+.28*chips),(3,26,18))
    metal += tint(clip((facing-.98)*2.9)**2*(.21+.68*polish+.18*streak)*(.43+.55*rough),(125,160,189))
    metal += tint((.42+streak)*polish*rough*clip(facing), (84,92,102))
    metal *= ((1-.9*gauss(t-20,4.5))*(1-.85*mark)*(1-.92*cracks))[...,None]
    metal += tint(clip(mark-.41*blur(mark,1.8))*(.55+.72*rough),(106,144,157))
    heat = gauss(d-1.3,1.82)*clip(.54+.44*vein+.29*chips+.12*grit)
    heat += (cracks+.54*blur(cracks,2.1))*clip(.76+.26*vein+.21*chips)
    heat *= sstep(-4,-.5,d)
    # Extend the nearest edge colour through each unused corner to protect filtered UVs.
    u = np.clip(r*np.sin(delta),-121*math.sin(half),121*math.sin(half))
    phi = a-delta
    sx = (radius-.65)*np.cos(phi)-u*np.sin(phi)
    sy = (radius-.65)*np.sin(phi)+u*np.cos(phi)
    metal[d<0] = sample(metal,sx[d<0]+128,sy[d<0]+128)
    return quantize(metal),quantize(255*heat)


def shell():
    plates, masks = zip(*(armor(i) for i in range(4)))
    _, y = pixels(256,64)
    grit = noise(256,64,107,31,513,2)
    fold = noise(256,64,7,5,678,5)
    slag = noise(256,64,32,5,800,3)
    seam, oxide = cells(256,64,19,12,456,.12*fold)
    layer = np.sin(.98*y+2*fold+.6*slag)
    raw = .32+.085*grit+.18*oxide+.09*fold+.13*layer+.065*slag
    raw *= (1-.72*gauss(seam,.091))*(.61+.55*gauss(y-9,13))
    wall = tint(clip(raw),(77,92,109)) + tint(clip(.40*slag-.22*grit)*gauss(y-6,3),(109,123,142))
    hot = sstep(39,56,y+3*fold)*clip(.69+.17*grit+.23*slag+.42*gauss(seam,.09))
    hot += .43*gauss(seam,.13)*sstep(20,50,y)*clip(.6+.41*fold)
    hue = np.tile(quantize(wall),(1,4,1))
    heat = np.tile(quantize(255*hot*sstep(62,59,y)),(1,4))
    deliver("shell.png",np.vstack((np.hstack(plates),hue)),.5)
    # Preserve the repeated, already rounded wall exactly through float addition.
    deliver("shell_hot.png",np.vstack((np.hstack(masks),heat)).astype("f8"),.2)


def barrier():
    x,y = pixels(1024,1024)
    r = np.hypot(x-512,y-512)/512
    dot = Image.new("L",(2048,2048))
    pen = ImageDraw.Draw(dot)
    rng = np.random.default_rng(187)
    def point(t,a):
        return np.array([np.sin(t)*np.cos(a),np.sin(t)*np.sin(a),np.cos(t)])
    def project(p):
        return tuple(1024+983.04*p[:2]/np.linalg.norm(p))
    previous, stars = [], []
    for count, t in ((5,.25),(9,.46),(17,.7),(23,.95),(27,1.22),(34,1.47)):
        row = [point(t+rng.uniform(-.08,.08), TAU*(i+rng.uniform(-.26,.26))/count + .13*t) for i in range(count)]
        for j,p in enumerate(row):
            near = sorted(previous, key=lambda v: np.linalg.norm(v-p))
            for q in [row[j-1]] + near[:rng.integers(1,3)]:
                if rng.random() < .23:
                    continue
                arc = [project((1-f)*p+f*q) for f in np.linspace(0,1,12)]
                pen.line(arc,int(rng.uniform(11,39)),width=4)
            u,v = project(p)
            b = rng.uniform(3,9)
            stars.append((u,v,b,int(rng.uniform(42,132))))
        previous = row
    for u,v,b,power in stars:
        pen.ellipse((u-b,v-b,u+b,v+b),power)
        if b > 7.8:
            pen.ellipse((u-2*b,v-2*b,u+2*b,v+2*b),outline=34,width=3)
    web = np.asarray(dot.resize((1024,1024), Image.Resampling.LANCZOS), "f")
    # Schlick falloff on the visible hemisphere, with a reflected arc of sky.
    cosine = np.sqrt(clip(1-(r/.96)**2))
    fresnel = (1-cosine)**5
    angle = np.arctan2(y-512,x-512)
    sky_light = (.5+.5*np.cos(2*angle-1.73))**4
    reflection = gauss(r-.895,.043) + .65*gauss(r-.859,.006)
    light = 139*gauss(r-.96,.005) + 42*gauss(r-.957,.016)
    light += (82*fresnel + 21*clip(r/.96)**9)*sstep(.972,.96,r)
    light += 27*sky_light*reflection + 12*gauss(r-.924,.004)
    light += (web + 109*blur(web/255,4))*sstep(.19,.80,r)*sstep(.975,.946,r)
    deliver("barrier.png",light*sstep(.991,.972,r),.7)


def rubble_rock():
    """Bake the rock used by the fourth tumbling fragment."""
    x,y = pixels(256,256)
    d = np.minimum(253.44-y, ((y-2.56)*.498-abs(x-128))*.895)
    grain = noise(256,256,27,22,28,4)
    ridges = noise(256,256,8,6,35,5)
    gap, value = cells(256,256,4,3,138,.016*ridges)
    slope = noise(256,256,4,3,756,5)
    # Curved fractures alternate between polished and torn surfaces.
    wave = np.hypot((x-60)*.8, (y+27)*.73)
    flow = wave + 14*value + .93*ridges + .16*grain
    shine = (.44+.56*value)*clip(.38+.63*slope)
    body = tint(.18+.28*value+.08*slope+.022*grain, (36,34,53))
    body += tint(shine*(.23+.31*gauss(repeat(flow,57),9)), (61,69,97))
    body += tint(shine*gauss(repeat(flow,8.8),.85), (19,22,32))
    body += tint(gauss(gap-.035,.026)*clip(slope*.57+.14*grain), (67,61,72))
    body *= (1-.68*gauss(gap,.031))[...,None]
    # The wall UV rectangle has a crushed mineral grain without ink.
    inside = sstep(148,167,y+6*ridges+5*slope)*sstep(66,28,abs(y-184)+14*ridges)
    fissure, rock = cells(256,256,21,28,822,.2*ridges)
    rough = clip(.19+grain*.16+.42*rock+.18*slope)*gauss(fissure-.12,.18)
    body += tint(inside*(.66*rough+.16*rock),(70,57,55))
    star = Image.new("L",(512,512))
    pen = ImageDraw.Draw(star)
    pts = [(2*(128+(int(p[0])-2)*15),2*(113+(int(p[1])-2)*14)) for p in STARS[9].split()]
    pen.line(pts, 189, 5)
    for j,(u,v) in enumerate(pts):
        r = 11 if not j else 7
        pen.ellipse((u-r,v-r,u+r,v+r),255)
    # Partial arcs of a celestial chart survive on the margins.
    cx = 219
    for r in (218,234,317):
        pen.arc((cx-r,91-r,cx+r,91+r), 34, 135, 156, 3)
    for th in np.linspace(.77,2.44,25):
        pen.line([(cx+r*math.cos(th),91+r*math.sin(th)) for r in (218,234)],170,3)
    mark = np.asarray(star.resize((256,256), Image.Resampling.LANCZOS),"f")/255
    mark *= sstep(8,20,d) * clip(.91+.25*slope) * sstep(158,148,y)
    body *= (1-.91*blur(mark,.9))[...,None]
    body += tint(mark,(107,64,29)) + tint(clip(mark-np.roll(mark,1,0)),(88,68,46))
    # Keep the hot bevel within five texels of the triangle.
    red = clip(.66+.23*grain+.18*slope)*gauss(d-1.35,3.1)
    body += tint(red,(203,42,13)) + tint(gauss(d-.8,1.2), (169,87,33))
    body += tint(clip(.25+.16*grain)*gauss(d-3,13), (105,22,5))
    body += tint(gauss(gap,.031)*gauss(d,29), (133,38,12))
    # Keep the original dither positions in the second cell of a four-wide row.
    rock = quantize(np.tile(body, (1, 4, 1)))[:, 256:512]
    Image.fromarray(rock).save(WORK / "rubble_rock.png")


def fragment(index):
    """Sample the same engraved dies on both sides of a fractured, solid arc."""
    large = index >= 4
    arc, width, thick, radius, band, u0 = (
        (1.12,.55,.22,2.24,0,37), (.73,.58,.38,2.15,2,659),
        (.89,.45,.15,2.18,1,296), (.91,.72,.26,5,0,531),
        (2.96,.57,.196,2.26,0,459), (2.42,.43,.176,1.75,1,178)
    )[index]
    nu,nv,nd = (1121,272,112) if large else (164,94,41)
    us, vs, depths = [np.linspace(0,1,n,dtype="f") for n in (nu,nv,nd)]
    rng = np.random.default_rng(index+863)
    cuts = []
    for j in (0,1):
        cut = noise(nv,nd,7,3,412+j+index*3,5,.51)
        cut += .55*noise(nv,nd,25,9,3+index*2+j,4,.58)
        line = np.interp(vs, np.linspace(0,1,9), rng.uniform(-1,1,9))
        cut = .019*cut + line*.092 + (depths[:,None]-.5)*rng.uniform(-.14,.14)
        if index == 4 and j == 0:
            cut += (.5-vs)*.36 + (.5-depths[:,None])*.19
        if index == 2:
            cut += (.4-.86*vs) * (1 if not j else -.24)
        cuts.append(cut.astype("f"))
    def distance(u,v,d):
        left = cuts[0][np.rint(d*(nd-1)).astype("i"), np.rint(v*(nv-1)).astype("i")]
        right = cuts[1][np.rint(d*(nd-1)).astype("i"), np.rint(v*(nv-1)).astype("i")]
        return (u-.5)*arc + width*(left*(1-u)**5+right*u**5)
    def form(u,v,d,relief=0,wall=0):
        length = distance(u,v,d)
        r = radius + (.5-v)*width + wall
        if index == 1:
            r = r + .215*sstep(.29,.23,abs(u-.5))*sstep(.53,.1,v)
        if index == 3:
            length = length*(.05+.95*v) + (.5-v)*.16
        theta = length/radius
        z = (.5-d)*(thick+relief*2)
        return np.stack(np.broadcast_arrays(r*np.sin(theta), r*np.cos(theta)-radius, z),-1)
    surfaces = {}
    def face(k, pts, col, heat):
        surfaces[f"v{k}"] = pts.astype("f")
        surfaces[f"c{k}"] = np.broadcast_to(col, pts.shape).astype("f")
        surfaces[f"h{k}"] = np.broadcast_to(clip(heat), pts.shape[:2]).astype("f")
    data = np.load(WORK/f"band{band}.npz")
    if index == 3:
        rock = np.asarray(Image.open(WORK / "rubble_rock.png"), "f")
    for j in (0,1):
        u,v = us[None,:],vs[:,None]
        # Map engravings in arc length, independent of the jagged cuts.
        x = u0 + (distance(u,v,j)+.5*arc)/radius*(2048/math.pi)
        if j:
            x = 2048-x
        y = .5 + v*(len(data["z"])-1)
        border = np.minimum(u,1-u)*arc
        z = sample(data["z"],x,y)*width/len(data["z"])
        col = sample(data["rgb"],x,y)
        if index == 3:
            col = sample(rock,128+245*(u-.5)*v,4+246*v)
            z = .032*np.sin(7*u+4*v)
        z *= sstep(.002,.033,border)*sstep(.00,.053,np.minimum(v,1-v))
        heat = gauss(border,.011)*clip(.34+.22*noise(nu,nv,15,6,90+j,4))
        if index != 3:
            col += tint(sample(data["spec"],x,y),(27,22,12))
            col += tint(sample(data["glyph"],x,y), (65,24,10))
        face(j, form(u,v,j,z),col,heat)
        u,d = us[None,:], depths[:,None]
        x = u0 + (distance(u,j,d)+.5*arc)/radius*(2048/math.pi)
        side = np.load(WORK/f"band{3+j}.npz")
        y = .5+47*d
        wall = sample(side["z"],x,y)*thick/48
        q = np.minimum(d,1-d)
        wall *= sstep(.012,.09,q)*sstep(.002,.033,border)
        col = sample(side["rgb"],x,y)
        if index == 3:
            col = sample(rock,110+50*u,163+d*36)
            wall *= .1
        face(j+2, form(u,j,d,wall=wall*(1-2*j)), col, gauss(border,.018)*.45)
        v,d = vs[None,:],depths[:,None]
        crust = noise(nv,nd,13,6,234+j+index,5,.62)
        vein = noise(nv,nd,7,3,index*21+j,4,.53)
        gap, value = cells(nv,nd,19,7,42+j+index,.10*crust)
        magma = gauss(gap,.095) * (.33+.46*value)
        heat = clip(.25+.32*vein+.15*crust + .35*value - .19)
        heat = (heat**1.65+.68*magma)*(.51+.61*gauss(d-.5,.25))
        heat += gauss(np.minimum(d,1-d),.04)*clip(.40+.21*vein)
        if index == 3:
            heat *= .82
        col = tint(clip(.68+.22*crust), (101,54,38) if index!=3 else (38,38,52))
        face(4+j,form(j,v,d),col,heat)
    np.savez(WORK/f"fragment{index}",**surfaces)


def piece(root, index, mat):
    data = np.load(WORK/f"fragment{index}.npz")
    coords = []
    for j in range(6):
        pts = data[f"v{j}"]
        relief_mesh(root,"fragment",pts,data[f"c{j}"],mat,reverse=j in (0,2,5),hot=data[f"h{j}"])
        coords.append(pts.reshape(-1,3))
    return np.concatenate(coords)


def backlight(sc):
    sky(sc,(.11,.13,.20))
    sc.cycles.max_bounces = 2
    sc.cycles.adaptive_threshold = .026
    for direction, energy, color, angle in (
        ((-.6,.84,.65),2.1,(.68,.79,1),.48),
        ((.34,.27,-1),24,(1,.69,.29),.49),
        ((-.78,-.18,-.62),9,(1,.47,.18),.33)
    ):
        from mathutils import Vector
        light = bpy.data.lights.new("sun","SUN")
        light.energy, light.color, light.angle = energy, color, angle
        ob = bpy.data.objects.new("sun",light)
        ob.rotation_euler = Vector(direction).to_track_quat("Z","Y").to_euler()
        sc.collection.objects.link(ob)


def render_rubble():
    from mathutils import Matrix, Vector
    sc, root = model.reset(2048,2048,14)
    backlight(sc)
    camera(sc,(0,0,12),16)
    mat = bronze(True)
    for i,axis in enumerate(((.71,.65,.27),(.33,1,.48),(-.78,.63,-.31),(.37,.64,-.44))):
        base = bpy.data.objects.new("group", None)
        sc.collection.objects.link(base)
        verts = piece(base,i,mat)
        pivot = (verts.min(axis=0)+verts.max(axis=0))*.5
        scale = .877/np.linalg.norm(verts-pivot,axis=1).max()
        for j in range(16):
            motion = Matrix.Rotation(TAU*j/16,4,Vector(axis)) @ Matrix.Rotation(.39+i*.41,4,'X')
            center = Vector((2*(j%8)-7, 7-4*i-2*(j//8),0))
            for ob in base.children:
                copy = ob.copy()
                copy.parent = root
                copy.matrix_world = (Matrix.Translation(center) @ motion @ Matrix.Scale(scale,4)
                                     @ Matrix.Translation(Vector(-pivot)))
                sc.collection.objects.link(copy)
        for ob in base.children:
            ob.hide_render = True
    model.save(sc,"rubble")
    # The heat pass uses the very same transforms, independently of reflections.
    nodes = mat.node_tree.nodes
    emission = nodes.new("ShaderNodeEmission")
    src = next(n for n in nodes if n.type == "VERTEX_COLOR")
    mat.node_tree.links.new(src.outputs["Alpha"],emission.inputs["Color"])
    mat.node_tree.links.new(emission.outputs[0],nodes["Material Output"].inputs["Surface"])
    sc.cycles.samples = 2
    sc.cycles.use_denoising = False
    model.save(sc,"heat")


def render_wreck(i):
    from mathutils import Euler
    sc, root = model.reset(1536,1152,40)
    backlight(sc)
    points = piece(root,4+i,bronze(True))
    root.rotation_euler = Euler((.47, 1.17, -.83) if i==0 else (-.82,-.87,-.245), "XYZ")
    p = points @ np.asarray(root.rotation_euler.to_matrix()).T
    distance = p[:,2].max() + (1.04 if i==0 else .96)
    xy = p[:,:2]/(distance-p[:,2:])
    lo,hi = xy.min(axis=0),xy.max(axis=0)
    frame = max((hi-lo)/[.956,.70])
    cam = camera(sc,(0,0,distance),1)
    cam.data.type = "PERSP"
    cam.data.lens = 36/frame
    cam.data.shift_x,cam.data.shift_y = (hi+lo)/(2*frame)
    lamp(sc,(-2,2,2),(.76,.85,1),104,1.25)
    lamp(sc,(1.1,1.1,-2),(1,.66,.28),1150,1.04)
    if i == 0:
        lamp(sc,(.26,-2.75,-.9),(1,.76,.51),228,1.25)
    model.save(sc,f"wreck{i}")


def debris():
    rubble_rock()
    for index in range(6):
        fragment(index)
    cycles("rubble")
    color,a = sprite(np.load(WORK/"rubble.npy"),1024,1024)
    hot = np.load(WORK/"heat.npy")[...,0]
    heat = np.asarray(Image.fromarray(hot).resize((1024,1024), Image.Resampling.LANCZOS))
    color += tint(clip(1-blur(a,1.35))**1.45, (.49,.29,.14))
    deliver("rubble.png",rgba(color*255,a),1.2)
    deliver("rubble_hot.png",np.minimum(clip(heat*1.51),a)*255,.3)
    for i in (0,1):
        cycles(f"wreck{i}")
    wreck()


def wreck():
    pieces = []
    for i in (0,1):
        color,a = sprite(np.load(WORK/f"wreck{i}.npy"),1024,768)
        rim = clip(1-blur(a,3.8))
        luma = color @ GRAY
        color += tint((luma-blur(luma,2.1))*.53 + (luma-blur(luma,7.8))*.14, (1,.91,.75))
        color += tint(rim**1.3,(1,.69,.3))
        pieces.append(rgba(color*255,a))
    # Round the metal to the nearest multiple of three. Maximum error is one level.
    atlas = np.hstack(pieces)
    atlas[..., :3] = ((atlas[..., :3].astype("u2")+1)//3)*3
    deliver("wreck.png",atlas,1.3)


def bake():
    EFFECTS.mkdir(exist_ok=True)
    shell()
    seal()
    rings()
    for style in STYLES:
        blade(style)
    debris()
    barrier()


if __name__ == "__main__":
    if "bpy" in sys.modules:
        folder, job = sys.argv[sys.argv.index("--") + 1:]
        WORK = Path(folder)
        model.OUT = folder
        if job == "rings":
            render_rings()
        elif job == "rubble":
            render_rubble()
        elif job.startswith("wreck"):
            render_wreck(int(job[-1]))
    else:
        with tempfile.TemporaryDirectory() as folder:
            WORK = Path(folder)
            bake()
