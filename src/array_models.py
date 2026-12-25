"""3D models of the sword arrays, path traced with Blender Cycles.

Run by generate_array_assets.py inside Blender (tested with 4.5 LTS):
    blender -b --factory-startup --python array_models.py -- <work folder> <job> [<job> ...]

Each job writes <work folder>/<job>.npy: linear, premultiplied RGBA as float32, top row first.
Sword space: the blade lies along y with the tip up, x is the width, z points at the viewer. A sword is S units long.
Every sword is mirrored in x and in z, so half a turn about its axis shows all of it.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

S = 10.0
U0, U1 = -0.02, 1.03        # visible range along the sword. 0 = tip, 1 = pommel. Same as in sword_model.py.
UB, UG = 0.735, 0.765       # end of the blade, middle of the guard

OUT = ""
FLAT_GUARD = 1.0            # below 1, guards are pressed together along the sword. Set for the small swords.


# ---------------------------------------------------------------- scene

def reset(width, height, samples):
    """Empty scene. Returns the scene and the parent of everything that rolls with the sword."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_adaptive_sampling = True
    sc.cycles.adaptive_threshold = 0.01
    sc.cycles.use_denoising = True
    sc.cycles.seed = 7
    sc.cycles.max_bounces = 14
    sc.cycles.transmission_bounces = 12
    sc.cycles.sample_clamp_indirect = 12.0
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = width, height, 100
    sc.render.image_settings.file_format = "OPEN_EXR"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.image_settings.color_depth = "32"
    sc.render.threads_mode = "FIXED"
    sc.render.threads = int(os.environ.get("ARRAY_THREADS", "32"))
    root = bpy.data.objects.new("root", None)
    sc.collection.objects.link(root)
    return sc, root


def camera(sc, y, height, distance):
    """Long lens. The slight perspective fans out the reflections on flat faces."""
    cam = bpy.data.cameras.new("cam")
    cam.sensor_fit = "VERTICAL"
    cam.angle = 2 * math.atan(height / 2 / distance)
    cam.clip_end = 1000
    ob = bpy.data.objects.new("cam", cam)
    ob.location = (0, y, distance)
    sc.collection.objects.link(ob)
    sc.camera = ob


def save(sc, name):
    path = os.path.join(OUT, name + ".exr")
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    os.remove(path)
    np.save(os.path.join(OUT, name + ".npy"), px.reshape(h, w, 4)[::-1])
    print("saved", name, w, h, flush=True)


def studio(sc, back=(0.2, 1.0, 0.6), strength=1.0, clear=False):
    """Reflection world: a white soft box on the upper left, a gold strip on the right, theme colour from behind.
    clear is for see-through blades: they show only what is behind them, so that needs dark and bright parts."""
    w, h = 1024, 512
    th = ((np.arange(w) + 0.5) / w - 0.5) * 2 * math.pi
    ph = ((np.arange(h) + 0.5) / h - 0.5) * math.pi
    th, ph = np.meshgrid(th, ph)
    d = np.stack([-np.cos(th) * np.cos(ph), np.sin(th) * np.cos(ph), np.sin(ph)], -1)

    def box(centre, up, half_w, half_h, soft, rgb):
        c = np.array(centre, float)
        c /= np.linalg.norm(c)
        a = np.cross(np.array(up, float), c)
        a /= np.linalg.norm(a)
        b = np.cross(c, a)
        front = d @ c
        x, y = np.arctan2(d @ a, front), np.arctan2(d @ b, front)
        edge = lambda v, m: 1 / (1 + np.exp(np.clip((np.abs(v) - math.radians(m)) / math.radians(soft), -40, 40)))
        return (edge(x, half_w) * edge(y, half_h) * (front > 0))[..., None] * np.array(rgb)

    sky = np.clip(0.5 + 0.5 * d[..., 1:2], 0, 1)
    e = 0.05 + 0.20 * sky ** 1.5 * np.array([0.70, 0.88, 1.15]) + 0.10 * (1 - sky) * np.array([1.2, 0.8, 0.5])
    e = e + box((-0.80, 0.42, 0.52), (0, 1, 0), 17, 42, 3.0, (8.0, 8.6, 9.2))
    e = e + box((0.86, -0.12, 0.46), (0, 1, 0), 6, 60, 1.5, (11.0, 7.0, 2.9))
    e = e + box((-0.18, 0.10, 1.0), (0, 1, 0), 3.5, 70, 2.5, (1.7, 1.8, 1.9))
    e = e + box((0.25, 0.95, 0.30), (0, 0, 1), 45, 9, 4.0, (3.0, 3.2, 3.5))
    e = e + box((0.0, 0.0, -1.0), (0, 1, 0), 70, 70, 9.0, np.array(back) * (0.22 if clear else 1.5))
    if clear:
        for turn, wide, power in ((-52, 5, 3.0), (-31, 2, 5.0), (-17, 4, 1.3), (-6, 1.5, 2.6), (9, 3, 1.6), (22, 1.5, 6.0), (38, 6, 2.2), (60, 3, 4.0)):
            a = math.radians(turn)
            e = e + box((math.sin(a), 0.12 * math.sin(5 * a), -math.cos(a)), (0.25, 1, 0), wide, 75, 1.2, np.array(back) * power)
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = e
    im = bpy.data.images.new("studio", w, h, float_buffer=True)
    im.pixels.foreach_set(px.ravel())
    world = bpy.data.worlds.new("world")
    sc.world = world
    world.use_nodes = True
    t = world.node_tree.nodes.new("ShaderNodeTexEnvironment")
    t.image = im
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Strength"].default_value = strength
    world.node_tree.links.new(t.outputs["Color"], bg.inputs["Color"])


# ---------------------------------------------------------------- materials

def rgb(r, g, b):
    """sRGB 0-255 to linear."""
    return tuple((c / 255.0) ** 2.2 for c in (r, g, b)) + (1.0,)


class Mat:
    """Principled material with a few shortcuts for wiring."""

    def __init__(self, name, color, metal=0.0, rough=0.3, **inputs):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.t = self.m.node_tree
        self.p = self.t.nodes["Principled BSDF"]
        self.color = self.const(color)
        self.p.inputs["Metallic"].default_value = metal
        self.p.inputs["Roughness"].default_value = rough
        for k, v in inputs.items():
            self.p.inputs[k.replace("_", " ")].default_value = v
        self.normal = None

    def node(self, kind, **kw):
        n = self.t.nodes.new(kind)
        for k, v in kw.items():
            if hasattr(n, k):
                setattr(n, k, v)
            else:
                n.inputs[k].default_value = v
        return n

    def link(self, a, b):
        self.t.links.new(a, b)

    def const(self, color):
        n = self.node("ShaderNodeRGB")
        n.outputs[0].default_value = color
        return n.outputs[0]

    def mix(self, fac, a, b, mode="MIX"):
        n = self.node("ShaderNodeMix", data_type="RGBA", blend_type=mode)
        self.link(fac, n.inputs["Factor"]) if hasattr(fac, "node") else setattr(n.inputs["Factor"], "default_value", fac)
        for v, s in ((a, n.inputs[6]), (b, n.inputs[7])):
            self.link(v, s) if hasattr(v, "node") else setattr(s, "default_value", v)
        return n.outputs[2]

    def math(self, op, a, b=0.0, clamp=False):
        n = self.node("ShaderNodeMath", operation=op, use_clamp=clamp)
        for v, s in ((a, n.inputs[0]), (b, n.inputs[1])):
            self.link(v, s) if hasattr(v, "node") else setattr(s, "default_value", v)
        return n.outputs[0]

    def ramp(self, v, *stops):
        n = self.node("ShaderNodeValToRGB")
        while len(n.color_ramp.elements) < len(stops):
            n.color_ramp.elements.new(0.5)
        for e, (pos, c) in zip(n.color_ramp.elements, stops):
            e.position = pos
            e.color = c if hasattr(c, "__len__") else (c, c, c, 1)
        self.link(v, n.inputs["Fac"])
        return n.outputs["Color"]

    def noise(self, scale, detail=6.0, stretch=(1, 1, 1), distortion=0.0):
        c = self.node("ShaderNodeTexCoord")
        m = self.node("ShaderNodeMapping")
        m.inputs["Scale"].default_value = stretch
        self.link(c.outputs["Object"], m.inputs["Vector"])
        n = self.node("ShaderNodeTexNoise", Scale=scale, Detail=detail, Distortion=distortion)
        self.link(m.outputs["Vector"], n.inputs["Vector"])
        return n.outputs["Fac"]

    def image(self, name):
        """Mask from the work folder, laid over the UV map."""
        im = bpy.data.images.load(os.path.join(OUT, name + ".png"), check_existing=True)
        im.colorspace_settings.name = "Non-Color"
        n = self.node("ShaderNodeTexImage", image=im, extension="CLIP", interpolation="Cubic")
        return n.outputs["Color"]

    def bump(self, height, strength, distance=0.02):
        n = self.node("ShaderNodeBump", Strength=strength, Distance=distance)
        self.link(height, n.inputs["Height"])
        if self.normal:
            self.link(self.normal, n.inputs["Normal"])
        self.normal = n.outputs["Normal"]

    def grime(self, dark, distance=0.12):
        """Darken the recesses, as on old cast metal."""
        ao = self.node("ShaderNodeAmbientOcclusion", samples=12, Distance=distance)
        self.color = self.mix(self.ramp(ao.outputs["AO"], (0.30, 0.0), (0.85, 1.0)), dark, self.color)

    def emit(self, color, strength):
        self.link(color, self.p.inputs["Emission Color"]) if hasattr(color, "node") else setattr(self.p.inputs["Emission Color"], "default_value", color)
        s = self.p.inputs["Emission Strength"]
        self.link(strength, s) if hasattr(strength, "node") else setattr(s, "default_value", strength)

    def done(self):
        self.link(self.color, self.p.inputs["Base Color"])
        if self.normal:
            self.link(self.normal, self.p.inputs["Normal"])
        return self.m


def cast_metal(name, color, dark, rough=0.22, distance=0.12):
    """Polished on the high spots, dark in the recesses, faintly uneven."""
    m = Mat(name, color, metal=1.0, rough=rough)
    m.grime(dark, distance)
    n = m.noise(9.0, 5.0)
    m.link(m.math("ADD", rough - 0.06, m.math("MULTIPLY", n, 0.14)), m.p.inputs["Roughness"])
    m.bump(m.noise(26.0, 4.0), 0.10, 0.01)
    return m.done()


def gem_material(name, color, glow, strength):
    m = Mat(name, color, rough=0.02, IOR=1.75)
    m.p.inputs["Coat Weight"].default_value = 1.0
    m.p.inputs["Coat Roughness"].default_value = 0.01
    # The light sits deep inside, so the stone is bright where one looks straight into it.
    f = m.node("ShaderNodeLayerWeight", Blend=0.42)
    m.emit(glow, m.math("MULTIPLY", m.math("POWER", m.math("SUBTRACT", 1.0, f.outputs["Facing"]), 2.2), strength))
    return m.done()


# ---------------------------------------------------------------- meshes

def add_mesh(root, name, verts, faces, mats, sharp=28.0, index=None, uv=None):
    me = bpy.data.meshes.new(name)
    verts = np.array(verts, float)
    if name in ("leaf", "cloud", "eye", "crystal") and verts[:, 1].max() < -0.5 * S:
        verts[:, 1] = -UG * S + (verts[:, 1] + UG * S) * FLAT_GUARD
    me.from_pydata(verts.tolist(), [], faces)
    for m in mats if isinstance(mats, (list, tuple)) else [mats]:
        me.materials.append(m)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    if index is not None:
        me.polygons.foreach_set("material_index", index)
    if uv is not None:
        layer = me.uv_layers.new(name="uv")
        loops = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", loops)
        layer.data.foreach_set("uv", np.asarray(uv, np.float32)[loops].ravel())
    me.set_sharp_from_angle(angle=math.radians(sharp))
    me.validate()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = root
    return ob


def tube_faces(n, m, caps=True):
    """Quads of n closed rings with m points each."""
    f = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(n - 1) for j in range(m)]
    if caps:
        f += [tuple(range(m))[::-1], tuple(range((n - 1) * m, n * m))]
    return f


def lathe(root, name, profile, mat, flat=1.0, seg=96, sharp=35.0, fine=6):
    """Solid of revolution about y. profile = [(u, radius), ...] in sword lengths. flat squeezes it in z."""
    us, rs = np.array(profile, float).T
    if fine > 1:        # extra rings, so that the smoothing stays local
        t = np.linspace(0, len(us) - 1, (len(us) - 1) * fine + 1)
        us, rs = np.interp(t, np.arange(len(us)), us), np.interp(t, np.arange(len(rs)), rs)
    a = np.arange(seg) / seg * 2 * math.pi
    v = np.stack([np.outer(rs, np.cos(a)), np.repeat(-us[:, None], seg, 1), flat * np.outer(rs, np.sin(a))], -1) * S
    return add_mesh(root, name, v.reshape(-1, 3), tube_faces(len(us), seg), mat, sharp)


def bezier(*p):
    p = [np.array(q, float) for q in p]

    def at(t):
        q = p
        while len(q) > 1:
            q = [a + (b - a) * t for a, b in zip(q, q[1:])]
        return q[0]
    return at


SECTIONS = {
    # Height over the half width, for one face. -1 and 1 are the edges.
    "ridge": lambda s: 1 - np.abs(s),
    "round": lambda s: np.sqrt(np.clip(1 - s * s, 0, 1)),
    # A leaf or feather: raised rib, hollow blades, thin rim.
    "leaf": lambda s: 0.95 * np.exp(-(s / 0.13) ** 2) + 0.60 * np.sqrt(np.clip(1 - np.abs(s) ** 2.4, 0, 1)) - 0.30 * np.exp(-((np.abs(s) - 0.36) / 0.20) ** 2),
    # A scroll: two rolls beside a deep groove.
    "scroll": lambda s: np.sqrt(np.clip(1 - s * s, 0, 1)) * (1 - 0.62 * np.exp(-((np.abs(s) - 0.42) / 0.12) ** 2)),
}


def sweep(root, name, path, width, thick, mat, section="ridge", n=56, m=25, face=(0, 0, 1), fold=0.0, sharp=40.0, sides=(1, -1), depth=(1,)):
    """A leaf, horn or feather along a curve. path(t), width(t), thick(t): t = 0 at the root, 1 at the point. In sword lengths.
    face is the direction the flat side looks to. fold bends both halves away from the rib."""
    s = np.linspace(-1, 1, m)
    prof = np.clip(SECTIONS[section](s), 0.0, None)
    rings = []
    ts = 1 - (1 - np.linspace(0, 1, n)) ** 1.25     # finer near the point
    for t in ts:
        p, q = path(max(0.0, t - 1e-3)), path(min(1.0, t + 1e-3))
        tan = (q - p) / np.linalg.norm(q - p)
        nor = np.array(face, float)
        nor = nor - tan * (nor @ tan)
        nor /= np.linalg.norm(nor)
        side = np.cross(tan, nor)
        c, w, h = path(t), max(width(t), 1e-5), max(thick(t), 1e-5)
        lift = fold * w * np.abs(s)[:, None] * nor
        top = c + np.outer(s * w, side) + np.outer(prof * h, nor) - lift
        low = c + np.outer(s[::-1] * w, side) - np.outer(prof[::-1] * h * 0.8, nor) - lift[::-1]
        rings.append(np.concatenate([top, low[1:-1]]))
    v = np.array(rings).reshape(-1, 3)
    f = tube_faces(len(rings), len(rings[0]))
    for sx in sides:
        for sz in depth:
            q = v * [sx, 1, sz] * S
            add_mesh(root, name, q, f if sx * sz > 0 else [p[::-1] for p in f], mat, sharp)


def tapered(w, belly=0.5, tip=0.9, start=0.45):
    """Width along a leaf: `start` of w at the root, widest near `belly`, pointed at the end."""
    def at(t):
        a = start + (1 - start) * math.sin(min(1.0, t / belly) * math.pi / 2)
        return w * a * (1.0 if t < belly else max(0.0, 1 - ((t - belly) / (1 - belly)) ** 1.7) ** tip)
    return at


def ring_mesh(root, name, u, radius, tube, mat, flat=1.0, squash=1.0, seg=120, m=20):
    """Torus around the axis of the sword."""
    a, b = np.arange(seg) / seg * 2 * math.pi, np.arange(m) / m * 2 * math.pi
    r = radius + tube * np.cos(b)[None, :]
    v = np.stack([r * np.cos(a)[:, None], np.repeat((-u + tube * squash * np.sin(b))[None, :], seg, 0), flat * r * np.sin(a)[:, None]], -1) * S
    f = [(i * m + j, i * m + (j + 1) % m, (i + 1) % seg * m + (j + 1) % m, (i + 1) % seg * m + j) for i in range(seg) for j in range(m)]
    add_mesh(root, name, v.reshape(-1, 3), f, mat, 60)


def ball(root, name, c, r, mat, scale=(1, 1, 1), n=40):
    prof = [(math.pi * i / n) for i in range(n + 1)]
    a = np.arange(2 * n) / (2 * n) * 2 * math.pi
    v = np.array([[math.sin(p) * math.cos(q) * scale[0], math.cos(p) * scale[1], math.sin(p) * math.sin(q) * scale[2]] for p in prof for q in a]) * r + np.array(c, float)
    return add_mesh(root, name, v * S, tube_faces(n + 1, 2 * n, caps=False), mat, 60)


def cabochon(root, u, r, z, stone, metal, beads=20, x=0.0):
    """A domed stone on both faces, in a beaded setting."""
    for sz in (1, -1):
        for sx in ((1, -1) if x else (1,)):
            c = np.array([x * sx, -u, z * sz])
            ball(root, "stone", c, r, stone, (1, 1, 0.62))
            a = np.arange(96) / 96 * 2 * math.pi
            b = np.arange(16) / 16 * 2 * math.pi
            q = r * 1.10 + r * 0.16 * np.cos(b)[None, :]
            v = np.stack([q * np.cos(a)[:, None], q * np.sin(a)[:, None], np.repeat((r * 0.22 * np.sin(b))[None, :], 96, 0)], -1) + c
            add_mesh(root, "bezel", v.reshape(-1, 3) * S,
                     [(i * 16 + j, i * 16 + (j + 1) % 16, (i + 1) % 96 * 16 + (j + 1) % 16, (i + 1) % 96 * 16 + j) for i in range(96) for j in range(16)], metal, 60)
            for i in range(beads):
                t = i / beads * 2 * math.pi
                ball(root, "bead", c + [math.cos(t) * r * 1.42, math.sin(t) * r * 1.42, -0.02 * r * sz], r * 0.13, metal, n=8)


def cord(root, u0, u1, radius, flat, turns, thick, mat, strands=4):
    """Two sets of crossing strands around the grip: the diamond wrap of a sword handle."""
    cu = bpy.data.curves.new("cord", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = thick * S
    cu.bevel_resolution = 3
    cu.materials.append(mat)
    n = int(90 * turns)
    for way in (1, -1):
        for k in range(strands):
            sp = cu.splines.new("POLY")
            sp.points.add(n)
            for i in range(n + 1):
                t = i / n
                a = way * (t * turns + k / strands) * 2 * math.pi
                # The strands weave: each passes over and under the other set.
                r = radius(u0 + (u1 - u0) * t) + thick * (0.55 + 0.42 * way * math.cos(strands * (t * turns * 2) * math.pi))
                sp.points[i].co = (r * math.cos(a) * S, -(u0 + (u1 - u0) * t) * S, r * flat * math.sin(a) * S, 1)
    ob = bpy.data.objects.new("cord", cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = root


def blade(root, width, thick, breaks, height, mats, zone, us=None, centre=None, sharp=16.0, per=7, uv_half=0.05):
    """Loft of the blade.
    width(u), thick(u): half sizes. breaks: creases across half the blade, 0 = middle, 1 = edge.
    height(s, u): relief, 1 = full thickness. zone(s): material index. centre(u): sideways shift."""
    us = np.linspace(0.0005, UB + 0.012, 900) if us is None else us
    half = np.concatenate([np.linspace(a, b, per, endpoint=False) for a, b in zip(breaks, breaks[1:])] + [[breaks[-1]]])
    s = np.concatenate([-half[::-1], half[1:]])
    ring = np.concatenate([s, s[::-1][1:-1]])
    face = np.concatenate([np.ones(len(s)), -np.ones(len(s) - 2)])
    m = len(ring)
    verts, uv = [], []
    for u in us:
        w, t = max(width(u), 2e-5), thick(u)
        c = centre(u) if centre else 0.0
        z = t * np.clip(height(np.abs(ring), u), 0.0, None) * (np.abs(ring) < 0.9999)
        verts.append(np.stack([ring * w + c, np.full(m, -u), face * z], -1) * S)
        # The back is the front turned round, so writing reads the right way on both.
        uv.append(np.stack([0.5 + face * ring * w / (2 * uv_half), np.full(m, 1 - u)], -1))
    mid = (np.abs(ring) + np.abs(np.roll(ring, -1))) / 2
    index = [zone(q) for q in mid] * (len(us) - 1) + [0, 0]
    return add_mesh(root, "blade", np.concatenate(verts), tube_faces(len(us), m), mats, sharp, index, np.concatenate(uv))


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# ---------------------------------------------------------------- shared sword parts

GOLD, OLD_GOLD = rgb(255, 200, 104), rgb(70, 26, 8)
SILVER, OLD_SILVER = rgb(226, 232, 242), rgb(34, 40, 62)

THEME = {   # light from behind, glow of the inlays
    "qingming": ((0.08, 0.84, 0.63), rgb(150, 255, 205)),
    "chixiao": ((1.00, 0.30, 0.08), rgb(255, 120, 30)),
    "zidian": ((0.45, 0.25, 1.00), rgb(178, 150, 255)),
    "shuanghua": ((0.25, 0.70, 1.00), rgb(130, 220, 255)),
    "xuanyuan": ((1.00, 0.70, 0.20), rgb(255, 190, 70)),
}


def engraved(m, name, inlay, glow, strength, depth=0.6):
    """Lay the engraving <name>.png over a blade material.
    red: metal inlay, green: cut lines, blue: light."""
    sep = m.node("ShaderNodeSeparateColor")
    m.link(m.image(name), sep.inputs["Color"])
    r, g, b = sep.outputs["Red"], sep.outputs["Green"], sep.outputs["Blue"]
    dark = m.mix(g, m.color, (0.004, 0.004, 0.006, 1))
    m.color = m.mix(r, dark, inlay)
    m.link(m.math("MAXIMUM", m.p.inputs["Metallic"].default_value, r), m.p.inputs["Metallic"])
    m.bump(m.math("SUBTRACT", r, m.math("MULTIPLY", g, 1.6)), depth, 0.02)
    m.emit(glow, m.math("MULTIPLY", b, strength))


def bevel(s, start, height, bow=1.45):
    """Ground edge from s = start to 1. It gets steeper outwards, so a line of light runs along it at any roll."""
    return height * (1 - (np.clip(s - start, 0, 1) / (1 - start)) ** bow)


def leaves(root, mat, table, section="leaf", fold=0.25, depth=(1, -1)):
    """Rows of (root x, u, z), (middle), (point), width, thickness. Mirrored to both sides and both faces."""
    for p0, p1, p2, w, t in table:
        q = [np.array([p[0], -p[1], p[2]]) for p in (p0, p1, p2)]
        sweep(root, "leaf", bezier(*q), tapered(w), lambda a, t=t: t * (1 - 0.75 * a), mat, section, fold=fold, depth=depth)


def petals(root, mat, u0, u1, r0, r1, count, width, thick, flat, bulge=0.4, section="leaf"):
    """Petals around the axis, from radius r0 at u0 to r1 at u1."""
    for i in range(count):
        a = (i + 0.5) / count * 2 * math.pi
        ca, sa = math.cos(a), math.sin(a) * flat
        at = lambda r, u: np.array([ca * r, -u, sa * r])
        mid = max(r0, r1) * (1 + bulge)
        sweep(root, "petal", bezier(at(r0, u0), at(mid, u0 * 0.45 + u1 * 0.55), at(r1, u1)), tapered(width, 0.45, 0.6, 0.6),
              lambda t: thick * (1 - 0.6 * t), mat, section, n=30, m=17, face=(ca, 0, sa), sides=(1,), depth=(1,))


# ---------------------------------------------------------------- the swords

def bamboo_joint(u):
    node = (u - 0.112) / 0.077
    d = 0.077 * abs(node - np.clip(np.rint(node), 0, 8))
    # A broad swelling under the narrow ridge of each bamboo joint.
    return 0.74 * np.maximum(0, 1 - d / 0.0385) ** 2 + 0.49 * np.exp(-(d / 0.0025) ** 2)


def bamboo_height(k, u):
    return k * (0.0118 + 0.0037 * bamboo_joint(u)) * np.minimum(1.0, u / 0.115)


def bamboo_arcs(k, seed):
    """A tapered discharge on both raised faces. The branches leave the spine at bamboo nodes."""
    rng = np.random.RandomState(seed)
    for face in (-1, 1):
        u = np.linspace(0.752, 0.012, 241)
        taper = np.minimum(1, u / 0.115)
        # Short kinks on a longer wandering path. Keep the trunk on the crown of the spine.
        x = sum(np.interp(u, np.linspace(0, 0.76, n), rng.uniform(-a, a, n))
                for n, a in ((26, 0.0048), (87, 0.0028), (241, 0.0013)))
        z = bamboo_height(k, u)
        path = np.column_stack((k * x * taper, -u, face * (z + 0.00085)))
        width = np.interp(u, np.linspace(0, 0.76, 32), rng.uniform(0.32, 1.12, 32))
        yield path, width * np.minimum(1, u / 0.074)
        for i in range(9):
            j = np.argmin(abs(u - (0.728 - 0.077 * i)))
            t = np.linspace(0, 1, 24)
            end = ((-1) ** i * k * rng.uniform(0.038, 0.069), rng.uniform(0.033, 0.114), face * rng.uniform(-0.005, 0.010))
            fork = path[j] + np.outer(t, end)
            fork[1:] += rng.normal(size=(len(t) - 1, 3)) * [0.0026, 0.0026, 0.0016]
            yield fork, rng.uniform(0.34, 0.79) * (1 - t) ** 0.62


def lightning_curve(root, paths, radius, strength):
    """Keep the arcs separate from the sword so their light can fade independently."""
    curve = bpy.data.curves.new("Golden lightning", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = S * radius
    curve.bevel_resolution = 1
    for points, width in paths:
        line = curve.splines.new("POLY")
        line.points.add(len(points) - 1)
        line.points.foreach_set("co", np.column_stack((points * S, np.ones(len(points)))).astype('f').ravel())
        line.points.foreach_set("radius", np.asarray(width, dtype='f'))
    gold = Mat("golden discharge", rgb(255, 191, 56))
    gold.emit((1.0, 0.51, 0.065, 1.0), strength)
    curve.materials.append(gold.done())
    obj = bpy.data.objects.new(curve.name, curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = root
    obj.visible_shadow = False
    return obj


def qingming(root, big):
    """A bamboo jian with a raised spine and a shallow dished guard."""
    k = 1.0 if big else 0.74

    def jade(name, dark, light, stretch, gloss):
        m = Mat(name, dark, metal=0.69, rough=0.21, Coat_Weight=gloss, Coat_Roughness=0.13)
        clouds = m.noise(5.2, 5.0, (1.9, stretch, 1.9), 0.54)
        grain = m.noise(38.0, 3.0, (2.1, 0.055, 2.1), 0.42)
        dye = m.math("ADD", clouds, m.math("MULTIPLY", grain, 0.38))
        m.color = m.mix(m.ramp(dye, (0.44, 0.0), (0.94, 1.0)), dark, light)
        m.bump(grain, 0.068, 0.003)
        return m

    face = jade("jade", rgb(1, 21, 30), rgb(6, 123, 111), 0.16, 0.18).done()
    bamboo = jade("bamboo", rgb(1, 27, 23), rgb(37, 108, 76), 0.53, 0.18).done()
    cane_mat = jade("bamboo spine", rgb(1, 14, 18), rgb(15, 65, 43), 0.25, 0.12)
    # The UV runs from the pommel to the tip on both faces.
    uv = cane_mat.node("ShaderNodeSeparateXYZ")
    cane_mat.link(cane_mat.node("ShaderNodeTexCoord").outputs["UV"], uv.inputs[0])
    v = cane_mat.math("MINIMUM", uv.outputs["Y"], 0.908)
    phase = cane_mat.math("MULTIPLY", cane_mat.math("SUBTRACT", v, 0.272), math.pi / 0.077)
    joint = cane_mat.math("ABSOLUTE", cane_mat.math("SINE", phase))
    # Catch light on the lip of each node. Keep the valleys dark between pulses.
    band = cane_mat.ramp(joint, (0.019, 1), (0.059, 0))
    cane_mat.color = cane_mat.mix(band, cane_mat.color, rgb(225, 175, 80))
    cane_mat.emit(rgb(255, 188, 52), cane_mat.math("MULTIPLY", band, 1.25))
    polish = Mat("polished jade", rgb(75, 171, 157), metal=0.91, rough=0.14).done()
    bevel = Mat("ice jade bevel", rgb(92, 208, 202), metal=0.85, rough=0.16)
    bevel.emit(rgb(71, 226, 196), 0.35)
    edge = Mat("edge", rgb(189, 252, 231), metal=0.89, rough=0.12)
    edge.emit(rgb(133, 254, 228), 0.73)
    rim = Mat("guard rim", rgb(243, 211, 122), metal=0.94, rough=0.15)
    rim.emit(rgb(255, 197, 73), 0.48)
    rim = rim.done()

    # The two edges stay straight. Only the shoulders curve in below the round guard.
    def width(u):
        tip = min(u / 0.125, 1.0)
        shoulder = min(1, abs(u - 0.737) / 0.019)
        return k * ((0.033 + 0.003 * u / UB) * (1 - (1 - tip) ** 1.45) - 0.009 * math.sqrt(1 - shoulder ** 2))

    facets = (0, 0.33, 0.45, 0.60, 0.68, 0.73, 0.84, 0.965, 1.0)

    def relief(s, u):
        plane = np.interp(s, facets, (0.72, 0.53, 0.55, 0.63, 0.67, 0.585, 0.43, 0.10, 0))
        return np.where(s < 0.73, plane, 0.585 * (1 - (np.maximum(0, s - 0.73) / 0.27) ** 1.54))

    blade(root, width, lambda u: 0.011 * k * min(1, 0.08 + u / 0.115), facets,
          relief, [face, polish, bevel.done(), edge.done()],
          lambda s: 3 if s > 0.965 else 2 if s > 0.84 else 1 if 0.60 < s < 0.68 else 0,
          us=np.linspace(0.0005, 0.756, 950), sharp=7)

    # A bamboo spine in relief on both faces. Each internode pinches in between two flared joints.
    def spine_width(u):
        return k * (0.0070 + 0.0041 * bamboo_joint(u)) * min(1.0, u / 0.115)

    def spine_height(u):
        return bamboo_height(k, u)

    def cane(s, u):
        return np.interp(s, (0, 0.48, 0.78, 0.86, 1), (1, 0.98, 0.89, 0.83, 0))

    ridge = Mat("jade bevel", rgb(78, 180, 144), metal=0.82, rough=0.16)
    ridge.emit(rgb(61, 234, 180), 0.92)
    blade(root, spine_width, spine_height, (0, 0.48, 0.78, 0.86, 1), cane,
          [cane_mat.done(), ridge.done(), face], lambda s: 0 if s < 0.78 else 1 if s < 0.86 else 2,
          us=np.linspace(0.012, 0.752, 1540), per=4, sharp=14)

    def turn(name, profile, mat=bamboo):
        lathe(root, name, [(u, r * k) for u, r in profile], mat)

    def lip(u, r, tube, mat=polish):
        ring_mesh(root, "lip", u, r * k, tube * k, mat)

    # The reverse of the disc is hollow. Its rolled lip catches the light from the pommel end.
    turn("guard", [(0.750, 0.026), (0.753, 0.042), (0.757, 0.068), (0.761, 0.075), (0.764, 0.077),
                   (0.765, 0.077), (0.766, 0.074), (0.769, 0.074), (0.770, 0.077),
                   (0.772, 0.076), (0.774, 0.072), (0.772, 0.069), (0.768, 0.068), (0.763, 0.057),
                   (0.761, 0.046), (0.765, 0.032), (0.772, 0.026), (0.782, 0.020)])
    lip(0.7675, 0.0758, 0.0011, rim)
    lip(0.772, 0.073, 0.0017)
    turn("stem", [(0.769, 0.021), (0.779, 0.020), (0.790, 0.017), (0.856, 0.016),
                  (0.872, 0.018), (0.882, 0.018), (0.892, 0.017), (0.945, 0.019), (0.977, 0.022)])
    for u, r in ((0.785, 0.018), (0.813, 0.0168), (0.836, 0.0165), (0.878, 0.0186), (0.963, 0.0215)):
        turn("joint", [(u - 0.007, r * 0.91), (u - 0.002, r * 1.06), (u, r * 1.095),
                       (u + 0.001, r), (u + 0.003, r * 1.05), (u + 0.007, r * 0.92)])
        lip(u, r * 1.08, 0.00065)
    turn("pommel", [(0.958, 0.019), (0.968, 0.022), (0.979, 0.026), (0.987, 0.034), (0.990, 0.036),
                     (0.998, 0.036), (1.000, 0.033), (1.000, 0.028), (0.995, 0.026), (0.995, 0.018), (0.998, 0.014)])
    lip(0.990, 0.036, 0.0015)
    lip(0.999, 0.033, 0.0011, rim)

    # Small swords roll through these views. The giant carries moving arcs at playback time.
    if not big:
        lightning_curve(root, bamboo_arcs(k, 72), 0.00124, 6.4)


def grip(root, core, wrap, metal, r0=0.0190, waist=0.0030, turns=3.5, flat=0.80):
    """Handle with a crossed cord between two sets of rings."""
    r = lambda u: r0 - waist * math.sin(math.pi * (u - 0.80) / 0.14)
    lathe(root, "grip", [(0.792, r0)] + [(u, r(u)) for u in np.linspace(0.800, 0.940, 24)] + [(0.946, r0)], core, flat=flat, fine=3)
    cord(root, 0.806, 0.934, r, flat, turns, 0.0017, wrap)
    for u in (0.797, 0.942):
        for du, t in ((-0.0055, 0.0020), (0, 0.0036), (0.0055, 0.0020)):
            ring_mesh(root, "band", u + du, r0 + 0.0005, t, metal, flat=flat + 0.02)


def lacquer(name, color, bright):
    m = Mat(name, color, rough=0.35, Coat_Weight=1.0, Coat_Roughness=0.08)
    m.color = m.mix(m.ramp(m.noise(14.0, 4.0), (0.35, 0.0), (0.75, 1.0)), m.color, bright)
    return m.done()


def tip_width(u, w0, tip, power=1.9):
    return w0 * (1 - (1 - min(1.0, u / UB / tip)) ** power)


def chixiao(root):
    """Flame blade: both edges ripple together around a molten seam. Phoenix wings for a guard."""
    amp = lambda u: float(sstep(0.04, 0.28, u)) * (1 - 0.40 * u / UB)
    centre = lambda u: 0.0085 * amp(u) * math.sin(u / UB * math.pi * 6.3)
    width = lambda u: tip_width(u, 0.0500, 0.36, 1.75) * (1 + 0.15 * amp(u) * math.sin(u / UB * math.pi * 12.6 + 0.6))
    thick = lambda u: 0.0175 * min(1.0, 0.18 + u / 0.16)

    def relief(s, u):
        z = np.where(s < 0.56, 1 - 0.22 * s, bevel(s, 0.56, 0.86))
        return z - 0.45 * sstep(0.17, 0.05, s) * float(sstep(0.03, 0.10, u))

    steel = Mat("steel", rgb(64, 12, 8), metal=0.85, rough=0.24)
    steel.bump(steel.noise(16.0, 7.0, (1.6, 0.5, 1.6)), 0.25, 0.02)
    # Lava shines through cracks that get wider towards the seam.
    c = steel.node("ShaderNodeTexCoord")
    v = steel.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", Scale=5.5, Randomness=1.0)
    warp = steel.node("ShaderNodeMapping")
    warp.inputs["Scale"].default_value = (2.1, 0.8, 2.1)
    steel.link(c.outputs["Object"], warp.inputs["Vector"])
    steel.link(warp.outputs["Vector"], v.inputs["Vector"])
    crack = steel.ramp(v.outputs["Distance"], (0.0, 1.0), (0.055, 0.0))
    sep = steel.node("ShaderNodeSeparateColor")
    steel.link(steel.image("engrave_chixiao"), sep.inputs["Color"])
    heat = steel.math("ADD", sep.outputs["Blue"], steel.math("MULTIPLY", crack, sep.outputs["Green"]), clamp=True)
    steel.emit(steel.ramp(heat, (0.0, (0, 0, 0, 1)), (0.30, rgb(255, 40, 6)), (0.65, rgb(255, 130, 24)), (1.0, rgb(255, 226, 140))), steel.math("MULTIPLY", heat, 5.0))
    edge = Mat("edge", rgb(255, 150, 84), metal=1.0, rough=0.14)
    edge.emit(rgb(255, 80, 20), 0.10)
    gold = cast_metal("gold", rgb(255, 176, 84), rgb(84, 16, 4))
    blade(root, width, thick, (0, 0.05, 0.17, 0.56, 1.0), relief, [steel.done(), edge.done()], lambda s: 1 if s > 0.56 else 0, centre=centre)
    lathe(root, "collar", [(UB - 0.022, 0.030), (UB - 0.016, 0.046), (UB - 0.004, 0.043), (UB + 0.008, 0.049), (UG + 0.012, 0.047), (UG + 0.022, 0.034), (UG + 0.034, 0.022)], gold, flat=0.55)
    # Tongues of fire lick up the blade.
    leaves(root, gold, [
        ((0.000, UB, 0.024), (0.016, UB - 0.060, 0.032), (-0.004, UB - 0.120, 0.0175), 0.0120, 0.0062),
        ((0.022, UB, 0.018), (0.050, UB - 0.040, 0.027), (0.026, UB - 0.105, 0.0150), 0.0105, 0.0058),
        ((0.040, UB + 0.006, 0.010), (0.084, UB - 0.020, 0.020), (0.054, UB - 0.110, 0.0060), 0.0105, 0.0058),
    ], "scroll", 0.10)
    # Wings: long primaries behind, short coverts in front.
    leaves(root, gold, [
        ((0.026, UG + 0.004, 0.004), (0.150, UG + 0.060, 0.010), (0.166, UG - 0.120, 0.002), 0.0140, 0.0070),
        ((0.026, UG + 0.000, 0.009), (0.126, UG + 0.036, 0.018), (0.128, UG - 0.118, 0.006), 0.0125, 0.0065),
        ((0.026, UG - 0.004, 0.013), (0.100, UG + 0.014, 0.024), (0.094, UG - 0.104, 0.009), 0.0112, 0.0062),
        ((0.024, UG + 0.012, 0.004), (0.110, UG + 0.076, 0.010), (0.150, UG + 0.000, 0.002), 0.0095, 0.0052),
        ((0.018, UG + 0.020, 0.006), (0.056, UG + 0.080, 0.012), (0.096, UG + 0.052, 0.002), 0.0085, 0.0048),
    ])
    cabochon(root, UG - 0.002, 0.0195, 0.0270, gem_material("gem", rgb(180, 14, 4), rgb(255, 70, 8), 2.2), gold)
    grip(root, lacquer("wood", rgb(40, 6, 4), rgb(110, 16, 8)), gold, gold)
    lathe(root, "pommel", [(0.944, 0.016), (0.950, 0.024), (0.957, 0.0265), (0.965, 0.0210), (0.985, 0.0180), (1.000, 0.0060), (1.006, 0.0010)], gold, flat=0.82)
    petals(root, gold, 0.952, 1.016, 0.0210, 0.0030, 6, 0.0105, 0.0034, 0.82, 0.75, "scroll")


def zidian(root):
    """Lightning blade: barbed steps, a split spine with plasma inside, wings of straight facets."""
    steps = ((0.150, 0.280, 0.30), (0.280, 0.420, 0.34), (0.420, 0.575, 0.36))

    def width(u):
        saw = sum(d * ((u - a) / (b - a)) ** 1.5 for a, b, d in steps if a <= u < b)
        return 0.0445 * min(1.0, u / 0.125) ** 0.85 * (0.74 + saw + 0.14 * float(sstep(0.575, 0.73, u)))

    thick = lambda u: 0.0170 * min(1.0, 0.16 + u / 0.15)

    def relief(s, u):
        z = np.where(s < 0.30, 1 - 0.10 * s, np.where(s < 0.62, 0.97 - 0.62 * (s - 0.30), bevel(s, 0.62, 0.772)))
        return z - 0.55 * sstep(0.20, 0.13, s) * float(sstep(0.05, 0.09, u) * sstep(0.715, 0.700, u))

    steel = Mat("steel", rgb(58, 46, 112), metal=0.95, rough=0.20)
    steel.bump(steel.noise(30.0, 3.0, (4.0, 0.15, 4.0)), 0.10, 0.01)
    engraved(steel, "engrave_zidian", rgb(196, 190, 255), rgb(176, 140, 255), 7.0, 0.4)
    edge = Mat("edge", rgb(206, 200, 255), metal=1.0, rough=0.12)
    alloy = cast_metal("alloy", rgb(196, 194, 238), rgb(26, 12, 70), 0.20)
    # The steps need a sample on both sides of each jump.
    us = np.unique(np.concatenate([np.linspace(0.0005, UB + 0.012, 700)] + [[b - 1e-4, b + 0.0012] for _, b, _ in steps]))
    blade(root, width, thick, (0, 0.13, 0.20, 0.30, 0.62, 1.0), relief, [steel.done(), edge.done()], lambda s: 1 if s > 0.62 else 0, us=us)
    lathe(root, "collar", [(UB - 0.020, 0.022), (UB - 0.014, 0.042), (UB + 0.004, 0.040), (UB + 0.010, 0.046), (UG + 0.012, 0.046), (UG + 0.018, 0.038), (UG + 0.034, 0.022)], alloy, flat=0.56, seg=12, sharp=12, fine=1)
    leaves(root, alloy, [
        ((0.024, UG + 0.010, 0.004), (0.100, UG + 0.044, 0.010), (0.178, UG - 0.104, 0.002), 0.0165, 0.0110),
        ((0.024, UG + 0.004, 0.010), (0.082, UG + 0.022, 0.018), (0.134, UG - 0.100, 0.006), 0.0140, 0.0100),
        ((0.024, UG - 0.004, 0.015), (0.060, UG + 0.000, 0.024), (0.094, UG - 0.088, 0.010), 0.0120, 0.0090),
        ((0.022, UG + 0.016, 0.004), (0.070, UG + 0.040, 0.010), (0.112, UG + 0.066, 0.002), 0.0105, 0.0075),
        ((0.014, UB + 0.002, 0.022), (0.022, UB - 0.040, 0.028), (0.013, UB - 0.120, 0.0170), 0.0100, 0.0075),
        ((0.034, UB + 0.004, 0.010), (0.056, UB - 0.030, 0.018), (0.050, UB - 0.100, 0.0060), 0.0105, 0.0075),
    ], "ridge", 0.0)
    cabochon(root, UG - 0.002, 0.0190, 0.0275, gem_material("gem", rgb(70, 10, 190), rgb(130, 50, 255), 2.4), alloy)
    grip(root, lacquer("wood", rgb(16, 8, 40), rgb(50, 30, 110)), alloy, alloy)
    lathe(root, "pommel", [(0.944, 0.016), (0.952, 0.026), (0.962, 0.026), (0.972, 0.018), (0.990, 0.012), (1.012, 0.0008)], alloy, flat=0.82, seg=8, sharp=12, fine=1)
    petals(root, alloy, 0.950, 1.000, 0.022, 0.022, 4, 0.0085, 0.0050, 0.82, 0.25, "ridge")


def crystal(root, base, tip, r, mat, seg=6, seed=0, shoulder=0.72):
    """A hexagonal crystal with uneven faces and a slanted point."""
    rng = np.random.RandomState(seed)
    base, tip = np.array(base, float), np.array(tip, float)
    t = (tip - base) / np.linalg.norm(tip - base)
    a = np.cross(t, [0.0, 0.0, 1.0])
    a /= np.linalg.norm(a)
    b = np.cross(t, a)
    ang = (np.arange(seg) + rng.uniform(-0.16, 0.16, seg)) / seg * 2 * math.pi
    rad = r * rng.uniform(0.80, 1.12, seg)
    rings = []
    for f, q in ((0.0, 0.75), (0.30, 1.0), (shoulder, 0.92), (1.0, 0.015)):
        along = f + (0.10 * (rng.uniform(size=seg) - 0.5) if f == shoulder else 0)
        rings.append(base + np.outer(np.ones(seg) * along, tip - base) + q * (np.outer(rad * np.cos(ang), a) + np.outer(rad * np.sin(ang), b)))
    v = np.concatenate(rings)
    return v, tube_faces(4, seg)


def crystals(root, mat, table, seed=0):
    for i, (p0, p1, r) in enumerate(table):
        v, f = crystal(root, (p0[0], -p0[1], p0[2]), (p1[0], -p1[1], p1[2]), r, mat, seed=seed + i)
        for sx in (1, -1) if abs(p1[0]) > 1e-6 else (1,):
            for sz in (1, -1):
                add_mesh(root, "crystal", v * [sx, 1, sz] * S, f if sx * sz > 0 else [q[::-1] for q in f], mat, 1.0)


def shuanghua(root):
    """Ice: clear facets around a frozen white core. Crystals grow out of the guard and the edges."""
    wu = (0, 0.060, 0.140, 0.235, 0.350, 0.450, 0.590, 0.750)
    wv = (0, 0.55, 0.80, 0.93, 0.86, 1.0, 0.92, 1.0)
    width = lambda u: 0.0500 * float(np.interp(u, wu, wv))
    thick = lambda u: 0.0200 * min(1.0, 0.16 + u / 0.17)
    # The crease wanders from side to side, so every facet has its own tilt.
    cu = (0, 0.075, 0.150, 0.250, 0.340, 0.445, 0.560, 0.660, 0.760)
    cv = (0.30, 0.52, 0.30, 0.56, 0.32, 0.58, 0.34, 0.54, 0.40)

    def relief(s, u):
        c = float(np.interp(u, cu, cv))
        return np.where(s < c, 1 - 0.30 * s / c, 0.70 * (1 - s) / (1 - c))

    ice = Mat("ice", rgb(196, 236, 255), rough=0.03, IOR=1.33, Transmission_Weight=1.0)
    ice.bump(ice.noise(7.0, 5.0, (1.5, 0.6, 1.5)), 0.12, 0.03)
    fog = ice.node("ShaderNodeVolumeAbsorption", Density=0.75)
    fog.inputs["Color"].default_value = rgb(96, 190, 255)
    ice.link(fog.outputs[0], ice.t.nodes["Material Output"].inputs["Volume"])
    ice = ice.done()
    # The two sides of the blade are almost parallel, so clear ice would look like flat glass there.
    # Cut its surface into long splinters, each with its own tilt and depth of blue, with frost along the joints.
    shell = Mat("shell", rgb(120, 200, 250), rough=0.05, IOR=1.33, Transmission_Weight=0.80, Coat_Weight=0.5, Coat_Roughness=0.03)
    where = shell.node("ShaderNodeTexCoord")
    grid = shell.node("ShaderNodeMapping")
    grid.inputs["Scale"].default_value = (1.5, 0.17, 1.5)
    shell.link(where.outputs["Object"], grid.inputs["Vector"])
    cells = shell.node("ShaderNodeTexVoronoi", Scale=3.6, Randomness=1.0)
    joint = shell.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", Scale=3.6, Randomness=1.0)
    for n in (cells, joint):
        shell.link(grid.outputs["Vector"], n.inputs["Vector"])
    one = shell.node("ShaderNodeSeparateColor")
    shell.link(cells.outputs["Color"], one.inputs["Color"])
    shell.color = shell.mix(one.outputs[0], rgb(34, 118, 214), rgb(142, 214, 252))
    shell.color = shell.mix(shell.ramp(joint.outputs["Distance"], (0.0, 0.55), (0.022, 0.0)), shell.color, rgb(236, 250, 255))
    tilt = shell.node("ShaderNodeVectorMath", operation="SUBTRACT")
    shell.link(cells.outputs["Color"], tilt.inputs[0])
    tilt.inputs[1].default_value = (0.5, 0.5, 0.5)
    lean = shell.node("ShaderNodeVectorMath", operation="SCALE", Scale=0.55)
    shell.link(tilt.outputs[0], lean.inputs[0])
    total = shell.node("ShaderNodeVectorMath", operation="ADD")
    shell.link(shell.node("ShaderNodeNewGeometry").outputs["Normal"], total.inputs[0])
    shell.link(lean.outputs[0], total.inputs[1])
    unit = shell.node("ShaderNodeVectorMath", operation="NORMALIZE")
    shell.link(total.outputs[0], unit.inputs[0])
    shell.normal = unit.outputs[0]
    shell = shell.done()
    core = Mat("core", rgb(150, 214, 255), rough=0.45, Subsurface_Weight=0.6, Subsurface_Scale=0.2)
    core.color = core.mix(core.ramp(core.noise(5.0, 9.0, (3.0, 0.7, 3.0), 1.2), (0.40, 0.0), (0.66, 1.0)), rgb(24, 96, 190), rgb(214, 242, 255))
    engraved(core, "engrave_shuanghua", rgb(240, 250, 255), rgb(150, 225, 255), 3.4, 0.5)
    core = core.done()
    silver = cast_metal("silver", SILVER, OLD_SILVER, 0.18)
    us = np.unique(np.concatenate([np.linspace(0.0005, UB + 0.012, 60), cu[:-1], wu[1:-1]]))
    blade(root, width, thick, (0, 0.25, 0.45, 0.60, 0.80, 1.0), relief, [shell], lambda s: 0, us=us, sharp=1.5, per=2)
    blade(root, lambda u: 0.66 * width(max(0.0, u - 0.03)), lambda u: 0.45 * thick(u), (0, 0.5, 1.0), lambda s, u: 1 - 0.8 * s, [core], lambda s: 0, sharp=1.5)
    crystals(root, ice, [
        ((0.036, 0.300, 0.0), (0.070, 0.215, 0.004), 0.0085), ((0.036, 0.330, 0.0), (0.059, 0.275, -0.004), 0.0062),
        ((0.038, 0.500, 0.0), (0.078, 0.405, 0.004), 0.0095), ((0.038, 0.535, 0.0), (0.066, 0.475, -0.004), 0.0070),
        ((0.028, UG + 0.004, 0.004), (0.178, UG - 0.046, 0.010), 0.0165), ((0.026, UG - 0.004, 0.008), (0.140, UG - 0.104, 0.016), 0.0150),
        ((0.024, UG - 0.010, 0.012), (0.088, UG - 0.128, 0.018), 0.0130), ((0.026, UG + 0.012, 0.004), (0.124, UG + 0.040, 0.008), 0.0120),
        ((0.022, UG + 0.018, 0.006), (0.078, UG + 0.072, 0.008), 0.0100), ((0.030, UB + 0.004, 0.014), (0.050, UB - 0.120, 0.014), 0.0110),
        ((0.000, UB + 0.004, 0.020), (0.000, UB - 0.110, 0.021), 0.0105), ((0.016, UB + 0.004, 0.020), (0.022, UB - 0.075, 0.022), 0.0080),
    ], 3)
    lathe(root, "collar", [(UB - 0.014, 0.034), (UB - 0.008, 0.046), (UB + 0.004, 0.044), (UB + 0.010, 0.048), (UG + 0.012, 0.047), (UG + 0.020, 0.036), (UG + 0.034, 0.022)], silver, flat=0.56)
    leaves(root, silver, [
        ((0.020, UB, 0.022), (0.036, UB - 0.030, 0.029), (0.030, UB - 0.070, 0.0200), 0.0070, 0.0045),
        ((0.030, UG + 0.002, 0.016), (0.074, UG + 0.012, 0.027), (0.108, UG - 0.026, 0.020), 0.0080, 0.0050),
        ((0.028, UG + 0.012, 0.014), (0.056, UG + 0.036, 0.022), (0.086, UG + 0.036, 0.014), 0.0070, 0.0045),
    ])
    cabochon(root, UG - 0.002, 0.0190, 0.0275, gem_material("gem", rgb(20, 120, 220), rgb(60, 190, 255), 1.6), silver)
    grip(root, lacquer("wood", rgb(10, 34, 70), rgb(26, 84, 140)), silver, silver)
    lathe(root, "pommel", [(0.944, 0.016), (0.951, 0.025), (0.960, 0.026), (0.968, 0.017)], silver, flat=0.82)
    v, f = crystal(root, (0, -0.962, 0), (0, -1.018, 0), 0.017, ice, seed=9, shoulder=0.5)
    add_mesh(root, "crystal", v * S, f, ice, 1.0)


def volute(x0, u0, r, turns, start, z, way=1):
    """Spiral that winds in to its eye. The outer end is at angle `start`."""
    def at(t):
        a = start + way * turns * 2 * math.pi * t
        q = r * (1 - 0.86 * t ** 0.8)
        return np.array([x0 + q * math.cos(a), -u0 + q * math.sin(a), z + 0.004 * t])
    return at


def xuanyuan(root):
    """Imperial sword: broad gold blade, sun, moon and stars between twin fullers, a guard of clouds and dragon horns."""
    width = lambda u: tip_width(u, 0.0560, 0.27) * (1 - 0.07 * math.sin(min(1.0, u / UB) * math.pi) ** 2)
    thick = lambda u: 0.0180 * min(1.0, 0.18 + u / 0.16)

    def relief(s, u):
        z = np.where(s < 0.72, 1 - 0.16 * s, bevel(s, 0.72, 0.885))
        z = z - 0.34 * np.exp(-((s - 0.56) / 0.075) ** 2) * float(sstep(0.075, 0.13, u) * sstep(0.715, 0.695, u))
        return z

    panel = Mat("panel", rgb(206, 126, 34), metal=1.0, rough=0.24)
    panel.bump(panel.noise(24.0, 4.0, (3.0, 0.2, 3.0)), 0.08, 0.01)
    engraved(panel, "engrave_xuanyuan", rgb(255, 232, 170), rgb(255, 120, 30), 1.6, 0.9)
    edge = Mat("edge", rgb(255, 228, 164), metal=1.0, rough=0.12)
    gold = cast_metal("gold", GOLD, rgb(96, 34, 8), 0.20)
    blade(root, width, thick, (0, 0.44, 0.50, 0.56, 0.62, 0.72, 1.0), relief, [panel.done(), edge.done()], lambda s: 1 if s > 0.72 else 0, uv_half=0.05)
    lathe(root, "collar", [(UB - 0.026, 0.036), (UB - 0.020, 0.051), (UB - 0.012, 0.047), (UB + 0.002, 0.046), (UB + 0.008, 0.052), (UG + 0.014, 0.052), (UG + 0.022, 0.040), (UG + 0.034, 0.022)], gold, flat=0.55)
    # Horns: rounded, grooved, sweeping up beside the blade.
    leaves(root, gold, [
        ((0.030, UG + 0.004, 0.002), (0.168, UG + 0.060, 0.006), (0.170, UG - 0.128, 0.002), 0.0165, 0.0125),
        ((0.030, UG - 0.004, 0.010), (0.112, UG + 0.020, 0.018), (0.108, UG - 0.098, 0.006), 0.0130, 0.0100),
    ], "scroll", 0.0)
    leaves(root, gold, [
        ((0.000, UB, 0.025), (0.000, UB - 0.060, 0.033), (0.000, UB - 0.118, 0.0185), 0.0150, 0.0065),
        ((0.022, UB, 0.020), (0.046, UB - 0.034, 0.029), (0.036, UB - 0.088, 0.0170), 0.0115, 0.0058),
    ])
    # Clouds: three volutes on each side.
    for x0, u0, r, start, z, w in ((0.070, UG + 0.022, 0.0230, 2.6, 0.014, 0.0062), (0.113, UG + 0.020, 0.0190, 2.9, 0.010, 0.0054), (0.066, UG - 0.026, 0.0170, 3.6, 0.018, 0.0048)):
        sweep(root, "cloud", volute(x0, u0, r, 1.55, start, z), lambda t, w=w: w * (1 - 0.35 * t), lambda t, w=w: w * (1.1 - 0.3 * t), gold, "round", n=90, m=15, depth=(1, -1))
        for sx in (1, -1):
            for sz in (1, -1):
                ball(root, "eye", (sx * x0, -u0, sz * (z + 0.004)), w * 1.05, gold, n=12)
    cabochon(root, UG - 0.002, 0.0205, 0.0280, gem_material("gem", rgb(170, 6, 6), rgb(255, 34, 10), 1.7), gold, beads=24)
    grip(root, lacquer("wood", rgb(54, 6, 6), rgb(130, 20, 14)), gold, gold)
    lathe(root, "pommel", [(0.944, 0.016), (0.950, 0.026), (0.956, 0.027), (0.962, 0.0225), (0.980, 0.0265), (0.992, 0.0250), (1.002, 0.0140), (1.008, 0.0010)], gold, flat=0.82)
    petals(root, gold, 0.960, 1.004, 0.0225, 0.0130, 8, 0.0092, 0.0034, 0.82, 0.22)


SWORDS = {"qingming": qingming, "chixiao": chixiao, "zidian": zidian, "shuanghua": shuanghua, "xuanyuan": xuanyuan}
SLIM = 0.55     # the small swords of the wheels are the large ones, squeezed

HALF_WIDTH, FRAME_H, ROLL_FRAMES = 0.105, 720, 16
GIANT_HALF_WIDTH, GIANT_H, GIANT_FRAMES = 0.19, 1200, 9


def sword_job(style, big, view, scale=1.0, samples=256):
    height, hw = (GIANT_H, GIANT_HALF_WIDTH) if big else (FRAME_H, HALF_WIDTH)
    height = int(height * scale)
    sc, root = reset(int(round(2 * hw * height / (U1 - U0))), height, samples)
    studio(sc, THEME[style][0], clear=style == "shuanghua")
    # Look along the bamboo sword from behind the handle. Keep the tip and pommel at the same UVs.
    pitch = math.radians(22) if big and style == "qingming" else 0
    distance = 2.4 if pitch else 5.0
    middle = (U0 + U1) / 2
    scale_y = math.cos(pitch) * distance / (distance - (1 - middle) * math.sin(pitch))
    camera(sc, -middle * S * scale_y, (U1 - U0) * S * scale_y, distance * S)
    if style == "qingming":
        qingming(root, big)
    else:
        global FLAT_GUARD
        FLAT_GUARD = 1.0 if big else 0.62
        SWORDS[style](root)
        if not big:
            root.scale = (SLIM, 1, SLIM)
    root.rotation_mode = "YXZ"
    root.rotation_euler = (-pitch, math.radians(view * (90.0 / (GIANT_FRAMES - 1) if big else 180.0 / ROLL_FRAMES)), 0)
    save(sc, "%s_%s_%d" % ("giant" if big else "sword", style, view))


# ---------------------------------------------------------------- cast plates and crystal

def plate_job(name, samples=96):
    """Neutral cast metal from the height map <work folder>/<name>_height.npy. Empty where the height is negative.
    One unit is half the height of the map."""
    hmap = np.load(os.path.join(OUT, name + "_height.npy"))
    ny, nx = hmap.shape
    sc, root = reset(nx, ny, samples)
    studio(sc, (0.4, 0.4, 0.4))
    y, x = np.mgrid[0:ny, 0:nx]
    co = np.stack([(x + 0.5) * 2 / ny - nx / ny, 1 - (y + 0.5) * 2 / ny, np.maximum(hmap, 0.0)], -1).reshape(-1, 3)
    i = (np.arange(ny - 1)[:, None] * nx + np.arange(nx - 1)[None, :]).ravel()
    quads = np.stack([i, i + nx, i + nx + 1, i + 1], -1)
    quads = quads[(hmap.ravel()[quads] >= 0).all(1)].astype(np.int32)
    me = bpy.data.meshes.new("plate")
    me.vertices.add(len(co))
    me.vertices.foreach_set("co", co.astype(np.float32).ravel())
    me.loops.add(quads.size)
    me.loops.foreach_set("vertex_index", quads.ravel())
    me.polygons.add(len(quads))
    me.polygons.foreach_set("loop_start", np.arange(0, quads.size, 4, dtype=np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(len(quads), bool))
    me.update(calc_edges=True)
    m = Mat("metal", (0.62, 0.62, 0.62, 1), metal=1.0, rough=0.30)
    m.grime((0.04, 0.04, 0.04, 1), 0.035)
    m.bump(m.noise(30.0, 5.0), 0.10, 0.003)
    me.materials.append(m.done())
    sc.collection.objects.link(bpy.data.objects.new("plate", me))
    camera(sc, 0, 2.0, 9.0)
    name = "plate_" + name
    if nx > 2 * ny:     # a long strip needs the same reflections from end to end
        sc.camera.data.type = "ORTHO"
        sc.camera.data.ortho_scale = 2.0
    save(sc, name)


def facet_job(index, samples=192):
    """A triangular plate of dark crystal, cut on top and shot through with cracks.
    Its corners touch the top middle, the lower left and the lower right of the picture."""
    sc, root = reset(320, 320, samples)
    studio(sc, (0.02, 0.05, 0.12))
    rng = np.random.RandomState(50 + index)
    corner = np.array([[0.0, 1.0], [-1.0, -1.0], [1.0, -1.0]])
    mid = corner.mean(0)
    # A bevel around a table that is split again and again into cuts of different tilt.
    table = mid + (corner - mid) * rng.uniform(0.76, 0.86, (3, 1))
    v = [(*q, 0.0) for q in corner] + [(*q, rng.uniform(0.10, 0.16)) for q in table]
    f = []
    for i in range(3):
        j = (i + 1) % 3
        f.append((i, j, 3 + j, 3 + i))

    def cut(a, b, c, depth):
        if depth == 0:
            f.append((a, b, c))
            return
        w = rng.dirichlet((6, 6, 6))
        v.append(tuple(np.array([v[a], v[b], v[c]]).T @ w + [0, 0, rng.uniform(-0.03, 0.09) * depth]))
        n = len(v) - 1
        cut(a, b, n, depth - 1)
        cut(b, c, n, depth - 1)
        cut(c, a, n, depth - 1)

    cut(3, 4, 5, 2)
    m = Mat("crystal", rgb(8, 22, 74), rough=0.06, IOR=2.2, Coat_Weight=1.0, Coat_Roughness=0.02, Metallic=0.55)
    c = m.node("ShaderNodeTexCoord")
    vor = m.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", Scale=0.13, Randomness=1.0)
    off = m.node("ShaderNodeMapping")
    off.inputs["Location"].default_value = (3.1 * index, 1.7 * index, 0)
    m.link(c.outputs["Object"], off.inputs["Vector"])
    m.link(off.outputs["Vector"], vor.inputs["Vector"])
    crack = m.ramp(vor.outputs["Distance"], (0.0, 1.0), (0.006, 0.45), (0.035, 0.0))
    cloud = m.ramp(m.noise(0.16, 9.0, distortion=1.5), (0.40, 0.0), (0.78, 1.0))
    m.color = m.mix(cloud, m.color, rgb(40, 104, 210))
    glow = m.math("ADD", m.math("MULTIPLY", crack, 0.9), m.math("MULTIPLY", cloud, 0.10))
    m.emit(rgb(96, 190, 255), glow)
    add_mesh(root, "facet", np.array(v) * S, f, m.done(), 1.0)
    # A seam of light runs along the outline.
    seam = Mat("seam", (0, 0, 0, 1))
    seam.emit(rgb(130, 215, 255), 3.0)
    cu = bpy.data.curves.new("seam", "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = 0.022 * S
    cu.materials.append(seam.done())
    sp = cu.splines.new("POLY")
    sp.points.add(2)
    sp.use_cyclic_u = True
    for p, q in zip(sp.points, corner):
        p.co = (*(mid + (q - mid) * 0.975) * S, 0.02 * S, 1)
    ob = bpy.data.objects.new("seam", cu)
    sc.collection.objects.link(ob)
    ob.parent = root
    camera(sc, 0, 2.0 * S, 9.0 * S)
    save(sc, "facet_%d" % index)


# ---------------------------------------------------------------- landscape

LAND_W, LAND_H = 1920, 960
LAND_TAN = 0.80         # half the horizontal view angle, as a tangent. Same as TAN in generate_array_assets.make_valley.
LAND_PITCH = 0.030      # the camera looks slightly down


class Noise:
    """Smooth lattice noise in three dimensions, about -1..1."""

    def __init__(self, seed, n=64):
        self.n = n
        self.v = np.random.RandomState(seed).uniform(-1, 1, (n, n, n)).astype(np.float32)

    def __call__(self, x, y, z):
        i = []
        for c in (x, y, z):
            f = np.floor(c)
            t = (c - f).astype(np.float32)
            a = f.astype(np.int64) % self.n
            i.append((a, (a + 1) % self.n, t * t * t * (t * (t * 6 - 15) + 10)))
        (x0, x1, fx), (y0, y1, fy), (z0, z1, fz) = i
        v = self.v
        a = (v[x0, y0, z0] * (1 - fx) + v[x1, y0, z0] * fx) * (1 - fy) + (v[x0, y1, z0] * (1 - fx) + v[x1, y1, z0] * fx) * fy
        b = (v[x0, y0, z1] * (1 - fx) + v[x1, y0, z1] * fx) * (1 - fy) + (v[x0, y1, z1] * (1 - fx) + v[x1, y1, z1] * fx) * fy
        return a * (1 - fz) + b * fz

    def fbm(self, x, y, z, octaves, gain=0.5, ridged=False):
        out, amp, total, f = 0.0, 1.0, 0.0, 1.0
        for k in range(octaves):
            v = self(x * f + 17.3 * k, y * f - 9.1 * k, z * f + 4.7 * k)
            out = out + amp * ((1 - 2 * np.abs(v)) if ridged else v)
            total += amp
            amp *= gain
            f *= 2.07
        return out / total


def peaks_of(layer):
    """(x, y, radius, height) of the rock spires. The middle of the valley stays open."""
    rng = np.random.RandomState(21 if layer == "far" else 8)
    out = []
    if layer == "far":
        for _ in range(170):
            y = 9.0 * (70.0 / 9.0) ** rng.uniform()
            x = rng.uniform(-1.15, 1.15) * y * LAND_TAN
            side = abs(x / y - 0.10) / LAND_TAN
            h = 0.9 + (0.015 + 0.25 * min(1.0, side) ** 1.2) * y * rng.uniform(0.5, 1.2)
            out.append((x, y, h * rng.uniform(0.15, 0.27), h))
        return out
    for x, y, r, h in ((-0.99, 4.3, 0.36, 3.30), (-0.76, 5.2, 0.33, 2.75), (-0.90, 7.0, 0.46, 3.90), (-0.56, 6.6, 0.32, 1.95), (-0.39, 8.4, 0.34, 1.55), (-0.17, 10.5, 0.34, 1.05),
                       (1.02, 4.6, 0.34, 3.20), (0.74, 5.6, 0.28, 2.30), (0.90, 7.4, 0.38, 3.50), (0.53, 7.2, 0.33, 2.15), (0.36, 9.0, 0.33, 1.45), (0.14, 11.0, 0.34, 0.95)):
        x *= y * LAND_TAN
        out.append((x, y, r, h))
        for _ in range(7):      # smaller spires lean against the large one
            a, d = rng.uniform(0, 2 * math.pi), r * rng.uniform(0.7, 2.1)
            out.append((x + d * math.cos(a), y + d * math.sin(a), r * rng.uniform(0.25, 0.55), h * rng.uniform(0.30, 0.86)))
    return out


def terrain(layer):
    """Grid that gets coarser with the distance, so every rock face has about the same number of vertices on screen."""
    near, far, nx, ny = (8.0, 90.0, 2000, 1500) if layer == "far" else (3.0, 13.0, 2200, 1500)
    ys = near * (far / near) ** (np.arange(ny) / (ny - 1))
    y = np.repeat(ys[:, None], nx, 1)
    x = np.linspace(-1.35, 1.35, nx)[None, :] * LAND_TAN * y
    ns = Noise(3)
    k = 2.2 if layer == "far" else 1.0      # size of the rock features
    wx = x + 0.30 * k * ns.fbm(x / k * 1.7, y / k * 1.7, 0 * x, 4)
    wy = y + 0.30 * k * ns.fbm(x / k * 1.7, y / k * 1.7, 0 * x + 9, 4)
    crag = ns.fbm(x / k * 5.0, y / k * 5.0, 0 * x + 3, 6, 0.55, ridged=True)
    base = (-1.35 if layer == "far" else -1.75) + 0.35 * k * ns.fbm(x / k * 0.7, y / k * 0.7, 0 * x + 5, 6) + 0.10 * k * crag
    h = base
    for px, py, r, ph in peaks_of(layer):
        if layer == "far":
            r = max(r, 0.25)
        reach = 5.0 * r
        r0, r1 = np.searchsorted(ys, [py - reach, py + reach])
        if r1 <= r0:
            continue
        s = np.s_[r0:r1]
        d = np.hypot(wx[s] - px, (wy[s] - py)) / r
        d = d * (1 - 0.30 * crag[s])            # buttresses and gullies
        # A pointed head on steep walls, with a skirt of scree.
        prof = 0.84 * np.exp(-0.75 * np.clip(d, 0, None) ** 1.9) + 0.16 / (1 + (0.55 * d) ** 2.6)
        top = ph * prof * (1 + 0.12 * crag[s])
        h[s] = np.maximum(h[s], -1.35 + top)
    z = h
    # Horizontal joints: ledges push out and in. This also breaks up the vertical streaks of a pure height field.
    gx = np.gradient(z, axis=1) / np.gradient(x, axis=1)
    gy = np.gradient(z, axis=0) / np.gradient(y, axis=0)
    steep = np.clip(np.hypot(gx, gy) / 2.5, 0, 1)
    n = np.sqrt(gx * gx + gy * gy + 1)
    q = k * (1.0 if layer == "near" else 1.4)
    ledge = ns.fbm(x / q * 1.3, y / q * 1.3, z / q * 9.0, 4) + 0.5 * ns.fbm(x / q * 7, y / q * 7, z / q * 14, 4, 0.55, ridged=True)
    push = (0.085 if layer == "far" else 0.115) * q * ledge * steep
    x, y, z = x - gx / n * push, y - gy / n * push, z + push / n + 0.012 * q * ns.fbm(x / q * 12, y / q * 12, z / q * 12, 3)
    co = np.stack([x, y, z], -1).reshape(-1, 3).astype(np.float32)
    i = (np.arange(ny - 1)[:, None] * nx + np.arange(nx - 1)[None, :]).ravel()
    quads = np.stack([i, i + 1, i + nx + 1, i + nx], -1).astype(np.int32)
    me = bpy.data.meshes.new("land")
    me.vertices.add(len(co))
    me.vertices.foreach_set("co", co.ravel())
    me.loops.add(quads.size)
    me.loops.foreach_set("vertex_index", quads.ravel())
    me.polygons.add(len(quads))
    me.polygons.foreach_set("loop_start", np.arange(0, quads.size, 4, dtype=np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(len(quads), bool))
    me.update(calc_edges=True)
    ob = bpy.data.objects.new("land", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob, co.reshape(ny, nx, 3)


def pines(grid, count, seed, near, far):
    """Small crooked pines on the ledges. They give the rocks a scale."""
    rng = np.random.RandomState(seed)
    bark = Mat("bark", rgb(34, 26, 24), rough=0.9).done()
    green = Mat("needles", rgb(26, 44, 34), rough=0.8).done()
    trees = []
    for v in range(4):
        parts, faces, idx, off = [], [], [], 0
        lean = rng.uniform(-0.25, 0.25)

        def cone(z0, z1, r0, r1, cx, cy, m, sides=7):
            nonlocal off
            a = np.arange(sides) / sides * 2 * math.pi
            for z, r in ((z0, r0), (z1, r1)):
                q = r * rng.uniform(0.7, 1.25, sides) if m else r
                parts.append(np.stack([cx + lean * z + q * np.cos(a), cy + q * np.sin(a), np.full(sides, z) + (rng.uniform(-0.03, 0.03, sides) if m else 0)], -1))
            for j in range(sides):
                faces.append((off + j, off + (j + 1) % sides, off + sides + (j + 1) % sides, off + sides + j))
                idx.append(m)
            faces.append(tuple(range(off + sides, off + 2 * sides)))
            idx.append(m)
            off += 2 * sides
        cone(0, 1.0, 0.035, 0.015, 0, 0, 0)
        for t in range(6):          # flat layered crowns, as on old mountain pines
            z = 0.36 + 0.115 * t
            cone(z, z + 0.075, 0.34 * (1 - t / 7.5) * rng.uniform(0.75, 1.2), 0.05, rng.uniform(-0.09, 0.09), rng.uniform(-0.09, 0.09), 1)
        me = bpy.data.meshes.new("pine")
        me.from_pydata(np.concatenate(parts).tolist(), [], faces)
        me.materials.append(bark)
        me.materials.append(green)
        me.polygons.foreach_set("material_index", idx)
        trees.append(me)
    ny, nx = grid.shape[:2]
    gx = np.gradient(grid[..., 2], axis=1) / np.maximum(1e-6, np.abs(np.gradient(grid[..., 0], axis=1)))
    gy = np.gradient(grid[..., 2], axis=0) / np.maximum(1e-6, np.abs(np.gradient(grid[..., 1], axis=0)))
    slope = np.hypot(gx, gy)
    ok = (slope < 1.3) & (grid[..., 1] > near) & (grid[..., 1] < far) & (grid[..., 2] > -0.95)
    cand = np.argwhere(ok)
    if len(cand) == 0:
        return
    for j, i in cand[rng.choice(len(cand), min(count, len(cand)), replace=False)]:
        ob = bpy.data.objects.new("pine", trees[rng.randint(4)])
        ob.location = grid[j, i] - [0, 0, 0.01]
        size = rng.uniform(0.045, 0.10)
        ob.scale = (size, size, size * rng.uniform(0.85, 1.25))
        ob.rotation_euler = (0, 0, rng.uniform(0, 6.28))
        bpy.context.scene.collection.objects.link(ob)


def land_job(layer, what, scale=1.0, samples=96):
    """what = lit: the rock in the light of the low sun. what = place: x, distance and height of every pixel, for the haze."""
    w, h = int(LAND_W * scale), int(LAND_H * scale)
    sc, _ = reset(w, h, samples if what == "lit" else 16)
    ob, grid = terrain(layer)
    if layer == "near":
        pines(grid, 2600, 5, 3.3, 11.0)
    cam = bpy.data.cameras.new("cam")
    cam.sensor_fit = "HORIZONTAL"
    cam.angle = 2 * math.atan(LAND_TAN)
    cam.clip_end = 500
    co = bpy.data.objects.new("cam", cam)
    co.rotation_euler = (math.pi / 2 - LAND_PITCH, 0, 0)
    sc.collection.objects.link(co)
    sc.camera = co
    if what == "place":
        sc.cycles.use_denoising = False
        m = Mat("place", (0, 0, 0, 1))
        g = m.node("ShaderNodeNewGeometry")
        e = m.node("ShaderNodeEmission")
        a = m.node("ShaderNodeVectorMath", operation="ADD")
        a.inputs[1].default_value = (100, 0, 100)       # a render cannot hold negative colours
        m.link(g.outputs["Position"], a.inputs[0])
        m.link(a.outputs[0], e.inputs["Color"])
        m.link(e.outputs[0], m.t.nodes["Material Output"].inputs["Surface"])
        for o in sc.objects:
            if o.type == "MESH":
                o.data.materials.clear()
                o.data.materials.append(m.m)
        save(sc, "land_%s_place" % layer)
        return
    rock = Mat("rock", rgb(92, 84, 84), rough=0.92)
    band = rock.ramp(rock.noise(1.2 if layer == "near" else 0.5, 7.0, (1.0, 1.0, 5.0), 0.8), (0.30, 0.0), (0.70, 1.0))
    rock.color = rock.mix(band, rgb(66, 62, 70), rgb(134, 118, 108))
    # Moss and scrub wherever the ground is flat enough.
    g = rock.node("ShaderNodeNewGeometry")
    up = rock.node("ShaderNodeSeparateXYZ")
    rock.link(g.outputs["Normal"], up.inputs[0])
    flat = rock.ramp(rock.math("ADD", up.outputs["Z"], rock.math("MULTIPLY", rock.noise(6.0, 5.0), 0.35)), (0.66, 0.0), (0.92, 1.0))
    rock.color = rock.mix(flat, rock.color, rgb(46, 58, 44))
    rock.bump(rock.noise(22.0 if layer == "near" else 9.0, 8.0), 0.5, 0.05)
    ob.data.materials.append(rock.done())
    # The sun stands low behind the valley, a little to the right.
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy, sun.angle, sun.color = 5.5, math.radians(1.5), (1.0, 0.56, 0.26)
    so = bpy.data.objects.new("sun", sun)
    d = Vector((-0.26, -1.0, -0.20))
    so.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(so)
    world = bpy.data.worlds.new("world")
    sc.world = world
    world.use_nodes = True
    t = world.node_tree
    c, sp, r = t.nodes.new("ShaderNodeTexCoord"), t.nodes.new("ShaderNodeSeparateXYZ"), t.nodes.new("ShaderNodeValToRGB")
    t.links.new(c.outputs["Generated"], sp.inputs[0])
    t.links.new(sp.outputs["Y"], r.inputs["Fac"])
    r.color_ramp.elements[0].color, r.color_ramp.elements[1].color = (0.13, 0.19, 0.34, 1), (0.85, 0.46, 0.22, 1)
    t.links.new(r.outputs["Color"], t.nodes["Background"].inputs["Color"])
    t.nodes["Background"].inputs["Strength"].default_value = 0.55
    save(sc, "land_%s_lit" % layer)


def main(argv):
    global OUT
    OUT = argv[0]
    for job in argv[1:]:
        kind, *a = job.split(":")
        if kind in ("giant", "sword"):
            sword_job(a[0], kind == "giant", int(a[1]), *[float(v) if "." in v else int(v) for v in a[2:]])
        elif kind == "plate":
            plate_job(a[0], *[int(v) for v in a[1:]])
        elif kind == "facet":
            facet_job(int(a[0]), *[int(v) for v in a[1:]])
        elif kind == "land":
            land_job(a[0], a[1], *[float(v) if "." in v else int(v) for v in a[2:]])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:])
