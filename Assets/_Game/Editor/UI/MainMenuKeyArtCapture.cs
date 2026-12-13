using System.IO;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    /// <summary>
    /// Placeholder key art for the main menu (UX 29B; spec-death-main-menu-origin-sleep-loading-slate-and-bone): renders
    /// StartingTown from vista V6 "Tooth top" (<c>docs/World/Areas/area-001/spatial.json</c>), looking west over the camp
    /// toward the fort tower, into a 1920 × 1080 PNG imported as a Sprite. Core is opened with it and made the active scene
    /// while rendering (its sun, sky, ambient light and fog). A game-camera capture, not a painting: a Meshy repaint is a separate, approved step.
    /// MCP: <c>return Game.Editor.MainMenuKeyArtCapture.Capture();</c>
    /// </summary>
    public static class MainMenuKeyArtCapture
    {
        public const string KeyArtPath = "Assets/_Game/Art/UI/MainMenu/MainMenu_KeyArt.png";
        private const string CoreScene = "Assets/_Game/Scenes/Core.unity";
        private const string TownScene = "Assets/_Game/Scenes/StartingTown.unity";
        private const int Width = 1920, Height = 1080;

        // Vista V6 (x 140, z −85) looking at the camp square below the fort tower (x 0.8, z −31). The eye is 8 m above
        // the rock (not the 1.7 m of the vista), so the rock's own top stays under the frame.
        private static readonly Vector2 Eye = new(140f, -85f);
        private static readonly Vector2 Target = new(0.8f, -31f);
        private const float EyeForward = 0f, EyeHeight = 8f, TargetHeight = 6f, FieldOfView = 50f;

        [MenuItem("Tools/UI/Capture Main Menu Key Art")]
        private static void CaptureMenu() => GameLog.Info(TAG, Capture());

        private const string TAG = "[MainMenuKeyArtCapture]";

        /// <summary>Writes <see cref="KeyArtPath"/>. Returns the path or an "ERROR: …" string.</summary>
        public static string Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERROR: leave Play mode first";
            Scene active = SceneManager.GetActiveScene();
            Scene core = default, town = default;
            bool coreWasOpen = true, townWasOpen = true;
            Camera camera = null;
            RenderTexture rt = null, previous = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                core = OpenAdditive(CoreScene, out coreWasOpen);
                town = OpenAdditive(TownScene, out townWasOpen);
                SceneManager.SetActiveScene(core); // RenderSettings (sky, ambient, fog) come from the active scene
                Terrain terrain = FindTerrain(town);
                if (terrain == null) return "ERROR: no terrain in StartingTown";
                Vector2 eyeXZ = Eye + (Target - Eye).normalized * EyeForward;
                Vector3 eye = Ground(terrain, eyeXZ) + Vector3.up * EyeHeight;
                Vector3 target = Ground(terrain, Target) + Vector3.up * TargetHeight;

                var cameraObject = new GameObject("KeyArtCaptureCamera") { hideFlags = HideFlags.HideAndDontSave }; // leaves the scene clean
                camera = cameraObject.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
                camera.fieldOfView = FieldOfView;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 2000f;
                camera.cullingMask = ~LayerMask.GetMask("UI");
                rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = rt;
                camera.Render();

                RenderTexture.active = rt;
                texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                camera.targetTexture = null;

                Directory.CreateDirectory(Path.GetDirectoryName(KeyArtPath));
                File.WriteAllBytes(KeyArtPath, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(KeyArtPath, ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporter();
                return KeyArtPath;
            }
            finally
            {
                RenderTexture.active = previous;
                if (camera != null) Object.DestroyImmediate(camera.gameObject);
                if (rt != null) Object.DestroyImmediate(rt);
                if (texture != null) Object.DestroyImmediate(texture);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
                if (!townWasOpen && town.IsValid()) EditorSceneManager.CloseScene(town, true);
                if (!coreWasOpen && core.IsValid()) EditorSceneManager.CloseScene(core, true);
            }
        }

        private static Scene OpenAdditive(string path, out bool wasOpen)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            wasOpen = scene.IsValid() && scene.isLoaded;
            return wasOpen ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static Terrain FindTerrain(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var terrain = root.GetComponentInChildren<Terrain>(true);
                if (terrain != null) return terrain;
            }
            return null;
        }

        private static Vector3 Ground(Terrain terrain, Vector2 xz)
        {
            var p = new Vector3(xz.x, 0f, xz.y);
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        // Full-screen background: a single sprite, no mipmaps, kept at 2048 so 1920 is not downscaled.
        private static void ConfigureImporter()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(KeyArtPath);
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
    }
}
