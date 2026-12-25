using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Rules = Game.Editor.World.PalisadeFootRules;

namespace Game.Editor.World
{
    /// <summary>
    /// <c>Tools/World/Build Area 1 Palisade Foot</c>: dresses the ground at the standing camp palisades' feet from
    /// <see cref="Rules.FILE"/>. Spoil, ditch lips and packing stones (no colliders, out of the bake), the skins of rock and
    /// earth over the steep banks (a collider each, Not Walkable) and the props of the digging. Everything lands under the scene root
    /// <see cref="ROOT"/>, which is <b>replaced whole on every run</b>, and its meshes in <see cref="MESHES"/>, refilled by
    /// name. Reads the live panels: run it after <c>Build Area 1 Camp Edge</c> and after a terrain run. Never saves, never bakes.
    /// </summary>
    public static class PalisadeFootBuilder
    {
        private const string TAG = "[PalisadeFootBuilder]";
        public const string ROOT = "PalisadeFoot";
        internal const string MESHES = "Assets/_Game/Art/Environment/Camp/Generated/PalisadeFoot.asset";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string EARTH = MATERIALS + "M_Camp_FootEarth.mat", TURF = MATERIALS + "M_Camp_FootTurf.mat", BANK = MATERIALS + "M_Camp_BankFace.mat";
        private const string EDGE = "/Area1_Blockout/CampEdge";
        private const float CHUNK = 14f;            // metres of wall per mesh
        private const float JOINT_GAP = 1.2f;       // panels farther apart than this are two walls
        private const float DRAW_DISTANCE = 75f;    // spoil and stones are not drawn past this
        private const float CULL_FOV = 60f;
        private const float CLEAR_STEP = 0.25f, CLEAR_REACH = 2.6f;
        private const float SPOT_RADIUS = 0.75f;    // clear ground round a place an NPC stands or sits at
        private const int NOT_WALKABLE = 1;
        private static readonly string[] SpotRoots = { "NpcRoutineSpots", "NpcPatrolRoutes" };
        // Marks on the ground, characters, and this tool's own work: nothing for the spoil to go round.
        private static readonly string[] Ignored = { "NPCs", "Enemies", "Player", "ArrivalSequence", "RestrictedAreas", CampClutterScatter.ROOT, CampDecalPlacer.ROOT, ROOT };

        [MenuItem("Tools/World/Build Area 1 Palisade Foot")]
        private static void BuildMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return;
            }
            if (!TryBuild(out string report)) GameLog.Error(TAG, $"{report}; nothing changed.");
            else GameLog.Info(TAG, report);
        }

        /// <summary>Builds the root anew. On a problem the scene keeps the old one.</summary>
        internal static bool TryBuild(out string report)
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), Rules.FILE);
            if (!File.Exists(path)) { report = $"{Rules.FILE} is missing"; return false; }
            if (!Rules.TryParse(File.ReadAllText(path), out Rules.Data data, out string problem)) { report = $"{Rules.FILE}: {problem}"; return false; }
            Terrain terrain = Object.FindObjectsByType<Terrain>().FirstOrDefault(t => t.name == Area1FortRamp.TERRAIN_NAME);
            GameObject edge = GameObject.Find(EDGE);
            var earth = AssetDatabase.LoadAssetAtPath<Material>(EARTH);
            var turf = AssetDatabase.LoadAssetAtPath<Material>(TURF);
            var bank = AssetDatabase.LoadAssetAtPath<Material>(BANK);
            if (terrain == null || edge == null || earth == null || turf == null || bank == null)
            {
                report = $"missing: {(terrain == null ? "the terrain" : edge == null ? EDGE + " (run Build Area 1 Camp Edge)" : earth == null ? EARTH : turf == null ? TURF : BANK)}";
                return false;
            }
            var kit = new Dictionary<string, GameObject>();
            foreach (Rules.Prop prop in data.Props)
            {
                if (kit.ContainsKey(prop.Kit)) continue;
                kit[prop.Kit] = LoadKit(data.Kit[prop.Kit]);
                if (kit[prop.Kit] == null) { report = $"kit piece '{prop.Kit}': no prefab or model at {data.Kit[prop.Kit]}"; return false; }
            }

            var runWalls = new List<(Rules.Run run, List<Rules.Wall> walls)>();
            foreach (Rules.Run r in data.Runs) runWalls.Add((r, Walls(edge.transform, r.Line, r.From, r.To, r.Camp)));
            var bankWalls = new List<(Rules.Bank bank, List<Rules.Wall> walls)>();
            foreach (Rules.Bank b in data.Banks) bankWalls.Add((b, b.Path != null ? new List<Rules.Wall> { Rules.Wall.Along(b.Path, b.Left) } : Walls(edge.transform, b.Line, b.From, b.To, b.Camp)));
            string bare = runWalls.Where(r => r.walls.Count == 0).Select(r => r.run.Id).Concat(bankWalls.Where(b => b.walls.Count == 0).Select(b => b.bank.Id)).FirstOrDefault();
            if (bare != null) { report = $"'{bare}': none of its panels stands in {EDGE}"; return false; }

            Physics.SyncTransforms();
            Func<Vector2, float> ground = p => Area1BlockoutBuilder.Ground(terrain, p);
            // Under the Wretches' Shelves some corners are sunk into terrain holes: a bank follows the hill that was there.
            Func<Vector2, float> hill = WretchesShelvesBuilder.TryReadBank(out Func<Vector2, float> before) ? p => Mathf.Max(ground(p), before(p)) : ground;
            var root = new GameObject(ROOT);
            var meshes = new MeshBook();
            int spoil = 0, banks = 0, props = 0;
            try
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, terrain.gameObject.scene);
                Transform feet = Group(root.transform, "Feet"), faces = Group(root.transform, "Banks"), digging = Group(root.transform, "Digging");
                feet.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var notWalkable = faces.gameObject.AddComponent<NavMeshModifier>();
                notWalkable.overrideArea = true;
                notWalkable.area = NOT_WALKABLE;

                var blocked = new Obstacles(terrain, data);
                foreach ((Rules.Run run, List<Rules.Wall> walls) in runWalls)
                {
                    int part = 0;
                    foreach (Rules.Wall wall in walls)
                    {
                        Func<float, float, float> clear = blocked.Along(wall, ground);
                        float seed = Seed(data.Seed, run.Id) * 0.01f + part * 37f;
                        for (int c = 0, n = Mathf.Max(1, Mathf.RoundToInt(wall.Length / CHUNK)); c < n; c++)
                        {
                            float from = wall.Length * c / n, to = wall.Length * (c + 1) / n;
                            var draft = new FootDraft();
                            Rules.AddSpoil(draft, wall, run.Style, seed, from, to, ground, clear);
                            Rules.AddPacking(draft, wall, run.Style, seed, from, to, Seed(data.Seed, run.Id) + part * 101 + c, ground, clear);
                            if (draft.TriangleCount == 0) continue;
                            spoil += draft.TriangleCount;
                            GameObject go = Stand(feet, $"{run.Id}_{part}{c:00}", draft, run.Style.Turf ? turf : earth, meshes, true);
                            Cull(go);
                        }
                        part++;
                    }
                }
                foreach ((Rules.Bank b, List<Rules.Wall> walls) in bankWalls)
                {
                    int part = 0;
                    foreach (Rules.Wall wall in walls)
                    {
                        // One mesh for the whole face: cut in chunks, its shading would break at every cut.
                        float seed = Seed(data.Seed, b.Id) * 0.01f;
                        var draft = new FootDraft();
                        if (Rules.AddBank(draft, wall, b, seed, 0f, wall.Length, hill, (s, y) => blocked.Reach(wall, s, y)) > 0)
                        {
                            banks += draft.TriangleCount;
                            GameObject go = Stand(faces, $"{b.Id}_{part}", draft, bank, meshes, true);
                            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                        }
                        var fallen = new FootDraft();
                        Rules.AddScree(fallen, wall, b, seed, 0f, wall.Length, hill, p => blocked.Free(p, ground));
                        spoil += fallen.TriangleCount;
                        if (fallen.TriangleCount > 0) Stand(feet, $"Scree_{b.Id}_{part}", fallen, turf, meshes, true);
                        part++;
                    }
                }
                foreach (Rules.Heap heap in data.Heaps)
                {
                    var draft = new FootDraft();
                    Rules.AddHeap(draft, heap, Seed(data.Seed, heap.Id), ground);
                    spoil += draft.TriangleCount;
                    Cull(Stand(feet, heap.Id, draft, heap.Turf ? turf : earth, meshes, true));
                }
                foreach (Rules.Prop prop in data.Props)
                {
                    Place(digging, kit[prop.Kit], prop, ground);
                    props++;
                }
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }

            GameObject old = terrain.gameObject.scene.GetRootGameObjects().FirstOrDefault(g => g != root && g.name == ROOT);
            if (old != null) Object.DestroyImmediate(old);
            if (!Application.isPlaying)
            {
                meshes.Save();
                EditorSceneManager.MarkSceneDirty(root.scene);
            }
            Physics.SyncTransforms();
            (float clearance, Vector3 at) = LowestStep(bankWalls.Where(b => b.bank.Path == null).SelectMany(b => b.walls), ground);
            if (clearance < Rules.STANDABLE_UNDER_TOP)
                GameLog.Warn(TAG, $"A step added at {at} comes within {clearance:F2} m of a panel's top: the player jumps {Rules.STANDABLE_UNDER_TOP} m and would get over the wall.");
            report = $"Palisade feet: {data.Runs.Length} runs ({spoil} triangles of spoil and stones), {data.Banks.Length} banks ({banks}), {props} props; nothing added to stand on comes closer than {clearance:F2} m to a panel's top. " +
                     $"Hand changes under {ROOT} are replaced on every run: edit {Rules.FILE} instead. Save the scene; rebake after a bank or a solid prop changed.";
            return true;
        }

        /// <summary>
        /// The least height between a panel's top and anything flat enough to stand on that this tool or
        /// <see cref="PalisadeRocksBuilder"/> put beside a bank's wall. The terrain's own steps are the terrain's.
        /// </summary>
        internal static (float clearance, Vector3 at) LowestStep(IEnumerable<Rules.Wall> walls, Func<Vector2, float> ground)
        {
            const float ALONG = 0.4f, FROM = 0.3f, OUT = 2.4f, ACROSS = 0.3f, HIGH = 40f, FLAT = 0.64f, ADDED = 0.12f;
            (float clearance, Vector3 at) least = (99f, default);
            foreach (Rules.Wall wall in walls)
                for (float s = 0.2f; s < wall.Length; s += ALONG)
                {
                    float top = float.MinValue;
                    Vector2 log = wall.At(s, 0f);
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(log.x, HIGH, log.y), Vector3.down, HIGH * 2f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.collider.name.StartsWith("Panel_", StringComparison.Ordinal)) top = Mathf.Max(top, hit.point.y);
                    if (top == float.MinValue) continue;
                    for (float d = FROM; d <= OUT; d += ACROSS)
                    {
                        Vector2 p = wall.At(s, d);
                        foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, HIGH, p.y), Vector3.down, HIGH * 2f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            bool ours = hit.collider.transform.root.name == ROOT || hit.collider.transform.GetComponentsInParent<Transform>().Any(t => t.name == PalisadeRocksBuilder.ROOT);
                            if (ours && hit.normal.y > FLAT && hit.point.y > ground(p) + ADDED && top - hit.point.y < least.clearance) least = (top - hit.point.y, hit.point);
                        }
                    }
                }
            return least;
        }

        /// <summary>A prefab or model by its path; "path#Name" is one object inside a model.</summary>
        private static GameObject LoadKit(string path)
        {
            string[] parts = path.Split('#');
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(parts[0]);
            if (asset == null || parts.Length == 1) return asset;
            Transform part = asset.transform.Find(parts[1]);
            return part == null ? null : part.gameObject;
        }

        private static Transform Group(Transform root, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        // ---- the walls as they stand

        /// <summary>The standing panels of a line between two numbers, joined into walls: a gate or a break starts a new one.</summary>
        internal static List<Rules.Wall> Walls(Transform edge, string line, int from, int to, bool camp)
        {
            var panels = new SortedDictionary<int, Transform>();
            Transform holder = edge.Find(line);
            if (holder == null) return new List<Rules.Wall>();
            foreach (Transform t in holder.GetComponentsInChildren<Transform>())
            {
                if (!t.name.StartsWith("Panel_", StringComparison.Ordinal)) continue;
                if (int.TryParse(t.name.Substring(6), out int number) && number >= from && number <= to) panels[number] = t;
            }
            Vector2 inside = Area1BlockoutBuilder.CampPoint(line);
            var walls = new List<Rules.Wall>();
            var joints = new List<Vector2>();
            var normals = new List<Vector2>();
            Vector2 end = default;
            void Close()
            {
                if (normals.Count == 0) return;
                joints.Add(end);
                walls.Add(new Rules.Wall(joints, normals));
                joints.Clear();
                normals.Clear();
            }
            foreach (Transform t in panels.Values)
            {
                Vector2 middle = Flat(t.position), half = Flat(t.forward).normalized * (t.lossyScale.z * 0.5f), right = Flat(t.right).normalized;
                Vector2 a = middle - half, b = middle + half;
                if (normals.Count > 0 && Vector2.Distance(end, a) > JOINT_GAP) Close();
                joints.Add(normals.Count == 0 ? a : (end + a) * 0.5f);
                normals.Add(Vector2.Dot(inside - middle, right) >= 0f == camp ? right : -right);
                end = b;
            }
            Close();
            return walls;
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        private static int Seed(int seed, string id)
        {
            unchecked
            {
                int h = seed;
                foreach (char c in id) h = h * 31 + c;
                return h & 0x3FFF;
            }
        }

        // ---- what stands in the way

        /// <summary>Where the spoil must sink away: anything standing or lying by the wall, and the places people use.</summary>
        private sealed class Obstacles
        {
            private readonly TerrainCollider _collider;
            private readonly List<Bounds> _low;
            private readonly List<(Vector2 at, float radius)> _keep;

            public Obstacles(Terrain terrain, Rules.Data data)
            {
                _collider = terrain.GetComponent<TerrainCollider>();
                _low = CampGroundPainter.LowProps(terrain, new Vector2(-90f, -90f), new Vector2(90f, 110f)).Where(b => b.max.y - b.min.y > 0.03f).ToList();
                _keep = new List<(Vector2, float)>(data.KeepOut);
                foreach (string name in SpotRoots)
                {
                    GameObject spots = GameObject.Find(name);
                    if (spots == null) continue;
                    foreach (Transform t in spots.GetComponentsInChildren<Transform>()) if (t.childCount == 0) _keep.Add((Flat(t.position), SPOT_RADIUS));
                }
            }

            /// <summary>1 on free ground, 0 on something, eased over half a metre: sampled once on a grid along the wall.</summary>
            public Func<float, float, float> Along(Rules.Wall wall, Func<Vector2, float> ground)
            {
                int nx = Mathf.CeilToInt(wall.Length / CLEAR_STEP) + 1, ny = Mathf.CeilToInt(CLEAR_REACH / CLEAR_STEP) + 1;
                var free = new float[nx, ny];
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                        free[i, j] = Free(wall.At(Mathf.Min(wall.Length, i * CLEAR_STEP), Mathf.Max(0.45f, j * CLEAR_STEP)), ground) ? 1f : 0f;
                var eased = new float[nx, ny];
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                    {
                        float sum = 0f, weight = 0f;
                        for (int k = -1; k <= 1; k++)
                            for (int m = -1; m <= 1; m++)
                            {
                                int x = Mathf.Clamp(i + k, 0, nx - 1), y = Mathf.Clamp(j + m, 0, ny - 1);
                                float w = (2 - Mathf.Abs(k)) * (2 - Mathf.Abs(m));
                                sum += free[x, y] * w;
                                weight += w;
                            }
                        eased[i, j] = free[i, j] * Mathf.Clamp01((sum / weight - 0.4f) / 0.55f);
                    }
                return (s, d) =>
                {
                    float x = Mathf.Clamp(s / CLEAR_STEP, 0f, nx - 1.001f), y = Mathf.Clamp(d / CLEAR_STEP, 0f, ny - 1.001f);
                    int i = (int)x, j = (int)y;
                    return Mathf.Lerp(Mathf.Lerp(eased[i, j], eased[i + 1, j], x - i), Mathf.Lerp(eased[i, j + 1], eased[i + 1, j + 1], x - i), y - j);
                };
            }

            /// <summary>How far out from the wall, at a world height, the first built thing stands. Rocks don't count: a bank may bed them.</summary>
            public float Reach(Rules.Wall wall, float s, float y)
            {
                const float FROM = 0.35f, FAR = 6f;
                Vector2 p = wall.At(s, FROM), n = wall.Normal(s);
                float nearest = FAR;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, y, p.y), new Vector3(n.x, 0f, n.y), FAR, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (Passes(hit.collider) || hit.collider.name.Contains("Rock") || RebuiltRock(hit.collider)) continue;
                    nearest = Mathf.Min(nearest, FROM + hit.distance);
                }
                return nearest;
            }

            /// <summary>The rock of the hill the Wretches' Shelves rebuild where their holes took it away.</summary>
            private static bool RebuiltRock(Collider c)
            {
                for (Transform t = c.transform; t != null; t = t.parent)
                    if (t.name == "Bank_West" || t.name == "Burrow") return true;
                return false;
            }

            private static bool Passes(Collider c) =>
                c is TerrainCollider || c is CharacterController || Ignored.Contains(c.transform.root.name) || c.name.StartsWith("Panel_", StringComparison.Ordinal);

            public bool Free(Vector2 p, Func<Vector2, float> ground)
            {
                foreach ((Vector2 at, float radius) in _keep) if ((p - at).sqrMagnitude < radius * radius) return false;
                float y = ground(p);
                if (!_collider.Raycast(new Ray(new Vector3(p.x, y + 1f, p.y), Vector3.down), out _, 2f)) return false;   // a terrain hole
                foreach (Bounds b in _low)
                    if (b.min.x - 0.1f < p.x && p.x < b.max.x + 0.1f && b.min.z - 0.1f < p.y && p.y < b.max.z + 0.1f) return false;
                foreach (Collider c in Physics.OverlapBox(new Vector3(p.x, y + 0.75f, p.y), new Vector3(0.14f, 0.62f, 0.14f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!Passes(c)) return false;
                return true;
            }
        }

        // ---- standing things in the scene

        private static GameObject Stand(Transform parent, string name, FootDraft draft, Material material, MeshBook meshes, bool shadows)
        {
            Vector3 low = draft.Vertices[0], high = low;
            foreach (Vector3 v in draft.Vertices) { low = Vector3.Min(low, v); high = Vector3.Max(high, v); }
            var origin = new Vector3((low.x + high.x) * 0.5f, low.y, (low.z + high.z) * 0.5f);
            Mesh mesh = meshes.Take("Foot_" + name);
            mesh.indexFormat = draft.Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(draft.Vertices.Select(v => v - origin).ToList());
            mesh.SetNormals(draft.Normals);
            mesh.SetColors(draft.Colors.Select(c => (Color32)c).ToList());
            if (draft.Dressed.Any(d => d > 0f)) mesh.SetUVs(0, draft.Dressed.Select(d => new Vector2(d, 0f)).ToList());
            mesh.SetTriangles(draft.Triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
            return go;
        }

        /// <summary>A one-level LOD group that stops drawing past <see cref="DRAW_DISTANCE"/>, whatever the quality's LOD bias.</summary>
        private static void Cull(GameObject go)
        {
            var lod = go.AddComponent<LODGroup>();
            var renderers = new Renderer[] { go.GetComponent<MeshRenderer>() };
            lod.SetLODs(new[] { new LOD(0.01f, renderers) });
            lod.RecalculateBounds();
            float height = lod.size * QualitySettings.lodBias / (DRAW_DISTANCE * 2f * Mathf.Tan(CULL_FOV * 0.5f * Mathf.Deg2Rad));
            lod.SetLODs(new[] { new LOD(Mathf.Clamp(height, 0.001f, 0.99f), renderers) });
        }

        private static void Place(Transform parent, GameObject source, Rules.Prop prop, Func<Vector2, float> ground)
        {
            GameObject go = AssetDatabase.IsMainAsset(source) ? (GameObject)PrefabUtility.InstantiatePrefab(source, parent) : Object.Instantiate(source, parent);
            go.name = prop.Id;
            Transform t = go.transform;
            Vector3 size = t.localScale;
            t.localScale = size * prop.Scale;
            t.SetPositionAndRotation(new Vector3(prop.At.x, (prop.Height ?? ground(prop.At)) - prop.Sink, prop.At.y),
                Quaternion.Euler(prop.Tilt.x, prop.Yaw, prop.Tilt.y) * t.localRotation);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            if (prop.Solid)
            {
                var modifier = go.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NOT_WALKABLE;
                if (go.GetComponentInChildren<Collider>() == null)
                    foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                return;
            }
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        /// <summary>
        /// The generated meshes: refilled in place by name in edit mode, so a second run leaves the same sub-assets; loose
        /// meshes in Play, where a preview must not touch the asset.
        /// </summary>
        private sealed class MeshBook
        {
            private const string HOLDER = "PalisadeFoot";
            private readonly Dictionary<string, Mesh> _old = new Dictionary<string, Mesh>();
            private readonly List<Mesh> _made = new List<Mesh>();

            public MeshBook()
            {
                if (Application.isPlaying) return;
                foreach (Mesh m in AssetDatabase.LoadAllAssetsAtPath(MESHES).OfType<Mesh>()) _old[m.name] = m;
            }

            public Mesh Take(string name)
            {
                if (_old.TryGetValue(name, out Mesh mesh)) { _old.Remove(name); mesh.Clear(); }
                else mesh = new Mesh { name = name };
                _made.Add(mesh);
                return mesh;
            }

            public void Save()
            {
                if (!_old.TryGetValue(HOLDER, out Mesh holder))
                {
                    holder = new Mesh { name = HOLDER };   // an empty main object: the others hang under it
                    if (_old.Count == 0 && AssetDatabase.LoadMainAssetAtPath(MESHES) == null) AssetDatabase.CreateAsset(holder, MESHES);
                    else AssetDatabase.AddObjectToAsset(holder, MESHES);
                }
                _old.Remove(HOLDER);
                AssetDatabase.SetMainObject(holder, MESHES);
                foreach (Mesh stale in _old.Values) Object.DestroyImmediate(stale, true);
                foreach (Mesh mesh in _made)
                {
                    if (AssetDatabase.Contains(mesh)) EditorUtility.SetDirty(mesh);
                    else AssetDatabase.AddObjectToAsset(mesh, holder);
                }
                EditorUtility.SetDirty(holder);
                AssetDatabase.SaveAssetIfDirty(holder);
            }
        }
    }
}
