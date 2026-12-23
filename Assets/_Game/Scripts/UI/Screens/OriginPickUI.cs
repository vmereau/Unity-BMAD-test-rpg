using System;
using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Start-menu origin pick (Slate &amp; Bone 30B, MainMenu scene): one word row per <see cref="OriginCatalogSO"/> origin
    /// in the slate column (the picked row stays lit), and the picked origin as a page: its painting
    /// (<see cref="OriginSO.artwork"/>, hidden when null) beside the name, description, Bonus / Skill lines, the
    /// belongings heading with its list ("sent ahead with the Company baggage cart") or "You arrive with nothing.", and
    /// Begin. Driven by <see cref="MainMenuUI"/>: <see cref="Show"/> / <see cref="Hide"/>.
    /// </summary>
    public class OriginPickUI : MonoBehaviour
    {
        private const string TAG = "[MainMenu]";
        public const string BELONGINGS_HEADER = "Sent ahead with the Company baggage cart:";
        public const string NO_BELONGINGS_HEADER = "Belongings";
        public const string NO_BELONGINGS_TEXT = "You arrive with nothing.";
        public const string NONE = "none";

        [SerializeField] private OriginCatalogSO _catalog;
        [SerializeField] private Transform _originRowRoot;
        [Tooltip("Word row prefab (Button + SlateMenuRowUI + a TMP label).")]
        [SerializeField] private Button _originRowPrefab;
        [Tooltip("The page; hidden while no origin is picked.")]
        [SerializeField] private GameObject _page;
        [SerializeField] private TMP_Text _originNameText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _bonusText;
        [SerializeField] private TMP_Text _skillText;
        [SerializeField] private TMP_Text _belongingsHeaderText;
        [SerializeField] private TMP_Text _belongingsText;
        [Tooltip("Origin painting beside the text; hidden when the origin has no artwork (the text takes the width).")]
        [SerializeField] private Image _artworkImage;
        [SerializeField] private Button _beginButton;

        private readonly List<(SlateMenuRowUI row, OriginSO origin)> _rows = new List<(SlateMenuRowUI, OriginSO)>();
        private OriginSO _selected;
        private Action<OriginSO> _onBegin;

        private void Awake()
        {
            if (_catalog == null) GameLog.Error(TAG, "OriginPickUI: OriginCatalog not assigned — no origin can be picked");
            if (_artworkImage == null) GameLog.Warn(TAG, "OriginPickUI: Artwork Image not assigned — origin art won't show");
            BuildRows();
            GameMenuUI.Wire(_beginButton, HandleBegin);
        }

        private void BuildRows()
        {
            if (_catalog == null || _originRowRoot == null || _originRowPrefab == null) return;
            foreach (var origin in _catalog.origins)
            {
                if (origin == null) continue;
                var button = Instantiate(_originRowPrefab, _originRowRoot);
                button.name = $"Origin_{origin.originId}";
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = origin.displayName;
                var captured = origin;
                button.onClick.AddListener(() => Select(captured));
                var row = button.GetComponent<SlateMenuRowUI>();
                if (row == null) GameLog.Warn(TAG, "OriginPickUI: origin row prefab has no SlateMenuRowUI — the pick won't show");
                _rows.Add((row, origin));
            }
            var group = GetComponentInParent<UiTextScaleGroup>();
            if (group != null) group.Refresh(); // rows added after the group's OnEnable
        }

        /// <summary>Opens the panel with the default origin selected; Begin calls <paramref name="onBegin"/>.</summary>
        public void Show(Action<OriginSO> onBegin)
        {
            _onBegin = onBegin;
            gameObject.SetActive(true);
            // The default (Wretch) when it has a row, else the first row: the selection always shows.
            OriginSO initial = _catalog != null ? _catalog.DefaultOrFirst : null;
            if (_rows.Count > 0 && !_rows.Exists(r => r.origin == initial)) initial = _rows[0].origin;
            Select(initial);
        }

        public void Hide()
        {
            _onBegin = null;
            gameObject.SetActive(false);
        }

        private void Select(OriginSO origin)
        {
            _selected = origin;
            foreach (var (row, o) in _rows)
                if (row != null) row.SetPicked(o == origin);
            if (_page != null) _page.SetActive(origin != null);
            if (_originNameText != null) _originNameText.text = origin != null ? origin.displayName : string.Empty;
            if (_descriptionText != null) _descriptionText.text = origin != null ? origin.description : string.Empty;
            if (_bonusText != null) _bonusText.text = FormatBonus(origin);
            if (_skillText != null) _skillText.text = FormatSkill(origin);
            ShowBelongings(origin);
            ShowArtwork(origin != null ? origin.artwork : null);
            if (_beginButton != null) _beginButton.interactable = origin != null;
        }

        private void ShowBelongings(OriginSO origin)
        {
            var lines = BelongingLines(origin);
            bool any = lines.Count > 0; // header and list agree even for hasBelongings with nothing listed
            if (_belongingsHeaderText != null) _belongingsHeaderText.text = any ? BELONGINGS_HEADER : NO_BELONGINGS_HEADER;
            if (_belongingsText == null) return;
            if (any)
            {
                _belongingsText.text = "• " + string.Join("\n• ", lines);
                _belongingsText.fontStyle = FontStyles.Normal;
                _belongingsText.color = UiSlate.Bone;
            }
            else
            {
                _belongingsText.text = NO_BELONGINGS_TEXT;
                _belongingsText.fontStyle = FontStyles.Italic;
                _belongingsText.color = UiSlate.TextSecond;
            }
        }

        private void ShowArtwork(Sprite artwork)
        {
            if (_artworkImage == null) return;
            _artworkImage.sprite = artwork;
            _artworkImage.preserveAspect = true;
            _artworkImage.gameObject.SetActive(artwork != null);
        }

        private void HandleBegin()
        {
            if (_selected != null) _onBegin?.Invoke(_selected);
        }

        /// <summary>"Strength +5, Endurance +5", or "none". Same filter as PlayerStats.AddBaseStat: never promise a bonus that isn't applied.</summary>
        public static string FormatBonus(OriginSO origin)
        {
            if (origin == null) return string.Empty;
            var bonuses = new List<string>();
            foreach (var b in origin.statBonuses)
                if (b.points > 0 && b.stat != StatType.Defense) bonuses.Add($"{b.stat} +{b.points}");
            return bonuses.Count > 0 ? string.Join(", ", bonuses) : NONE;
        }

        /// <summary>The starting skill's name, or "none".</summary>
        public static string FormatSkill(OriginSO origin)
        {
            if (origin == null) return string.Empty;
            return origin.skill != null ? origin.skill.displayName : NONE;
        }

        /// <summary>The belongings, one line each ("Lockpick ×3", "30 gold"); empty when the origin arrives with nothing.</summary>
        public static List<string> BelongingLines(OriginSO origin)
        {
            var lines = new List<string>();
            if (origin == null || !origin.hasBelongings) return lines;
            foreach (var belonging in origin.belongings)
            {
                if (belonging.item == null || belonging.count <= 0) continue;
                if (belonging.item is GoldItemSO gold) lines.Add($"{belonging.count * gold.GoldValue} gold");
                else lines.Add(belonging.count > 1 ? $"{belonging.item.itemName} ×{belonging.count}" : belonging.item.itemName);
            }
            return lines;
        }
    }
}
