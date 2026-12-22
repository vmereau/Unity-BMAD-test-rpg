"""Speech-ready NPC head (spec-npc-talking-head-prototype): the CC0 MakeHuman head (mouth interior, teeth, tongue,
eyeballs) joined to our canonical neck, fitted to an NPC's Meshy source or to the head they wear today, with blend shapes.

    blender -b --factory-startup -P Tools/Blender/make_talking_head.py -- <config.json> [--export] [--shared-normal]

Renders go to Temp/TalkingHead/<Name>/ (`_neutral.png` and `_poses.png` are the sheets to look at). A config can start from
another one with `"extends": "tamtalking.json"` and hold only what differs.

Input: the NPC's existing head config (`base_config`, read through make_head_variant.py, which is imported and never changed),
`sources/makehuman/` and the landmarks of the MakeHuman head. A *meshy* config gives its source, texture, landmarks and ear moves. One
without a `meshy` block (painted variant, portrait) makes the shipped head itself the source (spec-npc-talking-heads-batch-2).
Output: models/heads/<Name>/ like any head variant. Every talking head uses the same normal map,
models/heads/T_TalkingHead_Normal.png (`--shared-normal` writes it): flat, except for the neck texels the heads keep.

Coordinates are game metres in the rest pose: +X = character's left, -Y = facing direction, +Z = up.

Steps:
  1. "Tam today" = the base head shrinkwrapped by make_head_variant (its exact shipped shape). Its stump, neck ring and the
     one row of faces above the ring are KEPT as they are (positions, normals, UVs, weights): the join contract.
  2. The MakeHuman head is moved onto the Meshy surface: RBF warp on matching landmarks (MediaPipe front landmarks, scalp
     and neck directions, ear extremes), then a smoothed shrinkwrap of its outer skin. Mouth, sockets, teeth and tongue
     only follow the warp; eyeballs move rigidly.
  3. Its neck is cut just above the kept band and zipped to it.
  4. Shapes: each offset goes through the same warp, faded to 0 toward the neck.
  5. UVs: the kept faces keep the body-atlas texels, every other face gets its own islands in the free space.
  6. Colours: nearest point on the Meshy source (same colour treatment as the Meshy heads), the shipped head's texture
     near the neck (everywhere when it is the source); eyes, teeth, tongue and mouth are painted.
"""
import importlib.util
import json
import math
import os
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

PROJECT = Path(os.environ.get("RPG_PROJECT", r"D:/github/perso/Unity-BMAD-test-rpg"))  # RPG_PROJECT = another worktree
_spec = importlib.util.spec_from_file_location("make_head_variant", PROJECT / "Tools/Blender/make_head_variant.py")
hv = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(hv)

MH_DIR = PROJECT / "Tools/Blender/sources/makehuman"
MH_LANDMARKS = hv.REFS / "_makehuman_landmarks.json"  # measured on a render made with mh_to_game() and hv.ORTHO["front"]
MH_SCALE, MH_EYE, MH_DEPTH = 0.1147, 7.284, 0.0485  # MakeHuman decimetres -> game metres, eyes on our iris height
PARTS = {"helper-l-eye": "eyeL", "helper-r-eye": "eyeR", "helper-upper-teeth": "teethU", "helper-lower-teeth": "teethL",
         "helper-tongue": "tongue"}
SEAM = hv.FREEZE["seam_m"]
SIZE = 2048
NECK_TOP = SEAM + 0.045  # no head keeps faces of the canonical neck above this height
NECK_PAD = 8  # pixels of padding around the neck area of the shared normal map
SHARED_NORMAL = hv.HEADS_DIR / "T_TalkingHead_Normal.png"
LANDMARK_DEPTH_M = 0.04  # a landmark that moves further than this front to back has missed the face


def _smooth(x, a, b):
    return hv._smooth(x, a, b)


# ---------------------------------------------------------------------------------------------- MakeHuman head

def mh_to_game(v):
    v = np.asarray(v, dtype=np.float64)
    return np.stack([v[:, 0] * MH_SCALE, -v[:, 2] * MH_SCALE + MH_DEPTH, (v[:, 1] - MH_EYE) * MH_SCALE + 1.7197], 1)


def load_makehuman():
    """Head part of base.obj -> dict(pos, faces, part per face, vt per face corner, ids = MakeHuman vertex ids)."""
    verts, vts, faces, fvt, part, group = [], [], [], [], [], None
    for line in open(MH_DIR / "base.obj", encoding="utf-8"):
        p = line.split()
        if not p:
            continue
        if p[0] == 'v':
            verts.append([float(x) for x in p[1:4]])
        elif p[0] == 'vt':
            vts.append([float(x) for x in p[1:3]])
        elif p[0] == 'g':
            group = p[1]
        elif p[0] == 'f' and (group == 'body' or group in PARTS):
            corners = [c.split('/') for c in p[1:]]
            faces.append([int(c[0]) - 1 for c in corners])
            fvt.append([int(c[1]) - 1 for c in corners])
            part.append(PARTS.get(group, 'body'))
    verts = np.array(verts)
    keep = [i for i, f in enumerate(faces) if part[i] != 'body' or min(verts[v][1] for v in f) > 5.75]
    # Body faces: islands of the original UVs tell the outer skin from the mouth bag and the eye sockets.
    parent = {}

    def find(a):
        while parent.setdefault(a, a) != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for i, f in enumerate(faces):
        if part[i] == 'body':
            for t in fvt[i][1:]:
                parent[find(fvt[i][0])] = find(t)
    skin_root = None
    tip = max((i for i in keep if part[i] == 'body'), key=lambda i: max(verts[v][2] for v in faces[i]))  # nose tip
    skin_root = find(fvt[tip][0])
    neck_roots = set()
    for i in keep:
        if part[i] == 'body' and min(verts[v][1] for v in faces[i]) < 6.1:
            neck_roots.add(find(fvt[i][0]))
    for i in keep:
        if part[i] != 'body':
            continue
        root = find(fvt[i][0])
        if root == skin_root or root in neck_roots:
            part[i] = 'skin'
        else:
            c = verts[faces[i]].mean(0)
            part[i] = 'mouth' if abs(c[0]) < 0.45 and c[1] < 7.0 else ('socketL' if c[0] > 0 else 'socketR')
    ids = sorted({v for i in keep for v in faces[i]})
    index = {v: k for k, v in enumerate(ids)}
    return {"pos": mh_to_game(verts[ids]), "faces": [[index[v] for v in faces[i]] for i in keep],
            "part": [part[i] for i in keep], "vt": [fvt[i] for i in keep], "ids": ids, "index": index}


def load_target(name, index, count):
    """A .target file as offsets in game metres for the head's vertices."""
    d = np.zeros((count, 3))
    for line in open(MH_DIR / "targets" / f"{name}.target", encoding="utf-8"):
        p = line.split()
        if len(p) == 4 and p[0] != '#' and int(p[0]) in index:
            x, y, z = (float(v) for v in p[1:])
            d[index[int(p[0])]] = [x * MH_SCALE, -z * MH_SCALE, y * MH_SCALE]
    return d


# ---------------------------------------------------------------------------------------------- small geometry helpers

def vertex_normals(pos, faces):
    n = np.zeros_like(pos)
    for f in faces:
        p = pos[f]
        k = np.zeros(3)
        for i in range(1, len(f) - 1):
            k += np.cross(p[i] - p[0], p[i + 1] - p[0])
        n[f] += k
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def bvh_of(pos, faces):
    return BVHTree.FromPolygons([Vector(p) for p in pos], [list(map(int, f)) for f in faces])


def edges_of(faces):
    e = {}
    for i, f in enumerate(faces):
        for a, b in zip(f, list(f[1:]) + [f[0]]):
            e.setdefault((min(a, b), max(a, b)), []).append(i)
    return e


def boundary_loops(faces):
    """Closed boundary loops as vertex lists."""
    nxt = {}
    for (a, b), fs in edges_of(faces).items():
        if len(fs) == 1:
            nxt.setdefault(a, []).append(b)
            nxt.setdefault(b, []).append(a)
    bad = [v for v, n in nxt.items() if len(n) != 2]
    if bad:
        raise RuntimeError(f"branched boundary at {len(bad)} vertices")
    loops, seen = [], set()
    for start in nxt:
        if start in seen:
            continue
        loop, prev, cur = [start], None, start
        while True:
            a, b = nxt[cur]
            step = a if a != prev else b
            if step == start:
                break
            loop.append(step)
            prev, cur = cur, step
        seen.update(loop)
        loops.append(loop)
    return loops


def ring_distance(pos, sources, cap):
    tree = KDTree(len(sources))
    for k, i in enumerate(sources):
        tree.insert(Vector(pos[i]), k)
    tree.balance()
    return np.array([min(tree.find(Vector(p))[2], cap) for p in pos])


class Rbf:
    """Smoothed polyharmonic (kernel r) + affine warp, 3D -> 3D displacement."""

    def __init__(self, src, dst, smooth):
        n = len(src)
        self.src = src
        k = np.linalg.norm(src[:, None] - src[None], axis=-1)
        a = np.zeros((n + 4, n + 4))
        a[:n, :n] = k - np.diag(np.broadcast_to(smooth, n))  # kernel r is conditionally negative: the ridge subtracts
        a[:n, n] = a[n, :n] = 1
        a[:n, n + 1:] = src
        a[n + 1:, :n] = src.T
        b = np.zeros((n + 4, 3))
        b[:n] = dst - src
        self.w = np.linalg.solve(a, b)

    def __call__(self, p):
        out = np.empty_like(p)
        for s in range(0, len(p), 4000):
            q = p[s:s + 4000]
            k = np.linalg.norm(q[:, None] - self.src[None], axis=-1)
            out[s:s + 4000] = q + k @ self.w[:-4] + self.w[-4] + q @ self.w[-3:]
        return out


# ---------------------------------------------------------------------------------------------- Tam today

def world_normals(obj):
    """Corner normals in game axes (the FBX import leaves a rotation on the object)."""
    rot = obj.matrix_world.to_3x3().normalized()
    return [(rot @ Vector(c.vector)).normalized() for c in obj.data.corner_normals]


class Today:
    """The NPC's shipped head, rebuilt by make_head_variant's own functions (same numbers), and the source of the new one:
    his Meshy head if the base config has one, else the shipped head itself (`self.meshy` is None: painted variants, portraits)."""

    def __init__(self, base_config):
        self.config = json.loads((PROJECT / base_config).read_text(encoding="utf-8-sig"))
        self.meshy, portrait = hv._meshy_inputs(self.config), hv._portrait_inputs(self.config)
        if self.meshy and portrait:
            raise ValueError(f"{base_config}: a head has one face source, 'portrait' or 'meshy', not both")
        self.scene, self.rig, self.head, self.body, self.unit = hv._load()
        self.base_pos = hv._positions(self.head, self.unit)
        self.normals = world_normals(self.head)
        self.freeze = hv._freeze_weights(self.base_pos, hv.SEAM_TOL_M if self.meshy or portrait else 0.0)  # as make_head_variant.run
        start = self.base_pos
        if self.meshy:
            warp, _, (self.bvh, self.src_pos, self.src_tris, self.src_uv) = hv._meshy_fit(
                self.meshy, self.head, self.base_pos, self.freeze, self.unit)
            start = warp(self.base_pos, self.freeze)
        elif portrait:
            start = hv._portrait_fit(portrait, self.head, self.base_pos, self.freeze)[0](self.base_pos, self.freeze)
        self.pos = hv._deform(start, self.freeze, self.config.get("deforms", []))
        ring = self.base_pos[:, 2] <= SEAM + hv.SEAM_TOL_M
        if not self.meshy:
            self._check_shipped()
            if np.abs(self.pos[ring] - self.base_pos[ring]).max() < 1e-5:  # two painted heads shipped with it 4-6 um off
                self.pos[ring] = self.base_pos[ring]
        if np.abs(self.pos[ring] - self.base_pos[ring]).max() > 1e-6:
            raise RuntimeError("the neck ring moved")
        me = self.head.data
        self.faces = [list(p.vertices) for p in me.polygons]
        self.loops = [list(p.loop_indices) for p in me.polygons]
        self.uv = np.array([l.uv[:] for l in me.uv_layers.active.data])
        self.groups = [g.name for g in self.head.vertex_groups]
        self.weights = np.zeros((len(self.pos), len(self.groups)))
        for v in me.vertices:
            for g in v.groups:
                self.weights[v.index, g.group] = g.weight
        # Neck target: today's head above the ring, the body below (the kept stump is inset under the body).
        z = self.pos[:, 2]
        above = [f for f in self.faces if max(z[v] for v in f) > SEAM + 1e-3]
        body_pos = hv._positions(self.body, self.unit)
        body_faces = [[v + len(self.pos) for v in p.vertices] for p in self.body.data.polygons
                      if min(body_pos[v][2] for v in p.vertices) > 1.45]
        self.neck_pos = np.concatenate([self.pos, body_pos])
        self.neck_faces = above + body_faces
        self.neck_bvh = bvh_of(self.neck_pos, self.neck_faces)
        self.bvh_today = bvh_of(self.pos, above)
        if self.meshy:
            self.landmarks = self._meshy_landmarks()
        else:
            self.bvh, self.src_pos = self.bvh_today, self.pos
            self.landmarks = self._carried_landmarks(above)

    def _meshy_landmarks(self):
        """Meshy landmark pixels -> game metres (x, z), with the alignment _meshy_fit used."""
        ref, base = np.array(self.meshy["ref"]["front"]["points"]), np.array(self.meshy["base"]["front"]["points"])
        sx, sz = hv._frame_px(self.meshy["frame"]["front"], ref[:, 0], ref[:, 1])
        bx, bz = hv._ortho_to_game("front", base[:, 0], base[:, 1])
        s, rot, t = hv._similarity(np.stack([sx, sz], 1)[hv.MP_ALIGN], np.stack([bx, bz], 1)[hv.MP_ALIGN])
        return (s * (rot @ np.stack([sx, sz], 1).T)).T + t

    def _carried_landmarks(self, faces):
        """The base head's landmarks (x, z), each carried by the triangle it lies on: a shipped head is the base head reshaped."""
        px = np.array(json.loads(hv.BASE_LANDMARKS.read_text(encoding="utf-8-sig"))["front"]["points"])
        tris = [[f[c] for c in t] for f in faces for t in _triangles(self.base_pos, f)]
        tree = bvh_of(self.base_pos, tris)
        out = np.stack(hv._ortho_to_game("front", px[:, 0], px[:, 1]), 1)
        for k, (x, z) in enumerate(out):
            loc, _, i, _ = tree.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
            if loc is None:  # beside the base head: no surface to follow, it stays where it is (none today)
                continue
            corners = np.vstack([self.base_pos[tris[i]].T, np.ones(3)])
            w = np.linalg.lstsq(corners, np.append(np.array(loc), 1), rcond=None)[0]
            out[k] = (w @ self.pos[tris[i]])[[0, 2]]
        return out

    def _check_shipped(self):
        """The rebuilt shape must be the one in the game: a config edited after its export would give another man."""
        name = self.config["name"]
        path, before = hv.HEADS_DIR / name / f"Head_{name}.fbx", hv._id_snapshot()
        try:
            bpy.ops.import_scene.fbx(filepath=str(path))
            mesh = next(o for o in set(bpy.data.objects) - before["objects"] if o.type == 'MESH')
            rig = next(o for o in set(bpy.data.objects) - before["objects"] if o.type == 'ARMATURE')
            shipped = hv._positions(mesh, rig.matrix_world.to_scale().x)
        finally:
            hv._remove_new_ids(before)
        gap = np.abs(shipped - self.pos).max() if shipped.shape == self.pos.shape else float("inf")
        if gap > 2e-5:
            raise RuntimeError(f"{path.name} is not what its config gives today ({gap * 1000:.3f} mm apart): export it again first")


def reserved_uv(today):
    """UV triangles of every face a head may keep (the same for all heads): the neck area of the shared normal map."""
    z = today.base_pos[:, 2]
    return np.array([today.uv[[l[c] for c in t]] for f, l in zip(today.faces, today.loops) if all(z[v] < NECK_TOP for v in f)
                     for t in _triangles(today.pos, f)])


def shared_normal(today):
    """The normal map of all talking heads (row 0 = v 0): the base hero's in the neck area and its padding, else flat."""
    base = _image(hv.BASE_NRM)
    if base.shape[0] != SIZE:
        raise RuntimeError(f"expected a {SIZE} px normal map, got {base.shape}")
    out = np.tile(np.array([0.5, 0.5, 1.0]), (SIZE, SIZE, 1))
    neck = _dilate_bool(_raster(reserved_uv(today), SIZE)[0] >= 0, NECK_PAD)
    out[neck] = base[neck][:, :3]
    return out


def kept_faces(today):
    """Stump + the one row of faces touching the ring from above: their ring UVs are the body's."""
    z = today.base_pos[:, 2]
    on = np.abs(z - SEAM) < 1e-4
    low = [i for i, f in enumerate(today.faces) if all(z[v] <= SEAM + 1e-4 for v in f)]
    low_set = set(low)
    band = [i for i, f in enumerate(today.faces) if i not in low_set and any(on[v] for v in f)]
    return low, band


# ---------------------------------------------------------------------------------------------- fit

def _front_hit(bvh, x, z):
    hit = bvh.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
    return (np.array(hit[0]), np.array(hit[1])) if hit[0] is not None else (None, None)


def _ear_points(pos, side, depth=0.010):
    """Indices of the top, bottom, back, front and outermost points of the ear's outer rim (the last `depth` metres in x)."""
    x = pos[:, 0] * side
    band = (pos[:, 2] > 1.66) & (pos[:, 2] < 1.77) & (pos[:, 1] > -0.04) & (pos[:, 1] < 0.07)
    rim = np.where(band & (x > x[band].max() - depth))[0]
    p = pos[rim]
    pick = [p[:, 2].argmax(), p[:, 2].argmin(), p[:, 1].argmax(), p[:, 1].argmin(), x[rim].argmax()]
    return rim[pick]


# The same eight points around the ear's outline, as (y, z) seen from the side: base head, MakeHuman head. From the front of
# the rim over the top and the back to the lobe and its front.
EAR_OUTLINE = (((-0.014, 1.738), (-0.017, 1.7235)), ((0.0, 1.7405), (-0.006, 1.7265)), ((0.011, 1.7345), (0.0035, 1.7205)),
               ((0.0162, 1.720), (0.0085, 1.707)), ((0.0128, 1.699), (0.004, 1.691)), ((0.003, 1.6858), (-0.004, 1.6775)),
               ((-0.008, 1.6795), (-0.0145, 1.6695)), ((-0.0165, 1.6835), (-0.0205, 1.677)))

# The config's ear zone ends on the lobe: the shrinkwrap and the jaw pull its tip into a fold. Out of their reach, then rounded
# (the MakeHuman lobe ends in one sharp corner).
EAR_LOBE = {"center": [0.085, -0.008, 1.682], "radius": [0.015, 0.022, 0.024], "inner": 0.7, "mirror_x": True}
EAR_LOBE_ROUND = {"center": [0.084, -0.009, 1.676], "radius": [0.016, 0.020, 0.016], "inner": 0.5, "mirror_x": True}
EAR_LOBE_ROUNDS = 4

# Sides and back of the neck, behind the jaw: kept this far inside the shipped surface (the Company collar clears that one by
# very little), and let go over z_out, above any collar.
NECK_TUCK = {"z_out": [1.64, 1.69], "let_go_m": 0.004, "y_front": -0.045, "inside_m": 0.0002, "samples": 4, "rounds": 12}


def _outline_points(pos, side, which):
    """Indices of the EAR_OUTLINE points on a head: the outermost vertex within 3 mm of each, seen from the side."""
    x = pos[:, 0] * side
    out = []
    for pair in EAR_OUTLINE:
        near = np.where((np.linalg.norm(pos[:, 1:] - np.array(pair[which]), axis=1) < 0.003) & (x > 0.06))[0]
        if not len(near):
            raise RuntimeError(f"no ear vertex near {pair[which]}: the base or the MakeHuman head changed")
        out.append(near[x[near].argmax()])
    return np.array(out)


def fit(today, mh, cfg):
    """Fitted positions, the RBF (for the shapes) and the per-vertex shrinkwrap offset."""
    pos0 = mh["pos"]
    skin_f = [f for f, p in zip(mh["faces"], mh["part"]) if p == 'skin']
    skin_v = np.array(sorted({v for f in skin_f for v in f}))
    mbvh = bvh_of(pos0, skin_f)
    src, dst, lam = [], [], []
    # "today": ears and the back of the skull follow today's head, not the Meshy source (hair over the ears, a dent in the
    # Warden's crown: today's head already bridges both).
    from_today = {"source": False, "today": True}[cfg.get("skull_from", "source")] or not today.meshy

    def anchor(a, b, smooth):
        src.append(a); dst.append(b); lam.append(smooth)

    # 1. Front landmarks (MediaPipe on both heads).
    mhl = np.array(json.loads(MH_LANDMARKS.read_text(encoding="utf-8"))["front"]["points"])
    mx, mz = hv._ortho_to_game("front", mhl[:, 0], mhl[:, 1])
    eyes = set(hv.MP_EYE_L + hv.MP_EYE_R)
    used, skipped = 0, []
    for k in range(468):
        a, an = _front_hit(mbvh, mx[k], mz[k])
        b, bn = _front_hit(today.bvh, *today.landmarks[k])
        if a is None or b is None or an[1] > -0.35 or bn[1] > -0.35:
            continue
        if abs(b[1] - a[1]) > LANDMARK_DEPTH_M:  # past the jaw's edge, on the neck: it folds the jaw when the mouth opens
            skipped.append(int(k))
            continue
        anchor(a, b, cfg["smooth_eye"] if k in eyes else cfg["smooth_face"])
        used += 1
    # 2. Scalp: same direction from the middle of the skull. 3. Neck: same direction around the neck axis, same height.
    centre = Vector((0, 0.01, 1.745))
    for az in range(0, 360, 20):
        for el in (-10, 15, 40, 65, 88):
            a_, e_ = math.radians(az), math.radians(el)
            d = Vector((math.sin(a_) * math.cos(e_), -math.cos(a_) * math.cos(e_), math.sin(e_)))
            side = abs(math.sin(a_)) > 0.8 and el < 15
            if (d.y < -0.35 and el < 40) or side:  # the face has landmarks, the ears their own anchors
                continue
            a, b = mbvh.ray_cast(centre, d), (today.bvh_today if from_today else today.bvh).ray_cast(centre, d)
            if a[0] is not None and b[0] is not None:
                anchor(np.array(a[0]), np.array(b[0]), cfg["smooth_scalp"])
    for z in (1.545, 1.57, 1.59, 1.61):
        for az in range(0, 360, 20):
            a_ = math.radians(az)
            d = Vector((math.sin(a_), -math.cos(a_), 0))
            if d.y < -0.5 and z > 1.58:
                continue  # under the chin
            o = Vector((0, 0.02, z))
            a, b = mbvh.ray_cast(o, d), today.neck_bvh.ray_cast(o, d)
            if a[0] is not None and b[0] is not None:
                anchor(np.array(a[0]), np.array(b[0]), cfg["smooth_scalp"])
    # 4. Ears. Hair that bulges over the source's ears hides their top, so "today" takes today's ears (whole, already at the
    # source's height), found on the base head where no hair bulges.
    # A shipped head as source: matched outline points. The extremes miss the MakeHuman lobe, which stays out as a spike.
    for side in (1, -1):
        if not today.meshy:
            ear = today.pos[_outline_points(today.base_pos, side, 0)]
            for a, b in zip(pos0[skin_v][_outline_points(pos0[skin_v], side, 1)], ear):
                anchor(a, b, cfg["smooth_face"])
            continue
        if from_today:
            ear = today.pos[_ear_points(today.base_pos, side)]
        else:
            ear = today.src_pos[_ear_points(today.src_pos, side)]
        for a, b in zip(pos0[skin_v][_ear_points(pos0[skin_v], side)], ear):
            anchor(a, b, cfg["smooth_face"])
    src, dst, lam = np.array(src), np.array(dst), np.array(lam)
    rbf = Rbf(src, dst, lam)
    warped = rbf(pos0)

    # ---- shrinkwrap of the outer skin: along the normal, refused where the surfaces don't face the same way.
    normals = vertex_normals(warped, skin_f)
    rims = [v for loop in _part_rims(mh) for v in loop]
    near_rim = _smooth(ring_distance(warped, rims, 1.0), cfg["rim_m"][0], cfg["rim_m"][1])
    ear = hv._ellipsoids_weight(warped, cfg["ears"] if today.meshy else cfg["ears"] + [EAR_LOBE])
    fade = _smooth(ring_distance(warped, np.where(np.abs(warped[:, 2] - SEAM) < 0.004)[0], 1.0), 0.02, 0.05)
    disp, known = np.zeros_like(pos0), np.zeros(len(pos0), dtype=bool)
    ray = cfg["ray_m"]
    for i in skin_v:
        p, n = Vector(warped[i]), Vector(normals[i])
        # Near the neck the target is today's head (it already blends into the body), above it the Meshy source.
        tree = today.bvh if warped[i, 2] > 1.625 or (fade[i] > 0.99 and warped[i, 1] < -0.05) else today.neck_bvh
        if from_today and warped[i, 2] > 1.625 and warped[i, 1] > -0.03:
            tree = today.bvh_today
        best = None
        for d in (n, -n):
            hit = tree.ray_cast(p, d, ray)
            if hit[0] is not None and Vector(hit[1]).dot(n) > 0.3 and (best is None or hit[3] < best[1]):
                best = (hit[0], hit[3])
        if best is not None:
            disp[i] = np.array(best[0]) - warped[i]
            known[i] = True
    weight = near_rim * (1 - ear)
    free = np.zeros(len(pos0), dtype=bool)
    free[skin_v] = True
    edges = np.array(list(edges_of(skin_f)), dtype=np.int64)
    deg = np.maximum(np.bincount(edges.ravel(), minlength=len(pos0)), 1)[:, None]

    def average(field):
        acc = np.zeros_like(field)
        np.add.at(acc, edges[:, 0], field[edges[:, 1]])
        np.add.at(acc, edges[:, 1], field[edges[:, 0]])
        return acc / deg
    for _ in range(60):  # vertices without a hit take their neighbours' offset
        avg = average(disp)
        disp = np.where((free & ~known)[:, None], avg, disp)
    disp *= weight[:, None]
    for _ in range(cfg["smooth_iters"]):
        disp = np.where(free[:, None], 0.5 * disp + 0.5 * average(disp), 0)
        disp *= np.minimum(1, weight * 4)[:, None]
    length = np.linalg.norm(disp, axis=1)
    over = length > cfg["max_m"]
    disp[over] *= (cfg["max_m"] / length[over])[:, None]
    fitted = warped + disp
    # Jaw: the MakeHuman head has a raised edge from the chin to the ear lobe, which reads as a mask. Relax it and lay it
    # on today's head, whose jaw already rolls softly into the neck.
    j = cfg["jaw"]
    x, y, z = np.abs(warped[:, 0]), warped[:, 1], warped[:, 2]
    jaw = (_smooth(z, *j["z_in"]) * (1 - _smooth(z, *j["z_out"])) * _smooth(x, *j["x_in"]) * _smooth(y, *j["y_in"])
           * (1 - _smooth(y, *j["y_out"])) * (1 - ear) * free)
    for step in range(j["rounds"]):
        for _ in range(j["relax"]):
            fitted = np.where(jaw[:, None] > 0, fitted + 0.5 * jaw[:, None] * (average(fitted) - fitted), fitted)
        nrm = vertex_normals(fitted, skin_f)
        for i in np.where(jaw > 0.01)[0]:
            hit = today.bvh_today.find_nearest(Vector(fitted[i]), 0.015)
            if hit[0] is not None and Vector(hit[1]).dot(Vector(nrm[i])) > 0.2:
                fitted[i] += jaw[i] * (np.array(hit[0]) - fitted[i])
    for _ in range(2):
        fitted = np.where(jaw[:, None] > 0, fitted + 0.5 * jaw[:, None] * (average(fitted) - fitted), fitted)

    if not today.meshy:
        lobe = (hv._ellipsoids_weight(warped, [EAR_LOBE_ROUND]) * free)[:, None]
        for _ in range(EAR_LOBE_ROUNDS):
            fitted = np.where(lobe > 0, fitted + 0.5 * lobe * (average(fitted) - fitted), fitted)

    # ---- eyeballs: rigid, centred by the mean move of the lid rims, scaled like the area around them.
    eyes_info = {}
    for part, sign in (("eyeL", 1), ("eyeR", -1)):
        ids = np.array(sorted({v for f, p in zip(mh["faces"], mh["part"]) if p == part for v in f}))
        c0 = pos0[ids].mean(0)
        lid = np.array([v for loop in _part_rims(mh, "socketL" if sign > 0 else "socketR") for v in loop])
        a, b = pos0[lid] - pos0[lid].mean(0), fitted[lid] - fitted[lid].mean(0)
        scale = float(np.sqrt((b[:, [0, 2]] ** 2).sum() / (a[:, [0, 2]] ** 2).sum())) * cfg["eye_scale"]
        c = fitted[lid].mean(0) + (c0 - pos0[lid].mean(0)) * scale + np.array([0, cfg["eye_back_m"], 0])
        fitted[ids] = c + (pos0[ids] - c0) * scale
        eyes_info[part] = {"centre": c, "scale": scale, "radius": float((pos0[ids][:, 2].max() - pos0[ids][:, 2].min()) / 2 * scale),
                           "ids": ids}
    report = {"landmarks": used, "landmarks_skipped": skipped, "anchors": len(src), "anchor_error_mm": float(np.linalg.norm(rbf(src) - dst, axis=1).mean() * 1000),
              "shrink_mean_mm": float(length[skin_v].mean() * 1000), "shrink_max_mm": float(length[skin_v].max() * 1000),
              "clamped": int(over.sum()), "missed": int((free & ~known).sum()),
              "eyes": {k: (v["centre"].round(4).tolist(), round(v["scale"], 3), round(v["radius"], 4)) for k, v in eyes_info.items()}}
    return fitted, rbf, warped, eyes_info, report


def _part_rims(mh, *parts):
    """Vertices shared by the outer skin and the mouth bag / eye sockets (lips and lid margins), one list per part."""
    skin = {v for f, p in zip(mh["faces"], mh["part"]) if p == 'skin' for v in f}
    out = []
    for part in parts or ("mouth", "socketL", "socketR"):
        out.append(sorted(skin & {v for f, p in zip(mh["faces"], mh["part"]) if p == part for v in f}))
    return out


# ---------------------------------------------------------------------------------------------- join

PART_IDS = ["kept", "skin", "strip", "mouth", "socketL", "socketR", "eyeL", "eyeR", "teethU", "teethL", "tongue"]


def _triangles(pos, face):
    """Fan / shorter-diagonal triangulation of one face, as corner indices."""
    if len(face) == 3:
        return [(0, 1, 2)]
    if len(face) == 4:
        a, b, c, d = (pos[v] for v in face)
        return [(0, 1, 2), (0, 2, 3)] if np.linalg.norm(a - c) <= np.linalg.norm(b - d) else [(0, 1, 3), (1, 2, 3)]
    return [(0, i, i + 1) for i in range(1, len(face) - 1)]


def _cut_neck(today, mh, fitted, band, low, gap):
    """Indices of the MakeHuman faces that stay: nothing over the kept band, one clean boundary loop."""
    surf_ids = [i for i, f in enumerate(today.faces) if min(today.pos[v][2] for v in f) > SEAM - 0.002 and i not in set(low)]
    tree = bvh_of(today.pos, [today.faces[i] for i in surf_ids])
    band_set = set(band)
    top = [v for f in band for v in today.faces[f] if abs(today.base_pos[v][2] - SEAM) > 1e-4]
    d_top = ring_distance(fitted, sorted(set(top)), 1.0)
    drop = np.zeros(len(fitted), dtype=bool)
    for i, p in enumerate(fitted):
        if p[2] > SEAM + 0.05:
            continue
        hit = tree.find_nearest(Vector(p))
        drop[i] = p[2] < SEAM + 0.001 or surf_ids[hit[2]] in band_set or d_top[i] < gap
    # Only what is connected to the bottom of the neck goes (the mouth bag and the chin are close to the band too).
    linked = {}
    for f, part in zip(mh["faces"], mh["part"]):
        if part == "skin":
            for v in f:
                linked.setdefault(v, set()).update(f)
    todo = [v for v in linked if fitted[v][2] < SEAM]
    reach = set(todo)
    while todo:
        for v in linked[todo.pop()]:
            if v not in reach and drop[v]:
                reach.add(v)
                todo.append(v)
    drop = np.array([i in reach for i in range(len(fitted))])
    shell = {"skin", "mouth", "socketL", "socketR"}
    stay = {i for i, f in enumerate(mh["faces"]) if mh["part"][i] in shell and not any(drop[v] for v in f)}
    while True:
        use = edges_of([mh["faces"][i] for i in sorted(stay)])
        order = sorted(stay)
        open_edges, degree = {}, {}
        for (a, b), fs in use.items():
            if len(fs) == 1:
                open_edges[order[fs[0]]] = open_edges.get(order[fs[0]], 0) + 1
                degree[a] = degree.get(a, 0) + 1
                degree[b] = degree.get(b, 0) + 1
        bad = {v for v, n in degree.items() if n != 2}
        out = {i for i in stay if open_edges.get(i, 0) >= len(mh["faces"][i]) - 1 or any(v in bad for v in mh["faces"][i])}
        if not out:
            break
        stay -= out
    return sorted(stay)


def _zip(pos, a, b):
    """Triangle strip between two closed loops (vertex ids): the cheapest one (shortest cross edges)."""
    def ccw(loop):
        p = pos[loop]
        area = np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])
        return loop if area > 0 else loop[::-1]
    a, b = ccw(a), ccw(b)
    d = np.linalg.norm(pos[a][:, None] - pos[b][None], axis=-1)
    i, j = np.unravel_index(d.argmin(), d.shape)
    a, b = a[i:] + a[:i + 1], b[j:] + b[:j + 1]
    d = np.linalg.norm(pos[a][:, None] - pos[b][None], axis=-1)
    n, m = d.shape
    cost, came = np.full((n, m), np.inf), np.zeros((n, m), dtype=int)
    cost[0, 0] = 0
    for i in range(n):
        for j in range(m):
            if i and cost[i - 1, j] + d[i, j] < cost[i, j]:
                cost[i, j], came[i, j] = cost[i - 1, j] + d[i, j], 1
            if j and cost[i, j - 1] + d[i, j] < cost[i, j]:
                cost[i, j], came[i, j] = cost[i, j - 1] + d[i, j], 2
    tris, i, j = [], n - 1, m - 1
    while i or j:  # a = lower loop, b = upper loop, both counter-clockwise from above: outward faces
        if came[i, j] == 1:
            tris.append((a[i - 1], a[i], b[j])); i -= 1
        else:
            tris.append((a[i], b[j], b[j - 1])); j -= 1
    return tris[::-1], float(d[[0], [0]][0])


def _widen_band(today, mh, fitted, stay, low, band, gap):
    """Keep today's faces in the space the MakeHuman cut left free (its neck faces are large), so the strip is narrow."""
    tree = bvh_of(fitted, [mh["faces"][i] for i in stay if mh["part"][i] == "skin"])
    z = today.base_pos[:, 2]
    on = np.abs(z - SEAM) < 1e-4
    fixed = {v for i in band for v in today.faces[i]}
    loop = boundary_loops([mh["faces"][i] for i in stay])[0]
    cut = np.array([fitted[a] + (fitted[b] - fitted[a]) * k / 20 for a, b in zip(loop, loop[1:] + loop[:1]) for k in range(20)])

    def outside(v):  # nearest to the cut line itself, not to the inside of the part that stays
        hit = tree.find_nearest(Vector(today.pos[v]))
        return hit[3] > gap and np.linalg.norm(cut - np.array(hit[0]), axis=1).min() < 0.0007
    free = {v for v in range(len(z)) if v in fixed or (SEAM < today.pos[v][2] < NECK_TOP and z[v] < NECK_TOP and outside(v))}
    low_set, base = set(low), set(band)
    keep = set(band)
    while True:  # only what touches the band already kept
        have = {v for i in keep for v in today.faces[i]}
        more = {i for i, f in enumerate(today.faces) if i not in keep and i not in low_set and all(v in free for v in f)
                and sum(v in have for v in f) >= 2}
        if not more:
            break
        keep |= more
    while True:
        order = sorted(keep)
        count, degree = {}, {}
        for (a, b), fs in edges_of([today.faces[i] for i in order]).items():
            if len(fs) == 1 and not (on[a] and on[b]):
                count[order[fs[0]]] = count.get(order[fs[0]], 0) + 1
                degree[a] = degree.get(a, 0) + 1
                degree[b] = degree.get(b, 0) + 1
        bad = {v for v, n in degree.items() if n != 2}
        out = {i for i in keep - base if count.get(i, 0) >= 2 or any(v in bad for v in today.faces[i])}
        if not out:
            return order
        keep -= out


class Head:
    """The joined mesh: positions, triangles, part per triangle, UV per corner, weights, origin of each vertex."""


def join(today, mh, fitted, cfg):
    low, band = kept_faces(today)
    stay = _cut_neck(today, mh, fitted, band, low, cfg["neck_gap_m"])
    band = _widen_band(today, mh, fitted, stay, low, band, cfg["neck_gap_m"])
    kept_v = sorted({v for f in low + band for v in today.faces[f]})
    k_index = {v: i for i, v in enumerate(kept_v)}
    inner = [i for i, p in enumerate(mh["part"]) if p.startswith(("eye", "teeth", "tongue"))]
    mh_v = sorted({v for f in stay + inner for v in mh["faces"][f]})
    m_index = {v: len(kept_v) + i for i, v in enumerate(mh_v)}
    h = Head()
    h.kept_v, h.mh_v = np.array(kept_v), np.array(mh_v)
    h.pos = np.concatenate([today.pos[kept_v], fitted[mh_v]])
    h.tris, h.part, h.vt, h.kept_corner = [], [], [], []
    for f in low + band:
        for t in _triangles(today.pos, today.faces[f]):
            h.tris.append([k_index[today.faces[f][c]] for c in t])
            h.part.append("kept")
            h.vt.append(None)
            h.kept_corner.append([today.loops[f][c] for c in t])
    for f in stay + inner:
        for t in _triangles(fitted, mh["faces"][f]):
            h.tris.append([m_index[mh["faces"][f][c]] for c in t])
            h.part.append(mh["part"][f])
            h.vt.append([mh["vt"][f][c] for c in t])
            h.kept_corner.append(None)
    # Upper rim of the kept band = the band edges used once among low + band and not on the ring.
    z = today.base_pos[:, 2]
    rim = [e for e, fs in edges_of([today.faces[f] for f in band]).items()
           if len(fs) == 1 and not (abs(z[e[0]] - SEAM) < 1e-4 and abs(z[e[1]] - SEAM) < 1e-4)]
    link = {}
    for a, b in rim:
        link.setdefault(a, []).append(b); link.setdefault(b, []).append(a)
    if any(len(v) != 2 for v in link.values()):
        raise RuntimeError("kept neck band: its upper rim is not one clean loop")
    start = next(iter(link)); lower, prev, cur = [start], None, start
    while True:
        nx = link[cur][0] if link[cur][0] != prev else link[cur][1]
        if nx == start:
            break
        lower.append(nx); prev, cur = cur, nx
    if len(lower) != len(link):
        raise RuntimeError("kept neck band: its upper rim has several loops")
    loops = boundary_loops([mh["faces"][f] for f in stay])
    if len(loops) != 1:
        raise RuntimeError(f"cut MakeHuman neck: expected one open loop, got "
                           f"{[(len(l), fitted[l].mean(0).round(3).tolist(), np.ptp(fitted[l], axis=0).round(3).tolist()) for l in loops]}")
    h.loops = ([k_index[v] for v in lower], [m_index[v] for v in loops[0]])
    strip, _ = _zip(h.pos, [k_index[v] for v in lower], [m_index[v] for v in loops[0]])
    for t in strip:
        h.tris.append(list(t)); h.part.append("strip"); h.vt.append(None); h.kept_corner.append(None)
    h.tris = np.array(h.tris)
    h.part = np.array(h.part)
    # Even out the two rims of the strip (never the ring nor the faces touching it: the join contract).
    first = {v for i in kept_faces(today)[1] for v in today.faces[i]}
    z0 = today.base_pos[:, 2]
    fixed = {k_index[v] for v in kept_v if v in first or z0[v] <= SEAM + 1e-4}
    ring = {}
    for t in h.tris:
        for v in t:
            ring.setdefault(int(v), set()).update(int(x) for x in t)
    move = [v for v in set(h.loops[0]) | set(h.loops[1]) if v not in fixed]
    for _ in range(cfg["strip_relax"]):
        new = {v: 0.5 * h.pos[v] + 0.5 * h.pos[[x for x in ring[v] if x != v]].mean(0) for v in move}
        for v, q in new.items():
            h.pos[v] = q
    h.report = {"vertices": len(h.pos), "triangles": len(h.tris), "kept_rim": len(lower), "cut_rim": len(loops[0]),
                "strip_triangles": len(strip),
                "strip_max_edge_mm": float(max(np.linalg.norm(h.pos[a] - h.pos[b]) for t in strip for a, b in
                                               ((t[0], t[1]), (t[1], t[2]), (t[2], t[0]))) * 1000)}
    if not today.meshy:
        h.report["neck_outside_mm"] = _tuck_neck(today, h, fixed, cfg["fit"]["ears"])
    _weights(today, h)
    _normals(today, h)
    return h


def _tuck_neck(today, h, fixed, ears):
    """Hold the sides and back of the neck inside the shipped one: its curve is hollow and the MakeHuman faces are large, so they
    bridge it and come out through a tight collar. Returns the worst bulge before and after (mm)."""
    k = NECK_TUCK
    free = 1 - hv._ellipsoids_weight(h.pos, ears + [EAR_LOBE])
    free[sorted(fixed)] = 0
    tris = [t for t, p in zip(h.tris, h.part) if p in ("skin", "strip") and free[t].any()
            and min(h.pos[v][2] for v in t) < k["z_out"][1] and max(h.pos[v][1] for v in t) > k["y_front"]]
    n = k["samples"]
    mixes = [np.array([i, j, n - i - j]) / n for i in range(n + 1) for j in range(n + 1 - i)]
    worst = []
    for step in range(k["rounds"] + 1):
        out = 0.0
        for t in tris:
            for w in mixes:
                q = w @ h.pos[t]
                if q[2] > k["z_out"][1] or q[1] < k["y_front"]:
                    continue
                loc, nrm, _, _ = today.bvh_today.find_nearest(Vector(q))
                over = float((q - np.array(loc)) @ np.array(nrm))
                if q[2] < k["z_out"][0]:
                    out = max(out, over)
                over += k["inside_m"] - k["let_go_m"] * float(_smooth(q[2], *k["z_out"]))
                pull = w * free[t]
                if over > 0 and step < k["rounds"] and pull.any():
                    h.pos[t] -= np.outer(pull / (pull @ pull + 0.1), np.array(nrm)) * over * 0.5
        worst.append(out)
    return [round(worst[0] * 1000, 2), round(worst[-1] * 1000, 2)]


def _weights(today, h):
    n = len(h.kept_v)
    h.weights = np.zeros((len(h.pos), today.weights.shape[1]))
    h.weights[:n] = today.weights[h.kept_v]
    head_g = next(i for i, g in enumerate(today.groups) if g.endswith(":Head"))
    inner = {v for t, p in zip(h.tris, h.part) if p not in ("kept", "skin", "strip") for v in t}
    above = [f for f in today.faces if max(today.pos[v][2] for v in f) > SEAM + 1e-3]
    tree = bvh_of(today.pos, above)
    for i in range(n, len(h.pos)):
        if i in inner and h.pos[i][1] < -0.03:
            h.weights[i, head_g] = 1
            continue
        loc, _, fi, _ = tree.find_nearest(Vector(h.pos[i]))
        f = above[fi]
        inv = 1 / np.maximum(np.linalg.norm(today.pos[f] - np.array(loc), axis=1), 1e-6)
        h.weights[i] = (today.weights[f] * inv[:, None]).sum(0) / inv.sum()
    # Four influences at most, like the rest of the skinned meshes.
    order = np.argsort(-h.weights, axis=1)
    for i in range(n, len(h.pos)):
        h.weights[i, order[i, 4:]] = 0
        h.weights[i] /= h.weights[i].sum()


def _normals(today, h):
    """Corner normals: the shipped ones on the stump and ring, smooth ones everywhere else."""
    smooth = vertex_normals(h.pos, h.tris)
    z = today.base_pos[h.kept_v, 2]
    h.corner_n = smooth[h.tris]
    for t in range(len(h.tris)):
        if h.part[t] != "kept":
            continue
        for c in range(3):
            if z[h.tris[t][c]] <= SEAM + 1e-4:
                h.corner_n[t, c] = today.normals[h.kept_corner[t][c]]


# ---------------------------------------------------------------------------------------------- UVs

def _raster(uv, size):
    """Triangle id and barycentrics of every texel whose centre a triangle covers (row 0 = v 0)."""
    owner = np.full((size, size), -1, dtype=np.int32)
    bary = np.zeros((size, size, 3), dtype=np.float32)
    for t, (a, b, c) in enumerate(uv * size - 0.5):
        lo = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0)
        hi = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int), size - 1)
        if (hi < lo).any():
            continue
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-9:
            continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        w1 = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
        w2 = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
        w0 = 1 - w1 - w2
        ok = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
        owner[y[ok], x[ok]] = t
        bary[y[ok], x[ok]] = np.stack([w0[ok], w1[ok], w2[ok]], 1)
    return owner, bary


def _grow(owner, steps):
    """Padding: empty texels take a covered neighbour's texel index. Returns (row, col) sources and the mask."""
    size = owner.shape[0]
    src = np.where(owner >= 0, np.arange(size * size).reshape(size, size), -1)
    for _ in range(steps):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            sh = np.roll(src, (dy, dx), (0, 1))
            src = np.where(src < 0, sh, src)
    return src


def _dilate_bool(m, r):
    out = m.copy()
    for _ in range(r):
        o = out.copy()
        o[1:] |= out[:-1]; o[:-1] |= out[1:]; o[:, 1:] |= out[:, :-1]; o[:, :-1] |= out[:, 1:]
        out = o
    return out


def unwrap(today, h, cfg):
    """h.uv (T, 3, 2): kept faces on their old texels, MakeHuman islands + the strip packed in the free space."""
    vts = []
    for line in open(MH_DIR / "base.obj", encoding="utf-8"):
        if line.startswith("vt "):
            vts.append([float(x) for x in line.split()[1:3]])
    vts = np.array(vts)
    uv = np.zeros((len(h.tris), 3, 2))
    parent = {}

    def find(a):
        while parent.setdefault(a, a) != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for t, v in enumerate(h.vt):
        if h.part[t] == "kept":
            uv[t] = today.uv[h.kept_corner[t]]
        elif v is not None:
            uv[t] = vts[v]
            for k in v[1:]:
                parent[find((h.part[t], v[0]))] = find((h.part[t], k))
    islands = {}
    for t, v in enumerate(h.vt):
        if v is not None:
            islands.setdefault(find((h.part[t], v[0])), []).append(t)
    islands = list(islands.values())
    # Metres -> UV of the skin island, so the strip gets the same density.
    skin = max(islands, key=len)
    a3 = np.linalg.norm(np.cross(h.pos[h.tris[skin, 1]] - h.pos[h.tris[skin, 0]], h.pos[h.tris[skin, 2]] - h.pos[h.tris[skin, 0]]), axis=1).sum()
    e1, e2 = uv[skin, 1] - uv[skin, 0], uv[skin, 2] - uv[skin, 0]
    density = math.sqrt(np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum() / a3)
    strip = [t for t in range(len(h.tris)) if h.part[t] == "strip"]
    n = len(h.kept_v)
    u_low, u_up, along = {}, {}, 0.0
    prev = {}
    for t in strip:  # walk the strip: lower vertices at v 0, upper ones at their distance
        tri = h.tris[t]
        lows, ups = [v for v in tri if v < n], [v for v in tri if v >= n]
        same = lows if len(lows) == 2 else ups
        step = np.linalg.norm(h.pos[same[0]] - h.pos[same[1]])
        side = "low" if len(lows) == 2 else "up"
        for k in ("low", "up"):
            prev.setdefault(k, 0.0)
        new = dict(prev); new[side] = prev[side] + step
        height = np.linalg.norm(h.pos[lows[0]] - h.pos[ups[0]])
        first = (lows if side == "low" else ups)
        # tris come from _zip: ("a" step) = (a_prev, a_new, b); ("b" step) = (a, b_new, b_prev)
        if side == "low":
            uv[t] = [[prev["low"], 0], [new["low"], 0], [prev["up"], height]]
        else:
            uv[t] = [[prev["low"], 0], [new["up"], height], [prev["up"], height]]
        prev = new
    length = max(prev.values())
    uv[strip] *= density
    for k in range(4):  # four pieces side by side
        part = [t for t in strip if int(min(uv[t][:, 0].mean() / density / length * 4, 3)) == k]
        if part:
            islands.append(part)
    ratio = cfg["part_scale"]
    grid = 512
    kept = [t for t in range(len(h.tris)) if h.part[t] == "kept"]
    blocked = _dilate_bool(_cover(uv[kept], grid), 3) | _cover(reserved_uv(today), grid)
    islands.sort(key=lambda i: -np.ptp(uv[i].reshape(-1, 2), axis=0).prod() * ratio.get(h.part[i[0]], 1) ** 2)
    for scale in np.arange(1.7, 0.5, -0.04):
        placed = _pack(uv, islands, [scale * ratio.get(h.part[i[0]], 1) for i in islands], blocked.copy(), grid)
        if placed is not None:
            break
    else:
        raise RuntimeError("the UV islands don't fit")
    h.uv = placed
    # The shared normal map holds only if every head keeps its own islands out of the neck area and its padding, and its neck inside it.
    neck = _raster(reserved_uv(today), SIZE)[0] >= 0
    owner = _raster(h.uv, SIZE)[0]
    mine = np.zeros_like(neck)
    mine[owner >= 0] = h.part[owner[owner >= 0]] != "kept"
    if (mine & _dilate_bool(neck, NECK_PAD)).any() or ((owner >= 0) & ~mine & ~neck).any():
        raise RuntimeError("the UV layout doesn't fit the shared normal map")
    h.report["uv_scale"] = round(float(scale), 2)
    h.report["px_per_mm"] = round(density * scale * SIZE / 1000, 2)
    h.report["islands"] = len(islands)


def _cover(uv, grid):
    owner, _ = _raster(uv, grid)
    m = owner >= 0
    p = np.clip((uv.reshape(-1, 2) * grid).astype(int), 0, grid - 1)
    m[p[:, 1], p[:, 0]] = True
    return m


def _pack(uv, islands, scales, blocked, grid):
    out = uv.copy()
    for ids, s in zip(islands, scales):
        best = None
        for rot in range(4):
            p = uv[ids] * s
            for _ in range(rot):
                p = np.stack([-p[..., 1], p[..., 0]], -1)
            p = p - p.reshape(-1, 2).min(0)
            w, hgt = np.ceil(p.reshape(-1, 2).max(0) * grid).astype(int) + 1
            if w >= grid - 4 or hgt >= grid - 4:
                continue
            m = _dilate_bool(np.pad(_cover(p, grid)[:hgt, :w], 2), 2)
            f = np.fft.rfft2(blocked.astype(float)) * np.conj(np.fft.rfft2(m.astype(float), s=(grid, grid)))
            hit = np.fft.irfft2(f, s=(grid, grid)) > 0.5
            free = ~hit[:grid - m.shape[0], :grid - m.shape[1]]
            ys, xs = np.where(free)
            if len(ys):
                k = (ys + xs * 0.3).argmin()
                if best is None or ys[k] + xs[k] * 0.3 < best[0]:
                    best = (ys[k] + xs[k] * 0.3, ys[k], xs[k], m, p)
        if best is None:
            return None
        _, y, x, m, p = best
        blocked[y:y + m.shape[0], x:x + m.shape[1]] |= m
        out[ids] = p + np.array([x + 2, y + 2]) / grid
    return out


# ---------------------------------------------------------------------------------------------- colours

def _image(path):
    """(H, W, 4) raw stored values, row 0 = v 0."""
    img = bpy.data.images.load(str(path), check_existing=False)
    try:
        w, hgt = img.size
        px = np.empty(w * hgt * 4, dtype=np.float32)
        img.pixels.foreach_get(px)
        return px.reshape(hgt, w, 4)
    finally:
        bpy.data.images.remove(img)


def _sample(img, uv):
    return hv._bilinear(img[::-1], uv[:, 0] * img.shape[1], (1 - uv[:, 1]) * img.shape[0])


def _surface_uv(tree, pos, tris, uvs, q):
    """UV of the nearest surface point for each query."""
    out = np.zeros((len(q), 2))
    for k, x in enumerate(q):
        loc, _, fi, _ = tree.find_nearest(Vector(x))
        a, b, c = pos[tris[fi]]
        v0, v1, v2 = b - a, c - a, np.array(loc) - a
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-24:
            out[k] = uvs[fi][0]
            continue
        w1, w2 = (d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den
        out[k] = (1 - w1 - w2) * uvs[fi][0] + w1 * uvs[fi][1] + w2 * uvs[fi][2]
    return out


def _noise(p, freq, seed):
    return hv._value_noise(p, freq, seed)


def _fill_from(p, good, bad, values, k=24, step=3):
    """values[bad] = distance-weighted mean of the nearest good texels (3D)."""
    src = np.where(good)[0][::step]
    tree = KDTree(len(src))
    for j, i in enumerate(src):
        tree.insert(Vector(p[i]), j)
    tree.balance()
    out = values.copy()
    for i in np.where(bad)[0]:
        near = tree.find_n(Vector(p[i]), k)
        w = np.array([1 / (d + 5e-4) for _, _, d in near])
        out[i] = (values[src[[j for _, j, _ in near]]] * w[:, None]).sum(0) / w.sum()
    return out


def _meshy_colours(today, p, n, c, s):
    """Colour and skin weight of the skin texels from the Meshy source (make_head_variant's own colour treatment)."""
    base_rgb = _image(hv.BASE_TEX)[..., :3]
    v_uv = np.zeros((len(today.base_pos), 2))
    v_uv[np.concatenate([np.array(f) for f in today.faces])] = today.uv[np.concatenate([np.array(l) for l in today.loops])]
    patch = hv._ellipsoids_weight(today.base_pos, [dict(e, inner=0.99) for e in today.meshy["skin_patches"]]) > 0.5
    ref = hv._linear_to_srgb(hv._srgb_to_linear(_sample(base_rgb, v_uv[patch])).mean(0))
    mc = dict(today.meshy, eye_front_scale=0)
    return hv._project_meshy(mc, lambda q, fw: q, (today.bvh, today.src_pos, today.src_tris, today.src_uv), [],
                             p, n, c, np.tile(ref, (len(p), 1)), s, today.base_pos)


def paint(today, h, eyes, cfg, blink=None):
    """Base colour and skin mask of the head (SIZE x SIZE, row 0 = v 0)."""
    pc = cfg["paint"]
    name = today.config["name"]
    folder = hv.HEADS_DIR / name
    old_rgb, old_mask = _image(folder / f"T_Head_{name}_BaseColor.png"), _image(folder / f"T_SkinMask_Head_{name}.png")
    owner, bary = _raster(h.uv, SIZE)
    yx = np.where(owner >= 0)
    tri = owner[yx]
    w = bary[yx].astype(np.float64)
    p = (h.pos[h.tris[tri]] * w[..., None]).sum(1)
    n = (h.corner_n[tri] * w[..., None]).sum(1)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    part = h.part[tri]
    c, s = np.zeros((len(p), 3)), np.zeros(len(p))
    skin = np.isin(part, ["skin", "strip"])

    # ---- skin: the shipped head's colours; with a Meshy source, its own above the neck.
    tris_, uvs = [], []
    for f, l in zip(today.faces, today.loops):
        if max(today.pos[v][2] for v in f) > SEAM + 1e-3:
            for t in _triangles(today.pos, f):
                tris_.append([f[k] for k in t]); uvs.append(today.uv[[l[k] for k in t]])
    tris_ = np.array(tris_)
    tree = bvh_of(today.pos, tris_)
    sk = np.where(skin)[0]
    old_uv = _surface_uv(tree, today.pos, tris_, uvs, p[sk])
    c_sk, s_sk = _sample(old_rgb[..., :3], old_uv), _sample(old_mask[..., :1], old_uv)[:, 0]
    rep = {}
    if today.meshy:
        c_sk, s_sk, rep = _meshy_colours(today, p[sk], n[sk], c_sk, s_sk)
    # Texels that land on the source's painted eyeball or lip line take the colour of the skin / lip beside them.
    ps = p[sk]
    front = ps[:, 1] < -0.05
    bad = np.zeros(len(sk), dtype=bool)
    lid_rims = {e: _rim_points(h, "socket" + e) for e in "LR"}
    lip_rim = _rim_points(h, "mouth")
    d_lid = np.minimum(*[_point_distance(ps, lid_rims[e], 0.006) for e in "LR"])
    d_lip = _point_distance(ps, lip_rim, 0.006)
    for ids in (hv.MP_EYE_L, hv.MP_EYE_R):
        poly = today.landmarks[ids]
        near = front & (np.abs(ps[:, 0] - poly[:, 0].mean()) < 0.03) & (np.abs(ps[:, 2] - poly[:, 1].mean()) < 0.02)
        k = np.where(near)[0]
        bad[k] = hv._poly_inside_dist(ps[k][:, [0, 2]], poly) > -pc["lid_clear_m"]
    if not today.meshy:
        # The shipped skin mask leaves a whole oval around each painted eye untoned, wider than the new lids: pale
        # crescents on a toned face. The oval is the base head's, so it is looked up in the base head's own position.
        k = np.where(front & (_point_distance(ps, np.concatenate(list(lid_rims.values())), 0.02) < 0.02))[0]
        rest = _surface_uv(tree, today.pos, tris_, [today.base_pos[f][:, [0, 2]] for f in tris_], ps[k])
        for e in json.loads(hv.SKIN_MASKS_CONFIG.read_text(encoding="utf-8-sig"))["base"]["head"]["eyes"]:
            d = np.stack([np.abs(rest[:, 0]) - e["center"][0], rest[:, 1] - e["center"][2]], 1)
            oval = np.linalg.norm(d / (np.array(e["radius"])[[0, 2]] + 0.001), axis=1) < 1
            bad[k[oval & (s_sk[k] < 0.97)]] = True
    bad |= d_lid < pc["lid_clear_m"]
    bad |= d_lip < pc["lip_clear_m"]
    near_bad = (d_lid < 0.006) | (d_lip < 0.006) | bad
    both = np.concatenate([c_sk, s_sk[:, None]], 1)
    local = np.where(front & (_point_distance(ps, np.concatenate(list(lid_rims.values()) + [lip_rim]), 0.02) < 0.02))[0]
    both[local] = _fill_from(ps[local], ~bad[local], bad[local], both[local])
    if blink is not None:
        # The upper lid is folded away at rest: closing it stretches a few texels into streaks. Even its colour out as
        # seen on the closed lid.
        off = (blink[h.tris[tri[sk]]] * w[sk][..., None]).sum(1)
        stretch = _smooth(np.linalg.norm(off, axis=1), *pc["lid_stretch_m"])
        ids = np.where(stretch > 0)[0]
        posed = ps[ids] + off[ids]
        tree_ = KDTree(len(ids[::2]))
        for i, q in enumerate(posed[::2]):
            tree_.insert(Vector(q), i)
        tree_.balance()
        vals, r_ = both[ids[::2]], pc["lid_blur_m"]
        for i, q in zip(ids, posed):
            near = tree_.find_range(Vector(q), 2 * r_)
            if near:
                g = np.exp(-0.5 * (np.array([d for _, _, d in near]) / r_) ** 2)
                mean = (vals[[j for _, j, _ in near]] * g[:, None]).sum(0) / g.sum()
                both[i] += stretch[i] * (mean - both[i])
    c_sk, s_sk = both[:, :3], both[:, 3]
    lash = 1 - _smooth(d_lid, 0.0002, pc["lash_m"])
    c_sk = c_sk * (1 - pc["lash_dark"] * lash)[:, None]
    line = 1 - _smooth(d_lip, 0.0, pc["lip_line_m"])
    c_sk = c_sk * (1 - pc["lip_line_dark"] * line)[:, None]
    c[sk], s[sk] = c_sk, s_sk

    # ---- mouth bag: lip colour at the rim, dark red further in. Sockets: lid colour, darker.
    for key, rim in (("mouth", lip_rim), ("socketL", lid_rims["L"]), ("socketR", lid_rims["R"])):
        ids = np.where(part == key)[0]
        ring_ids = np.where((d_lip if key == "mouth" else _point_distance(ps, rim, 0.006)) < 0.003)[0]
        src_p, src_v = ps[ring_ids], both[ring_ids]
        stack_p = np.concatenate([src_p, p[ids]])
        stack_v = np.concatenate([src_v, np.zeros((len(ids), 4))])
        good = np.arange(len(stack_p)) < len(src_p)
        v = _fill_from(stack_p, good, ~good, stack_v, step=1)[len(src_p):]
        d = _point_distance(p[ids], rim, 0.05)
        t = _smooth(d, *pc["mouth_fade_m" if key == "mouth" else "socket_fade_m"])[:, None]
        deep = np.array(pc["mouth_deep" if key == "mouth" else "socket_deep"])
        c[ids] = v[:, :3] * (1 - t) + deep * t
        s[ids] = v[:, 3] * (1 - t[:, 0])

    # ---- eyeballs.
    eye_rep = {}
    for key, mp_c, mp_ring in (("eyeR", 468, range(469, 473)), ("eyeL", 473, range(474, 478))):
        e = eyes[key]
        ids = np.where(part == key)[0]
        ic = today.landmarks[mp_c]
        r_iris = np.linalg.norm(today.landmarks[list(mp_ring)] - ic, axis=1).mean() * pc["iris_scale"]
        off = np.clip(np.array([ic[0] - e["centre"][0], ic[1] - e["centre"][2]]) / e["radius"], -0.15, 0.15)
        axis = np.array([off[0], -math.sqrt(1 - (off ** 2).sum()), off[1]])
        e["axis"] = axis
        d = p[ids] - e["centre"]
        u = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9)
        side = np.cross(axis, [0, 0, 1.0]); side /= np.linalg.norm(side)
        up = np.cross(side, axis)
        rad = np.linalg.norm(u - (u @ axis)[:, None] * axis, axis=1) * e["radius"]
        rad = np.where(u @ axis < 0, 1.0, rad)
        ang = np.arctan2(u @ up, u @ side)
        iris = np.array(pc["iris"])
        fibre = 0.5 + 0.5 * np.sin(ang * 23 + 3 * np.sin(ang * 7)) * np.cos(ang * 41)
        r = rad / r_iris
        col = iris * (0.78 + 0.35 * fibre)[:, None]
        col = col * (1 + 0.35 * _smooth(1 - np.abs(r - 0.55) / 0.2, 0, 1) - 0.55 * _smooth(r, 0.72, 1.0))[:, None]
        col = col + (np.array(pc["iris_inner"]) - col) * ((1 - _smooth(r, 0.4, 0.62)) * 0.6)[:, None]
        col = col * _smooth(r, pc["pupil"] - 0.05, pc["pupil"] + 0.05)[:, None] + 0.02
        white = np.array(pc["sclera"]) * (1 - 0.18 * _smooth(rad, r_iris, r_iris * 2.1))[:, None]
        white = white + np.array([0.05, -0.05, -0.05]) * _smooth(rad, r_iris * 1.3, r_iris * 2.3)[:, None]
        t = _smooth(r, 0.92, 1.10)[:, None]
        shade = 1 - pc["lid_shadow"] * _smooth(d[:, 2] / e["radius"], 0.12, 0.42)  # shadow of the upper lid
        c[ids] = (col * (1 - t) + white * t) * shade[:, None]
        eye_rep[key] = {"iris_mm": round(r_iris * 1000, 2), "axis": axis.round(3).tolist()}

    # ---- teeth (painted gaps and gums) and tongue.
    for key in ("teethU", "teethL"):
        ids = np.where(part == key)[0]
        q = p[ids]
        z0, z1 = q[:, 2].min(), q[:, 2].max()
        root = (q[:, 2] - z0) / (z1 - z0) if key == "teethU" else (z1 - q[:, 2]) / (z1 - z0)  # 0 = biting edge
        y0 = q[:, 1].max()
        ang = np.arctan2(q[:, 0], y0 - q[:, 1] + 1e-4)
        gap = np.abs(((ang / math.radians(pc["tooth_deg"]))) % 1 - 0.5) * 2
        col = np.array(pc["teeth"]) * (1 - 0.45 * _smooth(gap, 0.86, 1.0))[:, None]
        back = _smooth(q[:, 1], q[:, 1].min() + 0.004, q[:, 1].min() + 0.022)
        gum = _smooth(root, *pc["gum"])[:, None]
        c[ids] = (col * (1 - gum) + np.array(pc["gums"]) * gum) * (1 - 0.6 * back)[:, None]
    ids = np.where(part == "tongue")[0]
    q = p[ids]
    back = _smooth(q[:, 1], q[:, 1].min(), q[:, 1].min() + 0.035)
    c[ids] = np.array(pc["tongue"]) * (0.95 + 0.1 * _noise(q, 900, 3) - 0.45 * back)[:, None]

    # ---- write; kept texels are copied from the shipped head.
    rgb, mask = old_rgb[..., :3].copy(), np.zeros((SIZE, SIZE))
    if old_rgb.shape[0] != SIZE:
        raise RuntimeError(f"expected {SIZE} px textures, got {old_rgb.shape}")
    rgb[:] = (0.45, 0.33, 0.27)
    new = part != "kept"
    idx = (yx[0][new], yx[1][new])
    rgb[idx], mask[idx] = np.clip(c[new], 0, 1), np.clip(s[new], 0, 1)
    k = (yx[0][~new], yx[1][~new])
    rgb[k], mask[k] = old_rgb[k][:, :3], old_mask[k][:, 0]
    flat = _grow(owner, 8)
    have = flat >= 0
    sy, sx = flat[have] // SIZE, flat[have] % SIZE
    for img in (rgb, mask):
        img[have] = img[sy, sx]
    # Padding of the kept texels comes from the shipped textures themselves, so the neck filters as before.
    pad = have & (owner < 0) & (h.part[owner.ravel()[np.maximum(flat, 0)].reshape(SIZE, SIZE)] == "kept")
    rgb[pad], mask[pad] = old_rgb[pad][:, :3], old_mask[pad][:, 0]
    rep.update(eye_rep, filled=int(bad.sum()))
    return rgb, mask, rep


def _rim_points(h, part):
    """Densely sampled line along the border between the outer skin and a part."""
    ids = {v for t, q in zip(h.tris, h.part) if q == "skin" for v in t}
    edges = {tuple(sorted((int(t[i]), int(t[(i + 1) % 3])))) for t, q in zip(h.tris, h.part) if q == part for i in range(3)}
    skin_e = {tuple(sorted((int(t[i]), int(t[(i + 1) % 3])))) for t, q in zip(h.tris, h.part) if q == "skin" for i in range(3)}
    pts = [h.pos[a] + (h.pos[b] - h.pos[a]) * k / 8 for a, b in edges & skin_e for k in range(8)]
    if not pts:
        raise RuntimeError(f"no border between the skin and {part} ({len(ids)} skin vertices)")
    return np.array(pts)


def _point_distance(p, pts, cap):
    tree = KDTree(len(pts))
    for i, q in enumerate(pts):
        tree.insert(Vector(q), i)
    tree.balance()
    out = np.full(len(p), cap)
    lo, hi = pts.min(0) - cap, pts.max(0) + cap
    for i in np.where(((p > lo) & (p < hi)).all(1))[0]:
        out[i] = min(tree.find(Vector(p[i]))[2], cap)
    return out


# ---------------------------------------------------------------------------------------------- shapes

def shapes(mh, h, rbf, eyes, cfg):
    """{name: offsets per head vertex}. Each config entry mixes MakeHuman targets: {"Mouth_D": {"viseme_aa": 1.0, ...}}."""
    pos0, n = mh["pos"], len(h.kept_v)
    rest = rbf(pos0)
    eye_part = np.zeros(len(pos0), dtype=object)
    for key, e in eyes.items():
        eye_part[e["ids"]] = key
    rim = np.unique(h.tris[h.part == "strip"])
    d = np.full(len(h.mh_v), 1.0)
    tree = KDTree(len(rim))
    for i, v in enumerate(rim):
        tree.insert(Vector(h.pos[v]), i)
    tree.balance()
    for i in range(len(h.mh_v)):
        d[i] = tree.find(Vector(h.pos[n + i]))[2]
    fade = _smooth(d, 0.002, cfg["shape_fade_m"])
    out, cache = {}, {}
    for name, mix in cfg["shapes"].items():
        total = np.zeros_like(pos0)
        for target, amount in mix.items():
            if target not in cache:
                cache[target] = load_target(target, mh["index"], len(pos0))
            total += amount * cache[target]
        moved = rbf(pos0 + total) - rest
        for key, e in eyes.items():  # eyeballs turn around their centre by the mean angle of the target's offsets
            ids = e["ids"]
            a, b = pos0[ids] - pos0[ids].mean(0), pos0[ids] + total[ids]
            b = b - b.mean(0)
            if np.abs(total[ids]).max() < 1e-6:
                moved[ids] = 0
                continue
            u, _, vt = np.linalg.svd(b.T @ a)
            rot = u @ np.diag([1, 1, np.sign(np.linalg.det(u @ vt))]) @ vt
            f = h.pos[n + np.searchsorted(h.mh_v, ids)] - e["centre"]
            moved[ids] = f @ rot.T - f
        off = np.zeros_like(h.pos)
        off[n:] = moved[h.mh_v] * fade[:, None]
        # Lids never go through the eyeball.
        for key, e in eyes.items():
            skin_v = np.unique(h.tris[np.isin(h.part, ["skin", "socket" + key[-1]])])
            skin_v = skin_v[np.linalg.norm(off[skin_v], axis=1) > 2e-4]
            q = h.pos[skin_v] + off[skin_v] - e["centre"]
            r = np.linalg.norm(q, axis=1)
            need = e["radius"] + cfg["lid_clear_m"]
            near = (r < need) & (q[:, 1] < 0) & (r > 0.6 * need)
            off[skin_v[near]] += q[near] * (need / r[near] - 1)[:, None]
        off[np.linalg.norm(off, axis=1) < 2e-5] = 0
        out[name] = off
    return out


# ---------------------------------------------------------------------------------------------- objects, render, export

def build_object(h, name, scene, shape_offsets=None, unit=1.0, groups=None, rig=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata((h.pos * unit).tolist(), [], h.tris.tolist())
    if len(me.polygons) != len(h.tris):
        raise RuntimeError("Blender dropped faces")
    layer = me.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", h.uv.reshape(-1))
    for p in me.polygons:
        p.use_smooth = True
    me.normals_split_custom_set([Vector(v) for v in h.corner_n.reshape(-1, 3)])
    obj = bpy.data.objects.new(name, me)
    scene.collection.objects.link(obj)
    if groups:
        for g, gname in enumerate(groups):
            vg = obj.vertex_groups.new(name=gname)
            for v in np.where(h.weights[:, g] > 0)[0]:
                vg.add([int(v)], float(h.weights[v, g]), 'REPLACE')
    if shape_offsets:
        obj.shape_key_add(name="Basis", from_mix=False)
        for sname, off in shape_offsets.items():
            key = obj.shape_key_add(name=sname, from_mix=False)
            key.data.foreach_set("co", ((h.pos + off) * unit).reshape(-1))
            key.value = 0
    return obj


def _material(name, rgb, normal):
    size = rgb.shape[0]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.7
    for data, space, label in ((rgb, 'sRGB', "c"), (normal, 'Non-Color', "n")):
        img = bpy.data.images.new(name + label, size, size, alpha=False)
        img.colorspace_settings.name = space
        px = np.ones((size, size, 4), dtype=np.float32)
        px[..., :3] = data[..., :3]
        img.pixels.foreach_set(px.ravel())
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
        if label == "c":
            nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
        else:
            nm = nt.nodes.new("ShaderNodeNormalMap")
            nt.links.new(t.outputs["Color"], nm.inputs["Color"])
            nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


class _Plain:
    """A shipped mesh in the same form as Head, for side by side renders."""

    def __init__(self, pos, faces, loops, uv, normals):
        self.pos, tris, uvs, ns = pos, [], [], []
        for f, l in zip(faces, loops):
            for t in _triangles(pos, f):
                tris.append([f[k] for k in t]); uvs.append(uv[[l[k] for k in t]]); ns.append([normals[l[k]] for k in t])
        self.tris, self.uv, self.corner_n = np.array(tris), np.array(uvs), np.array([[list(v) for v in t] for t in ns])


VIEWS = {"front": (0, 85, (0, -0.02, 1.70), 0.95), "34": (40, 85, (0, -0.02, 1.70), 0.95), "34r": (-40, 85, (0, -0.02, 1.70), 0.95),
         "side": (90, 85, (0, 0.0, 1.69), 0.95), "back": (180, 85, (0, 0.0, 1.66), 0.95),
         "face": (0, 150, (0, -0.08, 1.675), 0.95), "face34": (35, 150, (0, -0.06, 1.675), 0.95),
         "eyes": (0, 260, (0, -0.08, 1.722), 0.95), "mouth": (0, 260, (0, -0.09, 1.640), 0.95),
         "ear": (65, 260, (0.06, 0.0, 1.705), 0.95), "ear_side": (90, 260, (0.06, 0.0, 1.705), 0.95),
         "neckback": (150, 150, (0.0, 0.03, 1.60), 0.95), "neck": (60, 150, (0.0, 0.0, 1.60), 0.95)}


class Stage:
    """Preview scene in game metres: our body, today's head and the new one, the lights of make_head_variant."""

    def __init__(self, today, h, tex, offsets, tone):
        self.scene = scene = bpy.data.scenes.new("TalkingHeadPreview")
        bpy.context.window.scene = scene
        name = today.config["name"]
        folder = hv.HEADS_DIR / name
        rgb, mask = tex
        base_n = _image(hv.BASE_NRM)
        toned = lambda px, m: hv._toned(px, m, tone) if tone else px  # no preview_tone = an untoned NPC
        old = toned(_image(folder / f"T_Head_{name}_BaseColor.png"), _image(folder / f"T_SkinMask_Head_{name}.png")[..., 0])
        me = today.body.data
        body = _Plain(hv._positions(today.body, today.unit), [list(p.vertices) for p in me.polygons],
                      [list(p.loop_indices) for p in me.polygons], np.array([l.uv[:] for l in me.uv_layers.active.data]),
                      world_normals(today.body))
        smooth = vertex_normals(today.pos, today.faces)
        corner = [None] * len(today.uv)
        for f, l in zip(today.faces, today.loops):
            for v, k in zip(f, l):
                corner[k] = today.normals[k] if today.base_pos[v][2] <= SEAM + 1e-4 else Vector(smooth[v])
        self.old = build_object(_Plain(today.pos, today.faces, today.loops, today.uv, corner), "old", scene)
        self.new = build_object(h, "new", scene, offsets)
        body_o = build_object(body, "body", scene)
        m_old = _material("old", old, base_n)
        self.old.data.materials.append(m_old)
        body_o.data.materials.append(m_old)
        self.new.data.materials.append(_material("new", toned(np.dstack([rgb, np.ones(rgb.shape[:2])]), mask), shared_normal(today)))
        target = Vector((0, -0.02, 1.68))
        for loc, energy in (((0.8, -1.2, 2.1), 24), ((-1.0, -0.9, 1.8), 11), ((0.0, 1.2, 2.2), 9)):
            ld = bpy.data.lights.new("l", 'AREA'); ld.energy = energy; ld.size = 0.6
            lo = bpy.data.objects.new("l", ld); lo.location = loc
            lo.rotation_euler = (target - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
            scene.collection.objects.link(lo)
        self.cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
        scene.collection.objects.link(self.cam)
        scene.camera = self.cam
        scene.world = bpy.data.worlds.new("w")
        scene.world.use_nodes = True
        next(x for x in scene.world.node_tree.nodes if x.type == 'BACKGROUND').inputs["Color"].default_value = (.12, .12, .13, 1)
        scene.render.engine = 'BLENDER_EEVEE'
        scene.render.resolution_x = scene.render.resolution_y = 640
        scene.view_settings.view_transform = 'Standard'

    def shot(self, path, view, which="new", mix=None):
        deg, lens, target, dist = VIEWS[view]
        self.old.hide_render, self.new.hide_render = which != "old", which != "new"
        for k in self.new.data.shape_keys.key_blocks[1:] if self.new.data.shape_keys else []:
            k.value = (mix or {}).get(k.name, 0)
        a, t = math.radians(deg), Vector(target)
        self.cam.data.lens = lens
        self.cam.location = (dist * math.sin(a), t.y - dist * math.cos(a), t.z + 0.01)
        self.cam.rotation_euler = (t - self.cam.location).to_track_quat('-Z', 'Y').to_euler()
        self.scene.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)


def _save_png(data, path, space):
    """(H, W, 3), row 0 = v 0."""
    img = bpy.data.images.new("out", data.shape[1], data.shape[0], alpha=False)
    img.colorspace_settings.name = space
    px = np.ones((*data.shape[:2], 4), dtype=np.float32)
    px[..., :3] = data
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = str(path)
    img.file_format = 'PNG'
    img.save()


def sheet(path, rows):
    """One image of several renders (lists of file paths, one list per row)."""
    cells = [[_image(p)[..., :3] for p in row] for row in rows]
    size, width = cells[0][0].shape[0], max(len(r) for r in cells)
    out = np.zeros((size * len(cells), size * width, 3), dtype=np.float32)
    for y, row in enumerate(reversed(cells)):  # row 0 = bottom
        for x, cell in enumerate(row):
            out[y * size:(y + 1) * size, x * size:(x + 1) * size] = cell
    _save_png(out, path, 'sRGB')


def export(today, h, offsets, tex, name):
    """FBX (skeleton + head with shapes, same transform as the other heads), base colour, mask."""
    folder = hv.HEADS_DIR / name
    folder.mkdir(parents=True, exist_ok=True)
    rgb, mask = tex
    hv._save_mask(mask, folder / f"T_SkinMask_Head_{name}.png")
    _save_png(rgb, folder / f"T_Head_{name}_BaseColor.png", 'sRGB')
    bpy.context.window.scene = today.scene
    inv = today.head.matrix_world.inverted()

    local = Head()
    local.__dict__.update(h.__dict__)
    m3 = np.array(inv.to_3x3())
    local.pos = h.pos * today.unit @ m3.T + np.array(inv.translation)
    nrm = h.corner_n @ m3.T
    local.corner_n = nrm / np.linalg.norm(nrm, axis=-1, keepdims=True)
    off = {k: v * today.unit @ m3.T for k, v in offsets.items()}
    obj = build_object(local, f"Head_{name}", today.scene, off, groups=today.groups)
    obj.parent = today.rig
    obj.matrix_world = today.head.matrix_world.copy()
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = today.rig
    mat = bpy.data.materials.new(f"M_Head_{name}")
    obj.data.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    today.rig.select_set(True)
    bpy.context.view_layer.objects.active = today.rig
    path = folder / f"Head_{name}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                             bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', path_mode='STRIP')
    return str(path)


def load_config(path):
    """The config, over the one it `extends` (same folder; objects are merged, anything else replaced).
    `name` and `base_config` are never inherited: the export would overwrite the other man's head."""
    def merge(a, b):
        return {k: merge(a[k], b[k]) if isinstance(a.get(k), dict) and isinstance(b.get(k), dict) else b.get(k, a.get(k))
                for k in {**a, **b}}
    path = Path(path)
    cfg = json.loads(path.read_text(encoding="utf-8-sig"))
    missing = {"name", "base_config"} - cfg.keys()
    if missing:
        raise RuntimeError(f"{path.name} must set {sorted(missing)} itself")
    return merge(load_config(path.parent / cfg["extends"]), cfg) if "extends" in cfg else cfg


def build(config_path, want_shapes=True):
    cfg = load_config(config_path)
    mh, today = load_makehuman(), Today(cfg["base_config"])
    fitted, rbf, _, eyes, fit_report = fit(today, mh, cfg["fit"])
    h = join(today, mh, fitted, cfg)
    unwrap(today, h, cfg)
    offsets = shapes(mh, h, rbf, eyes, cfg) if want_shapes and cfg.get("shapes") else {}
    rgb, mask, paint_report = paint(today, h, eyes, cfg, offsets.get("Blink"))
    n = len(h.kept_v)
    if any(np.abs(o[:n]).max() > 0 for o in offsets.values()):
        raise RuntimeError("a shape moves the kept neck")
    report = {"fit": fit_report, "mesh": h.report, "paint": paint_report,
              "shapes_max_mm": {k: round(float(np.linalg.norm(o, axis=1).max() * 1000), 1) for k, o in offsets.items()}}
    return cfg, today, h, offsets, (rgb, mask), report


if __name__ == "__main__" and "--" in sys.argv:
    argv = sys.argv[sys.argv.index("--") + 1:]
    cfg_, today_, h_, offsets_, tex_, report_ = build(argv[0])
    out_ = PROJECT / "Temp/TalkingHead" / cfg_["name"]
    out_.mkdir(parents=True, exist_ok=True)
    stage_ = Stage(today_, h_, tex_, offsets_, today_.config.get("preview_tone"))
    for view_ in VIEWS:
        for which_ in ("old", "new"):
            stage_.shot(out_ / f"{which_}_{view_}.png", view_, which_)
    poses_ = []
    for label_, pose_ in cfg_.get("poses", {}).items():
        for view_ in pose_["views"]:
            poses_.append(out_ / f"pose_{label_}_{view_}.png")
            stage_.shot(poses_[-1], view_, "new", pose_["mix"])
    sheet(out_ / "_neutral.png", [[out_ / f"{w}_{v}.png" for v in ("34", "34r", "front", "side", "back", "neck")] for w in ("old", "new")])
    if poses_:
        sheet(out_ / "_poses.png", [poses_[i:i + 6] for i in range(0, len(poses_), 6)])
    if "--shared-normal" in argv:
        _save_png(shared_normal(today_), SHARED_NORMAL, 'Non-Color')
        report_["shared_normal"] = str(SHARED_NORMAL)
    if "--export" in argv:
        if not offsets_:
            raise RuntimeError("no shapes: Unity would give this head the base hero's normal map")
        if not SHARED_NORMAL.exists() or np.abs(_image(SHARED_NORMAL)[..., :3] - shared_normal(today_)).max() > 1.01 / 255:
            raise RuntimeError(f"{SHARED_NORMAL.name} is missing or out of date: add --shared-normal, then rebuild every talking head")
        report_["exported"] = export(today_, h_, offsets_, tex_, cfg_["name"])
    print("REPORT " + json.dumps(report_))
