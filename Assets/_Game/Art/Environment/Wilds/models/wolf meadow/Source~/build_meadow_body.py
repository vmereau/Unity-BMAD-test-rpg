"""
The farmhand's body in the wolf meadow (spec-area-1-wolf-meadow): the worker clothes and the base head in the last
frame of the "knocked down" clip, turned face down, settled on the ground and thinned to a few thousand triangles.

Input: an OBJ baked in Unity, not kept in the repository (12 MB): NPC_base Variant with CompanyWorker_baked.asset on
its body renderer, `knocked down.fbx` sampled at 98 %, BakeMesh of the body and the head, world space, groups Clothes,
Skin and Head. Run in a Blender session:

    runpy.run_path(r"...\\build_meadow_body.py", init_globals={"OBJ": r"...\\body.obj"}, run_name="__main__")

Writes ../MeadowBody.fbx: one object `Body`, origin on the ground under the hips, head toward +z (Unity).
"""
import math
import os

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
TARGET = 5200          # triangles, cap included


def read(path):
    verts, uvs, faces, mats = [], [], [], []
    names = ["Clothes", "Skin", "Head"]
    mat = 0
    for line in open(path):
        p = line.split()
        if not p:
            continue
        if p[0] == "v":
            verts.append([float(c) for c in p[1:4]])
        elif p[0] == "vt":
            uvs.append([float(c) for c in p[1:3]])
        elif p[0] == "usemtl":
            mat = names.index(p[1])
        elif p[0] == "f":
            faces.append([int(c.split("/")[0]) - 1 for c in p[1:4]])
            mats.append(mat)
    return names, verts, uvs, faces, mats


def main():
    names, v, uv, f, mats = read(OBJ)
    # Unity frame. The clip lies on its back with the head toward -z: turned over about its long axis (x and y flip).
    head = [i for face, m in zip(f, mats) if m == 2 for i in face]
    cx = sum(p[0] for p in v) / len(v)
    cz = sum(p[2] for p in v) / len(v)
    v = [[-(p[0] - cx), -p[1], p[2] - cz] for p in v]
    # head toward +z: half a turn about the vertical
    v = [[-p[0], p[1], -p[2]] for p in v]
    # Settle: every column of the body sinks by most of the gap under it, as limbs do.
    cell = 0.07
    low = {}
    for p in v:
        k = (round(p[0] / cell), round(p[2] / cell))
        low[k] = min(low.get(k, 9.0), p[1])
    def gap(p):
        kx, kz = round(p[0] / cell), round(p[2] / cell)
        near = [low[(kx + a, kz + b)] for a in range(-3, 4) for b in range(-3, 4) if (kx + a, kz + b) in low]
        return sum(near) / len(near)
    base = min(p[1] for p in v)
    v = [[p[0], (p[1] - base) - 0.85 * (gap(p) - base), p[2]] for p in v]
    base = min(p[1] for p in v)
    v = [[p[0], p[1] - base - 0.02, p[2]] for p in v]
    # A cloth cap over the back of the skull: the head's own faces, a finger outward.
    hc = Vector([sum(v[i][k] for i in head) / len(head) for k in range(3)])
    cap_faces = []
    for face, m in list(zip(f, mats)):
        if m != 2:
            continue
        c = sum((Vector(v[i]) for i in face), Vector()) / 3
        if c.y > hc.y - 0.045 and c.z > hc.z - 0.05:
            cap_faces.append(face)
    index = {}
    for face in cap_faces:
        new = []
        for i in face:
            if i not in index:
                d = Vector(v[i]) - hc
                p = Vector(v[i]) + d.normalized() * 0.014
                index[i] = len(v)
                v.append(list(p))
                uv.append([p.x * 2.0, p.z * 2.0])
            new.append(index[i])
        f.append(new)
        mats.append(3)
    names.append("Cap")

    old = bpy.data.objects.get("Body")
    if old:
        if not old.get("wolf_meadow_body"):
            raise RuntimeError("this file has an object 'Body' that isn't this script's: run it in a new file")
        bpy.data.objects.remove(old, do_unlink=True)
    mesh = bpy.data.meshes.new("Body")
    mesh.from_pydata([(-p[0], -p[2], p[1]) for p in v], [], [list(reversed(t)) for t in f])
    layer = mesh.uv_layers.new(name="UVMap")
    for loop in mesh.loops:
        layer.data[loop.index].uv = uv[loop.vertex_index]
    for n in names:
        mesh.materials.append(bpy.data.materials.get("Mb_" + n) or bpy.data.materials.new("Mb_" + n))
    mesh.polygons.foreach_set("material_index", mats)
    mesh.polygons.foreach_set("use_smooth", [True] * len(f))
    obj = bpy.data.objects.new("Body", mesh)
    obj["wolf_meadow_body"] = True
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=0.0004)
    bpy.ops.object.mode_set(mode='OBJECT')
    mod = obj.modifiers.new("d", 'DECIMATE')
    mod.ratio = TARGET / len(mesh.polygons)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="d")
    out = os.path.join(os.path.dirname(HERE), "MeadowBody.fbx")
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             object_types={'MESH'}, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    lo = [min(c[k] for c in obj.bound_box) for k in range(3)]
    hi = [max(c[k] for c in obj.bound_box) for k in range(3)]
    return {"triangles": len(obj.data.polygons), "size": [round(hi[k] - lo[k], 2) for k in range(3)]}


if __name__ == "__main__":
    result = main()
