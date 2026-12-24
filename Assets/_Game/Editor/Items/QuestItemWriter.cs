using System;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Makes a quest item (<c>Data/Items/Quest/Item_&lt;Name&gt;.asset</c>): never sold, dropped or put away, so it needs no world prefab of its own.
    /// Its icon is a render of a model (<see cref="ItemIconRenderer"/>), free, a stand-in until a painted one replaces the PNG. An item that has an
    /// icon keeps it. MCP: <c>Game.Editor.QuestItemWriter.Write("Crutches", "A Pair of Crutches", "...", modelPath, new Vector3(0, 20, 25));</c>
    /// </summary>
    public static class QuestItemWriter
    {
        private const string FOLDER = "Assets/_Game/Data/Items/Quest";

        /// <param name="world">Only for an item that lies somewhere in the world (<see cref="ItemSO.worldItemPrefab"/>).</param>
        public static ItemSO Write(string name, string displayName, string description, string modelPath, Vector3 iconEuler, GameObject world = null)
        {
            string path = $"{FOLDER}/Item_{name}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemSO>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemSO>();
                AssetDatabase.CreateAsset(item, path);
            }
            item.itemName = displayName;
            item.description = description;
            item.maxStacks = 1;
            var so = new SerializedObject(item);
            so.FindProperty("isQuestItem").boolValue = true;
            SerializedProperty id = so.FindProperty("itemId");
            if (string.IsNullOrEmpty(id.stringValue)) id.stringValue = Guid.NewGuid().ToString("N");
            so.ApplyModifiedPropertiesWithoutUndo();
            if (item.icon == null)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null) throw new ArgumentException($"no model at {modelPath}");
                item.worldItemPrefab = model;
                ItemIconRenderer.Render(path, iconEuler);   // a first render can come out flat grey while the shaders compile
                string result = ItemIconRenderer.Render(path, iconEuler);
                if (!result.StartsWith("OK")) throw new InvalidOperationException(result);
            }
            item.worldItemPrefab = world;
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
            return item;
        }

        /// <summary>
        /// A quest item that lies in the world: <c>Prefabs/Items/Item_&lt;Name&gt;.prefab</c> around a model (a child named <c>Model</c>), with what every
        /// pickup needs (<c>Prefabs/Items/CLAUDE.md</c>), then the item itself with its icon. The body is kinematic: it stays where the scene puts it.
        /// On the scene instance add a <c>SaveableObject</c>, or a load brings it back.
        /// </summary>
        /// <param name="reach">Least size of the box the player aims at, so a thin thing can be picked up.</param>
        public static GameObject WritePickup(string name, string displayName, string description, string modelPath, Vector3 iconEuler, float reach = 0.3f)
        {
            ItemSO item = Write(name, displayName, description, modelPath, iconEuler);
            string path = $"Assets/_Game/Prefabs/Items/Item_{name}.prefab";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject($"Item_{name}") { layer = LayerMask.NameToLayer("Interactable") };
            try
            {
                var child = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                child.name = "Model";
                Bounds bounds = default;
                bool first = true;
                foreach (Renderer r in child.GetComponentsInChildren<Renderer>())
                {
                    if (first) bounds = r.bounds;
                    else bounds.Encapsulate(r.bounds);
                    first = false;
                }
                var body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var box = root.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = Vector3.Max(bounds.size, Vector3.one * reach);
                root.AddComponent<ItemPickup>().Configure(item);
                root.AddComponent<Game.World.InteractionHighlight>();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                item.worldItemPrefab = prefab;
                EditorUtility.SetDirty(item);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
