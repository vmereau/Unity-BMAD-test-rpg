using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rules = Game.Editor.World.CampGroundRules;

namespace Game.Editor.World
{
    /// <summary>
    /// Paints the ground of the starting corner and the docks on the live terrain (spec-area-1-camp-ground-pass): the camp's
    /// eight terrain layers, rule-based paint inside the zones of <c>camp-ground.json</c>, and the grass details, with the
    /// hand edits of <see cref="CampGroundEdits"/> laid on top. Writes paint, layers, the zones' grass and the edits file only:
    /// no heights, holes, trees, other details or scene objects. <see cref="Area1TerrainBuilder"/> calls it last.
    /// </summary>
    public static class CampGroundPainter
    {
        private const string TAG = "[CampGroundPainter]";

        public const string DATA_FILE = "docs/World/Areas/area-001/camp-ground.json";
        private const string TERRAIN_ASSET = "Assets/_Game/Art/Terrain/StartingTownTerrain.asset";
        private const string LAYER_FOLDER = "Assets/_Game/Art/TerrainLayers/";
        private const string ROCK_LAYER = "Assets/Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Terrain/TL_RockyCliff.terrainlayer";

        /// <summary>The terrain's layers, in <see cref="CampGroundRules"/> order.</summary>
        public static readonly string[] LayerPaths =
        {
            LAYER_FOLDER + "TL_Camp_Grass.terrainlayer",
            LAYER_FOLDER + "TL_Camp_Mud.terrainlayer",
            LAYER_FOLDER + "TL_Camp_Road.terrainlayer",
            LAYER_FOLDER + "TL_Camp_Cobble.terrainlayer",
            ROCK_LAYER,
            LAYER_FOLDER + "TL_Camp_TroddenEarth.terrainlayer",
            LAYER_FOLDER + "TL_Camp_WetMud.terrainlayer",
            LAYER_FOLDER + "TL_Camp_StonyMud.terrainlayer",
        };

        // Wide size ranges and a fast size noise, so neighbouring clumps differ (spec-area-1-camp-ground-follow-ups).
        private static readonly (string path, float minHeight, float maxHeight, float minWidth, float maxWidth)[] GrassKinds =
        {
            ("Assets/Hivemind/Art/Terrain/SM_WildGrass_01Foliage.prefab", 0.6f, 1.2f, 0.55f, 1.3f),   // tall olive clump
            ("Assets/Hivemind/Art/Terrain/SM_WildGrass_03Foliage.prefab", 0.6f, 1.25f, 0.5f, 1.25f),  // wide olive clump
            ("Assets/_Game/Art/Terrain/Details/GrassStraw.prefab", 0.4f, 0.85f, 0.45f, 1.0f),         // straw-tipped
        };
        private const float GRASS_NOISE_SPREAD = 1.5f;

        private const int DETAIL_PER_PATCH = 32;
        private const float DETAIL_DISTANCE = 80f;

        // Scene measures, in metres.
        private static readonly float[] WallRadii = { 0.3f, 0.6f, 0.9f, 1.2f, 1.5f };
        // The band a wall must stand in, over the ground: anything lower (fire stones, benches, boards) is not a wall,
        // anything only higher (eaves, lintels) neither.
        private const float WALL_LOW = 0.6f, WALL_HIGH = 1.4f;
        private const float COVER_FROM = 0.3f, COVER_REACH = 9f;  // hut roofs, floors and decks have colliders
        // Inside a roofless room: walls in every direction. Narrow lanes between huts hit on most sides, not all.
        private const float ENCLOSE_HEIGHT = 1f, ENCLOSE_REACH = 2.2f;
        private const int ENCLOSE_RAYS = 8, ENCLOSE_HITS = 8;
        private const float LOW_PROP_TOP = 0.9f, LOW_PROP_SIZE = 4f; // beds, boards, mats: no grass through them

        // CampGroundClutter and CampGroundDecals: small, flat or lying on the ground, they must not stop grass
        // (spec-area-1-camp-ground-clutter, spec-area-1-camp-ground-decals).
        private static readonly string[] IgnoredRoots = { "NPCs", "Enemies", "ArrivalSequence", "Player", "RestrictedAreas", CampClutterScatter.ROOT, CampDecalPlacer.ROOT };

        /// <summary>Everything a paint needs, checked before anything is written.</summary>
        private sealed class Inputs
        {
            public Terrain Terrain;
            public Rules.Data Rules;
            public TerrainLayer[] Layers;
            public GameObject[] GrassPrefabs;
            public CampGroundEdits Stored;  // null on the first paint
            public int Res, X0, Z0, W, H;   // the window: every zone and its edge, plus the stored window
        }

        /// <summary>What the rules paint in the window, before hand edits. All arrays window-indexed.</summary>
        private sealed class Result
        {
            public float[,,] Alpha, Base;
            public int[][,] Grass;
        }

        [MenuItem("Tools/World/Paint Area 1 Camp Ground")]
        public static void PaintMenu()
        {
            if (EditorApplication.isPlaying)
            {
                GameLog.Error(TAG, "Leave play mode first; nothing changed.");
                return;
            }
            if (!TryPaint(Terrain.activeTerrain, out string problem)) GameLog.Error(TAG, $"{problem}; nothing changed.");
        }

        /// <summary>Stores the zones' hand-painted cells and grass changes, so later paints and terrain runs keep them.</summary>
        [MenuItem("Tools/World/Capture Area 1 Camp Ground Hand Edits")]
        public static void CaptureMenu()
        {
            if (EditorApplication.isPlaying)
            {
                GameLog.Error(TAG, "Leave play mode first; nothing changed.");
                return;
            }
            if (!TryCapture(Terrain.activeTerrain, out string problem)) GameLog.Error(TAG, $"{problem}; nothing changed.");
        }

        /// <summary>Loads the eight layers; null and a problem when one is missing.</summary>
        public static bool TryLoadLayers(out TerrainLayer[] layers, out string problem)
        {
            layers = LayerPaths.Select(AssetDatabase.LoadAssetAtPath<TerrainLayer>).ToArray();
            int missing = System.Array.FindIndex(layers, l => l == null);
            problem = missing < 0 ? null : $"terrain layer {LayerPaths[missing]} is missing";
            if (missing >= 0) layers = null;
            return missing < 0;
        }

        /// <summary>
        /// Checks what a terrain run's paint will need (data file, layers, grass, edits file, detail setup), so the terrain tool
        /// can refuse before it writes anything.
        /// </summary>
        public static bool TryValidateForTerrainRun(Terrain terrain, out string problem) =>
            TryInputs(terrain, fromTerrainRun: true, out _, out problem);

        /// <summary>True when the window no longer matches the last paint or capture: hand edits a paint would erase.</summary>
        public static bool HasUncapturedEdits(Terrain terrain, out string problem)
        {
            problem = null;
            if (!CampGroundEdits.TryLoad(out CampGroundEdits edits, out problem)) return true;
            if (edits == null || terrain == null || terrain.terrainData == null) return false;
            TerrainData data = terrain.terrainData;
            if (data.alphamapResolution != edits.Resolution)
            {
                problem = $"The terrain's alphamap is {data.alphamapResolution}, {CampGroundEdits.FILE} was made at {edits.Resolution}";
                return true;
            }
            if (data.terrainLayers.Length != Rules.LAYER_COUNT || !TryLiveGrass(data, edits.X0, edits.Z0, edits.Width, edits.Height,
                    out int[][,] grass, out problem))
            {
                problem ??= "The terrain no longer has the camp ground's layers";
                return true;
            }
            uint live = CampGroundEdits.Hash(data.GetAlphamaps(edits.X0, edits.Z0, edits.Width, edits.Height), grass);
            if (live == edits.PaintedHash) return false;
            problem = "The camp ground has hand edits that aren't captured. Run Tools/World/Capture Area 1 Camp Ground Hand Edits first";
            return true;
        }

        /// <param name="fromTerrainRun">The terrain tool just repainted the valley: its paint is the new base, and it checked
        /// <see cref="HasUncapturedEdits"/> and <see cref="TryValidateForTerrainRun"/> before it started.</param>
        public static bool TryPaint(Terrain terrain, out string problem, bool fromTerrainRun = false)
        {
            if (!TryInputs(terrain, fromTerrainRun, out Inputs inputs, out problem)) return false;
            if (!fromTerrainRun && HasUncapturedEdits(terrain, out problem)) return false;

            try
            {
                Result result = Compute(inputs, liveIsBase: fromTerrainRun);
                var stored = new CampGroundEdits
                {
                    Resolution = inputs.Res, X0 = inputs.X0, Z0 = inputs.Z0, Width = inputs.W, Height = inputs.H,
                };
                stored.SetBase(result.Base);
                stored.SetRules(result.Alpha, result.Grass);
                int applied = 0;
                if (inputs.Stored != null)
                {
                    foreach (KeyValuePair<int, byte[]> cell in inputs.Stored.Alpha) stored.Alpha[cell.Key] = cell.Value;
                    foreach (KeyValuePair<int, byte[]> cell in inputs.Stored.Grass) stored.Grass[cell.Key] = cell.Value;
                    applied = stored.Apply(inputs.Res, inputs.X0, inputs.Z0, result.Alpha, result.Grass);
                }

                Write(inputs, result);

                TerrainData data = terrain.terrainData;
                TryLiveGrass(data, inputs.X0, inputs.Z0, inputs.W, inputs.H, out int[][,] liveGrass, out _);
                stored.PaintedHash = CampGroundEdits.Hash(data.GetAlphamaps(inputs.X0, inputs.Z0, inputs.W, inputs.H), liveGrass);
                stored.Save();

                int clumps = result.Grass.Sum(g => g.Cast<int>().Sum());
                GameLog.Info(TAG, $"Painted {inputs.W} x {inputs.H} cells; {clumps} grass clumps; {applied} hand-edited cells kept.");
                return true;
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException || e is System.ArgumentException)
            {
                problem = $"painting failed part way ({e.Message})";
                if (fromTerrainRun) Rebase(terrain, inputs);
                return false;
            }
        }

        /// <summary>
        /// Stores the zones' hand edits: every window cell that differs from what the rules painted last time (kept in the
        /// edits file). Never recomputes the rules, so a changed data file or a moved hut is not mistaken for a hand edit.
        /// </summary>
        public static bool TryCapture(Terrain terrain, out string problem)
        {
            if (terrain == null || terrain.terrainData == null) { problem = "No active terrain"; return false; }
            if (!CampGroundEdits.TryLoad(out CampGroundEdits edits, out problem)) return false;
            if (edits == null || edits.Rules == null)
            {
                problem = $"{CampGroundEdits.FILE} has no last paint to compare with: run Tools/World/Paint Area 1 Camp Ground first";
                return false;
            }
            TerrainData data = terrain.terrainData;
            if (data.alphamapResolution != edits.Resolution || data.terrainLayers.Length != Rules.LAYER_COUNT)
            {
                problem = "The terrain's alphamap or layers changed since the last paint: run Tools/World/Build Area 1 Terrain";
                return false;
            }
            if (!TryLiveGrass(data, edits.X0, edits.Z0, edits.Width, edits.Height, out int[][,] liveGrass, out problem)) return false;

            float[,,] live = data.GetAlphamaps(edits.X0, edits.Z0, edits.Width, edits.Height);
            if (!edits.Recapture(live, liveGrass)) { problem = $"{CampGroundEdits.FILE} doesn't match the terrain's window"; return false; }
            edits.PaintedHash = CampGroundEdits.Hash(live, liveGrass);
            edits.Save();
            GameLog.Info(TAG, $"Captured {edits.Alpha.Count} hand-painted cells and {edits.Grass.Count} grass cells to {CampGroundEdits.FILE}.");
            return true;
        }

        private static bool TryInputs(Terrain terrain, bool fromTerrainRun, out Inputs inputs, out string problem)
        {
            inputs = null;
            problem = null;
            if (terrain == null || terrain.terrainData == null) { problem = "No active terrain"; return false; }
            TerrainData data = terrain.terrainData;
            if (AssetDatabase.GetAssetPath(data) != TERRAIN_ASSET) { problem = $"The active terrain is not {TERRAIN_ASSET}"; return false; }
            if (!Mathf.Approximately(data.size.x, data.size.z)) { problem = "The terrain is not square"; return false; }
            if (!File.Exists(DATA_FILE)) { problem = $"{DATA_FILE} is missing"; return false; }
            if (!Rules.TryParse(File.ReadAllText(DATA_FILE), out Rules.Data rules, out string parseProblem))
            {
                problem = $"{DATA_FILE}: {parseProblem}";
                return false;
            }
            if (!TryLoadLayers(out TerrainLayer[] layers, out problem)) return false;

            GameObject[] grass = GrassKinds.Select(k => AssetDatabase.LoadAssetAtPath<GameObject>(k.path)).ToArray();
            int missingGrass = System.Array.FindIndex(grass, g => g == null || g.GetComponent<MeshFilter>() == null);
            if (missingGrass >= 0) { problem = $"grass prefab {GrassKinds[missingGrass].path} is missing or has no mesh on its root"; return false; }

            int res = data.alphamapResolution;
            int layerCount = data.terrainLayers.Length;
            if (!fromTerrainRun && layerCount != Rules.ROCK + 1 && layerCount != Rules.LAYER_COUNT)
            {
                problem = $"The terrain has {layerCount} layers; expected {Rules.ROCK + 1} (before the pass) or {Rules.LAYER_COUNT}";
                return false;
            }

            // The painter owns the terrain's details: refuse rather than wipe someone else's.
            DetailPrototype[] protos = data.detailPrototypes;
            // After its three grasses the forest patch's undergrowth may follow (Area1WoodPlanter): kept, never written here.
            bool ours = protos.Length >= grass.Length && protos.Take(grass.Length).Select(p => p.prototype).SequenceEqual(grass)
                        && Area1WoodPlanter.Owns(protos.Skip(grass.Length));
            if (protos.Length > 0 && !ours) { problem = "The terrain has detail prototypes that aren't the camp ground's grass"; return false; }
            if (protos.Length > 0 && data.detailResolution != res)
            {
                problem = $"The terrain's detail resolution is {data.detailResolution}, the camp ground needs {res}";
                return false;
            }

            if (!CampGroundEdits.TryLoad(out CampGroundEdits stored, out problem)) return false;
            if (stored != null && stored.Resolution != res)
            {
                problem = $"{CampGroundEdits.FILE} was made at alphamap {stored.Resolution}, the terrain is at {res}";
                return false;
            }
            if (!fromTerrainRun && stored == null && layerCount == Rules.LAYER_COUNT)
            {
                problem = $"{CampGroundEdits.FILE} is missing but the terrain is already painted: restore the file, or run Tools/World/Build Area 1 Terrain to start from fresh paint";
                return false;
            }

            Window(terrain, rules, out int x0, out int z0, out int x1, out int z1);
            if (stored != null && !fromTerrainRun)
            {
                // Cells that leave the window get their stored base back, so the old window stays inside this one.
                x0 = Mathf.Min(x0, stored.X0);
                z0 = Mathf.Min(z0, stored.Z0);
                x1 = Mathf.Max(x1, stored.X0 + stored.Width - 1);
                z1 = Mathf.Max(z1, stored.Z0 + stored.Height - 1);
            }

            inputs = new Inputs
            {
                Terrain = terrain, Rules = rules, Layers = layers, GrassPrefabs = grass, Stored = stored,
                Res = res, X0 = x0, Z0 = z0, W = x1 - x0 + 1, H = z1 - z0 + 1,
            };
            return true;
        }

        private static void Window(Terrain terrain, Rules.Data rules, out int x0, out int z0, out int x1, out int z1)
        {
            TerrainData data = terrain.terrainData;
            int res = data.alphamapResolution;
            float cell = data.size.x / res;
            Vector3 origin = terrain.transform.position;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (Rules.Zone z in rules.Zones)
            {
                min = Vector2.Min(min, z.Min - Vector2.one * z.Edge);
                max = Vector2.Max(max, z.Max + Vector2.one * z.Edge);
            }
            x0 = Mathf.Clamp(Mathf.FloorToInt((min.x - origin.x) / cell), 0, res - 1);
            z0 = Mathf.Clamp(Mathf.FloorToInt((min.y - origin.z) / cell), 0, res - 1);
            x1 = Mathf.Clamp(Mathf.CeilToInt((max.x - origin.x) / cell), 0, res - 1);
            z1 = Mathf.Clamp(Mathf.CeilToInt((max.y - origin.z) / cell), 0, res - 1);
        }

        /// <summary>The rules' paint and grass for the window, blended over the base. Changes nothing.</summary>
        private static Result Compute(Inputs inputs, bool liveIsBase)
        {
            Terrain terrain = inputs.Terrain;
            TerrainData data = terrain.terrainData;
            int res = inputs.Res, x0 = inputs.X0, z0 = inputs.Z0, w = inputs.W, h = inputs.H;
            int layerCount = data.terrainLayers.Length;
            float cell = data.size.x / res;
            Vector3 origin = terrain.transform.position;
            float[,,] live = data.GetAlphamaps(x0, z0, w, h);
            CampGroundEdits stored = liveIsBase ? null : inputs.Stored;

            Physics.SyncTransforms();
            List<Bounds> lowProps = LowProps(terrain,
                new Vector2(origin.x + x0 * cell, origin.z + z0 * cell), new Vector2(origin.x + (x0 + w) * cell, origin.z + (z0 + h) * cell));

            List<(Rules.Floor floor, Transform at)> floors = Floors(inputs.Rules);

            var result = new Result
            {
                Alpha = new float[h, w, Rules.LAYER_COUNT], Base = new float[h, w, Rules.LAYER_COUNT], Grass = new int[Rules.GRASS_KINDS][,],
            };
            for (int k = 0; k < Rules.GRASS_KINDS; k++) result.Grass[k] = new int[h, w];

            var existing = new float[Rules.LAYER_COUNT];
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int ax = x0 + x, az = z0 + z;
                    if (stored == null || !stored.TryGetBase(ax, az, existing))
                    {
                        System.Array.Clear(existing, 0, existing.Length);
                        for (int l = 0; l < Mathf.Min(layerCount, Rules.LAYER_COUNT); l++) existing[l] = live[z, x, l];
                    }
                    for (int l = 0; l < Rules.LAYER_COUNT; l++) result.Base[z, x, l] = existing[l];

                    var p = new Vector2(origin.x + (ax + 0.5f) * cell, origin.z + (az + 0.5f) * cell);
                    float share = Rules.ZoneShare(inputs.Rules, p, out Rules.Zone zone);
                    if (share <= 0f)
                    {
                        for (int l = 0; l < Rules.LAYER_COUNT; l++) result.Alpha[z, x, l] = existing[l];
                        continue;
                    }

                    Rules.Cell c = Measure(terrain, p);
                    float noise = Rules.Noise(p);
                    float[] target = Rules.Weights(inputs.Rules, zone, c, existing, noise);
                    float[] blended = Rules.Blend(existing, target, share);
                    for (int l = 0; l < Rules.LAYER_COUNT; l++) result.Alpha[z, x, l] = blended[l];

                    if (lowProps.Any(b => b.min.x <= p.x && p.x <= b.max.x && b.min.z <= p.y && p.y <= b.max.z)) continue;
                    if (floors.Any(f => Rules.ReachesFloor(f.floor, FloorLocal(f.at, p)))) continue;
                    // Kept cobbles hide a worn line in the weights: the grass still has to see it.
                    float[] walked = zone.KeepCobble
                        ? Rules.Blend(existing, Rules.Weights(inputs.Rules, zone, c, existing, noise, keepCobble: false), share)
                        : blended;
                    int[] n = Rules.GrassCounts(inputs.Rules, c, walked, share, noise, Rules.Hash(ax, az));
                    for (int k = 0; k < Rules.GRASS_KINDS; k++) result.Grass[k][z, x] = n[k];
                }
            }
            return result;
        }

        private static void Write(Inputs inputs, Result result)
        {
            Terrain terrain = inputs.Terrain;
            TerrainData data = terrain.terrainData;
            int res = inputs.Res;

            // Layers first: the five old ones keep their meaning and index.
            if (data.terrainLayers.Length != Rules.LAYER_COUNT || !data.terrainLayers.SequenceEqual(inputs.Layers))
            {
                float[,,] full = data.GetAlphamaps(0, 0, res, res);
                int old = full.GetLength(2);
                var widened = new float[res, res, Rules.LAYER_COUNT];
                for (int z = 0; z < res; z++)
                    for (int x = 0; x < res; x++)
                        for (int l = 0; l < Mathf.Min(old, Rules.LAYER_COUNT); l++)
                            widened[z, x, l] = full[z, x, l];
                data.terrainLayers = inputs.Layers;
                data.SetAlphamaps(0, 0, widened);
            }
            data.SetAlphamaps(inputs.X0, inputs.Z0, result.Alpha);

            // Grass: the detail grid matches the alphamap's, so one measure serves both. Only the window is written.
            if (data.detailPrototypes.Length == 0)
            {
                data.SetDetailResolution(res, DETAIL_PER_PATCH);
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            }
            // Reassigned on every paint, so a size change here reaches a painted terrain; the same prototype count keeps
            // the detail layers (TryInputs refused anything but our three prefabs and the forest patch's).
            data.detailPrototypes = GrassPrototypes(inputs.GrassPrefabs).Concat(data.detailPrototypes.Skip(Rules.GRASS_KINDS)).ToArray();
            for (int k = 0; k < Rules.GRASS_KINDS; k++) data.SetDetailLayer(inputs.X0, inputs.Z0, k, result.Grass[k]);

            terrain.drawInstanced = true;
            terrain.detailObjectDistance = DETAIL_DISTANCE;
            terrain.detailObjectDensity = 1f;
            terrain.Flush();

            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(terrain);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static DetailPrototype[] GrassPrototypes(GameObject[] prefabs) =>
            GrassKinds.Select((k, i) => new DetailPrototype
            {
                prototype = prefabs[i],
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                minHeight = k.minHeight,
                maxHeight = k.maxHeight,
                minWidth = k.minWidth,
                maxWidth = k.maxWidth,
                noiseSpread = GRASS_NOISE_SPREAD,
                alignToGround = 0.4f,
                positionJitter = 1f, // 0..1: 1 places each clump anywhere in its cell
            }).ToArray();

        /// <summary>
        /// After a terrain run whose paint failed: the zones hold the terrain tool's paint. Take it as base and last paint
        /// (hand edits kept), so the guard lets the next Paint run instead of asking to capture unpainted ground.
        /// </summary>
        private static void Rebase(Terrain terrain, Inputs inputs)
        {
            try
            {
                TerrainData data = terrain.terrainData;
                float[,,] live = data.GetAlphamaps(inputs.X0, inputs.Z0, inputs.W, inputs.H);
                if (live.GetLength(2) != Rules.LAYER_COUNT) return;
                TryLiveGrass(data, inputs.X0, inputs.Z0, inputs.W, inputs.H, out int[][,] grass, out _);
                var e = new CampGroundEdits { Resolution = inputs.Res, X0 = inputs.X0, Z0 = inputs.Z0, Width = inputs.W, Height = inputs.H };
                if (inputs.Stored != null)
                {
                    foreach (KeyValuePair<int, byte[]> cell in inputs.Stored.Alpha) e.Alpha[cell.Key] = cell.Value;
                    foreach (KeyValuePair<int, byte[]> cell in inputs.Stored.Grass) e.Grass[cell.Key] = cell.Value;
                }
                e.SetBase(live);
                e.SetRules(live, grass);
                e.PaintedHash = CampGroundEdits.Hash(live, grass);
                e.Save();
            }
            catch (System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException)
            {
                GameLog.Error(TAG, $"Could not rebase {CampGroundEdits.FILE} ({ex.Message}); delete it and run a terrain build.");
            }
        }

        /// <summary>The live grass counts of a window; zeros when the terrain has no details yet, false when they aren't ours.</summary>
        private static bool TryLiveGrass(TerrainData data, int x0, int z0, int w, int h, out int[][,] grass, out string problem)
        {
            problem = null;
            grass = new int[Rules.GRASS_KINDS][,];
            DetailPrototype[] protos = data.detailPrototypes;
            if (protos.Length == 0)
            {
                for (int k = 0; k < Rules.GRASS_KINDS; k++) grass[k] = new int[h, w];
                return true;
            }
            if (protos.Length < Rules.GRASS_KINDS || data.detailResolution != data.alphamapResolution)
            {
                problem = "The terrain's details are not the camp ground's grass setup";
                return false;
            }
            for (int k = 0; k < Rules.GRASS_KINDS; k++) grass[k] = data.GetDetailLayer(x0, z0, w, h, k);
            return true;
        }

        /// <summary>The scene measures at a point: ground height, nearest wall in the wall band, cover overhead, enclosure.</summary>
        internal static Rules.Cell Measure(Terrain terrain, Vector2 p)
        {
            float ground = terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
            var foot = new Vector3(p.x, ground, p.y);
            Vector3 bandCentre = foot + Vector3.up * ((WALL_LOW + WALL_HIGH) * 0.5f);
            float bandHalf = (WALL_HIGH - WALL_LOW) * 0.5f;

            float wall = float.MaxValue;
            foreach (float r in WallRadii)
            {
                if (Physics.OverlapBox(bandCentre, new Vector3(r, bandHalf, r)).Any(Solid))
                {
                    wall = r;
                    break;
                }
            }

            bool covered = Physics.RaycastAll(foot + Vector3.up * COVER_FROM, Vector3.up, COVER_REACH).Any(hit => Solid(hit.collider));

            int sides = 0;
            Vector3 eye = foot + Vector3.up * ENCLOSE_HEIGHT;
            for (int i = 0; i < ENCLOSE_RAYS; i++)
            {
                float a = i * Mathf.PI * 2f / ENCLOSE_RAYS;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (Physics.RaycastAll(eye, dir, ENCLOSE_REACH).Any(hit => Solid(hit.collider))) sides++;
            }

            return new Rules.Cell
            {
                Position = p,
                Height = ground,
                WallDistance = wall,
                Covered = covered,
                Enclosed = sides >= ENCLOSE_HITS,
            };
        }

        /// <summary>A wall, post, rock or floor: not a trigger, not the terrain, not a character or anything under their roots.</summary>
        internal static bool Solid(Collider c)
        {
            if (c.isTrigger || c is TerrainCollider || c is CharacterController) return false;
            Transform root = c.transform.root;
            return !IgnoredRoots.Contains(root.name);
        }

        /// <summary>The scene's objects each <c>floors</c> entry of the data file names, by the start of their names.</summary>
        private static List<(Rules.Floor floor, Transform at)> Floors(Rules.Data rules) =>
            Object.FindObjectsByType<Transform>()
                .SelectMany(t => rules.Floors.Where(f => t.name.StartsWith(f.ObjectPrefix, System.StringComparison.Ordinal)).Select(f => (f, t)))
                .ToList();

        /// <summary>A world x, z point in the floor object's own x and z, by its yaw alone (metres whatever its scale).</summary>
        private static Vector2 FloorLocal(Transform floor, Vector2 p)
        {
            Vector3 local = Quaternion.Euler(0f, -floor.eulerAngles.y, 0f) * new Vector3(p.x - floor.position.x, 0f, p.y - floor.position.z);
            return new Vector2(local.x, local.z);
        }

        /// <summary>Low, small renderers on the ground (beds, boards) in the window: grass never grows through them.</summary>
        internal static List<Bounds> LowProps(Terrain terrain, Vector2 min, Vector2 max)
        {
            var result = new List<Bounds>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds b = r.bounds;
                if (b.max.x < min.x || b.min.x > max.x || b.max.z < min.y || b.min.z > max.y) continue;
                if (b.size.x > LOW_PROP_SIZE || b.size.z > LOW_PROP_SIZE) continue;
                if (IgnoredRoots.Contains(r.transform.root.name)) continue;
                float ground = terrain.SampleHeight(b.center) + terrain.transform.position.y;
                float top = b.max.y - ground;
                if (top > LOW_PROP_TOP || top < 0.05f) continue; // too tall, or under the ground (cellars, tunnels)
                result.Add(b);
            }
            return result;
        }
    }
}
