"""Renders of the mountain pass model on its ground, with Unity's textures:
blender -b --factory-startup -P view_mountain_pass.py -- OUTDIR [view ...]      no view named: all of them;
                                                                      name=eye x,y,z,target x,y,z,lens: a view of your own
Opens MountainPass.blend and MountainPass.json (run build_mountain_pass.py first); writes only the pictures."""
import json
import math
import os
import runpy
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
B = runpy.run_path(os.path.join(HERE, "build_mountain_pass.py"), run_name="pass_lib")
ENV, CELL = B["_ENV"], B["CELL"]
ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, ONLY = ARGS[0], [a for a in ARGS[1:] if "=" not in a]
OWN = {a.split("=")[0]: [float(v) for v in a.split("=")[1].split(",")] for a in ARGS[1:] if "=" in a}
u2b = lambda p: Vector((-p[0], -p[2], p[1]))
LOOK = {"Ps_Rock": ("../../../Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Textures/T_RockyCliff_A_basecolor.PNG", .9), "Ps_RockFresh": ("../../../Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Textures/T_RockyCliff_A_basecolor.PNG", 1.7),
        "Ps_Masonry": ("Fort/Textures/T_Fort_Masonry.png", .74), "Ps_Dressed": ("Fort/Textures/T_Fort_Dressed.png", .7), "Ps_Ancient": ("Cave/Textures/T_Cave_CutStone.png", .46),
        "Ps_Worn": ("Fort/Textures/T_Fort_Worn.png", .63), "Ps_Cracked": ("Fort/Textures/T_Fort_DungeonStone.png", .72), "Ps_Cut": ("Cave/Textures/T_Cave_CutStone.png", .85),
        "Ps_Rubble": ("../../../Hivemind/HDRP/TheMessengerMountain/Art/Terrain/T_RockTile_BaseColor.PNG", .92),
        "Ps_Wood": ("../../../Hivemind/HDRP(Default)/MedievalFantasyVillage/Art/Textures/T_ModularWood_Basecolor.png", 1.3), "Ps_Frame": ("../../../Hivemind/HDRP(Default)/MedievalFantasyVillage/Art/Textures/T_ModularWood_Basecolor.png", .95)}
# name: eye (x, y, z), target, lens, sun (kept: 0 day), leaves: open / closed / start
VIEWS = {
    "01_stone_bridge_from_camp_side": ((-640, 62.5, 146), (-598, 50, 108), 26),
    "02_stone_bridge_under": ((-640, 20, 104), (-598, 38, 108), 24),
    "03_bridge_gate_and_ledge": ((-600.5, 60.2, 115), (-585.5, 57.6, 79), 30),
    "04_bridge_end_from_above": ((-598, 74, 98), (-587, 57, 79), 28),
    "05_portal": ((-748, 65.7, 160.5), (-766, 67, 162), 24),
    "06_portal_above": ((-748, 80, 146), (-767, 65, 162), 28),
    "07_arch_from_night_camp": ((-672, 62, 158), (-706, 50, 100), 26),
    "08_arch_from_the_rim": ((-709, 59.2, 143.5), (-697, 58, 80), 26),
    "09_ledge_from_the_arch": ((-709.2, 61.7, 87.6), (-694, 59.2, 85.8), 24),
    "10_ledge_over_the_gorge": ((-694, 60, 122), (-694, 50, 80), 26),
    "11_loose_rock": ((-700.6, 61.7, 86.2), (-693.5, 59.2, 85.8), 22),
    "12_arch_from_below": ((-676, 1, 107), (-703, 50, 94), 20),
    "13_ruins": ((-656, 72, 86), (-673, 60, 59), 26),
    "14_ruins_from_the_ledge": ((-652, 61.4, 59.8), (-673, 62, 60), 24),
    "15_corner": ((-339, 52.5, 27), (-323, 48.5, 36), 26),
    "16_gate_shut_from_the_road": ((-578, 58.8, 69.5), (-584, 59, 78), 26),
    "17_ledge_from_the_ruins": ((-681.6, 61.7, 79.5), (-687.5, 59.3, 87), 22),
    "18_ruins_hall_inside": ((-672.8, 61.7, 67.5), (-673.2, 61.2, 52), 20),
    "19_dungeon_den": ((-672.6, 61.6, 53.2), (-673.5, 61.0, 45), 18),
    "21_rocks_from_above": ((-697, 125, 106), (-697, 50, 105), 22),
    "20_gorge_floor": ((-640, -3.2, 114), (-668, 30, 112), 18),
}
VIEWS = {k: (v[:3], v[3:6], v[6]) for k, v in OWN.items()} if OWN else VIEWS
LEAVES = {"16_gate_shut_from_the_road": "closed", "03_bridge_gate_and_ledge": "open"}


def picture(m, path, k):
    t = m.node_tree
    b = t.nodes["Principled BSDF"]
    n, x = t.nodes.new("ShaderNodeTexImage"), t.nodes.new("ShaderNodeMix")
    n.image = bpy.data.images.load(path)
    n.image.alpha_mode = "CHANNEL_PACKED"                     # their alpha is smoothness, not cover
    x.data_type, x.blend_type = "RGBA", "MULTIPLY"
    x.inputs[0].default_value = 1.0
    x.inputs[7].default_value = (k, k, k, 1)
    t.links.new(n.outputs[0], x.inputs[6])
    t.links.new(x.outputs[2], b.inputs["Base Color"])


def ground(g):
    m = bpy.data.materials.new("Ground")
    m.use_nodes = True
    t = m.node_tree
    geo, ramp, sep = t.nodes.new("ShaderNodeNewGeometry"), t.nodes.new("ShaderNodeValToRGB"), t.nodes.new("ShaderNodeSeparateXYZ")
    noise, add = t.nodes.new("ShaderNodeTexNoise"), t.nodes.new("ShaderNodeMath")
    noise.inputs["Scale"].default_value = 0.6
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[0].color = 0.62, (0.13, 0.125, 0.115, 1)
    ramp.color_ramp.elements[1].position, ramp.color_ramp.elements[1].color = 0.86, (0.16, 0.13, 0.075, 1)
    add.operation, add.inputs[1].default_value = "ADD", 0
    t.links.new(geo.outputs["Normal"], sep.inputs[0])
    t.links.new(sep.outputs[2], ramp.inputs[0])
    t.links.new(ramp.outputs[0], t.nodes["Principled BSDF"].inputs["Base Color"])
    t.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
    for x0, x1, z0, z1 in ((-830, -290, -20, 260),):
        j0, j1, i0, i1 = (int((x0 + 1500) / CELL), int((x1 + 1500) / CELL), int((z0 + 500) / CELL), int((z1 + 500) / CELL))
        w = j1 - j0 + 1
        verts = [u2b((-1500 + j * CELL, g.h[i, j], -500 + i * CELL)) for i in range(i0, i1 + 1) for j in range(j0, j1 + 1)]
        faces = []
        for i in range(i0, i1):
            for j in range(j0, j1):
                x, z = -1500 + (j + .5) * CELL, -500 + (i + .5) * CELL
                if any(h[0] < x < h[2] and h[1] < z < h[3] for h in B["HOLES"]):
                    continue
                a = (i - i0) * w + j - j0
                faces += [(a, a + 1, a + w + 1), (a, a + w + 1, a + w)]
        me = bpy.data.meshes.new("Ground")
        me.from_pydata(verts, [], faces)
        me.materials.append(m)
        if me.polygons[0].normal.z < 0:
            me.flip_normals()
        bpy.context.scene.collection.objects.link(bpy.data.objects.new("Ground", me))


def main():
    with open(os.path.join(os.path.dirname(HERE), "MountainPass.json")) as f:
        parts = json.load(f)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    with bpy.data.libraries.load(os.path.join(HERE, "MountainPass.blend")) as (src, dst):
        dst.objects = src.objects
    objs = {o.name.split("_", 1)[1]: o for o in dst.objects}
    for piece in parts["pieces"]:
        for mesh in piece["meshes"]:
            if mesh["part"] == "Solid":
                continue
            o = objs[mesh["object"]]
            o.location = u2b(piece["position"])
            bpy.context.scene.collection.objects.link(o)
    for leaf in parts["leaves"]:
        o = objs[leaf["object"]]
        o.location = u2b(leaf["hinge"])
        bpy.context.scene.collection.objects.link(o)
    for name, (path, k) in LOOK.items():
        m = bpy.data.materials.get(name)
        if m:
            picture(m, os.path.normpath(os.path.join(ENV, path)), k)
    for m in bpy.data.materials:
        m.use_backface_culling = True
    ground(B["Ground"]())
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.eevee.taa_render_samples = 16
    s.eevee.use_raytracing = True
    s.render.resolution_x, s.render.resolution_y = 1280, 720
    s.view_settings.view_transform = "AgX"
    s.view_settings.exposure = 0.7
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.72, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.8
    s.world = world
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy, sun.angle, sun.color = 4.0, 0.02, (1, 0.93, 0.82)
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = Vector(u2b((0.45, -0.75, 0.5))).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(so)
    lamp = bpy.data.lights.new("Lamp", "POINT")               # a hand lamp for the views without daylight
    lamp.energy = 0
    lo = bpy.data.objects.new("Lamp", lamp)
    s.collection.objects.link(lo)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.clip_end, cam.data.clip_start = 900, 0.05
    s.collection.objects.link(cam)
    s.camera = cam
    os.makedirs(OUT, exist_ok=True)
    for name, (eye, to, lens) in VIEWS.items():
        if ONLY and not any(name.startswith(k) for k in ONLY):
            continue
        for leaf in parts["leaves"]:
            pose = LEAVES.get(name, leaf["start"])
            objs[leaf["object"]].rotation_euler = (0, 0, -math.radians(leaf["openYaw"] if pose == "open" else leaf["closedYaw"]))
        cam.location, cam.data.lens = u2b(eye), lens
        cam.rotation_euler = (u2b(to) - u2b(eye)).to_track_quat("-Z", "Y").to_euler()
        lamp.energy = 120 if "den" in name else 0
        lo.location = u2b((eye[0], eye[1] + 0.4, eye[2] - 1.5))
        s.render.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True)


main()
