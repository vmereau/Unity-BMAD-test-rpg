using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 Wretches' Shelves (a plank deck on posts against the bank of Wretches' Corner, hovels on it and
    /// before it, a perch, a log stair, a plank ramp, a burrow dug into the bank): the ground capture its model is
    /// fitted to, the prefab built round the Blender model (<c>Art/Environment/Camp/models/wretches shelves</c>)
    /// and the command that puts it in the hand-owned <c>TentCamp/WretchesCorner</c>. The site is a set of
    /// <b>pieces</b>, each one object under <c>Pieces</c> with its meshes, walk boxes, colliders, Not Walkable
    /// volumes, lights and props as children, so a piece moved or switched off by hand takes all of them along.
    /// The burrow is a room in a terrain hole: <see cref="CutBurrowHole"/> keeps the hole through a terrain run.
    /// Look: <c>Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md</c>; contract:
    /// <c>Prefabs/World/WretchesShelves/CLAUDE.md</c>.
    /// </summary>
    public static class WretchesShelvesBuilder
    {
        private const string TAG = "[WretchesShelvesBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/WretchesShelves/WretchesShelves.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/wretches shelves/";
        private const string MODEL_PATH = MODEL_FOLDER + "WretchesShelves.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "WretchesShelves.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/wretches_shelves_ground.json";
        private const string SCRIPT = "build_wretches_shelves.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string MATERIAL_PREFIX = "M_Camp_";
        private const string CLUTTER_FOLDER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const string CLUTTER_PREFIX = "Clutter_";
        // The game's own bed: nothing a player can use is modelled into the site.
        internal const string FLOOR_BED = "Bed_FloorPallet";
        private const string FLOOR_BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab";
        private const string ROCK_FOLDER = "Assets/Hivemind/HDRP(Default)/BanditVillage/Art/Prefabs/";
        private const string ROCK_LAYER = "TL_RockyCliff";
        internal const string PIECES = "Pieces";
        internal const string GOODS = "Goods";
        internal const string BURROW = "Burrow";
        public const int VERSION = 1;
        /// <summary>How far a corner of the burrow's hole may have moved since the capture before the place command refuses.</summary>
        public const float BANK_TOLERANCE = 0.05f;
        /// <summary>
        /// How far under the yard the place command sinks the terrain corners inside the burrow's hole. A bake collects
        /// the terrain without its holes: left at the bank's height, the face would still stand in the burrow's mouth
        /// for agents. Those corners touch only cells of the hole, so nothing drawn or solid changes.
        /// </summary>
        public const float SINK = 0.3f;

        /// <summary>
        /// The burrow's hole in the north bank (world min x, min z, max x, max z): the terrain cells wholly inside
        /// are opened. The model script takes the cells from the ground capture, so this is the only place it is written.
        /// </summary>
        public static readonly Rect BurrowHole = Rect.MinMaxRect(-20.6f, 49.7f, -17.5f, 51.85f);

        /// <summary>The library's wood slots take the hut shell's materials here, so the site reads as the huts' wood.</summary>
        private static readonly (string slot, string material)[] SlotMaterials =
        {
            ("Wh_Wood", "M_Camp_HutShell"), ("Wh_Frame", "M_Camp_HutShellDark"),
        };

        /// <summary>Parts that take one material of their own, whatever slot the script modelled them on.</summary>
        public static readonly (string part, string material)[] PartMaterials =
        {
            ("Blankets", "M_Camp_WoolGrey"), ("Sacks", "M_Camp_SackCloth"), ("Cloth", "M_Camp_Tarp"), ("Rags", "M_Camp_Rag"),
            ("Bark", "M_Camp_PalisadeLog"), ("Straw", "M_Camp_Straw"), ("Bank", "M_Camp_BankRock"),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        internal const string ZONE = "/Area1_Blockout/TentCamp/WretchesCorner";
        internal const string PLAYERS_ZONE = "/Area1_Blockout/TentCamp/PlayersZone";
        internal const string ROOT = "Shelves";
        internal const string ROCKS = "/Environment/Rocks";
        internal const string ROCK_GROUP = "WretchesBank";
        /// <summary>What the Shelves replace, under <see cref="ZONE"/>.</summary>
        internal static readonly string[] Replaced =
        {
            "worker-hut-19", "worker-hut-19 (1)", "worker-hut-19 (2)", "worker-hut-20", "worker-hut-21", "worker-hut-22", "worker-hut-22 (1)",
            "worker-hut-22 (2)", "worker-hut-23", "worker-hut-23 (1)", "worker-hut-23 (2)", "worker-hut-23 (3)", "worker-hut-23 (4)", "worker-hut-24",
            "worker-tarp-wretches", "worker-tarp-wretches (1)", "worker-tarp-wretches (2)", "worker-tarp-wretches (3)", "worker-tarp-wretches (4)",
            "worker-tarp-wretches (5)", "worker-tarp-wretches (6)", "Fire",
        };
        /// <summary>The tarp bay at the bank's foot, under <see cref="PLAYERS_ZONE"/>: folded into the build.</summary>
        internal static readonly string[] ReplacedPlayersZone = { "worker-tarp-north (6)" };
        /// <summary>The two finished huts that stood in the middle of the plot, under <see cref="PLAYERS_ZONE"/>, and where they go (world x, z, yaw), on the first run only.</summary>
        internal static readonly (string name, Vector2 at, float yaw)[] Shells =
        {
            ("worker-hut-02 (4)", new Vector2(-12.2f, 41.2f), 270f), ("worker-hut-02 (3)", new Vector2(-11.8f, 45.0f), 270f),
        };
        /// <summary>
        /// The kit rocks facing the bank, stood once under <see cref="ROCKS"/>/<see cref="ROCK_GROUP"/> and hand-owned from
        /// then on: prefab, the middle of its bounds (world), its turn, the way its top faces (zero: up; a slab leant
        /// against the bank gives the bank's outward normal) and its scale. Slabs lean on the face between the hovels,
        /// pillars stand in the gaps from the yard to the crest, boulders sit in the crest and at the foot.
        /// </summary>
        internal static readonly (string prefab, Vector3 centre, float yaw, Vector3 top, float scale)[] Rocks =
        {
            ("SM_Rock_01_1", new Vector3(-31.9f, 2.7f, 40.6f), 47f, Vector3.zero, 0.6f),                          // west of the perch
            ("SM_Rock_04_1", new Vector3(-28.9f, 4.2f, 44.1f), 15f, new Vector3(0.66f, 0.25f, -0.71f), 0.45f),     // between the stair and the first hovel
            ("SM_Rock_04_1", new Vector3(-26.1f, 4.4f, 46.4f), 200f, new Vector3(0.66f, 0.25f, -0.71f), 0.4f),     // between the two shelf hovels
            ("SM_Rock_02_1", new Vector3(-23.9f, 5.0f, 49.4f), 130f, Vector3.zero, 0.5f),                          // the corner, back from the deck: nothing may hang under 1.8 m over a walk
            ("SM_Rock_04_1", new Vector3(-22.2f, 4.3f, 49.5f), 70f, new Vector3(0.35f, 0.25f, -0.9f), 0.4f),
            ("SM_Rock_04_1", new Vector3(-19.0f, 4.3f, 50.9f), 110f, new Vector3(0f, 0.25f, -0.97f), 0.45f),       // over the burrow
            ("SM_Rock_02_1", new Vector3(-15.6f, 1.4f, 51.6f), 70f, Vector3.zero, 0.6f),                           // the foot, past the north arm
            ("SM_Rock_01_1", new Vector3(-13.2f, 2.6f, 51.8f), 10f, Vector3.zero, 0.55f),
            ("SM_Rock_04_1", new Vector3(-11.4f, 3.9f, 51.8f), 300f, new Vector3(0f, 0.25f, -0.97f), 0.4f),
            ("SM_Rock_02_1", new Vector3(-20.9f, 4.9f, 51.5f), 250f, Vector3.zero, 0.4f),                          // in the crest
            ("SM_Rock_02_1", new Vector3(-25.4f, 5.3f, 48.1f), 20f, Vector3.zero, 0.4f),
        };

        /// <summary>What the parts file says about where the Shelves stand.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the root.</summary>
            public Vector2 Centre;
            public float GroundWorldY;
            /// <summary>The burrow's hole (world).</summary>
            public Rect Hole;
            /// <summary>The corner of the first hole cell (world x, z), the terrain's cell size, and the heights (world y) at the cells' corners, [row z, column x], the model was fitted to.</summary>
            public Vector2 BankMin;
            public float BankCell;
            public float[,] BankHeights;

            public Vector3 Origin => new Vector3(Centre.x, GroundWorldY, Centre.y);
        }

        /// <summary>Reads the site's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out Facts facts, out string problem)
        {
            facts = default;
            if (parts == null)
            {
                problem = "no parts file";
                return false;
            }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION)
            {
                problem = $"'version' must be {VERSION}";
                return false;
            }
            if (!(parts["centre"] is JArray centre) || centre.Count != 2 || !GuardPostBuilder.AllNumbers(centre) || !GuardPostBuilder.IsNumber(parts["groundWorldY"]))
            {
                problem = "'centre' must be [x, z], with 'groundWorldY' a number";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            if (!seen.Contains(BURROW))
            {
                problem = $"no piece '{BURROW}'";
                return false;
            }
            if (!(parts["hole"] is JArray hole) || hole.Count != 4 || !GuardPostBuilder.AllNumbers(hole) || (float)hole[2] <= (float)hole[0] || (float)hole[3] <= (float)hole[1])
            {
                problem = "'hole' must be [min x, min z, max x, max z]";
                return false;
            }
            if (!(parts["bank"] is JObject bank) || !GuardPostBuilder.IsNumber(bank["minX"]) || !GuardPostBuilder.IsNumber(bank["minZ"])
                || !GuardPostBuilder.IsNumber(bank["cell"]) || (float)bank["cell"] <= 0f || !(bank["heights"] is JArray rows) || rows.Count < 2)
            {
                problem = "'bank' needs minX, minZ, cell and at least two rows of 'heights'";
                return false;
            }
            int columns = rows[0] is JArray first ? first.Count : 0;
            var heights = new float[rows.Count, columns];
            for (int z = 0; z < rows.Count; z++)
            {
                if (columns < 2 || !(rows[z] is JArray row) || row.Count != columns || !GuardPostBuilder.AllNumbers(row))
                {
                    problem = "every row of 'bank.heights' must hold the same number of heights (two or more)";
                    return false;
                }
                for (int x = 0; x < columns; x++) heights[z, x] = (float)row[x];
            }
            facts = new Facts
            {
                Centre = new Vector2((float)centre[0], (float)centre[1]), GroundWorldY = (float)parts["groundWorldY"],
                Hole = Rect.MinMaxRect((float)hole[0], (float)hole[1], (float)hole[2], (float)hole[3]),
                BankMin = new Vector2((float)bank["minX"], (float)bank["minZ"]), BankCell = (float)bank["cell"], BankHeights = heights,
            };
            problem = null;
            return true;
        }

        /// <summary>
        /// The largest difference between two grids of heights along their rim; infinity when their sizes differ. The
        /// corners inside the rim touch only cells of the hole, and the place command sinks them (<see cref="SINK"/>):
        /// they are not compared.
        /// </summary>
        public static float BankDrift(float[,] fitted, float[,] now)
        {
            if (fitted == null || now == null || fitted.GetLength(0) != now.GetLength(0) || fitted.GetLength(1) != now.GetLength(1)) return float.PositiveInfinity;
            int rows = fitted.GetLength(0), columns = fitted.GetLength(1);
            float worst = 0f;
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                    if (z == 0 || x == 0 || z == rows - 1 || x == columns - 1) worst = Mathf.Max(worst, Mathf.Abs(fitted[z, x] - now[z, x]));
            return worst;
        }

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Wretches Shelves Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>The terrain's heights (world y) at the corners of <paramref name="cells"/>, [row z, column x].</summary>
        private static float[,] CornerHeights(Terrain terrain, RectInt cells)
        {
            TerrainData data = terrain.terrainData;
            float[,] raw = data.GetHeights(cells.xMin, cells.yMin, cells.width + 1, cells.height + 1);
            for (int z = 0; z <= cells.height; z++)
                for (int x = 0; x <= cells.width; x++)
                    raw[z, x] = raw[z, x] * data.size.y + terrain.transform.position.y;
            return raw;
        }

        /// <summary>
        /// Which terrain cells the burrow's hole opens, the terrain's heights at their corners and the rock layer's
        /// tile size, for the model script: the piece of bank the hole takes away is rebuilt from them. Run after
        /// sculpting the north bank, then rerun the script and rebuild the prefab.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find(ZONE) == null)
            {
                GameLog.Error(TAG, $"Open StartingTown first: no terrain or no {ZONE}; nothing written.");
                return false;
            }
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            RectInt cells = WarehouseBuilder.HoleCells(BurrowHole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
            if (cells.width == 0 || cells.height == 0 || data.heightmapResolution != data.holesResolution + 1)
            {
                GameLog.Error(TAG, "The burrow's hole holds no terrain cell (or the hole map and the height map are a different grid); nothing written.");
                return false;
            }
            float cell = data.size.x / data.holesResolution;
            float tile = 0f;
            foreach (TerrainLayer layer in data.terrainLayers)
                if (layer != null && layer.name == ROCK_LAYER) tile = layer.tileSize.x;
            if (tile <= 0f)
            {
                GameLog.Error(TAG, $"The terrain has no layer '{ROCK_LAYER}'; nothing written.");
                return false;
            }
            float[,] heights = CornerHeights(terrain, cells);
            // the corners inside the rim may be sunk (SINK): the model takes a straight line between their row's ends
            for (int z = 1; z < cells.height; z++)
                for (int x = 1; x < cells.width; x++)
                    heights[z, x] = Mathf.Lerp(heights[z, 0], heights[z, cells.width], x / (float)cells.width);
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"minX\": {0}, \"minZ\": {1}, \"cell\": {2}, \"columns\": {3}, \"rows\": {4},\n",
                corner.x + cells.xMin * cell, corner.z + cells.yMin * cell, cell, cells.width + 1, cells.height + 1));
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"terrainX\": {0}, \"terrainZ\": {1}, \"tile\": {2},\n", corner.x, corner.z, tile));
            text.Append("  \"heights\": [\n");
            for (int z = 0; z <= cells.height; z++)
            {
                text.Append("    [");
                for (int x = 0; x <= cells.width; x++) text.Append(heights[z, x].ToString("F3", CultureInfo.InvariantCulture)).Append(x < cells.width ? "," : "");
                text.Append(z < cells.height ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({cells.width} x {cells.height} cells). Rerun {SCRIPT}, then Tools/World/Build Wretches Shelves Prefab.");
            return true;
        }

        /// <summary>
        /// For the terrain tool: opens the burrow's hole in a hole map being rebuilt (true = solid ground). False,
        /// with an error, when the parts file cannot be read: the ground is then left solid there and the run goes on.
        /// </summary>
        public static bool CutBurrowHole(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return false;
            if (!File.Exists(PARTS_PATH)) return false;   // the Shelves are not built: nothing to keep open
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (run {SCRIPT}); the burrow's terrain hole was not cut.");
                return false;
            }
            RectInt cells = WarehouseBuilder.HoleCells(Grown(facts.Hole), terrainMin, size, holes.GetLength(0));
            for (int z = cells.yMin; z < cells.yMax; z++)
                for (int x = cells.xMin; x < cells.xMax; x++)
                    holes[z, x] = false;
            return cells.width > 0 && cells.height > 0;
        }

        /// <summary>The parts file gives the hole as the cells' own outline: grown a little, so rounding never drops a cell.</summary>
        private static Rect Grown(Rect hole) => Rect.MinMaxRect(hole.xMin - 0.05f, hole.yMin - 0.05f, hole.xMax + 0.05f, hole.yMax + 0.05f);

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Wretches Shelves Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp material stops before saving, so the
        /// prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            var absent = new List<string>();
            var own = new Dictionary<string, Material>();
            foreach ((string part, string material) in PartMaterials)
            {
                own[part] = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (own[part] == null) absent.Add(MATERIALS + material + ".mat");
            }
            foreach ((string _, string material) in SlotMaterials)
                if (AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat") == null) absent.Add(MATERIALS + material + ".mat");
            if (File.Exists(MODEL_PATH) && absent.Count == 0)
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                GuardPostBuilder.Remap(MODEL_PATH);
                RemapWood();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryRead(parts, out _, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts, own)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, null);
                    Transform built = pieces.Find((string)piece["name"]);
                    foreach ((string part, string _) in PartMaterials)
                    {
                        Transform mesh = built.Find(part);
                        if (mesh == null) continue;
                        var renderer = mesh.GetComponent<MeshRenderer>();
                        var materials = new Material[renderer.sharedMaterials.Length];
                        for (int i = 0; i < materials.Length; i++) materials[i] = own[part];
                        renderer.sharedMaterials = materials;
                    }
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The wood slots to the hut shell's two materials (after the warehouse's map is copied).</summary>
        private static void RemapWood()
        {
            var importer = AssetImporter.GetAtPath(MODEL_PATH) as ModelImporter;
            if (importer == null) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string material) in SlotMaterials)
            {
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + material + ".mat");
                if (wanted == null || (have.TryGetValue(key, out Object current) && current == wanted)) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts, Dictionary<string, Material> own)
        {
            bool complete = true;
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}'; {PREFAB_PATH} left as it was.");
                        complete = false;
                        continue;
                    }
                    if (own.ContainsKey((string)mesh["part"])) continue;   // takes its own material
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && material.name.StartsWith(MATERIAL_PREFIX)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to {MATERIAL_PREFIX}* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Wretches Shelves")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Puts the Shelves in the scene: removes the graybox hovels, tarp bays and fire they replace, opens the
        /// burrow's terrain hole, stands the prefab as <c>WretchesCorner/Shelves</c> when it is not there yet (on
        /// that run only it also moves the two finished huts aside and stands the kit rocks facing the bank, both
        /// hand-owned afterwards), and rebuilds each piece's beds and props under its <c>Goods</c> child. An
        /// instance already in the scene is left where it is, with its pieces as they were moved by hand. It
        /// refuses when the bank has been sculpted since the ground capture. Everything is checked before anything
        /// changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Wretches Shelves Prefab)");
            GameObject zone = GameObject.Find(ZONE), playersZone = GameObject.Find(PLAYERS_ZONE), rocks = GameObject.Find(ROCKS);
            Terrain terrain = Terrain.activeTerrain;
            if (zone == null) missing.Add(ZONE);
            if (playersZone == null) missing.Add(PLAYERS_ZONE);
            if (rocks == null) missing.Add(ROCKS);
            if (terrain == null) missing.Add("a terrain");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH) == null) missing.Add(FLOOR_BED_PATH);
            foreach ((string rock, Vector3 _, float _, Vector3 _, float _) in Rocks)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ROCK_FOLDER + rock + ".prefab") == null && !missing.Contains(ROCK_FOLDER + rock + ".prefab"))
                    missing.Add(ROCK_FOLDER + rock + ".prefab");
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            RectInt cells = WarehouseBuilder.HoleCells(Grown(facts.Hole), new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
            if (cells.width + 1 != facts.BankHeights.GetLength(1) || cells.height + 1 != facts.BankHeights.GetLength(0))
            {
                GameLog.Error(TAG, $"The burrow's hole covers {cells.width} x {cells.height} terrain cells, not the ones the model was fitted to: run Tools/World/Capture Wretches Shelves Ground, {SCRIPT} and Build Wretches Shelves Prefab; nothing changed.");
                return false;
            }
            float drift = BankDrift(facts.BankHeights, CornerHeights(terrain, cells));
            if (drift > BANK_TOLERANCE)
            {
                GameLog.Error(TAG, $"The north bank has moved by up to {drift:F2} m since the model was fitted to it: run Tools/World/Capture Wretches Shelves Ground, {SCRIPT} and Build Wretches Shelves Prefab; nothing changed.");
                return false;
            }

            int removed = 0;
            foreach ((Transform parent, string[] names) in new[] { (zone.transform, Replaced), (playersZone.transform, ReplacedPlayersZone) })
                foreach (string name in names)
                {
                    Transform old = parent.Find(name);
                    if (old == null) continue;
                    Object.DestroyImmediate(old.gameObject);
                    removed++;
                }

            int opened = 0;
            for (int z = cells.yMin; z < cells.yMax; z++)
                for (int x = cells.xMin; x < cells.xMax; x++)
                {
                    if (!data.GetHoles(x, z, 1, 1)[0, 0]) continue;
                    data.SetHoles(x, z, new bool[1, 1]);   // false: open
                    opened++;
                }
            int sunk = 0;
            float floor = (facts.GroundWorldY - SINK - corner.y) / data.size.y;
            for (int z = cells.yMin + 1; z < cells.yMax; z++)
                for (int x = cells.xMin + 1; x < cells.xMax; x++)
                {
                    if (Mathf.Abs(data.GetHeight(x, z) / data.size.y - floor) < 1e-4f) continue;
                    data.SetHeights(x, z, new[,] { { floor } });
                    sunk++;
                }
            if (opened > 0 || sunk > 0) EditorUtility.SetDirty(data);

            Transform root = zone.transform.Find(ROOT);
            bool stood = root == null;
            int moved = 0, faced = 0;
            if (stood)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, zone.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
                foreach ((string name, Vector2 at, float yaw) in Shells)
                {
                    Transform hut = playersZone.transform.Find(name);
                    if (hut == null)
                    {
                        GameLog.Warn(TAG, $"{PLAYERS_ZONE}/{name} not found: check that no hut stands in the yard.");
                        continue;
                    }
                    hut.SetPositionAndRotation(new Vector3(at.x, hut.position.y, at.y), Quaternion.Euler(0f, yaw, 0f));
                    EditorUtility.SetDirty(hut);
                    moved++;
                }
                faced = StandRocks(rocks.transform);
            }
            int props = BuildGoods(root, parts);
            EditorSceneManager.MarkSceneDirty(zone.scene);
            GameLog.Info(TAG, $"Wretches' Shelves: {removed} replaced objects removed, {opened} terrain cell(s) opened for the burrow{(sunk > 0 ? $" and {sunk} corner(s) inside the hole sunk (run Tools/World/Capture Area 1 Terrain Sculpt)" : "")}, " +
                              $"{ZONE}/{ROOT} {(stood ? $"stood at {facts.Origin} ({moved} hut(s) moved aside, {faced} rock(s) stood under {ROCKS}/{ROCK_GROUP})" : "left where it stands")}, " +
                              $"{props} props and beds placed. Rebake and save.");
            return true;
        }

        /// <summary>The kit rocks of <see cref="Rocks"/> under a new group, each with the middle of its bounds where the table says. Nothing when the group exists: it is hand-owned.</summary>
        private static int StandRocks(Transform rocks)
        {
            if (rocks.Find(ROCK_GROUP) != null) return 0;
            var group = new GameObject(ROCK_GROUP).transform;
            group.SetParent(rocks, false);
            int count = 0;
            foreach ((string name, Vector3 centre, float yaw, Vector3 top, float scale) in Rocks)
            {
                var rock = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ROCK_FOLDER + name + ".prefab"), group)).transform;
                Quaternion lean = top == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, top.normalized).normalized, top.normalized);
                rock.SetPositionAndRotation(centre, lean * Quaternion.Euler(0f, yaw, 0f));
                rock.localScale = Vector3.one * scale;
                var renderer = rock.GetComponentInChildren<Renderer>();
                if (renderer != null) rock.position += centre - renderer.bounds.center;
                count++;
            }
            return count;
        }

        /// <summary>
        /// The beds and props of the site (floor beds, straw patches), each under its piece's <c>Goods</c> child, so
        /// it moves with the piece. The model's script owns where each stands (<c>goods</c> of a piece, the piece's frame).
        /// </summary>
        private static int BuildGoods(Transform root, JObject parts)
        {
            int count = 0;
            foreach (JToken token in parts["pieces"])
            {
                var goods = (JArray)token["goods"];
                Transform piece = root.Find(PIECES + "/" + (string)token["name"]);
                if (piece == null)
                {
                    if (goods.Count > 0) GameLog.Warn(TAG, $"Goods: {ROOT} has no piece '{token["name"]}' (deleted by hand?); its props are left out.");
                    continue;
                }
                Transform old = piece.Find(GOODS);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                if (goods.Count == 0) continue;
                var holder = new GameObject(GOODS).transform;
                holder.SetParent(piece, false);
                holder.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                foreach (JToken good in goods)
                {
                    string kit = (string)good["kit"];
                    Transform prop = kit == FLOOR_BED ? Bed(holder) : kit.StartsWith(CLUTTER_PREFIX) ? Clutter(kit, holder) : WorkerHutKitBuilder.Piece(kit, holder, Vector3.zero);
                    prop.SetPositionAndRotation(piece.TransformPoint(GuardPostBuilder.Vector(good["position"])),
                        piece.rotation * Quaternion.Euler(GuardPostBuilder.Vector(good["euler"])));
                    prop.localScale = Vector3.one * (float)good["scale"];
                    if (prop.GetComponentInChildren<Renderer>(true) == null)
                    {
                        GameLog.Error(TAG, $"Goods: kit piece '{kit}' not found; an empty '{prop.name}' stands in for it.");
                        continue;
                    }
                    count++;
                }
            }
            return count;
        }

        /// <summary>The game's floor bed: a place to sleep with no solid collider, so it stays out of the bake with the goods.</summary>
        private static Transform Bed(Transform parent)
        {
            var bed = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH), parent);
            bed.name = "FloorBed";
            return bed.transform;
        }

        /// <summary>A camp clutter prefab (straw on the ground): collider-free, with its own cull. An empty object when it is missing.</summary>
        private static Transform Clutter(string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CLUTTER_FOLDER + name + ".prefab");
            if (asset != null) return ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            return holder;
        }
    }
}
