using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Subtitle sizes (UX 37B): Small 20 · Medium 25 · Large 32 · Huge 40 px at 1080p.</summary>
    public enum SubtitleSize
    {
        Small = 0,
        Medium = 1,
        Large = 2,
        Huge = 3,
    }

    /// <summary>
    /// Subtitle device settings (Options → Accessibility, UX 37B, spec-options-screen): subtitles on, size, backing
    /// opacity, speaker names, ambient barks. Stored in <see cref="PlayerPrefs"/> (never in save files), cached, applied
    /// live by <c>SpeechBubbleUI</c> through <see cref="Changed"/>. Pure helpers (<see cref="LineSize"/>,
    /// <see cref="NameSize"/>) are tested by <c>OptionsSettingsTests</c>.
    /// </summary>
    public static class SubtitleSettings
    {
        public const string ENABLED_KEY = "settings.subtitles";
        public const string SIZE_KEY = "settings.subtitleSize";
        public const string BACKGROUND_KEY = "settings.subtitleBackground";
        public const string SPEAKER_NAMES_KEY = "settings.subtitleSpeakerNames";
        public const string SHOW_BARKS_KEY = "settings.showBarks";

        public const bool DEFAULT_ENABLED = true;
        public const SubtitleSize DEFAULT_SIZE = SubtitleSize.Large;
        public const float DEFAULT_BACKGROUND = 0.85f;
        public const bool DEFAULT_SPEAKER_NAMES = true;
        public const bool DEFAULT_SHOW_BARKS = true;

        /// <summary>Speaker name size at the default line size (DESIGN.md subtitle-speaker 26 over subtitle 32).</summary>
        public const float NAME_AT_LARGE = 26f;

        public static readonly string[] SizeLabels = { "Small", "Medium", "Large", "Huge" };
        private static readonly float[] LineSizes = { 20f, 25f, 32f, 40f };

        /// <summary>Raised by every setter. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action Changed;

        private static bool _loaded;
        private static bool _enabled;
        private static SubtitleSize _size;
        private static float _background;
        private static bool _speakerNames;
        private static bool _showBarks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _loaded = false;
        }

        public static bool Enabled { get { Load(); return _enabled; } }
        public static SubtitleSize Size { get { Load(); return _size; } }
        public static float Background { get { Load(); return _background; } }
        public static bool SpeakerNames { get { Load(); return _speakerNames; } }
        public static bool ShowBarks { get { Load(); return _showBarks; } }

        public static void SetEnabled(bool on)
        {
            Load();
            _enabled = on;
            PlayerPrefs.SetInt(ENABLED_KEY, on ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetSize(SubtitleSize size)
        {
            Load();
            _size = ClampSize((int)size);
            PlayerPrefs.SetInt(SIZE_KEY, (int)_size);
            Changed?.Invoke();
        }

        public static void SetBackground(float alpha)
        {
            Load();
            _background = ClampBackground(alpha);
            PlayerPrefs.SetFloat(BACKGROUND_KEY, _background);
            Changed?.Invoke();
        }

        public static void SetSpeakerNames(bool on)
        {
            Load();
            _speakerNames = on;
            PlayerPrefs.SetInt(SPEAKER_NAMES_KEY, on ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetShowBarks(bool on)
        {
            Load();
            _showBarks = on;
            PlayerPrefs.SetInt(SHOW_BARKS_KEY, on ? 1 : 0);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        /// <summary>Line size in px for <paramref name="size"/> (unknown values → the default, Large 32).</summary>
        public static float LineSize(SubtitleSize size) => LineSizes[(int)ClampSize((int)size)];

        /// <summary>Speaker name size for a line size: 26 at 32, scaled with it, never under the 18 px floor.</summary>
        public static float NameSize(float lineSize) =>
            Mathf.Max(UiSlate.MIN_TEXT_SIZE, Mathf.Round(lineSize * NAME_AT_LARGE / LineSizes[(int)SubtitleSize.Large]));

        /// <summary>Stored index → a size; out of range → <see cref="DEFAULT_SIZE"/>.</summary>
        public static SubtitleSize ClampSize(int index) =>
            index >= 0 && index < LineSizes.Length ? (SubtitleSize)index : DEFAULT_SIZE;

        /// <summary>Clamps into [0, 1]; NaN or infinity fall back to <see cref="DEFAULT_BACKGROUND"/>.</summary>
        public static float ClampBackground(float alpha)
        {
            if (float.IsNaN(alpha) || float.IsInfinity(alpha)) return DEFAULT_BACKGROUND;
            return Mathf.Clamp01(alpha);
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _enabled = PlayerPrefs.GetInt(ENABLED_KEY, DEFAULT_ENABLED ? 1 : 0) != 0;
            _size = ClampSize(PlayerPrefs.GetInt(SIZE_KEY, (int)DEFAULT_SIZE));
            _background = ClampBackground(PlayerPrefs.GetFloat(BACKGROUND_KEY, DEFAULT_BACKGROUND));
            _speakerNames = PlayerPrefs.GetInt(SPEAKER_NAMES_KEY, DEFAULT_SPEAKER_NAMES ? 1 : 0) != 0;
            _showBarks = PlayerPrefs.GetInt(SHOW_BARKS_KEY, DEFAULT_SHOW_BARKS ? 1 : 0) != 0;
        }
    }
}
