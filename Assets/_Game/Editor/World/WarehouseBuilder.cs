using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
    /// The Area 1 warehouse prefab, built round the Blender model (<c>Art/Environment/Camp/models/warehouse</c>).
    /// The model script fits posts, trestles and rubble to a ground capture taken here, and writes a parts file
    /// (colliders, walk surfaces, Not Walkable volumes, lantern points) that this builder turns into objects, so
    /// no size is written twice. Local frame: x east, y up, z north (the river), origin on the floor's top at the
    /// hall's centre. <see cref="Area1CampInterior.BuildWarehouse"/> places the prefab.
    /// The cellar under the landing and the hall is part of the model; its door is the game's door prefab, placed here. The room
    /// exists because the terrain has a hole over it: <see cref="PlaceCellar"/> cuts it in the scene and
    /// <see cref="CutCellarHole"/> keeps it through a terrain run.
    /// The quay (deck, barge, tally room, retaining wall, the cellar's side room) is part of the same model
    /// (<c>Art/Environment/Camp/QUAY_CONCEPTS.md</c>): the tally room's door is placed here like the cellar's, the
    /// side room has a second terrain hole, and <see cref="PlaceCellar"/> also rebuilds the restricted boxes of the
    /// tally room (under <c>RA_Warehouse</c>) and of the quay (under <c>RA_Docks</c>).
    /// </summary>
    public static class WarehouseBuilder
    {
        private const string TAG = "[WarehouseBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/Warehouse/Warehouse.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/warehouse/";
        private const string MODEL_PATH = MODEL_FOLDER + "Warehouse.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "Warehouse.json";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/warehouse_ground.json";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string SCENE_ROOT = "Area1_Blockout/Warehouse";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        private const string CELLAR_DOOR = "CellarDoor";
        private const string CELLAR_DOOR_SAVE_ID = "area1-warehouse-cellar-door"; // fixed, so a rebuild keeps the saved door state
        internal const string TUNNEL_DOOR = "TunnelDoor_Cellar";
        private const string TUNNEL_DOOR_SAVE_ID = "area1-warehouse-tunnel-door";
        // build_warehouse.py: the jambs stand 0.10 m inside the opening, the lintel 0.06 m proud of the inner face. The
        // prefab's leaf runs -0.02..1.08 m along its x from the hinge and is 0.155 m thick.
        private const float TUNNEL_DOOR_HINGE_IN = 0.05f;
        private const float TUNNEL_DOOR_OFF_FACE = 0.15f;
        private const string AREAS = "RestrictedAreas";
        internal const string CELLAR_AREA = "RA_WarehouseCellar";
        private const string CELLAR_KEY_FACT = "Assets/_Game/Data/Facts/DialogueFact_WarehouseManager_Cellar_KeyGiven.asset";
        private const string HALL_AREA = "RA_Warehouse";
        private const string DOCKS_AREA = "RA_Docks";
        internal const string TALLY_BOX = "TallyRoom";   // child box of RA_Warehouse
        internal const string QUAY_BOX = "Quay";         // child box of RA_Docks
        private const string TALLY_DOOR = "TallyDoor";
        private const string TALLY_DOOR_SAVE_ID = "area1-warehouse-tally-door";
        private const string GUARD = "Assets/_Game/Data/NPCs/WarehouseGuard/NPC_WarehouseGuard.asset";
        private const float FIT_TOLERANCE = 0.05f;
        /// <summary>The camp ramp's walk surface: <c>HomeYardDresser</c> ties a tarp to this object's faces.</summary>
        internal const string RAMP_CAMP = "Ramp_Camp";
        private const string COLLIDERS = "Colliders";
        private const string MODEL = "Model";
        private const string NAVMESH = "NavMesh";
        private static readonly string[] NotWalkableParts = { "Roof", "Hoist", "TallyRoof", "TallyFurniture", "Barge", "Inside" };
        private static readonly string[] PartLists = { "objects", "walk", "colliders", "notWalkable", "lanterns" };
        // Packed under the floor boards: marked Not Walkable it would cut the floor above it out of the NavMesh.
        private const string RUBBLE = "Rubble", MARKS = "Marks", STRAW = "Straw";   // left out of the bake

        // Ground capture: a grid in the prefab's frame, wide enough for both ramps' feet, the landing's posts and
        // the riverbed under the quay's piles and the barge.
        private const float GRID_MIN_X = -14f, GRID_MAX_X = 11f, GRID_MIN_Z = -19f, GRID_MAX_Z = 17.5f;
        private const float GRID_STEP = 0.25f;
        private const float RAY_TOP = 30f;
        private const string ROCK_PREFIX = "SM_Rock";

        // Tuned in Play at 23:00: a pool on the doorstep, the hall's wall readable beside it.
        private static readonly Color LanternColor = new Color(1f, 0.7f, 0.42f);
        private static readonly Color LanternGlow = new Color(2.4f, 1.2f, 0.45f, 1f);
        private const float LANTERN_INTENSITY = 5f;
        private const float LANTERN_RANGE = 7f;
        // The cellar has no window: its inside lanterns burn at all hours. The room's two are brighter than the side room's: it is
        // four times larger, and at 2.4 its floor and stores were black (its look darkens by a stop).
        private const float ALWAYS_INTENSITY = 2.4f;
        private const float CELLAR_INTENSITY = 6f;
        private const string SIDE_LANTERN = "CellarLantern_Side";
        private const float SIDE_EYE_TOP = -1.45f;   // prefab y: no eye in the shut side room is higher (its ceiling is at -1.7)
        private const float ALWAYS_RANGE = 9f;
        private const int NOT_WALKABLE = 1;

        /// <summary>
        /// Where the model was fitted: the floor's centre (world x, y, z). False when the parts file is missing or
        /// does not say.
        /// </summary>
        internal static bool TryGetFit(out Vector3 fitted)
        {
            fitted = Vector3.zero;
            JObject parts = ReadParts();
            if (parts == null || !IsNumber(parts["floorWorldY"]) || !(parts["centre"] is JArray centre) || centre.Count != 2
                || !IsNumber(centre[0]) || !IsNumber(centre[1])) return false;
            fitted = new Vector3((float)centre[0], (float)parts["floorWorldY"], (float)centre[1]);
            return true;
        }

        /// <summary>Where the hoist's rope hangs, in the prefab's frame (x, z). False when the parts file does not say.</summary>
        internal static bool TryGetHoistDrop(out Vector2 drop)
        {
            drop = Vector2.zero;
            JObject parts = ReadParts();
            if (parts == null || !(parts["hoistDrop"] is JArray at) || at.Count != 2 || !IsNumber(at[0]) || !IsNumber(at[1])) return false;
            drop = new Vector2((float)at[0], (float)at[1]);
            return true;
        }

        private static bool IsNumber(JToken token) => token != null && (token.Type == JTokenType.Float || token.Type == JTokenType.Integer);

        /// <summary>What the parts file says about the cellar, in the prefab's frame.</summary>
        public struct CellarFacts
        {
            /// <summary>Terrain hole cells must lie wholly inside this (x, z).</summary>
            public Rect Hole;
            /// <summary>The room's inside faces (x, z).</summary>
            public Rect Inside;
            public float FloorY;
            public Vector3 DoorPosition;
            public float DoorYaw, DoorScaleY, DoorOpenAngle;
            public Vector3 AreaCentre, AreaSize;
            /// <summary>The side room's hole rectangle (x, z); zero size when the parts file has no side room.</summary>
            public Rect SideHole;
            /// <summary>More boxes of the restricted area (the side room, its passage): name, centre, size.</summary>
            public List<(string name, Vector3 centre, Vector3 size)> MoreAreas;
            /// <summary>The side room's tunnel opening: min x, max x, height, the wall's outer z, its inner z (all zero without one).</summary>
            public float TunnelMinX, TunnelMaxX, TunnelHeight, TunnelOuterZ, TunnelInnerZ;
            public bool HasTunnel => TunnelMaxX > TunnelMinX;

            /// <summary>
            /// The tunnel's door: the leaf (1.1 m) on the side room's face, over the jambs (1.0 m clear), hinged on the
            /// east one and swinging into the room, so it opens against the east wall and leaves the way west of the
            /// side room's crates (which stand in front of the opening) free. Its back face clears the jambs and the
            /// lintel (to the inner face + 6 cm).
            /// </summary>
            public DoorFacts TunnelDoor => new DoorFacts
            {
                Position = new Vector3(TunnelMaxX - TUNNEL_DOOR_HINGE_IN, FloorY, TunnelInnerZ + TUNNEL_DOOR_OFF_FACE),
                Yaw = 180f, ScaleY = 1f, OpenAngle = 90f,
            };

            /// <summary>Every hole rectangle of the cellar (x, z).</summary>
            public IEnumerable<Rect> Holes()
            {
                yield return Hole;
                if (SideHole.width > 0f && SideHole.height > 0f) yield return SideHole;
            }
        }

        /// <summary>A door of the game's door prefab, as the parts file places it in the prefab's frame.</summary>
        public struct DoorFacts
        {
            public Vector3 Position;
            public float Yaw, ScaleY, OpenAngle;
        }

        /// <summary>What the parts file says about the tally room and the quay, in the prefab's frame.</summary>
        public struct QuayFacts
        {
            public DoorFacts TallyDoor;
            public Vector3 TallyAreaCentre, TallyAreaSize;
            public Vector3 QuayAreaCentre, QuayAreaSize;
            public float DeckY;
            /// <summary>The deck (x, z).</summary>
            public Rect Deck;
            /// <summary>Kit piece, position, euler, scale, solid.</summary>
            public List<(string kit, Vector3 position, Vector3 euler, float scale, bool solid)> Goods;
        }

        /// <summary>The tally room and the quay as the parts file on disk describes them. False when missing or malformed.</summary>
        internal static bool TryGetQuay(out QuayFacts quay) => TryReadQuay(ReadParts(), out quay, out _);

        /// <summary>Reads <c>tally</c> and <c>quay</c> from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryReadQuay(JObject parts, out QuayFacts quay, out string problem)
        {
            quay = default;
            if (parts == null || !(parts["tally"] is JObject tally) || !(parts["quay"] is JObject data))
            {
                problem = "no 'tally' or no 'quay' object";
                return false;
            }
            if (!TryReadDoor(tally["door"], out DoorFacts door))
            {
                problem = "'tally.door' needs position [x, y, z], yaw, scaleY (above 0) and openAngle";
                return false;
            }
            if (!TryReadBox(tally["restricted"], out Vector3 tallyCentre, out Vector3 tallySize))
            {
                problem = "'tally.restricted' needs centre [x, y, z] and size [x, y, z] above 0";
                return false;
            }
            if (!TryReadBox(data["restricted"], out Vector3 quayCentre, out Vector3 quaySize))
            {
                problem = "'quay.restricted' needs centre [x, y, z] and size [x, y, z] above 0";
                return false;
            }
            if (!IsNumber(data["deckY"]) || !TryFloats(data["deck"], 4, out float[] deck) || deck[2] <= deck[0] || deck[3] <= deck[1])
            {
                problem = "'quay' needs deckY and deck [min x, min z, max x, max z]";
                return false;
            }
            var goods = new List<(string, Vector3, Vector3, float, bool)>();
            if (!(data["goods"] is JArray list))
            {
                problem = "'quay.goods' must be a list";
                return false;
            }
            foreach (JToken token in list)
            {
                if (!(token is JObject item) || item["kit"] == null || item["kit"].Type != JTokenType.String
                    || !TryFloats(item["position"], 3, out float[] at) || !TryFloats(item["euler"], 3, out float[] euler)
                    || !IsNumber(item["scale"]) || (float)item["scale"] <= 0f || item["solid"] == null || item["solid"].Type != JTokenType.Boolean)
                {
                    problem = "every 'quay.goods' entry needs kit, position [x, y, z], euler [x, y, z], scale (above 0) and solid";
                    return false;
                }
                goods.Add(((string)item["kit"], new Vector3(at[0], at[1], at[2]), new Vector3(euler[0], euler[1], euler[2]), (float)item["scale"], (bool)item["solid"]));
            }
            quay = new QuayFacts
            {
                TallyDoor = door,
                TallyAreaCentre = tallyCentre,
                TallyAreaSize = tallySize,
                QuayAreaCentre = quayCentre,
                QuayAreaSize = quaySize,
                DeckY = (float)data["deckY"],
                Deck = Rect.MinMaxRect(deck[0], deck[1], deck[2], deck[3]),
                Goods = goods,
            };
            problem = null;
            return true;
        }

        private static bool TryReadDoor(JToken token, out DoorFacts door)
        {
            door = default;
            if (!(token is JObject data) || !TryFloats(data["position"], 3, out float[] at) || !IsNumber(data["yaw"])
                || !IsNumber(data["scaleY"]) || !IsNumber(data["openAngle"]) || (float)data["scaleY"] <= 0f) return false;
            door = new DoorFacts
            {
                Position = new Vector3(at[0], at[1], at[2]),
                Yaw = (float)data["yaw"],
                ScaleY = (float)data["scaleY"],
                OpenAngle = (float)data["openAngle"],
            };
            return true;
        }

        private static bool TryReadBox(JToken token, out Vector3 centre, out Vector3 size)
        {
            centre = size = Vector3.zero;
            if (!(token is JObject data) || !TryFloats(data["centre"], 3, out float[] c) || !TryFloats(data["size"], 3, out float[] s)
                || s[0] <= 0f || s[1] <= 0f || s[2] <= 0f) return false;
            centre = new Vector3(c[0], c[1], c[2]);
            size = new Vector3(s[0], s[1], s[2]);
            return true;
        }

        /// <summary>The cellar as the parts file on disk describes it. False when it is missing or malformed.</summary>
        internal static bool TryGetCellar(out CellarFacts cellar) => TryReadCellar(ReadParts(), out cellar, out _);

        /// <summary>Reads <c>cellar</c> from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryReadCellar(JObject parts, out CellarFacts cellar, out string problem)
        {
            cellar = default;
            if (parts == null || !(parts["cellar"] is JObject data))
            {
                problem = "no 'cellar' object";
                return false;
            }
            if (!TryFloats(data["hole"], 4, out float[] hole) || hole[2] <= hole[0] || hole[3] <= hole[1])
            {
                problem = "'cellar.hole' must be [min x, min z, max x, max z]";
                return false;
            }
            if (!TryFloats(data["inside"], 4, out float[] inside) || inside[2] <= inside[0] || inside[3] <= inside[1])
            {
                problem = "'cellar.inside' must be [min x, min z, max x, max z]";
                return false;
            }
            if (!IsNumber(data["floorY"]))
            {
                problem = "'cellar.floorY' must be a number";
                return false;
            }
            if (!(data["door"] is JObject door) || !TryFloats(door["position"], 3, out float[] at) || !IsNumber(door["yaw"])
                || !IsNumber(door["scaleY"]) || !IsNumber(door["openAngle"]) || (float)door["scaleY"] <= 0f)
            {
                problem = "'cellar.door' needs position [x, y, z], yaw, scaleY (above 0) and openAngle";
                return false;
            }
            if (!(data["restricted"] is JObject area) || !TryFloats(area["centre"], 3, out float[] centre)
                || !TryFloats(area["size"], 3, out float[] size) || size[0] <= 0f || size[1] <= 0f || size[2] <= 0f)
            {
                problem = "'cellar.restricted' needs centre [x, y, z] and size [x, y, z] above 0";
                return false;
            }
            // the side room is optional: a parts file without it describes the cellar alone
            Rect sideHole = default;
            if (data["sideHole"] != null)
            {
                if (!TryFloats(data["sideHole"], 4, out float[] side) || side[2] <= side[0] || side[3] <= side[1])
                {
                    problem = "'cellar.sideHole' must be [min x, min z, max x, max z]";
                    return false;
                }
                sideHole = Rect.MinMaxRect(side[0], side[1], side[2], side[3]);
            }
            var more = new List<(string, Vector3, Vector3)>();
            if (data["restrictedMore"] != null)
            {
                if (!(data["restrictedMore"] is JArray boxes))
                {
                    problem = "'cellar.restrictedMore' must be a list";
                    return false;
                }
                foreach (JToken token in boxes)
                {
                    if (!(token is JObject box) || box["name"] == null || box["name"].Type != JTokenType.String
                        || !TryReadBox(box, out Vector3 boxCentre, out Vector3 boxSize))
                    {
                        problem = "every 'cellar.restrictedMore' entry needs name, centre [x, y, z] and size [x, y, z] above 0";
                        return false;
                    }
                    more.Add(((string)box["name"], boxCentre, boxSize));
                }
            }
            // the tunnel's opening is optional too (a parts file from before the gang house has none)
            float[] tunnel = { 0f, 0f, 0f, 0f, 0f };
            if (data["tunnel"] != null && data["tunnel"].Type != JTokenType.Null && (!TryFloats(data["tunnel"], 5, out tunnel) || tunnel[1] <= tunnel[0] || tunnel[2] <= 0f))
            {
                problem = "'cellar.tunnel' must be [min x, max x, height, outer z, inner z]";
                return false;
            }
            cellar = new CellarFacts
            {
                TunnelMinX = tunnel[0], TunnelMaxX = tunnel[1], TunnelHeight = tunnel[2], TunnelOuterZ = tunnel[3], TunnelInnerZ = tunnel[4],
                SideHole = sideHole,
                MoreAreas = more,
                Hole = Rect.MinMaxRect(hole[0], hole[1], hole[2], hole[3]),
                Inside = Rect.MinMaxRect(inside[0], inside[1], inside[2], inside[3]),
                FloorY = (float)data["floorY"],
                DoorPosition = new Vector3(at[0], at[1], at[2]),
                DoorYaw = (float)door["yaw"],
                DoorScaleY = (float)door["scaleY"],
                DoorOpenAngle = (float)door["openAngle"],
                AreaCentre = new Vector3(centre[0], centre[1], centre[2]),
                AreaSize = new Vector3(size[0], size[1], size[2]),
            };
            problem = null;
            return true;
        }

        private static bool TryFloats(JToken token, int count, out float[] values)
        {
            values = null;
            if (!(token is JArray array) || array.Count != count) return false;
            var read = new float[count];
            for (int i = 0; i < count; i++)
            {
                if (!IsNumber(array[i])) return false;
                read[i] = (float)array[i];
            }
            values = read;
            return true;
        }

        /// <summary>
        /// The terrain hole cells that lie wholly inside a world rectangle (x, z): x, y = first cell, width, height =
        /// counts. Empty when no cell fits. A cell is <c>size / resolution</c> wide, counted from the terrain's corner.
        /// </summary>
        public static RectInt HoleCells(Rect world, Vector2 terrainMin, float size, int resolution)
        {
            if (size <= 0f || resolution <= 0) return new RectInt(0, 0, 0, 0);
            float cell = size / resolution;
            int x0 = Mathf.Max(0, Mathf.CeilToInt((world.xMin - terrainMin.x) / cell - 1e-4f));
            int z0 = Mathf.Max(0, Mathf.CeilToInt((world.yMin - terrainMin.y) / cell - 1e-4f));
            int x1 = Mathf.Min(resolution, Mathf.FloorToInt((world.xMax - terrainMin.x) / cell + 1e-4f));
            int z1 = Mathf.Min(resolution, Mathf.FloorToInt((world.yMax - terrainMin.y) / cell + 1e-4f));
            return new RectInt(x0, z0, Mathf.Max(0, x1 - x0), Mathf.Max(0, z1 - z0));
        }

        /// <summary>The cellar's hole rectangles in the world (x, z), from the parts file alone. False, with an error, when it does not say.</summary>
        private static bool TryGetCellarHolesWorld(out List<Rect> world)
        {
            world = new List<Rect>();
            JObject parts = ReadParts();
            if (!TryReadCellar(parts, out CellarFacts cellar, out string problem) || !TryGetFit(out Vector3 fitted))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem ?? "no 'floorWorldY' / 'centre'"} (run build_warehouse.py); the warehouse cellar's terrain hole was not cut.");
                return false;
            }
            foreach (Rect hole in cellar.Holes())
                world.Add(new Rect(fitted.x + hole.xMin, fitted.z + hole.yMin, hole.width, hole.height));
            return true;
        }

        /// <summary>
        /// Opens the cellar's hole in a hole map (true = solid ground), for the terrain tool: every run rewrites the
        /// holes from the source asset. False, with an error, when the parts file does not say where; the map is
        /// then left as it was and the run goes on.
        /// </summary>
        public static bool CutCellarHole(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null || !TryGetCellarHolesWorld(out List<Rect> world)) return false;
            int resolution = holes.GetLength(0);
            var all = new List<RectInt>();
            foreach (Rect rect in world)
            {
                RectInt cells = HoleCells(rect, terrainMin, size, resolution);
                if (cells.width == 0 || cells.height == 0)
                {
                    GameLog.Error(TAG, "A hole of the warehouse cellar holds no terrain cell; nothing cut.");
                    return false;
                }
                all.Add(cells);
            }
            foreach (RectInt cells in all)
                for (int z = cells.yMin; z < cells.yMax; z++)
                    for (int x = cells.xMin; x < cells.xMax; x++)
                        holes[z, x] = false;
            return true;
        }

        [MenuItem("Tools/World/Place Warehouse Cellar")]
        private static void PlaceCellarMenu() => PlaceCellar();

        /// <summary>
        /// One-shot authoring for the cellar, with StartingTown open: cuts the terrain holes over the room and its
        /// side room and rebuilds <c>RestrictedAreas/RA_WarehouseCellar</c> (the warehouse guard's, at all hours),
        /// the tally room's box under <c>RA_Warehouse</c> and the quay's box under <c>RA_Docks</c>. Rerunnable.
        /// It never saves and never bakes; a missing input stops it before anything changes.
        /// </summary>
        internal static bool PlaceCellar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            JObject parts = ReadParts();
            if (!TryReadCellar(parts, out CellarFacts cellar, out string problem) || !TryGetFit(out Vector3 fitted))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem ?? "no 'floorWorldY' / 'centre'"} (run build_warehouse.py); nothing changed.");
                return false;
            }
            if (!TryReadQuay(parts, out QuayFacts quay, out problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (run build_warehouse.py); nothing changed.");
                return false;
            }
            GameObject root = GameObject.Find(SCENE_ROOT);
            GameObject areas = GameObject.Find(AREAS);
            Terrain terrain = Terrain.activeTerrain;
            var guard = AssetDatabase.LoadAssetAtPath<ScriptableObject>(GUARD);
            if (root == null || areas == null || terrain == null || guard == null || LayerMask.NameToLayer("Ignore Raycast") < 0)
            {
                GameLog.Error(TAG, $"Need StartingTown open with {SCENE_ROOT}, the root '{AREAS}' and a terrain, and {GUARD}; nothing changed.");
                return false;
            }
            Transform hallArea = areas.transform.Find(HALL_AREA), docksArea = areas.transform.Find(DOCKS_AREA);
            if (hallArea == null || docksArea == null)
            {
                GameLog.Error(TAG, $"Need {AREAS}/{HALL_AREA} and {AREAS}/{DOCKS_AREA} (the tally room and the quay are added to them); nothing changed.");
                return false;
            }
            if ((root.transform.position - fitted).magnitude > FIT_TOLERANCE)
            {
                GameLog.Error(TAG, $"{SCENE_ROOT} stands at {root.transform.position:F2} but the model was fitted at {fitted:F2}: capture the ground and rebuild first; nothing changed.");
                return false;
            }
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            var all = new List<RectInt>();
            foreach (Rect hole in cellar.Holes())
            {
                var world = new Rect(fitted.x + hole.xMin, fitted.z + hole.yMin, hole.width, hole.height);
                RectInt cells = HoleCells(world, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                if (cells.width == 0 || cells.height == 0)
                {
                    GameLog.Error(TAG, "A hole of the cellar holds no terrain cell; nothing changed.");
                    return false;
                }
                all.Add(cells);
            }

            var cut = new StringBuilder();
            foreach (RectInt cells in all)
            {
                data.SetHoles(cells.xMin, cells.yMin, new bool[cells.height, cells.width]); // all false: open
                cut.Append($" x {cells.xMin}..{cells.xMax - 1}, z {cells.yMin}..{cells.yMax - 1};");
            }
            EditorUtility.SetDirty(data);
            BuildCellarArea(areas.transform, fitted, cellar, guard);
            // The tally room is the hall's (same owner and hours), the quay the docks': a child box takes its parent's rules.
            AreaBox(hallArea, TALLY_BOX, fitted + quay.TallyAreaCentre, quay.TallyAreaSize);
            AreaBox(docksArea, QUAY_BOX, fitted + quay.QuayAreaCentre, quay.QuayAreaSize);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"Cellar placed: terrain holes over cells{cut} {AREAS}/{CELLAR_AREA}, {HALL_AREA}/{TALLY_BOX} and {DOCKS_AREA}/{QUAY_BOX} rebuilt. Rebake the NavMesh and save.");
            return true;
        }

        /// <summary>The cellar as a restricted area, owned by the warehouse guard at all hours, like the hall above.</summary>
        private static void BuildCellarArea(Transform areas, Vector3 origin, CellarFacts cellar, ScriptableObject guard)
        {
            int warnings = -1;
            Transform hall = areas.Find(HALL_AREA);
            if (hall != null && hall.TryGetComponent(out RestrictedArea hallArea))
                warnings = new SerializedObject(hallArea).FindProperty("_warningsBeforeFight").intValue;
            Transform old = areas.Find(CELLAR_AREA);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(CELLAR_AREA) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = origin + cellar.AreaCentre;
            var collider = area.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = cellar.AreaSize;
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            SerializedProperty owners = so.FindProperty("_ownerEntities");
            owners.arraySize = 1;
            owners.GetArrayElementAtIndex(0).objectReferenceValue = guard;
            so.FindProperty("_useHours").boolValue = false;
            // Basile lent the player its key: going in is allowed (by night RA_Docks still covers the room).
            var keyGiven = AssetDatabase.LoadAssetAtPath<Fact>(CELLAR_KEY_FACT);
            if (keyGiven == null) GameLog.Warn(TAG, $"{CELLAR_KEY_FACT} not found: {CELLAR_AREA} stays forbidden to a player who was lent the key.");
            else
            {
                SerializedProperty legal = so.FindProperty("_legalWhile");
                legal.arraySize = 1;
                legal.GetArrayElementAtIndex(0).objectReferenceValue = keyGiven;
            }
            if (warnings >= 0) so.FindProperty("_warningsBeforeFight").intValue = warnings;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (cellar.MoreAreas != null)
                foreach ((string name, Vector3 centre, Vector3 size) in cellar.MoreAreas)
                    AreaBox(area.transform, name, origin + centre, size);
        }

        /// <summary>One more box of a restricted area: a child with a trigger <see cref="BoxCollider"/> (the area's shape is every box under it).</summary>
        private static void AreaBox(Transform area, string name, Vector3 worldCentre, Vector3 size)
        {
            Transform old = area.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var box = new GameObject(name) { layer = area.gameObject.layer };
            box.transform.SetParent(area, false);
            box.transform.position = worldCentre;
            box.transform.rotation = Quaternion.identity;
            Vector3 scale = area.lossyScale; // RA_Docks is a scaled box: the child's size is given in the world
            var collider = box.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(size.x / Mathf.Max(1e-4f, Mathf.Abs(scale.x)), size.y / Mathf.Max(1e-4f, Mathf.Abs(scale.y)), size.z / Mathf.Max(1e-4f, Mathf.Abs(scale.z)));
        }

        [MenuItem("Tools/World/Capture Warehouse Ground")]
        private static void CaptureMenu() => CaptureGround();

        /// <summary>
        /// Heights of the terrain and the hand-placed rocks round the warehouse, relative to its floor, on a grid in
        /// the prefab's frame. Run after moving a rock or sculpting there, then rerun the model script.
        /// </summary>
        internal static bool CaptureGround()
        {
            GameObject root = GameObject.Find(SCENE_ROOT);
            if (root == null)
            {
                GameLog.Error(TAG, $"Open StartingTown first: no active {SCENE_ROOT}; nothing written.");
                return false;
            }
            Physics.SyncTransforms();
            Vector3 origin = root.transform.position;
            int columns = Mathf.RoundToInt((GRID_MAX_X - GRID_MIN_X) / GRID_STEP) + 1;
            int rows = Mathf.RoundToInt((GRID_MAX_Z - GRID_MIN_Z) / GRID_STEP) + 1;
            var text = new StringBuilder();
            text.Append("{\n");
            text.Append(Invariant($"  \"floorWorldY\": {origin.y:F4},\n  \"centre\": [{origin.x:F3}, {origin.z:F3}],\n"));
            text.Append(Invariant($"  \"minX\": {GRID_MIN_X}, \"minZ\": {GRID_MIN_Z}, \"step\": {GRID_STEP}, \"columns\": {columns}, \"rows\": {rows},\n"));
            text.Append("  \"heights\": [\n");
            int missed = 0, onRock = 0;
            for (int row = 0; row < rows; row++)
            {
                text.Append("    [");
                for (int column = 0; column < columns; column++)
                {
                    var at = new Vector3(origin.x + GRID_MIN_X + column * GRID_STEP, RAY_TOP, origin.z + GRID_MIN_Z + row * GRID_STEP);
                    if (!TryGround(at, out float height, out bool rock))
                    {
                        missed++;
                        height = origin.y;
                    }
                    if (rock) onRock++;
                    text.Append(Invariant($"{height - origin.y:F3}")).Append(column < columns - 1 ? "," : "");
                }
                text.Append(row < rows - 1 ? "],\n" : "]\n");
            }
            text.Append("  ]\n}\n");
            if (missed > 0)
            {
                GameLog.Error(TAG, $"{missed} grid point(s) hit neither terrain nor rock; nothing written.");
                return false;
            }
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH} ({columns} × {rows} points, {onRock} on rock, floor at y {origin.y:F3}). Rerun build_warehouse.py.");
            return true;
        }

        /// <summary>A hand-placed rock (the object or a parent named SM_Rock*), never one inside Area1_Blockout.</summary>
        private static bool IsCampRock(Transform t)
        {
            bool rock = false;
            for (; t != null; t = t.parent)
            {
                if (t.name.StartsWith("Area1_Blockout", System.StringComparison.Ordinal)) return false;
                rock |= t.name.StartsWith(ROCK_PREFIX, System.StringComparison.Ordinal);
            }
            return rock;
        }

        /// <summary>
        /// The highest terrain or rock surface under a point; everything else (the building, props, people) is
        /// ignored. Rocks are the camp's hand-placed SM_Rock* objects, alone or grouped under a folder, but never one
        /// inside Area1_Blockout (Sites places rock prefabs there as blockers).
        /// </summary>
        private static bool TryGround(Vector3 from, out float height, out bool rock)
        {
            height = float.NegativeInfinity;
            rock = false;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, RAY_TOP * 2f, ~0, QueryTriggerInteraction.Ignore))
            {
                bool isRock = IsCampRock(hit.collider.transform);
                if (!(isRock || hit.collider is TerrainCollider) || hit.point.y <= height) continue;
                height = hit.point.y;
                rock = isRock;
            }
            // Over a terrain hole (the cellar's) no ray meets the ground: its heights are still there, and the
            // model is fitted to them (Ground.raw in the script), so the capture reads them from the height map.
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                Vector3 corner = terrain.transform.position, size = terrain.terrainData.size;
                if (from.x >= corner.x && from.x <= corner.x + size.x && from.z >= corner.z && from.z <= corner.z + size.z)
                {
                    float sampled = terrain.SampleHeight(from) + corner.y;
                    if (sampled > height)
                    {
                        height = sampled;
                        rock = false;
                    }
                }
            }
            return !float.IsNegativeInfinity(height);
        }

        [MenuItem("Tools/World/Build Warehouse Prefab")]
        private static void BuildMenu() => Build();

        /// <summary>
        /// Rebuilds the prefab from the model and its parts file. A missing model, a model object the parts file
        /// names but the FBX lacks, or a material that is not a camp material stops before saving, so the prefab
        /// (and the scene instance that follows it) is left as it was.
        /// </summary>
        internal static GameObject Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return null;
            }
            JObject parts = ReadParts();
            // The script has just rewritten the FBX beside the parts file: never pair new parts with the old import.
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                SiteInteriors.RemapInside(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var door = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            bool doorUsable = door != null && door.GetComponent<DoorInteractable>() != null && door.GetComponent<Lockable>() != null;
            if (parts == null || model == null || lantern == null || dayNight == null || glow == null || !doorUsable)
            {
                GameLog.Error(TAG, $"Need {MODEL_PATH}, {PARTS_PATH} (run build_warehouse.py), {LANTERN_PATH}, {DAY_NIGHT}, {GLOW} and {DOOR_PATH} (with DoorInteractable + Lockable); {PREFAB_PATH} left as it was.");
                return null;
            }
            var absent = new List<string>();
            var (skill, cellarKey) = RouteDoorLocks.Load(RouteDoorLocks.KEY_WAREHOUSE_CELLAR, absent);
            var (_, tunnelKey) = RouteDoorLocks.Load(RouteDoorLocks.KEY_GANG_TUNNEL, absent);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryReadCellar(parts, out CellarFacts cellar, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun build_warehouse.py); {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryReadQuay(parts, out QuayFacts quay, out problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun build_warehouse.py); {PREFAB_PATH} left as it was.");
                return null;
            }
            foreach (string list in PartLists)
            {
                if (parts[list] is JArray) continue;
                GameLog.Error(TAG, $"{PARTS_PATH} has no list '{list}' (rerun build_warehouse.py); {PREFAB_PATH} left as it was.");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(PREFAB_PATH));
            try
            {
                if (!BuildModel(root.transform, model, parts) || !BuildBoxes(root.transform, parts)) return null;
                foreach (JToken point in parts["lanterns"]) BuildLantern(root.transform, (JObject)point, lantern, dayNight, glow);
                RouteDoorLocks.Lock(BuildDoor(root.transform, door, CELLAR_DOOR, CELLAR_DOOR_SAVE_ID,
                    new DoorFacts { Position = cellar.DoorPosition, Yaw = cellar.DoorYaw, ScaleY = cellar.DoorScaleY, OpenAngle = cellar.DoorOpenAngle }), skill, cellarKey);
                if (cellar.HasTunnel)
                    RouteDoorLocks.Lock(BuildDoor(root.transform, door, TUNNEL_DOOR, TUNNEL_DOOR_SAVE_ID, cellar.TunnelDoor), skill, tunnelKey);
                else
                    GameLog.Warn(TAG, $"{PARTS_PATH} has no cellar.tunnel: no {TUNNEL_DOOR} built (rerun build_warehouse.py)");
                BuildDoor(root.transform, door, TALLY_DOOR, TALLY_DOOR_SAVE_ID, quay.TallyDoor);

                string folder = PREFAB_PATH.Substring(0, PREFAB_PATH.LastIndexOf('/'));
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool saved);
                if (saved) GameLog.Info(TAG, $"Saved {PREFAB_PATH} ({parts.Value<int?>("total")} triangles)");
                else GameLog.Error(TAG, $"Could not save {PREFAB_PATH}");
                return saved ? prefab : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The model's objects under <c>Model</c>. Roof and hoist are Not Walkable; the rubble is left out of the bake.</summary>
        private static bool BuildModel(Transform root, GameObject model, JObject parts)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = MODEL;
            instance.transform.localPosition = Vector3.zero;
            bool complete = true;
            foreach (JToken name in parts["objects"])
            {
                Transform part = instance.transform.Find((string)name);
                if (part == null || !part.TryGetComponent(out MeshRenderer renderer))
                {
                    GameLog.Error(TAG, $"'{MODEL_PATH}' has no object '{name}'; {PREFAB_PATH} left as it was.");
                    complete = false;
                    continue;
                }
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                    GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab).");
                    complete = false;
                }
            }
            foreach (string name in NotWalkableParts)
            {
                Transform part = instance.transform.Find(name);
                if (part == null) continue;
                var modifier = part.gameObject.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NOT_WALKABLE;
            }
            foreach (string name in new[] { RUBBLE, MARKS, STRAW })
            {
                Transform part = instance.transform.Find(name);
                if (part != null) part.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            return complete;
        }

        /// <summary>
        /// Walk surfaces (scaled boxes directly under the root, as the graybox had them), solid colliders by group
        /// and Not Walkable volumes along the handrails, all from the parts file.
        /// </summary>
        private static bool BuildBoxes(Transform root, JObject parts)
        {
            bool ramp = false;
            foreach (JToken token in parts["walk"])
            {
                Transform walk = Box(root, (JObject)token, scaled: true);
                ramp |= walk.name == RAMP_CAMP;
            }
            if (!ramp)
            {
                GameLog.Error(TAG, $"{PARTS_PATH} has no walk surface '{RAMP_CAMP}' (the home yard's tarp is tied to it); {PREFAB_PATH} left as it was.");
                return false;
            }

            var colliders = new GameObject(COLLIDERS).transform;
            colliders.SetParent(root, false);
            var groups = new Dictionary<string, Transform>();
            foreach (JToken token in parts["colliders"])
            {
                var box = (JObject)token;
                string group = (string)box["group"] ?? "Other";
                if (!groups.TryGetValue(group, out Transform parent))
                {
                    parent = new GameObject(group).transform;
                    parent.SetParent(colliders, false);
                    groups[group] = parent;
                }
                Box(parent, box, scaled: false);
            }

            var volumes = new GameObject(NAVMESH).transform;
            volumes.SetParent(root, false);
            foreach (JToken token in parts["notWalkable"])
            {
                var box = (JObject)token;
                var holder = new GameObject((string)box["name"]).transform;
                holder.SetParent(volumes, false);
                holder.localPosition = Vector(box["centre"]);
                holder.localRotation = Quaternion.Euler(Vector(box["euler"]));
                var volume = holder.gameObject.AddComponent<NavMeshModifierVolume>();
                volume.center = Vector3.zero;
                volume.size = Vector(box["size"]);
                volume.area = NOT_WALKABLE;
            }
            return true;
        }

        private static Transform Box(Transform parent, JObject box, bool scaled)
        {
            var holder = new GameObject((string)box["name"]).transform;
            holder.SetParent(parent, false);
            holder.localPosition = Vector(box["centre"]);
            holder.localRotation = Quaternion.Euler(Vector(box["euler"]));
            var collider = holder.gameObject.AddComponent<BoxCollider>();
            if (scaled) holder.localScale = Vector(box["size"]);
            else collider.size = Vector(box["size"]);
            return holder;
        }

        /// <summary>
        /// A door of the model (the cellar's dock door, the tally room's): the game's door prefab on the model's
        /// jamb, unlocked (the route's doors are then locked by <see cref="RouteDoorLocks"/>), swinging into the room, with a fixed save id (a rebuild keeps the saved door state). Left
        /// out of the bake, so the shut leaf does not cut the room off the NavMesh.
        /// </summary>
        private static GameObject BuildDoor(Transform root, GameObject prefab, string name, string saveId, DoorFacts facts)
        {
            var door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            door.name = name;
            door.transform.localPosition = facts.Position;
            door.transform.localRotation = Quaternion.Euler(0f, facts.Yaw, 0f);
            door.transform.localScale = new Vector3(1f, facts.ScaleY, 1f);
            door.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            var doorSo = new SerializedObject(door.GetComponent<DoorInteractable>());
            doorSo.FindProperty("_openAngle").floatValue = facts.OpenAngle;
            doorSo.FindProperty("_swingsBothWays").boolValue = name != TUNNEL_DOOR; // the tunnel is no wider than the leaf
            doorSo.ApplyModifiedPropertiesWithoutUndo();

            var lockSo = new SerializedObject(door.GetComponent<Lockable>());
            lockSo.FindProperty("_isLocked").boolValue = false;
            lockSo.ApplyModifiedPropertiesWithoutUndo();

            var saveable = door.GetComponent<SaveableObject>();
            if (saveable == null) saveable = door.AddComponent<SaveableObject>(); // the prefab has none; scene doors add it
            var saveSo = new SerializedObject(saveable);
            saveSo.FindProperty(Game.Editor.Save.SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = saveId;
            saveSo.ApplyModifiedPropertiesWithoutUndo();
            return door;
        }

        /// <summary>
        /// A kit lantern on the model's bracket, with a clock-driven light and glow (dark by day). A point marked
        /// <c>always</c> gets a low light that is simply on, and no clock.
        /// </summary>
        private static void BuildLantern(Transform root, JObject point, GameObject kit, DayNightConfigSO dayNight, Material glowMaterial)
        {
            var lantern = (GameObject)PrefabUtility.InstantiatePrefab(kit, root);
            PrefabUtility.UnpackPrefabInstance(lantern, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            lantern.name = (string)point["name"];
            lantern.transform.localPosition = Vector(point["position"]);
            foreach (Collider collider in lantern.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            lantern.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            if (point.Value<bool?>("always") == true)
            {
                var steady = new GameObject("Light");
                steady.transform.SetParent(lantern.transform, false);
                steady.transform.localPosition = new Vector3(0f, -0.05f, 0.25f * (float)point["out"]);
                var burning = steady.AddComponent<Light>();
                burning.type = LightType.Point;
                burning.color = LanternColor;
                bool side = lantern.name == SIDE_LANTERN;
                burning.intensity = side ? ALWAYS_INTENSITY : CELLAR_INTENSITY;
                burning.range = ALWAYS_RANGE;
                // With shadows: a light that is on by day would otherwise show through the walls, on the dock and in the hall.
                burning.shadows = LightShadows.Soft;
                SiteLights.UseSiteShadowTier(burning);
                if (side) SiteLights.Bury(burning, root.InverseTransformPoint(steady.transform.position).y, SIDE_EYE_TOP);
                return;
            }

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glow";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(lantern.transform, false);
            quad.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            quad.transform.localScale = new Vector3(0.16f, 0.2f, 1f);
            var glow = quad.GetComponent<MeshRenderer>();
            glow.sharedMaterial = glowMaterial;
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            glow.enabled = false; // lit by ClockNightLight; a disabled renderer also stays out of the bake

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(lantern.transform, false);
            // Out from the wall, so the boards behind the lantern are lit rather than cut by the light's own shell.
            lightObject.transform.localPosition = new Vector3(0f, -0.05f, 0.25f * (float)point["out"]);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LanternColor;
            light.intensity = LANTERN_INTENSITY;
            light.range = LANTERN_RANGE;
            light.shadows = LightShadows.None;
            light.enabled = false; // ClockNightLight switches it on at dusk

            var nightLight = lantern.AddComponent<ClockNightLight>();
            var so = new SerializedObject(nightLight);
            so.FindProperty("_config").objectReferenceValue = dayNight;
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_billboard").objectReferenceValue = quad.transform;
            so.FindProperty("_glowColor").colorValue = LanternGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector3 Vector(JToken array) => new Vector3((float)array[0], (float)array[1], (float)array[2]);

        private static string Invariant(System.FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        private static JObject ReadParts()
        {
            if (!File.Exists(PARTS_PATH)) return null;
            try
            {
                return JObject.Parse(File.ReadAllText(PARTS_PATH));
            }
            catch (System.Exception e) when (e is Newtonsoft.Json.JsonException || e is IOException)
            {
                GameLog.Error(TAG, $"{PARTS_PATH} could not be read: {e.Message}");
                return null;
            }
        }
    }
}
