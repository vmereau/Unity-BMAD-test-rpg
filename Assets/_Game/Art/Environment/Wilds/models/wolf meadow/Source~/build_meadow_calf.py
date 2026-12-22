"""
The dead calf on the wolf den's shelf (spec-area-1-wolf-meadow-calf): a Tripo model (HD v3.5, model id
01a29d36-cc64-71f1-845d-b061d380faa5, made from Artworks/Starting area/Wolf meadow/refs/Calf reference.png), scaled to
a real calf, thinned to a few thousand triangles, with its full shape baked into one normal map and its coat matched to
the pale hair on the trail (Wm_Hair).

Input: the FBX export of that model with its base colour, not kept in the repository (9 MB). Run headless:

    blender -b --factory-startup -P build_meadow_calf.py -- <folder of the unpacked export>

Writes ../MeadowCalf.fbx (one object `Calf`, material `Wm_Hide`) and Wilds/Textures/T_Wilds_CalfHide_D.png, _N.png.
Origin on the ground under the middle of the body; at yaw 0 the head points to +z and the legs to -x (Unity).
"""
import glob
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.dirname(HERE)
TEXTURES = os.path.join(os.path.dirname(os.path.dirname(MODELS)), "Textures")
TARGET = 2900          # triangles; the meadow's budget leaves 3,070
LENGTH = 1.1           # metres, muzzle to rump
SIZE = 1024
COAT = (0.40, 0.365, 0.30)      # sRGB of the coat's upper side: a little lighter than the trail hair in the game (M_Camp_Linen, about #5A5346)
WOUND = (1.16, 0.98, 0.80)      # the opening is drawn toward this dry brown
WOUND_DARK = 0.8
UNSHADE = 0.75         # how much of the shadow painted into the model's lower sides is taken out


def read(folder):
    files = glob.glob(os.path.join(folder, "**", "*.fbx"), recursive=True)
    if len(files) != 1:
        raise RuntimeError("one FBX expected under %s, found %d" % (folder, len(files)))
    bpy.ops.import_scene.fbx(filepath=files[0])
    source = [o for o in bpy.data.objects if o.type == 'MESH']
    if len(source) != 1:
        raise RuntimeError("one mesh expected, found %d" % len(source))
    source = source[0]
    images = [n.image for m in source.data.materials if m and m.node_tree for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
    if not any(i.size[0] > 0 for i in images):
        raise RuntimeError("the export's base colour texture did not load")
    source.data.transform(source.matrix_world)
    source.parent = None
    source.matrix_world.identity()
    co = np.empty(len(source.data.vertices) * 3)
    source.data.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    lo, hi = co.min(0), co.max(0)
    scale = LENGTH / (hi[1] - lo[1])
    co = (co - [(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]]) * scale
    source.data.vertices.foreach_set("co", co.ravel())
    source.data.update()
    return source


def select(*objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def thin(source):
    calf = source.copy()
    calf.data = source.data.copy()
    calf.name = calf.data.name = "Calf"
    bpy.context.scene.collection.objects.link(calf)
    select(calf)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=1e-5)
    bpy.ops.object.mode_set(mode='OBJECT')
    mod = calf.modifiers.new("d", 'DECIMATE')
    mod.ratio = TARGET / sum(len(p.vertices) - 2 for p in calf.data.polygons)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="d")
    calf.data.polygons.foreach_set("use_smooth", [True] * len(calf.data.polygons))
    while calf.data.uv_layers:
        calf.data.uv_layers.remove(calf.data.uv_layers[0])
    calf.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.4, island_margin=0.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    return calf


def bake(source, calf):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 4
    scene.render.bake.use_selected_to_active = True
    scene.render.bake.cage_extrusion = 0.02
    scene.render.bake.max_ray_distance = 0.05
    scene.render.bake.margin = 12
    mat = bpy.data.materials.new("Wm_Hide")
    mat.use_nodes = True
    calf.data.materials.clear()
    calf.data.materials.append(mat)
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    mat.node_tree.nodes.active = node
    maps = {}
    for name, kind in (("colour", 'DIFFUSE'), ("normal", 'NORMAL'), ("facing", 'NORMAL')):
        image = bpy.data.images.new(name, SIZE, SIZE, float_buffer=name != "colour")
        if name != "colour":
            image.colorspace_settings.name = 'Non-Color'
        node.image = image
        select(calf, source)
        scene.render.bake.normal_space = 'OBJECT' if name == "facing" else 'TANGENT'
        bpy.ops.object.bake(type=kind, pass_filter={'COLOR'}, normal_space=scene.render.bake.normal_space)
        px = np.empty(SIZE * SIZE * 4, dtype=np.float32)
        image.pixels.foreach_get(px)
        maps[name] = px.reshape(SIZE, SIZE, 4)
    return maps


def coat(maps):
    """Takes the painted shadow out of the lower sides, then brings the coat to the trail hair's tone. The wound
    turns a darker, dry brown."""
    c = maps["colour"][..., :3].copy()          # sRGB values
    used = maps["facing"][..., :3].sum(-1) > 0.1          # the empty atlas is black in both
    up = maps["facing"][..., 2] * 2 - 1
    light = c.mean(-1)
    red = (c[..., 0] - c[..., 2]) / np.maximum(light, 0.02)
    hide = used & (red < 0.62)
    top = np.median(light[hide & (up > 0.4)])
    edges = np.linspace(-1, 1, 17)
    mids = (edges[:-1] + edges[1:]) / 2
    level = np.array([np.median(light[hide & (up >= a) & (up < b)]) if (hide & (up >= a) & (up < b)).sum() > 50 else np.nan
                      for a, b in zip(edges[:-1], edges[1:])])
    level = np.interp(mids, mids[~np.isnan(level)], level[~np.isnan(level)])
    gain = np.clip((top / np.maximum(np.interp(up, mids, level), 0.02)) ** UNSHADE, 1.0, 3.0)
    weight = np.clip((0.75 - red) / 0.2, 0, 1)[..., None]          # 0 in the wound
    c *= 1 + (gain[..., None] - 1) * weight
    seen = hide & (up > 0.4)          # the side the player looks at
    middle = np.array([np.median(c[..., k][seen]) for k in range(3)])
    tone = np.array(COAT) / middle
    wound = c.mean(-1, keepdims=True) * np.array(WOUND)
    c = (c * 0.45 + wound * 0.55) * WOUND_DARK * (1 - weight) + c * tone * weight
    return np.clip(c, 0.02, 0.9), {"coat before": middle.round(3).tolist()}


def save(pixels, path):
    out = bpy.data.images.new(os.path.basename(path), SIZE, SIZE, alpha=False)
    full = np.ones((SIZE, SIZE, 4), dtype=np.float32)
    full[..., :3] = pixels
    out.colorspace_settings.name = 'Non-Color'          # the numbers are already what the file holds
    out.pixels.foreach_set(full.ravel())
    out.filepath_raw = path
    out.file_format = 'PNG'
    out.save()


def main():
    folder = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    source = read(folder)
    calf = thin(source)
    count = len(calf.data.polygons)
    if count != TARGET:          # build_wolf_meadow.py writes the same number into the parts file
        raise RuntimeError("%d triangles, not %d: nothing written" % (count, TARGET))
    maps = bake(source, calf)
    colour, info = coat(maps)
    save(colour, os.path.join(TEXTURES, "T_Wilds_CalfHide_D.png"))
    save(maps["normal"][..., :3], os.path.join(TEXTURES, "T_Wilds_CalfHide_N.png"))
    select(calf)
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, "MeadowCalf.fbx"), use_selection=True, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF', use_tspace=False,
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    lo = [min(c[k] for c in calf.bound_box) for k in range(3)]
    hi = [max(c[k] for c in calf.bound_box) for k in range(3)]
    info.update(triangles=len(calf.data.polygons), size=[round(hi[k] - lo[k], 3) for k in range(3)])
    return info


if __name__ == "__main__":
    print("meadow calf:", main())
