using Game.Core;
using Game.Economy;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public class InventoryUI : MonoBehaviour, IScreenPanel, IItemSlotContainer, IItemDragListener
    {
        private const string TAG = "[InventoryUI]";

        [SerializeField] private InventorySystem _inventorySystem;
        [SerializeField] private GoldSystem _goldSystem;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Transform _contentRoot;
        [SerializeField] private GameObject _itemSlotPrefab;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private Transform _playerTransform;

        [SerializeField] private GameObject _contextMenuPrefab;

        [SerializeField] private ItemDetailPanelUI _detailPanelUI;
        [SerializeField] private InventoryDetailActions _invActions;
        [SerializeField] private ActionBarUI _actionBarUI;
        [SerializeField] private GameEventSO_Int _onGoldChanged;
        [SerializeField] private GameEventSO_Int _onActionBarUsed;
        [SerializeField] private GameEventSO_Void _onInventoryChanged;

        [SerializeField] private EquipmentSystem _equipmentSystem;
        [SerializeField] private EquipmentUI _equipmentUI;
        [SerializeField] private GameEventSO_Void _onEquipmentChanged;
        [SerializeField] private InventoryFilterBarUI _filterBar;

        [Header("Slate layout (spec-inventory-slate-and-bone-proof)")]
        [Tooltip("Card that wraps the detail panel. Shown beside the selected row; null = the panel stays where the prefab puts it.")]
        [SerializeField] private RectTransform _detailCard;
        [Tooltip("Visible area of the item list: a row scrolled out of it keeps the card at the nearest end.")]
        [SerializeField] private RectTransform _listViewport;
        [SerializeField] private TMP_FontAsset _headingFont;
        [Tooltip("Card top (px from the top of the screen) while an equipped item is selected.")]
        [SerializeField] private float _cardEquipmentTop = 150f;
        [SerializeField] private float _cardMinTop = 20f;
        [SerializeField] private float _cardMaxBottom = 1060f;
        [Tooltip("UICanvas/Game. The HUD is hidden while this tab is open (UICanvas override).")]
        [SerializeField] private HudVisibilityUI _hud;
        [Tooltip("UICanvas/Game/ActionBar. Docked inside the column while this tab is open (UICanvas override).")]
        [SerializeField] private HudDockUI _quickBarDock;
        [Tooltip("Column/QuickBarDock: where the quick bar's pivot (bottom-centre) sits while docked. A marker, not a constant, so the bar follows the column at any screen size.")]
        [SerializeField] private RectTransform _quickBarDockPoint;
        [Tooltip("UICanvas/Game/Vitals (bars + status icons). Docked under the paper doll while this tab is open, so damage and effects stay visible (UICanvas override).")]
        [SerializeField] private HudDockUI _vitalsDock;
        [Tooltip("VitalsDock marker: where the vitals group's pivot (bottom-left) sits while docked.")]
        [SerializeField] private RectTransform _vitalsDockPoint;

        private GameObject _activeContextMenu;
        private GameObject _contextMenuBlocker;
        private int _contextMenuSlotIndex = -1;

        private int _selectedSlotIndex = -1;
        private ItemSlotUI _selectedSlotUI = null;
        private ItemSO _selectedItem = null; // selection follows the item, not the index
        private bool _isOpen;
        private bool _cardLayoutDirty; // rows or card content changed: lay them out before reading their rects
        private readonly System.Collections.Generic.List<Transform> _staleSlots = new System.Collections.Generic.List<Transform>();
        // Inventory index → its grid slot, null when the active filter hides it. Never use _contentRoot.GetChild(index).
        private readonly System.Collections.Generic.List<ItemSlotUI> _slotViews = new System.Collections.Generic.List<ItemSlotUI>();
        private readonly int[] _filterCounts = new int[ItemFilterRules.COUNT];
        private readonly Vector3[] _corners = new Vector3[4];

        private void Awake()
        {
            // Close context menu on any click over the panel background (not a slot)
            var panelClickHandler = _panelRoot.AddComponent<AnyButtonClickListener>();
            panelClickHandler.callback = (_) => HideContextMenu();

            _equipmentUI?.SetOwner(this);
            ApplyCardSkin();

            if (_onInventoryChanged == null)
                GameLog.Warn(TAG, "_onInventoryChanged not assigned — grid won't repaint on inventory changes");
        }

        private void OnEnable()
        {
            _onActionBarUsed?.AddListener(HandleActionBarUsed);
            _onEquipmentChanged?.AddListener(HandleEquipmentSlotsChange);
            _onGoldChanged?.AddListener(HandleGoldChanged);
            _onInventoryChanged?.AddListener(HandleInventoryChanged);
            if (_filterBar != null) _filterBar.FilterChanged += HandleFilterChanged;
            UiScaleSettings.TextScaleChanged += HandleTextScaleChanged;
            UpdateGoldDisplay();
            if (_isOpen) BorrowHud(); // re-enabled while still the open tab (OnDisable released the HUD)
        }

        private void OnDisable()
        {
            _onActionBarUsed?.RemoveListener(HandleActionBarUsed);
            _onEquipmentChanged?.RemoveListener(HandleEquipmentSlotsChange);
            _onGoldChanged?.RemoveListener(HandleGoldChanged);
            _onInventoryChanged?.RemoveListener(HandleInventoryChanged);
            if (_filterBar != null) _filterBar.FilterChanged -= HandleFilterChanged;
            UiScaleSettings.TextScaleChanged -= HandleTextScaleChanged;
            ReleaseHud(); // a tab closed by deactivation (load, death) must not leave the HUD hidden
        }

        // Rows and card re-lay at the new text size: fit the card again on the next placement.
        private void HandleTextScaleChanged(float scale)
        {
            _cardLayoutDirty = true;
        }

        /// <summary>Slate look of the shared detail panel; public so the layout preview can apply it in edit mode.</summary>
        public void ApplyCardSkin()
        {
            if (_detailCard != null && _detailPanelUI != null) _detailPanelUI.ApplySlateSkin(_headingFont);
        }

        private void BorrowHud()
        {
            if (_hud != null) _hud.AddHider(this);
            if (_quickBarDock != null && _quickBarDockPoint != null) _quickBarDock.Dock(_quickBarDockPoint.position);
            if (_vitalsDock != null && _vitalsDockPoint != null) _vitalsDock.Dock(_vitalsDockPoint.position);
        }

        private void ReleaseHud()
        {
            if (_hud != null) _hud.RemoveHider(this);
            if (_quickBarDock != null) _quickBarDock.Undock();
            if (_vitalsDock != null) _vitalsDock.Undock();
        }

        // Layout follow, not game-state polling: the card tracks the selected row through scrolling and repaints.
        private void LateUpdate()
        {
            if (_isOpen) PlaceCard();
        }

        /// <summary>Shows / hides the detail card and puts it beside the selected row; public for the layout preview.</summary>
        public void PlaceCard()
        {
            if (_detailCard == null || _detailPanelUI == null) return;

            bool show = _detailPanelUI.IsShown;
            if (_detailCard.gameObject.activeSelf != show)
            {
                _detailCard.gameObject.SetActive(show);
                _cardLayoutDirty = true;
            }
            if (!show) return;

            // LateUpdate runs before the canvas layout pass: new rows still sit at their prefab position and the
            // card still has its previous height, so lay both out now or the card jumps for one frame.
            if (_cardLayoutDirty)
            {
                _cardLayoutDirty = false;
                if (_contentRoot is RectTransform content) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                // Lays the card out; at a large text size, steps its text down (never under 100 %) until it fits.
                UiTextScaleGroup.FitTreeToHeight(_detailCard, _cardMaxBottom - _cardMinTop);
            }

            float top = _cardEquipmentTop;
            if (_selectedSlotUI != null && _listViewport != null)
            {
                float rowTop = TopOf((RectTransform)_selectedSlotUI.transform, out _);
                float listTop = TopOf(_listViewport, out float listBottom);
                top = ItemRowRules.CardTop(rowTop, _detailCard.rect.height, listTop, listBottom, _cardMinTop, _cardMaxBottom);
            }
            else
            {
                top = ItemRowRules.CardTop(top, _detailCard.rect.height, top, top, _cardMinTop, _cardMaxBottom);
            }
            _detailCard.anchoredPosition = new Vector2(_detailCard.anchoredPosition.x, -top);
        }

        /// <summary>Top (and bottom) edge of a rect in pixels down from the top of this screen's 1920×1080 root.</summary>
        private float TopOf(RectTransform rect, out float bottom)
        {
            var root = (RectTransform)transform;
            rect.GetWorldCorners(_corners); // 0 = bottom-left, 1 = top-left
            float rootTop = root.rect.yMax;
            bottom = rootTop - root.InverseTransformPoint(_corners[0]).y;
            return rootTop - root.InverseTransformPoint(_corners[1]).y;
        }

        private void HandleGoldChanged(int newGold) => UpdateGoldDisplay();

        public void OnScreenOpen()
        {
            _isOpen = true;
            _filterBar?.ResetToAll();
            if (_contentRoot is RectTransform content) content.anchoredPosition = Vector2.zero; // list back to the top
            RefreshSlots();
            _equipmentUI?.gameObject.SetActive(true);
            _equipmentUI?.Refresh();
            UpdateGoldDisplay();
            BorrowHud();
            GameLog.Info(TAG, "Inventory opened");
        }

        public void OnScreenClose()
        {
            _isOpen = false;
            HideContextMenu();
            ClearSelection();
            _equipmentUI?.ClearAll();
            _equipmentUI?.gameObject.SetActive(false);
            if (_detailCard != null) _detailCard.gameObject.SetActive(false);
            ReleaseHud();
            GameLog.Info(TAG, "Inventory closed");
        }

        private void UpdateGoldDisplay()
        {
            if (_goldText != null && _goldSystem != null)
                _goldText.text = $"{_goldSystem.Gold}g";
        }

        private void HandleActionBarUsed(int _) { if (_isOpen) RefreshSlots(false); }
        // EquipmentUI also listens; refresh it first so RefreshSlots sees its up-to-date selection (listener order is not fixed).
        private void HandleEquipmentSlotsChange(bool _)
        {
            if (!_isOpen) return;
            HideContextMenu();
            _equipmentUI?.Refresh();
            RefreshSlots();
        }
        // ActionBarUI listens to the same channel, so the bar isn't refreshed from here. An outside change (hotkey,
        // loot) can shift slots under an open context menu → close it so Drop / Use can't hit the wrong item.
        private void HandleInventoryChanged(bool _)
        {
            if (!_isOpen) return;
            HideContextMenu();
            RefreshSlots(false);
        }

        // The context menu targets a slot that may now be hidden → close it before repainting.
        private void HandleFilterChanged(ItemFilter _)
        {
            if (!_isOpen) return;
            HideContextMenu();
            RefreshSlots(false);
        }

        // Own mutations repaint through _onInventoryChanged; only repaint by hand when it isn't wired.
        private void RefreshIfUnwired()
        {
            if (_onInventoryChanged == null) RefreshSlots();
        }

        public void DropItem(int slotIndex)
        {
            // Guard before removal — item would be lost if prefab is missing
            if (slotIndex < 0 || slotIndex >= _inventorySystem.Count)
            {
                GameLog.Warn(TAG, $"Drop skipped: slot {slotIndex} out of range");
                return;
            }
            // Capture slot BEFORE decrement — index may become invalid after removal
            var slot = _inventorySystem.Items[slotIndex];
            var item = slot.Item;
            if (!ItemSO.CanPlayerPart(item))
            {
                GameLog.Warn(TAG, $"Drop skipped: {item?.itemName} is a quest item");
                return;
            }
            if (item.worldItemPrefab == null)
            {
                GameLog.Warn(TAG, $"Drop skipped: {item.itemName} has no worldItemPrefab");
                return;
            }

            _inventorySystem.DecrementStack(slotIndex);

            // Item prefabs are active with _item pre-baked; Instantiate triggers Awake immediately
            var dropPos = _playerTransform.position + _playerTransform.forward * 1.5f + Vector3.up * 0.5f;
            var go = Instantiate(item.worldItemPrefab, dropPos, Quaternion.identity);
            go.GetComponent<Rigidbody>().AddForce(_playerTransform.forward * 2f + Vector3.up * 1f, ForceMode.Impulse);
            RefreshIfUnwired();
            GameLog.Info(TAG, $"Dropped: {item.itemName}");
        }

        public void UseItem(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _inventorySystem.Count)
            {
                GameLog.Warn(TAG, $"Use skipped: slot {slotIndex} out of range");
                return;
            }
            var slot = _inventorySystem.Items[slotIndex];
            var item = slot.Item;
            if (item is not UsableItemSO usable)
            {
                GameLog.Warn(TAG, $"Use skipped: {item.itemName} is not UsableItemSO");
                return;
            }

            bool used = usable.OnUse(_playerTransform.gameObject);

            if (used && usable.consumable)
            {
                _inventorySystem.DecrementStack(slotIndex);
                RefreshIfUnwired();
                GameLog.Info(TAG, $"Consumed: {item.itemName}");
            }
            else if (used)
            {
                // Reusable item: nothing left the grid, but its detail rows may have changed (e.g. a claimed first-meal bonus).
                RefreshSlots();
            }
        }

        public void PrimaryAction(int slotIndex, IItemSlotContainer source)
        {
            if (slotIndex < 0 || slotIndex >= _inventorySystem.Count)
            {
                GameLog.Warn(TAG, $"PrimaryAction: slot {slotIndex} out of range");
                return;
            }
            var item = _inventorySystem.Items[slotIndex].Item;
            if (item == null) return;

            if (item is EquipableItemSO)
            {
                if (_equipmentSystem == null)
                {
                    GameLog.Warn(TAG, "PrimaryAction: _equipmentSystem is not assigned");
                    return;
                }
                _equipmentSystem.Equip(slotIndex);
                RefreshIfUnwired();
            }
            else if (item is UsableItemSO)
            {
                UseItem(slotIndex);
            }
            else
            {
                GameLog.Info(TAG, $"No primary action for {item.itemName}");
            }
        }

        public void SwapSlots(int a, int b, IItemSlotContainer source)
        {
            _inventorySystem.MoveItem(a, b);
            RefreshIfUnwired();
        }

        public void ShowContextMenu(int slotIndex, Vector2 screenPos, IItemSlotContainer source)
        {
            // Same slot already showing — do nothing
            if (_activeContextMenu != null && _contextMenuSlotIndex == slotIndex)
                return;

            HideContextMenu();
            _contextMenuSlotIndex = slotIndex;
            OpenContextMenu(screenPos);

            var item = _inventorySystem.Items[slotIndex].Item;

            // Wire drop button by name
            var dropBtn = _activeContextMenu.transform.Find("DropButton").GetComponent<Button>();
            dropBtn.gameObject.SetActive(ItemSO.CanPlayerPart(item)); // quest items can't be dropped
            dropBtn.onClick.AddListener(() => { DropItem(_contextMenuSlotIndex); HideContextMenu(); });

            // Use button — shown only for UsableItemSO; disabled when the use would be rejected (e.g. recipe known)
            var useBtn = _activeContextMenu.transform.Find("UseButton").GetComponent<Button>();
            if (item is UsableItemSO usable)
            {
                useBtn.gameObject.SetActive(true);
                useBtn.interactable = usable.CanUse();
                useBtn.onClick.AddListener(() => { UseItem(_contextMenuSlotIndex); HideContextMenu(); });
            }
            else
            {
                useBtn.gameObject.SetActive(false);
            }

            // Equip button — visible only when item is equippable and not yet equipped
            var equipBtnTransform = _activeContextMenu.transform.Find("EquipButton");
            if (_equipmentSystem != null)
            {
                if (equipBtnTransform == null)
                {
                    GameLog.Warn(TAG, "ShowContextMenu: 'EquipButton' not found in context menu prefab");
                }
                else
                {
                    var equipBtn = equipBtnTransform.GetComponent<Button>();
                    bool canEquip = _equipmentSystem.IsEquippable(item) && !_equipmentSystem.IsEquipped(item);
                    equipBtnTransform.gameObject.SetActive(canEquip);
                    if (canEquip)
                        equipBtn.onClick.AddListener(() => { _equipmentSystem.Equip(_contextMenuSlotIndex); RefreshIfUnwired(); HideContextMenu(); });
                }
            }
        }

        /// <summary>
        /// Right-click on an occupied paper-doll slot: the same context-menu prefab with only "Unequip" (its EquipButton
        /// relabelled). <paramref name="slot"/> is already the action slot (the Offhand ghost passes Weapon).
        /// </summary>
        public void ShowEquipmentContextMenu(EquipmentSlot slot, Vector2 screenPos)
        {
            if (_equipmentSystem == null || _equipmentSystem.GetEquipped(slot) == null) return;
            HideContextMenu();
            OpenContextMenu(screenPos);

            var menu = _activeContextMenu.transform;
            var dropBtn = menu.Find("DropButton");
            if (dropBtn != null) dropBtn.gameObject.SetActive(false);
            var useBtn = menu.Find("UseButton");
            if (useBtn != null) useBtn.gameObject.SetActive(false);

            var equipBtnTransform = menu.Find("EquipButton");
            var unequipBtn = equipBtnTransform != null ? equipBtnTransform.GetComponent<Button>() : null;
            if (unequipBtn == null)
            {
                GameLog.Warn(TAG, "ShowEquipmentContextMenu: 'EquipButton' with a Button not found in context menu prefab");
                HideContextMenu();
                return;
            }
            equipBtnTransform.gameObject.SetActive(true);
            var label = equipBtnTransform.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = "Unequip";
            unequipBtn.onClick.AddListener(() => { _equipmentSystem.Unequip(slot); HideContextMenu(); });
        }

        private void OpenContextMenu(Vector2 screenPos)
        {
            // _canvas is the serialized canvas root; all context menu GOs are parented here
            var canvas = _canvas;

            // Blocker — full-screen transparent overlay just above the Menus branch and below the HUD branch:
            // any click on the menu screens dismisses the context menu, the docked quick bar stays usable.
            _contextMenuBlocker = new GameObject("ContextMenuBlocker");
            _contextMenuBlocker.transform.SetParent(canvas.transform, false);
            var blockerImg = _contextMenuBlocker.AddComponent<Image>();
            blockerImg.color = Color.clear;
            blockerImg.raycastTarget = true;
            var blockerRect = _contextMenuBlocker.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.sizeDelta = Vector2.zero;
            _contextMenuBlocker.transform.SetSiblingIndex(BlockerSiblingIndex(canvas.transform));
            var blockerListener = _contextMenuBlocker.AddComponent<AnyButtonClickListener>();
            blockerListener.callback = (_) => HideContextMenu();

            // Menu panel (topmost)
            _activeContextMenu = Instantiate(_contextMenuPrefab, canvas.transform);
            _activeContextMenu.transform.SetAsLastSibling();

            // Position + clamp to screen bounds
            var rt = _activeContextMenu.GetComponent<RectTransform>();
            rt.position = screenPos;
            var pos = rt.position;
            pos.x = Mathf.Clamp(pos.x, 0, Screen.width - rt.rect.width);
            pos.y = Mathf.Clamp(pos.y, rt.rect.height, Screen.height);
            rt.position = pos;
        }

        public void HideContextMenu()
        {
            if (_activeContextMenu != null) { Destroy(_activeContextMenu); _activeContextMenu = null; }
            if (_contextMenuBlocker != null) { Destroy(_contextMenuBlocker); _contextMenuBlocker = null; }
            _contextMenuSlotIndex = -1;
        }

        public void SelectSlot(int slotIndex, IItemSlotContainer source)
        {
            if (slotIndex == _selectedSlotIndex) return;
            var newSlot = GetSlotView(slotIndex);
            if (newSlot == null)
            {
                GameLog.Warn(TAG, $"SelectSlot: slot {slotIndex} is not shown");
                return;
            }
            _selectedSlotUI?.SetSelected(false);
            newSlot.SetSelected(true);
            _selectedSlotIndex = slotIndex;
            _selectedSlotUI = newSlot;
            _selectedItem = _inventorySystem.Items[slotIndex].Item;
            _equipmentUI?.ClearSelection(); // one selection across grid + equipment
            _equipmentUI?.SetHeldItem(_selectedItem);
            UpdateDetailPanel(_inventorySystem.Items[slotIndex].Item, slotIndex);
        }

        private void UpdateDetailPanel(ItemSO item, int slotIndex)
        {
            // A list pick compares with what it would replace (UX 33A); the paper doll's own card never does.
            _detailPanelUI.Show(item, ItemPriceContext.Value, 1, _equipmentSystem != null ? _equipmentSystem.Equipped : null);
            _cardLayoutDirty = true;
            _invActions?.Bind(this, slotIndex, item, _equipmentSystem);
        }

        private void ClearSelection()
        {
            ClearGridSelection();
            _detailPanelUI?.Hide();
        }

        // Grid side only: the detail panel is left to the caller (an equipment selection repaints it).
        private void ClearGridSelection()
        {
            _selectedSlotUI?.SetSelected(false);
            _selectedSlotIndex = -1;
            _selectedSlotUI = null;
            _selectedItem = null;
            _equipmentUI?.SetHeldItem(null);
        }

        // ── Paper doll (EquipmentUI) ─────────────────────────────────────────────

        /// <summary>An occupied equipment slot was clicked: it becomes the one selection; the detail panel shows it.</summary>
        public void OnEquipmentSelected(EquipmentSlot slot, ItemSO item)
        {
            HideContextMenu();
            ClearGridSelection();
            ShowEquippedDetail(slot, item);
        }

        /// <summary>An empty equipment slot was clicked: no selection anywhere, empty detail panel.</summary>
        public void OnEquipmentSelectionCleared()
        {
            HideContextMenu();
            ClearSelection();
        }

        private void ShowEquippedDetail(EquipmentSlot slot, ItemSO item)
        {
            _detailPanelUI?.Show(item);
            _cardLayoutDirty = true;
            _invActions?.BindForEquipmentSlot(this, slot, item, _equipmentSystem);
        }

        /// <summary>Detail-panel Drop on an equipped item: unequip it, then drop it from the inventory.</summary>
        public void DropEquipped(EquipmentSlot slot)
        {
            if (_equipmentSystem == null) return;
            var item = _equipmentSystem.GetEquipped(slot);
            if (item == null) return;
            if (!ItemSO.CanPlayerPart(item) || item.worldItemPrefab == null)
            {
                GameLog.Warn(TAG, $"DropEquipped skipped: {item.itemName} can't be dropped");
                return;
            }
            _equipmentSystem.Unequip(slot);
            if (_equipmentSystem.GetEquipped(slot) == item) return; // not unequipped: never drop a spare copy instead
            // Unequip appends (or stacks) the item: the last slot holding it is the one that came back.
            for (int i = _inventorySystem.Count - 1; i >= 0; i--)
            {
                if (_inventorySystem.Items[i].Item != item) continue;
                DropItem(i);
                return;
            }
            GameLog.Warn(TAG, $"DropEquipped: {item.itemName} not found in the inventory after unequip");
        }

        public void OnItemDragBegin(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _inventorySystem.Count) return;
            HideContextMenu();
            _equipmentUI?.SetGridDragItem(_inventorySystem.Items[slotIndex].Item);
        }

        public void OnItemDragEnd() => _equipmentUI?.SetGridDragItem(null);

        private void RefreshSlots(bool refreshActionBar = true)
        {
            // Null out stale UI reference before destroying slot GameObjects
            _selectedSlotUI = null;

            // Unparent before Destroy (end of frame) so the old slots leave the grid layout this frame.
            _staleSlots.Clear();
            foreach (Transform child in _contentRoot)
                _staleSlots.Add(child);
            foreach (var child in _staleSlots)
            {
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
            _staleSlots.Clear();

            // Only slots matching the active filter are spawned; each keeps its real inventory index.
            var filter = _filterBar != null ? _filterBar.Active : ItemFilter.All;
            System.Array.Clear(_filterCounts, 0, _filterCounts.Length);
            _slotViews.Clear();
            var items = _inventorySystem.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i].Item;
                _filterCounts[(int)ItemFilter.All]++;
                _filterCounts[(int)ItemFilterRules.Classify(item)]++;
                if (!ItemFilterRules.Matches(item, filter))
                {
                    _slotViews.Add(null);
                    continue;
                }
                var go = Instantiate(_itemSlotPrefab, _contentRoot);
                var slotUI = go.GetComponent<ItemSlotUI>();
                slotUI.Bind(item, i, items[i].Count);
                _slotViews.Add(slotUI);
            }
            _filterBar?.SetCounts(_filterCounts);
            _cardLayoutDirty = true;

            // Selection follows its item: same index if it still holds it, else the first shown slot holding it, else cleared.
            int newIndex = FindSelectedItemIndex(items);
            if (newIndex >= 0)
            {
                _selectedSlotIndex = newIndex;
                var slot = _slotViews[newIndex];
                _selectedSlotUI = slot;
                slot.SetSelected(true);
                UpdateDetailPanel(items[newIndex].Item, newIndex);
            }
            else
            {
                _selectedSlotIndex = -1;
                _selectedItem = null;
                _equipmentUI?.SetHeldItem(null);
                // The one selection may be on the paper doll instead (EquipmentUI was refreshed first on equipment changes).
                if (_equipmentUI != null && _equipmentUI.SelectedSlot.HasValue && _equipmentUI.SelectedItem != null)
                    ShowEquippedDetail(_equipmentUI.SelectedSlot.Value, _equipmentUI.SelectedItem);
                else
                    _detailPanelUI?.Hide();
            }

            // refresh action bar if any item was binded to it.
            if (!refreshActionBar) return;
            _actionBarUI?.Refresh();
        }

        /// <summary>Just above the canvas branch that holds this screen (Menus), so the HUD branch and the docked quick bar stay clickable.</summary>
        private int BlockerSiblingIndex(Transform canvasRoot)
        {
            Transform branch = transform;
            while (branch.parent != null && branch.parent != canvasRoot) branch = branch.parent;
            return branch.parent == canvasRoot ? branch.GetSiblingIndex() + 1 : 0;
        }

        private int FindSelectedItemIndex(System.Collections.Generic.IReadOnlyList<InventorySlot> items)
        {
            if (_selectedItem == null) return -1;
            if (GetSlotView(_selectedSlotIndex) != null && items[_selectedSlotIndex].Item == _selectedItem)
                return _selectedSlotIndex;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Item == _selectedItem && GetSlotView(i) != null) return i;
            return -1;
        }

        private ItemSlotUI GetSlotView(int slotIndex) =>
            slotIndex >= 0 && slotIndex < _slotViews.Count ? _slotViews[slotIndex] : null;
    }
}
