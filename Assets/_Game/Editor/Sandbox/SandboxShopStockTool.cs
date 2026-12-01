using System.Collections.Generic;
using Game.Core;
using Game.DevTools;
using Game.Inventory;
using Game.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    /// <summary>
    /// <c>Tools/Sandbox/Restock Merchant</c>: sets the Sandbox merchant's stock to the whole item catalog
    /// (<see cref="SandboxShopStock"/>: no gold, quest items or keys) through <see cref="NpcShopEditor.SetStock"/>.
    /// Rerun it after adding items to the catalog. Opens Sandbox.unity when it isn't loaded and closes it afterwards.
    /// </summary>
    public static class SandboxShopStockTool
    {
        private const string TAG = "[Sandbox]";
        private const string ScenePath = "Assets/_Game/Scenes/Sandbox.unity";
        private const string MerchantPath = "Assets/_Game/Data/NPCs/SandboxMerchant/NPC_SandboxMerchant.asset";
        private const string CatalogPath = "Assets/_Game/Data/Items/ItemCatalog.asset";
        private const string ArrowPath = "Assets/_Game/Data/Items/Item_Arrow.asset";
        private const string LockpickPath = "Assets/_Game/Data/Items/Item_Lockpick.asset";
        private const int ArrowCount = 50;
        private const int LockpickCount = 20;

        [MenuItem("Tools/Sandbox/Restock Merchant")]
        public static void RestockMenu() => GameLog.Info(TAG, Restock());

        /// <summary>Restocks the merchant; returns a report (also used through MCP execute_code).</summary>
        public static string Restock()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play mode first.";

            var merchant = AssetDatabase.LoadAssetAtPath<NPCEntity>(MerchantPath);
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogSO>(CatalogPath);
            if (merchant == null || catalog == null) return $"Missing {MerchantPath} or {CatalogPath}.";

            var overrides = new Dictionary<ItemSO, int>();
            AddOverride(overrides, ArrowPath, ArrowCount);
            AddOverride(overrides, LockpickPath, LockpickCount);
            List<StartingItem> wanted = SandboxShopStock.Build(catalog.Items, overrides);

            // Open the scene when it isn't loaded; put it back the way it was afterwards (removed, or unloaded).
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasInHierarchy = scene.IsValid();
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            int changed = 0, unchanged = 0, removed = 0;
            string error = null;
            try
            {
                var keep = new HashSet<ItemSO>();
                foreach (StartingItem entry in wanted)
                {
                    keep.Add(entry.item);
                    StockChangeResult result = NpcShopEditor.SetStock(merchant, entry.item, entry.count);
                    if (!result.Success) { error = result.Message; break; }
                    if (result.Modified) changed++;
                    else unchanged++;
                }

                // Items no longer sold (reclassified as quest item / key, or gone from the catalog) leave the stock.
                if (error == null)
                {
                    foreach (ItemSO stale in CurrentStock(merchant))
                    {
                        if (stale != null && keep.Contains(stale)) continue;
                        StockChangeResult result = stale != null
                            ? NpcShopEditor.SetStock(merchant, stale, 0)
                            : null;
                        if (result == null) { error = "The stock has a missing item entry: remove it by hand."; break; }
                        if (!result.Success) { error = result.Message; break; }
                        keep.Add(stale); // SetStock removed every duplicate entry already
                        removed++;
                    }
                }
            }
            finally
            {
                // A scene left dirty by a failed save keeps the change: leave it open so it isn't thrown away.
                if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, !wasInHierarchy);
            }

            return error != null
                ? $"Restock stopped after {changed} changes and {removed} removals: {error}"
                : $"Merchant restocked: {changed} changed, {unchanged} unchanged, {removed} removed.";
        }

        private static void AddOverride(Dictionary<ItemSO, int> overrides, string path, int count)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemSO>(path);
            if (item != null) overrides[item] = count;
            else GameLog.Warn(TAG, $"{path} not found — it is stocked at the default count if still in the catalog");
        }

        // The merchant's authored stock items (the single scene instance NpcShopEditor edits).
        private static List<ItemSO> CurrentStock(NPCEntity merchant)
        {
            var items = new List<ItemSO>();
            List<InventorySystem> instances = NpcShopEditor.FindInstances(merchant);
            if (instances.Count != 1) return items;
            SerializedProperty list = new SerializedObject(instances[0]).FindProperty("_startingItems");
            if (list == null) return items;
            for (int i = 0; i < list.arraySize; i++)
                items.Add(list.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(StartingItem.item)).objectReferenceValue as ItemSO);
            return items;
        }
    }
}
