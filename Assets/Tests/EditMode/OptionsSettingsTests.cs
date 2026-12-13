using System;
using System.Collections.Generic;
using Game.Player;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for the Options screen (spec-options-screen): the device settings' clamps and defaults, the subtitle
    /// sizes and visibility rule, the menu pause counting, the display helpers and the catalog's pure helpers.
    /// </summary>
    public class OptionsSettingsTests
    {
        private const float EPS = 0.0001f;

        // ── Camera ─────────────────────────────────────────────────────────────

        [Test]
        public void ClampSensitivity_ClampsAndFallsBackOnNaN()
        {
            Assert.AreEqual(CameraSettings.MIN_SENSITIVITY, CameraSettings.ClampSensitivity(0f), EPS);
            Assert.AreEqual(CameraSettings.MAX_SENSITIVITY, CameraSettings.ClampSensitivity(9f), EPS);
            Assert.AreEqual(1.3f, CameraSettings.ClampSensitivity(1.3f), EPS);
            Assert.AreEqual(CameraSettings.DEFAULT_SENSITIVITY, CameraSettings.ClampSensitivity(float.NaN), EPS);
            Assert.AreEqual(CameraSettings.DEFAULT_SENSITIVITY, CameraSettings.ClampSensitivity(float.PositiveInfinity), EPS);
        }

        // ── Subtitles ──────────────────────────────────────────────────────────

        [Test]
        public void LineSize_MatchesTheFourSteps()
        {
            Assert.AreEqual(20f, SubtitleSettings.LineSize(SubtitleSize.Small), EPS);
            Assert.AreEqual(25f, SubtitleSettings.LineSize(SubtitleSize.Medium), EPS);
            Assert.AreEqual(32f, SubtitleSettings.LineSize(SubtitleSize.Large), EPS);
            Assert.AreEqual(40f, SubtitleSettings.LineSize(SubtitleSize.Huge), EPS);
            Assert.AreEqual(32f, SubtitleSettings.LineSize((SubtitleSize)17), EPS, "unknown size → the default, Large");
        }

        [Test]
        public void NameSize_Is26AtLargeAndNeverUnder18()
        {
            Assert.AreEqual(26f, SubtitleSettings.NameSize(32f), EPS);
            Assert.AreEqual(32f, SubtitleSettings.NameSize(40f), EPS); // 32.5 rounds to even
            Assert.AreEqual(UiSlate.MIN_TEXT_SIZE, SubtitleSettings.NameSize(20f), EPS);
        }

        [Test]
        public void ClampSize_OutOfRangeFallsBackToLarge()
        {
            Assert.AreEqual(SubtitleSize.Small, SubtitleSettings.ClampSize(0));
            Assert.AreEqual(SubtitleSize.Huge, SubtitleSettings.ClampSize(3));
            Assert.AreEqual(SubtitleSize.Large, SubtitleSettings.ClampSize(-1));
            Assert.AreEqual(SubtitleSize.Large, SubtitleSettings.ClampSize(4));
        }

        [Test]
        public void ClampBackground_ClampsAndFallsBackOnNaN()
        {
            Assert.AreEqual(0f, SubtitleSettings.ClampBackground(-0.5f), EPS);
            Assert.AreEqual(1f, SubtitleSettings.ClampBackground(2f), EPS);
            Assert.AreEqual(SubtitleSettings.DEFAULT_BACKGROUND, SubtitleSettings.ClampBackground(float.NaN), EPS);
        }

        [Test]
        public void IsShownBySettings_SubtitlesOffHidesAll_ShowBarksOffHidesOnlyBarks()
        {
            Assert.IsTrue(SpeechBubbleRules.IsShownBySettings(true, true, false));
            Assert.IsTrue(SpeechBubbleRules.IsShownBySettings(true, true, true));
            Assert.IsFalse(SpeechBubbleRules.IsShownBySettings(true, false, false), "a bark hides with Show barks off");
            Assert.IsTrue(SpeechBubbleRules.IsShownBySettings(true, false, true), "a story line stays with Show barks off");
            Assert.IsFalse(SpeechBubbleRules.IsShownBySettings(false, true, true), "Subtitles off hides story lines too");
            Assert.IsFalse(SpeechBubbleRules.IsShownBySettings(false, true, false));
        }

        // ── Menu pause ─────────────────────────────────────────────────────────

        [Test]
        public void ShouldPause_NeedsTheOptionAndAHolder()
        {
            Assert.IsFalse(MenuPause.ShouldPause(0, true));
            Assert.IsFalse(MenuPause.ShouldPause(2, false));
            Assert.IsTrue(MenuPause.ShouldPause(1, true));
        }

        [Test]
        public void MenuPause_WritesZeroOnFirstHolderAndOneOnlyAfterTheLast()
        {
            var writes = new List<float>();
            MenuPause.ResetStatics();
            try
            {
                MenuPause.TimeScaleWriter = writes.Add;
                MenuPause.EnabledSource = () => true;
                object a = new object(), b = new object();

                MenuPause.Register(a);
                MenuPause.Register(b);
                MenuPause.Register(a); // already held: no change
                Assert.AreEqual(new List<float> { 0f }, writes);
                Assert.IsTrue(MenuPause.IsPausing);
                Assert.AreEqual(2, MenuPause.HolderCount);

                MenuPause.Unregister(a);
                Assert.AreEqual(1, writes.Count, "one screen still open");
                MenuPause.Unregister(b);
                Assert.AreEqual(new List<float> { 0f, 1f }, writes);
                Assert.IsFalse(MenuPause.IsPausing);
            }
            finally
            {
                MenuPause.ResetStatics();
            }
        }

        [Test]
        public void MenuPause_OptionOff_NeverWritesTimeScale()
        {
            var writes = new List<float>();
            MenuPause.ResetStatics();
            try
            {
                MenuPause.TimeScaleWriter = writes.Add;
                MenuPause.EnabledSource = () => false;
                object a = new object();
                MenuPause.Register(a);
                MenuPause.Unregister(a);
                Assert.IsEmpty(writes, "a timeScale written by the Game Menu must not be reset by a closing tab");
            }
            finally
            {
                MenuPause.ResetStatics();
            }
        }

        // ── Display ────────────────────────────────────────────────────────────

        [Test]
        public void DistinctSizes_DropsDuplicatesAndBadSizes_SortsByWidth()
        {
            var sizes = DisplaySettings.DistinctSizes(new[]
            {
                new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1920, 1080),
                new Vector2Int(0, 600), new Vector2Int(1280, 1024),
            });
            Assert.AreEqual(new List<Vector2Int>
            {
                new(1280, 720), new(1280, 1024), new(1920, 1080),
            }, sizes);
            Assert.IsEmpty(DisplaySettings.DistinctSizes(null));
        }

        [Test]
        public void IndexOf_ExactElseClosestArea_MinusOneWhenEmpty()
        {
            var sizes = new List<Vector2Int> { new(1280, 720), new(1920, 1080), new(2560, 1440) };
            Assert.AreEqual(1, DisplaySettings.IndexOf(sizes, new Vector2Int(1920, 1080)));
            Assert.AreEqual(1, DisplaySettings.IndexOf(sizes, new Vector2Int(1920, 1200)));
            Assert.AreEqual(0, DisplaySettings.IndexOf(sizes, new Vector2Int(800, 600)));
            Assert.AreEqual(-1, DisplaySettings.IndexOf(new List<Vector2Int>(), new Vector2Int(800, 600)));
        }

        [Test]
        public void WindowMode_ClampAndUnityMapping()
        {
            Assert.AreEqual(DisplayWindowMode.Windowed, DisplaySettings.ClampWindowMode(2));
            Assert.AreEqual(DisplaySettings.DEFAULT_WINDOW_MODE, DisplaySettings.ClampWindowMode(7));
            Assert.AreEqual(DisplayWindowMode.Windowed, DisplaySettings.FromUnity(FullScreenMode.MaximizedWindow));
            foreach (DisplayWindowMode mode in Enum.GetValues(typeof(DisplayWindowMode)))
                Assert.AreEqual(mode, DisplaySettings.FromUnity(DisplaySettings.ToUnity(mode)), mode.ToString());
            Assert.AreEqual("1920 × 1080", DisplaySettings.Format(new Vector2Int(1920, 1080)));
        }

        // ── Catalog ────────────────────────────────────────────────────────────

        [Test]
        public void StepValue_SnapsToTheGridAndClamps()
        {
            Assert.AreEqual(0.9f, OptionsCatalog.StepValue(0.85f, 0.05f, 1, 0f, 1f), EPS);
            Assert.AreEqual(0.8f, OptionsCatalog.StepValue(0.85f, 0.05f, -1, 0f, 1f), EPS);
            Assert.AreEqual(1f, OptionsCatalog.StepValue(1f, 0.05f, 1, 0f, 1f), EPS);
            Assert.AreEqual(0.85f, OptionsCatalog.StepValue(0.8512f, 0.05f, 0, 0f, 1f), EPS, "direction 0 only snaps");
            Assert.AreEqual(1.1f, OptionsCatalog.StepValue(1f, 0.1f, 1, 1f, 2f), EPS);
        }

        [Test]
        public void Cycle_Wraps()
        {
            Assert.AreEqual(0, OptionsCatalog.Cycle(3, 4, 1));
            Assert.AreEqual(3, OptionsCatalog.Cycle(0, 4, -1));
            Assert.AreEqual(2, OptionsCatalog.Cycle(1, 4, 1));
            Assert.AreEqual(0, OptionsCatalog.Cycle(5, 0, 1));
        }

        [Test]
        public void FormatKeys_JoinsDistinctNames_RangeShowsFirstAndLast()
        {
            Assert.AreEqual("Left mouse · Enter", OptionsCatalog.FormatKeys(new List<IReadOnlyList<string>>
            {
                new[] { "LMB", "Enter", "LMB" },
            }));
            Assert.AreEqual("1 – 6", OptionsCatalog.FormatKeys(new List<IReadOnlyList<string>>
            {
                new[] { "1" }, new[] { "2" }, new[] { "6" },
            }));
            Assert.AreEqual(string.Empty, OptionsCatalog.FormatKeys(new List<IReadOnlyList<string>>()));
        }

        [Test]
        public void FormatKeyName_PlainWords()
        {
            Assert.AreEqual("Right mouse", OptionsCatalog.FormatKeyName("RMB"));
            Assert.AreEqual("Middle mouse", OptionsCatalog.FormatKeyName("Middle Button"));
            Assert.AreEqual("Arrows", OptionsCatalog.FormatKeyName("Up Arrow/Left Arrow/Down Arrow/Right Arrow"));
            Assert.AreEqual("E", OptionsCatalog.FormatKeyName("E"));
            Assert.AreEqual(string.Empty, OptionsCatalog.FormatKeyName(null));
        }

        [Test]
        public void EveryCategoryButControlsHasRows_ControlsCannotRestore()
        {
            foreach (var category in OptionsCatalog.Categories)
            {
                var rows = OptionsCatalog.For(category);
                if (category == OptionsCategory.Controls)
                {
                    Assert.IsEmpty(rows);
                    Assert.IsFalse(OptionsCatalog.CanRestore(category));
                    continue;
                }
                Assert.IsNotEmpty(rows, category.ToString());
                Assert.IsTrue(OptionsCatalog.CanRestore(category), category.ToString());
                foreach (var row in rows)
                    Assert.IsFalse(string.IsNullOrEmpty(row.Description), $"{category} / {row.Label} has no card text");
            }
            Assert.AreEqual(HudElementSettings.All.Length, OptionsCatalog.For(OptionsCategory.Interface).Count,
                "one switch per HUD element");
            Assert.AreEqual("Restore the default Accessibility settings?", OptionsCatalog.RestorePrompt(OptionsCategory.Accessibility));
        }

        [Test]
        public void ControlRows_EveryActionExistsInTheInputAsset()
        {
            var input = new InputSystem_Actions();
            try
            {
                foreach (var row in OptionsCatalog.ControlRows)
                {
                    if (row.Actions == null) continue;
                    foreach (string action in row.Actions)
                        Assert.IsNotNull(input.asset.FindAction($"{row.Map}/{action}"), $"{row.Label}: {row.Map}/{action}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(input.asset); // Dispose() calls Destroy, refused in edit mode
            }
        }

        // ── Stored values (PlayerPrefs kept as found) ──────────────────────────

        private static readonly string[] AccessibilityKeys =
        {
            SubtitleSettings.ENABLED_KEY, SubtitleSettings.SIZE_KEY, SubtitleSettings.BACKGROUND_KEY,
            SubtitleSettings.SPEAKER_NAMES_KEY, SubtitleSettings.SHOW_BARKS_KEY, MenuPauseSettings.PREF_KEY,
        };

        [Test]
        public void RestoreAccessibility_PutsEveryDefaultBack()
        {
            var saved = SavePrefs(AccessibilityKeys);
            try
            {
                SubtitleSettings.SetEnabled(false);
                SubtitleSettings.SetSize(SubtitleSize.Small);
                SubtitleSettings.SetBackground(0.2f);
                SubtitleSettings.SetSpeakerNames(false);
                SubtitleSettings.SetShowBarks(false);
                MenuPauseSettings.SetEnabled(true);
                Assert.AreEqual(0.2f, SubtitleSettings.Background, EPS);

                OptionsCatalog.RestoreDefaults(OptionsCategory.Accessibility);

                Assert.AreEqual(SubtitleSettings.DEFAULT_ENABLED, SubtitleSettings.Enabled);
                Assert.AreEqual(SubtitleSettings.DEFAULT_SIZE, SubtitleSettings.Size);
                Assert.AreEqual(SubtitleSettings.DEFAULT_BACKGROUND, SubtitleSettings.Background, EPS);
                Assert.AreEqual(SubtitleSettings.DEFAULT_SPEAKER_NAMES, SubtitleSettings.SpeakerNames);
                Assert.AreEqual(SubtitleSettings.DEFAULT_SHOW_BARKS, SubtitleSettings.ShowBarks);
                Assert.AreEqual(MenuPauseSettings.DEFAULT_ENABLED, MenuPauseSettings.Enabled);
            }
            finally
            {
                RestorePrefs(saved);
                SubtitleSettings.SetEnabled(PlayerPrefs.GetInt(SubtitleSettings.ENABLED_KEY, SubtitleSettings.DEFAULT_ENABLED ? 1 : 0) != 0);
                SubtitleSettings.SetSize(SubtitleSettings.ClampSize(PlayerPrefs.GetInt(SubtitleSettings.SIZE_KEY, (int)SubtitleSettings.DEFAULT_SIZE)));
                SubtitleSettings.SetBackground(PlayerPrefs.GetFloat(SubtitleSettings.BACKGROUND_KEY, SubtitleSettings.DEFAULT_BACKGROUND));
                SubtitleSettings.SetSpeakerNames(PlayerPrefs.GetInt(SubtitleSettings.SPEAKER_NAMES_KEY, SubtitleSettings.DEFAULT_SPEAKER_NAMES ? 1 : 0) != 0);
                SubtitleSettings.SetShowBarks(PlayerPrefs.GetInt(SubtitleSettings.SHOW_BARKS_KEY, SubtitleSettings.DEFAULT_SHOW_BARKS ? 1 : 0) != 0);
                MenuPauseSettings.SetEnabled(PlayerPrefs.GetInt(MenuPauseSettings.PREF_KEY, MenuPauseSettings.DEFAULT_ENABLED ? 1 : 0) != 0);
                RestorePrefs(saved); // the setters above wrote keys that may not have existed
            }
        }

        [Test]
        public void HudElementSet_StoresAndRaisesChanged()
        {
            string key = HudElementSettings.Key(HudElement.Clock);
            var saved = SavePrefs(new[] { key });
            bool before = HudElementSettings.IsOn(HudElement.Clock);
            HudElement? raised = null;
            void OnChanged(HudElement element, bool on) => raised = element;
            HudElementSettings.Changed += OnChanged;
            try
            {
                HudElementSettings.Set(HudElement.Clock, !before);
                Assert.AreEqual(!before, HudElementSettings.IsOn(HudElement.Clock));
                Assert.AreEqual(HudElement.Clock, raised);
                Assert.AreEqual(!before ? 1 : 0, PlayerPrefs.GetInt(key));
            }
            finally
            {
                HudElementSettings.Changed -= OnChanged;
                HudElementSettings.Set(HudElement.Clock, before);
                RestorePrefs(saved);
            }
        }

        private static List<(string key, bool had, string type, object value)> SavePrefs(IEnumerable<string> keys)
        {
            var list = new List<(string, bool, string, object)>();
            foreach (string key in keys)
            {
                if (!PlayerPrefs.HasKey(key)) { list.Add((key, false, null, null)); continue; }
                // A key holds one type: read the int, then the float, as PlayerPrefs returns the default for the other.
                int i = PlayerPrefs.GetInt(key, int.MinValue);
                if (i != int.MinValue) list.Add((key, true, "int", i));
                else list.Add((key, true, "float", PlayerPrefs.GetFloat(key)));
            }
            return list;
        }

        private static void RestorePrefs(List<(string key, bool had, string type, object value)> saved)
        {
            foreach (var (key, had, type, value) in saved)
            {
                if (!had) PlayerPrefs.DeleteKey(key);
                else if (type == "int") PlayerPrefs.SetInt(key, (int)value);
                else PlayerPrefs.SetFloat(key, (float)value);
            }
        }
    }
}
