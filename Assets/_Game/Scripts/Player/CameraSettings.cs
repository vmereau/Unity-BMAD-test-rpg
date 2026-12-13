using System;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Camera device settings (Options → Game, spec-options-screen): mouse sensitivity 25–200 % (multiplies
    /// <c>CameraController._mouseSensitivity</c>) and invert camera Y. Stored in <see cref="PlayerPrefs"/>, never in save
    /// files. Same contract as <c>UiScaleSettings</c>: <c>Set*</c> clamps, stores, broadcasts (no disk flush), <see cref="Save"/>
    /// flushes. Values are cached: <c>CameraController</c> reads them every frame.
    /// </summary>
    public static class CameraSettings
    {
        public const string SENSITIVITY_KEY = "settings.mouseSensitivity";
        public const string INVERT_Y_KEY = "settings.invertY";

        public const float DEFAULT_SENSITIVITY = 1f;
        public const float MIN_SENSITIVITY = 0.25f;
        public const float MAX_SENSITIVITY = 2f;
        public const bool DEFAULT_INVERT_Y = false;

        /// <summary>Raised by <see cref="SetSensitivity"/> / <see cref="SetInvertY"/>. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action Changed;

        private static bool _loaded;
        private static float _sensitivity;
        private static bool _invertY;

        // Domain reload off: statics survive play sessions — drop stale subscribers and re-read prefs on every play start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _loaded = false;
        }

        public static float Sensitivity
        {
            get { Load(); return _sensitivity; }
        }

        public static bool InvertY
        {
            get { Load(); return _invertY; }
        }

        public static void SetSensitivity(float value)
        {
            Load();
            _sensitivity = ClampSensitivity(value);
            PlayerPrefs.SetFloat(SENSITIVITY_KEY, _sensitivity);
            Changed?.Invoke();
        }

        public static void SetInvertY(bool invert)
        {
            Load();
            _invertY = invert;
            PlayerPrefs.SetInt(INVERT_Y_KEY, invert ? 1 : 0);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        /// <summary>Clamps into [0.25, 2]; NaN or infinity fall back to <see cref="DEFAULT_SENSITIVITY"/>.</summary>
        public static float ClampSensitivity(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return DEFAULT_SENSITIVITY;
            return Mathf.Clamp(value, MIN_SENSITIVITY, MAX_SENSITIVITY);
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _sensitivity = ClampSensitivity(PlayerPrefs.GetFloat(SENSITIVITY_KEY, DEFAULT_SENSITIVITY));
            _invertY = PlayerPrefs.GetInt(INVERT_Y_KEY, DEFAULT_INVERT_Y ? 1 : 0) != 0;
        }
    }
}
