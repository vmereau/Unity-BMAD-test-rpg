using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// "Pause while menus are open" (Options → Accessibility, UX 42C, spec-options-screen), off by default. When on,
    /// the hub tabs and the container, trade, give and crafting screens also pause the game (<see cref="MenuPause"/>,
    /// driven by <see cref="PauseWhileOpen"/>). Dialogue, the sleep card and the death screen never use it. Stored in
    /// <see cref="PlayerPrefs"/> as a device setting.
    /// </summary>
    public static class MenuPauseSettings
    {
        public const string PREF_KEY = "settings.pauseWhileMenus";
        public const bool DEFAULT_ENABLED = false;

        /// <summary>Raised by <see cref="SetEnabled"/>. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action<bool> Changed;

        private static bool _loaded;
        private static bool _enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _loaded = false;
        }

        public static bool Enabled
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _enabled = PlayerPrefs.GetInt(PREF_KEY, DEFAULT_ENABLED ? 1 : 0) != 0;
                }
                return _enabled;
            }
        }

        public static void SetEnabled(bool on)
        {
            _ = Enabled;
            _enabled = on;
            PlayerPrefs.SetInt(PREF_KEY, on ? 1 : 0);
            Changed?.Invoke(on);
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
