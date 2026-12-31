"""The raven of the mountains (spec-area-1-nordic-mountains): scenery birds, flown and perched by Game.World.BirdFlock.

    blender -b --factory-startup -P Tools/Blender/make_raven.py [-- --draft <folder>]

Reads the two Tripo models in Art/Characters/Monsters/Raven/Source~ and writes Raven_Flying.fbx (skinned: Body, Wing_L, Hand_L, Wing_R,
Hand_R, Tail; no clip, the script turns the bones) and Raven_Perched.fbx (a plain mesh standing on its feet), with their textures.
Game frame: metres, looking along +Z, up +Y. Wing span and length are the only sizes.
"""
import math, os, sys
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "_Game", "Art", "Characters", "Monsters", "Raven")
SPAN = 1.25          # wing tip to wing tip
PERCHED = 0.46       # height standing
LEVEL = 47           # the model climbs steeply: turned down until back and wings lie level
NECK = 38            # and the head lifted again by this much


def smooth(a, b, v):
    t = max(0.0, min(1.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    mesh.data.transform(mesh.matrix_world)
    mesh.parent = None
    mesh.matrix_world = Matrix()
    for o in list(bpy.data.objects):
        if o is not mesh:
            bpy.data.objects.remove(o)
    return mesh


def texture(name):
    image = max((i for i in bpy.data.images if i.size[0]), key=lambda i: i.size[0])
    image.filepath_raw = os.path.abspath(os.path.join(OUT, "Textures", name + "_BaseColor.png"))
    image.file_format = "PNG"
    image.save()


def export(path, kinds):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.abspath(path), use_selection=True, object_types=kinds, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, add_leaf_bones=False, bake_anim=False,
                             mesh_smooth_type="FACE", path_mode="STRIP")


def bounds(mesh):
    v = [x.co for x in mesh.data.vertices]
    return Vector([min(c[i] for c in v) for i in range(3)]), Vector([max(c[i] for c in v) for i in range(3)])


def flying():
    """Tripo's frame: beak along +X, wings along Y, up Z. Turned to Blender's -Y forward (Unity +Z)."""
    mesh = load(os.path.join(OUT, "Source~", "raven_flying_tripo.glb"))
    low, high = bounds(mesh)
    mesh.data.transform(Matrix.Translation(-(low + high) / 2))
    mesh.data.transform(Matrix.Rotation(math.radians(LEVEL), 4, "Y"))
    mesh.data.transform(Matrix.Rotation(math.radians(-90), 4, "Z"))
    low, high = bounds(mesh)
    scale = SPAN / (high.x - low.x)
    mesh.data.transform(Matrix.Scale(scale, 4))
    low, high = bounds(mesh)
    print("RAVEN levelled", [round(x, 3) for x in low], [round(x, 3) for x in high])
    # Head up again: everything in front of the shoulders bends round the base of the neck.
    front, back = low.y, high.y
    pivot_y = front + 0.36 * (back - front)
    line = [v.co.z for v in mesh.data.vertices if abs(v.co.y - pivot_y) < 0.03 and abs(v.co.x) < 0.06]
    pivot = Vector((0, pivot_y, sum(line) / len(line)))
    for v in mesh.data.vertices:
        if abs(v.co.x) > 0.13:
            continue
        w = smooth(pivot_y + 0.02, pivot_y - 0.12, v.co.y) * (1 - smooth(0.08, 0.13, abs(v.co.x)))
        v.co = pivot + Matrix.Rotation(math.radians(-NECK * w), 3, "X") @ (v.co - pivot)
    low, high = bounds(mesh)
    centre = Vector((0, (low.y + high.y) / 2, pivot.z))
    mesh.data.transform(Matrix.Translation(-centre))
    low, high = bounds(mesh)
    half = high.x
    shoulder, wrist = 0.10 * SPAN, 0.60 * half
    wing_y = sum(v.co.y for v in mesh.data.vertices if abs(v.co.x) > shoulder) / max(1, sum(abs(v.co.x) > shoulder for v in mesh.data.vertices))
    wing_z = sum(v.co.z for v in mesh.data.vertices if abs(abs(v.co.x) - shoulder) < 0.03) / max(1, sum(abs(abs(v.co.x) - shoulder) < 0.03 for v in mesh.data.vertices))

    data = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new("Rig", data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None):
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        b.parent = data.edit_bones[parent] if parent else None
    bone("Body", (0, 0.1, 0), (0, -0.1, 0))
    for side, s in (("L", 1), ("R", -1)):
        bone("Wing_" + side, (s * shoulder * 0.55, wing_y, wing_z), (s * wrist, wing_y, wing_z), "Body")
        bone("Hand_" + side, (s * wrist, wing_y, wing_z), (s * half, wing_y, wing_z), "Wing_" + side)
    tail_y = high.y - 0.30 * (high.y - low.y)
    bone("Tail", (0, tail_y, 0), (0, high.y, 0), "Body")
    bpy.ops.object.mode_set(mode="OBJECT")

    groups = {b.name: mesh.vertex_groups.new(name=b.name) for b in data.bones}
    for v in mesh.data.vertices:
        x = abs(v.co.x)
        side = "L" if v.co.x > 0 else "R"
        tail = smooth(tail_y - 0.02, tail_y + 0.08, v.co.y)
        wing = smooth(shoulder * 0.45, shoulder * 1.05, x) * (1 - tail)
        hand = smooth(wrist - 0.07, wrist + 0.07, x) * wing
        for name, w in (("Body", 1 - wing - tail * (1 - wing)), ("Tail", tail * (1 - wing)), ("Wing_" + side, wing - hand), ("Hand_" + side, hand)):
            if w > 0.001:
                groups[name].add([v.index], w, "REPLACE")
    # Feet drawn up under the tail, as in flight.
    for v in mesh.data.vertices:
        if v.co.z < -0.085 and abs(v.co.x) < 0.08:
            v.co.z = -0.085 + (v.co.z + 0.085) * 0.3
    mesh.name = mesh.data.name = "Raven_Flying"
    mesh.parent = rig
    mesh.modifiers.new("Rig", "ARMATURE").object = rig
    for p in mesh.data.polygons:
        p.use_smooth = True
    print("RAVEN flying", len(mesh.data.polygons), "faces, size", [round(x, 2) for x in (high - low)])
    return mesh, rig


def perched():
    mesh = load(os.path.join(OUT, "Source~", "raven_perched_tripo.glb"))
    mesh.data.transform(Matrix.Rotation(math.radians(-90), 4, "Z"))
    low, high = bounds(mesh)
    mesh.data.transform(Matrix.Translation((-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z)))
    mesh.data.transform(Matrix.Scale(PERCHED / (high.z - low.z), 4))
    # On its feet, not on the middle of its tail.
    feet = [v.co for v in mesh.data.vertices if v.co.z < 0.03]
    mesh.data.transform(Matrix.Translation((-sum(f.x for f in feet) / len(feet), -sum(f.y for f in feet) / len(feet), 0)))
    mesh.name = mesh.data.name = "Raven_Perched"
    for p in mesh.data.polygons:
        p.use_smooth = True
    low, high = bounds(mesh)
    print("RAVEN perched", len(mesh.data.polygons), "faces, size", [round(x, 2) for x in (high - low)])
    return mesh


def draw(folder, name, poses=((None, 0),)):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 520, 400
    world = bpy.data.worlds.new("w"); scene.world = world; world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.7, .75, .8, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 1.5 if name == "fly" else 0.75
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 4; sun.rotation_euler = (.7, .3, 0); scene.collection.objects.link(sun)
    mid = Vector((0, 0, 0 if name == "fly" else 0.22))
    for k, (rig, flap) in enumerate(poses):
        if rig:
            for s, side in ((1, "L"), (-1, "R")):
                for b, a in (("Wing_", flap), ("Hand_", flap * .7)):
                    p = rig.pose.bones[b + side]
                    axis = p.bone.matrix_local.to_3x3().inverted() @ Vector((0, -s, 0))
                    p.rotation_mode = "QUATERNION"
                    p.rotation_quaternion = Matrix.Rotation(math.radians(a), 3, axis).to_quaternion()
        for view, d in (("front", (0, -1, .25)), ("side", (1, 0, .15)), ("top", (.3, -.4, 1))):
            d = Vector(d).normalized()
            cam.location = mid + d * 5; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = os.path.join(os.path.abspath(folder), f"{name}_{k}_{view}.png")
            bpy.ops.render.render(write_still=True)
    for o in (cam, sun):
        bpy.data.objects.remove(o)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    draft = args[args.index("--draft") + 1] if "--draft" in args else None
    mesh, rig = flying()
    texture("Raven_Flying")
    if draft:
        draw(draft, "fly", ((rig, 0), (rig, 40), (rig, -35)))
    for p in rig.pose.bones:
        p.rotation_quaternion = (1, 0, 0, 0)
    export(os.path.join(OUT, "Raven_Flying.fbx"), {"ARMATURE", "MESH"})
    if os.path.exists(os.path.join(OUT, "Source~", "raven_perched_tripo.glb")):
        perched()
        texture("Raven_Perched")
        if draft:
            draw(draft, "sit")
        export(os.path.join(OUT, "Raven_Perched.fbx"), {"MESH"})
