using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Text size (1.0–2.0) and HUD scale (0.75–1.5) settings (UX 35B, spec-ui-scale-text-size-hud-scale), stored in
    /// <see cref="PlayerPrefs"/> as device settings (never in save files). Same contract as
    /// <c>MusicVolumeSettings</c>: one owner of the values, <c>Set*</c> clamps, stores and broadcasts (no disk flush),
    /// <see cref="Save"/> flushes. <see cref="UiTextScaleGroup"/> / <see cref="UiRowColumns"/> apply the text size,
    /// <c>HudScaleUI</c> the HUD scale. Set from <c>Tools/UI/Text Size</c> / <c>HUD Scale</c> until the Options screen has rows.
    /// </summary>
    public static class UiScaleSettings
    {
        public const string TEXT_SCALE_KEY = "settings.textScale";
        public const string HUD_SCALE_KEY = "settings.hudScale";

        public const float DEFAULT_TEXT_SCALE = 1f;
        public const float MIN_TEXT_SCALE = 1f;
        public const float MAX_TEXT_SCALE = 2f;

        public const float DEFAULT_HUD_SCALE = 1f;
        public const float MIN_HUD_SCALE = 0.75f;
        public const float MAX_HUD_SCALE = 1.5f;

        /// <summary>Raised by <see cref="SetTextScale"/> with the clamped value. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action<float> TextScaleChanged;

        /// <summary>Raised by <see cref="SetHudScale"/> with the clamped value. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action<float> HudScaleChanged;

        // Domain reload off: static events survive play sessions — drop stale subscribers on every play start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            TextScaleChanged = null;
            HudScaleChanged = null;
        }

        public static float GetTextScale()
        {
            return ClampTextScale(PlayerPrefs.GetFloat(TEXT_SCALE_KEY, DEFAULT_TEXT_SCALE));
        }

        public static float GetHudScale()
        {
            return ClampHudScale(PlayerPrefs.GetFloat(HUD_SCALE_KEY, DEFAULT_HUD_SCALE));
        }

        /// <summary>Stores and broadcasts the text size. No disk flush (slider drags) — call <see cref="Save"/> when the edit ends.</summary>
        public static void SetTextScale(float scale)
        {
            float clamped = ClampTextScale(scale);
            PlayerPrefs.SetFloat(TEXT_SCALE_KEY, clamped);
            TextScaleChanged?.Invoke(clamped);
        }

        /// <summary>Stores and broadcasts the HUD scale. No disk flush — call <see cref="Save"/> when the edit ends.</summary>
        public static void SetHudScale(float scale)
        {
            float clamped = ClampHudScale(scale);
            PlayerPrefs.SetFloat(HUD_SCALE_KEY, clamped);
            HudScaleChanged?.Invoke(clamped);
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        /// <summary>Clamps into [1, 2]; NaN or infinity fall back to <see cref="DEFAULT_TEXT_SCALE"/>.</summary>
        public static float ClampTextScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale)) return DEFAULT_TEXT_SCALE;
            return Mathf.Clamp(scale, MIN_TEXT_SCALE, MAX_TEXT_SCALE);
        }

        /// <summary>Clamps into [0.75, 1.5]; NaN or infinity fall back to <see cref="DEFAULT_HUD_SCALE"/>.</summary>
        public static float ClampHudScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale)) return DEFAULT_HUD_SCALE;
            return Mathf.Clamp(scale, MIN_HUD_SCALE, MAX_HUD_SCALE);
        }

        /// <summary>Label for a setting row, e.g. 1.4 → "140 %".</summary>
        public static string FormatPercent(float scale)
        {
            return $"{Mathf.RoundToInt(scale * 100f)} %";
        }
    }
}
