"""Inside and outside of a script-built camp building: gives the faces that look into a room their own material slots, so a
room can wear the interior kit's materials (Art/Environment/Interior) while the accepted outside keeps the camp's.

No bpy: it works on the site scripts' `Mesh` collectors before `to_object` (and on anything with the same fields: `verts` in
Blender's frame, `faces`, `uvs`, `mats`, `smooth`). It lives beside build_warehouse.py because every site script loads that one.

    import runpy                                                     # as the scripts load each other
    _IN = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_surfaces.py"), run_name="interior_lib")
    Surfaces, Room = _IN["Surfaces"], _IN["Room"]

    IN = Surfaces(first=18)                                          # the index of the first new slot: len(all_slots()) before it
    ...
    # once per piece, when its meshes are complete, in the frame its boxes are written in (Unity's: x, y up, z)
    rooms = [Room(x0, x1, y0, y1, z0, z1), Room(..., roof=("x", ridge_z, peak_y, tan))]
    IN.piece(site.pieces["House"]["meshes"], rooms, hearths=[(x0, x1, y0, y1, z0, z1)], lime=[...])
    ...
    mats = all_slots() + IN.materials(bpy)                           # slots named In_Wall, In_Floor, ... in this order

A **Room** is the air of a room: a box that reaches the *middle line* of its walls, its floor's top and its ceiling's (or, with
`roof`, the slopes over it). A face belongs to the room when its middle, pushed `push` (2 cm) along its normal, is in the air of a
room, and still is `reach` (15 cm) further on: the outer face of a wall whose line the box overshoots a little looks out of it.
A whole house may be one room: a partition is thinner than its two faces are far apart, so both its sides look inside.
Boxes with a margin (the `room*` anchors, 0.1 m short of the walls' lines) go through `rooms_of(anchors, grow=0.1)`.

A post, a plate or a roof board may stand on the wall's line, half in, half out: `cut=True` cuts such a face (flat ones only) at
the room's planes, so each half gets its own slot. It adds 2 triangles or so to each; `cut=("Frame", "Roof")`, the default, only
does it in the parts where the seam shows. Without it the face goes to the side its middle is on.

What a face becomes: `RULES`, by the part's name and the slot it had, else by the slot alone; a wood face of a floor part that
looks down is the ceiling below it. Slots that are not named there keep theirs (iron, rope, cloth, straw, clay, tar).
Rough stones that a room sees are settled first (`settle`): their joints close, without a triangle more.
Stone inside is mapped again in level courses (1 m per UV unit): `course_uv` in build_warehouse.py does it for the slot `Wh_Rubble`.
"""
import collections
import math

SLOTS = ("In_Wall", "In_Floor", "In_Timber", "In_RoofUnder", "In_Stone", "In_Soot", "In_Lime", "In_Board", "In_Top", "In_Oak")
WALL, FLOOR_, TIMBER, ROOF, STONE, SOOT, LIME, BOARD, TOP, OAK = range(len(SLOTS))
TINT = {"In_Wall": (0.12, 0.1, 0.08), "In_Floor": (0.2, 0.17, 0.13), "In_Timber": (0.04, 0.03, 0.025), "In_RoofUnder": (0.06, 0.05, 0.04), "In_Stone": (0.16, 0.16, 0.15),
        "In_Soot": (0.05, 0.05, 0.05), "In_Lime": (0.35, 0.33, 0.28), "In_Board": (0.12, 0.1, 0.08), "In_Top": (0.26, 0.2, 0.14), "In_Oak": (0.05, 0.035, 0.025)}

# the camp's slots, by index (build_warehouse.py, then build_garrison.py)
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP, LOG, LOGTIP = range(12)
BOARDS = (WOOD, SHINGLE, PALE, LOG)
FLOORS = ("Floor", "Upper", "Deck", "Steps")
RULES = {                                      # part's name -> slot it had -> slot it gets
    "Walls": dict.fromkeys(BOARDS, WALL),
    "Floor": dict.fromkeys(BOARDS + (FRAME,), FLOOR_),
    "Upper": dict.fromkeys(BOARDS + (FRAME,), FLOOR_),
    "Deck": dict.fromkeys(BOARDS + (FRAME,), FLOOR_),
    "Steps": dict.fromkeys(BOARDS + (FRAME,), FLOOR_),
    "Roof": {WOOD: ROOF, SHINGLE: ROOF, PALE: ROOF, LOG: ROOF, FRAME: TIMBER, TAR: TIMBER},
    "Furniture": {**dict.fromkeys(BOARDS, BOARD), FRAME: OAK},
    "Frame": {TAR: TIMBER},                    # a hearth's beam
}
ANY = {WOOD: BOARD, SHINGLE: BOARD, PALE: BOARD, LOG: TIMBER, FRAME: TIMBER, RUBBLE: STONE}


class Room:
    """The air of a room: x0, x1, y0, y1, z0, z1 in the piece's frame; `roof`: one or more (axis the ridge runs along,
    the ridge's place across, its height, tan): the underside of the boards over the room."""

    def __init__(self, x0, x1, y0, y1, z0, z1, roof=None):
        self.box = (min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1), min(z0, z1), max(z0, z1))
        roofs = [] if roof is None else [roof] if isinstance(roof[0], str) else list(roof)
        self.planes = []                                             # (a, b, c, d): the air is where a x + b y + c z <= d
        for axis in range(3):
            for sign, v in ((-1, self.box[axis * 2]), (1, self.box[axis * 2 + 1])):
                n = [0.0, 0.0, 0.0]
                n[axis] = float(sign)
                self.planes.append((n[0], n[1], n[2], sign * v))
        for along, across, peak, tan in roofs:
            f = 1.0 / math.hypot(1.0, tan)
            for s in (-1.0, 1.0):                                    # y <= peak - s * (c - across) * tan
                n = [0.0, f, s * tan * f] if along == "x" else [s * tan * f, f, 0.0]
                self.planes.append((n[0], n[1], n[2], (peak + s * across * tan) * f))

    def holds(self, p):
        return all(a * p[0] + b * p[1] + c * p[2] <= d + 1e-6 for a, b, c, d in self.planes)

    def meets(self, lo, hi):
        b = self.box
        return all(hi[k] >= b[k * 2] and lo[k] <= b[k * 2 + 1] for k in range(3))


def rooms_of(anchors, grow=0.1, names=None, down=0.0, up=0.0):
    """Rooms from a parts file's `room*` anchors (x0, x1, y0, y1, z0, z1), brought out to their walls' lines."""
    return [Room(a[0] - grow, a[1] + grow, a[2] - down, a[3] + up, a[4] - grow, a[5] + grow)
            for n, a in anchors.items() if (n in names if names else n.startswith("room")) and len(a) == 6]


def _unity(v):
    return (-v[0], v[2], -v[1])                                      # the inverse of build_warehouse's to_blender


def _normal(p):
    """Outward normal, in Unity's frame, of a face wound for Blender (the two frames are mirror images)."""
    n = [0.0, 0.0, 0.0]                                              # Newell: right for bent quads too
    for b, a in zip(p, p[1:] + p[:1]):
        n[0] += (a[1] - b[1]) * (a[2] + b[2])
        n[1] += (a[2] - b[2]) * (a[0] + b[0])
        n[2] += (a[0] - b[0]) * (a[1] + b[1])
    ln = math.sqrt(sum(c * c for c in n)) or 1.0
    return [c / ln for c in n]


def _within(p, box, pad=0.0):
    return all(box[k * 2] - pad <= p[k] <= box[k * 2 + 1] + pad for k in range(3))


class Surfaces:
    def __init__(self, first, rules=None, push=0.02, reach=0.15):
        self.first, self.push, self.reach = first, push, reach
        self.rules = {k: dict(v) for k, v in RULES.items()}
        for part, more in (rules or {}).items():
            self.rules.setdefault(part, {}).update(more)
        self.count = collections.Counter()

    @property
    def end(self):
        """The first index after the new slots."""
        return self.first + len(SLOTS)

    def slot(self, name):
        """The material index of a new slot, for faces a script builds with it."""
        return self.first + SLOTS.index(name)

    def materials(self, bpy):
        out = []
        for name in SLOTS:
            m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            m.use_nodes = True
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            if bsdf:
                bsdf.inputs["Roughness"].default_value = 0.9
                bsdf.inputs["Base Color"].default_value = TINT[name] + (1.0,)
            out.append(m)
        return out

    def piece(self, meshes, rooms, hearths=(), lime=(), cut=("Frame", "Roof"), skip=(), min_cut=0.03):
        """Every part of a piece. Returns {part: (faces inside, faces in all, triangles added)}."""
        out = {}
        for part, mesh in meshes.items():
            if part not in skip and mesh.faces:
                out[part] = self.split(mesh, part, rooms, hearths, lime, cut, min_cut)
        return out

    def split(self, mesh, part, rooms, hearths=(), lime=(), cut=("Frame", "Roof"), min_cut=0.03):
        """Remaps one mesh's faces. `hearths`: boxes whose stone and tarred faces are soot; `lime`: boxes whose wall boards
        are limewashed (their middle is in the box)."""
        table = self.rules.get(part, {})
        self.settle(mesh, rooms)
        P = [_unity(v) for v in mesh.verts]
        faces, uvs, mats, smooth = [], [], [], []
        inside = added = 0
        for face, uv, mat, soft in zip(mesh.faces, mesh.uvs, mesh.mats, mesh.smooth):
            pts = [P[i] for i in face]
            lo, hi = [min(p[k] for p in pts) - 0.05 for k in range(3)], [max(p[k] for p in pts) + 0.05 for k in range(3)]
            near = [r for r in rooms if r.meets(lo, hi)]
            new = table.get(mat, ANY.get(mat))
            sooty = mat in (RUBBLE, TAR) and hearths
            if not near or (new is None and not sooty) or mat >= self.first:
                faces.append(face), uvs.append(uv), mats.append(mat), smooth.append(soft)
                continue
            n = _normal(pts)
            bits = [(list(face), list(uv))]
            if (cut is True or cut and part in cut) and not soft:
                bits = self._cut(mesh, P, bits, n, near, min_cut)
                added += sum(len(b[0]) - 2 for b in bits) - (len(face) - 2)
            for f, t in bits:
                q = [P[i] for i in f]
                c = [sum(p[k] for p in q) / len(q) + n[k] * self.push for k in range(3)]
                home = next((r for r in near if r.holds(c)), None)
                if home is not None:                                 # an outer face just inside a room's line looks out of it
                    c2 = [c[k] + n[k] * (self.reach - self.push) for k in range(3)]
                    home = home if any(r.holds(c2) for r in rooms) else None
                m = mat
                if home is not None:
                    inside += 1
                    if sooty and any(_within(c, h) for h in hearths):
                        m = self.first + SOOT
                    elif new is not None:
                        k = new
                        if k == FLOOR_ and n[1] < -0.7:
                            k = ROOF
                        elif k == WALL and any(_within(c, b) for b in lime):
                            k = LIME
                        m = self.first + k
                    if m - self.first in (STONE, SOOT, LIME):
                        t = self.courses(q, n)
                    self.count[(part, SLOTS[m - self.first] if m >= self.first else "kept")] += len(f) - 2
                faces.append(f), uvs.append(t), mats.append(m), smooth.append(soft)
        mesh.faces, mesh.uvs, mesh.mats, mesh.smooth = faces, uvs, mats, smooth
        return inside, len(faces), added

    def settle(self, mesh, rooms, rough=0.35, lap=(0.03, 0.018)):
        """Closes the joints of the rough stones a room sees. Their corners are drawn at random (`jitter`), which leaves wedges
        between them; the wall's body lies 8 to 15 cm behind, so by lamplight each wedge is a black hole. A stone with a face in a
        room keeps `rough` of its corners' play and laps its neighbours by `lap` (along the wall, up it). Its face also comes
        within `rough` of the wall's own plane (some stand 5 cm proud): beside a lamp each step throws a shadow as black as a
        hole. No triangle is added, and a stone that only the outside sees stays as it was."""
        found = []
        for base, origin, axes, half, local in getattr(mesh, "stones", ()):
            home = None
            for a in (2, 0):                                         # a wall stone looks out of its third axis, an end stone of its first
                for s in (-1.0, 1.0):
                    n = [axes[a][k] * s for k in range(3)]
                    c = [origin[k] + n[k] * (half[a] + self.push) for k in range(3)]
                    if home is None and any(r.holds(c) for r in rooms) and any(
                            r.holds([c[k] + n[k] * (self.reach - self.push) for k in range(3)]) for r in rooms):
                        home, out = a, n
            if home is None or base + 8 > len(mesh.verts):
                continue
            found.append((base, axes, half, local, home, out, sum(origin[k] * out[k] for k in range(3)) + half[home]))
        shift, walls = {}, {}
        for base, _, _, _, _, out, depth in found:
            walls.setdefault(tuple(round(c, 1) + 0.0 for c in out), []).append((depth, base))
        for stones in walls.values():
            stones.sort()
            start = 0
            for k in range(1, len(stones) + 1):                       # walls that look the same way stand well apart
                if k == len(stones) or stones[k][0] - stones[k - 1][0] > 0.05:
                    plane = stones[(start + k - 1) // 2][0]
                    for depth, base in stones[start:k]:
                        shift[base] = (plane - depth) * (1.0 - rough) if abs(plane - depth) < 0.1 else 0.0
                    start = k
        for base, axes, half, local, home, out, _ in found:
            for i in range(8):
                move = [out[k] * shift[base] for k in range(3)]
                for a in range(3):
                    s = 1.0 if (i >> a) & 1 else -1.0
                    d = (local[i][a] - s * half[a]) * (rough - 1.0) + (0.0 if a == home else s * lap[1 if a == 1 else 0])
                    move = [move[k] + axes[a][k] * d for k in range(3)]
                v = mesh.verts[base + i]
                mesh.verts[base + i] = (v[0] - move[0], v[1] - move[2], v[2] + move[1])
        return len(found)

    @staticmethod
    def courses(pts, n):
        """UVs from the place in the piece, 1 m per unit, level: what `course_uv` of build_warehouse.py does for `Wh_Rubble`."""
        a = [abs(c) for c in n]
        if a[1] > max(a[0], a[2]) * 0.8:
            return [(p[0], p[2]) for p in pts]
        return [(p[2], p[1]) for p in pts] if a[0] > a[2] else [(p[0], p[1]) for p in pts]

    def _cut(self, mesh, P, bits, n, rooms, least):
        """Cuts a flat face at the planes of the rooms it lies in and out of. A corner on the cut is a new vertex."""
        for room in rooms:
            for a, b, c, d in room.planes:
                if abs(a * n[0] + b * n[1] + c * n[2]) > 0.98:       # the face lies along the plane
                    continue
                push = (a * n[0] + b * n[1] + c * n[2]) * self.push
                out = []
                for f, t in bits:
                    s = [a * P[i][0] + b * P[i][1] + c * P[i][2] + push - d for i in f]
                    if min(s) > -least or max(s) < least or not self._crosses(room, P, f, n, s):
                        out.append((f, t))
                        continue
                    sides = ([], [])
                    for i in range(len(f)):
                        j = (i + 1) % len(f)
                        sides[0 if s[i] <= 0 else 1].append((f[i], t[i]))
                        if (s[i] <= 0) != (s[j] <= 0):
                            k = s[i] / (s[i] - s[j])
                            v = len(P)
                            mesh.verts.append(tuple(mesh.verts[f[i]][q] + (mesh.verts[f[j]][q] - mesh.verts[f[i]][q]) * k for q in range(3)))
                            P.append(_unity(mesh.verts[v]))
                            uv = tuple(t[i][q] + (t[j][q] - t[i][q]) * k for q in range(2))
                            sides[0].append((v, uv))
                            sides[1].append((v, uv))
                    for side in sides:
                        out.append(([v for v, _ in side], [u for _, u in side]))
                bits = out
        return bits

    def _crosses(self, room, P, f, n, s):
        """Whether the part of the face on the room's side of the plane is in the room at all."""
        k = [i for i, v in enumerate(s) if v <= 0]
        pts = [P[f[i]] for i in k]
        for i in range(len(f)):
            j = (i + 1) % len(f)
            if (s[i] <= 0) != (s[j] <= 0):
                q = s[i] / (s[i] - s[j])
                pts.append(tuple(P[f[i]][m] + (P[f[j]][m] - P[f[i]][m]) * q for m in range(3)))
        c = [sum(p[m] for p in pts) / len(pts) + n[m] * self.push for m in range(3)]
        lo, hi = [min(p[m] for p in pts) for m in range(3)], [max(p[m] for p in pts) for m in range(3)]
        if room.holds(c):
            return True
        return room.meets([v + 0.02 for v in lo], [v - 0.02 for v in hi]) and all(
            min(a * p[0] + b * p[1] + c_ * p[2] - d for p in pts) < 0 for a, b, c_, d in room.planes)
