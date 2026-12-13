using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Window modes offered in Options → Display (spec-options-screen).</summary>
    public enum DisplayWindowMode
    {
        /// <summary>Borderless window covering the screen (<see cref="FullScreenMode.FullScreenWindow"/>).</summary>
        Fullscreen = 0,
        ExclusiveFullscreen = 1,
        Windowed = 2,
    }

    /// <summary>
    /// Resolution and window mode (Options → Display, spec-options-screen), stored in <see cref="PlayerPrefs"/> as device
    /// settings and applied through <see cref="Screen.SetResolution(int, int, FullScreenMode)"/> at once (no confirmation
    /// countdown). Unity applies them only in a build: in the editor the value is stored and shown. Before the first
    /// change the screen's current state is shown. Pure helpers are tested by <c>OptionsSettingsTests</c>.
    /// </summary>
    public static class DisplaySettings
    {
        private const string TAG = "[DisplaySettings]";

        public const string WIDTH_KEY = "settings.resolutionWidth";
        public const string HEIGHT_KEY = "settings.resolutionHeight";
        public const string WINDOW_MODE_KEY = "settings.windowMode";
        public const DisplayWindowMode DEFAULT_WINDOW_MODE = DisplayWindowMode.Fullscreen;

        public static readonly string[] WindowModeLabels = { "Fullscreen", "Exclusive fullscreen", "Windowed" };

        /// <summary>Raised by both setters. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
        }

        /// <summary>The stored resolution, or the current screen size before the first change.</summary>
        public static Vector2Int Resolution
        {
            get
            {
                // A build reads the live screen (Alt+Enter changes it without us); the editor's Screen never changes.
                if (!Application.isEditor) return new Vector2Int(Screen.width, Screen.height);
                int w = PlayerPrefs.GetInt(WIDTH_KEY, 0), h = PlayerPrefs.GetInt(HEIGHT_KEY, 0);
                return w > 0 && h > 0 ? new Vector2Int(w, h) : new Vector2Int(Screen.width, Screen.height);
            }
        }

        /// <summary>The live window mode in a build; in the editor the stored one, or the current one before the first change.</summary>
        public static DisplayWindowMode WindowMode =>
            Application.isEditor && PlayerPrefs.HasKey(WINDOW_MODE_KEY)
                ? ClampWindowMode(PlayerPrefs.GetInt(WINDOW_MODE_KEY))
                : FromUnity(Screen.fullScreenMode);

        /// <summary>The monitor's own size: the default resolution.</summary>
        public static Vector2Int DefaultResolution
        {
            get
            {
                var display = Display.main;
                return display != null && display.systemWidth > 0 && display.systemHeight > 0
                    ? new Vector2Int(display.systemWidth, display.systemHeight)
                    : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            }
        }

        /// <summary>The screen's distinct sizes (refresh rates folded), smallest first; the current size when none is reported.</summary>
        public static List<Vector2Int> AvailableSizes()
        {
            var sizes = new List<Vector2Int>();
            foreach (var r in Screen.resolutions) sizes.Add(new Vector2Int(r.width, r.height));
            var distinct = DistinctSizes(sizes);
            if (distinct.Count == 0) distinct.Add(Resolution);
            return distinct;
        }

        public static void SetResolution(Vector2Int size)
        {
            if (size.x <= 0 || size.y <= 0) return;
            PlayerPrefs.SetInt(WIDTH_KEY, size.x);
            PlayerPrefs.SetInt(HEIGHT_KEY, size.y);
            Apply(size, WindowMode);
            Changed?.Invoke();
        }

        public static void SetWindowMode(DisplayWindowMode mode)
        {
            mode = ClampWindowMode((int)mode);
            PlayerPrefs.SetInt(WINDOW_MODE_KEY, (int)mode);
            Apply(Resolution, mode);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        /// <summary>Distinct positive sizes, sorted by width then height.</summary>
        public static List<Vector2Int> DistinctSizes(IEnumerable<Vector2Int> sizes)
        {
            var seen = new HashSet<Vector2Int>();
            var list = new List<Vector2Int>();
            if (sizes != null)
                foreach (var s in sizes)
                    if (s.x > 0 && s.y > 0 && seen.Add(s)) list.Add(s);
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list;
        }

        /// <summary>Index of <paramref name="size"/> in <paramref name="sizes"/>, else of the size closest in area; -1 when empty.</summary>
        public static int IndexOf(IReadOnlyList<Vector2Int> sizes, Vector2Int size)
        {
            if (sizes == null || sizes.Count == 0) return -1;
            int best = 0;
            long bestDiff = long.MaxValue;
            long area = (long)size.x * size.y;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (sizes[i] == size) return i;
                long diff = Math.Abs((long)sizes[i].x * sizes[i].y - area);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
            return best;
        }

        public static string Format(Vector2Int size) => $"{size.x} × {size.y}";

        public static DisplayWindowMode ClampWindowMode(int index) =>
            index >= 0 && index < WindowModeLabels.Length ? (DisplayWindowMode)index : DEFAULT_WINDOW_MODE;

        public static FullScreenMode ToUnity(DisplayWindowMode mode) => mode switch
        {
            DisplayWindowMode.ExclusiveFullscreen => FullScreenMode.ExclusiveFullScreen,
            DisplayWindowMode.Windowed => FullScreenMode.Windowed,
            _ => FullScreenMode.FullScreenWindow,
        };

        public static DisplayWindowMode FromUnity(FullScreenMode mode) => mode switch
        {
            FullScreenMode.ExclusiveFullScreen => DisplayWindowMode.ExclusiveFullscreen,
            FullScreenMode.Windowed => DisplayWindowMode.Windowed,
            FullScreenMode.MaximizedWindow => DisplayWindowMode.Windowed,
            _ => DisplayWindowMode.Fullscreen,
        };

        private static void Apply(Vector2Int size, DisplayWindowMode mode)
        {
            if (size.x <= 0 || size.y <= 0) return;
            Screen.SetResolution(size.x, size.y, ToUnity(mode));
            GameLog.Info(TAG, $"Display set to {Format(size)}, {WindowModeLabels[(int)mode]}");
        }
    }
}
