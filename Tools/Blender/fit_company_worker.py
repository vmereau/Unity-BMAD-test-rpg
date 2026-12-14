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


def run():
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
            config = json.loads((ROOT/'Tools/Blender/configs/leather_neck.json').read_text(encoding='utf-8-sig'))
            config.update(outfit_name=NAME, collar_cut_m=COLLAR_CUT_M, collar_cut_radius_m=COLLAR_CUT_RADIUS_M, collar_uv_origin=COLLAR_UV_ORIGIN,
                          collar_uv_span=COLLAR_UV_SPAN, concentric_collar_openings=True)
            report = runpy.run_path(str(ROOT/'Tools/Blender/prepare_armor_neck.py'))['outfit'](
                config, fitted, CANONICAL, PROFILE, finished)
            staged_final = Path(staging)/'final.fbx'
            report['with_conforming_sleeve_vertices'] = conforming_neck(finished, PROFILE, staged_final)
            FOLDER.mkdir(parents=True, exist_ok=True)
            os.replace(staged_final, OUTPUT)
        return {'output': str(OUTPUT), 'source_vertices': source_vertices,
                'decimated_vertices': decimated_vertices, 'skin_vertices': sum(skin),
                'cloth_hand_capped': capped, 'chest_skin_faces_covered': covered, 'arms': arms, 'collar': report}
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
