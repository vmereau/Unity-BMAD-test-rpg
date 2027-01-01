using System;
using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Audio;
using Game.Core;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Editor.World
{
    /// <summary>
    /// <c>Tools/World/Place Area 1 Mountain Life</c> (spec-area-1-nordic-mountains): the scene root <c>MountainLife</c> with the wind and
    /// water loops, the now-and-then calls, the raven flocks, the eagles and the mountain hares. Hand-owned: a run adds only the objects
    /// that are missing by name, so what was moved stays; delete one to have it placed again. Never saves, never bakes.
    /// </summary>
    public static class MountainLifePlacer
    {
        private const string TAG = "[MountainLife]";
        private const string ROOT = "MountainLife";
        private const string GAME = "Assets/_Game/";
        private const string RAVEN = GAME + "Art/Characters/Monsters/Raven/";
        private const string HARE = GAME + "Prefabs/Entities/Monsters/Monster_Hare Variant.prefab";
        private const string WORLD_CLIPS = GAME + "Art/Sounds/world/";
        private const string CUES = GAME + "Art/Sounds/SFX/Cue_";

        private static readonly Bounds PASS = Box(-1500f, -430f), VALLEY = Box(-330f, 500f), ALL = Box(-1500f, 500f);

        // Name, middle (x, z), birds.
        private static readonly (string name, float x, float z, int birds)[] FLOCKS =
        {
            ("Ravens_Bridge", -600f, 106f, 5), ("Ravens_Corner", -334f, 24f, 4), ("Ravens_Slide", -120f, 350f, 5), ("Ravens_UpperBend", -884f, 182f, 4),
            ("Ravens_DarkGlade", -20f, -222f, 4), ("Ravens_Watchtower", -334f, 218f, 5), ("Ravens_WolfMeadow", 70f, -130f, 4),
            ("Ravens_Fields", 24f, -134f, 6), ("Ravens_Quarry", 226f, -104f, 4), ("Ravens_Felling", -190f, 4f, 5),
        };

        // Name, ring's middle (x, y, z).
        private static readonly (string name, Vector3 at)[] EAGLES =
        {
            ("Eagle_Pass", new Vector3(-600f, 105f, 100f)), ("Eagle_South", new Vector3(-60f, 85f, -300f)),
        };

        // Name, where to look for open ground (x, z), how far it hops.
        private static readonly (string name, float x, float z, float roam)[] HARES =
        {
            ("Hare_PassUpper", -520f, 42f, 4f), ("Hare_PassMiddle", -430f, 58f, 4f), ("Hare_PassLower", -345f, 90f, 5f), ("Hare_PassBend", -889f, 230f, 4f),
            ("Hare_WestFoot", -262f, 72f, 8f), ("Hare_Felling_1", -236f, 22f, 8f), ("Hare_Felling_2", -150f, -28f, 8f), ("Hare_Fields_1", 4f, -158f, 7f),
            ("Hare_Fields_2", 48f, -160f, 7f), ("Hare_HuntingGrounds_1", 6f, 262f, 8f), ("Hare_HuntingGrounds_2", -106f, 264f, 8f),
            ("Hare_BackValley_1", -290f, 296f, 8f), ("Hare_BackValley_2", -312f, 318f, 8f), ("Hare_Knoll", 150f, -28f, 7f),
        };

        [MenuItem("Tools/World/Place Area 1 Mountain Life")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogError($"{TAG} Not in Play or Prefab Mode.");
                return;
            }
            Terrain valley = Terrain("Terrain_StartingArea"), pass = Terrain("Terrain_MountainPass");
            if (valley == null || pass == null) { Debug.LogError($"{TAG} Open the Area 1 scene: a terrain is missing."); return; }

            var missing = new List<string>();
            var flying = Load<GameObject>(RAVEN + "Raven_Flying.fbx", missing);
            var perched = Load<GameObject>(RAVEN + "Raven_Perched.fbx", missing);
            var flyingLook = Load<Material>(RAVEN + "M_Raven_Flying.mat", missing);
            var perchedLook = Load<Material>(RAVEN + "M_Raven_Perched.mat", missing);
            var eagleLook = Load<Material>(RAVEN + "M_Eagle.mat", missing);
            var hare = Load<GameObject>(HARE, missing);
            var request = Load<GameEventSO_SfxRequest>(GAME + "Data/Events/OnSfxRequested.asset", missing);
            var mixer = Load<AudioMixer>(AssetDatabase.FindAssets("MainMixer t:AudioMixer").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault() ?? "MainMixer", missing);
            var cues = new[] { "RavenCall", "RavenTakeOff", "EagleCall", "Songbird", "OwlHoot", "RockTrickle" }
                .ToDictionary(n => n, n => Load<SoundCueSO>(CUES + n + ".asset", missing));
            var clips = new[] { "WindPass", "WindValley", "Torrent", "Brook" }.ToDictionary(n => n, n => Load<AudioClip>(WORLD_CLIPS + $"SFX_{n}_Loop.wav", missing));
            if (missing.Count > 0) { Debug.LogError($"{TAG} Nothing placed, missing: {string.Join(", ", missing)}"); return; }
            AudioMixerGroup group = mixer.FindMatchingGroups("SFX").FirstOrDefault();

            Physics.SyncTransforms();
            Scene scene = valley.gameObject.scene;
            Transform root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == ROOT)?.transform;
            if (root == null)
            {
                root = new GameObject(ROOT).transform;
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Mountain life");
            }
            int added = 0;

            Transform sounds = Group(root, "Sounds");
            added += Loop(sounds, "Wind_Pass", clips["WindPass"], group, 0.5f, PASS, 140f, null, 0f, 0f);
            added += Loop(sounds, "Wind_Valley", clips["WindValley"], group, 0.28f, VALLEY, 140f, null, 0f, 0f);
            foreach (var (name, source, clip, volume, near, far) in new[]
                     {
                         ("Torrent_Gorge", "MountainPassWater/Water", "Torrent", 0.75f, 9f, 85f),
                         ("Brook_NightCamp", "MountainPassWater/CampWater", "Brook", 0.5f, 2.5f, 26f),
                         ("Brook_Cave", "Area1_Blockout/Wilds/Stream", "Brook", 0.5f, 2.5f, 28f),
                         ("Brook_Beeches", "Area1_Blockout/Wilds/Stream_beeches", "Brook", 0.35f, 1.5f, 18f),
                         ("Brook_Halt", "Area1_Blockout/Halt/Stream", "Brook", 0.4f, 2f, 20f),
                     })
            {
                Vector3[] line = WaterLine(scene, source);
                if (line.Length == 0) { Debug.LogWarning($"{TAG} {name}: no water under {source}, left out."); continue; }
                added += Loop(sounds, name, clips[clip], group, volume, default, 0f, line, near, far);
            }
            added += Calls(sounds, "Songbirds", cues["Songbird"], request, VALLEY, new Vector2(6.5f, 19f), new Vector2(14f, 55f), new Vector2(10f, 30f), new Vector2(3f, 9f));
            added += Calls(sounds, "Owl", cues["OwlHoot"], request, ALL, new Vector2(21f, 5f), new Vector2(40f, 150f), new Vector2(25f, 60f), new Vector2(4f, 12f));
            added += Calls(sounds, "RockTrickle", cues["RockTrickle"], request, PASS, Vector2.zero, new Vector2(50f, 170f), new Vector2(18f, 45f), new Vector2(4f, 20f));

            Transform birds = Group(root, "Birds");
            foreach (var (name, x, z, count) in FLOCKS)
            {
                if (birds.Find(name) != null) continue;
                List<Vector3> perches = Perches(x, z, count + 3, valley, pass);
                if (perches.Count < count) { Debug.LogWarning($"{TAG} {name}: only {perches.Count} perches round ({x}, {z}), left out."); continue; }
                Transform flock = New(birds, name, new Vector3(x, perches.Average(p => p.y), z));
                Transform holder = New(flock, "Perches", flock.position);
                for (int i = 0; i < perches.Count; i++) New(holder, $"Perch_{i}", perches[i]);
                Set(flock.gameObject.AddComponent<BirdFlock>(),
                    ("_flyingModel", Visual("Raven_Flying", flying, flyingLook)), ("_perchedModel", Visual("Raven_Perched", perched, perchedLook)),
                    ("_count", count), ("_perches", holder), ("_onSfxRequested", request), ("_callCue", cues["RavenCall"]), ("_takeOffCue", cues["RavenTakeOff"]));
                added++;
            }
            foreach (var (name, at) in EAGLES)
            {
                if (birds.Find(name) != null) continue;
                Transform eagle = New(birds, name, at);
                Set(eagle.gameObject.AddComponent<BirdFlock>(), ("_flyingModel", Visual("Eagle_Flying", flying, eagleLook)), ("_count", 1), ("_scale", 1.8f),
                    ("_radius", new Vector2(45f, 75f)), ("_height", new Vector2(0f, 20f)), ("_speed", 11f), ("_turn", 22f), ("_beats", 1.9f), ("_beating", 0.22f),
                    ("_hours", new Vector2(7f, 19f)), ("_drawDistance", 650f), ("_onSfxRequested", request), ("_callCue", cues["EagleCall"]), ("_callSeconds", new Vector2(35f, 110f)));
                added++;
            }

            Transform hares = Group(root, "Hares");
            foreach (var (name, x, z, roam) in HARES)
            {
                if (hares.Find(name) != null) continue;
                if (!OpenGround(x, z, valley, pass, out Vector3 at)) { Debug.LogWarning($"{TAG} {name}: no open ground round ({x}, {z}), left out."); continue; }
                var one = (GameObject)PrefabUtility.InstantiatePrefab(hare, hares);
                Undo.RegisterCreatedObjectUndo(one, "Mountain life");
                one.name = name;
                one.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (x * 37f + z * 91f) % 360f, 0f));
                Set(one.GetComponent<SkittishAnimal>(), ("_roamRadius", roam));
                Set(one.GetComponent<PersistentID>(), ("_killedFact", Fact(name)));
                added++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"{TAG} Done: {added} objects added. Run Tools/Save/Validate Save IDs, then save the scene.");
        }

        private static Bounds Box(float west, float east)
        {
            var box = new Bounds();
            box.SetMinMax(new Vector3(west, -100f, -500f), new Vector3(east, 700f, 500f));
            return box;
        }

        private static Terrain Terrain(string name) => UnityEngine.Terrain.activeTerrains.FirstOrDefault(t => t.name == name);

        private static T Load<T>(string path, List<string> missing) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) missing.Add(path);
            return asset;
        }

        private static Transform Group(Transform root, string name) => root.Find(name) is Transform t && t != null ? t : New(root, name, Vector3.zero);

        private static Transform New(Transform parent, string name, Vector3 at)
        {
            var made = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(made.gameObject, "Mountain life");
            made.SetParent(parent, false);
            made.position = at;
            return made;
        }

        // The bird a flock copies: a prefab per look, made when missing.
        private static GameObject Visual(string name, GameObject model, Material look)
        {
            string path = RAVEN + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            var made = (GameObject)PrefabUtility.InstantiatePrefab(model);
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = look;
                if (name.EndsWith("_Flying")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            prefab = PrefabUtility.SaveAsPrefabAsset(made, path);
            Object.DestroyImmediate(made);
            return prefab;
        }

        // A dead hare stays dead through a save: each has its own fact, like every creature of the valley.
        private static KilledFact Fact(string hare)
        {
            string path = $"{GAME}Data/Enemies/StartingTown/Generic/KilledFact_{hare}.asset";
            var fact = AssetDatabase.LoadAssetAtPath<KilledFact>(path);
            if (fact != null) return fact;
            fact = ScriptableObject.CreateInstance<KilledFact>().Init(Guid.NewGuid().ToString("N"));
            AssetDatabase.CreateAsset(fact, path);
            return fact;
        }

        private static int Loop(Transform parent, string name, AudioClip clip, AudioMixerGroup group, float volume, Bounds region, float fade, Vector3[] path, float near, float far)
        {
            if (parent.Find(name) != null) return 0;
            var loop = New(parent, name, Vector3.zero).gameObject.AddComponent<AmbientLoop>();
            Set(loop, ("_clip", clip), ("_group", group), ("_volume", volume), ("_region", region), ("_fade", fade));
            if (path != null) Set(loop, ("_path", path), ("_minDistance", near), ("_maxDistance", far));
            return 1;
        }

        private static int Calls(Transform parent, string name, SoundCueSO cue, GameEventSO_SfxRequest request, Bounds region, Vector2 hours, Vector2 seconds, Vector2 distance, Vector2 height)
        {
            if (parent.Find(name) != null) return 0;
            Set(New(parent, name, Vector3.zero).gameObject.AddComponent<AmbientCalls>(), ("_cue", cue), ("_onSfxRequested", request), ("_region", region),
                ("_hours", hours), ("_seconds", seconds), ("_distance", distance), ("_height", height));
            return 1;
        }

        private static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                SerializedProperty p = so.FindProperty(field) ?? throw new MissingFieldException(target.GetType().Name, field);
                switch (value)
                {
                    case float f: p.floatValue = f; break;
                    case int i: p.intValue = i; break;
                    case Vector2 v: p.vector2Value = v; break;
                    case Bounds b: p.boundsValue = b; break;
                    case Vector3[] line:
                        p.arraySize = line.Length;
                        for (int i = 0; i < line.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = line[i];
                        break;
                    case Object o: p.objectReferenceValue = o; break;
                    default: throw new ArgumentException(field);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The water's line, from the ribbons drawn under a scene object: points at least 10 m apart.
        private static Vector3[] WaterLine(Scene scene, string path)
        {
            string[] parts = path.Split(new[] { '/' }, 2);
            Transform from = scene.GetRootGameObjects().FirstOrDefault(g => g.name == parts[0])?.transform.Find(parts[1]);
            var points = new List<Vector3>();
            if (from == null) return points.ToArray();
            foreach (MeshFilter filter in from.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !filter.name.Contains("Water")) continue;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 at = filter.transform.TransformPoint(vertex);
                    if (points.All(p => (p - at).sqrMagnitude > 100f)) points.Add(at);
                }
            }
            // Each point goes where it lengthens the line least: joining nearest to nearest left some for the end, and a line across the mountain.
            var line = new List<Vector3>();
            foreach (Vector3 point in points)
            {
                int best = 0;
                float least = float.PositiveInfinity;
                for (int i = 0; i <= line.Count; i++)
                {
                    float before = i > 0 ? Vector3.Distance(line[i - 1], point) : 0f, after = i < line.Count ? Vector3.Distance(point, line[i]) : 0f;
                    float longer = before + after - (i > 0 && i < line.Count ? Vector3.Distance(line[i - 1], line[i]) : 0f);
                    if (longer >= least) continue;
                    least = longer;
                    best = i;
                }
                line.Insert(best, point);
            }
            return line.ToArray();
        }

        // Tops to sit on: rocks, walls and posts first, bare ground when there are too few.
        private static List<Vector3> Perches(float x, float z, int count, Terrain valley, Terrain pass)
        {
            var random = new System.Random((int)(x * 7f + z * 13f));
            var good = new List<Vector3>();
            var ground = new List<Vector3>();
            for (int i = 0; i < 900 && good.Count < count; i++)
            {
                double turn = random.NextDouble() * Math.PI * 2.0, reach = 2.0 + 14.0 * random.NextDouble();
                var at = new Vector3(x + (float)(Math.Cos(turn) * reach), 0f, z + (float)(Math.Sin(turn) * reach));
                float land = Land(at, valley, pass);
                if (land < -1f) continue;
                if (!Physics.Raycast(new Vector3(at.x, land + 70f, at.z), Vector3.down, out RaycastHit hit, 72f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.8f || hit.collider.GetComponentInParent<EntityHealth>() != null) continue;
                if (good.Concat(ground).Any(p => (p - hit.point).sqrMagnitude < 2f)) continue;
                bool isLand = hit.collider is TerrainCollider;
                if (isLand && hit.point.y > land + 0.3f) continue; // a tree's crown
                if (!isLand && hit.point.y > land + 0.35f) good.Add(hit.point);
                else if (isLand && ground.Count < count) ground.Add(hit.point);
            }
            good.AddRange(ground.Take(count - good.Count));
            return good;
        }

        private static float Land(Vector3 at, Terrain valley, Terrain pass)
        {
            Terrain t = at.x < -500f ? pass : valley;
            return t.SampleHeight(at) + t.transform.position.y;
        }

        // The nearest place to (x, z) that is fairly level, dry, and clear of anything solid for two metres round.
        private static bool OpenGround(float x, float z, Terrain valley, Terrain pass, out Vector3 at)
        {
            for (int i = 0; i < 700; i++)
            {
                float reach = Mathf.Sqrt(i) * 0.9f, turn = i * 2.39996f;
                at = new Vector3(x + Mathf.Cos(turn) * reach, 0f, z + Mathf.Sin(turn) * reach);
                at.y = Land(at, valley, pass);
                if (at.y < -1f) continue;
                float rough = 0f;
                for (int k = 0; k < 6; k++)
                    rough = Mathf.Max(rough, Mathf.Abs(Land(at + Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward * 2f, valley, pass) - at.y));
                if (rough > 0.7f) continue;
                Vector3 up = Vector3.up * 2.6f;
                if (Physics.OverlapSphere(at + up, 2f, ~0, QueryTriggerInteraction.Ignore).Length > 0) continue;
                if (Physics.OverlapSphere(at, 1.6f, ~0, QueryTriggerInteraction.Collide).Any(c => !(c is TerrainCollider))) continue;
                return true;
            }
            at = default;
            return false;
        }
    }
}
