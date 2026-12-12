using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public class ItemSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Color _normalColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        [SerializeField] private Color _selectedColor = new Color(0.4f, 0.6f, 1f, 0.9f);
        [SerializeField] private TMP_Text _stackCountText;

        /// <summary>For subclasses (list row): the name label and the slot / row background.</summary>
        protected TMP_Text NameText => _nameText;
        protected Image Background => _backgroundImage;

        public int SlotIndex { get; set; }
        public ItemSO Item { get; private set; }

        private GameObject _ghostImage;
        private IItemSlotContainer _container;
        private Canvas _canvas;
        private bool _dragging; // an IItemDragListener host was told the drag began

        private void Awake()
        {
            _container = GetComponentInParent<IItemSlotContainer>();
            _canvas = GetComponentInParent<Canvas>();
        }

        // OnEndDrag is never delivered to a slot disabled / destroyed mid-drag — drop the ghost here.
        private void OnDisable()
        {
            RemoveGhostImage();
            EndDragNotify();
        }

        private void EndDragNotify()
        {
            if (!_dragging) return;
            _dragging = false;
            (_container as IItemDragListener)?.OnItemDragEnd();
        }

        public virtual void Bind(ItemSO item, int index, int stackCount = 1)
        {
            Item = item;
            SlotIndex = index;
            SetSelected(false);

            _nameText.gameObject.SetActive(false);

            if (item != null)
            {
                if (item.icon != null)
                {
                    _iconImage.sprite = item.icon;
                    _iconImage.color = Color.white;
                }
                else
                {
                    _iconImage.sprite = null;
                    _iconImage.color = Color.gray;
                }
                _nameText.text = item.itemName;
            }
            else
            {
                _iconImage.sprite = null;
                _iconImage.color = Color.gray;
                _nameText.text = string.Empty;
            }

            if (_stackCountText != null)
            {
                _stackCountText.text = stackCount.ToString();
                _stackCountText.gameObject.SetActive(stackCount > 1);
            }
        }

        public virtual void SetSelected(bool selected)
        {
            if (_backgroundImage != null)
                _backgroundImage.color = selected ? _selectedColor : _normalColor;
        }

        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (Item != null)
                _nameText.gameObject.SetActive(true);
        }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            _nameText.gameObject.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _ghostImage = new GameObject("DragGhost");
            _ghostImage.transform.SetParent(_canvas.transform, false);
            _ghostImage.transform.SetAsLastSibling();

            var img = _ghostImage.AddComponent<Image>();
            img.sprite = _iconImage.sprite;
            img.color = new Color(1f, 1f, 1f, 0.7f);
            img.raycastTarget = false;

            var rt = _ghostImage.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(64f, 64f);
            rt.position = eventData.position;

            if (_container is IItemDragListener listener && Item != null)
            {
                _dragging = true;
                listener.OnItemDragBegin(SlotIndex);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_ghostImage != null)
                _ghostImage.transform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            RemoveGhostImage();
            EndDragNotify();
        }

        public void OnDrop(PointerEventData eventData)
        {
            // action bar → inventory: clear action bar slot, item stays in inventory
            var abSource = eventData.pointerDrag?.GetComponent<ActionBarSlotUI>();
            if (abSource != null)
            {
                abSource.NotifyDropHandled();
                abSource.RemoveGhostImage();
                var actionBarUI = abSource.GetComponentInParent<ActionBarUI>();
                actionBarUI?.OnActionBarSlotClearedByDragToInventory(abSource.SlotIndex);
                return;
            }

            var source = eventData.pointerDrag?.GetComponent<ItemSlotUI>();
            if (source == null || source == this) return;
            source.RemoveGhostImage();
            _container?.SwapSlots(source.SlotIndex, SlotIndex, source.GetComponentInParent<IItemSlotContainer>());
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_container == null) return;

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (Item == null) return;
                _container.ShowContextMenu(SlotIndex, eventData.position, _container);
            }
            else if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (eventData.clickCount == 2)
                {
                    if (Item != null)
                        _container.PrimaryAction(SlotIndex, _container);
                }
                else
                {
                    _container.SelectSlot(SlotIndex, _container);
                }
            }
        }

        public void RemoveGhostImage()
        {
            if (_ghostImage != null)
            {
                Destroy(_ghostImage);
                _ghostImage = null;
            }
        }
    }
}
