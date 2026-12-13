using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Lower part of the crafting card, nested under the card's <see cref="ItemDetailPanelUI"/> ActionsContainer
    /// (spec-crafting-slate-and-bone). Recipe card: NEEDS lines (have / need, short ones in danger), the quantity stepper,
    /// the craft count and Cook / Forge. Ingredient card: the button only ("Add to the pot").
    /// Paints only — <see cref="CookingUI"/> formats the texts and listens to the buttons.
    /// </summary>
    public class CookingRecipeActions : MonoBehaviour
    {
        [Tooltip("NEEDS heading over a hairline; hidden with the lines on the ingredient card.")]
        [SerializeField] private GameObject _needsSection;
        [SerializeField] private Transform _needRowsRoot;
        [Tooltip("Prefabs/UI/Items/ItemStatRow.prefab — one per distinct ingredient, pooled.")]
        [SerializeField] private ItemStatRowUI _needRowPrefab;
        [Tooltip("− n + row: how many to make at once (1 … CAN MAKE n).")]
        [SerializeField] private GameObject _stepper;
        [SerializeField] private Button _minusButton;
        [SerializeField] private Button _plusButton;
        [SerializeField] private TMP_Text _quantityText;
        [Tooltip("\"Cooked N times\" (WorldStateManager craft count, saved).")]
        [SerializeField] private TMP_Text _craftCountText;
        [SerializeField] private Button _craftButton;
        [Tooltip("Label of the button — \"Cook\", \"Forge\" or \"Add to the pot\".")]
        [SerializeField] private TMP_Text _craftLabel;

        private readonly List<ItemStatRowUI> _needRows = new List<ItemStatRowUI>();

        public Button CraftButton => _craftButton;
        public Button MinusButton => _minusButton;
        public Button PlusButton => _plusButton;

        public void ShowRecipe(IReadOnlyList<CraftingNeed> needs, int quantity, int maxQuantity, string craftCount,
                               string craftLabel, bool canCraft)
        {
            gameObject.SetActive(true);
            if (_needsSection != null) _needsSection.SetActive(true);
            PaintNeeds(needs);
            if (_stepper != null) _stepper.SetActive(true);
            if (_quantityText != null) _quantityText.text = quantity.ToString();
            if (_minusButton != null) _minusButton.interactable = quantity > 1;
            if (_plusButton != null) _plusButton.interactable = quantity < maxQuantity;
            if (_craftCountText != null)
            {
                _craftCountText.gameObject.SetActive(true);
                _craftCountText.text = craftCount;
            }
            SetButton(craftLabel, canCraft);
        }

        /// <summary>Ingredient card: no NEEDS, no stepper, no count — only the button.</summary>
        public void ShowButtonOnly(string label, bool interactable)
        {
            gameObject.SetActive(true);
            if (_needsSection != null) _needsSection.SetActive(false);
            PaintNeeds(null);
            if (_stepper != null) _stepper.SetActive(false);
            if (_craftCountText != null) _craftCountText.gameObject.SetActive(false);
            SetButton(label, interactable);
        }

        /// <summary>Material card on the Recipes view: the item card alone.</summary>
        public void HideAll() => gameObject.SetActive(false);

        private void SetButton(string label, bool interactable)
        {
            if (_craftLabel != null) _craftLabel.text = label;
            if (_craftButton != null) _craftButton.interactable = interactable;
        }

        private void PaintNeeds(IReadOnlyList<CraftingNeed> needs)
        {
            int count = needs != null ? needs.Count : 0;
            if (_needRowsRoot != null) _needRowsRoot.gameObject.SetActive(count > 0);
            while (_needRows.Count < count && _needRowPrefab != null && _needRowsRoot != null)
            {
                var row = Instantiate(_needRowPrefab, _needRowsRoot);
                row.SetLabelColor(UiSlate.TextSecond);
                _needRows.Add(row);
            }
            for (int i = 0; i < _needRows.Count; i++)
            {
                bool used = i < count;
                _needRows[i].gameObject.SetActive(used);
                if (!used) continue;
                CraftingNeed need = needs[i];
                _needRows[i].Set(need.Item != null ? need.Item.itemName : string.Empty,
                    CraftingScreenRules.NeedValue(need.Have, need.Need),
                    need.IsShort ? UiSlate.Danger : UiSlate.Bone);
            }
        }
    }
}
