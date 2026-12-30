using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Inventory;
using Game.Progression;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.World
{
    /// <summary>
    /// The dungeon under the fort's bailey, behind the underkeep's gate, a generated prefab built round a Blender model
    /// (<c>Art/Environment/Fort/models/fort dungeon</c>): the everyday level (gallery, lock-ups, turnkey, clothes store, the willing men's
    /// hall, the stair up to its shelter), the deep level under it (post, cells, workroom, waking room, study, lime room) and the ladder that joins
    /// them. One object per piece under <c>Pieces</c>; the doors with their locks and the lamps are in the prefab. The scene's root is
    /// hand-owned: <see cref="Place"/> stands it once, and settles what a prefab can't hold (the stair's terrain hole, the restricted ground,
    /// the look, the named spots, the dry pocket in the valley's water).
    /// </summary>
    public static class FortDungeonBuilder
    {
        private const string TAG = "[FortDungeonBuilder]";
        internal const string ROOT = "FortDungeon", SEATED = "/Area1_Blockout/" + ROOT, PIECES = "Pieces";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/FortDungeon/FortDungeon.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Fort/models/fort dungeon/";
        private const string MODEL_PATH = MODEL_FOLDER + "FortDungeon.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "FortDungeon.json";
        private const string SCRIPT = "build_fort_dungeon.py";
        internal const int VERSION = 1;
        private const string CAMP = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string CAVE_TEXTURES = "Assets/_Game/Art/Environment/Cave/Textures/";
        private const string BAND = FortWallsBuilder.MATERIALS + "M_Fort_WornBand.mat";
        private const string FORT_TEXTURES = "Assets/_Game/Art/Environment/Fort/Textures/";
        private const string BLOCKS = FortWallsBuilder.MATERIALS + "M_Fort_DungeonBlocks.mat", STONE = FortWallsBuilder.MATERIALS + "M_Fort_DungeonStone.mat";
        private const string RUBBLE = FortWallsBuilder.MATERIALS + "M_Fort_DungeonRubble.mat", STRAW = FortWallsBuilder.MATERIALS + "M_Fort_DungeonStraw.mat";
        private const string FLAME = FortWallsBuilder.MATERIALS + "M_Fort_LanternFlame.mat";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const string LADDER_SKINS = "Assets/_Game/Data/World/Ladders/LadderSkin_";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Door Base.prefab";   // no leaf of its own: the model's goes on it
        private const string IRON = CAMP + "M_Camp_Iron.mat";
        private const string EXPERT = "Assets/_Game/Data/Skills/Lockpicking/Skill_Expert_Lockpicking.asset";
        private const string KEYS = "Assets/_Game/Data/Items/Quest/";
        internal const string KEY_GATE = KEYS + "Key_FortDungeon.asset", KEY_CELLS = KEYS + "Key_FortDungeonCells.asset", KEY_DEEP = KEYS + "Key_FortDungeonDeep.asset";
        internal const string SAVE_ID = "area1-fort-dungeon-";
        internal const string DOOR = "Door", LATCH = "Latch";
        private const string DOOR_PIECE = "Door_";   // what every door's piece is called after; the rest of the name makes its save id

        private const string TERRAIN = "/Terrain_StartingArea", AREA = "/Area1_Blockout", AREAS = "/RestrictedAreas", CAMP_ROOT = "/Camp", LOOKS = "/Environment/LookVolumes";
        private const string SPOTS = "/NpcRoutineSpots", WATER = "/Environment/Water_Volume", UNDERKEEP_BARS = "/Area1_Blockout/Fort/Pieces/Underkeep/Colliders/Bars";
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        internal const string AREA_UPPER = "RA_FortDungeon", AREA_DEEP = "RA_FortDungeonDeep";
        internal const string LOOK_UPPER = "FortDungeon", LOOK_DEEP = "FortDungeonDeep";
        internal const string SPOT = "Spot_Dungeon_";
        private const float LOOK_BLEND = 1f, LOOK_PRIORITY = 1f;
        private const string LOOK_PATH = "Assets/_Game/Data/Look/Look_FortDungeon.asset";
        private const float POSE_TOLERANCE = 0.05f;
        // The cold light that seems to come off the stone: weak lights without shadows, so a cell between two lamps can still be read.
        internal const string FILL = "Fill_";
        private const string ROOM = "room", ROOM_WAY = "roomWay", ROOM_CELL = "roomCell", ROOM_LOCKUP = "roomLockup", SHELL_UPPER = "Shell_Upper", SHELL_DEEP = "Shell_Deep";
        private const string FLAME_PART = "Flame", STAND_LAMP = "Stand_Lamp";
        /// <summary>A lantern on a stand lights a large room on its own: brighter, further, and its near plane past the lantern and the tray under it.</summary>
        private const float STAND_INTENSITY = 11f, STAND_RANGE = 10f, STAND_NEAR = 0.34f;
        private const float FILL_SPACING = 7f, FILL_DROP = 0.7f;
        private static readonly Color FILL_COLOR = new Color(0.86f, 0.95f, 0.93f);
        private static readonly (float intensity, float range) FILL_ROOM = (2.2f, 8f), FILL_CELL = (1.7f, 4.5f);

        // World heights an eye can have while it still sees a lamp of the level. The stair down shows its lamps to both.
        private const float UPPER_EYE_TOP = 9f, UPPER_EYE_BOTTOM = -1.2f, DEEP_EYE_TOP = -1f, STAIR_EYE_TOP = 5.2f;
        private const float DEEP_LAMP_UNDER = -1.4f;                 // a lamp lower than this hangs on the deep level
        private static readonly Vector3 LatchSize = new Vector3(0.34f, 0.05f, 0.035f);

        /// <summary>The model's own slots; the timber and iron are the camp's (Wh_*), the furniture the interior kit's (In_*).</summary>
        internal static readonly (string slot, string material)[] OwnSlots =
        {
            ("Fd_Blanket", InteriorKitBuilder.MATERIALS + "M_Int_WoolGrey.mat"), ("Fd_Straw", STRAW), ("Fd_Sack", InteriorKitBuilder.MATERIALS + "M_Int_Sack.mat"),
            ("Fd_Leather", InteriorKitBuilder.MATERIALS + "M_Int_Leather.mat"), ("Fd_Linen", InteriorKitBuilder.MATERIALS + "M_Int_Linen.mat"), ("Fd_Moss", CAMP + "M_Camp_RoofMoss.mat"), ("Fd_Band", BAND),
            ("Fd_Block", BLOCKS), ("Fd_Wax", InteriorKitBuilder.MATERIALS + "M_Int_Wax.mat"), ("Fd_Flame", FLAME),
            ("Ft_Worn", STONE), ("Ft_Old", RUBBLE),   // the dungeon's own stone in place of the fort walls'
        };

        /// <summary>What the parts file may write as a door's lock. The cells open to the turnkey's key or to an expert's lockpicks, like the gate.</summary>
        internal const string LOCK_NONE = "none", LOCK_PICKED = "key or expert lockpicking", LOCK_CELLS = "turnkey's key", LOCK_KEY = "key only", LOCK_LATCH = "opens from the ladder's side only";
        private static readonly string[] Locks = { LOCK_NONE, LOCK_PICKED, LOCK_CELLS, LOCK_KEY, LOCK_LATCH };

        /// <summary>The pieces that make the rooms. The ground, the boxes and the doors are tied to them: they can't be moved by hand.</summary>
        private static readonly string[] FixedPrefixes = { "Shell_", "Stair_", "Front_", DOOR_PIECE, "Workroom_Table" };
        internal static bool IsFixed(string piece) => System.Array.Exists(FixedPrefixes, p => piece.StartsWith(p, System.StringComparison.Ordinal));

        /// <summary>The spots that stand at a piece the user can move, and follow it on a rerun.</summary>
        private static readonly (string spot, string piece)[] SpotPieces = { ("Turnkey", "Turnkey_Table"), ("Mage_Study", "Study_Desk") };

        private static readonly string[] BoxAnchors = { "lookUpper", "lookDeep", "pocket" };   // world x, x, z, z, y, y

        public struct Door
        {
            public string Name, Lock;
            /// <summary>World: the hinge, at the floor.</summary>
            public Vector3 Hinge;
            /// <summary>From the hinge to the leaf's free edge.</summary>
            public Vector3 Along;
            public float Width, Height;
            /// <summary>The door prefab's leaf runs along its +X.</summary>
            public float Yaw => Mathf.Atan2(-Along.z, Along.x) * Mathf.Rad2Deg;
        }

        public struct Facts
        {
            public Vector3 Origin;
            public Door[] Doors;
            /// <summary>World positions.</summary>
            public (string name, Vector3 at, float yaw)[] Spots;
            public JArray Holes;
            public (string name, Vector3 centre, Vector3 size)[] Restricted;
            public JObject Anchors;

            public Bounds Box(string anchor)
            {
                var a = (JArray)Anchors[anchor];
                var bounds = new Bounds();
                bounds.SetMinMax(new Vector3((float)a[0], (float)a[4], (float)a[2]), new Vector3((float)a[1], (float)a[5], (float)a[3]));
                return bounds;
            }
        }

        // ------------------------------------------------------------------------------ parts file

        /// <summary>Reads the dungeon's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out Facts facts, out string problem)
        {
            facts = default;
            problem = null;
            if (parts == null) problem = "no parts file";
            else if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) problem = $"'version' must be {VERSION}";
            else if (!FortWallsBuilder.TryPoint(parts["centre"], out _) || !GuardPostBuilder.IsNumber(parts["baseWorldY"])) problem = "'centre' must be [x, z], with 'baseWorldY' a number";
            if (problem != null || !GuardPostBuilder.TryReadPieces(parts, out HashSet<string> pieces, out problem)) return false;
            FortWallsBuilder.TryPoint(parts["centre"], out Vector2 centre);

            foreach (JToken piece in parts["pieces"])
            {
                foreach (JToken lantern in piece["lanterns"])
                    if (lantern["allHours"] is { } always && always.Type != JTokenType.Boolean)
                    {
                        problem = $"piece '{piece["name"]}': a lantern's 'allHours' must be true or false";
                        return false;
                    }
                foreach (JToken inner in piece["ladders"] as JArray ?? new JArray())
                    if (!(inner is JObject ladder) || !FortWallsBuilder.IsText(ladder["name"]) || !FortWallsBuilder.IsVector(ladder["position"]) || !GuardPostBuilder.IsNumber(ladder["yaw"])
                        || !GuardPostBuilder.IsNumber(ladder["height"]) || !GuardPostBuilder.IsNumber(ladder["half"]) || !FortWallsBuilder.IsText(ladder["skin"]) || (float)ladder["height"] < 1f)
                    {
                        problem = $"piece '{piece["name"]}': every ladder needs name, position [x, y, z], yaw, height (1 m or more), half and skin";
                        return false;
                    }
                foreach (JToken inner in piece["links"] as JArray ?? new JArray())
                    if (!(inner is JObject link) || !FortWallsBuilder.IsText(link["name"]) || !FortWallsBuilder.IsVector(link["start"]) || !FortWallsBuilder.IsVector(link["end"]) || !GuardPostBuilder.IsNumber(link["width"]))
                    {
                        problem = $"piece '{piece["name"]}': every link needs name, start, end [x, y, z] and width";
                        return false;
                    }
            }

            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            var boxAnchors = new List<string>(BoxAnchors);
            foreach (JProperty anchor in anchors.Properties())
                if (anchor.Name.StartsWith(ROOM, System.StringComparison.Ordinal)) boxAnchors.Add(anchor.Name);
            foreach (string name in boxAnchors)
                if (!(anchors[name] is JArray box) || box.Count != 6 || !GuardPostBuilder.AllNumbers(box) || (float)box[1] <= (float)box[0] || (float)box[3] <= (float)box[2] || (float)box[5] <= (float)box[4])
                {
                    problem = $"anchor '{name}' must be [x, x, z, z, y, y], each pair rising";
                    return false;
                }

            foreach (string needed in new[] { SHELL_UPPER, SHELL_DEEP }.Concat(SpotPieces.Select(s => s.piece)))
                if (!pieces.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }

            if (!TryReadDoors(parts, pieces, out Door[] doors, out problem)) return false;

            if (!(parts["spots"] is JArray spotList) || spotList.Count == 0)
            {
                problem = "no list 'spots'";
                return false;
            }
            var spots = new (string, Vector3, float)[spotList.Count];
            var seen = new HashSet<string>();
            for (int i = 0; i < spots.Length; i++)
            {
                if (!(spotList[i] is JObject spot) || !FortWallsBuilder.IsText(spot["name"]) || !FortWallsBuilder.IsVector(spot["world"]) || !GuardPostBuilder.IsNumber(spot["yaw"]) || !seen.Add((string)spot["name"]))
                {
                    problem = "every spot needs a name of its own, world [x, y, z] and yaw";
                    return false;
                }
                spots[i] = ((string)spot["name"], GuardPostBuilder.Vector(spot["world"]), (float)spot["yaw"]);
            }

            if (!(parts["holes"] is JArray holes) || holes.Count == 0)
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
            var restricted = new (string, Vector3, Vector3)[boxes.Count];
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!(boxes[i] is JObject box) || !FortWallsBuilder.IsText(box["name"]) || !FortWallsBuilder.IsVector(box["centre"]) || !FortWallsBuilder.IsVector(box["size"])
                    || !(IsUpper((string)box["name"]) || ((string)box["name"]).StartsWith("Deep_", System.StringComparison.Ordinal)))
                {
                    problem = "every restricted box needs centre and size [x, y, z], and a name that starts with Upper_ or Deep_";
                    return false;
                }
                restricted[i] = ((string)box["name"], GuardPostBuilder.Vector(box["centre"]), GuardPostBuilder.Vector(box["size"]));
            }

            facts = new Facts { Origin = new Vector3(centre.x, (float)parts["baseWorldY"], centre.y), Doors = doors, Spots = spots, Holes = holes, Restricted = restricted, Anchors = anchors };
            return true;
        }

        private static bool TryReadDoors(JObject parts, HashSet<string> pieces, out Door[] doors, out string problem)
        {
            doors = null;
            if (!(parts["doors"] is JArray list) || list.Count == 0)
            {
                problem = "no list 'doors'";
                return false;
            }
            doors = new Door[list.Count];
            var seen = new HashSet<string>();
            for (int i = 0; i < doors.Length; i++)
            {
                if (!(list[i] is JObject door) || !FortWallsBuilder.IsText(door["name"]) || !FortWallsBuilder.IsVector(door["hinge"]) || !FortWallsBuilder.TryPoint(door["along"], out Vector2 along) || along.sqrMagnitude < 0.5f
                    || !GuardPostBuilder.IsNumber(door["width"]) || !GuardPostBuilder.IsNumber(door["height"]) || (float)door["width"] <= 0f || (float)door["height"] <= 0f)
                {
                    problem = "every door needs name, hinge [x, y, z], along [x, z], width and height";
                    return false;
                }
                var name = (string)door["name"];
                if (!name.StartsWith(DOOR_PIECE, System.StringComparison.Ordinal) || !pieces.Contains(name) || !seen.Add(name))
                {
                    problem = $"door '{name}' needs a piece of that name, one door a piece, and a name that starts with {DOOR_PIECE}";
                    return false;
                }
                if (!FortWallsBuilder.IsText(door["lock"]) || System.Array.IndexOf(Locks, (string)door["lock"]) < 0)
                {
                    problem = $"door '{name}': the lock '{door["lock"]}' is none of: {string.Join(", ", Locks)}";
                    return false;
                }
                doors[i] = new Door
                {
                    Name = name, Lock = (string)door["lock"], Hinge = GuardPostBuilder.Vector(door["hinge"]), Along = new Vector3(along.x, 0f, along.y).normalized,
                    Width = (float)door["width"], Height = (float)door["height"],
                };
            }
            problem = null;
            return true;
        }

        internal static bool IsUpper(string box) => box.StartsWith("Upper_", System.StringComparison.Ordinal);

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Fort Dungeon Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. Everything it needs is checked first: when something is missing or malformed the
        /// prefab (and the scene instance that follows it) is left as it was, and the error names it.
        /// </summary>
        internal static GameObject Build()
        {
            if (Busy()) return null;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                return null;
            }
            var absent = new List<string>();
            T Load<T>(string path, string note = "") where T : Object
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset == null) absent.Add(path + note);
                return asset;
            }
            bool Complete()
            {
                if (absent.Count == 0) return true;
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return false;
            }
            if (!File.Exists(MODEL_PATH)) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            var lantern = Load<GameObject>(LANTERN_PATH);
            var dayNight = Load<DayNightConfigSO>(DAY_NIGHT);
            var glow = Load<Material>(GLOW);
            var iron = Load<Material>(IRON);
            var ladderConfig = Load<LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = Load<GameEventSO_LadderRequest>(LADDER_EVENT);
            var doorPrefab = Load<GameObject>(DOOR_PATH);
            var expert = Load<SkillSO>(EXPERT);
            var skins = new Dictionary<string, LadderSkinSO>();
            foreach (JToken piece in parts["pieces"])
                foreach (JToken ladder in piece["ladders"] as JArray ?? new JArray())
                    if (!skins.ContainsKey((string)ladder["skin"])) skins[(string)ladder["skin"]] = Load<LadderSkinSO>(LADDER_SKINS + ladder["skin"] + ".asset");
            if (doorPrefab != null && (doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null || doorPrefab.transform.Find("Visual") == null || doorPrefab.transform.Find("NavCut") == null))
                absent.Add(DOOR_PATH + " (with DoorInteractable, Lockable, Visual and NavCut)");
            if (!Complete()) return null;   // before the first asset is made or imported

            MakeBand(absent);
            MakeStone(absent);
            MakeLook(absent);
            if (absent.Count == 0 && !FortWallsBuilder.BuildMaterials()) absent.Add("the fort's materials (see the error above)");
            if (!Complete()) return null;
            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            GuardPostBuilder.Remap(MODEL_PATH);
            RemapOwn(absent);
            SiteInteriors.RemapInside(MODEL_PATH);
            var model = Load<GameObject>(MODEL_PATH, $" (run {SCRIPT})");
            if (!Complete()) return null;
            (KeyItemSO gate, KeyItemSO cells, KeyItemSO deep) keys = MakeKeys();

            var root = new GameObject(ROOT);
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
                    Transform built = pieces.Find((string)piece["name"]);
                    Transform flame = built.Find(FLAME_PART);
                    if (flame != null) flame.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // the light stands beside it
                    foreach (JToken ladder in piece["ladders"] as JArray ?? new JArray())
                        CampGatesBuilder.BuildLadder(built, (JObject)ladder, ladderConfig, ladderEvent, skins[(string)ladder["skin"]]);
                    foreach (JToken link in piece["links"] as JArray ?? new JArray()) FortWallsBuilder.BuildLink(built, (JObject)link);
                    foreach (JToken point in piece["lanterns"])
                        if ((bool?)point["allHours"] == true) LightForever(root.transform, built.Find((string)point["name"]), facts.Origin.y, built.name.StartsWith("Lamp_Stair", System.StringComparison.Ordinal));
                }
                BuildFills(root.transform, pieces, parts, facts.Origin);
                foreach (Door door in facts.Doors) HangDoor(pieces.Find(door.Name), door, doorPrefab, expert, keys, iron);
                Object.DestroyImmediate(source);   // every mesh went to its piece

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({((JArray)parts["pieces"]).Count} pieces, {facts.Doors.Length} doors, {parts.Value<int?>("total")} triangles)");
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

        /// <summary>The workroom's inscription: the cave's marks in the tone of the worn blocks round them. Made only when missing.</summary>
        private static void MakeBand(List<string> absent)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(BAND) != null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(CAVE_TEXTURES + "T_Cave_Inscription.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(CAVE_TEXTURES + "T_Cave_CutStone_N.png");
            if (lit == null) absent.Add("shader 'Universal Render Pipeline/Lit'");
            if (map == null) absent.Add(CAVE_TEXTURES + "T_Cave_Inscription.png");
            if (normal == null) absent.Add(CAVE_TEXTURES + "T_Cave_CutStone_N.png");
            if (lit == null || map == null || normal == null) return;
            var material = new Material(lit) { name = Path.GetFileNameWithoutExtension(BAND) };
            material.SetColor("_BaseColor", new Color(0.83f, 0.84f, 0.84f));
            material.SetTexture("_BaseMap", map);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.6f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.18f);
            material.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(material, BAND);
        }

        /// <summary>The three keys, each made only when missing. Nobody holds one yet: the quests of the place give them.</summary>
        private static (KeyItemSO, KeyItemSO, KeyItemSO) MakeKeys()
        {
            return (Make(KEY_GATE, "Fort Dungeon Key", "A long iron key with the Company's stamp. It opens the gate under the keep and the shelter door in the bailey.", "Item_Key_QuarrySouthDoor"),
                Make(KEY_CELLS, "Turnkey's Key", "A worn key on a ring. It opens every cell in the fort's dungeon.", "Key_WarehouseCellar"),
                Make(KEY_DEEP, "Deep Door Key", "A small black key, kept oiled. It opens the door at the foot of the dungeon's stair.", "Key_GangBasement"));

            KeyItemSO Make(string path, string name, string description, string iconFrom)
            {
                var key = AssetDatabase.LoadAssetAtPath<KeyItemSO>(path);
                if (key != null) return key;
                key = ScriptableObject.CreateInstance<KeyItemSO>();
                key.itemId = System.Guid.NewGuid().ToString("N");
                key.itemName = name;
                key.description = description;
                var other = AssetDatabase.LoadAssetAtPath<ItemSO>(KEYS + iconFrom + ".asset");
                if (other != null) key.icon = other.icon;
                else GameLog.Warn(TAG, $"{KEYS}{iconFrom}.asset not found: {name} has no icon.");
                key.maxStacks = 1;
                key.buyValue = 0;
                key.sellValue = 0;
                AssetDatabase.CreateAsset(key, path);
                return key;
            }
        }

        /// <summary>The dungeon's stone and straw (`make_dungeon_textures.py`) and its candle flame, each made only when missing: a tune by hand stays.</summary>
        private static void MakeStone(List<string> absent)
        {
            foreach ((string path, string map, Color tint) in new[]
            {
                (BLOCKS, "T_Fort_DungeonBlocks", new Color(0.8f, 0.82f, 0.83f)), (STONE, "T_Fort_DungeonStone", new Color(0.7f, 0.72f, 0.73f)), (RUBBLE, "T_Fort_DungeonRubble", new Color(0.8f, 0.8f, 0.8f)),
                (STRAW, "T_Fort_DungeonStraw", new Color(1.2f, 1.17f, 1.1f)),
            })
            {
                SetImport(FORT_TEXTURES + map + ".png", false);
                SetImport(FORT_TEXTURES + map + "_N.png", true);
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) continue;
                var colour = AssetDatabase.LoadAssetAtPath<Texture2D>(FORT_TEXTURES + map + ".png");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(FORT_TEXTURES + map + "_N.png");
                if (colour == null || normal == null)
                {
                    absent.Add(FORT_TEXTURES + map + ".png and _N.png (run make_dungeon_textures.py)");
                    continue;
                }
                Material material = NewLit(path);
                material.SetColor("_BaseColor", tint);
                material.SetTexture("_BaseMap", colour);
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_Smoothness", 1f);
                material.SetFloat("_SmoothnessTextureChannel", 1f);   // the colour map's alpha: damp stone shines a little
                material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                AssetDatabase.CreateAsset(material, path);
            }
            if (AssetDatabase.LoadAssetAtPath<Material>(FLAME) != null) return;
            Material flame = NewLit(FLAME);
            flame.SetColor("_BaseColor", new Color(1f, 0.72f, 0.35f));
            flame.SetColor("_EmissionColor", new Color(6f, 3.1f, 0.9f));
            flame.EnableKeyword("_EMISSION");
            flame.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            AssetDatabase.CreateAsset(flame, FLAME);
        }

        private static Material NewLit(string path)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = Path.GetFileNameWithoutExtension(path) };
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        private static void SetImport(string path, bool normal)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.anisoLevel == 8 && importer.maxTextureSize == 2048) return;
            importer.textureType = type;
            importer.anisoLevel = 8;             // floors are seen at a low angle
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static void RemapOwn(List<string> absent)
        {
            if (!(AssetImporter.GetAtPath(MODEL_PATH) is ModelImporter importer)) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
            var slots = new List<(string slot, string material)>(OwnSlots);
            foreach ((string slot, string asset) in FortWallsBuilder.OwnMaterials)
                if (!System.Array.Exists(OwnSlots, own => own.slot == slot)) slots.Add((slot, FortWallsBuilder.MATERIALS + asset + ".mat"));
            bool changed = false;
            foreach ((string slot, string path) in slots)
            {
                var wanted = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (wanted == null)
                {
                    absent.Add(path);
                    continue;
                }
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (have.TryGetValue(key, out Object current) && current == wanted) continue;
                importer.AddRemap(key, wanted);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>Every mesh the parts file names is in the model, on camp, fort or interior materials. Checked before anything is built.</summary>
        private static bool CheckModel(Transform model, JObject parts)
        {
            bool complete = true;
            foreach (JToken piece in parts["pieces"])
                foreach (JToken mesh in piece["meshes"])
                {
                    var name = (string)mesh["object"];
                    Transform part = model.Find(name);
                    if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                    {
                        GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}' (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
                        complete = false;
                        continue;
                    }
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && (SiteInteriors.IsCampOrKit(material.name) || material.name.StartsWith("M_Fort_", System.StringComparison.Ordinal))) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': give its slot a row in OwnSlots; {PREFAB_PATH} left as it was.");
                        complete = false;
                    }
                }
            return complete;
        }

        /// <summary>
        /// A lamp that always burns, with shadows (without them it would light the rooms behind the walls and the level under the floor), out while
        /// the camera is on another level.
        /// </summary>
        private static void LightForever(Transform root, Transform lantern, float originY, bool onStair)
        {
            ShortMeasureBuilder.LightCellar(lantern);
            var light = lantern.GetComponentInChildren<Light>(true);
            light.shadows = LightShadows.Soft;
            SiteLights.UseSiteShadowTier(light);
            if (lantern.parent.name.StartsWith(STAND_LAMP, System.StringComparison.Ordinal))
            {
                light.intensity = STAND_INTENSITY;
                light.range = STAND_RANGE;
                light.shadowNearPlane = STAND_NEAR;
            }
            float height = root.InverseTransformPoint(light.transform.position).y;
            bool deep = height + originY < DEEP_LAMP_UNDER;
            if (onStair) SiteLights.Bury(light, height, STAIR_EYE_TOP - originY);
            else if (deep) SiteLights.Bury(light, height, DEEP_EYE_TOP - originY);
            else SiteLights.Bury(light, height, UPPER_EYE_TOP - originY, UPPER_EYE_BOTTOM - originY);
        }

        /// <summary>One weak cold light a room, more in a long one, on the shell it belongs to. The ways between rooms have none.</summary>
        private static void BuildFills(Transform root, Transform pieces, JObject parts, Vector3 origin)
        {
            foreach (JProperty anchor in ((JObject)parts["anchors"]).Properties())
            {
                if (!anchor.Name.StartsWith(ROOM, System.StringComparison.Ordinal) || anchor.Name.StartsWith(ROOM_WAY, System.StringComparison.Ordinal)) continue;
                float[] box = anchor.Value.Select(v => (float)v).ToArray();   // x0, x1, z0, z1, floor, ceiling: world metres
                bool deep = box[5] < DEEP_LAMP_UNDER + FILL_DROP;
                bool small = anchor.Name.StartsWith(ROOM_CELL, System.StringComparison.Ordinal) || anchor.Name.StartsWith(ROOM_LOCKUP, System.StringComparison.Ordinal);
                int along = Mathf.Max(1, Mathf.RoundToInt((box[1] - box[0]) / FILL_SPACING)), across = Mathf.Max(1, Mathf.RoundToInt((box[3] - box[2]) / FILL_SPACING));
                for (int i = 0; i < along * across; i++)
                {
                    var holder = new GameObject($"{FILL}{anchor.Name.Substring(ROOM.Length)}_{i}");
                    holder.transform.SetParent(pieces.Find(deep ? SHELL_DEEP : SHELL_UPPER), false);
                    holder.transform.position = new Vector3(
                        Mathf.Lerp(box[0], box[1], (i % along + 0.5f) / along), box[5] - FILL_DROP, Mathf.Lerp(box[2], box[3], (i / along + 0.5f) / across)) - origin;
                    var light = holder.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = FILL_COLOR;
                    (light.intensity, light.range) = small ? FILL_CELL : FILL_ROOM;
                    light.shadows = LightShadows.None;
                    float height = root.InverseTransformPoint(holder.transform.position).y;
                    if (deep) SiteLights.Bury(light, height, DEEP_EYE_TOP - origin.y);
                    else SiteLights.Bury(light, height, UPPER_EYE_TOP - origin.y, UPPER_EYE_BOTTOM - origin.y);
                }
            }
        }

        /// <summary>The dungeon's look, made once from the keep's: as grim, but a stop brighter and without its warm tint (no daylight reaches it).</summary>
        private static void MakeLook(List<string> absent)
        {
            if (File.Exists(LOOK_PATH)) return;
            if (!AssetDatabase.CopyAsset(FortKeepBuilder.LOOK_PATH, LOOK_PATH))
            {
                absent.Add($"{LOOK_PATH} (copied from {FortKeepBuilder.LOOK_PATH})");
                return;
            }
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LOOK_PATH);
            if (!look.TryGet(out ColorAdjustments colors)) return;
            colors.postExposure.Override(-0.1f);
            colors.contrast.Override(8f);
            colors.colorFilter.Override(new Color(0.94f, 0.97f, 1f));
            colors.saturation.Override(-12f);
            EditorUtility.SetDirty(colors);
            AssetDatabase.SaveAssets();
        }

        // ----------------------------------------------------------------------------------- doors

        /// <summary>
        /// Hangs the game's door on a door piece: the model's leaf and its box go on the prefab's <c>Visual</c>, the lock comes from the parts
        /// file, the save id is fixed (a rebuild keeps a saved door's state). It opens the way the model was checked for, never the other.
        /// </summary>
        private static void HangDoor(Transform piece, Door facts, GameObject prefab, SkillSO expert, (KeyItemSO gate, KeyItemSO cells, KeyItemSO deep) keys, Material iron)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piece);
            door.name = DOOR;
            door.transform.localPosition = Vector3.zero;
            door.transform.localRotation = Quaternion.Euler(0f, facts.Yaw, 0f);
            door.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            Transform visual = door.transform.Find("Visual"), colliders = piece.Find("Colliders");
            var meshes = new List<Transform>();
            foreach (Transform child in piece)
                if (child != door.transform && child != colliders) meshes.Add(child);
            foreach (Transform mesh in meshes)
            {
                mesh.SetParent(visual, true);
                mesh.gameObject.layer = visual.gameObject.layer;
            }
            var leaf = visual.GetComponent<BoxCollider>();
            float thick = colliders == null ? 0.06f : colliders.GetComponentInChildren<BoxCollider>().size.z;
            leaf.size = new Vector3(facts.Width, facts.Height, thick);
            leaf.center = new Vector3(facts.Width * 0.5f, facts.Height * 0.5f, 0f);
            if (colliders != null) Object.DestroyImmediate(colliders.gameObject);

            var cut = door.transform.Find("NavCut").GetComponent<NavMeshModifierVolume>();
            cut.size = new Vector3(facts.Width + 0.1f, facts.Height + 0.3f, 0.3f);
            cut.center = new Vector3(facts.Width * 0.5f, facts.Height * 0.5f - 0.15f, 0f);

            var doorSo = new SerializedObject(door.GetComponent<DoorInteractable>());
            doorSo.FindProperty("_openAngle").floatValue = 90f;
            doorSo.FindProperty("_swingsBothWays").boolValue = false;
            doorSo.ApplyModifiedPropertiesWithoutUndo();

            KeyItemSO key = facts.Lock == LOCK_PICKED ? keys.gate : facts.Lock == LOCK_CELLS ? keys.cells : facts.Lock == LOCK_KEY ? keys.deep : null;
            var lockSo = new SerializedObject(door.GetComponent<Lockable>());
            lockSo.FindProperty("_isLocked").boolValue = facts.Lock != LOCK_NONE;
            lockSo.FindProperty("_requiredSkill").objectReferenceValue = facts.Lock == LOCK_PICKED || facts.Lock == LOCK_CELLS ? expert : null;
            lockSo.FindProperty("_keyItem").objectReferenceValue = key;
            lockSo.FindProperty("_isBarred").boolValue = facts.Lock == LOCK_LATCH;
            lockSo.FindProperty("_isKeyOnly").boolValue = facts.Lock == LOCK_KEY;
            lockSo.ApplyModifiedPropertiesWithoutUndo();

            var saveable = door.GetComponent<SaveableObject>();
            if (saveable == null) saveable = door.AddComponent<SaveableObject>();   // the prefab has none
            var saveSo = new SerializedObject(saveable);
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = SaveId(facts.Name);
            saveSo.ApplyModifiedPropertiesWithoutUndo();

            if (facts.Lock != LOCK_LATCH) return;
            // The closet round the ladder is under the smallest floor a bake keeps, so nobody but the player can stand there: no link to look for.
            Object.DestroyImmediate(door.GetComponent<DoorNavLink>());
            BuildLatch(piece, door, facts, thick, iron);
        }

        internal static string SaveId(string door) => SAVE_ID + door.Substring(DOOR_PIECE.Length).ToLowerInvariant().Replace('_', '-');

        /// <summary>The bar on the side the leaf opens to: from there the door opens with nothing in hand, from the other side not at all.</summary>
        private static void BuildLatch(Transform piece, GameObject door, Door facts, float thick, Material iron)
        {
            // An open leaf is the shut one turned +90° about y: it goes to the door's -Z side.
            Vector3 inward = door.transform.localRotation * Vector3.back;
            var latch = new GameObject(LATCH) { layer = LayerMask.NameToLayer("Interactable") };
            latch.transform.SetParent(piece, false);
            latch.transform.localRotation = Quaternion.LookRotation(inward, Vector3.up);
            latch.transform.localPosition = door.transform.localRotation * new Vector3(facts.Width - 0.2f, 1.08f, 0f) + inward * (thick * 0.5f + 0.06f);
            var box = latch.AddComponent<BoxCollider>();
            box.size = LatchSize + new Vector3(0f, 0.04f, 0.04f);
            box.isTrigger = true;
            latch.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "Bar";
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.transform.SetParent(latch.transform, false);
            bar.transform.localScale = LatchSize;
            bar.GetComponent<MeshRenderer>().sharedMaterial = iron;

            var so = new SerializedObject(latch.AddComponent<DoorLatch>());
            so.FindProperty("_door").objectReferenceValue = door.GetComponent<DoorInteractable>();
            so.FindProperty("_shownWhileLocked").objectReferenceValue = bar;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // --------------------------------------------------------------------------------- terrain

        /// <summary>Opens the bailey stair's hole in a holes array a terrain run is about to write. False when there is no dungeon to open it for.</summary>
        public static bool CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return false;
            string problem = null;
            Facts facts = default;
            if (GameObject.Find(SEATED) == null) problem = $"no {SEATED} in the open scene";
            else if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null) problem = $"{PREFAB_PATH} not found";
            else TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out facts, out problem);
            if (problem != null)
            {
                GameLog.Error(TAG, $"{problem}; the fort dungeon's stair is not opened (solid ground until Tools/World/Place Area 1 Fort Dungeon runs).");
                return false;
            }
            FortKeepBuilder.Open(holes, terrainMin, size, facts.Holes);
            return true;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Fort Dungeon")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Fort Dungeon Restricted Areas")]
        private static void ResetAreasMenu() => ResetAreas();

        /// <summary>
        /// Stands the dungeon under <c>Area1_Blockout</c> when it isn't there yet, opens its stair's terrain hole, cuts its dry pocket out of the
        /// valley's water, and builds what is missing of its two restricted areas, two look volumes, named spots and loose goods, all hand-owned from
        /// then on. Everything is checked before anything changes, and there is no undo. A rerun leaves pieces moved by hand where they are. It never saves and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) missing.Add(PREFAB_PATH + " (run Tools/World/Build Fort Dungeon Prefab)");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            bool read = TryRead(parts, out Facts facts, out string problem);
            if (!read) missing.Add($"{PARTS_PATH}: {problem}");
            Transform Find(string path)
            {
                GameObject found = GameObject.Find(path);
                if (found == null) missing.Add(path);
                return found == null ? null : found.transform;
            }
            Transform area = Find(AREA), areas = Find(AREAS), looks = Find(LOOKS), spots = Find(SPOTS), water = Find(WATER), ground = Find(TERRAIN);
            Find(CAMP_ROOT);
            SiteInteriors.Check(SiteInteriors.FortDungeon, missing);
            Terrain terrain = ground == null ? null : ground.GetComponent<Terrain>();
            if (ground != null && (terrain == null || terrain.terrainData == null)) missing.Add(TERRAIN + " (a Terrain with its data)");
            if (GameObject.Find(UNDERKEEP_BARS) != null) missing.Add("the way in: the underkeep's opening is still barred (rerun build_fort_walls.py, then Tools/World/Build Fort Walls Prefab)");
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LOOK_PATH);
            if (look == null) missing.Add(LOOK_PATH + " (run Tools/World/Build Fort Dungeon Prefab)");
            if (read && terrain != null && terrain.terrainData != null && !FortKeepBuilder.HolesFit(terrain, facts.Holes, SCRIPT, out problem)) missing.Add(problem);
            if (read && prefab != null)
                foreach (JToken token in parts["pieces"])
                    if (prefab.transform.Find($"{PIECES}/{token["name"]}") == null)
                    {
                        missing.Add($"'{token["name"]}' in {PREFAB_PATH}: the prefab is older than the parts file (run Tools/World/Build Fort Dungeon Prefab)");
                        break;
                    }
            Transform root = area == null ? null : area.Find(ROOT);
            if (read && root != null) CheckFixed(root, parts, facts, missing);
            if (area != null && root == null)
            {
                SaveableObject other = Object.FindObjectsByType<SaveableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => s.SaveId != null && s.SaveId.StartsWith(SAVE_ID, System.StringComparison.Ordinal));
                if (other != null) missing.Add($"{SEATED}: a dungeon already stands as '{other.transform.root.name}' (its door '{other.transform.parent.name}'), renamed or moved: put it back there, or delete it");
            }
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            Bounds pocket = facts.Box("pocket");
            Rect rooms = Rect.MinMaxRect(pocket.min.x, pocket.min.z, pocket.max.x, pocket.max.z);
            bool dry = WaterPocket.IsDry(water, rooms);
            if (!dry && !WaterPocket.Cut(water, rooms, ROOT, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return false;
            }

            bool stood = root != null;
            if (!stood)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, area);
                instance.name = ROOT;
                root = instance.transform;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
            }
            (int opened, int sunk) = FortKeepBuilder.CutSceneHoles(terrain, facts.Holes);
            int built = (BuildArea(areas, AREA_UPPER, facts, company, true, false) ? 1 : 0) + (BuildArea(areas, AREA_DEEP, facts, company, false, false) ? 1 : 0);
            int looked = (BuildLook(looks, LOOK_UPPER, facts.Box("lookUpper"), look) ? 1 : 0) + (BuildLook(looks, LOOK_DEEP, facts.Box("lookDeep"), look) ? 1 : 0);
            int added = PlaceSpots(spots, root, parts, facts);
            string furnished = SiteInteriors.Place(SiteInteriors.FortDungeon);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            GameLog.Info(TAG, $"Fort dungeon {(stood ? "already stands: its pieces left where they are" : "placed")}; {opened} terrain cell(s) opened and {sunk} corner(s) sunk{(sunk > 0 ? " (run Tools/World/Capture Area 1 Terrain Sculpt)" : "")}; "
                + $"water {(dry ? "already split round it" : "split round it")}; {built} restricted areas, {looked} look volumes and {added} spots built, the others left as they are (hand-owned); {furnished}. Rebake and save.");
            return true;
        }

        /// <summary>Rebuilds the two restricted areas from the parts file and touches nothing else. Never saves.</summary>
        internal static bool ResetAreas()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            GameObject areas = GameObject.Find(AREAS);
            if (areas == null) missing.Add(AREAS);
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            BuildArea(areas.transform, AREA_UPPER, facts, company, true, true);
            BuildArea(areas.transform, AREA_DEEP, facts, company, false, true);
            EditorSceneManager.MarkSceneDirty(areas.scene);
            GameLog.Info(TAG, "The fort dungeon's restricted areas rebuilt. Save the scene.");
            return true;
        }

        /// <summary>The root and the pieces that make the rooms stand where the script put them; what doesn't is named in <paramref name="missing"/>.</summary>
        private static void CheckFixed(Transform root, JObject parts, Facts facts, List<string> missing)
        {
            if (!root.gameObject.activeInHierarchy || Vector3.Distance(root.position, facts.Origin) > POSE_TOLERANCE || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.1f || Vector3.Distance(root.lossyScale, Vector3.one) > 0.001f)
            {
                missing.Add($"{SEATED} at {facts.Origin}, switched on, not turned or scaled");
                return;
            }
            foreach (JToken token in parts["pieces"])
            {
                var name = (string)token["name"];
                if (!IsFixed(name)) continue;
                Transform piece = root.Find($"{PIECES}/{name}");
                if (piece == null || !piece.gameObject.activeInHierarchy || Vector3.Distance(piece.localPosition, GuardPostBuilder.Vector(token["position"])) > POSE_TOLERANCE
                    || Quaternion.Angle(piece.localRotation, Quaternion.Euler(0f, (float)token["yaw"], 0f)) > 0.5f || Vector3.Distance(piece.localScale, Vector3.one) > 0.001f)
                    missing.Add($"{SEATED}/{PIECES}/{name} where the model has it, switched on (this piece makes the rooms and cannot be moved by hand; the furniture and the lamps can)");
            }
        }

        /// <summary>One level's ground, the Company's at all hours. An existing area is hand-owned and left alone unless <paramref name="reset"/>. True when built.</summary>
        private static bool BuildArea(Transform areas, string name, Facts facts, ScriptableObject company, bool upper, bool reset)
        {
            Transform old = areas.Find(name);
            if (old != null && !reset) return false;
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = facts.Origin;
            foreach ((string box, Vector3 centre, Vector3 size) in facts.Restricted)
            {
                if (IsUpper(box) != upper) continue;
                var part = new GameObject(box) { layer = area.layer };
                part.transform.SetParent(area.transform, false);
                part.transform.position = centre;
                var collider = part.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = size;
            }
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            so.FindProperty("_ownerEntities").arraySize = 0;
            SerializedProperty owners = so.FindProperty("_ownerFactions");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = company;
            so.FindProperty("_useHours").boolValue = false;
            so.FindProperty("_legalWhile").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static bool BuildLook(Transform looks, string name, Bounds box, VolumeProfile profile)
        {
            if (looks.Find(name) != null) return false;
            var holder = new GameObject(name);
            holder.transform.SetParent(looks, false);
            holder.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var collider = holder.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = box.center;
            collider.size = box.size;
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = LOOK_BLEND;
            volume.priority = LOOK_PRIORITY;
            volume.sharedProfile = profile;
            return true;
        }

        /// <summary>
        /// The named places for the people of the dungeon, under <c>NpcRoutineSpots/FortDungeon</c>. A spot at a piece the user can move follows it
        /// on every run; the others are only added when missing.
        /// </summary>
        private static int PlaceSpots(Transform spots, Transform root, JObject parts, Facts facts)
        {
            Transform own = spots.Find(ROOT);
            if (own == null)
            {
                own = new GameObject(ROOT).transform;
                own.SetParent(spots, false);
                own.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            int added = 0;
            foreach ((string name, Vector3 at, float yaw) in facts.Spots)
            {
                Transform spot = own.Find(SPOT + name);
                string follows = System.Array.Find(SpotPieces, s => s.spot == name).piece;
                if (spot != null && follows == null) continue;
                if (spot == null)
                {
                    spot = new GameObject(SPOT + name).transform;
                    spot.SetParent(own, false);
                    added++;
                }
                Vector3 position = at;
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                Transform piece = follows == null ? null : root.Find($"{PIECES}/{follows}");
                if (piece != null)
                {
                    JToken first = FortDungeonBuilder.Piece(parts, follows);
                    var from = Matrix4x4.TRS(facts.Origin + GuardPostBuilder.Vector(first["position"]), Quaternion.Euler(0f, (float)first["yaw"], 0f), Vector3.one);
                    var to = Matrix4x4.TRS(piece.position, Quaternion.Euler(0f, piece.eulerAngles.y, 0f), Vector3.one);
                    Matrix4x4 moved = to * from.inverse;
                    position = moved.MultiplyPoint3x4(at);
                    rotation = moved.rotation * rotation;
                }
                spot.SetPositionAndRotation(position, rotation);
            }
            return added;
        }

        internal static JToken Piece(JObject parts, string name)
        {
            foreach (JToken piece in parts["pieces"])
                if ((string)piece["name"] == name) return piece;
            return null;
        }
    }
}
