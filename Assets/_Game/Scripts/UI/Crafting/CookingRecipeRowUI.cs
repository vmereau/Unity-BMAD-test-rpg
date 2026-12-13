using Game.Crafting;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One known recipe in the crafting screen's station column (spec-crafting-slate-and-bone, UX 21A): output icon in a
    /// well, name, and the word CAN MAKE n / MISSING n (danger). Clicking picks it (<see cref="CookingUI.SelectRecipe"/>);
    /// hover = raised, picked = row-selected + the 6 px bone bar.
    /// </summary>
    public class CookingRecipeRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [Tooltip("CAN MAKE n / MISSING n at the row's right end.")]
        [SerializeField] private TMP_Text _wordText;
        [Tooltip("6 px bone bar on the row's left edge, shown while picked.")]
        [SerializeField] private GameObject _selectedBar;

        private CookingUI _owner;
        private RecipeSO _recipe;
        private bool _selected;
        private bool _hovered;

        public RecipeSO Recipe => _recipe;

        private void Awake()
        {
            _owner = GetComponentInParent<CookingUI>();
            _button?.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            _button?.onClick.RemoveListener(HandleClick);
        }

        private void OnDisable()
        {
            _hovered = false; // uGUI sends no pointer-exit when a row is deactivated under the cursor
            Paint();
        }

        public void Bind(RecipeSO recipe, bool selected, string word, bool missing)
        {
            _recipe = recipe;
            ItemSO output = recipe != null ? recipe.output : null;
            if (_iconImage != null)
            {
                _iconImage.sprite = output != null ? output.icon : null;
                _iconImage.color = output != null && output.icon == null ? Color.gray : Color.white; // like ItemSlotUI
                _iconImage.enabled = output != null;
            }
            if (_nameText != null)
                _nameText.text = output != null ? output.itemName : recipe != null ? recipe.name : string.Empty;
            if (_wordText != null)
            {
                _wordText.text = word ?? string.Empty;
                _wordText.color = missing ? UiSlate.Danger : UiSlate.TextSecond;
            }
            _selected = selected;
            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Paint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Paint();
        }

        private void Paint()
        {
            if (_background != null)
                _background.color = _selected ? UiSlate.RowSelected : _hovered ? UiSlate.Raised : Color.clear;
            if (_selectedBar != null) _selectedBar.SetActive(_selected);
        }

        private void HandleClick()
        {
            if (_recipe != null) _owner?.SelectRecipe(_recipe);
        }
    }
}
