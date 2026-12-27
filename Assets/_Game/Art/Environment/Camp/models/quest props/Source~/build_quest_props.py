"""Small things the free worker path's quests hand over (docs/World/Quests/PairOfCrutches.md and the other favours).

Run headless:  blender -b --factory-startup -P build_quest_props.py
Writes, beside Source~:
  Crutch.fbx   One of Marten's crutches: a split shaft bowed round a hand grip, the arm rest padded with rag. Stands along Z,
               foot at the origin, 1.26 m; the bow opens along X.
  Scythe.fbx   Pim's farm scythe: a snath with two grips, a notch cut near the upper one, a long curved blade. Lies flat, the snath along
               X (1.55 m, blade end at +X), the blade in the ground plane toward -Y. Origin under the middle of the snath.
  ScytheHeld.fbx  The same scythe as a mower holds it (Tool_Scythe): the blade to his left (+Y), the grips to his right, and the blade laid
               over by HELD_SLOPE (and the lower grip nearer the upper one, within his reach) so that it lies level when the snath comes down to the ground at that slope.
  BeerCrate.fbx  A slatted crate for six bottles, two by three, rope handles at the ends, 0.45 x 0.32 x 0.23 m, origin under its middle. Empty:
               the bottles are the beer item's own mesh, put in by the Unity prefab (places in BOTTLES).
  PlankStack.fbx  Forty fresh planks, eight layers of five on thin sticks, 2.6 x 1.1 x 0.62 m, the planks along X, origin on the ground under its middle.
  WatsPurse.fbx  A small cloth purse drawn shut with a cord, a W stitched on its front (-Y), 0.1 m high, origin under it. The stitches use the
               Belong_Iron slot, remapped in Unity to M_Camp_RustCloth (red thread), the bag Belong_Rag -> M_Camp_SackCloth.
Mesh helpers, UVs, materials and export settings are the belongings' (../../belongings/Source~/build_belongings.py): the
FBX materials are Belong_*, remapped in Unity to the M_Camp_* of the same role.
"""
import os
import runpy
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
B = runpy.run_path(os.path.join(HERE, "..", "..", "belongings", "Source~", "build_belongings.py"), run_name="belongings")
Mesh, WOOD, ROPE, RAG = B["Mesh"], B["WOOD"], B["ROPE"], B["RAG"]
IRON = B["IRON"]


def rod(m, points, radii, mat, sides=8):
    """A bent rod through the points, one ring a point (rings stay level: for rods that mostly go up)."""
    import math
    rings = []
    for (x, y, z), r in zip(points, radii):
        rings.append([m.v((x + r * math.cos(2 * math.pi * i / sides), y + r * math.sin(2 * math.pi * i / sides), z)) for i in range(sides)])
    for low, high in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            m.face([low[i], low[j], high[j], high[i]], mat)
    m.face(list(reversed(rings[0])), mat)
    m.face(rings[-1], mat)


def crutch():
    m = Mesh()
    rod(m, [(0, 0, 0), (0, 0, 0.03), (0.003, 0, 0.25), (0, 0, 0.5)], [0.017, 0.019, 0.018, 0.021], WOOD)
    for s in (-1, 1):  # the split halves, bowed apart and pegged into the rest
        rod(m, [(s * 0.008, 0, 0.42), (s * 0.016, 0, 0.5), (s * 0.045, 0.002, 0.66), (s * 0.058, 0, 0.82),
                (s * 0.064, -0.002, 1.02), (s * 0.068, 0, 1.2)], [0.011, 0.012, 0.0125, 0.0125, 0.012, 0.0115], WOOD, sides=6)
    m.cylinder((-0.078, 0, 0.8), (0.078, 0, 0.8), 0.0145, WOOD, sides=8)          # hand grip
    for z in (0.43, 0.447, 0.464, 0.481):                                          # cord where the shaft splits
        m.cylinder((0, 0, z), (0, 0, z + 0.013), 0.026, ROPE, sides=8)
    m.cylinder((-0.105, 0, 1.215), (0.0, 0, 1.203), 0.019, WOOD, sides=8)          # arm rest, hollowed a little
    m.cylinder((0.0, 0, 1.203), (0.105, 0, 1.215), 0.019, WOOD, sides=8)
    m.cylinder((-0.088, 0, 1.217), (0.0, 0, 1.206), 0.03, RAG, sides=9, r_b=0.034)  # padding, tied at both ends
    m.cylinder((0.0, 0, 1.206), (0.088, 0, 1.217), 0.034, RAG, sides=9, r_b=0.03)
    for s in (-1, 1):
        m.cylinder((s * 0.062, 0, 1.214), (s * 0.072, 0, 1.2152), 0.0335, ROPE, sides=9)
    return m


HELD_SLOPE = 50.0  # degrees below level; ReapClipBaker.SLOPE in Unity is the same number
HELD_HANG = 16.0   # the blade closes this much toward the mower, so that its edge follows the swing


def scythe_held():
    return scythe(True)


def scythe(held=False):
    import math
    m = Mesh()
    z = 0.03
    side = -1 if held else 1
    lay = math.radians(HELD_SLOPE) if held else 0.0
    hang = math.radians(HELD_HANG) if held else 0.0

    def laid(x, y, up):
        """A point of the blade: turned round the snath's end so that its width goes level."""
        dx, dz = x - 0.785, up - z
        dx, y = dx * math.cos(hang) + y * math.sin(hang), y * math.cos(hang) - dx * math.sin(hang)
        return (0.785 + dx * math.cos(lay) - dz * math.sin(lay), side * y, z + dx * math.sin(lay) + dz * math.cos(lay))

    def face(points):
        m.face(points[::side], IRON)

    # the snath: a slow S, thinner toward the hands; the notch is a short thin stretch
    pts = [(-0.78, 0.05), (-0.6, 0.06), (-0.4, 0.045), (-0.385, 0.044), (-0.365, 0.043), (-0.35, 0.042), (-0.1, 0.01), (0.2, -0.02), (0.5, -0.02), (0.77, 0.02)]
    radii = [0.015, 0.0165, 0.017, 0.012, 0.012, 0.017, 0.0185, 0.0195, 0.0205, 0.021]
    if held:                                                       # cut short above the upper grip: it would knock his chin
        pts, radii = [(-0.57, 0.057)] + pts[2:], radii[1:]
    for (a, b, ra, rb) in zip(pts, pts[1:], radii, radii[1:]):
        m.cylinder((a[0], side * a[1], z), (b[0], side * b[1], z), ra, WOOD, sides=8, r_b=rb)
    for x, y, up in ((-0.5, 0.053, 0.15), (-0.13 if held else 0.02, 0.012 if held else -0.002, 0.16)):  # grips, standing off the snath, away from the blade
        m.cylinder((x, side * y, z), (x - 0.02, side * (y + up), z + 0.035), 0.012, WOOD, sides=7, r_b=0.0145)
        m.cylinder((x - 0.016, side * y, z), (x + 0.016, side * y, z), 0.0235, ROPE, sides=8)
    for x in (0.66, 0.73):  # iron rings that hold the tang
        m.cylinder((x, side * (0.004 + (x - 0.66) * 0.14), z), (x + 0.022, side * (0.006 + (x - 0.66) * 0.14), z), 0.0255, IRON, sides=9)
    # the blade: a curved strip with a raised back, from the snath's end toward -Y
    n, length = 12, 0.74
    back, edge = [], []
    for i in range(n + 1):
        t = i / n
        y = 0.02 - t * length
        curve = 0.17 * t * t                       # sweeps back toward the hands
        width = 0.062 * (1 - t ** 3) + 0.003
        back.append((0.785 - curve, y))
        edge.append((0.785 - curve - width, y + 0.012 * t))
    top_b, top_e, low_b = [], [], []
    for (bx, by), (ex, ey) in zip(back, edge):
        top_b.append(m.v(laid(bx, by, z + 0.008)))
        low_b.append(m.v(laid(bx, by, z - 0.004)))
        top_e.append(m.v(laid(ex, ey, z - 0.006)))
    for i in range(n):
        face([top_b[i], top_e[i], top_e[i + 1], top_b[i + 1]])
        face([low_b[i], low_b[i + 1], top_e[i + 1], top_e[i]])
        face([top_b[i], top_b[i + 1], low_b[i + 1], low_b[i]])
    face([top_b[0], low_b[0], top_e[0]])
    face([top_b[n], top_e[n], low_b[n]])
    return m


BOTTLES = [(x, y) for x in (-0.132, 0.0, 0.132) for y in (-0.068, 0.068)]


def beer_crate():
    import random
    rng = random.Random(7)
    m = Mesh()
    lx, ly = 0.45, 0.32
    for i in range(4):                                             # floor slats
        m.box((0, -0.115 + i * 0.077, 0.012), (lx - 0.03, 0.068, 0.014), WOOD, 0.002, rng)
    for sx in (-1, 1):                                             # corner posts and the ends
        for sy in (-1, 1):
            m.box((sx * (lx / 2 - 0.03), sy * (ly / 2 - 0.03), 0.115), (0.026, 0.026, 0.22), WOOD, 0.001, rng)
        for z, h in ((0.05, 0.07), (0.185, 0.075)):
            m.box((sx * (lx / 2 - 0.009), 0, z), (0.015, ly - 0.004, h), WOOD, 0.002, rng)
        for a, b in (((-0.07, 0.19), (-0.045, 0.235)), ((-0.045, 0.235), (0.045, 0.235)), ((0.045, 0.235), (0.07, 0.19))):  # rope handle
            m.cylinder((sx * (lx / 2 + 0.004), a[0], a[1]), (sx * (lx / 2 + 0.004), b[0], b[1]), 0.009, ROPE, sides=6)
    for sy in (-1, 1):
        for z, h in ((0.045, 0.062), (0.118, 0.055), (0.19, 0.062)):
            m.box((0, sy * (ly / 2 - 0.009), z), (lx, 0.014, h), WOOD, 0.002, rng)
    m.box((0, 0, 0.12), (lx - 0.04, 0.01, 0.13), WOOD, 0.001, rng)  # partitions
    for x in (-0.066, 0.066):
        m.box((x, 0, 0.12), (0.01, ly - 0.04, 0.13), WOOD, 0.001, rng)
    return m


def plank_stack():
    import random
    rng = random.Random(40)
    m = Mesh()
    for x in (-0.95, 0.0, 0.95):                                    # bearers off the wet ground
        m.box((x, 0, 0.045), (0.09, 1.1, 0.09), WOOD, 0.004, rng)
    z = 0.09
    for layer in range(8):
        for i in range(5):
            m.box((rng.uniform(-0.05, 0.05), -0.436 + i * 0.218 + rng.uniform(-0.006, 0.006), z + 0.02), (2.5 + rng.uniform(-0.05, 0.05), 0.195, 0.038), WOOD, 0.003, rng)
        z += 0.04
        if layer < 7:
            for x in (-0.95, 0.0, 0.95):
                m.box((x + rng.uniform(-0.02, 0.02), 0, z + 0.012), (0.035, 1.08 + rng.uniform(-0.03, 0.05), 0.024), WOOD, 0.001, rng)
            z += 0.024
    return m


def wats_purse():
    import math
    m = Mesh()
    sides = 20
    # height, radius, how deep the folds are: a full belly, gathered at the cord, the mouth flaring above it
    profile = [(0.0, 0.022, 0.0), (0.004, 0.034, 0.0), (0.016, 0.043, 0.01), (0.032, 0.0455, 0.02), (0.048, 0.041, 0.05), (0.061, 0.029, 0.12),
               (0.070, 0.0155, 0.2), (0.075, 0.0125, 0.2), (0.081, 0.0165, 0.24), (0.092, 0.025, 0.3), (0.099, 0.029, 0.32)]

    def at(z, r, fold, a):
        r *= 1 + fold * 0.5 * math.cos(7 * a)
        return (r * math.cos(a) * 1.06, r * math.sin(a) * 0.86, z + (0.004 * math.sin(3 * a) if z > 0.09 else 0))

    rings = [[m.v(at(z, r, fold, 2 * math.pi * i / sides)) for i in range(sides)] for z, r, fold in profile]
    for low, high in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            m.face([low[i], low[j], high[j], high[i]], RAG)
    m.face(list(reversed(rings[0])), RAG)
    inner = [m.v(at(0.078, 0.009, 0.2, 2 * math.pi * i / sides)) for i in range(sides)]   # the inside of the mouth
    for i in range(sides):
        j = (i + 1) % sides
        m.face([rings[-1][i], rings[-1][j], inner[j], inner[i]], RAG)
    m.face(inner, RAG)
    for z in (0.0695, 0.0745):                                                             # the cord, and its two ends hanging down the front
        for i in range(10):
            a, b = 2 * math.pi * i / 10, 2 * math.pi * (i + 1) / 10
            m.cylinder((0.0165 * math.cos(a), 0.0145 * math.sin(a), z), (0.0165 * math.cos(b), 0.0145 * math.sin(b), z), 0.0024, ROPE, sides=5)
    for s in (-1, 1):
        ends = [(s * 0.004, -0.016, 0.071), (s * 0.018, -0.029, 0.062), (s * 0.027, -0.0365, 0.046)]
        for a, b in zip(ends, ends[1:]):
            m.cylinder(a, b, 0.002, ROPE, sides=5)
        m.cylinder((s * 0.027, -0.0365, 0.047), (s * 0.0275, -0.0375, 0.042), 0.0034, ROPE, sides=6)

    def front(x, z):                                                                       # a point just off the belly
        for (z0, r0, _), (z1, r1, _) in zip(profile, profile[1:]):
            if z0 <= z <= z1:
                r = r0 + (r1 - r0) * (z - z0) / (z1 - z0)
                return (x, -0.86 * math.sqrt(max(r * r - (x / 1.06) ** 2, 0)) - 0.0012, z)

    w = [(-0.0165, 0.045), (-0.009, 0.019), (0.0, 0.037), (0.009, 0.019), (0.0165, 0.045)]
    for (x0, z0), (x1, z1) in zip(w, w[1:]):                                               # three stitches a stroke
        for k in range(3):
            t0, t1 = k / 3 + 0.03, (k + 1) / 3 - 0.03
            m.cylinder(front(x0 + (x1 - x0) * t0, z0 + (z1 - z0) * t0), front(x0 + (x1 - x0) * t1, z0 + (z1 - z0) * t1), 0.0017, IRON, sides=5)
    return m


BUILDERS = {"Crutch": crutch, "Scythe": scythe, "ScytheHeld": scythe_held, "BeerCrate": beer_crate, "PlankStack": plank_stack, "WatsPurse": wats_purse}


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.context.scene.collection
    mats = B["materials"]()
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else list(BUILDERS)   # -- PlankStack: that one only
    for name, build in BUILDERS.items():
        if name not in wanted:
            continue
        mesh = build()
        obj = mesh.to_object(name, mats, collection)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.material_slot_remove_unused()
        B["export"]([obj], os.path.join(HERE, "..", f"{name}.fbx"))
        print(name, mesh.triangles(), "triangles")


if __name__ == "__main__":
    main()
