using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.AI;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Short Measure, the camp's tavern: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/short measure</c>) and the command that settles what the scene owns in it. The prefab is
    /// a set of <b>pieces</b>, each one object under <c>Pieces</c>: <c>House</c> (both joined houses with their stairs, gallery,
    /// bar, hearths and lean-tos), <c>Cellar</c> (in a terrain hole, so these two never move) and the furniture, one piece each.
    /// A piece moved by hand takes its meshes and colliders along, and the Hand Edits window keeps the move through a Sites
    /// run. <see cref="Area1SitesBuilder"/> seats it as the root <c>ShortMeasure</c>, its origin at the layout's
    /// <c>short-measure</c> on world y 0, not turned. Its south and west walls close the garrison's ring. Look:
    /// <c>Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md</c>.
    /// </summary>
    public static class ShortMeasureBuilder
    {
        private const string TAG = "[ShortMeasureBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/ShortMeasure/ShortMeasure.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/short measure/";
        private const string MODEL_PATH = MODEL_FOLDER + "ShortMeasure.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "ShortMeasure.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/short_measure_ground.json";
        private const string SCRIPT = "build_short_measure.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        internal const string ROOT = "ShortMeasure";
        internal const string PIECES = "Pieces";
        internal const string HOUSE = "House", CELLAR = "Cellar";
        internal const string CELLAR_LANTERN = "CellarLantern";
        /// <summary>The pieces the place command reads: the scene must hold them, switched on, where the model has them.</summary>
        private static readonly string[] Needed = { HOUSE, CELLAR };
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private const float SINK = 0.5f;                                                 // m under the cellar's floor

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = -36f, GRID_MAX_X = -4f, GRID_MIN_Z = -36f, GRID_MAX_Z = -8f, GRID_STEP = 0.5f;

        private static readonly Color Lantern = new Color(1f, 0.6f, 0.29f), Candle = new Color(1f, 0.6f, 0.32f);

        /// <summary>The lamps, to be judged in Play at 23:00: each lights a few metres and no more. The candles upstairs stand on a dish of the goods.</summary>
        private static readonly (string piece, string name, Color color, float intensity, float range)[] Lights =
        {
            (HOUSE, "HallLantern", Lantern, 14f, 12f), (HOUSE, "GuardsLantern", Lantern, 3.5f, 6f), (HOUSE, "StoreLantern", Lantern, 2.5f, 5f), (HOUSE, "CaskLantern", Lantern, 2.5f, 5f), (HOUSE, "DoorLantern", Lantern, 6f, 7f),
            (HOUSE, "KitchenLantern", Lantern, 6f, 7f), (HOUSE, "GalleryCandle", Candle, 2.5f, 5f), (CELLAR, CELLAR_LANTERN, Lantern, 3.5f, 6f),
            ("Room_1", "Room1Candle", Candle, 3f, 6f), ("Room_2", "Room2Candle", Candle, 3f, 6f), ("Room_3", "Room3Candle", Candle, 3f, 6f),
            ("Dormitory", "DormitoryCandle", Candle, 3.5f, 7f), ("KeeperRoom", "KeeperCandle", Candle, 4f, 7f), ("KitchenTable", "KitchenCandle", Candle, 3f, 7f),
        };

        /// <summary>The two hearths (the kitchen's oven is a cooking station of the scene, with its own fire): worked up in these hours, banked to embers the rest of the day. A night light would leave the room dark until dusk. <c>faces</c>: the way its mouth opens along z.</summary>
        internal static readonly (string name, float start, float end, float intensity, float range, float faces)[] Hearths =
        {
            ("HallHearthFire", 9f, 23.9f, 14f, 11f, 1f), ("GuardsHearthFire", 9f, 23.9f, 7f, 7f, -1f),
        };

        /// <summary>The slots the warehouse's materials don't cover, or that this model uses for something else (its earth is charcoal, its cloth sackcloth).</summary>
        internal static readonly (string slot, string material)[] Slots = SiteInteriors.WithInside(
            ("Wh_Earth", MATERIALS + "M_Camp_Charcoal.mat"), ("Wh_Tarp", MATERIALS + "M_Camp_SackCloth.mat"),
            ("Ga_Log", MATERIALS + "M_Camp_PalisadeLog.mat"), ("Ga_LogTip", MATERIALS + "M_Camp_NewLog.mat"), ("Ga_Straw", MATERIALS + "M_Camp_StrawPale.mat"),
            ("Ga_Canvas", MATERIALS + "M_Camp_Tarp.mat"), ("Ga_Linen", MATERIALS + "M_Camp_Linen.mat"),
            ("Sm_Wool", MATERIALS + "M_Camp_WoolBlanket.mat"), ("Sm_Clay", MATERIALS + "M_Camp_Clay.mat"), ("Sm_Earth", MATERIALS + "M_Camp_Earth.mat"));

        /// <summary>
        /// Points are x, y, z, yaw; rooms and doorways x, x, y, y, z, z: all in the frame of <c>House</c>, but the last four, in
        /// <c>Cellar</c>'s. The two frames stand at the same place. <c>feature</c> is world x, z.
        /// </summary>
        private static readonly (string name, int count)[] Anchors =
        {
            ("roomHall", 6), ("roomGuards", 6), ("roomKitchen", 6), ("roomStore", 6), ("roomCasks", 6), ("roomKeeper", 6), ("roomDormitory", 6), ("room1", 6), ("room2", 6), ("room3", 6),
            ("doorMain", 6), ("doorAlley", 6), ("doorYard", 6), ("doorGuards", 6), ("doorCasks", 6), ("doorStore", 6), ("doorService", 6), ("doorDormitory", 6), ("doorBalcony", 6), ("yardWindow", 6),
            ("doorKeeper", 6), ("doorRoom1", 6), ("doorRoom2", 6), ("doorRoom3", 6), ("hingeKeeper", 4), ("hingeRoom1", 4), ("hingeRoom2", 4), ("hingeRoom3", 4),
            ("stairFoot", 4), ("stairTop", 4), ("serviceFoot", 4), ("serviceTop", 4), ("cellarTop", 4), ("barkeep", 4), ("roadSpot", 4), ("feature", 2),
            ("cellarFoot", 4), ("roomCellar", 6), ("hatchShaft", 6), ("ladderTop", 4),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string SEATED = "/Area1_Blockout/" + ROOT;
        private const string TERRAIN = "/Terrain_StartingArea";
        private const string AREAS = "/RestrictedAreas";
        private const string CAMP = "/Camp";
        internal const string DOORS = "ShortMeasure";                                    // under /Camp: the four doors and the user's own props
        private const string HARL_SPOT = "/NpcRoutineSpots/Spot_RacketGuard_Night";
        internal const string HOUSE_AREA = "RA_ShortMeasure";
        internal const string GUARDS_AREA = "RA_ShortMeasureGuards";
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        private const string MEMBER = "Assets/_Game/Data/Facts/Factions/FactionMemberFact_Company.asset";
        private const float DOOR_SCALE_Y = 1.06f;                                        // the leaf is 2.01 m high, the doorways 2.15

        /// <summary>The game's own doors upstairs, unlocked: the object, its hinge and its save id.</summary>
        internal static readonly (string name, string anchor, string saveId)[] Doors =
        {
            ("Door_Keeper", "hingeKeeper", "area1-short-measure-door-keeper"), ("Door_Room1", "hingeRoom1", "area1-short-measure-door-room1"),
            ("Door_Room2", "hingeRoom2", "area1-short-measure-door-room2"), ("Door_Room3", "hingeRoom3", "area1-short-measure-door-room3"),
        };

        /// <summary>The user's food rack, which stood where the ration store is. Moved only from where it stood, so a later move by hand stays.</summary>
        private static readonly (string path, Vector2 from, Vector2 by) Rack = ("/Outskirts/SouthWestCamp/SM_FoodStorage_01a", new Vector2(-24.2f, -27.9f), new Vector2(0f, -1.7f));

        /// <summary>One trigger box of a restricted area, in the frame of a piece.</summary>
        public struct AreaBox
        {
            public string Area, Name, Piece;
            /// <summary>x, x, y, y, z, z.</summary>
            public float[] Box;

            public Vector3 Centre => new Vector3((Box[0] + Box[1]) * 0.5f, (Box[2] + Box[3]) * 0.5f, (Box[4] + Box[5]) * 0.5f);
            public Vector3 Size => new Vector3(Box[1] - Box[0], Box[3] - Box[2], Box[5] - Box[4]);
        }

        /// <summary>What the parts file says about where the tavern stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin: the layout's <c>short-measure</c>.</summary>
            public Vector2 Centre;
            /// <summary>World y of the ground floor.</summary>
            public float Floor;
            public JObject Anchors;
            /// <summary>World rectangles (min x, min z, max x, max z) the cellar opens in the terrain, on its hole cells.</summary>
            public JArray Holes;
            public AreaBox[] Restricted;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);
            public float[] Anchor(string name) => Numbers(Anchors[name]);
        }

        private static float[] Numbers(JToken list)
        {
            var array = (JArray)list;
            var values = new float[array.Count];
            for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
            return values;
        }

        private static bool IsNumbers(JToken token, int count) => token is JArray array && array.Count == count && GuardPostBuilder.AllNumbers(array);

        private static bool IsBox(float[] b) => b[1] > b[0] && b[3] > b[2] && b[5] > b[4];

        /// <summary>Reads the facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!IsNumbers(parts["centre"], 2) || !GuardPostBuilder.IsNumber(parts["floor"]))
            {
                problem = "'centre' must be [x, z] and 'floor' a height";
                return false;
            }
            if (!(parts["holes"] is JArray holes) || holes.Count == 0)
            {
                problem = "no list 'holes'";
                return false;
            }
            foreach (JToken hole in holes)
                if (!IsNumbers(hole, 4) || (float)hole[2] <= (float)hole[0] || (float)hole[3] <= (float)hole[1])
                {
                    problem = "every 'holes' entry must be [min x, min z, max x, max z]";
                    return false;
                }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            foreach ((string name, int count) in Anchors)
            {
                if (!IsNumbers(anchors[name], count))
                {
                    problem = $"anchor '{name}' must be {count} numbers";
                    return false;
                }
                if (count != 6 || IsBox(Numbers(anchors[name]))) continue;
                problem = $"anchor '{name}' must run from low to high on each axis";
                return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            foreach (string needed in Needed)
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            var lights = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
            {
                if (!(piece["ladders"] is JArray ladders) || !(piece["lamps"] is JArray lamps))
                {
                    problem = $"piece '{piece["name"]}' needs the lists 'ladders' and 'lamps'";
                    return false;
                }
                foreach (JToken ladder in ladders)
                {
                    if (ladder is JObject && HasPart(piece, ladder["mesh"]) && ladder["name"]?.Type == JTokenType.String && IsNumbers(ladder["position"], 3)
                        && GuardPostBuilder.IsNumber(ladder["yaw"]) && GuardPostBuilder.IsNumber(ladder["height"]) && GuardPostBuilder.IsNumber(ladder["half"])
                        && (float)ladder["height"] >= 1f && (float)ladder["half"] > 0f) continue;
                    problem = $"piece '{piece["name"]}': a ladder needs name, one of the piece's meshes, position, yaw, height and half";
                    return false;
                }
                foreach (JToken lamp in lamps)
                {
                    if (lamp is JObject && lamp["name"]?.Type == JTokenType.String && IsNumbers(lamp["position"], 3) && IsNumbers(lamp["out"], 3))
                    {
                        lights.Add((string)piece["name"] + "/" + (string)lamp["name"]);
                        continue;
                    }
                    problem = $"piece '{piece["name"]}': a lamp needs name, position and out [x, y, z]";
                    return false;
                }
                foreach (JToken light in piece["lights"]) lights.Add((string)piece["name"] + "/" + (string)light["name"]);
            }
            var wanted = new List<string>();
            foreach ((string piece, string name, Color _, float _, float _) in Lights) wanted.Add(piece + "/" + name);
            foreach ((string name, float _, float _, float _, float _, float _) in Hearths) wanted.Add(HOUSE + "/" + name);
            foreach (string needed in wanted)
                if (!lights.Contains(needed))
                {
                    problem = $"no light or lamp '{needed}'";
                    return false;
                }
            if (!TryReadRestricted(parts, seen, out AreaBox[] restricted, out problem)) return false;
            facts = new Facts
            {
                Centre = new Vector2((float)parts["centre"][0], (float)parts["centre"][1]), Floor = (float)parts["floor"], Anchors = anchors, Holes = holes, Restricted = restricted,
            };
            problem = null;
            return true;
        }

        private static bool TryReadRestricted(JObject parts, HashSet<string> pieces, out AreaBox[] boxes, out string problem)
        {
            boxes = null;
            if (!(parts["restricted"] is JArray list))
            {
                problem = "no list 'restricted'";
                return false;
            }
            var read = new List<AreaBox>();
            var names = new HashSet<string>();
            var areas = new HashSet<string>();
            foreach (JToken token in list)
            {
                if (!(token is JObject entry) || !IsNumbers(entry["box"], 6) || !IsBox(Numbers(entry["box"])) || entry["piece"]?.Type != JTokenType.String
                    || entry["name"]?.Type != JTokenType.String || entry["area"]?.Type != JTokenType.String)
                {
                    problem = "every 'restricted' entry needs area, name, piece and box [x, x, y, y, z, z], low to high";
                    return false;
                }
                var box = new AreaBox { Area = (string)entry["area"], Name = (string)entry["name"], Piece = (string)entry["piece"], Box = Numbers(entry["box"]) };
                if (!pieces.Contains(box.Piece))
                {
                    problem = $"restricted box '{box.Name}': no piece '{box.Piece}'";
                    return false;
                }
                if ((box.Area != HOUSE_AREA && box.Area != GUARDS_AREA) || !names.Add(box.Name))
                {
                    problem = $"restricted box '{box.Name}' must have a name of its own and the area {HOUSE_AREA} or {GUARDS_AREA}";
                    return false;
                }
                areas.Add(box.Area);
                read.Add(box);
            }
            foreach (string area in new[] { HOUSE_AREA, GUARDS_AREA })
                if (!areas.Contains(area))
                {
                    problem = $"no 'restricted' box for {area}";
                    return false;
                }
            boxes = read.ToArray();
            problem = null;
            return true;
        }

        private static bool HasPart(JToken piece, JToken mesh)
        {
            if (mesh?.Type != JTokenType.String) return false;
            foreach (JToken entry in piece["meshes"])
                if ((string)entry["part"] == (string)mesh) return true;
            return false;
        }

        /// <summary>
        /// Whether a piece (the prefab's or the scene's) was built from these parts: its floors are where they say. A parts
        /// file newer than the prefab would hang doors in walls that are not there. In the prefab (<paramref name="isPrefab"/>)
        /// every piece also stands where they say, with their colliders and its meshes. In the scene a piece may be moved or
        /// deleted by hand; only the two the command reads must be there.
        /// </summary>
        private static bool BuiltFrom(Transform pieces, JObject parts, bool isPrefab, out string stale)
        {
            stale = null;
            foreach (JToken piece in parts["pieces"])
            {
                stale = (string)piece["name"];
                Transform holder = pieces.Find(stale);
                if (holder == null)
                {
                    if (isPrefab || System.Array.IndexOf(Needed, stale) >= 0) return false;
                    continue;
                }
                if (isPrefab && !SamePiece(holder, piece)) return false;
                foreach (JToken walk in piece["walk"])
                {
                    Transform floor = holder.Find((string)walk["name"]);
                    if (floor == null || Vector3.Distance(floor.localPosition, GuardPostBuilder.Vector(walk["centre"])) > 0.01f
                        || Vector3.Distance(floor.localScale, GuardPostBuilder.Vector(walk["size"])) > 0.01f) return false;
                }
            }
            return true;
        }

        private static bool SamePiece(Transform holder, JToken piece)
        {
            if (Vector3.Distance(holder.localPosition, GuardPostBuilder.Vector(piece["position"])) > 0.01f
                || Quaternion.Angle(holder.localRotation, Quaternion.Euler(0f, (float)piece["yaw"], 0f)) > 0.1f) return false;
            foreach (JToken mesh in piece["meshes"])
            {
                Transform part = holder.Find((string)mesh["part"]);
                if (part == null || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return false;
            }
            var boxes = (JArray)piece["colliders"];
            Transform colliders = holder.Find(GuardPostBuilder.COLLIDERS);
            if ((colliders == null ? 0 : colliders.childCount) != boxes.Count) return false;
            for (int i = 0; i < boxes.Count; i++)
                if (Vector3.Distance(colliders.GetChild(i).localPosition, GuardPostBuilder.Vector(boxes[i]["centre"])) > 0.01f
                    || !colliders.GetChild(i).TryGetComponent(out BoxCollider box) || Vector3.Distance(box.size, GuardPostBuilder.Vector(boxes[i]["size"])) > 0.01f) return false;
            return true;
        }

        // ---------------------------------------------------------------------------------- ground

        [MenuItem("Tools/World/Capture Short Measure Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// Writes the terrain's heights round the plot for the Blender script, which fits the sills, steps, posts and the
        /// hatch's ladder to them. Needed again only after the ground under the tavern changed.
        /// </summary>
        internal static bool CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no Area1_Blockout; nothing written.");
                return false;
            }
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(string.Format(CultureInfo.InvariantCulture, "  \"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {4},\n",
                GRID_MIN_X, GRID_MIN_Z, GRID_STEP, columns, rows));
            text.Append("  \"heights\": [\n");
            float y = terrain.transform.position.y;
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    float height = terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + y;
                    text.Append(height.ToString("F3", CultureInfo.InvariantCulture)).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Short Measure Prefab.");
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Short Measure Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file names, a
        /// malformed parts file or a material that is not a camp material stops before saving, so the prefab (and the scene
        /// instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (Busy()) return null;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            string problem = "missing or not readable";
            if (parts == null || !TryRead(parts, out _, out problem))   // before the import: the prefab uses the model's meshes
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                Remap();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var ladderSkin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.HUT_SKIN);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (ladderConfig == null) absent.Add(LADDER_CONFIG);
            if (ladderEvent == null) absent.Add(LADDER_EVENT);
            if (ladderSkin == null || ladderSkin.Stringer.material == null || ladderSkin.Rung.material == null) absent.Add(LadderVisualBuilder.HUT_SKIN + " (with both its materials)");
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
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
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken ladder in piece["ladders"]) CampGatesBuilder.BuildLadder(holder, (JObject)ladder, ladderConfig, ladderEvent, ladderSkin);
                    foreach (JToken lamp in piece["lamps"]) GuardPostBuilder.BuildLamp(holder, (JObject)lamp, dayNight, glow);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (Light light in pieces.GetComponentsInChildren<Light>(true))
                    foreach ((string _, string name, Color color, float intensity, float range) in Lights)
                        if (light.transform.parent.name == name)
                        {
                            light.color = color;
                            light.intensity = intensity;
                            light.range = range;
                        }
                foreach ((string name, float start, float end, float intensity, float range, float faces) in Hearths)
                    BuildHearth(pieces.Find(HOUSE + "/" + name), start, end, intensity, range, faces, glow);
                LightCellar(pieces.Find(CELLAR + "/" + CELLAR_LANTERN));

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits(SEATED);
                FireEffectBuilder.Dress(root, PREFAB_PATH);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) FightPitBuilder.Restore(edits, SEATED);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null) return false;
            GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
            return true;
        }

        /// <summary>A hearth's night light becomes a fire worked up in the tavern's hours and banked to embers after them. TryRead made sure the holder is there.</summary>
        private static void BuildHearth(Transform holder, float start, float end, float intensity, float range, float faces, Material glowMaterial)
        {
            Object.DestroyImmediate(holder.GetComponent<ClockNightLight>());
            var light = holder.GetComponentInChildren<Light>(true);
            light.range = range;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glow";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(holder, false);
            quad.transform.localPosition = new Vector3(0f, -0.29f, -0.1f * faces);   // among the coals: the logs stand out of it
            quad.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -1f, -0.45f * faces));   // a quad shows its back to its forward
            quad.transform.localScale = new Vector3(0.62f, 0.34f, 1f);
            var glow = quad.GetComponent<MeshRenderer>();
            glow.sharedMaterial = glowMaterial;
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            glow.enabled = false;   // lit by ClockHearth; a disabled renderer also stays out of the bake

            var so = new SerializedObject(holder.gameObject.AddComponent<ClockHearth>());
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_glow").objectReferenceValue = glow;
            so.FindProperty("_fireGlow").colorValue = new Color(2.2f, 0.85f, 0.25f, 1f);
            so.FindProperty("_emberGlow").colorValue = new Color(0.8f, 0.2f, 0.05f, 1f);
            so.FindProperty("_startHour").floatValue = start;
            so.FindProperty("_endHour").floatValue = end;
            so.FindProperty("_fireColor").colorValue = new Color(1f, 0.6f, 0.32f);
            so.FindProperty("_fireIntensity").floatValue = intensity;
            so.FindProperty("_emberColor").colorValue = new Color(1f, 0.38f, 0.14f);
            so.FindProperty("_emberIntensity").floatValue = intensity * 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The cellar's lantern burns at all hours: a room under the ground has no day.</summary>
        internal static void LightCellar(Transform lantern)
        {
            Object.DestroyImmediate(lantern.GetComponent<ClockNightLight>());
            foreach (Light light in lantern.GetComponentsInChildren<Light>(true)) light.enabled = true;
            Transform glow = lantern.Find("Glow");   // a flat card that only reads when turned to the camera: left out
            if (glow != null) Object.DestroyImmediate(glow.gameObject);
        }

        /// <summary>The library's slots (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/>, which also names the garrison's (Ga_*) and this model's own (Sm_*).</summary>
        private static void Remap()
        {
            var source = AssetImporter.GetAtPath(REMAP_SOURCE) as ModelImporter;
            var target = AssetImporter.GetAtPath(MODEL_PATH) as ModelImporter;
            if (source == null || target == null) return;
            var wanted = new Dictionary<string, Object>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
                if (pair.Key.type == typeof(Material) && pair.Value != null) wanted[pair.Key.name] = pair.Value;
            foreach ((string slot, string material) in Slots)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Material>(material);
                if (asset != null) wanted[slot] = asset;
            }
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = target.GetExternalObjectMap();
            bool changed = false;
            foreach (KeyValuePair<string, Object> pair in wanted)
            {
                var slot = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                if (have.TryGetValue(slot, out Object current) && current == pair.Value) continue;
                target.AddRemap(slot, pair.Value);
                changed = true;
            }
            if (changed) target.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp materials. Checked before anything is built.</summary>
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
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab; Tools/World/Build Interior Kit makes the M_Int_ ones).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ---------------------------------------------------------------------------- terrain holes

        /// <summary>
        /// Opens the cellar's holes in a holes array a terrain run is about to write (the source asset has none of them).
        /// False, with nothing changed, when the parts file is missing or malformed: the cellar is then under solid ground
        /// until the place command runs again.
        /// </summary>
        public static bool CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return false;
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem}; the Short Measure's cellar holes are not cut (the cellar is under solid ground until Tools/World/Place Area 1 Short Measure runs).");
                return false;
            }
            foreach (JToken hole in facts.Holes)
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, terrainMin, size, holes.GetLength(0));
                for (int z = cells.yMin; z < cells.yMax; z++)
                    for (int x = cells.xMin; x < cells.xMax; x++)
                        holes[z, x] = false;
            }
            return true;
        }

        /// <summary>The script cuts whole hole cells of the terrain it was written for. False when the scene's terrain has others.</summary>
        internal static bool HolesFit(Terrain terrain, Facts facts, out string problem)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            float cell = data.size.x / data.holesResolution;
            foreach (JToken hole in facts.Holes)
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                if (cells.width > 0 && cells.height > 0 && Mathf.Approximately(data.size.x, data.size.z)
                    && Mathf.Abs(corner.x + cells.xMin * cell - (float)hole[0]) < POSE_TOLERANCE && Mathf.Abs(corner.z + cells.yMin * cell - (float)hole[1]) < POSE_TOLERANCE
                    && Mathf.Abs(corner.x + cells.xMax * cell - (float)hole[2]) < POSE_TOLERANCE && Mathf.Abs(corner.z + cells.yMax * cell - (float)hole[3]) < POSE_TOLERANCE) continue;
                problem = $"the cellar's hole {hole.ToString(Newtonsoft.Json.Formatting.None)} does not fall on this terrain's hole cells ({cell:F4} m from {corner.x}, {corner.z}): run {SCRIPT} for this terrain";
                return false;
            }
            problem = null;
            return true;
        }

        /// <summary>
        /// Opens the holes and sinks every terrain corner that touches only hole cells under the cellar's floor
        /// (<see cref="SINK"/>). A NavMesh bake collects the terrain without its holes: left as it was, the old ground would be a
        /// ceiling across the cellar's stair. Nothing drawn or solid changes; it is a height edit, so capture the sculpt after.
        /// </summary>
        private static (int opened, int sunk) CutSceneHoles(Terrain terrain, Facts facts)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            int opened = 0, sunk = 0;
            var cells = new HashSet<Vector2Int>();
            foreach (JToken hole in facts.Holes)
            {
                RectInt rect = GangCornerBuilder.HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                foreach (Vector2Int cell in rect.allPositionsWithin) cells.Add(cell);
                bool[,] have = data.GetHoles(rect.xMin, rect.yMin, rect.width, rect.height);
                foreach (bool solid in have)
                    if (solid) opened++;
                if (opened > 0) data.SetHoles(rect.xMin, rect.yMin, new bool[rect.height, rect.width]);   // all false: open
            }
            float low = Mathf.Clamp01((facts.Floor + facts.Anchor("roomCellar")[2] - SINK - corner.y) / data.size.y);
            foreach (Vector2Int cell in cells)   // each inner corner is the low corner of one cell
            {
                if (!WretchesShelvesBuilder.IsInner(cells, cell.x, cell.y) || Mathf.Abs(data.GetHeight(cell.x, cell.y) / data.size.y - low) < 1e-4f) continue;
                data.SetHeights(cell.x, cell.y, new[,] { { low } });
                sunk++;
            }
            if (opened > 0 || sunk > 0) EditorUtility.SetDirty(data);
            return (opened, sunk);
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated tavern can stand for the layout's <c>short-measure</c>: the prefab exists with what it was built
        /// from, the parts file reads, and the layout has the place the model was built for. False, with what is wrong,
        /// otherwise (the tool then builds the graybox alehouse).
        /// </summary>
        public static bool CanSeat(Vector2 at, out Facts facts, out string problem)
        {
            facts = default;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Short Measure Prefab)";
                return false;
            }
            // The prefab outlives what it was built from: without the model or a material it would stand as
            // colliders with nothing drawn.
            var absent = new List<string>();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH) == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            foreach ((string _, string material) in Slots)
                if (AssetDatabase.LoadAssetAtPath<Material>(material) == null) absent.Add(material);
            if (absent.Count > 0)
            {
                problem = $"missing: {string.Join(", ", absent)}";
                return false;
            }
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            Transform pieces = prefab.transform.Find(PIECES);
            if (pieces == null || !BuiltFrom(pieces, parts, true, out _))
            {
                problem = $"{PREFAB_PATH} was not built from {PARTS_PATH} (run Tools/World/Build Short Measure Prefab)";
                return false;
            }
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.Exists(renderer.sharedMaterials, m => m == null))
                {
                    problem = $"{PREFAB_PATH}: '{renderer.name}' has lost a material";
                    return false;
                }
            if (Vector2.Distance(at, facts.Centre) > POSE_TOLERANCE)
            {
                problem = $"the layout has the short-measure at {at}, the model at {facts.Centre}: change CENTRE in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands the tavern where the model was built for. Called again after the saved hand edits are applied: the root's
        /// pose comes from the parts file (the pieces under it are what a hand edit moves), and so do those of the two pieces
        /// that belong to the terrain's hole and the garrison's ring.
        /// </summary>
        internal static void Seat(Transform root, Facts facts)
        {
            if (root == null) return;
            root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
            root.localScale = Vector3.one;
            foreach (string name in Needed)
            {
                Transform piece = root.Find($"{PIECES}/{name}");
                if (piece == null || StandsAsBuilt(piece, facts)) continue;
                GameLog.Warn(TAG, $"{ROOT}/{PIECES}/{name} was moved by a saved hand edit and is put back: the terrain's hole and the garrison's walls don't follow it. Untick its row in Tools/World/Area 1 Hand Edits.");
                piece.localPosition = Vector3.up * facts.Floor;
                piece.localRotation = Quaternion.identity;
                piece.localScale = Vector3.one;
            }
        }

        /// <summary>Whether a piece that cannot be moved by hand stands where the script put it.</summary>
        private static bool StandsAsBuilt(Transform piece, Facts facts) =>
            Vector3.Distance(piece.position, facts.Origin + Vector3.up * facts.Floor) <= POSE_TOLERANCE
            && Quaternion.Angle(piece.rotation, Quaternion.identity) <= 0.5f && Vector3.Distance(piece.lossyScale, Vector3.one) <= 0.001f;

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Area 1 Short Measure")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Short Measure Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Settles what the scene owns in the tavern, which Sites must have seated: opens the cellar's holes in the terrain,
        /// hangs the four doors upstairs (under <c>Camp/ShortMeasure</c>, unlocked, found again by name on a rerun), puts Zoller's
        /// night spot on the road side, moves the user's food rack out of the ration store once, and furnishes the rooms (<see cref="SiteInteriors"/>). The two restricted areas
        /// (the house's back rooms; the guards' corner, legal while the player is of the Company) are hand-owned: built only
        /// when missing, and only <see cref="ResetAreas"/> rebuilds them. Everything is checked before anything changes; it
        /// never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            Transform pieces = SeatedPieces(missing, out Facts facts);
            GameObject ground = GameObject.Find(TERRAIN), areas = GameObject.Find(AREAS), camp = GameObject.Find(CAMP), harl = GameObject.Find(HARL_SPOT);
            Terrain terrain = ground == null ? null : ground.GetComponent<Terrain>();
            if (terrain == null || terrain.terrainData == null) missing.Add(TERRAIN + " (a Terrain with its data)");
            if (areas == null) missing.Add(AREAS);
            if (camp == null) missing.Add(CAMP);
            if (harl == null) missing.Add(HARL_SPOT);
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            if (doorPrefab == null || doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null) missing.Add(DOOR_PATH + " (with DoorInteractable + Lockable)");
            LoadOwners(missing, out ScriptableObject company, out ScriptableObject member);
            string problem = null;
            if (missing.Count == 0 && !HolesFit(terrain, facts, out problem)) missing.Add(problem);
            SiteInteriors.Check(SiteInteriors.ShortMeasure, missing);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            // Before the cellar's ground is sunk: the rack stands at the hole's edge, and a sunk corner would lift it.
            bool racked = false;
            GameObject rack = GameObject.Find(Rack.path);
            if (rack != null && Vector2.Distance(Middle(rack), Rack.from) < 0.6f)
            {
                Vector3 to = rack.transform.position + new Vector3(Rack.by.x, 0f, Rack.by.y);
                rack.transform.position = to + Vector3.up * (Ground(terrain, to) - Bottom(rack));
                PrefabUtility.RecordPrefabInstancePropertyModifications(rack.transform);
                EditorUtility.SetDirty(rack.transform);
                racked = true;
            }

            Transform house = pieces.Find(HOUSE);
            (int opened, int sunk) = CutSceneHoles(terrain, facts);
            Transform own = camp.transform.Find(DOORS);
            if (own == null)
            {
                own = new GameObject(DOORS).transform;
                own.SetParent(camp.transform, false);
                own.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            foreach ((string name, string anchor, string saveId) in Doors)
            {
                Transform door = own.Find(name);
                if (door == null) door = NewDoor(own, doorPrefab, name, saveId);
                float[] at = facts.Anchor(anchor);
                door.SetPositionAndRotation(house.TransformPoint(new Vector3(at[0], at[1], at[2])), Quaternion.Euler(0f, house.eulerAngles.y + at[3], 0f));
                door.localScale = new Vector3(1f, DOOR_SCALE_Y, 1f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(door.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(door);
            }
            Move(harl.transform, house, facts.Anchor("roadSpot"));

            string furnished = SiteInteriors.Place(SiteInteriors.ShortMeasure);
            int built = BuildAreas(areas.transform, pieces, facts, company, member, false);
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, $"Short Measure settled: {opened} terrain cell(s) opened and {sunk} corner(s) sunk for the cellar{(sunk > 0 ? " (run Tools/World/Capture Area 1 Terrain Sculpt)" : "")}, {Doors.Length} doors hung, Zoller's night spot on the road side{(racked ? ", the food rack moved into the yard" : "")}; {furnished}; " +
                              $"{built} restricted areas built, {2 - built} left as they are (hand-owned; Tools/World/Reset Short Measure Restricted Areas rebuilds them). Rebake and save.");
            return true;
        }

        /// <summary>Rebuilds the two restricted areas from the parts file and touches nothing else. Never saves.</summary>
        internal static bool ResetAreas()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            Transform pieces = SeatedPieces(missing, out Facts facts);
            GameObject areas = GameObject.Find(AREAS);
            if (areas == null) missing.Add(AREAS);
            LoadOwners(missing, out ScriptableObject company, out ScriptableObject member);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            BuildAreas(areas.transform, pieces, facts, company, member, true);
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, "The Short Measure's two restricted areas rebuilt. Save the scene.");
            return true;
        }

        private static void LoadOwners(List<string> missing, out ScriptableObject company, out ScriptableObject member)
        {
            company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            member = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MEMBER);
            if (company == null) missing.Add(COMPANY);
            if (member == null) missing.Add(MEMBER);
        }

        /// <summary>The tavern's pieces as they stand in the scene, or null with what is wrong added to <paramref name="missing"/>.</summary>
        private static Transform SeatedPieces(List<string> missing, out Facts facts)
        {
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out string problem))
            {
                missing.Add($"{PARTS_PATH}: {problem}");
                return null;
            }
            // The scene's pieces may have been moved, so only the prefab shows whether the walls are those of this parts file.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            Transform built = prefab == null ? null : prefab.transform.Find(PIECES);
            if (built == null || !BuiltFrom(built, parts, true, out _))
            {
                missing.Add($"{PREFAB_PATH} built from {PARTS_PATH} (run Tools/World/Build Short Measure Prefab)");
                return null;
            }
            GameObject seated = GameObject.Find(SEATED);
            Transform pieces = seated == null ? null : seated.transform.Find(PIECES);
            if (pieces == null)
            {
                missing.Add($"{SEATED}/{PIECES} (run Tools/World/Build Area 1 Sites first)");
                return null;
            }
            Transform root = seated.transform;
            if (Vector3.Distance(root.position, facts.Origin) > POSE_TOLERANCE || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.5f || Vector3.Distance(root.lossyScale, Vector3.one) > 0.001f)
            {
                missing.Add($"{SEATED} at {facts.Origin}, not turned or scaled (move the pieces, not the root)");
                return null;
            }
            if (!BuiltFrom(pieces, parts, false, out string stale))
            {
                missing.Add($"the piece '{stale}' as {PARTS_PATH} has it (deleted by hand? put it back; otherwise run Tools/World/Build Short Measure Prefab)");
                return null;
            }
            foreach (string name in Needed)
                if (!pieces.Find(name).gameObject.activeInHierarchy) missing.Add($"{SEATED}/{PIECES}/{name} switched on");
            Vector3 want = facts.Origin + Vector3.up * facts.Floor;
            foreach (string name in Needed)   // the house stands over the cellar, the cellar in the terrain's hole
                if (!StandsAsBuilt(pieces.Find(name), facts))
                    missing.Add($"{SEATED}/{PIECES}/{name} at {want}, not turned or scaled (the terrain's hole is there: these two pieces cannot be moved by hand, the others can)");
            return pieces;
        }

        private static float Ground(Terrain terrain, Vector3 at) => terrain.SampleHeight(at) + terrain.transform.position.y;

        /// <summary>World y of the lowest point an object draws.</summary>
        private static float Bottom(GameObject target)
        {
            float bottom = float.PositiveInfinity;
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>()) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            return float.IsInfinity(bottom) ? target.transform.position.y : bottom;
        }

        /// <summary>World x, z of the middle of what an object draws (kit pivots stand in a corner).</summary>
        private static Vector2 Middle(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Vector2(target.transform.position.x, target.transform.position.z);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return new Vector2(bounds.center.x, bounds.center.z);
        }

        /// <summary>An object to an anchor of a piece's frame: x, y, z, yaw.</summary>
        private static void Move(Transform target, Transform piece, float[] anchor)
        {
            target.SetPositionAndRotation(piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2])), Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            EditorUtility.SetDirty(target);
        }

        /// <summary>The game's door prefab: unlocked, no key, a fixed save id, out of the bake.</summary>
        internal static Transform NewDoor(Transform parent, GameObject prefab, string name, string saveId)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            door.name = name;
            door.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var lockSo = new SerializedObject(door.GetComponent<Lockable>());
            lockSo.FindProperty("_isLocked").boolValue = false;
            lockSo.FindProperty("_keyItem").objectReferenceValue = null;
            lockSo.ApplyModifiedPropertiesWithoutUndo();
            var saveable = door.GetComponent<SaveableObject>();
            if (saveable == null) saveable = door.AddComponent<SaveableObject>();   // the prefab has none; scene doors add it
            var saveSo = new SerializedObject(saveable);
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = saveId;
            saveSo.ApplyModifiedPropertiesWithoutUndo();
            return door.transform;
        }

        private static int BuildAreas(Transform areas, Transform pieces, Facts facts, ScriptableObject company, ScriptableObject member, bool reset) =>
            BuildArea(areas, HOUSE_AREA, pieces, facts, company, null, reset) + BuildArea(areas, GUARDS_AREA, pieces, facts, company, member, reset);

        /// <summary>
        /// A restricted area of trigger boxes, the Company's at all hours, legal while <paramref name="legalWhile"/> holds
        /// (null: never). An existing one is hand-owned and left alone unless <paramref name="reset"/>. Returns 1 when built.
        /// </summary>
        private static int BuildArea(Transform areas, string name, Transform pieces, Facts facts, ScriptableObject company, ScriptableObject legalWhile, bool reset)
        {
            Transform old = areas.Find(name);
            if (old != null && !reset)
            {
                foreach (AreaBox box in facts.Restricted)
                {
                    if (box.Area != name) continue;
                    Transform stands = old.Find(box.Name);
                    if (stands == null)
                    {
                        GameLog.Warn(TAG, $"{name} has no box '{box.Name}': its ground is free. Tools/World/Reset Short Measure Restricted Areas builds it.");
                        continue;
                    }
                    Transform with = pieces.Find(box.Piece);
                    if (with == null || Vector3.Distance(stands.position, with.TransformPoint(box.Centre)) < POSE_TOLERANCE && Quaternion.Angle(stands.rotation, with.rotation) < 0.5f) continue;
                    GameLog.Warn(TAG, $"{name}/{box.Name} does not stand with {box.Piece} any more: move it, or run Tools/World/Reset Short Measure Restricted Areas.");
                }
                return 0;
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = facts.Origin;
            foreach (AreaBox box in facts.Restricted)
            {
                if (box.Area != name || pieces.Find(box.Piece) == null) continue;   // its piece was deleted by hand
                var part = new GameObject(box.Name) { layer = area.layer };
                part.transform.SetParent(area.transform, false);
                Transform piece = pieces.Find(box.Piece);
                part.transform.SetPositionAndRotation(piece.TransformPoint(box.Centre), piece.rotation);
                var collider = part.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = box.Size;
            }
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            so.FindProperty("_ownerEntities").arraySize = 0;
            SerializedProperty owners = so.FindProperty("_ownerFactions");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = company;
            so.FindProperty("_useHours").boolValue = false;
            SerializedProperty legal = so.FindProperty("_legalWhile");
            legal.arraySize = legalWhile == null ? 0 : 1;
            if (legalWhile != null) legal.GetArrayElementAtIndex(0).objectReferenceValue = legalWhile;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }
    }
}
