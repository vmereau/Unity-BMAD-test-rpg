using System.Collections.Generic;
using System.IO;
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
    /// The Area 1 gang corner (the smoke den under the boss's porch, the cellar behind it under the boss's hall,
    /// reached from the den only, the long room and its porch, Ketch's room, the twin hut, the market front, two canvas
    /// corners, the gang fire with its seats, the debt post): the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/gang corner</c>) and the command that puts it in the hand-owned
    /// <c>TentCamp/MafiaZone</c>. The corner is a set of <b>pieces</b>, each one object under <c>Pieces</c> with its
    /// meshes, colliders, Not Walkable volumes, lights and kit props as children. The <c>Cellar</c> piece is the
    /// exception to "move it by hand": it sits in terrain holes under the boss's house and must stay where the
    /// script puts it. The model script writes a parts file that this builder and the tests read, so no size is
    /// written twice. Look: <c>Art/Environment/Camp/GANG_CORNER_CONCEPTS.md</c>; contract:
    /// <c>Prefabs/World/GangCorner/CLAUDE.md</c>.
    /// </summary>
    public static class GangCornerBuilder
    {
        private const string TAG = "[GangCornerBuilder]";
        public const string PREFAB_PATH = "Assets/_Game/Prefabs/World/GangCorner/GangCorner.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/gang corner/";
        private const string MODEL_PATH = MODEL_FOLDER + "GangCorner.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "GangCorner.json";
        private const string SCRIPT = "build_gang_corner.py";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string CLUTTER_FOLDER = "Assets/_Game/Art/Environment/Camp/Clutter/";
        private const string CLUTTER_PREFIX = "Clutter_";
        private const string FLOOR_BED = "Bed_FloorPallet";
        private const string FLOOR_BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        internal const string PIECES = "Pieces";
        internal const string GOODS = "Goods";
        public const int VERSION = 1;

        /// <summary>The piece under the boss's house: its lantern burns at all hours (no daylight reaches it).</summary>
        public const string CELLAR = "Cellar", CELLAR_LANTERN = "CellarLantern";
        public const string DEN = "Den", DEN_BRAZIER = "DenBrazier";
        /// <summary>The den's brazier is coals, not a fire: dull red, weak, short.</summary>
        private static readonly Color BrazierColor = new Color(1f, 0.34f, 0.16f);
        private const float BRAZIER_INTENSITY = 0.45f, BRAZIER_RANGE = 0.6f;   // of the fire light's own values
        private const float CELLAR_LANTERN_INTENSITY = 1.4f;                    // of the lantern's own value

        /// <summary>The library's wood slots take the hut shell's materials here, so the corner reads as the huts' wood.</summary>
        private static readonly (string slot, string material)[] SlotMaterials =
        {
            ("Wh_Wood", "M_Camp_HutShell"), ("Wh_Frame", "M_Camp_HutShellDark"),
        };

        /// <summary>Parts that take one material of their own, whatever slot the script modelled them on.</summary>
        public static readonly (string part, string material)[] PartMaterials =
        {
            ("Blankets", "M_Camp_WoolGrey"), ("Sacks", "M_Camp_SackCloth"), ("Cloth", "M_Camp_Tarp"), ("Patches", "M_Camp_SackCloth"),
            ("Bark", "M_Camp_PalisadeLog"), ("Leaf", "M_Camp_SmokeLeaf"),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        internal const string ZONE = "/Area1_Blockout/TentCamp/MafiaZone";
        internal const string ROOT = "GangCorner";
        internal const string FITTINGS = "GangCornerFittings";
        internal const string DOOR = "Door_SmokeDen";
        internal const string DOOR_SAVE_ID = "area1-smoke-den-cellar-door";
        private const string CAMP = "/Camp";
        private const string TERRAIN = "/Terrain_StartingArea";
        private const string AREA = "/RestrictedAreas/RA_BossCompound";
        internal const string AREA_BOX = "Box_Cellar";
        /// <summary>The rails round the old stair opening in the boss's hall floor: a house that still has them is a build behind.</summary>
        public const string OLD_BOSS_RAILS = "Rail_Cellar_";
        internal const string KETCH_BED = "/SmugglersTunnel/KetchBed";
        internal const string KETCH_BOTTLE = "/Camp/TradeGoods/GangHouse/Ketch_EmptyBottle";
        internal const string SILAS_NIGHT = "/NpcRoutineSpots/Spot_Silas_Night";
        internal const string BRANN_SPOT = "/Quests/HiddenStashQuest/Brann_GangFireSpot";
        /// <summary>Goods whose kit name starts with this are the game's seat prefabs (benches and logs to sit on), kept solid.</summary>
        internal const string SEAT_PREFIX = "Seat_";
        private const string SEAT_FOLDER = "Assets/_Game/Prefabs/World/Seats/";
        internal const string CASSIUS_NIGHT = "/NpcRoutineSpots/Spot_Cassius_Night";
        /// <summary>What the corner replaces, under <see cref="ZONE"/>.</summary>
        internal static readonly string[] Replaced =
        {
            "Fire", "worker-hut-25", "worker-hut-28", "worker-hut-28 (1)", "worker-hut-28 (2)", "worker-tarp-mafia", "worker-tarp-mafia (1)", "MafiaQuarters",
        };
        /// <summary>The anchors the place command needs, each in its piece's frame.</summary>
        public static readonly string[] Anchors = { "denDoor", "ketchBed", "ketchShelf", "silasNight", "cassiusNight", "brannSpot", "restricted" };

        /// <summary>What the parts file says about where the corner stands.</summary>
        public struct Facts
        {
            /// <summary>World x, z of the root.</summary>
            public Vector2 Centre;
            public float GroundWorldY;
            public JArray Doors, Holes;
            public JObject Anchors;
            /// <summary>World position of the boss compound's <c>House</c> piece (its south-west corner at floor height): the cellar lies under it.</summary>
            public Vector3 Hall;
            /// <summary>Where the script stands each anchor's piece, in the root's frame (the cellar must still stand there).</summary>
            public Dictionary<string, Vector3> PiecePose;

            public Vector3 Origin => new Vector3(Centre.x, GroundWorldY, Centre.y);
        }

        /// <summary>Reads the corner's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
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
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> pieceNames, out problem)) return false;
            if (!(parts["doors"] is JArray doors) || doors.Count == 0)
            {
                problem = "no list 'doors'";
                return false;
            }
            foreach (JToken token in doors)
                if (!(token is JObject door) || door["piece"] == null || door["wall"] == null || !GuardPostBuilder.IsNumber(door["from"])
                    || !GuardPostBuilder.IsNumber(door["to"]) || !GuardPostBuilder.IsNumber(door["head"]))
                {
                    problem = "every 'doors' entry needs piece, wall, from, to and head";
                    return false;
                }
            if (!(parts["holes"] is JArray holes) || holes.Count == 0)
            {
                problem = "no list 'holes'";
                return false;
            }
            foreach (JToken token in holes)
                if (!(token is JArray hole) || hole.Count != 4 || !GuardPostBuilder.AllNumbers(hole) || (float)hole[2] <= (float)hole[0] || (float)hole[3] <= (float)hole[1])
                {
                    problem = "every 'holes' entry must be [min x, min z, max x, max z]";
                    return false;
                }
            if (!(parts["cellar"] is JObject cellarFacts) || !(cellarFacts["hall"] is JArray hall) || hall.Count != 3 || !GuardPostBuilder.AllNumbers(hall))
            {
                problem = "'cellar' needs hall [x, y, z] (the boss's house piece over it)";
                return false;
            }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no object 'anchors'";
                return false;
            }
            foreach (string name in Anchors)
            {
                if (!(anchors[name] is JObject anchor) || !(anchor["piece"] is JValue owner) || owner.Type != JTokenType.String || !pieceNames.Contains((string)owner))
                {
                    problem = $"anchor '{name}' is missing or names no piece of 'pieces'";
                    return false;
                }
                bool box = name == "restricted";
                JToken at = anchor[box ? "centre" : "position"];
                if (!(at is JArray point) || point.Count != 3 || !GuardPostBuilder.AllNumbers(point)
                    || (box ? !(anchor["size"] is JArray size && size.Count == 3 && GuardPostBuilder.AllNumbers(size)) : !GuardPostBuilder.IsNumber(anchor["yaw"])))
                {
                    problem = box ? "anchor 'restricted' needs centre and size" : $"anchor '{name}' needs position [x, y, z] and yaw";
                    return false;
                }
            }
            if (!GuardPostBuilder.IsNumber(anchors["denDoor"]["scaleY"]) || (float)anchors["denDoor"]["scaleY"] <= 0f)
            {
                problem = "anchor 'denDoor' needs a scaleY above 0";
                return false;
            }
            var poses = new Dictionary<string, Vector3>();
            foreach (JToken piece in (JArray)parts["pieces"]) poses[(string)piece["name"]] = GuardPostBuilder.Vector(piece["position"]);
            facts = new Facts
            {
                Centre = new Vector2((float)centre[0], (float)centre[1]), GroundWorldY = (float)parts["groundWorldY"], Doors = doors, Holes = holes, Anchors = anchors,
                Hall = GuardPostBuilder.Vector(hall), PiecePose = poses,
            };
            problem = null;
            return true;
        }

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Gang Corner Prefab")]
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
                SiteInteriors.RemapInside(MODEL_PATH);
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
                DimBrazier(pieces);
                LightCellar(pieces);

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

        /// <summary>The den's brazier: the fire light the piece was given, turned down to coals.</summary>
        private static void DimBrazier(Transform pieces)
        {
            Transform holder = pieces.Find(DEN + "/" + DEN_BRAZIER);
            Light light = holder == null ? null : holder.GetComponentInChildren<Light>(true);
            if (light == null)
            {
                GameLog.Warn(TAG, $"No light '{DEN}/{DEN_BRAZIER}': the den's brazier stays as the script's light list made it.");
                return;
            }
            light.color = BrazierColor;
            light.intensity *= BRAZIER_INTENSITY;
            light.range *= BRAZIER_RANGE;
            SiteLights.UseSiteShadowTier(light);
        }

        /// <summary>The cellar's lantern burns at all hours: a room under the ground has no day.</summary>
        private static void LightCellar(Transform pieces)
        {
            Transform lantern = pieces.Find(CELLAR + "/" + CELLAR_LANTERN);
            if (lantern == null || !lantern.TryGetComponent(out ClockNightLight clock))
            {
                GameLog.Warn(TAG, $"No lantern '{CELLAR}/{CELLAR_LANTERN}': the cellar stays dark.");
                return;
            }
            Object.DestroyImmediate(clock);
            foreach (Light light in lantern.GetComponentsInChildren<Light>(true))
            {
                light.enabled = true;
                light.intensity *= CELLAR_LANTERN_INTENSITY;
            }
            Transform glow = lantern.Find("Glow");   // a flat card that only reads when turned to the camera: left out
            if (glow != null) Object.DestroyImmediate(glow.gameObject);
        }

        /// <summary>The game's floor bed: a place to sleep with no solid collider, so it stays out of the bake with the goods.</summary>
        private static Transform Bed(Transform parent)
        {
            var bed = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH), parent);
            bed.name = "FloorBed";
            return bed.transform;
        }

        /// <summary>One of the game's seat prefabs, as an instance (its model keeps its solid collider). An empty object when it is missing.</summary>
        private static Transform Seat(string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SEAT_FOLDER + name + ".prefab");
            if (asset == null)
            {
                Transform empty = new GameObject(name).transform;
                empty.SetParent(parent, false);
                return empty;
            }
            var seat = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            return seat.transform;
        }

        /// <summary>A camp clutter prefab (straw on a floor): collider-free, with its own cull. An empty object when it is missing.</summary>
        private static Transform Clutter(string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CLUTTER_FOLDER + name + ".prefab");
            if (asset == null)
            {
                var holder = new GameObject(name).transform;
                holder.SetParent(parent, false);
                return holder;
            }
            return ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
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
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        // ---------------------------------------------------------------------------- terrain holes

        /// <summary>The hole cells of one rectangle of the parts file (already cell-aligned by the script).</summary>
        public static RectInt HoleCells(JToken hole, Vector2 terrainMin, float size, int resolution)
        {
            float cell = size / resolution;
            int x0 = Mathf.RoundToInt(((float)hole[0] - terrainMin.x) / cell), z0 = Mathf.RoundToInt(((float)hole[1] - terrainMin.y) / cell);
            int x1 = Mathf.RoundToInt(((float)hole[2] - terrainMin.x) / cell), z1 = Mathf.RoundToInt(((float)hole[3] - terrainMin.y) / cell);
            x0 = Mathf.Clamp(x0, 0, resolution);
            z0 = Mathf.Clamp(z0, 0, resolution);
            return new RectInt(x0, z0, Mathf.Clamp(x1, x0, resolution) - x0, Mathf.Clamp(z1, z0, resolution) - z0);
        }

        /// <summary>
        /// Opens the cellar's holes in a holes array a terrain run is about to write (the source asset has none of
        /// them). False, with nothing changed, when the parts file is missing or malformed: the cellar is then under
        /// solid ground until the place command runs again.
        /// </summary>
        public static bool CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return false;
            if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem}; the gang corner's cellar holes are not cut (the cellar is under solid ground until Tools/World/Place Area 1 Gang Corner runs).");
                return false;
            }
            foreach (JToken hole in facts.Holes)
            {
                RectInt cells = HoleCells(hole, terrainMin, size, holes.GetLength(0));
                for (int z = cells.yMin; z < cells.yMax; z++)
                    for (int x = cells.xMin; x < cells.xMax; x++)
                        holes[z, x] = false;
            }
            return true;
        }

        private static int CutSceneHoles(Terrain terrain, Facts facts)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            int opened = 0;
            foreach (JToken hole in facts.Holes)
            {
                RectInt cells = HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                if (cells.width <= 0 || cells.height <= 0) continue;
                bool[,] have = data.GetHoles(cells.xMin, cells.yMin, cells.width, cells.height);
                foreach (bool solid in have)
                    if (solid) opened++;
                data.SetHoles(cells.xMin, cells.yMin, new bool[cells.height, cells.width]);   // all false: open
            }
            if (opened > 0) EditorUtility.SetDirty(data);
            return opened;
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Gang Corner")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Puts the corner in the scene <b>as its pieces stand</b>: removes the graybox it replaces (the lodge, hut 25,
        /// the three hut 28s, the two tarps, the graybox fire), stands the prefab as <c>MafiaZone/GangCorner</c> when
        /// it is not there yet (an instance already there is left alone: its pieces are the user's to move), rebuilds
        /// each piece's kit props and beds under its <c>Goods</c> child, cuts the cellar's holes in the terrain, hangs
        /// the door in the den's back wall, moves Ketch's bed and bottle into his room and Florian's and Cesare's night
        /// spots into the long room, and adds the cellar's box to <c>RA_BossCompound</c> when it has none. After
        /// moving a piece by hand, run it again: the door, the bed, the bottle and the spots follow. Everything is
        /// checked before anything changes; it never saves and never bakes.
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
            if (prefab == null) missing.Add($"{PREFAB_PATH} (run Tools/World/Build Gang Corner Prefab)");
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            if (doorPrefab == null || doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null)
                missing.Add(DOOR_PATH + " (with DoorInteractable + Lockable)");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FLOOR_BED_PATH) == null) missing.Add(FLOOR_BED_PATH);
            GameObject zone = GameObject.Find(ZONE), camp = GameObject.Find(CAMP), ground = GameObject.Find(TERRAIN), area = GameObject.Find(AREA);
            GameObject bed = GameObject.Find(KETCH_BED), bottle = GameObject.Find(KETCH_BOTTLE), silas = GameObject.Find(SILAS_NIGHT), cassius = GameObject.Find(CASSIUS_NIGHT);
            GameObject brann = GameObject.Find(BRANN_SPOT);
            if (zone == null) missing.Add(ZONE);
            if (camp == null) missing.Add(CAMP);
            if (ground == null || ground.GetComponent<Terrain>() == null) missing.Add(TERRAIN + " (a Terrain)");
            if (area == null) missing.Add(AREA + " (run Tools/World/Place Area 1 Boss Compound)");
            if (bed == null) missing.Add(KETCH_BED);
            if (silas == null) missing.Add(SILAS_NIGHT);
            if (cassius == null) missing.Add(CASSIUS_NIGHT);
            if (brann == null) missing.Add(BRANN_SPOT);
            if (parts != null && parts["pieces"] is JArray listed)
                foreach (JToken token in listed)
                    if (token["goods"] is JArray goods)
                        foreach (JToken good in goods)
                            if (good["kit"] is JValue kit && ((string)kit).StartsWith(SEAT_PREFIX) && AssetDatabase.LoadAssetAtPath<GameObject>(SEAT_FOLDER + (string)kit + ".prefab") == null
                                && !missing.Contains(SEAT_FOLDER + (string)kit + ".prefab"))
                                missing.Add(SEAT_FOLDER + (string)kit + ".prefab (run Tools/World/Build Seat And Tool Prefabs)");
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            if (!CanPlace(zone.transform, ground.GetComponent<Terrain>(), facts, out problem))
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return false;
            }

            int removed = 0;
            foreach (string name in Replaced)
            {
                Transform old = zone.transform.Find(name);
                if (old == null) continue;
                Object.DestroyImmediate(old.gameObject);
                removed++;
            }
            Transform root = zone.transform.Find(ROOT);
            bool stood = root == null;
            if (stood)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, zone.transform)).transform;
                root.name = ROOT;
                root.SetPositionAndRotation(facts.Origin, Quaternion.identity);
                Keep(root);
            }
            Transform pieces = root.Find(PIECES);
            int props = BuildGoods(root, parts);
            int opened = CutSceneHoles(ground.GetComponent<Terrain>(), facts);
            var notes = new List<string>();

            // the door in the den's back wall, in the Cellar piece's frame
            Transform fittings = Child(zone.transform, FITTINGS);
            JToken at = facts.Anchors["denDoor"];
            Transform cellar = Piece(pieces, (string)at["piece"]);
            Transform door = fittings.Find(DOOR);
            bool hung = cellar != null;
            if (!hung) notes.Add($"no active piece '{at["piece"]}': the den's door is left where it is");
            else
            {
                if (door == null) door = NewDoor(fittings, doorPrefab);
                door.SetPositionAndRotation(cellar.TransformPoint(GuardPostBuilder.Vector(at["position"])), cellar.rotation * Quaternion.Euler(0f, (float)at["yaw"], 0f));
                door.localScale = new Vector3(1f, (float)at["scaleY"], 1f);
                Keep(door);
            }

            // Ketch's bed and his bottle, Florian's and Cesare's night spots: each follows its piece
            Follow(pieces, facts.Anchors["ketchBed"], bed.transform, false, notes);
            if (bottle != null) Follow(pieces, facts.Anchors["ketchShelf"], bottle.transform, true, notes);
            else notes.Add($"{KETCH_BOTTLE} not found (taken out of the scene?): nothing put on Ketch's shelf");
            Follow(pieces, facts.Anchors["silasNight"], silas.transform, false, notes);
            Follow(pieces, facts.Anchors["cassiusNight"], cassius.transform, false, notes);
            Follow(pieces, facts.Anchors["brannSpot"], brann.transform, false, notes);

            // the cellar's box in the boss's restricted area: hand-owned, added only when it has none
            bool boxed = false;
            at = facts.Anchors["restricted"];
            Transform room = Piece(pieces, (string)at["piece"]);
            bool hadBox = area.transform.Find(AREA_BOX) != null;
            if (!hadBox && room == null) notes.Add($"no active piece '{at["piece"]}': RA_BossCompound has no {AREA_BOX}, the cellar is not restricted");
            if (!hadBox && room != null)
            {
                var box = new GameObject(AREA_BOX) { layer = area.layer };
                box.transform.SetParent(area.transform, false);
                box.transform.SetPositionAndRotation(room.TransformPoint(GuardPostBuilder.Vector(at["centre"])), room.rotation);
                var collider = box.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = GuardPostBuilder.Vector(at["size"]);
                boxed = true;
            }
            Child(camp.transform, ROOT);   // the user's own props
            EditorSceneManager.MarkSceneDirty(zone.scene);
            GameLog.Info(TAG, $"Gang corner: {removed} replaced object(s) removed, {ZONE}/{ROOT} {(stood ? $"stood at {facts.Origin}" : "left where it stands")}, {props} props and beds placed, " +
                              $"{opened} terrain cell(s) opened for the cellar, {(hung ? "the den's door hung, " : "")}Ketch's bed, his bottle and the night spots put on their pieces, " +
                              (boxed ? $"{AREA_BOX} added to RA_BossCompound" : hadBox ? $"{AREA_BOX} left as it is (hand-owned)" : $"no {AREA_BOX}") +
                              $"{(notes.Count > 0 ? ". " + string.Join("; ", notes) : "")}. Rebake and save.");
            return true;
        }

        /// <summary>
        /// What must hold before anything is removed or cut: the terrain's hole cells are the ones the script aligned
        /// the holes to, the boss's hall stands over the cellar with its floor whole, and a corner already in the
        /// scene still has its cellar where the holes are (the cellar is tied to the house and the ground: it is the
        /// one piece that cannot be moved by hand).
        /// </summary>
        internal static bool CanPlace(Transform zone, Terrain terrain, Facts facts, out string problem)
        {
            const float TOLERANCE = 0.05f;
            TerrainData data = terrain.terrainData;
            if (data == null)
            {
                problem = $"{TERRAIN} has no terrain data";
                return false;
            }
            Vector3 corner = terrain.transform.position;
            float cell = data.size.x / data.holesResolution;
            foreach (JToken hole in facts.Holes)
            {
                RectInt cells = HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                bool aligned = Mathf.Abs(corner.x + cells.xMin * cell - (float)hole[0]) < TOLERANCE && Mathf.Abs(corner.z + cells.yMin * cell - (float)hole[1]) < TOLERANCE
                               && Mathf.Abs(corner.x + cells.xMax * cell - (float)hole[2]) < TOLERANCE && Mathf.Abs(corner.z + cells.yMax * cell - (float)hole[3]) < TOLERANCE;
                if (cells.width > 0 && cells.height > 0 && Mathf.Approximately(data.size.x, data.size.z) && aligned) continue;
                problem = $"the cellar's hole {hole.ToString(Newtonsoft.Json.Formatting.None)} does not fall on this terrain's hole cells ({cell:F4} m from {corner.x}, {corner.z}): run {SCRIPT} for this terrain";
                return false;
            }
            Transform boss = zone.Find(BossCompoundBuilder.ROOT);
            Transform house = boss != null ? boss.Find(BossCompoundBuilder.PIECES + "/" + BossCompoundBuilder.HOUSE) : null;
            if (house == null || !house.gameObject.activeInHierarchy || (house.position - facts.Hall).magnitude > TOLERANCE * 2f)
            {
                problem = house == null
                    ? $"{ZONE}/{BossCompoundBuilder.ROOT}/{BossCompoundBuilder.PIECES}/{BossCompoundBuilder.HOUSE} was not found: the cellar lies under the boss's hall (build and place the boss compound first)"
                    : !house.gameObject.activeInHierarchy
                    ? $"{ZONE}/{BossCompoundBuilder.ROOT}/{BossCompoundBuilder.PIECES}/{BossCompoundBuilder.HOUSE} is switched off: the cellar lies under the boss's hall (switch it back on)"
                    : $"the boss's house stands at {house.position}, not at {facts.Hall} over the cellar: the house was moved, or the two scripts are a version apart";
                return false;
            }
            foreach (Transform child in house.GetComponentsInChildren<Transform>(true))
                if (child.name.StartsWith(OLD_BOSS_RAILS))
                {
                    problem = $"the boss's house still has '{child.name}' round a stair opening the cellar no longer has: run build_boss_compound.py, Tools/World/Build Boss Compound Prefab and Place Area 1 Boss Compound first";
                    return false;
                }
            Transform root = zone.Find(ROOT);
            if (root == null)
            {
                problem = null;
                return true;
            }
            string name = (string)facts.Anchors["restricted"]["piece"];
            Transform cellar = root.Find(PIECES + "/" + name);
            Vector3 want = facts.Origin + facts.PiecePose[name];
            if (cellar == null || !cellar.gameObject.activeInHierarchy || (cellar.position - want).magnitude > TOLERANCE || Quaternion.Angle(cellar.rotation, Quaternion.identity) > 0.5f)
            {
                problem = $"{ZONE}/{ROOT}/{PIECES}/{name} is {(cellar == null ? "missing" : !cellar.gameObject.activeInHierarchy ? "switched off" : $"at {cellar.position}")}, not at {want} where the terrain holes and the boss's hall are: " +
                          "put it back (the cellar cannot be moved by hand; the other pieces can)";
                return false;
            }
            problem = null;
            return true;
        }

        /// <summary>Puts a scene object on its anchor, in the frame of the piece as it stands. <paramref name="onBase"/>: its lowest point on the anchor.</summary>
        private static void Follow(Transform pieces, JToken anchor, Transform target, bool onBase, List<string> notes)
        {
            Transform piece = Piece(pieces, (string)anchor["piece"]);
            if (piece == null)
            {
                notes.Add($"no active piece '{anchor["piece"]}': {target.name} is left where it is");
                return;
            }
            Vector3 at = piece.TransformPoint(GuardPostBuilder.Vector(anchor["position"]));
            target.SetPositionAndRotation(at, piece.rotation * Quaternion.Euler(0f, (float)anchor["yaw"], 0f));
            if (onBase)
            {
                var renderer = target.GetComponentInChildren<Renderer>();
                if (renderer != null) target.position += Vector3.up * (at.y - renderer.bounds.min.y);
            }
            if (PrefabUtility.IsPartOfPrefabInstance(target)) Keep(target);
            else EditorUtility.SetDirty(target);
        }

        /// <summary>Records a prefab instance's name and pose as overrides (set straight on the object they are lost at the prefab's next import).</summary>
        private static void Keep(Transform instance)
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            EditorUtility.SetDirty(instance);
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return child;
        }

        private static Transform Piece(Transform pieces, string name)
        {
            Transform piece = pieces == null ? null : pieces.Find(name);
            return piece != null && piece.gameObject.activeInHierarchy ? piece : null;
        }

        /// <summary>The game's door prefab: unlocked, no key, no owner (the den is open to all), a fixed save id, out of the bake.</summary>
        private static Transform NewDoor(Transform parent, GameObject prefab)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            door.name = DOOR;
            door.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var lockSo = new SerializedObject(door.GetComponent<Lockable>());
            lockSo.FindProperty("_isLocked").boolValue = false;
            lockSo.FindProperty("_keyItem").objectReferenceValue = null;
            lockSo.ApplyModifiedPropertiesWithoutUndo();
            var saveable = door.GetComponent<SaveableObject>();
            if (saveable == null) saveable = door.AddComponent<SaveableObject>();   // the prefab has none; scene doors add it
            var saveSo = new SerializedObject(saveable);
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = DOOR_SAVE_ID;
            saveSo.ApplyModifiedPropertiesWithoutUndo();
            return door.transform;
        }

        /// <summary>
        /// The kit props and beds of the corner, each under its piece's <c>Goods</c> child, so it moves with the
        /// piece. The model's script owns where each stands (<c>goods</c> of a piece, the piece's frame).
        /// </summary>
        private static int BuildGoods(Transform root, JObject parts)
        {
            int count = 0;
            // a prefab rebuild that changes a piece hands that piece's old Goods holder to the root (an added object
            // whose parent is gone): the root holds Pieces and nothing else
            for (int i = root.childCount - 1; i >= 0; i--)
                if (root.GetChild(i).name == GOODS) Object.DestroyImmediate(root.GetChild(i).gameObject);
            foreach (JToken token in parts["pieces"])
            {
                JArray goods = SiteInteriors.NotOurs(token);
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
                    Transform prop = kit == FLOOR_BED ? Bed(holder) : kit.StartsWith(SEAT_PREFIX) ? Seat(kit, holder)
                        : kit.StartsWith(CLUTTER_PREFIX) ? Clutter(kit, holder) : WorkerHutKitBuilder.Piece(kit, holder, Vector3.zero);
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
    }
}
