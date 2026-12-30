"""Renders of the built model from the concept pack's eight cameras, with the game's textures, and its checks. Nothing is saved but images.
blender -b FortDungeon.blend -P dungeon_views.py -- "<out dir>" [view ids | check]
The underkeep and the fort's walls come from ../../fort walls (the old bars and their black sheet left out)."""
import json, math, os, random, sys
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:]
OUT, ONLY = args[0], set(args[1:])
os.makedirs(OUT, exist_ok=True)
ENV = os.path.normpath(os.path.join(HERE, "..", "..", "..", ".."))
WALLS = os.path.join(ENV, "Fort", "models", "fort walls")
U, D = 0.3, -7.0
P = json.load(open(os.path.join(HERE, "..", "FortDungeon.json")))
scene = bpy.context.scene
OURS = [o for o in bpy.data.objects if o.name.startswith("FortDungeon_")]
if not OURS:                                                 # a .blend written as a library holds no scene
    with bpy.data.libraries.load(os.path.join(HERE, "FortDungeon.blend")) as (src, dst):
        dst.objects = list(src.objects)
    OURS = list(dst.objects)


def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c


UPPER, DEEP, BAILEY, KEEP, LIGHTS, STAND = (coll(n) for n in ("Upper", "Deep", "Bailey", "Keep", "Lights", "StandIns"))
COLL = {}
BY = {o.name[len("FortDungeon_"):]: o for o in OURS}


def level(p):
    y = p["position"][1] + 10.0
    return BAILEY if y > 9 else DEEP if y < -3 else UPPER


for p in P["pieces"]:
    for m in p["meshes"]:
        o = BY[m["object"]]
        o.location = (25 + p["position"][0], -52 + p["position"][2], 10 + p["position"][1])
        o.rotation_euler = (0, 0, math.pi)                   # the export's frame is turned half round (to_blender)
        c = level(p)
        COLL[o.name] = c
        for old in list(o.users_collection):
            old.objects.unlink(o)
        c.objects.link(o)

# --- the game's materials --------------------------------------------------------------------------
FT, CV, HV = os.path.join(ENV, "Fort", "Textures"), os.path.join(ENV, "Cave", "Textures"), os.path.normpath(os.path.join(ENV, "..", "..", "..", "Hivemind", "HDRP(Default)", "MedievalFantasyVillage", "Art", "Textures"))
WOODT = (os.path.join(HV, "T_ModularWood_Basecolor.png"), os.path.join(HV, "T_ModularWood_Normal.png"))
TEX = {"Ft_Old": (FT + "/T_Fort_Masonry.png", FT + "/T_Fort_Masonry_N.png", (.74, .76, .76), 1.2), "Ft_Dressed": (FT + "/T_Fort_Dressed.png", FT + "/T_Fort_Dressed_N.png", (.7, .72, .72), 1),
       "Ft_Worn": (FT + "/T_Fort_Worn.png", FT + "/T_Fort_Worn_N.png", (.6, .63, .66), 1), "Ft_Ancient": (CV + "/T_Cave_CutStone.png", CV + "/T_Cave_CutStone_N.png", (.44, .47, .52), .6),
       "Ft_Band": (CV + "/T_Cave_Inscription.png", CV + "/T_Cave_CutStone_N.png", (.6, .65, .73), .6),
       "Wh_Wood": (*WOODT, (1.3, 1.28, 1.26), 1), "Wh_Frame": (*WOODT, (.95, .93, .91), 1), "In_Oak": (*WOODT, (1.0, .92, .84), 1), "In_Board": (*WOODT, (1.35, 1.25, 1.1), 1), "In_Top": (*WOODT, (1.6, 1.5, 1.35), 1),
       "In_Timber": (*WOODT, (.95, .9, .85), 1), "In_Wall": (*WOODT, (1.2, 1.1, 1.0), 1)}
INT = os.path.join(ENV, "Interior", "textures")
HAY = os.path.join(HV, "..", "..", "..", "..", "HouseForge_01", "HDRP (Default)", "Art", "Viking_Village_Props", "Textures", "TT_Hay_01a", "T_Hay_01a_A.png")
CUT = {"Fd_Straw": (FT + "/T_Fort_DungeonStraw.png", (1.35, 1.3, 1.2)), "Fd_Moss": (os.path.join(ENV, "Wilds", "Textures", "T_Wilds_Moss_D.png"), (.95, .95, .8))}
CLOTH = {"Fd_Blanket": ("T_Int_Wool", (.68, .66, .62), 2), "Fd_Sack": ("T_Int_Linen", (.72, .67, .57), 2), "Fd_Linen": ("T_Int_Linen", (.86, .83, .75), 2), "Fd_Leather": ("T_Int_Leather", (1, 1, 1), 2)}
DG = FT + "/T_Fort_Dungeon"
TEX.update({"Fd_Block": (DG + "Blocks.png", DG + "Blocks_N.png", (.8, .82, .83), 1), "Ft_Worn": (DG + "Stone.png", DG + "Stone_N.png", (.7, .72, .73), 1), "Ft_Old": (DG + "Rubble.png", DG + "Rubble_N.png", (.8, .8, .8), 1)})
TEX["Fd_Band"] = (TEX["Ft_Band"][0], TEX["Ft_Band"][1], (.83, .84, .84), .6)
# --- the fort round it -----------------------------------------------------------------------------
with bpy.data.libraries.load(os.path.join(WALLS, "Source~", "FortWalls.blend")) as (src, dst):
    dst.objects = [n for n in src.objects if "Underkeep" in n or not ONLY or ONLY & {"U8", "X7"}]
fort = {o.name.split(".")[0]: o for o in dst.objects}
for p in json.load(open(os.path.join(WALLS, "FortWalls.json")))["pieces"]:
    under = p["name"].startswith("Underkeep")
    if not under and ONLY and not ONLY & {"U8", "X7"}:
        continue
    for m in p["meshes"]:
        o = fort["FortWalls_" + m["object"]]
        o.location = (25 + p["position"][0], -52 + p["position"][2], 10 + p["position"][1])
        o.rotation_euler = (0, 0, math.pi)
        (KEEP if under else BAILEY).objects.link(o)
        if p["name"] == "Underkeep" and m["part"] in ("Tower", "Iron"):   # the bars and the black behind them go
            me = o.data
            gone = []
            for f in me.polygons:
                q = o.location + Vector((-f.center.x, -f.center.y, f.center.z))
                if q.x > 8.19 and -41.6 < q.y < -38.4 and q.z < 3.3 and (m["part"] == "Iron" or me.materials[f.material_index].name.startswith("Ft_Dark")):
                    gone.append(f.index)
            import bmesh
            bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
            bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context='FACES')
            bm.to_mesh(me); bm.free()
lin = lambda v: ((v + .055) / 1.055) ** 2.4 if v > .04045 else v / 12.92
for m in bpy.data.materials:
    key = m.name.split(".")[0]
    if not m.use_nodes or "Principled BSDF" not in m.node_tree.nodes:
        continue
    nt, b = m.node_tree, m.node_tree.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = .88
    b.inputs["Specular IOR Level"].default_value = .3
    if key in TEX and "check" not in ONLY:
        col, nrm, tint, power = TEX[key]
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(col, check_existing=True)
        x = nt.nodes.new("ShaderNodeVectorMath"); x.operation = 'MULTIPLY'; x.inputs[1].default_value = [lin(v) for v in tint]
        nt.links.new(t.outputs["Color"], x.inputs[0]); nt.links.new(x.outputs[0], b.inputs["Base Color"])
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(nrm, check_existing=True); n.image.colorspace_settings.name = "Non-Color"
        k = nt.nodes.new("ShaderNodeNormalMap"); k.inputs["Strength"].default_value = power
        nt.links.new(n.outputs["Color"], k.inputs["Color"]); nt.links.new(k.outputs["Normal"], b.inputs["Normal"])
    elif key in CUT and "check" not in ONLY:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(CUT[key][0], check_existing=True)
        x = nt.nodes.new("ShaderNodeVectorMath"); x.operation = 'MULTIPLY'; x.inputs[1].default_value = CUT[key][1]
        nt.links.new(t.outputs["Color"], x.inputs[0]); nt.links.new(x.outputs[0], b.inputs["Base Color"])
        if key == "Fd_Moss": nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"])
    elif key in CLOTH and "check" not in ONLY:
        col, tint, scale = CLOTH[key]
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(INT, col + "_BaseColor.png"), check_existing=True)
        g = nt.nodes.new("ShaderNodeUVMap"); q = nt.nodes.new("ShaderNodeVectorMath"); q.operation = 'SCALE'; q.inputs["Scale"].default_value = scale
        x = nt.nodes.new("ShaderNodeVectorMath"); x.operation = 'MULTIPLY'; x.inputs[1].default_value = [lin(v) for v in tint]
        nt.links.new(g.outputs[0], q.inputs[0]); nt.links.new(q.outputs[0], t.inputs[0]); nt.links.new(t.outputs["Color"], x.inputs[0]); nt.links.new(x.outputs[0], b.inputs["Base Color"])
    elif key in ("In_MarkLane", "In_MarkSoot"):              # a faint stain, fading across
        g = nt.nodes.new("ShaderNodeUVMap"); s = nt.nodes.new("ShaderNodeSeparateXYZ"); r = nt.nodes.new("ShaderNodeMath"); r.operation = 'PINGPONG'; r.inputs[1].default_value = .5
        q = nt.nodes.new("ShaderNodeMath"); q.operation = 'MULTIPLY'; q.inputs[1].default_value = .55 if key == "In_MarkLane" else .8
        nt.links.new(g.outputs[0], s.inputs[0]); nt.links.new(s.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], q.inputs[0]); nt.links.new(q.outputs[0], b.inputs["Alpha"])
        m.surface_render_method = 'BLENDED'

bpy.context.view_layer.update()


# --- checks ----------------------------------------------------------------------------------------
def check():
    """Rays from every room: none may leave through a gap or meet the back of a face. Then the sizes that the game asks for."""
    verts, faces, names = [], [], []
    shells = [o for o in OURS + list(KEEP.objects) if not any(o.name.endswith(s) for s in ("_Marks", "_Straw", "_Hang", "_Cloth", "_Iron", "_Bars", "_Furniture"))]
    for o in shells:
        base = len(verts)
        verts += [o.matrix_world @ v.co for v in o.data.vertices]
        for f in o.data.polygons:
            faces.append([base + i for i in f.vertices]); names.append(o.name)
    boxes = []
    for p in P["pieces"]:
        for c in p["colliders"] + p["walk"]:
            boxes.append((p, c))
    from mathutils import Matrix, Euler
    def inside(q, pad=0.0, skip=()):
        out = []
        for p, c in boxes:
            if c["name"] in skip: continue
            l = Vector(q) - Vector((25 + p["position"][0], 10 + p["position"][1], -52 + p["position"][2])) - Vector(c["centre"])
            ex, ey, ez = (math.radians(a) for a in c["euler"])
            r = Matrix.Rotation(ey, 3, 'Y') @ Matrix.Rotation(ex, 3, 'X') @ Matrix.Rotation(ez, 3, 'Z')
            l = r.transposed() @ l
            if all(abs(l[i]) < c["size"][i] * .5 + (pad if i != 1 else 0) for i in range(3)): out.append(p["name"] + "/" + c["name"])
        return out
    tree = BVHTree.FromPolygons(verts, faces)
    ways_out = {}
    rng, bad, rays, dark = random.Random(5), {}, 0, 0
    rooms = {k[4:]: v for k, v in P["anchors"].items() if k.startswith("room")}
    rooms.update({"StairTop": [35.6, 37.8, -44, -42.5, U, 3.0], "StairMid": [35.7, 37.7, -51.5, -50.5, -3.0, -1.2], "StairLow": [35.6, 37.8, -59.5, -57.5, D, -4.6],
                  "UpLobby": [26.5, 28.4, -48, -47.7, U, 3.0], "UpTurn": [24.1, 28.4, -56.3, -54.9, 5.3, 7.7], "UpFlight": [24.1, 26.0, -51.5, -50.5, 8.2, 10.0], "Shelter": [24.1, 26.0, -48, -46.5, 10.1, 12.0]})
    for name, (x0, x1, z0, z1, f, c) in rooms.items():
        for _ in range(1500):
            o = Vector((rng.uniform(x0 + .1, x1 - .1), rng.uniform(z0 + .1, z1 - .1), rng.uniform(f + .15, c - .1)))
            v = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
            rays += 1
            at, seen = o, None
            for _hop in range(40):                           # the game draws no back faces: a ray goes on through them
                hit, n, i, dist = tree.ray_cast(at, v, 200)
                if hit is None or n.dot(v) < 0: break
                seen = seen or names[i]
                at = hit + v * 1e-4
            dark += hit is not None and "Hood" in names[i]
            why = "leaves past " + str(seen) if hit is None else None
            if why and not inside((o.x, o.z, o.y)):
                ways_out.setdefault((name, why), []).append(v)
                bad.setdefault((name, why), []).append(tuple(round(q, 2) for q in at))
    print("CHECK rays", rays, "end on the black box", dark, "bad", sum(map(len, bad.values())))
    for k, v in sorted(bad.items(), key=lambda kv: -len(kv[1]))[:16]:
        print("  ", k, len(v), v[:3], [tuple(round(q, 2) for q in d) for d in ways_out.get(k, [])[:3]])
    lights = {}
    for p in P["pieces"]:
        for l in p["lanterns"]:
            y = 10 + p["position"][1] + l["position"][1]
            lights.setdefault("bailey" if y > 9 else "upper" if y > -.4 else "deep", []).append(l["name"])
    print("CHECK lanterns", {k: len(v) for k, v in lights.items()}, [l["name"] for p in P["pieces"] for l in p["lanterns"] if not l.get("allHours")])
    groups = {}
    for k, v in P["triangles"].items():
        g = k.split("_")[0]; groups[g] = groups.get(g, 0) + v
    print("CHECK triangles", P["total"], sorted(groups.items(), key=lambda q: -q[1]))
    for d in P["doors"]:
        if d["width"] < 1.0 or d["height"] < 2.05: print("  small door", d["name"], d["width"], d["height"])
    # colliders: is every named spot clear for a standing man, and are the slots open?
    # the fort's own stone must stay out of the rooms
    with bpy.data.libraries.load(os.path.join(WALLS, "Source~", "FortWalls.blend")) as (src, dst):
        dst.objects = list(src.objects)
    other = {o.name.split(".")[0]: o for o in dst.objects}
    for p in json.load(open(os.path.join(WALLS, "FortWalls.json")))["pieces"]:
        for m in p["meshes"]:
            for v in other["FortWalls_" + m["object"]].data.vertices:
                a, c = math.radians(p["yaw"]), (-v.co.x, -v.co.y)
                x, z, y = 25 + p["position"][0] + c[0] * math.cos(a) + c[1] * math.sin(a), -52 + p["position"][2] - c[0] * math.sin(a) + c[1] * math.cos(a), 10 + p["position"][1] + v.co.z
                got = [k for k, (x0, x1, z0, z1, f, t) in rooms.items() if x0 + .02 < x < x1 - .02 and z0 + .02 < z < z1 - .02 and f + .02 < y < t - .02]
                if got: print("  the fort's", m["object"], "stands in", got, (round(x, 2), round(z, 2), round(y, 2))); break
    vs, fs, ns = [], [], []                                  # and no large face may cross one
    for p in json.load(open(os.path.join(WALLS, "FortWalls.json")))["pieces"]:
        a = math.radians(p["yaw"])
        for m in p["meshes"]:
            me, n0 = other["FortWalls_" + m["object"]].data, len(vs)
            for v in me.vertices:
                c = (-v.co.x, -v.co.y)
                vs.append((25 + p["position"][0] + c[0] * math.cos(a) + c[1] * math.sin(a), -52 + p["position"][2] - c[0] * math.sin(a) + c[1] * math.cos(a), 10 + p["position"][1] + v.co.z))
            for f in me.polygons: fs.append([n0 + i for i in f.vertices]); ns.append(m["object"])
    big = BVHTree.FromPolygons(vs, fs)
    for k, (x0, x1, z0, z1, f, t) in rooms.items():
        q = [(x, z, y) for x in (x0 + .02, x1 - .02) for z in (z0 + .02, z1 - .02) for y in (f + .02, t - .02)]
        cross = {ns[j] for _, j in BVHTree.FromPolygons(q, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]).overlap(big)}
        if cross: print("  fort stone crosses", k, cross)
    print("CHECK fort faces", len(fs), "lowest", round(min(v[2] for v in vs), 2))
    for d in P["doors"]:                                     # each leaf turns a quarter turn to the right, seen from above
        hx, hy, hz = d["hinge"]
        hits = {}
        for deg in range(6, 91, 6):
            c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
            ax, az = d["along"]
            vx, vz = ax * c + az * s, az * c - ax * s
            for part in (.35, .6, .8, 1.0):
                for h in (.12, .5, 1.0, 1.6, d["height"] - .03):
                    for n in inside((hx + vx * d["width"] * part, hy + h, hz + vz * d["width"] * part)):
                        if not n.startswith(d["piece"] + "/"): hits.setdefault(n, deg)
        if hits: print("  door", d["name"], "meets", hits)
    print("CHECK doors", len(P["doors"]), "spots", len(P["spots"]))
    for s in P["spots"]:
        x, y, z = s["world"]
        got = {n for h in (.3, .9, 1.7) for a in range(8) for n in inside((x + .3 * math.cos(a * math.pi / 4), y + h, z + .3 * math.sin(a * math.pi / 4)))}
        if got: print("  spot blocked", s["name"], got)
        if not inside((x, y - .1, z)): print("  no floor under", s["name"])
    for k, v in P["anchors"].items():
        if k.startswith("slot"):
            for f in (.15, .5, .85):
                g = inside((v[0] + (v[1] - v[0]) * f, (v[3] + v[4]) / 2, v[2]))
                if g: print("  slot shut", k, g)
    for r in P["restricted"]:
        if min(r["size"]) <= 0: print("  bad restricted", r)
    # a man walks the middle of every way, 0.25 m to each side, doors aside
    leaves = ("Leaf",)
    for k, v in rooms.items():
        if k.startswith("Way"):
            x0, x1, z0, z1, f, c = v
            along_x = k in ("WayHall", "WayDown", "WayDeep", "WayAisle", "WayWaking", "WayStudy")
            mid = ((x0 + x1) / 2, (z0 + z1) / 2)
            if "Cell" in k or "Lockup" in k: mid = (x1 - .6 if "Cell" in k else x0 + .6, mid[1])
            free, stop = 0, set()
            for off in [q * .05 for q in range(-9, 10)]:
                hits = {n for t in (-.8, -.4, 0, .4, .8) for h in (.1, 1.0, 2.05) for n in inside((mid[0] + (t if along_x else off), f + h, mid[1] + (off if along_x else t)), skip=leaves)}
                stop |= hits
                if not hits: free += 1
                continue
                if all(not inside((mid[0] + (t if along_x else off), f + h, mid[1] + (off if along_x else t)), skip=leaves) for t in (-.8, -.4, 0, .4, .8) for h in (.1, 1.0, 2.05)): free += 1
            print("  way %-14s head %.2f free %.2f m" % (k, c - f, free * .05), stop) if free < 19 else None


if "check" in ONLY:
    check(); sys.exit()

# --- stand-ins for the kit's prefabs ----------------------------------------------------------------
def mat(name, col, glow=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = .7
    if glow: b.inputs["Emission Color"].default_value = (*col, 1); b.inputs["Emission Strength"].default_value = glow
    return m
M = dict(glow=mat("V_glow", (1, .62, .22), 5), iron=mat("V_iron", (.03, .03, .03)), clay=mat("V_clay", (.25, .13, .07)), paper=mat("V_paper", (.6, .55, .42)), man=mat("V_man", (.2, .16, .12)), skin=mat("V_skin", (.45, .28, .2)), ground=mat("V_ground", (.06, .07, .03)), path=mat("V_path", (.09, .065, .04)))

def shape(kind, at, size, m, c, yaw=0):
    if kind == "box": bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    elif kind == "ball": bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=.5, location=at)
    else: bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=.5, depth=1, location=at)
    o = bpy.context.object; o.scale = size; o.rotation_euler = (0, 0, math.radians(yaw)); o.data.materials.append(M[m])
    for q in list(o.users_collection): q.objects.unlink(o)
    c.objects.link(o); return o

LAMPS = []
for p in P["pieces"]:
    base = Vector((25 + p["position"][0], -52 + p["position"][2], 10 + p["position"][1]))
    c = level(p)
    for l in p["lanterns"]:
        q = base + Vector((l["position"][0], l["position"][2], l["position"][1]))
        shape("cyl", q, (.13, .13, .2), "glow", c).visible_shadow = False
        for dz in (-.13, .13): shape("cyl", q + Vector((0, 0, dz)), (.17, .17, .05), "iron", c).visible_shadow = False
        where = BAILEY if q.z > 9 else DEEP if q.z < -3.2 else UPPER
        LAMPS.append((q, where))
    for g in p["goods"]:
        q = base + Vector((g["position"][0], g["position"][2], g["position"][1]))
        k = g["kit"]
        if "Paper" in k or "Book" in k or "Scroll" in k: shape("box", q + Vector((0, 0, .03)), (.22, .3, .06), "paper", c, -g["euler"][1])
        elif "Stool" in k: shape("cyl", q + Vector((0, 0, .22)), (.34, .34, .44), "clay", c)
        else:
            h, w = (.07, .17) if "Bowl" in k or "Plate" in k else (.12, .09) if "Mug" in k else (.22, .13)
            shape("cyl", q + Vector((0, 0, h / 2)), (w, w, h), "clay", c)
lx, lz = 10.95, -36.05
for x in (lx - .3, lx + .3): shape("box", (x, lz, (D + U) / 2 + .4), (.05, .03, U - D + .8), "iron", DEEP)
for k in range(25): shape("box", (lx, lz, D + .29 * (k + 1)), (.6, .025, .03), "iron", DEEP)

def swing(name, deg):
    for o in OURS:
        if o.name.startswith("FortDungeon_" + name): o.rotation_euler = (0, 0, math.pi - math.radians(deg))
swing("Door_Turnkey", 62); swing("Door_Hall", 68); swing("Door_Shelter", 0)

for x0, x1, y0, y1 in ((-2, 23.99, -72, -26), (26.11, 56, -72, -26), (23.99, 26.11, -72, -52.9), (23.99, 26.11, -46.4, -26)):
    shape("box", ((x0 + x1) / 2, (y0 + y1) / 2, 9.95), (x1 - x0, y1 - y0, .1), "ground", BAILEY)
me = bpy.data.meshes.new("path"); me.from_pydata([(24.4, -45.6, 10.02), (25.8, -45.6, 10.02), (21.5, -30, 10.02), (19.5, -30, 10.02)], [], [(0, 1, 2, 3)]); me.materials.append(M["path"]); BAILEY.objects.link(bpy.data.objects.new("path", me))

r = scene.render; r.engine = 'BLENDER_EEVEE'; r.resolution_x, r.resolution_y, r.resolution_percentage = 1344, 756, 100
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'
scene.view_settings.view_transform = 'Standard'; scene.eevee.taa_render_samples = 32; scene.eevee.shadow_pool_size = '1024'
w = scene.world or bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
cam.data.clip_start = .03; cam.data.clip_end = 400

def light(p, power, col=(1, .72, .42), radius=.1):
    l = bpy.data.lights.new("L", 'POINT'); l.energy = power; l.color = col; l.shadow_soft_size = radius
    o = bpy.data.objects.new("L", l); o.location = p; LIGHTS.objects.link(o)

VIEWS = [
    ("U1", "willing men hall", (24.4, -38.9, 2.05), (29.9, -43.9, 1.35), 88, (UPPER,), .35, [((29.5, -42.3, 3.4), 60)]),
    ("U2", "gallery through the gate", (5.7, -40.55, 1.95), (12.0, -39.95, 1.6), 70, (UPPER, KEEP), .25, [((4.5, -38.2, 2.9), 40)]),
    ("U3", "stair down", (36.45, -44.3, 1.85), (36.75, -50.0, -1.75), 78, (UPPER, DEEP), .3, [((36.7, -43.2, 2.5), 15), ((36.7, -55, -3.6), 15)]),
    ("U4", "cell row", (26.0, -57.05, D + 1.75), (18.0, -57.55, D + 1.6), 78, (DEEP,), .3, [((18, -57.5, -3.6), 30)]),
    ("U5", "talk at the bars", (17.05, -58.0, D + 1.68), (16.85, -55.0, D + 1.42), 72, (DEEP,), .35, [((17.4, -57.6, -3.6), 25), ((16.9, -54.6, -4.4), 10)]),
    ("U6", "workroom", (8.35, -46.9, D + 1.85), (14.6, -45.7, D + 1.75), 90, (DEEP,), .3, [((14, -46, -2.0), 90)]),
    ("U7", "cutaway from above", (18.0, -94.0, 78.0), (18.0, -39.0, -7.0), 47, (UPPER, DEEP), 1.0, []),
    ("U8", "bailey shelter at night", (20.3, -37.6, 11.75), (25.6, -47.4, 11.55), 66, (BAILEY, UPPER), .16, []),
    ("X1", "ladder closet", (15.4, -37.6, 1.9), (11.0, -35.2, 1.2), 80, (UPPER,), .4, [((13.5, -36.6, 2.6), 40)]),
    ("X2", "stair to the bailey", (27.6, -45.4, 2.0), (27.3, -52.0, 3.6), 75, (UPPER,), .4, [((27.4, -49.5, 3.4), 25)]),
    ("X3", "study", (6.6, -45.6, D + 1.8), (3.0, -45.6, D + 1.1), 85, (DEEP,), .4, [((5, -46, -4.0), 30)]),
    ("X4", "waking room", (21.4, -50.6, D + 1.9), (25.0, -45.5, D + .8), 80, (DEEP,), .4, [((24, -48, -4.0), 30)]),
    ("X5", "lime room and its ladder", (8.4, -38.8, D + 1.9), (10.9, -36.0, D + 1.6), 85, (DEEP,), .4, [((9.6, -37.8, -4.1), 20)]),
    ("X6", "deep door from the stair", (37.4, -57.3, D + 1.7), (35.2, -58.6, D + 1.2), 85, (UPPER, DEEP), .4, []),
    ("X7", "shelter by day", (19.0, -40.0, 12.6), (25.2, -48.5, 11.3), 60, (BAILEY, UPPER), .9, []),
    ("X9", "straw bed", (18.0, -55.4, D + 1.5), (16.9, -54.2, D + .1), 65, (DEEP,), .5, [((17.4, -54.8, D + 1.9), 40)]),
    ("Y1", "hall bed", (28.4, -40.9, 1.6), (27.3, -39.2, .6), 65, (UPPER,), .5, [((28.2, -40.4, 2.4), 50)]),
    ("X8", "clothes store", (17.4, -37.9, 1.9), (20.2, -34.4, 1.1), 85, (UPPER,), .4, [((19.5, -36.6, 2.6), 40)]),
]
for vid, name, pos, at, fov, show, amb, fill in VIEWS:
    if ONLY and vid not in ONLY: continue
    for c in (LIGHTS, STAND):
        for o in list(c.objects): bpy.data.objects.remove(o)
    for c in (UPPER, DEEP, BAILEY, KEEP): c.hide_render = c not in show
    for q, c in LAMPS:
        if c in show and vid != "U7": light(q, 110 if c is not BAILEY else 120)
    for q, e in fill: light(q, e * .6, (.85, .9, 1), .8)
    if vid == "U5":
        for dx in (-.11, .11): shape("box", (16.4 + dx, -55.0, D + .43), (.15, .18, .86), "man", STAND)
        shape("box", (16.4, -55.0, D + 1.16), (.44, .26, .64), "man", STAND); shape("ball", (16.4, -55.02, D + 1.64), (.19, .23, .28), "skin", STAND)
    hidden, moved = [], []
    if vid == "U7":                                          # without ceilings: what faces down, and the stones over 2.4 m
        import bmesh
        for o in list(UPPER.objects) + list(DEEP.objects):
            if o.name.startswith("FortDungeon_Stair_Bailey") or o.name.endswith("_Hood"): o.hide_render = True; hidden.append(o); continue
            f0 = U if o.name in UPPER.objects else D
            if o.name.startswith(("FortDungeon_Shell", "FortDungeon_Stair_Down")):
                n = o.copy(); n.data = o.data.copy(); STAND.objects.link(n); o.hide_render = True; hidden.append(o)
                bm = bmesh.new(); bm.from_mesh(n.data)
                stair = "Stair" in o.name
                gone = [f for f in bm.faces if (o.matrix_world @ f.calc_center_median()).z > (f0 + 2.4 if not stair else 99) or f.normal.z < -.5 or (stair and (o.matrix_world @ f.calc_center_median()).z > U + 1)]
                bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(n.data); bm.free()
            else: n = o
            if f0 == U and not stair if o.name.startswith("FortDungeon_S") else f0 == U:
                moved.append(n)
        for o in moved: o.location.z += D - U; o.location.y += 23
        s = bpy.data.lights.new("S", 'SUN'); s.energy = 3; so = bpy.data.objects.new("S", s); so.rotation_euler = (math.radians(38), math.radians(-24), 0); LIGHTS.objects.link(so)
    if vid in ("U8", "X7"):
        s = bpy.data.lights.new("S", 'SUN'); s.energy = .35 if vid == "U8" else 2.5; s.color = (.55, .68, 1) if vid == "U8" else (1, .96, .9); so = bpy.data.objects.new("S", s); so.rotation_euler = (math.radians(42), math.radians(30), 0); LIGHTS.objects.link(so)
    if bg:
        bg.inputs[0].default_value = (.8, .8, .8, 1) if vid in ("U7", "X7") else (.10, .15, .30, 1) if vid == "U8" else (.80, .84, .92, 1)
        bg.inputs[1].default_value = amb * (.6 if vid not in ("U7", "U8", "X7") else 1)
    cam.location = pos; cam.rotation_euler = (Vector(at) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(fov)
    r.filepath = os.path.join(OUT, f"{vid} {name} model.png"); bpy.ops.render.render(write_still=True); print("WROTE", r.filepath)
    for o in moved: o.location.z -= D - U; o.location.y -= 23
    for o in hidden: o.hide_render = False
