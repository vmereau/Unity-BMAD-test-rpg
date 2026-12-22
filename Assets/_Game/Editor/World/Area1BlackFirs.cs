using System.Collections.Generic;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Black Firs' two sites as graybox massing, and the signs along the fir path (spec-area-1-design-felling-black-firs).
    /// Built by <see cref="Area1SitesBuilder"/> under its root <see cref="ROOT"/>, at the layout's points, until /world:build-site takes
    /// a site to its final look. Optional: a missing feature or prefab is named in one warning and only its part is left out.
    /// </summary>
    public static class Area1BlackFirs
    {
        private const string TAG = "[BlackFirs]";
        internal const string ROOT = "BlackFirs";
        internal const string CLAMP = "wild-charcoal-clamp", GLADE = "wild-dark-glade", PATH = "wild-fir-path";
        internal const string SMOKE = "Assets/_Game/Art/Environment/Wilds/Materials/M_Wilds_ClampSmoke.mat";

        // The smoke is the wood road's landmark (L12): it must stand well over firs of 26 m.
        internal const float SMOKE_TOP = 40f;
        private const float SMOKE_RISE = 2.4f, SMOKE_LIFE = 16f;
        private const float GLOW_LIGHT = 14f, GLOW_RANGE = 11f;
        private static readonly Color Ember = new Color(1f, 0.32f, 0.1f), EmberGlow = new Color(1.6f, 0.38f, 0.08f, 1f);

        /// <summary>The path's signs: metres along it from the wood camp, metres to its right, the prefab in Wilds/Trees, its turn towards the path.</summary>
        public static readonly (string name, float along, float side, string prefab)[] Signs =
        {
            ("Fir_Marked_0", 30f, 2.6f, "Wood_Fir_Marked"),
            ("Fir_Marked_1", 74f, -2.6f, "Wood_Fir_Marked"),
            ("Fir_HalfFelled", 158f, 2.8f, "Wood_Fir_HalfFelled"),
            ("Fir_Clawed_0", 190f, -2.4f, "Wood_Fir_Clawed"),
            ("Fir_Clawed_1", 204f, 2.7f, "Wood_Fir_Clawed"),
            ("RootPlate", 262f, -4.6f, "Wood_RootPlate_01"),
        };

        internal static void Build(IReadOnlyDictionary<string, JObject> features, Terrain terrain, Material timber, Material stone, Material glow, DayNightConfigSO dayNight, Transform root)
        {
            var missing = new List<string>();
            if (features.TryGetValue(CLAMP, out JObject clamp) && Area1BlockoutBuilder.HasPosition(clamp))
                BuildClamp(Area1BlockoutBuilder.Position(clamp), terrain, timber, stone, glow, dayNight, root, missing);
            else missing.Add($"layout feature '{CLAMP}'");
            if (features.TryGetValue(GLADE, out JObject glade) && Area1BlockoutBuilder.HasPosition(glade))
                BuildGlade(Area1BlockoutBuilder.Position(glade), terrain, stone, root);
            else missing.Add($"layout feature '{GLADE}'");
            if (features.TryGetValue(PATH, out JObject path) && Area1BlockoutBuilder.HasPoints(path))
                PlaceSigns(Area1BlockoutBuilder.Points(path), terrain, root, missing);
            else missing.Add($"layout feature '{PATH}'");
            if (missing.Count > 0) GameLog.Warn(TAG, $"Left out, missing: {string.Join(", ", missing)}.");
        }

        /// <summary>A burning clamp 6 m wide and 2.2 m high, a burnt-out one beside it, the burner's hut, billets, and the smoke.</summary>
        private static void BuildClamp(Vector2 centre, Terrain terrain, Material timber, Material stone, Material glow, DayNightConfigSO dayNight, Transform root, List<string> missing)
        {
            Transform site = Area1Stoneworks.Group("CharcoalClamp", root, centre, 0f, terrain);
            Mound("Clamp", site, stone, Vector3.zero, 1f);
            Vector2 old = centre + new Vector2(6.8f, -4.2f);
            Mound("OldClamp", Area1Stoneworks.Group("OldClamp", root, old, 30f, terrain), stone, Vector3.zero, 0.45f);
            Area1RemoteSites.BuildLeanTo("BurnerHut", centre + new Vector2(-6.4f, 4.6f), new Vector2(0.8f, -0.6f), terrain, timber, root);
            Area1RemoteSites.BuildLogStack("Billets", centre + new Vector2(2.5f, 7.4f), 80f, terrain, timber, root);

            // Embers in the vent holes round the foot: low and red, seen at night through the trunks.
            var lamp = new GameObject("EmberLight").AddComponent<Light>();
            lamp.transform.SetParent(site, false);
            lamp.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            lamp.type = LightType.Point;
            lamp.color = Ember;
            lamp.range = GLOW_RANGE;
            lamp.intensity = GLOW_LIGHT;
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
            var billboard = new GameObject("Glow").transform;
            billboard.SetParent(site, false);
            billboard.localPosition = new Vector3(0f, 2.3f, 0f);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Embers";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(billboard, false);
            quad.transform.localScale = new Vector3(3.2f, 1.8f, 1f);
            var embers = quad.GetComponent<MeshRenderer>();
            embers.sharedMaterial = glow;
            embers.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            embers.receiveShadows = false;
            embers.enabled = false;   // lit by ClockNightLight; also keeps it out of render-mesh bakes
            var so = new SerializedObject(site.gameObject.AddComponent<ClockNightLight>());
            so.FindProperty("_config").objectReferenceValue = dayNight;
            so.FindProperty("_light").objectReferenceValue = lamp;
            so.FindProperty("_billboard").objectReferenceValue = billboard;
            so.FindProperty("_glowColor").colorValue = EmberGlow;
            SerializedProperty renderers = so.FindProperty("_glowRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = embers;
            so.ApplyModifiedPropertiesWithoutUndo();

            var smoke = AssetDatabase.LoadAssetAtPath<Material>(SMOKE);
            if (smoke == null) missing.Add(SMOKE + " (Tools/World/Build Area 1 Wood Models)");
            else BuildSmoke(site, smoke);
        }

        private static void Mound(string name, Transform site, Material stone, Vector3 at, float height)
        {
            var mound = new GameObject(name + "_Mound").transform;
            mound.SetParent(site, false);
            mound.localPosition = at;
            // Turned boxes, each narrower than the one under it: a dome from afar.
            (float width, float top, float turn)[] rings = { (5.6f, 1.1f, 0f), (5.6f, 1.1f, 45f), (4.2f, 1.7f, 22f), (2.5f, 2.2f, 67f) };
            for (int i = 0; i < rings.Length; i++)
            {
                float top = rings[i].top * height, bottom = -0.5f;
                Area1RemoteSites.Local($"{name}_{i}", mound, stone, new Vector3(0f, (top + bottom) * 0.5f, 0f), new Vector3(rings[i].width, top - bottom, rings[i].width)).localRotation = Quaternion.Euler(0f, rings[i].turn, 0f);
            }
        }

        /// <summary>A slow column that leans with the valley's wind and thins out at <see cref="SMOKE_TOP"/>. Constant: a clamp burns for days.</summary>
        private static void BuildSmoke(Transform site, Material material)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(site, false);
            go.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // the cone looks along its z
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.duration = 10f;
            main.loop = main.prewarm = main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(SMOKE_LIFE * 0.9f, SMOKE_LIFE * 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(SMOKE_RISE * 0.92f, SMOKE_RISE * 1.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.6f, 3.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.81f, 0.82f, 0.75f), new Color(0.68f, 0.69f, 0.71f, 0.65f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 100;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 5f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 2f;
            shape.radius = 0.7f;
            ParticleSystem.VelocityOverLifetimeModule drift = ps.velocityOverLifetime;   // Game/Undergrowth's wind, stronger as it clears the firs
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.6f, 0.25f), new Keyframe(1f, 1.1f)));
            drift.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f)));
            drift.z = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.04f), new Keyframe(0.6f, 0.2f), new Keyframe(1f, 0.85f)));
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1.3f), new Keyframe(1f, 3.4f)));
            ParticleSystem.RotationOverLifetimeModule turn = ps.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.maxParticleSize = 2f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>The glade is ground and light, not things: one leaning stone, off its middle, says somebody chose this place.</summary>
        private static void BuildGlade(Vector2 centre, Terrain terrain, Material stone, Transform root)
        {
            Transform site = Area1Stoneworks.Group("DarkGlade", root, centre, 0f, terrain);
            Transform slab = Area1RemoteSites.Local("Stone", site, stone, new Vector3(3.2f, 0.7f, 2.4f), new Vector3(1.1f, 2.6f, 0.6f));
            slab.localRotation = Quaternion.Euler(9f, 35f, 6f);
        }

        /// <summary>A point <paramref name="along"/> metres down the path, <paramref name="side"/> metres to its right, and the direction back to it.</summary>
        public static bool TryBeside(Vector2[] path, float along, float side, out Vector2 at, out Vector2 toPath)
        {
            at = toPath = default;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 step = path[i] - path[i - 1];
                float length = step.magnitude;
                if (along <= length && length > 0f)
                {
                    Vector2 way = step / length, right = new Vector2(way.y, -way.x);
                    at = path[i - 1] + way * along + right * side;
                    toPath = -right * Mathf.Sign(side);
                    return true;
                }
                along -= length;
            }
            return false;
        }

        private static void PlaceSigns(Vector2[] path, Terrain terrain, Transform root, List<string> missing)
        {
            var signs = new GameObject("PathSigns").transform;
            signs.SetParent(root, false);
            foreach ((string name, float along, float side, string prefab) in Signs)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + prefab + ".prefab");
                if (model == null || !TryBeside(path, along, side, out Vector2 at, out Vector2 toPath)) { missing.Add($"{name} ({prefab})"); continue; }
                var placed = (GameObject)PrefabUtility.InstantiatePrefab(model, signs);
                placed.name = name;
                // Every mark is cut on the model's +x side; the root plate's torn face looks along -x.
                float sideOn = prefab == "Wood_RootPlate_01" ? 180f : 0f;
                placed.transform.SetPositionAndRotation(Area1Wilds.At(at, Area1BlockoutBuilder.Ground(terrain, at) - 0.05f),
                    Quaternion.Euler(0f, Mathf.Atan2(-toPath.y, toPath.x) * Mathf.Rad2Deg + sideOn, 0f));
            }
        }
    }
}
