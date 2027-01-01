using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Pictures of Area 1's mountains from the poses of NORDIC_MOUNTAINS_CONCEPTS.md, read back from the Game view in Play (Camera.Render in edit
    /// mode took the GPU down on the planted terrain). Enter Play, wait three seconds, call <see cref="Run"/>; it logs "[MountainCapture] done".
    /// </summary>
    public static class MountainCapture
    {
        private const string TAG = "[MountainCapture]";
        private const int FIRST = 150, NEXT = 60, WRITE = 8;      // updates a view stands before its picture: the first compiles shaders

        public static readonly Dictionary<string, (Vector3 at, Vector3 to, float fov)> Views = new()
        {
            ["N1"] = (new Vector3(-598f, 60.2f, 112f), new Vector3(-709f, 60f, 122f), 60f),
            ["N2"] = (new Vector3(-690f, 62.6f, 172f), new Vector3(-766f, 68f, 160f), 60f),
            ["N3"] = (new Vector3(-326f, 51.8f, 36f), new Vector3(0f, 12f, 30f), 60f),
            ["N4"] = (new Vector3(20f, 9f, 45f), new Vector3(-400f, 90f, 70f), 60f),
            ["N5"] = (new Vector3(60f, 2f, 20f), new Vector3(20f, 70f, 400f), 60f),
            ["N6"] = (new Vector3(-560f, 165f, 10f), new Vector3(-720f, 55f, 125f), 55f),
            ["N7"] = (new Vector3(-610f, 0.4f, 109f), new Vector3(-700f, 22f, 106f), 60f),
            ["N8"] = (new Vector3(-520f, 57.8f, 41f), new Vector3(-620f, 70f, 95f), 60f),
            ["N9"] = (new Vector3(100f, 14f, -60f), new Vector3(360f, 80f, 60f), 60f),
            ["N10"] = (new Vector3(-775f, 66.6f, 159f), new Vector3(-868f, 80f, 170f), 60f),
            ["N11"] = (new Vector3(-655f, 63.4f, 176f), new Vector3(-690f, 66f, 205f), 60f),        // the night camp
            // the north arm (spec-area-1-design-north-arm)
            ["A1"] = (new Vector3(-330f, 50.3f, 37f), new Vector3(-100f, 100f, 390f), 60f),        // from the corner
            ["A2"] = (new Vector3(-42f, 5.4f, 38f), new Vector3(-96f, 110f, 384f), 60f),        // the arrival gate
            ["A3"] = (new Vector3(5f, 2.2f, 20f), new Vector3(-110f, 110f, 384f), 60f),        // the camp square
            ["A4"] = (new Vector3(0.8f, 27.5f, -31f), new Vector3(-120f, 60f, 390f), 60f),        // the fort tower
            ["A5"] = (new Vector3(-73f, 9.3f, 246.2f), new Vector3(-148f, 33f, 396f), 60f),        // on the log bridge
            ["A6"] = (new Vector3(-46f, 9.8f, 239f), new Vector3(-85f, 6.5f, 249f), 60f),        // the bridge, from the camp's side
            ["A7"] = (new Vector3(-134f, 1.5f, 340f), new Vector3(-155f, 22f, 396f), 60f),        // on the water, before the landslide
            ["A8"] = (new Vector3(-171f, 24f, 352f), new Vector3(-140f, 12f, 372f), 60f),        // the rough way
            ["A9"] = (new Vector3(-34f, 7f, 126f), new Vector3(-95f, 0f, 145f), 60f),        // the south landings
            ["A10"] = (new Vector3(-441f, 4f, 113f), new Vector3(-490f, 2f, 136f), 60f),        // the rapids, from the valley
            ["A11"] = (new Vector3(-655f, 1f, 112f), new Vector3(-600f, 3f, 109f), 60f),        // the gorge, downstream of where the worker lies
            ["A12"] = (new Vector3(-44f, 3.5f, 78f), new Vector3(-66f, 2f, 130f), 60f),        // the arm's mouth
            ["A13"] = (new Vector3(-10f, 75f, 130f), new Vector3(-105f, 0f, 300f), 60f),        // from the air
            ["A14"] = (new Vector3(-50f, 2f, 129f), new Vector3(-150f, 60f, 430f), 60f),        // out of the south landing, to the gap
            ["A15"] = (new Vector3(-334f, 54.2f, 218f), new Vector3(-110f, 90f, 390f), 60f),        // the old watchtower
        };

        private static List<string> _left;
        private static string _folder, _suffix;
        private static int _count, _wait;
        private static Transform _player;
        private static Camera _camera;

        /// <summary>Takes the named views (all without names) at an hour of the day into a folder, as "N1 suffix.png".</summary>
        public static void Run(string folder, string suffix, float hour, params string[] ids)
        {
            if (!Application.isPlaying) { Debug.LogError($"{TAG} Enter Play first"); return; }
            Application.runInBackground = true;
            var clock = UnityEngine.Object.FindFirstObjectByType<GameClock>();
            clock.SkipTo(Math.Floor(clock.Now / 86400.0 + (hour * 3600.0 < clock.Now % 86400.0 ? 1 : 0)) * 86400.0 + hour * 3600.0);
            _camera = Camera.main;
            _player = UnityEngine.Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include).transform;
            foreach (Behaviour b in _player.GetComponentsInChildren<Behaviour>(true).Where(b => b is PlayerController || b is CameraController)) b.enabled = false;
            foreach (Behaviour b in _camera.GetComponents<Behaviour>().Where(b => b.GetType().Name == "CinemachineBrain")) b.enabled = false;
            if (_player.TryGetComponent(out CharacterController body)) body.enabled = false;
            foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            (_folder, _suffix, _left, _count, _wait) = (folder, suffix, (ids.Length > 0 ? ids : Views.Keys.ToArray()).ToList(), 0, FIRST);
            Directory.CreateDirectory(folder);
            EditorApplication.update -= Step;
            EditorApplication.update += Step;
        }

        private static void Step()
        {
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.enabled = false;     // his kit is drawn again whenever it changes
            if (!Application.isPlaying || _camera == null || _left.Count == 0)
            {
                EditorApplication.update -= Step;
                Debug.Log($"{TAG} done");
                return;
            }
            (Vector3 at, Vector3 to, float fov) = Views[_left[0]];
            _player.position = at + Vector3.down * 1.7f;
            _camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
            _camera.fieldOfView = fov;
            EditorApplication.QueuePlayerLoopUpdate();
            _count++;
            if (_count == _wait) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_left[0]} {_suffix}.png"));
            if (_count < _wait + WRITE) return;
            (_count, _wait) = (0, NEXT);
            _left.RemoveAt(0);
        }
    }
}
