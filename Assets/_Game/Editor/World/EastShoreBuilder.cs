using System.Collections.Generic;
using System.IO;
using Game.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 east shore: the lake shore beside the fight pit and the rock wall of the boss garden over it. The
    /// place command stands the kit rocks of the plan (<see cref="EastShoreRules.FILE"/>) in <c>Environment/Rocks/EastBank</c>
    /// for the black <c>SM_Rock_06</c> ones, gives the bank its new shape, closes the garden with invisible walls, and
    /// gives the black rocks of <c>WarehouseShore</c> a stone material without moving them. Rocks and walls are hand-owned once they stand.
    /// </summary>
    public static class EastShoreBuilder
    {
        private const string TAG = "[EastShoreBuilder]";
        private const string KIT = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/";
        private const string BLACK_ROCK = "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/SM_Rock_06.prefab";
        private const string STONE = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_RockTall.mat";
        private const string BLOCKER_LAYER = "Ignore Raycast";
        private const int NOT_WALKABLE = 1;

        // Hand-owned scene objects the command edits (an authoring command, so found by rooted path).
        private const string EAST_BANK = "/Environment/Rocks/EastBank";
        private const string WAREHOUSE_SHORE = "/Environment/Rocks/WarehouseShore";
        /// <summary>The marker of this layout: while it stands, the rocks and the ground are the user's.</summary>
        internal const string LAYOUT = "Layout_EastShore";
        internal const string WALLS = "GardenWalls";

        private static string PlanPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", EastShoreRules.FILE));

        [MenuItem("Tools/World/Place Area 1 East Shore")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// First run: removes the black rocks of <c>EastBank</c>, reshapes the bank and stands the plan's rocks. Every
        /// run: builds the garden's walls when they are missing, and sets the stone material on the black
        /// rocks of <c>WarehouseShore</c>. Everything is checked before anything changes; never saves, never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return Refuse("Leave Play mode and close Prefab Mode first");
            if (!EastShoreRules.TryRead(GuardPostBuilder.ReadParts(PlanPath), out EastShoreRules.Plan plan, out string problem))
                return Refuse($"{EastShoreRules.FILE}: {problem}");

            var missing = new List<string>();
            var kit = new Dictionary<string, GameObject>();
            foreach (EastShoreRules.Group group in plan.Groups)
                foreach (EastShoreRules.Rock rock in group.Rocks)
                {
                    if (kit.ContainsKey(rock.Prefab)) continue;
                    string path = KIT + rock.Prefab + ".prefab";
                    kit[rock.Prefab] = Load<GameObject>(path, missing);
                    if (kit[rock.Prefab] != null && FirstMesh(kit[rock.Prefab]) == null) missing.Add($"{path} (no readable mesh)");
                }
            var black = Load<GameObject>(BLACK_ROCK, missing);
            var stone = Load<Material>(STONE, missing);
            GameObject bank = GameObject.Find(EAST_BANK), warehouse = GameObject.Find(WAREHOUSE_SHORE);
            if (bank == null) missing.Add(EAST_BANK);
            if (warehouse == null) missing.Add(WAREHOUSE_SHORE);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) missing.Add("an active terrain");
            if (missing.Count > 0) return Refuse($"Missing (is StartingTown open?): {string.Join(", ", missing)}");

            bool first = bank.transform.Find(LAYOUT) == null;
            if (first)
                foreach (EastShoreRules.Group group in plan.Groups)
                    if (bank.transform.Find(group.Name) != null)
                        return Refuse($"{EAST_BANK} has no {LAYOUT} but still holds '{group.Name}': put the empty marker back to keep the rocks, or delete every group to lay them again");

            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            if (!Area1TerrainSculpt.TryLoad(out Area1TerrainSculpt sculpt)
                || Area1TerrainBuilder.HeightHash(data.GetHeights(0, 0, resolution, resolution)) != sculpt.BuiltHash)
                return Refuse("The terrain has heights that were never captured: run Tools/World/Capture Area 1 Terrain Sculpt first");

            int removed = 0, samples = 0, triangles = 0;
            if (first)
            {
                removed = RemoveBlackRocks(bank.transform, black);
                samples = Reshape(terrain, plan);
                triangles = StandRocks(bank.transform, plan, kit);
                Child(bank.transform, LAYOUT);   // last: a run that failed on the way must not count as laid
                if (removed == 0) GameLog.Warn(TAG, $"No linked copy of {black.name} directly under {EAST_BANK}: check that none is left black.");
            }
            bool walls = bank.transform.Find(WALLS) == null;
            if (walls) BuildWalls(bank.transform, plan);
            int stones = Clad(warehouse.transform, black, stone);
            EditorSceneManager.MarkSceneDirty(bank.scene);
            GameLog.Info(TAG, $"East shore: {(first ? $"{removed} black rocks removed, {plan.RockCount} rocks stood ({triangles} triangles), {samples} height samples changed (run Tools/World/Capture Area 1 Terrain Sculpt)" : "rocks and ground already laid, left as they stand")}; " +
                              $"garden walls {(walls ? "built" : "left")}, {stones} warehouse rock(s) given {stone.name}. Rebake and save; then the ground (paint, scatter, decals).");
            return true;
        }

        private static bool Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return false;
        }

        private static T Load<T>(string path, List<string> missing) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) missing.Add(path);
            return asset;
        }

        private static bool IsBlack(Transform rock, GameObject black) => PrefabUtility.GetCorrespondingObjectFromSource(rock.gameObject) == black;

        private static int RemoveBlackRocks(Transform bank, GameObject black)
        {
            int removed = 0;
            for (int i = bank.childCount - 1; i >= 0; i--)
            {
                if (!IsBlack(bank.GetChild(i), black)) continue;
                Object.DestroyImmediate(bank.GetChild(i).gameObject);
                removed++;
            }
            return removed;
        }

        private static int Reshape(Terrain terrain, EastShoreRules.Plan plan)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position, size = data.size;
            int last = data.heightmapResolution - 1;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((plan.Plot.xMin - corner.x) / size.x * last), 0, last);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((plan.Plot.xMax - corner.x) / size.x * last), 0, last);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((plan.Plot.yMin - corner.z) / size.z * last), 0, last);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((plan.Plot.yMax - corner.z) / size.z * last), 0, last);
            float[,] heights = data.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            int changed = 0;
            for (int j = 0; j <= z1 - z0; j++)
                for (int i = 0; i <= x1 - x0; i++)
                {
                    var p = new Vector2(corner.x + (x0 + i) / (float)last * size.x, corner.z + (z0 + j) / (float)last * size.z);
                    float old = heights[j, i] * size.y + corner.y, height = EastShoreRules.Height(plan, p, old);
                    if (Mathf.Abs(height - old) < 0.01f) continue;   // stored heights are 16-bit: about a centimetre
                    heights[j, i] = (height - corner.y) / size.y;
                    changed++;
                }
            if (changed == 0) return 0;
            data.SetHeights(x0, z0, heights);
            EditorUtility.SetDirty(data);
            return changed;
        }

        /// <summary>
        /// The plan's rocks, one object per group with its rocks under it: each has the middle of its mesh over the
        /// plan's point and its top at the plan's height. Not Walkable for the bake (no island on a rock's top). The
        /// kit's small rocks have no collider: they get their mesh's. Returns the triangles at full detail.
        /// </summary>
        private static int StandRocks(Transform bank, EastShoreRules.Plan plan, Dictionary<string, GameObject> kit)
        {
            int triangles = 0;
            foreach (EastShoreRules.Group group in plan.Groups)
            {
                Transform holder = Child(bank, group.Name);
                NotWalkable(holder.gameObject);
                for (int i = 0; i < group.Rocks.Length; i++)
                {
                    EastShoreRules.Rock rock = group.Rocks[i];
                    var stone = ((GameObject)PrefabUtility.InstantiatePrefab(kit[rock.Prefab], holder)).transform;
                    stone.name = $"{rock.Prefab}_{i:00}";
                    stone.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, rock.Yaw, 0f) * Quaternion.Euler(rock.Tilt.x, 0f, rock.Tilt.y));
                    stone.localScale = Vector3.one * rock.Scale;
                    MeshFilter filter = FirstMesh(stone.gameObject);
                    Bounds bounds = Measure(filter);
                    stone.position = new Vector3(rock.At.x - bounds.center.x, rock.Top - bounds.max.y, rock.At.y - bounds.center.z);
                    if (stone.GetComponentInChildren<Collider>() == null) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    foreach (Transform part in stone.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, (StaticEditorFlags)~0);
                    triangles += (int)(filter.sharedMesh.GetIndexCount(0) / 3);
                }
            }
            return triangles;
        }

        /// <summary>The first mesh of a kit rock (its full-detail level), or null when it has none that can be read.</summary>
        private static MeshFilter FirstMesh(GameObject rock)
        {
            var filter = rock.GetComponentInChildren<MeshFilter>(true);
            return filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable && filter.sharedMesh.vertexCount > 0 ? filter : null;
        }

        /// <summary>World bounds from the vertices: a renderer's bounds are too wide once the rock is turned.</summary>
        private static Bounds Measure(MeshFilter filter)
        {
            Vector3[] vertices = filter.sharedMesh.vertices;
            Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
            var bounds = new Bounds(toWorld.MultiplyPoint3x4(vertices[0]), Vector3.zero);
            foreach (Vector3 vertex in vertices) bounds.Encapsulate(toWorld.MultiplyPoint3x4(vertex));
            return bounds;
        }

        /// <summary>
        /// The invisible walls along the garden's rocks: upright boxes, because a player holding jump climbs any rock or
        /// terrain face. On Ignore Raycast, so sight tests and the camera skip them.
        /// </summary>
        private static void BuildWalls(Transform bank, EastShoreRules.Plan plan)
        {
            Transform holder = Child(bank, WALLS);
            foreach (EastShoreRules.Wall wall in plan.Walls)
            {
                Vector2 run = wall.To - wall.From, middle = (wall.From + wall.To) * 0.5f;
                Box(holder, wall.Name, new Vector3(middle.x, (wall.Bottom + wall.Top) * 0.5f, middle.y), Mathf.Atan2(run.x, run.y) * Mathf.Rad2Deg,
                    new Vector3(wall.Thickness, wall.Top - wall.Bottom, run.magnitude));
            }
        }

        private static void Box(Transform parent, string name, Vector3 centre, float yaw, Vector3 size)
        {
            Transform box = Child(parent, name);
            box.gameObject.layer = LayerMask.NameToLayer(BLOCKER_LAYER);
            box.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
            box.gameObject.AddComponent<BoxCollider>().size = size;
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static void NotWalkable(GameObject holder)
        {
            var modifier = holder.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NOT_WALKABLE;
        }

        /// <summary>The stone material on the black rocks as they stand: pose, mesh and collider untouched.</summary>
        private static int Clad(Transform group, GameObject black, Material stone)
        {
            int changed = 0;
            foreach (Transform rock in group)
            {
                if (!IsBlack(rock, black)) continue;
                bool set = false;
                foreach (Renderer renderer in rock.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.sharedMaterial == stone) continue;
                    renderer.sharedMaterial = stone;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    set = true;
                }
                if (set) changed++;
            }
            return changed;
        }
    }
}
