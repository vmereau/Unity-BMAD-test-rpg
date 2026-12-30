"""Builds the farm animals (ox, calf) from the Tripo model: size, decimation, skeleton, weights and every clip.

    E:/Blender/blender.exe -b --factory-startup -P Tools/Blender/make_ox.py -- [ox|calf|all]

Reads  Assets/_Game/Art/Characters/Monsters/Ox/Source~/ox_tripo.glb (facing -Y, 1 unit long)
Writes Assets/_Game/Art/Characters/Monsters/Ox/<Name>.fbx (mesh, rig and clips) and Source~/<name>.blend

Tripo's own rig is not used: it named the tail as a leg, so its walk preset moved the tail and crumpled a hoof.
Joints below are in the source's space with the ground at 0; `Shape` sizes them with the mesh, so clips fit both animals.
"""
import bpy, math, os, sys, random
import numpy as np
from mathutils import Vector, Matrix, Euler, Quaternion

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, 'Assets', '_Game', 'Art', 'Characters', 'Monsters', 'Ox')
SRC = os.path.join(ART, 'Source~')
FPS = 30
WALK_SECONDS, WALK_SPEED, WALK_DUTY = 1.6, 0.62, 0.66   # ox, m/s; the calf's is printed at the end

# name: (parent, head, tail)
J = {
    'Root':  (None, (0, .10, 0), (0, .10, .10)),
    'Body':  ('Root', (0, .12, .48), (0, .12, .58)),
    'Hips':  ('Body', (0, .34, .50), (0, .15, .50)),
    'Spine': ('Hips', (0, .15, .50), (0, -.03, .49)),
    'Chest': ('Spine', (0, -.03, .49), (0, -.19, .50)),
    'Neck0': ('Chest', (0, -.19, .50), (.008, -.27, .515)),
    'Neck1': ('Neck0', (.008, -.27, .515), (.018, -.335, .54)),
    'Head':  ('Neck1', (.018, -.335, .54), (.06, -.47, .47)),
    'Jaw':   ('Head', (.035, -.37, .485), (.072, -.475, .425)),
    'EarL':  ('Head', (.066, -.325, .553), (.155, -.293, .570)),
    'EarR':  ('Head', (-.028, -.362, .572), (-.108, -.414, .583)),
    'Tail0': ('Hips', (0, .445, .60), (-.006, .478, .52)),
    'Tail1': ('Tail0', (-.006, .478, .52), (-.01, .479, .40)),
    'Tail2': ('Tail1', (-.01, .479, .40), (-.01, .477, .28)),
    'Tail3': ('Tail2', (-.01, .477, .28), (-.01, .475, .15)),
    'ScapulaL': ('Chest', (.035, -.115, .52), (.062, -.150, .40)),
    'UpperArmL': ('ScapulaL', (.062, -.150, .40), (.056, -.082, .305)),
    'ForearmL': ('UpperArmL', (.056, -.082, .305), (.050, -.090, .168)),
    'CannonFL': ('ForearmL', (.050, -.090, .168), (.054, -.082, .062)),
    'HoofFL': ('CannonFL', (.054, -.082, .062), (.060, -.112, .008)),
    'ScapulaR': ('Chest', (-.045, -.115, .52), (-.076, -.158, .40)),
    'UpperArmR': ('ScapulaR', (-.076, -.158, .40), (-.074, -.088, .302)),
    'ForearmR': ('UpperArmR', (-.074, -.088, .302), (-.064, -.106, .166)),
    'CannonFR': ('ForearmR', (-.064, -.106, .166), (-.060, -.104, .062)),
    'HoofFR': ('CannonFR', (-.060, -.104, .062), (-.056, -.130, .008)),
    'ThighL': ('Hips', (.060, .365, .50), (.068, .345, .345)),
    'ShinL':  ('ThighL', (.068, .345, .345), (.054, .428, .213)),
    'CannonHL': ('ShinL', (.054, .428, .213), (.057, .430, .068)),
    'HoofHL': ('CannonHL', (.057, .430, .068), (.061, .405, .008)),
    'ThighR': ('Hips', (-.066, .355, .50), (-.076, .325, .345)),
    'ShinR':  ('ThighR', (-.076, .325, .345), (-.057, .393, .205)),
    'CannonHR': ('ShinR', (-.057, .393, .205), (-.061, .361, .068)),
    'HoofHR': ('CannonHR', (-.061, .361, .068), (-.061, .335, .008)),
}
LEGS = {'FL': ('ScapulaL', 'UpperArmL', 'ForearmL', 'CannonFL', 'HoofFL'), 'FR': ('ScapulaR', 'UpperArmR', 'ForearmR', 'CannonFR', 'HoofFR'),
        'HL': (None, 'ThighL', 'ShinL', 'CannonHL', 'HoofHL'), 'HR': (None, 'ThighR', 'ShinR', 'CannonHR', 'HoofHR')}
WALK_PHASE = {'HL': 0.0, 'FL': .25, 'HR': .5, 'FR': .75}   # a cow's lateral four-beat walk


class Shape:
    """Sizes the source (mesh and joints alike). The calf is all legs and head: shallower, shorter, no horns yet."""
    def __init__(self, name):
        self.name = name
        self.calf = name == 'Calf'
        self.scale = 1.24 if self.calf else 2.15
        self.tris = 7000 if self.calf else 12000
        self.walk_seconds = 1.2 if self.calf else WALK_SECONDS   # shorter legs, quicker steps

    def __call__(self, p):
        x, y, z = p
        if self.calf:
            hinge = Vector((.015, -.31, .53))
            t = min(1, max(0, (-.27 - y) / .06))            # the head grows round the poll
            k = 1 + .28 * t
            x, y, z = hinge.x + (x - hinge.x) * k, hinge.y + (y - hinge.y) * k, hinge.z + (z - hinge.z) * k
            z = z * 1.16 if z < .30 else .348 + (z - .30) * .80
            y *= .90
            x *= .88 if abs(y) < .42 else .92
        return Vector((x, y, z)) * self.scale


def build(shape):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, 'ox_tripo.glb'))
    ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    ob.parent = None
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in bpy.data.objects if o != ob]: bpy.data.objects.remove(o)
    me = ob.data
    ob.name = me.name = shape.name
    low = min(v.co.z for v in me.vertices)
    for v in me.vertices: v.co.z -= low
    if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.object.mode_set(mode='OBJECT')
    if shape.calf: bud_horns(ob)
    for v in me.vertices: v.co = shape(v.co)
    m = ob.modifiers.new('d', 'DECIMATE')
    m.ratio = shape.tris / sum(len(p.vertices) - 2 for p in me.polygons)
    bpy.ops.object.modifier_apply(modifier='d')
    me.shade_smooth()
    save_textures(me)
    arm = rig(ob, shape)
    return ob, arm


def bud_horns(ob):
    """Presses the horns down to buds (found by colour once: the pale vertices on top of the head)."""
    me = ob.data
    co = np.array([v.co for v in me.vertices])
    for base, tip in (((.074, -.331, .609), (.170, -.331, .625)), ((-.006, -.374, .609), (-.066, -.450, .634))):
        base, tip = np.array(base), np.array(tip)
        axis = tip - base; axis /= np.linalg.norm(axis)
        t = (co - base) @ axis
        far = np.linalg.norm(co - base - np.outer(t, axis), axis=1)
        mask = (t > 0) & (far < .034 + t * .6) & (co[:, 2] > .588)   # they curve: wider towards the tip
        print('horn', mask.sum(), 'reach', round(t[mask].max(), 3))
        for i in np.where(mask)[0]:
            me.vertices[i].co = Vector(base + axis * min(t[i] * .1, .008) + (co[i] - base - axis * t[i]) * .7)


def save_textures(me):
    """Base colour (ox: as generated; cow and calf: a lighter, redder hide) and normal map."""
    out = os.path.join(ART, 'Textures')
    os.makedirs(out, exist_ok=True)
    for n in me.materials[0].node_tree.nodes:
        if n.type != 'TEX_IMAGE' or not n.image: continue
        kind = n.image.name.split('_')[0]
        if kind == 'NormalGL': write(n.image, None, os.path.join(out, 'Ox_Normal.png'))
        if kind == 'Color':
            write(n.image, None, os.path.join(out, 'Ox_BaseColor.png'))
            write(n.image, red_hide, os.path.join(out, 'Cow_BaseColor.png'))


def red_hide(c):
    """Dark hide to red-brown; horn, hoof and halter (already pale) keep their colour."""
    lum = c.mean(1)
    k = np.clip((.36 - lum) / .12, 0, 1)[:, None]
    red = np.stack([lum * 1.45 + .045, lum * .93 + .022, lum * .66 + .014], 1)
    return c * (1 - k) + red * k


def write(img, change, path):
    px = np.empty(img.size[0] * img.size[1] * 4, 'f4'); img.pixels.foreach_get(px); px = px.reshape(-1, 4)
    if change: px[:, :3] = np.clip(change(px[:, :3]), 0, 1)
    px[:, 3] = 1
    new = bpy.data.images.new('out', *img.size, alpha=False)
    new.colorspace_settings.name = img.colorspace_settings.name
    new.pixels.foreach_set(px.ravel()); new.filepath_raw = path; new.file_format = 'PNG'; new.save()
    bpy.data.images.remove(new)


def rig(ob, shape):
    data = bpy.data.armatures.new('Rig'); arm = bpy.data.objects.new('Rig', data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (p, h, t) in J.items():
        b = data.edit_bones.new(n); b.head = shape(h); b.tail = shape(t)
        if p: b.parent = data.edit_bones[p]
        # One local X (the animal's right to left) for every bone: a positive X turn is the same way everywhere
        b.align_roll(Vector((0, 0, 1)) if abs((b.tail - b.head).normalized().z) < .8 else Vector((0, 1, 0)))
        b.use_deform = n not in ('Root', 'Body')
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    bare = [v.index for v in ob.data.vertices if sum(g.weight for g in v.groups) < .01]
    print('verts', len(ob.data.vertices), 'without weight', len(bare))
    fix_weights(ob, arm, bare)
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    return arm


def fix_weights(ob, arm, bare):
    """Bones heat missed: nearest bone. Horns and halter move with the head, never with an ear or the jaw's far side."""
    segs = [(b.name, b.head_local, b.tail_local) for b in arm.data.bones if b.use_deform]
    def near(p, names=None):
        best = None
        for n, a, c in segs:
            if names and n not in names: continue
            d = c - a; t = max(0, min(1, (p - a).dot(d) / d.length_squared)); e = (p - a - d * t).length
            if best is None or e < best[0]: best = (e, n)
        return best[1]
    for i in bare: ob.vertex_groups[near(ob.data.vertices[i].co)].add([i], 1, 'REPLACE')


# ---- posing ---------------------------------------------------------------------------------------------------------

class Poser:
    """Keys the animal in its own space: body bones turned about the animal's axes, hooves held by IK where they are put."""
    def __init__(self, arm, shape):
        self.arm, self.shape, self.pb = arm, shape, arm.pose.bones
        self.unit = shape.scale / 2.15 * (1.12 if shape.calf else 1)
        self.rest = {n: arm.data.bones[n].matrix_local.copy() for n in J}
        self.targets = {}
        for leg, chain in LEGS.items():
            e = bpy.data.objects.new('T_' + leg, None); bpy.context.scene.collection.objects.link(e)
            hoof = self.rest[chain[4]]; e.matrix_world = hoof.copy()
            ik = self.pb[chain[3]].constraints.new('IK'); ik.target = e; ik.chain_count = 3; ik.iterations = 200; ik.name = 'ik'
            cr = self.pb[chain[4]].constraints.new('COPY_ROTATION'); cr.target = e; cr.name = 'cr'
            self.targets[leg] = (e, hoof.copy())
        for b in self.pb: b.rotation_mode = 'QUATERNION'

    def reset(self):
        for b in self.pb: b.location = (0, 0, 0); b.rotation_quaternion = (1, 0, 0, 0)
        for e, home in self.targets.values(): e.matrix_world = home.copy()

    def turn(self, bone, pitch=0, yaw=0, roll=0):
        """Degrees about the animal's axes. pitch + = nose down, yaw + = to its left, roll + = onto its right side."""
        r = self.rest[bone].to_quaternion()
        q = Euler((math.radians(pitch), math.radians(-roll), math.radians(yaw)), 'YXZ').to_quaternion()
        self.pb[bone].rotation_quaternion = self.pb[bone].rotation_quaternion @ (r.inverted() @ q @ r)

    def move(self, bone, x=0, y=0, z=0):
        """Metres on the ox (smaller on the calf). y + = backwards."""
        self.pb[bone].location = self.rest[bone].to_quaternion().inverted() @ (Vector((x, y, z)) * self.unit)

    def foot(self, leg, x=0, y=0, z=0, pitch=0):
        e, home = self.targets[leg]
        q = Quaternion((1, 0, 0), math.radians(pitch))
        m = q.to_matrix().to_4x4() @ home.to_3x3().to_4x4()
        m.translation = home.translation + Vector((x, y, z)) * self.unit
        e.matrix_world = m

    def ik(self, on):
        for chain in LEGS.values():
            self.pb[chain[3]].constraints['ik'].influence = on; self.pb[chain[4]].constraints['cr'].influence = on


def smooth(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def wave(t, cycles=1, at=0): return math.sin(2 * math.pi * (t * cycles + at))
def pulse(t, at, width): d = abs(t - at) / width; return smooth(1 - d) if d < 1 else 0
def lerp(a, b, k): return a + (b - a) * k


def life(p, t, seconds, amount=1, swish=((.30, 1),)):
    """Breathing, tail, ears. t 0..1 over a clip of whole cycles, so a loop closes."""
    breaths = max(1, round(seconds / 3.2))
    b = wave(t, breaths)
    p.turn('Chest', pitch=.5 * b * amount); p.turn('Neck0', pitch=-.8 * b * amount)
    p.move('Body', z=.004 * b * amount)
    side = sum(s * pulse(t, at, .55 / seconds) - .8 * s * pulse(t, at + .75 / seconds, .5 / seconds) for at, s in swish)
    idle = .12 * wave(t, 1, .2)
    for i, bone in enumerate(('Tail0', 'Tail1', 'Tail2', 'Tail3')): p.turn(bone, yaw=0, roll=(side + idle) * (12 + 9 * i))
    p.turn('EarL', yaw=14 * pulse(t, .22, .12 / seconds * 2) + 10 * pulse(t, .71, .2 / seconds))
    p.turn('EarR', yaw=-16 * pulse(t, .48, .12 / seconds * 2))


def graze_pose(p, k):
    """k 0..1: the muzzle to the grass. The neck is short, so the withers sink and the forelegs part."""
    p.move('Body', z=-.10 * k, y=-.03 * k); p.turn('Body', pitch=9 * k)
    p.turn('Hips', pitch=-1 * k); p.turn('Chest', pitch=7 * k)
    p.turn('Neck0', pitch=42 * k, yaw=-2 * k); p.turn('Neck1', pitch=12 * k, yaw=-2 * k); p.turn('Head', pitch=-14 * k)
    p.pb['Neck0'].location = p.pb['Neck0'].location + Vector((0, .15 * k * p.unit, 0))
    p.pb['Neck1'].location = p.pb['Neck1'].location + Vector((0, .15 * k * p.unit, 0))
    p.foot('FL', y=-.13 * k); p.foot('FR', y=.10 * k)


def manger_pose(p, k):
    """k 0..1: the muzzle forward into the hay of the byre's manger (rim 0.85 m, hay to 0.95 m: it is already at that height)."""
    p.move('Body', y=-.07 * k, z=-.02 * k)
    p.turn('Neck0', pitch=9 * k); p.turn('Neck1', pitch=2 * k); p.turn('Head', pitch=-6 * k)
    p.pb['Neck0'].location = p.pb['Neck0'].location + Vector((0, .08 * k * p.unit, 0))
    p.pb['Neck1'].location = p.pb['Neck1'].location + Vector((0, .07 * k * p.unit, 0))


def chew(p, t, cycles, amount=1):
    c = .5 - .5 * math.cos(2 * math.pi * t * cycles)
    p.turn('Jaw', pitch=5 * c * amount, yaw=2.5 * wave(t, cycles, .25) * amount)
    p.turn('Head', yaw=.7 * wave(t, cycles) * amount)


def eat(p, t, pose):
    """Four seconds: chews, tears a mouthful (a tug up and aside), chews again."""
    pose(p, 1)
    life(p, t, 4, .7, ((.62, .9),))
    chew(p, t, 5)
    tug = pulse(t, .18, .07) + .8 * pulse(t, .55, .07)
    p.turn('Neck1', pitch=-5 * tug, yaw=4 * pulse(t, .18, .09) - 4 * pulse(t, .55, .09)); p.turn('Head', pitch=-5 * tug)
    p.turn('Neck0', yaw=4 * wave(t))


def c_idle(p, t):
    life(p, t, 5, 1, ((.35, 1), (.8, -.7)))
    p.move('Body', x=.012 * wave(t), z=.004 * wave(t, 2))
    p.turn('Neck0', yaw=2.0 * wave(t, 1, .1), pitch=1.0 * wave(t, 1, .3)); p.turn('Head', yaw=2.5 * wave(t, 1, .05))
    chew(p, t, 6, .55)


def c_look(p, t):
    up = 1 - pulse(t, 0, .10) - pulse(t, 1, .10)
    life(p, t, 5, .8, ((.5, .8),))
    side = lerp(0, 1, smooth((t - .08) / .16)) - 2 * smooth((t - .45) / .20) + smooth((t - .82) / .16)
    p.turn('Neck0', pitch=-10 * up, yaw=13 * side); p.turn('Neck1', pitch=-4 * up, yaw=15 * side)
    p.turn('Head', pitch=10 * up, yaw=13 * side, roll=3 * side); p.turn('Chest', yaw=2 * side)
    p.turn('EarL', yaw=-12 * up); p.turn('EarR', yaw=12 * up)


def c_walk(p, t):
    stride = WALK_SPEED * WALK_SECONDS * WALK_DUTY
    neutral = {'FL': .0, 'FR': .02, 'HL': -.075, 'HR': .075}   # the source stands with one hind leg back
    for leg, at in WALK_PHASE.items():
        ph = (t - at) % 1
        front = leg[0] == 'F'
        if ph < WALK_DUTY:
            k = ph / WALK_DUTY
            y, z, pitch = lerp(-.5, .5, k) * stride, 0, 32 * smooth((k - .84) / .16)
            z = .035 * smooth((k - .84) / .16)
        else:
            k = (ph - WALK_DUTY) / (1 - WALK_DUTY)
            y = lerp(.5, -.5, smooth(k * .96 + .02)) * stride
            z = .035 * (1 - smooth(k / .3)) + (.15 if front else .11) * math.sin(math.pi * min(1, k * 1.04)) ** 1.2
            pitch = lerp(32, 55, smooth(k / .35)) * (1 - smooth((k - .35) / .5)) - 7 * pulse(k, .92, .1)
        p.foot(leg, y=y + neutral[leg], z=z, pitch=pitch)
    p.move('Body', z=-.03 + .010 * wave(t, 2, .1), x=.014 * wave(t, 1, .12))
    p.turn('Body', roll=1.2 * wave(t, 1, .15), yaw=.8 * wave(t, 1, .3))
    p.turn('Hips', yaw=1.5 * wave(t, 1, .05)); p.turn('Spine', yaw=-1.5 * wave(t, 1, .05)); p.turn('Chest', roll=-1 * wave(t, 1, .4))
    p.turn('Neck0', pitch=2 + 2.5 * wave(t, 2, .35)); p.turn('Neck1', pitch=1.5 * wave(t, 2, .30)); p.turn('Head', pitch=-1.5 * wave(t, 2, .25))
    for i, b in enumerate(('Tail0', 'Tail1', 'Tail2', 'Tail3')): p.turn(b, roll=(4 + 2 * i) * wave(t, 1, -.08 * i))


def c_hit(p, t):
    """A blow: the back drops, the head is thrown up and away, then it settles."""
    k = smooth(t / .14) * (1 - smooth((t - .22) / .7)); late = smooth(t / .3) * (1 - smooth((t - .4) / .6))
    p.move('Body', z=-.065 * k, y=.05 * k, x=-.03 * k); p.turn('Body', pitch=-2 * k, roll=3 * k)
    p.turn('Hips', yaw=5 * k); p.turn('Chest', yaw=-5 * k, pitch=-2 * k)
    p.turn('Neck0', pitch=-13 * k, yaw=-9 * k); p.turn('Neck1', pitch=-9 * k, yaw=-9 * late); p.turn('Head', pitch=7 * k, yaw=-8 * late, roll=6 * k)
    p.turn('Jaw', pitch=13 * k); p.turn('EarL', yaw=-22 * k); p.turn('EarR', yaw=22 * k)
    for i, b in enumerate(('Tail0', 'Tail1', 'Tail2', 'Tail3')): p.turn(b, roll=(10 + 5 * i) * late, pitch=-6 * k)


def c_death(p, t):
    """The forelegs fold, it goes down on its chest, rolls onto its right side and lies still."""
    p.ik(0)
    s = t * DEATH_SECONDS
    knees = smooth(s / .60); down = smooth((s - .35) / .55); roll = smooth((s - .75) / .75); rest = smooth((s - 1.25) / .75)
    bounce = pulse(s, 1.62, .16)
    fold = lerp(1, .35, rest)
    p.turn('Body', pitch=20 * knees * (1 - down) + 1.5 * bounce, roll=84 * roll)
    for side, sg in (('L', 1), ('R', -1)):
        top = side == 'L'
        p.turn('UpperArm' + side, pitch=lerp(-38 * knees, -18 if top else -30, rest)); p.turn('Forearm' + side, pitch=lerp(100 * knees, 30 if top else 48, rest))
        p.turn('CannonF' + side, pitch=lerp(35 * knees, 14, rest)); p.turn('HoofF' + side, pitch=lerp(30 * knees, 18, rest))
        p.turn('Thigh' + side, pitch=lerp(-52 * down, -12 if top else -26, rest)); p.turn('Shin' + side, pitch=lerp(72 * down, 14 if top else 30, rest))
        p.turn('CannonH' + side, pitch=lerp(-46 * down, -8 if top else -14, rest)); p.turn('HoofH' + side, pitch=lerp(26 * down, 14, rest))
    p.turn('Chest', pitch=5 * down * (1 - rest)); p.turn('Spine', yaw=-3 * roll)
    p.turn('Neck0', pitch=lerp(16 * knees, 6, roll), yaw=-5 * roll + 8 * pulse(s, .95, .4)); p.turn('Neck1', pitch=lerp(12 * knees, 2, roll), yaw=-3 * roll)
    p.turn('Head', pitch=lerp(-12 * knees, 6, roll), yaw=2 * roll + 5 * bounce); p.turn('Jaw', pitch=7 * rest)
    for i, b in enumerate(('Tail0', 'Tail1', 'Tail2', 'Tail3')): p.turn(b, roll=-(3 + 1.5 * i) * roll, pitch=-(4 + 3 * i) * roll)


DEATH_SECONDS = 2.1
CLIPS = {   # name: (seconds, loop, function of 0..1)
    'idle': (5, True, c_idle), 'walk': (WALK_SECONDS, True, c_walk), 'look': (5, True, c_look),
    'grazeDown': (1.4, False, lambda p, t: down_from_idle(p, t, graze_pose)), 'graze': (4, True, lambda p, t: eat(p, t, graze_pose)),
    'grazeUp': (1.4, False, lambda p, t: down_from_idle(p, 1 - t, graze_pose)),
    'mangerDown': (1.1, False, lambda p, t: down_from_idle(p, t, manger_pose)), 'manger': (4, True, lambda p, t: eat(p, t, manger_pose)),
    'mangerUp': (1.1, False, lambda p, t: down_from_idle(p, 1 - t, manger_pose)),
    'hit': (.9, False, c_hit), 'death': (DEATH_SECONDS, False, c_death)}


def down_from_idle(p, t, pose):
    """From the first frame of idle to the first frame of the eating loop, or back."""
    k = smooth(t)
    pose(p, k)
    p.turn('Neck0', pitch=-4 * pulse(t, .12, .12))


def animate(ob, arm, shape):
    p = Poser(arm, shape)
    sc = bpy.context.scene
    names = [b.name for b in arm.pose.bones]
    arm.animation_data_create()
    for name, (seconds, loop, fn) in CLIPS.items():
        if shape.calf and name.startswith('manger'): continue   # the calves live in the paddock
        if name == 'walk': seconds = shape.walk_seconds
        n = round(seconds * FPS)
        poses = []
        arm.animation_data.action = None   # or the last clip still poses the first frame
        for f in range(n + 1):
            p.reset(); p.ik(1); fn(p, f / n)
            bpy.context.view_layer.update()
            if name == 'death': settle(ob, p, smooth((f / n * DEATH_SECONDS - .75) / .75))
            poses.append({b: arm.pose.bones[b].matrix.copy() for b in names})
        p.reset(); p.ik(0)
        act = bpy.data.actions.new(name); act.use_fake_user = True
        arm.animation_data.action = act
        last = {}
        for f, pose in enumerate(poses):
            for b in names:
                pb = arm.pose.bones[b]; bone = pb.bone
                local = bone.convert_local_to_pose(pose[b], bone.matrix_local, parent_matrix=pose[bone.parent.name] if bone.parent else Matrix(),
                                                   parent_matrix_local=bone.parent.matrix_local if bone.parent else Matrix(), invert=True)
                q = local.to_quaternion()
                if b in last and last[b].dot(q) < 0: q.negate()
                last[b] = q
                pb.rotation_quaternion = q; pb.location = local.to_translation()
                pb.keyframe_insert('rotation_quaternion', frame=f, group=b)
                if b in ('Body', 'Neck0', 'Neck1'): pb.keyframe_insert('location', frame=f, group=b)
        act.use_frame_range = True; act.frame_start, act.frame_end = 0, n; act.use_cyclic = loop
        i = min(ob.data.vertices, key=lambda v: v.co.y).index
        bpy.context.scene.frame_set(n // 2); ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        if name == 'death':
            bpy.context.scene.frame_set(n); co, part = posed(ob)
            print('LYING', {k: round(float(co[part == k, 2].min()), 2) for k in ('trunk', 'neck', 'head', 'legs', 'tail')})
        print('CLIP', name, n, 'muzzle at the middle: height', round(ev.data.vertices[i].co.z, 2), 'reach', round(-ev.data.vertices[i].co.y, 2))
    for chain in LEGS.values():
        for b in (chain[3], chain[4]):
            for c in list(arm.pose.bones[b].constraints): arm.pose.bones[b].constraints.remove(c)
    for e, _ in p.targets.values(): bpy.data.objects.remove(e)
    arm.animation_data.action = None


def settle(ob, p, lying):
    """Puts the lowest point on the ground; lying (0..1), the trunk's: a horn or an ear touching first would hold the body in the air."""
    co, part = posed(ob)
    low = lerp(np.percentile(co[:, 2], .4), np.percentile(co[part == 'trunk', 2], 3), lying)
    b = p.pb['Body']; b.location = b.location + p.rest['Body'].to_quaternion().inverted() @ Vector((0, 0, -float(low)))
    bpy.context.view_layer.update()


def posed(ob):
    """Vertices as posed now, and the part each belongs to by its main bone."""
    names = {g.index: g.name for g in ob.vertex_groups}
    def part(v):
        n = names[max(v.groups, key=lambda g: g.weight).group]
        return 'trunk' if n in ('Hips', 'Spine', 'Chest') else 'head' if n in ('Head', 'Jaw', 'EarL', 'EarR') else 'neck' if n[:4] == 'Neck' else 'tail' if n[:4] == 'Tail' else 'legs'
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh()
    co = np.empty(len(m.vertices) * 3, 'f4'); m.vertices.foreach_get('co', co); ev.to_mesh_clear()
    return co.reshape(-1, 3), np.array([part(v) for v in ob.data.vertices])


def export(ob, arm, shape):
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(bpy.app.tempdir if '--draft' in sys.argv else SRC, shape.name.lower() + '.blend'), compress=True)
    for a in bpy.data.actions: a.name = a.name
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); arm.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, shape.name + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', use_armature_deform_only=False, add_leaf_bones=False, mesh_smooth_type='FACE', use_tspace=False,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, path_mode='STRIP')
    zs = [v.co.z for v in ob.data.vertices if -.22 < v.co.y / shape.scale < -.10]
    print('DONE', shape.name, 'tris', sum(len(f.vertices) - 2 for f in ob.data.polygons), 'withers', round(max(zs), 2), 'size', [round(d, 2) for d in ob.dimensions],
          'walk speed', round(WALK_SPEED * WALK_SECONDS / shape.walk_seconds * shape.scale / 2.15 * (1.12 if shape.calf else 1), 3))


which = (sys.argv[sys.argv.index('--') + 1:] or ['all'])[0] if '--' in sys.argv else 'all'
for name in ('Ox', 'Calf'):
    if which in ('all', name.lower()):
        s = Shape(name)
        o, a = build(s)
        animate(o, a, s)
        export(o, a, s)
