using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pauses the game while it is enabled, when <see cref="MenuPauseSettings.Enabled"/> is on (UX 42C,
    /// spec-options-screen). On the root of each hub tab panel and of the container, trade, give and crafting screens
    /// (added by their Slate builders) — never on the dialogue panel, the sleep card or the death screen. Registers in
    /// <c>OnEnable</c>, unregisters in <c>OnDisable</c>; <see cref="MenuPause"/> does the counting.
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseWhileOpen : MonoBehaviour
    {
        private void OnEnable() => MenuPause.Register(this);

        private void OnDisable() => MenuPause.Unregister(this);
    }

    /// <summary>
    /// Counts the open screens that pause with "Pause while menus are open". Writes <c>Time.timeScale = 0</c> when the
    /// first one opens with the setting on, and 1 when the last one closes — only if it was the one that paused, so the
    /// Esc menu / death screen pause rule is untouched. Tested by <c>OptionsSettingsTests</c>.
    /// </summary>
    public static class MenuPause
    {
        private static readonly HashSet<object> Holders = new();
        private static bool _paused;

        // Seams for the EditMode tests.
        internal static Action<float> TimeScaleWriter = DefaultWriter;
        internal static Func<bool> EnabledSource = DefaultEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            Holders.Clear();
            _paused = false;
            TimeScaleWriter = DefaultWriter;
            EnabledSource = DefaultEnabled;
        }

        /// <summary>True while this class holds the game paused.</summary>
        public static bool IsPausing => _paused;

        public static int HolderCount => Holders.Count;

        public static void Register(object holder)
        {
            if (holder != null && Holders.Add(holder)) Evaluate();
        }

        public static void Unregister(object holder)
        {
            if (holder != null && Holders.Remove(holder)) Evaluate();
        }

        public static bool ShouldPause(int holders, bool enabled) => enabled && holders > 0;

        private static void Evaluate()
        {
            bool want = ShouldPause(Holders.Count, EnabledSource());
            if (want && !_paused)
            {
                _paused = true;
                TimeScaleWriter(0f);
            }
            else if (!want && _paused)
            {
                _paused = false;
                TimeScaleWriter(1f);
            }
        }

        private static void DefaultWriter(float scale) => Time.timeScale = scale;

        private static bool DefaultEnabled() => MenuPauseSettings.Enabled;
    }
}
