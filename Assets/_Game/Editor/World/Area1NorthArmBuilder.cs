using System.Linq;
using Game.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Editor.World
{
    /// <summary>
    /// What stands on the north arm until its site pass (spec-area-1-design-north-arm), as placeholder shapes under
    /// <c>Area1_Blockout/NorthArm</c>: the log bridge, the blocks of the landslide and the bare slabs of its scar. Tool-owned: every run and
    /// every Sites run makes them anew from <c>north-arm.json</c> and the live ground.
    /// </summary>
    public static class Area1NorthArmBuilder
    {
        public const string ROOT = "NorthArm", BRIDGE = "LogBridge", SLIDE = "Landslide", SCAR = "Scar";
        private const string TAG = "[NorthArm]", MATERIALS = "Assets/_Game/Art/Materials/Blockout_";
        private const string TIMBER = MATERIALS + "Timber.mat", STONE = MATERIALS + "Stone.mat", PALE = MATERIALS + "Canvas.mat";
        private const int SEED = 396;
        private const float TREAD = 1.1f, RAMP = 3f, PAST_END = 1.2f;

        // Middle (x, z) and size of the blocks at the landslide's feet and on its crest: off the rough way, never a stair up to the crest.
        private static readonly Vector3[] Blocks =
        {
            new Vector3(-170f, 382.5f, 4.5f), new Vector3(-163f, 381f, 3.2f), new Vector3(-157f, 382.5f, 5f), new Vector3(-150f, 381f, 3.6f), new Vector3(-143f, 382f, 4.4f),
            new Vector3(-160f, 377.5f, 2f), new Vector3(-147f, 377.5f, 2.2f),
            new Vector3(-166f, 396f, 5f), new Vector3(-158f, 397f, 3.6f), new Vector3(-151f, 395.5f, 5.4f), new Vector3(-143f, 397f, 4f),
            // The front slope, seen from the water: every top under the rough way (y 11).
            new Vector3(-151f, 357f, 3.6f), new Vector3(-142f, 354f, 3.2f), new Vector3(-136f, 358f, 2.8f), new Vector3(-147f, 350f, 2.6f), new Vector3(-155f, 361f, 2.6f), new Vector3(-140f, 361f, 2.4f),
            new Vector3(-165f, 410f, 4.5f), new Vector3(-157f, 411f, 3.4f), new Vector3(-149f, 410f, 5f), new Vector3(-142f, 411f, 3.5f),
        };

        // Slabs of fresh rock: middle (x, z), width, height.
        private static readonly Vector4[] Slabs =
        {
            new Vector4(-96f, 384f, 17f, 26f), new Vector4(-106f, 389f, 14f, 30f), new Vector4(-114f, 396f, 15f, 24f), new Vector4(-90f, 377f, 12f, 18f), new Vector4(-102f, 378f, 12f, 16f),
            new Vector4(-200f, 392f, 12f, 20f), new Vector4(-212f, 385f, 13f, 24f),
        };

        [MenuItem("Tools/World/Place Area 1 North Arm")]
        public static void Place()
        {
            GameObject blockout = GameObject.Find("Area1_Blockout");
            Terrain terrain = Area1Terrain.Valley;
            if (EditorApplication.isPlayingOrWillChangePlaymode || blockout == null || terrain == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            if (!Area1HandEdits.TryLoad(out Area1HandEdits edits, out string problem) || !CanBuild(out problem)) { GameLog.Error(TAG, $"{problem.TrimEnd('.')}; nothing changed."); return; }
            Transform old = blockout.transform.Find(ROOT);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Child(ROOT, blockout.transform);
            Build(terrain, root);
            edits.Apply(blockout.transform, path => path == ROOT || path.StartsWith(ROOT + "/", System.StringComparison.Ordinal));
            EditorSceneManager.MarkSceneDirty(blockout.scene);
            GameLog.Info(TAG, $"Placed: {root.GetComponentsInChildren<MeshRenderer>().Length} pieces.");
        }

        /// <summary>What <see cref="Build"/> can't do without. Ask before the old root goes: a build has no undo.</summary>
        internal static bool CanBuild(out string problem)
        {
            if (!Area1NorthArm.TryLoad(out _, out problem)) return false;
            string absent = new[] { TIMBER, STONE, PALE }.FirstOrDefault(path => AssetDatabase.LoadAssetAtPath<Material>(path) == null);
            problem = absent == null ? null : $"{absent} is missing";
            return absent == null;
        }

        /// <summary>Builds into the empty <paramref name="root"/>, once <see cref="CanBuild"/> said yes.</summary>
        internal static void Build(Terrain terrain, Transform root)
        {
            Material timber = AssetDatabase.LoadAssetAtPath<Material>(TIMBER), stone = AssetDatabase.LoadAssetAtPath<Material>(STONE), pale = AssetDatabase.LoadAssetAtPath<Material>(PALE);
            if (!Area1NorthArm.TryLoad(out Area1NorthArm arm, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing placed."); return; }
            Bridge(arm, terrain, timber, Child(BRIDGE, root));
            Rubble(terrain, stone, Child(SLIDE, root));
            Scar(terrain, pale, Child(SCAR, root));
        }

        // A fallen trunk, its top hewn flat to walk on, with a ramp of earth and wood where the bank lies lower.
        private static void Bridge(Area1NorthArm arm, Terrain terrain, Material timber, Transform root)
        {
            Vector2 flat = (arm.BridgeTo - arm.BridgeFrom).normalized;
            Vector3 way = new Vector3(flat.x, 0f, flat.y), side = Vector3.Cross(Vector3.up, way);
            Quaternion along = Quaternion.LookRotation(way, Vector3.up);
            Vector3 from = At(arm.BridgeFrom, arm.BridgeY) - way * PAST_END, to = At(arm.BridgeTo, arm.BridgeY) + way * PAST_END;
            float length = Vector3.Distance(from, to);

            Transform trunk = Shape(PrimitiveType.Cylinder, "Trunk", root, timber, (from + to) * 0.5f + Vector3.down * (arm.BridgeThick * 0.5f + 0.03f),
                along * Quaternion.Euler(90f, 0f, 0f), new Vector3(arm.BridgeThick, length * 0.5f, arm.BridgeThick));
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.gameObject.AddComponent<MeshCollider>();
            Shape(PrimitiveType.Cube, "Tread", root, timber, (from + to) * 0.5f + Vector3.down * 0.2f, along, new Vector3(TREAD, 0.4f, length));
            foreach ((Vector3 end, Vector3 away) in new[] { (from, -way), (to, way) })
            {
                Vector3 foot = end + away * RAMP;
                foot.y = Area1BlockoutBuilder.Ground(terrain, new Vector2(foot.x, foot.z)) - 0.05f;
                if (foot.y > end.y - 0.1f) continue;      // the bank is as high as the trunk
                Vector3 run = foot - end;
                Quaternion turn = Quaternion.LookRotation(run, Vector3.up);
                Shape(PrimitiveType.Cube, "Ramp", root, timber, (end + foot) * 0.5f - turn * Vector3.up * 0.2f, turn, new Vector3(TREAD + 0.5f, 0.4f, run.magnitude + 0.3f));
            }
            // Broken limbs, out to the sides and never over the tread.
            foreach ((float share, float turn, float limb) in new[] { (0.62f, 1f, 3.4f), (0.74f, -1f, 2.6f), (0.86f, 1f, 2.2f) })
            {
                Vector3 foot = Vector3.Lerp(from, to, share) + Vector3.down * (arm.BridgeThick * 0.5f);
                Vector3 out1 = (side * turn + way * 0.45f + Vector3.up * 0.25f).normalized;
                Shape(PrimitiveType.Cylinder, "Limb", root, timber, foot + out1 * (limb * 0.5f + 0.4f), Quaternion.FromToRotation(Vector3.up, out1), new Vector3(0.35f, limb * 0.5f, 0.35f));
            }
        }

        private static void Rubble(Terrain terrain, Material stone, Transform root)
        {
            var random = new System.Random(SEED);
            float Roll(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (Vector3 b in Blocks)
            {
                float y = Area1BlockoutBuilder.Ground(terrain, new Vector2(b.x, b.y)), size = b.z;
                Transform block = Shape(PrimitiveType.Cube, "Block", root, stone, new Vector3(b.x, y + size * 0.08f, b.y),
                    Quaternion.Euler(Roll(-28f, 28f), Roll(0f, 180f), Roll(-28f, 28f)), new Vector3(size * Roll(0.8f, 1.2f), size * Roll(0.7f, 1f), size * Roll(0.8f, 1.2f)));
                var bake = block.gameObject.AddComponent<NavMeshModifier>();
                (bake.overrideArea, bake.area) = (true, NavMesh.GetAreaFromName("Not Walkable"));
            }
        }

        // Out of anybody's reach (the west flank is walked up to y 62): looked at only, so without colliders.
        private static void Scar(Terrain terrain, Material pale, Transform root)
        {
            foreach (Vector4 s in Slabs)
            {
                float y = Area1BlockoutBuilder.Ground(terrain, new Vector2(s.x, s.y));
                const float STEP = 5f;
                float dx = Area1BlockoutBuilder.Ground(terrain, new Vector2(s.x + STEP, s.y)) - Area1BlockoutBuilder.Ground(terrain, new Vector2(s.x - STEP, s.y));
                float dz = Area1BlockoutBuilder.Ground(terrain, new Vector2(s.x, s.y + STEP)) - Area1BlockoutBuilder.Ground(terrain, new Vector2(s.x, s.y - STEP));
                Vector3 face = new Vector3(-dx, 2f * STEP, -dz).normalized, up = Vector3.ProjectOnPlane(Vector3.up, face);
                Transform slab = Shape(PrimitiveType.Cube, "Slab", root, pale, new Vector3(s.x, y, s.y), Quaternion.LookRotation(face, up), new Vector3(s.z, s.w, 3f));
                Object.DestroyImmediate(slab.GetComponent<Collider>());
                slab.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
        }

        private static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        private static Transform Child(string name, Transform parent)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Transform Shape(PrimitiveType type, string name, Transform parent, Material material, Vector3 position, Quaternion turn, Vector3 size)
        {
            GameObject made = GameObject.CreatePrimitive(type);
            made.name = name;
            made.transform.SetParent(parent, false);
            made.transform.SetPositionAndRotation(position, turn);
            made.transform.localScale = size;
            made.GetComponent<MeshRenderer>().sharedMaterial = material;
            made.isStatic = true;
            return made.transform;
        }
    }
}
