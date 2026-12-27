"""Fit the Tripo Company hunter clothes to the canonical player skeleton (spec-company-hunting-camp).

Run in background Blender:  blender -b --python-exit-code 1 -P Tools/Blender/fit_company_hunter.py
Reuses fit_company_worker.py as a library (weights, pixels, surface tree). What differs from the worker clothes:
- the source stands upright, so nothing is straightened, slid or conformed: only the forearms, which drift forward;
- its neck cloth is kept: the head is cut off along the cloth's top edge and the rim is rolled in to the neck,
  instead of rebuilding a collar (no prepare_armor_neck step);
- hand skin is told from the brown wrist wraps by position, not by colour (the leather is as saturated as the skin).

The raw download is kept in Tools/Blender/sources/company_hunter/ (gitignored).
"""
from pathlib import Path
import json
import math
import runpy
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

ROOT = Path(__file__).resolve().parents[2]
W = runpy.run_path(str(ROOT/'Tools/Blender/fit_company_worker.py'), run_name='worker_lib')
SOURCES = ROOT/'Tools/Blender/sources/company_hunter'
SOURCE = SOURCES/'hunter_clothes.fbx'
FOLDER = ROOT/'Assets/_Game/Art/Characters/Humanoids/models/Company/Hunter clothes'
OUTPUT = FOLDER/'CompanyHunter_Fitted.fbx'
TEXTURE = FOLDER/'T_CompanyHunter_BaseColor.png'
NAME = 'CompanyHunter'

HEIGHT_M = 1.8561            # the source is 1 unit tall: the canonical body's height
SOURCE_CUFF_X = .726         # where the source's wrist wraps end, after scaling
CUFF_X = .735                # ...and where they must end: 1 cm past the canonical wrist joint
CUFF_TAPER = .24            # the wraps are gathered toward the wrist: at full width a bent wrist left the cuff gaping
HAND_TUCK = .017            # the old hand is slid this far inward: OutfitHandGraft drops it, but starts the new hand 8 mm
                             # inside its innermost point, and a wide cuff needs more wrist inside it than that
RIM_FRONT = (-.115, 1.570)   # (y, z): the top edge of the neck cloth under the chin...
RIM_BACK = (.080, 1.645)     # ...and at the nape; the head is cut off above the line through both
RIM_RADIUS = .135            # the cut only reaches this far from the neck's axis: the fur yoke stays whole
NECK_AXIS_Y = .02

clamp01 = W['clamp01']


def canonical_points(objects):
    return np.array([((o.matrix_world@v.co)*100)[:] for o in objects for v in o.data.vertices])


def arm_axis(points, side):
    """Centre (y, z) of the arm per 2 cm of |x| from .30 to .72."""
    out = []
    for low in np.arange(.30, .72, .02):
        q = points[(points[:, 0]*side > low) & (points[:, 0]*side <= low+.02) & (points[:, 2] > 1.2)]
        if len(q) >= 8:
            out.append((low+.01, (q[:, 1].min()+q[:, 1].max())/2, (q[:, 2].min()+q[:, 2].max())/2))
    return np.array(out)


def fit_arms(world, body):
    report = {}
    points = np.array([p[:] for p in world])
    for side in (1, -1):
        mine, theirs = arm_axis(points, side), arm_axis(body, side)
        xs = mine[:, 0]
        dy = np.polyfit(xs, np.interp(xs, theirs[:, 0], theirs[:, 1])-mine[:, 1], 2)
        dz = np.polyfit(xs, np.interp(xs, theirs[:, 0], theirs[:, 2])-mine[:, 2], 2)
        k = (CUFF_X-.30)/(SOURCE_CUFF_X-.30)
        for p in world:
            ax = p.x*side
            if ax <= .17:
                continue
            at, blend = min(max(ax, .30), .72), W['_smoothstep'](.17, .32, ax)
            p.y += float(np.polyval(dy, at))*blend
            p.z += float(np.polyval(dz, at))*blend
            if ax > .30:
                p.x = side*(.30+(ax-.30)*k)
            if ax > .62 and p.z > 1.2:
                t = 1-CUFF_TAPER*W['_smoothstep'](.62, SOURCE_CUFF_X, ax)
                y, z = (float(np.interp(min(ax, .71), theirs[:, 0], theirs[:, i])) for i in (1, 2))
                p.y, p.z = y+(p.y-y)*t, z+(p.z-z)*t
        report['left' if side > 0 else 'right'] = {
            'shift_y_at_.35_.55_.70': [round(float(np.polyval(dy, x)), 4) for x in (.35, .55, .70)],
            'shift_z_at_.35_.55_.70': [round(float(np.polyval(dz, x)), 4) for x in (.35, .55, .70)]}
    return report


def cut_head(mesh, neck_tree):
    """Cut the generated head off along the neck cloth and roll the rim in to the neck. Mesh in metres."""
    slope = (RIM_BACK[1]-RIM_FRONT[1])/(RIM_BACK[0]-RIM_FRONT[0])
    normal = Vector((0, -slope, 1)).normalized()
    origin = Vector((0, RIM_FRONT[0], RIM_FRONT[1]))
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        near = {v for v in bm.verts if math.hypot(v.co.x, v.co.y-NECK_AXIS_Y) < RIM_RADIUS and v.co.z > 1.5}
        geom = list(near)+[e for e in bm.edges if all(v in near for v in e.verts)]+[f for f in bm.faces if all(v in near for v in f.verts)]
        bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=origin, plane_no=normal, clear_outer=True)
        above = [v for v in bm.verts if (v.co-origin).dot(normal) > 1e-4 and v.co.z > 1.60 and abs(v.co.x) < .2]
        bmesh.ops.delete(bm, geom=above, context='VERTS')
        # Only the largest shell stays: scraps of jaw and ear go.
        seen, shells = set(), []
        for v in bm.verts:
            if v in seen:
                continue
            stack, shell = [v], []
            seen.add(v)
            while stack:
                a = stack.pop()
                shell.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b not in seen:
                        seen.add(b)
                        stack.append(b)
            shells.append(shell)
        shells.sort(key=len, reverse=True)
        scraps = [v for s in shells[1:] if max(q.co.z for q in s) > 1.5 and max(abs(q.co.x) for q in s) < .2 for v in s]
        bmesh.ops.delete(bm, geom=scraps, context='VERTS')
        rim = [e for e in bm.edges if e.is_boundary and all(abs((v.co-origin).dot(normal)) < .004 and v.co.z > 1.55 for v in e.verts)]
        uv = bm.loops.layers.uv.active
        # The rolled edge takes the colour of the cloth under it: at the rim itself the texture already runs into skin.
        cloth = [v for v in bm.verts if v.co.z > 1.48 and -.035 < (v.co-origin).dot(normal) < -.018 and v.link_loops]
        tree = KDTree(len(cloth))
        for i, v in enumerate(cloth):
            tree.insert(v.co, i)
        tree.balance()
        rings = {}
        for v in {v for e in rim for v in e.verts}:
            out = Vector((v.co.x, v.co.y-NECK_AXIS_Y, 0)).normalized()
            hit, _, _, distance = neck_tree.find_nearest(v.co)
            a = v.co-out*.006+Vector((0, 0, .003))
            b = v.co-out*min(.05, max(.012, distance+.006))-Vector((0, 0, .012))
            c = b-out*.006-Vector((0, 0, .03))
            rings[v] = [v]+[bm.verts.new(p) for p in (a, b, c)]
        for e in rim:
            loop = next(l for l in e.link_loops)
            first, second = loop.vert, loop.link_loop_next.vert
            _, at, _ = tree.find((first.co+second.co)/2-normal*.026)
            colour = cloth[at].link_loops[0][uv].uv.copy()
            for i in range(3):
                face = bm.faces.new((rings[second][i], rings[first][i], rings[first][i+1], rings[second][i+1]))
                face.smooth = True
                for l, (du, dv) in zip(face.loops, ((.004, 0), (0, 0), (0, .004), (.004, .004))):
                    l[uv].uv = (colour.x+du, colour.y+dv)
        bm.to_mesh(mesh)
        return {'rim_edges': len(rim), 'scraps': len(scraps), 'above_deleted': len(above)}
    finally:
        bm.free()


def split_cuffs(mesh):
    """Cut the mesh exactly at the cuff and part the hand from it: a face with corners on both sides spikes when the
    wrist bends. Returns whether each vertex belongs to a hand."""
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        for side in (1, -1):
            near = [v for v in bm.verts if v.co.x*side > .6 and v.co.z > 1.2]
            chosen = set(near)
            geom = near+[e for e in bm.edges if all(v in chosen for v in e.verts)]+[f for f in bm.faces if all(v in chosen for v in f.verts)]
            cut = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=(side*CUFF_X, 0, 0), plane_no=(side, 0, 0))
            bmesh.ops.split_edges(bm, edges=[e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)])
        hand = {v for f in bm.faces if abs(f.calc_center_median().x) > CUFF_X and f.calc_center_median().z > 1.2 for v in f.verts}
        bm.verts.index_update()
        skin = [v in hand for v in bm.verts]
        for v in hand:
            v.co.x -= math.copysign(HAND_TUCK, v.co.x)
        bm.to_mesh(mesh)
        return skin
    finally:
        bm.free()


def run():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.import_scene.fbx(filepath=str(W['CANONICAL']))
    rig = next(o for o in scene.objects if o.type == 'ARMATURE')
    body = next(o for o in scene.objects if o.type == 'MESH' and '_body' in o.name)
    head = next(o for o in scene.objects if o.type == 'MESH' and '_head' in o.name)
    rig.data.pose_position = 'REST'
    if rig.animation_data:
        rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    bpy.context.view_layer.update()
    before = set(scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE))
    armor = next(o for o in scene.objects if o not in before and o.type == 'MESH')
    mesh = armor.data
    world = [armor.matrix_world@v.co for v in mesh.vertices]
    floor = min(p.z for p in world)
    world = [Vector((p.y, -p.x, p.z-floor))*HEIGHT_M for p in world]   # it faces +x; the canonical body faces -y
    arms = fit_arms(world, canonical_points([body]))
    armor.parent = None
    armor.matrix_world = Matrix.Identity(4)
    for v, p in zip(mesh.vertices, world):
        v.co = p
    if mesh.has_custom_normals:
        with bpy.context.temp_override(object=armor, active_object=armor, selected_objects=[armor]):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    cut = cut_head(mesh, W['_surface_tree']([body, head], 100))
    skin = split_cuffs(mesh)
    for p in mesh.polygons:
        p.use_smooth = True
    for v in mesh.vertices:
        v.co = v.co/100   # the canonical import's world is 1/100 of a metre
    capped = W['_transfer_weights'](armor, body, skin)
    armor.parent = rig
    armor.matrix_world = Matrix.Identity(4)
    armor.modifiers.new('CanonicalArmature', 'ARMATURE').object = rig
    armor.name = mesh.name = NAME
    mesh.materials.clear()
    mesh.materials.append(bpy.data.materials.new('M_CompanyHunter'))
    bpy.ops.object.select_all(action='DESELECT')
    armor.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    FOLDER.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT), use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                             bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', path_mode='STRIP')
    image = bpy.data.images.load(str(SOURCES/'base_color.jpg'))
    _ = image.pixels[0]   # loads the pixels before the path changes
    image.filepath_raw, image.file_format = str(TEXTURE), 'PNG'
    image.save()
    return {'vertices': len(mesh.vertices), 'triangles': sum(len(p.vertices)-2 for p in mesh.polygons), 'arms': arms, 'cut': cut,
            'skin_vertices': sum(skin), 'cloth_hand_capped': capped}


if __name__ == '__main__':
    print('RESULT', json.dumps(run(), indent=1))
