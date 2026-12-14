using Game.Core;
using Game.Economy;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public class ContainerUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[ContainerUI]";
        private const float TAKE_ALL_DISABLED_ALPHA = 0.4f;
        private const string NO_GOLD = "-"; // no gold system wired: never a made-up "0g"

        [SerializeField] private InventorySystem _playerInventory;
        [Tooltip("The player's equipment: the card compares a picked item with what it would replace (UX 33A). Player.prefab override; null = no comparison.")]
        [SerializeField] private EquipmentSystem _equipmentSystem;
        [Tooltip("OnEquipmentChanged: a quick-bar equip while the screen is open repaints the lists and the card's comparison.")]
        [SerializeField] private GameEventSO_Void _onEquipmentChanged;
        [SerializeField] private GameEventSO_ContainerItemTaken _onItemTaken;
        [Tooltip("Raised once per successful put (units put), read by ContainerPutFact.")]
        [SerializeField] private GameEventSO_ContainerItemPut _onItemPut;
        private InventorySystem _containerInventory;
        private bool _takeOnly;

        [SerializeField] private Transform _containerContentRoot;
        [SerializeField] private Transform _playerContentRoot;
        [SerializeField] private GameObject _itemSlotPrefab;

        [SerializeField] private ItemDetailPanelUI _detailPanelUI;
        [SerializeField] private ContainerDetailActions _containerActions;
        [Tooltip("Container pane button: takes every unit, then closes the window (also R).")]
        [SerializeField] private Button _takeAllButton;

        [Header("Context Menu (UX 34C, spec-inventory-context-menu)")]
        [SerializeField] private ItemContextMenuUI _contextMenuPrefab;
        [SerializeField] private SplitStackCardUI _splitCardPrefab;
        [SerializeField] private Canvas _canvas;
        [Tooltip("UICanvas/Game/ActionBar: \"Put on quick bar\" from the player's list (UICanvas override).")]
        [SerializeField] private ActionBarUI _actionBarUI;

        // Closes on death: an open loot window would block loading and its Esc would re-lock the death screen's cursor.
        [SerializeField] private GameEventSO_Void _onPlayerDied;
        [Tooltip("Player knocked out (OnPlayerKnockedOut): closes like a death.")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        // Closes when the looted body stops being lootable (a knocked-out NPC getting up) — matched by inventory.
        [SerializeField] private GameEventSO_Inventory _onLootSourceLost;

        [Header("Slate layout (spec-two-list-screens-slate-and-bone)")]
        [Tooltip("Places the framed card level with the picked row; null = the panel stays where the prefab puts it.")]
        [SerializeField] private DetailCardFollowerUI _cardFollower;
        [SerializeField] private RectTransform _containerViewport;
        [SerializeField] private RectTransform _playerViewport;
        [SerializeField] private TMP_FontAsset _headingFont;
        [Tooltip("Player's gold, shown under the player's list (none under the container's: gold lies in it as an item).")]
        [SerializeField] private GoldSystem _goldSystem;
        [SerializeField] private GameEventSO_Int _onGoldChanged;
        [SerializeField] private TMP_Text _goldText;

        private ItemContextMenuUI _activeContextMenu;
        private SplitStackCardUI _activeSplitCard;

        private ItemSlotUI _selectedSlotUI;
        private ContainerSide _selectedSide;
        private int _selectedIndex = -1;
        private ItemSO _selectedItem; // the carded item, to reselect it after an outside change
        private bool _bulkHeld; // Shift: actions move up to BulkTransferRules.BulkSize units
        private InputSystem_Actions _input;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _input = new InputSystem_Actions();
            if (_takeAllButton != null) _takeAllButton.onClick.AddListener(TakeAll);
            else GameLog.Warn(TAG, "Take All button is not assigned");
            if (_cardFollower != null && _detailPanelUI != null) _detailPanelUI.ApplySlateSkin(_headingFont);
        }

        // Shift / R are polled (not callbacks) so the Take All close runs after the Player map's R (DrawWeapon)
        // callback already saw an unlocked cursor (PlayerStateManager.IsBusy) and refused to draw.
        private void Update()
        {
            if (!IsOpen || _input == null) return;
            bool bulk = _input.UI.BulkModifier.IsPressed();
            if (bulk != _bulkHeld)
            {
                _bulkHeld = bulk;
                RepaintSelection();
            }
            if (_input.UI.TakeAll.WasPressedThisFrame()) TakeAll();
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Enable();
            _input.UI.Cancel.performed += HandleCancel;
            _onPlayerDied?.AddListener(HandlePlayerDied);
            _onPlayerKnockedOut?.AddListener(HandlePlayerDied);
            _onLootSourceLost?.AddListener(HandleLootSourceLost);
            _onGoldChanged?.AddListener(HandleGoldChanged);
            _onEquipmentChanged?.AddListener(HandleEquipmentChanged);
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Disable();
            _onPlayerDied?.RemoveListener(HandlePlayerDied);
            _onPlayerKnockedOut?.RemoveListener(HandlePlayerDied);
            _onLootSourceLost?.RemoveListener(HandleLootSourceLost);
            _onGoldChanged?.RemoveListener(HandleGoldChanged);
            _onEquipmentChanged?.RemoveListener(HandleEquipmentChanged);
        }

        private void HandleGoldChanged(int _) => UpdateGoldDisplay();

        // The quick bar still equips while this screen is open: the equipped item left the player's list and the card's
        // comparison changed. Same reselect rule as after a take / put (same item at the same index, else cleared).
        private void HandleEquipmentChanged(bool _)
        {
            ItemSO item = _selectedItem;
            int index = _selectedIndex;
            ContainerSide side = _selectedSide;
            HideContextMenu();
            RefreshGrids();
            if (index >= 0) RefreshDetailPanelAfterAction(item, index, side);
            else ClearSelection();
        }

        private void UpdateGoldDisplay()
        {
            if (_goldText != null) _goldText.text = _goldSystem != null ? $"{_goldSystem.Gold}g" : NO_GOLD;
        }

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        private void HandleCancel(InputAction.CallbackContext ctx)
        {
            if (UiCancelGuard.Blocks) return; // Esc closes the open context menu / split card, not the window
            if (gameObject.activeInHierarchy)
                Close();
        }

        private void HandlePlayerDied(bool _)
        {
            if (IsOpen) Close();
        }

        private void HandleLootSourceLost(InventorySystem source)
        {
            if (IsOpen && source != null && source == _containerInventory)
            {
                GameLog.Info(TAG, "Looted body got up — closing loot window");
                Close();
            }
        }

        public void Open(InventorySystem containerInventory, bool takeOnly = false)
        {
            _containerInventory = containerInventory;
            _takeOnly = takeOnly;
            gameObject.SetActive(true); // enables the UI map (OnEnable)
            _bulkHeld = _input != null && _input.UI.BulkModifier.IsPressed();
            OnScreenOpen();
        }

        public void Close()
        {
            OnScreenClose();
            gameObject.SetActive(false);
        }

        public void OnScreenOpen()
        {
            ResetScroll(_containerContentRoot);
            ResetScroll(_playerContentRoot);
            RefreshGrids();
            _detailPanelUI?.Hide();
            UpdateGoldDisplay();
            CursorManager.Unlock();
            IsOpen = true;
            GameLog.Info(TAG, "Container UI opened");
        }

        public void OnScreenClose()
        {
            HideContextMenu();
            ClearSelection();
            if (_cardFollower != null) _cardFollower.HideCard();
            CursorManager.Lock();
            IsOpen = false;
            GameLog.Info(TAG, "Container UI closed");
        }

        public void OnSlotSelected(int index, ContainerSide side)
        {
            InventorySystem inv = (side == ContainerSide.Container) ? _containerInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count) return;

            Transform root = (side == ContainerSide.Container) ? _containerContentRoot : _playerContentRoot;
            if (root == null) return;
            if (index >= root.childCount) { RefreshGrids(); return; } // the inventory changed under the rows
            _selectedSlotUI?.SetSelected(false);
            _selectedSlotUI = root.GetChild(index).GetComponent<ItemSlotUI>();
            _selectedSlotUI?.SetSelected(true);
            _selectedSide = side;
            _selectedIndex = index;
            if (_selectedSlotUI != null)
                if (_cardFollower != null) _cardFollower.Follow((RectTransform)_selectedSlotUI.transform,
                                      side == ContainerSide.Container ? _containerViewport : _playerViewport);

            UpdateDetailPanel(inv.Items[index].Item, index, side);
        }

        public void OnSlotRightClicked(int index, Vector2 pos, ContainerSide side)
        {
            ShowContextMenu(index, pos, side);
        }

        public void OnSlotDoubleClicked(int index, ContainerSide side)
        {
            if (side == ContainerSide.Container) TakeBatch(index);
            else if (!_takeOnly) PutBatch(index);
        }

        /// <summary>Units one action on this slot moves right now: 1, or up to 10 while Shift is held.</summary>
        public int BatchSize(int index, ContainerSide side)
        {
            InventorySystem inv = (side == ContainerSide.Container) ? _containerInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count) return 0;
            return BulkTransferRules.Quantity(_bulkHeld, inv.Items[index].Count, 0, 0);
        }

        public void TakeBatch(int index) => TakeItems(index, BatchSize(index, ContainerSide.Container));
        public void PutBatch(int index) => PutItems(index, BatchSize(index, ContainerSide.Player));

        public void TakeItem(int index) => TakeItems(index, 1);
        public void PutItem(int index) => PutItems(index, 1);

        /// <summary>Takes up to <paramref name="quantity"/> units of the slot's item, one unit at a time.</summary>
        public void TakeItems(int index, int quantity)
        {
            if (_containerInventory == null || _playerInventory == null ||
                _containerInventory == _playerInventory || index < 0 || index >= _containerInventory.Count) return;
            ItemSO item = _containerInventory.Items[index].Item;
            if (item == null) return;
            int taken = 0;
            // IsOpen: a listener of the take event may close the window (loot source lost) mid-batch.
            while (IsOpen && taken < quantity && index < _containerInventory.Count &&
                   _containerInventory.Items[index].Item == item && TakeUnit(index, item))
                taken++;
            if (taken == 0) return;
            GameLog.Info(TAG, $"Took {taken} x {item.itemName} from container");
            if (!IsOpen) return;
            RefreshGrids();
            RefreshDetailPanelAfterAction(item, index, ContainerSide.Container);
        }

        /// <summary>Moves every unit to the player (R / Take All button), then closes once the container is empty.</summary>
        public void TakeAll()
        {
            if (!IsOpen || _containerInventory == null || _playerInventory == null ||
                _containerInventory == _playerInventory || _containerInventory.Count == 0) return;
            HideContextMenu();
            int taken = 0;
            int i = 0;
            while (IsOpen && i < _containerInventory.Count)
            {
                ItemSO item = _containerInventory.Items[i].Item;
                int units = _containerInventory.Items[i].Count;
                int moved = 0;
                while (IsOpen && moved < units && item != null && TakeUnit(i, item)) moved++;
                taken += moved;
                // A refused unit (or null item / empty slot) stays: move on to the next slot.
                if (units <= 0 || moved < units) i++;
            }
            if (!IsOpen) return; // a take reaction (quest, loot source lost) already closed the window
            GameLog.Info(TAG, $"Take All: {taken} unit(s) taken, {_containerInventory.Count} slot(s) left");
            if (_containerInventory.Count == 0)
            {
                Close();
                return;
            }
            RefreshGrids();
            ClearSelection();
        }

        // One unit: add to the player first, remove from the container only once accepted.
        private bool TakeUnit(int index, ItemSO item)
        {
            if (!_playerInventory.AddItem(item)) return false;
            _containerInventory.DecrementStack(index);
            _onItemTaken?.Raise(new ContainerItemTakenData { sourceInventory = _containerInventory, item = item });
            return true;
        }

        /// <summary>Puts up to <paramref name="quantity"/> units of the player slot's item into the container.</summary>
        public void PutItems(int index, int quantity)
        {
            if (_takeOnly) return; // loot is take-only
            if (_playerInventory == null || _containerInventory == null ||
                index < 0 || index >= _playerInventory.Count) return;
            ItemSO item = _playerInventory.Items[index].Item;
            if (!ItemSO.CanPlayerPart(item))
            {
                GameLog.Warn(TAG, $"PutItem blocked: {item?.itemName} is a quest item");
                return;
            }
            int put = 0;
            while (put < quantity && index < _playerInventory.Count && _playerInventory.Items[index].Item == item)
            {
                _playerInventory.DecrementStack(index);
                _containerInventory.AddItem(item);
                put++;
            }
            if (put == 0) return;
            GameLog.Info(TAG, $"Put {put} x {item.itemName} into container");
            // Before the repaint: a fact it sets can move this container's goods (FactSeizure), and the grid must show that.
            _onItemPut?.Raise(new ContainerItemPutData { targetInventory = _containerInventory, item = item, count = put });
            RefreshGrids();
            RefreshDetailPanelAfterAction(item, index, ContainerSide.Player);
        }

        // UX 34C: the container's list = Take ×N; the player's list = Put ×N (not in loot) | Equip · Put on quick bar |
        // Split stack. The batch is captured at open: the label is what the click does.
        private void ShowContextMenu(int slotIndex, Vector2 screenPos, ContainerSide side)
        {
            HideContextMenu();
            InventorySystem inv = (side == ContainerSide.Container) ? _containerInventory : _playerInventory;
            if (inv == null || slotIndex < 0 || slotIndex >= inv.Count) return;
            ItemSO item = inv.Items[slotIndex].Item;
            if (item == null) return;

            int qty = BatchSize(slotIndex, side);
            var facts = new ContextMenuFacts { Item = item, Count = inv.Items[slotIndex].Count, TransferEnabled = true };
            ContextMenuHost host;
            if (side == ContainerSide.Container)
            {
                host = ContextMenuHost.OtherList;
                facts.TransferLabel = BulkTransferRules.ActionLabel("Take", qty);
            }
            else
            {
                host = ContextMenuHost.PlayerList;
                // Loot can't be deposited into a corpse; quest items stay with the player.
                if (!_takeOnly && ItemSO.CanPlayerPart(item)) facts.TransferLabel = BulkTransferRules.ActionLabel("Put", qty);
                facts.CanEquip = _equipmentSystem != null && _equipmentSystem.IsEquippable(item) && !_equipmentSystem.IsEquipped(item);
            }

            var model = ItemContextMenuRules.Build(host, facts);
            string[] holdings = _actionBarUI != null ? _actionBarUI.SlotHoldings() : null;
            _activeContextMenu = ItemContextMenuUI.Open(_contextMenuPrefab, _canvas, screenPos, model, holdings,
                action => HandleMenuPick(action, slotIndex, item, side, qty, screenPos),
                slot => AssignQuickBar(slot, slotIndex, item));
        }

        private void HandleMenuPick(ContextMenuAction action, int index, ItemSO item, ContainerSide side, int qty, Vector2 screenPos)
        {
            InventorySystem inv = side == ContainerSide.Container ? _containerInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count || inv.Items[index].Item != item) return; // the list moved
            switch (action)
            {
                case ContextMenuAction.Transfer:
                    if (side == ContainerSide.Container) TakeItems(index, qty);
                    else PutItems(index, qty);
                    break;
                case ContextMenuAction.Equip:
                    if (_equipmentSystem != null) _equipmentSystem.Equip(index); // OnEquipmentChanged repaints the lists
                    break;
                case ContextMenuAction.Split:
                    OpenSplitCard(index, item, screenPos);
                    break;
            }
        }

        private void AssignQuickBar(int slot, int index, ItemSO item)
        {
            if (_actionBarUI == null || _playerInventory == null) return;
            if (index < 0 || index >= _playerInventory.Count || _playerInventory.Items[index].Item != item) return;
            _actionBarUI.AssignFromMenu(slot, index, item);
        }

        private void OpenSplitCard(int index, ItemSO item, Vector2 screenPos)
        {
            CloseSplitCard();
            _activeSplitCard = SplitStackCardUI.Open(_splitCardPrefab, _canvas, screenPos, item.itemName,
                _playerInventory.Items[index].Count, count => SplitStack(index, item, count));
        }

        // The card was open while the game ran: split only if the slot still holds the item, never the whole stack.
        private void SplitStack(int index, ItemSO item, int count)
        {
            if (_playerInventory == null || index < 0 || index >= _playerInventory.Count) return;
            var slot = _playerInventory.Items[index];
            if (slot.Item != item || slot.Count < 2) return;
            if (!_playerInventory.SplitStack(index, Mathf.Min(count, slot.Count - 1))) return;
            RefreshGrids();
            RefreshDetailPanelAfterAction(item, index, ContainerSide.Player);
        }

        private void HideContextMenu()
        {
            if (_activeContextMenu != null) _activeContextMenu.Close();
            _activeContextMenu = null;
            CloseSplitCard();
        }

        private void CloseSplitCard()
        {
            if (_activeSplitCard != null) _activeSplitCard.Close();
            _activeSplitCard = null;
        }

        private void RefreshGrids()
        {
            _selectedSlotUI = null;
            _selectedIndex = -1;
            RefreshGrid(_containerContentRoot, _containerInventory);
            RefreshGrid(_playerContentRoot, _playerInventory);
            if (_takeAllButton != null)
            {
                bool any = _containerInventory != null && _containerInventory.Count > 0;
                _takeAllButton.interactable = any;
                var group = _takeAllButton.GetComponent<CanvasGroup>(); // slate layout: the key well dims with the word
                if (group != null) group.alpha = any ? 1f : TAKE_ALL_DISABLED_ALPHA;
            }
            if (_cardFollower != null) _cardFollower.Clear(); // the followed row is gone; OnSlotSelected follows its replacement
        }

        /// <summary>List back to the top, any scroll inertia stopped.</summary>
        private static void ResetScroll(Transform contentRoot)
        {
            if (!(contentRoot is RectTransform content)) return;
            var scroll = content.GetComponentInParent<ScrollRect>(true);
            if (scroll != null) scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
        }

        private void RefreshGrid(Transform root, InventorySystem inv)
        {
            if (root == null) return;

            // Detach before Destroy (deferred to the end of the frame): OnSlotSelected right after a take / put
            // reads root.GetChild(index) and must get the new row, not the dying one.
            for (int c = root.childCount - 1; c >= 0; c--)
            {
                var child = root.GetChild(c);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            if (inv == null) return;

            var items = inv.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var go = Instantiate(_itemSlotPrefab, root);
                var slotUI = go.GetComponent<ItemSlotUI>();
                slotUI.Bind(items[i].Item, i, items[i].Count);
            }
        }

        private void ClearSelection()
        {
            _selectedSlotUI?.SetSelected(false);
            _selectedSlotUI = null;
            _selectedIndex = -1;
            _detailPanelUI?.Hide();
            if (_cardFollower != null) _cardFollower.Clear();
        }

        private void UpdateDetailPanel(ItemSO item, int slotIndex, ContainerSide side)
        {
            _selectedItem = item;
            _detailPanelUI?.Show(item, ItemPriceContext.Value, 1, _equipmentSystem != null ? _equipmentSystem.Equipped : null);
            if (_cardFollower != null) _cardFollower.MarkLayoutDirty(); // the card's height follows its content
            _containerActions?.Bind(this, slotIndex, item, side, _takeOnly, BatchSize(slotIndex, side));
        }

        // Shift pressed / released: repaint the selected slot's button labels.
        private void RepaintSelection()
        {
            if (_selectedIndex < 0) return;
            InventorySystem inv = (_selectedSide == ContainerSide.Container) ? _containerInventory : _playerInventory;
            if (inv == null || _selectedIndex >= inv.Count) return;
            UpdateDetailPanel(inv.Items[_selectedIndex].Item, _selectedIndex, _selectedSide);
        }

        private void RefreshDetailPanelAfterAction(ItemSO item, int index, ContainerSide side)
        {
            InventorySystem inv = (side == ContainerSide.Container) ? _containerInventory : _playerInventory;
            if (inv != null && index < inv.Count && inv.Items[index].Item == item)
                OnSlotSelected(index, side);
            else
                ClearSelection();
        }
    }
}
