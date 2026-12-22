using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.World;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    /// <summary>
    /// Manages the NPC shop interface. Handles buying and selling items between the player and NPC.
    /// </summary>
    public class NPCTradeUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[NPCTradeUI]";

        [Header("Inventories")]
        [SerializeField] private InventorySystem _playerInventory;
        [Tooltip("The player's equipment: the card compares a picked item with what it would replace (UX 33A). Player.prefab override; null = no comparison.")]
        [SerializeField] private EquipmentSystem _equipmentSystem;
        [Tooltip("OnEquipmentChanged: a quick-bar equip while the screen is open repaints the lists and the card's comparison.")]
        [SerializeField] private GameEventSO_Void _onEquipmentChanged;
        private InventorySystem _npcInventory;

        [Header("Grids")]
        [SerializeField] private Transform _npcContentRoot;
        [SerializeField] private Transform _playerContentRoot;
        [SerializeField] private GameObject _itemSlotPrefab;

        [Header("Detail Panel")]
        [SerializeField] private ItemDetailPanelUI _detailPanelUI;
        [SerializeField] private TradeDetailActions _tradeActions;

        [Header("Context Menu (UX 34C, spec-inventory-context-menu)")]
        [SerializeField] private ItemContextMenuUI _contextMenuPrefab;
        [SerializeField] private SplitStackCardUI _splitCardPrefab;
        [SerializeField] private Canvas _canvas;
        [Tooltip("UICanvas/Game/ActionBar: \"Put on quick bar\" from the player's list (UICanvas override).")]
        [SerializeField] private ActionBarUI _actionBarUI;

        [Header("Sell all trade goods")]
        [SerializeField] private Button _sellAllButton;
        [SerializeField] private TMP_Text _sellAllLabel;
        [Tooltip("OnTitledToast: \"SOLD\" — \"5 trade goods for 42g\".")]
        [SerializeField] private GameEventSO_TitledToast _onTitledToast;
        [Tooltip("OnTradeRefused: Not possible toast when the trader can pay for none, or the player can't pay for a purchase.")]
        [SerializeField] private GameEventSO_String _onTradeRefused;

        [Header("Economy")]
        [SerializeField] private GoldSystem _goldSystem;
        [SerializeField] private GameEventSO_Int _onGoldChanged;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private TMP_Text _npcGoldText;

        [Header("Knockout")]
        [Tooltip("Player knocked out (OnPlayerKnockedOut): the trade window closes. Listened to while open (GO active).")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;

        [Tooltip("An NPC asks to close its dialogue (OnDialogueCloseRequested): the trade window closes when it trades with that NPC (e.g. the NPC leaves the world). Listened to while open.")]
        [SerializeField] private GameEventSO_DialogueCloseRequest _onDialogueCloseRequested;

        [Header("Slate layout (spec-two-list-screens-slate-and-bone)")]
        [Tooltip("Places the framed card level with the picked row; null = the panel stays where the prefab puts it.")]
        [SerializeField] private DetailCardFollowerUI _cardFollower;
        [SerializeField] private RectTransform _npcViewport;
        [SerializeField] private RectTransform _playerViewport;
        [SerializeField] private TMP_FontAsset _headingFont;
        [Tooltip("Title of the trader's column: the trader's name.")]
        [SerializeField] private TMP_Text _npcTitleText;

        private const string DEFAULT_TRADER_TITLE = "Trader";
        private const string NO_GOLD = "-";
        /// <summary>Refusal toast of a purchase the player can't pay for.</summary>
        public const string NOT_ENOUGH_GOLD = "You don't have enough gold.";

        private GoldSystem _npcGoldSystem;

        /// <summary>The trade window is on screen (read by DialogueSystem: the conversation stays staged meanwhile).</summary>
        public bool IsOpen => gameObject.activeInHierarchy;

        private ItemContextMenuUI _activeContextMenu;
        private SplitStackCardUI _activeSplitCard;

        private ItemSlotUI _selectedSlotUI;
        private int _selectedIndex = -1;
        private ItemSO _selectedItem; // the carded item, to reselect it after an outside change
        private TradeSide _selectedSide;
        private bool _bulkHeld; // Shift: buy / sell up to BulkTransferRules.BulkSize affordable units

        private InputSystem_Actions _input;

        private void Awake()
        {
            _input = new InputSystem_Actions();
            if (_cardFollower != null && _detailPanelUI != null) _detailPanelUI.ApplySlateSkin(_headingFont);
            if (_sellAllButton != null) _sellAllButton.onClick.AddListener(SellAllTradeGoods);
        }

        private void OnEnable()
        {
            _onPlayerKnockedOut?.AddListener(HandlePlayerKnockedOut);
            _onDialogueCloseRequested?.AddListener(HandleDialogueCloseRequested);
            if (_input == null) return;
            _input.UI.Enable();
            _input.UI.Cancel.performed += HandleCancel;
            _onGoldChanged?.AddListener(HandleGoldChanged);
            _onEquipmentChanged?.AddListener(HandleEquipmentChanged);
        }

        private void OnDisable()
        {
            _onPlayerKnockedOut?.RemoveListener(HandlePlayerKnockedOut);
            _onDialogueCloseRequested?.RemoveListener(HandleDialogueCloseRequested);
            if (_input == null) return;
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Disable();
            _onGoldChanged?.RemoveListener(HandleGoldChanged);
            _onEquipmentChanged?.RemoveListener(HandleEquipmentChanged);
        }

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        // Shift is polled (no callback on hand-added UI actions); repaint the selection's label + price on change.
        private void Update()
        {
            if (_input == null) return;
            bool bulk = _input.UI.BulkModifier.IsPressed();
            if (bulk == _bulkHeld) return;
            _bulkHeld = bulk;
            RepaintSelection();
        }

        private void HandleGoldChanged(int newGold)
        {
            UpdateGoldDisplay();
            RepaintSelection(); // the affordable batch follows the player's gold
        }

        private void HandlePlayerKnockedOut(bool _)
        {
            if (gameObject.activeInHierarchy) Close();
        }

        // The requester may be a destroyed NPC (region unload): TryGetComponent would throw, so check Unity's null first.
        private void HandleDialogueCloseRequested(Game.AI.NPCPresence requester)
        {
            if (!gameObject.activeInHierarchy || requester == null || _npcInventory == null) return;
            if (requester.TryGetComponent(out InventorySystem inventory) && inventory == _npcInventory) Close();
        }

        private void HandleCancel(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (UiCancelGuard.Blocks) return; // Esc closes the open context menu / split card, not the window
            if (gameObject.activeInHierarchy)
                Close();
        }

        /// <summary>Opens the trade UI with the given NPC inventory and gold system; the trader's name titles its list.</summary>
        public void Open(InventorySystem npcInventory, GoldSystem npcGoldSystem, string npcName = null)
        {
            _npcInventory = npcInventory;
            _npcGoldSystem = npcGoldSystem;
            if (_npcTitleText != null)
                _npcTitleText.text = string.IsNullOrEmpty(npcName) ? DEFAULT_TRADER_TITLE : npcName;
            gameObject.SetActive(true); // enables the UI map (OnEnable)
            _bulkHeld = _input != null && _input.UI.BulkModifier.IsPressed();
            OnScreenOpen();
        }

        public void Close()
        {
            OnScreenClose();
            gameObject.SetActive(false);
            
            // Exit dialogue if we are in one
            var dialogueSystem = FindFirstObjectByType<DialogueSystem>();
            if (dialogueSystem != null && dialogueSystem.IsOpen)
                dialogueSystem.Close();
        }

        public void OnScreenOpen()
        {
            ResetScroll(_npcContentRoot);
            ResetScroll(_playerContentRoot);
            RefreshGrids();
            _detailPanelUI?.Hide();
            UpdateGoldDisplay();
            CursorManager.Unlock();
            GameLog.Info(TAG, "Trade UI opened");
        }

        public void OnScreenClose()
        {
            HideContextMenu();
            ClearSelection();
            if (_cardFollower != null) _cardFollower.HideCard();
            CursorManager.Lock();
            GameLog.Info(TAG, "Trade UI closed");
        }

        private void UpdateGoldDisplay()
        {
            // A trader without a gold system shows a dash, never the previous trader's amount.
            if (_goldText != null)
                _goldText.text = _goldSystem != null ? $"{_goldSystem.Gold}g" : NO_GOLD;
            if (_npcGoldText != null)
                _npcGoldText.text = _npcGoldSystem != null ? $"{_npcGoldSystem.Gold}g" : NO_GOLD;
        }

        public void OnSlotSelected(int index, TradeSide side)
        {
            InventorySystem inv = (side == TradeSide.NPC) ? _npcInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count) return;

            Transform root = (side == TradeSide.NPC) ? _npcContentRoot : _playerContentRoot;
            if (root == null) return;
            if (index >= root.childCount) { RefreshGrids(); return; } // the inventory changed under the rows
            _selectedSlotUI?.SetSelected(false);
            _selectedSlotUI = root.GetChild(index).GetComponent<ItemSlotUI>();
            _selectedSlotUI?.SetSelected(true);
            _selectedIndex = index;
            _selectedSide = side;
            if (_selectedSlotUI != null)
                if (_cardFollower != null) _cardFollower.Follow((RectTransform)_selectedSlotUI.transform,
                                      side == TradeSide.NPC ? _npcViewport : _playerViewport);

            UpdateDetailPanel(inv.Items[index].Item, index, side);
        }

        public void OnSlotRightClicked(int index, Vector2 pos, TradeSide side)
        {
            ShowContextMenu(index, pos, side);
        }

        public void OnSlotDoubleClicked(int index, TradeSide side)
        {
            if (side == TradeSide.NPC) BuyBatch(index);
            else SellBatch(index);
        }

        /// <summary>
        /// Units one buy / sell on this slot moves right now: 1, or with Shift up to 10 the buyer can afford
        /// (player gold for NPC-side items, NPC gold for player-side items). Never below 1 while the slot exists.
        /// </summary>
        public int BatchSize(int index, TradeSide side)
        {
            InventorySystem inv = (side == TradeSide.NPC) ? _npcInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count || inv.Items[index].Item == null) return 0;
            ItemSO item = inv.Items[index].Item;
            bool buying = side == TradeSide.NPC;
            GoldSystem buyer = buying ? _goldSystem : _npcGoldSystem;
            int unitPrice = buying ? item.buyValue : item.sellValue;
            // GoldSystem.TrySpend refuses 0g, so a free item can't be traded in bulk: never advertise a batch.
            bool bulk = _bulkHeld && unitPrice > 0;
            return BulkTransferRules.Quantity(bulk, inv.Items[index].Count, unitPrice, buyer != null ? buyer.Gold : 0);
        }

        public void BuyBatch(int index) => BuyItems(index, BatchSize(index, TradeSide.NPC));
        public void SellBatch(int index) => SellItems(index, BatchSize(index, TradeSide.Player));

        private System.Collections.Generic.IReadOnlyDictionary<EquipmentSlot, ItemSO> Worn =>
            _equipmentSystem != null ? _equipmentSystem.Equipped : null;

        // The quick bar still equips while this screen is open: the equipped item left the player's list and the card's
        // comparison changed. Same reselect rule as after a trade (same item at the same index, else cleared).
        private void HandleEquipmentChanged(bool _)
        {
            ItemSO item = _selectedItem;
            int index = _selectedIndex;
            TradeSide side = _selectedSide;
            HideContextMenu();
            RefreshGrids();
            if (index >= 0) RefreshDetailPanelAfterTrade(item, index, side);
            else ClearSelection();
        }

        private void UpdateDetailPanel(ItemSO item, int slotIndex, TradeSide side)
        {
            _selectedItem = item;
            if (_detailPanelUI == null) return;
            int qty = BatchSize(slotIndex, side);
            bool buying = side == TradeSide.NPC;
            GoldSystem buyer = buying ? _goldSystem : _npcGoldSystem;
            bool affordable = buyer != null && BulkTransferRules.CanPay(buying ? item.buyValue : item.sellValue, qty, buyer.Gold);
            _detailPanelUI.Show(item, buying ? ItemPriceContext.Buy : ItemPriceContext.Sell, qty, Worn, affordable);
            if (_cardFollower != null) _cardFollower.MarkLayoutDirty(); // the card's height follows its content
            _tradeActions?.Bind(this, slotIndex, item, side, _goldSystem, _npcGoldSystem, qty);
        }

        // Shift pressed / released: repaint the selected slot's button label and price row.
        private void RepaintSelection()
        {
            if (_selectedIndex < 0) return;
            InventorySystem inv = (_selectedSide == TradeSide.NPC) ? _npcInventory : _playerInventory;
            if (inv == null || _selectedIndex >= inv.Count) return;
            UpdateDetailPanel(inv.Items[_selectedIndex].Item, _selectedIndex, _selectedSide);
        }

        private void ClearSelection()
        {
            _selectedSlotUI?.SetSelected(false);
            _selectedSlotUI = null;
            _selectedIndex = -1;
            _detailPanelUI?.Hide();
            if (_cardFollower != null) _cardFollower.Clear();
        }

        private void RefreshGrids()
        {
            _selectedSlotUI = null;
            _selectedIndex = -1;
            RefreshGrid(_npcContentRoot, _npcInventory, true);
            RefreshGrid(_playerContentRoot, _playerInventory, false);
            UpdateSellAll();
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

        private void RefreshGrid(Transform root, InventorySystem inv, bool traderSide)
        {
            if (root == null) return;

            // Detach before Destroy (deferred to the end of the frame): OnSlotSelected right after a trade reads
            // root.GetChild(index) and must get the new row, not the dying one.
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
                if (traderSide && slotUI is ItemRowUI row) row.ShowBuyValue(); // the trader's list shows what you pay
            }
        }

        // UX 34C: the trader's list = Buy ×N (Ng); the player's list = Sell ×N (Ng) | Equip · Put on quick bar | Split
        // stack. The batch is captured at open: the label is what the click does.
        private void ShowContextMenu(int slotIndex, Vector2 screenPos, TradeSide side)
        {
            HideContextMenu();
            InventorySystem inv = (side == TradeSide.NPC) ? _npcInventory : _playerInventory;
            if (inv == null || slotIndex < 0 || slotIndex >= inv.Count) return;
            ItemSO item = inv.Items[slotIndex].Item;
            if (item == null) return;

            int qty = BatchSize(slotIndex, side);
            var facts = new ContextMenuFacts { Item = item, Count = inv.Items[slotIndex].Count };
            ContextMenuHost host;
            if (side == TradeSide.NPC)
            {
                host = ContextMenuHost.OtherList;
                int total = item.buyValue * qty;
                facts.TransferLabel = $"{BulkTransferRules.ActionLabel("Buy", qty)} ({total}g)";
                facts.TransferEnabled = item.buyValue > 0 && _goldSystem != null && _goldSystem.Gold >= total; // 0g can't be paid (TrySpend)
            }
            else
            {
                host = ContextMenuHost.PlayerList;
                if (ItemSO.CanPlayerPart(item)) // quest items can't be sold
                {
                    int total = item.sellValue * qty;
                    facts.TransferLabel = $"{BulkTransferRules.ActionLabel("Sell", qty)} ({total}g)";
                    facts.TransferEnabled = item.sellValue > 0 && _npcGoldSystem != null && _npcGoldSystem.Gold >= total;
                }
                facts.CanEquip = _equipmentSystem != null && _equipmentSystem.IsEquippable(item) && !_equipmentSystem.IsEquipped(item);
            }

            var model = ItemContextMenuRules.Build(host, facts);
            string[] holdings = _actionBarUI != null ? _actionBarUI.SlotHoldings() : null;
            _activeContextMenu = ItemContextMenuUI.Open(_contextMenuPrefab, _canvas, screenPos, model, holdings,
                action => HandleMenuPick(action, slotIndex, item, side, qty, screenPos),
                slot => AssignQuickBar(slot, slotIndex, item));
        }

        private void HandleMenuPick(ContextMenuAction action, int index, ItemSO item, TradeSide side, int qty, Vector2 screenPos)
        {
            InventorySystem inv = side == TradeSide.NPC ? _npcInventory : _playerInventory;
            if (inv == null || index < 0 || index >= inv.Count || inv.Items[index].Item != item) return; // the list moved
            switch (action)
            {
                case ContextMenuAction.Transfer:
                    if (side == TradeSide.NPC) BuyItems(index, qty);
                    else SellItems(index, qty);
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
            RefreshDetailPanelAfterTrade(item, index, TradeSide.Player);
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

        // ── Sell all trade goods ─────────────────────────────────────────────

        private void UpdateSellAll()
        {
            if (_sellAllButton == null) return;
            int total = _playerInventory != null ? TradeGoodsSale.TotalValue(_playerInventory.Items) : 0;
            _sellAllButton.gameObject.SetActive(total > 0);
            if (_sellAllLabel != null) _sellAllLabel.text = TradeGoodsSale.ButtonLabel(total);
        }

        /// <summary>
        /// Sells every trade good the player carries as planned by <see cref="TradeGoodsSale.Plan"/>, through the one-unit sell rule,
        /// while the trader can pay. One log line and one toast (or a Not possible toast when nothing sold).
        /// </summary>
        public void SellAllTradeGoods()
        {
            if (_playerInventory == null) return;
            HideContextMenu();
            int carried = TradeGoodsSale.Units(_playerInventory.Items);
            if (carried == 0) return;
            // Before the sales: each one raises the gold event, which repaints the picked row while the list shifts under it.
            ItemSO selected = _selectedItem;
            int selectedIndex = _selectedIndex;
            TradeSide selectedSide = _selectedSide;
            int sold = 0, gold = 0;
            if (_npcGoldSystem != null)
            {
                var plan = TradeGoodsSale.Plan(_playerInventory.Items, _npcGoldSystem.Gold);
                for (int p = plan.Count - 1; p >= 0; p--) // from the last stack back: earlier indices stay valid
                {
                    var (index, planned) = plan[p];
                    ItemSO item = _playerInventory.Items[index].Item;
                    int units = TradeUnits(_playerInventory, _npcInventory, _npcGoldSystem, _goldSystem, item, index,
                                           item.sellValue, planned);
                    sold += units;
                    gold += units * item.sellValue;
                }
            }
            if (sold == 0)
            {
                GameLog.Warn(TAG, $"Sell all trade goods refused: the trader can't pay ({carried} carried)");
                _onTradeRefused?.Raise(TradeGoodsSale.REFUSED);
                return;
            }
            string line = TradeGoodsSale.ResultLine(sold, carried, gold);
            _onTitledToast?.Raise(new TitledToast { title = TradeGoodsSale.TOAST_TITLE.ToUpperInvariant(), body = line });
            RefreshGrids();
            UpdateGoldDisplay();
            // Stacks before the picked row may be gone: follow the picked item, not its old index.
            if (selectedIndex >= 0 && selectedSide == TradeSide.Player && selected != null)
                selectedIndex = IndexOf(_playerInventory, selected, selectedIndex);
            if (selectedIndex >= 0) RefreshDetailPanelAfterTrade(selected, selectedIndex, selectedSide);
            else ClearSelection();
            GameLog.Info(TAG, $"Sold all trade goods: {line}");
        }

        /// <summary>The slot holding <paramref name="item"/>: <paramref name="hint"/> if it still does, else the first one, else -1.</summary>
        private static int IndexOf(InventorySystem inv, ItemSO item, int hint)
        {
            if (hint >= 0 && hint < inv.Count && inv.Items[hint].Item == item) return hint;
            for (int i = 0; i < inv.Count; i++)
                if (inv.Items[i].Item == item) return i;
            return -1;
        }

        public void BuyItem(int index) => BuyItems(index, 1);
        public void SellItem(int index) => SellItems(index, 1);

        /// <summary>Buys up to <paramref name="quantity"/> units, one at a time, stopping when gold runs out.</summary>
        public void BuyItems(int index, int quantity)
        {
            if (_npcInventory == null || _goldSystem == null || index < 0 || index >= _npcInventory.Count) return;
            ItemSO item = _npcInventory.Items[index].Item;
            if (item == null) return;
            if (!BulkTransferRules.CanPay(item.buyValue, 1, _goldSystem.Gold)) // a double click on an unaffordable row
            {
                GameLog.Info(TAG, $"Buy refused: {item.itemName} costs {item.buyValue}g, player has {_goldSystem.Gold}g");
                _onTradeRefused?.Raise(NOT_ENOUGH_GOLD);
                return;
            }
            int units = TradeUnits(_npcInventory, _playerInventory, _goldSystem, _npcGoldSystem, item, index,
                                   item.buyValue, quantity);
            if (units == 0) return;
            FinishTrade(item, index, TradeSide.NPC, $"Bought {units} x {item.itemName} for {units * item.buyValue}g");
        }

        /// <summary>Sells up to <paramref name="quantity"/> units, one at a time, stopping when the NPC runs out of gold.</summary>
        public void SellItems(int index, int quantity)
        {
            if (_playerInventory == null || index < 0 || index >= _playerInventory.Count) return;
            ItemSO item = _playerInventory.Items[index].Item;
            if (!ItemSO.CanPlayerPart(item))
            {
                GameLog.Warn(TAG, $"SellItem blocked: {item?.itemName} is a quest item");
                return;
            }
            if (_npcGoldSystem == null)
            {
                GameLog.Warn(TAG, $"SellItem blocked: NPC has no gold system ({item.itemName})");
                return;
            }
            int units = TradeUnits(_playerInventory, _npcInventory, _npcGoldSystem, _goldSystem, item, index,
                                   item.sellValue, quantity);
            if (units == 0)
            {
                GameLog.Warn(TAG, $"SellItem blocked: NPC cannot afford {item.itemName} ({item.sellValue}g)");
                return;
            }
            FinishTrade(item, index, TradeSide.Player, $"Sold {units} x {item.itemName} for {units * item.sellValue}g");
        }

        // Moves units one at a time with the one-unit rules (payer spends, receiver gets paid, item changes hands).
        private static int TradeUnits(InventorySystem fromInv, InventorySystem toInv, GoldSystem payer,
                                      GoldSystem receiverGold, ItemSO item, int index, int unitPrice, int quantity)
        {
            int units = 0;
            while (units < quantity && index < fromInv.Count && fromInv.Items[index].Item == item &&
                   payer.TrySpend(unitPrice))
            {
                receiverGold?.Add(unitPrice);
                fromInv.DecrementStack(index);
                toInv?.AddItem(item);
                units++;
            }
            return units;
        }

        private void FinishTrade(ItemSO item, int index, TradeSide fromSide, string logMessage)
        {
            RefreshGrids();
            UpdateGoldDisplay();
            RefreshDetailPanelAfterTrade(item, index, fromSide);
            GameLog.Info(TAG, logMessage);
        }

        private void RefreshDetailPanelAfterTrade(ItemSO item, int index, TradeSide side)
        {
            InventorySystem inv = (side == TradeSide.NPC) ? _npcInventory : _playerInventory;
            if (inv != null && index < inv.Count && inv.Items[index].Item == item)
                OnSlotSelected(index, side);
            else
                ClearSelection();
        }
    }
}
