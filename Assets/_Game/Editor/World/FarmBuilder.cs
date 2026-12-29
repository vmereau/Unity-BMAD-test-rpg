using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Editor.World
{
    /// <summary>
    /// The Company farm south of the fort hill, in four generated prefabs built round Blender models
    /// (<c>Art/Environment/Camp/models/farm</c>): the tithe barn, the working yard, the manager's house and the fields. Each is a set of
    /// <b>pieces</b>, one object each under <c>Pieces</c>: a piece moved by hand takes its meshes, colliders and lights along, and the
    /// Hand Edits window keeps the move through a Sites run. <see cref="Area1SitesBuilder"/> seats them under <c>Farm</c>, at the
    /// world's origin and not turned (a piece's position in a parts file is its place in the world); a prefab that can't be seated leaves
    /// its graybox (<see cref="Area1Farm"/>). <see cref="Place"/> settles what the scene owns there. Look: <c>FARM_CONCEPTS.md</c>.
    /// </summary>
    public static class FarmBuilder
    {
        private const string TAG = "[FarmBuilder]";
        private const string PREFAB_FOLDER = "Assets/_Game/Prefabs/World/Farm/";
        internal const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/farm/";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/farm_ground.json";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset", LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        internal const string PARENT = "Farm", PIECES = "Pieces";
        private const string SEATED = "/Area1_Blockout/" + PARENT + "/", AREAS = "/RestrictedAreas", CAMP_FARM = "/Camp/Farm";
        internal const int VERSION = 1;
        private const float POSE_TOLERANCE = 0.05f;

        // The terrain grid the models stand on, world x, z.
        private const float GRID_MIN_X = -48f, GRID_MAX_X = 45f, GRID_MIN_Z = -148f, GRID_MAX_Z = -48f, GRID_STEP = 0.5f;

        internal const string BARN_PIECE = "TitheBarn", BARN_DOORS = "CartDoors", HATCH = "Door_BarnHatch", HATCH_LATCH = "Latch_BarnHatch";
        private const string HATCH_SAVE_ID = "area1-tithe-barn-hatch";
        private static readonly Vector3 LatchSize = new Vector3(1.24f, 0.13f, 0.09f);

        /// <summary>One of the farm's four prefabs.</summary>
        public sealed class Site
        {
            /// <summary>File name of its prefab, its model and its parts file; its root under <c>Farm</c>.</summary>
            public string Name, Root, Script;
            /// <summary>The graybox objects it stands for.</summary>
            public string[] Graybox;
            /// <summary>The pieces the place command and the tests read.</summary>
            public string[] Needed;
            /// <summary>Points are x, y, z, yaw; rooms and doorways x, x, y, y, z, z: in the frame of the piece they belong to.</summary>
            public (string name, int count)[] Anchors;
            public (string name, Color color, float intensity, float range)[] Lights;
            /// <summary>The farm's, unless a site elsewhere is built by this builder (<see cref="HuntingCampBuilder"/>): its folders, the
            /// scene path its root hangs under, its build command, and the material slots only its model has.</summary>
            public string PrefabFolder = PREFAB_FOLDER, ModelFolder = MODEL_FOLDER, Under = SEATED, Command = "Tools/World/Build Farm Prefabs";
            public (string slot, string material)[] OwnSlots = System.Array.Empty<(string, string)>();
            /// <summary>The kit prefabs its pieces' <c>rocks</c> (kit collider, Not Walkable) and <c>plants</c> (a mesh alone, out of the bake) name.</summary>
            public (string kit, string path)[] Kit = System.Array.Empty<(string, string)>();

            public string Prefab => PrefabFolder + Name + ".prefab";
            public string Model => ModelFolder + Name + ".fbx";
            public string Parts => ModelFolder + Name + ".json";
            internal string Seated => Under + Root;
        }

        private static readonly Color Lantern = new Color(1f, 0.7f, 0.42f);

        public static readonly Site Barn = new Site
        {
            Name = "TitheBarn", Root = "Barn", Script = "build_tithe_barn.py",
            Graybox = new[] { "TitheBarn", "Cart", "Sack_0", "Sack_1", "Sack_2", "FieldTally" },
            Needed = new[] { BARN_PIECE, "FieldTally" },
            Anchors = new[] { ("doorCart", 6), ("doorHatch", 6), ("roomBarn", 6), ("hingeHatch", 4), ("latchHatch", 4), ("cartBay", 4), ("loft", 4), ("guard", 4), ("tally", 4) },
            Lights = new[] { ("TallyLantern", Lantern, 4f, 7f) },
        };

        internal const string HOUSE_PIECE = "ManagersHouse";
        /// <summary>A constant, for <see cref="SiteInteriors"/>: reading <see cref="House"/> there would start this class before its own lists.</summary>
        internal const string HOUSE_PARTS = MODEL_FOLDER + "ManagersHouse.json";

        public static readonly Site Yard = new Site
        {
            Name = "FarmYard", Root = "Yard", Script = "build_farm_yard.py",
            Graybox = new[] { "ThreshingFloor", "OxMill", "OxByre", "OxPaddock", "HayYard", "DungHeap", "Well" },
            Needed = new[] { "ThreshingShed", "OxMill", "Well", "OxByre", "OxPaddock" },
            Anchors = new[] { ("threshing", 4), ("threshingFloor", 6), ("mill", 4), ("well", 4), ("byre", 4), ("stalls", 4) },
            Lights = System.Array.Empty<(string, Color, float, float)>(),
        };

        public static readonly Site House = new Site
        {
            Name = "ManagersHouse", Root = "House", Script = "build_managers_house.py",
            Graybox = new[] { "ManagerHouse", "Field_Garden" },
            Needed = new[] { HOUSE_PIECE },
            Anchors = new[] { ("roomHall", 6), ("roomChamber", 6), ("doorHouse", 6), ("doorChamber", 6), ("porchSteps", 4) },
            Lights = new[] { ("PorchLantern", Lantern, 5f, 8f), ("HearthLight", new Color(1f, 0.6f, 0.32f), 6f, 8f) },
        };

        public static readonly Site Fields = new Site
        {
            Name = "FarmFields", Root = "Fields", Script = "build_farm_fields.py",
            Graybox = new[] { "Field_Wheat", "Field_Barley", "Field_Oats", "Field_Hay" },
            Needed = System.Array.Empty<string>(),
            Anchors = new[] { ("trampled", 4) },   // in the world, not in a piece's frame
            Lights = System.Array.Empty<(string, Color, float, float)>(),
        };

        public static readonly Site[] Sites = { Barn, Yard, House, Fields };

        /// <summary>The oxen and the cows, boxes until the animals are designed: a group of its own beside the yard's prefab.</summary>
        internal const string HERD = "Herd";

        /// <summary>The slots the warehouse's materials don't cover, or that these models use for something else.</summary>
        internal static readonly (string slot, string material)[] Slots = SiteInteriors.WithInside(
            ("Wh_Earth", MATERIALS + "M_Camp_Charcoal.mat"), ("Wh_Tarp", MATERIALS + "M_Camp_SackCloth.mat"),
            ("Ga_Log", MATERIALS + "M_Camp_PalisadeLog.mat"), ("Ga_LogTip", MATERIALS + "M_Camp_NewLog.mat"),
            ("Ga_Straw", MATERIALS + "M_Camp_StrawPale.mat"), ("Ga_Canvas", MATERIALS + "M_Camp_Tarp.mat"), ("Ga_Linen", MATERIALS + "M_Camp_Linen.mat"),
            ("Fa_Thatch", MATERIALS + "M_Camp_Thatch.mat"), ("Fa_Sheaf", MATERIALS + "M_Camp_Sheaf.mat"), ("Fa_Grain", MATERIALS + "M_Camp_Grain.mat"),
            ("Fa_Earth", MATERIALS + "M_Camp_Earth.mat"), ("Fa_Dung", MATERIALS + "M_Camp_Dung.mat"), ("Fa_Hay", MATERIALS + "M_Camp_Hay.mat"),
            ("Fa_Wheat", MATERIALS + "M_Camp_Wheat.mat"), ("Fa_Barley", MATERIALS + "M_Camp_Barley.mat"), ("Fa_Oats", MATERIALS + "M_Camp_Oats.mat"),
            ("Fa_Leaf", MATERIALS + "M_Camp_GardenLeaf.mat"), ("Fa_Clay", MATERIALS + "M_Camp_Clay.mat"),
            ("Fa_Litter", MATERIALS + "M_Camp_StrawLitter.mat"), ("Fa_Fringe", MATERIALS + "M_Camp_ThatchFringe.mat"));

        /// <summary>What a parts file says beyond its pieces.</summary>
        public struct Facts
        {
            public JObject Parts, Anchors;
            /// <summary>The layout's features the model was built for, and where they were then.</summary>
            public (string feature, Vector2 at)[] Plots;
            public Area[] Restricted;

            public float[] Anchor(string name) => GarrisonBuilder.Numbers(Anchors[name]);
        }

        public struct Area
        {
            public GarrisonBuilder.AreaBox Box;
            /// <summary>Start and end hour, or null: at every hour.</summary>
            public float[] Hours;
        }

        // ------------------------------------------------------------------------------------ parts

        /// <summary>Reads the facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(Site site, JObject parts, out Facts facts, out string problem)
        {
            facts = default;
            problem = null;
            if (parts == null) problem = "no parts file";
            else if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) problem = $"'version' must be {VERSION}";
            else if (!(parts["plots"] is JObject)) problem = "no 'plots'";
            else if (!(parts["anchors"] is JObject)) problem = "no 'anchors'";
            else if (!(parts["restricted"] is JArray)) problem = "no list 'restricted'";
            else if (!(parts["doors"] is JArray)) problem = "no list 'doors'";
            if (problem != null) return false;

            var plots = new List<(string, Vector2)>();
            foreach (JProperty plot in ((JObject)parts["plots"]).Properties())
            {
                if (!GarrisonBuilder.IsNumbers(plot.Value, 2))
                {
                    problem = $"plot '{plot.Name}' must be [x, z]";
                    return false;
                }
                plots.Add((plot.Name, new Vector2((float)plot.Value[0], (float)plot.Value[1])));
            }
            var anchors = (JObject)parts["anchors"];
            foreach ((string name, int count) in site.Anchors)
            {
                if (!GarrisonBuilder.IsNumbers(anchors[name], count)) problem = $"anchor '{name}' must be {count} numbers";
                else if (count == 6 && !GarrisonBuilder.IsBox(GarrisonBuilder.Numbers(anchors[name]))) problem = $"anchor '{name}' must run from low to high on each axis";
                if (problem != null) return false;
            }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> seen, out problem, true)) return false;
            foreach (string needed in site.Needed)
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            var lights = new HashSet<string>();
            foreach (JToken piece in parts["pieces"])
            {
                foreach (string list in KitLists)
                    if (piece[list] != null && !IsKitList(site, piece[list]))
                    {
                        problem = $"piece '{piece["name"]}': every '{list}' entry needs a kit prefab the site knows, position [x, y, z], scale [x, y, z] above 0 and rotation [x, y, z, w] of length 1";
                        return false;
                    }
                if (!(piece["ladders"] is JArray ladders) || !(piece["lamps"] is JArray lamps))
                {
                    problem = $"piece '{piece["name"]}' needs the lists 'ladders' and 'lamps'";
                    return false;
                }
                foreach (JToken ladder in ladders)
                {
                    if (ladder is JObject && ladder["name"]?.Type == JTokenType.String && ladder["mesh"]?.Type == JTokenType.String && GarrisonBuilder.IsNumbers(ladder["position"], 3)
                        && GuardPostBuilder.IsNumber(ladder["yaw"]) && GuardPostBuilder.IsNumber(ladder["height"]) && GuardPostBuilder.IsNumber(ladder["half"])) continue;
                    problem = $"piece '{piece["name"]}': a ladder needs name, mesh, position, yaw, height and half";
                    return false;
                }
                foreach (JToken lamp in lamps)
                {
                    if (lamp is JObject && lamp["name"]?.Type == JTokenType.String && GarrisonBuilder.IsNumbers(lamp["position"], 3) && GarrisonBuilder.IsNumbers(lamp["out"], 3))
                    {
                        lights.Add((string)lamp["name"]);
                        continue;
                    }
                    problem = $"piece '{piece["name"]}': a lamp needs name, position and out [x, y, z]";
                    return false;
                }
                foreach (JToken light in piece["lights"]) lights.Add((string)light["name"]);
            }
            foreach ((string needed, Color _, float _, float _) in site.Lights)
                if (!lights.Contains(needed))
                {
                    problem = $"no light or lamp '{needed}'";
                    return false;
                }
            if (!TryReadRestricted((JArray)parts["restricted"], seen, out Area[] restricted, out problem)) return false;
            foreach (JToken door in parts["doors"])
                if (!IsDoor(door, parts))
                {
                    problem = $"door '{(door as JObject)?["name"]}' needs name, piece, openHour, shutHour, swingSeconds, leaves (mesh, hinge, openYaw, centre, size), clear and obstacle (centre, size), shownShut and shownOpen (parts of its piece)";
                    return false;
                }
            facts = new Facts { Parts = parts, Anchors = anchors, Plots = plots.ToArray(), Restricted = restricted };
            return true;
        }

        private static bool TryReadRestricted(JArray list, HashSet<string> pieces, out Area[] areas, out string problem)
        {
            areas = null;
            problem = null;
            var read = new List<Area>();
            var names = new HashSet<string>();
            foreach (JToken token in list)
            {
                if (!(token is JObject entry) || !GarrisonBuilder.IsNumbers(entry["box"], 6) || !GarrisonBuilder.IsBox(GarrisonBuilder.Numbers(entry["box"])) || entry["piece"]?.Type != JTokenType.String
                    || entry["name"]?.Type != JTokenType.String || entry["area"]?.Type != JTokenType.String
                    || (entry["hours"] != null && entry["hours"].Type != JTokenType.Null && !GarrisonBuilder.IsNumbers(entry["hours"], 2)))
                {
                    problem = "every 'restricted' entry needs area, name, piece, box [x, x, y, y, z, z], low to high, and hours [from, to] or null";
                    return false;
                }
                var box = new GarrisonBuilder.AreaBox { Area = (string)entry["area"], Name = (string)entry["name"], Piece = (string)entry["piece"], Box = GarrisonBuilder.Numbers(entry["box"]) };
                if (!pieces.Contains(box.Piece)) problem = $"restricted box '{box.Name}': no piece '{box.Piece}'";
                else if (!names.Add(box.Area)) problem = $"two restricted boxes for '{box.Area}'";
                if (problem != null) return false;
                read.Add(new Area { Box = box, Hours = entry["hours"] is JArray hours ? GarrisonBuilder.Numbers(hours) : null });
            }
            areas = read.ToArray();
            return true;
        }

        private static bool IsDoor(JToken token, JObject parts)
        {
            bool Box(JToken box) => box is JObject && GarrisonBuilder.IsNumbers(box["centre"], 3) && GarrisonBuilder.IsNumbers(box["size"], 3);
            if (!(token is JObject door) || door["name"]?.Type != JTokenType.String || door["piece"]?.Type != JTokenType.String || !(door["leaves"] is JArray leaves) || leaves.Count == 0
                || !GuardPostBuilder.IsNumber(door["openHour"]) || !GuardPostBuilder.IsNumber(door["shutHour"]) || !GuardPostBuilder.IsNumber(door["swingSeconds"])
                || !Box(door["clear"]) || !Box(door["obstacle"]) || !(door["shownShut"] is JArray shut) || !(door["shownOpen"] is JArray open)) return false;
            JToken piece = parts["pieces"].FirstOrDefault(p => (string)p["name"] == (string)door["piece"]);
            if (piece == null) return false;
            var meshes = new HashSet<string>(piece["meshes"].Select(m => (string)m["part"]));
            return shut.Concat(open).All(p => p.Type == JTokenType.String && meshes.Contains((string)p))
                && leaves.All(l => Box(l) && l["mesh"]?.Type == JTokenType.String && meshes.Contains((string)l["mesh"]) && GarrisonBuilder.IsNumbers(l["hinge"], 3) && GuardPostBuilder.IsNumber(l["openYaw"]));
        }

        /// <summary>Whether a prefab's clock doors have the hours, the leaves and the boxes of the parts file.</summary>
        private static bool IsDoorBuilt(Transform holder, JToken door)
        {
            if (holder == null || !holder.TryGetComponent(out ClockDoors clock)) return false;
            var so = new SerializedObject(clock);
            bool Same(string field, string key) => Mathf.Abs(so.FindProperty(field).floatValue - (float)door[key]) < 0.001f;
            SerializedProperty leaves = so.FindProperty("_leaves");
            if (!Same("_openHour", "openHour") || !Same("_shutHour", "shutHour") || !Same("_swingSeconds", "swingSeconds") || leaves.arraySize != ((JArray)door["leaves"]).Count
                || Vector3.Distance(so.FindProperty("_clearCentre").vector3Value, GuardPostBuilder.Vector(door["clear"]["centre"])) > 0.01f
                || Vector3.Distance(so.FindProperty("_clearSize").vector3Value, GuardPostBuilder.Vector(door["clear"]["size"])) > 0.01f) return false;
            for (int i = 0; i < leaves.arraySize; i++)
            {
                SerializedProperty leaf = leaves.GetArrayElementAtIndex(i);
                var hinge = leaf.FindPropertyRelative("hinge").objectReferenceValue as Transform;
                if (hinge == null || Vector3.Distance(hinge.localPosition, GuardPostBuilder.Vector(door["leaves"][i]["hinge"])) > 0.01f
                    || Mathf.Abs(leaf.FindPropertyRelative("openYaw").floatValue - (float)door["leaves"][i]["openYaw"]) > 0.01f) return false;
            }
            return true;
        }

        /// <summary>A piece's entry without the leaves of its clock doors, whose meshes hang under their hinges.</summary>
        private static JToken WithoutLeaves(JToken piece, JObject parts)
        {
            var leaves = new HashSet<string>(parts["doors"].Where(d => (string)d["piece"] == (string)piece["name"]).SelectMany(d => d["leaves"]).Select(l => (string)l["mesh"]));
            if (leaves.Count == 0) return piece;
            var copy = (JObject)piece.DeepClone();
            copy["meshes"] = new JArray(copy["meshes"].Where(m => !leaves.Contains((string)m["part"])));
            return copy;
        }

        /// <summary>
        /// Whether a site's pieces (the prefab's or the scene's) were built from these parts: their floors are where they say. In the
        /// prefab every piece also stands where they say, with their colliders and its meshes. In the scene a piece may be moved or
        /// deleted by hand; only the needed ones must be there.
        /// </summary>
        private static bool BuiltFrom(Site site, Transform pieces, JObject parts, bool isPrefab, out string stale)
        {
            stale = null;
            if (isPrefab)
                foreach (JToken door in parts["doors"])
                {
                    stale = (string)door["name"];
                    if (!IsDoorBuilt(pieces.Find($"{(string)door["piece"]}/{stale}"), door)) return false;
                }
            foreach (JToken piece in parts["pieces"])
            {
                stale = (string)piece["name"];
                Transform holder = pieces.Find(stale);
                if (holder == null)
                {
                    if (isPrefab || site.Needed.Contains(stale)) return false;
                    continue;
                }
                if (isPrefab && (!GarrisonBuilder.SamePiece(holder, WithoutLeaves(piece, parts)) || !SameKit(holder, piece))) return false;
                foreach (JToken walk in piece["walk"])
                {
                    Transform floor = holder.Find((string)walk["name"]);
                    if (floor == null || Vector3.Distance(floor.localPosition, GuardPostBuilder.Vector(walk["centre"])) > 0.01f
                        || Vector3.Distance(floor.localScale, GuardPostBuilder.Vector(walk["size"])) > 0.01f) return false;
                }
            }
            return true;
        }

        // ---------------------------------------------------------------------------------- ground

        /// <summary>
        /// The terrain's heights under the farm, on a grid in world x, z. Run after sculpting there, then rerun the model scripts and
        /// rebuild the prefabs: the pieces stand on this ground.
        /// </summary>
        [MenuItem("Tools/World/Capture Farm Ground")]
        internal static void CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no Area1_Blockout; nothing written.");
                return;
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
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} x {rows} heights). Rerun the farm's model scripts, then Tools/World/Build Farm Prefabs.");
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Farm Prefabs")]
        private static void BuildMenu()
        {
            foreach (Site site in Sites) Build(site);
        }

        /// <summary>
        /// Rebuilds one prefab from its model and parts file. A missing model or material, a malformed parts file or a material that is
        /// not a camp material stops before saving, so the prefab (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build(Site site)
        {
            if (Busy()) return null;
            JObject parts = GuardPostBuilder.ReadParts(site.Parts);
            string problem = "missing or not readable";
            if (parts == null || !TryRead(site, parts, out _, out problem))   // before the import: the prefab uses the model's meshes
            {
                GameLog.Error(TAG, $"{site.Parts}: {problem} (rerun {site.Script}); {site.Prefab} left as it was.");
                return null;
            }
            if (File.Exists(site.Model))
            {
                AssetDatabase.ImportAsset(site.Model, ImportAssetOptions.ForceSynchronousImport);
                Remap(site);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(site.Model);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var ladderConfig = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var ladderSkin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.HUT_SKIN);
            var kit = site.Kit.ToDictionary(k => k.kit, k => AssetDatabase.LoadAssetAtPath<GameObject>(k.path));
            var absent = site.Kit.Where(k => kit[k.kit] == null).Select(k => k.path).ToList();   // a lost material is CheckModel's: it stops the sites that wear it, no other
            if (model == null) absent.Add($"{site.Model} (run {site.Script})");
            foreach ((Object asset, string path) in new (Object, string)[] { (lantern, LANTERN_PATH), (dayNight, DAY_NIGHT), (glow, GLOW), (ladderConfig, LADDER_CONFIG), (ladderEvent, LADDER_EVENT), (ladderSkin, LadderVisualBuilder.HUT_SKIN) })
                if (asset == null) absent.Add(path);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {site.Prefab} left as it was.");
                return null;
            }

            var root = new GameObject(site.Name);
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (!CheckModel(site, source.transform, parts)) return null;
                var pieces = new GameObject(PIECES).transform;
                pieces.SetParent(root.transform, false);
                foreach (JToken token in parts["pieces"])
                {
                    var piece = (JObject)token;
                    GuardPostBuilder.BuildPiece(pieces, source.transform, piece, lantern, dayNight, glow, null);
                    Transform holder = pieces.Find((string)piece["name"]);
                    foreach (JToken lamp in piece["lamps"]) GuardPostBuilder.BuildLamp(holder, (JObject)lamp, dayNight, glow);
                    foreach (JToken ladder in piece["ladders"]) CampGatesBuilder.BuildLadder(holder, (JObject)ladder, ladderConfig, ladderEvent, ladderSkin);
                    if (piece["rocks"] is JArray rocks) FortSideEntranceBuilder.BuildRocks(holder, rocks, kit);
                    if (piece["plants"] is JArray plants) BuildPlants(holder, plants, kit);
                }
                foreach (JToken door in parts["doors"]) BuildDoors(pieces.Find((string)door["piece"]), (JObject)door);
                Object.DestroyImmediate(source);   // every mesh went to its piece
                foreach (Light light in pieces.GetComponentsInChildren<Light>(true))
                    foreach ((string name, Color color, float intensity, float range) in site.Lights)
                        if (light.transform.parent.name == name)
                        {
                            light.color = color;
                            light.intensity = intensity;
                            light.range = range;
                        }

                if (!AssetDatabase.IsValidFolder(site.PrefabFolder.TrimEnd('/')))
                {
                    Directory.CreateDirectory(site.PrefabFolder);
                    AssetDatabase.Refresh();
                }
                Dictionary<string, FightPitBuilder.Pose> edits = FightPitBuilder.HandEdits(site.Seated);
                FireEffectBuilder.Dress(root, site.Prefab);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, site.Prefab, out bool saved);
                if (saved) FightPitBuilder.Restore(edits, site.Seated);
                if (saved) GameLog.Info(TAG, $"Saved {site.Prefab} ({((JArray)parts["pieces"]).Count} pieces, {parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {site.Prefab}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal const string PLANTS = "Plants";
        private static readonly string[] KitLists = { "rocks", "plants" };

        private static bool IsKitList(Site site, JToken list) => list is JArray entries && entries.All(e => e is JObject entry
            && entry["kit"]?.Type == JTokenType.String && site.Kit.Any(k => k.kit == (string)entry["kit"])
            && GarrisonBuilder.IsNumbers(entry["position"], 3) && GarrisonBuilder.IsNumbers(entry["rotation"], 4) && GarrisonBuilder.IsNumbers(entry["scale"], 3)
            && entry["scale"].All(s => (float)s > 0f) && Mathf.Abs(entry["rotation"].Sum(r => (float)r * (float)r) - 1f) < 0.01f);

        /// <summary>Whether a piece holds the kit rocks and plants its entry lists, each where it says: a piece can be nothing else.</summary>
        private static bool SameKit(Transform holder, JToken piece)
        {
            foreach ((string list, string under) in new[] { (KitLists[0], FortSideEntranceBuilder.ROCKS), (KitLists[1], PLANTS) })
            {
                var entries = piece[list] as JArray;
                Transform built = holder.Find(under);
                int count = entries == null ? 0 : entries.Count;
                if ((built == null ? 0 : built.childCount) != count) return false;
                for (int i = 0; i < count; i++)
                {
                    Transform one = built.GetChild(i);
                    JToken turn = entries[i]["rotation"];
                    if (one.name != $"{(string)entries[i]["kit"]}_{i:00}" || Vector3.Distance(one.localPosition, GuardPostBuilder.Vector(entries[i]["position"])) > 0.01f
                        || Vector3.Distance(one.localScale, GuardPostBuilder.Vector(entries[i]["scale"])) > 0.01f
                        || Quaternion.Angle(one.localRotation, new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]).normalized) > 0.5f) return false;
                }
            }
            return true;
        }

        /// <summary>A piece's low plants under <c>Plants</c>: one mesh each, no collider, out of the bake.</summary>
        private static void BuildPlants(Transform piece, JArray plants, Dictionary<string, GameObject> kit)
        {
            if (plants.Count == 0) return;
            var holder = new GameObject(PLANTS).transform;
            holder.SetParent(piece, false);
            for (int i = 0; i < plants.Count; i++)
            {
                JToken entry = plants[i], turn = entry["rotation"];
                var name = (string)entry["kit"];
                Transform plant = Area1Wilds.PlantCopy(kit[name], 0, $"{name}_{i:00}", holder);
                plant.localPosition = GuardPostBuilder.Vector(entry["position"]);
                plant.localRotation = new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]);
                plant.localScale = GuardPostBuilder.Vector(entry["scale"]);
            }
        }

        /// <summary>
        /// A pair of leaves turned by the clock (<see cref="ClockDoors"/>): each mesh, modelled shut, hangs under its hinge with its own
        /// collider. The prefab stands as by day: open. The leaves stay out of the bake; an obstacle closes the doorway to NPCs at night.
        /// </summary>
        private static void BuildDoors(Transform piece, JObject door)
        {
            var holder = new GameObject((string)door["name"]);
            holder.transform.SetParent(piece, false);
            holder.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var clock = holder.AddComponent<ClockDoors>();
            var so = new SerializedObject(clock);
            SerializedProperty list = so.FindProperty("_leaves");
            var leaves = (JArray)door["leaves"];
            list.arraySize = leaves.Count;
            for (int i = 0; i < leaves.Count; i++)
            {
                Vector3 at = GuardPostBuilder.Vector(leaves[i]["hinge"]);
                var hinge = new GameObject("Hinge_" + (string)leaves[i]["mesh"]).transform;
                hinge.SetParent(holder.transform, false);
                hinge.localPosition = at;
                Transform mesh = piece.Find((string)leaves[i]["mesh"]);
                mesh.SetParent(hinge, false);
                mesh.localPosition = -at;
                var box = new GameObject("Box").AddComponent<BoxCollider>();
                box.transform.SetParent(hinge, false);
                box.transform.localPosition = GuardPostBuilder.Vector(leaves[i]["centre"]) - at;
                box.size = GuardPostBuilder.Vector(leaves[i]["size"]);
                hinge.localRotation = Quaternion.Euler(0f, (float)leaves[i]["openYaw"], 0f);
                list.GetArrayElementAtIndex(i).FindPropertyRelative("hinge").objectReferenceValue = hinge;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("openYaw").floatValue = (float)leaves[i]["openYaw"];
            }
            var obstacle = new GameObject("Obstacle").AddComponent<NavMeshObstacle>();
            obstacle.transform.SetParent(holder.transform, false);
            obstacle.transform.localPosition = GuardPostBuilder.Vector(door["obstacle"]["centre"]);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.zero;
            obstacle.size = GuardPostBuilder.Vector(door["obstacle"]["size"]);
            obstacle.carving = true;
            obstacle.enabled = false;
            so.FindProperty("_obstacle").objectReferenceValue = obstacle;
            so.FindProperty("_openHour").floatValue = (float)door["openHour"];
            so.FindProperty("_shutHour").floatValue = (float)door["shutHour"];
            so.FindProperty("_swingSeconds").floatValue = (float)door["swingSeconds"];
            so.FindProperty("_clearCentre").vector3Value = GuardPostBuilder.Vector(door["clear"]["centre"]);
            so.FindProperty("_clearSize").vector3Value = GuardPostBuilder.Vector(door["clear"]["size"]);
            foreach ((string field, string key, bool shown) in new[] { ("_shownShut", "shownShut", false), ("_shownOpen", "shownOpen", true) })
            {
                SerializedProperty objects = so.FindProperty(field);
                var names = (JArray)door[key];
                objects.arraySize = names.Count;
                for (int i = 0; i < names.Count; i++)
                {
                    GameObject part = piece.Find((string)names[i]).gameObject;
                    part.SetActive(shown);
                    objects.GetArrayElementAtIndex(i).objectReferenceValue = part;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null) return false;
            GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
            return true;
        }

        /// <summary>The library's slots (Wh_*) point at the same camp materials as the warehouse's, except <see cref="Slots"/> and the site's own.</summary>
        private static void Remap(Site site)
        {
            var source = AssetImporter.GetAtPath(REMAP_SOURCE) as ModelImporter;
            var target = AssetImporter.GetAtPath(site.Model) as ModelImporter;
            if (source == null || target == null) return;
            var wanted = new Dictionary<string, Object>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
                if (pair.Key.type == typeof(Material) && pair.Value != null) wanted[pair.Key.name] = pair.Value;
            foreach ((string slot, string material) in Slots.Concat(site.OwnSlots))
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
        private static bool CheckModel(Site site, Transform model, JObject parts)
        {
            bool complete = true;
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    string name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{site.Model}' has no object '{name}'; {site.Prefab} left as it was.");
                        complete = false;
                        continue;
                    }
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && (SiteInteriors.IsCampOrKit(material.name) || site.OwnSlots.Any(o => Path.GetFileNameWithoutExtension(o.material) == material.name))) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether a prefab can stand for its graybox: it exists with what it was built from, the parts file reads, and the layout still
        /// has every feature where the model was built for. False, with what is wrong, otherwise.
        /// </summary>
        public static bool CanSeat(Site site, Dictionary<string, JObject> features, out string problem)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(site.Prefab);
            if (prefab == null)
            {
                problem = $"{site.Prefab} not found (run {site.Command})";
                return false;
            }
            // The prefab outlives what it was built from: without the model or a material it would stand as colliders with nothing drawn.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(site.Model) == null)
            {
                problem = $"missing: {site.Model} (run {site.Script})";
                return false;
            }
            JObject parts = GuardPostBuilder.ReadParts(site.Parts);
            if (!TryRead(site, parts, out Facts facts, out problem))
            {
                problem = $"{site.Parts}: {problem} (rerun {site.Script})";
                return false;
            }
            Transform pieces = prefab.transform.Find(PIECES);
            if (pieces == null || !BuiltFrom(site, pieces, parts, true, out _))
            {
                problem = $"{site.Prefab} was not built from {site.Parts} (run {site.Command})";
                return false;
            }
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.Exists(renderer.sharedMaterials, m => m == null))
                {
                    problem = $"{site.Prefab}: '{renderer.name}' has lost a material";
                    return false;
                }
            foreach ((string feature, Vector2 at) in facts.Plots)
                if (!features.TryGetValue(feature, out JObject plot) || !Area1BlockoutBuilder.HasPosition(plot) || Vector2.Distance(Area1BlockoutBuilder.Position(plot), at) > POSE_TOLERANCE)
                {
                    problem = $"the layout no longer has '{feature}' at {at}, where {site.Name} was built for: move it back, or change {site.Script} and rebuild";
                    return false;
                }
            return true;
        }

        /// <summary>Stands the sites that can be seated under <paramref name="farm"/>. Gives the ones that can't, with an error naming why: their graybox is still to be built.</summary>
        internal static HashSet<Site> SeatAll(Transform farm, Dictionary<string, JObject> features)
        {
            var left = new HashSet<Site>();
            foreach (Site site in Sites)
            {
                if (CanSeat(site, features, out string problem))
                {
                    Instantiate(site, farm);
                    continue;
                }
                GameLog.Error(TAG, $"{problem}: built the graybox of {site.Name} instead.");
                left.Add(site);
            }
            return left;
        }

        /// <summary>Whether the fields' pushed-over hurdle lies where the wolves' drag trail starts (<c>wilds.json</c>).</summary>
        internal static bool TrampledAt(Vector2 trail) =>
            TryRead(Fields, GuardPostBuilder.ReadParts(Fields.Parts), out Facts facts, out _) && Vector2.Distance(new Vector2(facts.Anchor("trampled")[0], facts.Anchor("trampled")[2]), trail) < 2.5f;

        /// <summary>A generated prefab's root stands at the world's origin, whatever an edit saved for it says (the pieces under it are what a hand edit moves).</summary>
        internal static void Seat(Transform farm)
        {
            foreach (Site site in Sites)
            {
                Transform root = farm.Find(site.Root);
                if (root == null) continue;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.localScale = Vector3.one;
            }
        }

        private static void Instantiate(Site site, Transform farm)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(site.Prefab), farm);
            instance.name = site.Root;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Farm")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Farm Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Settles the hand-owned objects of the farm <b>as it stands in the scene</b>, so after moving a piece by hand, run it again. The
        /// first time, a prefab takes the place of its graybox under <c>Farm</c> (what a Sites run does too). The barn's back hatch and its
        /// latch, under <c>Camp/Farm</c>, are hung in the doorway of the barn; the house's furniture goes under <c>Camp/Farm/Interior</c>
        /// (<see cref="SiteInteriors"/>). The restricted areas are hand-owned: built only when missing,
        /// and only <see cref="ResetAreas"/> rebuilds them. Everything is checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            GameObject farm = GameObject.Find("/Area1_Blockout/" + PARENT), areas = GameObject.Find(AREAS), camp = GameObject.Find(CAMP_FARM);
            if (farm == null) missing.Add("/Area1_Blockout/" + PARENT);
            if (areas == null) missing.Add(AREAS);
            if (camp == null) missing.Add(CAMP_FARM);
            if (Terrain.activeTerrain == null) missing.Add("the terrain (switched off?)");
            var company = Load<ScriptableObject>(COMPANY, missing);
            var door = Load<GameObject>(DOOR_PATH, missing);
            var latch = Load<Material>(MATERIALS + "M_Camp_HutShellDark.mat", missing);
            var hide = Load<Material>("Assets/_Game/Art/Materials/Blockout_Timber.mat", missing);
            SiteInteriors.Check(SiteInteriors.Farm, missing);
            if (!Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out string problem)) missing.Add(problem);
            var toSeat = new List<Site>();
            var facts = new Dictionary<Site, Facts>();   // the sites to settle: one that can't be is left as it stands, alone
            var left = new List<string>();
            if (missing.Count == 0)
                foreach (Site site in Sites)
                {
                    if (farm.transform.Find(site.Root) != null)
                    {
                        if (SeatedPieces(site, left, out Facts read) != null) facts[site] = read;
                        continue;
                    }
                    if (!CanSeat(site, features, out problem)) left.Add(problem);
                    else if (TryRead(site, GuardPostBuilder.ReadParts(site.Parts), out Facts fresh, out _))
                    {
                        facts[site] = fresh;
                        toSeat.Add(site);
                    }
                }
            foreach (string reason in left) GameLog.Error(TAG, $"One site is left as it stands: {reason}.");
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            foreach (Site site in toSeat)
            {
                foreach (string name in site.Graybox)
                    if (farm.transform.Find(name) is Transform old && old != null) Object.DestroyImmediate(old.gameObject);
                Instantiate(site, farm.transform);
            }
            if (facts.ContainsKey(Yard) && farm.transform.Find(HERD) == null)
            {
                Vector2 At(string piece) => new Vector2(Pieces(farm.transform, Yard).Find(piece).position.x, Pieces(farm.transform, Yard).Find(piece).position.z);
                Area1Farm.BuildHerd(At("OxByre"), At("OxPaddock"), Terrain.activeTerrain, hide, farm.transform);
            }
            if (facts.ContainsKey(Barn)) HangHatch(camp.transform, Pieces(farm.transform, Barn).Find(BARN_PIECE), facts[Barn], door, latch);
            int built = 0, kept = 0;
            foreach (Site site in facts.Keys)
                foreach (Area area in facts[site].Restricted)
                    if (BuildArea(areas.transform, area, Pieces(farm.transform, site).Find(area.Box.Piece), company, false)) built++;
                    else kept++;
            string furnished = facts.ContainsKey(House) ? SiteInteriors.Place(SiteInteriors.Farm) : "the house left alone";
            EditorSceneManager.MarkSceneDirty(farm.scene);
            GameLog.Info(TAG, $"Farm settled: {toSeat.Count} prefab(s) placed over the graybox, the barn's hatch and latch hung; {furnished}; {built} restricted area(s) built, {kept} left as they are "
                              + "(hand-owned; Tools/World/Reset Farm Restricted Areas rebuilds them). Rebake and save.");
            return left.Count == 0;
        }

        /// <summary>Rebuilds the farm's restricted areas round their rooms as they stand, and touches nothing else. Never saves.</summary>
        internal static bool ResetAreas()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            GameObject farm = GameObject.Find("/Area1_Blockout/" + PARENT), areas = GameObject.Find(AREAS);
            if (farm == null) missing.Add("/Area1_Blockout/" + PARENT);
            if (areas == null) missing.Add(AREAS);
            var company = Load<ScriptableObject>(COMPANY, missing);
            var facts = new Dictionary<Site, Facts>();
            foreach (Site site in Sites)
            {
                if (TryRead(site, GuardPostBuilder.ReadParts(site.Parts), out Facts plan, out _) && plan.Restricted.Length == 0) continue;
                if (SeatedPieces(site, missing, out Facts read) != null) facts[site] = read;
            }
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            int built = 0;
            foreach (Site site in facts.Keys)
                foreach (Area area in facts[site].Restricted)
                    if (BuildArea(areas.transform, area, Pieces(farm.transform, site).Find(area.Box.Piece), company, true)) built++;
            EditorSceneManager.MarkSceneDirty(farm.scene);
            GameLog.Info(TAG, $"The farm's {built} restricted area(s) rebuilt round their rooms. Save the scene.");
            return true;
        }

        private static T Load<T>(string path, List<string> missing) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) missing.Add(path);
            return asset;
        }

        private static Transform Pieces(Transform farm, Site site) => farm.Find(site.Root + "/" + PIECES);

        /// <summary>A site's pieces as they stand in the scene, or null with what is wrong added to <paramref name="missing"/>.</summary>
        private static Transform SeatedPieces(Site site, List<string> missing, out Facts facts)
        {
            if (!TryRead(site, GuardPostBuilder.ReadParts(site.Parts), out facts, out string problem))
            {
                missing.Add($"{site.Parts}: {problem}");
                return null;
            }
            GameObject seated = GameObject.Find(site.Seated);
            Transform pieces = seated == null ? null : seated.transform.Find(PIECES);
            if (pieces == null)
            {
                missing.Add($"{site.Seated}/{PIECES} (switched off? switch it on; otherwise run Tools/World/Build Area 1 Sites)");
                return null;
            }
            Transform root = seated.transform;
            if (root.position.magnitude > POSE_TOLERANCE || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.5f || Vector3.Distance(root.lossyScale, Vector3.one) > 0.001f)
            {
                missing.Add($"{site.Seated} at the world's origin, not turned or scaled (move the pieces, not the root)");
                return null;
            }
            if (!BuiltFrom(site, pieces, facts.Parts, false, out string stale))
            {
                missing.Add($"the piece '{stale}' as {site.Parts} has it (deleted by hand? put it back; otherwise run Tools/World/Build Farm Prefabs)");
                return null;
            }
            string[] off = site.Needed.Where(name => !pieces.Find(name).gameObject.activeInHierarchy).ToArray();
            if (off.Length == 0) return pieces;
            missing.Add($"{site.Seated}/{PIECES}: {string.Join(", ", off)} switched on");
            return null;
        }

        /// <summary>
        /// The barn's back hatch: the game's own door, barred. From the lane nothing opens it; from inside its latch (its +z into the
        /// barn) lifts the bar, and it stays unbarred (saved). Found again by name on a rerun.
        /// </summary>
        private static void HangHatch(Transform camp, Transform barn, Facts facts, GameObject doorPrefab, Material latchMaterial)
        {
            Transform door = camp.Find(HATCH);
            if (door == null)
            {
                door = ShortMeasureBuilder.NewDoor(camp, doorPrefab, HATCH, HATCH_SAVE_ID);
                var lockSo = new SerializedObject(door.GetComponent<Lockable>());
                lockSo.FindProperty("_isLocked").boolValue = true;
                lockSo.FindProperty("_isBarred").boolValue = true;
                lockSo.FindProperty("_requiredSkill").objectReferenceValue = null;
                lockSo.FindProperty("_lockedPrompt").stringValue = "Barred";
                lockSo.ApplyModifiedPropertiesWithoutUndo();
            }
            door.localScale = new Vector3(1f, 1.06f, 1f);   // the leaf is 2.01 m high, the doorway 2.12
            Set(door, barn, facts.Anchor("hingeHatch"));

            Transform latch = camp.Find(HATCH_LATCH);
            if (latch == null)
            {
                latch = new GameObject(HATCH_LATCH) { layer = LayerMask.NameToLayer("Interactable") }.transform;
                latch.SetParent(camp, false);
                var collider = latch.gameObject.AddComponent<BoxCollider>();
                collider.size = LatchSize + new Vector3(0f, 0.12f, 0.04f);   // a little larger than the bar, easier to focus
                collider.isTrigger = true;
                latch.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "Bar";
                bar.layer = latch.gameObject.layer;
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.transform.SetParent(latch, false);
                bar.transform.localScale = LatchSize;
                bar.GetComponent<MeshRenderer>().sharedMaterial = latchMaterial;
                var newSo = new SerializedObject(latch.gameObject.AddComponent<DoorLatch>());
                newSo.FindProperty("_interactPrompt").stringValue = "Lift the bar";
                newSo.ApplyModifiedPropertiesWithoutUndo();
            }
            // On every run: a door deleted and hung again would leave the latch without one, and nothing else opens a bar.
            var latchSo = new SerializedObject(latch.GetComponent<DoorLatch>());
            latchSo.FindProperty("_door").objectReferenceValue = door.GetComponent<DoorInteractable>();
            Transform across = latch.Find("Bar");
            latchSo.FindProperty("_shownWhileLocked").objectReferenceValue = across == null ? null : across.gameObject;
            latchSo.ApplyModifiedPropertiesWithoutUndo();
            Set(latch, barn, facts.Anchor("latchHatch"));
        }

        private static void Set(Transform target, Transform piece, float[] anchor)
        {
            target.SetPositionAndRotation(piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2])), Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        /// <summary>
        /// A restricted area of one trigger box, the Company's, at every hour or between two. An existing one is hand-owned and left alone
        /// unless <paramref name="reset"/>. True when built.
        /// </summary>
        private static bool BuildArea(Transform areas, Area entry, Transform piece, ScriptableObject company, bool reset)
        {
            GarrisonBuilder.AreaBox box = entry.Box;
            Transform old = areas.Find(box.Area);
            if (old != null && !reset)
            {
                Transform stands = old.Find(box.Name);
                if (stands == null || Vector3.Distance(stands.position, piece.TransformPoint(box.Centre)) > POSE_TOLERANCE || Quaternion.Angle(stands.rotation, piece.rotation) > 0.5f
                    || !stands.TryGetComponent(out BoxCollider shape) || Vector3.Distance(shape.size, box.Size) > POSE_TOLERANCE)
                    GameLog.Warn(TAG, $"{box.Area} does not fill its room in {box.Piece} any more: move its box, or run Tools/World/Reset Farm Restricted Areas.");
                return false;
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(box.Area) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.SetPositionAndRotation(piece.position, piece.rotation);
            var part = new GameObject(box.Name) { layer = area.layer };
            part.transform.SetParent(area.transform, false);
            part.transform.localPosition = box.Centre;
            var collider = part.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = box.Size;
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            so.FindProperty("_ownerEntities").arraySize = 0;
            SerializedProperty owners = so.FindProperty("_ownerFactions");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = company;
            so.FindProperty("_useHours").boolValue = entry.Hours != null;
            if (entry.Hours != null)
            {
                so.FindProperty("_startHour").intValue = Mathf.RoundToInt(entry.Hours[0]);
                so.FindProperty("_endHour").intValue = Mathf.RoundToInt(entry.Hours[1]);
            }
            so.FindProperty("_legalWhile").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
