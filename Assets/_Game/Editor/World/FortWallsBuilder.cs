using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Area 1 fort's stone walls: the curtain wall with its wall-walk, the keep, three low towers, the cart
    /// gatehouse, the postern bridge, two stairs, the breach and the underkeep, as one prefab built round the Blender model
    /// (<c>Art/Environment/Fort/models/fort walls</c>). The fort is a set of <b>pieces</b>, each one object under
    /// <c>Pieces</c> with its meshes, walk surfaces, colliders, Not Walkable volumes and lights as children
    /// (<see cref="GuardPostBuilder.BuildPiece"/>): a piece moved or switched off by hand takes all of them along,
    /// and the Hand Edits window keeps the move through a Sites run. The model script writes a parts file that
    /// this builder, <see cref="Area1SitesBuilder"/>, <see cref="Area1BlockoutBuilder"/> and the tests read, so no
    /// size is written twice. The root's frame is the world's, its origin at the plateau's middle on the plateau's
    /// height. Look: <c>Art/Environment/Camp/FORT_WALLS_CONCEPTS.md</c>.
    /// </summary>
    public static class FortWallsBuilder
    {
        private const string TAG = "[FortWallsBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/FortWalls/FortWalls.prefab";
        private const string ART = "Assets/_Game/Art/Environment/Fort/";
        private const string MODEL_FOLDER = ART + "models/fort walls/";
        private const string MODEL_PATH = MODEL_FOLDER + "FortWalls.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "FortWalls.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/fort_ground.json";
        private const string SCRIPT = "build_fort_walls.py";
        private const string TEXTURES = ART + "Textures/";
        internal const string MATERIALS = ART + "Materials/";
        private const string CAVE_TEXTURES = "Assets/_Game/Art/Environment/Cave/Textures/";
        private const string LIT = "Universal Render Pipeline/Lit";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const string LADDER_SKINS = "Assets/_Game/Data/World/Ladders/LadderSkin_";
        internal const string PIECES = "Pieces";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private static readonly string[] MaterialPrefixes = { "M_Camp_", "M_Fort_", InteriorKitBuilder.MATERIAL_PREFIX };

        /// <summary>The model's own materials (Blender name, asset name); the timber and iron are the camp's (Wh_*).</summary>
        internal static readonly (string slot, string asset)[] OwnMaterials =
        {
            ("Ft_Old", "M_Fort_Masonry"), ("Ft_New", "M_Fort_MasonryNew"), ("Ft_Dressed", "M_Fort_Dressed"), ("Ft_DressedNew", "M_Fort_DressedNew"),
            ("Ft_Ancient", "M_Fort_Ancient"), ("Ft_Band", "M_Fort_AncientBand"), ("Ft_Dark", "M_Fort_Dark"),
            ("Ft_Worn", "M_Fort_AncientWorn"),
        };

        // The ground the model is fitted to: the plateau and its rim, world x, z.
        private const float GRID_MIN_X = -8f, GRID_MAX_X = 56f, GRID_MIN_Z = -77f, GRID_MAX_Z = -26f, GRID_STEP = 0.5f;
        private const float SILL_SLOPE = 1.95f;   // two terrain cells: how far a lowered corner pulls the ground down

        // The keep's lit slit, to be judged in Play at 23:00 (FORT_WALLS_CONCEPTS.md -> C7).
        private static readonly Color WindowColor = new Color(1f, 0.66f, 0.36f);
        private static readonly Color WindowGlow = new Color(2.2f, 1.1f, 0.4f, 1f);
        private const float WINDOW_INTENSITY = 1.5f, WINDOW_RANGE = 3f;

        /// <summary>What the parts file says about where the fort stands and which layout lines it replaces.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin.</summary>
            public Vector2 Centre;
            public float BaseWorldY;
            /// <summary>The wall lines the model was built on, by layout id.</summary>
            public Dictionary<string, Vector2[]> Lines;
            /// <summary>The layout line whose palisade the stone wall replaces.</summary>
            public string ReplacedPalisade;
            public Vector2 Tower, CartGate;
            public JObject Anchors;
            /// <summary>Terrain holes over the keep's rooms and the portal's passage: world x, z from, x, z to, and the height the ground inside is sunk to.</summary>
            public JArray Holes;
            /// <summary>The Company's own ground in the keep and under it: world boxes.</summary>
            public (string name, Vector3 centre, Vector3 size)[] Restricted;

            public Vector3 Origin => new Vector3(Centre.x, BaseWorldY, Centre.y);

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
        }

        /// <summary>Reads the fort's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!TryPoint(parts["centre"], out Vector2 centre) || !GuardPostBuilder.IsNumber(parts["baseWorldY"]) || !TryPoint(parts["tower"], out Vector2 tower)
                || !TryPoint(parts["cartGate"], out Vector2 gate))
            {
                problem = "'centre', 'tower' and 'cartGate' must be [x, z], with 'baseWorldY' a number";
                return false;
            }
            if (!(parts["lines"] is JObject lines) || lines.Count == 0 || parts["replacedPalisade"] == null || parts["replacedPalisade"].Type != JTokenType.String
                || lines[(string)parts["replacedPalisade"]] == null)
            {
                problem = "'lines' must hold the wall lines by layout id, 'replacedPalisade' one of those ids";
                return false;
            }
            var read = new Dictionary<string, Vector2[]>();
            foreach (KeyValuePair<string, JToken> line in lines)
            {
                if (!(line.Value is JArray points) || points.Count < 2)
                {
                    problem = $"line '{line.Key}' needs two points or more";
                    return false;
                }
                var list = new Vector2[points.Count];
                for (int i = 0; i < list.Length; i++)
                    if (!TryPoint(points[i], out list[i]))
                    {
                        problem = $"line '{line.Key}': every point must be [x, z]";
                        return false;
                    }
                read[line.Key] = list;
            }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            foreach (KeyValuePair<string, JToken> anchor in anchors)
                if (!(anchor.Value is JArray values) || values.Count == 0 || !GuardPostBuilder.AllNumbers(values))
                {
                    problem = $"anchor '{anchor.Key}' must be numbers";
                    return false;
                }
            if (!GuardPostBuilder.TryReadPieces(parts, out _, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
                if (piece["windows"] != null)
                    foreach (JToken inner in piece["windows"] is JArray list ? list : new JArray(piece["windows"]))
                        if (!(inner is JObject window) || window["name"] == null || !IsVector(window["position"]) || !IsVector(window["out"]) || !IsVector(window["size"]))
                        {
                            problem = $"piece '{piece["name"]}': every window needs name, position, out and size [x, y, z]";
                            return false;
                        }
            if (!TryReadKeep(parts, out JArray holes, out (string, Vector3, Vector3)[] restricted, out problem)) return false;
            facts = new Facts
            {
                Holes = holes, Restricted = restricted,
                Centre = centre, BaseWorldY = (float)parts["baseWorldY"], Lines = read, ReplacedPalisade = (string)parts["replacedPalisade"],
                Tower = tower, CartGate = gate, Anchors = anchors,
            };
            problem = null;
            return true;
        }

        /// <summary>The anchors the place command reads, with how many numbers each holds (the hinges: world x, y, z, yaw).</summary>
        private static readonly (string name, int count)[] KeepAnchors = { ("hingeSouth", 4), ("hingeEast", 4), ("floors", 7), ("portal", 6) };

        /// <summary>What only the keep has: ladders, links over the bank's phantom ground, terrain holes, restricted boxes.</summary>
        private static bool TryReadKeep(JObject parts, out JArray holes, out (string, Vector3, Vector3)[] restricted, out string problem)
        {
            holes = parts["holes"] as JArray;
            restricted = null;
            foreach ((string anchor, int count) in KeepAnchors)
                if (!(parts["anchors"][anchor] is JArray numbers) || numbers.Count != count)
                {
                    problem = $"anchor '{anchor}' must be {count} numbers";
                    return false;
                }
            var ladders = 0;
            foreach (JToken piece in parts["pieces"])
            {
                foreach (string list in new[] { "ladders", "links" })
                    if (piece[list] != null && !(piece[list] is JArray))
                    {
                        problem = $"piece '{piece["name"]}': '{list}' must be a list";
                        return false;
                    }
                ladders += (piece["ladders"] as JArray)?.Count ?? 0;
                foreach (JToken inner in piece["ladders"] as JArray ?? new JArray())
                    if (!(inner is JObject ladder) || !IsText(ladder["name"]) || !IsVector(ladder["position"]) || !GuardPostBuilder.IsNumber(ladder["yaw"])
                        || !GuardPostBuilder.IsNumber(ladder["height"]) || !GuardPostBuilder.IsNumber(ladder["half"]) || !IsText(ladder["skin"]) || (float)ladder["height"] < 1f)
                    {
                        problem = $"piece '{piece["name"]}': every ladder needs name, position [x, y, z], yaw, height (1 m or more), half and skin";
                        return false;
                    }
                foreach (JToken inner in piece["lanterns"])
                    if (inner["allHours"] != null && inner["allHours"].Type != JTokenType.Boolean)
                    {
                        problem = $"piece '{piece["name"]}': a lantern's 'allHours' must be true or false";
                        return false;
                    }
                foreach (JToken inner in piece["links"] as JArray ?? new JArray())
                    if (!(inner is JObject link) || !IsText(link["name"]) || !IsVector(link["start"]) || !IsVector(link["end"]) || !GuardPostBuilder.IsNumber(link["width"]))
                    {
                        problem = $"piece '{piece["name"]}': every link needs name, start, end [x, y, z] and width";
                        return false;
                    }
            }
            if (ladders != KeepAnchors[2].count - 1)
            {
                problem = $"{ladders} ladder(s) for {KeepAnchors[2].count} floors";
                return false;
            }
            if (holes == null || holes.Count == 0)
            {
                problem = "no list 'holes'";
                return false;
            }
            foreach (JToken inner in holes)
                if (!(inner is JArray hole) || hole.Count != 5 || !GuardPostBuilder.AllNumbers(hole) || (float)hole[2] <= (float)hole[0] || (float)hole[3] <= (float)hole[1])
                {
                    problem = "every hole must be [x, z from, x, z to, sunk height], the first corner the smaller";
                    return false;
                }
            if (!(parts["restricted"] is JArray boxes) || boxes.Count == 0)
            {
                problem = "no list 'restricted'";
                return false;
            }
            restricted = new (string, Vector3, Vector3)[boxes.Count];
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!(boxes[i] is JObject box) || !IsText(box["name"]) || !IsVector(box["centre"]) || !IsVector(box["size"]))
                {
                    problem = "every restricted box needs name, centre and size [x, y, z]";
                    return false;
                }
                restricted[i] = ((string)box["name"], GuardPostBuilder.Vector(box["centre"]), GuardPostBuilder.Vector(box["size"]));
            }
            problem = null;
            return true;
        }

        internal static bool IsText(JToken token) => token != null && token.Type == JTokenType.String && ((string)token).Length > 0;

        internal static bool TryPoint(JToken token, out Vector2 point)
        {
            point = default;
            if (!(token is JArray array) || array.Count != 2 || !GuardPostBuilder.AllNumbers(array)) return false;
            point = new Vector2((float)array[0], (float)array[1]);
            return true;
        }

        internal static bool IsVector(JToken token) => token is JArray array && array.Count == 3 && GuardPostBuilder.AllNumbers(array);

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Fort Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// World heights of the terrain over the fort hill on a grid: the model's walls are carried down to it. Run
        /// after sculpting the plateau or its rim, then rerun the model script. Over the keep's holes and at
        /// the archway's sill the place command and the build lowered the ground: there the heights of the last capture stay, or
        /// the walls and the rock plan would follow a pit nobody sees.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no active terrain; nothing written.");
                return false;
            }
            JObject last = GuardPostBuilder.ReadParts(GROUND_PATH);
            List<Rect> kept = LoweredGround();
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(Invariant($"  \"minX\": {GRID_MIN_X}, \"minZ\": {GRID_MIN_Z}, \"step\": {GRID_STEP}, \"columns\": {columns}, \"rows\": {rows},\n"));
            text.Append("  \"heights\": [\n");
            float corner = terrain.transform.position.y;
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float x = GRID_MIN_X + column * GRID_STEP, z = GRID_MIN_Z + row * GRID_STEP;
                    float height = terrain.SampleHeight(new Vector3(x, 0f, z)) + corner;
                    if (kept.Exists(r => r.Contains(new Vector2(x, z))) && last?["heights"] is JArray old && old.Count == rows && old[row] is JArray line && line.Count == columns) height = (float)line[column];
                    text.Append(Invariant($"{height:F3}")).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(GROUND_PATH));
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} × {rows} points). Rerun {SCRIPT}.");
            return true;
        }

        /// <summary>World x, z: the keep's holes, and the archway's sill with the slope down to its lowered corners.</summary>
        private static List<Rect> LoweredGround()
        {
            var ground = new List<Rect>();
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out _)) return ground;
            foreach (JToken hole in facts.Holes)
                ground.Add(Rect.MinMaxRect((float)hole[0], (float)hole[1], (float)hole[2], (float)hole[3]));
            if (facts.Anchors["threshold"] is JArray sill && sill.Count >= 3)
                ground.Add(Rect.MinMaxRect((float)sill[0] - SILL_SLOPE, (float)sill[1] - SILL_SLOPE, (float)facts.Holes[1][2], (float)sill[2] + SILL_SLOPE));
            return ground;
        }

        private static string Invariant(System.FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------------------- materials

        [MenuItem("Tools/World/Build Fort Materials")]
        private static void MaterialsMenu() => BuildMaterials();

        /// <summary>
        /// The fort's own materials under <c>Art/Environment/Fort/Materials</c>, on the textures of
        /// <c>Source~/make_fort_textures.py</c> and the cave's cut stone. A material is made only when missing, so a
        /// hand tune survives; delete one to have it rebuilt. False when a texture is missing (nothing is made then).
        /// </summary>
        internal static bool BuildMaterials()
        {
            Shader lit = Shader.Find(LIT);
            var needed = new[]
            {
                TEXTURES + "T_Fort_Masonry.png", TEXTURES + "T_Fort_Masonry_N.png", TEXTURES + "T_Fort_Dressed.png", TEXTURES + "T_Fort_Dressed_N.png",
                TEXTURES + "T_Fort_Worn.png", TEXTURES + "T_Fort_Worn_N.png",
                CAVE_TEXTURES + "T_Cave_CutStone.png", CAVE_TEXTURES + "T_Cave_CutStone_N.png", CAVE_TEXTURES + "T_Cave_Inscription.png",
            };
            var absent = new List<string>();
            foreach (string path in needed)
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null) absent.Add(path);
            if (lit == null || absent.Count > 0)
            {
                GameLog.Error(TAG, lit == null ? $"shader '{LIT}' not found: no material made." : $"Missing: {string.Join(", ", absent)} (run make_fort_textures.py); no material made.");
                return false;
            }
            SetNormalMap(TEXTURES + "T_Fort_Masonry_N.png");
            SetNormalMap(TEXTURES + "T_Fort_Dressed_N.png");
            SetNormalMap(TEXTURES + "T_Fort_Worn_N.png");
            if (!AssetDatabase.IsValidFolder(MATERIALS.TrimEnd('/')))
            {
                Directory.CreateDirectory(MATERIALS);
                AssetDatabase.Refresh();
            }
            int made = 0;
            void Make(string name, Color colour, string map, string normal, float smoothness, float normalScale)
            {
                string path = MATERIALS + name + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
                var material = new Material(lit) { name = name };
                material.SetColor("_BaseColor", colour);
                if (map != null) material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(map));
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                    material.SetFloat("_BumpScale", normalScale);
                    material.EnableKeyword("_NORMALMAP");
                }
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(material, path);
                made++;
            }
            // The masonry texture is a neutral grey: the tint alone tells the older stone from the newer (C1 / C4).
            Make("M_Fort_Masonry", new Color(0.74f, 0.76f, 0.76f), TEXTURES + "T_Fort_Masonry.png", TEXTURES + "T_Fort_Masonry_N.png", 0.12f, 1.2f);
            Make("M_Fort_MasonryNew", new Color(1.0f, 0.93f, 0.8f), TEXTURES + "T_Fort_Masonry.png", TEXTURES + "T_Fort_Masonry_N.png", 0.1f, 1.0f);
            Make("M_Fort_Dressed", new Color(0.7f, 0.72f, 0.72f), TEXTURES + "T_Fort_Dressed.png", TEXTURES + "T_Fort_Dressed_N.png", 0.12f, 1.0f);
            Make("M_Fort_DressedNew", new Color(1.0f, 0.94f, 0.82f), TEXTURES + "T_Fort_Dressed.png", TEXTURES + "T_Fort_Dressed_N.png", 0.1f, 1.0f);
            Make("M_Fort_Ancient", new Color(0.44f, 0.47f, 0.52f), CAVE_TEXTURES + "T_Cave_CutStone.png", CAVE_TEXTURES + "T_Cave_CutStone_N.png", 0.25f, 0.6f);
            Make("M_Fort_AncientBand", new Color(0.6f, 0.65f, 0.73f), CAVE_TEXTURES + "T_Cave_Inscription.png", CAVE_TEXTURES + "T_Cave_CutStone_N.png", 0.2f, 0.6f);
            Make("M_Fort_AncientWorn", new Color(0.6f, 0.63f, 0.66f), TEXTURES + "T_Fort_Worn.png", TEXTURES + "T_Fort_Worn_N.png", 0.18f, 1.0f);   // the keep's podium and the underkeep
            Make("M_Fort_Dark", new Color(0.03f, 0.03f, 0.035f), null, null, 0.05f, 1f);
            AssetDatabase.SaveAssets();
            if (made > 0) GameLog.Info(TAG, $"{made} fort material(s) made under {MATERIALS}; existing ones left as they are.");
            return true;
        }

        private static void SetNormalMap(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType == TextureImporterType.NormalMap) return;
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Fort Walls Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, texture or material, a model
        /// object the parts file names, a malformed parts file or a material that is not a camp or fort material
        /// stops before saving, so the prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!BuildMaterials())
            {
                GameLog.Error(TAG, $"{PREFAB_PATH} left as it was.");
                return null;
            }
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                GuardPostBuilder.Remap(MODEL_PATH);
                RemapOwn();
                SiteInteriors.RemapInside(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            if (ladderConfig == null) absent.Add(LADDER_CONFIG);
            if (ladderEvent == null) absent.Add(LADDER_EVENT);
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
            var skins = new Dictionary<string, LadderSkinSO>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken ladder in piece["ladders"] as JArray ?? new JArray())
                {
                    var name = (string)ladder["skin"];
                    if (!skins.ContainsKey(name)) skins[name] = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LADDER_SKINS + name + ".asset");
                    if (skins[name] != null) continue;
                    GameLog.Error(TAG, $"Missing: {LADDER_SKINS}{name}.asset; {PREFAB_PATH} left as it was.");
                    return null;
                }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(source.transform, parts)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    if (piece["windows"] is JArray windows)
                        foreach (JToken window in windows) BuildWindow(pieces.Find((string)piece["name"]), (JObject)window, dayNight, glow);
                    Transform built = pieces.Find((string)piece["name"]);
                    foreach (JToken ladder in piece["ladders"] as JArray ?? new JArray())
                        CampGatesBuilder.BuildLadder(built, (JObject)ladder, ladderConfig, ladderEvent, skins[(string)ladder["skin"]]);
                    foreach (JToken link in piece["links"] as JArray ?? new JArray()) BuildLink(built, (JObject)link);
                    foreach (JToken point in piece["lanterns"])
                        if ((bool?)point["allHours"] == true) ShortMeasureBuilder.LightCellar(built.Find((string)point["name"]));
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                FireEffectBuilder.Dress(root, PREFAB_PATH);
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

        /// <summary>A bake sees the terrain without its holes: agents cross the bank's old surface on this link.</summary>
        internal static void BuildLink(Transform piece, JObject entry)
        {
            var holder = new GameObject((string)entry["name"]);
            holder.transform.SetParent(piece, false);
            var link = holder.AddComponent<Unity.AI.Navigation.NavMeshLink>();
            link.startPoint = GuardPostBuilder.Vector(entry["start"]);
            link.endPoint = GuardPostBuilder.Vector(entry["end"]);
            link.width = (float)entry["width"];
            link.bidirectional = true;
            link.autoUpdate = false;
        }

        /// <summary>The model's own slots (Ft_*) point at the fort's materials.</summary>
        private static void RemapOwn()
        {
            if (!(AssetImporter.GetAtPath(MODEL_PATH) is ModelImporter importer)) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            bool changed = false;
            foreach ((string slot, string asset) in OwnMaterials)
            {
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + asset + ".mat");
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (wanted == null || (have.TryGetValue(key, out Object current) && current == wanted)) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp or fort materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts)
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
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && System.Array.Exists(MaterialPrefixes, prefix => material.name.StartsWith(prefix, System.StringComparison.Ordinal))) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_*, M_Fort_* or M_Int_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        /// <summary>A lit slit: a glow quad just proud of the wall and a weak light, both switched on at dusk.</summary>
        private static void BuildWindow(Transform piece, JObject window, DayNightConfigSO dayNight, Material glowMaterial)
        {
            Vector3 outward = GuardPostBuilder.Vector(window["out"]).normalized, size = GuardPostBuilder.Vector(window["size"]);
            var holder = new GameObject((string)window["name"]);
            holder.transform.SetParent(piece, false);
            holder.transform.localPosition = GuardPostBuilder.Vector(window["position"]);
            holder.transform.localRotation = Quaternion.LookRotation(-outward, Vector3.up);   // a quad shows on its -z side
            holder.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glow";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(holder.transform, false);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var glow = quad.GetComponent<MeshRenderer>();
            glow.sharedMaterial = glowMaterial;
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            glow.enabled = false;   // lit by ClockNightLight

            var lightHolder = new GameObject("Light");
            lightHolder.transform.SetParent(holder.transform, false);
            lightHolder.transform.localPosition = new Vector3(0f, 0f, -0.3f);
            var light = lightHolder.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = WindowColor;
            light.intensity = WINDOW_INTENSITY;
            light.range = WINDOW_RANGE;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var so = new SerializedObject(holder.AddComponent<ClockNightLight>());
            so.FindProperty("_config").objectReferenceValue = dayNight;
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_billboard").objectReferenceValue = null;
            so.FindProperty("_glowColor").colorValue = WindowGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated fort can stand on the layout as it is: the prefab exists, the parts file reads, and
        /// every point of the layout's wall lines, the tower and the cart gate is where the model was built for.
        /// False, with what is wrong, otherwise (Sites then builds the graybox fort and Camp Edge the hill palisade).
        /// </summary>
        internal static bool CanSeat(Dictionary<string, JObject> features, out Facts facts, out string problem)
        {
            facts = default;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Fort Walls Prefab)";
                return false;
            }
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out facts, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            return MatchesLayout(facts, features, out problem);
        }

        /// <summary>Pure: the layout's fort lines, tower and cart gate against the model's.</summary>
        public static bool MatchesLayout(Facts facts, Dictionary<string, JObject> features, out string problem)
        {
            foreach (KeyValuePair<string, Vector2[]> line in facts.Lines)
            {
                if (!features.TryGetValue(line.Key, out JObject feature) || !(feature["points"] is JArray))
                {
                    problem = $"the layout has no line '{line.Key}'";
                    return false;
                }
                foreach (Vector2 point in Area1BlockoutBuilder.Points(feature))
                {
                    bool found = false;
                    foreach (Vector2 built in line.Value) found |= Vector2.Distance(point, built) <= POSE_TOLERANCE;
                    if (found) continue;
                    problem = $"the layout's '{line.Key}' has a point at {point} the model was not built on: rerun {SCRIPT} (it reads the layout) and rebuild the prefab, or move the layout back";
                    return false;
                }
            }
            foreach ((string id, Vector2 built) in new[] { ("fort-tower", facts.Tower), ("fort-cart-gate", facts.CartGate) })
            {
                if (features.TryGetValue(id, out JObject feature) && Vector2.Distance(Area1BlockoutBuilder.Position(feature), built) <= POSE_TOLERANCE) continue;
                problem = $"the layout's '{id}' is not at {built}, where the model was built: rerun {SCRIPT} and rebuild the prefab, or move the layout back";
                return false;
            }
            problem = null;
            return true;
        }

        /// <summary>
        /// Stands a prefab instance where the model was built for. Called again after the saved hand edits are
        /// applied: the root's pose comes from the parts file (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, Facts facts) => root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
    }
}
