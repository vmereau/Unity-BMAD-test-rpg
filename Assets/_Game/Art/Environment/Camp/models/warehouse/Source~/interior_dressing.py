"""What stands in a camp building's rooms, for the site scripts (Blender side): prefabs named by the parts file (`goods`), real
chests (`containers`), worn and dirty patches (`Marks`), and a few turned or hung shapes. It goes with interior_surfaces.py, beside it.

    _DR = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    Dressing, IN = _DR["bind"](first=len(slots()), centre=CENTRE, lib=_GARRISON)   # `first`: the index of the first new slot
    class Site(Dressing, Garrison): ...                    # self.containers = [] in its __init__
    mats = slots() + Dressing.materials(bpy)               # the In_* slots, then the marks and the hung things

`self.drawing(n)` leaves the random sequence n numbers further whatever is drawn inside: a site whose old furniture took n numbers
keeps every board built after it. The Short Measure's script has its own copy of these methods (it came first).
"""
import contextlib
import math
import os
import random
import runpy

_INSIDE = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "interior_surfaces.py"), run_name="interior_lib")
MORE_SLOTS = (("Sm_PaintRed", (0.3, 0.05, 0.04, 1.0)), ("In_MarkSoot", (0.03, 0.03, 0.03, 1.0)), ("In_MarkMud", (0.1, 0.07, 0.04, 1.0)), ("In_MarkLane", (0.3, 0.27, 0.2, 1.0)), ("In_Meat", (0.2, 0.09, 0.06, 1.0)), ("In_Herb", (0.2, 0.2, 0.1, 1.0)))

# Pack props by name: path under Assets/, and the scale that brings them to the camp's sizes. Placed by the middle of their
# base (`"by": "base"`): the packs' pivots are anywhere. The game's prefabs and the interior kit's are placed by their pivot.
_MD, _MD_BOOKS, _MD_FURN = ("Multistory Dungeons 2/Prefabs/Props/" + f for f in ("", "Books And Alchemy/", "Furniture/"))
_HF, _BV, _DK = ("Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/", "Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/",
                 "Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/")
_VL = "Hivemind/HDRP(Default)/MedievalFantasyVillage/Art/Prefabs/"
PACK = {
    "Barrel_01": (_MD, 0.9), "Bucket_01": (_MD, 0.7), "Jug_01": (_MD, 0.7), "Jug_02": (_MD, 0.7), "Jug_03": (_MD, 0.7), "Candle_03": (_MD, 0.5),
    "Shelf_01": (_MD_FURN, 1.0), "Drawer_01": (_MD_FURN, 0.85), "Table_Wooden_02": (_MD_FURN, 0.85),
    "Books_Preset_04": (_MD_BOOKS, 0.8), "Book_05": (_MD_BOOKS, 0.8), "Book_06": (_MD_BOOKS, 0.75), "Paper_03": (_MD_BOOKS, 1.0), "Inkpot_01": (_MD_BOOKS, 0.7),
    "Bottle_01": (_MD_BOOKS, 0.75), "Bottle_03": (_MD_BOOKS, 0.75), "Glass_Jar_01": (_MD_BOOKS, 0.8), "Scale_01": (_MD_BOOKS, 0.8),
    "SM_WickedBasket_01a": (_HF, 1.0), "SM_FoodKitBread_01a": (_HF, 1.0), "SM_MetalKitPot_02a": (_HF, 0.8), "SM_MetalKitPot_03a": (_HF, 1.0),
    "SM_Bottle_01a": (_HF, 1.0), "SM_Bottle_03a": (_HF, 1.0),
    "SM_Sack_01": (_BV, 1.2), "SM_Sack_02": (_BV, 1.2), "SM_Rug_01": (_BV, 0.6),
    "SM_KettlePot_01": (_DK, 1.0), "SM_Crate_A_01": (_DK, 0.8), "SM_Crate_B_01": (_DK, 0.85), "SM_Potato": (_DK, 0.7),
    "Glass_Jar_02": (_MD_BOOKS, 0.7), "Mortar_01": (_MD_BOOKS, 0.7), "Sandglass_01": (_MD_BOOKS, 0.8), "Scroll_01": (_MD_BOOKS, 0.6), "Paper_Preset_01": (_MD_BOOKS, 0.75), "Shelf_Preset_04": (_MD_FURN, 1.0),
    "SM_ToolHammer_01a": (_HF, 1.0), "SM_ToolTong_01a": (_HF, 1.0), "SM_ToolShovel_01a": (_HF, 1.0), "SM_Sledge_Hammer": (_BV, 1.0), "SM_Axe_01": (_BV, 1.0), "SM_WeaponStand": (_BV, 1.0), "SM_Cauldron": (_BV, 0.8),
    "SM_Barrel_01": (_BV, 1.1), "SM_Rope_Bundle_01": (_DK, 0.7), "SM_shelfA_a1": (_VL, 1.0),
}


class Dressing:
    CENTRE = (0.0, 0.0)
    lib = None

    def good(self, kit, x, y, z, yaw=0.0, scale=None, tilt=(0.0, 0.0)):
        """A prefab in the piece's frame (y over the floor it is written on). Pack props go by the middle of their base."""
        entry = {"kit": kit, "position": [round(x, 4), round(y, 4), round(z, 4)], "euler": [tilt[0], round(yaw % 360.0, 2), tilt[1]],
                 "scale": 1.0 if scale is None else scale, "solid": False, "by": "pivot"}
        if kit in PACK:
            folder, size = PACK[kit]
            entry.update({"prefab": "Assets/" + folder + kit + ".prefab", "by": "base", "scale": size if scale is None else scale})
        self._p["goods"].append(entry)

    def set_piece(self, name, wx, wz, base, things, yaw=0.0):
        """A piece that is only prefabs: moved by hand as one."""
        self.piece(name, wx, wz, yaw, base=base)
        for thing in things:
            self.good(*thing)
        self.end()

    def container(self, name, kind, room, wx, wz, base, yaw, items, lock="None", owner=None):
        """A real chest (ContainerPlacer): in the frame of the prefab (origin at world CENTRE, y world)."""
        self.containers.append({"name": name, "kind": kind, "room": room, "position": [round(wx - self.CENTRE[0], 4), round(base, 4), round(wz - self.CENTRE[1], 4)],
                                "yaw": yaw, "lock": lock, "owner": owner, "items": [{"item": i, "count": n} for i, n in items]})

    def mark(self, slot, a, b, half, y, v=(0.0, 1.0), up=None):
        """A worn or dirty patch: a quad from a to b (x, z), `half` wide each side, its picture's foot at a. Flat on a floor at y;
        `up`: (y0, y1, out) instead, upright on a wall between two heights."""
        m = self.m("Marks")
        ux, uz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(ux, uz)
        if up:
            y0, y1, out = up
            pts = [(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])]
            uv = [(0.5 - half, v[0]), (0.5 + half, v[0]), (0.5 + half, v[1]), (0.5 - half, v[1])]
            want = (out[0], 0.0, out[1])
        else:
            sx, sz = uz / ln * half, -ux / ln * half
            pts = [(a[0] - sx, y, a[1] - sz), (a[0] + sx, y, a[1] + sz), (b[0] + sx, y, b[1] + sz), (b[0] - sx, y, b[1] - sz)]
            uv = [(0.0, v[0]), (1.0, v[0]), (1.0, v[1]), (0.0, v[1])]
            want = (0.0, 1.0, 0.0)
        e, f = [pts[1][k] - pts[0][k] for k in range(3)], [pts[2][k] - pts[0][k] for k in range(3)]
        n = (e[1] * f[2] - e[2] * f[1], e[2] * f[0] - e[0] * f[2], e[0] * f[1] - e[1] * f[0])
        base = len(m.verts)
        m.verts.extend((-p[0], -p[2], p[1]) for p in pts)
        quad = [base, base + 1, base + 2, base + 3]
        if sum(n[k] * want[k] for k in range(3)) > 0:                         # Blender's frame is the mirror image of Unity's
            quad.reverse()
            uv.reverse()
        m.faces.append(quad), m.uvs.append(uv), m.mats.append(slot), m.smooth.append(False)
        if slot == self.LANE:                                               # its ends run out in a point: the picture fades across, not along
            for p, w, va in ((a, -1.0, v[0]), (b, 1.0, v[1])):
                reach = min(half * 0.9, 0.45) * w / ln
                sx, sz = uz / ln * half, -ux / ln * half
                tip, mid = (p[0] + ux * reach, y, p[1] + uz * reach), (p[0], y, p[1])
                for sgn, u in ((-1, 0.0), (1, 1.0)):
                    side, k = (p[0] + sx * sgn, y, p[1] + sz * sgn), len(m.verts)
                    tri, tuv = [side, tip, mid], [(u, va), (u, va + 0.2 * w), (0.5, va)]
                    if (tip[0] - side[0]) * (mid[2] - side[2]) - (tip[2] - side[2]) * (mid[0] - side[0]) < 0:
                        tri.reverse(), tuv.reverse()
                    m.verts.extend((-q[0], -q[2], q[1]) for q in tri)
                    m.faces.append([k, k + 1, k + 2]), m.uvs.append(tuv), m.mats.append(slot), m.smooth.append(False)

    @contextlib.contextmanager
    def drawing(self, draws):
        """Leaves the random sequence `draws` numbers further, whatever is drawn inside: what is built after it keeps its shape."""
        after = random.Random()
        after.setstate(self.rng.getstate())
        if draws:
            after.getrandbits(32 * draws)
        yield
        self.rng.setstate(after.getstate())

    def rushes(self, x, y, z, rx, rz, count):
        """Loose straw lying on a floor, denser in its middle: thin strips seen from above only."""
        m, rng = self.m("Straw"), self.rng
        lie = rng.uniform(0.0, math.pi)
        for _ in range(count * 3):
            a, r, t = rng.uniform(0.0, 2.0 * math.pi), rng.random() ** 0.8, lie + rng.gauss(0.0, 0.7)
            cx, cz = x + rx * r * math.cos(a), z + rz * r * math.sin(a)
            ln, w = rng.uniform(0.05, 0.13), rng.uniform(0.0025, 0.0045)
            u, v, h = (math.cos(t), math.sin(t)), (-math.sin(t), math.cos(t)), y + rng.uniform(0.008, 0.03)
            pts = [(cx + u[0] * i * ln + v[0] * j * w, h + (0.01 if i > 0 else 0.0), cz + u[1] * i * ln + v[1] * j * w) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            base, k, s = len(m.verts), rng.random(), rng.uniform(0.35, 0.9)
            m.verts.extend((-p[0], -p[2], p[1]) for p in pts)
            m.faces.append([base, base + 1, base + 2, base + 3])
            m.uvs.append([(k, s), (k, s + 0.1), (k + 0.02, s + 0.1), (k + 0.02, s)]), m.mats.append(self.lib["STRAW"]), m.smooth.append(False)

    def lathe(self, m, o, d, profile, mat, sides=12, smooth=True, turns=2):
        """A turned shape: `profile` is (distance along the axis `d` from `o`, radius), one plank of the wood texture per
        `turns` round it. Closed where the radius is 0."""
        d = self.lib["norm"](d)
        ref = (0.0, 1.0, 0.0) if abs(d[1]) < 0.9 else (1.0, 0.0, 0.0)
        u = self.lib["norm"]((d[1] * ref[2] - d[2] * ref[1], d[2] * ref[0] - d[0] * ref[2], d[0] * ref[1] - d[1] * ref[0]))
        w = (d[1] * u[2] - d[2] * u[1], d[2] * u[0] - d[0] * u[2], d[0] * u[1] - d[1] * u[0])
        base, shift, row = len(m.verts), self.rng.random(), self.rng.randrange(10)
        at = lambda a, r, s: [o[k] + d[k] * a + (u[k] * math.cos(2 * math.pi * s / sides) + w[k] * math.sin(2 * math.pi * s / sides)) * r for k in range(3)]
        for a, r in profile:
            for s in range(sides):
                p = at(a, max(r, 0.0005), s)
                m.verts.append((-p[0], -p[2], p[1]))
        run = 0.0
        for k in range(len(profile) - 1):
            (a0, r0), (a1, r1) = profile[k], profile[k + 1]
            step = math.hypot(a1 - a0, r1 - r0)
            for s in range(sides):
                n = (s + 1) % sides
                quad = [base + k * sides + s, base + k * sides + n, base + (k + 1) * sides + n, base + (k + 1) * sides + s]
                v = lambda q: (row + 0.08 + 0.84 * abs(((q * turns / sides) % 2.0) - 1.0)) / 10.0
                uv = [(shift + run / 2.0, v(s)), (shift + run / 2.0, v(s + 1)), (shift + (run + step) / 2.0, v(s + 1)), (shift + (run + step) / 2.0, v(s))]
                p = [m.verts[i] for i in quad]
                e, f = [p[2][i] - p[0][i] for i in range(3)], [p[3][i] - p[1][i] for i in range(3)]
                nrm = (e[1] * f[2] - e[2] * f[1], e[2] * f[0] - e[0] * f[2], e[0] * f[1] - e[1] * f[0])
                g = 2 * math.pi * (s + 0.5) / sides                       # outward: square to the profile, on the right of its way
                away = [(u[i] * math.cos(g) + w[i] * math.sin(g)) * (a1 - a0) - d[i] * (r1 - r0) for i in range(3)]
                away = (-away[0], -away[2], away[1])
                if sum(nrm[i] * away[i] for i in range(3)) < 0:
                    quad.reverse()
                    uv.reverse()
                m.faces.append(quad), m.uvs.append(uv), m.mats.append(mat), m.smooth.append(smooth)
            run += step

    def cask(self, m, x, y, z, yaw, radius=0.3, length=0.72, tap=True):
        """A coopered cask on its side: staves, a head set in, iron hoops, a tap. Its head looks along +x of `yaw`; `y` is its underside."""
        f = self.lib["Frame"]((x, y + radius, z), yaw)
        o, d, h = f.pt(0.0, 0.0, 0.0), f.ax, length * 0.5
        bulge = lambda a: radius * (1.0 - 0.17 * (a / h) ** 2)
        end = bulge(h)
        stations = (-h, -h * 0.5, 0.0, h * 0.5, h)
        self.lathe(m, o, d, [(-h, 0.0)] + [(a, bulge(a)) for a in stations] + [(h, end - 0.03), (h - 0.03, end - 0.03), (h - 0.03, 0.0)], self.OAK, 14)
        for a, w in ((-0.86, 0.035), (-0.42, 0.028), (0.42, 0.028), (0.86, 0.035)):
            a *= h
            self.lathe(m, o, d, [(a - w * 0.5, bulge(a - w * 0.5) + 0.006), (a + w * 0.5, bulge(a + w * 0.5) + 0.006)], self.lib["TAR"], 14)
        if tap:
            f.box(m, (h - 0.03, -end * 0.72, -0.016), (h + 0.1, -end * 0.72 + 0.034, 0.016), 0, self.BOARD)
            f.box(m, (h + 0.055, -end * 0.72 + 0.034, -0.01), (h + 0.075, -end * 0.72 + 0.09, 0.01), 1, self.BOARD)

    def standing(self, m, x, z, y=0.0, radius=0.29, height=0.82, name=None):
        """The same cask on its end."""
        h = height * 0.5
        bulge = lambda a: radius * (1.0 - 0.17 * (a / h) ** 2)
        end = bulge(h)
        o = (x, y + h, z)
        self.lathe(m, o, (0.0, 1.0, 0.0), [(-h, end)] + [(a, bulge(a)) for a in (-h * 0.5, 0.0, h * 0.5, h)] + [(h, end - 0.03), (h - 0.035, end - 0.03), (h - 0.035, 0.0)], self.OAK, 14)
        for a, w in ((-0.86, 0.035), (-0.42, 0.028), (0.42, 0.028), (0.86, 0.035)):
            a *= h
            self.lathe(m, o, (0.0, 1.0, 0.0), [(a - w * 0.5, bulge(a - w * 0.5) + 0.006), (a + w * 0.5, bulge(a + w * 0.5) + 0.006)], self.lib["TAR"], 14)
        if name:
            self.solid(name, (x - radius, y, z - radius), (x + radius, y + height, z + radius), block=0.05)

    def herbs(self, x, top, z, count=9, long=0.32):
        """A bunch hung to dry from `top`: sprigs tied at the top, fanning out below."""
        hang, rng = self.m("Hang"), self.rng
        self.m("Rope").log((x, top - 0.13, z), (x, top + 0.02, z), 0.006, self.lib["ROPE"], sides=4, rings=2, wobble=0.0)
        for k in range(count):
            t = k * 2.0 * math.pi / count + rng.uniform(-0.3, 0.3)
            ln, out = rng.uniform(0.7, 1.15) * long, 0.12 + 0.12 * (k % 2)
            self.lathe(hang, (x, top - 0.1, z), (out * math.cos(t), -1.0, out * math.sin(t)), [(0.0, 0.006), (ln * 0.45, 0.009), (ln * 0.75, 0.019), (ln, 0.0)], self.HERB, 4, smooth=False)

    def dark_under(self, x0, x1, y, z0, z1):
        """A dark sheet just under a boarded floor, seen from above only: its gaps show no daylit ground."""
        m = self.m("Marks")
        n = len(m.verts)
        m.verts.extend((-x, -z, y) for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1)))
        m.faces.append([n, n + 1, n + 2, n + 3]), m.uvs.append([(0.0, 0.05), (0.1, 0.05), (0.1, 0.06), (0.0, 0.06)]), m.mats.append(self.lib["TAR"]), m.smooth.append(False)

    def tub(self, x, z, y=0.0, radius=0.32, height=0.3, name="Tub"):
        """A low coopered wash tub, open, with water in it."""
        furn, r = self.m("Furniture"), radius
        self.lathe(furn, (x, y, z), (0.0, 1.0, 0.0), [(0.0, 0.0), (0.0, r * 0.9), (height, r), (height, r - 0.025), (height * 0.55, r * 0.96 - 0.025), (height * 0.55, 0.0)], self.OAK, 14, smooth=False)
        for a in (0.05, height - 0.07):
            k = 0.9 + 0.1 * a / height
            self.lathe(furn, (x, y, z), (0.0, 1.0, 0.0), [(a, r * k + 0.006), (a + 0.03, r * k + 0.008)], self.lib["TAR"], 14)
        for s in (-1, 1):
            furn.box((x + s * (r - 0.012) - 0.014, y + height - 0.04, z - 0.06), (x + s * (r - 0.012) + 0.014, y + height + 0.06, z + 0.06), 1, self.OAK)
        self.solid(name, (x - r * 0.9, y, z - r * 0.9), (x + r * 0.9, y + height, z + r * 0.9), block=0.05)

    def side_stool(self, name, x, z, y=0.0, top=0.44, half=0.16):
        """A square stool nobody sits on (it holds a candle)."""
        furn = self.m("Furniture")
        for s in (-1, 1):
            furn.box((x - half, y + top - 0.04, z + (s - 1) * half * 0.5 + 0.001), (x + half, y + top, z + (s + 1) * half * 0.5 - 0.001), 0, self.TOP)
            furn.box((x - half + 0.02, y + 0.15, z + s * (half - 0.045) - 0.012), (x + half - 0.02, y + 0.18, z + s * (half - 0.045) + 0.012), 0, self.OAK)
            for q in (-1, 1):
                furn.beam((x + q * (half - 0.01), y, z + s * (half - 0.01)), (x + q * (half - 0.05), y + top - 0.04, z + s * (half - 0.05)), 0.036, 0.036, self.OAK)
        self.solid(name, (x - half, y, z - half), (x + half, y + top, z + half), block=0.05)

    def goods(self, things):
        """Several goods in the open piece."""
        for thing in things:
            self.good(*thing)

    @classmethod
    def materials(cls, bpy):
        out = cls.IN.materials(bpy)
        for name, tint in MORE_SLOTS:
            m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            m.use_nodes = True
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            if bsdf:
                bsdf.inputs["Roughness"].default_value = 0.9
                bsdf.inputs["Base Color"].default_value = tint
            out.append(m)
        return out


def bind(first, centre, lib):
    """The mixin for one site: `first` = index of its first new slot, `centre` = the prefab's origin (world x, z), `lib` = the
    names of the script it is built on (Frame, norm, TAR, STRAW, ROPE...)."""
    IN = _INSIDE["Surfaces"](first=first)
    names = dict(IN=IN, CENTRE=tuple(centre), lib={k: lib[k] for k in ("Frame", "norm", "TAR", "STRAW", "ROPE")})
    names.update({n.upper(): IN.slot("In_" + n) for n in ("Timber", "Stone", "Soot", "Lime", "Board", "Top", "Oak")})
    names.update(zip(("PAINT", "MARK_SOOT", "MUD", "LANE", "MEAT", "HERB"), range(IN.end, IN.end + len(MORE_SLOTS))))
    return type("SiteDressing", (Dressing,), names), IN


Room = _INSIDE["Room"]
