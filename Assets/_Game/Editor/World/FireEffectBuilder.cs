using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Flames on the camp's fires and smoke from its chimneys. The generated prefabs only carry a clock-driven light over cold
    /// coals; <see cref="Fires"/> says where each fire burns, by prefab, and <see cref="Dress"/> adds the shared
    /// <c>Fx_Fire</c> / <c>Fx_ChimneySmoke</c> prefabs there on a <see cref="FireEffect"/> that follows the light. Each site's
    /// builder calls <see cref="Dress"/> before it saves its prefab, so a rebuild keeps them; the menu command dresses the
    /// prefabs already built.
    /// </summary>
    public static class FireEffectBuilder
    {
        private const string TAG = "[FireEffect]";
        internal const string FIRE_PREFAB = "Assets/_Game/Prefabs/VFX/Fx_Fire.prefab";
        internal const string SMOKE_PREFAB = "Assets/_Game/Prefabs/VFX/Fx_ChimneySmoke.prefab";
        private const string FLAME_MATERIAL = "Assets/_Game/Art/VFX/Materials/M_Fx_Flame.mat";
        private const string FLAME_SOURCE = "Assets/Multistory Dungeons 2/Textures/Materials/Fire_FX_Material_02.mat"; // additive URP, 4 × 4 sheet, in git
        private const string SPARK_MATERIAL = "Assets/_Game/Art/VFX/Materials/M_HitFx_Additive.mat";
        private const string SMOKE_MATERIAL = "Assets/_Game/Art/Environment/Wilds/Materials/M_Wilds_ClampSmoke.mat";
        private const string WORLD = "Assets/_Game/Prefabs/World/";
        internal const string FLAMES = "Flames", SMOKE = "ChimneySmoke";
        private const string HOME_YARD_FIRE = "/Area1_Blockout/TentCamp/PlayersZone/HomeYardDressing/Fire";
        private const string OUTSKIRTS_FIRE = "/Outskirts/SouthWestCamp/SM_FireCamp_01b";
        private const string STAGE_TORCHES = "/Camp/CampCentre/StageKit";
        private const string KIT_PARTICLES = "PS_";
        private const float KIT_COALS = 0.15f;
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const float FIRE_CULL = 70f, SMOKE_CULL = 170f;
        private const float HEARTH_RANGE = 5.5f, HEARTH_FIRE = 6f, HEARTH_EMBERS = 2.2f;
        private const float TORCH_FIRE = 3f, TORCH_RANGE = 6f;

        /// <summary>One fire: its light's holder in the prefab, and what burns there.</summary>
        internal sealed class Fire
        {
            public string Prefab, Holder;
            /// <summary>From the light down to the coals.</summary>
            public float Drop = 0.35f;
            /// <summary>1 is a yard fire, flames about 0.7 m high. 0: no flame (a smokehouse).</summary>
            public float Size = 1f;
            /// <summary>From the light to the chimney's mouth, along the prefab's axes. None: no smoke.</summary>
            public Vector3? Chimney;
            public float SmokeSize = 1f;
            /// <summary>The smoke doesn't wait for the light (fish are smoked for days).</summary>
            public bool SmokeAlways;
            /// <summary>The hours of a hearth someone keeps by day: it gets a <see cref="ClockHearth"/> in place of its night light. None: the light keeps its own.</summary>
            public (float start, float end)? Hours;
            /// <summary>Only the chimney smokes: a cooking station of the scene (<see cref="SiteInteriors"/>) stands in the hearth and brings the fire and its light.</summary>
            public bool SmokeOnly;
            /// <summary>Where the light stands in its piece, for a hearth the model gave coals and no light.</summary>
            public Vector3? NewLight;
        }

        internal static readonly Fire[] Fires =
        {
            // Hearths under a chimney.
            new Fire { Prefab = WORLD + "Cookhouse/Cookhouse.prefab", Holder = "HearthFire", Drop = 0.33f, Size = 0.55f, Chimney = new Vector3(0f, 4.06f, 0.3f), SmokeSize = 1.1f, Hours = (5f, 21f) },
            new Fire { Prefab = WORLD + "GangHouse/GangHouse.prefab", Holder = "HearthFire", Drop = 0.35f, Size = 0.75f, Chimney = new Vector3(0.47f, 4.51f, 0.15f) },
            new Fire { Prefab = WORLD + "Garrison/Garrison.prefab", Holder = "Pieces/Barracks/HearthFire", Chimney = new Vector3(0.37f, 5.62f, -0.11f), SmokeOnly = true },
            new Fire { Prefab = WORLD + "Garrison/Garrison.prefab", Holder = "Pieces/StaffHouse/HearthFire", Drop = 0.35f, Size = 0.6f, Chimney = new Vector3(0f, 6.86f, 0.98f), SmokeSize = 0.8f, Hours = (6f, 21f), NewLight = new Vector3(0.19f, 0.54f, -2.15f) },
            new Fire { Prefab = WORLD + "BossCompound/BossCompound.prefab", Holder = "Pieces/House/HearthFire", Drop = 0.38f, Size = 0.7f, Chimney = new Vector3(0.07f, 4.17f, 0f) },
            new Fire { Prefab = WORLD + "GangCorner/GangCorner.prefab", Holder = "Pieces/LongRoom/HearthFire", Drop = 0.45f, Size = 0.65f, Chimney = new Vector3(-0.18f, 4.4f, 0.03f) },
            new Fire { Prefab = WORLD + "ShortMeasure/ShortMeasure.prefab", Holder = "Pieces/House/HallHearthFire", Drop = 0.3f, Size = 1f, Chimney = new Vector3(0f, 8.93f, -0.6f), SmokeSize = 1.2f },
            new Fire { Prefab = WORLD + "ShortMeasure/ShortMeasure.prefab", Holder = "Pieces/House/GuardsHearthFire", Drop = 0.3f, Size = 0.7f },   // the hall's stack carries both
            new Fire { Prefab = WORLD + "ShortMeasure/ShortMeasure.prefab", Holder = "Pieces/House/KitchenSmoke", Chimney = new Vector3(0f, 7.78f, 0.08f), SmokeOnly = true, NewLight = new Vector3(-4.3f, 0.5f, 6.984f) },
            new Fire { Prefab = WORLD + "ForgeStore/ForgeStore.prefab", Holder = "Pieces/Range/HearthEmbers", Drop = 0.33f, Size = 0.8f, Chimney = new Vector3(0f, 5.59f, 0.6f), SmokeSize = 1.2f },
            new Fire { Prefab = WORLD + "GuardPost/GuardPost.prefab", Holder = "Pieces/House/HearthFire", Drop = 0.35f, Size = 0.4f, Chimney = new Vector3(-0.03f, 3.3f, 0.25f), SmokeSize = 0.8f },
            new Fire { Prefab = WORLD + "Farm/ManagersHouse.prefab", Holder = "Pieces/ManagersHouse/HearthLight", Drop = 0.35f, Size = 0.5f, Chimney = new Vector3(0.03f, 4.9f, 0f), SmokeSize = 0.8f },
            new Fire { Prefab = WORLD + "TimberYard/TimberYard.prefab", Holder = "Pieces/SickHouse/HearthFire", Chimney = new Vector3(0.97f, 5.55f, -0.02f), SmokeSize = 0.8f, SmokeOnly = true, NewLight = new Vector3(3.46f, 0.55f, 0.01f) },
            new Fire { Prefab = WORLD + "Fishery/Fishery.prefab", Holder = "Pieces/Smokehouse/SmokeFire", Drop = 0.3f, Size = 0.4f, Chimney = new Vector3(0f, 3.7f, -0.55f), SmokeSize = 0.8f, SmokeAlways = true },

            // Open fires, baskets and torches.
            new Fire { Prefab = WORLD + "Cookhouse/Cookhouse.prefab", Holder = "PorchFire", Drop = 0.25f, Size = 0.7f },
            new Fire { Prefab = WORLD + "EastCourt/EastCourt.prefab", Holder = "Pieces/Fire/YardFire", Drop = 1.38f, Size = 0.7f },
            new Fire { Prefab = WORLD + "GangCorner/GangCorner.prefab", Holder = "Pieces/GangFire/GangFire", Drop = 1.36f, Size = 0.8f },
            new Fire { Prefab = WORLD + "GangCorner/GangCorner.prefab", Holder = "Pieces/Den/DenBrazier", Drop = 0.33f, Size = 0.45f },
            new Fire { Prefab = WORLD + "Warren/Warren.prefab", Holder = "Pieces/CourtFire/CourtFire", Drop = 1f, Size = 0.9f },
            new Fire { Prefab = WORLD + "Warren/Warren.prefab", Holder = "Pieces/Den/StillFire", Drop = 0.25f, Size = 0.35f },
            new Fire { Prefab = WORLD + "WretchesShelves/WretchesShelves.prefab", Holder = "Pieces/Fire/YardFire", Drop = 1f, Size = 0.85f },
            new Fire { Prefab = WORLD + "GuardPost/GuardPost.prefab", Holder = "Pieces/Fire/YardFire", Drop = 0.36f, Size = 0.75f },
            new Fire { Prefab = WORLD + "Stoneworks/Stoneworks.prefab", Holder = "Pieces/FireCorner/FireBasket", Drop = 0.3f, Size = 0.7f },
            new Fire { Prefab = WORLD + "TimberYard/TimberYard.prefab", Holder = "Pieces/Brazier/BrazierFire", Drop = 0.32f, Size = 0.65f },
            new Fire { Prefab = WORLD + "FortSideEntrance/FortSideEntrance.prefab", Holder = "Pieces/Brazier/Fire", Drop = 0.35f, Size = 0.65f },
            new Fire { Prefab = WORLD + "BossCompound/BossCompound.prefab", Holder = "Pieces/Box/FireBasket_West", Drop = 0.3f, Size = 0.6f },
            new Fire { Prefab = WORLD + "BossCompound/BossCompound.prefab", Holder = "Pieces/Box/FireBasket_East", Drop = 0.3f, Size = 0.6f },
            new Fire { Prefab = WORLD + "FightPit/FightPit.prefab", Holder = "Pieces/FireBasket_W/Fire", Drop = 0.28f, Size = 0.65f },
            new Fire { Prefab = WORLD + "FightPit/FightPit.prefab", Holder = "Pieces/FireBasket_E/Fire", Drop = 0.28f, Size = 0.65f },
            new Fire { Prefab = WORLD + "FightPit/FightPit.prefab", Holder = "Pieces/CrowdFire/Fire", Drop = 0.38f, Size = 1f },
            new Fire { Prefab = WORLD + "HuntingCamp/HuntingCamp.prefab", Holder = "Pieces/Fire/CampFire", Drop = 0.34f, Size = 0.8f },
            new Fire { Prefab = WORLD + "HuntingCamp/HuntingCamp.prefab", Holder = "Pieces/SmokeRack/SmokeFire", Drop = 0.26f, Size = 0f, Chimney = new Vector3(0f, 1.35f, 0f), SmokeSize = 0.6f, SmokeAlways = true },
            new Fire { Prefab = WORLD + "DockGate/DockGate.prefab", Holder = "BrazierFire", Drop = 0.58f, Size = 0.7f },
            new Fire { Prefab = WORLD + "FortWalls/FortWalls.prefab", Holder = "Pieces/Gatehouse/Basket_-1", Drop = 0.3f, Size = 0.65f },
            new Fire { Prefab = WORLD + "FortWalls/FortWalls.prefab", Holder = "Pieces/Gatehouse/Basket_1", Drop = 0.3f, Size = 0.65f },
            new Fire { Prefab = WORLD + "CampGates/FortGate.prefab", Holder = "Pieces/Torches/Torch_N", Drop = 0.15f, Size = 0.35f },
            new Fire { Prefab = WORLD + "CampGates/FortGate.prefab", Holder = "Pieces/Torches/Torch_S", Drop = 0.15f, Size = 0.35f },
            new Fire { Prefab = WORLD + "CampGates/ArrivalGate.prefab", Holder = "Pieces/Tower_N/Torch", Drop = 0.24f, Size = 0.5f },
            new Fire { Prefab = WORLD + "CampGates/ArrivalGate.prefab", Holder = "Pieces/Tower_S/Torch", Drop = 0.24f, Size = 0.5f },
        };

        /// <summary>Adds the flames and smoke to every site prefab already built. Safe to rerun.</summary>
        [MenuItem("Tools/World/Dress Area 1 Fires")]
        public static void DressAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            if (!BuildPrefabs()) return;
            int fires = 0;
            foreach (string path in Fires.Select(f => f.Prefab).Distinct())
            {
                if (!File.Exists(path)) { GameLog.Warn(TAG, $"{path} isn't built; skipped."); continue; }
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    fires += Dress(root, path);
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                    if (!saved) GameLog.Error(TAG, $"{path} could not be saved.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            GameObject yard = GameObject.Find(HOME_YARD_FIRE);
            if (yard != null)
            {
                DressKitFire(yard.transform);
                EditorSceneManager.MarkSceneDirty(yard.scene);
                fires++;
            }
            GameObject camp = GameObject.Find(OUTSKIRTS_FIRE);
            if (camp != null)
            {
                NightFireLight(camp.transform);
                DressKitFire(camp.transform);
                EditorSceneManager.MarkSceneDirty(camp.scene);
                fires++;
            }
            GameObject stage = GameObject.Find(STAGE_TORCHES);
            if (stage != null)
            {
                foreach (Light light in stage.GetComponentsInChildren<Light>(true)) fires += DressKitTorch(light.transform.parent) ? 1 : 0;
                EditorSceneManager.MarkSceneDirty(stage.scene);
            }
            GameLog.Info(TAG, $"{fires} fire(s) dressed.");
        }

        /// <summary>
        /// A kit campfire standing in the scene: the shared flames in place of the kit's particles, whose Built-in shader reads
        /// as grey smoke in URP and which burn all day. The home yard's own tool calls this too.
        /// </summary>
        internal static void DressKitFire(Transform fire)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FIRE_PREFAB);
            Light light = fire.GetComponentInChildren<Light>(true);
            if (prefab == null || light == null) return;
            // The kit prefab holds a missing script: a scene copy still tied to it logs a warning at every load.
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(fire.gameObject))
                PrefabUtility.UnpackPrefabInstance(fire.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            foreach (ParticleSystem old in fire.GetComponentsInChildren<ParticleSystem>(true))
                if (old.name.StartsWith(KIT_PARTICLES)) old.gameObject.SetActive(false);
            if (fire.Find(FLAMES) is Transform stale && stale != null) Object.DestroyImmediate(stale.gameObject);
            DropFlameCard(light.GetComponentInParent<ClockNightLight>(true));
            Vector3 ring = fire.position + Vector3.up * KIT_COALS;
            Place(prefab, FLAMES, fire, fire.InverseTransformPoint(ring), 0.75f / fire.lossyScale.x, light, 0f, FIRE_CULL);
        }

        /// <summary>A kit torch on the punishment stage: it burned all day with the kit's particles, and keeps the night's hours now.</summary>
        private static bool DressKitTorch(Transform torch)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FIRE_PREFAB);
            ParticleSystem[] kit = torch.GetComponentsInChildren<ParticleSystem>(true).Where(p => p.name.StartsWith(KIT_PARTICLES)).ToArray();
            if (prefab == null || kit.Length == 0) return false;
            NightFireLight(torch, TORCH_FIRE, TORCH_RANGE);
            Vector3 head = kit[0].transform.position;
            foreach (ParticleSystem old in kit) old.gameObject.SetActive(false);
            if (torch.Find(FLAMES) is Transform stale && stale != null) Object.DestroyImmediate(stale.gameObject);
            Place(prefab, FLAMES, torch, torch.InverseTransformPoint(head), 0.35f / torch.lossyScale.x, torch.GetComponentInChildren<Light>(true), 0f, FIRE_CULL);
            return true;
        }

        /// <summary>The outskirts camp's kit light burned at full strength by day: it keeps the night's hours like every other fire.</summary>
        internal static void NightFireLight(Transform fire, float intensity = 6f, float range = 8f)
        {
            Light light = fire.GetComponentInChildren<Light>(true);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            if (light == null || dayNight == null) return;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(light.gameObject);
            light.color = new Color(1f, 0.6f, 0.32f);
            light.intensity = intensity;
            light.range = range;
            light.enabled = false; // ClockNightLight switches it on at dusk
            if (!light.TryGetComponent(out ClockNightLight night)) night = light.gameObject.AddComponent<ClockNightLight>();
            var so = new SerializedObject(night);
            so.FindProperty("_config").objectReferenceValue = dayNight;
            so.FindProperty("_light").objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Removes the flat glow card some builders turn to the camera as a flame: it hangs over the real one.</summary>
        private static void DropFlameCard(ClockNightLight night)
        {
            if (night == null) return;
            var so = new SerializedObject(night);
            SerializedProperty billboard = so.FindProperty("_billboard");
            if (billboard.objectReferenceValue is not Transform card || card == null) return;
            billboard.objectReferenceValue = null;
            so.FindProperty("_glowRenderers").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(card.gameObject);
        }

        /// <summary>Puts the flames and smoke of the prefab at <paramref name="path"/> on <paramref name="root"/>, replacing its old ones. Returns how many fires it found.</summary>
        internal static int Dress(GameObject root, string path)
        {
            var firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FIRE_PREFAB);
            var smokePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SMOKE_PREFAB);
            if (firePrefab == null || smokePrefab == null)
            {
                GameLog.Warn(TAG, $"{path}: fires stay without flames until Tools/World/Dress Area 1 Fires is run.");
                return 0;
            }

            int found = 0;
            foreach (Fire fire in Fires)
            {
                if (fire.Prefab != path) continue;
                Transform holder = root.transform.Find(fire.Holder);
                if (fire.SmokeOnly)
                {
                    if (SmokeAlone(root.transform, fire, holder, smokePrefab)) found++;
                    else GameLog.Warn(TAG, $"{path} has no place for the smoke of '{fire.Holder}'.");
                    continue;
                }
                if (fire.NewLight != null) holder = NewLight(root.transform, fire, holder);
                Light light = holder == null ? null : holder.GetComponentInChildren<Light>(true);
                if (light == null) { GameLog.Warn(TAG, $"{path} has no fire at '{fire.Holder}'."); continue; }
                foreach (string old in new[] { FLAMES, SMOKE })
                    if (holder.Find(old) is Transform stale && stale != null) Object.DestroyImmediate(stale.gameObject);

                if (holder.TryGetComponent(out ClockNightLight night) && fire.Size > 0f) DropFlameCard(night);
                if (fire.Hours != null) KeepByDay(holder, light, fire.Hours.Value);
                float threshold = Threshold(holder);
                Vector3 at = holder.InverseTransformPoint(light.transform.position);
                if (fire.Size > 0f)
                    Place(firePrefab, FLAMES, holder, at + Vector3.down * fire.Drop, fire.Size, light, threshold, FIRE_CULL);
                if (fire.Chimney != null)
                {
                    Vector3 mouth = Quaternion.Inverse(holder.rotation) * (root.transform.rotation * fire.Chimney.Value);
                    Place(smokePrefab, SMOKE, holder, at + mouth, fire.SmokeSize, fire.SmokeAlways ? null : light, threshold, SMOKE_CULL);
                }
                found++;
            }
            return found;
        }

        /// <summary>A piece that carries its own fire (a cooking station): a hearth light at <paramref name="local"/>, kept by day, and the flames <paramref name="drop"/> below it.</summary>
        internal static Transform AddHearth(Transform parent, Vector3 local, float drop, float size, (float start, float end) hours)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FIRE_PREFAB);
            if (prefab == null) { GameLog.Error(TAG, $"{FIRE_PREFAB} is missing: run Tools/World/Dress Area 1 Fires."); return null; }
            var holder = new GameObject("HearthFire").transform;
            holder.SetParent(parent, false);
            holder.localPosition = local;
            Light light = HearthLight(holder);
            KeepByDay(holder, light, hours);
            Place(prefab, FLAMES, holder, Vector3.down * drop, size, light, Threshold(holder), FIRE_CULL);
            return holder;
        }

        private static void Place(GameObject prefab, string name, Transform holder, Vector3 local, float size, Light light, float threshold, float cull)
        {
            var effect = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, holder)).transform;
            effect.name = name;
            effect.localPosition = local;
            effect.localScale = Vector3.one * size;
            var so = new SerializedObject(effect.GetComponent<FireEffect>());
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_minIntensity").floatValue = threshold;
            so.FindProperty("_cullDistance").floatValue = cull;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Halfway between embers and fire on a worked hearth, so a banked one shows no flame; 0 on a night light.</summary>
        private static float Threshold(Transform holder)
        {
            if (!holder.TryGetComponent(out ClockHearth hearth)) return 0f;
            var so = new SerializedObject(hearth);
            return (so.FindProperty("_emberIntensity").floatValue + so.FindProperty("_fireIntensity").floatValue) * 0.5f;
        }

        /// <summary>
        /// A chimney whose fire is a cooking station of the scene: the holder loses the light and glow the prefab's builder gave
        /// it (the room would be lit twice) and keeps the smoke, which burns at all hours because the prefab can't see that fire.
        /// </summary>
        private static bool SmokeAlone(Transform root, Fire fire, Transform holder, GameObject smokePrefab)
        {
            Vector3 from = Vector3.zero;
            if (holder == null)
            {
                Transform piece = fire.NewLight == null ? null : root.Find(fire.Holder.Substring(0, fire.Holder.LastIndexOf('/')));
                if (piece == null) return false;
                holder = new GameObject(fire.Holder.Substring(fire.Holder.LastIndexOf('/') + 1)).transform;
                holder.SetParent(piece, false);
                holder.localPosition = fire.NewLight.Value;
            }
            else if (holder.GetComponentInChildren<Light>(true) is Light old && old != null) from = holder.InverseTransformPoint(old.transform.position);
            if (holder.TryGetComponent(out ClockNightLight night)) Object.DestroyImmediate(night);
            if (holder.TryGetComponent(out ClockHearth hearth)) Object.DestroyImmediate(hearth);
            for (int i = holder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(holder.GetChild(i).gameObject);
            Vector3 mouth = Quaternion.Inverse(holder.rotation) * (root.rotation * fire.Chimney.Value);
            Place(smokePrefab, SMOKE, holder, from + mouth, fire.SmokeSize, null, 0f, SMOKE_CULL);
            return true;
        }

        private static Transform NewLight(Transform root, Fire fire, Transform existing)
        {
            if (existing != null)
            {
                existing.localPosition = fire.NewLight.Value;
                return existing;
            }
            int cut = fire.Holder.LastIndexOf('/');
            Transform piece = root.Find(fire.Holder.Substring(0, cut));
            if (piece == null) return null;
            var holder = new GameObject(fire.Holder.Substring(cut + 1)).transform;
            holder.SetParent(piece, false);
            holder.localPosition = fire.NewLight.Value;
            HearthLight(holder);
            return holder;
        }

        private static Light HearthLight(Transform holder)
        {
            var lamp = new GameObject("Light");
            lamp.transform.SetParent(holder, false);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = HEARTH_RANGE;
            light.intensity = HEARTH_FIRE;
            light.shadows = LightShadows.Soft;
            SiteLights.UseSiteShadowTier(light);
            light.enabled = false; // ClockHearth lights it
            return light;
        }

        /// <summary>Swaps the hearth's night light for a <see cref="ClockHearth"/>: a fire in the hours someone tends it, embers in the others.</summary>
        internal static void KeepByDay(Transform holder, Light light, (float start, float end) hours)
        {
            if (holder.TryGetComponent(out ClockNightLight night)) Object.DestroyImmediate(night);
            if (!holder.TryGetComponent(out ClockHearth hearth)) hearth = holder.gameObject.AddComponent<ClockHearth>();
            var so = new SerializedObject(hearth);
            so.FindProperty("_light").objectReferenceValue = light;
            so.FindProperty("_startHour").floatValue = hours.start;
            so.FindProperty("_endHour").floatValue = hours.end;
            so.FindProperty("_fireIntensity").floatValue = HEARTH_FIRE;
            so.FindProperty("_emberIntensity").floatValue = HEARTH_EMBERS;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Writes the two shared effects. Their look is here: change it and rerun the command.</summary>
        internal static bool BuildPrefabs()
        {
            var spark = AssetDatabase.LoadAssetAtPath<Material>(SPARK_MATERIAL);
            var smoke = AssetDatabase.LoadAssetAtPath<Material>(SMOKE_MATERIAL);
            var flame = AssetDatabase.LoadAssetAtPath<Material>(FLAME_MATERIAL);
            if (flame == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(FLAME_SOURCE);
                if (source != null)
                {
                    flame = new Material(source) { name = "M_Fx_Flame" };
                    AssetDatabase.CreateAsset(flame, FLAME_MATERIAL);
                }
            }
            if (flame != null) flame.SetColor("_BaseColor", new Color(1.45f, 1.15f, 0.24f, 1f)); // gold: the sheet alone is pale at the core, less green turns it pink on screen
            if (spark == null || smoke == null || flame == null)
            {
                GameLog.Error(TAG, "Missing a material: " + (spark == null ? SPARK_MATERIAL : smoke == null ? SMOKE_MATERIAL : FLAME_SOURCE));
                return false;
            }

            var fire = new GameObject("Fx_Fire");
            var chimney = new GameObject("Fx_ChimneySmoke");
            try
            {
                Wire(fire, BuildFlames(fire.transform, flame), BuildSparks(fire.transform, spark));
                Wire(chimney, BuildSmoke(chimney.transform, smoke));
                PrefabUtility.SaveAsPrefabAsset(fire, FIRE_PREFAB, out bool a);
                PrefabUtility.SaveAsPrefabAsset(chimney, SMOKE_PREFAB, out bool b);
                return a && b;
            }
            finally
            {
                Object.DestroyImmediate(fire);
                Object.DestroyImmediate(chimney);
            }
        }

        private static void Wire(GameObject root, params ParticleSystem[] systems)
        {
            var so = new SerializedObject(root.AddComponent<FireEffect>());
            SerializedProperty list = so.FindProperty("_particles");
            list.arraySize = systems.Length;
            for (int i = 0; i < systems.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = systems[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ParticleSystem NewSystem(string name, Transform parent, Material material, float seconds, int most, out ParticleSystem.MainModule main)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // the shapes look along z
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main = system.main;
            main.duration = seconds;
            main.loop = main.prewarm = true;
            main.playOnAwake = false; // FireEffect starts it
            main.maxParticles = most;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>A dozen puffs of the pack's 4 × 4 flame sheet: each flares up and dies over one pass of the sheet, narrowing as it climbs.</summary>
        private static ParticleSystem BuildFlames(Transform parent, Material material)
        {
            ParticleSystem system = NewSystem("Flame", parent, material, 2f, 16, out ParticleSystem.MainModule main);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 15f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = 0.16f;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.35f)));
            ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 4;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 0.999f)); // the sheet's first frames are too dim to read
            return system;
        }

        private static ParticleSystem BuildSparks(Transform parent, Material material)
        {
            ParticleSystem system = NewSystem("Sparks", parent, material, 4f, 6, out ParticleSystem.MainModule main);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = new Color(1f, 0.55f, 0.2f, 1f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 1.5f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.14f;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 1.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            system.colorOverLifetime.Fade(0.05f, 0.6f);
            return system;
        }

        /// <summary>A thin household smoke that leans with the valley's wind and is gone about 9 m up.</summary>
        private static ParticleSystem BuildSmoke(Transform parent, Material material)
        {
            ParticleSystem system = NewSystem("Smoke", parent, material, 8f, 20, out ParticleSystem.MainModule main);
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.81f, 0.82f, 0.42f), new Color(0.66f, 0.67f, 0.69f, 0.32f));
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 2.2f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = 0.12f;
            ParticleSystem.VelocityOverLifetimeModule drift = system.velocityOverLifetime; // the charcoal clamp's wind
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.5f, 0.35f), new Keyframe(1f, 0.8f)));
            drift.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f)));
            drift.z = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.04f), new Keyframe(0.5f, 0.28f), new Keyframe(1f, 0.62f)));
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.4f), new Keyframe(1f, 3.6f)));
            ParticleSystem.RotationOverLifetimeModule turn = system.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            system.colorOverLifetime.Fade(0.06f, 0.35f);
            system.GetComponent<ParticleSystemRenderer>().sortMode = ParticleSystemSortMode.Distance;
            return system;
        }

        private static void Fade(this ParticleSystem.ColorOverLifetimeModule fade, float full, float fromFull)
        {
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, full), new GradientAlphaKey(0.75f, fromFull), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }
    }
}
