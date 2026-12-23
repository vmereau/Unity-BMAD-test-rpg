using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Clutter = Game.Editor.World.CampClutterRules;
using Ground = Game.Editor.World.CampGroundRules;

namespace Game.Editor.World
{
    /// <summary>
    /// Scatters the camp ground clutter (spec-area-1-camp-ground-clutter): small kit stones, rubble heaps, chips, twigs,
    /// straw, charcoal and ash as collider-free prefab instances under the scene root <see cref="ROOT"/>, placed by
    /// <see cref="CampClutterRules"/> from <c>camp-ground.json</c> and the scene measures of <see cref="CampGroundPainter"/>.
    /// Hand moves, deletions and additions are kept through <see cref="CampClutterEdits"/>. Writes only that root, the
    /// edits file and (on its own command) the clutter prefabs and materials.
    /// </summary>
    public static class CampClutterScatter
    {
        private const string TAG = "[CampClutter]";

        public const string ROOT = "CampGroundClutter";
        public const string PREFAB_FOLDER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const string MATERIAL_FOLDER = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string TERRAIN_ASSET = "Assets/_Game/Art/Terrain/StartingTownTerrain.asset";

        private const float WATER_TOP = -2f;           // Water_Volume's top
        private const float MIN_ZONE_SHARE = 0.4f;     // a piece stands only where the zones own the ground
        private const float LANE_CLEAR = 0.35f;        // nothing on the escort lanes' centre lines
        private const string LANES = "ArrivalSequence/HutLanes";
        private const float ROCK_FOOT_REACH = 1.3f;    // a camp rock this close (in the low band) makes a rock foot
        private const float ROCK_LAYER_FOOT = 0.5f;    // a neighbour cell this rocky makes a cliff foot
        private const float WALL_FOOT = 0.9f;          // metres from a wall in the wall band
        // Shorter than the painter's 9 m: a deck or a hut floor hides litter, the warehouse ramp high over the shelf doesn't.
        private const float COVER_FROM = 0.3f, COVER_REACH = 2.2f;

        private static readonly string[] GroupNames = { "Stones", "Pebbles", "Rubble", "Chips", "Bark", "Straw", "Charcoal", "Ash" };
        private const string HAND_GROUP = "HandAdded", OTHER_GROUP = "Other";
        // An inactive, EditorOnly child named "{STAMP} {hash}": the PlacedHash of the scatter or capture that left the root.
        // The file holds the same value, so a scene saved (or reverted) apart from camp-clutter-edits.json is caught.
        private const string STAMP = "ScatterStamp";

        // --- The kit ----------------------------------------------------------------------------------------------------

        private const string CASTLE = "Assets/Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Prefabs/";
        private const string STICKS = "Assets/Hivemind/HDRP/TheMessengerMountain/Art/Prefabs/";
        private const string HAY = "Assets/Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/SM_Hay_02a.prefab";
        private const string CHIPS_MODEL = "Assets/_Game/Art/Environment/Camp/models/broken stretch/BrokenStretch.fbx";
        private const string STONE_MATERIAL = "Assets/Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Materials/Instances/Stone/M_Stone_Small_A.mat";

        public const string MAT_STONE = MATERIAL_FOLDER + "M_Camp_ClutterStone.mat";
        public const string MAT_CHARCOAL = MATERIAL_FOLDER + "M_Camp_Charcoal.mat";
        public const string MAT_ASH = MATERIAL_FOLDER + "M_Camp_Ash.mat";
        private const string MAT_CHIPS = MATERIAL_FOLDER + "M_Camp_NewLog.mat";

        private static readonly int[] StoneNumbers = { 1, 3, 5, 7, 9, 12 };
        private static readonly string[] RubbleLetters = { "A", "B", "C" };
        private static readonly (string number, float turnX)[] Sticks = { ("07", 0f), ("01", 90f), ("04", 90f) };

        /// <summary>One clutter prefab: where its mesh comes from, its material, how it's turned, when it's culled.</summary>
        private sealed class Source
        {
            public string Name;            // prefab file name
            public string KitPrefab;       // a kit prefab whose child mesh is used (with its local rotation)...
            public string KitChild;        // ...the child's name ending, e.g. "_LOD2"
            public string Model;           // ...or a model file and the mesh's name in it
            public string MeshName;
            public string Material;        // null: the kit child's own materials
            public float TurnX;            // extra turn, degrees, to lay an upright mesh down
            public float Cull;             // screen-relative height below which it is culled
            public bool Shadows;
        }

        private static IEnumerable<Source> Sources()
        {
            for (int v = 0; v < StoneNumbers.Length; v++)
            {
                string kit = $"{CASTLE}SM_Stone_Small_A_{StoneNumbers[v]}.prefab";
                yield return new Source { Name = $"Clutter_Stone_{v}", KitPrefab = kit, KitChild = "_LOD2", Material = MAT_STONE, Cull = 0.012f, Shadows = true };
                yield return new Source { Name = $"Clutter_Charcoal_{v}", KitPrefab = kit, KitChild = "_LOD3", Material = MAT_CHARCOAL, Cull = 0.02f };
                yield return new Source { Name = $"Clutter_Ash_{v}", KitPrefab = kit, KitChild = "_LOD3", Material = MAT_ASH, Cull = 0.02f };
            }
            for (int v = 0; v < RubbleLetters.Length; v++)
                yield return new Source { Name = $"Clutter_Rubble_{v}", KitPrefab = $"{CASTLE}SM_Debris_{RubbleLetters[v]}.prefab", KitChild = "_LOD3", Cull = 0.02f, Shadows = true };
            for (int v = 0; v < Sticks.Length; v++)
                yield return new Source { Name = $"Clutter_Bark_{v}", KitPrefab = $"{STICKS}SM_Stick_{Sticks[v].number}.prefab", KitChild = "_0", TurnX = Sticks[v].turnX, Cull = 0.03f };
            yield return new Source { Name = "Clutter_Chips", Model = CHIPS_MODEL, MeshName = "Chips", Material = MAT_CHIPS, Cull = 0.03f };
            yield return new Source { Name = "Clutter_Straw", KitPrefab = HAY, KitChild = "_LOD1", Cull = 0.035f };
        }

        public static string PrefabPath(Clutter.Kind kind, int variant)
        {
            switch (kind)
            {
                case Clutter.Kind.Stone:
                case Clutter.Kind.Pebble: return $"{PREFAB_FOLDER}Clutter_Stone_{variant}.prefab";
                case Clutter.Kind.Rubble: return $"{PREFAB_FOLDER}Clutter_Rubble_{variant}.prefab";
                case Clutter.Kind.Chips: return $"{PREFAB_FOLDER}Clutter_Chips.prefab";
                case Clutter.Kind.Bark: return $"{PREFAB_FOLDER}Clutter_Bark_{variant}.prefab";
                case Clutter.Kind.Straw: return $"{PREFAB_FOLDER}Clutter_Straw.prefab";
                case Clutter.Kind.Charcoal: return $"{PREFAB_FOLDER}Clutter_Charcoal_{variant}.prefab";
                default: return $"{PREFAB_FOLDER}Clutter_Ash_{variant}.prefab";
            }
        }

        // --- Menu -------------------------------------------------------------------------------------------------------

        [MenuItem("Tools/World/Build Camp Clutter Prefabs")]
        public static void BuildPrefabsMenu()
        {
            if (!TryBuildPrefabs(out string problem)) GameLog.Error(TAG, $"{problem}; stopped.");
        }

        [MenuItem("Tools/World/Scatter Area 1 Camp Clutter")]
        public static void ScatterMenu()
        {
            if (EditorApplication.isPlaying) { GameLog.Error(TAG, "Leave play mode first; nothing changed."); return; }
            if (!TryScatter(Terrain.activeTerrain, out string problem)) GameLog.Error(TAG, $"{problem}; nothing changed.");
        }

        [MenuItem("Tools/World/Capture Area 1 Camp Clutter Hand Edits")]
        public static void CaptureMenu()
        {
            if (EditorApplication.isPlaying) { GameLog.Error(TAG, "Leave play mode first; nothing changed."); return; }
            if (!TryCapture(out string problem)) GameLog.Error(TAG, $"{problem}; nothing changed.");
        }

        // --- Prefabs ----------------------------------------------------------------------------------------------------

        /// <summary>
        /// Builds the clutter prefabs from kit meshes: the mesh moved so its footprint's middle sits on the origin and its
        /// bottom on y = 0, one LOD that culls it, no collider. The three own materials are made once (copies of the kit
        /// stone's, tinted) and never overwritten, so a hand tune survives.
        /// </summary>
        public static bool TryBuildPrefabs(out string problem)
        {
            problem = null;
            Directory.CreateDirectory(PREFAB_FOLDER);
            if (!EnsureMaterial(MAT_STONE, new Color(0.58f, 0.54f, 0.48f), false, out problem)
                || !EnsureMaterial(MAT_CHARCOAL, new Color(0.08f, 0.075f, 0.07f), true, out problem)
                || !EnsureMaterial(MAT_ASH, new Color(0.45f, 0.44f, 0.42f), true, out problem)) return false;

            int built = 0;
            foreach (Source s in Sources())
            {
                if (!TryMesh(s, out Mesh mesh, out Material[] materials, out Quaternion turn, out problem)) return false;
                var root = new GameObject(s.Name);
                try
                {
                    var child = new GameObject("Mesh");
                    child.transform.SetParent(root.transform, false);
                    child.transform.localRotation = turn;
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = s.Shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    Bounds b = TurnedBounds(mesh.bounds, turn);
                    child.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

                    var lod = root.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(s.Cull, new Renderer[] { renderer }) });
                    lod.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_FOLDER}{s.Name}.prefab", out bool ok);
                    if (!ok) { problem = $"could not save {s.Name}.prefab"; return false; }
                    built++;
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"Built {built} clutter prefabs in {PREFAB_FOLDER}.");
            return true;
        }

        /// <param name="matte">Drops the kit's ORM map (no metal, no gloss) and softens the normals: with the map, flat
        /// ash flakes caught the sky like glass and charcoal shone like metal.</param>
        private static bool EnsureMaterial(string path, Color tint, bool matte, out string problem)
        {
            problem = null;
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return true;
            var kit = AssetDatabase.LoadAssetAtPath<Material>(STONE_MATERIAL);
            if (kit == null) { problem = $"kit material {STONE_MATERIAL} is missing"; return false; }
            var m = new Material(kit) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            m.SetColor("_BaseMapTint", tint);
            if (matte)
            {
                m.SetTexture("_ORMMap", null);
                m.SetFloat("_MetallicIntensity", 0f);
                m.SetFloat("_NormalStrength", 0.3f);
            }
            AssetDatabase.CreateAsset(m, path);
            return true;
        }

        private static bool TryMesh(Source s, out Mesh mesh, out Material[] materials, out Quaternion turn, out string problem)
        {
            mesh = null;
            materials = null;
            problem = null;
            turn = Quaternion.Euler(s.TurnX, 0f, 0f);
            if (s.Model != null)
            {
                mesh = AssetDatabase.LoadAllAssetsAtPath(s.Model).OfType<Mesh>().FirstOrDefault(m => m.name == s.MeshName);
                if (mesh == null) { problem = $"mesh {s.MeshName} is missing from {s.Model}"; return false; }
            }
            else
            {
                var kit = AssetDatabase.LoadAssetAtPath<GameObject>(s.KitPrefab);
                MeshFilter filter = kit == null ? null : kit.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.EndsWith(s.KitChild));
                if (filter == null || filter.sharedMesh == null) { problem = $"kit prefab {s.KitPrefab} has no child ending in {s.KitChild}"; return false; }
                mesh = filter.sharedMesh;
                turn = Quaternion.Euler(s.TurnX, 0f, 0f) * filter.transform.localRotation;
                materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            }
            if (s.Material != null)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(s.Material);
                if (m == null) { problem = $"material {s.Material} is missing"; return false; }
                materials = Enumerable.Repeat(m, Mathf.Max(1, mesh.subMeshCount)).ToArray();
            }
            if (materials == null || materials.Any(m => m == null)) { problem = $"{s.Name} has a missing material"; return false; }
            return true;
        }

        private static Bounds TurnedBounds(Bounds b, Quaternion turn)
        {
            var result = new Bounds(turn * b.center, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
                result.Encapsulate(turn * corner);
            }
            return result;
        }

        // --- Scatter ----------------------------------------------------------------------------------------------------

        /// <summary>Everything a scatter needs, checked before anything changes.</summary>
        private sealed class Inputs
        {
            public Terrain Terrain;
            public Ground.Data Ground;
            public Clutter.Data Clutter;
            public CampClutterEdits Edits;   // null before the first scatter
            public Dictionary<string, GameObject> Prefabs;
            public Dictionary<string, float> Heights;   // prefab path → its height at scale 1
        }

        public static bool TryScatter(Terrain terrain, out string problem)
        {
            if (!TryInputs(terrain, out Inputs inputs, out problem)) return false;
            if (!TryFindRoot(terrain, out GameObject old, out problem)) return false;
            if (old != null)
            {
                if (!TryReadLive(old, out List<CampClutterEdits.Piece> live, out problem)) return false;
                if (inputs.Edits == null)
                {
                    if (live.Count > 0) { problem = $"{CampClutterEdits.FILE} is missing but {ROOT} holds pieces: restore the file, or delete the root to start again"; return false; }
                }
                else
                {
                    if (!InStep(old, inputs.Edits, out problem)) return false;
                    if (!inputs.Edits.Matches(live))
                    {
                        problem = "The camp clutter has hand edits that aren't captured. Run Tools/World/Capture Area 1 Camp Clutter Hand Edits first";
                        return false;
                    }
                }
            }
            else if (inputs.Edits != null && inputs.Edits.Last.Count > 0)
            {
                GameLog.Warn(TAG, $"{ROOT} was missing: building it again with the captured hand edits.");
            }

            List<CampClutterEdits.Piece> rules = Compute(inputs);
            string twice = rules.GroupBy(p => p.Id).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
            if (twice != null) { problem = $"two pieces got the id '{twice}': rename an anchor's child or an id in {CampGroundPainter.DATA_FILE}"; return false; }
            CampClutterEdits edits = inputs.Edits ?? new CampClutterEdits();
            List<CampClutterEdits.Piece> placed = edits.Apply(rules, out int stale);

            // Build the new root beside the old one; the old goes only once the new root and the file are both written.
            GameObject root = null;
            try
            {
                root = Build(inputs, placed);
                if (!TryReadLive(root, out List<CampClutterEdits.Piece> built, out string readProblem)) throw new System.InvalidOperationException(readProblem);
                edits.SetLast(rules);
                edits.PlacedHash = CampClutterEdits.Hash(built);
                edits.Save();
            }
            catch (System.Exception e)
            {
                if (root != null) Object.DestroyImmediate(root);
                problem = $"the scatter failed ({e.Message})";
                return false;
            }
            if (old != null) Object.DestroyImmediate(old);
            SetStamp(root, edits.PlacedHash);
            EditorSceneManager.MarkSceneDirty(root.scene);

            var perGroup = placed.GroupBy(GroupOf).OrderBy(g => g.Key, System.StringComparer.Ordinal)
                .Select(g => $"{g.Key} {g.Count()} ({g.Sum(p => Triangles(inputs.Prefabs[p.Prefab]))} tris)");
            GameLog.Info(TAG, $"Scattered {placed.Count} pieces: {string.Join(", ", perGroup)} (triangles at full detail); {edits.EditCount} hand edits, {stale} stale. Save the scene: it and {CampClutterEdits.FILE} must stay together.");
            if (stale > 0) GameLog.Warn(TAG, $"{stale} captured edits name pieces the rules no longer place; they are dropped at the next capture.");
            return true;
        }

        /// <summary>Stores the root's differences from the last scatter: moved, removed and added pieces.</summary>
        public static bool TryCapture(out string problem)
        {
            if (!CampClutterEdits.TryLoad(out CampClutterEdits edits, out problem)) return false;
            if (edits == null) { problem = $"{CampClutterEdits.FILE} has no last scatter to compare with: run Tools/World/Scatter Area 1 Camp Clutter first"; return false; }
            if (!TryFindRoot(Terrain.activeTerrain, out GameObject root, out problem)) return false;
            if (root == null) { problem = $"There is no {ROOT} in the scene"; return false; }
            if (!InStep(root, edits, out problem)) return false;
            if (!TryReadLive(root, out List<CampClutterEdits.Piece> live, out problem)) return false;

            edits.Recapture(live, out List<(int index, string id)> renamed);
            List<Transform> pieces = PieceTransforms(root);
            foreach ((int index, string id) in renamed)
            {
                pieces[index].name = id;
                live[index].Id = id;
            }
            edits.PlacedHash = CampClutterEdits.Hash(live);
            try { edits.Save(); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                problem = $"{CampClutterEdits.FILE} could not be written ({e.Message})";
                return false;
            }
            SetStamp(root, edits.PlacedHash);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"Captured {edits.Moved.Count} moved, {edits.Removed.Count} removed and {edits.Added.Count} added pieces to {CampClutterEdits.FILE}.");
            return true;
        }

        private static bool TryInputs(Terrain terrain, out Inputs inputs, out string problem)
        {
            inputs = null;
            problem = null;
            if (terrain == null || terrain.terrainData == null) { problem = "No active terrain"; return false; }
            if (AssetDatabase.GetAssetPath(terrain.terrainData) != TERRAIN_ASSET) { problem = $"The active terrain is not {TERRAIN_ASSET}"; return false; }
            if (!File.Exists(CampGroundPainter.DATA_FILE)) { problem = $"{CampGroundPainter.DATA_FILE} is missing"; return false; }
            string json = File.ReadAllText(CampGroundPainter.DATA_FILE);
            if (!Ground.TryParse(json, out Ground.Data ground, out string groundProblem)) { problem = $"{CampGroundPainter.DATA_FILE}: {groundProblem}"; return false; }
            if (!Clutter.TryParse(json, out Clutter.Data clutter, out string clutterProblem)) { problem = $"{CampGroundPainter.DATA_FILE}: {clutterProblem}"; return false; }
            if (terrain.terrainData.terrainLayers.Length != Ground.LAYER_COUNT) { problem = "The terrain doesn't have the camp ground's layers: run Tools/World/Paint Area 1 Camp Ground first"; return false; }
            if (!CampClutterEdits.TryLoad(out CampClutterEdits edits, out problem)) return false;

            var prefabs = new Dictionary<string, GameObject>();
            var heights = new Dictionary<string, float>();
            var wanted = new HashSet<string>();
            for (int k = 0; k < Clutter.KIND_COUNT; k++)
                for (int v = 0; v < Clutter.Looks[k].Variants; v++) wanted.Add(PrefabPath((Clutter.Kind)k, v));
            if (edits != null) foreach (CampClutterEdits.Piece p in edits.Moved.Values.Concat(edits.Added.Values)) wanted.Add(p.Prefab);
            foreach (string path in wanted)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    problem = path.StartsWith(PREFAB_FOLDER)
                        ? $"clutter prefab {path} is missing: run Tools/World/Build Camp Clutter Prefabs"
                        : $"a hand-added piece's prefab {path} is missing";
                    return false;
                }
                prefabs[path] = prefab;
                Renderer[] rs = prefab.GetComponentsInChildren<Renderer>();
                heights[path] = rs.Length == 0 ? 0f : rs.Select(r => r.bounds.size.y).Max();
            }

            inputs = new Inputs { Terrain = terrain, Ground = ground, Clutter = clutter, Edits = edits, Prefabs = prefabs, Heights = heights };
            return true;
        }

        /// <summary>The rules' pieces with their world transforms, after the scene tests and the caps. Changes nothing.</summary>
        private static List<CampClutterEdits.Piece> Compute(Inputs inputs)
        {
            Terrain terrain = inputs.Terrain;
            TerrainData data = terrain.terrainData;
            int res = data.alphamapResolution;
            float cell = data.size.x / res;
            Vector3 origin = terrain.transform.position;
            Physics.SyncTransforms();

            ZoneWindow(inputs.Ground, origin, cell, res, out int x0, out int z0, out int w, out int h);
            float[,,] alpha = data.GetAlphamaps(x0, z0, w, h);
            Vector2 min = new Vector2(origin.x + x0 * cell, origin.z + z0 * cell), max = min + new Vector2(w, h) * cell;
            List<Bounds> lowProps = CampGroundPainter.LowProps(terrain, min, max);
            List<Vector3[]> lanes = ReadLanes();
            var proposed = new List<(Clutter.Piece piece, bool underCover)>();

            // Rule pieces, cell by cell.
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    var corner = new Vector2(origin.x + (x0 + x) * cell, origin.z + (z0 + z) * cell);
                    Vector2 p = corner + Vector2.one * (cell * 0.5f);
                    if (Ground.ZoneShare(inputs.Ground, p, out Ground.Zone zone) < MIN_ZONE_SHARE || !zone.Clutter) continue;
                    Ground.Cell c = CampGroundPainter.Measure(terrain, p);
                    if (c.Enclosed || IsCovered(new Vector3(p.x, c.Height, p.y))) continue;
                    float stony = alpha[z, x, Ground.STONY];
                    bool rockFoot = IsRockFoot(alpha, x, z, w, h, c);
                    bool wallFoot = c.WallDistance <= WALL_FOOT;
                    foreach (Clutter.Piece piece in Clutter.CellPieces(inputs.Clutter, x0 + x, z0 + z, corner, cell, stony, rockFoot, wallFoot))
                        proposed.Add((piece, false));
                }
            }

            // Authored pieces: anchors (scene objects) and areas.
            foreach (Clutter.Anchor anchor in inputs.Clutter.Anchors)
            {
                GameObject go = GameObject.Find(anchor.Path);
                if (go == null) { GameLog.Warn(TAG, $"Anchor '{anchor.Id}': {anchor.Path} not found; skipped."); continue; }
                foreach ((string key, Transform t) in AnchorTargets(anchor, go.transform))
                {
                    Footprint(t, out Vector2 center, out float footprint);
                    if (anchor.Footprint > 0f) footprint = anchor.Footprint;
                    foreach (Clutter.Piece piece in Clutter.AnchorPieces(inputs.Clutter, anchor, key, center, footprint)) proposed.Add((piece, anchor.UnderCover));
                }
            }
            foreach (Clutter.Area area in inputs.Clutter.Areas)
                foreach (Clutter.Piece piece in Clutter.AreaPieces(inputs.Clutter, area)) proposed.Add((piece, false));

            var accepted = new List<Clutter.Piece>();
            var window = new Rect(min, max - min);
            foreach ((Clutter.Piece piece, bool underCover) in proposed)
                if (Accept(inputs, piece, underCover, window, lowProps, lanes)) accepted.Add(piece);
            List<Clutter.Piece> capped = Clutter.Cap(accepted, inputs.Clutter.Caps);

            return capped.Select(piece => Place(inputs, piece)).ToList();
        }

        /// <summary>
        /// The scene tests every proposed piece passes: zones, water, solids, cover, low props, escort lanes. Authored pieces
        /// (anchors, areas) need only stand in the zones' window: the broken stretch lies in the gap between two zones.
        /// </summary>
        private static bool Accept(Inputs inputs, Clutter.Piece piece, bool underCover, Rect window, List<Bounds> lowProps, List<Vector3[]> lanes)
        {
            Vector2 p = piece.Position;
            if (piece.Authored ? !window.Contains(p) : (Ground.ZoneShare(inputs.Ground, p, out Ground.Zone zone) < MIN_ZONE_SHARE || !zone.Clutter)) return false;
            float ground = GroundY(inputs.Terrain, p);
            if (ground < WATER_TOP + 0.03f) return false;
            if (OverHole(inputs.Terrain, p, ground)) return false;
            float r = Clutter.Looks[(int)piece.Kind].Radius * Mathf.Max(piece.Scale.x, 0.5f);
            var foot = new Vector3(p.x, ground, p.y);
            if (Physics.OverlapSphere(foot + Vector3.up * (r + 0.05f), r).Any(CampGroundPainter.Solid)) return false;
            if (!underCover && IsCovered(foot)) return false;
            foreach (Bounds b in lowProps)
                if (b.min.x - r <= p.x && p.x <= b.max.x + r && b.min.z - r <= p.y && p.y <= b.max.z + r) return false;
            foreach (Vector3[] lane in lanes)
                for (int i = 0; i + 1 < lane.Length; i++)
                    if (SegmentDistance(p, new Vector2(lane[i].x, lane[i].z), new Vector2(lane[i + 1].x, lane[i + 1].z)) < LANE_CLEAR) return false;
            return true;
        }

        private static CampClutterEdits.Piece Place(Inputs inputs, Clutter.Piece piece)
        {
            Terrain terrain = inputs.Terrain;
            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Clutter.Look look = Clutter.Looks[(int)piece.Kind];
            string prefab = PrefabPath(piece.Kind, piece.Variant);
            Vector3 normal = data.GetInterpolatedNormal((piece.Position.x - origin.x) / data.size.x, (piece.Position.y - origin.z) / data.size.z);
            Vector3 up = Vector3.Slerp(Vector3.up, normal, look.Tilt);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, piece.Yaw, 0f);
            float sink = look.Sink * inputs.Heights[prefab] * piece.Scale.y;
            return new CampClutterEdits.Piece
            {
                Id = piece.Id,
                Prefab = prefab,
                Position = new Vector3(piece.Position.x, GroundY(terrain, piece.Position) - sink, piece.Position.y),
                Rotation = rotation,
                Scale = piece.Scale,
            };
        }

        private static GameObject Build(Inputs inputs, List<CampClutterEdits.Piece> pieces)
        {
            var root = new GameObject(ROOT);
            SceneManagerSetActive(root);
            var modifier = root.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
            var groups = new Dictionary<string, Transform>();
            foreach (CampClutterEdits.Piece p in pieces)
            {
                string group = GroupOf(p);
                if (!groups.TryGetValue(group, out Transform parent))
                {
                    parent = new GameObject(group).transform;
                    parent.SetParent(root.transform, false);
                    groups[group] = parent;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(inputs.Prefabs[p.Prefab], parent);
                go.name = p.Id;
                go.transform.SetPositionAndRotation(p.Position, p.Rotation);
                go.transform.localScale = p.Scale;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                foreach (Transform t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
            return root;
        }

        private static void SceneManagerSetActive(GameObject root)
        {
            // New objects land in the active scene; the clutter belongs to the terrain's scene.
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null && root.scene != terrain.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, terrain.gameObject.scene);
        }

        private static string GroupOf(CampClutterEdits.Piece p)
        {
            if (p.Id.StartsWith(CampClutterEdits.ADDED_PREFIX)) return HAND_GROUP;
            int dot = p.Id.LastIndexOf('.');
            string slot = dot < 0 ? p.Id : p.Id.Substring(dot + 1);
            for (int k = 0; k < Clutter.KIND_COUNT; k++)
                if (slot.StartsWith(Clutter.KindNames[k]) && slot.Length > Clutter.KindNames[k].Length && char.IsDigit(slot[Clutter.KindNames[k].Length]))
                    return GroupNames[k];
            return OTHER_GROUP;
        }

        // --- Live root --------------------------------------------------------------------------------------------------

        /// <summary>
        /// The clutter root: a root object of the terrain's scene named <see cref="ROOT"/>. False when a copy or a moved root
        /// is found anywhere else (a duplicate would be scattered twice, and the painter only ignores the root by name).
        /// </summary>
        private static bool TryFindRoot(Terrain terrain, out GameObject root, out string problem)
        {
            root = null;
            problem = null;
            if (terrain == null) { problem = "No active terrain"; return false; }
            List<Transform> found = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => t.name == ROOT || t.name.StartsWith(ROOT + " (")).ToList();
            if (found.Count == 0) return true;
            if (found.Count > 1) { problem = $"There are {found.Count} objects named {ROOT}: keep one"; return false; }
            Transform only = found[0];
            if (only.parent != null || only.gameObject.scene != terrain.gameObject.scene || only.name != ROOT)
            {
                problem = $"{ROOT} must stay a root object of the terrain's scene, named exactly {ROOT}";
                return false;
            }
            root = only.gameObject;
            return true;
        }

        private static Transform FindStamp(GameObject root) =>
            root.transform.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith(STAMP + " "));

        /// <summary>False when the root and the edits file come from different scatters. A root without a stamp (built
        /// before stamps existed) passes.</summary>
        private static bool InStep(GameObject root, CampClutterEdits edits, out string problem)
        {
            problem = null;
            Transform stamp = FindStamp(root);
            if (stamp == null || stamp.name == $"{STAMP} {edits.PlacedHash}") return true;
            problem = $"{ROOT} and {CampClutterEdits.FILE} come from different scatters (the scene was saved or reverted apart "
                + "from the file): restore both from git together, or delete the root and scatter again (captured edits in the file are kept)";
            return false;
        }

        private static void SetStamp(GameObject root, uint hash)
        {
            Transform stamp = FindStamp(root);
            if (stamp == null)
            {
                stamp = new GameObject().transform;
                stamp.SetParent(root.transform, false);
                stamp.gameObject.tag = "EditorOnly";
                stamp.gameObject.SetActive(false);
            }
            stamp.name = $"{STAMP} {hash}";
        }

        private static bool IsStamp(Transform t) => t.name.StartsWith(STAMP + " ");

        /// <summary>
        /// The pieces under the root: active, outermost prefab instances in the kind groups. False when anything else is
        /// there (a loose object, a piece inside a piece, a switched-off piece): a scatter would destroy it unseen.
        /// </summary>
        private static bool TryReadLive(GameObject root, out List<CampClutterEdits.Piece> pieces, out string problem)
        {
            pieces = new List<CampClutterEdits.Piece>();
            problem = null;
            foreach (Transform child in root.transform)
            {
                bool group = GroupNames.Contains(child.name) || child.name == HAND_GROUP || child.name == OTHER_GROUP;
                if (!group && !IsStamp(child) && !PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject))
                {
                    problem = $"{ROOT}/{child.name} is neither a kind group nor a clutter piece: move it out of {ROOT}";
                    return false;
                }
            }
            foreach (Transform t in PieceTransforms(root))
            {
                string where = $"{ROOT}/{t.parent.name}/{t.name}";
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                string path = source == null ? null : AssetDatabase.GetAssetPath(source);
                if (string.IsNullOrEmpty(path) || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                {
                    problem = $"{where} isn't a prefab instance, or its prefab was deleted: delete it or move it out of {ROOT}, then capture";
                    return false;
                }
                if (!t.gameObject.activeSelf) { problem = $"{where} is switched off: delete it instead, then capture"; return false; }
                if (PrefabUtility.GetAddedGameObjects(t.gameObject).Count > 0)
                {
                    problem = $"something was put inside {where}: move it out (a piece goes straight under a group), then capture";
                    return false;
                }
                pieces.Add(new CampClutterEdits.Piece { Id = t.name, Prefab = path, Position = t.position, Rotation = t.rotation, Scale = t.lossyScale });
            }
            return true;
        }

        /// <summary>The objects under the root's groups (and pieces put straight under the root), in hierarchy order.</summary>
        private static List<Transform> PieceTransforms(GameObject root)
        {
            var result = new List<Transform>();
            foreach (Transform child in root.transform)
            {
                if (IsStamp(child)) continue;
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject)) { result.Add(child); continue; }
                foreach (Transform t in child) result.Add(t);
            }
            return result;
        }

        // --- Measures ---------------------------------------------------------------------------------------------------

        /// <summary>At a camp rock (in the low band, within reach) or next to a cliff (a rocky neighbour cell) but not rocky itself.</summary>
        private static bool IsRockFoot(float[,,] alpha, int x, int z, int w, int h, Ground.Cell c)
        {
            if (alpha[z, x, Ground.ROCK] > 0.35f) return false;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if ((dx != 0 || dz != 0) && nx >= 0 && nz >= 0 && nx < w && nz < h && alpha[nz, nx, Ground.ROCK] >= ROCK_LAYER_FOOT) return true;
                }
            var centre = new Vector3(c.Position.x, c.Height + 0.4f, c.Position.y);
            return Physics.OverlapBox(centre, new Vector3(ROCK_FOOT_REACH, 0.3f, ROCK_FOOT_REACH))
                .Any(col => CampGroundPainter.Solid(col) && BrokenStretchBuilder.IsCampRock(col.transform));
        }

        private static bool IsCovered(Vector3 foot) =>
            Physics.RaycastAll(foot + Vector3.up * COVER_FROM, Vector3.up, COVER_REACH).Any(hit => CampGroundPainter.Solid(hit.collider));

        private static void ZoneWindow(Ground.Data ground, Vector3 origin, float cell, int res, out int x0, out int z0, out int w, out int h)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (Ground.Zone z in ground.Zones)
            {
                min = Vector2.Min(min, z.Min - Vector2.one * z.Edge);
                max = Vector2.Max(max, z.Max + Vector2.one * z.Edge);
            }
            x0 = Mathf.Clamp(Mathf.FloorToInt((min.x - origin.x) / cell), 0, res - 1);
            z0 = Mathf.Clamp(Mathf.FloorToInt((min.y - origin.z) / cell), 0, res - 1);
            w = Mathf.Clamp(Mathf.CeilToInt((max.x - origin.x) / cell), 0, res - 1) - x0 + 1;
            h = Mathf.Clamp(Mathf.CeilToInt((max.y - origin.z) / cell), 0, res - 1) - z0 + 1;
        }

        /// <summary>
        /// The object an anchor names, or each of its children keyed <c>id/childName</c> (a second child of the same name gets
        /// <c>~2</c>, and so on), so a child's pieces keep their ids when others are added or removed.
        /// </summary>
        private static IEnumerable<(string key, Transform t)> AnchorTargets(Clutter.Anchor anchor, Transform t)
        {
            if (!anchor.Children)
            {
                yield return (anchor.Id, t);
                yield break;
            }
            var seen = new Dictionary<string, int>();
            foreach (Transform child in t)
            {
                seen[child.name] = seen.TryGetValue(child.name, out int n) ? n + 1 : 1;
                yield return (seen[child.name] == 1 ? $"{anchor.Id}/{child.name}" : $"{anchor.Id}/{child.name}~{seen[child.name]}", child);
            }
        }

        /// <summary>
        /// An anchor's middle and half-width on the ground: from its enabled mesh renderers (not lights or particles), at
        /// most 2 m. Also used by the decals.
        /// </summary>
        internal static void Footprint(Transform t, out Vector2 center, out float footprint)
        {
            MeshRenderer[] rs = t.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            if (rs.Length == 0)
            {
                center = new Vector2(t.position.x, t.position.z);
                footprint = 0.3f;
                return;
            }
            Bounds b = rs[0].bounds;
            foreach (MeshRenderer r in rs) b.Encapsulate(r.bounds);
            center = new Vector2(b.center.x, b.center.z);
            footprint = Mathf.Min(2f, Mathf.Max(b.extents.x, b.extents.z));
        }

        private static List<Vector3[]> ReadLanes()
        {
            var result = new List<Vector3[]>();
            GameObject lanes = GameObject.Find(LANES);
            if (lanes == null) { GameLog.Warn(TAG, $"{LANES} not found; lanes not kept clear."); return result; }
            var left = new SortedDictionary<int, Vector3>();
            var right = new SortedDictionary<int, Vector3>();
            foreach (Transform point in lanes.transform)
            {
                bool isLeft = point.name.StartsWith("HutLane_L_"), isRight = point.name.StartsWith("HutLane_R_");
                if ((!isLeft && !isRight) || !int.TryParse(point.name.Substring(10), out int index)) continue;
                (isLeft ? left : right)[index] = point.position;
            }
            result.Add(left.Values.ToArray());
            result.Add(right.Values.ToArray());
            return result;
        }

        /// <summary>A terrain hole (a cellar's): SampleHeight still answers there, the terrain collider doesn't.</summary>
        private static bool OverHole(Terrain terrain, Vector2 p, float ground)
        {
            var collider = terrain.GetComponent<TerrainCollider>();
            if (collider == null) return false;
            var ray = new Ray(new Vector3(p.x, ground + 1f, p.y), Vector3.down);
            return !collider.Raycast(ray, out _, 2f);
        }

        private static float GroundY(Terrain terrain, Vector2 p) =>
            terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        private static int Triangles(GameObject prefab) =>
            prefab.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (int)f.sharedMesh.GetIndexCount(i) / 3));
    }
}
