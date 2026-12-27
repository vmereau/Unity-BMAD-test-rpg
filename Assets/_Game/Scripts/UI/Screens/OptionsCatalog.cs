using System;
using System.Collections.Generic;
using System.Text;
using Game.Audio;
using Game.Player;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The six Options categories (UX 38A), in screen order.</summary>
    public enum OptionsCategory
    {
        Game = 0,
        Display = 1,
        Audio = 2,
        Controls = 3,
        Interface = 4,
        Accessibility = 5,
    }

    public enum OptionKind
    {
        /// <summary>A well track with a bone fill and the value at the right; Left / Right move one step.</summary>
        Slider,
        /// <summary>‹ value ›; Left / Right cycle (wrapping).</summary>
        Choice,
        /// <summary>A read-only key (Controls; remapping is the next spec).</summary>
        Key,
    }

    /// <summary>What the explaining card shows under its text.</summary>
    public enum OptionPreview
    {
        None,
        /// <summary>A sample bark subtitle drawn with the current subtitle settings.</summary>
        Subtitle,
        /// <summary>A sample paragraph that follows the text size.</summary>
        TextSize,
    }

    /// <summary>One Options row: label, control, card text, and how it reads / writes / restores its setting.</summary>
    public sealed class OptionEntry
    {
        public string Label;
        public OptionKind Kind;
        public string Description;
        /// <summary>Grey italic line at the bottom of the card (Controls: keys can't be changed yet).</summary>
        public string Note;
        public OptionPreview Preview;
        /// <summary>Card line under the title; null = built from the range or the choices.</summary>
        public string StepsText;

        // Slider, in the setting's own units (volume 0–1, text scale 1–2…).
        public float Min, Max, Step;
        public Func<float> Get;
        public Action<float> Set;
        public Func<float, string> Format;

        // Choice.
        public Func<IReadOnlyList<string>> Choices;
        public Func<int> GetIndex;
        public Action<int> SetIndex;

        /// <summary>Back to the default (null: nothing to restore, Controls).</summary>
        public Action Restore;

        /// <summary>Key text (Kind Key).</summary>
        public string KeyText;

        public string Steps
        {
            get
            {
                if (StepsText != null) return StepsText;
                switch (Kind)
                {
                    case OptionKind.Slider: return Format != null ? $"{Format(Min)} – {Format(Max)}" : string.Empty;
                    case OptionKind.Choice: return Choices != null ? string.Join(" · ", Choices()) : string.Empty;
                    default: return KeyText ?? string.Empty;
                }
            }
        }

        public string ValueText
        {
            get
            {
                switch (Kind)
                {
                    case OptionKind.Slider: return Get != null && Format != null ? Format(Get()) : string.Empty;
                    case OptionKind.Choice:
                        var choices = Choices?.Invoke();
                        int i = GetIndex != null ? GetIndex() : -1;
                        return choices != null && i >= 0 && i < choices.Count ? choices[i] : string.Empty;
                    default: return KeyText ?? string.Empty;
                }
            }
        }

        /// <summary>Slider position 0–1 (for the fill).</summary>
        public float Normalized => Kind == OptionKind.Slider && Get != null && Max > Min ? Mathf.InverseLerp(Min, Max, Get()) : 0f;

        /// <summary>Left (-1) / Right (+1): one slider step, or the previous / next choice (wrapping). Keys do nothing.</summary>
        public void Nudge(int direction)
        {
            if (direction == 0) return;
            if (Kind == OptionKind.Slider && Get != null && Set != null)
                Set(OptionsCatalog.StepValue(Get(), Step, direction, Min, Max));
            else if (Kind == OptionKind.Choice && GetIndex != null && SetIndex != null && Choices != null)
                SetIndex(OptionsCatalog.Cycle(GetIndex(), Choices().Count, direction));
        }
    }

    /// <summary>
    /// The Options rows per category (spec-options-screen; UX 38A, 37B, 42C), one source for <see cref="OptionsUI"/> and
    /// the tests. Every setting is a device setting in PlayerPrefs, applied at once by its own settings class. Controls
    /// rows come from the input actions (<see cref="ControlRows"/> names them; <c>OptionsUI</c> reads the keys).
    /// </summary>
    public static class OptionsCatalog
    {
        public static readonly OptionsCategory[] Categories =
        {
            OptionsCategory.Game, OptionsCategory.Display, OptionsCategory.Audio, OptionsCategory.Controls,
            OptionsCategory.Interface, OptionsCategory.Accessibility,
        };

        public static readonly string[] OnOff = { "Off", "On" };

        public const string KeysNote = "Keys can't be changed yet.";

        public static string Label(OptionsCategory category) => category.ToString();

        /// <summary>Restore defaults is offered for every category but Controls.</summary>
        public static bool CanRestore(OptionsCategory category) => category != OptionsCategory.Controls;

        /// <summary>The confirm card's message.</summary>
        public static string RestorePrompt(OptionsCategory category) => $"Restore the default {Label(category)} settings?";

        /// <summary>Rows of <paramref name="category"/> (Controls: empty, see <see cref="ControlRows"/>).</summary>
        public static List<OptionEntry> For(OptionsCategory category)
        {
            switch (category)
            {
                case OptionsCategory.Game: return GameRows();
                case OptionsCategory.Display: return DisplayRows();
                case OptionsCategory.Audio: return AudioRows();
                case OptionsCategory.Interface: return InterfaceRows();
                case OptionsCategory.Accessibility: return AccessibilityRows();
                default: return new List<OptionEntry>();
            }
        }

        /// <summary>Resets every row of <paramref name="category"/> to its default.</summary>
        public static void RestoreDefaults(OptionsCategory category)
        {
            if (!CanRestore(category)) return;
            foreach (var entry in For(category)) entry.Restore?.Invoke();
        }

        /// <summary>Writes every setting to disk (Options closing). All of them live in PlayerPrefs.</summary>
        public static void SaveAll() => PlayerPrefs.Save();

        /// <summary>One step from <paramref name="value"/> on the grid min + k × step, clamped.</summary>
        public static float StepValue(float value, float step, int direction, float min, float max)
        {
            if (step <= 0f) return Mathf.Clamp(value, min, max);
            float k = Mathf.Round((value - min) / step) + Math.Sign(direction);
            float next = min + k * step;
            // Round away float noise (0.05 steps) so the stored value and its label agree.
            next = Mathf.Round(next * 10000f) / 10000f;
            return Mathf.Clamp(next, min, max);
        }

        /// <summary>Previous / next index, wrapping; 0 when there is nothing to cycle.</summary>
        public static int Cycle(int index, int count, int direction)
        {
            if (count <= 0) return 0;
            int next = (index + Math.Sign(direction)) % count;
            return next < 0 ? next + count : next;
        }

        public static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)} %";

        // ── Rows ────────────────────────────────────────────────────────────────

        private static List<OptionEntry> GameRows() => new()
        {
            Slider("Mouse sensitivity", "How far the camera turns for a movement of the mouse.",
                CameraSettings.MIN_SENSITIVITY, CameraSettings.MAX_SENSITIVITY, 0.05f,
                () => CameraSettings.Sensitivity, CameraSettings.SetSensitivity, CameraSettings.DEFAULT_SENSITIVITY),
            Toggle("Invert camera Y", "Moving the mouse up makes the camera look down.",
                () => CameraSettings.InvertY, CameraSettings.SetInvertY, CameraSettings.DEFAULT_INVERT_Y),
        };

        private static List<OptionEntry> DisplayRows()
        {
            List<Vector2Int> sizes = null;
            List<string> sizeLabels = null;
            void LoadSizes()
            {
                if (sizes != null) return;
                sizes = DisplaySettings.AvailableSizes();
                sizeLabels = new List<string>(sizes.Count);
                foreach (var s in sizes) sizeLabels.Add(DisplaySettings.Format(s));
            }

            return new List<OptionEntry>
            {
                new OptionEntry
                {
                    Label = "Resolution", Kind = OptionKind.Choice,
                    Description = "The size of the picture, in pixels.",
                    Choices = () => { LoadSizes(); return sizeLabels; },
                    GetIndex = () => { LoadSizes(); return Math.Max(0, DisplaySettings.IndexOf(sizes, DisplaySettings.Resolution)); },
                    SetIndex = i => { LoadSizes(); if (i >= 0 && i < sizes.Count) DisplaySettings.SetResolution(sizes[i]); },
                    StepsText = "The sizes this screen offers",
                    Restore = () => DisplaySettings.SetResolution(DisplaySettings.DefaultResolution),
                },
                new OptionEntry
                {
                    Label = "Window mode", Kind = OptionKind.Choice,
                    Description = "Fullscreen covers the screen with a borderless window. Exclusive fullscreen takes the " +
                                  "screen over. Windowed plays in a window you can move.",
                    Choices = () => DisplaySettings.WindowModeLabels,
                    GetIndex = () => (int)DisplaySettings.WindowMode,
                    SetIndex = i => DisplaySettings.SetWindowMode(DisplaySettings.ClampWindowMode(i)),
                    Restore = () => DisplaySettings.SetWindowMode(DisplaySettings.DEFAULT_WINDOW_MODE),
                },
                Slider("Text size", "Only the text grows: rows get taller, cards wider, and every panel stays in its place.",
                    UiScaleSettings.MIN_TEXT_SCALE, UiScaleSettings.MAX_TEXT_SCALE, 0.05f,
                    UiScaleSettings.GetTextScale, UiScaleSettings.SetTextScale, UiScaleSettings.DEFAULT_TEXT_SCALE,
                    OptionPreview.TextSize),
                Slider("HUD scale", "Size of the bars, the quick bar, the clock, the compass and the messages on the right.",
                    UiScaleSettings.MIN_HUD_SCALE, UiScaleSettings.MAX_HUD_SCALE, 0.05f,
                    UiScaleSettings.GetHudScale, UiScaleSettings.SetHudScale, UiScaleSettings.DEFAULT_HUD_SCALE),
            };
        }

        private static List<OptionEntry> AudioRows() => new()
        {
            Slider("Music", "Volume of the music.", 0f, 1f, 0.05f,
                MusicVolumeSettings.Get, MusicVolumeSettings.Set, MusicVolumeSettings.DEFAULT_VOLUME),
            Slider("Effects", "Volume of the sound effects: steps, blows, doors, the interface.", 0f, 1f, 0.05f,
                SfxVolumeSettings.Get, SfxVolumeSettings.Set, SfxVolumeSettings.DEFAULT_VOLUME),
            Slider("Voices", "Volume of what people say. At 0 their lines are only written, as subtitles.", 0f, 1f, 0.05f,
                VoiceVolumeSettings.Get, VoiceVolumeSettings.Set, VoiceVolumeSettings.DEFAULT_VOLUME),
        };

        /// <summary>Interface rows, in <see cref="HudElementSettings.All"/> order.</summary>
        private static List<OptionEntry> InterfaceRows()
        {
            var rows = new List<OptionEntry>();
            foreach (var element in HudElementSettings.All)
            {
                var e = element;
                rows.Add(Toggle(HudLabel(e), HudDescription(e), () => HudElementSettings.IsOn(e), on => HudElementSettings.Set(e, on), true));
            }
            return rows;
        }

        public static string HudLabel(HudElement element) => element switch
        {
            HudElement.Vitals => "Vitals",
            HudElement.QuickBar => "Quick bar",
            HudElement.Toasts => "Toasts",
            HudElement.FocusNames => "Focus names",
            HudElement.Prompts => "Prompts",
            HudElement.QuestBanner => "Quest banner",
            HudElement.StatusIcons => "Status icons",
            HudElement.Clock => "Clock",
            HudElement.Compass => "Compass",
            _ => element.ToString(),
        };

        private static string HudDescription(HudElement element) => element switch
        {
            HudElement.Vitals => "Health, stamina and experience bars, bottom left.",
            HudElement.QuickBar => "The six quick bar slots, bottom right.",
            HudElement.Toasts => "Messages on the right edge: experience, things received, refusals, quest progress.",
            HudElement.FocusNames => "Names and health bars over the people and creatures in front of you.",
            HudElement.Prompts => "The key and the verb on what you look at, such as [E] Talk.",
            HudElement.QuestBanner => "The quest's name at the top when a quest starts, is done or fails.",
            HudElement.StatusIcons => "What affects you (a meal, a potion) above the health bar, with the time left.",
            HudElement.Clock => "The time of day, top right.",
            HudElement.Compass => "Which way you look, beside the clock.",
            _ => string.Empty,
        };

        private static List<OptionEntry> AccessibilityRows() => new()
        {
            Toggle("Subtitles", "Lines spoken in the world, written at the bottom of the screen.",
                () => SubtitleSettings.Enabled, SubtitleSettings.SetEnabled, SubtitleSettings.DEFAULT_ENABLED, OptionPreview.Subtitle),
            new OptionEntry
            {
                Label = "Subtitle size", Kind = OptionKind.Choice,
                Description = "Size of the subtitles.",
                StepsText = "Small 20 · Medium 25 · Large 32 · Huge 40",
                Preview = OptionPreview.Subtitle,
                Choices = () => SubtitleSettings.SizeLabels,
                GetIndex = () => (int)SubtitleSettings.Size,
                SetIndex = i => SubtitleSettings.SetSize(SubtitleSettings.ClampSize(i)),
                Restore = () => SubtitleSettings.SetSize(SubtitleSettings.DEFAULT_SIZE),
            },
            Slider("Subtitle background", "How dark the backing behind the subtitles is.", 0f, 1f, 0.05f,
                () => SubtitleSettings.Background, SubtitleSettings.SetBackground, SubtitleSettings.DEFAULT_BACKGROUND,
                OptionPreview.Subtitle),
            Toggle("Speaker names", "The speaker's name above each subtitle.",
                () => SubtitleSettings.SpeakerNames, SubtitleSettings.SetSpeakerNames, SubtitleSettings.DEFAULT_SPEAKER_NAMES,
                OptionPreview.Subtitle),
            Toggle("Show barks", "Remarks people make as you pass: warnings, alerts, taunts. Lines of the story always show.",
                () => SubtitleSettings.ShowBarks, SubtitleSettings.SetShowBarks, SubtitleSettings.DEFAULT_SHOW_BARKS,
                OptionPreview.Subtitle),
            Toggle("Pause while menus are open", "The game also stops while a tab (Inventory, Journal…) or a container, " +
                   "trade, give or crafting screen is open. Conversations never pause.",
                () => MenuPauseSettings.Enabled, MenuPauseSettings.SetEnabled, MenuPauseSettings.DEFAULT_ENABLED),
        };

        private static OptionEntry Slider(string label, string description, float min, float max, float step,
                                          Func<float> get, Action<float> set, float defaultValue,
                                          OptionPreview preview = OptionPreview.None) => new()
        {
            Label = label, Kind = OptionKind.Slider, Description = description, Preview = preview,
            Min = min, Max = max, Step = step, Get = get, Set = set, Format = Percent,
            Restore = () => set(defaultValue),
        };

        private static OptionEntry Toggle(string label, string description, Func<bool> get, Action<bool> set, bool defaultValue,
                                          OptionPreview preview = OptionPreview.None) => new()
        {
            Label = label, Kind = OptionKind.Choice, Description = description, Preview = preview,
            Choices = () => OnOff, GetIndex = () => get() ? 1 : 0, SetIndex = i => set(i == 1),
            Restore = () => set(defaultValue),
        };

        // ── Controls (read-only) ────────────────────────────────────────────────

        /// <summary>One Controls row: the actions it shows (several = a range such as 1 – 9), its label and card text.</summary>
        public readonly struct ControlRow
        {
            public readonly string Map;
            public readonly string[] Actions;
            public readonly string Label;
            public readonly string Description;
            /// <summary>Shown instead of the binding (usage bindings such as {Submit} have no key name).</summary>
            public readonly string FixedKey;

            public ControlRow(string map, string label, string description, string fixedKey, params string[] actions)
            {
                Map = map;
                Label = label;
                Description = description;
                FixedKey = fixedKey;
                Actions = actions;
            }
        }

        private static string[] Range(string prefix, int from, int to)
        {
            var names = new string[to - from + 1];
            for (int i = from; i <= to; i++) names[i - from] = prefix + i;
            return names;
        }

        private static string[] DialogueKeys()
        {
            var names = new List<string>(Range("DialogueOption", 1, 9)) { "DialogueOption0" };
            return names.ToArray();
        }

        /// <summary>Every keyboard / mouse action shown in Controls, in screen order (no pointer-position or debug actions).</summary>
        public static readonly ControlRow[] ControlRows =
        {
            new("Player", "Move", "Walk in any direction.", "W A S D · Arrows", "Move"),
            new("Player", "Look", "Turn the camera around you.", "Mouse", "Look"),
            new("UI", "Zoom", "Bring the camera closer or farther.", "Mouse wheel", "ScrollWheel"),
            new("Player", "Sprint", "Run while held; it uses stamina.", null, "Sprint"),
            new("Player", "Jump", "Jump.", null, "Jump"),
            new("Player", "Sneak", "Crouch and move quietly; press again to stand.", null, "Crouch"),
            new("Player", "Dodge", "Roll out of the way, toward where you move.", null, "Dodge"),
            new("Player", "Attack", "Strike with what you hold, or with your fists.", null, "Attack"),
            new("Player", "Block", "Raise your guard while held.", null, "Block"),
            new("Player", "Draw weapon", "Draw or put away your weapon.", null, "DrawWeapon"),
            new("Player", "Torch", "Take a torch you carry in hand, or put it away.", null, "Torch"),
            new("Player", "Lock on", "Keep the camera on the enemy in front of you.", null, "LockOn"),
            new("Player", "Execute", "Finish off someone lying at your feet.", null, "Execute"),
            new("Player", "Interact", "Talk, take, open: the verb shown on the prompt.", null, "Interact"),
            new("Player", "Quick bar", "Use what sits in that quick bar slot.", null, Range("ActionBar", 1, 6)),
            new("Player", "Inventory", "Open or close the Inventory.", null, "InventoryToggle"),
            new("Player", "Journal", "Open or close the Journal.", null, "QuestLogToggle"),
            new("Player", "Glossary", "Open or close the Glossary.", null, "GlossaryToggle"),
            new("Player", "Stats", "Open or close the Stats.", null, "CharacterStatsToggle"),
            new("Player", "Skills", "Open or close the Skills.", null, "SkillsToggle"),
            new("Player", "Factions", "Open or close the Factions.", null, "FactionsToggle"),
            new("Player", "Map", "Open or close the Map, when you carry one.", null, "MapToggle"),
            new("Player", "Quick save", "Save at once in the quick save slot.", null, "QuickSave"),
            new("Player", "Quick load", "Load the quick save.", null, "QuickLoad"),
            new("UI", "Menu / back", "Open the Esc menu in play; close a screen or go back in one.", "Esc", "Cancel"),
            new("UI", "Confirm", "Accept the confirm card.", "Enter", "Submit"),
            new("UI", "Menu moves", "Move through the rows of a menu or a list.", "W A S D · Arrows", "Navigate"),
            new("UI", "Item menu", "In a list of items: open the menu of the one under the pointer (use, equip, drop…).", null, "RightClick"),
            new("UI", "Dialogue options", "Pick a line in a conversation: 1 to 9, then 0 for the tenth.", null, DialogueKeys()),
            new("UI", "Continue dialogue", "Go on to the next line of a conversation.", null, "DialogueAdvance"),
            new("UI", "Take all", "Take everything from a container.", null, "TakeAll"),
            new("UI", "Ten at a time", "Held with a click on Take, Put, Buy or Sell: moves ten at once.", null, "BulkModifier"),
            new("UI", "Whole map", "Show the whole map again.", null, "MapHome"),
        };

        /// <summary>A binding's display name in plain words ("LMB" → "Left mouse", the four arrows → "Arrows").</summary>
        public static string FormatKeyName(string display)
        {
            if (string.IsNullOrEmpty(display)) return string.Empty;
            switch (display)
            {
                case "LMB": case "Left Button": return "Left mouse";
                case "RMB": case "Right Button": return "Right mouse";
                case "MMB": case "Middle Button": return "Middle mouse";
            }
            if (display.Contains("Arrow") && display.Split('/').Length == 4) return "Arrows";
            return display;
        }

        /// <summary>
        /// The key text of a row from the display names of each action's bindings (in order): duplicates dropped, names
        /// joined with " · "; a range of actions shows its first and last key ("1 – 9").
        /// </summary>
        public static string FormatKeys(IReadOnlyList<IReadOnlyList<string>> perAction)
        {
            if (perAction == null || perAction.Count == 0) return string.Empty;
            if (perAction.Count > 1)
            {
                string first = FirstName(perAction[0]), last = FirstName(perAction[perAction.Count - 1]);
                return first.Length > 0 && last.Length > 0 ? $"{first} – {last}" : first + last;
            }
            var seen = new HashSet<string>();
            var sb = new StringBuilder();
            foreach (var raw in perAction[0])
            {
                string name = FormatKeyName(raw);
                if (name.Length == 0 || !seen.Add(name)) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(name);
            }
            return sb.ToString();
        }

        private static string FirstName(IReadOnlyList<string> names)
        {
            if (names == null) return string.Empty;
            foreach (var raw in names)
            {
                string name = FormatKeyName(raw);
                if (name.Length > 0) return name;
            }
            return string.Empty;
        }
    }
}
