using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Crafting;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.Editor.World
{
    /// <summary>
    /// Turns the interior kit (<c>Art/Environment/Interior</c>: script-built FBX, textures, <c>InteriorKit.json</c> with every
    /// number) into its materials (<c>M_Int_*</c>) and prefabs: tables and small things (<see cref="STATIC_FOLDER"/>), beds
    /// (variants of <c>Bed_Base</c>), cooking stations (variants of <c>CookingStation_Base</c>) and chests (variants of
    /// <c>Base_Container</c>, with a lid that opens). The kit's seats are <see cref="SeatAndToolPrefabBuilder"/>'s. Safe to rerun:
    /// GUIDs are kept, the materials are set again from the table below.
    /// </summary>
    public static class InteriorKitBuilder
    {
        private const string TAG = "[InteriorKit]";
        public const string ART = "Assets/_Game/Art/Environment/Interior/";
        public const string MODELS = ART + "models/", TEXTURES = ART + "textures/", MATERIALS = ART + "Materials/";
        public const string STATIC_FOLDER = "Assets/_Game/Prefabs/World/Interior/";
        public const string BED_FOLDER = "Assets/_Game/Prefabs/World/Beds/";
        public const string STATION_FOLDER = "Assets/_Game/Prefabs/World/CookingStations/";
        public const string CONTAINER_FOLDER = "Assets/_Game/Prefabs/World/Containers/";
        /// <summary>What every material of the kit is called after.</summary>
        internal const string MATERIAL_PREFIX = "M_Int_";
        private const string PARTS = MODELS + "InteriorKit.json";
        private const string BED_BASE = BED_FOLDER + "Bed_Base.prefab";
        private const string STATION_BASE = STATION_FOLDER + "CookingStation_Base.prefab";
        private const string CONTAINER_BASE = CONTAINER_FOLDER + "Base_Container.prefab";
        internal const string LID = "_Lid";

        /// <summary>
        /// A sleeping NPC's root under the mattress top: the hips of the sleep clip lie 0.94 m over the root.
        /// </summary>
        public const float SLEEP_CLIP_LIE_HEIGHT = 0.94f;
        /// <summary>A sleeper stands this far from the bed's side before lying down.</summary>
        private const float BED_APPROACH = 0.45f;

        private sealed class Look
        {
            public string Set;
            public Color Tint = Color.white;
            public Vector2 Tiling = Vector2.one;
            public float Smoothness = 1f;
            public bool TwoSided, Glows;
        }

        private static readonly Vector2 Wood = new Vector2(0.5f, 1f), StoneTiling = new Vector2(0.5f, 0.5f), Cloth = new Vector2(2f, 2f);

        // The shell sets (walls, floors) are painted pale: their tint brings them down to the camp's smoke-stained rooms.
        private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["WallBoards"] = new Look { Set = "WallBoards", Tiling = Wood, Tint = Rgb(0xC4B8A4) },
            ["FloorBoards"] = new Look { Set = "FloorBoards", Tiling = Wood, Tint = Rgb(0xB0A28C) },
            ["RoofUnder"] = new Look { Set = "RoofUnder", Tiling = Wood },
            ["Timber"] = new Look { Set = "Timber", Tiling = Wood },
            ["Oak"] = new Look { Set = "FurnitureOak", Tiling = Wood },
            ["Top"] = new Look { Set = "TableTop", Tiling = Wood, Tint = Rgb(0xC8BAA2) },
            ["Board"] = new Look { Set = "WallBoards", Tiling = Wood, Tint = Rgb(0xD6CAB4) },
            ["Stone"] = new Look { Set = "FieldStone", Tiling = StoneTiling, Tint = Rgb(0xDAD4C8) },
            ["Soot"] = new Look { Set = "SootStone", Tiling = StoneTiling },
            ["Daub"] = new Look { Set = "Limewash", Tiling = StoneTiling, Tint = Rgb(0xBEBAB2) },
            ["Linen"] = new Look { Set = "Linen", Tiling = Cloth, Tint = Rgb(0xDCD3C0), TwoSided = true },
            ["Sack"] = new Look { Set = "Linen", Tiling = Cloth, Tint = Rgb(0xB8AC92) },
            ["WoolMoss"] = new Look { Set = "Wool", Tiling = Cloth, Tint = Rgb(0x999978) },
            ["WoolRust"] = new Look { Set = "Wool", Tiling = Cloth, Tint = Rgb(0xA37561) },
            ["WoolBlue"] = new Look { Set = "Wool", Tiling = Cloth, Tint = Rgb(0x4A4842) },
            ["WoolGrey"] = new Look { Set = "Wool", Tiling = Cloth, Tint = Rgb(0xADA89E) },
            ["Leather"] = new Look { Set = "Leather", Tiling = Cloth },
            ["Mat"] = new Look { Set = "StrawMat" },
            ["Iron"] = new Look { Set = "Iron" },
            ["Clay"] = new Look { Set = "Clay", Tiling = Cloth, Tint = Rgb(0xB4ACA2) },
            ["Rope"] = new Look { Set = "Rope", Tiling = new Vector2(10f, 1f) },
            ["BreadCrust"] = new Look { Set = "Bread", Tint = Rgb(0xC8C0B4) },
            ["Embers"] = new Look { Set = "Embers", Tiling = Cloth, Glows = true },
            ["Wax"] = new Look { Tint = Rgb(0xBFB599), Smoothness = 0.35f },
            ["Wick"] = new Look { Tint = Rgb(0x3F3C38), Smoothness = 0.05f },
            ["Stew"] = new Look { Tint = Rgb(0x54402A), Smoothness = 0.5f },
            ["Water"] = new Look { Tint = Rgb(0x303C3F), Smoothness = 0.9f },
            // The insides of the camp's buildings (SiteInteriors.InsideSlots): price board red, hung meat and herbs.
            ["PaintRed"] = new Look { Set = "WallBoards", Tiling = Wood, Tint = new Color(1.1f, 0.38f, 0.32f) },
            ["Meat"] = new Look { Tint = new Color(0.30f, 0.17f, 0.13f), Smoothness = 0.3f },
            ["Herb"] = new Look { Tint = new Color(0.35f, 0.35f, 0.23f), Smoothness = 0.1f, TwoSided = true },
            ["Beer"] = new Look { Tint = Rgb(0xC4B395), Smoothness = 0.4f },
        };
        private const string ROCK = "Rock", ROCK_LOOK = "Stone"; // two slot names of the models, one material
        private static readonly string[] Marks = { "Soot", "Mud", "Lane" };
        /// <summary>Trodden mud: greyer than its picture and half as strong, so that it reads as wear and not as a spill.</summary>
        private static readonly Color MudTint = new Color(0.78f, 0.86f, 0.98f, 0.5f);
        private static readonly Color EmberGlow = new Color(1f, 0.42f, 0.16f) * 2.5f;

        private static readonly string[] Statics =
        {
            "Table_Trestle_A", "Table_Trestle_B", "Table_Round", "WashStand", "PegRail", "Cloak_Hung", "Screen_Sick", "Candle_Dish",
            "Meal_Bowl", "Meal_Spoon", "Meal_BreadChunk", "Meal_Mug", "Meal_Plate", "Meal_Jug",
        };

        // Fire: the light's holder is the model's `fire` point; drop from the light to the coals; hours it is worked up.
        private static readonly (string prefab, string model, string name, float drop, float size, float start, float end)[] Stations =
        {
            ("CookingStation_BreadOven", "Station_BreadOven", "Bread oven", 0.02f, 0.3f, 5f, 22f),
            ("CookingStation_HearthRange", "Station_HearthRange", "Kitchen hearth", 0.16f, 0.6f, 5f, 22f),
            ("CookingStation_SickBrazier", "Station_SickBrazier", "Brazier", 0.04f, 0.3f, 0f, 23.9f),
        };

        private static readonly (string prefab, string model, string name)[] Chests =
        {
            ("Container_WorkerBox_A", "Chest_WorkerBox_A", "Worker's box"),
            ("Container_WorkerBox_B", "Chest_WorkerBox_B", "Worker's box"),
            ("Container_CompanyChest", "Chest_Company", "Company chest"),
            ("Container_Strongbox", "Chest_Strongbox", "Strongbox"),
            ("Container_Footlocker", "Chest_Footlocker", "Footlocker"),
        };

        private static readonly string[] Beds = { "Bed_Bunk", "Bed_Good", "Bed_Good_Rust", "Bed_SickCot" };

        /// <summary>Prefab names of the kit's furniture and small things, for the goods lists of the site builders (<see cref="SiteGoods"/>).</summary>
        internal static IReadOnlyList<string> StaticNames => Statics;

        /// <summary>Prefab names of the kit's working chests (<see cref="CONTAINER_FOLDER"/>).</summary>
        internal static IEnumerable<string> ChestNames => Chests.Select(c => c.prefab);

        [MenuItem("Tools/World/Build Interior Kit")]
        private static void BuildFromMenu()
        {
            try { GameLog.Info(TAG, Build()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Leave Play mode and close Prefab Mode first; nothing changed.");
            JObject parts = JObject.Parse(File.ReadAllText(PARTS));
            ImportTextures();
            BuildMaterials();
            ImportModels(parts);
            foreach (string name in Statics) BuildStatic(name, (JObject)parts[name]);
            foreach (string name in Beds) BuildBed(name, (JObject)parts[name]);
            foreach (var station in Stations) BuildStation(station, (JObject)parts[station.model]);
            foreach (var chest in Chests) BuildChest(chest, (JObject)parts[chest.model]);
            AssetDatabase.SaveAssets();
            return $"{Looks.Count + Marks.Length} materials, {Statics.Length} furniture and props, {Beds.Length} beds, {Stations.Length} stations, {Chests.Length} chests";
        }

        // --- Textures ---

        private static void ImportTextures()
        {
            string[] paths = Directory.GetFiles(TEXTURES, "*.png").Select(p => p.Replace('\\', '/')).ToArray();
            var changed = new List<string>();
            foreach (string path in paths)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                bool normal = name.EndsWith("_Normal"), mark = name.StartsWith("T_Int_Mark"), mask = name.EndsWith("_Mask");
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool srgb = !normal && !mask;
                int size = name.StartsWith("T_Int_WallBoards") || name.StartsWith("T_Int_FloorBoards") ? 4096 : 2048;
                TextureWrapMode wrap = mark && !name.Contains("Lane") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (importer.textureType == type && importer.sRGBTexture == srgb && importer.maxTextureSize == size && importer.wrapMode == wrap
                    && importer.anisoLevel == 4 && importer.filterMode == FilterMode.Trilinear && importer.alphaIsTransparency == mark) continue;
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.maxTextureSize = size;
                importer.wrapMode = wrap;
                importer.anisoLevel = 4;
                importer.filterMode = FilterMode.Trilinear;
                importer.alphaIsTransparency = mark;
                importer.mipmapEnabled = true;
                EditorUtility.SetDirty(importer);
                changed.Add(path);
            }
            AssetDatabase.StartAssetEditing();
            try { foreach (string path in changed) AssetDatabase.WriteImportSettingsIfDirty(path); foreach (string path in changed) AssetDatabase.ImportAsset(path); }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        // --- Materials ---

        private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8 & 0xFF), (byte)(hex & 0xFF), 255);

        internal static string MaterialPath(string slot) => $"{MATERIALS}{MATERIAL_PREFIX}{(slot == ROCK ? ROCK_LOOK : slot)}.mat";

        private static Texture2D Map(string set, string map) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURES}T_Int_{set}_{map}.png");

        private static Material Lit(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("no URP Lit shader");
            material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildMaterials()
        {
            EnsureFolder(MATERIALS.TrimEnd('/'));
            foreach (KeyValuePair<string, Look> pair in Looks)
            {
                Look look = pair.Value;
                Material m = Lit(MaterialPath(pair.Key));
                m.SetColor("_BaseColor", look.Tint);
                m.SetFloat("_Smoothness", look.Smoothness);
                m.SetFloat("_Metallic", 0f);
                m.enableInstancing = true;
                if (look.Set != null)
                {
                    Texture2D colour = Map(look.Set, "BaseColor"), normal = Map(look.Set, "Normal"), mask = Map(look.Set, "Mask");
                    if (colour == null || normal == null || mask == null) throw new InvalidOperationException($"texture set {look.Set} is incomplete");
                    m.SetTexture("_BaseMap", colour);
                    m.SetTextureScale("_BaseMap", look.Tiling);
                    m.SetTexture("_BumpMap", normal);
                    m.SetFloat("_BumpScale", 1f);
                    m.SetTexture("_MetallicGlossMap", mask);
                    m.SetTexture("_OcclusionMap", mask);
                    m.SetFloat("_OcclusionStrength", 0.8f);
                    m.EnableKeyword("_NORMALMAP");
                    m.EnableKeyword("_METALLICSPECGLOSSMAP");
                    m.EnableKeyword("_OCCLUSIONMAP");
                }
                m.SetFloat("_Cull", (float)(look.TwoSided ? CullMode.Off : CullMode.Back));
                m.doubleSidedGI = look.TwoSided;
                if (look.Glows)
                {
                    m.SetTexture("_EmissionMap", Map(look.Set, "Emission"));
                    m.SetColor("_EmissionColor", EmberGlow);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                EditorUtility.SetDirty(m);
            }
            foreach (string mark in Marks)
            {
                Material m = Lit(MaterialPath("Mark" + mark));
                m.SetTexture("_BaseMap", Map("Mark" + mark, "BaseColor"));
                m.SetColor("_BaseColor", mark == "Soot" ? Color.white : MudTint); // the pictures carry their own alpha
                m.SetFloat("_Smoothness", 0.05f);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.renderQueue = (int)RenderQueue.Transparent;
                EditorUtility.SetDirty(m);
            }
        }

        // --- Models ---

        private static void ImportModels(JObject parts)
        {
            foreach (KeyValuePair<string, JToken> part in parts)
            {
                string path = $"{MODELS}{part.Key}.fbx";
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer) throw new InvalidOperationException($"no model at {path}");
                bool changed = importer.animationType != ModelImporterAnimationType.None || importer.importAnimation;
                importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
                importer.animationType = ModelImporterAnimationType.None;
                Dictionary<AssetImporter.SourceAssetIdentifier, Object> have = importer.GetExternalObjectMap();
                foreach (string slot in part.Value["objects"].Children<JProperty>().SelectMany(o => o.Value["slots"]).Select(s => (string)s).Distinct())
                {
                    var wanted = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(slot));
                    if (wanted == null) throw new InvalidOperationException($"{part.Key}: no material for slot '{slot}'");
                    var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                    if (have.TryGetValue(key, out Object current) && current == wanted) continue;
                    importer.AddRemap(key, wanted);
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
        }

        internal static GameObject Model(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS}{name}.fbx") is { } model && model != null
                ? model : throw new InvalidOperationException($"no model at {MODELS}{name}.fbx");

        internal static Vector3 Vector(JToken a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);

        /// <summary>The kit's numbers for one model (sizes, colliders, seats, fire, trigger).</summary>
        internal static JObject Part(string name) => (JObject)JObject.Parse(File.ReadAllText(PARTS))[name];

        /// <summary>The model with its solid boxes (<c>colliders</c> of the parts file) on <paramref name="holder"/>.</summary>
        internal static Transform AddModel(Transform holder, string model, JObject part, int layer = 0)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Model(model), holder);
            instance.name = model + "_Model"; // the FBX root and its mesh object can share the model's name
            foreach (JToken box in part["colliders"] ?? new JArray())
            {
                var collider = holder.gameObject.AddComponent<BoxCollider>();
                collider.center = Vector(box["centre"]);
                collider.size = Vector(box["size"]);
            }
            holder.gameObject.layer = layer;
            if (layer != 0) foreach (Transform t in instance.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            return instance.transform;
        }

        // --- Prefabs ---

        private static void BuildStatic(string name, JObject part)
        {
            EnsureFolder(STATIC_FOLDER.TrimEnd('/'));
            var root = new GameObject(name);
            try
            {
                AddModel(root.transform, name, part);
                Save(root, STATIC_FOLDER + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildBed(string name, JObject part)
        {
            GameObject root = Variant(BED_BASE, name);
            try
            {
                Transform model = root.transform.Find("Model");
                AddModel(model, name, part);
                Trigger(root, part["bed_trigger"]);
                JToken anchor = part["sleep_anchor"];
                float lie = part["lie_height"] is JArray heights ? (float)heights[0] : (float)part["lie_height"];
                Bounds size = new Bounds();
                size.SetMinMax(Vector(part["min"]), Vector(part["max"]));
                // Sleepers stand on the +Z side; a bed whose +Z side is a wall gets its approach moved by whoever places it.
                Transform approach = Point(root.transform, "NpcApproach", new Vector3(0f, 0.02f, size.max.z + BED_APPROACH), 180f);
                Transform sleep = Point(root.transform, "NpcSleepAnchor", new Vector3((float)anchor[0], lie - SLEEP_CLIP_LIE_HEIGHT, (float)anchor[2]), 270f);
                var so = new SerializedObject(root.GetComponent<Bed>());
                so.FindProperty("_npcApproach").objectReferenceValue = approach;
                so.FindProperty("_npcSleepAnchor").objectReferenceValue = sleep;
                so.ApplyModifiedPropertiesWithoutUndo();
                Save(root, BED_FOLDER + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildStation((string prefab, string model, string name, float drop, float size, float start, float end) station, JObject part)
        {
            GameObject root = Variant(STATION_BASE, station.prefab);
            try
            {
                AddModel(root.transform.Find("Model"), station.model, part);
                Trigger(root, part["trigger"]);
                var so = new SerializedObject(root.GetComponent<CookingStation>());
                so.FindProperty("_nameTag").stringValue = station.name;
                so.ApplyModifiedPropertiesWithoutUndo();
                FireEffectBuilder.AddHearth(root.transform, Vector(part["fire"]), station.drop, station.size, (station.start, station.end));
                Highlight(root, root.transform.Find("Model"));
                Save(root, STATION_FOLDER + station.prefab + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildChest((string prefab, string model, string name) chest, JObject part)
        {
            GameObject root = Variant(CONTAINER_BASE, chest.prefab);
            try
            {
                Transform visual = root.transform.Find("Visual");
                foreach (Transform old in visual.Cast<Transform>().ToArray()) Object.DestroyImmediate(old.gameObject); // the base's pack chest
                Transform model = AddModel(visual, chest.model, part, root.layer);
                var so = new SerializedObject(root.GetComponent<ContainerInteractable>());
                so.FindProperty("_nameTag").stringValue = chest.name;
                so.ApplyModifiedPropertiesWithoutUndo();
                Transform lid = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith(LID))
                                ?? throw new InvalidOperationException($"{chest.model} has no lid");
                var lidSo = new SerializedObject(root.AddComponent<ContainerLid>());
                lidSo.FindProperty("_lid").objectReferenceValue = lid;
                lidSo.FindProperty("_openAngle").floatValue = (float)part["lid_open"];
                lidSo.ApplyModifiedPropertiesWithoutUndo();
                Highlight(root.AddComponent<InteractionHighlight>().gameObject, model);
                Save(root, CONTAINER_FOLDER + chest.prefab + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject Variant(string basePath, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            if (asset == null) throw new InvalidOperationException($"no prefab at {basePath}");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            root.name = name;
            return root;
        }

        private static void Trigger(GameObject root, JToken box)
        {
            var trigger = root.GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector(box["centre"]);
            trigger.size = Vector(box["size"]);
        }

        // Named renderers: an empty list would take the flames' too.
        internal static void Highlight(GameObject root, Transform model)
        {
            var so = new SerializedObject(root.GetComponent<InteractionHighlight>());
            MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            SerializedProperty targets = so.FindProperty("_targets");
            targets.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) targets.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Point(Transform parent, string name, Vector3 local, float yaw)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.SetLocalPositionAndRotation(local, Quaternion.Euler(0f, yaw, 0f));
            return point;
        }

        private static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) throw new InvalidOperationException($"could not save {path}");
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
