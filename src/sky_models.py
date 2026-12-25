"""Bake the sky effects with python3 src/sky_models.py.

Requires NumPy, Pillow, Blender 4.5 with OpenVDB and g++ with OpenMP.
Set BLENDER if Blender is outside PATH. ARRAY_THREADS overrides the CPU count.
Keep effects/valley.png and effects/cliffs.png from generate_array_assets.py as inputs.

Outputs in effects/ use width x height in pixels. Sheets run left to right, then down.
HeavenFinale.cs uses the following layouts and constants.

Skyline uses a half-height of 0.375 times the width and a horizon offset of 0.075.
    heaven.jpg          2560x1920 RGB   Cloud sea and peaks. The horizon is at v = 0.60.
    heaven_sky.jpg      1280x960  gray  Overhead lightning on the same view.
    heaven_core.jpg     1280x960  gray  Light from the impact at the horizon.
ForeCloud and Banks use a half-height of 0.15625 times the width.
    cloudbank.png       2560x800  RGBA  Foreground clouds. Tiles horizontally.

Maelstrom and CloudWall wrap u through Tau. The outer edge is at v = 0.
Maelstrom uses 10 bands and 104 steps. The open radius is 1 - 0.87 * v.
    vortex.png          2048x640  RGBA  Storm clouds around the eye.
    vortex_glow.png     1024x320  gray  Lightning inside the storm.
CloudWall uses 128 steps per turn and 64 per half.
    cloudring.png       4096x320  RGBA  Rolling shock front.
    cloudring_glow.png  2048x160  gray  Light on the inside of the front.

Radiance recognises thunder by its width of 2048. Leaders and Thunder use four columns.
    thunder.png         2048x1536 gray  Four 512x1536 bolts ending at the bottom centre.
    cracks.png          1024x1024 gray  Crack disc centred at (0.5, 0.5) for Fractures.
Rift scales each horizontal tile by 2048 / 192 times the cut depth.
    rift.png            2048x192  RGBA  Cut glass with the hot edge at v = 0.

Both sheets use 384x384 cells. Keep the Sheet calls in sync.
    burst.png           1920x1920 RGBA  Fireball, 5x5 cells. Fireball ends at frame 24.
    plume.png           1920x1152 RGBA  Cloud crown, 5x3 cells. Plume anchors v = 0.8 at the foot.

Valley uses a height of 0.5 times the width for these layers.
    valley_light.jpg    1920x960  gray  Reflected light on valley.png.
    cliffs_light.png    1920x960  gray  Reflected light on cliffs.png.
    haze.png            1920x960  RGBA  Fog aligned to valley.png. Reduce halves both axes.
"""
import ctypes
import math
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

import numpy as np

HERE = Path(__file__).resolve()
EFFECTS = HERE.parents[1] / "effects"

if "bpy" in sys.modules:
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(HERE.parent))
    import bpy
    import array_models as models
else:
    from PIL import Image, ImageDraw, ImageFilter


def land(layer):
    # Keep the original lens, terrain, pines and anti-aliasing.
    save = models.save

    def relight(sc, name):
        save(sc, name)
        sc.world = None
        sun = sc.objects["sun"]
        sun.data.type = "POINT"
        sun.data.energy = 180000
        sun.data.color = (1, 1, 1)
        sun.data.shadow_soft_size = 0.69
        a = models.LAND_PITCH
        z = (0.5 - 0.36) * models.LAND_TAN
        sun.location = (0.256 * 38, (math.cos(a) + z * math.sin(a)) * 38,
                        (z * math.cos(a) - math.sin(a)) * 38)
        sc.cycles.max_bounces = 2
        save(sc, "flash_" + layer)

    models.save = relight
    models.land_job(layer, "lit", samples=96)
    models.save = save


def sat(x):
    return np.clip(x, 0, 1)


def smooth(a, b, x):
    t = sat((x - a) / (b - a))
    return t * t * (3 - 2 * t)


def uv(w, h):
    return ((np.arange(w, dtype=np.float32)[None, :] + 0.5) / w,
            (np.arange(h, dtype=np.float32)[:, None] + 0.5) / h)


def blur(a, radius):
    # Use the full integer range to preserve faint light in Pillow.
    peak = max(a.max(), 1e-6)
    im = Image.fromarray(np.uint8(a * (255 / peak) + 0.5))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(radius)), np.float32) * (peak / 255)


def publish(name, pixels, budget, tile=False):
    path = WORK / name
    rng = np.random.default_rng(27)
    if name == "haze.png":
        # Ordered dithering keeps gradients smooth without overwhelming the fog budget.
        ranks = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], np.float32)
        noise = np.tile((ranks + 0.5) / 16, (240, 480))
    else:
        noise = rng.random(pixels.shape[:2], dtype=np.float32)
    if pixels.ndim == 3:
        noise = noise[..., None]
    elif not tile and name != "thunder.png":
        # Keep the full outer JPEG block black to avoid ringing at the border.
        h, w = pixels.shape
        y, x = np.ogrid[:h, :w]
        edge = np.minimum(np.minimum(y, h - 1 - y), np.minimum(x, w - 1 - x))
        pad = 7 if name.endswith(".jpg") else 1
        pixels = pixels * smooth(pad, pad + 9, edge.astype(np.float32))
    data = np.uint8(np.minimum(sat(pixels) * 255 + noise, 255))
    if tile:
        edge = ((data[:, 0].astype(int) + data[:, -1] + 1) // 2).astype(np.uint8)
        data[:, 0] = data[:, -1] = edge
    if name.endswith(".jpg"):
        Image.fromarray(data).save(path, quality=99 if name == "heaven.jpg" else 97, subsampling=0, optimize=True)
    else:
        Image.fromarray(data).save(path, optimize=True)
    size = path.stat().st_size
    print(name, size, data.shape, flush=True)
    if size > budget:
        raise ValueError(f"{name} exceeds {budget}")
    # Stage the final rename on the same filesystem as effects.
    with tempfile.NamedTemporaryFile(dir=EFFECTS, prefix="." + name, delete=False) as f:
        with path.open("rb") as source:
            shutil.copyfileobj(source, f)
    os.chmod(f.name, 0o644)
    os.replace(f.name, EFFECTS / name)


def split_path(rng, a, b, scale, stop):
    x, y = a
    dx, dy = b[0] - x, b[1] - y
    length = math.hypot(dx, dy)
    if length < stop:
        return [a]
    t = rng.uniform(0.35, 0.65)
    r = rng.normal(0, scale * (0.7 if length < 12 else 1.0))
    mid = x + dx * t + dy * r, y + dy * t - dx * r
    return split_path(rng, a, mid, scale, stop) + split_path(rng, mid, b, scale, stop)


def stroke(draw, points, widths, light, ss):
    for (x, y), (u, v), width, level in zip(points, points[1:], widths, light):
        r = max(0.55, width * ss * 0.5)
        color = min(255, round(level * 255))
        draw.line((x * ss, y * ss, u * ss, v * ss), color, round(r * 2))
        if r > 1:
            draw.ellipse((x * ss - r, y * ss - r, x * ss + r, y * ss + r), color)


def bolt(index):
    w, h, ss = 512, 1536, 4
    rng = np.random.default_rng(810 + index)
    guide = [
        [0, 25, -79, -42, -67, 35, 58, -13, 77, 53, 112, 17, 0],
        [0, -57, -13, 38, 22, 115, 17, 32, -37, -121, -59, -88, 0],
        [0, -15, 42, -17, 9, -3, 61, 53, -35, -8, -41, 5, 0],
        [0, -40, 27, -23, 55, 16, 67, -6, -43, -15, -62, 7, 0],
    ][index]
    anchors = [(256 + x, i * 128) for i, x in enumerate(guide)]
    main = []
    for a, b in zip(anchors, anchors[1:]):
        main += split_path(rng, a, b, rng.uniform(0.084, 0.163), 5)
    main.append(anchors[-1])
    # Pin the last few pixels to the moving tip, even at glancing incidence.
    main = [(256 + (x - 256) * min(1, max(0, (min(y, h - y) - 5) / 24)), y) for x, y in main]
    fork = Image.new("L", (w * ss, h * ss))
    pen = ImageDraw.Draw(fork)

    def branch(p, sign, length, angle, width, power, depth):
        x, y = p
        dx = min((478 - x if sign > 0 else x - 34), length * math.sin(angle))
        dy = length * math.cos(angle)
        if dx < 9 or y + dy > h - 2:
            return
        end = x + sign * dx, y + dy
        points = split_path(rng, p, end, rng.uniform(0.103, 0.18), 3) + [end]
        if depth:
            for _ in range(rng.integers(2, 6)):
                j = int((len(points) - 1) * rng.uniform(0.12, 0.86))
                branch(points[j], rng.choice([-1, 1]), length * rng.uniform(0.14, 0.49),
                       rng.uniform(0.16, 1.42), width * 0.58, power * 0.7, depth - 1)
        t = np.linspace(1, 0, len(points))
        stroke(pen, points, width * (0.15 + 0.85 * t ** 0.83) * rng.uniform(0.8, 1.2, len(t)),
               power * (0.14 + 0.86 * t ** 0.48), ss)

    for i in range([42, 36, 10, 55][index]):
        p = main[rng.integers(8, len(main) - 8)]
        sign = rng.choice([-1, 1]) if rng.random() < 0.6 else (1 if p[0] < 256 else -1)
        length = rng.uniform(36, 360 if index < 2 else 275) * rng.uniform(0.52, 1.2)
        angle = rng.uniform(0.92, 1.57) if index == 3 else rng.uniform(0.24, 1.18)
        branch(p, sign, length, angle, rng.uniform(1.55, 3.75) * (0.56 if index == 2 else 1),
               rng.uniform(0.37, 0.91), 2 if length > 115 else 1)
    # Persistent secondary channels separate well before the leader reaches the tip.
    forks = [
        [(0.153, 1, 336, 0.83), (0.52, -1, 410, 0.66), (0.73, 1, 282, 0.45)],
        [(0.05, 1, 260, 0.90), (0.32, -1, 461, 0.67), (0.43, 1, 392, 0.54), (0.67, -1, 366, 0.50)],
        [],
        [(0.09, 1, 287, 1.08), (0.37, -1, 291, 1.39), (0.62, 1, 313, 1.33), (0.83, -1, 280, 1.25)],
    ][index]
    for fraction, sign, length, angle in forks:
        branch(min(main, key=lambda p: abs(p[1] - fraction * h)), sign, length, angle, 4.1, 0.88, 2)
    leader = Image.new("L", fork.size)
    n = len(main)
    width = [6.66, 6.55, 3.6, 4.85][index]
    widths = width * np.interp(np.arange(n), np.linspace(0, n, 42), rng.uniform(0.76, 1.23, 42))
    stroke(ImageDraw.Draw(leader), main, widths * rng.uniform(0.94, 1.05, n), np.ones(n), ss)

    def reduce(im):
        return np.asarray(im.resize((w, h), Image.Resampling.LANCZOS), np.float32) / 255

    core, tree = reduce(leader), reduce(fork)
    hot = np.maximum(core, tree)
    out = 0.89 * hot + 0.18 * blur(hot, 1) + 0.40 * blur(hot, 4) + 0.68 * blur(hot, 13) + 0.72 * blur(core, 42)
    u, _ = uv(w, h)
    return sat(out) * smooth(0.01, 0.075, np.minimum(u, 1 - u))


def thunder():
    publish("thunder.png", np.hstack([bolt(i) for i in range(4)]), 1500000)


def landscape():
    u, v = uv(1920, 960)
    d = np.hypot(u - 0.66, (v - 0.36) / 2)
    falloff = np.exp(-6.8 * d)
    for layer, name in (("near", "cliffs"), ("far", "valley")):
        ref = np.asarray(Image.open(EFFECTS / (name + ".png")), np.float32) / 255
        reference = np.load(WORK / f"land_{layer}_lit.npy")
        cover = sat(reference[..., 3])
        lit = np.load(WORK / f"flash_{layer}.npy")[..., 0]
        lum = ref[..., :3].mean(-1)
        # Air at a silhouette sees more of the source than air in the valleys.
        rim = (1 - blur(cover, 3)) * 0.86 + (1 - blur(cover, 16)) * 0.31
        grazing = sat(0.56 + 4 * (lum - blur(lum, 11)))
        if layer == "near":
            alpha = ref[..., 3]
            if np.any((alpha > 0) & (cover == 0)):
                raise ValueError("Cliff coverage changed")
            face = (1 - np.exp(-3.3 * lit)) ** 0.62
            fog = 0.42 * falloff * smooth(0.08, 0.4, lum)
            light = face * (0.83 + 0.38 * falloff) + fog + rim * (0.56 + falloff)
            light *= smooth(0.035, 0.8, alpha) * smooth(0.95, 0.46, v)
            publish("cliffs_light.png", light, 600000)
        else:
            edge = np.abs(np.diff(cover, axis=0))
            diff = np.abs(np.diff(lum, axis=0))
            alignment = [(diff * np.roll(edge, i, axis=0)).sum() for i in range(-2, 3)]
            if np.argmax(alignment) != 2:
                raise ValueError("Mountain profile changed")
            face = (1 - np.exp(-1.4 * lit)) ** 0.62
            air = falloff * (0.32 + 0.69 * lum) + 0.2 * np.exp(-29 * d)
            stone = (0.58 * face + 0.74 * rim) * (0.53 + falloff) + falloff * 0.39 * lum
            haze = 0.76 * falloff * (0.25 + lum) * grazing
            floor = smooth(0.46, 0.63, v) * smooth(0.08, 0.33, lum + 0.13)
            light = air * (1 - cover) + stone * cover
            light = (1 - floor) * light + floor * haze
            publish("valley_light.jpg", light, 400000)


def cracks():
    rng = np.random.default_rng(507)
    n, ss = 1024, 4
    glass = Image.new("L", (n * ss, n * ss))
    cut = Image.new("L", glass.size)
    pen, side = ImageDraw.Draw(glass), ImageDraw.Draw(cut)

    def fracture(path, width, power):
        line = []
        for a, b in zip(path, path[1:]):
            line += split_path(rng, a, b, rng.uniform(0.046, 0.083), 8)
            dx, dy = b[0] - a[0], b[1] - a[1]
            k = width * rng.uniform(1.2, 4.8) / math.hypot(dx, dy)
            far = a[0] + dx * 0.68 + dy * k, a[1] + dy * 0.68 - dx * k
            side.polygon([(x * ss, y * ss) for x, y in (a, b, far)], int(rng.uniform(16, 58) * power))
        line.append(path[-1])
        taper = np.linspace(1, 0.28, len(line))
        stroke(pen, line, width * taper * rng.uniform(0.61, 1.24, len(line)),
               power * rng.uniform(0.68, 1.25, len(line)), ss)

    mains = []
    for i in range(11):
        angle = (i + rng.uniform(-0.34, 0.34)) * 2 * math.pi / 11
        r = 0
        branch = [(512, 512)]
        stop = rng.uniform(363, 509)
        while r < stop:
            r += rng.uniform(23, 67)
            a = angle + rng.normal(0, 0.051)
            branch.append((512 + r * math.cos(a), 512 + r * math.sin(a)))
            if rng.random() < 0.54:
                p = [branch[-1]]
                a += rng.choice([-1, 1]) * rng.uniform(0.43, 1.24)
                for j in range(rng.integers(2, 6)):
                    a += rng.normal(0, 0.33)
                    l = rng.uniform(12, 52)
                    p.append((p[-1][0] + l * math.cos(a), p[-1][1] + l * math.sin(a)))
                fracture(p, rng.uniform(0.9, 2.0), rng.uniform(0.35, 0.85))
        mains.append(branch)
    for i, path in enumerate(mains):
        for j in (1, 2, 4, 6):
            if rng.random() < (0.78 if j < 3 else 0.33):
                fracture([path[j], mains[i - 1][j]], 1.8, rng.uniform(0.35, 0.8))
    # Compression around the puncture leaves short angular splinters.
    for i, path in enumerate(mains):
        a, b = (np.subtract(p[1], 512) for p in (path, mains[i - 1]))
        for radius in (13, 26, 44):
            if rng.random() < 0.23:
                continue
            p, q = (d * (radius * rng.uniform(0.68, 1.24) / np.linalg.norm(d)) for d in (a, b))
            corner = (p + q) * rng.uniform(0.32, 0.83)
            fracture([p + 512, corner + 512, q + 512], rng.uniform(1.15, 2.6), rng.uniform(0.45, 0.9))
            if rng.random() < 0.74:
                fracture([corner + 512, corner * rng.uniform(1.3, 2.9) + 512], 1.6, 0.65)
    for path in mains:
        fracture(path, rng.uniform(3, 5.5), 1.0)
    u, v = uv(n, n)
    r = 2 * np.hypot(u - 0.5, v - 0.5)
    core = np.asarray(glass.resize((n, n), Image.Resampling.LANCZOS), np.float32) / 255
    bevel = np.asarray(cut.resize((n, n), Image.Resampling.LANCZOS), np.float32) / 255
    light = core + bevel + 0.22 * blur(core, 3) + 0.8 * blur(core, 15) + 0.7 * np.exp(-r * 44)
    publish("cracks.png", light * (1 - r * 0.57) * smooth(0.98, 0.7, r), 700000)


# Cache light per voxel so Cycles only traces the view path.
FIELDS = r"""
#include <algorithm>
#include <cmath>
#include <cstdint>
using namespace std;
struct V {
    float x,y,z;
    V operator+(V b) const {return {x+b.x,y+b.y,z+b.z};}
    V operator-(V b) const {return {x-b.x,y-b.y,z-b.z};}
    V operator*(float t) const {return {x*t,y*t,z*t};}
    float len() const {return sqrtf(x*x+y*y+z*z);}
};
float sq(float x) {return x*x;}
float clip(float x) {return clamp(x,0.f,1.f);}
float ease(float x) {return x*x*(3-2*x);}
float smooth(float a,float b,float x) {return ease(clip((x-a)/(b-a)));}
float mix(float x,float y,float t){return x+(y-x)*t;}
float hash3(uint32_t a) {
    a ^= a>>16; a *= 0x7feb352d; a ^= a>>15; a *= 0x846ca68b; a ^= a>>16;
    return float(int32_t(a))*4.65661287e-10f;
}
float noise(V p) {
    int i=floorf(p.x), j=floorf(p.y), k=floorf(p.z);
    float x=ease(p.x-i), y=ease(p.y-j), z=ease(p.z-k);
    const uint32_t a=0x9e3779b1, b=0x7f4a7c15;
    uint32_t h=i+j*a+k*b;
    auto row=[&](uint32_t n){return mix(hash3(n),hash3(n+1),x);};
    return mix(mix(row(h),row(h+a),y),mix(row(h+b),row(h+b+a),y),z);
}
float fbm(V p,int n,float gain=.52f) {
    float sum=0, amp=1;
    for(int i=0;i<n;i++){
        sum+=amp*noise(p);
        p=V{.8f*p.x+.6f*p.y, .48f*p.x-.64f*p.y+.6f*p.z, .36f*p.x-.48f*p.y-.8f*p.z}*2.03f+V{13,7,19};
        amp*=gain;
    }
    return sum;
}
V turbulence(V p) {
    return {fbm(p,3), fbm(p+V{0,17,4},3), fbm(p+V{8,0,9},3)};
}
// Nearest droplet distance carves small valleys between neighbouring lobes.
float cell(V p) {
    int x=floorf(p.x),y=floorf(p.y),z=floorf(p.z);
    float d=1.5f;
    for(int i=x-1;i<=x+1;i++) for(int j=y-1;j<=y+1;j++) for(int k=z-1;k<=z+1;k++){
        uint32_t h=(i*14329u+j*218843u+k*314159u);
        float t=sq(p.x-i-.5f-.44f*hash3(h))+sq(p.y-j-.5f-.44f*hash3(h+1))+sq(p.z-k-.5f-.44f*hash3(h+2));
        d=min(d,t);
    }
    return sqrtf(d);
}
float cumulus(V p, bool close=false) {
    // Deep cumulus towers rise through a wind-sheared layer of stratus.
    float weather=fbm({.62f*p.x,.55f*p.y,2.32f},3);
    float depth=mix(1.f,.42f,smooth(6,19,p.y));
    float side=smooth(.24f,.8f,fabsf(p.x/p.y))*smooth(7,3,p.y);
    float growth=.57f+(.48f+.19f*side)*smooth(-.44f,.51f,weather);
    float top=-1.21f+.115f*depth*weather+.23f*side;
    p.z=-1.16f+(p.z-top)/(growth*depth);
    if(p.z>-.22f) return 0;
    if(p.z< -2.1f) return 32;
    V q=p+turbulence(p*2.9f)*.085f;
    float base=fbm(V{q.x,q.y,q.z*.53f}*1.15f,3);
    float h=-1.16f-p.z+.38f*base;
    if(h<-.56f) return 0;
    if(h>.55f) return 34;
    V w=q+turbulence(p*12)*.021f;
    h+=.49f*(.55f-cell(w*2.7f))+.17f*(.57f-cell(w*8.3f))+.062f*fbm(w*15,4,.62f);
    h+=.053f*(.50f-cell(w*23))+.024f*fbm(p*49,3,.62f);
    if(close){
        h+=.035f*(.58f-cell(w*57))+.022f*fbm(p*86,3,.61f);
        return 42*smooth(-.092f,.061f,h)*(.68f+.32f*clip(h*4));
    }
    return 34*smooth(-.111f,.098f,h)*(.69f+.31f*clip(h*4));
}

struct Field {
    int nx,ny,nz;
    float step;
    V start;
    float *rho;
    int id(int i,int j,int k) const {return (i*ny+j)*nz+k;}
    V world(int i,int j,int k) const {return start+V{float(i),float(j),float(k)}*step;}
    float sample(V p) const {
        int x=int(p.x), y=int(p.y), z=int(p.z);
        if(x<0||x>=nx-1||y<0||y>=ny-1||z<0||z>=nz-1) return 0;
        auto row=[&](int a,int b) {
            const float *s=rho+id(a,b,z);
            return mix(s[0],s[1],p.z-z);
        };
        return mix(mix(row(x,y),row(x,y+1),p.y-y),mix(row(x+1,y),row(x+1,y+1),p.y-y),p.x-x);
    }
    float optical(V p,V dir,float reach) const {
        float tau=0, ds=step*1.22f;
        dir=dir*(1.f/(step*dir.len()));
        for(float t=0; t<reach && tau<15; t+=ds,ds*=1.19f)
            tau+=sample(p+dir*(t+.5f*ds))*ds;
        return tau;
    }
};
float scatter(float d) {return .66f*expf(-d)+.26f*expf(-d*.32f)+.08f*expf(-d*.105f);}

V turn(V p, float a) {
    float c=cosf(a), s=sinf(a);
    return {p.x*c-p.z*s,p.y,p.x*s+p.z*c};
}
// Stagger the heights of the overlapping cloud pockets.
float mammatus(V q) {
    q=q*6.18f;
    int x=floorf(q.x),z=floorf(q.z);
    float d=-2;
    for(int i=x-1;i<=x+1;i++) for(int k=z-1;k<=z+1;k++){
        uint32_t h=i*3187u+k*182579u;
        float a=q.x-i-.5f-.42f*hash3(h), b=q.z-k-.5f-.42f*hash3(h+1);
        float c=q.y-.34f*hash3(h+2);
        d=max(d,.525f+.2f*hash3(h+3)-sqrtf(a*a+b*b+.65f*c*c));
    }
    return d/7.25f;
}
// Radial stretch compensates for the flattened storm projection.
constexpr float lobeStretch=2.78f;
float pendants(V p) {
    float r=sqrtf(sq(p.x)+sq(p.z)), theta=atan2f(p.z,p.x);
    float d=-1;
    for(int j=0;j<2;j++){
        int n=j ? 43 : 31;
        float u=n*theta/6.2831853f+.35f*j;
        for(int i=int(floorf(u))-1;i<=int(floorf(u))+1;i++){
            uint32_t h=(i+n)%n*733u+19139u*(j+1);
            float a=(u-i-.5f-.26f*hash3(h))*r*(6.2831853f/n);
            float b=(r-(.47f+.205f*j)-.058f*hash3(h+1))/lobeStretch;
            float c=(p.y+.054f-.045f*hash3(h+2))*.81f;
            d=max(d,.057f+.021f*hash3(h+3)-sqrtf(a*a+b*b+c*c));
        }
    }
    return d;
}
float storm(V p) {
    float r=sqrtf(sq(p.x)+sq(p.z));
    if(r<.09f||r>1) return 0;
    // The near side of a pendant projects farther from the eye.
    float drift=1+.55f*p.y*smooth(.18f,.58f,r);
    p.x*=drift;
    p.z*=drift;
    float edge=r;
    r*=drift;
    float wall=smooth(.39f,.138f,r);
    float lift=.32f*expf(-13*(r-.12f));
    if(p.y<lift-.399f||p.y>lift+.193f) return 0;
    float swirl=1.54f*logf(r);
    V w=turn({p.x,0,p.z},-swirl*.41f);
    float weather=fbm(w*4.1f,3);
    float phase=-atan2f(p.z,p.x)+swirl+.154f*weather;
    float trough=.5f+.5f*cosf(3*phase+.35f*sinf(7*phase));
    float banks=.054f*wall*cosf(113*r+1.8f*weather+3*phase);
    float y=p.y-lift+.104f*trough+.032f*weather-banks;
    if(y<-.211f) return 0;
    w.y=y;
    V gust=turbulence(w*7.6f)*.013f;
    V q=turn({p.x,y,p.z},-swirl*.155f-.62f*min(0.f,logf(r/.49f)))+gust;
    q=q+turbulence(q*26)*.0058f;
    auto billow=[](V b){
        float rag=.044f*(.54f-cell(b*14))+.015f*fbm(b*24,4,.6f)+.013f*fbm(b*62,3,.63f);
        return rag+.017f*(.54f-cell(b*38));
    };
    float deck=smooth(.29f,.42f,r);
    float shape=deck<1 ? max(y-.024f,mammatus(q))+billow(q) : 0;
    float fray=.074f*weather+.067f*fbm(w*14,4)+.047f*fbm(q*39,3);
    float rim=.798f+fray-mix(r,edge,.47f);
    if(deck>0){
        // Match the radial aspect of the surface detail to the pendant lobes.
        float scale=1.18f*powf(.96f/r,1-1/lobeStretch);
        V b={p.x*scale,y,p.z*scale};
        V warp=turbulence(b*7.3f)*.012f+turbulence(b*23)*.007f;
        V a=V{p.x,y,p.z}+warp;
        float hood=pendants(a);
        float detail=billow(b+warp);
        shape=mix(shape,max(y-.025f,hood)+.57f*detail,deck);
        rim=max(rim,(hood+.59f*detail)*1.19f-.55f*max(0.f,edge-.836f-.68f*fray));
    }
    shape=min(shape,.19f+lift-p.y);
    float eye=r-.187f+.028f*weather+.036f*fbm(q*16,4)+.018f*fbm(p*57,3)+.013f*cosf(5*phase);
    return 93*smooth(-.022f,.031f,shape)*smooth(-.027f,.043f,rim)*smooth(-.016f,.028f,eye);
}
V stormLight(const Field &f,V p,V q) {
    float r=sqrtf(sq(p.x)+sq(p.z));
    V inner=V{0,-.025f,0}-p;
    V below={.48f-p.x*.37f,-.36f,-.95f-.29f*p.z};
    float flash=0;
    for(V lamp: {V{.46f,-.066f,.18f}, V{.24f,-.128f,-.452f}, V{-.21f,-.079f,-.33f},
                V{-.637f,-.147f,-.063f}, V{-.22f,-.05f,.49f}, V{.135f,-.043f,.337f}}){
        V d=lamp-p;
        float distance=d.len();
        if(distance<.34f){
            // Stop at the light source to avoid concentric bands.
            V ray=d*(1.f/(24*f.step));
            float column=0;
            for(int i=0;i<24;i++) column+=f.sample(q+ray*(i+.5f));
            flash+=expf(-sq(distance/.131f))*scatter(.59f*column*distance/24);
        }
    }
    float sun=scatter(f.optical(q,inner,.49f));
    float sky=scatter(f.optical(q,below,.48f));
    float rim=scatter(f.optical(q,V{0,.21f,0}-p,.32f));
    float rise=smooth(.04f,-.23f,p.y);
    float outer=scatter(f.optical(q,{p.x,.10f,p.z},.45f));
    return {(sun+.44f*rim)*.051f/(.019f+sq(r))+.34f*outer,sky*(.60f+.62f*rise),flash};
}

// Heat fades faster than the expanding smoke.
float fire(V p,float t,V &emission){
    float r=p.len();
    if(r>1.f) return 0;
    float spread=smooth(.02f,.37f,t), flow=smooth(0,.76f,t);
    V a=turn(p,.22f*flow+1.06f*(1-r)*flow);
    V wind=turbulence(a*3.25f+V{0,0,t*.81f});
    V q=a+wind*(.063f+.18f*t);
    q=q+turbulence(q*9+V{0,t,0})*(.037f+.024f*flow);
    V dir=p*(1.f/(r+.07f));
    float jets=fbm(dir*3.56f+V{.72f,0,0}+wind*.24f,3);
    float streamer=fbm(dir*12+wind*(.41f+.73f*flow),3);
    float rough=fbm(q*7.3f+V{2,0,t*.55f},5,.59f);
    float pods=cell(q*3.65f);
    float fractal=fbm(q*24+V{0,1,t},4,.64f);
    float flare=.247f*jets+.091f*streamer;
    float front=.819f-.116f*spread-r+(.28f+.68f*spread)*(.13f*rough+.37f*(.54f-pods)+.043f*fractal)+(.15f+.85f*spread)*flare;
    front+=.15f*smooth(.38f,1,t)*(.72f+jets*.5f);
    float fade=smooth(.41f,1,t);
    float density=smooth(-.056f,.057f,front-.041f*fade)*smooth(1,.89f,r);
    if(density<=0) return 0;
    float coil=fbm(q*4.6f+V{0,-t,.8f},4,.62f);
    float fuel=.22f*rough+.26f*coil+.16f*fractal+.275f*(.58f-pods)+.066f*streamer;
    float hot=1.46f-r*.84f+fuel*(.47f+flow*.71f)+flare*.56f-1.78f*t-.74f*smooth(.171f,-.046f,front);
    hot+=.31f*smooth(.63f,.06f,r)*spread;
    float carbon=smooth(.92f,.39f,hot);
    float shell=smooth(.14f,.59f,r+fuel*.26f)*smooth(.98f,.64f,r);
    float soot=(.16f+.84f*shell)*carbon;
    float temp=max(0.f,hot);
    float gap=smooth(-.28f,.17f,fuel+.31f-fade*.60f+.35f*flare);
    float extinction=((1-carbon)*4+soot*(8+18*flow))*mix(1,gap,spread)*mix(1,.028f,fade);
    float axis=sqrtf(sq(p.x)+sq(p.z));
    extinction*=1-smooth(.32f,.84f,t)*smooth(.63f,.12f,axis+wind.x*.145f);
    emission={sq(sq(temp)),temp*temp,0};
    return density*extinction;
}
V fireLight(const Field &f,V p,V q,V fuel,float t){
    float sun=scatter(f.optical(q,V{.11f,-.92f,.28f},.65f));
    float rim=scatter(.70f*f.optical(q,p*-1.f,p.len()*.61f));
    float direct=rim*smooth(.70f,0,t);
    return {fuel.x+.128f*direct,fuel.y+.32f*direct,.68f*sun+.32f*rim};
}

// The shock front travels along +Z.
float shock(V p) {
    float x=p.x, v=.5f-p.z;
    float gap=min(min(fabsf(x+4.58f),fabsf(x-2.92f)),fabsf(x+.42f));
    float mass=smooth(.015f,.49f,gap);
    float wave=fbm({x*1.28f,.66f,1.06f},3);
    float centre=.41f+.072f*wave;
    float width=.091f+.074f*wave+.056f*mass;
    float s=sqrtf(sq(p.y*1.19f)+sq(v-centre));
    if(s>.419f && (v<.43f || fabsf(p.y)>.25f)) return 0;
    V w=p+turbulence(p*5.8f)*.034f;
    w=w+turbulence(w*21)*.012f;
    float u=w.x*50/12.8f;
    float d=width-s;
    for(int i=int(floorf(u))-1;i<=int(floorf(u))+1;i++){
        uint32_t key=731u+151u*((i+50)%50);
        float radius=.148f+.085f*hash3(key+2);
        float x0=(u-.5f-i-.28f*hash3(key))*.256f;
        float y0=w.y-.078f*hash3(key+1);
        float z0=.5f-w.z-centre+.083f*hash3(key+3);
        float body=radius-sqrtf(sq(x0*.91f)+sq(y0)+sq(z0));
        float head=radius*.74f-sqrtf(sq(x0+.091f*hash3(key+4))+sq(y0+.096f)+sq(z0+.097f));
        float curl=radius*.71f-sqrtf(sq(x0-.072f)+sq(y0+.069f)+sq(z0-.116f));
        d=max(d,max(body,max(head,curl)));
    }
    d-=(1-mass)*.137f;
    if(d<-.13f && v<centre) return 0;
    float a=(v-centre)*4.7f;
    V q={w.x,w.y*cosf(a)+w.z*sinf(a),w.z*cosf(a)-w.y*sinf(a)};
    float rag=.089f*(.55f-cell(q*9.8f))+.053f*(.54f-cell(q*22))+.032f*fbm(q*21,4,.59f)+.022f*fbm(q*59,3);
    // Only large breaks in the wake draw vapour towards the centre.
    float tail=0;
    if(v>centre){
        float stretch=fbm({w.x*3.8f,w.y*5.7f,w.z*1.18f},3);
        float wake=.142f*stretch+.055f-abs(w.y)-.207f*(v-centre);
        tail=smooth(-.042f,.062f,wake+.74f*rag)*smooth(centre,.63f,v)*mass;
    }
    // The faint inner roll must not bridge a gap in the cloud front.
    float roll=3*smooth(.066f,0,s)*smooth(.32f,.92f,mass);
    return (36*smooth(-.035f,.044f,d+rag)+7*tail+roll)*smooth(.969f,.618f,v);
}

// The front lip has to occlude the blade after it has pierced the far side.
template<bool folding> float plume(V p,float frame) {
    float r=sqrtf(sq(p.x)+sq(p.y));
    if(p.z<-.118f||r>.484f) return 0;
    float rise=smooth(1.6f,6.1f,frame), open=smooth(1.7f,5.3f,frame);
    float fall=smooth(6.2f,11.8f,frame), crush=smooth(8,13.5f,frame);
    float lift=rise*(1-fall);
    float tip=.044f+.13f*smooth(0,2.5f,frame)+.501f*lift-.158f*fall;
    if(p.z>tip+.12f) return 0;
    float ux=p.x/(r+.0001f), uy=p.y/(r+.0001f), z=p.z;
    float base=.081f-.013f*open+.246f*crush;
    float spread=.289f*open+.045f*smooth(5,9.6f,frame);
    // Slow the outward spray after the initial breach, before the lips fold over.
    if constexpr(folding){
        base-=.075f*crush;
        spread=.232f*open+.011f*smooth(5,8,frame)-.039f*crush;
    }
    float depth=.048f+.058f*smooth(-.24f,2.3f,frame)+.044f*lift-.085f*fall;
    float floor=.046f-.014f*lift+.095f*crush;
    float dome=.143f-sqrtf(sq(r*.82f)+sq((z-depth*.21f)*.143f/(depth+.014f)));
    float bowl=depth+(.088f+.039f*uy)*lift;
    float h=clip(z/bowl);
    float radius=base+spread*(.092f*h+.618f*h*h);
    float wall=min(.052f+.023f*h-fabsf(r-radius),bowl-z);
    // The heads overtake the sheet, fold over and break off at different times.
    float theta=atan2f(p.y,p.x)/6.2831853f;
    float sector=theta*14-.88f+.141f*lift;
    float tongue=-1, spray=-1;
    if(r>.045f && open>0){
        for(int i=int(floorf(sector))-1;i<=int(floorf(sector))+1;i++){
            uint32_t key=1379u+193u*((i+28)%14);
            float power=hash3(key), lean=hash3(key+1);
            float az=sector-i-.5f-.22f*hash3(key+2);
            float side=smooth(.14f,.92f,fabsf(ux));
            float peak=.107f+.138f*side+.139f*power+.032f*uy;
            float arc=.082f+.047f*open+peak*lift-.092f*fall;
            float reach=base+spread*(.979f+.115f*lean)*(1-.72f*crush);
            float q=clip((z-.018f)/(arc+.001f));
            float a=(r+.02f)*.4488f*(az-.37f*q*lean);
            float b=base+(reach-base)*(.235f*q+.765f*q*q)-r;
            float tube=.058f-.026f*q+.009f*lean;
            tongue=max(tongue,min(tube-sqrtf(sq(a)+sq(b*.89f)),arc-z));
            float crest=arc-.087f*smooth(5.6f,9.4f,frame)*(1-crush);
            float lip=sqrtf(sq(a)+sq(r-reach-.014f)+sq((z-crest)*.87f));
            tongue=max(tongue,.051f+.013f*lean-lip);
            float shed=smooth(3.5f,7.8f,frame)*(1-crush);
            float head=arc+shed*(.112f+.062f*hash3(key+3)+.059f*side)-.086f*fall;
            float bead=sqrtf(sq(a+.022f*shed)+sq(r-reach-.041f*shed)+sq(z-head));
            spray=max(spray,.026f+.007f*power-bead);
            float drift=sqrtf(sq(a-.041f*shed)+sq(r-reach-.050f*shed)+sq(z-crest+.102f*shed));
            spray=max(spray,.022f+.012f*lean-drift);
        }
    }
    float taper=clip(z/(tip+.01f));
    float jet=min(.03f-.019f*taper+.006f*cosf(21*z)-r,(tip-z)*.92f);
    jet+=.008f*sinf(4*theta*6.2831853f+z*13);
    float skirt=min(.023f+.009f*lift-z,base+floor-r);
    float sheet=max(max(wall,tongue),skirt);
    float d=mix(dome,max(jet,sheet),smooth(1.6f,3.2f,frame));
    if(max(d,spray)<-.088f) return 0;
    float drift=(.13f*open+.14f*crush)*smooth(.043f,.265f,r);
    V q=p-V{ux*drift,uy*drift,.19f*lift+.012f*frame};
    q=q+turbulence(q*7)*.028f;
    q=q+turbulence(q*24)*.011f;
    float rag=.064f*(.56f-cell(q*12))+.031f*(.53f-cell(q*29))+.025f*fbm(q*18,4,.6f)+.015f*fbm(q*57,3);
    if constexpr(folding){
        float erosion=smooth(.316f,.437f,r)*(.024f+.032f*crush+.014f*fbm(q*16,3));
        d-=erosion;
        spray-=erosion;
    }
    float clouds=smooth(-.023f,.027f,max(d+rag*(1-.56f*lift*smooth(.135f,.035f,r)),spray+rag*.67f));
    clouds*=1-.73f*lift*smooth(.142f,.067f,r)*smooth(.19f,.39f,z);
    if constexpr(folding) z+=.57f*rag*smooth(.05f,-.04f,z);
    clouds*=smooth(.752f,.677f,z+.20f*p.y)*smooth(.0f,.075f,z+.066f+crush*.084f);
    return 53*clouds*smooth(-.114f,-.015f,z)*smooth(.48f,.435f,r)*mix(1,.103f,crush);
}

// World-space inversion layer in the gap between the near and far ranges.
float fog(V p) {
    if(fabsf(p.x)>.88f*p.y+.24f) return 0;
    float air=.075f+.103f*smooth(.85f,-.11f,p.z);
    float depth=smooth(4.35f,5.16f,p.y)*smooth(8.5f,7.48f,p.y);
    if(p.z>.31f) return air*depth;
    if(p.z< -1.65f) return 1.56f*depth;
    V q=p+turbulence(p*1.37f)*.125f;
    float weather=fbm({p.x*1.17f,p.y*.97f,.12f},3);
    float h=-.89f-p.z+.35f*weather+.31f*(.56f-cell(q*1.57f));
    if(h<-.33f) return air*depth;
    V w=q+turbulence(q*4.4f)*.077f;
    h+=.21f*fbm(w*3.45f,4,.61f)+.133f*(.54f-cell(w*6.7f))+.062f*fbm(p*12,3);
    return (air+smooth(-.2f,.11f,h)*(1.38f+1.82f*smooth(.5f,.0f,h)))*depth;
}

extern "C" void fill(int mode,int frame,int nx,int ny,int nz,float step,V start,float *rho,V *light) {
    Field f{nx,ny,nz,step,start,rho};
    #pragma omp parallel for schedule(dynamic,2)
    for(int i=0;i<nx;i++) for(int j=0;j<ny;j++) for(int k=0;k<nz;k++){
        int l=f.id(i,j,k);
        V p=f.world(i,j,k);
        if(mode==6) rho[l]=fog(p);
        else if(mode==5) rho[l]=frame>4 ? plume<true>(p,frame) : plume<false>(p,frame);
        else if(mode==4){
            float d=shock(p);
            if(p.x< -5.86f) d=mix(d,shock(p+V{12.8f,0,0}),smooth(-5.86f,-6.37f,p.x));
            rho[l]=d;
        }else if(mode==3) rho[l]=fire(p,frame/24.f,light[l]);
        else if(mode==2) rho[l]=storm(p);
        else if(mode==1){
            p.z+=.45f*sq(p.y-2.61f);
            p.z-=.095f*cosf(2.51327f*p.x+.46f)+.035f*cosf(6.28318f*p.x-.91f);
            p.z-=(.246f+.077f*cosf(3.76991f*p.x+.87f))*smooth(2.25f,1.47f,fabsf(p.x));
            float a=cumulus(p,true);
            if(p.x< -1.76f) a=mix(a,cumulus(p+V{5,0,0},true),smooth(-1.76f,-2.48f,p.x));
            rho[l]=a;
        } else if (fabsf(p.x)<.87f*p.y+.82f && p.z>-.55f*p.y-.41f) rho[l]=cumulus(p);
        else rho[l]=0;
    }
    #pragma omp parallel for schedule(dynamic,2)
    for(int i=0;i<nx;i++) for(int j=0;j<ny;j++) for(int k=0;k<nz;k++){
        int l=f.id(i,j,k);
        if(rho[l]<=0) continue;
        V p=f.world(i,j,k), q={float(i),float(j),float(k)};
        if(mode==0 && (fabsf(p.x)>.83f*p.y+.08f || p.z<-.50f*p.y-.04f)) continue;
        if(mode==6){
            float sun=scatter(f.optical(q,{.22f,1,.24f},3));
            light[l]={sun,smooth(.13f,.56f,rho[l]),0};
            continue;
        }
        if(mode==5){
            float sun=scatter(f.optical(q,{.25f,1,.295f},1));
            float sky=scatter(f.optical(q,{.04f,-.2f,1},.64f));
            V axis=V{0,0,.09f+.35f*smooth(2,6,frame)}-p;
            float core=scatter((.074f+.12f*smooth(1,4,frame))*f.optical(q,axis,axis.len()))*expf(-sq(p.x/.12f)-sq(p.z/.56f));
            light[l]={sun,sky,core};
            continue;
        }
        if(mode==4){
            float back=scatter(f.optical(q,{0,.12f,-1},.72f));
            float soft=scatter(f.optical(q,{-.25f,-.63f,-1},.55f));
            light[l]={back,soft,0};
            continue;
        }
        if(mode==3){light[l]=fireLight(f,p,q,light[l],frame/24.f);continue;}
        if(mode==2){light[l]=stormLight(f,p,q);continue;}
        V sky=V{-1.12f,5,4.4f}-p, core=V{1.32f,8.25f,1.98f}-p;
        float s=f.optical(q,{.16f,1,.135f},3.7f);
        if(mode==1){
            light[l]={scatter(s),scatter(f.optical(q,{0,.32f,1},1.8f)),0};
        }else{
            float a=f.optical(q,sky,2.4f);
            float b=f.optical(q,core,3.f);
            light[l]={scatter(s),scatter(a)*32/(sq(sky.len())+2),scatter(b)*16/(sq(core.len())+1)};
        }
    }
}
"""


def kernel():
    path = WORK / "field.so"
    subprocess.run(["g++", "-std=c++17", "-O3", "-ffast-math", "-march=native", "-fopenmp",
                    "-shared", "-fPIC", "-x", "c++", "-", "-o", path], input=FIELDS.encode(), check=True)

    class Vector(ctypes.Structure):
        _fields_ = [(c, ctypes.c_float) for c in "xyz"]

    fill = ctypes.CDLL(str(path)).fill
    fill.argtypes = [ctypes.c_int] * 5 + [ctypes.c_float, Vector] + [ctypes.c_void_p] * 2
    fill.restype = None

    def build(mode, frame, low, high, pitch):
        size = np.ceil((np.array(high) - low) / pitch).astype(int) + 1
        density = np.empty(size, np.float32)
        light = np.zeros((*size, 3), np.float32)
        fill(mode, frame, *size, pitch, Vector(*low), density.ctypes.data, light.ctypes.data)
        return density, light

    return build


def volume(build, name, mode, frame, low, high, pitch):
    import openvdb as vdb

    density, light = build(mode, frame, low, high, pitch)
    print("volume", name, density.shape, density.max(), light.max(), flush=True)
    grids = []
    for key, values, grid in (("density", density, vdb.FloatGrid()), ("incident", light, vdb.Vec3SGrid())):
        grid.name = key
        grid.transform = vdb.createLinearTransform(pitch)
        grid.gridClass = vdb.GridClass.FOG_VOLUME
        grid.saveFloatAsHalf = True
        grid.copyFromArray(values)
        grids.append(grid)
    path = str(WORK / (name + ".vdb"))
    vdb.write(path, grids)
    data = bpy.data.volumes.new(name)
    data.filepath = path
    ob = bpy.data.objects.new(name, data)
    ob.location = low
    bpy.context.scene.collection.objects.link(ob)
    data.render.step_size = pitch * 0.83
    m = models.Mat(name, (0, 0, 0, 1))
    m.t.nodes.remove(m.p)
    m.m.cycles.emission_sampling = "NONE"
    rho = m.node("ShaderNodeAttribute", attribute_name="density").outputs["Fac"]
    color = m.node("ShaderNodeAttribute", attribute_name="incident").outputs["Color"]
    absorb = m.node("ShaderNodeVolumeAbsorption", Color=(0, 0, 0, 1))
    emit = m.node("ShaderNodeEmission")
    m.link(rho, absorb.inputs["Density"])
    m.link(color, emit.inputs["Color"])
    m.link(rho, emit.inputs["Strength"])
    add = m.node("ShaderNodeAddShader")
    m.link(absorb.outputs[0], add.inputs[0])
    m.link(emit.outputs[0], add.inputs[1])
    m.link(add.outputs[0], m.t.nodes["Material Output"].inputs["Volume"])
    data.materials.append(m.m)
    return ob


def scene(w, h, samples):
    sc, _ = models.reset(w, h, samples)
    sc.cycles.use_denoising = sc.cycles.use_adaptive_sampling = False
    sc.cycles.max_bounces = 0
    sc.cycles.volume_max_steps = 2048
    cam = bpy.data.cameras.new("cam")
    cam.sensor_fit = "HORIZONTAL"
    obj = bpy.data.objects.new("cam", cam)
    obj.rotation_euler.x = math.pi / 2
    sc.collection.objects.link(obj)
    sc.camera = obj
    return sc


def spires(sc):
    from mathutils import Vector
    rock = models.Mat("basalt", (0.48, 0.48, 0.48, 1), rough=0.84)
    rock.bump(rock.noise(46, 5, (1, 1, 2.8)), 0.46, 0.028)
    material = rock.done()
    rng = np.random.default_rng(201)
    ns = models.Noise(13)
    n = 244
    i = (np.arange(n - 1)[:, None] * n + np.arange(n - 1)[None, :]).ravel()
    faces = np.stack([i, i + 1, i + n + 1, i + n], -1).tolist()
    for u, depth, radius, top in [(0.099, 6.24, 0.199, 0.33), (0.34, 11.7, 0.18, 0.27),
                                  (0.876, 7.17, 0.213, 0.53)]:
        axis = np.linspace(-3, 3, n)
        x, y = np.meshgrid(axis, axis)
        p = x + depth
        wx = x + 0.38 * ns.fbm(p, y, x * 0, 5)
        wy = y + 0.38 * ns.fbm(p, y, x * 0 + 9, 5)
        crag = ns.fbm(p * 2, y * 2, x * 0 + 3, 6, 0.54, ridged=True)
        z = -2
        for j in range(13):
            dx, dy = rng.uniform(-1.9, 1.9, 2) if j else (0, 0)
            d = np.hypot(wx - dx, wy - dy) * (1 - 0.31 * crag)
            if j:
                d /= rng.uniform(0.32, 0.74)
            h = (top + 1.5) * (rng.uniform(0.35, 0.88) if j else 1)
            z = np.maximum(z, -1.5 + h * np.exp(-0.78 * d ** 2.25) * (1 + 0.095 * crag))
        # Erode isolated needles before the final rock displacement.
        for axis in (0, 1):
            z = 0.5 * z + 0.25 * (np.roll(z, 1, axis) + np.roll(z, -1, axis))
        ledge = ns.fbm(p * 1.7, y * 1.7, z * 12, 5)
        sky_x = (u - 0.5) * 1.6 * depth + radius * (x + 0.28 * ledge)
        sky_y = depth + radius * (y + 0.17 * ledge)
        grid = np.stack((sky_x, sky_y, z + 0.016 * ledge), -1)
        models.add_mesh(None, "spire", grid.reshape(-1, 3), faces, material)
        models.pines(grid, 35, int(depth * 20), depth - 1, depth + 1)
    # Pack the sun, overhead gate and distant core in separate channels.
    for i, (pos, power) in enumerate([((0.16, 1, 0.135), 5), ((-1.12, 5, 4.4), 880), ((1.32, 8.25, 1.98), 660)]):
        light = bpy.data.lights.new("rim", "POINT" if i else "SUN")
        light.color = [int(i == j) for j in range(3)]
        light.energy = power
        lamp = bpy.data.objects.new("rim", light)
        if i:
            lamp.location = pos
            light.shadow_soft_size = 0.33
        else:
            lamp.rotation_euler = (-Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        sc.collection.objects.link(lamp)


def sea(build):
    pitch = 0.0058
    sc = scene(2560, 1920, 8)
    cam = sc.camera.data
    cam.angle = 2 * math.atan(0.8)
    cam.shift_y = 0.075
    spires(sc)
    volume(build, "shelf", 0, 0, (-5.2, 1.2, -1.85), (5.2, 6.22, -0.09), pitch)
    volume(build, "swell", 0, 0, (-17, 6.22, -1.85), (17, 20, -0.09), pitch * 2.3)
    volume(build, "veil", 0, 0, (-44, 20, -1.85), (44, 53, -0.09), pitch * 6.5)
    # A holdout records exactly how much fog stands in front of each rock.
    for ob in sc.objects:
        if ob.type == "MESH":
            ob.is_holdout = True
        if ob.type == "LIGHT":
            ob.hide_render = True
    models.save(sc, "sea")
    for ob in sc.objects:
        if ob.type == "VOLUME":
            ob.hide_render = True
        elif ob.type == "MESH":
            ob.is_holdout = False
        elif ob.type == "LIGHT":
            ob.hide_render = False
    sc.cycles.samples = 96
    sc.cycles.use_adaptive_sampling = True
    sc.cycles.use_denoising = True
    models.save(sc, "peaks")


def bank(build):
    sc = scene(2560, 800, 5)
    cam = sc.camera
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 5
    cam.location = (0, -1, -1.205 + 3.6 * math.tan(0.195))
    cam.rotation_euler.x -= 0.195
    volume(build, "bank", 1, 0, (-2.65, 1.22, -2.3), (2.99, 4.18, -0.13), 0.00335)
    models.save(sc, "bank")


def atmosphere(build):
    save = models.save

    def mist(sc, name):
        sc.world = None
        for ob in sc.objects:
            if ob.type == "MESH":
                ob.is_holdout = True
            if ob.type == "LIGHT":
                ob.hide_render = True
        sc.cycles.use_denoising = sc.cycles.use_adaptive_sampling = False
        sc.cycles.max_bounces = 0
        volume(build, "fog", 6, 0, (-7.5, 4.31, -3.9), (7.5, 8.55, 3.52), 0.037)
        save(sc, "fog")

    models.save = mist
    models.land_job("far", "lit", samples=4)
    models.save = save


def updraft(build):
    for frame in range(15):
        sc = scene(384, 384, 6)
        cam = sc.camera
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = 1
        cam.rotation_euler.x -= 0.20
        cam.location = (0, -2, 0.3 / math.cos(0.20) + 2 * math.tan(0.20))
        name = f"crown{frame:02}"
        volume(build, name, 5, frame, (-0.49, -0.49, -0.12), (0.49, 0.49, 0.805), 0.0031)
        models.save(sc, name)


def shockwave(build):
    sc = scene(4096, 320, 5)
    sc.camera.location.y = -2
    sc.camera.data.type = "ORTHO"
    sc.camera.data.ortho_scale = 12.8
    volume(build, "shock", 4, 0, (-6.58, -0.38, -0.51), (6.58, 0.38, 0.51), 0.00325)
    models.save(sc, "shock")


def storm(build):
    sc = scene(1800, 1800, 5)
    sc.camera.location.y = -2
    sc.camera.data.type = "ORTHO"
    sc.camera.data.ortho_scale = 2
    volume(build, "storm", 2, 0, (-1, -0.41, -1), (1, 0.59, 1), 0.00245)
    models.save(sc, "storm")


def explosion(build, frame):
    sc = scene(384, 384, 5)
    sc.camera.location.y = -3
    sc.camera.data.type = "ORTHO"
    radius = 0.3573 + 0.5917 * (1 - math.exp(-frame * 0.19))
    sc.camera.data.ortho_scale = 2 / radius
    volume(build, f"fire{frame:02}", 3, frame, (-1, -1, -1), (1, 1, 1), 0.0084)
    models.save(sc, f"fire{frame:02}")


def resize(a, w, h):
    return np.asarray(Image.fromarray(a.astype(np.float32)).resize((w, h), Image.Resampling.LANCZOS))


def rgb(c):
    return np.array(c, np.float32) / 255


def air(w, h):
    u, v = uv(w, h)
    rng = np.random.default_rng(42)
    x = np.abs(u - 0.60)
    y = np.abs(0.60 - v)
    glow = np.exp(-x * x * 8)
    c = rgb([4, 6, 19]) + smooth(0, 0.53, v)[..., None] * rgb([35, 25, 44])
    c = c + smooth(0.165, 0, y)[..., None] * rgb([28, 7, 5])
    c = c + np.exp(-y * 25)[..., None] * (rgb([42, 16, 4]) + glow[..., None] * rgb([111, 66, 16]))
    c += np.exp(-y * 77)[..., None] * (rgb([21, 10, 4]) + glow[..., None] * rgb([49, 64, 18]))
    c += np.exp(-y * 42 - x * 9)[..., None] * rgb([56, 57, 41])
    c += np.exp(-(x / 0.043) ** 2 - (y / 0.009) ** 2)[..., None] * rgb([135, 94, 120])

    # Cirrus is sparse near the zenith. Stretch the highest filaments along the wind.
    def wisps(width, height):
        field = 0
        for i in range(7):
            values = rng.standard_normal((height << i, width << i), dtype=np.float32)
            field = field + 0.58 ** i * resize(values, w, h)
        return field

    grain = wisps(10, 13)
    veil = wisps(7, 64)
    shear = v - ((u - 0.56) * (0.36 - v) * 1.02 + grain * 0.025) * (0.72 - v)
    j = np.clip(shear * h, 0, h - 1.001)
    i = j.astype(np.int32)
    k = np.arange(w)
    cloud = veil[i, k] + (j - i) * (veil[i + 1, k] - veil[i, k])
    tint = smooth(0.44, 0.16, v) * (0.39 + 0.93 * smooth(0.15, 0.51, x))
    c += (np.maximum(cloud + 0.75 * grain + 0.32, 0) * tint)[..., None] * rgb([4, 3.5, 5.8])
    c += ((0.55 * grain + cloud) * np.exp(-y * 23))[..., None] * rgb([7, 4, 3])
    c += (wisps(26, 140) * np.exp(-y * 92))[..., None] * rgb([8, 6, 4])
    stars = np.zeros((h, w), np.float32)
    for _ in range(585):
        i = rng.integers(0, w)
        j = rng.integers(0, int(h * 0.36))
        stars[j, i] = rng.uniform(0.04, 0.63) ** 1.35 * (1 - j / (h * 0.36)) ** 0.63
    c += (blur(stars, 0.68) * 3.2 + blur(stars, 2.7) * 2.5)[..., None] * rgb([207, 218, 255])
    return c


def incandescent(color):
    # Keep a warm shoulder until the blue channel also reaches white.
    limit = np.interp(color[..., 2], rgb([0, 80, 140, 205, 255]), rgb([88, 160, 205, 238, 255]))
    color[..., 1] = np.minimum(color[..., 1], limit)
    return color


def heaven():
    w, h = 2560, 1920
    u, v = uv(w, h)
    distance = np.hypot(u - 0.6, 0.75 * (v - 0.6))
    sun, high, core, cover = np.moveaxis(np.maximum(np.load(WORK / "sea.npy"), 0), -1, 0)
    rock, up, glint, mask = np.moveaxis(np.maximum(np.load(WORK / "peaks.npy"), 0), -1, 0)
    cover, mask = sat(cover), sat(mask)
    field = air(w, h)
    spot = np.exp(-11 * distance ** 1.51)
    # Haze separates the near pillars from the distant ones.
    fog = 0.14 + 0.38 * np.exp(-((u - 0.34) / 0.085) ** 2)
    cliff = mask[..., None] * rgb([13, 13, 28]) + sat(up)[..., None] * rgb([23, 27, 41])
    cliff += (mask * fog)[..., None] * rgb([62, 46, 60]) + rock[..., None] ** 0.7 * rgb([221, 128, 54])
    cliff += (mask * spot * smooth(0.55, 0.69, v))[..., None] * rgb([89, 43, 20])
    # At the horizon an anti-aliased holdout can be the only gap in opaque fog.
    backdrop = field * (1 - mask[..., None]) + cliff
    backdrop = backdrop * (1 - smooth(0.617, 0.63, v)[..., None]) + cliff * smooth(0.617, 0.63, v)[..., None] / np.maximum(0.05, mask[..., None])
    cloud = cover[..., None] * rgb([10, 10, 25]) + (high ** 0.89)[..., None] * rgb([43, 53, 82])
    rim = sun ** 1.53 * (0.5 + 1.42 * spot)
    cloud += rim[..., None] * rgb([215, 118, 35]) + (sun * spot)[..., None] * rgb([59, 44, 23])
    depth = np.exp(-np.abs(v - 0.596) * 15)
    cloud += (depth * cover)[..., None] * (rgb([34, 21, 31]) + spot[..., None] * rgb([69, 37, 14]))
    mist = 0.87 * np.exp(-np.maximum(v - 0.618, 0) * 42) + 0.1 * depth
    picture = cloud * (1 - mist[..., None]) + field * (mist * cover)[..., None] + backdrop * (1 - cover[..., None])
    picture += np.exp(-10 * distance ** 1.23)[..., None] * rgb([24, 11, 4])
    bright = sat(picture[..., 0] - 0.56)
    picture += (0.24 * blur(bright, 10) + 0.28 * blur(bright, 49))[..., None] * rgb([255, 167, 80])
    # Grade the unclipped sun by exposure so yellow does not flatten to a plateau.
    red = picture[..., 0]
    active = (red > 0.86) & (np.abs(v - 0.6) < 0.036)
    level = red[active]
    blue = np.interp(level * 255, [220, 262, 350, 464, 554], [66, 80, 140, 205, 255]) / 255
    roll = np.stack([np.minimum(1, level), np.ones_like(level), blue], -1)
    t = (smooth(0.86, 1.035, level) * smooth(0.036, 0.021, np.abs(v[np.nonzero(active)[0], 0] - 0.6)))[:, None]
    picture[active] = picture[active] * (1 - t) + incandescent(roll) * t
    publish("heaven.jpg", picture, 2000000)
    top = np.exp(-((u - 0.36) / 0.32) ** 2 - ((v - 0.74) / 0.29) ** 2)
    hit = np.exp(-((u - 0.60) / 0.37) ** 2 - ((v - 0.69) / 0.29) ** 2)
    high = (1.13 + 0.64 * smooth(0.748, 0.65, v)) * high ** 1.37 + up * (1 - cover) * 0.84
    core = core ** 0.94 + 1.2 * glint ** 0.68 * (1 - cover)
    publish("heaven_sky.jpg", resize(high * top, 1280, 960), 350000)
    publish("heaven_core.jpg", resize(core * hit, 1280, 960), 350000)


def extend(color, a):
    # Give transparent filter taps the nearest neighbouring unassociated colour.
    keep = a >= 0.5 / 255
    color = np.where(keep[..., None], color, 0)
    for _ in range(4):
        for axis, direction in ((0, 1), (0, -1), (1, 1), (1, -1)):
            more = np.roll(keep, direction, axis) & ~keep
            if axis == 0:
                more[0 if direction == 1 else -1] = False
            color[more] = np.roll(color, direction, axis)[more]
            keep |= more
    return color


def cloudbank():
    u, v = uv(2560, 800)
    sun, high, _, a = np.moveaxis(np.maximum(np.load(WORK / "bank.npy"), 0), -1, 0)
    sun = sat(sun / np.maximum(a, 0.012))
    high = sat(high / np.maximum(a, 0.012))
    light = (0.79 + 0.2 * np.cos(2 * np.pi * (u - 0.58))) * sun ** 1.52
    color = rgb([9, 9, 23]) + high[..., None] * rgb([51, 55, 86]) + light[..., None] * rgb([162, 94, 31])
    a = np.maximum(sat(a) * smooth(0.005, 0.082, v), smooth(0.52, 0.648, v))
    # Preserve small shadowed hollows when the foreground fills the lens.
    value = color.mean(-1)
    detail = 0.68 * (value - blur(value, 5)) + 0.36 * (value - blur(value, 1.5))
    color += (detail * smooth(0.14, 0.9, a))[..., None]
    publish("cloudbank.png", np.dstack([extend(color, a), a]), 2500000, tile=True)


def haze():
    u, v = uv(1920, 960)
    terrain = Image.open(EFFECTS / "valley.png").convert("RGB")
    source = np.asarray(terrain, np.float32) / 255
    local = np.asarray(terrain.filter(ImageFilter.GaussianBlur(31)), np.float32) / 255
    cliffs = np.asarray(Image.open(EFFECTS / "cliffs.png").getchannel("A"), np.float32) / 255
    sun, bank, _, a = np.moveaxis(np.maximum(np.load(WORK / "fog.npy"), 0), -1, 0)
    a = sat(a)
    wall = sat(bank / np.maximum(0.04, a))
    key = sat(sun / np.maximum(0.04, a))
    warmth = np.exp(-((u - 0.67) * 3.7) ** 2)
    air = rgb([71, 64, 85]) + warmth[..., None] * rgb([97, 45, 15])
    tint = 0.47 * local + 0.53 * air
    tint += ((key - 0.43) * wall)[..., None] * rgb([108, 78, 55])
    # Let the existing floor fog take over seamlessly at the foot of the ridge.
    floor = smooth(0.53, 0.695, v)[..., None]
    color = tint * (1 - floor) + source * floor
    side = smooth(0.26, 0.48, np.abs(u - 0.5))
    a *= 1 - side * (0.19 + 0.77 * blur(cliffs, 21))
    publish("haze.png", np.dstack([color, a]), 1200000)


def plume():
    _, v = uv(384, 384)
    sheet = np.empty((1152, 1920, 4), np.float32)
    edge = smooth(0.02, 0.1, v) * smooth(0.96, 0.827, v)
    for frame in range(15):
        sun, sky, core, a = np.moveaxis(np.maximum(np.load(WORK / f"crown{frame:02}.npy"), 0), -1, 0)
        light = np.maximum(a, 0.014)
        rim = sat((sun + 0.3 * (sun - blur(sun, 3))) / light) ** 1.38
        fill = sat((sky + 0.39 * (sky - blur(sky, 5))) / light)
        shaft = sat(core / light) * (1 - smooth(2, 8, frame))
        color = rgb([15, 15, 36]) + fill[..., None] * rgb([88, 85, 104])
        color += rim[..., None] * rgb([228, 147, 63]) + shaft[..., None] * rgb([253, 154, 67])
        a = sat(a) * edge * (1 - smooth(9, 14, frame))
        x, y = 384 * (frame % 5), 384 * (frame // 5)
        sheet[y:y + 384, x:x + 384] = np.dstack([extend(incandescent(color), a), a])
    publish("plume.png", sheet, 3000000)


def rift():
    w, h = 2048, 192
    u, v = uv(w, h)
    x, y = u * w, v * h
    rng = np.random.default_rng(925)

    def strata(nx, ny):
        noise = rng.normal(size=(ny, nx)).astype(np.float32)
        return resize(np.tile(noise, (1, 3)), w * 3, h)[:, w:2*w]

    def faces(count, height):
        # Keep a second-nearest distance for the narrow bevel on each fault.
        dx = w / count
        nx, ny = np.int32(x / dx), np.int32(y / height)
        sites = rng.uniform(0.05, 0.95, (int(h / height) + 4, count, 3)).astype(np.float32)
        radius = second = 1e6
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                a, b, c = np.moveaxis(sites[ny+j, (nx+i) % count], -1, 0)
                rx = (x - (nx+i+a)*dx).astype(np.float32)
                ry = (y - (ny+j+b)*height).astype(np.float32)
                dist = np.hypot(rx, ry)
                take = dist < radius
                second = np.minimum(second, np.maximum(radius, dist))
                radius = np.minimum(radius, dist)
                if i == j == -1:
                    px, py, cell = rx, ry, c
                else:
                    px, py, cell = (np.where(take, f, s) for f, s in zip((rx, ry, c), (px, py, cell)))
        return px, py, cell, second - radius

    x = x + 0.31 * y + 1.6 * strata(22, 5) + 0.37 * strata(160, 23)
    a, b, facet, ridge = faces(12, 179)
    c, d, flake, hair = faces(34, 55)
    grain = strata(325, 47)
    # A broad cleavage plane catches a single curved reflection at a shell fracture.
    plane = 0.75 * facet ** 1.64 + 0.11 * (facet > 0.58)
    slope = (a * (facet - 0.6) - b * 0.36) / 105
    angle = 54 * facet
    offset = 63 + 94 * facet
    arc = np.hypot(a - offset*np.sin(angle), b - offset*np.cos(angle)) - offset + 48 * (facet - 0.65)
    curl = np.exp(-np.abs(arc) / 8) * smooth(0.31, 0.86, facet) * smooth(-47, 37, a-b)
    chip = smooth(42, 3, ridge) + 0.81 * smooth(0.63, 0.91, v)
    layer = y + 4.7 * strata(7, 3) + 0.73 * strata(71, 9) + 0.42 * a * (facet - 0.5)
    vein = np.exp(-np.abs(layer - 36) / 1.15) + np.exp(-np.abs(layer - 47) / 2.8)
    value = plane + 0.32 * slope + 0.21 * curl + 0.14 * vein * facet + 0.014 * grain
    value += (0.08 + 0.38 * chip) * (flake - 0.52)
    value = sat(value - 0.19 * smooth(12, 2, ridge)) * (1 - 0.64 * v)
    # Secondary bevels reflect the sky, with narrower glints on grazing facets.
    width = 4 + 11 * flake + 0.06 * c
    bevel = smooth(width, width - 2, ridge)
    highlight = np.exp(-np.abs(ridge - width) * 0.84)
    spec = (0.14 + 0.44 * facet) * np.exp(-(ridge / 2.67)**2) + 0.54 * curl ** 4
    spec += (0.052 + 0.41 * chip) * np.exp(-(hair / 1.7)**2) * flake
    spec += (0.5 * highlight + 0.26 * bevel) * smooth(0.24, 0.95, flake) * smooth(-18, 21, d + c)
    refraction = smooth(0.4, 0.89, flake) * smooth(0.44, 0.1, v)
    spec += 0.155 * np.exp(-np.abs(hair - 7) / 4.5) * refraction
    # The rear edge breaks away in plates, leaving thin projecting shards.
    def chips(n):
        values = rng.uniform(-1, 1, n)
        return np.interp(u*n, np.arange(n), values, period=n).astype(np.float32)

    edge = 173 + 11 * chips(61) + 8 * chips(168) + 4 * chips(431) + 2 * chips(875)
    for centre, width, depth in ((189, 68, 42), (728, 86, 62), (1211, 38, 50), (1640, 121, 69), (1923, 28, 25)):
        edge -= sat(1 - np.abs(u*w-centre) / width) * depth
    edge = edge + 23 * (flake - 0.52) - 11 * smooth(0.4, 0.94, chips(43))
    plate = edge - y
    for centre, width, length, height, turn in ((196, 8, 18, 155, -0.22), (710, 18, 34, 130, 0.42),
            (743, 7, 14, 162, 0.64), (847, 6, 15, 169, -0.24), (1228, 12, 19, 167, 0.17),
            (1617, 10, 21, 145, 0.24), (1672, 21, 29, 140, -0.51), (1638, 7, 9, 134, -0.12)):
        dx = (u * w - centre + turn * (y-height)) / width
        dy = (y - height) / length
        shard = width * np.minimum(1 - np.abs(dx) - (0.68+turn*0.53) * np.abs(dy), 0.62 + dy - dx*turn)
        seam = dx * turn + 0.28 * dy - 0.13
        inside = shard > plate
        spec = np.where(inside, 0.47 * np.exp(-width * np.abs(seam)*1.82), spec)
        value = np.where(inside, 0.045 + sat(seam * width) * 0.33 + 0.08 * flake, value)
        plate = np.maximum(plate, shard)
    a = sat(plate + 0.5) * (0.994 - v * (0.12 + 0.19 * facet)) * smooth(0.99, 0.965, v)
    color = rgb([8, 6, 21]) + value[..., None] * rgb([72, 68, 151])
    color += ((1 - 0.54*v) * spec)[..., None] * rgb([127, 151, 240])
    color += np.exp(-np.maximum(0, plate) / 1.28)[..., None] * rgb([58, 65, 111])

    cracks = Image.new("L", (w*3, h*3))
    draw = ImageDraw.Draw(cracks)

    def vein_path(start, end, width, light):
        points = split_path(rng, start, end, 0.116, 2.7) + [end]
        for shift in (-w, 0, w):
            path = [(px+shift, py) for px, py in points]
            stroke(draw, path, np.linspace(width, 0.33, len(path)), np.linspace(light, 0.05, len(path)), 3)
        return points

    for start in rng.uniform(0, w, 25):
        length = rng.uniform(44, 174)
        p = vein_path((start, 0), (start + length*rng.uniform(-0.94, 0.99), length), rng.uniform(1.5, 3.6), 1)
        for j in range(rng.integers(1, 5)):
            ax, ay = p[rng.integers(1, len(p)*2//3)]
            vein_path((ax, ay), (ax+rng.uniform(-57, 57), ay+rng.uniform(10, 64)), 1.46, 0.77*(1-ay/length))
    fissure = np.asarray(cracks.resize((w, h), Image.Resampling.LANCZOS), np.float32) / 255
    halo = blur(np.pad(fissure, ((0, 0), (20, 20)), mode="wrap"), 4)[:, 20:-20]
    heat = np.exp(-y / 11.2) + 1.67 * fissure + 1.72 * halo
    color += heat[..., None] * rgb([245, 139, 45])
    # Internal reflections pick up the colour of the hot edge.
    bounce = np.exp(-np.abs(ridge-3.5)/3.6) * np.exp(-y / 55) * smooth(0.12, 0.88, flake)
    color += (bounce + 0.136 * refraction)[..., None] * rgb([187, 76, 23])
    color = incandescent(color)
    edge_light = smooth(3.9, 1.5, y)
    color = color * (1 - edge_light[..., None]) + rgb([255, 248, 230]) * edge_light[..., None]
    publish("rift.png", np.dstack([extend(color, a), a]), 900000, tile=True)


def cloudring():
    _, v = uv(4096, 320)
    back, soft, _, cover = np.moveaxis(np.maximum(np.load(WORK / "shock.npy"), 0), -1, 0)
    back = sat(back / np.maximum(cover, 0.014))
    soft = sat(soft / np.maximum(cover, 0.014))
    a = sat(cover) * smooth(0.04, 0.135, v) * smooth(0.96, 0.83, v)
    color = rgb([28, 25, 40]) + soft[..., None] ** 1.34 * rgb([110, 112, 128]) + back[..., None] * rgb([52, 53, 58])
    glow = a * (back * 0.58 + soft ** 2 * 0.16) * smooth(0.19, 0.48, v)
    publish("cloudring.png", np.dstack([extend(color, a), a]), 1800000, tile=True)
    glow = resize(glow, 2048, 160).copy()
    glow[:7] = glow[-7:] = 0
    publish("cloudring_glow.png", glow, 200000, tile=True)


def vortex():
    a = np.load(WORK / "storm.npy")
    u = np.linspace(0, 1, 2048, dtype=np.float32)[None, :]
    _, v = uv(2048, 640)
    r = 1 - v * 0.87
    size = len(a) * 0.5
    x = size * (1 + r * np.cos(2 * np.pi * u)) - 0.5
    y = size * (1 + r * np.sin(2 * np.pi * u)) - 0.5
    i, j = [np.clip(np.int32(p), 0, len(a) - 2) for p in (x, y)]
    fx, fy = (x - i)[..., None].astype(np.float32), (y - j)[..., None].astype(np.float32)
    b = (1 - fy) * ((1 - fx) * a[j, i] + fx * a[j, i + 1]) + fy * ((1 - fx) * a[j + 1, i] + fx * a[j + 1, i + 1])
    sun, sky, flash, cover = np.moveaxis(np.maximum(b, 0), -1, 0)
    fade = smooth(0.006, 0.202, v) * smooth(0.994, 0.955, v)
    alpha = sat(cover) * fade
    sun = sun / np.maximum(cover, 0.02)
    sky = sat(sky / np.maximum(cover, 0.02))
    sky = sat(sky + 0.42 * (sky - blur(np.pad(sky, ((0, 0), (8, 8)), mode="wrap"), 2)[:, 8:-8]))
    color = rgb([16, 15, 28]) + sky[..., None] ** 1.33 * rgb([69, 71, 92])
    color += (sun ** 1.26)[..., None] * rgb([121, 100, 84])
    # The dense central bank lies in the shadow of the outer row.
    color *= (1 - 0.07 * smooth(0.34, 0.48, r) * smooth(0.72, 0.53, r))[..., None]
    # The outer sky light grazes the exposed faces of the last row.
    rose = 0.05 * smooth(0.62, 0.82, r) * sat(3 * sun)
    color += rose[..., None] * (rgb([129, 56, 75]) - color)
    inner = 1 - np.exp(-sun * 1.82)
    glow = (1 - np.exp(-flash * 5) + inner * smooth(0.85, 0.944, v)) * alpha
    publish("vortex.png", np.dstack([extend(incandescent(color), alpha), alpha]), 1800000, tile=True)
    glow = resize(glow, 1024, 320).copy()
    # A Lanczos sidelobe can leak a single gray level into the eye.
    glow[:2] = glow[-2:] = 0
    publish("vortex_glow.png", glow, 300000, tile=True)


def burst():
    u, v = uv(384, 384)
    rad = 2 * np.hypot(u - 0.5, v - 0.5)
    sheet = np.empty((1920, 1920, 4), np.float32)
    for frame in range(25):
        t = frame / 24
        heat, flame, sky, a = np.moveaxis(np.load(WORK / f"fire{frame:02}.npy"), -1, 0)
        # Film response ranges from incandescent carbon to white gold.
        # Preserve hot seams between smoke lobes when the atlas is magnified.
        sky = np.maximum(0, sky + 0.78 * (sky - blur(sky, 7)))
        flame = np.maximum(0, flame + 0.32 * (flame - blur(flame, 3)))
        heat = np.maximum(0, heat + 0.31 * (heat - blur(heat, 3)))
        smoke = rgb([10, 6, 13]) * a[..., None] + sky[..., None] * rgb([92, 72, 88])
        c = smoke + flame[..., None] * rgb([954, 130, 8]) + heat[..., None] * rgb([1120, 1090, 624])
        halo = 0.34 * blur(sat(flame * 4), 5) + 0.38 * blur(sat(flame * 4), 19)
        c += halo[..., None] * rgb([255, 118, 27])
        # Keep the fireball centred as smoke disperses.
        alpha = sat(a + halo)
        dx, dy = 0, 0
        for _ in range(3):
            r = 2 * np.hypot(u - 0.5 - dx / 384, v - 0.5 - dy / 384)
            weight = alpha * smooth(0.953, 0.895, r)
            dx, dy = [384 * np.sum(weight * (p - 0.5)) / weight.sum() for p in (u, v)]
        channels = [Image.fromarray(plane).transform((384, 384), Image.Transform.AFFINE,
                    (1, 0, dx, 0, 1, dy), Image.Resampling.BICUBIC)
                    for plane in (*np.moveaxis(c, -1, 0), alpha)]
        shifted = np.stack([np.asarray(im) for im in channels], -1)
        color = incandescent(sat(shifted[..., :3] / np.maximum(0.007, shifted[..., 3:])))
        alpha = sat(shifted[..., 3]) * smooth(0.953, 0.895, rad) * (1 - 0.62 * smooth(0.63, 1, t))
        y, x = 384 * (frame // 5), 384 * (frame % 5)
        sheet[y:y + 384, x:x + 384] = np.dstack([extend(color, alpha), alpha])
    publish("burst.png", sheet, 4500000)


def bake():
    blender = shutil.which(os.environ.get("BLENDER") or "blender")
    if not blender:
        raise SystemExit("Set BLENDER or put Blender 4.5 on PATH to bake the sky effects.")
    if not shutil.which("g++"):
        raise SystemExit("Put g++ with OpenMP support on PATH to build the volume kernels.")
    threads = str(max(1, int(os.environ.get("ARRAY_THREADS") or os.cpu_count() or 4)))
    env = dict(os.environ, ARRAY_THREADS=threads, OMP_NUM_THREADS=threads, OPENBLAS_NUM_THREADS="1",
               TMPDIR=str(WORK), XDG_CACHE_HOME=str(WORK / "cache"))
    thunder()
    cracks()
    rift()
    for job, encode in (("shock", cloudring), ("plume", plume), ("sea", heaven), ("storm", vortex),
                        ("burst", burst), ("bank", cloudbank), ("land", landscape), ("haze", haze)):
        subprocess.run([blender, "-b", "--factory-startup", "-t", threads, "--python-exit-code", "3",
                        "--python", str(HERE), "--", str(WORK), job], env=env, check=True)
        encode()


if __name__ == "__main__":
    if "bpy" in sys.modules:
        folder, job = sys.argv[sys.argv.index("--") + 1:]
        WORK = Path(folder)
        models.OUT = folder
        if job == "land":
            land("near")
            land("far")
        elif job == "burst":
            build = kernel()
            for frame in range(25):
                explosion(build, frame)
        else:
            {"sea": sea, "bank": bank, "storm": storm, "shock": shockwave, "plume": updraft, "haze": atmosphere}[job](kernel())
    else:
        with tempfile.TemporaryDirectory() as folder:
            WORK = Path(folder)
            bake()
