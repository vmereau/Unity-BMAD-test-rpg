using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The HUD elements the player can switch off (Options → Interface, UX EXPERIENCE.md → Player control).</summary>
    public enum HudElement
    {
        Vitals = 0,
        QuickBar = 1,
        Toasts = 2,
        FocusNames = 3,
        Prompts = 4,
        QuestBanner = 5,
        StatusIcons = 6,
        Clock = 7,
        Compass = 8,
    }

    /// <summary>
    /// One on / off switch per <see cref="HudElement"/> (all on by default; spec-options-screen), stored in
    /// <see cref="PlayerPrefs"/> as device settings (<c>settings.hud.&lt;Element&gt;</c>). Applied by
    /// <c>HudElementToggle</c> on each HUD element and by <c>EntityUI.Show</c> (focus names). Values are cached.
    /// </summary>
    public static class HudElementSettings
    {
        public const string KEY_PREFIX = "settings.hud.";

        public static readonly HudElement[] All =
        {
            HudElement.Vitals, HudElement.QuickBar, HudElement.Toasts, HudElement.FocusNames, HudElement.Prompts,
            HudElement.QuestBanner, HudElement.StatusIcons, HudElement.Clock, HudElement.Compass,
        };

        /// <summary>Raised by <see cref="Set"/> with the element and its new state. Subscribers must unsubscribe in OnDisable.</summary>
        public static event Action<HudElement, bool> Changed;

        private static bool[] _on;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _on = null;
        }

        public static string Key(HudElement element) => KEY_PREFIX + element;

        public static bool IsOn(HudElement element)
        {
            Load();
            int i = (int)element;
            return i < 0 || i >= _on.Length || _on[i];
        }

        public static void Set(HudElement element, bool on)
        {
            Load();
            int i = (int)element;
            if (i < 0 || i >= _on.Length) return;
            _on[i] = on;
            PlayerPrefs.SetInt(Key(element), on ? 1 : 0);
            Changed?.Invoke(element, on);
        }

        public static void Save() => PlayerPrefs.Save();

        private static void Load()
        {
            if (_on != null) return;
            _on = new bool[All.Length];
            foreach (var element in All) _on[(int)element] = PlayerPrefs.GetInt(Key(element), 1) != 0;
        }
    }
}
