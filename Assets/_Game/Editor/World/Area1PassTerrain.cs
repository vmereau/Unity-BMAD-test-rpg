using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// The mountain pass's own terrain, west of the valley's (x -1500 to -500): heights from <see cref="Area1PassGround"/>, paint, firs
    /// on the ledges, thin grass. It copies the valley terrain's look and layers and shares its edge sample for sample. Every run
    /// replaces all of it: what a hand changes there goes in pass.json. It writes the valley's strip of the pass too,
    /// the same heights <c>Build Area 1 Terrain</c> gives it (not its paint or trees).
    /// </summary>
    public static class Area1PassTerrain
    {
        private const string TAG = "[Area1PassTerrain]";
        public const string ASSET = "Assets/_Game/Art/Terrain/MountainPassTerrain.asset";
        private const float SIZE = 1000f, HEIGHT = 600f, MIN_Y = -30f, WEST = -1500f, SOUTH = -500f;
        private const int ALPHA_RES = 1024, DETAIL_RES = 1024, DETAIL_PATCH = 32;
        private const int SEED = 9041, MAX_TREES = 3400;
        private const float TREE_CELL = 6f, TREE_STEEPEST = 40f, TREE_REACH = 260f;    // trees stand this close to a way: further off no eye gets
        private static readonly string[] Firs = { "Wood_Fir_L_01", "Wood_Fir_L_02", "Wood_Fir_M_01", "Wood_Fir_S_01" };
        private static readonly string[] Stones = { "Wood_Boulder_A", "Wood_Boulder_B" };
        // The mountains' own (MountainPlantBuilder), then dead trunks: prototypes after the firs and the stones.
        private static readonly string[] Dead = { "Wood_Dead_M_01", "Wood_Dead_M_02", "Wood_Dead_XL_01" };
        private const int LARCH = 6, DEAD = 9;
        private const float NEAR_CELL = 4.5f, NEAR_REACH = 48f, NEAR_STEEPEST = 47f;     // young trees on the ledges beside the ways

        [MenuItem("Tools/World/Build Mountain Pass Ground")]
        public static void Build()
        {
            Terrain valley = Area1Terrain.Valley;
            if (EditorApplication.isPlaying || valley == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            if (!Area1PassGround.TryLoad(out Area1PassGround pass, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }
            TerrainData from = valley.terrainData;
            if (from.heightmapResolution != pass.Resolution || !Mathf.Approximately(from.size.x, SIZE)) { GameLog.Error(TAG, "The two terrains would not match; nothing changed."); return; }

            string[] lacking = Lacking(from);
            if (lacking.Length > 0) { GameLog.Error(TAG, $"Missing plants: {string.Join(", ", lacking)} (run Build Area 1 Mountain Plants, or a terrain run for the valley's own); nothing changed."); return; }

            if (!PassRuinsBuilder.TryGround(out Func<Vector2, bool> onFloor, out Func<Vector2, bool> inCliff)) return;

            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(ASSET);
            if (data == null)
            {
                data = new TerrainData { name = "MountainPassTerrain" };
                AssetDatabase.CreateAsset(data, ASSET);
            }
            int res = pass.Resolution;
            data.heightmapResolution = res;
            data.alphamapResolution = ALPHA_RES;
            data.baseMapResolution = from.baseMapResolution;
            data.size = new Vector3(SIZE, HEIGHT, SIZE);
            var normalized = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) normalized[z, x] = (pass.West[z, x] - MIN_Y) / HEIGHT;
            data.SetHeights(0, 0, normalized);
            // The valley's own strip of the pass, as a terrain run writes it: both sides of the shared edge change together.
            float[,] east = from.GetHeights(0, 0, res, res);
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) east[z, x] = east[z, x] * HEIGHT + MIN_Y;
            pass.Apply(east);
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) east[z, x] = (east[z, x] - MIN_Y) / HEIGHT;
            from.SetHeights(0, 0, east);
            from.SetTreeInstances(from.treeInstances, true);
            EditorUtility.SetDirty(from);
            data.terrainLayers = from.terrainLayers;
            data.SetAlphamaps(0, 0, Paint(pass, from.terrainLayers.Length));
            Plant(pass, data, from, onFloor, inCliff);

            Terrain terrain = Area1Terrain.Pass;
            if (terrain == null)
            {
                GameObject made = Terrain.CreateTerrainGameObject(data);
                made.name = Area1Terrain.PASS;
                EditorSceneManager.MoveGameObjectToScene(made, valley.gameObject.scene);
                made.transform.SetSiblingIndex(valley.transform.GetSiblingIndex() + 1);
                terrain = made.GetComponent<Terrain>();
            }
            EditorUtility.CopySerialized(valley, terrain);
            terrain.terrainData = data;
            var collider = terrain.GetComponent<TerrainCollider>();
            EditorUtility.CopySerialized(valley.GetComponent<TerrainCollider>(), collider);
            collider.terrainData = data;
            terrain.gameObject.layer = valley.gameObject.layer;
            GameObjectUtility.SetStaticEditorFlags(terrain.gameObject, GameObjectUtility.GetStaticEditorFlags(valley.gameObject));
            terrain.transform.position = new Vector3(WEST, MIN_Y, SOUTH);
            terrain.Flush();
            Terrain.SetConnectivityDirty();

            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(terrain);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"Done. {data.treeInstanceCount} trees; largest step at the shared edge {Seam(from, data):F3} m.");
        }

        /// <summary>The largest difference between the two terrains along x -500.</summary>
        public static float Seam(TerrainData valley, TerrainData pass)
        {
            int n = valley.heightmapResolution;
            float[,] a = valley.GetHeights(0, 0, 1, n), b = pass.GetHeights(n - 1, 0, 1, n);
            float most = 0f;
            for (int z = 0; z < n; z++) most = Mathf.Max(most, Mathf.Abs(a[z, 0] - b[z, 0]) * HEIGHT);
            return most;
        }

        private static Vector2 At(float x, float z, float step) => new Vector2(WEST + x * step, SOUTH + z * step);

        private static float Height(float[,] h, Vector2 p)
        {
            int n = h.GetLength(0);
            float fx = Mathf.Clamp((p.x - WEST) / SIZE * (n - 1), 0f, n - 1.001f), fz = Mathf.Clamp((p.y - SOUTH) / SIZE * (n - 1), 0f, n - 1.001f);
            int x = (int)fx, z = (int)fz;
            return Mathf.Lerp(Mathf.Lerp(h[z, x], h[z, x + 1], fx - x), Mathf.Lerp(h[z + 1, x], h[z + 1, x + 1], fx - x), fz - z);
        }

        private static float Slope(float[,] h, Vector2 p) =>
            Mathf.Atan(new Vector2(Height(h, p + Vector2.right) - Height(h, p + Vector2.left), Height(h, p + Vector2.up) - Height(h, p + Vector2.down)).magnitude * 0.5f) * Mathf.Rad2Deg;

        private static float Fbm(Vector2 p, float size, float shift) =>
            (Mathf.PerlinNoise(p.x / size + 400f + shift, p.y / size + 400f + shift) * 2f + Mathf.PerlinNoise(p.x / size * 2.3f + 900f + shift, p.y / size * 2.3f + 900f)) / 3f;

        // ---- paint -----------------------------------------------------------------------------------------------------------

        private static float[,,] Paint(Area1PassGround pass, int layers)
        {
            var alpha = new float[ALPHA_RES, ALPHA_RES, layers];
            float step = SIZE / ALPHA_RES;
            for (int z = 0; z < ALPHA_RES; z++)
                for (int x = 0; x < ALPHA_RES; x++)
                {
                    Vector2 p = At(x + 0.5f, z + 0.5f, step);
                    var w = new float[layers];
                    w[0] = 1f;
                    Weigh(pass, p, Height(pass.West, p), Slope(pass.West, p), (layer, share) => Math.BlendLayer(w, layer, share), false);
                    float total = w.Sum();
                    for (int l = 0; l < layers; l++) alpha[z, x, l] = w[l] / total;
                }
            return alpha;
        }

        /// <summary>
        /// The pass's paint at one spot, over what lies there: rock walls with soil on their ledges, a stony stream bed with wet
        /// edges, the rapids' stones and wet edges, trodden shelves, then the road. In the valley (<paramref name="own"/>) its own paint stays
        /// between them.
        /// </summary>
        internal static void Weigh(Area1PassGround pass, Vector2 p, float height, float slope, Action<int, float> blend, bool own)
        {
            float patch = Fbm(p, 14f, 0f), fine = Fbm(p, 5f, 60f);
            float rock = own ? Math.Ramp(slope, 34f, 45f) : Math.Ramp(slope, 32f, 40f);
            if (!own)
            {
                blend(Area1TerrainBuilder.TRODDEN_LAYER, 0.35f + 0.5f * patch);
                blend(Area1TerrainBuilder.STONY_LAYER, Math.Ramp(fine + slope * 0.008f, 0.62f, 0.9f) * 0.8f);
            }
            blend(Area1TerrainBuilder.ROCK_LAYER, Mathf.Max(rock, own ? 0f : Math.Ramp(height + patch * 25f, 95f, 135f) * 0.8f));
            if (slope < (own ? 48f : 41f)) blend(Area1TerrainBuilder.STONY_LAYER, rock * Math.Ramp(fine, 0.5f, 0.68f) * 0.6f);     // scree, not gravel on a wall

            float gorge = pass.GorgeDistance(p);
            if (gorge < 22f && height < 3f)
            {
                blend(Area1TerrainBuilder.STONY_LAYER, 1f - Math.Ramp(slope, 40f, 55f));
                blend(Area1TerrainBuilder.WET_LAYER, (1f - Math.Ramp(gorge, 2f, 7f)) * (0.35f + 0.5f * patch));
            }
            float rapids = pass.RapidsDistance(p);
            if (rapids < 10f && height < 3f)
            {
                blend(Area1TerrainBuilder.STONY_LAYER, 1f - Math.Ramp(rapids, 3f, 10f));
                blend(Area1TerrainBuilder.WET_LAYER, (1f - Math.Ramp(rapids, -3f, 2f)) * (0.35f + 0.5f * patch));
            }

            float shelf = pass.ShelfDistance(p, out string id);
            if (shelf < 3f)
            {
                float worn = 1f - Math.Ramp(shelf + patch * 2f, 0.5f, 3f);
                blend(id == "pass-ruins" ? Area1TerrainBuilder.STONY_LAYER : Area1TerrainBuilder.TRODDEN_LAYER, worn * (0.45f + 0.5f * patch));
                blend(Area1TerrainBuilder.TRODDEN_LAYER, (1f - Math.Ramp(pass.ShelfWornDistance(p) + (fine - 0.5f) * 1.2f, 0.5f, 1.6f)) * 0.9f);
                if (id == Area1PassGround.Hollow.SHELF) blend(Area1TerrainBuilder.MUD_LAYER, worn * Math.Ramp(fine, 0.45f, 0.65f) * 0.7f);
            }
            float hollow = own ? float.PositiveInfinity : pass.Camp.Past(p);
            float share = hollow < 30f ? pass.Camp.Share(p) : 0f;
            if (share > 0f) Hollow(pass.Camp, p, hollow, height, slope, patch, fine, (layer, amount) => blend(layer, amount * share));
            float way = pass.WayDistance(p), road = pass.RoadDistance(p);
            if (way < 1.5f) blend(Area1TerrainBuilder.TRODDEN_LAYER, 1f - Math.Ramp(way + (fine - 0.5f), 0f, 1.2f));
            if (road < 2.5f) blend(Area1TerrainBuilder.ROAD_LAYER, 1f - Math.Ramp(road + (fine - 0.5f) * 1.5f, 0f, 1.8f));
            // Nothing lies on a face beside the road but its own stone.
            if (!own) blend(Area1TerrainBuilder.ROCK_LAYER, Math.Ramp(slope, 37f, 44f));

            // The camp's stream goes over everything, the road too: wet banks, a stony bed.
            float stream = hollow < 30f ? pass.Camp.StreamDistance(p) : float.PositiveInfinity;
            if (stream < 4f)
            {
                float run = 1f - Math.Ramp(slope, 34f, 44f);     // a fall runs over bare rock
                blend(Area1TerrainBuilder.WET_LAYER, (1f - Math.Ramp(stream + (fine - 0.5f) * 1.2f, 1.2f, 2.8f)) * 0.85f * run);
                blend(Area1TerrainBuilder.STONY_LAYER, (1f - Math.Ramp(stream + (patch - 0.5f), 0.9f, 1.8f)) * run);
            }
        }

        // Grass along the foot of the walls and on the rock steps' ledges, bare earth where people walk, stones that came off the walls.
        private static void Hollow(Area1PassGround.Hollow camp, Vector2 p, float past, float height, float slope, float patch, float fine, Action<int, float> blend)
        {
            float bench = camp.PastBench(p), worn = camp.WornDistance(p), climb = camp.ClimbDistance(p);
            float flat = 1f - Math.Ramp(slope, 28f, 38f);
            bool front = bench > 0f && bench < 4.5f && past < 0f;     // the soft slope before the beds
            if (past < 0f) blend(Area1TerrainBuilder.GRASS_LAYER, Mathf.Max(Math.Ramp(past + patch * 2f, -2.4f, -0.6f) * 0.8f, front ? Math.Ramp(fine, 0.42f, 0.62f) * 0.75f : 0f) * flat);
            else if (height > 64f) blend(Area1TerrainBuilder.GRASS_LAYER, flat * (0.45f + 0.45f * patch));
            if (past > -2.5f && past < 3f) blend(Area1TerrainBuilder.STONY_LAYER, Math.Ramp(fine, 0.5f, 0.68f) * 0.7f * flat);
            if (worn < 2f) blend(Area1TerrainBuilder.TRODDEN_LAYER, (1f - Math.Ramp(worn + (fine - 0.5f) * 1.2f, 0.5f, 1.6f)) * 0.95f);
            if (climb < 0.5f && height < 65.5f) blend(Area1TerrainBuilder.STONY_LAYER, Math.Ramp(fine, 0.4f, 0.6f) * 0.5f);
        }

        // ---- trees and grass ---------------------------------------------------------------------------------------------------

        // Whether a place lies inside one of the crags or boulders of pass-crags.json. Without the file, none does.
        private static Func<Vector2, bool> Crags()
        {
            const float CELL = 8f;
            string path = Area1TerrainSculpt.PathOf(Area1Crags.PLAN);
            var near = new Dictionary<(int, int), List<Vector3>>();
            if (!File.Exists(path)) return _ => false;
            foreach (JToken rock in JObject.Parse(File.ReadAllText(path))["rocks"])
            {
                if ((string)rock["set"] == "high") continue;
                bool boulder = ((string)rock["rock"]).StartsWith("Boulder");
                var at = new Vector3((float)rock["position"][0], (float)rock["position"][2], (boulder ? 1.5f : 2.6f) * (float)rock["scale"][0]);
                (int, int) key = (Mathf.FloorToInt(at.x / CELL), Mathf.FloorToInt(at.y / CELL));
                if (!near.TryGetValue(key, out List<Vector3> list)) near[key] = list = new List<Vector3>();
                list.Add(at);
            }
            return p =>
            {
                int x = Mathf.FloorToInt(p.x / CELL), z = Mathf.FloorToInt(p.y / CELL);
                for (int i = x - 1; i <= x + 1; i++)
                    for (int j = z - 1; j <= z + 1; j++)
                        if (near.TryGetValue((i, j), out List<Vector3> list) && list.Any(c => (new Vector2(c.x, c.y) - p).sqrMagnitude < c.z * c.z)) return true;
                return false;
            };
        }

        // What Plant needs, asked before any height is written: halfway through is too late to refuse.
        private static string[] Lacking(TerrainData from) =>
            Firs.Concat(Stones).Where(n => !from.treePrototypes.Any(p => p.prefab != null && p.prefab.name == n))
                .Concat(from.detailPrototypes.Any(d => d.prototype != null && d.prototype.name == "Under_Straw") ? Array.Empty<string>() : new[] { "Under_Straw" })
                .Concat(MountainPlantBuilder.Larches.Concat(MountainPlantBuilder.Clumps).Select(n => MountainPlantBuilder.PLANTS + n).Concat(Dead.Select(n => Area1WoodPlanter.TREES + n))
                    .Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab") == null)).ToArray();

        private static void Plant(Area1PassGround pass, TerrainData data, TerrainData from, Func<Vector2, bool> onFloor, Func<Vector2, bool> inCliff)
        {
            string[] names = Firs.Concat(Stones).ToArray();
            data.SetTreeInstances(Array.Empty<TreeInstance>(), false);
            data.treePrototypes = names.Select(n => from.treePrototypes.First(p => p.prefab != null && p.prefab.name == n))
                .Concat(MountainPlantBuilder.Larches.Select(n => MountainPlantBuilder.PLANTS + n).Concat(Dead.Select(n => Area1WoodPlanter.TREES + n))
                    .Select(path => new TreePrototype { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab") })).ToArray();
            Func<Vector2, bool> underRock = Crags();

            var random = new System.Random(SEED);
            float Roll() => (float)random.NextDouble();
            var trees = new List<TreeInstance>();
            for (float cz = -150f; cz < 470f; cz += TREE_CELL)
                for (float cx = -1060f; cx < -502f; cx += TREE_CELL)
                {
                    // Every draw first, so that a refused cell doesn't shift the next one's.
                    var p = new Vector2(Mathf.Min(cx + Roll() * TREE_CELL, -502f), cz + Roll() * TREE_CELL);
                    float roll = Roll(), kind = Roll(), size = 0.75f + Roll() * 0.45f, spin = Roll() * Mathf.PI * 2f;
                    float height = Height(pass.West, p), slope = Slope(pass.West, p), way = pass.WayDistance(p);
                    if (way > TREE_REACH || slope > TREE_STEEPEST || height > 158f || pass.TreeFree(p, height, 0f) || underRock(p) || inCliff(p)) continue;
                    if (height < 12f && pass.GorgeDistance(p) < 24f) continue;   // the stream's bed stays open
                    float clump = Fbm(p, 38f, 20f);
                    if (roll > (clump > 0.52f ? 0.8f : 0.2f)) continue;
                    bool stone = kind > 0.9f || slope > 34f && kind > 0.6f;
                    int index = stone ? Firs.Length + (kind > 0.95f ? 1 : 0) : way < 10f ? 2 + (kind > 0.45f ? 1 : 0) : kind < 0.35f ? 0 : kind < 0.65f ? 1 : kind < 0.8f ? 2 : 3;
                    // Larches stand together, and more of them higher up; here and there a dead trunk.
                    if (!stone && Fbm(p, 55f, 90f) + (height - 60f) * 0.001f > 0.55f && kind * 7f % 1f < 0.75f) index = way < 10f || kind > 0.55f ? LARCH + 1 : LARCH;
                    else if (!stone && roll < 0.035f) index = DEAD + (int)(kind * 3f) % 3;
                    trees.Add(new TreeInstance
                    {
                        position = new Vector3((p.x - WEST) / SIZE, 0f, (p.y - SOUTH) / SIZE), prototypeIndex = index, heightScale = size, widthScale = size,
                        rotation = spin, color = Color.white, lightmapColor = Color.white,
                    });
                }
            // Beside the ways: young firs and larches in the cracks and on the ledges, small ones on the steepest ground.
            for (float cz = -60f; cz < 470f; cz += NEAR_CELL)
                for (float cx = -960f; cx < -502f; cx += NEAR_CELL)
                {
                    var p = new Vector2(Mathf.Min(cx + Roll() * NEAR_CELL, -502f), cz + Roll() * NEAR_CELL);
                    float roll = Roll(), kind = Roll(), size = Roll(), spin = Roll() * Mathf.PI * 2f, way = pass.WayDistance(p);
                    if (way < 1.5f || way > NEAR_REACH || roll > (Fbm(p, 17f, 130f) > 0.5f ? 0.42f : 0.10f)) continue;
                    float height = Height(pass.West, p), slope = Slope(pass.West, p);
                    if (slope > NEAR_STEEPEST || height < 10f || pass.TreeFree(p, height, 0f) || underRock(p) || inCliff(p)) continue;
                    size = Mathf.Lerp(0.35f, slope > 38f ? 0.8f : 1.25f, size);
                    trees.Add(new TreeInstance
                    {
                        position = new Vector3((p.x - WEST) / SIZE, 0f, (p.y - SOUTH) / SIZE), prototypeIndex = kind < 0.62f ? 3 : kind < 0.72f && way > 5f ? 2 : kind < 0.96f ? LARCH + 2 : DEAD + 1,
                        heightScale = size, widthScale = size * Mathf.Lerp(0.85f, 1.15f, kind), rotation = spin, color = Color.white, lightmapColor = Color.white,
                    });
                }
            // The firs on the camp's rock steps stand where pass.json puts them.
            for (int i = 0; i < pass.Camp.Firs.Length; i++)
            {
                Vector2 p = pass.Camp.Firs[i];
                float size = 0.8f + Roll() * 0.4f;
                trees.Add(new TreeInstance
                {
                    position = new Vector3((p.x - WEST) / SIZE, 0f, (p.y - SOUTH) / SIZE), prototypeIndex = i % 3 == 1 ? 3 : 2, heightScale = size, widthScale = size,
                    rotation = Roll() * Mathf.PI * 2f, color = Color.white, lightmapColor = Color.white,
                });
            }
            if (trees.Count > MAX_TREES) GameLog.Error(TAG, $"{trees.Count} trees, over {MAX_TREES}.");
            data.SetTreeInstances(trees.ToArray(), true);

            data.SetDetailResolution(DETAIL_RES, DETAIL_PATCH);
            data.SetDetailScatterMode(from.detailScatterMode);
            // The valley's details, then the mountains' heather and dwarf shrub, set up as its straw is.
            DetailPrototype like = from.detailPrototypes.First(d => d.prototype != null && d.prototype.name == "Under_Straw");
            data.detailPrototypes = from.detailPrototypes.Concat(MountainPlantBuilder.Clumps.Select(n => new DetailPrototype(like)
                { prototype = AssetDatabase.LoadAssetAtPath<GameObject>($"{MountainPlantBuilder.PLANTS}{n}.prefab"), minWidth = 0.7f, maxWidth = 1.25f, minHeight = 0.7f, maxHeight = 1.2f })).ToArray();
            float step = SIZE / DETAIL_RES;
            // Fallen needles lie under a tree and nowhere else: on open ground each patch reads as a disc.
            var underTree = new bool[DETAIL_RES, DETAIL_RES];
            foreach (TreeInstance tree in trees)
            {
                if (tree.prototypeIndex >= Firs.Length) continue;
                int tx = Mathf.FloorToInt(tree.position.x * DETAIL_RES), tz = Mathf.FloorToInt(tree.position.z * DETAIL_RES);
                for (int z = Mathf.Max(tz - 2, 0); z <= Mathf.Min(tz + 2, DETAIL_RES - 1); z++)
                    for (int x = Mathf.Max(tx - 2, 0); x <= Mathf.Min(tx + 2, DETAIL_RES - 1); x++)
                        underTree[z, x] = true;
            }
            string[] cover = data.detailPrototypes.Select(d => d.prototype != null ? d.prototype.name : "").ToArray();
            for (int layer = 0; layer < cover.Length; layer++)
            {
                float most = cover[layer] switch { "GrassStraw" => 1f, "Under_Straw" => 0.6f, "Under_FernBrown" => 0.18f, "Under_Needles" => 0.5f, "SM_WildGrass_03Foliage" => 0.35f, "Under_Moss" => 0.4f, "Mountain_Heather" => 0.75f, "Mountain_Shrub" => 0.4f, _ => 0f };
                if (most <= 0f) continue;
                var map = new int[DETAIL_RES, DETAIL_RES];
                int full = from.detailScatterMode == DetailScatterMode.CoverageMode ? 160 : 3;
                for (int z = 340; z < 992; z++)
                    for (int x = 430; x < DETAIL_RES; x++)
                    {
                        Vector2 p = At(x + 0.5f, z + 0.5f, step);
                        float height = Height(pass.West, p);
                        if (height < 2f || height > 128f || pass.WayDistance(p) < 0.6f || Slope(pass.West, p) > (cover[layer].StartsWith("Mountain_") ? 43f : 36f) || underRock(p) || onFloor(p)) continue;      // the ruins' rooms stand on this ground: no grass through their flags
                        if (cover[layer] == "Under_Needles" && (!underTree[z, x] || pass.ShelfDistance(p, out _) < 3f || pass.Camp.Past(p) < 40f && pass.Camp.Share(p) > 0f)) continue;
                        float past = pass.Camp.Past(p);
                        if (past < 30f && (pass.Camp.StreamDistance(p) < 1.4f || pass.Camp.WornDistance(p) < 1f || past < 0f && pass.Camp.PastBench(p) < 0.5f)) continue;
                        // The camp's middle is trodden bare; grass keeps to its edges and the slope before the beds.
                        float room = past < 0f ? Mathf.Max(Math.Ramp(past, -3.5f, -1f), pass.Camp.PastBench(p) < 4.5f ? 0.45f : p.y < 169f || p.x > -646f ? 1f : 0.15f) : 1f;
                        // Thicker along the ways, where soil gathers and the eye is close.
                        float verge = 0.13f * (1f - Math.Ramp(pass.WayDistance(p), 3f, 9f));
                        float share = Math.Ramp(Fbm(p, 9f, layer * 17f) + verge, 0.48f, 0.72f) * most * room;
                        map[z, x] = Mathf.RoundToInt(share * full);
                    }
                data.SetDetailLayer(0, 0, layer, map);
            }
        }
    }
}
