"""Area 1, the Company hunting camp in the Old Beeches: a log shelter under hides, the fire, the meat pole, the skinning corner, hides
stretched to dry, the smoking rack, the arrow bench and the spare snares.

Run in Blender (5.x):  blender -b -P build_hunting_camp.py [-- <another output folder>]

Reads   hunting_camp_ground.json (Tools/World/Capture Hunting Camp Ground), props/*.fbx (Tripo: hare, hanging deer, stretched hide).
Writes  ../HuntingCamp.fbx, ../HuntingCamp.json, HuntingCamp.blend. This script is the source of every size.
Library: farm_lib.py (its frame, its pieces). Beds, log seats and people are the scene's (HuntingCampBuilder.Place).
Nothing stands in x < 32, z 218.6 to 225.4: sightline S8 runs there to the old watchtower.
"""
import json
import math
import os
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "farm", "Source~", "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__") and k != "_HERE"})
_farm_slots = _LIB["slots"]
OWN = (("Hc_Hide", (0.3, 0.22, 0.15, 1.0)), ("Hc_Bone", (0.7, 0.63, 0.5, 1.0)), ("Hc_Deer", (0.4, 0.3, 0.2, 1.0)), ("Hc_HideFrame", (0.6, 0.45, 0.25, 1.0)), ("Hc_Hare", (0.35, 0.28, 0.2, 1.0)))
FIRST = len(_farm_slots())
HIDE, BONE, DEER, FRAMED, HARE = range(FIRST, FIRST + len(OWN))
MEAT = next(i for i, m in enumerate(_farm_slots()) if m.name.startswith("In_Meat"))

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
CAMP = (32.0, 222.0)
LODGE, LODGE_YAW = (39.5, 230.5), 225.0                  # its open front looks at the fire
LODGE_HALF, LODGE_BACK, LODGE_FRONT = 3.2, -2.0, 1.6
LODGE_LOW, LODGE_TAN = 1.98, 0.29                        # the roof's underside at the back wall, and its rise to the front
BEDS = (-1.6, 0.3, 2.2)                                  # three floor pallets, heads to the back wall
FIRE = (33.0, 227.0)
SEATS = ((200.0, 1.75), (320.0, 1.75), (80.0, 1.8))      # round the fire: degrees from +x to +z, distance
MEAT_POLE = (43.0, 222.6)
SKINNING = (39.6, 219.8)
SMOKE_RACK = (33.2, 233.4)
HIDES = ((25.2, 230.9, 140.0), (27.4, 232.4, 160.0), (29.9, 233.1, 178.0))   # x, z, the way the hide looks
ARROWS = (37.6, 224.2, 300.0)
SNARES = (23.6, 228.6, 75.0)
WOODPILE = (43.0, 227.6)
SLEDGE = (35.6, 219.2, 20.0)


def slots():
    out = _farm_slots()
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = tint
        out.append(m)
    return out


def load_prop(name, ratio):
    """A Tripo mesh, thinned to `ratio` of its triangles, as (points in a piece's axes, faces, uvs): base at 0, about 1 long."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(_HERE, "props", name + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    points, faces, uvs = [], [], []
    for o in new:
        if o.type != "MESH":
            continue
        if ratio < 1.0:
            thin = o.modifiers.new("Thin", "DECIMATE")
            thin.ratio = ratio
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier=thin.name)
        base, uv = len(points), o.data.uv_layers[0].data
        points += [(-p.x, p.z, -p.y) for p in (o.matrix_world @ v.co for v in o.data.vertices)]
        for f in o.data.polygons:
            faces.append([base + i for i in f.vertices])
            uvs.append([tuple(uv[k].uv) for k in f.loop_indices])
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    return points, faces, uvs


class Camp(Farm):
    SEED = 88

    def __init__(self):
        Stoneworks.__init__(self, self.SEED)                                                # Farm's own reads the farm's ground
        self.containers, self.split, self.restricted, self.doors, self.plots = [], {}, [], [], {}
        self.g = Ground(os.path.join(_HERE, "hunting_camp_ground.json"))
        self.props = {n: load_prop(n, r) for n, r in (("hare", 0.4), ("deer", 0.75), ("hide", 0.6))}

    def build(self):
        self.plot("hunting-camp", *CAMP)
        self.lodge()
        self.fire()
        self.meat_pole()
        self.skinning()
        self.smoke_rack()
        for i, (x, z, yaw) in enumerate(HIDES):
            self.hide_frame(i, x, z, yaw)
        self.arrow_bench()
        self.snares()
        self.woodpile()
        self.sledge()

    # -- shapes ------------------------------------------------------------------------------------
    def prop(self, m, name, f, scale, mat):
        points, faces, uvs = self.props[name]
        base = len(m.verts)
        m.verts.extend(to_blender(f.pt(*(c * scale for c in p))) for p in points)
        for face, uv in zip(faces, uvs):
            m.faces.append([base + i for i in face]), m.uvs.append(uv), m.mats.append(mat), m.smooth.append(True)

    def rope(self, m, a, b, sag, radius=0.018, parts=4):
        """A cord hanging between two points."""
        at = lambda t: [a[k] + (b[k] - a[k]) * t - (sag * 4.0 * t * (1.0 - t) if k == 1 else 0.0) for k in range(3)]
        for i in range(parts):
            m.log(at(i / parts), at((i + 1) / parts), radius, ROPE, sides=5, rings=2, wobble=0.0, v=(0.0, 1.0))

    def pelt(self, m, f, w, h, sag=0.03, mat=HIDE, legs=0.16, n=6):
        """A flat skin in frame `f`, across its x and up its y from the origin: drawn out at the four legs, seen from both sides."""
        rng = self.rng
        turn = (rng.random(), rng.random())
        grid = []
        for j in range(n + 1):
            row = []
            for i in range(n + 1):
                a, b = 2.0 * i / n - 1.0, 2.0 * j / n - 1.0
                x, y = a * (1.0 - legs * (1.0 - b * b)), b * (1.0 - legs * 0.6 * (1.0 - a * a))
                if max(abs(a), abs(b)) > 0.99:
                    x, y = x + rng.uniform(-0.05, 0.05), y + rng.uniform(-0.05, 0.05)
                row.append((x * w * 0.5, (y + 1.0) * h * 0.5, rng.uniform(-0.35, 0.35) * sag - sag * (1.0 - a * a) * (1.0 - b * b)))
            grid.append(row)
        uv = lambda i, j: (turn[0] + grid[i][j][0] / 1.5, turn[1] + grid[i][j][1] / 1.5)
        pts = [[f.pt(*p) for p in row] for row in grid]
        for side in (-50.0, 50.0):
            self.skin(m, pts, mat, f.pt(0.0, h * 0.5, side), uv)

    def noose(self, m, x, y, z, r, yaw=0.0):
        """A loop of cord hanging under (x, y, z), drawn to a drop."""
        f = Frame((x, y, z), yaw)
        at = lambda k: (r * math.sin(2.0 * math.pi * k / 9.0) * 0.8, -0.1 - r * (1.0 - math.cos(2.0 * math.pi * k / 9.0)), 0.0)
        f.log(m, (0.0, 0.0, 0.0), (0.0, -0.1, 0.0), 0.007, ROPE, sides=4, rings=2, wobble=0.0)
        for k in range(9):
            f.log(m, at(k), at(k + 1), 0.007, ROPE, sides=4, rings=2, wobble=0.0)

    def forked(self, m, x, z, top, r=0.055, lean=(0.0, 0.0), foot=None):
        """A pole with its fork left on, set in the ground."""
        g = self.gl(x, z) if foot is None else foot
        self.pole(m, (x - lean[0], g - 0.35, z - lean[1]), (x, top, z), r)
        for s in (-1, 1):
            self.pole(m, (x, top - 0.04, z), (x, top + 0.17, z + s * 0.1), r * 0.7, rings=2)

    def bow(self, m, f, length=1.45):
        """An unstrung hunting bow up the frame's y."""
        pts = [(0.13 * (1.0 - (2.0 * t - 1.0) ** 2), t * length, 0.0) for t in (0.0, 0.18, 0.4, 0.6, 0.82, 1.0)]
        for k, (a, b) in enumerate(zip(pts, pts[1:])):
            f.log(m, a, b, 0.017 if k == 2 else 0.012, CLOTH if k == 2 else WOOD, sides=6, rings=2, wobble=0.0)
        f.log(m, pts[0], pts[-1], 0.0035, ROPE, sides=3, rings=2, wobble=0.0)

    def antlers(self, m, f, size=0.55):
        for s in (-1, 1):
            beam = [(s * 0.03, 0.0, 0.0), (s * 0.22, 0.13, 0.1), (s * 0.36, 0.36, 0.12), (s * 0.33, 0.64, 0.04)]
            beam = [tuple(c * size / 0.55 for c in p) for p in beam]
            for k, (a, b) in enumerate(zip(beam, beam[1:])):
                f.log(m, a, b, 0.017 - 0.004 * k, BONE, sides=6, rings=2, wobble=0.0)
                f.log(m, b, (b[0] + s * 0.02, b[1] + 0.17 * (1.0 - 0.25 * k), b[2] + 0.12), 0.009, BONE, sides=5, rings=2, wobble=0.0)
        f.box(m, (-0.05, -0.12, -0.03), (0.05, 0.03, 0.03), 1, BONE)

    # -- pieces ------------------------------------------------------------------------------------
    def lodge(self):
        rng = self.rng
        self.piece("Lodge", *LODGE, LODGE_YAW)
        logs, roof, hang, props, rope = (self.m(n) for n in ("Logs", "Roof", "Hang", "Props", "Rope"))
        hx, back, front = LODGE_HALF, LODGE_BACK, LODGE_FRONT
        under = lambda z: LODGE_LOW + (z - back) * LODGE_TAN
        r, pitch = 0.135, 0.245
        n = int((under(back) + 0.05) / pitch) + 1
        for k in range(n):                                                                 # the back wall, its ends crossing the side walls'
            y = 0.02 + k * pitch
            logs.log((-hx - rng.uniform(0.2, 0.34), y, back), (hx + rng.uniform(0.2, 0.34), y + rng.uniform(-0.015, 0.015), back), r, LOG, sides=9, rings=6, wobble=0.014)
        for s in (-1, 1):
            for k in range(20):
                y = 0.02 + (k - 0.5) * pitch
                z0 = max(back - rng.uniform(0.2, 0.32), back + (y + r - LODGE_LOW) / LODGE_TAN + 0.1)
                z1 = front - 0.12 + rng.uniform(-0.04, 0.12)
                if z1 - z0 < 0.5:
                    break
                logs.log((s * hx, y, z0), (s * hx, y + rng.uniform(-0.015, 0.015), z1), r, LOG, sides=9, rings=5, wobble=0.014)
            self.solid("Wall_%d" % s, (s * hx - 0.14, -0.3, back - 0.2), (s * hx + 0.14, under(0.0), front), block=0.05)
        self.solid("Wall_Back", (-hx - 0.25, -0.3, back - 0.14), (hx + 0.25, LODGE_LOW, back + 0.14), block=0.05)
        plate = under(front) - 0.13
        for i, x in enumerate((-hx, -1.05, 1.15, hx)):
            self.forked(props, x, front, plate - 0.02, 0.1 if abs(x) > 2.0 else 0.085)
            self.solid("Post_%d" % i, (x - 0.1, -0.3, front - 0.1), (x + 0.1, plate, front + 0.1), block=0.05)
        self.pole(roof, (-hx - 0.45, plate + 0.03, front), (hx + 0.45, plate + 0.05, front), 0.095, rings=7)
        for s in (-1, 1):                                                                  # braces under the front beam
            self.pole(roof, (s * hx, plate - 0.75, front), (s * (hx - 0.7), plate - 0.03, front), 0.045)
        z0, z1 = back - 0.42, front + 0.62
        for k in range(10):
            x = -hx - 0.22 + (2.0 * hx + 0.44) * k / 9.0
            j = rng.uniform(-0.05, 0.05)
            self.pole(roof, (x, under(z0) + 0.05, z0 + rng.uniform(-0.12, 0.06)), (x + j, under(z1) + 0.05, z1 + rng.uniform(-0.06, 0.14)), 0.05, rings=5)
        # the cover: a waxed sheet for the wet, hides over it from the eave up, poles lashed down on top
        slope = math.degrees(math.atan(LODGE_TAN))
        cos = math.cos(math.radians(slope))
        nx, nz = 14, 7
        rows = [[(-hx - 0.4 + (2.0 * hx + 0.8) * i / nx, under(z) + 0.115 + (0.012 if i % 2 else -0.025) + rng.uniform(-0.008, 0.008), z) for i in range(nx + 1)] for z in [z0 - 0.05 + (z1 - z0 + 0.1) * j / nz for j in range(nz + 1)]]
        for far in (-50.0, 50.0):
            self.skin(roof, rows, CANVAS, (0.0, far, 0.0), lambda a, b: (rows[a][b][0] / 1.6, rows[a][b][2] / 1.6))
        length = (z1 - z0) / cos
        for c in range(3):
            for i in range(6):
                x = -hx + 0.15 + (2.0 * hx - 0.3) * (i + (0.3 if c % 2 else 0.0)) / 5.3
                s0 = length * c / 3.0 - 0.12
                z = z0 + s0 * cos
                f = Frame((x, under(z) + 0.15 + 0.022 * c + 0.012 * (i % 2), z), rng.uniform(-7.0, 7.0), pitch=90.0 - slope)
                f.az = [-v for v in f.az]                                                  # up the slope, its hair to the sky
                self.pelt(roof, f, rng.uniform(1.45, 1.75), length / 3.0 + rng.uniform(0.28, 0.42), sag=0.03)
        for t in (0.2, 0.52, 0.86):
            z = z0 + (z1 - z0) * t
            self.pole(roof, (-hx - 0.55, under(z) + 0.27, z), (hx + 0.55, under(z) + 0.28, z + 0.05), 0.04, rings=7)
        for x in (-hx - 0.3, -1.2, 1.3, hx + 0.32):
            self.rope(rope, (x, under(z1) + 0.24, z1 - 0.02), (x, plate - 0.1, front + 0.11), 0.03, 0.011)
        mid = (z0 + z1) * 0.5
        self.turned("Roof", (0.0, under(mid) + 0.14, mid), (2.0 * hx + 0.8, 0.18, length), (-slope, 0.0, 0.0))
        # hides hung over the weather side of the open front
        for x, w, h in ((hx - 0.62, 1.15, 1.95), (-hx + 0.5, 0.95, 1.5)):
            f = Frame((x, plate - h + 0.05, front + 0.1), rng.uniform(-4.0, 4.0))
            self.pelt(hang, f, w, h, sag=0.07, legs=0.12)
        self.antlers(props, Frame((0.05, plate + 0.1, front + 0.13), 0.0, pitch=-12.0), 0.62)
        # inside: straw, a chest, the bows, a cask of arrows, furs
        for x, z in ((-1.6, -0.5), (0.4, -0.4), (2.1, -0.5), (-0.6, 0.8), (1.4, 0.7)):
            self.litter(x, z, 1.0, 0.75)
        g = self.gl(-2.6, 1.0)
        self.crate(self.m("Furniture"), -2.62, g, 1.02, 0.52, 8.0)
        self.solid("Crate", (-2.9, g, 0.74), (-2.34, g + 0.45, 1.3), block=0.05)
        self.folded(-2.62, g + 0.43, 1.02, 0.19, 0.15, 0.12, HIDE)
        self.arrow_cask(2.72, 0.95, 16)
        for k, x in enumerate((2.86, 2.62)):
            self.bow(props, Frame((x, self.gl(x, 0.55) + 0.02, 0.55 - 0.05 * k), 90.0 + 8.0 * k, pitch=0.0, roll=-7.0))
        for k, x in enumerate((-2.0, -0.7, 0.9)):                                          # furs and strings over the beds
            self.pole(props, (x - 0.32, under(-1.72) - 0.17, -1.8), (x + 0.32, under(-1.72) - 0.16, -1.8), 0.02, rings=2)
            self.pelt(hang, Frame((x, under(-1.72) - 0.95, -1.77), 0.0), 0.55, 0.8, sag=0.03)
        self.lamp("LodgeLantern", (1.15, plate - 0.02, front - 0.16), (0.0, 0.0, -1.0), 0.1)
        for i, x in enumerate(BEDS):
            self.anchor("bed%d" % i, x, 0.0, -0.86, 0.0)
        self.end()

    def fire(self):
        rng = self.rng
        self.piece("Fire", *FIRE)
        props, iron = self.m("Props"), self.m("Iron")
        self.fire_ring(props, 0.0, 0.0, 0.62)
        for k in range(3):                                                                 # a tripod and the pot
            a = math.radians(20.0 + 120.0 * k)
            x, z = 1.0 * math.cos(a), 1.0 * math.sin(a)
            self.pole(props, (x, self.gl(x, z) - 0.05, z), (-0.1 * math.cos(a), 1.95, -0.1 * math.sin(a)), 0.03, rings=3)
        self.rope(self.m("Rope"), (-0.07, 1.8, 0.0), (0.07, 1.8, 0.0), 0.04, 0.02)
        iron.log((0.0, 1.8, 0.0), (0.0, 1.12, 0.0), 0.008, IRON, sides=4, rings=2, wobble=0.0)
        self.lathe(iron, (0.0, 0.72, 0.0), (0.0, 1.0, 0.0), [(0.0, 0.0), (0.02, 0.13), (0.1, 0.185), (0.2, 0.185), (0.27, 0.16), (0.29, 0.175), (0.28, 0.15), (0.2, 0.165), (0.16, 0.0)], IRON, 12)
        for s in (-1, 1):
            iron.log((s * 0.16, 1.0, 0.0), (0.0, 1.14, 0.0), 0.007, IRON, sides=4, rings=2, wobble=0.0)
        self.solid("Ring", (-0.72, -0.1, -0.72), (0.72, 0.3, 0.72), block=0.25)
        self.light("CampFire", (0.0, 0.42, 0.0))
        for i, (a, d) in enumerate(SEATS):
            x, z = d * math.cos(math.radians(a)), d * math.sin(math.radians(a))
            self.anchor("seat%d" % i, x, self.gl(x, z), z, a + 180.0)                      # its last number: the way the sitters look, from +x to +z
        self.end()

    def meat_pole(self):
        rng = self.rng
        self.piece("MeatPole", *MEAT_POLE, 90.0)
        frame, game, rope = self.m("Props"), self.m("Hang"), self.m("Rope")
        hx, top = 1.95, 2.4
        for s in (-1, 1):                                                                  # crossed poles, the beam in their crotch
            for q in (-1, 1):
                x, z = s * hx + s * 0.08, q * 0.75
                self.pole(frame, (x, self.gl(x, z) - 0.3, z), (s * hx, top + 0.32, -q * 0.12), 0.06, rings=5)
            self.pole(frame, (s * (hx - 0.62), self.gl(s * (hx - 0.62), 0.0) - 0.3, 0.0), (s * hx, top - 0.25, 0.0), 0.04, rings=3)
            self.solid("Leg_%d" % s, (s * hx - 0.16, -0.4, -0.75), (s * hx + 0.16, top, 0.75), block=0.05)
        self.pole(frame, (-hx - 0.4, top, 0.0), (hx + 0.4, top + 0.03, 0.0), 0.068, rings=7)
        f = Frame((0.0, 0.0, 0.0), 78.0)                                                   # by both hind hooves, a cord to each
        pts = [f.pt(*(c * 1.62 for c in p)) for p in self.props["deer"][0]]
        high = max(p[1] for p in pts)
        hooves = [p for p in pts if p[1] > high - 0.1]
        cx, cz = (sum(p[k] for p in hooves) / len(hooves) for k in (0, 2))
        f.o = [-0.85 - cx, top - 0.16 - high, -cz]
        self.prop(game, "deer", f, 1.62, DEER)
        far = max(hooves, key=lambda p: math.hypot(p[0] - cx, p[2] - cz))                  # one hoof's side: the other lies across the middle
        for s in (-1, 1):
            side = [p for p in hooves if s * ((p[0] - cx) * (far[0] - cx) + (p[2] - cz) * (far[2] - cz)) > 0.0]
            x, y, z = (sum(p[k] for p in side) / len(side) + f.o[k] for k in range(3))
            rope.log((x, y - 0.01, z), (-0.85 + (x + 0.85) * 0.4, top, z * 0.4), 0.01, ROPE, sides=5, rings=2, wobble=0.0)
        self.solid("Deer", (-1.15, 0.75, -0.3), (-0.55, top - 0.2, 0.3), block=0.05)
        for x, yaw, drop in ((0.25, 15.0, 0.28), (0.75, -35.0, 0.36), (1.25, 40.0, 0.3)):
            f = Frame((0.0, 0.0, 0.0), yaw, pitch=90.0)                                    # by the hind feet, from their highest point
            foot = max((f.pt(*(c * 0.58 for c in p)) for p in self.props["hare"][0]), key=lambda p: p[1])
            f.o = [x - foot[0], top - drop - foot[1] + 0.03, -foot[2]]
            self.prop(game, "hare", f, 0.58, HARE)
            rope.log((x, top - drop + 0.02, 0.0), (x, top + 0.05, 0.0), 0.007, ROPE, sides=4, rings=2, wobble=0.0)
        self.end()

    def skinning(self):
        rng = self.rng
        self.piece("SkinningTable", *SKINNING, 12.0)
        furn, iron, props = self.m("Furniture"), self.m("Iron"), self.m("Props")
        hx, hz, top = 1.0, 0.4, 0.86
        for z in (-0.2, 0.2):                                                              # two halves of a split log
            furn.box((-hx + rng.uniform(-0.05, 0.05), top - 0.11, z - 0.195), (hx + rng.uniform(-0.05, 0.05), top, z + 0.195), 0, FRAME)
        for x in (-hx + 0.22, hx - 0.22):
            for z in (-0.28, 0.28):
                self.pole(furn, (x * 1.06, self.gl(x, z) - 0.15, z * 1.2), (x, top - 0.09, z), 0.05, rings=3)
            self.pole(furn, (x, top - 0.13, -0.36), (x, top - 0.13, 0.36), 0.04, rings=2)
        self.solid("Table", (-hx, -0.1, -hz), (hx, top, hz), block=0.08)
        self.pelt(self.m("Cloth"), Frame((-0.42, top + 0.02, -0.4), -7.0, pitch=90.0), 0.95, 0.84, sag=0.012)
        self.prop(self.m("Hang"), "hare", Frame((0.55, top, 0.0), 105.0), 0.5, HARE)
        for x, z, yaw, w in ((0.12, 0.2, 25.0, 0.032), (0.2, -0.22, 70.0, 0.05)):           # a skinning knife, a scraper
            f = Frame((x, top + 0.012, z), yaw)
            f.box(iron, (0.0, -0.002, -w * 0.5), (0.15, 0.002, w * 0.5), 0, IRON)
            f.log(props, (-0.1, 0.004, 0.0), (0.005, 0.004, 0.0), 0.013, WOOD, sides=6, rings=2, wobble=0.0)
        self.tub(-0.45, 0.72, self.gl(-0.45, 0.72) - 0.02, 0.27, 0.26, "OffalTub")
        self.anchor("skinning", 0.0, self.gl(0.0, 0.85), 0.85, 180.0)
        self.end()
        self.piece("ChoppingBlock", SKINNING[0] + 2.1, SKINNING[1] - 0.5, 30.0)
        props, iron = self.m("Props"), self.m("Iron")
        g = self.gl(0.0, 0.0)
        props.log((0.0, g - 0.15, 0.0), (0.0, g + 0.5, 0.0), 0.27, LOG, sides=11, rings=3, wobble=0.008)
        f = Frame((0.06, g + 0.5, 0.0), 0.0, roll=38.0)                                    # the hatchet stands in it
        f.log(props, (0.02, 0.05, 0.0), (0.48, 0.09, 0.0), 0.015, WOOD, sides=6, rings=2, wobble=0.0)
        f.box(iron, (-0.035, -0.05, -0.012), (0.035, 0.11, 0.012), 1, IRON)
        self.solid("Block", (-0.24, -0.1, -0.24), (0.24, g + 0.5, 0.24), block=0.05)
        self.end()
        self.piece("SaltBarrel", SKINNING[0] - 1.75, SKINNING[1] - 0.45)
        self.barrel(self.m("Props"), 0.0, 0.0, name="Barrel")
        self.sack(self.m("Cloth"), 0.52, self.gl(0.52, 0.05), 0.05, 25.0)
        self.solid("Sack", (0.3, -0.1, -0.15), (0.75, 0.5, 0.25), block=0.05)
        self.end()

    def smoke_rack(self):
        rng = self.rng
        self.piece("SmokeRack", *SMOKE_RACK, 15.0)
        frame, meat = self.m("Props"), self.m("Hang")
        hx, hz = 0.85, 0.5
        for x in (-hx, hx):
            for z in (-hz, hz):
                self.forked(frame, x, z, 1.55, 0.042)
        for y in (1.12, 1.55):
            for z in (-hz, hz):
                self.pole(frame, (-hx - 0.2, y, z), (hx + 0.2, y + 0.01, z), 0.03, rings=3)
            for k in range(5):
                x = -hx + 0.12 + (2.0 * hx - 0.24) * k / 4.0 + rng.uniform(-0.03, 0.03)
                self.pole(frame, (x, y + 0.04, -hz - 0.12), (x + 0.02, y + 0.045, hz + 0.12), 0.013, rings=2)
                for z in (-0.34, -0.17, 0.0, 0.17, 0.34):
                    if rng.random() < 0.14:
                        continue
                    ln, w = rng.uniform(0.2, 0.33), rng.uniform(0.035, 0.055)
                    meat.framed((x + 0.01, y + 0.02 - ln * 0.5, z + rng.uniform(-0.02, 0.02)), (0, 1, 0), (0, 0, 1), (1, 0, 0), (ln * 0.5, w, 0.011), 0, MEAT, mode="stone", jitter=0.3)
        self.fire_ring(frame, 0.0, 0.0, 0.42, self.gl(0.0, 0.0))
        self.light("SmokeFire", (0.0, 0.34, 0.0))
        self.solid("Rack", (-hx - 0.1, -0.1, -hz - 0.1), (hx + 0.1, 1.6, hz + 0.1), block=0.1)
        self.end()

    def hide_frame(self, i, x, z, yaw):
        self.piece("HideFrame_%d" % i, x, z, yaw)
        size, lean = (1.85, 1.72, 1.9)[i], -13.0
        g = min(self.gl(-0.7, 0.0), self.gl(0.7, 0.0))
        f = Frame((0.0, g - 0.04, 0.0), 0.0, pitch=lean)
        self.prop(self.m("Hang"), "hide", f.sub((0.0, 0.0, 0.0), yaw=90.0), size, FRAMED)
        frame = self.m("Props")
        for s in (-1, 1):                                                                  # two props behind it
            top = f.pt(s * 0.36 * size, size * 0.86, 0.0)
            self.pole(frame, (top[0] * 1.15, self.gl(top[0], top[2] - 0.75) - 0.12, top[2] - 0.75), top, 0.032, rings=3)
        self.turned("Frame", f.pt(0.0, size * 0.5, 0.0), (size * 0.84, size, 0.16), (-lean, 0.0, 0.0))
        self.solid("Foot", (-size * 0.45, -0.1, -1.25), (size * 0.45, 1.0, 0.2), block=0.05, collide=False)
        if i == 1:
            self.anchor("scraping", 0.0, self.gl(0.0, 0.75), 0.75, 180.0)
        self.end()

    def arrow_bench(self):
        rng = self.rng
        self.piece("ArrowBench", *ARROWS)
        furn, props, cloth = self.m("Furniture"), self.m("Props"), self.m("Cloth")
        g, top = self.gl(0.0, 0.0), 0.8
        furn.box((-0.85, g + top - 0.06, -0.24), (0.85, g + top, 0.24), 0, WOOD)
        for x in (-0.65, 0.65):
            for z in (-0.17, 0.17):
                self.pole(furn, (x * 1.08, self.gl(x, z) - 0.12, z * 1.5), (x, g + top - 0.05, z), 0.035, rings=2)
        self.solid("Bench", (-0.85, -0.1, -0.24), (0.85, g + top, 0.24), block=0.08)
        for k in range(7):                                                                 # shafts, three of them fletched
            z = -0.12 + 0.035 * k + rng.uniform(-0.01, 0.01)
            f = Frame((-0.15 + rng.uniform(-0.05, 0.05), g + top + 0.009, z), rng.uniform(-6.0, 6.0))
            f.log(props, (-0.38, 0.0, 0.0), (0.38, 0.0, 0.0), 0.0055, WOOD, sides=4, rings=2, wobble=0.0)
            if k < 3:
                f.box(cloth, (0.26, 0.0, -0.001), (0.36, 0.024, 0.001), 0, LINEN)
        self.lathe(furn, (0.62, g + top, -0.06), (0.0, 1.0, 0.0), [(0.0, 0.0), (0.0, 0.05), (0.09, 0.06), (0.09, 0.05), (0.05, 0.0)], TAR, 10)   # the glue pot
        self.bow(props, Frame((0.95, self.gl(0.95, -0.1), -0.12), 0.0, roll=-9.0))
        self.anchor("fletching", 0.0, self.gl(0.0, 0.62), 0.62, 180.0)
        self.end()

    def snares(self):
        rng = self.rng
        self.piece("SpareSnares", *SNARES)
        frame, rope = self.m("Props"), self.m("Rope")
        for x in (-0.9, 0.9):
            self.forked(frame, x, 0.0, 1.5, 0.045)
            self.solid("Post_%d" % x, (x - 0.07, -0.2, -0.07), (x + 0.07, 1.5, 0.07), block=0.05)
        self.pole(frame, (-1.12, 1.52, 0.0), (1.12, 1.53, 0.0), 0.032, rings=5)
        for k in range(8):
            self.noose(rope, -0.74 + 0.21 * k + rng.uniform(-0.03, 0.03), 1.5, rng.uniform(-0.02, 0.02), rng.uniform(0.09, 0.13), rng.uniform(-50.0, 50.0))
        for k in range(9):                                                                 # a sheaf of pegs leant against the post
            a = 2.0 * math.pi * k / 9.0
            x, z = -1.04 + 0.09 * math.cos(a), 0.2 + 0.09 * math.sin(a)
            self.pole(frame, (x, self.gl(x, z) - 0.03, z), (-0.96 + 0.05 * math.cos(a), 0.78 + rng.uniform(-0.06, 0.06), 0.09 + 0.05 * math.sin(a)), 0.015, rings=2, sides=5)
        self.solid("Snares", (-0.9, 0.9, -0.05), (0.9, 1.55, 0.05), block=0.05)
        self.end()

    def woodpile(self):
        rng = self.rng
        self.piece("Woodpile", *WOODPILE, LODGE_YAW)
        m = self.m("Logs")
        for row in range(5):
            for k in range(9 - row):
                z = -0.74 + 0.17 * (k + row * 0.5) + rng.uniform(-0.01, 0.01)
                y = 0.06 + row * 0.148
                m.log((-0.3 + rng.uniform(-0.04, 0.04), y, z), (0.3 + rng.uniform(-0.04, 0.04), y, z), rng.uniform(0.072, 0.09), LOG if rng.random() < 0.6 else FRAME, sides=7, rings=2, wobble=0.0)
        self.solid("Pile", (-0.32, -0.1, -0.82), (0.32, 0.75, 0.68), block=0.05)
        self.end()

    def sledge(self):
        self.piece("Sledge", *SLEDGE)
        m, g = self.m("Props"), max(self.gl(x, z) for x in (-0.35, 0.35) for z in (-0.8, 0.8))
        tilt = math.degrees(math.atan2(self.gl(0.0, 0.8) - self.gl(0.0, -0.8), 1.6))
        f = Frame((0.0, self.gl(0.0, 0.0) + 0.03, 0.0), 0.0, pitch=-tilt)
        for s in (-1, 1):
            f.log(m, (s * 0.34, 0.04, -0.95), (s * 0.34, 0.04, 0.75), 0.04, LOG, sides=7, rings=4, wobble=0.01)
            f.log(m, (s * 0.34, 0.04, 0.74), (s * 0.3, 0.3, 1.15), 0.036, LOG, sides=7, rings=3, wobble=0.01)
            for z in (-0.7, 0.0, 0.62):
                f.log(m, (s * 0.34, 0.04, z), (s * 0.31, 0.24, z), 0.026, LOG, sides=6, rings=2, wobble=0.0)
        for z in (-0.7, 0.0, 0.62):
            f.log(m, (-0.42, 0.24, z), (0.42, 0.24, z), 0.03, LOG, sides=6, rings=3, wobble=0.006)
        for k in range(5):
            x = -0.3 + 0.15 * k
            f.box(m, (x - 0.06, 0.26, -0.85), (x + 0.06, 0.285, 0.78), 2, WOOD)
        f.log(m, (-0.36, 0.29, 1.13), (0.36, 0.29, 1.13), 0.025, LOG, sides=6, rings=2, wobble=0.0)
        self.rope(self.m("Rope"), f.pt(-0.3, 0.29, 1.15), f.pt(0.3, 0.29, 1.15), 0.0, 0.012)
        self.pelt(self.m("Cloth"), f.sub((0.0, 0.3, -0.7), yaw=6.0, pitch=90.0), 0.75, 1.2, sag=0.015)
        self.solid("Sledge", (-0.42, -0.1, -0.95), (0.42, 0.45, 1.1), block=0.05)
        self.end()


# farm_lib writes beside itself and with its own slots: point it here
run.__globals__["_HERE"] = _HERE
run.__globals__["slots"] = slots
run(Camp, "HuntingCamp", __file__)
