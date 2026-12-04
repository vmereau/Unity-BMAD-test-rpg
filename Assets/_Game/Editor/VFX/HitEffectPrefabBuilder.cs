using System.IO;
using Game.Combat;
using Game.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.VFX
{
    /// <summary>
    /// <c>Tools/VFX/Build Hit Effects</c> (spec-combat-hit-effects): builds the combat hit effects from code — a procedural
    /// soft-dot texture, two URP <c>Particles/Unlit</c> materials (alpha for blood / dust, additive for sparks), the six
    /// prefabs in <c>Prefabs/VFX/</c> and <c>Data/VFX/HitEffectSet.asset</c> pointing at them. Re-run after editing a
    /// layer below: assets are overwritten in place (GUIDs kept). Prefab +Z = spray direction; blood layers are authored
    /// light grey and tinted at play time by the victim's <c>BloodSO</c>.
    /// </summary>
    public static class HitEffectPrefabBuilder
    {
        private const string TAG = "[HitEffects]";
        private const string TEXTURE_PATH = "Assets/_Game/Art/VFX/Textures/T_HitFx_SoftDot.png";
        private const string ALPHA_MATERIAL_PATH = "Assets/_Game/Art/VFX/Materials/M_HitFx_Alpha.mat";
        private const string ADDITIVE_MATERIAL_PATH = "Assets/_Game/Art/VFX/Materials/M_HitFx_Additive.mat";
        private const string PREFAB_FOLDER = "Assets/_Game/Prefabs/VFX";
        private const string SET_PATH = "Assets/_Game/Data/VFX/HitEffectSet.asset";
        private const string PARTICLES_UNLIT = "Universal Render Pipeline/Particles/Unlit";
        private const int TEXTURE_SIZE = 64;

        // Palette (ART_DIRECTION): blood layers light grey (tinted later), dust = stone / earth, sparks = fire / torch.
        private static readonly Color BloodLight = new(1f, 1f, 1f, 1f);
        private static readonly Color BloodDark = new(0.72f, 0.72f, 0.72f, 1f);
        private static readonly Color MistLight = new(1f, 1f, 1f, 0.45f);
        private static readonly Color MistDark = new(0.8f, 0.8f, 0.8f, 0.35f);
        private static readonly Color DustLight = new(0.47f, 0.43f, 0.37f, 0.32f);
        private static readonly Color DustDark = new(0.33f, 0.30f, 0.26f, 0.26f);
        private static readonly Color SparkHot = new(0.88f, 0.64f, 0.35f, 1f);   // #E0A35A
        private static readonly Color SparkWarm = new(0.76f, 0.48f, 0.23f, 1f);  // #C27A3A
        private static readonly Color SparkBright = new(0.96f, 0.78f, 0.50f, 1f);

        /// <summary>One particle system of an effect. Ranges are (min, max).</summary>
        private struct Layer
        {
            public string Name;
            public bool Additive;
            public bool Tinted;
            public Vector2Int Count;
            public Vector2 Lifetime;
            public Vector2 Speed;
            public Vector2 Size;
            public float Gravity;
            public float ConeAngle;
            public float ConeRadius;
            public Color ColorA;
            public Color ColorB;
            public bool Stretched;
            public float VelocityScale;
            public float LengthScale;
            public float EndSize;   // size multiplier at the end of life (1 = constant)
            public float Drag;      // 0 = none
        }

        [MenuItem("Tools/VFX/Build Hit Effects")]
        public static void Build()
        {
            EnsureFolder("Assets/_Game/Art/VFX/Textures");
            EnsureFolder("Assets/_Game/Art/VFX/Materials");
            EnsureFolder(PREFAB_FOLDER);
            EnsureFolder("Assets/_Game/Data/VFX");

            Texture2D dot = BuildTexture();
            Material alpha = BuildMaterial(ALPHA_MATERIAL_PATH, dot, additive: false);
            Material additive = BuildMaterial(ADDITIVE_MATERIAL_PATH, dot, additive: true);
            if (alpha == null || additive == null) return;

            HitEffectSetSO set = AssetDatabase.LoadAssetAtPath<HitEffectSetSO>(SET_PATH);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<HitEffectSetSO>();
                AssetDatabase.CreateAsset(set, SET_PATH);
            }

            int failures = 0;
            HitEffectInstance Keep(HitEffectInstance built, HitEffectInstance current)
            {
                if (built != null) return built;
                failures++;
                return current; // a failed save keeps the slot's previous prefab
            }

            set.slashFlesh = Keep(BuildPrefab("HitFx_SlashFlesh", alpha, additive,
                Droplets(new Vector2Int(16, 22), new Vector2(2.2f, 4.5f), new Vector2(0.02f, 0.05f), 22f),
                Mist(new Vector2Int(3, 4), new Vector2(0.12f, 0.22f))), set.slashFlesh);
            set.bluntFlesh = Keep(BuildPrefab("HitFx_BluntFlesh", alpha, additive,
                Droplets(new Vector2Int(5, 8), new Vector2(1f, 2.2f), new Vector2(0.02f, 0.04f), 55f),
                Mist(new Vector2Int(2, 3), new Vector2(0.1f, 0.18f)),
                Dust(new Vector2Int(6, 8), new Vector2(0.14f, 0.26f), 70f)), set.bluntFlesh);
            set.pierceFlesh = Keep(BuildPrefab("HitFx_PierceFlesh", alpha, additive,
                Droplets(new Vector2Int(8, 12), new Vector2(2f, 3.6f), new Vector2(0.015f, 0.035f), 10f),
                Mist(new Vector2Int(2, 2), new Vector2(0.08f, 0.14f))), set.pierceFlesh);
            set.sparks = Keep(BuildPrefab("HitFx_Sparks", alpha, additive,
                Sparks(new Vector2Int(12, 16), new Vector2(0.12f, 0.3f), new Vector2(3f, 6.5f),
                    new Vector2(0.012f, 0.025f), 50f, SparkHot, SparkWarm),
                Flash(0.22f, 0.06f, new Color(SparkHot.r, SparkHot.g, SparkHot.b, 0.45f))), set.sparks);
            set.perfectSparks = Keep(BuildPrefab("HitFx_PerfectSparks", alpha, additive,
                Sparks(new Vector2Int(28, 36), new Vector2(0.18f, 0.45f), new Vector2(4f, 8.5f),
                    new Vector2(0.018f, 0.035f), 65f, SparkBright, SparkHot),
                Flash(0.42f, 0.09f, new Color(SparkBright.r, SparkBright.g, SparkBright.b, 0.6f))), set.perfectSparks);
            set.thud = Keep(BuildPrefab("HitFx_Thud", alpha, additive,
                Dust(new Vector2Int(8, 12), new Vector2(0.16f, 0.3f), 80f)), set.thud);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            if (failures > 0) GameLog.Error(TAG, $"{failures} hit effect prefab(s) failed to save — previous slots kept");
            else GameLog.Info(TAG, $"Hit effects built: 6 prefabs in {PREFAB_FOLDER}, set {SET_PATH}");
        }

        // --- Layers ---

        private static Layer Droplets(Vector2Int count, Vector2 speed, Vector2 size, float cone) => new()
        {
            Name = "Droplets", Tinted = true, Count = count, Lifetime = new Vector2(0.35f, 0.6f), Speed = speed,
            Size = size, Gravity = 1.5f, ConeAngle = cone, ConeRadius = 0.03f, ColorA = BloodLight, ColorB = BloodDark,
            Stretched = true, VelocityScale = 0.05f, LengthScale = 1.2f, EndSize = 0.6f,
        };

        private static Layer Mist(Vector2Int count, Vector2 size) => new()
        {
            Name = "Mist", Tinted = true, Count = count, Lifetime = new Vector2(0.25f, 0.45f),
            Speed = new Vector2(0.3f, 0.9f), Size = size, ConeAngle = 30f, ConeRadius = 0.03f, ColorA = MistLight,
            ColorB = MistDark, EndSize = 1.6f, Drag = 3f,
        };

        private static Layer Dust(Vector2Int count, Vector2 size, float cone) => new()
        {
            Name = "Dust", Count = count, Lifetime = new Vector2(0.35f, 0.65f), Speed = new Vector2(0.4f, 1.2f),
            Size = size, Gravity = -0.05f, ConeAngle = cone, ConeRadius = 0.05f, ColorA = DustLight, ColorB = DustDark,
            EndSize = 1.8f, Drag = 3f,
        };

        private static Layer Sparks(Vector2Int count, Vector2 lifetime, Vector2 speed, Vector2 size, float cone,
            Color a, Color b) => new()
        {
            Name = "Sparks", Additive = true, Count = count, Lifetime = lifetime, Speed = speed, Size = size,
            Gravity = 0.7f, ConeAngle = cone, ConeRadius = 0.02f, ColorA = a, ColorB = b, Stretched = true,
            VelocityScale = 0.03f, LengthScale = 1f, EndSize = 0.5f, Drag = 1f,
        };

        private static Layer Flash(float size, float lifetime, Color color) => new()
        {
            Name = "Flash", Additive = true, Count = new Vector2Int(1, 1), Lifetime = new Vector2(lifetime, lifetime),
            Speed = Vector2.zero, Size = new Vector2(size, size), ConeAngle = 0f, ConeRadius = 0f, ColorA = color,
            ColorB = color, EndSize = 1.3f,
        };

        // --- Prefab ---

        private static HitEffectInstance BuildPrefab(string name, Material alpha, Material additive, params Layer[] layers)
        {
            var root = new GameObject(name); // temporary, in the open scene: always destroyed below
            try
            {
                var systems = new ParticleSystem[layers.Length];
                int tintedCount = 0;
                foreach (Layer layer in layers) if (layer.Tinted) tintedCount++;
                var tinted = new ParticleSystem[tintedCount];
                int t = 0;
                for (int i = 0; i < layers.Length; i++)
                {
                    systems[i] = BuildSystem(root.transform, layers[i], layers[i].Additive ? additive : alpha);
                    if (layers[i].Tinted) tinted[t++] = systems[i];
                }

                HitEffectInstance instance = root.AddComponent<HitEffectInstance>();
                var so = new SerializedObject(instance);
                SetArray(so.FindProperty("_systems"), systems);
                SetArray(so.FindProperty("_tinted"), tinted);
                so.ApplyModifiedPropertiesWithoutUndo();

                string path = $"{PREFAB_FOLDER}/{name}.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (saved == null) GameLog.Error(TAG, $"Could not save {path}");
                return saved != null ? saved.GetComponent<HitEffectInstance>() : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static ParticleSystem BuildSystem(Transform parent, Layer layer, Material material)
        {
            var go = new GameObject(layer.Name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = Mathf.Max(0.1f, layer.Lifetime.y);
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Lifetime.x, layer.Lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(layer.Speed.x, layer.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x, layer.Size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(layer.ColorA, layer.ColorB);
            main.gravityModifier = layer.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Max(1, layer.Count.y);
            main.stopAction = ParticleSystemStopAction.None;
            main.cullingMode = ParticleSystemCullingMode.Automatic;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)layer.Count.x, (short)layer.Count.y) });

            ParticleSystem.ShapeModule shape = ps.shape;
            if (layer.ConeRadius <= 0f && layer.ConeAngle <= 0f)
            {
                shape.enabled = false;
            }
            else
            {
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone; // emits along local +Z = the spray direction
                shape.angle = layer.ConeAngle;
                shape.radius = Mathf.Max(0.0001f, layer.ConeRadius);
            }

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = fade;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = !Mathf.Approximately(layer.EndSize, 1f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, layer.EndSize));

            ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
            limit.enabled = layer.Drag > 0f;
            limit.drag = layer.Drag;
            limit.limit = 100f;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = layer.Stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = layer.VelocityScale;
            renderer.lengthScale = layer.Stretched ? layer.LengthScale : 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 0.5f;
            return ps;
        }

        // --- Texture / materials ---

        private static Texture2D BuildTexture()
        {
            var texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false);
            float half = (TEXTURE_SIZE - 1) * 0.5f;
            for (int y = 0; y < TEXTURE_SIZE; y++)
            for (int x = 0; x < TEXTURE_SIZE; x++)
            {
                float r = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a); // smoothstep falloff: soft edge, dense core
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            File.WriteAllBytes(TEXTURE_PATH, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TEXTURE_PATH, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(TEXTURE_PATH) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH);
        }

        private static Material BuildMaterial(string path, Texture2D texture, bool additive)
        {
            Shader shader = Shader.Find(PARTICLES_UNLIT);
            if (shader == null)
            {
                GameLog.Error(TAG, $"Shader '{PARTICLES_UNLIT}' not found — hit effects not built");
                return null;
            }
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);

            // Transparent surface, the way the URP particle GUI sets it (Alpha = 0, Additive = 2).
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
            material.DisableKeyword("_SOFTPARTICLES_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetArray(SerializedProperty property, ParticleSystem[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
