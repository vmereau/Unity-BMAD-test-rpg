using UnityEditor;
using UnityEngine;
using Game.NPC;
using Game.Inventory;
using Game.World;

namespace Game.Editor
{
    /// <summary>
    /// Places a scene-authored loose pickup (an <c>Item_*</c> world prefab instance) resting on whatever solid surface
    /// is under a point: a ray cast straight down from <c>(x, yTop, z)</c> (layer Default only, triggers
    /// ignored, so beds, containers, NPCs and the player are passed through) finds the surface, and the item's box
    /// collider bottom is set 3 mm above it. Adds the <see cref="SaveableObject"/> every authored pickup needs (its
    /// scene <c>_saveId</c> is filled by <c>Tools/Save/Validate Save IDs</c>) and an optional <see cref="Ownership"/>.
    /// Used for the camp trade goods (spec-camp-trade-goods); MCP-callable.
    /// </summary>
    public static class ItemPlacementUtility
    {
        private const float MAX_SLOPE = 25f;
        private static readonly int SurfaceMask = LayerMask.GetMask("Default");

        /// <summary>
        /// Instantiates <paramref name="prefabPath"/> under <paramref name="parent"/> and drops it onto the surface under
        /// (x, z), searching down from <paramref name="yTop"/> (keep it under any roof or shelf above the target).
        /// Returns "OK name y" or "WARN/FAILED name reason" (a steep surface or a box overlapping a wall is a WARN, the
        /// object is kept for a look).
        /// </summary>
        public static string PlacePickup(string prefabPath, Transform parent, string name, float x, float z, float yTop,
            float yaw, NPCEntity owner)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || !prefab.TryGetComponent(out ItemPickup _))
                return $"FAILED {name}: '{prefabPath}' is not an item world prefab.";

            Physics.SyncTransforms();
            if (!Physics.Raycast(new Vector3(x, yTop, z), Vector3.down, out RaycastHit hit, 6f, SurfaceMask,
                    QueryTriggerInteraction.Ignore))
                return $"FAILED {name}: no surface under ({x}, {yTop}, {z}).";

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            Undo.RegisterCreatedObjectUndo(go, "Place pickup");
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var box = go.GetComponent<BoxCollider>();
            float bottom = box != null ? box.center.y - box.size.y * 0.5f : 0f;
            go.transform.position = new Vector3(x, hit.point.y - bottom + 0.003f, z);

            if (!go.TryGetComponent(out SaveableObject _)) go.AddComponent<SaveableObject>();
            if (owner != null)
            {
                var ownership = GetOrAdd<Ownership>(go);
                var so = new SerializedObject(ownership);
                so.FindProperty("_owner").objectReferenceValue = owner;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string status = "OK";
            string note = $"on {hit.collider.name} y {hit.point.y:F2}";
            if (Vector3.Angle(hit.normal, Vector3.up) > MAX_SLOPE)
            {
                status = "WARN";
                note += $", slope {Vector3.Angle(hit.normal, Vector3.up):F0}°";
            }
            if (box != null)
            {
                Physics.SyncTransforms();
                Vector3 centre = go.transform.TransformPoint(box.center) + Vector3.up * 0.01f;
                Collider[] overlaps = Physics.OverlapBox(centre, box.size * 0.45f, go.transform.rotation, SurfaceMask,
                    QueryTriggerInteraction.Ignore);
                foreach (Collider c in overlaps)
                {
                    if (c == hit.collider || c.transform.IsChildOf(go.transform)) continue;
                    status = "WARN";
                    note += $", overlaps {c.name}";
                }
            }
            return $"{status} {name} {note}";
        }

        private const string BASE_CONTAINER = "Assets/_Game/Prefabs/World/Containers/Base_Container.prefab";
        private const string KILLED_FACTS = "Assets/_Game/Data/Enemies/StartingTown/Generic";

        /// <summary>
        /// Places a small owned container the <c>HobbsBox</c> way: a <c>Base_Container</c> instance with its chest
        /// <c>Visual</c> off and the kit prop <paramref name="modelPath"/> as child <c>BoxModel</c> (centred, bottom on the
        /// root), a root box collider fitted to it, resting on the surface under (x, z). Adds <see cref="Ownership"/>
        /// (owner), <see cref="InteractionHighlight"/> (its renderers), <see cref="SaveableObject"/> and a
        /// <see cref="PersistentID"/> with a new <c>KilledFact_&lt;name&gt;</c> (the owned-container save key), unlocked,
        /// name tag <paramref name="nameTag"/>, and fills <c>InventorySystem._startingItems</c>.
        /// </summary>
        public static string PlaceOwnedBox(Transform parent, string name, string nameTag, string modelPath, float x, float z,
            float yTop, float yaw, NPCEntity owner, (ItemSO item, int count)[] contents)
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BASE_CONTAINER);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (basePrefab == null || model == null) return $"FAILED {name}: base container or model missing.";
            string factPath = $"{KILLED_FACTS}/KilledFact_{name}.asset";
            if (System.IO.File.Exists(factPath)) return $"FAILED {name}: '{factPath}' already exists.";

            Physics.SyncTransforms();
            if (!Physics.Raycast(new Vector3(x, yTop, z), Vector3.down, out RaycastHit hit, 6f, SurfaceMask,
                    QueryTriggerInteraction.Ignore))
                return $"FAILED {name}: no surface under ({x}, {yTop}, {z}).";

            var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, parent);
            go.name = name;
            Undo.RegisterCreatedObjectUndo(go, "Place owned box");
            go.transform.SetPositionAndRotation(new Vector3(x, hit.point.y + 0.002f, z), Quaternion.Euler(0f, yaw, 0f));
            Transform visual = go.transform.Find("Visual");
            if (visual != null) visual.gameObject.SetActive(false);

            var boxModel = (GameObject)PrefabUtility.InstantiatePrefab(model, go.transform);
            boxModel.name = "BoxModel";
            boxModel.transform.localRotation = Quaternion.identity;
            boxModel.transform.localPosition = Vector3.zero;
            SetLayerRecursively(boxModel, go.layer);
            WeaponModelUtility.TryGetRendererBounds(boxModel.transform, go.transform, out Bounds b);
            boxModel.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            WeaponModelUtility.TryGetRendererBounds(boxModel.transform, go.transform, out b);

            var collider = GetOrAdd<BoxCollider>(go);
            collider.center = b.center;
            collider.size = b.size;

            var interactable = new SerializedObject(go.GetComponent<ContainerInteractable>());
            interactable.FindProperty("_interactPrompt").stringValue = "Open";
            interactable.FindProperty("_nameTag").stringValue = nameTag;
            interactable.ApplyModifiedPropertiesWithoutUndo();

            var lockable = go.GetComponent<Lockable>();
            if (lockable != null)
            {
                var lso = new SerializedObject(lockable);
                lso.FindProperty("_isLocked").boolValue = false;
                lso.ApplyModifiedPropertiesWithoutUndo();
            }

            var inventory = new SerializedObject(go.GetComponent<InventorySystem>());
            SerializedProperty start = inventory.FindProperty("_startingItems");
            start.arraySize = contents.Length;
            for (int i = 0; i < contents.Length; i++)
            {
                SerializedProperty e = start.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = contents[i].item;
                e.FindPropertyRelative("count").intValue = contents[i].count;
            }
            inventory.ApplyModifiedPropertiesWithoutUndo();

            var ownership = GetOrAdd<Ownership>(go);
            var oso = new SerializedObject(ownership);
            oso.FindProperty("_owner").objectReferenceValue = owner;
            oso.ApplyModifiedPropertiesWithoutUndo();

            var highlight = GetOrAdd<InteractionHighlight>(go);
            var hso = new SerializedObject(highlight);
            SerializedProperty targets = hso.FindProperty("_targets");
            Renderer[] renderers = boxModel.GetComponentsInChildren<Renderer>();
            targets.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) targets.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            hso.ApplyModifiedPropertiesWithoutUndo();

            if (!go.TryGetComponent(out SaveableObject _)) go.AddComponent<SaveableObject>();

            var fact = ScriptableObject.CreateInstance<Game.Core.KilledFact>().Init("StartingTown_Container_" + name);
            AssetDatabase.CreateAsset(fact, factPath);
            var persistent = GetOrAdd<PersistentID>(go);
            var pso = new SerializedObject(persistent);
            pso.FindProperty("_killedFact").objectReferenceValue = fact;
            pso.ApplyModifiedPropertiesWithoutUndo();

            string status = "OK", note = $"on {hit.collider.name} y {hit.point.y:F2}";
            Physics.SyncTransforms();
            foreach (Collider c in Physics.OverlapBox(go.transform.TransformPoint(collider.center) + Vector3.up * 0.02f,
                         collider.size * 0.45f, go.transform.rotation, SurfaceMask, QueryTriggerInteraction.Ignore))
            {
                if (c == hit.collider || c.transform.IsChildOf(go.transform)) continue;
                status = "WARN";
                note += $", overlaps {c.name}";
            }
            return $"{status} {name} {note}";
        }

        // GetComponent returns Unity's fake null in the editor, so `??` can't be used to add a missing component.
        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
