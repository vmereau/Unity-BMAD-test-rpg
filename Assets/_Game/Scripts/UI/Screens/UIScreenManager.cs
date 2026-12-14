using Game.Core;
using Game.Factions;
using Game.Player;
using Game.Quest;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public enum ScreenTab { Inventory = 0, QuestLog = 1, CharacterStats = 2, Skills = 3, Factions = 4, Glossary = 5, Map = 6 }

    /// <summary>
    /// Opens / closes the character tabs (I / J / G / P / K / O / M, tab buttons) and routes Esc:
    /// open tab → close it; Game Menu open → <see cref="GameMenuUI.HandleBack"/>; plain gameplay → open the Game Menu.
    /// "Plain gameplay" is sampled in LateUpdate (previous frame), so the Esc press that closes a dialogue /
    /// container / trade window (whose own Cancel handlers re-lock the cursor this frame) never also opens the menu.
    /// Closes every tab when a load starts or the player dies. Tabs never open over a world screen (cursor already unlocked).
    /// A tab root with an <see cref="ITabGate"/> (the Map) may refuse: its refusal is toasted and its word greyed.
    /// While any tab is open the HUD is hidden (<see cref="HudVisibilityUI.AddHider"/>), released on every close path.
    /// </summary>
    public class UIScreenManager : MonoBehaviour
    {
        private const string TAG = "[UIScreenManager]";

        [SerializeField] private GameObject _tabBar;
        [SerializeField] private GameObject[] _tabPanelRoots; // indexed by ScreenTab
        [SerializeField] private Button[] _tabButtons;        // indexed by ScreenTab
        [SerializeField] private PlayerStateManager _playerStateManager;
        [SerializeField] private GameMenuUI _gameMenu;
        [Tooltip("UICanvas/Game: hidden while any tab is open.")]
        [SerializeField] private HudVisibilityUI _hud;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Void _onLoadStarted;
        [SerializeField] private GameEventSO_Void _onPlayerDied;
        [Tooltip("Player knocked out (OnPlayerKnockedOut): closes like a death.")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        [Tooltip("Refusal toast of a gated tab (OnTabRefused): \"I have no map.\"")]
        [SerializeField] private GameEventSO_String _onTabRefused;
        [Tooltip("The player's inventory changed (OnPlayerInventoryChanged): re-check the gated tabs' words.")]
        [SerializeField] private GameEventSO_Void _onInventoryChanged;
        [Tooltip("A load finished (OnLoadFinished): re-check the gated tabs' words.")]
        [SerializeField] private GameEventSO_Void _onLoadFinished;

        private InputSystem_Actions _input;
        private ScreenTab? _activeTab = null;
        private bool _wasGameplayLastFrame;

        private bool IsGameMenuOpen => _gameMenu != null && _gameMenu.IsOpen;

        /// <summary>The open tab, null when none (read by the F8 playtest recorder).</summary>
        public ScreenTab? ActiveTab => _activeTab;

        private void Awake()
        {
            _input = new InputSystem_Actions();
            if (_gameMenu == null) GameLog.Warn(TAG, "_gameMenu not assigned — Esc won't open the Game Menu");
            if (_hud == null) GameLog.Warn(TAG, "_hud not assigned — the HUD stays visible over the tabs");
        }

        private void OnEnable()
        {
            if (_activeTab.HasValue && _hud != null) _hud.AddHider(this); // re-enabled with a tab still open
            if (_input == null) return;
            _input.Player.Enable();
            _input.UI.Enable();
            _input.Player.InventoryToggle.performed += HandleInventoryToggle;
            _input.Player.CharacterStatsToggle.performed += HandleCharacterStatsToggle;
            _input.Player.QuestLogToggle.performed += HandleQuestLogToggle;
            _input.Player.SkillsToggle.performed += HandleSkillsToggle;
            _input.Player.FactionsToggle.performed += HandleFactionsToggle;
            _input.Player.GlossaryToggle.performed += HandleGlossaryToggle;
            _input.Player.MapToggle.performed += HandleMapToggle;
            _input.UI.Cancel.performed += HandleCancel;
            WireTabButtons();
            _onLoadStarted?.AddListener(HandleLoadStarted);
            _onPlayerDied?.AddListener(HandlePlayerDied);
            _onPlayerKnockedOut?.AddListener(HandlePlayerDied);
            _onInventoryChanged?.AddListener(HandleGateInputsChanged);
            _onLoadFinished?.AddListener(HandleGateInputsChanged);
            RefreshTabGates();
        }

        private void OnDisable()
        {
            if (_hud != null) _hud.RemoveHider(this);
            if (_input == null) return;
            _input.Player.InventoryToggle.performed -= HandleInventoryToggle;
            _input.Player.CharacterStatsToggle.performed -= HandleCharacterStatsToggle;
            _input.Player.QuestLogToggle.performed -= HandleQuestLogToggle;
            _input.Player.SkillsToggle.performed -= HandleSkillsToggle;
            _input.Player.FactionsToggle.performed -= HandleFactionsToggle;
            _input.Player.GlossaryToggle.performed -= HandleGlossaryToggle;
            _input.Player.MapToggle.performed -= HandleMapToggle;
            _input.UI.Cancel.performed -= HandleCancel;
            _input.Player.Disable();
            _input.UI.Disable();
            _onLoadStarted?.RemoveListener(HandleLoadStarted);
            _onPlayerDied?.RemoveListener(HandlePlayerDied);
            _onPlayerKnockedOut?.RemoveListener(HandlePlayerDied);
            _onInventoryChanged?.RemoveListener(HandleGateInputsChanged);
            _onLoadFinished?.RemoveListener(HandleGateInputsChanged);
        }

        private void LateUpdate()
        {
            _wasGameplayLastFrame = CursorManager.IsLocked
                && (_playerStateManager == null || !_playerStateManager.IsDead)
                && (SaveSystem.Instance == null || !SaveSystem.Instance.IsLoading);
        }

        // Starting items raise no inventory event, and every Awake has run by now.
        private void Start() => RefreshTabGates();

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        private void WireTabButtons()
        {
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                int tabIndex = i; // capture for closure
                _tabButtons[i].onClick.RemoveAllListeners();
                _tabButtons[i].onClick.AddListener(() => OnTabButtonClicked((ScreenTab)tabIndex));
            }
        }

        private void OnTabButtonClicked(ScreenTab tab)
        {
            if (_activeTab == tab)
                CloseAll();
            else
                OpenTab(tab);
        }

        /// <summary>Opens <paramref name="tab"/>; false when refused. True when it is already the open tab.</summary>
        public bool OpenTab(ScreenTab tab)
        {
            // Incapacitated: an equip change mid-stagger would swap the animator controller and cut the reaction clip.
            if (_playerStateManager != null && (_playerStateManager.IsInDialogue || _playerStateManager.IsDead
                                                || _playerStateManager.IsIncapacitated || _playerStateManager.IsExecuting)) return false;
            if (IsGameMenuOpen) return false;
            if (_activeTab == tab) return true;
            // No tab open but the cursor is unlocked → a world screen (container, cooking, sleep, trade) owns it.
            if (!_activeTab.HasValue && !CursorManager.IsLocked)
            {
                GameLog.Info(TAG, $"OpenTab({tab}) ignored — cursor unlocked by another screen");
                return false;
            }

            // A gated tab (the Map with no map carried) refuses with a toast; the open tab stays.
            if (!PassesGate(tab, out string refusal))
            {
                if (!string.IsNullOrEmpty(refusal)) _onTabRefused?.Raise(refusal);
                GameLog.Info(TAG, $"OpenTab({tab}) refused: {refusal}");
                return false;
            }

            // Close current tab content if switching
            if (_activeTab.HasValue && _activeTab.Value != tab)
                CloseTabContent(_activeTab.Value);

            _activeTab = tab;
            if (_hud != null) _hud.AddHider(this); // one hider for every tab (a set: switching tabs adds nothing)

            // Show tab bar
            _tabBar.SetActive(true);

            // Show requested panel
            int idx = (int)tab;
            if (idx < _tabPanelRoots.Length)
            {
                _tabPanelRoots[idx].SetActive(true);
                var panel = _tabPanelRoots[idx].GetComponent<IScreenPanel>();
                panel?.OnScreenOpen();
            }

            // Update tab button states
            UpdateTabButtonStates();

            CursorManager.Unlock();
            GameLog.Info(TAG, $"Opened tab: {tab}");
            return true;
        }

        /// <summary>
        /// Opens the Factions tab with <paramref name="faction"/> selected (the stats-screen rank line,
        /// spec-faction-6-faction-screen-and-stats-line). Refused like <see cref="OpenTab"/>; a refusal leaves the
        /// tab's own selection untouched.
        /// </summary>
        public void OpenFactions(FactionSO faction)
        {
            if (!OpenTab(ScreenTab.Factions)) return;
            int idx = (int)ScreenTab.Factions;
            var panel = _tabPanelRoots != null && idx < _tabPanelRoots.Length && _tabPanelRoots[idx] != null
                ? _tabPanelRoots[idx].GetComponent<FactionScreenUI>()
                : null;
            if (panel == null) GameLog.Warn(TAG, "No FactionScreenUI on the Factions tab root — no faction selected");
            else panel.Select(faction);
        }

        /// <summary>
        /// Opens the Journal on <paramref name="quest"/> (a Glossary page's "Appears in" line, spec-glossary-tab), switching
        /// its word to the one that lists the quest. Refused like <see cref="OpenTab"/>.
        /// </summary>
        public void OpenJournal(QuestSO quest)
        {
            if (!OpenTab(ScreenTab.QuestLog)) return;
            int idx = (int)ScreenTab.QuestLog;
            var panel = _tabPanelRoots != null && idx < _tabPanelRoots.Length && _tabPanelRoots[idx] != null
                ? _tabPanelRoots[idx].GetComponent<QuestLogUI>()
                : null;
            if (panel == null) GameLog.Warn(TAG, "No QuestLogUI on the Journal tab root — no quest shown");
            else panel.ShowQuest(quest);
        }

        public void CloseAll()
        {
            if (!_activeTab.HasValue) return;

            CloseTabContent(_activeTab.Value);
            _activeTab = null;
            _tabBar.SetActive(false);
            UpdateTabButtonStates();
            if (_hud != null) _hud.RemoveHider(this);

            CursorManager.Lock();
            GameLog.Info(TAG, "All screens closed");
        }

        private void CloseTabContent(ScreenTab tab)
        {
            int idx = (int)tab;
            if (idx < _tabPanelRoots.Length)
            {
                var panel = _tabPanelRoots[idx].GetComponent<IScreenPanel>();
                panel?.OnScreenClose();
                _tabPanelRoots[idx].SetActive(false);
            }
        }

        private const string TAB_ACTIVE_BAR = "ActiveBar";
        private Transform[] _tabActiveBars;

        // Bone bar under the open screen's word (TabBar.prefab); absent on a tab without one.
        private Transform TabActiveBar(int index)
        {
            if (_tabActiveBars == null)
            {
                _tabActiveBars = new Transform[_tabButtons.Length];
                for (int i = 0; i < _tabButtons.Length; i++)
                    if (_tabButtons[i] != null) _tabActiveBars[i] = _tabButtons[i].transform.Find(TAB_ACTIVE_BAR);
            }
            return _tabActiveBars[index];
        }

        private void UpdateTabButtonStates()
        {
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                // Visual feedback: interactable=false on the active tab button
                bool active = _activeTab.HasValue && (int)_activeTab.Value == i;
                _tabButtons[i].interactable = !active;
                // Slate tab words: the open screen's word is bone (the button's disabled tint) over a bone bar.
                var bar = TabActiveBar(i);
                if (bar != null) bar.gameObject.SetActive(active);
            }
            RefreshTabGates(); // the strip shows: its gated words are current even if an event was missed
        }

        private void HandleInventoryToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.Inventory)
                CloseAll();
            else
                OpenTab(ScreenTab.Inventory);
        }

        private void HandleCharacterStatsToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.CharacterStats)
                CloseAll();
            else
                OpenTab(ScreenTab.CharacterStats);
        }

        private void HandleQuestLogToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.QuestLog)
                CloseAll();
            else
                OpenTab(ScreenTab.QuestLog);
        }

        private void HandleSkillsToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.Skills)
                CloseAll();
            else
                OpenTab(ScreenTab.Skills);
        }

        private void HandleFactionsToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.Factions)
                CloseAll();
            else
                OpenTab(ScreenTab.Factions);
        }

        private void HandleGlossaryToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.Glossary)
                CloseAll();
            else
                OpenTab(ScreenTab.Glossary);
        }

        private void HandleMapToggle(InputAction.CallbackContext ctx)
        {
            if (_activeTab == ScreenTab.Map)
                CloseAll();
            else
                OpenTab(ScreenTab.Map);
        }

        // ── Gated tabs (ITabGate) ───────────────────────────────────────────────

        private ColorBlock[] _tabColors; // each button's own colours (as the strip builder set them)

        private ITabGate Gate(int index)
        {
            var root = _tabPanelRoots != null && index < _tabPanelRoots.Length ? _tabPanelRoots[index] : null;
            return root != null ? root.GetComponent<ITabGate>() : null;
        }

        private bool PassesGate(ScreenTab tab, out string refusal)
        {
            refusal = null;
            var gate = Gate((int)tab);
            return gate == null || gate.CanOpen(out refusal);
        }

        private void HandleGateInputsChanged(bool changed)
        {
            RefreshTabGates();
            // The open tab's gate now refuses (its last map sold, dropped or taken while open): close it, no toast.
            if (_activeTab.HasValue && !PassesGate(_activeTab.Value, out _))
            {
                GameLog.Info(TAG, $"{_activeTab.Value} tab closed: its gate refuses now");
                CloseAll();
            }
        }

        /// <summary>
        /// Greys the word of every gated tab that would refuse now (UX: MAP is greyed while no map is carried). The button
        /// stays clickable (a click toasts the refusal) and keeps its open look: non-interactable means "open" in the strip.
        /// </summary>
        private void RefreshTabGates()
        {
            if (_tabButtons == null) return;
            if (_tabColors == null)
            {
                _tabColors = new ColorBlock[_tabButtons.Length];
                for (int i = 0; i < _tabButtons.Length; i++)
                    if (_tabButtons[i] != null) _tabColors[i] = _tabButtons[i].colors;
            }
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                var gate = Gate(i);
                if (gate == null || _tabButtons[i] == null) continue;
                var colors = _tabColors[i];
                if (!gate.CanOpen(out _))
                    colors.normalColor = colors.highlightedColor = colors.pressedColor = colors.selectedColor = UiSlate.Disabled;
                _tabButtons[i].colors = colors;
            }
        }

        private void HandleCancel(InputAction.CallbackContext ctx)
        {
            if (UiCancelGuard.Blocks) return; // an item context menu / split card takes this Esc
            if (_activeTab.HasValue)
                CloseAll();
            else if (IsGameMenuOpen)
                _gameMenu.HandleBack();
            else if (_wasGameplayLastFrame && _gameMenu != null)
                _gameMenu.Open();
        }

        private void HandleLoadStarted(bool _) => CloseAll();

        // Close tabs on death so a later Esc can't re-lock the cursor under the death screen (tabs can't reopen while dead).
        private void HandlePlayerDied(bool _) => CloseAll();
    }
}
