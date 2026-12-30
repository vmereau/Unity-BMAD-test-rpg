using System.Collections.Generic;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.World
{
    /// <summary>
    /// What the scene owns in the fort keep and the underkeep, whose stone, ladders and furniture are pieces of the fort's
    /// prefab (<see cref="FortWallsBuilder"/>): the terrain's holes, the two doors onto the wall-walks, the Company's
    /// restricted ground and the look of the rooms no daylight reaches. Sizes come from the fort's parts file.
    /// </summary>
    public static class FortKeepBuilder
    {
        private const string TAG = "[FortKeepBuilder]";
        internal const string KEEP = "Keep";
        internal const string UNDERKEEP = "Underkeep";
        private const string SEATED = "/Area1_Blockout/Fort";
        private const string TERRAIN = "/Terrain_StartingArea";
        private const string AREAS = "/RestrictedAreas";
        private const string CAMP = "/Camp";
        private const string LOOKS = "/Environment/LookVolumes";
        internal const string OWN = "FortKeep";                // under Camp: the doors; under LookVolumes: the look
        internal const string AREA = "RA_FortKeep";
        private const string DOOR_PATH = "Assets/_Game/Prefabs/World/Doors/Poor small door.prefab";
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        internal const string LOOK_PATH = "Assets/_Game/Data/Look/Look_FortKeep.asset";
        private const float DOOR_SCALE_Y = 1.06f;               // the leaf is 2.01 m high, the doorways 2.15
        private const float LOOK_BLEND = 1.2f, LOOK_PRIORITY = 1f;
        private const float DARK_TOP = 1.5f;                    // m under the guardroom's floor where the dark look stops (it blends on from there)
        private const float POSE_TOLERANCE = 0.05f;

        /// <summary>The two doors at the guardroom's level, unlocked: the object, its hinge's anchor and its save id.</summary>
        internal static readonly (string name, string anchor, string saveId)[] Doors =
        {
            ("Door_WestWalk", "hingeSouth", "area1-fort-keep-door-west-walk"), ("Door_NorthWalk", "hingeEast", "area1-fort-keep-door-north-walk"),
        };

        /// <summary>The pieces the terrain's holes and the wall-walks are tied to: they can't be moved by hand.</summary>
        internal static readonly string[] Fixed = { KEEP, UNDERKEEP };

        // ---------------------------------------------------------------------------- terrain holes

        /// <summary>
        /// Opens the keep's and the portal's holes in a holes array a terrain run is about to write (the source asset has none of
        /// them). False, with nothing changed, when Sites would not seat the generated fort (no prefab, a bad parts file, a moved
        /// wall line): the graybox tower is smaller than the hole, so the ground stays solid.
        /// </summary>
        public static bool CutHoles(bool[,] holes, Vector2 terrainMin, float size, Dictionary<string, JObject> features)
        {
            if (holes == null) return false;
            if (!FortWallsBuilder.CanSeat(features, out FortWallsBuilder.Facts facts, out string problem))
            {
                GameLog.Error(TAG, $"{problem}; the fort keep's holes are not cut (its lower rooms are under solid ground until Tools/World/Place Area 1 Fort Keep runs).");
                return false;
            }
            Open(holes, terrainMin, size, facts.Holes);
            return true;
        }

        /// <summary>Opens a parts file's holes in a holes array.</summary>
        internal static void Open(bool[,] holes, Vector2 terrainMin, float size, JArray list)
        {
            foreach (JToken hole in list)
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, terrainMin, size, holes.GetLength(0));
                for (int z = cells.yMin; z < cells.yMax; z++)
                    for (int x = cells.xMin; x < cells.xMax; x++)
                        holes[z, x] = false;
            }
        }

        /// <summary>The script cuts whole hole cells of the terrain it was written for. False when the scene's terrain has others.</summary>
        internal static bool HolesFit(Terrain terrain, JArray holes, string script, out string problem)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            float cell = data.size.x / data.holesResolution;
            foreach (JToken hole in holes)
            {
                RectInt cells = GangCornerBuilder.HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                if (cells.width > 0 && cells.height > 0 && Mathf.Approximately(data.size.x, data.size.z)
                    && Mathf.Abs(corner.x + cells.xMin * cell - (float)hole[0]) < POSE_TOLERANCE && Mathf.Abs(corner.z + cells.yMin * cell - (float)hole[1]) < POSE_TOLERANCE
                    && Mathf.Abs(corner.x + cells.xMax * cell - (float)hole[2]) < POSE_TOLERANCE && Mathf.Abs(corner.z + cells.yMax * cell - (float)hole[3]) < POSE_TOLERANCE) continue;
                problem = $"the hole {hole.ToString(Newtonsoft.Json.Formatting.None)} does not fall on this terrain's hole cells ({cell:F4} m from {corner.x}, {corner.z}): change its holes in {script}";
                return false;
            }
            problem = null;
            return true;
        }

        /// <summary>
        /// Opens the holes and sinks every terrain corner that touches only hole cells to the height the parts file gives, under
        /// the floor there. A NavMesh bake collects the terrain without its holes: left as it was, the old hill would fill the
        /// undercroft. Nothing drawn or solid changes; it is a height edit, so capture the sculpt after.
        /// </summary>
        internal static (int opened, int sunk) CutSceneHoles(Terrain terrain, JArray holes)
        {
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position;
            int opened = 0, sunk = 0;
            foreach (JToken hole in holes)
            {
                RectInt rect = GangCornerBuilder.HoleCells(hole, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
                var cells = new HashSet<Vector2Int>();
                foreach (Vector2Int cell in rect.allPositionsWithin) cells.Add(cell);
                int here = 0;
                foreach (bool solid in data.GetHoles(rect.xMin, rect.yMin, rect.width, rect.height))
                    if (solid) here++;
                if (here > 0) data.SetHoles(rect.xMin, rect.yMin, new bool[rect.height, rect.width]);   // all false: open
                opened += here;
                float low = Mathf.Clamp01(((float)hole[4] - corner.y) / data.size.y);
                foreach (Vector2Int cell in cells)   // each inner corner is the low corner of one cell
                {
                    if (!WretchesShelvesBuilder.IsInner(cells, cell.x, cell.y) || Mathf.Abs(data.GetHeight(cell.x, cell.y) / data.size.y - low) < 1e-4f) continue;
                    data.SetHeights(cell.x, cell.y, new[,] { { low } });
                    sunk++;
                }
            }
            if (opened > 0 || sunk > 0) EditorUtility.SetDirty(data);
            return (opened, sunk);
        }

        // ------------------------------------------------------------------------------------ place

        [MenuItem("Tools/World/Place Area 1 Fort Keep")]
        private static void PlaceMenu() => Place();

        [MenuItem("Tools/World/Reset Fort Keep Restricted Area")]
        private static void ResetAreaMenu() => ResetArea();

        /// <summary>
        /// Settles what the scene owns in the keep, which Sites must have seated: opens the terrain's holes, hangs the two doors
        /// (under <c>Camp/FortKeep</c>, unlocked, found again by name on a rerun) and, only when missing, builds the restricted
        /// area and the look volume, both hand-owned from then on. Everything is checked before anything changes; it never saves
        /// and never bakes.
        /// </summary>
        internal static bool Place()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            CheckSeated(missing, out FortWallsBuilder.Facts facts);
            GameObject ground = GameObject.Find(TERRAIN), areas = GameObject.Find(AREAS), camp = GameObject.Find(CAMP), looks = GameObject.Find(LOOKS);
            Terrain terrain = ground == null ? null : ground.GetComponent<Terrain>();
            if (terrain == null || terrain.terrainData == null) missing.Add(TERRAIN + " (a Terrain with its data)");
            if (areas == null) missing.Add(AREAS);
            if (camp == null) missing.Add(CAMP);
            if (looks == null) missing.Add(LOOKS);
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DOOR_PATH);
            if (doorPrefab == null || doorPrefab.GetComponent<DoorInteractable>() == null || doorPrefab.GetComponent<Lockable>() == null) missing.Add(DOOR_PATH + " (with DoorInteractable + Lockable)");
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LOOK_PATH);
            if (look == null) missing.Add(LOOK_PATH);
            if (missing.Count == 0 && !HolesFit(terrain, facts.Holes, "fort_keep.py", out string problem)) missing.Add(problem);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            (int opened, int sunk) = CutSceneHoles(terrain, facts.Holes);
            Transform own = camp.transform.Find(OWN);
            if (own == null)
            {
                own = new GameObject(OWN).transform;
                own.SetParent(camp.transform, false);
                own.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            foreach ((string name, string anchor, string saveId) in Doors)
            {
                Transform door = own.Find(name);
                if (door == null) door = ShortMeasureBuilder.NewDoor(own, doorPrefab, name, saveId);
                float[] at = facts.Anchor(anchor);   // world x, y, z, yaw
                door.SetPositionAndRotation(new Vector3(at[0], at[1], at[2]), Quaternion.Euler(0f, at[3], 0f));
                door.localScale = new Vector3(1f, DOOR_SCALE_Y, 1f);
                var doorSo = new SerializedObject(door.GetComponent<DoorInteractable>());
                doorSo.FindProperty("_swingsBothWays").boolValue = false; // the wall-walk outside is no wider than the leaf
                doorSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(door.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(door);
            }
            bool area = BuildArea(areas.transform, facts, company, false);
            bool volume = BuildLook(looks.transform, facts, look);
            EditorSceneManager.MarkSceneDirty(own.gameObject.scene);
            GameLog.Info(TAG, $"Fort keep settled: {opened} terrain cell(s) opened and {sunk} corner(s) sunk{(sunk > 0 ? " (run Tools/World/Capture Area 1 Terrain Sculpt)" : "")}, {Doors.Length} doors hung; " +
                              $"restricted area {(area ? "built" : "left as it is (hand-owned; Tools/World/Reset Fort Keep Restricted Area rebuilds it)")}, look volume {(volume ? "built" : "left as it is")}. Rebake and save.");
            return true;
        }

        /// <summary>Rebuilds the restricted area from the parts file and touches nothing else. Never saves.</summary>
        internal static bool ResetArea()
        {
            if (Busy()) return false;
            var missing = new List<string>();
            CheckSeated(missing, out FortWallsBuilder.Facts facts);
            GameObject areas = GameObject.Find(AREAS);
            if (areas == null) missing.Add(AREAS);
            var company = AssetDatabase.LoadAssetAtPath<ScriptableObject>(COMPANY);
            if (company == null) missing.Add(COMPANY);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }
            BuildArea(areas.transform, facts, company, true);
            EditorSceneManager.MarkSceneDirty(areas.scene);
            GameLog.Info(TAG, "The fort keep's restricted area rebuilt. Save the scene.");
            return true;
        }

        private static bool Busy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null) return false;
            GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
            return true;
        }

        /// <summary>The fort's fixed pieces must stand in the scene where the script put them; what is wrong is added to <paramref name="missing"/>.</summary>
        private static void CheckSeated(List<string> missing, out FortWallsBuilder.Facts facts)
        {
            JObject parts = GuardPostBuilder.ReadParts(FortWallsBuilder.PARTS_PATH);
            if (!FortWallsBuilder.TryRead(parts, out facts, out string problem))
            {
                missing.Add($"{FortWallsBuilder.PARTS_PATH}: {problem}");
                return;
            }
            GameObject seated = GameObject.Find(SEATED);
            Transform pieces = seated == null ? null : seated.transform.Find(FortWallsBuilder.PIECES);
            if (pieces == null)
            {
                missing.Add($"{SEATED}/{FortWallsBuilder.PIECES} (run Tools/World/Build Area 1 Sites first)");
                return;
            }
            foreach (string name in Fixed)
            {
                Transform piece = pieces.Find(name);
                if (piece == null || !piece.gameObject.activeInHierarchy)
                {
                    missing.Add($"{SEATED}/{FortWallsBuilder.PIECES}/{name}, switched on (run Tools/World/Build Fort Walls Prefab)");
                    continue;
                }
                Vector3 want = facts.Origin + Pose(parts, name);
                if (Vector3.Distance(piece.position, want) > POSE_TOLERANCE || Quaternion.Angle(piece.rotation, Quaternion.identity) > 0.5f || Vector3.Distance(piece.lossyScale, Vector3.one) > 0.001f)
                    missing.Add($"{SEATED}/{FortWallsBuilder.PIECES}/{name} at {want}, not turned or scaled (the terrain's holes and the wall-walks are there: this piece cannot be moved by hand, the furniture can)");
            }
        }

        private static Vector3 Pose(JObject parts, string name)
        {
            foreach (JToken piece in parts["pieces"])
                if ((string)piece["name"] == name) return GuardPostBuilder.Vector(piece["position"]);
            return Vector3.zero;
        }

        /// <summary>
        /// The Company's own ground at all hours, for everyone (no fact makes it legal). An existing area is hand-owned and left
        /// alone unless <paramref name="reset"/>. True when built.
        /// </summary>
        private static bool BuildArea(Transform areas, FortWallsBuilder.Facts facts, ScriptableObject company, bool reset)
        {
            Transform old = areas.Find(AREA);
            if (old != null && !reset) return false;
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(AREA) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = facts.Origin;
            foreach ((string name, Vector3 centre, Vector3 size) in facts.Restricted)
            {
                var part = new GameObject(name) { layer = area.layer };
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

        /// <summary>The look of the rooms no daylight reaches: under the keep, and its two lowest rooms. Hand-owned once built. True when built.</summary>
        private static bool BuildLook(Transform looks, FortWallsBuilder.Facts facts, VolumeProfile profile)
        {
            if (looks.Find(OWN) != null) return false;
            var holder = new GameObject(OWN);
            holder.transform.SetParent(looks, false);
            holder.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float guardroom = facts.Anchor("floors")[3], mouth = facts.Anchor("portal")[0];
            foreach ((string _, Vector3 centre, Vector3 size) in facts.Restricted)
            {
                float bottom = centre.y - size.y * 0.5f, top = Mathf.Min(centre.y + size.y * 0.5f, guardroom - DARK_TOP);
                if (top <= bottom) continue;   // the roof
                float from = centre.x - size.x * 0.5f, to = centre.x + size.x * 0.5f;
                if (from <= mouth + 0.01f) from = mouth + LOOK_BLEND;   // it blends in behind the archway's front, not over the lane
                var box = holder.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3((from + to) * 0.5f, (bottom + top) * 0.5f, centre.z);
                box.size = new Vector3(to - from, top - bottom, size.z);
            }
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = LOOK_BLEND;
            volume.priority = LOOK_PRIORITY;
            volume.sharedProfile = profile;
            return true;
        }
    }
}
