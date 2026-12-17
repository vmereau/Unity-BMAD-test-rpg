using System.Collections.Generic;
using Game.Core;
using Game.Crafting;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Crafting screen opened by <see cref="CookingSystem"/>, in the Slate &amp; Bone two-list layout
    /// (spec-crafting-slate-and-bone, UX 21A / 22A; spec-crafting-player-side-left): the player's materials for this
    /// station on the left, the station column on the right ("Cooking fire" / "Anvil", with the Experiment · Recipes
    /// words), the card in the lane between,
    /// level with the picked row of either list. A <see cref="CraftingKind.Smithing"/> station (anvil) has Recipes only.
    /// <b>Experiment</b>: three wells holding ingredient references; Cook gives the matching station recipe's output (and
    /// teaches the recipe the first time, via its <see cref="RecipeFact"/>) or the failed dish.
    /// <b>Recipes</b>: the station's recipes the player knows; the picked one is made n times (stepper, capped by materials).
    /// Same lifecycle as <see cref="ContainerUI"/>: Esc / player death closes it.
    /// </summary>
    public class CookingUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[CookingUI]";
        private const string EMPTY_HINT = "Place ingredients";
        private const string NOT_ENOUGH_HINT = "Not enough ingredients";
        private const string UNKNOWN_RESULT_HINT = "Unknown result";
        private const string NEVER_COOKED = "Never cooked";
        private const string COOKED_ONCE = "Cooked once";
        private const string NEVER_FORGED = "Never forged";
        private const string FORGED_ONCE = "Forged once";
        private const string COOK_LABEL = "Cook";
        private const string FORGE_LABEL = "Forge";

        private enum CardMode { None, Recipe, Material, Ingredient }

        [SerializeField] private InventorySystem _playerInventory;
        [Tooltip("Content of the materials list (left column).")]
        [SerializeField] private Transform _playerContentRoot;
        [Tooltip("Prefabs/UI/Inventory/InventoryRow.prefab.")]
        [SerializeField] private GameObject _itemSlotPrefab;
        [Tooltip("Station column title: \"Cooking fire\" / \"Anvil\".")]
        [SerializeField] private TMP_Text _titleText;
        [Tooltip("Materials column title: \"Ingredients\" / \"Materials\".")]
        [SerializeField] private TMP_Text _materialsTitleText;
        [SerializeField] private TMP_Text _noMaterialsText;

        [Header("Views (Experiment · Recipes words)")]
        [SerializeField] private Button _experimentWord;
        [SerializeField] private Button _recipesWord;
        [SerializeField] private GameObject _experimentPanel;
        [SerializeField] private GameObject _recipesPanel;

        [Header("Experiment")]
        [SerializeField] private CookingIngredientSlotUI[] _ingredientSlots;
        [Tooltip("RESULT line value: state text, the known dish, or Unknown result.")]
        [SerializeField] private TMP_Text _resultValueText;
        [SerializeField] private Button _cookButton;
        private TMP_Text _cookLabel; // the button's word, greyed with it
        [Tooltip("Last cook / refusal message, under Cook.")]
        [SerializeField] private TMP_Text _messageText;
        [Tooltip("Given when the experiment matches no station recipe.")]
        [SerializeField] private ItemSO _failedDish;
        [Tooltip("Set the first time an Experiment cook discovers a recipe whose output is a Meal (WorldFact_Cooking_MealDiscovered). " +
                 "Null = not tracked.")]
        [SerializeField] private WorldFact _mealDiscoveredFact;

        [Header("Recipes")]
        [SerializeField] private Transform _recipeListRoot;
        [SerializeField] private CookingRecipeRowUI _recipeRowPrefab;
        [SerializeField] private TMP_Text _noRecipesText;

        [Header("Card")]
        [Tooltip("Item card of the picked recipe's output, material or ingredient (no price).")]
        [SerializeField] private ItemDetailPanelUI _recipeItemPanel;
        [Tooltip("Lower card block nested under the panel's ActionsContainer: NEEDS, stepper, count, button.")]
        [SerializeField] private CookingRecipeActions _recipeActions;
        [Tooltip("Keeps the framed card level with the picked row.")]
        [SerializeField] private DetailCardFollowerUI _cardFollower;
        [SerializeField] private RectTransform _recipeViewport;
        [SerializeField] private RectTransform _playerViewport;
        [SerializeField] private TMP_FontAsset _headingFont;

        // Closes on death: an open screen would block loading and its Esc would re-lock the death screen's cursor.
        [SerializeField] private GameEventSO_Void _onPlayerDied;
        [Tooltip("Player knocked out (OnPlayerKnockedOut): closes like a death.")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        // Action bar hotkeys stay live while the screen is open (and Cook must refresh the HUD bar): both sides use this channel.
        [SerializeField] private GameEventSO_Int _onActionBarUsed;

        private readonly List<RecipeSO> _knownRecipes = new List<RecipeSO>();
        private readonly List<CookingRecipeRowUI> _recipeRows = new List<CookingRecipeRowUI>();
        private readonly List<ItemRowUI> _materialRows = new List<ItemRowUI>();
        private readonly List<ItemSO> _consumed = new List<ItemSO>();
        private readonly List<CraftingNeed> _needs = new List<CraftingNeed>();
        private RecipeSO[] _recipes;
        private ItemSO[] _slots;
        private RecipeSO _selectedRecipe;
        private ItemSO _pickedMaterial;
        private int _pickedMaterialIndex = -1;
        private CardMode _cardMode;
        private int _craftQuantity = 1;
        private bool _recipesTabActive;
        private CraftingKind _kind;
        private InputSystem_Actions _input;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _input = new InputSystem_Actions();
            _slots = new ItemSO[_ingredientSlots != null ? _ingredientSlots.Length : 0];
            if (_slots.Length != RecipeSO.MAX_INGREDIENTS)
                GameLog.Warn(TAG, $"{_slots.Length} ingredient wells wired, recipes allow up to {RecipeSO.MAX_INGREDIENTS}");
            if (_failedDish == null)
                GameLog.Warn(TAG, "No failed dish assigned — unmatched experiments can't be cooked");
            if (_mealDiscoveredFact == null)
                GameLog.Warn(TAG, "No meal-discovered fact assigned — discovering a meal by experimenting isn't recorded");
            if (_playerInventory == null)
                GameLog.Warn(TAG, "No player inventory assigned (Player.prefab override) — nothing can be listed or crafted");
            if (_recipeItemPanel == null)
                GameLog.Warn(TAG, "No item panel assigned — the crafting card stays empty");
            if (_recipeActions == null || _recipeActions.CraftButton == null)
                GameLog.Warn(TAG, "Recipe actions or their craft button not assigned — recipes can't be crafted");
            if (_recipeItemPanel != null) _recipeItemPanel.ApplySlateSkin(_headingFont);
            _cookButton?.onClick.AddListener(CookExperiment);
            if (_recipeActions != null)
            {
                _recipeActions.CraftButton?.onClick.AddListener(HandleCardButton);
                _recipeActions.MinusButton?.onClick.AddListener(DecreaseQuantity);
                _recipeActions.PlusButton?.onClick.AddListener(IncreaseQuantity);
            }
            _experimentWord?.onClick.AddListener(ShowExperimentTab);
            _recipesWord?.onClick.AddListener(ShowRecipesTab);
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Enable();
            _input.UI.Cancel.performed += HandleCancel;
            _onPlayerDied?.AddListener(HandlePlayerDied);
            _onPlayerKnockedOut?.AddListener(HandlePlayerDied);
            _onActionBarUsed?.AddListener(HandleActionBarUsed);
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Disable();
            _onPlayerDied?.RemoveListener(HandlePlayerDied);
            _onPlayerKnockedOut?.RemoveListener(HandlePlayerDied);
            _onActionBarUsed?.RemoveListener(HandleActionBarUsed);
        }

        private void OnDestroy()
        {
            _cookButton?.onClick.RemoveListener(CookExperiment);
            if (_recipeActions != null)
            {
                _recipeActions.CraftButton?.onClick.RemoveListener(HandleCardButton);
                _recipeActions.MinusButton?.onClick.RemoveListener(DecreaseQuantity);
                _recipeActions.PlusButton?.onClick.RemoveListener(IncreaseQuantity);
            }
            _experimentWord?.onClick.RemoveListener(ShowExperimentTab);
            _recipesWord?.onClick.RemoveListener(ShowRecipesTab);
            _input?.Dispose();
        }

        private void HandleCancel(InputAction.CallbackContext ctx)
        {
            if (gameObject.activeInHierarchy)
                Close();
        }

        private void HandlePlayerDied(bool _)
        {
            if (IsOpen) Close();
        }

        private void HandleActionBarUsed(int _)
        {
            if (IsOpen) Refresh(); // a hotkey consumed an item → lists and counts follow
        }

        /// <param name="stationName">The station's name tag; the screen titles itself by <paramref name="kind"/> (UX 21A).</param>
        public void Open(RecipeSO[] recipes, string stationName, CraftingKind kind = CraftingKind.Cooking)
        {
            _recipes = recipes;
            _kind = kind;
            if (_titleText != null) _titleText.text = CraftingScreenRules.StationTitle(kind);
            if (_materialsTitleText != null) _materialsTitleText.text = CraftingScreenRules.MaterialsTitle(kind);
            gameObject.SetActive(true);
            OnScreenOpen();
            GameLog.Info(TAG, $"Opened at {stationName}");
        }

        public void Close()
        {
            OnScreenClose();
            gameObject.SetActive(false);
        }

        public void OnScreenOpen()
        {
            ClearSlots(); // the wells are references — always empty on open
            _selectedRecipe = null;
            SetMessage(null);
            // Smithing has no Experiment view: only known recipes can be forged.
            if (_experimentWord != null) _experimentWord.gameObject.SetActive(HasExperiment);
            if (_recipesWord != null) _recipesWord.gameObject.SetActive(HasExperiment); // one view: no words
            SetTab(!HasExperiment);
            CursorManager.Unlock();
            IsOpen = true;
            GameLog.Info(TAG, $"Crafting UI opened ({_kind})");
        }

        public void OnScreenClose()
        {
            ClearSlots();
            ClearPick();
            if (_recipeItemPanel != null) _recipeItemPanel.Hide();
            if (_cardFollower != null) _cardFollower.HideCard();
            CursorManager.Lock();
            IsOpen = false;
            GameLog.Info(TAG, $"Crafting UI closed ({_kind})");
        }

        // ── Views ─────────────────────────────────────────────────────────────

        public void ShowExperimentTab()
        {
            if (HasExperiment) SetTab(false);
        }

        private bool HasExperiment => _kind == CraftingKind.Cooking;

        public void ShowRecipesTab() => SetTab(true);

        private void SetTab(bool recipes)
        {
            _recipesTabActive = recipes;
            if (_experimentPanel != null) _experimentPanel.SetActive(!recipes);
            if (_recipesPanel != null) _recipesPanel.SetActive(recipes);
            SetWordOpen(_experimentWord, !recipes);
            SetWordOpen(_recipesWord, recipes);
            ClearPick();
            _cardMode = recipes ? CardMode.Recipe : CardMode.None; // Recipes picks its first recipe in RefreshRecipes
            _craftQuantity = 1;
            Refresh();
        }

        private static void SetWordOpen(Button word, bool open)
        {
            if (word == null) return;
            word.interactable = !open; // the open word is the non-interactable one (bone)
            var bar = word.transform.Find("ActiveBar");
            if (bar != null) bar.gameObject.SetActive(open);
        }

        // ── Picks ─────────────────────────────────────────────────────────────

        public void SelectRecipe(RecipeSO recipe)
        {
            if (recipe == null) return;
            if (recipe != _selectedRecipe) _craftQuantity = 1;
            _selectedRecipe = recipe;
            _cardMode = CardMode.Recipe;
            ClearPick();
            Repaint();
        }

        /// <summary>A click on a materials row: its card in the lane (Experiment: with "Add to the pot").</summary>
        public void SelectMaterial(int inventoryIndex)
        {
            ItemRowUI row = FindMaterialRow(inventoryIndex);
            if (row == null || row.Item == null) return;
            _pickedMaterial = row.Item;
            _pickedMaterialIndex = inventoryIndex;
            _cardMode = _recipesTabActive ? CardMode.Material : CardMode.Ingredient;
            Repaint();
        }

        private void ClearPick()
        {
            _pickedMaterial = null;
            _pickedMaterialIndex = -1;
        }

        private void HandleCardButton()
        {
            if (_cardMode == CardMode.Recipe) CookSelectedRecipe();
            else if (_cardMode == CardMode.Ingredient) AddPickedToPot();
        }

        private void DecreaseQuantity() => SetQuantity(_craftQuantity - 1);

        private void IncreaseQuantity() => SetQuantity(_craftQuantity + 1);

        private void SetQuantity(int quantity)
        {
            EventSystem.current?.SetSelectedGameObject(null); // Submit (Enter / Space) must not step it again
            int max = _selectedRecipe != null ? CookingRules.MaxCrafts(_selectedRecipe.ingredients, CountOf) : 0;
            _craftQuantity = CraftingScreenRules.ClampQuantity(quantity, max);
            PaintCard();
        }

        // ── Experiment wells ──────────────────────────────────────────────────

        public void SetIngredient(int slotIndex, ItemSO item)
        {
            if (item == null || _slots == null || slotIndex < 0 || slotIndex >= _slots.Length) return;
            if (!HasExperiment) return; // smithing: no pot
            if (!item.isIngredient)
            {
                SetMessage($"{item.itemName} isn't an ingredient");
                return;
            }
            _slots[slotIndex] = item;
            SetMessage(null);
            RefreshExperiment();
            Repaint();
        }

        public void SetIngredientFromInventory(int index)
        {
            if (_recipesTabActive) return; // double-click only fills the pot
            // Read the item the player sees on the clicked row, not Items[index] — the list may lag the inventory.
            ItemRowUI row = FindMaterialRow(index);
            if (row == null || row.Item == null) return;
            if (!row.Item.isIngredient) return; // the list holds ingredients only — defensive
            int empty = System.Array.IndexOf(_slots, null);
            if (empty >= 0) SetIngredient(empty, row.Item);
        }

        private void AddPickedToPot()
        {
            if (_pickedMaterial == null || _slots == null) return;
            EventSystem.current?.SetSelectedGameObject(null); // Submit must not repeat the add
            if (CanAddToPot(_pickedMaterial)) SetIngredient(System.Array.IndexOf(_slots, null), _pickedMaterial);
        }

        /// <summary>A well is free and the player holds a unit of <paramref name="item"/> not already in the pot.</summary>
        private bool CanAddToPot(ItemSO item) =>
            item != null && _slots != null && System.Array.IndexOf(_slots, null) >= 0
            && CountOf(item) > CookingRules.CountIn(_slots, item);

        // The list holds the station's materials only, so a row's position isn't its inventory index — match SlotIndex.
        private ItemRowUI FindMaterialRow(int inventoryIndex)
        {
            if (inventoryIndex < 0) return null;
            foreach (ItemRowUI row in _materialRows)
                if (row != null && row.SlotIndex == inventoryIndex)
                    return row;
            return null;
        }

        public void ClearIngredient(int slotIndex)
        {
            if (_slots == null || slotIndex < 0 || slotIndex >= _slots.Length) return;
            _slots[slotIndex] = null;
            SetMessage(null);
            RefreshExperiment();
            Repaint();
        }

        private void ClearSlots()
        {
            if (_slots != null) System.Array.Clear(_slots, 0, _slots.Length);
        }

        // ── Cooking ───────────────────────────────────────────────────────────

        public void CookExperiment()
        {
            if (_playerInventory == null || !HasExperiment) return;
            EventSystem.current?.SetSelectedGameObject(null); // Submit (Enter / Space) must not repeat the cook
            if (CookingRules.EvaluateExperiment(_slots, CountOf) != ExperimentState.Ready) return;

            RecipeSO recipe = CookingRules.FindRecipe(_recipes, _slots);
            ItemSO result = recipe != null ? recipe.output : _failedDish;
            if (result == null)
            {
                GameLog.Warn(TAG, "No recipe matches and no failed dish is assigned — nothing cooked");
                return;
            }
            if (!TryCraft(_slots, result)) return;

            if (recipe != null && recipe.knownFact != null && WorldStateManager.Instance == null)
                GameLog.Warn(TAG, $"No WorldStateManager (Core not loaded?) — {recipe.name} can't be learned");
            bool learned = recipe != null && recipe.knownFact != null && WorldStateManager.Instance != null && !IsKnown(recipe);
            if (learned) WorldStateManager.Instance.SetRecipeKnown(recipe.knownFact);
            if (_mealDiscoveredFact != null && CookingRules.IsMealDiscovery(learned, result)
                && !WorldStateManager.Instance.GetFact(_mealDiscoveredFact))
                WorldStateManager.Instance.SetWorldEvent(_mealDiscoveredFact, true);
            if (recipe != null) CountCraft(recipe);
            SetMessage(learned ? $"New recipe: {result.itemName}" : $"Cooked {result.itemName}");
            GameLog.Info(TAG, $"Experiment → {result.itemName}{(learned ? " (recipe learned)" : string.Empty)}");

            ClearShortSlots();
            NotifyInventoryChanged();
        }

        /// <summary>Makes the picked recipe as many times as the stepper says (capped by the materials held now).</summary>
        public void CookSelectedRecipe()
        {
            if (_playerInventory == null || _selectedRecipe == null) return;
            EventSystem.current?.SetSelectedGameObject(null);
            RecipeSO recipe = _selectedRecipe;
            int batch = CraftingScreenRules.ClampQuantity(_craftQuantity, CookingRules.MaxCrafts(recipe.ingredients, CountOf));
            int crafted = 0;
            bool refunded = false;
            for (int i = 0; i < batch; i++)
            {
                if (!CookingRules.HasIngredients(recipe.ingredients, CountOf)) break;
                // TryCraft refunds a failed unit and notifies on its own; the units already made stay made.
                if (!TryCraft(recipe.ingredients, recipe.output)) { refunded = true; break; }
                CountCraft(recipe);
                crafted++;
            }
            if (crafted == 0) return;
            GameLog.Info(TAG, $"Crafted recipe {recipe.name} ×{crafted} of {batch} ({_kind}) → {recipe.output.itemName}");
            if (!refunded) NotifyInventoryChanged(); // one inventory notify per batch
        }

        /// <summary>Consumes one unit per (non-null) ingredient then adds <paramref name="result"/>; refunds everything on failure.</summary>
        private bool TryCraft(IReadOnlyList<ItemSO> ingredients, ItemSO result)
        {
            _consumed.Clear();
            for (int i = 0; i < ingredients.Count; i++)
            {
                ItemSO item = ingredients[i];
                if (item == null) continue;
                if (!_playerInventory.TryConsume(item))
                {
                    GameLog.Warn(TAG, $"Could not consume {item.itemName} — nothing cooked");
                    Refund();
                    return false;
                }
                _consumed.Add(item);
            }
            if (!_playerInventory.AddItem(result))
            {
                GameLog.Warn(TAG, $"Could not add {result.itemName} — ingredients refunded");
                Refund();
                return false;
            }
            return true;
        }

        private void Refund()
        {
            foreach (ItemSO item in _consumed)
                if (!_playerInventory.ReturnItem(item))
                    GameLog.Error(TAG, $"Refund failed — {item.itemName} lost");
            _consumed.Clear();
            NotifyInventoryChanged(); // consume + re-add may reorder slots → the HUD bar re-validates too
        }

        private void NotifyInventoryChanged()
        {
            // Inventory slots changed → the HUD action bar re-validates its bindings; our own listener refreshes this screen.
            if (_onActionBarUsed != null) _onActionBarUsed.Raise(ActionBarSystem.REFRESH_ONLY_SLOT);
            else Refresh();
        }

        /// <summary>After a cook: a well whose item no longer has enough units (counting earlier wells) clears.</summary>
        private void ClearShortSlots()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                ItemSO item = _slots[i];
                if (item == null) continue;
                int usedSoFar = 0;
                for (int j = 0; j <= i; j++)
                    if (_slots[j] == item) usedSoFar++;
                if (usedSoFar > CountOf(item)) _slots[i] = null;
            }
        }

        // ── Refresh (rebuild rows) / Repaint (picks, marks, card) ────────────

        private void Refresh()
        {
            RebuildMaterials();
            if (_recipesTabActive) RebuildRecipes();
            else RefreshExperiment();
            Repaint();
        }

        /// <summary>Selection and marks only: rows are never rebuilt on a pick, so a double-click lands on the same row.</summary>
        private void Repaint()
        {
            if (_pickedMaterial != null && FindMaterialRow(_pickedMaterialIndex)?.Item != _pickedMaterial)
            {
                // The stack moved (a cook reorders slots): follow the item to its first row, else drop the pick.
                ItemRowUI moved = _materialRows.Find(r => r != null && r.Item == _pickedMaterial);
                if (moved != null) _pickedMaterialIndex = moved.SlotIndex;
                else
                {
                    ClearPick();
                    _cardMode = _recipesTabActive ? CardMode.Recipe : CardMode.None; // Recipes: back to the recipe card
                }
            }
            PaintMaterials();
            if (_recipesTabActive) PaintRecipes();
            PaintCard();
        }

        private void RebuildMaterials()
        {
            DestroyRows(_playerContentRoot);
            _materialRows.Clear();
            if (_playerInventory != null && _itemSlotPrefab != null && _playerContentRoot != null)
            {
                // Only the station's materials are listed; each row keeps its inventory index (SlotIndex).
                var items = _playerInventory.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    if (!CookingRules.IsMaterialFor(_kind, items[i].Item)) continue;
                    var row = Instantiate(_itemSlotPrefab, _playerContentRoot).GetComponent<ItemRowUI>();
                    if (row == null) continue;
                    row.Bind(items[i].Item, i, items[i].Count);
                    _materialRows.Add(row);
                }
            }
            if (_noMaterialsText != null)
            {
                _noMaterialsText.text = CraftingScreenRules.NoMaterialsLine(_kind);
                _noMaterialsText.gameObject.SetActive(_materialRows.Count == 0);
            }
            if (_cardFollower != null) _cardFollower.Clear(); // the followed row is gone; PaintCard follows its replacement
        }

        private void PaintMaterials()
        {
            foreach (ItemRowUI row in _materialRows)
            {
                if (row == null) continue;
                row.SetSelected(_pickedMaterial != null && row.SlotIndex == _pickedMaterialIndex);
                row.SetInUse(IsInUse(row.Item));
            }
        }

        // Recipes: the picked recipe's materials; Experiment: what lies in the pot.
        private bool IsInUse(ItemSO item)
        {
            if (item == null) return false;
            if (_recipesTabActive)
                return _selectedRecipe != null && CookingRules.CountIn(_selectedRecipe.ingredients, item) > 0;
            return _slots != null && System.Array.IndexOf(_slots, item) >= 0;
        }

        private void RebuildRecipes()
        {
            _knownRecipes.Clear();
            if (_recipes != null)
                foreach (RecipeSO recipe in _recipes)
                    if (recipe != null && recipe.IsComplete && IsKnown(recipe) && !_knownRecipes.Contains(recipe))
                        _knownRecipes.Add(recipe);

            if (_selectedRecipe == null || !_knownRecipes.Contains(_selectedRecipe))
            {
                _selectedRecipe = _knownRecipes.Count > 0 ? _knownRecipes[0] : null;
                _craftQuantity = 1;
            }

            DestroyRows(_recipeListRoot);
            _recipeRows.Clear();
            if (_recipeListRoot != null && _recipeRowPrefab != null)
                foreach (RecipeSO recipe in _knownRecipes)
                    _recipeRows.Add(Instantiate(_recipeRowPrefab, _recipeListRoot));

            if (_noRecipesText != null)
            {
                _noRecipesText.text = CraftingScreenRules.NoRecipesLine(_kind);
                _noRecipesText.gameObject.SetActive(_knownRecipes.Count == 0);
            }
        }

        private void PaintRecipes()
        {
            for (int i = 0; i < _recipeRows.Count && i < _knownRecipes.Count; i++)
            {
                RecipeSO recipe = _knownRecipes[i];
                int missing = CookingRules.MissingUnits(recipe.ingredients, CountOf);
                _recipeRows[i].Bind(recipe, recipe == _selectedRecipe,
                    CraftingScreenRules.RecipeWord(CookingRules.MaxCrafts(recipe.ingredients, CountOf), missing), missing > 0);
            }
        }

        private void RefreshExperiment()
        {
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null && CountOf(_slots[i]) <= 0) _slots[i] = null; // item gone → well clears
                if (_ingredientSlots[i] != null) _ingredientSlots[i].Bind(_slots[i]);
            }

            ExperimentState state = CookingRules.EvaluateExperiment(_slots, CountOf);
            RecipeSO match = state == ExperimentState.Ready ? CookingRules.FindRecipe(_recipes, _slots) : null;
            // Never reveal an undiscovered recipe: the dish is named only when the match is already known.
            ItemSO preview = match != null && IsKnown(match) ? match.output : null;

            if (_resultValueText != null)
            {
                _resultValueText.text = state switch
                {
                    ExperimentState.Empty => EMPTY_HINT,
                    ExperimentState.NotEnough => NOT_ENOUGH_HINT,
                    _ => preview != null ? preview.itemName : UNKNOWN_RESULT_HINT
                };
                _resultValueText.fontStyle = preview != null ? FontStyles.Normal : FontStyles.Italic;
                _resultValueText.overflowMode = UiSlate.EllipsisCut(_resultValueText); // "…" only when upright
                _resultValueText.color = preview != null ? UiSlate.Bone : UiSlate.TextSecond;
            }
            if (_cookLabel == null && _cookButton != null) _cookLabel = _cookButton.GetComponentInChildren<TMP_Text>(true);
            SlateButton.SetAvailable(_cookButton, _cookLabel,
                state == ExperimentState.Ready && (match != null || _failedDish != null));
        }

        private void PaintCard()
        {
            if (_recipeItemPanel == null) return;
            switch (_cardMode)
            {
                case CardMode.Recipe when _recipesTabActive && _selectedRecipe != null:
                    int max = CookingRules.MaxCrafts(_selectedRecipe.ingredients, CountOf);
                    _craftQuantity = CraftingScreenRules.ClampQuantity(_craftQuantity, max);
                    _recipeItemPanel.Show(_selectedRecipe.output, ItemPriceContext.None);
                    if (_recipeActions != null)
                    {
                        CraftingScreenRules.Needs(_selectedRecipe.ingredients, CountOf, _needs);
                        _recipeActions.ShowRecipe(_needs, _craftQuantity, max,
                            FormatCraftCount(CraftCount(_selectedRecipe), _kind),
                            _kind == CraftingKind.Smithing ? FORGE_LABEL : COOK_LABEL, max > 0);
                    }
                    Follow(RecipeRowOf(_selectedRecipe), _recipeViewport);
                    break;
                case CardMode.Material when _pickedMaterial != null:
                    _recipeItemPanel.Show(_pickedMaterial, ItemPriceContext.None);
                    _recipeActions?.HideAll();
                    Follow(MaterialRowRect(), _playerViewport);
                    break;
                case CardMode.Ingredient when _pickedMaterial != null:
                    _recipeItemPanel.Show(_pickedMaterial, ItemPriceContext.None);
                    _recipeActions?.ShowButtonOnly(CraftingScreenRules.ADD_TO_POT, CanAddToPot(_pickedMaterial));
                    Follow(MaterialRowRect(), _playerViewport);
                    break;
                default:
                    _recipeItemPanel.Hide();
                    _cardFollower?.Clear();
                    break;
            }
        }

        private void Follow(RectTransform row, RectTransform viewport)
        {
            if (_cardFollower == null) return;
            if (row != null) _cardFollower.Follow(row, viewport);
            else _cardFollower.Clear();
            _cardFollower.MarkLayoutDirty(); // the card's height follows its content
        }

        private RectTransform RecipeRowOf(RecipeSO recipe)
        {
            foreach (CookingRecipeRowUI row in _recipeRows)
                if (row != null && row.Recipe == recipe) return (RectTransform)row.transform;
            return null;
        }

        private RectTransform MaterialRowRect()
        {
            ItemRowUI row = FindMaterialRow(_pickedMaterialIndex);
            return row != null ? (RectTransform)row.transform : null;
        }

        // Destroy is deferred: detach first so nothing finds the dying rows by position this frame.
        private static void DestroyRows(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        /// <summary>"Never cooked" / "Cooked once" / "Cooked N times" (smithing: "forged").</summary>
        public static string FormatCraftCount(int count, CraftingKind kind = CraftingKind.Cooking) => kind switch
        {
            CraftingKind.Smithing => count switch
            {
                <= 0 => NEVER_FORGED,
                1 => FORGED_ONCE,
                _ => $"Forged {count} times"
            },
            _ => count switch
            {
                <= 0 => NEVER_COOKED,
                1 => COOKED_ONCE,
                _ => $"Cooked {count} times"
            }
        };

        // ── Helpers ───────────────────────────────────────────────────────────

        private int CountOf(ItemSO item) =>
            _playerInventory != null && item != null ? _playerInventory.CountOf(item) : 0;

        /// <summary>Counts a successful cook of <paramref name="recipe"/> (no fact or no WorldStateManager → not counted).</summary>
        private static void CountCraft(RecipeSO recipe)
        {
            if (recipe.knownFact == null || WorldStateManager.Instance == null) return;
            WorldStateManager.Instance.AddRecipeCraft(recipe.knownFact);
        }

        private static int CraftCount(RecipeSO recipe) =>
            recipe.knownFact != null && WorldStateManager.Instance != null
                ? WorldStateManager.Instance.GetRecipeCraftCount(recipe.knownFact) : 0;

        private static bool IsKnown(RecipeSO recipe) =>
            recipe.knownFact != null && WorldStateManager.Instance != null && WorldStateManager.Instance.IsRecipeKnown(recipe.knownFact);

        private void SetMessage(string message)
        {
            if (_messageText == null) return;
            _messageText.text = message ?? string.Empty;
            _messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }
    }
}
