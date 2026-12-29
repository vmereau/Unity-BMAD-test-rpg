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
    /// The Area 1 dock guard post: the prefab built round the Blender model
    /// (<c>Art/Environment/Camp/models/guard post</c>) and the command that moves the hand-owned objects to it.
    /// The post is a set of <b>pieces</b> (the house, the store, both fence parts, the gateway, the sentry shelter,
    /// the cage, the fire, the table, the privy...), each one object under <c>Pieces</c> with its meshes, walk
    /// surfaces, colliders, Not Walkable volumes, lights and kit props as children: a piece moved or switched off by
    /// hand in the scene takes all of them along, and the Hand Edits window keeps the move through a Sites run.
    /// The model script writes a parts file that this builder, <see cref="Area1SitesBuilder"/> and the tests read,
    /// so no size is written twice. The root's frame is the house's as built: z along the house toward its
    /// north-east end, x toward the palisade bank, y up; origin on the floor's top at the house's centre; the root
    /// stands turned in the scene. Look: <c>Art/Environment/Camp/GUARD_POST_CONCEPTS.md</c>.
    /// </summary>
    public static class GuardPostBuilder
    {
        private const string TAG = "[GuardPostBuilder]";
        internal const string PREFAB_PATH = "Assets/_Game/Prefabs/World/GuardPost/GuardPost.prefab";
        private const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/guard post/";
        private const string MODEL_PATH = MODEL_FOLDER + "GuardPost.fbx";
        internal const string PARTS_PATH = MODEL_FOLDER + "GuardPost.json";
        private const string SCRIPT = "build_guard_post.py";
        private const string REMAP_SOURCE = "Assets/_Game/Art/Environment/Camp/models/warehouse/Warehouse.fbx";
        private const string CLOTH_SLOT = "Wh_Tarp";   // the library's cloth slot: sackcloth here (mattresses, cloaks, shirts)
        private const string CLOTH = "Assets/_Game/Art/Environment/Camp/Materials/M_Camp_SackCloth.mat";
        private const string BANNER = "Banner";         // the one part that takes the camp's flag material
        private const string FLAG = "Assets/_Game/Art/Materials/Blockout_CompanyFlag.mat";
        private const string LANTERN_PATH = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const string GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        internal const string PIECES = "Pieces";
        internal const string HOUSE = "House";          // the bed and the chest stand in its frame
        internal const string SENTRY = "Sentry";        // the Dock Guard's day spot stands in its frame
        internal const string COLLIDERS = "Colliders";
        private const string NAVMESH = "NavMesh";
        internal const int VERSION = 3;
        private const int NOT_WALKABLE = 1;
        private const float POSE_TOLERANCE = 0.05f;
        private static readonly string[] BoxLists = { "walk", "colliders", "notWalkable" };
        private static readonly (string name, int count)[] Anchors =
        {
            ("door", 4), ("window", 4), ("room", 5), ("bed", 4), ("chest", 4), ("sentrySpot", 4), ("sentrySpotLocal", 4), ("fence", 3),
            ("gateway", 4), ("sentry", 4), ("cage", 4), ("ridge", 1), ("chimneyTop", 3),
        };

        // Scene objects the place command edits (hand-owned, so found by rooted path: an authoring command, not a builder).
        private const string POST = "/Area1_Blockout/GuardPost";
        private const string BED = "/SmugglersTunnel/DockGuardBed";
        private const string CHEST = "/SmugglersTunnel/DockGuardChest";
        private const string SPOT = "/NpcRoutineSpots/DockGuard_GuardPost";
        private const string GUARD = "/NPCs/Company/DockGuard";
        private const string AREAS = "/RestrictedAreas";
        internal const string AREA = "RA_GuardPost";
        private const string OLD_AREA_BOX = "/RestrictedAreas/RA_Docks/RA Guard post";
        private const string OWNER = "Assets/_Game/Data/Factions/Faction_Company.asset";

        // To be judged in Play at 23:00 (GUARD_POST_CONCEPTS.md -> G6): the lantern, the yard fire, the hearth through the door.
        private static readonly Color LanternColor = new Color(1f, 0.7f, 0.42f);
        private static readonly Color LanternGlow = new Color(2.4f, 1.2f, 0.45f, 1f);
        private static readonly Color FireColor = new Color(1f, 0.6f, 0.32f);
        private const float LANTERN_INTENSITY = 5f, LANTERN_RANGE = 7f;
        private const float FIRE_INTENSITY = 6f, FIRE_RANGE = 7f;

        /// <summary>What the parts file says about where the post stands and what the scene needs from it.</summary>
        public struct PostFacts
        {
            /// <summary>World x, z of the origin.</summary>
            public Vector2 Centre;
            public float Yaw;
            public float FloorWorldY;
            public JObject Anchors;
            /// <summary>The restricted ground the script proposes, as world boxes: min x, max x, min z, max z.</summary>
            public Vector4[] RestrictedBoxes;
            /// <summary>World y the restricted boxes span: bottom, top.</summary>
            public Vector2 RestrictedY;

            public Vector3 Origin => new Vector3(Centre.x, FloorWorldY, Centre.y);
            public Quaternion Rotation => Quaternion.Euler(0f, Yaw, 0f);

            /// <summary>A point of the prefab's frame, in the world (with every piece where the script put it).</summary>
            public Vector3 World(Vector3 local) => Origin + Rotation * local;

            public float[] Anchor(string name)
            {
                var array = (JArray)Anchors[name];
                var values = new float[array.Count];
                for (int i = 0; i < values.Length; i++) values[i] = (float)array[i];
                return values;
            }
        }

        /// <summary>Reads the post's facts from a parts file. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryReadPost(JObject parts, out PostFacts post, out string problem)
        {
            post = default;
            if (parts == null)
            {
                problem = "no parts file";
                return false;
            }
            if (!IsNumber(parts["version"]) || (int)parts["version"] != VERSION)
            {
                problem = $"'version' must be {VERSION}";
                return false;
            }
            if (!(parts["centre"] is JArray centre) || centre.Count != 2 || !AllNumbers(centre) || !IsNumber(parts["yaw"]) || !IsNumber(parts["floorWorldY"])
                || !IsNumber(parts["floorAboveGround"]))
            {
                problem = "'centre' must be [x, z], with 'yaw', 'floorWorldY' and 'floorAboveGround' numbers";
                return false;
            }
            if (!(parts["anchors"] is JObject anchors))
            {
                problem = "no 'anchors'";
                return false;
            }
            foreach ((string name, int count) in Anchors)
            {
                if (anchors[name] is JArray values && values.Count == count && AllNumbers(values)) continue;
                problem = $"anchor '{name}' must be {count} numbers";
                return false;
            }
            if (!TryReadPieces(parts, out HashSet<string> seen, out problem)) return false;
            foreach (string needed in new[] { HOUSE, SENTRY })
                if (!seen.Contains(needed))
                {
                    problem = $"no piece '{needed}'";
                    return false;
                }
            if (!(parts["restricted"] is JObject restricted) || !(restricted["boxes"] is JArray areaBoxes) || areaBoxes.Count == 0
                || !(restricted["y"] is JArray span) || span.Count != 2 || !AllNumbers(span) || (float)span[1] <= (float)span[0])
            {
                problem = "'restricted' needs 'boxes' and 'y' [bottom, top]";
                return false;
            }
            var areas = new Vector4[areaBoxes.Count];
            for (int i = 0; i < areas.Length; i++)
            {
                if (!(areaBoxes[i] is JArray b) || b.Count != 4 || !AllNumbers(b) || (float)b[1] <= (float)b[0] || (float)b[3] <= (float)b[2])
                {
                    problem = "every 'restricted' box must be [min x, max x, min z, max z]";
                    return false;
                }
                areas[i] = new Vector4((float)b[0], (float)b[1], (float)b[2], (float)b[3]);
            }
            post = new PostFacts
            {
                Centre = new Vector2((float)centre[0], (float)centre[1]), Yaw = (float)parts["yaw"], FloorWorldY = (float)parts["floorWorldY"],
                Anchors = anchors, RestrictedBoxes = areas, RestrictedY = new Vector2((float)span[0], (float)span[1]),
            };
            problem = null;
            return true;
        }

        /// <summary>
        /// The <c>pieces</c> list of a parts file written by a piece-built model script (the guard post's, the
        /// fishery's): every piece has a name of its own, a pose, its meshes and its lists of boxes, lights and goods. A piece
        /// may have no mesh when it has goods: <see cref="BuildPiece"/> then makes an empty holder for them. <paramref name="rocksAlone"/>:
        /// or when it has kit rocks, for a caller that builds them.
        /// </summary>
        internal static bool TryReadPieces(JObject parts, out HashSet<string> seen, out string problem, bool rocksAlone = false)
        {
            if (!(parts["pieces"] is JArray pieces) || pieces.Count == 0)
            {
                seen = null;
                problem = "no list 'pieces'";
                return false;
            }
            seen = new HashSet<string>();
            foreach (JToken token in pieces)
            {
                if (!(token is JObject piece) || piece["name"] == null || piece["name"].Type != JTokenType.String || !IsVector(piece["position"]) || !IsNumber(piece["yaw"])
                    || !(piece["meshes"] is JArray meshes) || !(piece["lanterns"] is JArray) || !(piece["lights"] is JArray) || !(piece["goods"] is JArray goods))
                {
                    problem = "every 'pieces' entry needs name, position, yaw and the lists meshes, walk, colliders, notWalkable, lanterns, lights and goods";
                    return false;
                }
                string name = (string)piece["name"];
                if (meshes.Count == 0 && goods.Count == 0 && !(rocksAlone && piece["rocks"] is JArray rocks && rocks.Count > 0))   // a set table or a bed is a piece of goods alone, a rock face of kit rocks
                {
                    problem = $"piece '{name}' has neither meshes nor goods{(rocksAlone ? " nor rocks" : "")}";
                    return false;
                }
                if (!seen.Add(name))
                {
                    problem = $"two pieces are called '{name}'";
                    return false;
                }
                foreach (JToken inner in meshes)
                    if (!(inner is JObject mesh) || !IsText(mesh["object"]) || !IsText(mesh["part"]) || !IsText(mesh["nav"]))
                    {
                        problem = $"piece '{name}': every mesh needs object, part and nav";
                        return false;
                    }
                foreach (string list in BoxLists)
                {
                    if (!(piece[list] is JArray boxes))
                    {
                        problem = $"piece '{name}': no list '{list}'";
                        return false;
                    }
                    foreach (JToken inner in boxes)
                        if (!(inner is JObject box) || !IsText(box["name"]) || !IsVector(box["centre"]) || !IsVector(box["size"]) || !IsVector(box["euler"]))
                        {
                            problem = $"piece '{name}': every '{list}' entry needs name, centre, size and euler [x, y, z]";
                            return false;
                        }
                }
                foreach (JToken inner in piece["lanterns"])
                    if (!(inner is JObject point) || !IsText(point["name"]) || !IsVector(point["position"]) || !IsVector(point["out"]))
                    {
                        problem = $"piece '{name}': every lantern needs name, position and out [x, y, z]";
                        return false;
                    }
                foreach (JToken inner in piece["lights"])
                    if (!(inner is JObject point) || !IsText(point["name"]) || !IsVector(point["position"]))
                    {
                        problem = $"piece '{name}': every light needs name and position [x, y, z]";
                        return false;
                    }
                foreach (JToken inner in goods)
                    if (!(inner is JObject prop) || !IsText(prop["kit"]) || !IsVector(prop["position"]) || !IsVector(prop["euler"]) || !IsNumber(prop["scale"])
                        || prop["solid"] == null || prop["solid"].Type != JTokenType.Boolean || (float)prop["scale"] <= 0f || (prop["prefab"] != null && !IsText(prop["prefab"]))
                        || (prop["by"] != null && (!IsText(prop["by"]) || ((string)prop["by"] != SiteInteriors.PIVOT && (string)prop["by"] != SiteInteriors.BASE))))
                    {
                        problem = $"piece '{name}': every 'goods' entry needs kit, position, euler, scale (over 0) and solid; 'prefab' is a path, 'by' is {SiteInteriors.PIVOT} or {SiteInteriors.BASE}";
                        return false;
                    }
            }
            problem = null;
            return true;
        }

        internal static bool IsNumber(JToken token) => token != null && (token.Type == JTokenType.Float || token.Type == JTokenType.Integer);

        private static bool IsText(JToken token) => token != null && token.Type == JTokenType.String;

        internal static bool AllNumbers(JArray array)
        {
            foreach (JToken value in array)
                if (!IsNumber(value)) return false;
            return true;
        }

        private static bool IsVector(JToken token) => token is JArray array && array.Count == 3 && AllNumbers(array);

        // ---------------------------------------------------------------------------------- prefab

        [MenuItem("Tools/World/Build Guard Post Prefab")]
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
            JObject parts = ReadParts();
            if (File.Exists(MODEL_PATH))
            {
                AssetDatabase.ImportAsset(MODEL_PATH, ImportAssetOptions.ForceSynchronousImport);
                Remap(MODEL_PATH);
                SiteInteriors.RemapInside(MODEL_PATH);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN_PATH);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            var flag = AssetDatabase.LoadAssetAtPath<Material>(FLAG);
            var absent = new List<string>();
            if (model == null) absent.Add($"{MODEL_PATH} (run {SCRIPT})");
            if (parts == null) absent.Add($"{PARTS_PATH} (run {SCRIPT})");
            if (lantern == null) absent.Add(LANTERN_PATH);
            if (dayNight == null) absent.Add(DAY_NIGHT);
            if (glow == null) absent.Add(GLOW);
            if (flag == null) absent.Add(FLAG);
            if (absent.Count > 0)
            {
                GameLog.Error(TAG, $"Missing: {string.Join(", ", absent)}; {PREFAB_PATH} left as it was.");
                return null;
            }
            if (!TryReadPost(parts, out _, out string problem))
            {
                GameLog.Error(TAG, $"{PARTS_PATH}: {problem} (rerun {SCRIPT}); {PREFAB_PATH} left as it was.");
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
                foreach (JToken piece in parts["pieces"]) BuildPiece(pieces, source.transform, (JObject)piece, lantern, dayNight, glow, flag);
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

        /// <summary>The model's materials (Wh_*) point at the same camp materials as the warehouse's, except the cloth slot: sackcloth.</summary>
        internal static void Remap(string modelPath)
        {
            var source = AssetImporter.GetAtPath(REMAP_SOURCE) as ModelImporter;
            var target = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            var cloth = AssetDatabase.LoadAssetAtPath<Material>(CLOTH);
            if (source == null || target == null) return;
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = target.GetExternalObjectMap();
            bool changed = false;
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in source.GetExternalObjectMap())
            {
                if (pair.Key.type != typeof(Material) || pair.Value == null) continue;
                Object wanted = pair.Key.name == CLOTH_SLOT && cloth != null ? cloth : pair.Value;
                if (have.TryGetValue(pair.Key, out Object current) && current == wanted) continue;
                target.AddRemap(pair.Key, wanted);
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
                    if ((string)mesh["part"] == BANNER) continue;   // takes the flag material
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && SiteInteriors.IsCampOrKit(material.name)) continue;
                        GameLog.Error(TAG, $"'{name}' uses '{(material == null ? "no material" : material.name)}': remap the model's materials to M_Camp_* or M_Int_* (model importer, Materials tab).");
                        complete = false;
                    }
                }
            return complete;
        }

        /// <summary>
        /// One piece: an object at the pose the parts file gives, holding its meshes (modelled round the piece's own
        /// origin), its walk surfaces (scaled boxes), its colliders, its Not Walkable volumes, its lantern and lights.
        /// Roofs, furniture, fences and yard things are Not Walkable for the bake; cloth and thin iron are left out;
        /// the frame, the walls and the floor carry no modifier (one on the frame would cut the floor at every post).
        /// </summary>
        internal static void BuildPiece(Transform pieces, Transform model, JObject piece, GameObject lantern, DayNightConfigSO dayNight, Material glow, Material flag)
        {
            var holder = new GameObject((string)piece["name"]).transform;
            holder.SetParent(pieces, false);
            holder.localPosition = Vector(piece["position"]);
            holder.localRotation = Quaternion.Euler(0f, (float)piece["yaw"], 0f);

            foreach (JToken token in piece["meshes"])
            {
                Transform mesh = model.Find((string)token["object"]);
                mesh.SetParent(holder, false);
                mesh.localPosition = Vector3.zero;
                mesh.localRotation = Quaternion.identity;
                mesh.name = (string)token["part"];
                if (mesh.name == BANNER)
                {
                    var renderer = mesh.GetComponent<MeshRenderer>();
                    var flags = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < flags.Length; i++) flags[i] = flag;
                    renderer.sharedMaterials = flags;
                }
                switch ((string)token["nav"])
                {
                    case "notWalkable":
                        var modifier = mesh.gameObject.AddComponent<NavMeshModifier>();
                        modifier.overrideArea = true;
                        modifier.area = NOT_WALKABLE;
                        break;
                    case "ignore":
                        mesh.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                        break;
                }
            }

            foreach (JToken box in piece["walk"]) Box(holder, (JObject)box, scaled: true);
            if (((JArray)piece["colliders"]).Count > 0)
            {
                var colliders = new GameObject(COLLIDERS).transform;
                colliders.SetParent(holder, false);
                foreach (JToken box in piece["colliders"]) Box(colliders, (JObject)box, scaled: false);
            }
            if (((JArray)piece["notWalkable"]).Count > 0)
            {
                var volumes = new GameObject(NAVMESH).transform;
                volumes.SetParent(holder, false);
                foreach (JToken token in piece["notWalkable"])
                {
                    var box = (JObject)token;
                    var volumeHolder = new GameObject((string)box["name"]).transform;
                    volumeHolder.SetParent(volumes, false);
                    volumeHolder.localPosition = Vector(box["centre"]);
                    volumeHolder.localRotation = Quaternion.Euler(Vector(box["euler"]));
                    var volume = volumeHolder.gameObject.AddComponent<NavMeshModifierVolume>();
                    volume.center = Vector3.zero;
                    volume.size = Vector(box["size"]);
                    volume.area = NOT_WALKABLE;
                }
            }
            foreach (JToken point in piece["lanterns"]) BuildLantern(holder, (JObject)point, lantern, dayNight, glow);
            foreach (JToken point in piece["lights"]) BuildFireLight(holder, (JObject)point, dayNight);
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

        /// <summary>A kit lantern on the model's bracket, with a clock-driven light and glow (dark by day).</summary>
        private static void BuildLantern(Transform parent, JObject point, GameObject kit, DayNightConfigSO dayNight, Material glowMaterial)
        {
            var lantern = (GameObject)PrefabUtility.InstantiatePrefab(kit, parent);
            PrefabUtility.UnpackPrefabInstance(lantern, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            lantern.name = (string)point["name"];
            lantern.transform.localPosition = Vector(point["position"]);
            foreach (Collider collider in lantern.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            lantern.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            LightLantern(lantern, Vector(point["out"]), dayNight, glowMaterial);
        }

        /// <summary>A lantern that is part of its piece's own mesh: only its light and glow, at the flame.</summary>
        internal static void BuildLamp(Transform parent, JObject point, DayNightConfigSO dayNight, Material glowMaterial)
        {
            var lamp = new GameObject((string)point["name"]);
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = Vector(point["position"]);
            LightLantern(lamp, Vector(point["out"]), dayNight, glowMaterial);
        }

        private static void LightLantern(GameObject lantern, Vector3 outward, DayNightConfigSO dayNight, Material glowMaterial)
        {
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

            // Out from the post, so the wood behind the lantern is lit rather than cut by the light's own shell.
            Light light = NightLight(lantern.transform, outward * 0.25f + new Vector3(0f, -0.05f, 0f),
                LanternColor, LANTERN_INTENSITY, LANTERN_RANGE, LightShadows.None);
            Wire(lantern.AddComponent<ClockNightLight>(), dayNight, light, quad.transform, glow);
        }

        /// <summary>A fire (the hearth, the yard's pit): a clock-driven light with shadows, so it shows through the door and the gateway and no further.</summary>
        private static void BuildFireLight(Transform parent, JObject point, DayNightConfigSO dayNight)
        {
            var holder = new GameObject((string)point["name"]);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = Vector(point["position"]);
            Light light = NightLight(holder.transform, Vector3.zero, FireColor, FIRE_INTENSITY, FIRE_RANGE, LightShadows.Soft);
            Wire(holder.AddComponent<ClockNightLight>(), dayNight, light, null, null);
        }

        private static Light NightLight(Transform parent, Vector3 localPosition, Color color, float intensity, float range, LightShadows shadows)
        {
            var holder = new GameObject("Light");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPosition;
            var light = holder.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            SiteLights.UseSiteShadowTier(light);
            light.enabled = false; // ClockNightLight switches it on at dusk
            return light;
        }

        private static void Wire(ClockNightLight nightLight, DayNightConfigSO dayNight, Light light, Transform billboard, Renderer glow)
        {
            var so = new SerializedObject(nightLight);
            so.FindProperty("_config").objectReferenceValue = dayNight;
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_billboard").objectReferenceValue = billboard;
            so.FindProperty("_glowColor").colorValue = LanternGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = glow == null ? 0 : 1;
            if (glow != null) renderers.GetArrayElementAtIndex(0).objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------------------------ Sites

        /// <summary>
        /// Whether the generated post can stand at the layout's <c>guard-post</c>: the prefab exists, the parts file
        /// reads, and the layout has the pose the model was built for. False, with what is wrong, otherwise (the
        /// tool then builds the graybox post).
        /// </summary>
        internal static bool CanSeat(Vector2 layoutAt, float layoutYaw, out PostFacts post, out string problem)
        {
            post = default;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH) == null)
            {
                problem = $"{PREFAB_PATH} not found (run Tools/World/Build Guard Post Prefab)";
                return false;
            }
            if (!TryReadPost(ReadParts(), out post, out problem))
            {
                problem = $"{PARTS_PATH}: {problem} (rerun {SCRIPT})";
                return false;
            }
            if (Vector2.Distance(layoutAt, post.Centre) > POSE_TOLERANCE || Mathf.Abs(Mathf.DeltaAngle(layoutYaw, post.Yaw)) > 0.5f)
            {
                problem = $"the layout's guard-post stands at {layoutAt} turned {layoutYaw}, the model at {post.Centre} turned {post.Yaw}: " +
                          $"change CENTRE / YAW in {SCRIPT} and rebuild, or move the layout back";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Stands a prefab instance where the model was built for. Called again after the saved hand edits are
        /// applied: the root's pose comes from the parts file, never from an edit saved for the old graybox post
        /// (the pieces under it are what a hand edit moves).
        /// </summary>
        internal static void Seat(Transform root, PostFacts post) => root.SetPositionAndRotation(post.Origin, post.Rotation);

        /// <summary>
        /// The kit props of the post (crates, sacks, pots, mugs), each under the piece it belongs to, so it moves
        /// with it. The model's script owns where each stands (<c>goods</c> of a piece in the parts file, the
        /// piece's frame): this only maps a kit piece to it. Dressing stays out of the bake.
        /// </summary>
        internal static void BuildGoods(Transform root)
        {
            JObject parts = ReadParts();
            if (!TryReadPost(parts, out _, out _)) return;
            foreach (JToken token in parts["pieces"])
            {
                JArray goods = SiteInteriors.NotOurs(token);
                if (goods.Count == 0) continue;
                Transform piece = root.Find(PIECES + "/" + (string)token["name"]);
                if (piece == null)
                {
                    GameLog.Error(TAG, $"Goods: the prefab has no piece '{token["name"]}' (run Tools/World/Build Guard Post Prefab); its props are left out.");
                    continue;
                }
                foreach (JToken good in goods)
                {
                    string kit = (string)good["kit"];
                    Transform prop = WorkerHutKitBuilder.Piece(kit, piece, Vector3.zero);
                    prop.SetPositionAndRotation(piece.TransformPoint(Vector(good["position"])), piece.rotation * Quaternion.Euler(Vector(good["euler"])));
                    prop.localScale = Vector3.one * (float)good["scale"];
                    if (prop.GetComponentInChildren<Renderer>(true) == null)
                    {
                        GameLog.Error(TAG, $"Goods: kit piece '{kit}' not found; an empty '{prop.name}' stands in for it.");
                        continue;
                    }
                    if ((bool)good["solid"])
                        foreach (Collider collider in prop.GetComponentsInChildren<Collider>(true)) collider.enabled = true;
                    prop.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                }
            }
        }

        // ----------------------------------------------------------------------------------- scene

        [MenuItem("Tools/World/Place Area 1 Guard Post")]
        private static void PlaceMenu() => Place(false);

        [MenuItem("Tools/World/Reset Guard Post Restricted Area")]
        private static void ResetAreaMenu() => Place(true);

        /// <summary>
        /// Moves the hand-owned objects to the post <b>as it stands in the scene</b>: the Dock Guard's bed and chest
        /// into the guardhouse (the <c>House</c> piece's frame), his day spot (and himself) to the sentry shelter's
        /// mouth (the <c>Sentry</c> piece's frame). So after moving either piece by hand, run it again.
        /// <c>RestrictedAreas/RA_GuardPost</c> (the Company's, at all hours) is hand-owned: it is built from the
        /// script's boxes only when it does not exist, or when <paramref name="resetArea"/> asks for it; otherwise
        /// its boxes are left as they were edited. The old 21-06 box under <c>RA_Docks</c> is removed. Everything is
        /// checked before anything changes; it never saves and never bakes.
        /// </summary>
        internal static bool Place(bool resetArea = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            var missing = new List<string>();
            if (!TryReadPost(ReadParts(), out PostFacts post, out string problem)) missing.Add($"{PARTS_PATH}: {problem}");
            GameObject seated = GameObject.Find(POST);
            GameObject bed = GameObject.Find(BED), chest = GameObject.Find(CHEST), spot = GameObject.Find(SPOT), guard = GameObject.Find(GUARD), areas = GameObject.Find(AREAS);
            var owner = AssetDatabase.LoadAssetAtPath<ScriptableObject>(OWNER);
            Transform house = null, sentry = null;
            if (seated == null) missing.Add(POST);
            else if (problem == null && (!PrefabUtility.IsPartOfPrefabInstance(seated)
                                         || Vector3.Distance(seated.transform.position, post.Origin) > POSE_TOLERANCE
                                         || Mathf.Abs(Mathf.DeltaAngle(seated.transform.eulerAngles.y, post.Yaw)) > 0.5f))
                missing.Add($"{POST} is not the generated post at {post.Origin} (run Tools/World/Build Area 1 Sites first)");
            else if (seated != null)
            {
                house = seated.transform.Find(PIECES + "/" + HOUSE);
                sentry = seated.transform.Find(PIECES + "/" + SENTRY);
                if (house == null) missing.Add($"{POST}/{PIECES}/{HOUSE}");
                if (sentry == null) missing.Add($"{POST}/{PIECES}/{SENTRY}");
            }
            if (bed == null) missing.Add(BED);
            if (chest == null) missing.Add(CHEST);
            if (spot == null) missing.Add(SPOT);
            if (guard == null) missing.Add(GUARD);
            if (areas == null) missing.Add(AREAS);
            if (owner == null) missing.Add(OWNER);
            if (missing.Count > 0)
            {
                GameLog.Error(TAG, $"Open StartingTown first. Missing: {string.Join("; ", missing)}; nothing changed.");
                return false;
            }

            Move(bed.transform, house, post.Anchor("bed"));
            Move(chest.transform, house, post.Anchor("chest"));
            float[] at = post.Anchor("sentrySpotLocal");   // in the sentry shelter's frame: x, y, z, yaw
            Vector3 stand = sentry.TransformPoint(new Vector3(at[0], at[1], at[2]));
            foreach (Transform target in new[] { spot.transform, guard.transform })
            {
                target.SetPositionAndRotation(stand, Quaternion.Euler(0f, sentry.eulerAngles.y + at[3], 0f));
                EditorUtility.SetDirty(target);
            }
            bool had = areas.transform.Find(AREA) != null;
            bool built = !had || resetArea;
            if (built) BuildArea(areas.transform, post, owner);
            GameObject oldBox = GameObject.Find(OLD_AREA_BOX);
            if (oldBox != null) Object.DestroyImmediate(oldBox);
            EditorSceneManager.MarkSceneDirty(areas.scene);
            GameLog.Info(TAG, $"Guard post: bed and chest in the guardhouse, the Dock Guard's spot at ({stand.x:0.00}, {stand.z:0.00}), " +
                              (built ? $"{AREA} built from the script's {post.RestrictedBoxes.Length} boxes" : $"{AREA} left as it is (hand-owned; Tools/World/Reset Guard Post Restricted Area rebuilds it)") +
                              $"{(oldBox != null ? ", the old 21-06 box removed" : "")}. Rebake and save.");
            return true;
        }

        /// <summary>An object to an anchor of a piece's frame: x, y, z, yaw.</summary>
        private static void Move(Transform target, Transform piece, float[] anchor)
        {
            target.SetPositionAndRotation(piece.TransformPoint(new Vector3(anchor[0], anchor[1], anchor[2])), Quaternion.Euler(0f, piece.eulerAngles.y + anchor[3], 0f));
            EditorUtility.SetDirty(target);
        }

        /// <summary>
        /// The fenced yard and the house as one restricted area: a trigger box per strip of the parts file (an area's
        /// shape is every box under it). The boxes are world-aligned children of a hand-owned object: move, resize,
        /// add or delete them by hand when the fence or the house moves.
        /// </summary>
        private static void BuildArea(Transform areas, PostFacts post, ScriptableObject owner)
        {
            Transform old = areas.Find(AREA);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var area = new GameObject(AREA) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            area.transform.SetParent(areas, false);
            area.transform.position = post.Origin;
            for (int i = 0; i < post.RestrictedBoxes.Length; i++)
            {
                Vector4 b = post.RestrictedBoxes[i];   // min x, max x, min z, max z
                var strip = new GameObject($"Strip_{i}") { layer = area.layer };
                strip.transform.SetParent(area.transform, false);
                strip.transform.position = new Vector3((b.x + b.y) * 0.5f, (post.RestrictedY.x + post.RestrictedY.y) * 0.5f, (b.z + b.w) * 0.5f);
                var collider = strip.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(b.y - b.x, post.RestrictedY.y - post.RestrictedY.x, b.w - b.z);
            }
            var so = new SerializedObject(area.AddComponent<RestrictedArea>());
            SerializedProperty entities = so.FindProperty("_ownerEntities");
            entities.arraySize = 0;
            SerializedProperty factions = so.FindProperty("_ownerFactions");
            factions.arraySize = 1;
            factions.GetArrayElementAtIndex(0).objectReferenceValue = owner;
            so.FindProperty("_useHours").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Vector3 Vector(JToken array) => new Vector3((float)array[0], (float)array[1], (float)array[2]);

        internal static JObject ReadParts() => ReadParts(PARTS_PATH);

        internal static JObject ReadParts(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                return JObject.Parse(File.ReadAllText(path));
            }
            catch (System.Exception e) when (e is Newtonsoft.Json.JsonException || e is IOException)
            {
                GameLog.Error(TAG, $"{path} could not be read: {e.Message}");
                return null;
            }
        }
    }
}
