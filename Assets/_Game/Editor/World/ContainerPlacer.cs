using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Editor.Save;
using Game.Inventory;
using Game.NPC;
using Game.Progression;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Puts a working chest in the open scene: the prefab, what it holds, its owner, its lock and its save identity, in one call.
    /// A chest nobody owns saves under a scene id (<c>SaveableObject._saveId</c>); an owned one has a <see cref="PersistentID"/>
    /// with a <see cref="KilledFact"/> of its own and <see cref="Ownership"/>, so opening it is a theft while the owner lives.
    /// Calling it again for the same name under the same parent updates that chest in place (its save id is kept).
    /// </summary>
    public static class ContainerPlacer
    {
        private const string TAG = "[ContainerPlacer]";
        private const string BEGINNER = "Assets/_Game/Data/Skills/Lockpicking/Skill_Begginer_Lockpicking.asset";
        private const string EXPERT = "Assets/_Game/Data/Skills/Lockpicking/Skill_Expert_Lockpicking.asset";
        private const string ITEMS = "Assets/_Game/Data/Items/";

        /// <summary>No lock, or a lock without a key anywhere: only that lockpicking skill opens it.</summary>
        public enum Lock
        {
            None,
            Beginner,
            Expert,
        }

        /// <summary>
        /// <paramref name="prefab"/>: a name of <c>Prefabs/World/Containers</c> (Container_WorkerBox_A…). Pose in the parent's
        /// frame, on the floor. <paramref name="items"/>: item asset names of <c>Data/Items</c> ("Item_Bread") and counts.
        /// <paramref name="ownedFactPath"/>: with an owner, the asset path of the chest's own KilledFact (made if missing,
        /// normally in the owner's <c>Data/NPCs/&lt;Name&gt;/Facts</c>). The scene is marked dirty, not saved.
        /// </summary>
        public static GameObject Place(Transform parent, string name, string prefab, Vector3 localPosition, float yaw,
            IReadOnlyList<(string item, int count)> items, Lock lockLevel = Lock.None, NPCEntity owner = null,
            string ownedFactPath = null, string nameTag = null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first: a chest placed in Play is lost.");
            if (parent == null || !parent.gameObject.scene.IsValid()) throw new ArgumentException("the parent must be in the scene");
            if (owner != null && string.IsNullOrEmpty(ownedFactPath)) throw new ArgumentException($"{name}: an owned chest needs a path for its KilledFact");
            string path = $"{InteriorKitBuilder.CONTAINER_FOLDER}{prefab}.prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new ArgumentException($"no container at {path}");
            var stock = new List<(ItemSO item, int count)>();
            foreach ((string item, int count) in items ?? Array.Empty<(string, int)>())
                stock.Add((LoadItem(item) ?? throw new ArgumentException($"no item called {item} in {ITEMS}"), Mathf.Max(1, count)));

            Transform existing = parent.Find(name);
            if (existing != null && PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) != asset)
                throw new InvalidOperationException($"{parent.name}/{name} exists and isn't a {prefab}; nothing changed.");
            GameObject chest = existing != null ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            chest.name = name;
            chest.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, yaw, 0f));
            GetOrAdd<NavMeshModifier>(chest).ignoreFromBuild = true; // a chest moved later must not leave a hole in the NavMesh

            Write(chest.GetComponent<InventorySystem>(), so =>
            {
                SerializedProperty list = so.FindProperty("_startingItems");
                list.arraySize = stock.Count;
                for (int i = 0; i < stock.Count; i++)
                {
                    SerializedProperty entry = list.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("item").objectReferenceValue = stock[i].item;
                    entry.FindPropertyRelative("count").intValue = stock[i].count;
                }
            });
            Write(chest.GetComponent<Lockable>(), so =>
            {
                so.FindProperty("_isLocked").boolValue = lockLevel != Lock.None;
                so.FindProperty("_keyItem").objectReferenceValue = null;
                so.FindProperty("_requiredSkill").objectReferenceValue = lockLevel == Lock.None ? null
                    : AssetDatabase.LoadAssetAtPath<SkillSO>(lockLevel == Lock.Beginner ? BEGINNER : EXPERT);
            });
            if (nameTag != null) Write(chest.GetComponent<ContainerInteractable>(), so => so.FindProperty("_nameTag").stringValue = nameTag);

            var saveable = GetOrAdd<SaveableObject>(chest);
            if (owner != null)
            {
                KilledFact fact = Fact(ownedFactPath, chest);
                Write(GetOrAdd<PersistentID>(chest), so => so.FindProperty("_killedFact").objectReferenceValue = fact);
                Write(GetOrAdd<Ownership>(chest), so => so.FindProperty("_owner").objectReferenceValue = owner);
                Write(saveable, so => so.FindProperty(SaveableObjectValidator.SAVE_ID_PROPERTY).stringValue = "");
            }
            else
            {
                if (chest.TryGetComponent(out Ownership ownership)) UnityEngine.Object.DestroyImmediate(ownership);
                if (chest.TryGetComponent(out PersistentID id)) UnityEngine.Object.DestroyImmediate(id);
                if (string.IsNullOrEmpty(saveable.SaveId)) SaveableObjectValidator.AssignNewId(saveable);
            }
            EditorSceneManager.MarkSceneDirty(chest.scene);
            GameLog.Info(TAG, $"{parent.name}/{name}: {prefab}, {stock.Count} item(s), lock {lockLevel}, owner {(owner != null ? owner.name : "none")}");
            return chest;
        }

        private const string SKIN = "KitSkin";

        /// <summary>
        /// Draws a chest that already stands in the scene (an instance of <c>Base_Container</c>) as one of the interior kit's, with
        /// its solid boxes and its lid. Only the look: the object, its save id, its facts, its lock and what it holds are not
        /// touched. What drew it before (<c>Visual</c>, or a model put beside it by hand) is switched off and a box collider fitted
        /// to that on the root is disabled, so deleting <c>KitSkin</c> and switching them on goes back. Done once.
        /// <paramref name="yaw"/>: from the old model's front to the kit's. False when nothing changed.
        /// </summary>
        internal static bool Reskin(Transform chest, string model, float yaw = 0f)
        {
            if (!chest.TryGetComponent(out ContainerInteractable _))
            {
                GameLog.Warn(TAG, $"{chest.name} is no container: it keeps its look.");
                return false;
            }
            if (chest.Find(SKIN) != null) return false;
            JObject part = InteriorKitBuilder.Part(model);
            foreach (Transform old in chest)
            {
                if (!old.gameObject.activeSelf || old.GetComponentInChildren<Renderer>(true) == null) continue;
                old.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
            }
            foreach (BoxCollider fitted in chest.GetComponents<BoxCollider>())
                if (!fitted.isTrigger) fitted.enabled = false;
            Transform skin = new GameObject(SKIN).transform;
            skin.SetParent(chest, false);
            skin.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Transform drawn = InteriorKitBuilder.AddModel(skin, model, part, chest.gameObject.layer);
            Transform lid = drawn.GetComponentsInChildren<Transform>(true).First(t => t.name.EndsWith(InteriorKitBuilder.LID));
            Write(GetOrAdd<ContainerLid>(chest.gameObject), so =>
            {
                so.FindProperty("_lid").objectReferenceValue = lid;
                so.FindProperty("_openAngle").floatValue = (float)part["lid_open"];
            });
            GetOrAdd<InteractionHighlight>(chest.gameObject);
            InteriorKitBuilder.Highlight(chest.gameObject, drawn);
            EditorSceneManager.MarkSceneDirty(chest.gameObject.scene);
            return true;
        }

        private static ItemSO LoadItem(string name) => AssetDatabase.FindAssets($"{name} t:ItemSO", new[] { ITEMS.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == name)
            .Select(AssetDatabase.LoadAssetAtPath<ItemSO>).FirstOrDefault();

        // Its guid is the save key: one fact per chest, never shared.
        private static KilledFact Fact(string path, GameObject chest)
        {
            var fact = AssetDatabase.LoadAssetAtPath<KilledFact>(path);
            if (fact == null)
            {
                InteriorKitBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path)!.Replace('\\', '/'));
                fact = ScriptableObject.CreateInstance<KilledFact>().Init($"{chest.scene.name}_Container_{chest.name}_{SaveableObjectValidator.NewSaveId().Substring(0, 8)}");
                AssetDatabase.CreateAsset(fact, path);
                AssetDatabase.SaveAssetIfDirty(fact);
            }
            PersistentID other = UnityEngine.Object.FindObjectsByType<PersistentID>(FindObjectsInactive.Include)
                .FirstOrDefault(p => p.KilledFact == fact && p.gameObject != chest);
            if (other != null) throw new InvalidOperationException($"{path} already belongs to {other.name}: give {chest.name} its own.");
            return fact;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

        private static void Write(Component component, Action<SerializedObject> edit)
        {
            var so = new SerializedObject(component);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
