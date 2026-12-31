"""Builds the mountain hare from its Tripo model: size, skeleton, weights and every clip. Uses the ox's script as a library.

    E:/Blender/blender.exe -b --factory-startup -P Tools/Blender/make_hare.py -- [--draft <folder for pictures>]

Reads  Assets/_Game/Art/Characters/Monsters/Hare/Source~/hare_tripo.glb (facing +Y, 1 unit high)
Writes Assets/_Game/Art/Characters/Monsters/Hare/Hare.fbx (mesh, rig and clips), its texture and Source~/hare.blend

Joints are in the source's space turned to face -Y. A hind foot lies flat when the hare sits, so a leg is solved to its heel
(wrist in front) and the foot is turned on its own.
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix, Quaternion

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
sys.argv = ['make_hare', '--', 'none']                      # the ox's script builds nothing for this name
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_ox as ox
from make_ox import smooth, wave, pulse, lerp

ox.ART = os.path.join(ox.ROOT, 'Assets', '_Game', 'Art', 'Characters', 'Monsters', 'Hare')
ox.SRC = os.path.join(ox.ART, 'Source~')
SCALE = .60                                                 # 0.40 m at the back, 0.60 m to the ear tips
K = 2.15                                                    # ox.Poser's metres are 1 / 2.15 of the source's units

ox.J.clear()
ox.J.update({
    'Root':  (None, (0, .10, 0), (0, .10, .10)),
    'Body':  ('Root', (0, .10, .56), (0, .10, .66)),
    'Hips':  ('Body', (0, .26, .57), (0, .10, .60)),
    'Spine': ('Hips', (0, .10, .60), (0, -.06, .59)),
    'Chest': ('Spine', (0, -.06, .59), (0, -.22, .58)),
    'Neck0': ('Chest', (0, -.22, .58), (0, -.29, .70)),
    'Head':  ('Neck0', (0, -.29, .70), (0, -.43, .67)),
    'EarL0': ('Head', (.045, -.285, .78), (.12, -.29, .88)),
    'EarL1': ('EarL0', (.12, -.29, .88), (.235, -.31, .99)),
    'EarR0': ('Head', (-.045, -.285, .78), (-.12, -.29, .88)),
    'EarR1': ('EarR0', (-.12, -.29, .88), (-.235, -.31, .99)),
    'Tail0': ('Hips', (0, .33, .47), (0, .43, .50)),
})
for side, s in (('L', 1), ('R', -1)):
    ox.J.update({
        'UpperArm' + side: ('Chest', (.065 * s, -.235, .50), (.062 * s, -.205, .345)),
        'Forearm' + side: ('UpperArm' + side, (.062 * s, -.205, .345), (.072 * s, -.243, .095)),
        'PawF' + side: ('Forearm' + side, (.072 * s, -.243, .095), (.080 * s, -.335, .015)),
        'Thigh' + side: ('Hips', (.095 * s, .245, .52), (.125 * s, .085, .405)),
        'Shin' + side: ('Thigh' + side, (.125 * s, .085, .405), (.130 * s, .285, .220)),
        'CannonH' + side: ('Shin' + side, (.130 * s, .285, .220), (.178 * s, .245, .040)),
        'FootH' + side: ('CannonH' + side, (.178 * s, .245, .040), (.195 * s, .145, .010))})
ox.LEGS.clear()
ox.LEGS.update({p + s: (None, *(b + s for b in bones)) for s in 'LR' for p, bones in
                (('F', ('UpperArm', 'Forearm', 'PawF')), ('H', ('Thigh', 'Shin', 'CannonH', 'FootH')))})
LEGS = {leg: chain[1:] for leg, chain in ox.LEGS.items()}

HOP_SECONDS, HOP_SPEED = .8, .75
RUN_SECONDS, RUN_SPEED = .36, 7.5


class Shape:
    calf, name, scale, walk_seconds = False, 'Hare', SCALE, HOP_SECONDS
    def __call__(self, p): return Vector(p) * SCALE


class Poser(ox.Poser):
    def __init__(self, arm, shape):
        self.arm, self.shape, self.pb = arm, shape, arm.pose.bones
        self.unit = shape.scale / K
        self.rest = {n: arm.data.bones[n].matrix_local.copy() for n in ox.J}
        self.targets, self.turned = {}, {}
        for leg, (_, low, *feet) in LEGS.items():
            joint = self.empty('T_' + leg, self.rest[feet[0]])
            ik = self.pb[low].constraints.new('IK'); ik.target = joint; ik.chain_count = 2; ik.iterations = 200; ik.name = 'ik'
            self.targets[leg] = (joint, self.rest[feet[0]].copy())
            for b in feet:
                e = self.empty('R_' + b, self.rest[b])
                cr = self.pb[b].constraints.new('COPY_ROTATION'); cr.target = e; cr.name = 'cr'
                self.turned[b] = (e, self.rest[b].copy())
        for b in self.pb: b.rotation_mode = 'QUATERNION'

    @staticmethod
    def empty(name, at):
        e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e); e.matrix_world = at.copy()
        return e

    def reset(self):
        super().reset()
        for e, home in self.turned.values(): e.matrix_world = home.copy()

    def ik(self, on):
        for b in self.pb:
            for c in b.constraints: c.influence = on

    def foot(self, leg, x=0, y=0, z=0, heel=0, toe=0):
        """The ball of the foot (the wrist in front) from where it stands, in source units. heel + lifts it, - lays the long foot flat; toe turns the end."""
        feet = LEGS[leg][2:]
        joint, home = self.targets[leg]
        spin = lambda a: Quaternion((1, 0, 0), math.radians(a))
        at = Vector((x, y, z)) * SCALE
        if len(feet) == 2:
            ball = self.rest[feet[1]].translation
            joint.matrix_world = Matrix.Translation(ball + at + spin(heel) @ (home.translation - ball)) @ home.to_3x3().to_4x4()
            turns = (heel, toe)
        else:
            joint.matrix_world = Matrix.Translation(home.translation + at) @ home.to_3x3().to_4x4()
            turns = (toe,)
        for b, a in zip(feet, turns):
            e, rest = self.turned[b]
            e.matrix_world = Matrix.Translation(rest.translation) @ (spin(a).to_matrix() @ rest.to_3x3()).to_4x4()

    def shift(self, bone, x=0, y=0, z=0): self.move(bone, x * K, y * K, z * K)

    def ears(self, back=0, spread=0, left=0, right=0):
        """back: laid along the neck, 0 up to 1 flat."""
        for s, more in (('L', left), ('R', right)):
            k = -1 if s == 'L' else 1
            self.turn(f'Ear{s}0', pitch=-(72 * back + more), roll=k * (16 - 30 * spread) * -1)
            self.turn(f'Ear{s}1', pitch=-14 * back)


# ---- poses: a hare rests on its long hind feet, its haunches down ----------------------------------------------------

def sit(p, k=1, up=0):
    """k: from standing to sitting hunched; up: on its haunches with the forepaws off the ground."""
    p.shift('Body', y=.05 * k + .10 * up, z=-.20 * k + .02 * up)
    p.turn('Body', pitch=-12 * k - 46 * up)
    p.turn('Hips', pitch=-10 * k + 14 * up); p.turn('Spine', pitch=10 * k + 2 * up); p.turn('Chest', pitch=16 * k - 6 * up)
    p.turn('Neck0', pitch=-14 * k + 30 * up); p.turn('Head', pitch=10 * k + 10 * up)
    for s in 'LR':
        p.foot('H' + s, x=(-.03 if s == 'L' else .03) * k, y=-.03 * k + .02 * up, heel=-62 * k, toe=4 * k)
        p.foot('F' + s, y=.03 * k + .06 * up, z=.36 * up, toe=58 * up)
    p.turn('Tail0', pitch=-30 * k)


def breathe(p, t, beats, amount=1):
    b = wave(t, beats)
    p.turn('Chest', pitch=.9 * b * amount); p.turn('Neck0', pitch=-.9 * b * amount)


def c_idle(p, t):
    sit(p)
    breathe(p, t, 6)
    p.ears(back=.18 + .10 * wave(t), left=22 * pulse(t, .30, .06) + 10 * pulse(t, .72, .1), right=26 * pulse(t, .55, .06))
    p.turn('Head', yaw=10 * smooth(pulse(t, .62, .22)) - 8 * pulse(t, .2, .16), pitch=1.2 * wave(t, 12) * (pulse(t, .4, .2) + pulse(t, .85, .12)))


def nibble(p, k):
    sit(p)
    p.shift('Body', y=.05 - .05 * k, z=-.20 - .03 * k)
    p.turn('Body', pitch=9 * k); p.turn('Chest', pitch=16 * k); p.turn('Neck0', pitch=48 * k); p.turn('Head', pitch=-6 * k)
    for s in 'LR': p.foot('F' + s, y=.03 - .05 * k)


def c_nibble(p, t):
    nibble(p, 1)
    breathe(p, t, 5, .6)
    p.ears(back=.42, left=14 * pulse(t, .5, .07), right=18 * pulse(t, .2, .06))
    p.turn('Head', pitch=2.6 * wave(t, 10) * (1 - pulse(t, .55, .12)) - 9 * pulse(t, .55, .13), yaw=5 * wave(t))


def c_nibbleDown(p, t): nibble(p, smooth(t)); p.ears(back=lerp(.18, .42, smooth(t)))
def c_nibbleUp(p, t): c_nibbleDown(p, 1 - t)


def c_alert(p, t):
    """Bolt upright, ears high, still: what it does before it runs."""
    sit(p, 1, 1)
    breathe(p, t, 6, .7)
    p.ears(back=-.10, spread=.25, left=8 * pulse(t, .4, .06), right=8 * pulse(t, .75, .06))
    p.turn('Head', yaw=7 * wave(t))




def bound(p, t, stride, high, reach, fold, crouch):
    """One bound: the hind feet push off together, the forefeet land one after the other, the hind feet swing past them."""
    for s, at in (('L', 0), ('R', .06)):
        ph = (t - at) % 1                                   # hind: on the ground 0 .. .3
        on = .30
        if ph < on:
            k = ph / on
            p.foot('H' + s, y=lerp(-.30, .16, k) * reach, z=0, heel=lerp(-40, 38, smooth(k)) * fold, toe=lerp(0, 30, smooth((k - .5) / .5)))
        else:
            k = (ph - on) / (1 - on)
            # the heel drops at once and stays low: drawn up under the hip, it would push the knee out through the back
            p.foot('H' + s, y=lerp(.16, -.30, smooth(k)) * reach, z=(.03 + .06 * math.sin(math.pi * k)) * high * min(1, k * 6, (1 - k) * 8),
                   heel=lerp(38, -48, smooth(k * 2.2)) * fold, toe=lerp(40, 0, smooth(k * 1.2)))
    for s, at in (('L', .46), ('R', .56)):
        ph = (t - at) % 1                                   # fore: on the ground for .24
        on = .24
        if ph < on:
            k = ph / on
            p.foot('F' + s, y=lerp(-.20, .17, k) * reach, z=0, toe=lerp(-6, 40, smooth((k - .4) / .6)))
        else:
            k = (ph - on) / (1 - on)
            p.foot('F' + s, y=lerp(.17, -.20, smooth(k)) * reach, z=.17 * high * math.sin(math.pi * k), toe=lerp(55, -6, smooth(k * 1.1)))
    rise = math.cos(2 * math.pi * (t - .36))                 # highest between the push and the landing
    p.shift('Body', z=-crouch + .05 * high * rise)
    p.turn('Body', pitch=-9 * high * math.cos(2 * math.pi * (t - .22)))
    arch = math.cos(2 * math.pi * (t - .92))                 # + gathered, - stretched
    p.turn('Hips', pitch=-13 * arch * reach); p.turn('Spine', pitch=11 * arch * reach); p.turn('Chest', pitch=9 * arch * reach)
    p.turn('Neck0', pitch=8 * high * math.cos(2 * math.pi * (t - .22)) - 4 * arch); p.turn('Tail0', pitch=-35)


def c_hop(p, t):
    bound(p, t, .6, .55, .75, .9, .13)
    p.ears(back=.35 + .08 * wave(t, 1, .1))


def c_run(p, t):
    bound(p, t, 2.7, 1, 1.25, 1, .10)
    p.turn('Neck0', pitch=14); p.turn('Head', pitch=-6)
    p.ears(back=.80 + .06 * wave(t, 1, .1))


def c_hit(p, t):
    k = smooth(t / .15) * (1 - smooth((t - .3) / .7))
    sit(p)
    p.turn('Body', roll=16 * k, pitch=-6 * k); p.shift('Body', x=.03 * k, y=.05, z=-.20 - .03 * k)
    p.turn('Head', yaw=-18 * k, pitch=-10 * k); p.ears(back=.2 + .6 * k)


DEATH = 1.3
SPLAY = 22       # it lies on its right side: those legs are brought in, or their feet sink into the ground


def c_death(p, t):
    """Thrown over onto its side, kicks once, lies stretched out."""
    sit(p, 1 - smooth(t / .3))
    p.ik(0)
    s = t * DEATH
    roll, rest = smooth((s - .05) / .45), smooth((s - .5) / .6)
    kick = pulse(s, .72, .2)
    p.shift('Body', z=-.24 * roll); p.turn('Body', roll=84 * roll)
    for side, k in (('L', 1), ('R', .6)):
        p.turn('UpperArm' + side, pitch=lerp(-34 * roll, -14 * k, rest)); p.turn('Forearm' + side, pitch=lerp(46 * roll, 18, rest)); p.turn('PawF' + side, pitch=42 * roll)
        p.turn('Thigh' + side, pitch=lerp(-40 * roll, 26 * k, rest) + 24 * kick); p.turn('Shin' + side, pitch=lerp(46 * roll, -8, rest) - 20 * kick)
        p.turn('Thigh' + side, roll=SPLAY * roll if side == 'R' else 0); p.turn('UpperArm' + side, roll=SPLAY * .5 * roll if side == 'R' else 0)
        p.turn('CannonH' + side, pitch=lerp(-30 * roll, 32, rest)); p.turn('FootH' + side, pitch=30 * rest)
    p.turn('Neck0', pitch=lerp(20 * roll, -12, rest)); p.turn('Head', pitch=-8 * rest, yaw=-6 * roll); p.ears(back=.2 + .35 * roll)


ox.DEATH_SECONDS = DEATH
ox.CLIPS.clear()
ox.CLIPS.update({
    'idle': (4, True, c_idle), 'hop': (HOP_SECONDS, True, c_hop), 'run': (RUN_SECONDS, True, c_run), 'alert': (3, True, c_alert),
    'nibbleDown': (.5, False, c_nibbleDown), 'nibble': (3, True, c_nibble), 'nibbleUp': (.5, False, c_nibbleUp),
    'hit': (.5, False, c_hit), 'death': (DEATH, False, c_death)})
ox.FPS = 30


def build(shape):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = ox.FPS
    bpy.ops.import_scene.gltf(filepath=os.path.join(ox.SRC, 'hare_tripo.glb'))
    ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    world = ob.matrix_world.copy(); ob.parent = None; ob.matrix_world = Matrix.Rotation(math.pi, 4, 'Z') @ world
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in bpy.data.objects if o != ob]: bpy.data.objects.remove(o)
    me = ob.data
    ob.name = me.name = shape.name
    if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.object.mode_set(mode='OBJECT')
    for v in me.vertices: v.co = shape(v.co)
    me.shade_smooth()
    os.makedirs(os.path.join(ox.ART, 'Textures'), exist_ok=True)
    for i in bpy.data.images:
        if 'basecolor' in i.name.lower(): ox.write(i, None, os.path.join(ox.ART, 'Textures', 'Hare_BaseColor.png'))
    return ob, ox.rig(ob, shape)


def pictures(ob, arm, folder):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.color_type = 'TEXTURE'; sc.render.resolution_x = sc.render.resolution_y = 260
    c = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', c); sc.collection.objects.link(cam); sc.camera = cam; c.type = 'ORTHO'; c.ortho_scale = .85
    cam.location = (3, -1.2, .75); cam.rotation_euler = (Vector((3, -1.2, .75)) - Vector((0, 0, .27))).to_track_quat('Z', 'Y').to_euler()
    bpy.ops.mesh.primitive_plane_add(size=1.2, location=(0, 0, 0))
    for name, (seconds, _, _) in ox.CLIPS.items():
        arm.animation_data.action = bpy.data.actions[name]
        n = round(seconds * ox.FPS)
        for k in range(7):
            sc.frame_set(round(n * k / (7 if ox.CLIPS[name][1] else 6))); sc.render.filepath = os.path.join(folder, f'{name}_{k}.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    shape = Shape()
    ob, arm = build(shape)
    ox.Poser = Poser
    ox.WALK_SECONDS, ox.WALK_SPEED = HOP_SECONDS, HOP_SPEED
    ox.animate(ob, arm, shape)
    for b in arm.pose.bones:
        for c in list(b.constraints): b.constraints.remove(c)
    for o in [o for o in bpy.data.objects if o.type == 'EMPTY']: bpy.data.objects.remove(o)
    if '--draft' in args: pictures(ob, arm, args[args.index('--draft') + 1])
    else: ox.export(ob, arm, shape)
    print('HARE tris', len(ob.data.polygons), 'size', [round(d, 2) for d in ob.dimensions])
