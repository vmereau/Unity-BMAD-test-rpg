using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Options (UX 38A, spec-options-screen), in the Esc menu column and the main menu column: category words Game ·
    /// Display · Audio · Controls · Interface · Accessibility, the category's rows (<see cref="OptionRowUI"/>, from
    /// <see cref="OptionsCatalog"/>) in a scrolling list, and a framed card beside the picked row that explains the
    /// setting, with a live preview for the subtitle rows and the text size. A change applies at once (each settings class
    /// broadcasts it); everything is written to disk when Options closes. Restore defaults resets the shown category
    /// after the host's confirm card. Controls lists every keyboard / mouse action with its key, read-only.
    /// Implements <see cref="IScreenPanel"/> (the host owns the cursor). Layout: <c>MenusSlateLayoutBuilder.BuildOptions</c>.
    /// </summary>
    public class OptionsUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[Options]";
        private const string KEYBOARD_GROUP = "Keyboard&Mouse";
        private const string SAMPLE_SPEAKER = "Dock guard";
        private const string SAMPLE_LINE = "Keep moving. The Warden doesn't pay me to watch you stand about.";

        [Header("Category words (in OptionsCategory order; the open one is non-interactable with its ActiveBar shown)")]
        [SerializeField] private Button[] _categoryWords = new Button[6];

        [Header("Rows")]
        [SerializeField] private OptionRowUI _rowPrefab;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private RectTransform _rowsRoot;

        [Header("Footer")]
        [SerializeField] private Button _restoreButton;
        [Tooltip("The host's confirm card (Esc menu / main menu): Restore defaults asks through it.")]
        [SerializeField] private ConfirmDialogUI _confirmDialog;

        [Header("Card (child of this block; its x is set by the builder, its top follows the picked row)")]
        [SerializeField] private RectTransform _card;
        [SerializeField] private TMP_Text _cardTitle;
        [SerializeField] private TMP_Text _cardSteps;
        [SerializeField] private TMP_Text _cardDescription;
        [SerializeField] private TMP_Text _cardNote;
        [SerializeField] private GameObject _textPreview;
        [SerializeField] private GameObject _subtitlePreview;
        [SerializeField] private SpeechBubbleEntryUI _subtitleSample;
        [SerializeField] private TMP_Text _subtitlePreviewLine;
        [Tooltip("Pixels from this block's top: the card stays inside the screen (y 20–1060 with the block at y 52).")]
        [SerializeField] private float _cardMinTop = -32f;
        [SerializeField] private float _cardMaxBottom = 1008f;

        private readonly List<OptionRowUI> _rows = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private OptionsCategory _category = OptionsCategory.Game;
        private OptionRowUI _picked;
        private bool _cardDirty = true;
        private bool _wired;
        private InputSystem_Actions _controlsInput;
        private Coroutine _reselect;

        public OptionsCategory Category => _category;

        private void Awake()
        {
            if (_rowPrefab == null || _rowsRoot == null) GameLog.Error(TAG, "_rowPrefab or _rowsRoot not assigned — no rows");
            if (_card == null) GameLog.Warn(TAG, "_card not assigned — no explaining card");
            if (_confirmDialog == null) GameLog.Warn(TAG, "_confirmDialog not assigned — Restore defaults won't ask first");
            Wire();
        }

        private void OnEnable()
        {
            UiScaleSettings.TextScaleChanged += HandleTextScaleChanged;
            _cardDirty = true;
        }

        private void OnDisable()
        {
            UiScaleSettings.TextScaleChanged -= HandleTextScaleChanged;
            if (_reselect != null) { StopCoroutine(_reselect); _reselect = null; }
        }

        private void OnDestroy()
        {
            _controlsInput?.Dispose();
            _controlsInput = null;
        }

        public void OnScreenOpen()
        {
            ShowCategory(OptionsCategory.Game);
        }

        public void OnScreenClose()
        {
            OptionsCatalog.SaveAll();
        }

        /// <summary>Shows <paramref name="category"/> with row <paramref name="pickedIndex"/> picked (edit-mode previews too).</summary>
        public void Paint(OptionsCategory category, int pickedIndex) => Paint(category, pickedIndex, UiScaleSettings.GetTextScale());

        /// <summary><see cref="Paint(OptionsCategory,int)"/> at a given text size (layout captures).</summary>
        public void Paint(OptionsCategory category, int pickedIndex, float textScale)
        {
            Wire();
            ShowCategory(category, pickedIndex);
            _cardDirty = true;
            PlaceCard(textScale);
        }

        public void ShowCategory(OptionsCategory category) => ShowCategory(category, 0);

        private void ShowCategory(OptionsCategory category, int pickedIndex)
        {
            _category = category;
            for (int i = 0; i < _categoryWords.Length; i++)
            {
                var word = _categoryWords[i];
                if (word == null) continue;
                bool open = i == (int)category;
                word.interactable = !open;
                var bar = word.transform.Find("ActiveBar");
                if (bar != null) bar.gameObject.SetActive(open);
            }
            if (_restoreButton != null) _restoreButton.gameObject.SetActive(OptionsCatalog.CanRestore(category));

            var entries = category == OptionsCategory.Controls ? ControlsRows() : OptionsCatalog.For(category);
            BindRows(entries);
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
            if (_rows.Count == 0 || entries.Count == 0) { Pick(null); return; }
            Pick(_rows[Mathf.Clamp(pickedIndex, 0, entries.Count - 1)]);
        }

        private void BindRows(List<OptionEntry> entries)
        {
            if (_rowPrefab == null || _rowsRoot == null) return;
            while (_rows.Count < entries.Count)
            {
                var row = Instantiate(_rowPrefab, _rowsRoot);
                row.name = $"OptionRow{_rows.Count}";
                _rows.Add(row);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < entries.Count;
                if (_rows[i].gameObject.activeSelf != used) _rows[i].gameObject.SetActive(used);
                if (used) _rows[i].Bind(entries[i], HandleRowPicked, HandleRowChanged);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rowsRoot);
        }

        private void Pick(OptionRowUI row)
        {
            if (_picked != null && _picked != row) _picked.SetPicked(false);
            _picked = row;
            if (row != null)
            {
                row.SetPicked(true);
                var system = EventSystem.current;
                if (Application.isPlaying && system != null && system.currentSelectedGameObject != row.gameObject)
                    system.SetSelectedGameObject(row.gameObject); // OnSelect → HandleRowPicked → no-op (already picked)
                EnsureVisible(row);
            }
            PaintCard();
        }

        private void HandleRowPicked(OptionRowUI row)
        {
            if (row != _picked) Pick(row);
        }

        // Some rows depend on others (a restore, the resolution list): repaint every value, then the card.
        private void HandleRowChanged(OptionRowUI row)
        {
            foreach (var r in _rows)
                if (r != row && r.gameObject.activeSelf) r.Refresh();
            if (row == _picked) PaintCard();
        }

        private void HandleTextScaleChanged(float _) => _cardDirty = true;

        // ── Card ────────────────────────────────────────────────────────────────

        private void PaintCard()
        {
            _cardDirty = true;
            if (_card == null) return;
            var entry = _picked != null ? _picked.Entry : null;
            _card.gameObject.SetActive(entry != null);
            if (entry == null) return;

            if (_cardTitle != null) _cardTitle.text = entry.Label;
            if (_cardSteps != null)
            {
                string steps = entry.Steps;
                _cardSteps.text = steps;
                _cardSteps.gameObject.SetActive(!string.IsNullOrEmpty(steps));
            }
            if (_cardDescription != null) _cardDescription.text = entry.Description ?? string.Empty;
            if (_cardNote != null)
            {
                _cardNote.text = entry.Note ?? string.Empty;
                _cardNote.gameObject.SetActive(!string.IsNullOrEmpty(entry.Note));
            }
            if (_textPreview != null) _textPreview.SetActive(entry.Preview == OptionPreview.TextSize);
            if (_subtitlePreview != null) _subtitlePreview.SetActive(entry.Preview == OptionPreview.Subtitle);
            if (entry.Preview == OptionPreview.Subtitle) PaintSubtitlePreview();
        }

        // The sample is a SpeechBubble.prefab entry drawn with the live settings, exactly as a bark in play.
        private void PaintSubtitlePreview()
        {
            bool on = SubtitleSettings.Enabled, barks = SubtitleSettings.ShowBarks;
            if (_subtitleSample != null)
            {
                _subtitleSample.SetVisible(on && barks);
                if (on && barks)
                {
                    _subtitleSample.ApplySettings();
                    _subtitleSample.SetText(SAMPLE_SPEAKER, SAMPLE_LINE);
                    _subtitleSample.SetAlpha(1f);
                }
            }
            if (_subtitlePreviewLine != null)
            {
                string line = !on ? "Subtitles are off." : !barks ? "Barks are hidden; lines of the story still show." : string.Empty;
                _subtitlePreviewLine.text = line;
                _subtitlePreviewLine.gameObject.SetActive(line.Length > 0);
            }
        }

        // Layout follow: the card tracks the picked row through scrolling and text-size changes.
        private void LateUpdate() => PlaceCard(UiScaleSettings.GetTextScale());

        private void PlaceCard(float textScale)
        {
            if (_card == null || !_card.gameObject.activeSelf || _picked == null) return;
            if (_cardDirty)
            {
                _cardDirty = false;
                UiTextScaleGroup.FitTreeToHeight(_card, _cardMaxBottom - _cardMinTop, textScale);
            }
            RectTransform viewport = _scroll != null && _scroll.viewport != null ? _scroll.viewport : _rowsRoot;
            float rowTop = TopOf(_picked.Rect, out _);
            float listTop = rowTop, listBottom = rowTop;
            if (viewport != null) listTop = TopOf(viewport, out listBottom);
            float top = ItemRowRules.CardTop(rowTop, _card.rect.height, listTop, listBottom, _cardMinTop, _cardMaxBottom);
            if (!Mathf.Approximately(_card.anchoredPosition.y, -top))
                _card.anchoredPosition = new Vector2(_card.anchoredPosition.x, -top);
        }

        /// <summary>Top (and bottom) of a rect in pixels down from the top of this block.</summary>
        private float TopOf(RectTransform rect, out float bottom)
        {
            var root = (RectTransform)transform;
            rect.GetWorldCorners(_corners); // 0 = bottom-left, 1 = top-left
            float rootTop = root.rect.yMax;
            bottom = rootTop - root.InverseTransformPoint(_corners[0]).y;
            return rootTop - root.InverseTransformPoint(_corners[1]).y;
        }

        // Keyboard picks scroll the list so the picked row is fully shown.
        private void EnsureVisible(OptionRowUI row)
        {
            if (_scroll == null || _scroll.viewport == null || _rowsRoot == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rowsRoot);
            float viewH = _scroll.viewport.rect.height;
            float contentH = _rowsRoot.rect.height;
            if (contentH <= viewH) return;
            float rowTop = -row.Rect.anchoredPosition.y - row.Rect.rect.height * (1f - row.Rect.pivot.y);
            float rowBottom = rowTop + row.Rect.rect.height;
            float scroll = _rowsRoot.anchoredPosition.y;
            if (rowTop < scroll) scroll = rowTop;
            else if (rowBottom > scroll + viewH) scroll = rowBottom - viewH;
            scroll = Mathf.Clamp(scroll, 0f, contentH - viewH);
            _rowsRoot.anchoredPosition = new Vector2(_rowsRoot.anchoredPosition.x, scroll);
        }

        // ── Restore defaults ────────────────────────────────────────────────────

        private void HandleRestoreClicked()
        {
            var category = _category;
            if (!OptionsCatalog.CanRestore(category)) return;
            if (_confirmDialog == null)
            {
                Restore(category);
                return;
            }
            _confirmDialog.Show(OptionsCatalog.RestorePrompt(category), "Restore", () => Restore(category), ReselectSoon);
        }

        private void Restore(OptionsCategory category)
        {
            OptionsCatalog.RestoreDefaults(category);
            GameLog.Info(TAG, $"{category} settings restored to their defaults");
            int index = _picked != null ? _rows.IndexOf(_picked) : 0;
            ShowCategory(category, Mathf.Max(0, index));
            ReselectSoon();
        }

        // The confirm card cleared the selection; give it back to the picked row a frame later, so the Enter that closed
        // the card is not taken by the row.
        private void ReselectSoon()
        {
            if (!isActiveAndEnabled || !Application.isPlaying) return;
            if (_reselect != null) StopCoroutine(_reselect);
            _reselect = StartCoroutine(ReselectCoroutine());
        }

        private IEnumerator ReselectCoroutine()
        {
            yield return null;
            _reselect = null;
            var system = EventSystem.current;
            if (_picked != null && system != null && _picked.isActiveAndEnabled) system.SetSelectedGameObject(_picked.gameObject);
        }

        // ── Controls (read-only) ────────────────────────────────────────────────

        private List<OptionEntry> ControlsRows()
        {
            var rows = new List<OptionEntry>(OptionsCatalog.ControlRows.Length);
            _controlsInput ??= new InputSystem_Actions();
            foreach (var row in OptionsCatalog.ControlRows)
            {
                string keys = row.FixedKey;
                if (keys == null)
                {
                    var perAction = new List<IReadOnlyList<string>>(row.Actions.Length);
                    foreach (string name in row.Actions)
                    {
                        var action = _controlsInput.asset.FindAction($"{row.Map}/{name}", throwIfNotFound: false);
                        if (action == null) GameLog.Warn(TAG, $"Controls: action {row.Map}/{name} not found");
                        perAction.Add(action != null ? KeyboardNames(action) : (IReadOnlyList<string>)Array.Empty<string>());
                    }
                    keys = OptionsCatalog.FormatKeys(perAction);
                }
                rows.Add(new OptionEntry
                {
                    Label = row.Label,
                    Kind = OptionKind.Key,
                    Description = row.Description,
                    Note = OptionsCatalog.KeysNote,
                    KeyText = keys,
                });
            }
            if (!Application.isPlaying)
            {
                // Edit-mode previews: OnDestroy never runs and Dispose() calls Destroy, refused outside Play.
                UnityEngine.Object.DestroyImmediate(_controlsInput.asset);
                _controlsInput = null;
            }
            return rows;
        }

        /// <summary>Display names of the action's keyboard / mouse bindings, a composite counted once.</summary>
        private static List<string> KeyboardNames(InputAction action)
        {
            var names = new List<string>();
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isPartOfComposite) continue;
                bool keyboard = false;
                if (binding.isComposite)
                {
                    for (int j = i + 1; j < bindings.Count && bindings[j].isPartOfComposite; j++)
                        keyboard |= InKeyboardGroup(bindings[j]);
                }
                else keyboard = InKeyboardGroup(binding);
                if (keyboard) names.Add(action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions)); // "E", not "Hold E"
            }
            return names;
        }

        private static bool InKeyboardGroup(InputBinding binding)
        {
            if (string.IsNullOrEmpty(binding.groups)) return false;
            foreach (string group in binding.groups.Split(InputBinding.Separator))
                if (group == KEYBOARD_GROUP) return true;
            return false;
        }

        // ── Wiring ──────────────────────────────────────────────────────────────

        private void Wire()
        {
            if (_wired) return;
            _wired = true;
            for (int i = 0; i < _categoryWords.Length; i++)
            {
                if (_categoryWords[i] == null) continue;
                var category = (OptionsCategory)i;
                _categoryWords[i].onClick.AddListener(() => ShowCategory(category));
            }
            if (_restoreButton != null) _restoreButton.onClick.AddListener(HandleRestoreClicked);
        }
    }
}
