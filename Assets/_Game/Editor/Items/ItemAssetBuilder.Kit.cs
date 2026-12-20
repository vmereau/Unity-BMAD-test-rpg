using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Game.Editor.Save;
using Game.Inventory;
using Game.World;

namespace Game.Editor
{
    /// <summary>Values for one generic item built from an existing kit prop prefab (see <see cref="ItemAssetBuilder.BuildFromKitPrefab"/>).</summary>
    public class KitItemBuildRequest
    {
        /// <summary>Kit prefab under Assets/ whose LOD0 meshes become the item model. Never moved or edited.</summary>
        public string SourcePrefab;
        /// <summary>PascalCase asset name (e.g. "WoodenBowl") — used for every generated file name.</summary>
        public string Name;
        public string DisplayName;
        public string Description;
        public int MaxStacks = 1;
        public int BuyValue = 1;
        public int SellValue = 1;
        /// <summary>Largest dimension of the world model in metres; 0 keeps the kit's own (real-world) scale.</summary>
        public float TargetSize;
        /// <summary>Rotation of the copied model under the item root (a kit prop lying on its side, a wrong up axis).</summary>
        public Vector3 ModelEuler;
        public bool IsTradeGood = true;
    }

    public static partial class ItemAssetBuilder
    {
        /// <summary>
        /// Builds a generic pickable item from a kit prop prefab: the ItemSO and a world prefab whose <c>Model</c> child
        /// holds copies of the prop's LOD0 mesh renderers (kit mesh + materials referenced in place, no LOD group, no kit
        /// collider, no lights or particles). Nothing is moved: the kit stays where it is. The icon is not made here —
        /// run <see cref="ItemIconRenderer"/> afterwards. Rolls back every created asset on failure.
        /// </summary>
        public static ItemBuildResult BuildFromKitPrefab(KitItemBuildRequest request)
        {
            var result = new ItemBuildResult();
            string error = ValidateKit(request, out GameObject source, out List<Renderer> renderers);
            if (error != null)
            {
                result.Error = error;
                Game.Core.GameLog.Error(TAG, error);
                return result;
            }

            string name = request.Name;
            result.ModelFolder = request.SourcePrefab;
            result.ItemPath = $"{ITEMS_PATH}/Item_{name}.asset";
            result.PrefabPath = $"{PREFABS_PATH}/Item_{name}.prefab";
            result.IconMissing = true;
            if (request.SellValue > request.BuyValue)
                Warn(result, $"SellValue ({request.SellValue}) > BuyValue ({request.BuyValue}) — buy/sell loop at traders.");

            var created = new List<string>();
            try
            {
                var item = ScriptableObject.CreateInstance<ItemSO>();
                item.itemId = Guid.NewGuid().ToString("N");
                item.itemName = request.DisplayName;
                item.description = request.Description;
                item.maxStacks = request.MaxStacks;
                item.buyValue = request.BuyValue;
                item.sellValue = request.SellValue;
                item.isTradeGood = request.IsTradeGood;
                AssetDatabase.CreateAsset(item, result.ItemPath);
                created.Add(result.ItemPath);

                GameObject prefab = CreateKitWorldPrefab(result.PrefabPath, source, renderers, item, request, result);
                created.Add(result.PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("World prefab could not be saved.");
                item.worldItemPrefab = prefab;
                EditorUtility.SetDirty(item);
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                Rollback(new List<(string from, string to)>(), created);
                result.Error = $"{ex.Message} — all created assets were rolled back.";
                Game.Core.GameLog.Error(TAG, result.Error);
                return result;
            }

            ItemCatalogAutoSync.SyncItemCatalog();
            result.Success = true;
            Game.Core.GameLog.Info(TAG, result.ToString());
            return result;
        }

        /// <summary>
        /// The renderers that make the visible model of a kit prop: its LODGroup's LOD0 renderers when it has one, else
        /// every mesh renderer. Particle, line and skinned renderers are left out.
        /// </summary>
        public static List<Renderer> SelectKitRenderers(GameObject prefab)
        {
            var list = new List<Renderer>();
            if (prefab == null) return list;
            if (prefab.TryGetComponent(out LODGroup group) && group.lodCount > 0)
            {
                foreach (Renderer r in group.GetLODs()[0].renderers)
                {
                    if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null && !list.Contains(r))
                        list.Add(r);
                }
                if (list.Count > 0) return list;
            }
            foreach (MeshRenderer r in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                    list.Add(r);
            }
            return list;
        }

        private static string ValidateKit(KitItemBuildRequest request, out GameObject source, out List<Renderer> renderers)
        {
            source = null;
            renderers = null;
            if (request == null) return "Request is null.";
            if (string.IsNullOrEmpty(request.Name) || !ValidName.IsMatch(request.Name))
                return $"Name '{request.Name}' must be PascalCase letters/digits (e.g. WoodenBowl).";
            if (string.IsNullOrWhiteSpace(request.DisplayName)) return "DisplayName is empty.";
            if (request.MaxStacks < 1) return "MaxStacks must be >= 1.";
            if (request.BuyValue < 0 || request.SellValue < 0) return "Buy/sell values must be >= 0.";
            if (request.TargetSize < 0f || float.IsInfinity(request.TargetSize) || float.IsNaN(request.TargetSize))
                return "TargetSize must be 0 (kit scale) or a finite value > 0.";

            source = string.IsNullOrEmpty(request.SourcePrefab) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(request.SourcePrefab);
            if (source == null) return $"Source prefab '{request.SourcePrefab}' not found.";
            renderers = SelectKitRenderers(source);
            if (renderers.Count == 0) return $"'{request.SourcePrefab}' has no mesh renderer to copy.";

            string name = request.Name;
            foreach (string target in new[]
                     {
                         $"{ICONS_PATH}/Item_{name}_Icon.png", $"{ITEMS_PATH}/Item_{name}.asset",
                         $"{PREFABS_PATH}/Item_{name}.prefab",
                     })
            {
                if (File.Exists(target))
                    return $"'{target}' already exists — choose another name or remove it first.";
            }
            return null;
        }

        private static GameObject CreateKitWorldPrefab(string path, GameObject source, List<Renderer> renderers, ItemSO item,
            KitItemBuildRequest request, ItemBuildResult result)
        {
            var root = new GameObject($"Item_{request.Name}");
            try
            {
                int interactable = LayerMask.NameToLayer("Interactable");
                if (interactable >= 0) root.layer = interactable;
                else Warn(result, "'Interactable' layer not found — prefab left on Default layer.");

                root.AddComponent<ItemPickup>().Configure(item);
                var body = root.AddComponent<Rigidbody>();
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                root.AddComponent<InteractionHighlight>();

                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                model.layer = root.layer;
                model.transform.localRotation = Quaternion.Euler(request.ModelEuler);

                // One child per kit renderer, at its pose relative to the kit root.
                Matrix4x4 toSource = source.transform.worldToLocalMatrix;
                int index = 0;
                foreach (Renderer r in renderers)
                {
                    Matrix4x4 m = toSource * r.transform.localToWorldMatrix;
                    var part = new GameObject(renderers.Count == 1 ? "Mesh" : $"Mesh_{index}");
                    part.layer = root.layer;
                    part.transform.SetParent(model.transform, false);
                    part.transform.localPosition = m.GetColumn(3);
                    part.transform.localRotation = m.rotation;
                    part.transform.localScale = m.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var mr = part.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = r.sharedMaterials;
                    index++;
                }

                if (WeaponModelUtility.TryGetRendererBounds(model.transform, root.transform, out Bounds raw))
                {
                    float largest = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));
                    if (request.TargetSize > 0f && largest > 0f)
                        model.transform.localScale *= request.TargetSize / largest;
                    WeaponModelUtility.TryGetRendererBounds(model.transform, root.transform, out Bounds scaled);
                    model.transform.localPosition -= scaled.center;
                }

                var box = root.AddComponent<BoxCollider>();
                if (WeaponModelUtility.TryGetRendererBounds(model.transform, root.transform, out Bounds fitted))
                {
                    box.center = fitted.center;
                    // Flat goods (plates, books) get a collider at least 2 cm thick so they rest and raycast reliably.
                    box.size = Vector3.Max(fitted.size, new Vector3(0.02f, 0.02f, 0.02f));
                }

                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
