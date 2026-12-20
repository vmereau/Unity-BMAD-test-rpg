using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Game.Core;
using Game.Inventory;

namespace Game.Editor
{
    /// <summary>
    /// Renders an item icon from the item's 3D world prefab, in the house icon style: 1024² on the flat mid-gray
    /// (124) every icon uses, three-quarter view from the upper left, warm key light from the upper left with a cool
    /// fill and a rim, the object filling about 80 % of the frame. Writes <c>Art/UI/Items/Item_&lt;Name&gt;_Icon.png</c>
    /// (imported as the other icons: Sprite, no mipmaps, Clamp, max 256) and assigns it to the item.
    /// No image generation: a free, repeatable render of the in-game model.
    /// Menu: <c>Tools/Items/Render Icon From Model</c> on the selected <see cref="ItemSO"/> assets;
    /// MCP: <c>ItemIconRenderer.Render(itemPath, pose)</c> / <see cref="RenderMany"/>.
    /// </summary>
    public static class ItemIconRenderer
    {
        private const string TAG = "[ItemIconRenderer]";
        private const string ICONS_PATH = "Assets/_Game/Art/UI/Items";
        private const int SIZE = 1024;
        private const float FILL = 0.8f;
        private static readonly Color32 Background = new(124, 124, 124, 255);

        /// <summary>Default object pose for the render: the camera looks from the front-left, above.</summary>
        public static readonly Vector3 DefaultObjectEuler = new(0f, 0f, 0f);
        private static readonly Vector3 CameraEuler = new(30f, 35f, 0f);

        [MenuItem("Tools/Items/Render Icon From Model")]
        private static void RenderSelected()
        {
            var sb = new StringBuilder();
            foreach (UnityEngine.Object o in Selection.objects)
            {
                if (o is ItemSO item)
                    sb.AppendLine(Render(AssetDatabase.GetAssetPath(item), DefaultObjectEuler));
            }
            GameLog.Info(TAG, sb.Length > 0 ? sb.ToString() : "Select one or more ItemSO assets first.");
        }

        [MenuItem("Tools/Items/Render Icon From Model", true)]
        private static bool RenderSelectedValidate()
        {
            foreach (UnityEngine.Object o in Selection.objects)
                if (o is ItemSO) return true;
            return false;
        }

        /// <summary>Renders several items with their own object poses (item asset path → euler). Returns one line each.</summary>
        public static string RenderMany(IDictionary<string, Vector3> itemPoses)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, Vector3> pair in itemPoses)
                sb.AppendLine(Render(pair.Key, pair.Value));
            return sb.ToString();
        }

        /// <summary>
        /// Renders the icon of the item at <paramref name="itemPath"/> from its <c>worldItemPrefab</c>, the object turned
        /// by <paramref name="objectEuler"/> (to lay a long item diagonally, tilt a flat one toward the camera).
        /// Overwrites the item's <c>Item_&lt;Name&gt;_Icon.png</c>. Returns "OK path" or "FAILED reason".
        /// </summary>
        public static string Render(string itemPath, Vector3 objectEuler)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemSO>(itemPath);
            if (item == null) return $"FAILED {itemPath}: no ItemSO there.";
            if (item.worldItemPrefab == null) return $"FAILED {itemPath}: no worldItemPrefab to render.";

            string iconPath = $"{ICONS_PATH}/{item.name}_Icon.png";
            byte[] png;
            try
            {
                png = RenderPng(item.worldItemPrefab, objectEuler);
            }
            catch (Exception ex)
            {
                GameLog.Error(TAG, $"{item.name}: {ex.Message}");
                return $"FAILED {itemPath}: {ex.Message}";
            }

            File.WriteAllBytes(iconPath, png);
            AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(iconPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = false;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            if (sprite == null) return $"FAILED {itemPath}: '{iconPath}' did not import as a Sprite.";
            item.icon = sprite;
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
            return $"OK {iconPath}";
        }

        private static byte[] RenderPng(GameObject prefab, Vector3 objectEuler)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            RenderTexture rt = null;
            Texture2D read = null;
            try
            {
                GameObject subject = UnityEngine.Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(subject, scene);
                subject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(objectEuler));
                foreach (var c in subject.GetComponentsInChildren<Collider>(true)) c.enabled = false;

                Bounds bounds = RendererBounds(subject);
                Quaternion camRot = Quaternion.Euler(CameraEuler);

                // Orthographic framing: fit the bounds' corners, seen along the camera axis, into FILL of the frame.
                Vector3 right = camRot * Vector3.right, up = camRot * Vector3.up, fwd = camRot * Vector3.forward;
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (Vector3 corner in Corners(subject))
                {
                    float x = Vector3.Dot(corner, right), y = Vector3.Dot(corner, up);
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                float half = Mathf.Max(maxX - minX, maxY - minY) * 0.5f / FILL;
                Vector3 centre = right * (minX + maxX) * 0.5f + up * (minY + maxY) * 0.5f
                                 + fwd * Vector3.Dot(bounds.center, fwd);
                float distance = bounds.extents.magnitude * 4f + 1f;

                var camGo = new GameObject("IconCamera");
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene;
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(half, 0.01f);
                cam.transform.SetPositionAndRotation(centre - fwd * distance, camRot);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = distance * 2f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Background;
                cam.allowHDR = false;
                cam.allowMSAA = true;

                // Camera-relative light directions: key from the upper left, fill from the right, rim from behind.
                AddLight(scene, "Key", camRot * Quaternion.Euler(35f, 40f, 0f), new Color(1f, 0.88f, 0.74f), 1.7f, true);
                AddLight(scene, "Fill", camRot * Quaternion.Euler(10f, -55f, 0f), new Color(0.72f, 0.78f, 0.9f), 0.5f, false);
                AddLight(scene, "Rim", camRot * Quaternion.Euler(30f, 165f, 0f), new Color(1f, 0.95f, 0.85f), 0.7f, false);

                rt = new RenderTexture(SIZE, SIZE, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 8,
                };
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                read = new Texture2D(SIZE, SIZE, TextureFormat.RGB24, false);
                read.ReadPixels(new Rect(0, 0, SIZE, SIZE), 0, 0);
                read.Apply();
                RenderTexture.active = previous;
                cam.targetTexture = null;
                return read.EncodeToPNG();
            }
            finally
            {
                if (read != null) UnityEngine.Object.DestroyImmediate(read);
                if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void AddLight(Scene scene, string name, Quaternion rotation, Color color, float intensity, bool shadows)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) throw new InvalidOperationException("the world prefab has no renderer.");
            return b;
        }

        // World-space corners of every renderer's local bounds (tighter than the world AABB for a turned object).
        private static IEnumerable<Vector3> Corners(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Bounds lb = r.localBounds;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    yield return m.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? lb.min.x : lb.max.x,
                        (i & 2) == 0 ? lb.min.y : lb.max.y,
                        (i & 4) == 0 ? lb.min.z : lb.max.z));
                }
            }
        }
    }
}
