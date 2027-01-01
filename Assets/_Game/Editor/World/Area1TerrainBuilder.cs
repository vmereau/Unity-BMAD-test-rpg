using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// Rebuilds the StartingTown terrain from docs/World/Areas/area-001/layout.json. Same input, same terrain: the shapes
    /// outside the camp are computed from scratch, and the camp comes from a copy of the original 500 m terrain.
    /// </summary>
    public static class Area1TerrainBuilder
    {
        private const string TAG = "[Area1TerrainBuilder]";

        public const float WATER_LEVEL = -2f;

        private const string TERRAIN_ASSET = "Assets/_Game/Art/Terrain/StartingTownTerrain.asset";
        private const string SOURCE_ASSET = "Assets/_Game/Art/Terrain/StartingTownTerrain_Source.asset";
        private const string TREE_FOLDER = "Assets/Hivemind/HDRP(Default)/MedievalFantasyVillage/Art/Prefabs/";
        private static readonly string[] TreePrefabs = { "SM_EuropeanBeech_L_02", "SM_EuropeanBeech_L_03", "SM_EuropeanBeech_XL_01" };
        private static readonly float[] TreeShare = { 0.3f, 0.65f, 1f };

        private const float TERRAIN_SIZE = 1000f;
        private const float TERRAIN_HEIGHT = 600f;
        private const float TERRAIN_Y = -30f;
        private const int HEIGHT_RES = 1025;
        private const int ALPHA_RES = 1024;
        private const int OLD_HEIGHT_RES = 513;
        private const int OLD_ALPHA_RES = 512;
        private const int GRID_OFFSET = 256; // 250 m at the shared 500/512 m sample spacing.
        private const float SAMPLE_STEP = TERRAIN_SIZE / (HEIGHT_RES - 1);

        private const float RIVER_BED = -6f;
        private const float LAKE_BED = -7f;
        private const float FORD_BED = -2.5f;
        private const float BANK_HEIGHT = 0.5f;
        private const float BANK_WIDTH = 14f; // centred on the layout width; keeps open banks under the 45 degree slope limit
        private const float BANK_BLEND = 37f;
        private const float DRY_MARGIN = 0.3f;
        private const float FORD_HALF_WIDTH = 4f;
        private const float FORD_FLAT = 5f;    // bed stays level this far from the river line
        private const float FORD_RAMP = 12f;   // then climbs linearly, about 30 degrees, walkable by agents
        private const float FORD_TOP = 4.5f;   // height of the camp rim at the crossing
        private const float FORD_FLANK = 12f;  // side slope from the crossing down to the river bed
        private const float FORD_RIM_BLEND = 1f; // the old ground outside the rim is low: a wider blend drags the ramp down and steepens it

        private const float ROAD_SHOULDER = 6f;
        private const float ROAD_SMOOTHING = 12f; // metres either side
        private const float PAINT_EDGE = 1f;      // fade past a painted line's edge
        private const float MAX_ROAD_GRADE = 0.25f; // about 14 degrees

        // One closed block around Ruins 2 and along the quarry's south and east edges. The outer face keeps the crest out of
        // reach: from a gentle back slope the player could walk the crest and drop into Ruins 2.
        private const float QUARRY_PAD = 25f;
        private const float RUINS2_PAD = 30f;
        private const float CLIFF_TOP = 56f;
        private const float CLIFF_CREST = 20f;   // from the floor edge to where the outer face starts
        private const float CLIFF_SLOPE = 1.6f;  // about 58 degrees, over the 45 degree slope limit
        private const float CLIFF_REACH = CLIFF_CREST + CLIFF_TOP / CLIFF_SLOPE;
        private const float CLEFT_WALL_SLOPE = 2f;

        private const float EYE_HEIGHT = 1.6f;
        private const float SIGHT_CLEARANCE = 0.5f;
        private const float SIGHT_HALF_WIDTH = 3f;
        private const float SIGHT_SHOULDER = 3f;
        private const float RUINS_SIGHT_SHARE = 0.6f; // stop before the ridge itself

        private const float PATH_SHOULDER = 4f;   // over which a graded forest path meets the ground beside it

        private const float TREE_CELL = 6.5f;
        private const float LEDGE_TREES_TOP = 110f; // firs on the mountain wall, over the 70 m where the valley's trees end
        private const float CLEFT_TREE_CLEARANCE = 8f;
        private const float CAVE_CLEARING = 20f;
        private const float HUNTING_CAMP_CLEARING = 22f;
        private const int MAX_TREES = 8000;      // the most the valley may hold; the forest regions have caps of their own
        private const int SEED = 1337;

        private const string COMPOUND_FEATURE = "compound";
        private const string FIGHT_PIT_FEATURE = "fight-pit";
        private const string BREAK_FEATURE = "fence-break";
        private const string LAKESIDE_FEATURE = "lakeside";
        private const string FORT_TOWER_FEATURE = "fort-tower";
        private const string FORT_ZONE_FEATURE = "zone-3";
        private const string FARM_FEATURE = "farm";        // no trees: the farmyard and fields sit inside it
        private const string FIELD_PREFIX = "field-";      // tilled in Mud, except the hay meadow
        private const string FORT_RAMP_FEATURE = "path-fort-ramp";
        private const float FORT_RAMP_TREE_CLEARANCE = 6.5f; // from its centre line: the road, its rail and the rail's gate end
        private const string GOAT_TRACK_FEATURE = "path-goat-track";
        private const float GOAT_TRACK_TREE_CLEARANCE = 3.5f; // from its centre line, as Grade Area 1 Goat Track clears: half the 3 m track, 0.5 m edge margin, 1.5 m
        private const string GANG_HOUSE_FEATURE = "gang-house";
        private const float GANG_HOUSE_TREE_CLEARANCE = 14f; // from its centre: covers the house, deck and dock
        private const string COMPANY_ROAD = "company-road";
        private const string DELIVERY_ROAD = "delivery-road";
        private const string PATH_PREFIX = "path-";

        // The last three are painted only by CampGroundPainter (same order as CampGroundRules); this tool leaves them at 0.
        private enum Layer { Grass, Mud, Road, Cobble, Rock, Trodden, WetMud, Stony, Count }
        internal const int GRASS_LAYER = (int)Layer.Grass, MUD_LAYER = (int)Layer.Mud, ROAD_LAYER = (int)Layer.Road, ROCK_LAYER = (int)Layer.Rock, TRODDEN_LAYER = (int)Layer.Trodden, WET_LAYER = (int)Layer.WetMud, STONY_LAYER = (int)Layer.Stony;   // for tools that paint the live terrain

        private readonly struct Shape
        {
            public readonly Vector2 Center, Size;
            public readonly float Blend;
            public Shape(float x, float z, float w, float d, float blend)
            {
                Center = new Vector2(x, z); Size = new Vector2(w, d); Blend = blend;
            }
        }

        private sealed class Ridge
        {
            public Vector2[] Points;
            public float StartHeight, EndHeight, Crest, Reach;
        }

        private sealed class Road
        {
            public Vector2[] Points;
            public float HalfWidth;
        }

        // Camp footprint, in world metres. Inside these the original ground is kept.
        private static readonly Vector2 CampCenter = new Vector2(0f, 3f);
        private const float CAMP_RADIUS = 46f;
        private const float CAMP_HARD_RADIUS = 44f;
        private const float CAMP_BLEND = 14f;
        private static readonly Shape[] KeptRects =
        {
            new Shape(12f, -40f, 44f, 28f, 14f),   // outcrop and Company house
            new Shape(-19f, -49f, 38f, 10f, 10f),  // ground of the removed CivilizationGate; the palisade stands on it
            new Shape(29f, 50f, 30f, 8f, 8f),      // ground of the removed WildernessPath fences; the north palisade stands on it
        };

        private static readonly Ridge[] Ridges =
        {
            new Ridge { Points = Line(70, 150, 149, 166, 240, 190, 345, 230), StartHeight = 20f, EndHeight = 50f, Crest = 10f, Reach = 85f }, // ruins ridge
            new Ridge { Points = Line(92, -62, 226, -118, 345, -170), StartHeight = 14f, EndHeight = 45f, Crest = 12f, Reach = 90f },          // quarry high ground
            new Ridge { Points = Line(-120, -70, -200, -110, -345, -140), StartHeight = 10f, EndHeight = 34f, Crest = 12f, Reach = 70f },      // south-west
            new Ridge { Points = Line(-140, 190, -240, 215, -345, 230), StartHeight = 10f, EndHeight = 36f, Crest = 12f, Reach = 70f },        // north-west
        };

        // Sight lines the forest must leave open: tents and docks to the hunter's fire, tents to the ruins.
        private static readonly Vector2 TentsEye = new Vector2(15f, 28f);

        /// <summary>Colour only: these never reach <see cref="CarveRoads"/>, so ground heights stay as they are.</summary>
        private sealed class PaintedLine
        {
            public Layer Layer;
            public Vector2[] Points;
            public float HalfWidth;
        }

        private sealed class Layout
        {
            public Dictionary<string, JObject> Features;
            public bool ForestLeftOut;   // a forest region (or all of the wilds) could not be read
            public float WallInner, GapMin, GapMax;
            public Vector2[] River;
            public float RiverHalf;
            public Vector2 LakeCenter, LakeRadius;
            public (string id, float height)[] Pads;
            public Road[] Roads;
            public PaintedLine[] PaintedLines; // in paint order: later lines lie on top
            public Vector2 CompoundCenter, CompoundSize;
            public Math.FightPit Pit;
            public bool HasBreak;               // the layout has the broken stretch: its scar of bare earth is painted
            public Vector2 LakesideCenter, LakesideSize;
            public Vector2 GangHouse;
            public Vector2 FortCenter, FortSize;
            public Vector2 FarmCenter, FarmSize;
            public (Vector2 center, Vector2 size)[] TilledFields;
            public Vector2[] FortRamp;
            public Vector2[] GoatTrack; // optional: null when the layout has none
            public Vector2[][] Corridors;
            public Vector2 Fire;
            public Vector2 Ford;
            public Vector2 QuarryCenter, QuarrySize, Ruins2Center, Ruins2Size;
            public Vector2[] QuarryCliff;
            public Vector2[] Cleft;
            public float CleftHalf;
            public (Vector2 center, float radius)[] Clearings;
            public Area1WildsRules Wilds;       // optional: null when wilds.json is absent or unusable
            public Area1TerrainSculpt BaseSculpt; // optional: the frozen sculpt under the wilds
            public Area1ValleyRules Valley;       // never null; a part that can't be read is left out
            public bool ValleyLeftOut;            // ... and then a capture would store its missing shape as a hand edit
            public List<Area1HollowRules> Hollows = new List<Area1HollowRules>();   // hidden plateaus cut into the wall (wilds.json), after the valley
            public Area1NorthArm Arm;            // the river's way out: its ground comes with the mountain crests, this keeps trees off it
            public Area1PassGround Pass;          // the mountain pass's ground, last of all: absolute heights west of x -232
            public bool HollowLeftOut;            // one can't be read: a capture would store its missing cut as a hand edit
        }

        [MenuItem("Tools/World/Build Area 1 Terrain")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                GameLog.Error(TAG, "Leave play mode first; nothing changed.");
                return;
            }

            Terrain terrain = Area1Terrain.Valley;
            if (terrain == null || terrain.terrainData == null)
            {
                GameLog.Error(TAG, "No active terrain.");
                return;
            }

            TerrainData data = terrain.terrainData;
            if (AssetDatabase.GetAssetPath(data) != TERRAIN_ASSET)
            {
                GameLog.Error(TAG, $"The active terrain is not {TERRAIN_ASSET}; nothing changed.");
                return;
            }

            bool firstRun = data.heightmapResolution == OLD_HEIGHT_RES && Mathf.Approximately(data.size.x, 500f)
                && terrain.transform.position == new Vector3(-250f, 0f, -250f);
            bool rerun = data.heightmapResolution == HEIGHT_RES && Mathf.Approximately(data.size.x, TERRAIN_SIZE);
            if (!firstRun && !rerun)
            {
                GameLog.Error(TAG, $"Unexpected terrain {data.size} at {data.heightmapResolution}; nothing changed.");
                return;
            }

            if (!TryLoadLayout(out Layout layout, out string problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return;
            }

            if (!TryLoadUnderlay(layout, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return;
            }

            GameObject[] prefabs = TreePrefabs.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(TREE_FOLDER + n + ".prefab")).ToArray();
            if (prefabs.Any(p => p == null))
            {
                GameLog.Error(TAG, "Tree prefab missing; nothing changed.");
                return;
            }
            if (!CampGroundPainter.TryLoadLayers(out TerrainLayer[] terrainLayers, out string layerProblem))
            {
                GameLog.Error(TAG, $"{layerProblem}; nothing changed.");
                return;
            }

            // The designed forest: a region without its models keeps the valley's own trees and paint. Its ground is shaped all
            // the same: a sculpt capture works the ground out from the data alone, and would store a missing cut as an edit.
            GameObject[] woodCovers = null;
            if (layout.Wilds != null && layout.Wilds.Woods.Count > 0)
            {
                bool covered = Area1WoodPlanter.TryLoadCovers(out woodCovers, out string coverProblem);
                if (!covered) GameLog.Error(TAG, $"Forest: {coverProblem} missing; the valley keeps its own trees and paint everywhere.");
                foreach (Area1WoodRules w in layout.Wilds.Woods)
                {
                    bool loaded = Area1WoodPlanter.TryLoad(w, out _, out string woodProblem);
                    if (!loaded) GameLog.Error(TAG, $"Forest region '{w.Id}': {woodProblem} missing; it keeps the valley's own trees and paint.");
                    w.Planted = covered && loaded;
                }
            }
            Area1WoodRules[] woods = Area1WoodRegions.Planted(layout.Wilds);
            string[] woodModels = woods.SelectMany(w => w.Models()).Distinct().ToArray();
            GameObject[] woodTrees = woodModels.Select(m => AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + m + ".prefab")).ToArray();

            bool needsSource = AssetDatabase.LoadAssetAtPath<TerrainData>(SOURCE_ASSET) == null;
            if (firstRun && needsSource && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(data), SOURCE_ASSET))
            {
                GameLog.Error(TAG, $"Could not write {SOURCE_ASSET}; nothing changed.");
                return;
            }

            TerrainData source = AssetDatabase.LoadAssetAtPath<TerrainData>(SOURCE_ASSET);
            if (source == null || source.heightmapResolution != OLD_HEIGHT_RES || source.terrainLayers.Length < (int)Layer.Rock)
            {
                GameLog.Error(TAG, $"{SOURCE_ASSET} missing or wrong size; nothing changed.");
                return;
            }

            Area1TerrainSculpt sculpt = null;
            if (rerun && !Area1TerrainSculpt.TryLoad(out sculpt))
            {
                GameLog.Error(TAG, $"{Area1TerrainSculpt.FILE} is missing or broken, so a rebuild would lose the hand edits; nothing changed.");
                return;
            }

            if (rerun && HeightHash(data.GetHeights(0, 0, HEIGHT_RES, HEIGHT_RES)) != sculpt.BuiltHash)
            {
                GameLog.Error(TAG, "The terrain has hand edits that aren't captured. Run Tools/World/Capture Area 1 Terrain Sculpt first, with the terrain's data files (layout.json, valley.json, wilds.json) as they were at the last build: a capture stores every difference from them as a hand edit. Nothing changed.");
                return;
            }

            if (rerun && CampGroundPainter.HasUncapturedEdits(terrain, out string editsProblem))
            {
                GameLog.Error(TAG, $"{editsProblem}; nothing changed.");
                return;
            }
            if (!Area1Mountains.CanAddLaid(HEIGHT_RES, out string crestsProblem))
            {
                GameLog.Error(TAG, $"{crestsProblem}; nothing changed.");
                return;
            }
            // Everything the camp ground's paint needs, checked now: once the heights are written it is too late to refuse.
            if (!CampGroundPainter.TryValidateForTerrainRun(terrain, out string groundInputProblem))
            {
                GameLog.Error(TAG, $"Camp ground: {groundInputProblem}; nothing changed.");
                return;
            }

            float[,] heights = SculptHeights(layout, source, out float[,] roadDistance, out float[,] protect);
            sculpt?.Apply(heights);
            float[,,] alpha = Paint(layout, source, heights, roadDistance, protect);
            TreeInstance[] trees = ScatterTrees(layout, woods, woodModels, heights, roadDistance);

            data.heightmapResolution = HEIGHT_RES;
            data.alphamapResolution = ALPHA_RES;
            data.size = new Vector3(TERRAIN_SIZE, TERRAIN_HEIGHT, TERRAIN_SIZE);

            var normalized = new float[HEIGHT_RES, HEIGHT_RES];
            for (int z = 0; z < HEIGHT_RES; z++)
                for (int x = 0; x < HEIGHT_RES; x++)
                    normalized[z, x] = (heights[z, x] - TERRAIN_Y) / TERRAIN_HEIGHT;
            data.SetHeights(0, 0, normalized);
            bool[,] holes = CopyHoles(source, data.holesResolution);
            // The warehouse cellar is a room under the ground: its hole is not in the source asset.
            WarehouseBuilder.CutCellarHole(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The gang house's basement is another: its hole is not in the source asset either.
            GangHouseBuilder.CutBasementHole(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The Wretches' burrow, shelf rooms and alcoves reach into the bank: their holes are not in the source asset either.
            WretchesShelvesBuilder.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The gang corner's cellar (its passage through the bank, its room under the boss's house): not in the source asset either.
            GangCornerBuilder.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The Short Measure's cellar and its barrel hatch: not in the source asset either.
            ShortMeasureBuilder.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The fort keep's rooms and the passage behind the underkeep's archway: not in the source asset either.
            FortKeepBuilder.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE, layout.Features);
            // The fort dungeon's stair up into the bailey: not in the source asset either.
            FortDungeonBuilder.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            // The spider cave's mouth in the scarp face and its chimney exit on the scarp top; the wolf den's passage.
            layout.Wilds?.CutHoles(holes, new Vector2(-TERRAIN_SIZE * 0.5f, -TERRAIN_SIZE * 0.5f), TERRAIN_SIZE);
            data.SetHoles(0, 0, holes);

            // The camp's own copies of the source's four layers (fixed masks) plus rock and the camp ground's three.
            data.terrainLayers = terrainLayers;
            data.SetAlphamaps(0, 0, alpha);

            data.SetTreeInstances(Array.Empty<TreeInstance>(), false);   // none may point at a prototype that goes
            data.treePrototypes = prefabs.Concat(woodTrees).Select(p => new TreePrototype { prefab = p }).ToArray();
            data.SetTreeInstances(trees, true);

            terrain.transform.position = new Vector3(-TERRAIN_SIZE * 0.5f, TERRAIN_Y, -TERRAIN_SIZE * 0.5f);
            terrain.treeDistance = 800f;
            terrain.Flush();

            // The ground of the starting corner and the docks: repainted on every run, so a run never loses it.
            // This run's paint is the camp ground's new base; hand edits captured in camp-ground-edits.bin go back on top.
            if (!CampGroundPainter.TryPaint(terrain, out string groundProblem, fromTerrainRun: true))
                GameLog.Error(TAG, $"Camp ground not painted ({groundProblem}); run Tools/World/Paint Area 1 Camp Ground once it is fixed.");
            CampGroundRules.TryParse(File.ReadAllText(CampGroundPainter.DATA_FILE), out CampGroundRules.Data camp, out _);   // read once already by the check above
            bool Hole(Vector2 p)
            {
                int n = holes.GetLength(0), x = Mathf.FloorToInt((p.x / TERRAIN_SIZE + 0.5f) * n), z = Mathf.FloorToInt((p.y / TERRAIN_SIZE + 0.5f) * n);
                return x >= 0 && z >= 0 && x < n && z < n && !holes[z, x];
            }
            Area1WoodPlanter.Plant(terrain, woods, woodCovers, p => roadDistance[Grid(p).y, Grid(p).x],
                p => layout.Wilds.InStream(p) || layout.Valley.OnTrail(p) || layout.Arm.TreeFree(p) || layout.Hollows.Any(h => h.Bare(p)) || Hole(p) || layout.Pads.Any(pad => Math.RectDistance(p, Position(layout.Features[pad.id]), Size(layout.Features[pad.id])) < 1f)
                    || (camp != null && camp.Zones.Any(zone => p.x > zone.Min.x && p.x < zone.Max.x && p.y > zone.Min.y && p.y < zone.Max.y)));

            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(terrain);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();

            sculpt ??= new Area1TerrainSculpt();
            sculpt.BuiltHash = HeightHash(data.GetHeights(0, 0, HEIGHT_RES, HEIGHT_RES));
            sculpt.Save();

            GameLog.Info(TAG, $"Done. {trees.Length} trees, height hash {HeightHash(normalized)}.");
        }

        /// <summary>Stores the live terrain's hand edits next to layout.json, so later builds keep them.</summary>
        [MenuItem("Tools/World/Capture Area 1 Terrain Sculpt")]
        public static void CaptureSculpt()
        {
            Terrain terrain = Area1Terrain.Valley;
            TerrainData source = AssetDatabase.LoadAssetAtPath<TerrainData>(SOURCE_ASSET);
            if (EditorApplication.isPlaying || terrain == null || source == null || terrain.terrainData.heightmapResolution != HEIGHT_RES)
            {
                GameLog.Error(TAG, "Need edit mode, the built valley terrain and its source asset; nothing changed.");
                return;
            }

            if (!TryLoadLayout(out Layout layout, out string problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return;
            }

            if (!TryLoadUnderlay(layout, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return;
            }

            // The den's cut and the fir path's grading come from the data: without them the capture would store them as hand edits.
            if (layout.ForestLeftOut)
            {
                GameLog.Error(TAG, $"{Area1WildsRules.FILE} has a forest region that can't be read (see the warning above): fix it first; nothing changed.");
                return;
            }

            if (layout.HollowLeftOut || layout.ValleyLeftOut)
            {
                GameLog.Error(TAG, $"{(!layout.ValleyLeftOut ? Area1WildsRules.FILE : !layout.HollowLeftOut ? Area1ValleyRules.FILE : Area1WildsRules.FILE + " and " + Area1ValleyRules.FILE)} has a part that can't be read (see the warning above): fix it first; nothing changed.");
                return;
            }

            if (!Area1Mountains.CanAddLaid(HEIGHT_RES, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return;
            }

            float[,] normalized = terrain.terrainData.GetHeights(0, 0, HEIGHT_RES, HEIGHT_RES);
            var live = new float[HEIGHT_RES, HEIGHT_RES];
            for (int z = 0; z < HEIGHT_RES; z++)
                for (int x = 0; x < HEIGHT_RES; x++)
                    live[z, x] = normalized[z, x] * TERRAIN_HEIGHT + TERRAIN_Y;

            Area1TerrainSculpt sculpt = Area1TerrainSculpt.Capture(SculptHeights(layout, source, out _, out _), live);
            sculpt.BuiltHash = HeightHash(normalized);
            sculpt.Save();
            GameLog.Info(TAG, $"Captured {sculpt.Width} x {sculpt.Depth} samples to {Area1TerrainSculpt.FILE}.");
        }

        public const string DRY_RUN_BEFORE = "Temp/valley-before.raw", DRY_RUN_AFTER = "Temp/valley-after.raw", DRY_RUN_HOLLOWS = "Temp/hollows-after.raw";

        /// <summary>
        /// Writes the heights of a terrain run before the valley's shapes, after them, and with the hollows cut in (what the run
        /// gives), as raw floats in metres for <c>Tools/World/valley_plan.py --before … --after …</c> and
        /// <c>halt_plan.py --ground … --compare …</c>. Changes nothing in the project.
        /// </summary>
        [MenuItem("Tools/World/Dry Run Area 1 Valley")]
        public static void DryRunValley()
        {
            TerrainData source = AssetDatabase.LoadAssetAtPath<TerrainData>(SOURCE_ASSET);
            if (source == null || source.heightmapResolution != OLD_HEIGHT_RES) { GameLog.Error(TAG, $"Dry run: {SOURCE_ASSET} missing or wrong size."); return; }
            if (!TryLoadLayout(out Layout layout, out string problem) || !TryLoadUnderlay(layout, out problem)) { GameLog.Error(TAG, $"Dry run: {problem}."); return; }
            if (!Area1TerrainSculpt.TryLoad(out Area1TerrainSculpt sculpt)) { GameLog.Error(TAG, $"Dry run: {Area1TerrainSculpt.FILE} is missing or broken."); return; }
            if (layout.ForestLeftOut || layout.ValleyLeftOut || layout.HollowLeftOut) { GameLog.Error(TAG, "Dry run: part of the data can't be read (see the warning above); nothing written."); return; }
            if (!Area1Mountains.CanAddLaid(HEIGHT_RES, out problem)) { GameLog.Error(TAG, $"Dry run: {problem}."); return; }
            float[,] all = SculptHeights(layout, source, out _, out _, out float[,] before, out float[,] after);
            foreach ((float[,] heights, string file) in new[] { (before, DRY_RUN_BEFORE), (after, DRY_RUN_AFTER), (all, DRY_RUN_HOLLOWS) })
            {
                sculpt.Apply(heights);
                var bytes = new byte[heights.Length * sizeof(float)];
                Buffer.BlockCopy(heights, 0, bytes, 0, bytes.Length);
                File.WriteAllBytes(Area1TerrainSculpt.PathOf(file), bytes);
            }
            GameLog.Info(TAG, $"Dry run: {DRY_RUN_BEFORE}, {DRY_RUN_AFTER} and {DRY_RUN_HOLLOWS} written; the terrain is unchanged.");
        }

        /// <summary>The source terrain's holes at their old world positions; everywhere else stays solid.</summary>
        private static bool[,] CopyHoles(TerrainData source, int resolution)
        {
            var holes = new bool[resolution, resolution];
            for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                    holes[z, x] = true;

            int size = source.holesResolution;
            bool[,] old = source.GetHoles(0, 0, size, size);
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                    holes[z + GRID_OFFSET, x + GRID_OFFSET] = old[z, x];
            return holes;
        }

        /// <summary>FNV-1a over quantised heights, for comparing two runs.</summary>
        public static uint HeightHash(float[,] normalized)
        {
            uint hash = 2166136261;
            foreach (float value in normalized)
            {
                hash ^= (uint)Mathf.RoundToInt(value * 65535f);
                hash *= 16777619;
            }
            return hash;
        }

        private static float[,] SculptHeights(Layout layout, TerrainData source, out float[,] roadDistance, out float[,] protect) =>
            SculptHeights(layout, source, out roadDistance, out protect, out _, out _);

        private static float[,] SculptHeights(Layout layout, TerrainData source, out float[,] roadDistance, out float[,] protect, out float[,] beforeValley,
            out float[,] afterValley)
        {
            float[,] old = source.GetHeights(0, 0, OLD_HEIGHT_RES, OLD_HEIGHT_RES);
            float oldScale = source.size.y;

            var heights = new float[HEIGHT_RES, HEIGHT_RES];
            protect = new float[HEIGHT_RES, HEIGHT_RES];

            for (int z = 0; z < HEIGHT_RES; z++)
            {
                for (int x = 0; x < HEIGHT_RES; x++)
                {
                    Vector2 p = World(x, z);
                    float h = Water(layout, p, Land(layout, p));

                    float keep = Keep(layout, p);
                    protect[z, x] = keep;
                    if (keep > 0f)
                    {
                        int ox = Mathf.Clamp(x - GRID_OFFSET, 0, OLD_HEIGHT_RES - 1);
                        int oz = Mathf.Clamp(z - GRID_OFFSET, 0, OLD_HEIGHT_RES - 1);
                        h = Mathf.Lerp(h, old[oz, ox] * oldScale, keep);
                    }
                    heights[z, x] = h;
                }
            }

            roadDistance = CarveRoads(layout, heights);
            OpenSightLines(layout, heights);
            AddFightPit(layout, heights);
            // The frozen sculpt flattens the ground the wilds stand on, so it goes under them; later hand edits go over.
            layout.BaseSculpt?.Apply(heights);
            AddWilds(layout, heights, roadDistance, protect);
            // The valley's large shapes, over everything but the ground that is built on; hand edits go over them.
            beforeValley = (float[,])heights.Clone();
            layout.Valley.Apply(heights);
            // The hidden plateaus last: they are cut into the wall as the valley's shapes leave it.
            afterValley = (float[,])heights.Clone();   // a copy even without a hollow: the dry run puts the hand edits on each
            foreach (Area1HollowRules hollow in layout.Hollows)
                for (int z = 0; z < HEIGHT_RES; z++)
                    for (int x = 0; x < HEIGHT_RES; x++)
                        heights[z, x] = hollow.Height(World(x, z), heights[z, x]);
            // The mountains' crests on the valley's walls, as Raise Area 1 Mountain Crests last laid them.
            Area1Mountains.AddLaid(heights);
            // The mountain pass reaches into the valley's west end: its ground replaces what is there, and its road is a road.
            layout.Pass.Apply(heights);
            for (int z = 0; z < HEIGHT_RES; z++)
                for (int x = 0; x < HEIGHT_RES && World(x, 0).x < -200f; x++)
                    if (layout.Pass.InValley(World(x, z))) roadDistance[z, x] = layout.Pass.RoadDistance(World(x, z));
            return heights;
        }

        /// <summary>The Quarry Road Wilds' shapes, over the carved roads and outside the kept camp ground.</summary>
        private static void AddWilds(Layout layout, float[,] heights, float[,] roadDistance, float[,] protect)
        {
            if (layout.Wilds == null) return;
            for (int z = 0; z < HEIGHT_RES; z++)
                for (int x = 0; x < HEIGHT_RES; x++)
                {
                    if (protect[z, x] >= 1f) continue;
                    float shaped = layout.Wilds.Height(World(x, z), heights[z, x], roadDistance[z, x]);
                    heights[z, x] = Mathf.Lerp(shaped, heights[z, x], protect[z, x]);
                }
            AddShore(layout.Wilds.TheShore, heights, protect);
            foreach (Area1WoodRules wood in layout.Wilds.Woods)
            {
                CutDen(wood, heights, protect);
                GradePath(wood, heights, protect);
            }
        }

        /// <summary>The lake shore's shapes, last: they read the ground the other wilds shapes left (the bank line takes its ground from beside it).</summary>
        private static void AddShore(Area1WildsRules.Shore shore, float[,] heights, float[,] protect)
        {
            if (shore == null) return;
            float half = TERRAIN_SIZE * 0.5f, scale = (HEIGHT_RES - 1) / TERRAIN_SIZE;
            var before = (float[,])heights.Clone();
            float Ground(Vector2 p)
            {
                float fx = Mathf.Clamp((p.x + half) * scale, 0f, HEIGHT_RES - 1.001f), fz = Mathf.Clamp((p.y + half) * scale, 0f, HEIGHT_RES - 1.001f);
                int x0 = (int)fx, z0 = (int)fz;
                float tx = fx - x0, tz = fz - z0;
                return Mathf.Lerp(Mathf.Lerp(before[z0, x0], before[z0, x0 + 1], tx), Mathf.Lerp(before[z0 + 1, x0], before[z0 + 1, x0 + 1], tx), tz);
            }
            int xa = Mathf.Clamp(Mathf.FloorToInt((shore.Min.x + half) * scale), 0, HEIGHT_RES - 1), xb = Mathf.Clamp(Mathf.CeilToInt((shore.Max.x + half) * scale), 0, HEIGHT_RES - 1);
            int za = Mathf.Clamp(Mathf.FloorToInt((shore.Min.y + half) * scale), 0, HEIGHT_RES - 1), zb = Mathf.Clamp(Mathf.CeilToInt((shore.Max.y + half) * scale), 0, HEIGHT_RES - 1);
            for (int z = za; z <= zb; z++)
                for (int x = xa; x <= xb; x++)
                {
                    if (protect[z, x] >= 1f) continue;
                    heights[z, x] = Mathf.Lerp(shore.Height(World(x, z), Ground), heights[z, x], protect[z, x]);
                }
        }

        /// <summary>
        /// Eases the stretches of a forest path that climb steeper than its grade, and only those: a path on easy ground changes
        /// nothing. The whole path, whichever regions it runs through: only one of them gives it a grade.
        /// </summary>
        private static void GradePath(Area1WoodRules wood, float[,] heights, float[,] protect)
        {
            if (wood.Path == null || wood.PathGrade <= 0f) return;
            List<Vector2> line = Resample(wood.Path, 0.5f);
            float[] ground = line.Select(p => Sample(heights, p)).ToArray(), profile = (float[])ground.Clone();
            float step = Mathf.Tan(wood.PathGrade * Mathf.Deg2Rad) * 0.5f;
            var free = new bool[line.Count];
            Math.LimitGrade(profile, free, step);

            float reach = wood.PathHalf + PATH_SHOULDER;
            int brush = Mathf.CeilToInt(reach / SAMPLE_STEP);
            var best = new Dictionary<(int x, int z), (float distance, int at)>();
            for (int i = 0; i < line.Count; i++)
            {
                // A little past the moved stretch too, so it ends without a step.
                if (Mathf.Abs(profile[i] - ground[i]) < 0.02f) continue;
                Vector2Int c = Grid(line[i]);
                for (int z = Mathf.Max(c.y - brush, 0); z <= Mathf.Min(c.y + brush, HEIGHT_RES - 1); z++)
                    for (int x = Mathf.Max(c.x - brush, 0); x <= Mathf.Min(c.x + brush, HEIGHT_RES - 1); x++)
                    {
                        float d = Vector2.Distance(World(x, z), line[i]);
                        if (d < reach && (!best.TryGetValue((x, z), out var hit) || d < hit.distance)) best[(x, z)] = (d, i);
                    }
            }
            float most = 0f;
            foreach (KeyValuePair<(int x, int z), (float distance, int at)> hit in best)
            {
                (int x, int z) = hit.Key;
                float share = (1f - Math.Ramp(hit.Value.distance, wood.PathHalf + 0.3f, reach)) * (1f - protect[z, x]);
                // On a side slope the whole cross-section moves by what the middle moves: the path is not cut level into the hill.
                float moved = (profile[hit.Value.at] - ground[hit.Value.at]) * share;
                heights[z, x] += moved;
                most = Mathf.Max(most, Mathf.Abs(moved));
            }
            GameLog.Info(TAG, $"Forest region '{wood.Id}': its path is graded to {wood.PathGrade:F0} degrees, the ground moves {most:F2} m at most.");
        }

        /// <summary>The wolves' den: its floor. Only ever lowers.</summary>
        private static void CutDen(Area1WoodRules wood, float[,] heights, float[,] protect)
        {
            if (!wood.HasDen) return;
            Vector2Int from = Grid(wood.DenMin - Vector2.one * wood.DenEase), to = Grid(wood.DenMax + Vector2.one * wood.DenEase);
            for (int z = from.y; z <= to.y; z++)
                for (int x = from.x; x <= to.x; x++)
                    heights[z, x] = Mathf.Lerp(wood.Height(World(x, z), heights[z, x]), heights[z, x], protect[z, x]);
        }

        /// <summary>
        /// What goes on between the generated ground and the hand sculpt: the frozen base sculpt, the wilds' rules and the valley's.
        /// False for a broken base sculpt (its edits would be lost). Unreadable wilds numbers log one error and the valley builds
        /// without those shapes; an unreadable part of the valley's or a hollow is left out with one warning.
        /// </summary>
        private static bool TryLoadUnderlay(Layout layout, out string problem)
        {
            if (!Area1PassGround.TryLoad(out layout.Pass, out problem)) return false;
            if (!Area1NorthArm.TryLoad(out layout.Arm, out problem)) return false;
            if (File.Exists(Area1TerrainSculpt.PathOf(Area1TerrainSculpt.BASE_FILE))
                && !Area1TerrainSculpt.TryLoad(Area1TerrainSculpt.BASE_FILE, out layout.BaseSculpt))
            {
                problem = $"{Area1TerrainSculpt.BASE_FILE} is broken, so a rebuild would lose the hand edits";
                return false;
            }

            var valleyWarnings = new List<string>();
            layout.Valley = Area1ValleyRules.Load(layout.Features, valleyWarnings);
            foreach (string warning in valleyWarnings) GameLog.Warn(TAG, $"{warning}.");
            layout.ValleyLeftOut = valleyWarnings.Count > 0;

            var warnings = new List<string>();
            if (!Area1WildsRules.TryLoad(out layout.Wilds, out string wildsProblem, warnings) || layout.Wilds == null)
                GameLog.Error(TAG, $"{wildsProblem ?? Area1WildsRules.FILE + " not found"}; the terrain is built without the Quarry Road Wilds shapes.");
            foreach (string warning in warnings) GameLog.Warn(TAG, $"Wilds: {warning}; skipped.");
            layout.ForestLeftOut = layout.Wilds == null || warnings.Any(w => w.StartsWith("wood"));

            var hollowWarnings = new List<string>();
            layout.Hollows = Area1HollowRules.Load(layout.Features, hollowWarnings);
            foreach (string warning in hollowWarnings) GameLog.Warn(TAG, $"{Area1WildsRules.FILE}: {warning}.");
            layout.HollowLeftOut = hollowWarnings.Count > 0;
            return true;
        }

        /// <summary>Last, as an offset: <see cref="Area1TerrainSculpt"/> stores hand edits over this result, so a capture keeps no pit in them.</summary>
        private static void AddFightPit(Layout layout, float[,] heights)
        {
            Vector2 reach = Vector2.one * Math.FightPit.FOOT_RADIUS;
            Vector2Int from = Grid(layout.Pit.Center - reach), to = Grid(layout.Pit.Center + reach);
            for (int z = from.y; z <= to.y; z++)
                for (int x = from.x; x <= to.x; x++)
                    heights[z, x] += layout.Pit.Offset(World(x, z));
        }

        /// <summary>Hills, ridges, pads and mountains, before water.</summary>
        private static float Land(Layout layout, Vector2 p)
        {
            float h = 2.5f + Fbm(p, 180f, 4, 0f) * 9f;

            float ridge = 0f;
            foreach (Ridge r in Ridges)
            {
                float d = Math.PolylineDistance(p, r.Points, out float along);
                if (d >= r.Reach) continue;
                float crest = Mathf.Lerp(r.StartHeight, r.EndHeight, along);
                ridge = Mathf.Max(ridge, crest * (1f - Math.Ramp(d, r.Crest, r.Reach)));
            }
            h += ridge * (0.92f + Fbm(p, 60f, 2, 40f) * 0.16f);

            foreach ((string id, float height) in layout.Pads)
            {
                JObject f = layout.Features[id];
                float d = Math.RectDistance(p, new Vector2((float)f["x"], (float)f["z"]), new Vector2((float)f["w"], (float)f["d"]));
                h = Mathf.Lerp(height, h, Math.Ramp(d, 0f, 25f));
            }

            return Cliffs(layout, p, h) + Mountain(layout, p);
        }

        /// <summary>The quarry's cliffs, the ring around Ruins 2, and the cleft between them.</summary>
        private static float Cliffs(Layout layout, Vector2 p, float land)
        {
            float toRuins = Math.RectDistance(p, layout.Ruins2Center, layout.Ruins2Size);
            float toCliff = Math.PolylineDistance(p, layout.QuarryCliff, out _);
            float rim = Mathf.Min(toRuins, toCliff);
            if (rim >= CLIFF_REACH) return land;

            float toQuarry = Math.RectDistance(p, layout.QuarryCenter, layout.QuarrySize);
            float rise = Mathf.Min(RUINS2_PAD + toRuins * CLIFF_SLOPE, QUARRY_PAD + toQuarry * CLIFF_SLOPE);
            float h = Mathf.Max(land, Math.CliffSurface(rise, rim, CLIFF_TOP, CLIFF_CREST, CLIFF_SLOPE));

            // Measured between the pad edges, not along the line: the line runs into both pads, and neither may be lowered.
            float across = toQuarry + toRuins > 0f ? toQuarry / (toQuarry + toRuins) : 0f;
            float floor = Mathf.Lerp(QUARRY_PAD, RUINS2_PAD, across);
            return Math.CutCleft(h, Math.PolylineDistance(p, layout.Cleft, out _), floor, layout.CleftHalf, CLEFT_WALL_SLOPE);
        }

        private static float Mountain(Layout layout, Vector2 p)
        {
            float span = TERRAIN_SIZE * 0.5f - layout.WallInner; // depth of the ring
            float ax = Mathf.Abs(p.x), az = Mathf.Abs(p.y);
            float round = Mathf.Pow(Mathf.Pow(ax, 6f) + Mathf.Pow(az, 6f), 1f / 6f);
            float warp = (Mathf.PerlinNoise(p.x / 140f + 7f, p.y / 140f + 3f) - 0.5f) * 44f;
            float wall = Mathf.Clamp01((round + warp - layout.WallInner) / (span * 0.5f));

            float gapDistance = p.y < layout.GapMin ? layout.GapMin - p.y : p.y > layout.GapMax ? p.y - layout.GapMax : 0f;
            float gap = Mathf.Clamp01(gapDistance / 45f);
            wall = Mathf.Lerp(wall, Mathf.Min(wall, gap), 1f - Math.Ramp(p.x, -layout.WallInner - 10f, -layout.WallInner + 20f));
            if (wall <= 0f) return 0f;

            float foot = 14f * Math.Ramp(wall, 0f, 0.12f);
            float cliff = (60f + 40f * Mathf.PerlinNoise(p.x / 90f, p.y / 90f)) * Math.Ramp(wall, 0.12f, 0.34f);
            float upper = (70f + 50f * Fbm(p, 110f, 4, 90f)) * Math.Ramp(wall, 0.34f, 1f);
            return foot + cliff + upper;
        }

        /// <summary>River, lake, ford and the dry-ground rule.</summary>
        private static float Water(Layout layout, Vector2 p, float land)
        {
            float riverDistance = Math.PolylineDistance(p, layout.River, out _);
            float river = land;
            float reach = layout.RiverHalf + BANK_WIDTH * 0.5f;
            if (riverDistance < reach + BANK_BLEND)
            {
                float t = Math.Ramp(riverDistance, layout.RiverHalf - BANK_WIDTH * 0.5f, reach);
                float bed = Mathf.Lerp(RIVER_BED, BANK_HEIGHT, t);
                float ford = Mathf.Lerp(FORD_BED, FORD_TOP, Mathf.Clamp01((riverDistance - FORD_FLAT) / FORD_RAMP));
                float fordShare = 1f - Math.Ramp(Mathf.Abs(p.x - layout.Ford.x), FORD_HALF_WIDTH, FORD_HALF_WIDTH + FORD_FLANK);
                bed = Mathf.Lerp(bed, ford, fordShare);
                river = Mathf.Lerp(bed, land, Math.Ramp(riverDistance, reach, reach + BANK_BLEND));
            }

            float e = Ellipse(layout, p);
            float lake = land;
            if (e < 1.7f)
            {
                float bed = Mathf.Lerp(LAKE_BED, BANK_HEIGHT, Math.Ramp(e, 0.75f, 1.1f));
                lake = Mathf.Lerp(bed, land, Math.Ramp(e, 1.1f, 1.7f));
            }

            float h = Mathf.Min(river, lake);
            bool open = riverDistance >= reach && e >= 1.1f;
            return open ? Mathf.Max(h, WATER_LEVEL + DRY_MARGIN) : h;
        }

        private static float Ellipse(Layout layout, Vector2 p)
        {
            float dx = (p.x - layout.LakeCenter.x) / layout.LakeRadius.x;
            float dz = (p.y - layout.LakeCenter.y) / layout.LakeRadius.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>1 where the original ground stays, blending to 0 around the footprint.</summary>
        private static float Keep(Layout layout, Vector2 p)
        {
            float keep = 1f - Math.Ramp(Vector2.Distance(p, CampCenter), CAMP_RADIUS, CAMP_RADIUS + CAMP_BLEND);
            bool ramp = OnFordRamp(layout, p);
            float toFlank = Math.Ramp(Mathf.Abs(p.x - layout.Ford.x), FORD_HALF_WIDTH, FORD_HALF_WIDTH + FORD_FLANK);
            foreach (Shape s in KeptRects)
            {
                // Tight only on the crossing: across the whole flank it would leave ledges either side.
                float blend = ramp ? Mathf.Lerp(FORD_RIM_BLEND, s.Blend, toFlank) : s.Blend;
                keep = Mathf.Max(keep, 1f - Math.Ramp(Math.RectDistance(p, s.Center, s.Size), 0f, blend));
            }
            return keep;
        }

        /// <summary>
        /// True on the ford's camp-side ramp, which keeps its own grade: neither road grading nor a wide camp blend may steepen it.
        /// The north side has no fixed ground to meet, so the road grades into it as usual.
        /// </summary>
        private static bool OnFordRamp(Layout layout, Vector2 p) =>
            p.y < layout.Ford.y
            && Mathf.Abs(p.x - layout.Ford.x) < FORD_HALF_WIDTH + FORD_FLANK
            && Math.PolylineDistance(p, layout.River, out _) < FORD_FLAT + FORD_RAMP + FORD_RIM_BLEND;

        /// <summary>True on ground roads must not touch, because camp objects stand on it.</summary>
        private static bool IsFixedGround(Vector2 p)
        {
            if (Vector2.Distance(p, CampCenter) <= CAMP_HARD_RADIUS) return true;
            foreach (Shape s in KeptRects)
                if (Math.RectDistance(p, s.Center, s.Size) <= 0f) return true;
            return false;
        }

        /// <summary>Grades every road into the ground and returns each sample's distance past the road's edge.</summary>
        private static float[,] CarveRoads(Layout layout, float[,] heights)
        {
            var edge = new float[HEIGHT_RES, HEIGHT_RES];
            for (int z = 0; z < HEIGHT_RES; z++)
                for (int x = 0; x < HEIGHT_RES; x++)
                    edge[z, x] = float.PositiveInfinity;

            foreach (Road road in layout.Roads)
            {
                List<Vector2> line = Resample(road.Points, 1f);
                var profile = new float[line.Count];
                var anchored = new bool[line.Count];
                for (int i = 0; i < line.Count; i++)
                {
                    profile[i] = SampleHeight(heights, line[i]);
                    anchored[i] = IsFixedGround(line[i]);
                }

                float[] smooth = BoxBlur(profile, Mathf.RoundToInt(ROAD_SMOOTHING));
                for (int i = 0; i < line.Count; i++)
                    if (!anchored[i]) profile[i] = smooth[i];
                Math.LimitGrade(profile, anchored, MAX_ROAD_GRADE);

                var best = new Dictionary<int, (float distance, float height)>();
                float reach = road.HalfWidth + ROAD_SHOULDER;
                int brush = Mathf.CeilToInt(reach / SAMPLE_STEP);
                for (int i = 0; i < line.Count; i++)
                {
                    Vector2Int c = Grid(line[i]);
                    for (int z = c.y - brush; z <= c.y + brush; z++)
                    {
                        for (int x = c.x - brush; x <= c.x + brush; x++)
                        {
                            if (x < 0 || z < 0 || x >= HEIGHT_RES || z >= HEIGHT_RES) continue;
                            float d = Vector2.Distance(World(x, z), line[i]);
                            if (d > reach) continue;
                            int key = z * HEIGHT_RES + x;
                            if (!best.TryGetValue(key, out var hit) || d < hit.distance) best[key] = (d, profile[i]);
                        }
                    }
                }

                foreach (KeyValuePair<int, (float distance, float height)> hit in best)
                {
                    int z = hit.Key / HEIGHT_RES, x = hit.Key % HEIGHT_RES;
                    Vector2 p = World(x, z);
                    edge[z, x] = Mathf.Min(edge[z, x], hit.Value.distance - road.HalfWidth);
                    if (IsFixedGround(p) || InWater(layout, p) || OnFordRamp(layout, p)) continue;
                    float share = 1f - Math.Ramp(hit.Value.distance, road.HalfWidth + 0.5f, reach);
                    float graded = Mathf.Lerp(heights[z, x], hit.Value.height, share);
                    heights[z, x] = Mathf.Max(graded, WATER_LEVEL + DRY_MARGIN);
                }
            }
            return edge;
        }

        /// <summary>Lowers rims that block a sight line, leaving the camp's fixed ground alone.</summary>
        private static void OpenSightLines(Layout layout, float[,] heights)
        {
            float reach = SIGHT_HALF_WIDTH + SIGHT_SHOULDER;
            int brush = Mathf.CeilToInt(reach / SAMPLE_STEP);
            float floor = WATER_LEVEL + DRY_MARGIN;
            foreach (Vector2[] corridor in layout.Corridors)
            {
                var uncut = (float[,])heights.Clone();
                bool fire = corridor[1] == layout.Fire;
                float fromY = Mathf.Max(SampleHeight(heights, corridor[0]), floor) + EYE_HEIGHT;
                float toY = SampleHeight(heights, corridor[1]) + (fire ? EYE_HEIGHT : 6f);
                float share = fire ? 1f : RUINS_SIGHT_SHARE;

                foreach (Vector2 point in Resample(new[] { corridor[0], Vector2.Lerp(corridor[0], corridor[1], share) }, 1f))
                {
                    float along = Vector2.Distance(corridor[0], point) / Vector2.Distance(corridor[0], corridor[1]);
                    float limit = Mathf.Max(Mathf.Lerp(fromY, toY, along) - SIGHT_CLEARANCE, floor);
                    Vector2Int g = Grid(point);
                    for (int z = g.y - brush; z <= g.y + brush; z++)
                    {
                        for (int x = g.x - brush; x <= g.x + brush; x++)
                        {
                            if (x < 0 || z < 0 || x >= HEIGHT_RES || z >= HEIGHT_RES || uncut[z, x] <= limit) continue;
                            Vector2 p = World(x, z);
                            if (IsFixedGround(p) || InWater(layout, p)) continue;
                            float strength = 1f - Math.Ramp(Vector2.Distance(p, point), SIGHT_HALF_WIDTH, reach);
                            heights[z, x] = Mathf.Min(heights[z, x], Mathf.Lerp(uncut[z, x], limit, strength));
                        }
                    }
                }
            }
        }

        private static bool InWater(Layout layout, Vector2 p) =>
            Math.PolylineDistance(p, layout.River, out _) < layout.RiverHalf + 2f || Ellipse(layout, p) < 1.05f;

        private static float[,,] Paint(Layout layout, TerrainData source, float[,] heights, float[,] roadDistance, float[,] protect)
        {
            int layers = (int)Layer.Count;
            float[,,] oldAlpha = source.GetAlphamaps(0, 0, OLD_ALPHA_RES, OLD_ALPHA_RES);
            var alpha = new float[ALPHA_RES, ALPHA_RES, layers];
            Area1WoodRules[] woods = Area1WoodRegions.Planted(layout.Wilds);

            for (int z = 0; z < ALPHA_RES; z++)
            {
                for (int x = 0; x < ALPHA_RES; x++)
                {
                    Vector2 p = World(x + 0.5f, z + 0.5f);
                    float slope = SlopeDegrees(heights, x, z);
                    float height = heights[z, x];

                    float rock = Mathf.Max(Math.Ramp(slope, 34f, 44f), Math.Ramp(height, 50f, 85f));
                    float river = Math.PolylineDistance(p, layout.River, out _);
                    float mud = 1f - Math.Ramp(Mathf.Min(river - layout.RiverHalf, (Ellipse(layout, p) - 1f) * layout.LakeRadius.x), 6f, 13f);
                    mud = Mathf.Max(mud, Math.Ramp(Fbm(p, 45f, 3, 20f), 0.62f, 0.72f) * 0.6f);
                    mud *= 1f - rock;

                    var w = new float[layers];
                    w[(int)Layer.Rock] = rock;
                    w[(int)Layer.Mud] = mud;
                    w[(int)Layer.Grass] = Mathf.Max(0f, 1f - rock - mud);

                    float keep = protect[z, x];
                    int ox = x - GRID_OFFSET, oz = z - GRID_OFFSET;
                    if (keep > 0f && ox >= 0 && oz >= 0 && ox < OLD_ALPHA_RES && oz < OLD_ALPHA_RES)
                        for (int l = 0; l < (int)Layer.Rock; l++)
                            w[l] = Mathf.Lerp(w[l], oldAlpha[oz, ox, l], keep);
                    w[(int)Layer.Rock] *= 1f - keep;

                    foreach ((Vector2 center, Vector2 size) in layout.TilledFields)
                    {
                        float tilled = 1f - Math.Ramp(Math.RectDistance(p, center, size), 0f, PAINT_EDGE);
                        if (tilled > 0f) Math.BlendLayer(w, (int)Layer.Mud, tilled);
                    }

                    PaintLines(layout, w, p, true); // mud goes under every road

                    float road = 1f - Math.Ramp(roadDistance[z, x], 0.5f, 2f);
                    if (road > 0f && !InWater(layout, p)) Math.BlendLayer(w, (int)Layer.Road, road);

                    float pitFloor = layout.Pit.FloorRadius;
                    Math.BlendLayer(w, (int)Layer.Mud, 1f - Math.Ramp(Vector2.Distance(p, layout.Pit.Center), pitFloor - 0.5f, pitFloor + 1f));

                    // Bare wet earth where the ground slipped under the broken stretch: the patch the stretch's ground command
                    // painted, at the place it was sunk (it does not follow a moved break point; Camp Edge warns).
                    if (layout.HasBreak)
                    {
                        float scar = BrokenStretchBuilder.ScarWeight(p, BrokenStretchBuilder.ScarCentre);
                        if (scar > 0f) Math.BlendLayer(w, (int)Layer.Mud, scar);
                    }

                    PaintLines(layout, w, p, false);
                    foreach ((Vector2[] points, float halfWidth) in layout.Valley.Trails)
                    {
                        float worn = Math.LineBlend(p, points, halfWidth, PAINT_EDGE);
                        if (worn > 0f) Math.BlendLayer(w, (int)Layer.Trodden, worn);
                    }

                    if (layout.Wilds != null)
                    {
                        // The cave stream: wet banks, a stony bed (over the road too, where the road fords it).
                        (float bed, float bank) = layout.Wilds.StreamPaint(p);
                        if (bank > 0f) Math.BlendLayer(w, (int)Layer.WetMud, bank * (1f - rock));
                        if (bed > 0f) Math.BlendLayer(w, (int)Layer.Stony, bed);
                        if (layout.Wilds.TheShore != null)
                        {
                            // The lake shore: wet banks, gravel at the waterline and on the beaches, bare rock on the headland.
                            (float stony, float wet, float bare) = layout.Wilds.TheShore.Paint(p, height, slope);
                            if (wet > 0f) Math.BlendLayer(w, (int)Layer.WetMud, wet * (1f - rock));
                            if (stony > 0f) Math.BlendLayer(w, (int)Layer.Stony, stony);
                            if (bare > 0f) Math.BlendLayer(w, (int)Layer.Rock, bare);
                        }
                        // The designed forest: bare earth under the leaves, mud in patches, ruts and drag marks, rock on the steep.
                        float dry = 1f - Mathf.Max(bed, bank);
                        (float trodden, float mud, float wet, float rock) under = Area1WoodRegions.Paint(woods, p, slope, roadDistance[z, x]);
                        if (under.trodden > 0f) Math.BlendLayer(w, (int)Layer.Trodden, under.trodden * dry);
                        if (under.mud > 0f) Math.BlendLayer(w, (int)Layer.Mud, under.mud * dry);
                        if (under.rock > 0f) Math.BlendLayer(w, (int)Layer.Rock, under.rock * dry);
                        if (under.wet > 0f) Math.BlendLayer(w, (int)Layer.WetMud, under.wet * dry);
                        (float soil, float loose) = Area1WoodRegions.Wall(woods, p, height, slope);
                        if (soil > 0f) Math.BlendLayer(w, (int)Layer.Trodden, soil * dry);
                        if (loose > 0f) Math.BlendLayer(w, (int)Layer.Stony, loose * dry);
                    }

                    foreach (Area1HollowRules hollow in layout.Hollows)
                    {
                        (float trodden, float stony, float wet) floor = hollow.Paint(p);
                        if (floor.trodden > 0f) Math.BlendLayer(w, (int)Layer.Trodden, floor.trodden * (1f - rock));
                        if (floor.wet > 0f) Math.BlendLayer(w, (int)Layer.WetMud, floor.wet * (1f - rock));
                        if (floor.stony > 0f) Math.BlendLayer(w, (int)Layer.Stony, floor.stony);
                    }

                    if (p.x < -200f && layout.Pass.InValley(p)) Area1PassTerrain.Weigh(layout.Pass, p, height, slope, (layer, share) => Math.BlendLayer(w, layer, share), true);

                    float total = w.Sum();
                    for (int l = 0; l < layers; l++) alpha[z, x, l] = w[l] / total;
                }
            }
            return alpha;
        }

        private static void PaintLines(Layout layout, float[] weights, Vector2 p, bool mud)
        {
            foreach (PaintedLine line in layout.PaintedLines)
            {
                if ((line.Layer == Layer.Mud) != mud) continue;
                float share = Math.LineBlend(p, line.Points, line.HalfWidth, PAINT_EDGE);
                if (share > 0f && !InWater(layout, p)) Math.BlendLayer(weights, (int)line.Layer, share);
            }
        }

        private static TreeInstance[] ScatterTrees(Layout layout, Area1WoodRules[] woods, string[] woodModels, float[,] heights, float[,] roadDistance)
        {
            var random = new System.Random(SEED);
            var trees = new List<TreeInstance>();
            float half = TERRAIN_SIZE * 0.5f;
            Vector2 At(TreeInstance t) => new Vector2(t.position.x * TERRAIN_SIZE - half, t.position.z * TERRAIN_SIZE - half);

            for (float cz = -half; cz < half; cz += TREE_CELL)
            {
                for (float cx = -half; cx < half; cx += TREE_CELL)
                {
                    // Draw every value first, so one rejected cell never shifts the next cell's numbers.
                    var p = new Vector2(cx + (float)random.NextDouble() * TREE_CELL, cz + (float)random.NextDouble() * TREE_CELL);
                    float roll = (float)random.NextDouble();
                    float kind = (float)random.NextDouble();
                    float size = 0.95f + (float)random.NextDouble() * 0.4f;
                    float width = (float)random.NextDouble() * 0.2f - 0.1f;
                    float spin = (float)random.NextDouble() * Mathf.PI * 2f;

                    if (!TreeAllowed(layout, heights, roadDistance, p)) continue;
                    float chance = Fbm(p, 140f, 3, 60f) > 0.46f ? 0.92f : 0.14f;
                    if (layout.Wilds != null) chance = layout.Wilds.TreeChance(p, chance);
                    if (roll > chance) continue;

                    trees.Add(new TreeInstance
                    {
                        position = new Vector3((p.x + half) / TERRAIN_SIZE, 0f, (p.y + half) / TERRAIN_SIZE),
                        prototypeIndex = Array.FindIndex(TreeShare, share => kind <= share),
                        heightScale = size,
                        widthScale = size + width,
                        rotation = spin,
                        color = Color.white,
                        lightmapColor = Color.white,
                    });
                }
            }

            // The regions plant their own, on the finished ground and round the valley's trees that stay.
            var warnings = new List<string>();
            List<(Area1WoodRules region, List<Area1WoodRules.Tree> trees)> plan = Area1WoodRegions.Plan(woods, p => SampleHeight(heights, p), p => SlopeDegrees(heights, Grid(p).x, Grid(p).y),
                p => TreeAllowed(layout, heights, roadDistance, p), (p, steepest) => TreeAllowed(layout, heights, roadDistance, p, steepest, LEDGE_TREES_TOP), trees.Select(At).ToArray(), warnings);
            foreach (string warning in warnings) GameLog.Warn(TAG, warning + ".");
            foreach ((Area1WoodRules region, List<Area1WoodRules.Tree> own) in plan) GameLog.Info(TAG, $"Forest region '{region.Id}': {own.Count} trees, stumps, logs and boulders.");

            TreeInstance[] all = trees.Where(t => Area1WoodRegions.KeepsValleyTree(woods, At(t)))
                .Concat(Area1WoodPlanter.Instances(woodModels, plan.SelectMany(r => r.trees), TreePrefabs.Length, TERRAIN_SIZE)).ToArray();
            if (all.Length > MAX_TREES) GameLog.Error(TAG, $"{all.Length} trees, over the {MAX_TREES} agreed for the valley: lower a region's cap in {Area1WildsRules.FILE}.");
            return all;
        }

        private static bool TreeAllowed(Layout layout, float[,] heights, float[,] roadDistance, Vector2 p, float steepest = 32f, float highest = 70f)
        {
            if (Mathf.Abs(p.x) > 498f || Mathf.Abs(p.y) > 498f) return false;
            if (Math.InsideRect(p, layout.CompoundCenter, layout.CompoundSize)) return false;
            if (Math.RectDistance(p, layout.LakesideCenter, layout.LakesideSize) < 4f) return false;
            if (Vector2.Distance(p, layout.Pit.Center) < Math.FightPit.FOOT_RADIUS + 4f) return false;
            if (Vector2.Distance(p, layout.GangHouse) < GANG_HOUSE_TREE_CLEARANCE) return false;
            if (Math.InsideRect(p, layout.FortCenter, layout.FortSize)) return false;
            if (Math.InsideRect(p, layout.FarmCenter, layout.FarmSize)) return false;
            if (Math.PolylineDistance(p, layout.FortRamp, out _) < FORT_RAMP_TREE_CLEARANCE) return false;
            if (layout.GoatTrack != null && Math.PolylineDistance(p, layout.GoatTrack, out _) < GOAT_TRACK_TREE_CLEARANCE) return false;
            if (Vector2.Distance(p, CampCenter) < 62f) return false;
            foreach (Shape s in KeptRects)
                if (Math.RectDistance(p, s.Center, s.Size) < 6f) return false;

            Vector2Int g = Grid(p);
            float height = heights[g.y, g.x];
            if (height > highest || height < 0.2f) return false;
            if (roadDistance[g.y, g.x] < 4f) return false;
            if (SlopeDegrees(heights, g.x, g.y) > steepest) return false;

            if (Math.PolylineDistance(p, layout.River, out _) < layout.RiverHalf + BANK_WIDTH * 0.5f + 4f) return false;
            if (Ellipse(layout, p) < 1.2f) return false;

            foreach ((string id, _) in layout.Pads)
            {
                JObject f = layout.Features[id];
                if (Math.RectDistance(p, new Vector2((float)f["x"], (float)f["z"]), new Vector2((float)f["w"], (float)f["d"])) < 4f)
                    return false;
            }

            JObject docks = layout.Features["docks"];
            if (Math.RectDistance(p, Position(docks), new Vector2((float)docks["w"], (float)docks["d"])) < 4f) return false;

            foreach (Vector2[] corridor in layout.Corridors)
                if (Math.PolylineDistance(p, corridor, out _) < 8f) return false;

            if (Math.PolylineDistance(p, layout.Cleft, out _) < CLEFT_TREE_CLEARANCE) return false;

            foreach ((Vector2 center, float radius) in layout.Clearings)
                if (Vector2.Distance(p, center) < radius) return false;

            if (layout.Wilds != null && layout.Wilds.TreeFree(p)) return false;
            if (layout.Valley.TreeFree(p) || layout.Pass.TreeFree(p, height) || layout.Arm.TreeFree(p)) return false;
            foreach (Area1HollowRules hollow in layout.Hollows) if (hollow.TreeFree(p)) return false;

            return Vector2.Distance(p, layout.Fire) >= 7f;
        }

        private static bool TryLoadLayout(out Layout layout, out string problem)
        {
            layout = null;
            problem = null;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs/World/Areas/area-001/layout.json"));
            if (!File.Exists(path))
            {
                problem = $"Layout not found at {path}";
                return false;
            }

            Dictionary<string, JObject> features = JObject.Parse(File.ReadAllText(path))["features"]
                .Cast<JObject>().ToDictionary(f => (string)f["id"]);

            string[] required =
            {
                "mountains", "river", "lake", "ford", "hunter-fire", "ruins", "quarry", "zone-4", "wood-camp", "docks",
                "arrival-road", "quarry-road", "wood-road", "wilderness-trail", "quarry-cleft", "cave", "hunting-camp",
            };
            string missing = required.FirstOrDefault(id => !features.ContainsKey(id));
            if (missing != null)
            {
                problem = $"Layout has no feature '{missing}'";
                return false;
            }

            if (!(features["quarry-cleft"]["points"] is JArray cleftPoints) || cleftPoints.Count < 2 || features["quarry-cleft"]["width"] == null)
            {
                problem = "Layout has no usable feature 'quarry-cleft'";
                return false;
            }

            if (!features.TryGetValue(COMPOUND_FEATURE, out JObject compound) || !Area1BlockoutBuilder.HasPosition(compound)
                || !Area1BlockoutBuilder.IsNumber(compound["w"]) || !Area1BlockoutBuilder.IsNumber(compound["d"])
                || (float)compound["w"] <= 0f || (float)compound["d"] <= 0f)
            {
                problem = $"Layout has no usable feature '{COMPOUND_FEATURE}'";
                return false;
            }

            foreach (string id in new[] { FIGHT_PIT_FEATURE, LAKESIDE_FEATURE, FORT_ZONE_FEATURE, FARM_FEATURE })
            {
                if (features.TryGetValue(id, out JObject zone) && Area1BlockoutBuilder.HasPosition(zone)
                    && Area1BlockoutBuilder.IsNumber(zone["w"]) && Area1BlockoutBuilder.IsNumber(zone["d"]) && (float)zone["w"] > 0f && (float)zone["d"] > 0f) continue;
                problem = $"Layout has no usable feature '{id}'";
                return false;
            }

            if (!features.TryGetValue(FORT_RAMP_FEATURE, out JObject fortRamp) || !Area1BlockoutBuilder.HasPoints(fortRamp))
            {
                problem = $"Layout has no usable feature '{FORT_RAMP_FEATURE}'";
                return false;
            }

            if (!Area1SitesBuilder.IsUsableFightPit(features[FIGHT_PIT_FEATURE]))
            {
                problem = $"Layout has no usable feature '{FIGHT_PIT_FEATURE}'";
                return false;
            }

            foreach (string id in new[] { FORT_TOWER_FEATURE, GANG_HOUSE_FEATURE })
            {
                if (features.TryGetValue(id, out JObject point) && Area1BlockoutBuilder.HasPosition(point)) continue;
                problem = $"Layout has no usable feature '{id}'";
                return false;
            }

            if (!TryReadPaintedLines(features, out PaintedLine[] paintedLines, out problem)) return false;

            var tilled = new List<(Vector2 center, Vector2 size)>();
            Vector2 farmCenter = Position(features[FARM_FEATURE]);
            Vector2 farmSize = new Vector2((float)features[FARM_FEATURE]["w"], (float)features[FARM_FEATURE]["d"]);
            string stray = features.Keys.FirstOrDefault(id => id.StartsWith(FIELD_PREFIX, StringComparison.Ordinal) && !Area1SitesBuilder.FarmFields.Contains(id));
            if (stray != null)
            {
                problem = $"Layout has '{stray}', which the Sites tool doesn't build; add it there first";
                return false;
            }

            foreach (string id in Area1SitesBuilder.FarmFields)
            {
                if (!features.TryGetValue(id, out JObject field) || !Area1SitesBuilder.IsUsableField(field, out Area1Farm.Crop crop))
                {
                    problem = $"Layout has no usable feature '{id}'";
                    return false;
                }

                Vector2 center = Position(field), size = new Vector2((float)field["w"], (float)field["d"]);
                if (Mathf.Abs(center.x - farmCenter.x) + size.x * 0.5f > farmSize.x * 0.5f || Mathf.Abs(center.y - farmCenter.y) + size.y * 0.5f > farmSize.y * 0.5f)
                {
                    problem = $"'{id}' reaches outside '{FARM_FEATURE}', where trees would grow in it";
                    return false;
                }
                if (crop != Area1Farm.Crop.Hay) tilled.Add((center, size));
            }

            Vector2[] wall = Points(features["mountains"]);
            float wallCentre = wall.Max(p => Mathf.Abs(p.x));
            JObject lake = features["lake"];
            Vector2 fire = Position(features["hunter-fire"]);
            JObject quarry = features["quarry"];
            JObject ruins2 = features["zone-4"];
            Vector2 quarryCenter = Position(quarry);
            Vector2 quarrySize = new Vector2((float)quarry["w"], (float)quarry["d"]);
            Vector2 corner = quarryCenter + new Vector2(quarrySize.x, -quarrySize.y) * 0.5f;
            JObject lakeside = features[LAKESIDE_FEATURE];

            layout = new Layout
            {
                Features = features,
                WallInner = wallCentre - (float)features["mountains"]["width"] * 0.5f,
                GapMin = Mathf.Min(wall[0].y, wall[wall.Length - 1].y),
                GapMax = Mathf.Max(wall[0].y, wall[wall.Length - 1].y),
                River = Points(features["river"]),
                RiverHalf = (float)features["river"]["width"] * 0.5f,
                LakeCenter = Position(lake),
                LakeRadius = new Vector2((float)lake["w"], (float)lake["d"]) * 0.5f,
                Pads = new[] { ("ruins", 35f), ("quarry", QUARRY_PAD), ("zone-4", RUINS2_PAD), ("wood-camp", 6f) },
                Roads = new[] { "arrival-road", "quarry-road", "wood-road", "wilderness-trail" }.Select(id => new Road
                {
                    Points = Points(features[id]),
                    HalfWidth = (float)features[id]["width"] * 0.5f,
                }).ToArray(),
                PaintedLines = paintedLines,
                CompoundCenter = Position(compound),
                CompoundSize = new Vector2((float)compound["w"], (float)compound["d"]),
                Pit = Area1SitesBuilder.ReadFightPit(features[FIGHT_PIT_FEATURE], features[FORT_TOWER_FEATURE]),
                HasBreak = features.TryGetValue(BREAK_FEATURE, out JObject fenceBreak) && Area1BlockoutBuilder.HasPosition(fenceBreak),
                GangHouse = Position(features[GANG_HOUSE_FEATURE]),
                FortCenter = Position(features[FORT_ZONE_FEATURE]),
                FortSize = new Vector2((float)features[FORT_ZONE_FEATURE]["w"], (float)features[FORT_ZONE_FEATURE]["d"]),
                FortRamp = Points(features[FORT_RAMP_FEATURE]),
                GoatTrack = features.TryGetValue(GOAT_TRACK_FEATURE, out JObject goatTrack) && Area1BlockoutBuilder.HasPoints(goatTrack) ? Points(goatTrack) : null,
                FarmCenter = farmCenter,
                FarmSize = farmSize,
                TilledFields = tilled.ToArray(),
                LakesideCenter = Position(lakeside),
                LakesideSize = new Vector2((float)lakeside["w"], (float)lakeside["d"]),
                Corridors = new[]
                {
                    new[] { TentsEye, fire },
                    new[] { Position(features["docks"]), fire },
                    new[] { TentsEye, Position(features["ruins"]) },
                },
                Fire = fire,
                Ford = Position(features["ford"]),
                QuarryCenter = quarryCenter,
                QuarrySize = quarrySize,
                Ruins2Center = Position(ruins2),
                Ruins2Size = new Vector2((float)ruins2["w"], (float)ruins2["d"]),
                QuarryCliff = new[]
                {
                    // Short of the pad's far corners: the crest rounds past each end, and would otherwise wrap around them.
                    new Vector2(corner.x - quarrySize.x + CLIFF_CREST, corner.y), corner, new Vector2(corner.x, corner.y + quarrySize.y - CLIFF_CREST),
                },
                Cleft = Points(features["quarry-cleft"]),
                CleftHalf = (float)features["quarry-cleft"]["width"] * 0.5f,
                Clearings = new[]
                {
                    (Position(features["cave"]), CAVE_CLEARING),
                    (Position(features["hunting-camp"]), HUNTING_CAMP_CLEARING),
                },
            };
            return true;
        }

        /// <summary>In paint order within each pass; the Company Road goes last, so it stays clean over everything.</summary>
        private static bool TryReadPaintedLines(Dictionary<string, JObject> features, out PaintedLine[] lines, out string problem)
        {
            lines = null;
            problem = null;
            var wanted = features.Keys.Where(id => id.StartsWith(PATH_PREFIX, StringComparison.Ordinal)).Select(id => (id, layer: Layer.Mud)).ToList();
            wanted.Add((DELIVERY_ROAD, Layer.Road));
            wanted.Add((COMPANY_ROAD, Layer.Cobble));

            var read = new List<PaintedLine>();
            foreach ((string id, Layer layer) in wanted)
            {
                if (!features.TryGetValue(id, out JObject line) || !Area1BlockoutBuilder.HasPoints(line)
                    || !Area1BlockoutBuilder.IsNumber(line["width"]) || (float)line["width"] <= 0f)
                {
                    problem = $"Layout has no usable feature '{id}'";
                    return false;
                }
                read.Add(new PaintedLine { Layer = layer, Points = Points(line), HalfWidth = (float)line["width"] * 0.5f });
            }

            lines = read.ToArray();
            return true;
        }

        private static Vector2[] Line(params float[] xz)
        {
            var points = new Vector2[xz.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
            return points;
        }

        private static Vector2[] Points(JObject feature) =>
            feature["points"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();

        private static Vector2 Size(JObject feature) => new Vector2((float)feature["w"], (float)feature["d"]);

        private static Vector2 Position(JObject feature) => new Vector2((float)feature["x"], (float)feature["z"]);

        private static Vector2 World(float x, float z) =>
            new Vector2(x * SAMPLE_STEP - TERRAIN_SIZE * 0.5f, z * SAMPLE_STEP - TERRAIN_SIZE * 0.5f);

        private static Vector2Int Grid(Vector2 p) => new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt((p.x + TERRAIN_SIZE * 0.5f) / SAMPLE_STEP), 0, HEIGHT_RES - 1),
            Mathf.Clamp(Mathf.RoundToInt((p.y + TERRAIN_SIZE * 0.5f) / SAMPLE_STEP), 0, HEIGHT_RES - 1));

        private static float SampleHeight(float[,] heights, Vector2 p)
        {
            Vector2Int g = Grid(p);
            return heights[g.y, g.x];
        }

        /// <summary>The height between the samples, for lines finer than the grid.</summary>
        private static float Sample(float[,] heights, Vector2 p)
        {
            float fx = Mathf.Clamp((p.x + TERRAIN_SIZE * 0.5f) / SAMPLE_STEP, 0f, HEIGHT_RES - 1.001f), fz = Mathf.Clamp((p.y + TERRAIN_SIZE * 0.5f) / SAMPLE_STEP, 0f, HEIGHT_RES - 1.001f);
            int x = (int)fx, z = (int)fz;
            return Mathf.Lerp(Mathf.Lerp(heights[z, x], heights[z, x + 1], fx - x), Mathf.Lerp(heights[z + 1, x], heights[z + 1, x + 1], fx - x), fz - z);
        }

        private static float SlopeDegrees(float[,] heights, int x, int z)
        {
            int x0 = Mathf.Max(x - 1, 0), x1 = Mathf.Min(x + 1, HEIGHT_RES - 1);
            int z0 = Mathf.Max(z - 1, 0), z1 = Mathf.Min(z + 1, HEIGHT_RES - 1);
            float dx = (heights[z, x1] - heights[z, x0]) / ((x1 - x0) * SAMPLE_STEP);
            float dz = (heights[z1, x] - heights[z0, x]) / ((z1 - z0) * SAMPLE_STEP);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        private static float Fbm(Vector2 p, float scale, int octaves, float offset)
        {
            float sum = 0f, amplitude = 1f, total = 0f, frequency = 1f / scale;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise((p.x + 1000f) * frequency + offset, (p.y + 1000f) * frequency + offset) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }
            return sum / total;
        }

        private static List<Vector2> Resample(Vector2[] points, float step)
        {
            var result = new List<Vector2> { points[0] };
            for (int i = 1; i < points.Length; i++)
            {
                float length = Vector2.Distance(points[i - 1], points[i]);
                int count = Mathf.Max(1, Mathf.CeilToInt(length / step));
                for (int n = 1; n <= count; n++) result.Add(Vector2.Lerp(points[i - 1], points[i], n / (float)count));
            }
            return result;
        }

        private static float[] BoxBlur(float[] values, int radius)
        {
            var result = new float[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                int from = Mathf.Max(i - radius, 0), to = Mathf.Min(i + radius, values.Length - 1);
                float sum = 0f;
                for (int n = from; n <= to; n++) sum += values[n];
                result[i] = sum / (to - from + 1);
            }
            return result;
        }
    }
}
