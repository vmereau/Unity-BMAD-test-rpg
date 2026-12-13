using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One of the three 128 px wells of the crafting pot (<see cref="_slotIndex"/>, spec-crafting-slate-and-bone, UX 22A).
    /// Holds a <b>reference</b> to an inventory item (like an action bar slot): dropping an inventory <see cref="ItemSlotUI"/>
    /// sets it; a click (left or right) or dragging it out clears it. Filled: the icon, a solid edge and the item's name
    /// under the well; empty: a dashed edge and EMPTY. Nothing is moved out of the inventory — <see cref="CookingUI"/>
    /// consumes on Cook.
    /// </summary>
    public class CookingIngredientSlotUI : MonoBehaviour,
        IDropHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image _iconImage;
        [Tooltip("Name under the well (EMPTY when empty).")]
        [SerializeField] private TMP_Text _caption;
        [Tooltip("Solid bone edge, shown while filled.")]
        [SerializeField] private GameObject _filledEdge;
        [Tooltip("Dashed edge, shown while empty.")]
        [SerializeField] private GameObject _emptyEdge;
        [Tooltip("Index in CookingUI's experiment slots (0-based).")]
        [SerializeField] private int _slotIndex;

        private CookingUI _owner;
        private Canvas _canvas;
        private GameObject _ghostImage;

        public ItemSO Item { get; private set; }

        private void Awake()
        {
            _owner = GetComponentInParent<CookingUI>();
            var canvas = GetComponentInParent<Canvas>();
            _canvas = canvas != null ? canvas.rootCanvas : null;
        }

        /// <summary>Shows the icon and name only: a cook uses one unit per well, so a stack count would mislead.</summary>
        public void Bind(ItemSO item)
        {
            Item = item;
            if (_iconImage != null)
            {
                _iconImage.sprite = item != null ? item.icon : null;
                _iconImage.color = item != null && item.icon == null ? Color.gray : Color.white; // like ItemSlotUI
                _iconImage.enabled = item != null;
            }
            if (_caption != null) _caption.text = item != null ? item.itemName : CraftingScreenRules.EMPTY_WELL;
            if (_filledEdge != null) _filledEdge.SetActive(item != null);
            if (_emptyEdge != null) _emptyEdge.SetActive(item == null);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null) return;

            // action bar → ingredient slot: mark handled, or its OnEndDrag clears the hotkey binding
            var abSource = eventData.pointerDrag.GetComponent<ActionBarSlotUI>();
            if (abSource != null)
            {
                abSource.NotifyDropHandled();
                abSource.RemoveGhostImage();
                // An equipped item's slot (InventoryIndex -1) is not in the inventory: never an ingredient.
                if (abSource.Item != null && abSource.InventoryIndex >= 0) _owner?.SetIngredient(_slotIndex, abSource.Item);
                return;
            }

            // ingredient slot → ingredient slot: copy here; the source's OnEndDrag (pointer not over itself) clears it → a move
            var slotSource = eventData.pointerDrag.GetComponent<CookingIngredientSlotUI>();
            if (slotSource != null)
            {
                if (slotSource != this && slotSource.Item != null) _owner?.SetIngredient(_slotIndex, slotSource.Item);
                return;
            }

            // inventory → ingredient slot
            var invSource = eventData.pointerDrag.GetComponent<ItemSlotUI>();
            if (invSource == null || invSource.Item == null) return;
            invSource.RemoveGhostImage();
            _owner?.SetIngredient(_slotIndex, invSource.Item);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // uGUI still sends the click when a drag ends over the well it started from (press and drag targets are
            // the same object): letting go of a dragged well over itself must not empty it.
            if (Item == null || eventData.dragging) return;
            // A filled well empties back on any click (left, double or right).
            if (eventData.button == PointerEventData.InputButton.Left || eventData.button == PointerEventData.InputButton.Right)
                _owner?.ClearIngredient(_slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Item == null || _canvas == null)
            {
                eventData.pointerDrag = null;
                return;
            }

            _ghostImage = new GameObject("IngredientDragGhost");
            _ghostImage.transform.SetParent(_canvas.transform, false);
            _ghostImage.transform.SetAsLastSibling();

            var img = _ghostImage.AddComponent<Image>();
            img.sprite = _iconImage != null ? _iconImage.sprite : null;
            img.color = new Color(1f, 1f, 1f, 0.7f);
            img.raycastTarget = false;

            var rt = _ghostImage.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(64f, 64f);
            rt.position = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_ghostImage != null)
                _ghostImage.transform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            RemoveGhostImage();
            // Dragged out of the slot (anywhere else) → clear the reference.
            GameObject over = eventData.pointerCurrentRaycast.gameObject;
            bool overSelf = over != null && over.transform.IsChildOf(transform);
            if (!overSelf && Item != null)
                _owner?.ClearIngredient(_slotIndex);
        }

        private void OnDisable()
        {
            RemoveGhostImage();
        }

        private void RemoveGhostImage()
        {
            if (_ghostImage != null)
            {
                Destroy(_ghostImage);
                _ghostImage = null;
            }
        }
    }
}
