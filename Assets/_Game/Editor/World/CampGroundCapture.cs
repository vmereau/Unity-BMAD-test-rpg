using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor.World
{
    /// <summary>
    /// Edit-mode captures of the camp ground views G1–G6 (<c>Art/Environment/Camp/GROUND_CONCEPTS.md</c>), with the light the
    /// reference captures were taken in: a temporary noon sun and trilight ambient, NPCs hidden. Nothing in the scene changes.
    /// </summary>
    public static class CampGroundCapture
    {
        public const int WIDTH = 1920, HEIGHT = 1080;

        /// <summary>The six views: camera position, look-at point, field of view.</summary>
        public static readonly Dictionary<string, (Vector3 pos, Vector3 target, float fov)> Views =
            new Dictionary<string, (Vector3, Vector3, float)>
            {
                { "G1", (new Vector3(11f, 1.8f, 36.5f), new Vector3(0f, 0.8f, 42f), 60f) },
                { "G2", (new Vector3(0.6f, 1.75f, 44.6f), new Vector3(7f, 0.3f, 33f), 60f) },
                { "G3", (new Vector3(-6f, 24f, 22f), new Vector3(12f, 0f, 50f), 50f) },
                { "G4", (new Vector3(22f, 1.8f, 63f), new Vector3(6f, 0.3f, 59f), 60f) },
                { "G5", (new Vector3(31f, 2.4f, 61f), new Vector3(24.5f, 1.0f, 58.5f), 60f) },
                { "G6", (new Vector3(40f, 20f, 80f), new Vector3(14f, 0f, 52f), 50f) },
            };

        /// <summary>Renders each named shot to <c>{folder}/{name}.png</c>. A shot is a view id or a custom pose.</summary>
        public static void Capture(string folder, IEnumerable<(string name, Vector3 pos, Vector3 target, float fov)> shots)
        {
            Directory.CreateDirectory(folder);
            var hidden = new List<Renderer>();
            GameObject npcs = GameObject.Find("NPCs");
            if (npcs != null)
            {
                foreach (Renderer r in npcs.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled) continue;
                    r.enabled = false;
                    hidden.Add(r);
                }
            }

            AmbientMode mode = RenderSettings.ambientMode;
            Color sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
            var sunObject = new GameObject("TmpCaptureSun") { hideFlags = HideFlags.DontSave };
            var camObject = new GameObject("TmpCaptureCam") { hideFlags = HideFlags.DontSave };
            var rt = new RenderTexture(WIDTH, HEIGHT, 24) { antiAliasing = 8 };
            var tex = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGB24, false);
            // A shader variant not compiled yet is skipped by Camera.Render (objects vanish, their shadows stay): compile
            // what the shots need before drawing them.
            bool async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Light sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.6f;
                sun.color = new Color(1f, 0.95f, 0.88f);
                sun.shadows = LightShadows.Soft;
                sunObject.transform.rotation = Quaternion.Euler(42f, 135f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.68f);
                RenderSettings.ambientEquatorColor = new Color(0.45f, 0.46f, 0.45f);
                RenderSettings.ambientGroundColor = new Color(0.25f, 0.23f, 0.2f);

                Camera cam = camObject.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.62f, 0.66f, 0.7f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 1500f;
                cam.targetTexture = rt;
                foreach ((string name, Vector3 pos, Vector3 target, float fov) in shots)
                {
                    camObject.transform.position = pos;
                    camObject.transform.LookAt(target);
                    cam.fieldOfView = fov;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, WIDTH, HEIGHT), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
                }
                cam.targetTexture = null;
            }
            finally
            {
                UnityEditor.ShaderUtil.allowAsyncCompilation = async;
                foreach (Renderer r in hidden) r.enabled = true;
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
                Object.DestroyImmediate(camObject);
                Object.DestroyImmediate(sunObject);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Renders the named views (G1–G6) as <c>{id}{suffix}.png</c>.</summary>
        public static void CaptureViews(string folder, string suffix, params string[] ids)
        {
            var shots = new List<(string, Vector3, Vector3, float)>();
            foreach (string id in ids)
            {
                (Vector3 pos, Vector3 target, float fov) v = Views[id];
                shots.Add((id + suffix, v.pos, v.target, v.fov));
            }
            Capture(folder, shots);
        }
    }
}
