using System;
using System.IO;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using Game.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor
{
    /// <summary>
    /// Builds a weapon's assets from a model and an archetype: the <see cref="WeaponSO"/>, its <c>_Visual</c> (Drawn + Sheathed) and
    /// <c>_World</c> prefabs, wired together. Used by <see cref="WeaponCreatorWindow"/> and by MCP <c>execute_code</c>. The icon is the
    /// caller's: <see cref="ItemIconGenerator"/> or <c>ItemIconRenderer.Render</c>. Frame: Prefabs/Items/Weapons/CLAUDE.md.
    /// </summary>
    public static class WeaponAssetBuilder
    {
        private const string TAG = "[WeaponCreator]";
        private const string ARCHETYPE_PREFIX = "Archetype_";
        private const string INTERACTABLE_LAYER = "Interactable";

        /// <summary>What a weapon is built from. Grip and axes are in the model's local space.</summary>
        public struct Request
        {
            public string weaponName;
            /// <summary>Name of the files, when it isn't the weapon's ("ButchersKnife" for "Butcher's Knife"). Null = the weapon's name.</summary>
            public string assetName;
            public GameObject model;
            public WeaponArchetypeSO archetype;
            public Vector3 grip;
            public SignedAxis blade;
            public SignedAxis edge;
            /// <summary>Hit box in the normalized frame (the part that strikes). Null = the whole model.</summary>
            public Bounds? hitbox;
        }

        /// <summary>Why <paramref name="request"/> can't be built, or null.</summary>
        public static string Validate(in Request request)
        {
            if (string.IsNullOrWhiteSpace(request.weaponName)) return "Please enter a weapon name.";
            if (string.IsNullOrEmpty(SafeName(request))) return "Weapon name contains no valid filename characters.";
            if (request.model == null) return "Please select a base model.";
            if (request.archetype == null) return "Please select a weapon archetype.";
            if (!WeaponGripMath.AreValid(request.blade, request.edge)) return "Blade Axis and Edge Axis must lie on different axes.";
            // The prefabs have fixed paths: a second weapon of the same name would take over the first one's.
            string prefix = $"{PrefabFolder(request)}/{SafeName(request)}";
            foreach (string path in new[] { AssetPath(request), $"{prefix}_Visual.prefab", $"{prefix}_World.prefab" })
                if (File.Exists(path)) return $"'{path}' already exists: choose another name.";
            return null;
        }

        /// <summary>
        /// Saves <paramref name="draft"/> (an instance that is not an asset yet, its own fields already set) and its two prefabs.
        /// Throws on an invalid request, before anything is written; if a prefab can't be made, what was written is removed and
        /// <paramref name="draft"/> is destroyed with it.
        /// </summary>
        public static WeaponSO Build(WeaponSO draft, in Request request)
        {
            string error = Validate(request);
            if (draft == null) error = "No weapon type selected.";
            else if (EditorUtility.IsPersistent(draft)) error = $"'{draft.name}' is already an asset.";
            if (error != null) throw new ArgumentException(error);

            string weaponName = request.weaponName.Trim();
            string safeName = SafeName(request);
            string assetPath = AssetPath(request);
            string prefabsPath = PrefabFolder(request);
            string visualPath = $"{prefabsPath}/{safeName}_Visual.prefab", worldPath = $"{prefabsPath}/{safeName}_World.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            Directory.CreateDirectory(prefabsPath);
            AssetDatabase.Refresh();

            draft.itemName = weaponName;
            // comboSteps (0) and animatorOverrideController (null) default to "inherit from archetype"; what the caller set stays.
            draft.archetype = request.archetype;
            AssetDatabase.CreateAsset(draft, assetPath);
            try
            {
                draft.equipVisualPrefab = SaveVisual(request, weaponName, visualPath);
                draft.worldItemPrefab = SaveWorld(request, weaponName, draft, worldPath);
                if (draft.equipVisualPrefab == null || draft.worldItemPrefab == null)
                    throw new InvalidOperationException($"the prefabs of '{weaponName}' could not be saved in {prefabsPath}");
            }
            catch
            {
                foreach (string path in new[] { visualPath, worldPath, assetPath })
                    if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                throw;
            }
            EditorUtility.SetDirty(draft);
            AssetDatabase.SaveAssets();
            return draft;
        }

        // Drawn + Sheathed. No Rigidbody: WeaponHitbox sweeps with physics queries, not trigger callbacks.
        private static GameObject SaveVisual(in Request request, string weaponName, string path)
        {
            var root = new GameObject($"{weaponName}_Visual");
            try
            {
                GameObject drawn = AddModel("Drawn", root.transform, request);
                AddModel("Sheathed", root.transform, request);

                // Shape definition for WeaponHitbox sweeps: fitted, then disabled (never a physics participant).
                var shape = drawn.AddComponent<BoxCollider>();
                shape.isTrigger = true;
                drawn.AddComponent<WeaponHitbox>();
                if (request.hitbox.HasValue)
                {
                    shape.center = request.hitbox.Value.center;
                    shape.size = request.hitbox.Value.size;
                }
                else WeaponModelUtility.FitBoxToRenderers(shape);
                shape.enabled = false;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Drawn / Sheathed stay at identity in the saved prefab: the archetype poses are applied at runtime.
        private static GameObject AddModel(string name, Transform root, in Request request)
        {
            var parent = new GameObject(name);
            parent.transform.SetParent(root);
            GameObject mesh = Object.Instantiate(request.model, parent.transform);
            mesh.name = "Mesh";
            WeaponModelUtility.StripForEquip(mesh);
            WeaponModelUtility.Normalize(mesh.transform, request.grip, request.blade, request.edge);
            return parent;
        }

        // The droppable / pickup prefab. Its model keeps the art-pack orientation: only physics and LODs are stripped.
        private static GameObject SaveWorld(in Request request, string weaponName, ItemSO item, string path)
        {
            var root = new GameObject($"{weaponName}_World");
            try
            {
                int layer = LayerMask.NameToLayer(INTERACTABLE_LAYER);
                if (layer >= 0) root.layer = layer;
                else GameLog.Warn(TAG, $"'{INTERACTABLE_LAYER}' layer not found: world prefab left on the Default layer.");

                root.AddComponent<ItemPickup>().Configure(item);
                root.AddComponent<Rigidbody>();

                GameObject model = Object.Instantiate(request.model, root.transform);
                model.name = "Model";
                WeaponModelUtility.StripForEquip(model);

                var box = root.AddComponent<BoxCollider>();
                if (WeaponModelUtility.TryGetRendererBounds(model.transform, root.transform, out Bounds bounds))
                {
                    box.center = bounds.center;
                    box.size = bounds.size;
                }
                else GameLog.Warn(TAG, $"'{request.model.name}' has no renderers: world collider left at default size.");

                root.AddComponent<InteractionHighlight>();
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Archetype_OneHandedAxe -> OneHandedAxe
        private static string FamilyFolder(WeaponArchetypeSO archetype)
        {
            string name = archetype.name;
            if (name.StartsWith(ARCHETYPE_PREFIX) && name.Length > ARCHETYPE_PREFIX.Length)
                name = name.Substring(ARCHETYPE_PREFIX.Length);
            return SanitizeFileName(name);
        }

        private static string AssetPath(in Request request) =>
            $"Assets/_Game/Data/Items/Weapons/{FamilyFolder(request.archetype)}/Weapon_{SafeName(request)}.asset";

        private static string PrefabFolder(in Request request) =>
            $"Assets/_Game/Prefabs/Items/Weapons/{FamilyFolder(request.archetype)}/{SafeName(request)}";

        private static string SafeName(in Request request) =>
            SanitizeFileName(string.IsNullOrWhiteSpace(request.assetName) ? request.weaponName : request.assetName);

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }
    }
}
