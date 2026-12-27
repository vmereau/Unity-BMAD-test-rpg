"""What stands inside the workers' huts of the camp: writes ../WorkerHutInteriors.json, which SiteInteriors.cs places
(Tools/World/Furnish Area 1 Interiors) under /Camp/WorkerHuts. Plain Python, no Blender:  python dress_huts.py

A hut gets one of the sets below. A set is written in the hut's own frame (+z the doorway, the doorway on +x) and turned
round for a mirrored hut. The floor is the terrain, so every height counts from the ground under the thing (`ground`), but
for what hangs on a wall. The huts that were dressed by hand (the home yard) aren't in the list, nor are their beds: set N
is for the three huts whose bed already stands in the scene.
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
VILLAGE = "Assets/Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/"
DOCKS = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/"
FORGE = "Assets/Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/"
PACK = {"SM_Sack_01": (VILLAGE, 1.0), "SM_Sack_02": (VILLAGE, 1.0), "SM_Rope_Bundle_01": (DOCKS, 0.5), "SM_Crate_B_01": (DOCKS, 1.0),
        "SM_WickedBasket_01a": (FORGE, 1.0), "SM_ToolShovel_01a": (FORGE, 1.0), "Bucket_01": ("Assets/Multistory Dungeons 2/Prefabs/Props/", 1.0)}
SOLID = ("SM_Crate_B_01",)          # keeps its collider: the hut's prefab has no box for it
SEAT = 0.387                       # a kit stool's top
RAIL = 1.7
DOOR = 0.52                        # the middle of the doorway in the front wall (build_worker_hut.py, DOOR)
WALL = 1.27                        # the boards' inner face


def straw(x, z, yaw, scale=0.5):
    return ("Clutter_Straw", x, 0.0, z, yaw, scale)


def chips(x, z, yaw, scale=0.55):
    return ("Clutter_Chips", x, 0.0, z, yaw, scale)


# What lies on a hut's floor, by hut: straw in every one read as the same mat bought twenty times. A store and a tidy man's hut
# keep it, a carver has his chips by the stool, the others have bare earth (a hut that is not named here).
LITTER = {
    "worker-hut-02": straw(0.12, 0.3, 8, 0.3), "worker-hut-02 (2)": straw(0.2, -0.1, 10), "worker-hut-02 (3)": chips(-0.25, 0.6, 20),
    "worker-hut-02 (7)": straw(0.62, -0.35, 95, 0.27), "worker-hut-02 (10)": chips(-0.2, 0.55, 130, 0.5), "worker-hut-02 (13)": straw(0.45, 0.78, 84, 0.33),
    "worker-hut-04": straw(-0.35, 0.35, 78, 0.4), "worker-hut-05": straw(0.2, 0.3, 120), "worker-hut-13": chips(-0.3, 0.5, 260),
    "worker-hut-14 (2)": straw(0.1, 0.1, 200, 0.45), "worker-hut-26": straw(0.0, 0.12, 93, 0.36), "worker-hut-27": chips(-0.15, 0.65, 75, 0.5),
}

# The two tall huts of the Warren have a room under the roof, up a ladder (build_district_huts.py, upper_floor): what lies there, in the
# hut's own frame as it stands (never turned round). Keep the hatch, x 0.5..1.28 on the doorway's side, and the way from it clear: with a crate
# and a sack in the middle the room had no NavMesh left.
UPPER = 2.66
UPSTAIRS = {
    "worker-hut-02 (7)": (("Clutter_Straw", -0.7, UPPER, 0.1, 70, 0.27), ("SM_Sack_02", -0.85, UPPER, -0.89, 20), ("SM_WickedBasket_01a", 0.1, UPPER, -1.0, 40),
                          ("Candle_Dish", -0.16, UPPER, 0.75, 0)),
    "worker-hut-02 (9)": (("SM_Sack_01", 0.95, UPPER, 0.96, 35), ("Clutter_Straw", 0.45, UPPER, 0.0, 20, 0.27)),
}


SETS = {
    # one man: bed, stool with a candle, his box by the back wall
    "A": (("Bed_WorkerPallet", -0.72, 0.0, -0.23, 90), ("Seat_KitStool", 0.08, 0.0, -1.03, 0), ("Candle_Dish", 0.04, SEAT, -1.01, 0), ("Meal_Mug", 0.17, SEAT, -1.08, 30),
          ("SM_Sack_01", 1.02, 0.0, 0.42, 40)),
    # bed across the back, basket and bucket
    "B": (("Bed_WorkerPallet", -0.23, 0.0, -0.72, 180), ("Seat_KitStool", 1.05, 0.0, -0.98, 0), ("Meal_Bowl", 1.05, SEAT, -0.98, 0),
          ("SM_WickedBasket_01a", -0.96, 0.0, 0.95, 20), ("Bucket_01", 1.04, 0.0, -0.3, 0)),
    # bed by the wall, washing things, a work basket
    "C": (("Bed_WorkerPallet", -0.72, 0.0, -0.23, 270), ("WashStand", 0.72, 0.0, -1.03, 0), ("Seat_KitStool", 0.05, 0.0, -1.05, 0), ("Candle_Dish", 0.05, SEAT, -1.05, 0),
          ("SM_WickedBasket_01a", 1.0, 0.0, -0.35, 0)),
    # a store hut: nobody sleeps here
    "D": (("SM_Crate_B_01", -0.92, 0.0, -0.92, 4), ("SM_Crate_B_01", -0.9, 0.6, -0.94, -8), ("SM_Crate_B_01", -0.2, 0.0, -0.95, -3), ("SM_Sack_02", 0.5, 0.02, -0.98, 15),
          ("SM_Sack_01", 0.98, 0.0, -0.9, 60), ("SM_Sack_01", -1.0, 0.0, -0.2, 100), ("SM_WickedBasket_01a", -0.98, 0.0, 0.42, 0)),
    # a man who carves: bed across the back, his box, a stool in the light of the door
    "E": (("Bed_WorkerPallet", -0.23, 0.0, -0.72, 180), ("Seat_KitStool", -0.35, 0.0, 0.55, 0), ("Candle_Dish", 1.05, 0.0, -0.98, 0), ("Meal_Jug", 0.98, 0.0, -0.72, 60),
          ("SM_Sack_01", -1.0, 0.0, 0.98, 10)),
    # the same without what the palisade's rocks would cut
    "E-": (("Bed_WorkerPallet", -0.23, 0.0, -0.72, 180), ("Seat_KitStool", -0.35, 0.0, 0.55, 0), ("SM_Sack_01", -1.0, 0.0, 0.98, 10), ("SM_WickedBasket_01a", -1.0, 0.0, 0.1, 0)),
    # the bed and its loose things already stand in the scene
    "N": (("SM_WickedBasket_01a", -0.98, 0.0, 0.96, 30),),
    # behind the market hut's TradingCounter (kept, in the front left quarter): stores along the back
    "M": (("SM_Crate_B_01", 0.05, 0.0, -0.95, 3), ("SM_Crate_B_01", 0.07, 0.6, -0.96, -6), ("SM_Sack_01", 0.62, 0.0, -1.0, 20), ("SM_Sack_02", 1.0, 0.02, -0.62, 80),
          ("SM_WickedBasket_01a", -0.95, 0.0, -0.98, 0)),
}
BOXES = {   # set -> x, z, yaw, kind, items
    "A": (0.84, -1.02, 0, "Container_WorkerBox_B", (("Item_Bread", 1), ("Item_BoneComb", 1), ("Item_Gold", 2))),
    "E": (-0.98, 0.28, 90, "Container_WorkerBox_A", (("Item_WhittledFigure", 1), ("Item_Apple", 1), ("Item_Gold", 3))),
}
RAILS = {"A": -0.15, "B": 0.45, "C": 0.1, "D": -0.1, "E": -0.2, "E-": -0.2, "N": -0.1, "M": 0.1}   # the peg rail's place along the wall (B: the other wall)

PLAYERS, MAFIA = "/Area1_Blockout/TentCamp/PlayersZone/", "/Area1_Blockout/TentCamp/MafiaZone/"
HUTS = (   # the hut, mirrored, its set, what hangs on its rail (cloak, rope, shovel, None), its box
    (PLAYERS + "worker-hut-02", False, "A", "cloak", "HutBox_00"), (PLAYERS + "worker-hut-02 (1)", False, "C", "rope", None),
    (PLAYERS + "worker-hut-02 (2)", True, "D", "rope", None), (PLAYERS + "worker-hut-02 (3)", False, "E", "cloak", "HutBox_03"),
    (PLAYERS + "worker-hut-02 (4)", True, "N", None, None), (PLAYERS + "worker-hut-02 (6)", True, "B", "rope", None),
    (PLAYERS + "worker-hut-02 (7)", False, "C", "cloak", None), (PLAYERS + "worker-hut-02 (8)", True, "A", "shovel", "HutBox_07"),
    (PLAYERS + "worker-hut-02 (9)", True, "D", None, None), (PLAYERS + "worker-hut-02 (10)", False, "E-", "cloak", None),
    (PLAYERS + "worker-hut-02 (11)", True, "N", "shovel", None), (PLAYERS + "worker-hut-02 (12)", False, "N", "cloak", None),
    (PLAYERS + "worker-hut-02 (13)", True, "B", None, None), (PLAYERS + "worker-hut-03 (1)", False, "B", "cloak", None),
    (PLAYERS + "worker-hut-04", False, "D", "shovel", None), (PLAYERS + "worker-hut-05", True, "C", None, None),
    (PLAYERS + "worker-hut-06", False, "B", "rope", None), (PLAYERS + "worker-hut-13", False, "E", "rope", "HutBox_17"),
    (PLAYERS + "worker-hut-14 (2)", True, "B", None, None), (PLAYERS + "worker-hut-15", False, "C", "cloak", None),
    (MAFIA + "worker-hut-26", False, "B", "rope", None), (MAFIA + "worker-hut-27", True, "E", "cloak", "HutBox_21"),
    (MAFIA + "worker-hut-29", True, "C", "shovel", None), (MAFIA + "worker-hut-30", False, "M", "rope", None),
)


def good(kit, x, y, z, yaw, scale=1.0, tilt=(0.0, 0.0), ground=True, mirrored=False):
    if mirrored:
        x, yaw, tilt = -x, -yaw, (tilt[0], -tilt[1])
    entry = {"kit": kit, "position": [round(x, 4), y, z], "euler": [tilt[0], yaw % 360, tilt[1]], "scale": scale, "solid": kit in SOLID, "by": "pivot"}
    if kit.startswith("Clutter_"):
        entry["prefab"] = "Assets/_Game/Art/Environment/Camp/Clutter/%s.prefab" % kit
    if kit in PACK:
        folder, size = PACK[kit]
        entry.update({"prefab": folder + kit + ".prefab", "by": "base", "scale": size})
    if ground:
        entry["ground"] = True
    return entry


def rail(kind, hangs, mirrored):
    z, side = RAILS[kind], -1 if kind == "B" else 1
    yaw = 90 if side < 0 else 270
    put = lambda *a, **k: good(*a, mirrored=mirrored, **k)
    out = [put("PegRail", side * WALL, RAIL, z, yaw, ground=False)]
    if hangs == "cloak":
        out.append(put("Cloak_Hung", side * (WALL - 0.03), RAIL - 0.02, z + 0.2, yaw, ground=False))
    elif hangs == "rope":
        out.append(put("SM_Rope_Bundle_01", side * (WALL - 0.11), RAIL - 0.5, z - 0.15, yaw, tilt=(90.0, 0.0), ground=False))
    elif hangs == "shovel":
        out.append(put("SM_ToolShovel_01a", side * (WALL - 0.11), RAIL - 1.2, z + 0.2, yaw, ground=False))
    return out


def main():
    pieces, containers, anchors = [], [], {}
    for path, mirrored, kind, hangs, box in HUTS:
        name = path.rsplit("/", 1)[1]
        goods = [good(*g[:5], *g[5:], mirrored=mirrored) for g in SETS[kind] + ((LITTER[name],) if name in LITTER else ())] + rail(kind, hangs, mirrored) \
            + [good(*g, ground=False) for g in UPSTAIRS.get(name, ())]
        pieces.append({"name": name, "stands": path, "position": [0, 0, 0], "yaw": 0, "meshes": [], "walk": [], "colliders": [], "notWalkable": [],
                       "lanterns": [], "lights": [], "door": -DOOR if mirrored else DOOR, "goods": goods})
        if name in UPSTAIRS:
            pieces[-1]["upper"] = UPPER        # the daylight tool gives the room its own window light
        anchors[name] = [-1.35, 1.35, -0.3, UPPER + 2.0 if name in UPSTAIRS else 2.4, -1.35, 1.35]
        if box:
            x, z, yaw, prefab, items = BOXES[kind]
            containers.append({"name": box, "kind": prefab, "room": name, "position": [-x if mirrored else x, 0.0, z], "yaw": (-yaw if mirrored else yaw) % 360,
                               "lock": "Beginner", "owner": None, "items": [{"item": i, "count": n} for i, n in items]})
    out = os.path.join(os.path.dirname(HERE), "WorkerHutInteriors.json")
    with open(out, "w", newline="\n") as f:
        json.dump({"pieces": pieces, "containers": containers, "anchors": anchors}, f, indent=1)
    print("worker huts:", len(pieces), "huts,", sum(len(p["goods"]) for p in pieces), "goods,", len(containers), "boxes")


main()
