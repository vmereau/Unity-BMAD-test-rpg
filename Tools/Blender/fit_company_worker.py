"""Fit the Meshy Company worker clothes to the canonical player skeleton.

Run run() through the connected Blender (spec-company-worker-clothes). Modeled on fit_company_grunt.py; the
numbers here are measured on this source. All work occurs in temporary scenes: the raw download, the active
scene and the canonical head / body stay untouched.

The raw download (152k-vertex FBX + 4K maps) is large and kept locally in Tools/Blender/sources/company_worker/
(gitignored). export_textures() writes the 2K maps the Unity material uses.
"""
from pathlib import Path
import json
import math
import os
import runpy
import tempfile
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / 'Assets/_Game/Art/Characters/Humanoids/models/Company/Worker clothes'
SOURCES = ROOT / 'Tools/Blender/sources/company_worker'
SOURCE = SOURCES / 'worker_clothes.fbx'
CANONICAL = ROOT / 'Assets/_Game/Art/Characters/Humanoids/models/test base hero/base hero canonical split.fbx'
PROFILE = ROOT / 'Assets/_Game/Art/Characters/Humanoids/models/test base hero/base hero split.fbx'
OUTPUT = FOLDER / 'CompanyWorker_Fitted.fbx'
NAME = 'CompanyWorker'

DECIMATE_RATIO = .3          # 152k -> ~46k vertices, the grunt source's density
SKIN_SATURATION = .19        # linen ~.12, hand skin ~.25 (measured on the base colour)
CUFF_TARGET_X = .735         # sleeve ends 1 cm past the canonical wrist joint (.725)
SLEEVE_DROP_Z = .02          # source sleeves sit 2 cm above the canonical arm line...
SLEEVE_FORWARD_Y = .03       # ...and 3 cm behind it (+Y is the back)
CUFF_TAPER = .25             # gather the wide cuff toward the wrist (radius x .75 at the cuff)
HAND_CLOTH_MAX = .30         # cloth past the wrist keeps less Hand weight than OutfitHandGraft's .45 skin test
LINEN_PATCH = (.07, .04, .15)        # (u, v, size): plain linen in the atlas, used by the neck sleeve
COLLAR_UV_ORIGIN = [.07, .04]        # same linen block for the rebuilt collar rim (a small patch reads as flat skin)
COLLAR_UV_SPAN = [.15, .15]
HEAD_CUT_M = 1.55            # the generated neck / head is cut off above this...
HEAD_CUT_RADIUS_M = .11      # ...within this radius of the neck axis (grunt .16 flattens this shirt's shoulder tops)
NECK_AXIS_Y = .03            # the generated head sits behind the origin: cut around its own axis
HEAD_REMNANT_M = 1.63        # nothing of the shirt is this high inside the shoulders: ear / skull leftovers go
COLLAR_CUT_M = 1.53          # rebuilt collar band starts here (leather default 1.49 rebuilds the whole upper chest)
COLLAR_CUT_RADIUS_M = .095
# Torso fit (spec-worker-clothes-fit-pass): the source leans back from the waist up and stands hunched. Unfitted, its
# chest was 0.5-1.4 cm inside the canonical body, its back 3-4.6 cm off it and the cloth behind the neck 9-16 cm above
# the shoulder line. Three moves, in order: shear the torso forward (LEAN_*), slide the back panel forward by a
# smooth amount per height (BACK_*: folds, belt and relief move as they are), conform the yoke (nape, shoulder tops)
# to the body (YOKE_*). Conforming the whole back instead printed the body's shape into the cloth and crushed the belt.
LEAN_FROM_Z = 1.10           # the belt line: nothing moves under it
LEAN_PER_M = .07             # forward shift per metre of height above it (1.75 cm at the chest, 2.5 at the shoulders)...
LEAN_MAX = .03               # ...capped at the sleeves' own shift
BACK_CLEARANCE = .013        # the back panel is slid until its mid-strip median clearance at each height is this
BACK_BANDS = (1.00, 1.50, .05)   # heights measured (from, to, step); the slide fades out to HEM_Z[0] and BACK_TOP_Z
BACK_TOP_Z = 1.58
BACK_MAX = .04               # a larger slide would fold the back over itself (the y weight's slope)
HEM_Z = (.93, 1.03)          # nothing moves under .93 (the shirt hem); full effect from 1.03
YOKE_Z = (1.40, 1.48)        # the yoke: conformed above this...
YOKE_X = (.10, .26)          # ...fading out toward the armholes (reaching further leaves a ledge at the sleeve)
YOKE_CLEARANCE = .012        # yoke cloth this close to the body is left alone
YOKE_KEEP = .25              # share of the extra clearance kept
YOKE_PASSES = 3              # smoothing dilutes each pass: repeat
YOKE_SMOOTH = 12             # neighbour-averaging iterations of the displacement per pass
EASE_MIN = .004              # cloth nearer than this (or inside the body) is eased out toward it...
EASE_X = (.10, .14)          # ...only this close to the midline: nearer the shoulders, pushing it out creased it
EASE_TOP_Z = (1.44, 1.50)    # ...and under the collar, which sits on the neck by design


def clamp01(x):
    return max(0., min(1., x))


def _image_pixels(path):
    image = bpy.data.images.load(str(path), check_existing=False)
    try:
        w, h = image.size
        pixels = np.empty(w*h*4, np.float32)
        image.pixels.foreach_get(pixels)
        return pixels.reshape(h, w, 4), w, h
    finally:
        bpy.data.images.remove(image)


def _patch_is_linen(pixels, w, h, u0, v0, su, sv):
    patch = pixels[int(v0*h):int((v0+sv)*h), int(u0*w):int((u0+su)*w), :3]
    sat = (patch.max(2)-patch.min(2))/np.maximum(patch.max(2), 1e-4)
    return float(np.median(sat)), float(patch.mean(axis=(0, 1)).std())


def _apply_decimate(obj, ratio):
    modifier = obj.modifiers.new('Decimate', 'DECIMATE')
    modifier.ratio = ratio
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
        bpy.ops.object.modifier_apply(modifier=modifier.name)


def _vertex_saturation(mesh, pixels, w, h):
    uv = mesh.uv_layers.active.data
    total = np.zeros(len(mesh.vertices), np.float32)
    count = np.zeros(len(mesh.vertices), np.float32)
    for loop in mesh.loops:
        u, v = uv[loop.index].uv
        c = pixels[min(h-1, max(0, int(v*h))), min(w-1, max(0, int(u*w))), :3]
        top = c.max()
        total[loop.vertex_index] += (top-c.min())/max(top, 1e-4)
        count[loop.vertex_index] += 1
    return total/np.maximum(count, 1)


def _hand_skin(mesh, world, saturation):
    """Hand skin = saturated vertices past the forearm, smoothed by two neighbour-majority passes."""
    skin = [abs(p.x) > .66 and p.z > 1.2 and s > SKIN_SATURATION for p, s in zip(world, saturation)]
    neighbours = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbours[a].append(b)
        neighbours[b].append(a)
    for _ in range(2):
        skin = [abs(world[i].x) > .66 and world[i].z > 1.2 and
                (sum(skin[n] for n in neighbours[i])+skin[i])*2 > len(neighbours[i])+1
                for i in range(len(skin))]
    return skin


def _cover_chest_skin(mesh, world, saturation):
    """The source's neckline slit is textured with skin: give those faces plain linen UVs."""
    uv = mesh.uv_layers.active.data
    u0, v0, size = LINEN_PATCH
    covered = 0
    for polygon in mesh.polygons:
        ids = polygon.vertices
        centre = sum((world[i] for i in ids), Vector())/len(ids)
        if not (1.35 < centre.z < 1.62 and abs(centre.x) < .08 and centre.y < 0):
            continue
        if sum(saturation[i] for i in ids)/len(ids) <= SKIN_SATURATION:
            continue
        for index in polygon.loop_indices:
            p = world[mesh.loops[index].vertex_index]
            uv[index].uv = (u0+size*clamp01((p.x+.08)/.16), v0+size*clamp01((p.z-1.35)/.27))
        covered += 1
    return covered


def _sleeve_axis(world, skin, side):
    """Cross-section centre (y, z) of the sleeve per 1 cm x bin, from cloth vertices only."""
    bins = {}
    for p, s in zip(world, skin):
        if s or p.z < 1.2 or p.x*side < .30:
            continue
        bins.setdefault(int(abs(p.x)*100), []).append(p)
    axis = {}
    for key, points in bins.items():
        ys = [p.y for p in points]
        zs = [p.z for p in points]
        axis[key] = ((min(ys)+max(ys))*.5, (min(zs)+max(zs))*.5)
    return axis


def _fit_arms(world, skin):
    """Lower / bring forward the sleeves, shorten them so the cuff ends at CUFF_TARGET_X, gather the cuff."""
    report = {}
    for side in (1, -1):
        xs = sorted(abs(p.x) for p, s in zip(world, skin) if s and p.x*side > 0)
        if len(xs) < 50:
            raise ValueError(f'Too few hand-skin vertices on side {side}: {len(xs)}')
        cuff = xs[len(xs)//50]  # 2nd percentile: the innermost skin, ignoring stray texels
        axis = _sleeve_axis(world, skin, side)
        k = (CUFF_TARGET_X-.22)/(cuff-.22)
        report['left' if side > 0 else 'right'] = {'cuff_x': round(cuff, 4), 'x_scale': round(k, 4)}
        for i, p in enumerate(world):
            if p.x*side <= 0:
                continue
            ax = abs(p.x)
            if not skin[i] and .64 < ax < cuff+.01 and p.z > 1.2:
                centre = axis.get(int(ax*100))
                if centre:
                    t = 1-CUFF_TAPER*clamp01((ax-.64)/(cuff-.64))
                    p.y = centre[0]+(p.y-centre[0])*t
                    p.z = centre[1]+(p.z-centre[1])*t
            blend = clamp01((ax-.17)/.10)
            p.z -= SLEEVE_DROP_Z*blend
            p.y -= SLEEVE_FORWARD_Y*blend
            if ax > .22:
                p.x = side*(.22+(ax-.22)*k)
    return report


def _smoothstep(a, b, x):
    t = clamp01((x-a)/(b-a))
    return t*t*(3-2*t)


def _surface_tree(objects, scale):
    positions, triangles = [], []
    for obj in objects:
        obj.data.calc_loop_triangles()
        base = len(positions)
        positions += [(obj.matrix_world@v.co)*scale for v in obj.data.vertices]
        triangles += [tuple(base+i for i in t.vertices) for t in obj.data.loop_triangles]
    return BVHTree.FromPolygons(positions, triangles, all_triangles=True)


def _signed_clearance(tree, p):
    """(distance to the body surface, negative inside; unit direction pointing out of the body)."""
    hit, normal, _, distance = tree.find_nearest(p)
    if hit is None:
        raise ValueError(f'No body surface near {tuple(p)}')
    if distance < 1e-7:
        return 0., normal
    away = (p-hit)/distance
    return (distance, away) if away.dot(normal) >= 0 else (-distance, -away)


def _lean(z):
    return min(LEAN_MAX, max(0., z-LEAN_FROM_Z)*LEAN_PER_M)


def _straighten_torso(world):
    """Shear the torso forward above the belt; the sleeves already moved by SLEEVE_FORWARD_Y in _fit_arms."""
    for p in world:
        p.y -= _lean(p.z)*(1-clamp01((abs(p.x)-.17)/.10))


def _slide_back(world, tree):
    """Slide the back panel forward so its median clearance per height is BACK_CLEARANCE (positions in metres).

    One amount per height, interpolated and applied to everything behind the spine line: a smooth move, so the
    cloth keeps its own shape instead of taking the body's. Returns {height: slide} for the report.
    """
    low, high, step = BACK_BANDS
    centres = np.arange(low+step/2, high, step)
    samples = [[] for _ in centres]
    for p in world:
        k = int((p.z-low)//step)
        if 0 <= k < len(centres) and abs(p.x) < .12 and p.y > .03:
            clearance, out = _signed_clearance(tree, p)
            if out.y > .5:
                samples[k].append(clearance)
    known = [k for k, v in enumerate(samples) if len(v) >= 10]
    if not known:
        raise ValueError('No back cloth found to measure the slide on')
    # A sparse band takes its neighbours' value: a zero there would dent the back at that height.
    slide = np.interp(centres, centres[known], [float(np.median(samples[k]))-BACK_CLEARANCE for k in known])
    slide = np.clip(slide, 0., BACK_MAX)
    padded = np.concatenate([slide[:1], slide, slide[-1:]])
    slide = padded[:-2]*.25+padded[1:-1]*.5+padded[2:]*.25
    heights = np.concatenate([[HEM_Z[0]], centres, [high, BACK_TOP_Z]])
    amounts = np.concatenate([[0.], slide, [slide[-1], 0.]])
    if not np.all(np.diff(heights) > 0):
        raise ValueError('HEM_Z / BACK_BANDS / BACK_TOP_Z must be increasing heights')
    for p in world:
        amount = float(np.interp(p.z, heights, amounts))
        if amount > 0:
            p.y -= amount*_smoothstep(-.02, .06, p.y)*(1-clamp01((abs(p.x)-.17)/.10))
    return {f'{c:.3f}': round(float(a), 4) for c, a in zip(centres, slide)}


def _conform_yoke(mesh, world, tree):
    """Pull the nape and the shoulder tops down to the canonical body, ease the chest out of it (metres).

    Yoke cloth lying behind or above its nearest body point has its clearance above YOKE_CLEARANCE scaled by
    YOKE_KEEP; cloth inside the body near the midline is eased out to EASE_MIN. The displacement is averaged over
    mesh neighbours so folds move as a whole. Runs after the head cut: the generated neck would pin the nape.
    """
    count = len(world)
    edges = np.array([e.vertices[:] for e in mesh.edges], np.int64)
    degree = np.bincount(edges.ravel(), minlength=count).astype(np.float32)[:, None]

    def yoke(p):
        return _smoothstep(*YOKE_Z, p.z)*(1-_smoothstep(*YOKE_X, abs(p.x)))

    def middle(p):
        return _smoothstep(*HEM_Z, p.z)*(1-_smoothstep(*EASE_X, abs(p.x)))*(1-_smoothstep(*EASE_TOP_Z, p.z))

    largest = 0.
    for _ in range(YOKE_PASSES):
        move = np.zeros((count, 3), np.float32)
        for i, p in enumerate(world):
            if p.z < HEM_Z[0] or abs(p.x) > YOKE_X[1]:
                continue
            clearance, out = _signed_clearance(tree, p)
            if clearance < EASE_MIN:
                pull = (clearance-EASE_MIN)*middle(p)  # negative: outward, on every side
            elif clearance > YOKE_CLEARANCE:
                behind = _smoothstep(0, .4, max(out.y, out.z))
                pull = (clearance-YOKE_CLEARANCE)*(1-YOKE_KEEP)*behind*yoke(p)
            else:
                continue
            move[i] = (-out.x*pull, -out.y*pull, -out.z*pull)
        for _ in range(YOKE_SMOOTH):
            total = move.copy()
            np.add.at(total, edges[:, 0], move[edges[:, 1]])
            np.add.at(total, edges[:, 1], move[edges[:, 0]])
            move = total/(1+degree)
        largest = max(largest, float(np.linalg.norm(move, axis=1).max()))
        for p, m in zip(world, move):
            p.x += float(m[0])
            p.y += float(m[1])
            p.z += float(m[2])
    pushed = 0
    for p in world:
        if middle(p) < .999:
            continue
        clearance, out = _signed_clearance(tree, p)
        if clearance < 0:  # what the smoothed passes left inside the body: out to its surface, plus a hair
            p += out*(.001-clearance)
            pushed += 1
    return {'largest_pass_move_m': round(largest, 4), 'left_inside_pushed_out': pushed}


def _open_collar_pinches(mesh, skin):
    """Delete the faces around vertices where the collar opening would touch itself.

    prepare_armor_neck removes the faces above COLLAR_CUT_M inside COLLAR_CUT_RADIUS_M and walks the opening left
    behind as one loop; a vertex with more than two boundary edges there ("branched") stops it. Moving the cloth
    changes where that cut lands, so the same cut is simulated here and its pinch points are opened beforehand.
    Returns (faces removed, skin flags of the remaining vertices).
    """
    def cut(face):
        c = face.calc_center_median()
        return c.z > COLLAR_CUT_M/100 and math.hypot(c.x, c.y) < COLLAR_CUT_RADIUS_M/100

    removed = 0
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        layer = bm.verts.layers.int.new('_skin')
        for vertex in bm.verts:
            vertex[layer] = int(skin[vertex.index])
        for _ in range(20):
            gone = {f for f in bm.faces if cut(f)}
            ends = {}
            for edge in bm.edges:
                if sum(f not in gone for f in edge.link_faces) == 1:
                    for vertex in edge.verts:
                        ends[vertex] = ends.get(vertex, 0)+1
            # Only where the cut itself passes: a bow-tie elsewhere on the mesh is not this step's business.
            pinched = [v for v, n in ends.items() if n > 2 and v.co.z > (COLLAR_CUT_M-.02)/100
                       and any(f in gone for f in v.link_faces)]
            if not pinched:
                break
            faces = {f for v in pinched for f in v.link_faces if f not in gone}
            removed += len(faces)
            bmesh.ops.delete(bm, geom=list(faces), context='FACES')
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        else:
            raise ValueError('Collar opening still pinched after 20 passes')
        bm.verts.index_update()
        skin = [bool(v[layer]) for v in bm.verts]
        bm.verts.layers.int.remove(layer)
        bm.to_mesh(mesh)
    finally:
        bm.free()
    return removed, skin


def _transfer_weights(armor, body, skin):
    """Barycentric canonical weights (grunt recipe), then pin hand skin to Hand and cap Hand on cloth."""
    body.data.calc_loop_triangles()
    positions = [body.matrix_world@v.co for v in body.data.vertices]
    triangles = [tuple(t.vertices) for t in body.data.loop_triangles]
    tree = BVHTree.FromPolygons(positions, triangles, all_triangles=True)
    groups = {g.index: armor.vertex_groups.new(name=g.name).index for g in body.vertex_groups}
    names = {g.index: g.name for g in body.vertex_groups}
    by_name = {g.name: g.index for g in body.vertex_groups}
    head, neck = by_name.get('mixamorig:Head'), by_name.get('mixamorig:Neck')
    capped = 0
    for vertex in armor.data.vertices:
        q, _, face, _ = tree.find_nearest(vertex.co)
        ids = triangles[face]
        a, b, c = [positions[i] for i in ids]
        bary = barycentric_transform(q, a, b, c, Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        weights = {}
        for index, factor in zip(ids, bary):
            for influence in body.data.vertices[index].groups:
                weights[influence.group] = weights.get(influence.group, 0)+max(0, factor)*influence.weight
        # The collar must not follow the chin through Head influence.
        if vertex.co.z > .0149 and math.hypot(vertex.co.x, vertex.co.y) < .0016 and head is not None:
            weights[neck] = weights.get(neck, 0)+weights.pop(head, 0)
        side = 'Left' if vertex.co.x > 0 else 'Right'
        hand, forearm = by_name[f'mixamorig:{side}Hand'], by_name[f'mixamorig:{side}ForeArm']
        if skin[vertex.index]:
            # Skin is dropped by OutfitHandGraft (Hand + finger weight >= .45): make that test exact.
            weights = {hand: 1.}
        elif abs(vertex.co.x) > .0062:
            total = sum(weights.values())
            handlike = [g for g in weights if f'{side}Hand' in names[g]]
            handsum = sum(weights[g] for g in handlike)
            if total > 0 and handsum/total > HAND_CLOTH_MAX:
                scale = HAND_CLOTH_MAX*total/handsum
                excess = 0.
                for g in handlike:
                    excess += weights[g]*(1-scale)
                    weights[g] *= scale
                weights[forearm] = weights.get(forearm, 0)+excess
                capped += 1
        weights = sorted(weights.items(), key=lambda x: x[1], reverse=True)[:4]
        total = sum(w for _, w in weights)
        if total <= 0:
            raise ValueError('Unweighted outfit vertex')
        for group, weight in weights:
            if weight/total > 1e-6:
                armor.vertex_groups[groups[group]].add([vertex.index], weight/total, 'REPLACE')
    return capped


def _linen_uv(p):
    u0, v0, size = LINEN_PATCH
    return (u0+size*(math.atan2(p.y, p.x)/math.tau+.5), v0+size*min(1, max(0, (p.z-1.49)/.14)))


def conforming_neck(source, profile, destination):
    """Cloth shell over the canonical lower-neck skin (fit_company_grunt.conforming_neck, linen UVs)."""
    previous = bpy.context.window.scene
    scene = bpy.data.scenes.new('CompanyWorkerConformingCollar')
    bpy.context.window.scene = scene
    try:
        bpy.ops.import_scene.fbx(filepath=str(source))
        armor = next(o for o in scene.objects if o.type == 'MESH')
        rig = next(o for o in scene.objects if o.type == 'ARMATURE')
        rig.data.pose_position = 'REST'
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(profile))
        imported = set(scene.objects)-before
        neck = next(o for o in imported if o.type == 'MESH' and '_head' in o.name)
        matrix = neck.matrix_world.copy()
        inverse = matrix.inverted()
        bm = bmesh.new()
        try:
            bm.from_mesh(neck.data)
            # Higher behind / along the neck, lower under the chin.
            bmesh.ops.bisect_plane(bm, geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
                plane_co=inverse@Vector((0, 0, .01606)), plane_no=matrix.to_3x3().transposed()@Vector((0, -.233, 1)),
                clear_outer=True, dist=1e-9)
            bmesh.ops.bisect_plane(bm, geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
                plane_co=inverse@Vector((0, 0, .01490)), plane_no=matrix.to_3x3().transposed()@Vector((0, 0, 1)),
                clear_inner=True, dist=1e-9)
            uv = bm.loops.layers.uv.active
            for vertex in bm.verts:
                p = matrix@vertex.co
                radius = math.hypot(p.x, p.y)
                if radius > 0:
                    p.x *= 1+.00004/radius
                    p.y *= 1+.00004/radius
                vertex.co = inverse@p
            for face in bm.faces:
                face.material_index = 0
                face.smooth = True
                for loop in face.loops:
                    loop[uv].uv = _linen_uv(matrix@loop.vert.co*100)
            bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
            # Round the visible cut edge with an inward return carrying the same influences.
            deform = bm.verts.layers.deform.active
            upper_edges = [e for e in bm.edges if e.is_boundary and all((matrix@v.co).z > .0157 for v in e.verts)]
            upper_vertices = {v for e in upper_edges for v in e.verts}
            inner = {}
            for vertex in upper_vertices:
                p = matrix@vertex.co
                radius = math.hypot(p.x, p.y)
                if radius > 0:
                    p.x *= 1-.000025/radius
                    p.y *= 1-.000025/radius
                p.z -= .000015
                new = bm.verts.new(inverse@p)
                for group, weight in vertex[deform].items():
                    new[deform][group] = weight
                inner[vertex] = new
            for edge in upper_edges:
                a, b = edge.verts
                face = bm.faces.new((a, b, inner[b], inner[a]))
                face.smooth = True
                for loop in face.loops:
                    u, _ = _linen_uv(matrix@loop.vert.co*100)
                    loop[uv].uv = (u, LINEN_PATCH[1]+LINEN_PATCH[2]*.9)
            bm.to_mesh(neck.data)
        finally:
            bm.free()
        neck.data.materials.clear()
        neck.data.materials.append(armor.data.materials[0])
        # Join matches UV layers by name: the head's layer must carry the outfit's name, or the sleeve's linen UVs
        # land in a dropped layer and the joined faces read (0, 0) (the head and the Meshy source name them apart).
        # Remove by name: removing a layer shifts the collection, so earlier references go stale.
        active_uv = neck.data.uv_layers.active.name
        for name in [l.name for l in neck.data.uv_layers if l.name != active_uv]:
            neck.data.uv_layers.remove(neck.data.uv_layers[name])
        neck.data.uv_layers.active.name = armor.data.uv_layers.active.name
        if neck.data.has_custom_normals:
            neck.data.normals_split_custom_set([(0, 0, 0)]*len(neck.data.loops))
        neck_matrix = neck.matrix_world.copy()
        neck.parent = rig
        neck.matrix_world = neck_matrix
        for modifier in neck.modifiers:
            if modifier.type == 'ARMATURE':
                modifier.object = rig
        for obj in imported:
            if obj != neck:
                bpy.data.objects.remove(obj, do_unlink=True)
        bpy.ops.object.select_all(action='DESELECT')
        armor.select_set(True)
        neck.select_set(True)
        bpy.context.view_layer.objects.active = armor
        bpy.ops.object.join()
        armor.name = armor.data.name = NAME
        # Re-export on the immutable canonical rig (no accumulated FBX bind drift).
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(CANONICAL))
        canonical_objects = set(scene.objects)-before
        final_rig = next(o for o in canonical_objects if o.type == 'ARMATURE')
        final_rig.data.pose_position = 'REST'
        if final_rig.animation_data:
            final_rig.animation_data.action = None
        for bone in final_rig.pose.bones:
            bone.matrix_basis.identity()
        armor_matrix = armor.matrix_world.copy()
        armor.parent = final_rig
        armor.matrix_world = armor_matrix
        for modifier in armor.modifiers:
            if modifier.type == 'ARMATURE':
                modifier.object = final_rig
        for obj in canonical_objects:
            if obj != final_rig:
                bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.objects.remove(rig, do_unlink=True)
        bpy.ops.object.select_all(action='DESELECT')
        armor.select_set(True)
        final_rig.select_set(True)
        bpy.context.view_layer.objects.active = final_rig
        bpy.ops.export_scene.fbx(filepath=str(destination), use_selection=True,
            object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
            use_mesh_modifiers=False, mesh_smooth_type='OFF', path_mode='STRIP')
        return len(armor.data.vertices)
    finally:
        bpy.context.window.scene = previous
        for obj in list(scene.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.scenes.remove(scene)


def run(keep_fitted=None):
    """Fit and export. keep_fitted: optional path that receives the stage before the collar rebuild (debugging)."""
    if not SOURCE.exists():
        raise FileNotFoundError(f'{SOURCE} is missing: download Meshy task 01a275cb-5d7d-7728-94b5-948e98301c0e '
                                '(FBX + textures) into Tools/Blender/sources/company_worker/')
    pixels, w, h = _image_pixels(SOURCES/'base_color.png')
    for u0, v0, su, sv in [LINEN_PATCH[:2]+(LINEN_PATCH[2],)*2, tuple(COLLAR_UV_ORIGIN+COLLAR_UV_SPAN)]:
        sat, spread = _patch_is_linen(pixels, w, h, u0, v0, su, sv)
        if sat > SKIN_SATURATION-.04:
            raise ValueError(f'UV patch {u0},{v0} is not plain linen (saturation {sat:.3f})')
    previous = bpy.context.window.scene
    scene = bpy.data.scenes.new('CompanyWorkerPreparation')
    bpy.context.window.scene = scene
    try:
        bpy.ops.import_scene.fbx(filepath=str(CANONICAL))
        rig = next(o for o in scene.objects if o.type == 'ARMATURE')
        body = next(o for o in scene.objects if o.type == 'MESH' and '_body' in o.name)
        rig.data.pose_position = 'REST'
        if rig.animation_data:
            rig.animation_data.action = None
        for bone in rig.pose.bones:
            bone.matrix_basis.identity()
        bpy.context.view_layer.update()
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(SOURCE))
        armor = next(o for o in scene.objects if o not in before and o.type == 'MESH')
        source_vertices = len(armor.data.vertices)
        _apply_decimate(armor, DECIMATE_RATIO)
        decimated_vertices = len(armor.data.vertices)
        source_matrix = armor.matrix_world.copy()
        world = [source_matrix@v.co for v in armor.data.vertices]
        floor = min(p.z for p in world)
        for p in world:
            p.z -= floor  # source is centred at the waist, in metres; the canonical rig matches it unscaled
        saturation = _vertex_saturation(armor.data, pixels, w, h)
        del pixels
        skin = _hand_skin(armor.data, world, saturation)
        covered = _cover_chest_skin(armor.data, world, saturation)
        arms = _fit_arms(world, skin)
        for vertex, p in zip(armor.data.vertices, world):
            vertex.co = p/100  # canonical import world is 1/100 game metres
        armor.matrix_world = Matrix.Identity(4)
        # Cut off only the generated neck / head.
        bm = bmesh.new()
        try:
            bm.from_mesh(armor.data)
            layer = bm.verts.layers.int.new('_skin')
            for vertex in bm.verts:
                vertex[layer] = int(skin[vertex.index])
            geom = {v for v in bm.verts if math.hypot(v.co.x, v.co.y-NECK_AXIS_Y/100) < HEAD_CUT_RADIUS_M/100}
            edges = [e for e in bm.edges if all(v in geom for v in e.verts)]
            faces = [f for f in bm.faces if all(v in geom for v in f.verts)]
            bmesh.ops.bisect_plane(bm, geom=list(geom)+edges+faces, dist=1e-8,
                plane_co=(0, 0, HEAD_CUT_M/100), plane_no=(0, 0, 1), clear_outer=True)
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > HEAD_REMNANT_M/100 and abs(v.co.x) < .0016],
                             context='VERTS')
            bm.verts.index_update()
            skin = [bool(v[layer]) for v in bm.verts]
            bm.verts.layers.int.remove(layer)
            bm.to_mesh(armor.data)
        finally:
            bm.free()
        # Straighten and conform what is left (the generated head is gone: it would drag the nape with it), in metres.
        head = next(o for o in before if o.type == 'MESH' and '_head' in o.name)
        world = [v.co*100 for v in armor.data.vertices]
        _straighten_torso(world)
        tree = _surface_tree([body, head], 100)
        back_slide = _slide_back(world, tree)
        conform = _conform_yoke(armor.data, world, tree)
        conform['back_slide_m'] = back_slide
        for vertex, p in zip(armor.data.vertices, world):
            vertex.co = p/100
        conform['collar_pinch_faces_removed'], skin = _open_collar_pinches(armor.data, skin)
        capped = _transfer_weights(armor, body, skin)
        armor.parent = rig
        armor.matrix_world = Matrix.Identity(4)
        modifier = armor.modifiers.new('CanonicalArmature', 'ARMATURE')
        modifier.object = rig
        armor.name = armor.data.name = NAME
        bpy.ops.object.select_all(action='DESELECT')
        armor.select_set(True)
        rig.select_set(True)
        bpy.context.view_layer.objects.active = rig
        (ROOT/'Temp').mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=str(ROOT/'Temp')) as staging:
            fitted = Path(staging)/'fitted.fbx'
            finished = Path(staging)/'finished.fbx'
            bpy.ops.export_scene.fbx(filepath=str(fitted), use_selection=True,
                object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                use_mesh_modifiers=False, mesh_smooth_type='OFF', path_mode='STRIP')
            if keep_fitted:
                Path(keep_fitted).parent.mkdir(parents=True, exist_ok=True)
                Path(keep_fitted).write_bytes(fitted.read_bytes())
            config = json.loads((ROOT/'Tools/Blender/configs/leather_neck.json').read_text(encoding='utf-8-sig'))
            config.update(outfit_name=NAME, collar_cut_m=COLLAR_CUT_M, collar_cut_radius_m=COLLAR_CUT_RADIUS_M, collar_uv_origin=COLLAR_UV_ORIGIN,
                          collar_uv_span=COLLAR_UV_SPAN, concentric_collar_openings=True)
            report = runpy.run_path(str(ROOT/'Tools/Blender/prepare_armor_neck.py'))['outfit'](
                config, fitted, CANONICAL, PROFILE, finished)
            staged_final = Path(staging)/'final.fbx'
            report['with_conforming_sleeve_vertices'] = conforming_neck(finished, PROFILE, staged_final)
            FOLDER.mkdir(parents=True, exist_ok=True)
            os.replace(staged_final, OUTPUT)
        summary = {'output': str(OUTPUT), 'source_vertices': source_vertices,
                   'decimated_vertices': decimated_vertices, 'skin_vertices': sum(skin),
                   'cloth_hand_capped': capped, 'chest_skin_faces_covered': covered, 'arms': arms,
                   'conform': conform, 'collar': report}
    finally:
        bpy.context.window.scene = previous
        for obj in list(scene.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.scenes.remove(scene)
    try:
        summary['fit'] = measure()['summary']
    except Exception as error:  # the FBX is already written: keep the report
        summary['fit'] = {'error': str(error)}
    return summary


def _sharp_edges(cloth, degrees=45.):
    """Edges folded past `degrees` around the shoulders and armpits (|x| .15-.42, above 1.30 m): creases the
    regression guard for the torso fit (3 before it existed, 6 with it; a first version reached 27)."""
    bm = bmesh.new()
    try:
        bm.from_mesh(cloth.data)
        bm.transform(cloth.matrix_world)
        bm.normal_update()
        count = 0
        for edge in bm.edges:
            if len(edge.link_faces) != 2:
                continue
            middle = (edge.verts[0].co+edge.verts[1].co)*50
            if .15 < abs(middle.x) < .42 and middle.z > 1.30 and edge.calc_face_angle(0) > math.radians(degrees):
                count += 1
        return count
    finally:
        bm.free()


def measure(path=None):
    """Clearance of a fitted FBX against the canonical body + head, in metres (bind pose).

    'bands': per 5 cm of height, [count, median, 90th percentile, max] for the back (y > .03) and the front
    (y < -.03) of the torso (|x| < .20), the rebuilt collar left out. 'summary' holds the numbers the fit is judged
    on; 'shirt_inside_body' counts only the strip the fit eases out (|x| < EASE_X[0], 1.05-1.47 m).
    """
    path = path or OUTPUT
    previous = bpy.context.window.scene
    scene = bpy.data.scenes.new('CompanyWorkerMeasure')
    bpy.context.window.scene = scene
    try:
        bpy.ops.import_scene.fbx(filepath=str(CANONICAL))
        reference = [o for o in scene.objects if o.type == 'MESH' and ('_body' in o.name or '_head' in o.name)]
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(path))
        cloth = next(o for o in scene.objects if o not in before and o.type == 'MESH')
        for obj in scene.objects:
            if obj.type == 'ARMATURE':
                obj.data.pose_position = 'REST'
        bpy.context.view_layer.update()
        tree = _surface_tree(reference, 100)
        points = [(cloth.matrix_world@v.co)*100 for v in cloth.data.vertices]
        signed = np.array([_signed_clearance(tree, p)[0] for p in points])
        xyz = np.array([p[:] for p in points])
        x, y, z = np.abs(xyz[:, 0]), xyz[:, 1], xyz[:, 2]

        def stats(mask):
            values = signed[mask]
            if not len(values):
                return None
            return [int(len(values)), round(float(np.median(values)), 4),
                    round(float(np.percentile(values, 90)), 4), round(float(values.max()), 4)]

        # The rebuilt collar, its lining and the neck sleeve sit on / inside the neck by design: not shirt fit.
        collar = (z > 1.47) & (np.hypot(xyz[:, 0], y) < COLLAR_CUT_RADIUS_M+.005)
        bands = {}
        for low in np.arange(.95, 1.65, .05):
            band = (z >= low) & (z < low+.05) & (x < .20) & ~collar
            bands[f'{low:.2f}'] = {'back': stats(band & (y > .03)), 'front': stats(band & (y < -.03))}
        torso = (z >= 1.) & (z < 1.6) & (x < .20) & ~collar
        nape = (x < .06) & (y > .06) & (z > 1.45) & ~collar
        shoulders = (x > .08) & (x < .20) & (z > 1.45) & (np.abs(y) < .06) & ~collar
        # Above 1.47 the collar lining and the neck sleeve are inside / on the neck by design; under 1.05 the shirt
        # hem hides the trousers' waistband; toward the shoulders nothing is eased out.
        shirt = (z >= 1.05) & (z < 1.47) & (x < EASE_X[0])
        summary = {'back': stats(torso & (y > .03)), 'front': stats(torso & (y < -.03)),
                   'nape': stats(nape), 'shoulder_tops': stats(shoulders),
                   'shirt_inside_body': int((shirt & (signed < 0)).sum()),
                   'shirt_deepest_m': round(float(signed[shirt].min()), 4) if shirt.any() else None,
                   'shoulder_sharp_edges': _sharp_edges(cloth)}
        return {'vertices': len(points), 'summary': summary, 'bands': bands}
    finally:
        bpy.context.window.scene = previous
        for obj in list(scene.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.scenes.remove(scene)


def export_textures(size=2048):
    """Write the 2K base colour and normal maps the Unity material uses (the 4K originals stay in SOURCES)."""
    written = []
    for source_name, target_name, colorspace in [('base_color.png', 'T_CompanyWorker_BaseColor.png', 'sRGB'),
                                                 ('normal.png', 'T_CompanyWorker_Normal.png', 'Non-Color')]:
        image = bpy.data.images.load(str(SOURCES/source_name), check_existing=False)
        try:
            image.colorspace_settings.name = colorspace
            image.scale(size, size)
            image.filepath_raw = str(FOLDER/target_name)
            image.file_format = 'PNG'
            image.save()
            written.append(str(FOLDER/target_name))
        finally:
            bpy.data.images.remove(image)
    return written
