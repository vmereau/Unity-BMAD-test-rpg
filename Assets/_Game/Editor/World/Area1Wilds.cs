using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Graybox of the Quarry Road Wilds (spec-area-1-design-quarry-road-wilds), built by <see cref="Area1SitesBuilder"/>:
    /// the spider cave under the scarp (root <c>Cave</c>) and the sites' massing (root <c>Wilds</c>). Everything is placed
    /// in world metres from wilds.json and layout.json; both roots are replaced on every Sites run.
    /// </summary>
    internal static class Area1Wilds
    {
        internal const string ROOT = "Wilds";

        private const float WALL = 1f;          // thickness of every cave wall, floor and roof
        private const float BEND = 1.5f;        // tunnel pieces overlap by this much at a bend
        private const float TUNNEL_WIDTH = 3f;
        private const float LEDGE_STEP = 1f;    // rise between two of the Tooth's ledges
        private const int SEED = 4117;
        private const float LINK_OUT = 2f;      // a NavMesh link starts this far outside an opening
        private const float LINK_IN = 3f;       // and ends this far inside the mouth
        private const float SHELL_BITE = 0.5f;  // the ancient block runs this far past the chamber's north wall, into the rock
        private const float STEP_SPACING = 0.9f;
        private const float EXIT_BLOCK = 1.6f;  // width of the cut blocks either side of the chimney's open top
        private const float EXIT_RISE = 0.5f;   // how far their tops stand out of the ground at their middle
        private const string TAG = "[Area1Wilds]";
        internal const string PIECES = "Pieces";
        internal const string LAKE_MOUTH = "LakeMouth";     // the stream's last stretch: empty when the lake shore is built
        internal const string CAMP_MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        internal const string SHELL = "Shell";              // the piece FillMouth raycasts against
        internal const string SLOT_BLOCK = "CutFace_Slot";  // with this piece, the tool leaves out its own block
        internal const string MOUTH_PREFIX = "Mouth_";      // with such pieces, the tool leaves out its own mouth rocks
        private const string PACK_FOLDER = "Assets/Hivemind/CaveOfHiddenTomb";
        internal const string MATERIAL_FOLDER = "Assets/_Game/Art/Environment/Cave/Materials/";
        private const float STONE_TILE = 2f;                // metres of cut stone per texture repeat (build_cave_shell.py STONE_TILE)
        private const float ROCK_TILE = 3f;                 // metres of rock per texture repeat (build_cave_shell.py TILE)
        internal const int NOT_WALKABLE = 1;
        private const string FOOTBRIDGE_FEATURE = "wild-footbridge";
        private const float FOOTBRIDGE_LENGTH = 9f;
        private const float DECK_STEP = 0.25f;      // the deck's top over the bed, under the controller's 0.3 m step
        private const float ROCK_RADIUS = 3.25f;    // the low rock mesh's half width at scale 1
        private const float WATER_OVERLAP = 0.8f;   // ribbons run past their ends so the bends leave no gap
        private const string STREAM_WATER = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Water.mat";
        private const string STREAM_BED = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Bed.mat";
        private const string FOOTBRIDGE_MODEL = "Assets/_Game/Art/Environment/Wilds/models/footbridge/Footbridge.fbx";
        private const string FOOTBRIDGE_PARTS = "Assets/_Game/Art/Environment/Wilds/models/footbridge/Footbridge.json";
        private const float BED_FROM = 1.5f;        // the strip starts past the mouth's terrain hole
        private const float RAMP_MAX_PITCH = 25f;
        private const float POOL_DEPTH = 0.4f;  // water this deep fills the stream's bed (wilds.json stream _about)        // a bed drop past this between two points is the falls

        // ------------------------------------------------------------------------------------ cave

        /// <summary>
        /// True when the mouth is in a rock face: 2 m in, the ground stands above the tunnel's roof. A cave dug into flat
        /// ground would open under a hole in the floor, so the caller refuses to build it.
        /// </summary>
        internal static bool MouthIsInAFace(Area1WildsRules rules, Terrain terrain, out string problem)
        {
            Area1WildsRules.Cave cave = rules.TheCave;
            Vector2 mouth = cave.Tunnel[0], into = (cave.Tunnel[1] - mouth).normalized;
            float foot = Area1BlockoutBuilder.Ground(terrain, mouth - into), inside = Area1BlockoutBuilder.Ground(terrain, mouth + into * 2f);
            problem = inside - foot >= cave.TunnelHeight + WALL ? null
                : $"the cave mouth at ({mouth.x:0.#}, {mouth.y:0.#}) is not in a rock face (ground {foot:0.0} m at its foot, {inside:0.0} m two metres in): run Tools/World/Build Area 1 Terrain first, or move the mouth onto the scarp";
            return problem == null;
        }

        internal static void BuildCave(Area1WildsRules rules, Terrain terrain, Material stone, Material caveRock, Material ancient, Material water,
            Material timber, GameObject rockLow, Transform root)
        {
            Area1WildsRules.Cave cave = rules.TheCave;
            Vector2 mouth = cave.Tunnel[0];
            float mouthGround = Area1BlockoutBuilder.Ground(terrain, mouth - (cave.Tunnel[1] - mouth).normalized);
            root.position = new Vector3(mouth.x, mouthGround, mouth.y);
            Area1WildsRules.Box c = cave.Chamber, l = cave.Ledge;
            float total = 0f;
            for (int i = 1; i < cave.Tunnel.Length; i++) total += Vector2.Distance(cave.Tunnel[i - 1], cave.Tunnel[i]);

            // The natural part: the stream-carved shell, or the old box tunnel and chamber when its model is missing.
            // With the model's parts file the cave is built as pieces (shell, cut stone, fallen slabs, rocks); a model
            // without one is the older single shell.
            GameObject model = string.IsNullOrEmpty(cave.ShellFbx) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(cave.ShellFbx);
            CaveParts parts = model != null ? LoadParts(cave) : null;
            Dictionary<string, Mesh> meshes = null;
            if (parts != null && !FindMeshes(cave.ShellFbx, parts, out meshes, out string missing))
            {
                GameLog.Error(TAG, $"cave parts file '{cave.PartsFile}' names mesh '{missing}', which '{cave.ShellFbx}' lacks (rerun its Blender script): built the box cave instead.");
                parts = null;
                model = null;
            }
            float mouthFloor = mouthGround;
            Material cut = ancient;
            if (parts != null)
            {
                Dictionary<string, Material> materials = CaveMaterials(caveRock, ancient, water);
                cut = materials["cut"];
                caveRock = materials["rock"];   // the mouth's fill takes the shell's rock
                BuildAncient(cave, terrain, cut, timber, root, withBlock: !parts.Has(SLOT_BLOCK));
                Retile(root, cut, STONE_TILE);
                BuildPieces(parts, meshes, materials, root);
                mouthFloor = cave.ShellMouthFloor;
            }
            else if (model != null)
            {
                PlaceShell(model, mouth, caveRock, water, root);
                mouthFloor = cave.ShellMouthFloor;
                BuildAncient(cave, terrain, ancient, timber, root);
            }
            else
            {
                GameLog.Warn(TAG, $"cave shell '{cave.ShellFbx}' not found (run its Blender script): built the box tunnel and chamber instead.");
                BuildBoxCave(cave, mouthGround, total, stone, root);
                BuildAncient(cave, terrain, ancient, timber, root);
            }

            // A bake collects the terrain without its holes, so the NavMesh stops at the face and at the chimney's top:
            // one link carries agents through each opening.
            Vector2 inward = (cave.Tunnel[1] - mouth).normalized;
            float mouthLink = (model != null ? cave.MouthWidth : TUNNEL_WIDTH) - 1f;   // the box tunnel is narrower than the shell's mouth
            Link(root, At(mouth - inward * LINK_OUT, mouthGround), At(mouth + inward * LINK_IN, Mathf.Lerp(mouthFloor, c.Floor, LINK_IN / total)), mouthLink);
            Vector2[] chimney = cave.Chimney;
            Vector2 down = cave.ChimneyDown;
            int last = chimney.Length - 1;
            float exitGround = Area1BlockoutBuilder.Ground(terrain, cave.ChimneyExit - down * 1.5f);
            float rampRun = Vector2.Distance(chimney[last - 1], cave.ChimneyExit), linkDown = Mathf.Min(rampRun - 1f, Area1WildsRules.CHIMNEY_HOLE + 2.5f);
            Link(root, At(cave.ChimneyExit - down * LINK_OUT, exitGround), At(cave.ChimneyExit + down * linkDown, Mathf.Lerp(exitGround, l.Floor, linkDown / rampRun)),
                cave.ChimneyWidth - 0.8f);

            // Rocks round the mouth, so the opening reads as a crack between boulders, and one over the chimney's roofed stretch.
            var random = new System.Random(SEED);
            float Spin() => (float)random.NextDouble() * 360f;
            Vector2 into = inward, side = new Vector2(-into.y, into.x);
            int index = 0;
            void Rock(Vector2 at, float lift, Vector3 scale)
            {
                // The stream leaves the mouth: no boulder stands in its band, or its walk is shut.
                foreach (Area1WildsRules.Stream st in rules.Streams)
                    if (st.Distance(at, out _, out bool past) < ROCK_RADIUS * scale.x + st.Width * 0.5f && !past) return;
                var position = new Vector3(at.x, Area1BlockoutBuilder.Ground(terrain, at) + lift, at.y);
                Area1SitesBuilder.PlaceRock(rockLow, $"Rock_{index++:00}", root, position, Spin(), scale);
            }
            float spread = cave.MouthWidth * 0.5f - TUNNEL_WIDTH * 0.5f;   // the rocks stand back as far as the mouth widened
            if (parts == null || !parts.HasPrefix(MOUTH_PREFIX))   // the pieces bring the mouth's own boulders
            foreach (float s in new[] { -1f, 1f })
            {
                Rock(mouth + side * s * (4.8f + spread) - into * 0.6f, -0.5f, new Vector3(1.3f, 1.9f, 1.3f));
                Rock(mouth + side * s * (7.5f + spread) - into * 1.8f, -0.4f, new Vector3(1.5f, 1.3f, 1.5f));
                Rock(mouth + side * s * (4.2f + spread) - into * 4f, -0.3f, Vector3.one);
            }
            Rock(cave.ChimneyExit + down * 10f, -0.2f, Vector3.one);

            // The hole in the face is taller than the passage: with the shell, each hole cell is filled from the vault up to
            // its own ground, so the face closes round the arch and nothing stands out of it; without it, a block.
            if (model != null)
            {
                FillMouth(terrain, cave, mouthFloor, caveRock, root);
                if (parts != null) Retile(root.Find("Mouth_Fill"), caveRock, ROCK_TILE);
            }
            else
            {
                Transform block = Area1BlockoutBuilder.Box("Mouth_Lintel", root, stone, At(mouth + into * 1.9f, mouthGround + cave.TunnelHeight + WALL * 0.5f + 2.25f),
                    new Vector3(2.4f, 4.5f, TUNNEL_WIDTH + WALL * 2f));
                block.rotation = Quaternion.LookRotation(new Vector3(-into.y, 0f, into.x), Vector3.up);
            }
        }

        /// <summary>
        /// Rock columns in the mouth's terrain hole cells: from over the shell's vault (a ray up from its floor) to the
        /// highest corner of the cell's ground. A cell beside the shell is filled from under the ground.
        /// </summary>
        private static void FillMouth(Terrain terrain, Area1WildsRules.Cave cave, float floorY, Material rock, Transform root)
        {
            Transform shell = root.Find(PIECES + "/" + SHELL) ?? root.Find(SHELL);
            if (shell == null || shell.GetComponentInChildren<MeshCollider>() == null)
            {
                GameLog.Error(TAG, $"cave: no '{SHELL}' with a mesh collider under '{root.name}': the mouth's terrain hole is left open.");
                return;
            }
            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            float cell = data.size.x / data.holesResolution;
            Vector2 mouth = cave.Tunnel[0];
            int reach = Mathf.CeilToInt((cave.MouthWidth * 0.5f + 3f) / cell);
            int cx = Mathf.FloorToInt((mouth.x - origin.x) / cell), cz = Mathf.FloorToInt((mouth.y - origin.z) / cell);
            int x0 = Mathf.Max(0, cx - reach), z0 = Mathf.Max(0, cz - reach);
            int w = Mathf.Min(data.holesResolution - x0, reach * 2 + 1), h = Mathf.Min(data.holesResolution - z0, reach * 2 + 1);
            bool[,] solid = data.GetHoles(x0, z0, w, h);
            Physics.SyncTransforms();
            Transform fill = Group("Mouth_Fill", root);
            int n = 0;
            float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + origin.y;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    if (solid[j, i]) continue;
                    float xa = origin.x + (x0 + i) * cell, za = origin.z + (z0 + j) * cell, xb = xa + cell, zb = za + cell;
                    float top = Mathf.Max(Mathf.Max(Ground(xa, za), Ground(xb, za)), Mathf.Max(Ground(xa, zb), Ground(xb, zb)));
                    float low = Mathf.Min(Mathf.Min(Ground(xa, za), Ground(xb, za)), Mathf.Min(Ground(xa, zb), Ground(xb, zb)));
                    float bottom = float.MinValue;
                    bool inShell = false;
                    foreach (Vector2 f in new[] { new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.1f), new Vector2(0.1f, 0.9f), new Vector2(0.9f, 0.9f), new Vector2(0.5f, 0.5f) })
                    {
                        var from = new Vector3(Mathf.Lerp(xa, xb, f.x), floorY + 0.3f, Mathf.Lerp(za, zb, f.y));
                        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.up, 30f, ~0, QueryTriggerInteraction.Ignore))
                            if (shell != null && hit.collider is MeshCollider && hit.collider.transform.IsChildOf(shell))   // not the mouth's boulders
                            {
                                inShell = true;
                                bottom = Mathf.Max(bottom, hit.point.y);
                            }
                    }
                    if (!inShell) bottom = low - 1f;
                    if (top - bottom < 0.05f) continue;
                    Slab($"Fill_{n++:00}", fill, rock, xa, xb, bottom, top + 0.05f, za, zb);
                }
        }

        /// <summary>The parts file beside the shell model, or null (with a warning) when it is missing or unreadable.</summary>
        private static CaveParts LoadParts(Area1WildsRules.Cave cave)
        {
            if (string.IsNullOrEmpty(cave.PartsFile)) return null;
            if (!File.Exists(cave.PartsFile))
            {
                GameLog.Error(TAG, $"cave parts file '{cave.PartsFile}' not found (run build_cave_shell.py): built the bare shell and the tool's own blocks.");
                return null;
            }
            string text, problem;
            try { text = File.ReadAllText(cave.PartsFile); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                GameLog.Error(TAG, $"cave parts file '{cave.PartsFile}' can't be read ({e.Message}); built the bare shell and the tool's own blocks.");
                return null;
            }
            if (CaveParts.TryRead(text, out CaveParts parts, out problem)) return parts;
            GameLog.Error(TAG, $"cave parts file '{cave.PartsFile}': {problem}; built the bare shell and the tool's own blocks.");
            return null;
        }

        private static bool FindMeshes(string fbx, CaveParts parts, out Dictionary<string, Mesh> meshes, out string missing)
        {
            meshes = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
            foreach (CaveParts.Piece piece in parts.Pieces)
                foreach (CaveParts.MeshPart part in piece.Meshes)
                    if (!meshes.ContainsKey(part.Mesh))
                    {
                        missing = part.Mesh;
                        return false;
                    }
            missing = null;
            return true;
        }

        /// <summary>
        /// The cave's own materials by the parts file's names (<c>Tools/World/Build Cave Materials</c> makes them); a
        /// missing one falls back to the graybox material of its kind, with one warning.
        /// </summary>
        private static Dictionary<string, Material> CaveMaterials(Material caveRock, Material ancient, Material water)
        {
            var fallback = new Dictionary<string, Material>
            {
                ["rock"] = caveRock, ["floor"] = caveRock, ["water"] = water, ["cut"] = ancient, ["inscription"] = ancient, ["web"] = ancient, ["silk"] = ancient,
            };
            var materials = new Dictionary<string, Material>();
            string first = null;
            foreach (KeyValuePair<string, string> name in CaveMaterialNames)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_FOLDER + name.Value + ".mat");
                if (material == null) first = first ?? name.Value;
                materials[name.Key] = material != null ? material : fallback[name.Key];
            }
            if (first != null) GameLog.Warn(TAG, $"cave material '{first}' not found (run Tools/World/Build Cave Materials): graybox materials stand in.");
            return materials;
        }

        internal static readonly Dictionary<string, string> CaveMaterialNames = new Dictionary<string, string>
        {
            ["rock"] = "M_Cave_Rock", ["floor"] = "M_Cave_Floor", ["water"] = "M_Cave_Water", ["cut"] = "M_Cave_CutStone",
            ["inscription"] = "M_Cave_Inscription", ["web"] = "M_Cave_Web", ["silk"] = "M_Cave_Silk",
        };

        /// <summary>
        /// One object per piece under <c>Pieces</c>, at the pose the parts file gives, with its meshes, colliders and
        /// pack stand-in as children: what the user moves, turns or switches off by hand is the piece. A piece that
        /// names a pack prefab draws it, fitted to its own mesh's bounds, when the pack is installed; its mesh then
        /// only casts shadows (and still collides, and still counts in a bake).
        /// </summary>
        private static void BuildPieces(CaveParts parts, Dictionary<string, Mesh> meshes, Dictionary<string, Material> materials, Transform root)
        {
            Transform pieces = Group(PIECES, root);
            string missingPack = null;
            string unknown = parts.Pieces.SelectMany(p => p.Meshes).SelectMany(m => m.Materials).FirstOrDefault(m => !materials.ContainsKey(m));
            if (unknown != null) GameLog.Warn(TAG, $"cave parts file names material '{unknown}', which the tool has none for: the cave rock stands in.");
            foreach (CaveParts.Piece p in parts.Pieces)
            {
                Transform piece = Group(p.Name, pieces);
                piece.SetPositionAndRotation(p.Position, Quaternion.Euler(p.Euler));
                piece.gameObject.isStatic = true;
                MeshRenderer first = null;
                foreach (CaveParts.MeshPart part in p.Meshes)
                {
                    var child = new GameObject(part.Mesh) { isStatic = true };
                    child.transform.SetParent(piece, false);
                    Mesh mesh = meshes[part.Mesh];
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = part.Materials.Select(m => materials.TryGetValue(m, out Material found) ? found : materials["rock"]).ToArray();
                    first = first != null ? first : renderer;
                    if (part.Collider != CaveParts.COLLIDER_NONE)
                    {
                        var collider = child.AddComponent<MeshCollider>();
                        collider.sharedMesh = mesh;
                        collider.convex = part.Collider == CaveParts.COLLIDER_CONVEX;
                    }
                    if (part.Bake == CaveParts.BAKE_IGNORE) child.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                    else if (part.Bake == CaveParts.BAKE_NOT_WALKABLE)
                    {
                        var modifier = child.AddComponent<NavMeshModifier>();
                        modifier.overrideArea = true;
                        modifier.area = NOT_WALKABLE;
                    }
                }
                for (int i = 0; i < p.Boxes.Length; i++)
                {
                    var box = new GameObject($"Col_{i:00}") { isStatic = true };
                    box.transform.SetParent(piece, false);
                    box.transform.localPosition = p.Boxes[i].center;
                    box.AddComponent<BoxCollider>().size = p.Boxes[i].size;
                }
                for (int i = 0; i < p.Lights.Length; i++)
                {
                    var holder = new GameObject(p.Lights.Length == 1 ? "Light" : $"Light_{i}");
                    holder.transform.SetParent(piece, false);
                    holder.transform.localPosition = p.Lights[i].position;
                    Light light = holder.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = p.Lights[i].range;
                    light.intensity = p.Lights[i].intensity;
                    light.color = p.Lights[i].color;
                    light.shadows = LightShadows.Soft;
                    SiteLights.UseSiteShadowTier(light);
                }
                if (p.Pack == null || first == null) continue;
                GameObject prefab = PackPrefab(p.Pack);
                if (prefab == null)
                {
                    missingPack = missingPack ?? p.Pack;
                    continue;
                }
                if (FitPack(prefab, piece, first.GetComponent<MeshFilter>().sharedMesh.bounds))
                    first.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            if (missingPack != null)
                GameLog.Warn(TAG, $"cave pack piece '{missingPack}' not found under {PACK_FOLDER}: the rocks keep their own plain meshes.");
        }

        private static GameObject PackPrefab(string name)
        {
            if (!AssetDatabase.IsValidFolder(PACK_FOLDER)) return null;
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { PACK_FOLDER }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        /// <summary>
        /// The pack prefab as the piece's child <c>Pack</c>, scaled per axis and moved so its drawn bounds are the
        /// piece's own mesh's (<paramref name="target"/>, in the piece's frame): looks only, no collider, out of the bake.
        /// </summary>
        private static bool FitPack(GameObject prefab, Transform piece, Bounds target)
        {
            var pack = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piece);
            pack.name = "Pack";
            pack.transform.localPosition = Vector3.zero;
            pack.transform.localRotation = Quaternion.identity;
            if (!LocalBounds(pack, piece, out Bounds drawn) || drawn.size.x < 0.01f || drawn.size.y < 0.01f || drawn.size.z < 0.01f)
            {
                Object.DestroyImmediate(pack);
                return false;
            }
            Vector3 scale = pack.transform.localScale;
            pack.transform.localScale = new Vector3(scale.x * target.size.x / drawn.size.x, scale.y * target.size.y / drawn.size.y, scale.z * target.size.z / drawn.size.z);
            LocalBounds(pack, piece, out drawn);
            pack.transform.localPosition += target.center - drawn.center;
            foreach (Collider collider in pack.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (Transform t in pack.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            pack.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return true;
        }

        /// <summary>The bounds of everything <paramref name="go"/> draws at full detail, in <paramref name="frame"/>'s space.</summary>
        private static bool LocalBounds(GameObject go, Transform frame, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            LODGroup lods = go.GetComponentInChildren<LODGroup>();
            IEnumerable<Renderer> renderers = lods != null && lods.lodCount > 0 ? lods.GetLODs()[0].renderers : go.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                if (!(renderer is MeshRenderer) || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? mesh.min.x : mesh.max.x, (i & 2) == 0 ? mesh.min.y : mesh.max.y, (i & 4) == 0 ? mesh.min.z : mesh.max.z);
                    Vector3 local = frame.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if (!any) bounds = new Bounds(local, Vector3.zero);
                    else bounds.Encapsulate(local);
                    any = true;
                }
            }
            return any;
        }

        /// <summary>
        /// The tool's own cut stone boxes are unit cubes scaled to size, so a texture would stretch over them: each gets
        /// a box mesh whose UVs are its size in metres over <see cref="STONE_TILE"/>. The meshes live in the scene.
        /// </summary>
        private static void Retile(Transform root, Material cut, float tile)
        {
            if (root == null) return;
            var cache = new Dictionary<Vector3Int, Mesh>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.TryGetComponent(out MeshRenderer renderer) || renderer.sharedMaterial != cut || !filter.TryGetComponent(out BoxCollider _)) continue;
                Vector3 size = filter.transform.lossyScale;
                var key = new Vector3Int(Mathf.RoundToInt(size.x * 100f), Mathf.RoundToInt(size.y * 100f), Mathf.RoundToInt(size.z * 100f));
                if (!cache.TryGetValue(key, out Mesh mesh)) cache[key] = mesh = TiledBox(size, tile);
                filter.sharedMesh = mesh;
            }
        }

        private static Mesh TiledBox(Vector3 size, float tile)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            void Face(Vector3 normal, Vector3 u, Vector3 v, float w, float h)
            {
                int at = vertices.Count;
                Vector3 centre = normal * 0.5f;
                foreach ((float a, float b) in new[] { (-0.5f, -0.5f), (0.5f, -0.5f), (0.5f, 0.5f), (-0.5f, 0.5f) })
                {
                    vertices.Add(centre + u * a + v * b);
                    normals.Add(normal);
                    uvs.Add(new Vector2((a + 0.5f) * w / tile, (b + 0.5f) * h / tile));
                }
                bool flip = Vector3.Dot(Vector3.Cross(u, v), normal) < 0f;
                triangles.AddRange(flip ? new[] { at, at + 2, at + 1, at, at + 3, at + 2 } : new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.left, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z);
            Face(Vector3.down, Vector3.right, Vector3.forward, size.x, size.z);
            Face(Vector3.forward, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y);
            var mesh = new Mesh { name = $"CutBox_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The shell model at the mouth (its frame is world metres less the mouth's x and z), with a collider on the rock.</summary>
        private static void PlaceShell(GameObject model, Vector2 mouth, Material caveRock, Material water, Transform root)
        {
            var shell = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            shell.name = "Shell";
            shell.transform.SetPositionAndRotation(new Vector3(mouth.x, 0f, mouth.y), Quaternion.identity);
            foreach (MeshRenderer renderer in shell.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name != SHELL && renderer.name != "Water")
                {
                    // A model built for a parts file holds every piece's mesh on the origin: without the file only
                    // the shell and its water are placed (a part of a prefab instance can't be destroyed).
                    renderer.gameObject.SetActive(false);
                    continue;
                }
                bool isWater = renderer.name == "Water";
                renderer.sharedMaterial = isWater ? water : caveRock;
                renderer.gameObject.isStatic = true;
                if (isWater) renderer.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                else renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            }
        }

        /// <summary>The old graybox: box tunnels from the mouth to the chamber, and a box chamber.</summary>
        private static void BuildBoxCave(Area1WildsRules.Cave cave, float mouthGround, float total, Material stone, Transform root)
        {
            Area1WildsRules.Box c = cave.Chamber, l = cave.Ledge;
            float roof = Mathf.Max(c.Floor + c.H, l.Floor + l.H);
            float walked = 0f;
            for (int i = 1; i < cave.Tunnel.Length; i++)
            {
                float from = Mathf.Lerp(mouthGround, c.Floor, walked / total);
                walked += Vector2.Distance(cave.Tunnel[i - 1], cave.Tunnel[i]);
                float to = Mathf.Lerp(mouthGround, c.Floor, walked / total);
                Tube($"Tunnel_{i}", root, stone, At(cave.Tunnel[i - 1], from), At(cave.Tunnel[i], to), TUNNEL_WIDTH, cave.TunnelHeight,
                    i == 1 ? 0f : BEND, BEND, 0f, Turn(cave.Tunnel, i - 1), Turn(cave.Tunnel, i));
            }
            Transform chamber = Group("Chamber", root);
            float west = c.X - c.W * 0.5f, east = c.X + c.W * 0.5f, south = c.Z - c.D * 0.5f, north = c.Z + c.D * 0.5f;
            Slab("Floor", chamber, stone, west - WALL, east + WALL, c.Floor - WALL, c.Floor, south - WALL, north + WALL);
            Slab("Roof", chamber, stone, west - WALL, east + WALL, roof, roof + WALL, south - WALL, north + WALL);
            Slab("Wall_South", chamber, stone, west - WALL, east + WALL, c.Floor, roof, south - WALL, south);
            Slab("Wall_East", chamber, stone, east, east + WALL, c.Floor, roof, south, north);
            float doorZ = cave.Tunnel[cave.Tunnel.Length - 1].y, doorHalf = TUNNEL_WIDTH * 0.5f + 0.9f;
            float doorSouth = Mathf.Max(south, doorZ - doorHalf), doorNorth = Mathf.Min(north, doorZ + doorHalf);
            if (doorSouth > south) Slab("Wall_West_S", chamber, stone, west - WALL, west, c.Floor, roof, south, doorSouth);
            Slab("Wall_West_N", chamber, stone, west - WALL, west, c.Floor, roof, doorNorth, north);
            Slab("Wall_West_Header", chamber, stone, west - WALL, west, c.Floor + cave.TunnelHeight, roof, doorSouth, doorNorth);
            // The north wall opens where the ancient slot runs through it (BuildAncient), or the ledge is cut off.
            float slotW = Mathf.Clamp(l.X - l.W * 0.5f, west, east), slotE = Mathf.Clamp(l.X + l.W * 0.5f, west, east), slotTop = Mathf.Min(l.Floor + l.H, roof);
            Slab("Wall_North_W", chamber, stone, west - WALL, slotW, c.Floor, roof, north, north + WALL);
            Slab("Wall_North_E", chamber, stone, slotE, east + WALL, c.Floor, roof, north, north + WALL);
            Slab("Wall_North_Low", chamber, stone, slotW, slotE, c.Floor, l.Floor, north, north + WALL);
            if (roof > slotTop) Slab("Wall_North_High", chamber, stone, slotW, slotE, slotTop, roof, north, north + WALL);
        }

        /// <summary>
        /// Without <paramref name="withBlock"/> the block itself is left to the model's piece.
        /// The ancient part: a cut block standing out of the chamber's north wall, the tall slot through it (its front edge
        /// is the ledge the player drops from; its face under the ledge is upright, so no jump climbs it), then the
        /// chimney: a level stub, the ramp with a rope and timber steps, and cut blocks either side of its open top.
        /// </summary>
        private static void BuildAncient(Area1WildsRules.Cave cave, Terrain terrain, Material ancient, Material timber, Transform root, bool withBlock = true)
        {
            Area1WildsRules.Box c = cave.Chamber, l = cave.Ledge;
            float north = c.Z + c.D * 0.5f, front = north - cave.BlockFront, back = north + SHELL_BITE;
            float slotW = l.X - l.W * 0.5f, slotE = l.X + l.W * 0.5f, slotTop = l.Floor + l.H, slotEnd = l.Z + l.D * 0.5f;
            float blockHalf = Mathf.Max(cave.BlockWidth, l.W + WALL * 2f) * 0.5f;

            Transform ledge = Group("Ledge", root);
            if (cave.BlockFront > 0f && !withBlock) { }   // the block is a piece of the model (SLOT_BLOCK): the passage starts at its back
            else if (cave.BlockFront > 0f)
            {
                Slab("CutFace", ledge, ancient, l.X - blockHalf, l.X + blockHalf, c.Floor - WALL, l.Floor, front, back);
                Slab("Block_W", ledge, ancient, l.X - blockHalf, slotW, l.Floor, slotTop + WALL, front, back);
                Slab("Block_E", ledge, ancient, slotE, l.X + blockHalf, l.Floor, slotTop + WALL, front, back);
                Slab("Block_Head", ledge, ancient, slotW, slotE, slotTop, slotTop + WALL, front, back);
            }
            else back = north;
            Slab("Floor", ledge, ancient, slotW - WALL, slotE + WALL, l.Floor - WALL, l.Floor, back, slotEnd + WALL);
            Slab("Roof", ledge, ancient, slotW - WALL, slotE + WALL, slotTop, slotTop + WALL, back, slotEnd + WALL);
            Slab("Wall_W", ledge, ancient, slotW - WALL, slotW, l.Floor, slotTop, back, slotEnd);
            Slab("Wall_E", ledge, ancient, slotE, slotE + WALL, l.Floor, slotTop, back, slotEnd);
            // The slot's end: the chimney's doorway, as wide as the chimney and as tall as a tunnel.
            float doorHalf = cave.ChimneyWidth * 0.5f, door = cave.ChimneyFrom.x;
            Slab("End_W", ledge, ancient, slotW - WALL, door - doorHalf, l.Floor, slotTop + WALL, slotEnd, slotEnd + WALL);
            Slab("End_E", ledge, ancient, door + doorHalf, slotE + WALL, l.Floor, slotTop + WALL, slotEnd, slotEnd + WALL);
            Slab("End_Header", ledge, ancient, door - doorHalf, door + doorHalf, l.Floor + cave.TunnelHeight, slotTop + WALL, slotEnd, slotEnd + WALL);

            // Chimney: a level stub through the slot's end, then a ramp up to the scarp top; the ramp's last metres are open.
            Vector2[] chimney = cave.Chimney;
            Vector2 down = cave.ChimneyDown;
            float exitGround = Area1BlockoutBuilder.Ground(terrain, cave.ChimneyExit - down * 1.5f);
            int last = chimney.Length - 1;
            for (int i = 1; i <= last; i++)
            {
                bool ramp = i == last;
                Tube(ramp ? "Chimney" : $"ChimneyFoot_{i}", root, ancient, At(chimney[i - 1], l.Floor), At(chimney[i], ramp ? exitGround : l.Floor),
                    cave.ChimneyWidth, cave.TunnelHeight, i == 1 ? 0f : BEND, ramp ? 0f : BEND, ramp ? Area1WildsRules.CHIMNEY_HOLE + 1f : 0f,
                    Turn(chimney, i - 1), Turn(chimney, i), roofPastEnds: false);
                // A roof run past a joint between a level piece and a ramp hangs under 1.8 m over the walk and shuts it,
                // so those roofs stop at the joint and a block over it closes the crack between them.
                if (!ramp)
                    Area1BlockoutBuilder.Box($"ChimneyCap_{i}", root, ancient, At(chimney[i], l.Floor + cave.TunnelHeight + WALL + 1.7f),   // its underside clears the ramp's first metres
                        new Vector3(cave.ChimneyWidth + WALL * 2f, 1.8f, cave.ChimneyWidth + WALL * 2f));
            }

            // The ramp's rope and timber steps: dressing, no colliders (the ramp is the walk).
            Vector3 foot = At(chimney[last - 1], l.Floor), top = At(cave.ChimneyExit, exitGround), up = top - foot;
            Vector3 level = new Vector3(up.x, 0f, up.z).normalized, across = new Vector3(level.z, 0f, -level.x);
            Quaternion along = Quaternion.LookRotation(up, Vector3.up);
            Transform rope = Area1BlockoutBuilder.Box("Rope", root, timber, (foot + top) * 0.5f + Vector3.up * 1f - across * (cave.ChimneyWidth * 0.5f - 0.12f),
                new Vector3(0.06f, 0.06f, up.magnitude));
            rope.rotation = along;
            Dressing(rope);
            int steps = Mathf.FloorToInt(up.magnitude / STEP_SPACING);
            for (int i = 1; i < steps; i++)
            {
                Transform step = Area1BlockoutBuilder.Box($"TimberStep_{i:00}", root, timber, Vector3.Lerp(foot, top, i / (float)steps) + Vector3.up * 0.03f,
                    new Vector3(cave.ChimneyWidth - 0.3f, 0.08f, 0.25f));
                step.rotation = along;
                Dressing(step);
            }

            // The hole starts a metre before the ramp's top end: a level sill fills that gap, or a walker going down drops
            // into it and stays there.
            Transform sill = Area1BlockoutBuilder.Box("Chimney_Sill", root, ancient, At(cave.ChimneyExit - down * 1f, exitGround - 0.5f),
                new Vector3(cave.ChimneyWidth + WALL * 2f, 1f, 2f));   // ends flush with the ramp's top: any overlap is a step
            sill.rotation = Quaternion.LookRotation(new Vector3(down.x, 0f, down.y), Vector3.up);

            // The exit: two cut blocks along the open stretch, so the opening reads as a slot cut in the ground.
            Vector2 side = new Vector2(-down.y, down.x);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 at = cave.ChimneyExit + down * (Area1WildsRules.CHIMNEY_HOLE * 0.5f - 0.5f) + side * s * (cave.ChimneyWidth * 0.5f + WALL + EXIT_BLOCK * 0.5f);
                float ground = Area1BlockoutBuilder.Ground(terrain, at);
                Transform slot = Area1BlockoutBuilder.Box(s < 0f ? "ExitSlot_L" : "ExitSlot_R", root, ancient, At(at, ground + EXIT_RISE - 1.5f),
                    new Vector3(EXIT_BLOCK, 3f, Area1WildsRules.CHIMNEY_HOLE + 2f));   // their tops just out of the ground: a cut, not a wall
                slot.rotation = Quaternion.LookRotation(new Vector3(down.x, 0f, down.y), Vector3.up);
            }
        }

        // ----------------------------------------------------------------------------------- sites

        internal static void BuildSites(IReadOnlyDictionary<string, JObject> features, Area1WildsRules rules, Terrain terrain,
            Material timber, Material stone, Material canvas, Material water, GameObject rockLow, Transform root)
        {
            // The lake shore's pieces replace the box stele, the box fishing spot and the stream's own rocks at the lake.
            bool shore = LakeShoreParts.TryLoad(LakeShoreParts.FILE, out LakeShoreParts shoreParts, out string shoreProblem)
                         && ShoreModel(shoreParts, out shoreProblem);
            if (!shore) GameLog.Error(TAG, $"Lake shore: {shoreProblem}. The box stele and fishing spot stand in.");

            foreach (Area1WildsRules.Stream st in rules.Streams)
                BuildStream(st, features, terrain, timber, stone, water, rockLow, Group(st.GroupName, root), shore && st.Id == Area1WildsRules.Stream.CAVE);

            Transform Site(string name, string id, out Vector2 at)
            {
                at = default;
                if (!features.TryGetValue(id, out JObject f) || !Area1BlockoutBuilder.HasPosition(f)) return null;
                at = Area1BlockoutBuilder.Position(f);
                Transform site = Group(name, root);
                site.position = new Vector3(at.x, Area1BlockoutBuilder.Ground(terrain, at), at.y);
                return site;
            }
            Transform Part(string name, Transform site, Material material, Vector3 local, Vector3 size, Vector3 euler = default)
            {
                Transform box = Area1RemoteSites.Local(name, site, material, local, size);
                box.localRotation = Quaternion.Euler(euler);
                return box;
            }
            void FireRing(Transform site, Vector3 centre)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Part($"FireStone_{i}", site, stone, centre + new Vector3(Mathf.Cos(a) * 0.5f, 0.1f, Mathf.Sin(a) * 0.5f), new Vector3(0.3f, 0.25f, 0.3f));
                }
            }

            // The Company's warning at the edge of the safe ground: a gibbet and a board, 5 m off the road.
            Transform gibbet = Site("Gibbet", "wild-gibbet", out _);
            if (gibbet != null)
            {
                Part("Post", gibbet, timber, new Vector3(0f, 2f, 0f), new Vector3(0.3f, 5f, 0.3f));
                Part("Arm", gibbet, timber, new Vector3(0.8f, 4.3f, 0f), new Vector3(1.9f, 0.25f, 0.25f));
                Part("Brace", gibbet, timber, new Vector3(0.45f, 3.8f, 0f), new Vector3(1.2f, 0.15f, 0.15f), new Vector3(0f, 0f, 45f));
                Part("Cage", gibbet, canvas, new Vector3(1.5f, 3.1f, 0f), new Vector3(0.55f, 1.7f, 0.45f));
                Part("BoardPost", gibbet, timber, new Vector3(-1.8f, 0.6f, 1f), new Vector3(0.15f, 2.2f, 0.15f));
                Part("WarningBoard", gibbet, timber, new Vector3(-1.8f, 1.4f, 1.1f), new Vector3(1.2f, 0.7f, 0.08f));
            }

            Transform cart = Site("BrokenCart", "wild-broken-cart", out _);
            if (cart != null)
            {
                Part("Bed", cart, timber, new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 0.3f, 1.5f), new Vector3(0f, 25f, 14f));
                Part("Wheel", cart, timber, new Vector3(-0.9f, 0.55f, 0.9f), new Vector3(1.1f, 1.1f, 0.15f), new Vector3(0f, 25f, 0f));
                Part("WheelOff", cart, timber, new Vector3(1.8f, 0.1f, -1.4f), new Vector3(1.1f, 0.15f, 1.1f));
                Part("Shaft", cart, timber, new Vector3(-2.4f, 0.3f, -0.6f), new Vector3(2.2f, 0.12f, 0.12f), new Vector3(0f, 25f, -8f));
                Part("Block_0", cart, stone, new Vector3(1.4f, 0.3f, 0.6f), new Vector3(0.9f, 0.6f, 0.6f), new Vector3(0f, 40f, 0f));
                Part("Block_1", cart, stone, new Vector3(2.3f, 0.25f, 1.5f), new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 75f, 0f));
                Part("Block_2", cart, stone, new Vector3(0.6f, 0.9f, 0f), new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 25f, 14f));
            }

            // A worker who ran: cold fire, bedroll, the body, a pack. Out of sight of the road, behind knoll 1.
            Transform hollow = Site("RunawaysHollow", "wild-runaways-hollow", out _);
            if (hollow != null)
            {
                FireRing(hollow, Vector3.zero);
                Part("Bedroll", hollow, canvas, new Vector3(1.6f, 0.08f, 0.4f), new Vector3(1.9f, 0.15f, 0.7f), new Vector3(0f, 20f, 0f));
                Part("Body", hollow, canvas, new Vector3(-1.9f, 0.15f, -1.2f), new Vector3(1.7f, 0.3f, 0.5f), new Vector3(0f, -35f, 0f));
                Part("Pack", hollow, timber, new Vector3(1.2f, 0.2f, -1.1f), new Vector3(0.5f, 0.4f, 0.4f));
                Part("LeanTo", hollow, canvas, new Vector3(2f, 0.9f, 1.3f), new Vector3(2.4f, 0.06f, 1.8f), new Vector3(35f, 20f, 0f));
            }

            // The wolves' bowl and den (spec-area-1-wolf-meadow): pieces from the meadow's parts file, else four boxes. Without the
            // forest patch there is no den cut and no bowl, so the boxes stand there as before.
            Transform meadow = Site("WolfMeadow", "wild-wolf-meadow", out Vector2 meadowAt);
            if (meadow != null && !(rules?.TheWood != null && Area1WolfMeadow.TryBuild(terrain, meadow, rules.TheWood)))
            {
                Part("Body", meadow, canvas, new Vector3(3f, 0.15f, -2f), new Vector3(1.7f, 0.3f, 0.5f), new Vector3(0f, 60f, 0f));
                Part("Pack", meadow, timber, new Vector3(4.2f, 0.2f, -0.6f), new Vector3(0.5f, 0.4f, 0.4f), new Vector3(0f, 15f, 0f));
                Part("Bones", meadow, stone, new Vector3(-2.5f, 0.1f, 3f), new Vector3(1.2f, 0.2f, 0.8f));
                var at = new Vector3(meadowAt.x - 6f, Area1BlockoutBuilder.Ground(terrain, meadowAt + new Vector2(-6f, 4f)) - 0.4f, meadowAt.y + 4f);
                Area1SitesBuilder.PlaceRock(rockLow, "DenRock", meadow, at, 40f, new Vector3(1.5f, 1.2f, 1.5f));
            }

            // The stele point and the night fishing cove (spec-area-1-wilds-lake-shore): pieces from the lake shore's parts
            // file. Without it, one box monolith and a box camp, as before.
            Transform stele = Site("Stele", "wild-stele", out _);
            Transform fishing = Site("FishingSpot", "wild-fishing-spot", out _);
            if (shore)
            {
                Transform bank = Group("Shore", root);
                if (stele != null) bank.position = stele.position;
                BuildShore(shoreParts, terrain, new Dictionary<string, Transform> { ["Stele"] = stele, ["FishingSpot"] = fishing, ["Shore"] = bank });
            }
            else
            {
                if (stele != null)
                    Part("Monolith", stele, stone, new Vector3(0f, 2.2f, 0f), new Vector3(2.4f, 8.4f, 1.2f), new Vector3(14f, 30f, 9f));
                if (fishing != null)
                {
                    FireRing(fishing, new Vector3(0f, 0f, -1.5f));
                    Part("LogSeat", fishing, timber, new Vector3(-1.2f, 0.2f, -2.4f), new Vector3(1.8f, 0.4f, 0.4f), new Vector3(0f, 30f, 0f));
                    Part("Rod", fishing, timber, new Vector3(0.8f, 0.7f, 0.8f), new Vector3(0.05f, 0.05f, 2.6f), new Vector3(-25f, 10f, 0f));
                    Part("Creel", fishing, timber, new Vector3(1.3f, 0.15f, -0.4f), new Vector3(0.4f, 0.3f, 0.3f));
                }
            }

            // The Tooth: ledges winding up its back (east and south, away from the road), a cairn and a cache on top.
            foreach (Area1WildsRules.Crag crag in rules.Crags)
            {
                Transform tooth = Group("Tooth", root);
                float top = Area1BlockoutBuilder.Ground(terrain, crag.At);
                tooth.position = new Vector3(crag.At.x, top, crag.At.y);
                float foot = Area1BlockoutBuilder.Ground(terrain, crag.At + Vector2.right * (crag.Radius + 2f));
                int steps = Mathf.Max(1, Mathf.CeilToInt((top - foot) / LEDGE_STEP) - 1);
                for (int i = 0; i < steps; i++)
                {
                    float t = i / (float)steps;
                    float angle = Mathf.Lerp(-10f, -230f, t) * Mathf.Deg2Rad;   // from the east, round by the south, to the west
                    float radius = Mathf.Lerp(crag.Radius * 0.85f, crag.Radius * 0.38f, t);
                    float y = foot + (i + 1) * LEDGE_STEP;
                    var size = new Vector3(2.6f, 4f, 2.6f);
                    Transform step = Area1BlockoutBuilder.Box($"Ledge_{i:00}", tooth, stone,
                        new Vector3(crag.At.x + Mathf.Cos(angle) * radius, y - size.y * 0.5f, crag.At.y + Mathf.Sin(angle) * radius), size);
                    step.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                }
                Part("Cairn_0", tooth, stone, new Vector3(0.9f, 0.25f, 0.6f), new Vector3(0.9f, 0.5f, 0.9f));
                Part("Cairn_1", tooth, stone, new Vector3(0.9f, 0.7f, 0.6f), new Vector3(0.65f, 0.4f, 0.65f), new Vector3(0f, 30f, 0f));
                Part("Cairn_2", tooth, stone, new Vector3(0.9f, 1.05f, 0.6f), new Vector3(0.4f, 0.3f, 0.4f), new Vector3(0f, 55f, 0f));
                Part("ToothCache", tooth, timber, new Vector3(-0.8f, 0.25f, -0.5f), new Vector3(0.8f, 0.5f, 0.5f), new Vector3(0f, 20f, 0f));
            }
        }

        // ------------------------------------------------------------------------------- lake shore

        /// <summary>Blender material name → project material, for the lake shore's model.</summary>
        internal static readonly Dictionary<string, string> SHORE_MATERIALS = new Dictionary<string, string>
        {
            ["Wh_Wood"] = CAMP_MATERIALS + "M_Camp_HutShell.mat", ["Wh_Frame"] = CAMP_MATERIALS + "M_Camp_HutShellDark.mat",
            ["Wh_ShinglePale"] = CAMP_MATERIALS + "M_Camp_ShinglePale.mat", ["Wh_Rubble"] = CAMP_MATERIALS + "M_Camp_Rubble.mat",
            ["Wh_Rope"] = CAMP_MATERIALS + "M_Camp_Rope.mat", ["Ls_Ash"] = CAMP_MATERIALS + "M_Camp_Ash.mat",
            ["Ls_Charcoal"] = CAMP_MATERIALS + "M_Camp_Charcoal.mat", ["Ls_Wicker"] = CAMP_MATERIALS + "M_Camp_Straw.mat",
            ["Ls_CutStone"] = MATERIAL_FOLDER + "M_Cave_CutStone.mat", ["Ls_Inscription"] = MATERIAL_FOLDER + "M_Cave_Inscription.mat",
        };

        /// <summary>True when the model holds every mesh the parts file names and every material of those meshes has a project material.</summary>
        private static bool ShoreModel(LakeShoreParts parts, out string problem)
        {
            problem = null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(LakeShoreParts.MODEL);
            if (model == null) { problem = LakeShoreParts.MODEL; return false; }
            foreach (string name in parts.Pieces.SelectMany(p => p.Meshes).Select(m => m.Name).Distinct())
            {
                Transform part = model.transform.Find(name);
                var renderer = part != null ? part.GetComponent<MeshRenderer>() : null;
                if (renderer == null || part.GetComponent<MeshFilter>() == null) { problem = $"{LakeShoreParts.MODEL} (object {name})"; return false; }
                foreach (Material m in renderer.sharedMaterials)
                    if (m == null || !SHORE_MATERIALS.TryGetValue(m.name, out string path) || AssetDatabase.LoadAssetAtPath<Material>(path) == null)
                    { problem = $"{LakeShoreParts.MODEL}: no project material for '{(m != null ? m.name : "none")}' of {name}"; return false; }
            }
            return true;
        }

        /// <summary>
        /// The lake shore's pieces (look and brief: Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md), one object per piece under
        /// <c>&lt;site&gt;/Pieces</c>, each movable through the Hand Edits window: the standing stones, the fishing kit, groups
        /// of pack boulders and stones, groups of ferns, drift logs. Rocks and plants are seated on the ground as it is
        /// now; a plant whose ground lies under the water is left out. A missing pack prefab is named in one error.
        /// </summary>
        private static void BuildShore(LakeShoreParts parts, Terrain terrain, Dictionary<string, Transform> sites)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(LakeShoreParts.MODEL);
            var missing = new List<string>();
            var prefabs = new Dictionary<string, GameObject>();
            float Ground(Vector2 p) => Area1BlockoutBuilder.Ground(terrain, p);
            GameObject Pack(string name)
            {
                if (prefabs.TryGetValue(name, out GameObject found)) return found;
                found = FindPrefab(name);
                if (found == null) missing.Add("pack prefab " + name);
                return prefabs[name] = found;
            }

            foreach (LakeShoreParts.Piece p in parts.Pieces)
            {
                if (!sites.TryGetValue(p.Site, out Transform site) || site == null) { missing.Add($"site {p.Site} (its layout feature)"); continue; }
                Transform pieces = site.Find(PIECES);
                if (pieces == null) pieces = Group(PIECES, site);
                Transform piece = Group(p.Name, pieces);
                piece.SetPositionAndRotation(At(p.At, p.Level ? p.Y : Ground(p.At) + p.Y), Quaternion.Euler(p.Pitch, p.Yaw, p.Roll));

                foreach (LakeShoreParts.MeshRef m in p.Meshes)
                {
                    Transform source = model.transform.Find(m.Name);
                    Transform part = Group(m.Name, piece);
                    Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials
                        .Select(x => AssetDatabase.LoadAssetAtPath<Material>(SHORE_MATERIALS[x.name])).ToArray();
                    var modifier = part.gameObject.AddComponent<NavMeshModifier>();
                    if (m.Bake == "ignore") modifier.ignoreFromBuild = true;
                    else if (m.Bake == "notWalkable") { modifier.overrideArea = true; modifier.area = NOT_WALKABLE; }
                    if (m.Collider == "box")
                    {
                        var box = part.gameObject.AddComponent<BoxCollider>();
                        box.center = parts.Boxes[m.Name].center;
                        box.size = parts.Boxes[m.Name].size;
                    }
                    else if (m.Collider == "mesh") part.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                }

                Vector2 World(Vector2 offset)
                {
                    Vector3 w = piece.position + Quaternion.Euler(0f, p.Yaw, 0f) * new Vector3(offset.x, 0f, offset.y);
                    return new Vector2(w.x, w.z);
                }
                for (int i = 0; i < p.Rocks.Count; i++)
                {
                    LakeShoreParts.Rock r = p.Rocks[i];
                    GameObject prefab = Pack(r.Prefab);
                    if (prefab == null) continue;
                    Vector2 at = World(r.Offset);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piece);
                    instance.name = $"{(r.Collides ? "Boulder" : "Stone")}_{i:00}";
                    Bounds own = PrefabBounds(prefab);
                    Quaternion turn = Quaternion.Euler(0f, r.Yaw, 0f);
                    Vector3 scale = Vector3.one * r.Scale;
                    Vector3 offset = turn * Vector3.Scale(new Vector3(own.center.x, own.min.y, own.center.z), scale);
                    // On a slope a level rock hangs over the low side: it leans with the ground under it (40 degrees at most).
                    float reach = Mathf.Max(own.extents.x, own.extents.z) * r.Scale * 0.7f;
                    float west = Ground(at + Vector2.left * reach), east = Ground(at + Vector2.right * reach);
                    float south = Ground(at + Vector2.down * reach), north = Ground(at + Vector2.up * reach);
                    Vector3 normal = new Vector3(west - east, 2f * reach, south - north).normalized;
                    Quaternion lean = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), 40f);
                    float seat = Mathf.Min(Ground(at), (west + east + south + north) * 0.25f);
                    instance.transform.SetPositionAndRotation(At(at, seat) - lean * (offset + Vector3.up * (own.size.y * r.Scale * r.Sunk)), lean * turn);
                    instance.transform.localScale = scale;
                    bool hasCollider = false;
                    foreach (Collider c in instance.GetComponentsInChildren<Collider>()) { c.enabled = r.Collides; hasCollider = true; }
                    if (r.Collides && !hasCollider) AddRockCollider(instance);
                    if (!r.Collides) instance.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                }
                for (int i = 0; i < p.Plants.Count; i++)
                {
                    LakeShoreParts.Plant g = p.Plants[i];
                    GameObject prefab = Pack(g.Prefab);
                    if (prefab == null) continue;
                    Vector2 at = World(g.Offset);
                    float ground = Ground(at);
                    bool laid = g.Lift > 0f;   // cut greenery laid over something, not growing
                    if (!laid && ground < parts.Water + 0.1f) continue;
                    Transform plant = PlantCopy(prefab, g.Prefab == StreamLayout.FERN ? StreamLayout.FERN_LOD : StreamLayout.PLANT_LOD, $"Fern_{i:00}", piece);
                    plant.SetPositionAndRotation(At(at, laid ? piece.position.y + g.Lift : ground - 0.03f), Quaternion.Euler(laid ? 75f : 0f, g.Yaw, 0f));
                    plant.localScale = Vector3.one * g.Scale;
                }
            }
            if (missing.Count > 0) GameLog.Error(TAG, $"Lake shore: {string.Join("; ", missing.Distinct())}. Those pieces are left out.");
        }

        /// <summary>
        /// The stream (spec-area-1-wilds-stream; look: Art/Environment/Wilds/STREAM_CONCEPTS.md), as pieces under
        /// <c>Stream/Pieces</c>: <c>Water</c> (one ribbon on the surface) and <c>Bed</c> (the pebble strip draped on the
        /// ground), both dressing; the rocks, stones and ferns of <see cref="StreamLayout"/>, one group per stretch; and
        /// the <c>Footbridge</c>. The bed is the walk: only bank boulders and the bridge collide. Whatever is missing
        /// (a material, the bridge's model, a pack prefab) is named in one error and replaced by the graybox or left out.
        /// A stream narrow enough to step over (<see cref="Area1WildsRules.Stream.StepOver"/>) is its water and bed only.
        /// </summary>
        internal static void BuildStream(Area1WildsRules.Stream st, IReadOnlyDictionary<string, JObject> features, Terrain terrain,
            Material timber, Material stone, Material water, GameObject rockLow, Transform root, bool shoreAtLake = false)
        {
            var missing = new List<string>();
            Transform pieces = Group(PIECES, root);
            float Ground(Vector2 p) => Area1BlockoutBuilder.Ground(terrain, p);
            float total = st.Length;

            // Water: one ribbon from the mouth to the lake, its edges under the banks, fading out at the lake's level.
            var flow = AssetDatabase.LoadAssetAtPath<Material>(STREAM_WATER);
            Mesh ribbon = flow == null ? null : StreamWaterMesh.Build(StreamWaterMesh.Sections(st, 0f, total, st.WaterReach, Ground, st.StepOver, true), "StreamWater");
            if (ribbon != null) MeshPiece("Water", pieces, ribbon, flow);
            else
            {
                if (flow == null) missing.Add(STREAM_WATER);
                BuildWaterBoxes(st, water, Group("Water", pieces));
            }

            // Bed: pebbles over the terrain's own paint, from just outside the mouth's hole to the lake.
            var pebbles = AssetDatabase.LoadAssetAtPath<Material>(STREAM_BED);
            Mesh bed = pebbles == null ? null : StreamWaterMesh.BuildBed(st, BED_FROM, total, st.BedReach, Ground, "StreamBed");
            if (bed != null) MeshPiece("Bed", pieces, bed, pebbles);
            else if (pebbles == null) missing.Add(STREAM_BED);

            void Report()
            {
                if (missing.Count > 0)
                    GameLog.Error(TAG, $"Stream '{st.Id}': {string.Join("; ", missing.Distinct())}. The graybox stands in or the dressing is left out.");
            }
            if (st.Id != Area1WildsRules.Stream.CAVE) { Report(); return; }   // the footbridge, the dressing and the lake mouth are the cave stream's

            // Footbridge first: the dressing keeps off its line.
            (Vector2 a, Vector2 b)? bridgeLine = null;
            if (features.TryGetValue(FOOTBRIDGE_FEATURE, out JObject f) && Area1BlockoutBuilder.HasPosition(f))
            {
                Vector2 at = Area1BlockoutBuilder.Position(f);
                float yaw = (float?)f["yaw"] ?? 0f;
                Transform bridge = Group("Footbridge", pieces);
                if (FootbridgeParts.TryLoad(FOOTBRIDGE_PARTS, out FootbridgeParts parts, out string problem)
                    && BuildFootbridge(parts, st, at, yaw, terrain, bridge, out problem))
                {
                    Vector3 x3 = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    var x = new Vector2(x3.x, x3.z);
                    bridgeLine = (at + x * (parts.DeckFrom - parts.RampLength), at + x * parts.DeckTo);
                }
                else
                {
                    missing.Add(problem);
                    BuildBoxFootbridge(st, at, yaw, terrain, timber, bridge);
                }
            }

            // Rocks, stones and plants, one group per stretch, each seated on the ground as it is now.
            var groups = new Dictionary<string, Transform>();
            foreach ((string piece, float from, float to) in StreamLayout.Spans(st))
            {
                Transform g = Group(piece, pieces);
                Vector2 mid = st.PointAt((from + to) * 0.5f, 0f);
                g.position = At(mid, Ground(mid));
                groups[piece] = g;
            }
            if (StreamLayout.FordAlong(st, out float ford))
            {
                Transform g = Group("Ford", pieces);
                Vector2 mid = st.PointAt(ford, 0f);
                g.position = At(mid, Ground(mid));
                groups["Ford"] = g;
            }
            var prefabs = new Dictionary<string, GameObject>();
            GameObject Pack(string name)
            {
                if (prefabs.TryGetValue(name, out GameObject found)) return found;
                found = FindPrefab(name);
                if (found == null) missing.Add("pack prefab " + name);
                return prefabs[name] = found;
            }
            var counts = new Dictionary<string, int>();
            foreach (StreamLayout.Item item in StreamLayout.Plan(st, bridgeLine, SEED))
            {
                if (!groups.TryGetValue(item.Piece, out Transform group)) continue;
                if (shoreAtLake && item.Piece == LAKE_MOUTH) continue;   // the lake shore's own boulders and ferns stand at the inlet
                Vector2 p = st.PointAt(item.Along, item.Side);
                counts.TryGetValue(item.Piece + item.Kind, out int n);
                counts[item.Piece + item.Kind] = n + 1;
                string name = $"{item.Kind}_{n:00}";
                Quaternion turn = Quaternion.Euler(0f, item.Yaw, 0f);
                if (item.Kind == StreamLayout.Kind.Fern || item.Kind == StreamLayout.Kind.Plant)
                {
                    GameObject prefab = Pack(item.Kind == StreamLayout.Kind.Fern ? StreamLayout.FERN : StreamLayout.PLANT);
                    if (prefab == null) continue;
                    Transform plant = PlantCopy(prefab, item.Kind == StreamLayout.Kind.Fern ? StreamLayout.FERN_LOD : StreamLayout.PLANT_LOD, name, group);
                    plant.SetPositionAndRotation(At(p, Ground(p) - 0.03f), turn);
                    plant.localScale = Vector3.one * item.Scale;
                    continue;
                }
                StreamLayout.Rock rock = (item.Kind == StreamLayout.Kind.Boulder ? StreamLayout.Boulders : StreamLayout.Stones)[item.Variant];
                GameObject rockPrefab = Pack(rock.Prefab);
                if (rockPrefab == null) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab, group);
                instance.name = name;
                // The pack's pivots are off their rocks: seat the mesh's own middle on the point, its foot sunk in the ground.
                Bounds own = PrefabBounds(rockPrefab);
                Vector3 scale = Vector3.one * item.Scale;
                Vector3 offset = turn * Vector3.Scale(new Vector3(own.center.x, own.min.y, own.center.z), scale);
                instance.transform.SetPositionAndRotation(At(p, Ground(p) - rock.Height * item.Scale * item.Sunk) - offset, turn);
                instance.transform.localScale = scale;
                bool hasCollider = false;
                foreach (Collider c in instance.GetComponentsInChildren<Collider>()) { c.enabled = item.Collides; hasCollider = true; }
                if (item.Collides && !hasCollider) AddRockCollider(instance);
                if (!item.Collides) instance.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }

            Report();
        }

        /// <summary>A generated mesh as a piece of dressing: drawn, never collided with, left out of the bake, casting no shadow.</summary>
        internal static void MeshPiece(string name, Transform parent, Mesh mesh, Material material)
        {
            Transform piece = Group(name, parent);
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            piece.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        /// <summary>One detail level of a pack plant as a plain mesh object: no LOD group, no collider, out of the bake.</summary>
        internal static Transform PlantCopy(GameObject prefab, int lod, string name, Transform parent)
        {
            Renderer source = null;
            var group = prefab.GetComponentInChildren<LODGroup>();
            if (group != null)
            {
                LOD[] lods = group.GetLODs();
                source = lods[Mathf.Min(lod, lods.Length - 1)].renderers.FirstOrDefault(r => r != null);
            }
            if (source == null) source = prefab.GetComponentInChildren<MeshRenderer>();
            Transform plant = Group(name, parent);
            Transform mesh = Group("Mesh", plant);
            // Keep the renderer's own pose inside the prefab (pack plants are turned or scaled on a child).
            mesh.localPosition = prefab.transform.InverseTransformPoint(source.transform.position);
            mesh.localRotation = Quaternion.Inverse(prefab.transform.rotation) * source.transform.rotation;
            mesh.localScale = source.transform.lossyScale;
            mesh.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var renderer = mesh.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            plant.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return plant;
        }

        /// <summary>The bounds of a prefab's most detailed mesh, in the prefab's own frame.</summary>
        internal static Bounds PrefabBounds(GameObject prefab)
        {
            var group = prefab.GetComponentInChildren<LODGroup>();
            Renderer r = group != null ? group.GetLODs()[0].renderers.FirstOrDefault(x => x != null) : null;
            if (r == null) r = prefab.GetComponentInChildren<MeshRenderer>();
            return r != null ? r.bounds : new Bounds(Vector3.zero, Vector3.one);
        }

        /// <summary>A mesh collider on a pack rock that has none, from its coarsest detail level.</summary>
        internal static void AddRockCollider(GameObject rock)
        {
            var group = rock.GetComponentInChildren<LODGroup>();
            Renderer r = null;
            if (group != null)
            {
                LOD[] lods = group.GetLODs();
                for (int i = lods.Length - 1; i >= 0 && r == null; i--) r = lods[i].renderers.FirstOrDefault(x => x != null);
            }
            if (r == null) r = rock.GetComponentInChildren<MeshRenderer>();
            if (r == null) return;
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        }

        internal static GameObject FindPrefab(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/Hivemind" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        /// <summary>
        /// The trestle footbridge from its model and parts file: the level deck seated over the water, the ramp pitched
        /// about its hinge until its foot meets the ground, a walk box on each and a capsule per leg. Deck and ramp are
        /// collected by the bake (agents can cross); the bed under the deck closes.
        /// </summary>
        private static bool BuildFootbridge(FootbridgeParts parts, Area1WildsRules.Stream st, Vector2 at, float yaw, Terrain terrain,
            Transform bridge, out string problem)
        {
            problem = null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FOOTBRIDGE_MODEL);
            Transform deckModel = model != null ? model.transform.Find("Deck") : null, rampModel = model != null ? model.transform.Find("Ramp") : null;
            if (deckModel == null || rampModel == null) { problem = $"{FOOTBRIDGE_MODEL} (objects Deck and Ramp)"; return false; }
            foreach (Transform part in new[] { deckModel, rampModel })
                if (part.GetComponent<MeshRenderer>().sharedMaterials.Any(m => m == null || !m.name.StartsWith("M_Camp_", System.StringComparison.Ordinal)))
                { problem = $"{FOOTBRIDGE_MODEL}: remap its materials to M_Camp_* (model importer, Materials tab)"; return false; }

            st.Distance(at, out float along, out _);
            bridge.SetPositionAndRotation(At(at, st.SurfaceAt(along) + parts.OverWater), Quaternion.Euler(0f, yaw, 0f));

            Transform Part(string name, Transform source, Transform parent)
            {
                Transform part = Group(name, parent);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
                return part;
            }
            void WalkBox(string name, Transform parent, float from, float to, float thickness)
            {
                var box = Group(name, parent).gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3((from + to) * 0.5f, -thickness * 0.5f, 0f);
                box.size = new Vector3(to - from, thickness, parts.Width);
                box.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;   // the planks are the walk surface
            }

            Transform deck = Part("Deck", deckModel, bridge);
            WalkBox("Deck_Walk", deck, parts.DeckFrom, parts.DeckTo, parts.Thickness);
            for (int i = 0; i < parts.Legs.Count; i++)
            {
                FootbridgeParts.Leg leg = parts.Legs[i];
                var capsule = Group($"Leg_{i}", deck).gameObject.AddComponent<CapsuleCollider>();
                capsule.transform.localPosition = new Vector3(leg.X, (leg.Top + leg.Bottom) * 0.5f, leg.Z);
                capsule.radius = leg.Radius;
                capsule.height = leg.Top - leg.Bottom;
                capsule.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }

            // The ramp: its foot's top lands a plank over the ground.
            Transform ramp = Part("Ramp", rampModel, bridge);
            ramp.localPosition = new Vector3(parts.DeckFrom, 0f, 0f);
            Vector3 hinge = ramp.position, out3 = -(bridge.rotation * Vector3.right);
            float pitch = 0f;
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 foot = hinge + out3 * (parts.RampLength * Mathf.Cos(pitch * Mathf.Deg2Rad));
                float drop = hinge.y - (Area1BlockoutBuilder.Ground(terrain, new Vector2(foot.x, foot.z)) + 0.04f);
                pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(drop / parts.RampLength, -1f, 1f)) * Mathf.Rad2Deg, 0f, RAMP_MAX_PITCH);
            }
            ramp.localRotation = Quaternion.Euler(0f, 0f, pitch);
            WalkBox("Ramp_Walk", ramp, -parts.RampLength, 0f, parts.Thickness);
            return true;
        }

        /// <summary>The water as flat boxes, one per segment: the fallback when the stream's own material is missing.</summary>
        private static void BuildWaterBoxes(Area1WildsRules.Stream st, Material water, Transform root)
        {
            float walked = 0f;
            for (int i = 1; i < st.Line.Length; i++)
            {
                float length = Vector2.Distance(st.Line[i - 1], st.Line[i]);
                if (length < 0.01f) continue;
                Vector3 a = At(st.Line[i - 1], st.SurfaceAt(walked)), b = At(st.Line[i], st.SurfaceAt(walked + length));
                walked += length;
                // A pool (deep water at either end) fills the bed's flat width; a run keeps to its middle.
                float wide = Mathf.Max(st.Depth[i - 1], st.Depth[i]) >= POOL_DEPTH ? st.Width - 0.2f : st.WaterWidth;
                Transform ribbon = Area1BlockoutBuilder.Box($"Water_{i:00}", root, water, (a + b) * 0.5f, new Vector3(wide, 0.04f, (b - a).magnitude + WATER_OVERLAP));
                ribbon.rotation = Quaternion.LookRotation(b - a, Vector3.up);
                Dressing(ribbon);
            }
        }

        /// <summary>
        /// The graybox footbridge (the fallback without the model): a plank deck from bank to bank, just over the water. Its
        /// ends sit on the ground, and over the bed it stays a step high, so a walker coming up the stream steps over it.
        /// </summary>
        private static void BuildBoxFootbridge(Area1WildsRules.Stream st, Vector2 at, float yaw, Terrain terrain, Material timber, Transform bridge)
        {
            Vector3 x3 = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector2 x = new Vector2(x3.x, x3.z), z = new Vector2(-x.y, x.x);
            float half = FOOTBRIDGE_LENGTH * 0.5f;
            st.Distance(at, out float along, out _);
            float yA = Area1BlockoutBuilder.Ground(terrain, at - x * half) + 0.05f, yB = Area1BlockoutBuilder.Ground(terrain, at + x * half) + 0.05f;
            float yC = Mathf.Max(Mathf.Min((yA + yB) * 0.5f, st.BedAt(along) + DECK_STEP), st.SurfaceAt(along) + 0.05f);
            Vector3 a = At(at - x * half, yA), mid = At(at, yC), b = At(at + x * half, yB);
            int n = 0;
            foreach ((Vector3 from, Vector3 to) in new[] { (a, mid), (mid, b) })
            {
                Transform plank = Area1BlockoutBuilder.Box($"Deck_{n++}", bridge, timber, (from + to) * 0.5f - Vector3.up * 0.075f,
                    new Vector3(1f, 0.15f, (to - from).magnitude + 0.1f));
                plank.rotation = Quaternion.LookRotation(to - from, Vector3.up);
            }
            int post = 0;
            foreach (float u in new[] { -half + 0.3f, half - 0.3f })
                foreach (float v in new[] { -0.45f, 0.45f })
                {
                    Vector2 p = at + x * u + z * v;
                    float low = Area1BlockoutBuilder.Ground(terrain, p) - 0.5f, high = (u < 0f ? yA : yB) + 0.6f;   // a handhold over each end
                    Area1BlockoutBuilder.Box($"Post_{post++}", bridge, timber, At(p, (low + high) * 0.5f), new Vector3(0.15f, high - low, 0.15f));
                }
        }

        // --------------------------------------------------------------------------------- helpers

        internal static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        /// <summary>Dressing only: no collider, and left out of the NavMesh bake (a bake collects render meshes).</summary>
        private static void Dressing(Transform piece)
        {
            Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        private static void Link(Transform root, Vector3 from, Vector3 to, float width)
        {
            NavMeshLink link = root.gameObject.AddComponent<NavMeshLink>();
            link.startPoint = root.InverseTransformPoint(from);
            link.endPoint = root.InverseTransformPoint(to);
            link.width = width;
            link.bidirectional = true;
            link.autoUpdate = false;
        }

        /// <summary>The turn a line makes at point <paramref name="i"/>: -1 left, +1 right, 0 at its ends or when straight.</summary>
        private static int Turn(Vector2[] line, int i)
        {
            if (i <= 0 || i >= line.Length - 1) return 0;
            Vector2 a = line[i] - line[i - 1], b = line[i + 1] - line[i];
            float cross = a.x * b.y - a.y * b.x;
            return Mathf.Abs(cross) < 1e-4f ? 0 : cross > 0f ? -1 : 1;
        }

        internal static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>An axis-aligned block between world bounds.</summary>
        private static void Slab(string name, Transform parent, Material material, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            if (x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f) return;
            Area1BlockoutBuilder.Box(name, parent, material, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, y1 - y0, z1 - z0));
        }

        /// <summary>
        /// A passage from floor point <paramref name="a"/> to <paramref name="b"/>: floor, two walls and a roof, pitched with
        /// the slope. The pieces run past each end by the given lengths; the roof stops <paramref name="openEnd"/> short of b.
        /// </summary>
        private static void Tube(string name, Transform parent, Material material, Vector3 a, Vector3 b, float width, float height,
            float before, float after, float openEnd, int turnBefore = 0, int turnAfter = 0, bool roofPastEnds = true)
        {
            Transform tube = Group(name, parent);
            float length = Vector3.Distance(a, b);
            tube.SetPositionAndRotation(a, Quaternion.LookRotation(b - a, Vector3.up));
            float run = length + before + after, mid = (length + after - before) * 0.5f;
            Area1RemoteSites.Local("Floor", tube, material, new Vector3(0f, -WALL * 0.5f, mid), new Vector3(width + WALL * 2f, WALL, run));
            // Where the roof is open the walls would stand out of the ground: they stop with the roof, and upright curbs
            // level with the top end close the sides of the open stretch instead.
            // At a bend only the outer wall runs past the joint: the inner one would stand in the next piece's way.
            // A pitched wall leans back over its own start, into the piece before it: a steep tube
            // begins its walls where their tops clear the joint, and upright jambs close the sides up to there.
            Vector3 dir = (b - a).normalized;
            float pitch = Mathf.Abs(dir.y), leanStart = pitch > 0.2f ? (height + WALL * 0.5f) * pitch / Mathf.Sqrt(1f - pitch * pitch) : 0f;
            if (leanStart > 0f)
            {
                Vector3 level = new Vector3(dir.x, 0f, dir.z).normalized, sideways = new Vector3(level.z, 0f, -level.x);
                float jambRun = leanStart * Mathf.Sqrt(1f - pitch * pitch) + WALL * 0.5f, jambTop = a.y + height + WALL + jambRun * pitch;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 centre = a + level * jambRun * 0.5f + sideways * side * (width + WALL) * 0.5f;
                    centre.y = (a.y - WALL + jambTop) * 0.5f;
                    Transform jamb = Area1BlockoutBuilder.Box(side < 0f ? "Jamb_L" : "Jamb_R", tube, material, centre, new Vector3(WALL, jambTop - a.y + WALL, jambRun));
                    jamb.rotation = Quaternion.LookRotation(level, Vector3.up);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                float back = leanStart > 0f ? -leanStart : turnBefore == 0 || side == -turnBefore ? before : 0f;
                float front = openEnd > 0f ? length - openEnd : length + (turnAfter == 0 || side == -turnAfter ? after : 0f);
                Area1RemoteSites.Local(side < 0 ? "Wall_L" : "Wall_R", tube, material,
                    new Vector3(side * (width + WALL) * 0.5f, height * 0.5f, (front - back) * 0.5f), new Vector3(WALL, height + WALL, front + back));
            }
            if (openEnd > 0f)
            {
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z).normalized, across = new Vector3(flat.z, 0f, -flat.x);
                float reach = openEnd + after, low = b.y - reach * Mathf.Abs((b - a).normalized.y) - WALL;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 centre = b - flat * (reach * 0.5f - after * 0.5f) + across * side * (width + WALL) * 0.5f;
                    centre.y = (low + b.y) * 0.5f;
                    Transform curb = Area1BlockoutBuilder.Box(side < 0f ? "Curb_L" : "Curb_R", tube, material, centre, new Vector3(WALL, b.y - low, reach + after));
                    curb.rotation = Quaternion.LookRotation(flat, Vector3.up);
                }
            }
            float roofBack = roofPastEnds ? before : 0f;
            float roofFront = openEnd > 0f ? length - openEnd : length + (roofPastEnds ? after : 0f);
            if (roofFront + roofBack > 0.1f)
                Area1RemoteSites.Local("Roof", tube, material, new Vector3(0f, height + WALL * 0.5f, (roofFront - roofBack) * 0.5f),
                    new Vector3(width + WALL * 2f, WALL, roofFront + roofBack));
        }
    }
}
