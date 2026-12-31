"""FloorBed_Light.fbx: the floor bed for places that show many at once (the pass's night camp, seven of them): the same shapes with far fewer
triangles. Run:  blender -b --factory-startup -P build_light_bed.py [-- preview.png]
Reads FloorBed.fbx (never writes it). Straw keeps whole stalks, a share of them; cloth is thinned by the decimate modifier."""
import math
import os
import random
import sys

import bmesh
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
KEEP = {"Bed_Sack": .055, "Bed_Blanket": .085, "Bed_Rope": .12, "Bed_Patch": 1}     # share of triangles; the rest of the names: all of them
PADS = 4                                                                            # straw pads kept whole
STRAW = .14                                                                         # share of stalks

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, "..", "FloorBed.fbx"))
bed = next(o for o in bpy.data.objects if o.type == "MESH")
bpy.context.view_layer.objects.active = bed
bed.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.separate(type="MATERIAL")
bpy.ops.object.mode_set(mode="OBJECT")
parts = [o for o in bpy.data.objects if o.type == "MESH"]
for o in parts:
    name = o.data.materials[0].name if o.data.materials else ""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    if name == "Bed_Straw":
        rng, left, isles = random.Random(5), set(bm.verts), []
        while left:
            isle, todo = set(), [left.pop()]
            while todo:
                v = todo.pop()
                isle.add(v)
                for e in v.link_edges:
                    w = e.other_vert(v)
                    if w in left:
                        left.discard(w)
                        todo.append(w)
            isles.append(isle)
        # The pads under the mattress stay whole: they are the widest pieces.
        def wide(isle):
            xs, ys = [v.co.x for v in isle], [v.co.y for v in isle]
            return (max(xs) - min(xs)) * (max(ys) - min(ys))
        isles.sort(key=lambda i: (-round(wide(i), 5), min(v.index for v in i)))
        print("widest straw", [(round(wide(i), 3), len(i)) for i in isles[:8]])
        gone = [v for isle in isles[PADS:] if rng.random() > STRAW for v in isle]
        bmesh.ops.delete(bm, geom=gone, context="VERTS")
        print("straw isles", len(isles))
    else:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004)
    bm.to_mesh(o.data)
    bm.free()
    share = KEEP.get(name, 1)
    if share < 1:
        bpy.context.view_layer.objects.active = o
        m = o.modifiers.new("thin", "DECIMATE")
        m.ratio = share
        bpy.ops.object.modifier_apply(modifier=m.name)
    print(name, "triangles", sum(len(p.vertices) - 2 for p in o.data.polygons))
bpy.ops.object.select_all(action="DESELECT")
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
bed = bpy.context.view_layer.objects.active
bed.name = bed.data.name = "FloorBed_Light"
for p in bed.data.polygons:
    p.use_smooth = True
print("total", sum(len(p.vertices) - 2 for p in bed.data.polygons), "size", tuple(round(v, 3) for v in bed.dimensions), "rot", tuple(bed.rotation_euler), "scale", tuple(bed.scale))
bpy.ops.export_scene.fbx(filepath=os.path.join(HERE, "..", "FloorBed_Light.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False, apply_scale_options="FBX_SCALE_ALL")
if "--" in sys.argv:
    bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, "..", "FloorBed.fbx"))
    old = next(o for o in bpy.data.objects if o.type == "MESH" and o is not bed)
    old.location.y += 1.6
    sc = bpy.context.scene
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    sc.collection.objects.link(cam)
    cam.location, cam.rotation_euler = (2.4, -2.8, 2.4), (math.radians(55), 0, math.radians(33))
    sc.camera = cam
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy, sun.rotation_euler = 3, (.7, .3, .5)
    sc.collection.objects.link(sun)
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type, sc.display.shading.show_cavity = "MATERIAL", True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath = 1000, 640, sys.argv[sys.argv.index("--") + 1]
    bpy.ops.render.render(write_still=True)
