"""PassSlabs.fbx: the three kit rocks the night camp's steps are clad with, thinned to about 480 triangles each (the kit ships them without
levels of detail, and half of every slab is inside the wall). Run:  blender -b --factory-startup -P build_slabs.py
Reads the kit's meshes, never writes them. PassDresser puts these meshes on the kit's prefabs (kind "cliff")."""
import os

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.join(HERE, "../../../../../../../Hivemind/HDRP/TheMessengerMountain/Art/Meshes/Rocks")
bpy.ops.wm.read_factory_settings(use_empty=True)
for n in ("SM_Rock_07", "SM_Rock_08", "SM_Rock_09"):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(KIT, n + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    rock = next(o for o in new if o.type == "MESH" and ("LOD0" in o.name or sum(q.type == "MESH" for q in new) == 1))
    rock.parent = None
    for o in new:
        if o is not rock:
            bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = rock
    m = rock.modifiers.new("thin", "DECIMATE")
    m.ratio = 480 / sum(len(p.vertices) - 2 for p in rock.data.polygons)
    bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action="DESELECT")
    rock.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    rock.name = rock.data.name = n.replace("SM_Rock", "Slab")
    print(rock.name, "triangles", sum(len(p.vertices) - 2 for p in rock.data.polygons), "size", tuple(round(v, 2) for v in rock.dimensions), tuple(rock.location), tuple(rock.scale), tuple(rock.rotation_euler))
bpy.ops.export_scene.fbx(filepath=os.path.join(HERE, "..", "PassSlabs.fbx"), object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False, apply_scale_options="FBX_SCALE_ALL")
