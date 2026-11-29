"""
Quest banner sprites (spec-quest-banner).

UI_QuestDivider.png (2048x192): an ornamental rule under the quest title. A centre lozenge (outline + filled core)
between two dots, tapered rules to each side ending in a curl with a smaller forked curl below, plus a thin parallel
rule above / below near the centre. Built from round-bevelled curves (1 Blender unit = 1 render px), rendered
orthographic, top-down, Workbench STUDIO light, transparent film. The colour is a warm near-white: Unity tints it per
banner kind (Image.color), so one sprite serves started / completed / failed.

UI_QuestBackdrop.png (1024x256): a soft dark elliptical alpha gradient behind the texts (numpy, no render).

Runs in its own scene, so whatever is open in Blender is left alone:
    exec(open("Tools/Blender/make_quest_banner_sprites.py").read()); result = run(REPO)
or  blender -b --factory-startup --python-expr "exec(open('Tools/Blender/make_quest_banner_sprites.py').read()); run('.')"
"""
import math
import os

import bpy
import numpy as np

OUT_DIVIDER = "Assets/_Game/Art/UI/Sprites/UI_QuestDivider.png"
OUT_BACKDROP = "Assets/_Game/Art/UI/Sprites/UI_QuestBackdrop.png"

W, H = 2048, 192                 # divider render size (px = units)
COLOR = (0.93, 0.88, 0.78)       # warm near-white, tinted in Unity
BACK_W, BACK_H = 1024, 256
BACK_COLOR = (0x14, 0x10, 0x0C)  # near-black earth brown
BACK_ALPHA = 0.78                # centre opacity

SCENE = "QuestBannerSprites"


def _scene():
    old = bpy.data.scenes.get(SCENE)
    if old is not None:
        for ob in list(old.objects):
            data = ob.data
            bpy.data.objects.remove(ob, do_unlink=True)
            # Drop the curve / mesh / camera too, or reruns leave orphans and "QuestCam.001"...
            if data is not None and data.users == 0:
                for coll in (bpy.data.curves, bpy.data.meshes, bpy.data.cameras):
                    if data.name in coll and coll[data.name] == data:
                        coll.remove(data)
                        break
        bpy.data.scenes.remove(old)
    return bpy.data.scenes.new(SCENE)


def _poly_curve(scene, name, points, radii, bevel=1.0):
    """Poly spline through (x, y) points; radii scale the round bevel per point (taper)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = bevel
    cu.bevel_resolution = 6
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for p, (x, y), r in zip(sp.points, points, radii):
        p.co = (x, y, 0.0, 1.0)
        p.radius = r
    ob = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(ob)
    return ob


def _sphere(scene, name, x, y, r):
    me = bpy.data.meshes.new(name)
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=r)
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    ob.location = (x, y, 0.0)
    scene.collection.objects.link(ob)
    return ob


def _lerp(a, b, t):
    return a + (b - a) * t


def _rule(scene, name, x0, x1, y, r0, r1, n=24):
    pts = [(_lerp(x0, x1, i / (n - 1)), y) for i in range(n)]
    rad = [_lerp(r0, r1, i / (n - 1)) for i in range(n)]
    return _poly_curve(scene, name, pts, rad)


def _spiral(scene, name, cx, cy, a0, turns, r0, r1, w0, w1, ccw=True, n=90):
    """Spiral around (cx, cy) from angle a0 (deg), radius r0 -> r1, tube radius w0 -> w1."""
    pts, rad = [], []
    sign = 1.0 if ccw else -1.0
    for i in range(n):
        t = i / (n - 1)
        a = math.radians(a0) + sign * t * turns * 2.0 * math.pi
        r = _lerp(r0, r1, t)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
        rad.append(_lerp(w0, w1, t))
    ob = _poly_curve(scene, name, pts, rad)
    return ob, pts[-1]


def _half(scene, s):
    """Right half (s = +1) or its mirror (s = -1)."""
    tag = "R" if s > 0 else "L"
    # Main rule from the dot to the curl, tapering outward.
    _rule(scene, f"Rule_{tag}", s * 96, s * 860, 0.0, 4.2, 1.6)
    # Main curl: starts at the rule end (angle -90 = bottom of its circle) heading outward, then turns up and
    # inward; the direction flip (ccw on the right) mirrors it.
    _, end = _spiral(scene, f"Curl_{tag}", s * 860, 30.0, -90.0, 1.7, 30.0, 7.0, 1.6, 2.2, ccw=(s > 0))
    _sphere(scene, f"CurlEnd_{tag}", end[0], end[1], 4.0)
    # Forked small curl below, branching off the rule before its end.
    _, end2 = _spiral(scene, f"Fork_{tag}", s * 812, -17.0, 90.0, 1.45, 17.0, 4.5, 1.7, 1.4, ccw=(s < 0))
    _sphere(scene, f"ForkEnd_{tag}", end2[0], end2[1], 2.8)
    # Thin parallel rules near the centre.
    _rule(scene, f"ThinTop_{tag}", s * 104, s * 380, 13.0, 1.5, 0.4)
    _rule(scene, f"ThinBot_{tag}", s * 104, s * 380, -13.0, 1.5, 0.4)
    # Dot between the lozenge and the rules.
    _sphere(scene, f"Dot_{tag}", s * 78, 0.0, 6.0)


def _lozenge(scene):
    hw, hh = 52.0, 38.0
    outline = [(hw, 0), (0, hh), (-hw, 0), (0, -hh), (hw, 0)]
    pts, rad = [], []
    for (ax, ay), (bx, by) in zip(outline[:-1], outline[1:]):
        for i in range(12):
            t = i / 12
            pts.append((_lerp(ax, bx, t), _lerp(ay, by, t)))
            rad.append(4.0)
    pts.append(outline[-1])
    rad.append(4.0)
    ob = _poly_curve(scene, "Lozenge", pts, rad)
    ob.data.splines[0].use_cyclic_u = True
    # Filled core: a flat diamond lifted a little so it reads as a raised stone.
    me = bpy.data.meshes.new("LozengeCore")
    cw, ch = 25.0, 18.0
    me.from_pydata([(0, 0, 3.0), (cw, 0, 0), (0, ch, 0), (-cw, 0, 0), (0, -ch, 0)], [],
                   [(0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1)])
    core = bpy.data.objects.new("LozengeCore", me)
    scene.collection.objects.link(core)


def _render_divider(scene, path):
    cam_data = bpy.data.cameras.new("QuestCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = float(W)
    cam = bpy.data.objects.new("QuestCam", cam_data)
    cam.location = (0.0, 0.0, 500.0)
    cam_data.clip_end = 2000.0
    scene.collection.objects.link(cam)
    scene.camera = cam

    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x, scene.render.resolution_y = W, H
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.display.render_aa = "32"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "SINGLE"
    scene.display.shading.single_color = COLOR
    scene.display.shading.show_cavity = False
    scene.display.shading.show_specular_highlight = True
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True, scene=scene.name)


def _write_backdrop(path):
    ys, xs = np.mgrid[0:BACK_H, 0:BACK_W].astype(np.float32)
    nx = (xs + 0.5) / BACK_W * 2.0 - 1.0
    ny = (ys + 0.5) / BACK_H * 2.0 - 1.0
    d = np.sqrt(nx * nx + ny * ny)
    a = np.clip(1.0 - d, 0.0, 1.0)
    a = a * a * (3.0 - 2.0 * a)           # smoothstep falloff
    a = np.clip(a * 1.6, 0.0, 1.0) * BACK_ALPHA
    rgba = np.zeros((BACK_H, BACK_W, 4), dtype=np.float32)
    rgba[..., 0] = BACK_COLOR[0] / 255.0
    rgba[..., 1] = BACK_COLOR[1] / 255.0
    rgba[..., 2] = BACK_COLOR[2] / 255.0
    rgba[..., 3] = a
    img = bpy.data.images.new("QuestBackdrop", BACK_W, BACK_H, alpha=True, float_buffer=False)
    img.colorspace_settings.name = "sRGB"
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def run(repo):
    scene = _scene()
    _lozenge(scene)
    _half(scene, 1.0)
    _half(scene, -1.0)
    divider = os.path.abspath(os.path.join(repo, OUT_DIVIDER))
    backdrop = os.path.abspath(os.path.join(repo, OUT_BACKDROP))
    os.makedirs(os.path.dirname(divider), exist_ok=True)
    _render_divider(scene, divider)
    _write_backdrop(backdrop)
    return {"divider": divider, "backdrop": backdrop, "objects": len(scene.objects)}
