"""
Pickpocket HUD sprites (spec-pickpocket-core), in the quest banner's vocabulary (make_quest_banner_sprites.py):
round-bevelled tapered curves, end curls, lozenges; orthographic top render, Workbench STUDIO light, transparent film,
warm near-white so Unity tints each sprite (Image.color) per state.

UI_EyeOpen.png   (256x160): almond outline with corner curls, iris ring, lozenge pupil  -> witness eye, seen
UI_EyeClosed.png (256x160): shut lid (lower arc) with three lashes, same corner curls  -> witness eye, unseen
UI_ReachTrack.png (1024x96): two thin parallel rules with an end curl at each side; the meter fill runs between the
                             rules (inner span x 52..972 px, y ~41..55 px from the top)
UI_ReachNotch.png (64x64):   small lozenge, outline + raised core  -> one per pocket layer on the track

Runs in its own scene, so whatever is open in Blender is left alone:
    exec(open("Tools/Blender/make_pickpocket_sprites.py").read()); result = run(REPO)
or  blender -b --factory-startup --python-expr "exec(open('Tools/Blender/make_pickpocket_sprites.py').read()); run('.')"
"""
import math
import os

import bpy

OUT_DIR = "Assets/_Game/Art/UI/Sprites"
COLOR = (0.93, 0.88, 0.78)       # warm near-white, tinted in Unity (same as the quest divider)
SCENE = "PickpocketSprites"


def _clear_scene():
    old = bpy.data.scenes.get(SCENE)
    if old is None:
        return
    for ob in list(old.objects):
        data = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if data is not None and data.users == 0:
            for coll in (bpy.data.curves, bpy.data.meshes, bpy.data.cameras):
                if data.name in coll and coll[data.name] == data:
                    coll.remove(data)
                    break
    bpy.data.scenes.remove(old)


def _new_scene():
    _clear_scene()
    return bpy.data.scenes.new(SCENE)


def _lerp(a, b, t):
    return a + (b - a) * t


def _poly_curve(scene, name, points, radii, cyclic=False):
    """Poly spline through (x, y) points; radii scale the round bevel per point (taper). 1 unit = 1 px."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = 1.0
    cu.bevel_resolution = 6
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for p, (x, y), r in zip(sp.points, points, radii):
        p.co = (x, y, 0.0, 1.0)
        p.radius = r
    sp.use_cyclic_u = cyclic
    ob = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(ob)
    return ob


def _sphere(scene, name, x, y, r):
    import bmesh
    me = bpy.data.meshes.new(name)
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


def _spiral(scene, name, cx, cy, a0, turns, r0, r1, w0, w1, ccw=True, n=70):
    pts, rad = [], []
    sign = 1.0 if ccw else -1.0
    for i in range(n):
        t = i / (n - 1)
        a = math.radians(a0) + sign * t * turns * 2.0 * math.pi
        r = _lerp(r0, r1, t)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
        rad.append(_lerp(w0, w1, t))
    _poly_curve(scene, name, pts, rad)
    return pts[-1]


def _lozenge(scene, name, hw, hh, width, core_scale=0.48, lift=3.0):
    outline = [(hw, 0), (0, hh), (-hw, 0), (0, -hh)]
    pts, rad = [], []
    for k in range(4):
        (ax, ay), (bx, by) = outline[k], outline[(k + 1) % 4]
        for i in range(12):
            t = i / 12
            pts.append((_lerp(ax, bx, t), _lerp(ay, by, t)))
            rad.append(width)
    _poly_curve(scene, name, pts, rad, cyclic=True)
    me = bpy.data.meshes.new(name + "Core")
    cw, ch = hw * core_scale, hh * core_scale
    me.from_pydata([(0, 0, lift), (cw, 0, 0), (0, ch, 0), (-cw, 0, 0), (0, -ch, 0)], [],
                   [(0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1)])
    core = bpy.data.objects.new(name + "Core", me)
    scene.collection.objects.link(core)


def _arc(scene, name, x0, x1, sag, w_end, w_mid, n=48):
    """Lid arc from (x0, 0) to (x1, 0) bulging by `sag` (sine profile), thicker in the middle."""
    pts, rad = [], []
    for i in range(n):
        t = i / (n - 1)
        pts.append((_lerp(x0, x1, t), sag * math.sin(t * math.pi)))
        rad.append(_lerp(w_end, w_mid, math.sin(t * math.pi)))
    _poly_curve(scene, name, pts, rad)


def _corner_curls(scene, half_w):
    # Small curl out of each eye corner, like the divider's end curls (right: ccw, left mirrored).
    for s, tag in ((1.0, "R"), (-1.0, "L")):
        # Starts on the eye corner (half_w, 0), heads down and outward, winds in.
        end = _spiral(scene, f"EyeCurl_{tag}", s * (half_w + 12.0), 0.0, 180.0 if s > 0 else 0.0, 1.15, 13.0, 4.0,
                      4.5, 3.2, ccw=(s > 0))
        _sphere(scene, f"EyeCurlEnd_{tag}", end[0], end[1], 5.5)


def _render(scene, path, w, h):
    cam_data = bpy.data.cameras.new("PickpocketCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = float(max(w, h))
    cam_data.clip_end = 2000.0
    cam = bpy.data.objects.new("PickpocketCam", cam_data)
    cam.location = (0.0, 0.0, 500.0)
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x, scene.render.resolution_y = w, h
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


EYE_W, EYE_H = 256, 160
EYE_HALF = 88.0


def _eye_open(path):
    scene = _new_scene()
    _arc(scene, "LidTop", -EYE_HALF, EYE_HALF, 46.0, 4.5, 9.0)
    _arc(scene, "LidBottom", -EYE_HALF, EYE_HALF, -38.0, 4.5, 7.5)
    ring = [(28.0 * math.cos(a), 28.0 * math.sin(a)) for a in (i / 48 * 2 * math.pi for i in range(48))]
    _poly_curve(scene, "Iris", ring, [5.5] * len(ring), cyclic=True)
    _lozenge(scene, "Pupil", 13.0, 18.0, 3.5, core_scale=0.75, lift=4.0)
    _corner_curls(scene, EYE_HALF)
    _render(scene, path, EYE_W, EYE_H)
    _clear_scene()


def _eye_closed(path):
    scene = _new_scene()
    _arc(scene, "LidShut", -EYE_HALF, EYE_HALF, -26.0, 4.5, 9.0)
    for i, x in enumerate((-42.0, 0.0, 42.0)):
        y = -26.0 * math.sin((x + EYE_HALF) / (2 * EYE_HALF) * math.pi)
        lean = x * 0.18
        _poly_curve(scene, f"Lash{i}", [(x, y - 6.0), (x + lean, y - 26.0)], [5.0, 2.8])
    _corner_curls(scene, EYE_HALF)
    _render(scene, path, EYE_W, EYE_H)
    _clear_scene()


TRACK_W, TRACK_H = 1024, 96
TRACK_HALF = 460.0   # rules span x -460..460 (render px 52..972)
TRACK_GAP = 11.0     # rules at y +-11 (render rows 37 / 59); the fill runs between them


def _track(path):
    scene = _new_scene()
    for tag, y in (("Top", TRACK_GAP), ("Bottom", -TRACK_GAP)):
        n = 40
        pts = [(_lerp(-TRACK_HALF, TRACK_HALF, i / (n - 1)), y) for i in range(n)]
        _poly_curve(scene, f"Rule{tag}", pts, [3.4] * n)
    for s, tag in ((1.0, "R"), (-1.0, "L")):
        # The bottom rule turns down and back into a curl past each end; a dot caps the top rule.
        end = _spiral(scene, f"TrackCurl_{tag}", s * (TRACK_HALF + 16.0), -TRACK_GAP, 90.0,
                      1.3, 17.0, 4.5, 3.4, 3.0, ccw=(s < 0))
        _sphere(scene, f"TrackCurlEnd_{tag}", end[0], end[1], 5.0)
        _sphere(scene, f"TrackDot_{tag}", s * (TRACK_HALF + 9.0), TRACK_GAP, 5.5)
    _render(scene, path, TRACK_W, TRACK_H)
    _clear_scene()


def _notch(path):
    scene = _new_scene()
    _lozenge(scene, "Notch", 23.0, 28.0, 5.0, core_scale=0.55)
    _render(scene, path, 64, 64)
    _clear_scene()


def run(repo):
    out = os.path.abspath(os.path.join(repo, OUT_DIR))
    os.makedirs(out, exist_ok=True)
    paths = {
        "eye_open": os.path.join(out, "UI_EyeOpen.png"),
        "eye_closed": os.path.join(out, "UI_EyeClosed.png"),
        "track": os.path.join(out, "UI_ReachTrack.png"),
        "notch": os.path.join(out, "UI_ReachNotch.png"),
    }
    _eye_open(paths["eye_open"])
    _eye_closed(paths["eye_closed"])
    _track(paths["track"])
    _notch(paths["notch"])
    return paths
