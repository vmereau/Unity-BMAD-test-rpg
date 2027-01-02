"""Renders of the pass ruins on their ground, beside the broken ledge, with Unity's textures:
blender -b --factory-startup -P view_pass_ruins.py -- OUTDIR [view ...]      no view named: all of them (they can run at the same time, a few each)
                                                                    name=eye x,y,z,target x,y,z,lens: a view of your own
The trees stand as bare trunks, the plants as cones. Writes only the pictures."""
import json
import math
import os
import runpy
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PASS = os.path.join(HERE, "..", "..", "Source~")
ENV = os.path.normpath(os.path.join(HERE, "..", "..", "..", ".."))
B = runpy.run_path(os.path.join(PASS, "build_mountain_pass.py"), run_name="pass_lib")
CELL, G = B["CELL"], B["Ground"]()
ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, ONLY = ARGS[0], [a for a in ARGS[1:] if "=" not in a]
OWN = {a.split("=")[0]: [float(v) for v in a.split("=")[1].split(",")] for a in ARGS[1:] if "=" in a}
u2b = lambda p: Vector((-p[0], -p[2], p[1]))
HIVE = "../../../Hivemind/"
LOOK = {"Ps_Rock": (HIVE + "CastleOfEternalMists/HDRP(Default)/Art/Textures/T_RockyCliff_A_basecolor.PNG", .9), "Ps_RockFresh": (HIVE + "CastleOfEternalMists/HDRP(Default)/Art/Textures/T_RockyCliff_A_basecolor.PNG", 1.0), "Ps_Ancient": ("Cave/Textures/T_Cave_CutStone.png", .46), "Ps_Worn": ("Fort/Textures/T_Fort_Worn.png", .63),
        "Ps_Cracked": ("Fort/Textures/T_Fort_DungeonStone.png", .72), "Ps_Cut": ("Cave/Textures/T_Cave_CutStone.png", .85),
        "Ps_Bark": (HIVE + "CaveOfHiddenTomb/HDRP (Default)/Art/AllTextures1K/T_EuropeanBeech_Bark_01_A.png", 1.0)}
VIEWS = {"U1": ((-679, 66, 101), (-673.5, 65, 72), 32), "U2": ((-668, 61.7, 163), (-677, 67, 72), 52), "U4": ((-682.3, 61.7, 82.5), (-671.5, 64.5, 71), 25.7), "U5": ((-672.6, 61.9, 67.2), (-673.6, 61.5, 57), 20),
         "U6": ((-678, 112, 118), (-676, 63, 68), 43), "door": ((-674.6, 61.7, 76.6), (-674, 61.7, 66), 20), "hall2": ((-668.8, 61.9, 58), (-675, 61.8, 64), 18), "east": ((-660.3, 61.8, 61.9), (-657.5, 61.8, 71), 18),
         "gorge": ((-651, 61.7, 71), (-652.2, 62.1, 78), 18), "west": ((-680.6, 61.7, 61.2), (-685, 61.2, 61), 18), "left": ((-655, 64, 92), (-656, 63, 75), 28), "side": ((-700, 62, 86), (-684, 64, 76), 24), "top": ((-672, 84, 84), (-672, 66, 60), 26)}
VIEWS = {k: (v[:3], v[3:6], v[6]) for k, v in OWN.items()} | {k: VIEWS[k] for k in ONLY} if OWN else VIEWS
DARK = ("U5", "hall2", "east", "gorge", "west")


def picture(m, path, k):
    t = m.node_tree
    b = t.nodes["Principled BSDF"]
    n, x = t.nodes.new("ShaderNodeTexImage"), t.nodes.new("ShaderNodeMix")
    n.image = bpy.data.images.load(path)
    n.image.alpha_mode = "CHANNEL_PACKED"
    x.data_type, x.blend_type = "RGBA", "MULTIPLY"
    x.inputs[0].default_value = 1.0
    x.inputs[7].default_value = (k, k, k, 1)
    t.links.new(n.outputs[0], x.inputs[6])
    t.links.new(x.outputs[2], b.inputs["Base Color"])


def plain(name, colour):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*colour, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
    return m


def cone(x, y, z, r0, r1, h, m, lean=(0, 0)):
    me = bpy.data.meshes.new("cone")
    n = 10
    vs = [u2b((x + r0 * math.cos(k * 2 * math.pi / n), y, z + r0 * math.sin(k * 2 * math.pi / n))) for k in range(n)] + [u2b((x + lean[0] + r1 * math.cos(k * 2 * math.pi / n), y + h, z + lean[1] + r1 * math.sin(k * 2 * math.pi / n))) for k in range(n)]
    me.from_pydata(vs, [], [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)])
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new("cone", me))


def stand(folder, name, only=None):
    with open(os.path.join(folder, name + ".json")) as f:
        parts = json.load(f)
    with bpy.data.libraries.load(os.path.join(folder, "Source~", name + ".blend")) as (src, dst):
        dst.objects = src.objects
    objs = {o.name.split("_", 1)[1]: o for o in dst.objects}
    for piece in parts["pieces"]:
        if only and not piece["name"].startswith(only):
            continue
        for mesh in piece["meshes"]:
            if mesh["part"] != "Solid" and not mesh["part"].endswith("Far"):
                o = objs[mesh["object"]]
                o.location = u2b(piece["position"])
                bpy.context.scene.collection.objects.link(o)
    return parts


def main():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    parts = stand(os.path.join(HERE, ".."), "PassRuins")
    stand(os.path.join(PASS, ".."), "MountainPass", ("Ledge", "Loose", "RockArch"))
    for m in bpy.data.materials:
        key = m.name.split(".")[0]
        if key in LOOK:
            picture(m, os.path.normpath(os.path.join(ENV, LOOK[key][0])), LOOK[key][1])
        m.use_backface_culling = True
    bark, green, brown = plain("bark", (.3, .29, .27)), plain("green", (.05, .08, .04)), plain("brown", (.22, .1, .03))
    for t in parts["trees"]:
        x, y, z = t["position"]
        cone(x, y, z, .5 * t["scale"], .32 * t["scale"], 13 * t["scale"], bark)
    for p in parts["plants"]:
        x, y, z = p["position"]
        k, s = p["prefab"], p["scale"]
        h = {"L": 16, "M": 7.5, "S": 3.4}.get(k.split("_")[2] if k.startswith(("Wood", "Mountain_Larch")) else "", .7) * s
        cone(x, y, z, h * .2 if h > 2 else .45 * s, .03, h if "Litter" not in k else .05, brown if "Larch" in k or "Brown" in k or "Litter" in k else green)
    n = int(130 / CELL)
    j0, i0 = int((-745 + 1500) / CELL), int((10 + 500) / CELL)
    me = bpy.data.meshes.new("Ground")
    me.from_pydata([u2b((-1500 + j * CELL, G.h[i, j], -500 + i * CELL)) for i in range(i0, i0 + n) for j in range(j0, j0 + n)], [],
                   [f for i in range(n - 1) for j in range(n - 1) for a in (i * n + j,) for f in ((a, a + 1, a + n + 1), (a, a + n + 1, a + n))])
    me.materials.append(plain("Ground", (.14, .125, .1)))
    if me.polygons[0].normal.z < 0:
        me.flip_normals()
    bpy.context.scene.collection.objects.link(bpy.data.objects.new("Ground", me))
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.eevee.taa_render_samples = 12
    s.eevee.use_raytracing = False
    s.render.resolution_x, s.render.resolution_y = 1280, 720
    s.view_settings.view_transform = "AgX"
    s.view_settings.exposure = .7
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    sky = world.node_tree.nodes["Background"]
    sky.inputs[0].default_value = (.6, .66, .74, 1)
    s.world = world
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy, sun.angle = 3.0, .2
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = Vector(u2b((-.25, -.75, -.5))).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(so)
    lamp = bpy.data.lights.new("Lamp", "POINT")
    lo = bpy.data.objects.new("Lamp", lamp)
    s.collection.objects.link(lo)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.clip_end, cam.data.clip_start = 900, .05
    s.collection.objects.link(cam)
    s.camera = cam
    os.makedirs(OUT, exist_ok=True)
    for name, (eye, to, lens) in VIEWS.items():
        if ONLY and name not in ONLY:
            continue
        cam.location, cam.data.lens = u2b(eye), lens
        cam.rotation_euler = (u2b(to) - u2b(eye)).to_track_quat("-Z", "Y").to_euler()
        inside = name in DARK
        sky.inputs[1].default_value = .35 if inside else .9
        lamp.energy = 250 if inside else 0
        lo.location = u2b((eye[0], eye[1] + .8, eye[2]))
        s.render.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True)


main()
