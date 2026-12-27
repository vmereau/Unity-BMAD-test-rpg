using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.AI;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The garrison, the guards' closed quarter: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/garrison</c>) and the command that settles what the scene owns in it. The prefab is a
    /// set of <b>pieces</b>, each one object under <c>Pieces</c>: the barracks with the armoury, the staff house with its
    /// porch, the gate tower, both gates and their leaves, the log walls that close the
    /// gaps, and the yard's things. A piece moved by hand takes its meshes, colliders and lights along, and the Hand Edits
    /// window keeps the move through a Sites run. <see cref="Area1SitesBuilder"/> seats it as the root <c>Garrison</c>, its
    /// origin at the layout's <c>garrison-barracks</c> on world y 0, not turned. The tavern that closes its north-east corner is
    /// <see cref="ShortMeasureBuilder"/>'s. Look: <c>Art/Environment/Camp/GARRISON_CONCEPTS.md</c>.
    /// </summary>
    public static class GarrisonBuilder
    {
        private const string TAG = "[GarrisonBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Garrison/Garrison.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/garrison/";
        private const string MODEL_PATH = MODEL_FOLDER + "Garrison.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "Garrison.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/garrison_ground.json";
        private const string SCRIPT = "build_garrison.py";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string FLAG = "Assets/_Game/Art/Materials/Blockout_CompanyFlag.mat";
        private const string BANNER = "Banner";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        internal const string ROOT = "Garrison";
        internal const string PIECES = "Pieces";
        internal const string BARRACKS = "Barracks", STAFF = "StaffHouse", TOWER = "Tower";
        /// <summary>The pieces the place command reads: the scene must hold them, switched on.</summary>
        private static readonly string[] Needed = { BARRACKS, STAFF, TOWER };
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = -51f, GRID_MAX_X = -8f, GRID_MIN_Z = -49f, GRID_MAX_Z = -18f, GRID_STEP = 0.5f;

        /// <summary>The fires and lamps, to be judged in Play at 23:00: each lights a few metres and no more.</summary>
        private static readonly (string name, Color color, float intensity, float range)[] Lights =
        {
            ("HearthFire", new Color(1f, 0.6f, 0.32f), 6f, 8f), ("SergeantCandle", new Color(1f, 0.6f, 0.32f), 2.5f, 5f),
            ("BarracksLantern", new Color(1f, 0.7f, 0.42f), 4f, 6f), ("PorchLantern", new Color(1f, 0.7f, 0.42f), 4.5f, 7f),
            ("GateLantern", new Color(1f, 0.7f, 0.42f), 5f, 7f), ("SecondGateLantern", new Color(1f, 0.7f, 0.42f), 4f, 6f),
            ("DoorEndLantern", new Color(1f, 0.7f, 0.42f), 4f, 6f), ("ArmouryCandle", new Color(1f, 0.6f, 0.32f), 2f, 5f),
            ("ClerkCandle", new Color(1f, 0.6f, 0.32f), 2f, 5f), ("LedgerCandle", new Color(1f, 0.6f, 0.32f), 2f, 5f),
        };

        /// <summary>The slots the warehouse's materials don't cover, or that this model uses for something else (its earth is charcoal, its cloth sackcloth).</summary>
        internal static readonly (string slot, string material)[] Slots = SiteInteriors.WithInside(
            ("Wh_Earth", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Charcoal.mat"),
            ("Wh_Tarp", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_SackCloth.mat"),
            ("Ga_Log", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_PalisadeLog.mat"),
            ("Ga_LogTip", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_NewLog.mat"),
            ("Ga_Straw", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_StrawPale.mat"),
            ("Ga_Canvas", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Tarp.mat"),
            ("Ga_Linen", "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_Linen.mat"));

        /// <summary>
        /// Points are x, y, z, yaw; rooms and doorways x, x, y, y, z, z; each in the frame of the piece it belongs to.
        /// <c>mainGate</c> and <c>secondGate</c> are x, x, z, z, their heads a height over the ground, <c>barrel</c> and
        /// <c>crate</c> x, z in the barracks' frame.
        /// </summary>
        private static readonly (string name, int count)[] Anchors =
        {
            ("bed0", 4), ("bed1", 4), ("bed2", 4), ("bed3", 4), ("bed4", 4), ("bed5", 4), ("gateGuardChest", 4), ("footlocker", 4),
            ("jug", 4), ("goblet", 4), ("tallowCandle", 4), ("tinMug", 4), ("barrel", 2), ("crate", 2),
            ("roomBarracks", 6), ("roomArmoury", 6), ("doorBarracks", 6), ("doorArmoury", 6),
            ("roomStaff", 6), ("roomLedger", 6), ("porch", 6), ("doorStaff", 6), ("doorLedger", 6), ("hatch", 6), ("porchSteps", 4),
            ("roomTower", 6), ("deckTower", 6), ("doorTower", 6), ("watchman", 4), ("sergeant", 4),
            ("wellBench", 4), ("yardEdwy", 4), ("yardFarmWatch", 4), ("yardQuarryRoad", 4), ("drillNorthPost", 4), ("drillNightPatrol", 4),
            ("mainGate", 4), ("mainGateHead", 1), ("secondGate", 4), ("secondGateHead", 1), ("mess", 4),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string SEATED = "/Area1_Blockout/" + ROOT;
        private const string SPOTS = "/NpcRoutineSpots";
        private const string AREAS = "/RestrictedAreas";
        internal const string WATCHMAN_SPOT = "Spot_Garrison_Watchman";   // unused until a later spec puts men there
        internal const string SERGEANT_SPOT = "Spot_Garrison_Sergeant";
        internal const string YARD_AREA = "RA_Garrison";
        internal const string STORES_AREA = "RA_GarrisonStores";
        internal const string LEDGER_AREA = "RA_GarrisonLedgerRoom";
        private static readonly string[] Areas = { YARD_AREA, STORES_AREA, LEDGER_AREA };
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        private const string MEMBER = "Assets/_Game/Data/Facts/Factions/FactionMemberFact_Company.asset";
        private const string BOOK_ERRAND = "Assets/_Game/Data/Facts/DialogueFact_Warden_BookErrand_Given.asset";   // Brossard sent his runner to count the names

        /// <summary>The six beds, west to east, and how far from its middle each owner stands to get in: past the chest at its foot.</summary>
        private static readonly (string path, string anchor, float approach)[] Beds =
        {
            ("/Quests/TitheBarnShortfall/BarnGuardBed", "bed0", 2.2f), ("/SmugglersTunnel/GateGuardBed", "bed1", 2.2f),
            ("/Camp/Garrison/GuardBed_FarmWatch", "bed2", 2.2f), ("/Camp/Garrison/GuardBed_QuarryRoad", "bed3", 2.2f),
            ("/Camp/Garrison/GuardBed_SideEntrance", "bed4", 2.1f), ("/Camp/Garrison/GuardBed_NorthPost", "bed5", 2.1f),
        };

        /// <summary>What else of the scene's stands in the barracks: chests and the things on the table.</summary>
        private static readonly (string path, string anchor)[] Things =
        {
            ("/SmugglersTunnel/GateGuardChest", "gateGuardChest"), ("/Camp/TradeGoods/Garrison/GuardFootlocker_QuarryRoad", "footlocker"),
            ("/Camp/TradeGoods/Garrison/Guard_ClayJug", "jug"), ("/Camp/TradeGoods/Garrison/Guard_PewterGoblet", "goblet"),
            ("/Camp/TradeGoods/Garrison/Guard_TallowCandle", "tallowCandle"), ("/Camp/TradeGoods/Garrison/Guard_TinMug", "tinMug"),
        };

        /// <summary>The two chests that were here before the kit's: same objects, ids and contents, drawn as footlockers like the others.</summary>
        private static readonly string[] Footlockers = { "/SmugglersTunnel/GateGuardChest", "/Camp/TradeGoods/Garrison/GuardFootlocker_QuarryRoad" };

        /// <summary>The bench and the guards' spots of the yard, and the small piece each goes with (left alone when that piece was deleted).</summary>
        private static readonly (string path, string piece, string anchor)[] InTheYard =
        {
            ("/Camp/Garrison/Seat_Well_Bench", "Well", "wellBench"), (SPOTS + "/Spot_GateGuard_Yard", "Well", "yardEdwy"),
            (SPOTS + "/Spot_CompanyGuard_FarmWatch_Yard", "Well", "yardFarmWatch"), (SPOTS + "/Spot_CompanyGuard_QuarryRoad_Yard", "Well", "yardQuarryRoad"),
            (SPOTS + "/Spot_CompanyGuard_NorthPost_Drill", "Pell_0", "drillNorthPost"), (SPOTS + "/Spot_CompanyGuard_NightPatrol_Drill", "Pell_0", "drillNightPatrol"),
        };

        /// <summary>The user's two props that stood in the front log wall. Moved only from where they stood, so a later move by hand stays.</summary>
        private static readonly (string path, string anchor, float x, float z)[] InTheWall =
        {
            ("/Outskirts/SouthWestCamp/SM_WoodBarrel_01b", "barrel", -15.10f, -40.74f), ("/Outskirts/SouthWestCamp/SM_WoodCrate_01b", "crate", -14.52f, -41.15f),
        };

        /// <summary>One trigger box of a restricted area, in the frame of a piece, or (no piece) of a point of the world.</summary>
        public struct AreaBox
        {
            public string Area, Name, Piece;
            /// <summary>World x, z, yaw. Used only without a piece.</summary>
            public Vector3 Frame;
            /// <summary>x, x, y, y, z, z.</summary>
            public float[] Box;

            public Vector3 Centre => new Vector3((Box[0] + Box[1]) * 0.5f, (Box[2] + Box[3]) * 0.5f, (Box[4] + Box[5]) * 0.5f);
            public Vector3 Size => new Vector3(Box[1] - Box[0], Box[3] - Box[2], Box[5] - Box[4]);
        }

        /// <summary>What the parts file says about where the garrison stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the origin: the layout's <c>garrison-barracks</c>.</summary>
            public Vector2 Centre;
            public JObject Anchors;
            public AreaBox[] Restricted;

            public Vector3 Origin => new Vector3(Centre.x, 0f, Centre.y);

            public float[] Anchor(string name) => Numbers(Anchors[name]);
        }

        internal static float[] Numbers(JToken list)
        {
            var array = (JArray)list;
            var values = new float[array.Count];
            for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
            return values;
        }

        internal static bool IsNumbers(JToken token, int count) => token is JArray array && array.Count == count && GuardPostBuilder.AllNumbers(array);

        internal static bool IsBox(float[] b) => b[1] > b[0] && b[3] > b[2] && b[5] > b[4];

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
            if (!IsNumbers(parts["centre"], 2))
            {
                problem = "'centre' must be [x, z]";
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
            foreach (string needed in new[] { BARRACKS, STAFF, TOWER })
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
                        lights.Add((string)lamp["name"]);
                        continue;
                    }
                    problem = $"piece '{piece["name"]}': a lamp needs name, position and out [x, y, z]";
                    return false;
                }
                foreach (JToken light in piece["lights"]) lights.Add((string)light["name"]);
                foreach (JToken lantern in piece["lanterns"]) lights.Add((string)lantern["name"]);
            }
            foreach ((string needed, Color _, float _, float _) in Lights)
                if (!lights.Contains(needed))
                {
                    problem = $"no light or lamp '{needed}'";
                    return false;
                }
            if (!TryReadRestricted(parts, seen, out AreaBox[] restricted, out problem)) return false;
            facts = new Facts { Centre = new Vector2((float)parts["centre"][0], (float)parts["centre"][1]), Anchors = anchors, Restricted = restricted };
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
                if (!(token is JObject entry) || !IsNumbers(entry["box"], 6) || !IsBox(Numbers(entry["box"])) || !IsNumbers(entry["frame"], 3) || entry["piece"]?.Type != JTokenType.String
                    || entry["name"]?.Type != JTokenType.String || entry["area"]?.Type != JTokenType.String)
                {
                    problem = "every 'restricted' entry needs area, name, piece, frame [x, z, yaw] and box [x, x, y, y, z, z], low to high";
                    return false;
                }
                var box = new AreaBox
                {
                    Area = (string)entry["area"], Name = (string)entry["name"], Piece = (string)entry["piece"], Box = Numbers(entry["box"]),
                    Frame = new Vector3((float)entry["frame"][0], (float)entry["frame"][1], (float)entry["frame"][2]),
                };
                if (box.Piece.Length > 0 && !pieces.Contains(box.Piece))
                {
                    problem = $"restricted box '{box.Name}': no piece '{box.Piece}'";
                    return false;
                }
                if (System.Array.IndexOf(Areas, box.Area) < 0 || !names.Add(box.Name))
                {
                    problem = $"restricted box '{box.Name}' must have a name of its own and one of the areas {string.Join(", ", Areas)}";
                    return false;
                }
                areas.Add(box.Area);
                read.Add(box);
            }
            foreach (string area in Areas)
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
        /// file newer than the prefab would settle beds and men on floors that are not there. In the prefab
        /// (<paramref name="isPrefab"/>) every piece also stands where they say, with their colliders and its meshes. In the
        /// scene a piece may be moved or deleted by hand; only the three buildings the command reads must be there.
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

        internal static bool SamePiece(Transform holder, JToken piece)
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

        [MenuItem("Tools/World/Capture Garrison Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// The terrain's heights under the plot, on a grid in world x, z. Run after sculpting there, then rerun the
        /// model script and rebuild the prefab: the yard's pieces and the log walls stand on this ground.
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
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun {SCRIPT}, then Tools/World/Build Garrison Prefab.");
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Garrison Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names, a malformed parts file or a material that is not a camp material stops before saving, so the prefab
        /// (and the scene instance that follows it) is left as it was.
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
            var flag = AssetDatabase.LoadAssetAtPath<Material>(FLAG);
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var ladderSkin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.HUT_SKIN);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (flag == null) absent.Add(FLAG);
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
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, flag);
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken ladder in piece["ladders"]) CampGatesBuilder.BuildLadder(holder, (JObject)ladder, ladderConfig, ladderEvent, ladderSkin);
                    foreach (JToken lamp in piece["lamps"]) GuardPostBuilder.BuildLamp(holder, (JObject)lamp, dayNight, glow);
                }
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (Light light in pieces.GetComponentsInChildren<Light>(true))
                    foreach ((string name, Color color, float intensity, float range) in Lights)
                        if (light.transform.parent.name == name)
                        {
                            light.color = color;
                            light.intensity = intensity;
                            light.range = range;
                        }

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

        /// <summary>The library's slots (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/>, which also names this model's own (Ga_*).</summary>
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

        /// <summary>Every mesh the parts file names is in the model, on camp materials (the banner takes the flag's). Checked before anything is built.</summary>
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
                    if ((string)mesh["part"] == BANNER) continue;   // takes the flag material
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab; Tools/World/Build Interior Kit makes the M_Int_ ones).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated garrison can stand for the layout's <c>garrison-barracks</c>: the prefab exists
        /// with what it was built from, the parts file reads, and the layout has the place the model was built for. False, with what is wrong, otherwise (the tool then builds the graybox garrison).
        /// </summary>
        public static bool CanSeat(Vector2 barracksAt, out Facts facts, out string problem)
        {
            facts = default;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Garrison Prefab)";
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
                problem = $"{PREFAB_PATH} was not built from {PARTS_PATH} (run Tools/World/Build Garrison Prefab)";
                return false;
            }
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.Exists(renderer.sharedMaterials, m => m == null))
                {
                    problem = $"{PREFAB_PATH}: '{renderer.name}' has lost a material";
                    return false;
                }
            if (Vector2.Distance(barracksAt, facts.Centre) > POSE_TOLERANCE)
            {
                problem = $"the layout has the garrison-barracks at {barracksAt}, the model at {facts.Centre}: change CENTRE in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands the garrison where the model was built for. Called again after the saved hand edits are applied: the
        /// root's pose comes from the parts file (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, Facts facts)
        {
            if (root == null) return;
            root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
            root.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Area 1 Garrison")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Garrison Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Settles the hand-owned objects in the garrison <b>as it stands in the scene</b>, so after moving a building by
        /// hand, run it again: the six beds (on the floor, each owner getting in at its foot), two chests and the things on
        /// the table follow <c>Barracks</c>; the bench and three guards' spots follow <c>Well</c>, two <c>Pell_0</c>; the watchman's and the sergeant's spots follow <c>Tower</c>. The barrel and the crate that stood in the front log wall move
        /// once. The three restricted areas (the yard and its rooms, the Company's until the player is one of them; the
        /// armoury, always; the ledger room, until Brossard sends the player there) are hand-owned: built only when missing, and only <see cref="ResetAreas"/>
        /// rebuilds them. Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            Transform pieces = SeatedPieces(missing, out Facts facts);
            var found = new Dictionary<string, Transform>();
            void Need(string path)
            {
                GameObject target = GameObject.Find(path);
                if (target == null) missing.Add(path);
                else found[path] = target.transform;
            }
            foreach (string path in new[] { SPOTS, AREAS }) Need(path);
            foreach ((string path, string _) in Things) Need(path);
            foreach ((string path, string _, string _) in InTheYard) Need(path);
            foreach ((string path, string _, float _) in Beds)
            {
                Need(path);
                if (found.TryGetValue(path, out Transform bed) && (!bed.TryGetComponent(out Bed _) || Approach(bed) == null)) missing.Add($"a Bed with an NPC approach on {path}");
            }
            LoadOwners(missing, out ScriptableObject company, out ScriptableObject member);
            SiteInteriors.Check(SiteInteriors.Garrison, missing);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            Transform barracks = pieces.Find(BARRACKS), tower = pieces.Find(TOWER);
            foreach ((string path, string anchor, float approach) in Beds)
            {
                float[] at = facts.Anchor(anchor);
                Move(found[path], barracks, at);
                Transform point = Approach(found[path]);
                point.SetPositionAndRotation(barracks.TransformPoint(new Vector3(at[0], at[1] + 0.07f, at[2] + approach)), Quaternion.Euler(0f, barracks.eulerAngles.y + 180f, 0f));
                EditorUtility.SetDirty(point);
            }
            foreach ((string path, string anchor) in Things) Move(found[path], barracks, facts.Anchor(anchor));
            foreach (string chest in Footlockers) ContainerPlacer.Reskin(found[chest], "Chest_Footlocker");
            foreach ((string path, string piece, string anchor) in InTheYard)
                if (pieces.Find(piece) is Transform with && with != null) Move(found[path], with, facts.Anchor(anchor));
            Move(Spot(found[SPOTS], WATCHMAN_SPOT), tower, facts.Anchor("watchman"));
            Move(Spot(found[SPOTS], SERGEANT_SPOT), tower, facts.Anchor("sergeant"));

            int cleared = 0;
            foreach ((string path, string anchor, float x, float z) in InTheWall)
            {
                GameObject prop = GameObject.Find(path);
                if (prop == null || new Vector2(prop.transform.position.x - x, prop.transform.position.z - z).magnitude > 0.3f) continue;
                float[] at = facts.Anchor(anchor);
                Vector3 to = barracks.TransformPoint(new Vector3(at[0], 0f, at[1]));
                Terrain terrain = Terrain.activeTerrain;
                float lift = terrain == null ? 0f : Ground(terrain, to) - Ground(terrain, prop.transform.position);
                prop.transform.position = new Vector3(to.x, prop.transform.position.y + lift, to.z);
                EditorUtility.SetDirty(prop.transform);
                cleared++;
            }

            string furnished = SiteInteriors.Place(SiteInteriors.Garrison);
            int built = BuildAreas(found[AREAS], pieces, facts, company, member, false);
            EditorSceneManager.MarkSceneDirty(pieces.gameObject.scene);
            GameLog.Info(TAG, $"Garrison settled: {Beds.Length} beds, chests, the table's things, the bench and seven spots; {furnished}; {cleared} props moved out of the front wall; {built} restricted areas built, " +
                              $"{Areas.Length - built} left as they are (hand-owned; Tools/World/Reset Garrison Restricted Areas rebuilds them). Rebake and save.");
            return true;
        }

        /// <summary>
        /// Rebuilds the three restricted areas and touches nothing else. The rooms' boxes follow their pieces as they stand; the
        /// open yard's (no piece in the parts file) stand at fixed points of the world. Never saves.
        /// </summary>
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
            GameLog.Info(TAG, "The garrison's three restricted areas rebuilt: the rooms with their buildings, the open yard and the gates at fixed points (move those boxes by hand if a gate or a log wall moved). Save the scene.");
            return true;
        }

        private static void LoadOwners(List<string> missing, out ScriptableObject company, out ScriptableObject member)
        {
            company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            member = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MEMBER);
            if (company == null) missing.Add(COMPANY);
            if (member == null) missing.Add(MEMBER);
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(BOOK_ERRAND) == null) missing.Add(BOOK_ERRAND);
        }

        /// <summary>The garrison's pieces as they stand in the scene, or null with what is wrong added to <paramref name="missing"/>.</summary>
        private static Transform SeatedPieces(List<string> missing, out Facts facts)
        {
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out facts, out string problem))
            {
                missing.Add($"{PARTS_PATH}: {problem}");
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
                missing.Add($"the piece '{stale}' as {PARTS_PATH} has it (deleted by hand? put it back; otherwise run Tools/World/Build Garrison Prefab)");
                return null;
            }
            var off = new List<string>();
            foreach (string name in Needed)
                if (!pieces.Find(name).gameObject.activeInHierarchy) off.Add(name);
            if (off.Count == 0) return pieces;
            missing.Add($"{SEATED}/{PIECES}: {string.Join(", ", off)} switched on");
            return null;
        }

        private static float Ground(Terrain terrain, Vector3 at) => terrain.SampleHeight(at) + terrain.transform.position.y;

        /// <summary>The bed's own point its owner stands at, or null.</summary>
        private static Transform Approach(Transform bed) => new SerializedObject(bed.GetComponent<Bed>()).FindProperty("_npcApproach").objectReferenceValue as Transform;

        private static Transform Spot(Transform spots, string name)
        {
            Transform spot = spots.Find(name);
            if (spot != null) return spot;
            spot = new GameObject(name).transform;
            spot.SetParent(spots, false);
            return spot;
        }

        /// <summary>An object to an anchor of a piece's frame: x, y, z, yaw.</summary>
        private static void Move(Transform target, Transform piece, float[] anchor)
        {
            target.SetPositionAndRotation(piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2])), Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            EditorUtility.SetDirty(target);
        }

        private static int BuildAreas(Transform areas, Transform pieces, Facts facts, ScriptableObject company, ScriptableObject member, bool reset) =>
            BuildArea(areas, YARD_AREA, pieces, facts, company, member, reset) + BuildArea(areas, STORES_AREA, pieces, facts, company, null, reset) +
            BuildArea(areas, LEDGER_AREA, pieces, facts, company, AssetDatabase.LoadAssetAtPath<ScriptableObject>(BOOK_ERRAND), reset);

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
                        GameLog.Warn(TAG, $"{name} has no box '{box.Name}': its ground is free. Tools/World/Reset Garrison Restricted Areas builds it.");
                        continue;
                    }
                    Transform with = box.Piece.Length == 0 ? null : pieces.Find(box.Piece);
                    if (with == null || Vector3.Distance(stands.position, with.TransformPoint(box.Centre)) < POSE_TOLERANCE && Quaternion.Angle(stands.rotation, with.rotation) < 0.5f) continue;
                    GameLog.Warn(TAG, $"{name}/{box.Name} does not stand with {box.Piece} any more: move it, or run Tools/World/Reset Garrison Restricted Areas.");
                }
                return 0;
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = facts.Origin;
            foreach (AreaBox box in facts.Restricted)
            {
                if (box.Area != name || box.Piece.Length > 0 && pieces.Find(box.Piece) == null) continue;   // its piece was deleted by hand
                var part = new GameObject(box.Name) { layer = area.layer };
                part.transform.SetParent(area.transform, false);
                if (box.Piece.Length > 0)
                {
                    Transform piece = pieces.Find(box.Piece);
                    part.transform.SetPositionAndRotation(piece.TransformPoint(box.Centre), piece.rotation);
                }
                else
                {
                    Quaternion turn = Quaternion.Euler(0f, box.Frame.z, 0f);
                    part.transform.SetPositionAndRotation(new Vector3(box.Frame.x, 0f, box.Frame.y) + turn * box.Centre, turn);
                }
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
