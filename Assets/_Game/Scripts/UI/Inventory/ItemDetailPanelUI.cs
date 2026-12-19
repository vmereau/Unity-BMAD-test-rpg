using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Display-only detail panel: header (icon, name, category), stat rows, description, price.
    /// All display decisions come from <see cref="ItemDetailFormatter"/>; this class only paints.
    /// Call Show(item, priceContext) to populate and reveal; Hide() to collapse.
    /// Action buttons are managed by the owner UI via the actions prefab nested under ActionsContainer.
    /// </summary>
    public class ItemDetailPanelUI : MonoBehaviour
    {
        private const string TAG = "[ItemDetailPanelUI]";

        [Header("Header")]
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _categoryText;
        [Tooltip("\"Compared with <item> (equipped)\" under the header (UX 33A); hidden when nothing is compared.")]
        [SerializeField] private TMP_Text _comparisonText;

        [Header("Stats")]
        [SerializeField] private GameObject _statsSection;
        [SerializeField] private Transform _statRowsRoot;
        [SerializeField] private ItemStatRowUI _statRowPrefab;
        [SerializeField] private TMP_Text _skillDescriptionText;

        [Header("Description")]
        [SerializeField] private GameObject _descriptionSection;
        [SerializeField] private TMP_Text _descriptionText;

        [Header("Price")]
        [Tooltip("Hidden for ItemPriceContext.None (crafting recipe card).")]
        [SerializeField] private GameObject _priceSection;
        [SerializeField] private TMP_Text _priceLabelText;
        [SerializeField] private TMP_Text _priceValueText;

        [Header("Colors")]
        [SerializeField] private Color _positiveColor = new(0.49f, 0.80f, 0.42f);
        [SerializeField] private Color _negativeColor = new(0.88f, 0.42f, 0.42f);
        [SerializeField] private Color _neutralColor = new(0.88f, 0.88f, 0.88f);
        [Tooltip("Already-claimed info, e.g. a gained first-meal bonus.")]
        [SerializeField] private Color _mutedColor = new(0.50f, 0.50f, 0.50f);
        [SerializeField] private Color _priceColor = new(0.90f, 0.76f, 0.36f);

        private readonly List<ItemStatLine> _lines = new();
        private readonly List<ItemStatRowUI> _rows = new();
        private readonly List<ItemSO> _compared = new();
        private readonly List<ItemStatLine> _comparedLines = new();
        private readonly List<ItemStatLine> _scratchLines = new();
        private CanvasGroup _canvasGroup;
        private bool _warnedMissingRowRefs;
        private bool _skinned;
        private Color _rowLabelColor;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// Recolours this instance for a slate screen (spec-inventory-slate-and-bone-proof): host prefabs may only
        /// override the panel's root, so the look is applied in code. Hosts that never call it keep the prefab look.
        /// </summary>
        public void ApplySlateSkin(TMP_FontAsset headingFont)
        {
            _skinned = true;
            _rowLabelColor = UiSlate.TextSecond;
            _neutralColor = UiSlate.Bone;
            _positiveColor = UiSlate.Moss;
            _negativeColor = UiSlate.Danger;
            _mutedColor = UiSlate.TextSecond;
            _priceColor = UiSlate.Bone;

            if (_nameText != null)
            {
                if (headingFont != null) _nameText.font = headingFont;
                _nameText.fontStyle = FontStyles.UpperCase;
                UiTextScaleGroup.SetBaseSize(_nameText, 28f); // never fontSize directly: text size scales it
                _nameText.characterSpacing = 4f;
                _nameText.color = UiSlate.Bone;
            }
            SkinText(_categoryText, UiSlate.TextSecond);
            SkinText(_comparisonText, UiSlate.TextSecond);
            SkinText(_skillDescriptionText, UiSlate.TextSecond);
            SkinText(_descriptionText, UiSlate.TextSecond);
            SkinText(_priceLabelText, UiSlate.TextSecond);
            SkinText(_priceValueText, UiSlate.Bone);

            foreach (var image in GetComponentsInChildren<Image>(true))
                if (image.name == "Divider") image.color = UiSlate.WithAlpha(UiSlate.Bone, 0.38f);
            foreach (var row in _rows)
                row.SetLabelColor(_rowLabelColor);
        }

        private static void SkinText(TMP_Text text, Color color)
        {
            if (text == null) return;
            text.color = color;
            if (UiTextScaleGroup.GetBaseSize(text) < UiSlate.MIN_TEXT_SIZE) UiTextScaleGroup.SetBaseSize(text, UiSlate.MIN_TEXT_SIZE);
        }

        /// <summary>True between <see cref="Show"/> and <see cref="Hide"/>, whichever way the panel hides (group alpha or inactive).</summary>
        public bool IsShown { get; private set; }

        /// <param name="quantity">Units the price row totals (Shift bulk trade); 1 = unit price.</param>
        /// <param name="worn">The player's equipped items: the card compares <paramref name="item"/> with what equipping it
        /// would push out (<see cref="ItemComparison"/>). Null = no comparison (worn item's own card, give, crafting).</param>
        /// <param name="affordable">False paints the price in the negative colour: the buyer can't pay it (trade).</param>
        public void Show(ItemSO item, ItemPriceContext priceContext = ItemPriceContext.Value, int quantity = 1,
            IReadOnlyDictionary<EquipmentSlot, ItemSO> worn = null, bool affordable = true)
        {
            if (item == null)
            {
                GameLog.Warn(TAG, "Show: item is null");
                Hide();
                return;
            }

            PaintHeader(item);
            PaintComparison(item, worn);
            PaintStats(item);
            PaintDescription(item);
            PaintPrice(item, priceContext, quantity, affordable);

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
            }
            gameObject.SetActive(true);
            IsShown = true;
        }

        public void Hide()
        {
            IsShown = false;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void PaintHeader(ItemSO item)
        {
            if (_icon != null)
            {
                _icon.sprite = item.icon;
                _icon.color = item.icon != null ? Color.white : Color.gray;
            }
            if (_nameText != null) _nameText.text = item.itemName;

            if (_categoryText == null) return;
            string category = ItemDetailFormatter.GetCategory(item);
            bool hasCategory = !string.IsNullOrEmpty(category);
            _categoryText.gameObject.SetActive(hasCategory);
            if (hasCategory) _categoryText.text = category;
        }

        // Fills _compared (read by PaintStats) and the line under the header.
        private void PaintComparison(ItemSO item, IReadOnlyDictionary<EquipmentSlot, ItemSO> worn)
        {
            ItemComparison.ComparedItems(item, worn, _compared);
            if (_comparisonText == null) return;
            string line = ItemComparison.Line(_compared);
            _comparisonText.gameObject.SetActive(line != null);
            if (line != null) _comparisonText.text = line;
        }

        private void PaintStats(ItemSO item)
        {
            if (_statRowPrefab == null || _statRowsRoot == null)
            {
                if (!_warnedMissingRowRefs)
                {
                    GameLog.Warn(TAG, "PaintStats: _statRowPrefab or _statRowsRoot is not assigned; stats hidden");
                    _warnedMissingRowRefs = true;
                }
                if (_statsSection != null) _statsSection.SetActive(false);
                return;
            }

            // No WorldStateManager (Core not loaded) → no status row rather than a wrong "Not learned".
            bool hasCore = WorldStateManager.Instance != null;
            var recipeKnown = hasCore ? RecipeKnownCheck : null;
            var mealClaimed = hasCore ? MealBonusClaimedCheck : null;
            // Food heal durations read in real time while the world clock runs (read path, like the region scenes).
            double clockRate = GameClock.Active != null ? GameClock.Active.Rate : 0d;
            ItemDetailFormatter.BuildStatLines(item, _lines, recipeKnown, mealClaimed, clockRate);
            if (_compared.Count > 0)
            {
                _comparedLines.Clear();
                foreach (var worn in _compared)
                {
                    ItemDetailFormatter.BuildStatLines(worn, _scratchLines, recipeKnown, mealClaimed, clockRate);
                    _comparedLines.AddRange(_scratchLines);
                }
                ItemComparison.Apply(_lines, _comparedLines);
            }

            while (_rows.Count < _lines.Count)
            {
                var row = Instantiate(_statRowPrefab, _statRowsRoot);
                if (_skinned) row.SetLabelColor(_rowLabelColor);
                _rows.Add(row);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < _lines.Count;
                _rows[i].gameObject.SetActive(used);
                if (used) _rows[i].Set(_lines[i].Label, _lines[i].Value, ColorFor(_lines[i].Polarity),
                    _lines[i].Diff, ColorFor(_lines[i].DiffPolarity));
            }

            string skillDesc = ItemDetailFormatter.GetSkillDescription(item);
            if (_skillDescriptionText != null)
            {
                _skillDescriptionText.gameObject.SetActive(skillDesc != null);
                if (skillDesc != null) _skillDescriptionText.text = skillDesc;
            }

            if (_statsSection != null) _statsSection.SetActive(_lines.Count > 0 || skillDesc != null);
        }

        private void PaintDescription(ItemSO item)
        {
            bool hasDescription = !string.IsNullOrWhiteSpace(item.description);
            if (_descriptionSection != null) _descriptionSection.SetActive(hasDescription);
            if (hasDescription && _descriptionText != null) _descriptionText.text = item.description;
        }

        private void PaintPrice(ItemSO item, ItemPriceContext context, int quantity, bool affordable)
        {
            bool showPrice = ItemDetailFormatter.ShowsPrice(context);
            if (_priceSection != null) _priceSection.SetActive(showPrice);
            else
            {
                // Unwired section: hide the texts at least.
                if (_priceLabelText != null) _priceLabelText.gameObject.SetActive(showPrice);
                if (_priceValueText != null) _priceValueText.gameObject.SetActive(showPrice);
            }
            if (!showPrice) return;

            if (_priceLabelText != null) _priceLabelText.text = ItemDetailFormatter.GetPriceLabel(context, quantity);
            if (_priceValueText == null) return;
            _priceValueText.text = $"{ItemDetailFormatter.GetPrice(item, context, quantity)}g";
            _priceValueText.color = affordable ? _priceColor : _negativeColor;
        }

        private static readonly System.Func<RecipeFact, bool> RecipeKnownCheck = IsRecipeKnown;

        private static bool IsRecipeKnown(RecipeFact fact) => WorldStateManager.Instance.IsRecipeKnown(fact);

        private static readonly System.Func<ItemSO, bool> MealBonusClaimedCheck = IsMealBonusClaimed;

        private static bool IsMealBonusClaimed(ItemSO meal) => WorldStateManager.Instance.IsMealBonusClaimed(meal);

        private Color ColorFor(StatPolarity polarity) => polarity switch
        {
            StatPolarity.Positive => _positiveColor,
            StatPolarity.Negative => _negativeColor,
            StatPolarity.Muted => _mutedColor,
            _ => _neutralColor
        };
    }
}
