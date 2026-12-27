using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The huts of the camp's five districts: one prefab for every plot, built round the Blender model
    /// (<c>Art/Environment/Camp/models/district huts</c>), and the command that hangs them on the scene's hut objects.
    /// A hut keeps its scene object (name, owner area, the door or counter under it), its doorway and its room, so
    /// furniture, beds, boxes and routines go on fitting. Contract: <c>Prefabs/World/Huts/CLAUDE.md</c>.
    /// </summary>
    public static class DistrictHutBuilder
    {
        private const string TAG = "[DistrictHuts]";
        private const string PREFABS = "Assets/_Game/Prefabs/World/Huts/";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/district huts/";
        private const string MODEL_PATH = MODEL_FOLDER + "DistrictHuts.fbx";
        public const string PARTS_PATH = MODEL_FOLDER + "DistrictHuts.json";
        private const string SCRIPT = "build_district_huts.py";
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset";
        private const string LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        internal const string CAMP = "/Area1_Blockout/TentCamp/";
        private const float INSET = 0.22f;      // wall centre line to the boards' inner face, as in the script
        public const int VERSION = 1;

        /// <summary>Parts that take one material of their own, whatever slot the script modelled them on.</summary>
        public static readonly (string part, string material)[] PartMaterials =
        {
            ("Bark", "M_Camp_BarkSlab"), ("Patch", "M_Camp_SackCloth"), ("Rag", "M_Camp_Rag"),
            ("Odd", "M_Camp_HutShellPale"),     // boards of another tree or a newer cut
            ("Feet", "M_Camp_TarredWood"),      // tar brushed on the foot of a post
        };

        /// <summary>A plot of the camp: the scene's hut object and the hut that stands there. <see cref="At"/>: world x, z and yaw it takes when it first replaces the old hut, if not that hut's; moved by hand later, it stays there.</summary>
        public readonly struct Plot
        {
            public readonly string District, Path, Hut;
            public readonly Vector3? At;

            public Plot(string district, string path, string hut, Vector3? at = null)
            {
                District = district;
                Path = path;
                Hut = hut;
                At = at;
            }

            public string Name => Path.Substring(Path.LastIndexOf('/') + 1);
        }

        private const string PLAYERS = "PlayersZone/worker-hut-", MAFIA = "MafiaZone/worker-hut-", OLD = "WretchesCorner/worker-hut-";

        /// <summary>
        /// A plot belongs to a district; a hut names its builders. The timber workers of the East Court also put up two log huts in the Warren
        /// and one in the Washing Yard.
        /// </summary>
        public static readonly Plot[] Plots =
        {
            new Plot(DistrictWoods.EAST_COURT, PLAYERS + "13", "Hut_Log_A"),
            new Plot(DistrictWoods.EAST_COURT, PLAYERS + "14 (2)", "Hut_Log_B"),
            new Plot(DistrictWoods.EAST_COURT, PLAYERS + "15", "Hut_Log_C"),
            new Plot(DistrictWoods.PITSIDE, MAFIA + "27", "Hut_Tar_A"),
            new Plot(DistrictWoods.PITSIDE, MAFIA + "29", "Hut_Tar_B"),
            new Plot(DistrictWoods.PITSIDE, MAFIA + "30", "Hut_Shop"),
            new Plot(DistrictWoods.PITSIDE, MAFIA + "26", "Hut_LowTar"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (7)", "Hut_Stack_A"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (9)", "Hut_Stack_B"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (8)", "Hut_Stilt_A"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (12)", "Hut_Stilt_B"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (6)", "Hut_Low_A"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (10)", "Hut_Log_D"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (11)", "Hut_Low_B"),
            new Plot(DistrictWoods.WARREN, PLAYERS + "02 (13)", "Hut_Log_E"),
            new Plot(DistrictWoods.WRETCHES, PLAYERS + "02 (3)", "Hut_Slant"),
            new Plot(DistrictWoods.WRETCHES, PLAYERS + "02 (4)", "Hut_Prop"),
            // Two rooms under one roof: the halves stand 2 x their half width apart, on one line.
            new Plot(DistrictWoods.KETTLE, PLAYERS + "03 (1)", "Hut_Row_A", new Vector3(1.827f, 34.346f, 354f)),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "03", "Hut_Row_B", new Vector3(4.81f, 34.66f, 354f)),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "02", "Hut_Row_C", new Vector3(-1.495f, 40.096f, 94f)),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "02 (1)", "Hut_Row_D", new Vector3(-1.705f, 37.104f, 94f)),
            new Plot(DistrictWoods.KETTLE, OLD + "17", "Hut_RowSmall_A", new Vector3(-4.80f, 40.05f, 276f)),
            new Plot(DistrictWoods.KETTLE, OLD + "17 (1)", "Hut_RowSmall_B", new Vector3(-4.528f, 42.636f, 276f)),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "04", "Hut_Porch_A"),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "05", "Hut_Porch_B"),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "06", "Hut_Porch_C"),
            new Plot(DistrictWoods.KETTLE, OLD + "18", "Hut_PorchSmall", new Vector3(-3.75f, 48.1f, 243.5f)),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "02 (2)", "Hut_Loft_A"),
            new Plot(DistrictWoods.KETTLE, PLAYERS + "02 (5)", "Hut_Log_F"),
            new Plot(DistrictWoods.KETTLE, OLD + "16", "Hut_LoftSmall", new Vector3(-4.6f, 36.2f, 274.5f)),
        };

        /// <summary>Checks the parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject parts, out string problem)
        {
            if (parts == null) { problem = "no parts file"; return false; }
            if (!GuardPostBuilder.IsNumber(parts["version"]) || (int)parts["version"] != VERSION) { problem = $"'version' must be {VERSION}"; return false; }
            if (!GuardPostBuilder.TryReadPieces(parts, out HashSet<string> names, out problem)) return false;
            foreach (JToken piece in parts["pieces"])
            {
                string name = (string)piece["name"];
                if (piece["district"]?.Type != JTokenType.String || !DistrictWoods.Woods.ContainsKey((string)piece["district"])) { problem = $"hut '{name}': unknown 'district'"; return false; }
                foreach (string pair in new[] { "half", "door", "roofReach" })
                    if (!(piece[pair] is JArray { Count: 2 } two) || !GuardPostBuilder.AllNumbers(two)) { problem = $"hut '{name}': '{pair}' must be two numbers"; return false; }
                foreach (string number in new[] { "eave", "lift", "top" })
                    if (!GuardPostBuilder.IsNumber(piece[number])) { problem = $"hut '{name}': no number '{number}'"; return false; }
                if (!(piece["ladders"] is JArray ladders)) { problem = $"hut '{name}': no list 'ladders'"; return false; }
                foreach (JToken ladder in ladders)
                    if (!(ladder is JObject) || ladder["name"]?.Type != JTokenType.String || !(ladder["position"] is JArray { Count: 3 } at) || !GuardPostBuilder.AllNumbers(at)
                        || !GuardPostBuilder.IsNumber(ladder["yaw"]) || !GuardPostBuilder.IsNumber(ladder["height"]) || !GuardPostBuilder.IsNumber(ladder["half"]))
                    {
                        problem = $"hut '{name}': a ladder needs name, position, yaw, height and half";
                        return false;
                    }
                if (piece["mirrored"]?.Type != JTokenType.Boolean) { problem = $"hut '{name}': no 'mirrored'"; return false; }
                foreach (string list in new[] { "goods", "lights", "lanterns" })
                    if (piece[list] is JArray { Count: > 0 }) { problem = $"hut '{name}': this builder does not build '{list}'"; return false; }
            }
            string lost = Plots.Select(p => p.Hut).FirstOrDefault(h => !names.Contains(h));
            problem = lost == null ? null : $"no hut '{lost}', which a plot names";
            return problem == null;
        }

        internal static string PrefabPath(string hut) => PREFABS + hut + ".prefab";

        /// <summary>The measures of a district hut in the terms of the old shells, for the tools that hang tarps or homes on a hut. False for anything else.</summary>
        internal static bool TryVariant(string prefabPath, out WorkerHutKitBuilder.Variant variant)
        {
            variant = default;
            if (string.IsNullOrEmpty(prefabPath) || !Path.GetFileName(prefabPath).StartsWith("Hut_")) return false;
            string name = Path.GetFileNameWithoutExtension(prefabPath);
            JToken hut = GuardPostBuilder.ReadParts(PARTS_PATH)?["pieces"].FirstOrDefault(p => (string)p["name"] == name);
            if (hut == null || Mathf.Abs((float)hut["half"][0] - WorkerHutKitBuilder.HALF_WIDTH) > 0.01f) return false;
            variant = new WorkerHutKitBuilder.Variant(name, (float)hut["half"][1], (bool)hut["mirrored"], WorkerHutKitBuilder.TIGHT_OVERHANG);
            return true;
        }

        private static Dictionary<string, float> _lifts;
        private static System.DateTime _liftsRead;

        /// <summary>How far a hut's floor lies over its origin: 0 but for the huts on stilts. Whatever is placed in a hut's room by the hut's own frame adds it.</summary>
        internal static float Lift(GameObject hut)
        {
            string path = PrefabUtility.IsAnyPrefabInstanceRoot(hut) ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hut) : null;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(PREFABS + "Hut_") || !File.Exists(PARTS_PATH)) return 0f;
            System.DateTime written = File.GetLastWriteTimeUtc(PARTS_PATH);
            if (_lifts == null || written != _liftsRead)
            {
                JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
                _lifts = TryRead(parts, out _) ? parts["pieces"].ToDictionary(p => (string)p["name"], p => (float)p["lift"]) : new Dictionary<string, float>();
                _liftsRead = written;
            }
            return _lifts.TryGetValue(Path.GetFileNameWithoutExtension(path), out float lift) ? lift : 0f;
        }

        [MenuItem("Tools/World/Build District Hut Prefabs")]
        private static void BuildMenu() => Build();

        /// <summary>Rebuilds every hut prefab from the model and its parts file. Anything missing stops before the first is saved. Scene instances follow, and keep what is set on <c>RestrictedArea</c>.</summary>
        internal static bool Build()
        {
            if (Busy()) return Refuse("Leave Play mode and close Prefab Mode first");
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            if (!TryRead(parts, out string problem)) return Refuse($"{PARTS_PATH}: {problem} (run {SCRIPT})");
            if (!File.Exists(MODEL_PATH)) return Refuse($"{MODEL_PATH} is missing (run {SCRIPT})");
            foreach ((string _, string material) in PartMaterials)
                if (DistrictWoods.Load(material) == null) return Refuse($"{material} is missing");

            var ladderConfig = AssetDatabase.LoadAssetAtPath<Game.World.LadderConfigSO>(LADDER_CONFIG);
            var ladderEvent = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var ladderSkin = AssetDatabase.LoadAssetAtPath<Game.World.LadderSkinSO>(LadderVisualBuilder.HUT_SKIN);
            if (ladderConfig == null || ladderEvent == null || ladderSkin == null) return Refuse($"{LADDER_CONFIG}, {LADDER_EVENT} or {LadderVisualBuilder.HUT_SKIN} is missing");

            AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
            GuardPostBuilder.Remap(MODEL_PATH);
            GroundworksBuilder.RemapWood(MODEL_PATH);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null) return Refuse($"{MODEL_PATH} did not import");

            var stage = new GameObject("DistrictHuts_Build");
            try
            {
                var source = (GameObject)PrefabUtility.InstantiatePrefab(model, stage.transform);
                PrefabUtility.UnpackPrefabInstance(source, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                string wrong = GroundworksBuilder.ModelProblem(source.transform, parts, MODEL_PATH);
                if (wrong != null) return Refuse(wrong);
                int saved = 0;
                foreach (JToken piece in parts["pieces"])
                {
                    GuardPostBuilder.BuildPiece(stage.transform, source.transform, (JObject)piece, null, null, null, null);
                    Transform hut = stage.transform.Find((string)piece["name"]);
                    Finish(hut, piece);
                    foreach (JToken ladder in piece["ladders"]) CampGatesBuilder.BuildLadder(hut, (JObject)ladder, ladderConfig, ladderEvent, ladderSkin);
                    PrefabUtility.SaveAsPrefabAsset(hut.gameObject, PrefabPath(hut.name), out bool ok);
                    if (!ok) 
                    {
                        GameLog.Error(TAG, $"Could not save {PrefabPath(hut.name)}; {saved} hut(s) were saved before it. Run the command again.");
                        return false;
                    }
                    saved++;
                }
                GameLog.Info(TAG, $"Saved {saved} hut prefabs ({parts.Value<int?>("total")} triangles)");
                return true;
            }
            finally
            {
                Object.DestroyImmediate(stage);
            }
        }

        private static void Finish(Transform hut, JToken piece)
        {
            string district = (string)piece["district"];
            DistrictWoods.Dress(hut, district);
            foreach ((string part, string name) in PartMaterials)
            {
                Transform mesh = hut.Find(part);
                if (mesh == null) continue;
                var renderer = mesh.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(DistrictWoods.Load(name), renderer.sharedMaterials.Length).ToArray();
            }
            // The room, floor to eave, as in the old shells: inactive and without owners until a scene hut switches it on.
            var area = new GameObject(WorkerHutKitBuilder.RESTRICTED_AREA) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(hut, false);
            float lift = (float)piece["lift"], eave = (float)piece["eave"];
            var box = area.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, lift + eave * 0.5f, 0f);
            box.size = new Vector3(((float)piece["half"][0] - INSET) * 2f, eave, ((float)piece["half"][1] - INSET) * 2f);
            area.AddComponent<Game.World.RestrictedArea>();
            area.SetActive(false);
        }

        [MenuItem("Tools/World/Place Area 1 District Huts")]
        private static void PlaceMenu()
        {
            foreach (string district in DistrictWoods.Woods.Keys)
                if (!Ready(district, out string problem)) { Refuse(problem); return; }
            foreach (string district in DistrictWoods.Woods.Keys) Place(district);
        }

        /// <summary>
        /// Hangs a district's huts on their plots and seats them on the ground, taking along what stands inside each room.
        /// A hut that already stands keeps its place and turn and is only seated again, so this also follows a dig. No undo. Never saves, never bakes.
        /// </summary>
        internal static bool Place(string district)
        {
            if (!Ready(district, out string problem)) return Refuse(problem);
            Terrain terrain = Terrain.activeTerrain;
            JObject parts = GuardPostBuilder.ReadParts(PARTS_PATH);
            Plot[] plots = Plots.Where(p => p.District == district).ToArray();
            int swapped = 0, carried = 0;
            foreach (Plot plot in plots)
            {
                Transform hut = GameObject.Find(CAMP + plot.Path).transform;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(plot.Hut));
                JToken now = parts["pieces"].First(p => (string)p["name"] == plot.Hut);
                string standing = PrefabUtility.IsAnyPrefabInstanceRoot(hut.gameObject) ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hut.gameObject) : null;
                Matrix4x4 before = Matrix4x4.TRS(hut.position + Vector3.up * Lift(hut.gameObject), hut.rotation, Vector3.one);
                List<Transform> inside = Inside(hut, before);
                bool isNew = standing != PrefabPath(plot.Hut);
                if (isNew)
                {
                    hut = standing != null ? Swap(hut, prefab) : Replace(hut, prefab);
                    swapped++;
                }
                Vector3 at = isNew && plot.At.HasValue ? plot.At.Value : new Vector3(hut.position.x, hut.position.z, hut.eulerAngles.y);
                var spot = new Vector3(at.x, 0f, at.y);
                spot.y = terrain.SampleHeight(spot) + terrain.transform.position.y;
                hut.SetPositionAndRotation(spot, Quaternion.Euler(0f, at.z, 0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(hut);
                Matrix4x4 move = Matrix4x4.TRS(spot + Vector3.up * (float)now["lift"], hut.rotation, Vector3.one) * before.inverse;
                if (Same(move)) continue;
                foreach (Transform thing in inside)
                {
                    thing.SetPositionAndRotation(move.MultiplyPoint3x4(thing.position), move.rotation * thing.rotation);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(thing);
                    carried++;
                }
            }
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            GameLog.Info(TAG, $"{district}: {plots.Length} huts stand, {swapped} of them new; {carried} things inside moved with them. This cannot be undone with Ctrl+Z. Rebake, then the ground, and save.");
            return true;
        }

        /// <summary>Everything a district needs to be placed; nothing is changed here.</summary>
        private static bool Ready(string district, out string problem)
        {
            problem = null;
            if (Busy()) problem = "Leave Play mode and close Prefab Mode first";
            else if (Terrain.activeTerrain == null || GameObject.Find(CAMP.TrimEnd('/')) == null) problem = "Open StartingTown first";
            else if (!TryRead(GuardPostBuilder.ReadParts(PARTS_PATH), out string wrong)) problem = $"{PARTS_PATH}: {wrong}";
            if (problem != null) return false;
            foreach (Plot plot in Plots.Where(p => p.District == district))
            {
                GameObject hut = GameObject.Find(CAMP + plot.Path);
                if (hut == null) problem = $"{CAMP}{plot.Path} is not in the scene";
                else if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(plot.Hut)) == null) problem = $"{PrefabPath(plot.Hut)} is missing (run Tools/World/Build District Hut Prefabs)";
                else if (!PrefabUtility.IsAnyPrefabInstanceRoot(hut))
                    foreach (Transform part in hut.transform)   // a graybox hut is replaced whole
                        if (System.Array.IndexOf(WorkerHutRollout.GrayboxParts, part.name) < 0 && !part.name.StartsWith("Finish_"))
                            problem = $"{CAMP}{plot.Path}/{part.name} is no part of a graybox hut and would be lost: move it out first";
                if (problem != null) return false;
            }
            return true;
        }

        private static bool Same(Matrix4x4 move) =>
            move.GetColumn(3) is var shift && new Vector3(shift.x, shift.y, shift.z).magnitude < 0.002f && Quaternion.Angle(move.rotation, Quaternion.identity) < 0.05f;

        /// <summary>The same scene object on another prefab: its name, place, owners and what hangs under it stay.</summary>
        private static Transform Swap(Transform hut, GameObject prefab)
        {
            string name = hut.name;
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(hut.gameObject, prefab, new PrefabReplacingSettings
            {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
                changeRootNameToAssetName = false,
            }, InteractionMode.AutomatedAction);
            hut.name = name;
            return hut;
        }

        /// <summary>A graybox hut gives way to a prefab instance of the same name, in its place among its siblings.</summary>
        private static Transform Replace(Transform graybox, GameObject prefab)
        {
            var hut = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, graybox.parent)).transform;
            hut.name = graybox.name;
            hut.SetSiblingIndex(graybox.GetSiblingIndex());
            hut.SetPositionAndRotation(graybox.position, graybox.rotation);
            Object.DestroyImmediate(graybox.gameObject);
            return hut;
        }

        // Where the things that stand in a hut are kept: their children are moved one by one. The hut's own goods are one group.
        private static readonly string[] Kept =
        {
            "/Camp/WorkerHuts/Chests", "/Camp/TradeGoods/WorkerHuts", "/Quests/TitheBarnShortfall", CAMP + "PlayersZone", CAMP + "MafiaZone", CAMP + "WretchesCorner",
            CAMP + "PlayersZone/HomeYardDressing/TamHut", CAMP + "PlayersZone/HomeYardDressing/BrenHut", "/Environment/LookVolumes/CampInteriors",
        };

        /// <summary>What stands in a hut's room (floor to roof, between the walls), whatever object holds it.</summary>
        private static List<Transform> Inside(Transform hut, Matrix4x4 frame)
        {
            var found = new List<Transform>();
            GameObject own = GameObject.Find("/Camp/WorkerHuts/Interior/" + hut.name);
            if (own != null) found.Add(own.transform);
            Matrix4x4 local = frame.inverse;
            foreach (string path in Kept)
            {
                GameObject holder = GameObject.Find(path);
                if (holder == null) continue;
                foreach (Transform child in holder.transform)
                {
                    if (child == hut || child.name.StartsWith("worker-") || child.childCount > 40) continue;
                    Vector3 p = local.MultiplyPoint3x4(child.position);
                    if (Mathf.Abs(p.x) < 1.42f && Mathf.Abs(p.z) < 1.42f && p.y > -0.3f && p.y < 2.6f) found.Add(child);
                }
            }
            return found;
        }

        private static bool Busy() => EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null;

        private static bool Refuse(string why)
        {
            GameLog.Error(TAG, $"{why}; nothing changed.");
            return false;
        }
    }
}
