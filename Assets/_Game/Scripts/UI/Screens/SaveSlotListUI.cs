using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Save / load list (Slate &amp; Bone 27C; <c>SaveSlotList.prefab</c>, shared by the Game Menu and the start menu): a
    /// title, the Save · Load words that switch the mode, then one <see cref="SaveSlotEntryUI"/> row per slot with the
    /// capture of the moment of saving. Picking a row shows its verbs on it: Load (valid saves) or Save, plus Delete on
    /// existing slots. Save mode lists the manual slots only (quick / auto are written by F5 / autosave). In game, load
    /// and overwrite ask through the confirm card (Enter allowed); Delete asks as a permanent loss (Enter ignored).
    /// </summary>
    public class SaveSlotListUI : MonoBehaviour
    {
        private const string TAG = "[SaveSlotList]";

        public enum Mode { Save, Load }

        [SerializeField] private TMP_Text _titleText;
        [Header("Mode words")]
        [SerializeField] private Button _saveWord;
        [SerializeField] private GameObject _saveWordBar;
        [SerializeField] private Button _loadWord;
        [SerializeField] private GameObject _loadWordBar;
        [Header("Rows")]
        [SerializeField] private Transform _rowContainer;
        [SerializeField] private SaveSlotEntryUI _rowPrefab;
        [SerializeField] private ConfirmDialogUI _confirmDialog;
        [Tooltip("Region names for saves made before the name was stored in them.")]
        [SerializeField] private RegionCatalogSO _regionCatalog;

        private Mode _mode;
        private Action<string> _onLoad;
        private string _pickedSlot;
        private readonly List<SaveSlotEntryUI> _rows = new();
        private readonly List<Texture2D> _thumbnails = new();

        public Mode CurrentMode => _mode;

        private void Awake()
        {
            if (_saveWord != null) _saveWord.onClick.AddListener(() => SwitchMode(Mode.Save));
            if (_loadWord != null) _loadWord.onClick.AddListener(() => SwitchMode(Mode.Load));
        }

        private void OnDestroy() => ReleaseThumbnails();

        /// <summary>
        /// Shows the list. With <paramref name="onLoad"/> (start menu), Load calls it with the slot id at once instead of
        /// confirming and calling <see cref="SaveSystem.Load"/> (there's no running game to lose); the Save word is hidden.
        /// </summary>
        public void Show(Mode mode, Action<string> onLoad = null)
        {
            _mode = onLoad != null ? Mode.Load : mode;
            _onLoad = onLoad;
            _pickedSlot = null;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            ReleaseThumbnails();
        }

        private void SwitchMode(Mode mode)
        {
            if (mode == _mode) return;
            if (mode == Mode.Save && !CanSave()) return;
            _mode = mode;
            _pickedSlot = null;
            Refresh();
        }

        private static bool CanSave() => SaveSystem.Instance != null && SaveSystem.Instance.CanSave(out _);

        private void Refresh()
        {
            if (_titleText != null) _titleText.text = _mode == Mode.Save ? "Save game" : "Load game";
            PaintModeWords();

            if (_rowContainer == null || _rowPrefab == null)
            {
                GameLog.Error(TAG, "_rowContainer or _rowPrefab not assigned — slot list can't be built");
                return;
            }

            for (int i = _rowContainer.childCount - 1; i >= 0; i--)
                Destroy(_rowContainer.GetChild(i).gameObject);
            _rows.Clear();
            ReleaseThumbnails();

            foreach (var slot in SaveFileStore.ListSlots())
            {
                bool isManual = slot.slotId.StartsWith(GameConstants.SAVE_MANUAL_SLOT_PREFIX, StringComparison.Ordinal);
                if (_mode == Mode.Save && !isManual) continue;

                var row = Instantiate(_rowPrefab, _rowContainer, false);
                string slotId = slot.slotId;
                bool exists = slot.exists;
                Texture2D picture = slot.isValid && slot.meta != null ? SaveThumbnail.Decode(slot.meta.thumbnail) : null;
                if (picture != null) _thumbnails.Add(picture);
                string verb = _mode == Mode.Save ? "Save" : slot.isValid ? "Load" : null;

                row.Bind(slotId, FormatSlotLabel(slotId), FormatDetails(slot, _regionCatalog), !slot.isValid, picture,
                    verb, exists,
                    () => Pick(slotId),
                    () => HandlePrimary(slotId, exists),
                    () => HandleDeleteClicked(slotId));
                row.SetPicked(slotId == _pickedSlot);
                _rows.Add(row);
            }
        }

        private void PaintModeWords()
        {
            bool inMenu = _onLoad == null;
            if (_saveWord != null)
            {
                _saveWord.gameObject.SetActive(inMenu);
                bool canSave = inMenu && CanSave();
                PaintWord(_saveWord, _saveWordBar, _mode == Mode.Save, canSave);
            }
            if (_loadWord != null) PaintWord(_loadWord, _loadWordBar, _mode == Mode.Load, true);
        }

        // Active word: bone over its bar, not clickable. Idle: grey, bone on hover. Unavailable: greyed, not clickable.
        private static void PaintWord(Button word, GameObject bar, bool active, bool available)
        {
            var colors = word.colors;
            colors.normalColor = UiSlate.TextSecond;
            colors.highlightedColor = UiSlate.Bone;
            colors.pressedColor = UiSlate.Bone;
            colors.selectedColor = UiSlate.TextSecond;
            colors.disabledColor = active ? UiSlate.Bone : UiSlate.Disabled;
            word.colors = colors;
            word.interactable = !active && available;
            if (bar != null) bar.SetActive(active);
        }

        private void Pick(string slotId)
        {
            _pickedSlot = slotId;
            foreach (var row in _rows) row.SetPicked(row.SlotId == slotId);
        }

        private void HandlePrimary(string slotId, bool exists)
        {
            string label = FormatSlotLabel(slotId);
            if (_mode == Mode.Save)
            {
                if (exists) Confirm($"Overwrite {label}? The game saved there will be lost.", "Overwrite", () => SaveTo(slotId));
                else SaveTo(slotId);
            }
            else if (_onLoad != null)
            {
                _onLoad(slotId);
            }
            else
            {
                Confirm($"Load {label}? Unsaved progress will be lost.", "Load", () => SaveSystem.Instance?.Load(slotId));
            }
        }

        private void HandleDeleteClicked(string slotId)
        {
            Confirm($"Delete {FormatSlotLabel(slotId)}? It cannot be undone.", "Delete", () =>
            {
                if (!SaveFileStore.TryDelete(slotId, out var error))
                    GameLog.Warn(TAG, $"Delete '{slotId}' failed: {error}");
                Refresh();
            }, permanent: true);
        }

        private void SaveTo(string slotId)
        {
            if (SaveSystem.Instance == null)
            {
                GameLog.Error(TAG, "No SaveSystem instance — can't save");
                return;
            }
            SaveSystem.Instance.Save(slotId); // raises its own success / error notification
            Refresh();
        }

        private void Confirm(string message, string verb, Action onYes, bool permanent = false)
        {
            if (_confirmDialog != null) _confirmDialog.Show(message, verb, onYes, null, permanent);
            else onYes();
        }

        private void ReleaseThumbnails()
        {
            foreach (var texture in _thumbnails) SaveThumbnail.DestroyTexture(texture);
            _thumbnails.Clear();
        }

        // ── Formatting (static for tests) ─────────────────────────────────────

        /// <summary>"Quicksave", "Autosave", "Slot 3" (unknown ids are returned as-is).</summary>
        public static string FormatSlotLabel(string slotId)
        {
            if (slotId == GameConstants.SAVE_SLOT_QUICK) return "Quicksave";
            if (slotId == GameConstants.SAVE_SLOT_AUTO) return "Autosave";
            if (slotId != null && slotId.StartsWith(GameConstants.SAVE_MANUAL_SLOT_PREFIX, StringComparison.Ordinal))
                return "Slot " + slotId.Substring(GameConstants.SAVE_MANUAL_SLOT_PREFIX.Length);
            return slotId;
        }

        /// <summary>The region the player reads: the name stored in the save, else the catalog's name for its scene.</summary>
        public static string RegionName(SaveMeta meta, RegionCatalogSO catalog)
        {
            if (meta == null) return RegionCatalogSO.UNKNOWN_PLACE;
            bool stored = !string.IsNullOrEmpty(meta.regionName) && meta.regionName != RegionCatalogSO.UNKNOWN_PLACE;
            return stored ? meta.regionName : RegionCatalogSO.DisplayName(catalog, meta.region);
        }

        /// <summary>"{region} · Level {n} · {local date/time} · played {h:mm}", "Empty" or "Corrupted — {error}".</summary>
        public static string FormatDetails(SlotInfo slot, RegionCatalogSO catalog)
        {
            if (!slot.exists) return "Empty";
            if (!slot.isValid || slot.meta == null) return $"Corrupted — {slot.error}";

            var meta = slot.meta;
            return $"{RegionName(meta, catalog)} · Level {meta.playerLevel} · {FormatTimestamp(meta.savedAtUtc)} · played {FormatPlaytime(meta.playtimeSeconds)}";
        }

        public static string FormatTimestamp(string savedAtUtc)
        {
            return DateTime.TryParse(savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc)
                ? utc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
                : "?";
        }

        /// <summary>
        /// How long ago a save was made: "just now" (under a minute, or a clock set back), "1 minute ago", "N minutes
        /// ago", "1 hour ago", "N hours ago", "1 day ago", "N days ago". Null when the timestamp can't be read.
        /// </summary>
        public static string FormatAge(string savedAtUtc, DateTime nowUtc)
        {
            // A timestamp without "Z" / offset is read as UTC, as FormatTimestamp reads it.
            if (!DateTime.TryParse(savedAtUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var saved))
                return null;
            TimeSpan age = nowUtc.ToUniversalTime() - saved;
            if (age.TotalMinutes < 1d) return "just now";
            if (age.TotalHours < 1d) return Plural((int)age.TotalMinutes, "minute");
            if (age.TotalDays < 1d) return Plural((int)age.TotalHours, "hour");
            return Plural((int)age.TotalDays, "day");
        }

        private static string Plural(int count, string unit) => count == 1 ? $"1 {unit} ago" : $"{count} {unit}s ago";

        /// <summary>
        /// Death screen line: "Last save: Slot 1 · Alderath Camp · 4 minutes ago" (the age left out when the timestamp
        /// can't be read), or <see cref="NO_SAVE_LINE"/> when <paramref name="slot"/> is not a valid save.
        /// </summary>
        public static string FormatLastSave(SlotInfo? slot, RegionCatalogSO catalog, DateTime nowUtc)
        {
            if (slot == null || !slot.Value.isValid || slot.Value.meta == null) return NO_SAVE_LINE;
            var info = slot.Value;
            string line = $"Last save: {FormatSlotLabel(info.slotId)} · {RegionName(info.meta, catalog)}";
            string age = FormatAge(info.meta.savedAtUtc, nowUtc);
            return age != null ? $"{line} · {age}" : line;
        }

        public const string NO_SAVE_LINE = "No saved game";

        /// <summary>Playtime as h:mm (e.g. 3725 s → "1:02").</summary>
        public static string FormatPlaytime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 3600}:{total % 3600 / 60:00}";
        }
    }
}
