using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.AI;
using Game.Core;
using Game.Editor.NPCs;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Company hunting camp in the Old Beeches, a generated prefab built round a Blender model
    /// (<c>Art/Environment/Camp/models/hunting camp</c>): the log shelter, the fire, the meat pole, the skinning corner, hides stretched to
    /// dry, the smoking rack, the arrow bench and the spare snares. The farm's contract and code (<see cref="FarmBuilder"/>): one object per
    /// piece under <c>Pieces</c>, its root at the world's origin and not turned. <see cref="Area1SitesBuilder"/> seats it, or builds the
    /// graybox when it can't. <see cref="Place"/> puts the three beds and the log seats, which the scene owns, where the pieces want them.
    /// </summary>
    public static class HuntingCampBuilder
    {
        private const string TAG = "[HuntingCampBuilder]";
        internal const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/hunting camp/";
        private const string GROUND_PATH = MODEL_FOLDER + "Source~/hunting_camp_ground.json";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string BED_PATH = "Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab", SEAT_PATH = "Assets/_Game/Prefabs/World/Seats/Seat_Log.prefab";
        internal const string LODGE = "Lodge", FIRE = "Fire", CAMP = "/Camp", HOLDER = "HuntingCamp";
        internal const int BEDS = 3, SEATS = 3;
        private const string LEAD = "/Quests/WorkSiteManagers/LeadHunter", LEAD_SPOT = "/Quests/WorkSiteManagers/LeadHunter_Spot", LEAD_SNARES = "LeadHunter_SpareSnares";
        private static readonly Vector2 SnaresAt = new Vector2(24.28f, 228.78f);

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = 6f, GRID_MIN_Z = 196f, GRID_STEP = 0.5f;
        private const int GRID_SIDE = 109;

        public static readonly FarmBuilder.Site Camp = new FarmBuilder.Site
        {
            Name = "HuntingCamp", Root = "HuntingCamp", Script = "build_hunting_camp.py",
            Graybox = new[] { "Shelter", "FireRing", "HideRack_0", "HideRack_1", "MeatPole" },
            Needed = new[] { LODGE, FIRE },
            Anchors = new[] { ("bed0", 4), ("bed1", 4), ("bed2", 4), ("seat0", 4), ("seat1", 4), ("seat2", 4), ("skinning", 4), ("scraping", 4), ("fletching", 4) },
            Lights = new[] { ("CampFire", new Color(1f, 0.58f, 0.3f), 9f, 11f), ("SmokeFire", new Color(1f, 0.5f, 0.25f), 2f, 4f), ("LodgeLantern", new Color(1f, 0.7f, 0.42f), 3.5f, 6f) },
            PrefabFolder = "Assets/_Game/Prefabs/World/HuntingCamp/", ModelFolder = MODEL_FOLDER, Under = "/Area1_Blockout/", Command = "Tools/World/Build Hunting Camp Prefab",
            OwnSlots = new[]
            {
                ("Hc_Hide", MATERIALS + "M_Camp_Hide.mat"), ("Hc_Bone", MATERIALS + "M_Camp_Bone.mat"), ("Hc_Deer", MATERIALS + "M_Camp_HangingDeer.mat"),
                ("Hc_HideFrame", MATERIALS + "M_Camp_HideFrame.mat"), ("Hc_Hare", MATERIALS + "M_Camp_Hare.mat"),
            },
        };

        /// <summary>The terrain's heights under the camp. Run after sculpting there, then rerun the model script and rebuild the prefab.</summary>
        [MenuItem("Tools/World/Capture Hunting Camp Ground")]
        internal static void CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no Area1_Blockout; nothing written.");
                return;
            }
            float y = terrain.transform.position.y;
            var text = new StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture, "{{\"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {3}, \"heights\": [\n", GRID_MIN_X, GRID_MIN_Z, GRID_STEP, GRID_SIDE));
            for (int row = 0; row < GRID_SIDE; row++)
            {
                text.Append('[');
                for (int column = 0; column < GRID_SIDE; column++)
                    text.Append((terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + y).ToString("F3", CultureInfo.InvariantCulture)).Append(column < GRID_SIDE - 1 ? "," : "");
                text.Append(row < GRID_SIDE - 1 ? "],\n" : "]\n");
            }
            text.Append("]}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH}. Rerun {Camp.Script}, then {Camp.Command}.");
        }

        [MenuItem("Tools/World/Build Hunting Camp Prefab")]
        private static void BuildMenu() => FarmBuilder.Build(Camp);

        [MenuItem("Tools/World/Place Hunting Camp")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab in place of the graybox when it isn't there yet, then puts the beds and log seats under <c>/Camp/HuntingCamp</c>
        /// on the marks of the pieces <b>as they stand in the scene</b>: run it again after moving the lodge or the fire by hand. It never
        /// saves and never bakes. False, with nothing changed, when something is missing.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            string problem = null;
            FarmBuilder.Facts facts = default;
            GameObject area = GameObject.Find("/Area1_Blockout"), camp = GameObject.Find(CAMP);
            var bed = AssetDatabase.LoadAssetAtPath<GameObject>(BED_PATH);
            var seat = AssetDatabase.LoadAssetAtPath<GameObject>(SEAT_PATH);
            if (area == null || camp == null || Terrain.activeTerrain == null) problem = "open StartingTown first (Area1_Blockout, Camp and the terrain are needed)";
            else if (bed == null || seat == null) problem = $"missing {(bed == null ? BED_PATH : SEAT_PATH)}";
            else if (!Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out problem)) { }
            else if (!FarmBuilder.CanSeat(Camp, features, out problem)) { }
            else FarmBuilder.TryRead(Camp, GuardPostBuilder.ReadParts(Camp.Parts), out facts, out problem);
            if (problem != null)
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return false;
            }

            Transform root = area.transform.Find(Camp.Root);
            if (root == null || root.Find(FarmBuilder.PIECES) == null) root = Seat(area.transform);
            Transform lodge = root.Find($"{FarmBuilder.PIECES}/{LODGE}"), fire = root.Find($"{FarmBuilder.PIECES}/{FIRE}");
            if (lodge == null || fire == null)
            {
                GameLog.Error(TAG, $"The camp in the scene has no {(lodge == null ? LODGE : FIRE)} piece (deleted by hand?); no bed or seat moved.");
                return false;
            }
            Transform holder = camp.transform.Find(HOLDER);
            if (holder == null)
            {
                holder = new GameObject(HOLDER).transform;
                Undo.RegisterCreatedObjectUndo(holder.gameObject, "Place Hunting Camp");
                holder.SetParent(camp.transform, false);
            }
            for (int i = 0; i < BEDS; i++)
            {
                float[] at = facts.Anchor($"bed{i}");
                Vector3 place = lodge.TransformPoint(new Vector3(at[0], 0f, at[2]));
                Stand(holder, bed, $"HunterBed_{i}", place, Quaternion.Euler(0f, lodge.eulerAngles.y + at[3], 0f));
            }
            for (int i = 0; i < SEATS; i++)
            {
                float[] at = facts.Anchor($"seat{i}");
                Vector3 place = fire.TransformPoint(new Vector3(at[0], 0f, at[2]));
                Vector3 look = fire.position - place;   // the sitters look along the prefab's +x
                Stand(holder, seat, $"FireSeat_{i}", place, Quaternion.Euler(0f, Mathf.Atan2(-look.z, look.x) * Mathf.Rad2Deg, 0f));
            }
            var report = new List<string>();
            var warnings = new List<string>();
            for (int i = 0; i < BEDS; i++)
                if (holder.Find($"HunterBed_{i}").GetComponentInChildren<Bed>(true) is Bed sleeper) CampCastScene.SettleBed($"HunterBed_{i}", sleeper, report, warnings);
            LeadHunterDay(holder, warnings);
            EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
            if (warnings.Count > 0) GameLog.Warn(TAG, $"To look at (before the NavMesh is baked here, bake and run this again): {string.Join("; ", warnings)}");
            GameLog.Info(TAG, "Hunting camp placed. Bake the NavMesh, then save.");
            return true;
        }

        /// <summary>
        /// Esteban Ibarra's day: snares at dawn, his place by the fire while there's light, a log in the evening, the first bed at night. Written
        /// once, while his routine is still the one block he stood through; his two men are the camp cast's (<see cref="CampCast"/>).
        /// </summary>
        private static void LeadHunterDay(Transform holder, List<string> warnings)
        {
            GameObject man = GameObject.Find(LEAD), spot = GameObject.Find(LEAD_SPOT);
            if (man == null || spot == null || !man.TryGetComponent(out NpcRoutine routine))
            {
                warnings.Add($"{LEAD} (with a routine) or {LEAD_SPOT} is missing: no day for the lead hunter");
                return;
            }
            var so = new SerializedObject(routine);
            SerializedProperty blocks = so.FindProperty("_blocks");
            if (blocks.arraySize > 1) return;
            Transform snares = spot.transform.parent.Find(LEAD_SNARES);
            if (snares == null)
            {
                snares = new GameObject(LEAD_SNARES).transform;
                Undo.RegisterCreatedObjectUndo(snares.gameObject, "Place Hunting Camp");
                snares.SetParent(spot.transform.parent, false);
                snares.SetPositionAndRotation(Area1Wilds.At(SnaresAt, Area1BlockoutBuilder.Ground(Terrain.activeTerrain, SnaresAt)), Quaternion.Euler(0f, 255f, 0f));
            }
            var day = new (string label, int from, int to, NpcActivity what, string place, Object at)[]
            {
                ("Snares", 5, 7, NpcActivity.Stand, "spot", snares), ("Camp", 7, 19, NpcActivity.Stand, "spot", spot.transform),
                ("Fire", 19, 22, NpcActivity.Sit, "seat", holder.Find("FireSeat_2").GetComponentInChildren<Seat>(true)),
                ("Sleep", 22, 5, NpcActivity.Sleep, "bed", holder.Find("HunterBed_0").GetComponentInChildren<Bed>(true)),
            };
            blocks.arraySize = day.Length;
            for (int i = 0; i < day.Length; i++)
            {
                SerializedProperty block = blocks.GetArrayElementAtIndex(i);
                block.FindPropertyRelative("label").stringValue = day[i].label;
                block.FindPropertyRelative("startHour").intValue = day[i].from;
                block.FindPropertyRelative("endHour").intValue = day[i].to;
                block.FindPropertyRelative("activity").intValue = (int)day[i].what;
                foreach (string place in new[] { "spot", "bed", "seat" }) block.FindPropertyRelative(place).objectReferenceValue = place == day[i].place ? day[i].at : null;
            }
            so.ApplyModifiedProperties();
        }

        /// <summary>The prefab under <paramref name="area"/>, in place of whatever stood there under its name.</summary>
        internal static Transform Seat(Transform area)
        {
            Transform old = area.Find(Camp.Root);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Camp.Prefab), area);
            instance.name = Camp.Root;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return instance.transform;
        }

        private static void Stand(Transform holder, GameObject prefab, string name, Vector3 at, Quaternion turn)
        {
            Transform thing = holder.Find(name);
            if (thing == null)
            {
                var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                made.name = name;
                thing = made.transform;
            }
            at.y = Area1BlockoutBuilder.Ground(Terrain.activeTerrain, new Vector2(at.x, at.z)) + 0.01f;
            thing.SetPositionAndRotation(at, turn);
            PrefabUtility.RecordPrefabInstancePropertyModifications(thing);
        }
    }
}
