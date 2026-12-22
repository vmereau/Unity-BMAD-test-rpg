using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Factions;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The Stats tab (P; spec-stats-skills-factions-slate-and-bone, UX pick 18B): PROGRESSION / VITALS / ATTRIBUTES /
    /// FACTIONS as name–value rows under small headings in the slate column. An attribute row is pickable: the card beside
    /// it shows what the attribute does, Trained / From equipment / Total, and what asks for it. A rank row opens the
    /// Factions tab on that faction. Rules: <see cref="StatsScreenModel"/>.
    /// </summary>
    public class CharacterStatsUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[UI]";

        // Config SO
        [SerializeField] private ProgressionConfigSO _progressionConfig;

        // Cross-system MonoBehaviour refs (prototype: no event channel exposes all needed values).
        // Wired as Player.prefab overrides on the nested UICanvas.
        [SerializeField] private LevelSystem _levelSystem;
        [SerializeField] private LearningPointSystem _lpSystem;
        [SerializeField] private XPSystem _xpSystem;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private StaminaSystem _staminaSystem;
        [SerializeField] private PlayerStats _playerStats;
        [Tooltip("Optional: taken from the PlayerStats object when empty. Carried weapons for \"Asked for by\".")]
        [SerializeField] private InventorySystem _inventory;
        [Tooltip("Optional: taken from the PlayerStats object when empty. Worn weapons for \"Asked for by\" (equipping takes an item out of the inventory).")]
        [SerializeField] private EquipmentSystem _equipment;
        [Tooltip("Optional: taken from the PlayerStats object when empty. Learned skills drop out of \"Asked for by\".")]
        [SerializeField] private PlayerSkills _playerSkills;
        [SerializeField] private SkillCatalogSO _skillCatalog;

        // Event SOs
        [SerializeField] private GameEventSO_Int _onLevelUp;
        [SerializeField] private GameEventSO_Int _onLPChanged;
        [SerializeField] private GameEventSO_Float _onPlayerHealthChanged;
        [SerializeField] private GameEventSO_Float _onPlayerStaminaChanged; // ratio — used as trigger only
        [SerializeField] private GameEventSO_Void _onStatsChanged;
        [SerializeField] private GameEventSO_Int _onXPGained;
        [SerializeField] private GameEventSO_Faction _onPlayerFactionChanged;
        [Tooltip("OnLoadFinished: a load restores every stat without raising their events.")]
        [SerializeField] private GameEventSO_Void _onLoadFinished;

        [Header("Column and card (built by HubTabsSlateLayoutBuilder)")]
        [Tooltip("Opens the Factions tab when a rank row is clicked.")]
        [SerializeField] private UIScreenManager _screenManager;
        [SerializeField] private Transform _contentRoot;
        [SerializeField] private HubListRowUI _rowPrefab;
        [SerializeField] private GameObject _headingPrefab;
        [SerializeField] private RectTransform _listViewport;
        [SerializeField] private HubCardUI _card;
        [SerializeField] private DetailCardFollowerUI _cardFollower;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        private HubListPool _pool;
        private StatType? _selected;
        private StatsSnapshot _snapshot;
        private bool _refreshPending;
        private bool _vitalsPending;
        private HubListRowUI _healthRow, _staminaRow;
        private bool _warnedNoFactionState;
        private Action<HubListRowUI> _onPick;
        private readonly HubCardContent _cardContent = new();
        private readonly List<ItemStatLine> _defenseLines = new();

        private void Awake()
        {
            bool missingRequired = _progressionConfig == null || _levelSystem == null || _lpSystem == null ||
                                   _xpSystem == null || _playerHealth == null || _staminaSystem == null ||
                                   _playerStats == null;
            if (missingRequired)
            {
                GameLog.Error(TAG, "CharacterStatsUI: missing required reference — disabled");
                enabled = false;
                return;
            }
            if (_inventory == null) _inventory = _playerStats.GetComponent<InventorySystem>();
            if (_equipment == null) _equipment = _playerStats.GetComponent<EquipmentSystem>();
            if (_playerSkills == null) _playerSkills = _playerStats.GetComponent<PlayerSkills>();
            if (_contentRoot == null || _rowPrefab == null)
                GameLog.Warn(TAG, "CharacterStatsUI: _contentRoot / _rowPrefab not assigned — no rows");
            if (_card == null || _cardFollower == null)
                GameLog.Warn(TAG, "CharacterStatsUI: _card / _cardFollower not assigned — no attribute card");
            if (_skillCatalog == null)
                GameLog.Warn(TAG, "CharacterStatsUI: _skillCatalog not assigned — no skills in \"Asked for by\"");
            if (_onStatsChanged == null) GameLog.Warn(TAG, "CharacterStatsUI: _onStatsChanged not assigned — stat updates won't be live");
        }

        private void OnEnable()
        {
            _onLevelUp?.AddListener(HandleIntChanged);
            _onLPChanged?.AddListener(HandleIntChanged);
            _onPlayerHealthChanged?.AddListener(HandleFloatChanged);
            _onPlayerStaminaChanged?.AddListener(HandleFloatChanged);
            _onStatsChanged?.AddListener(HandleBoolChanged);
            _onXPGained?.AddListener(HandleIntChanged);
            _onPlayerFactionChanged?.AddListener(HandleFactionChanged);
            _onLoadFinished?.AddListener(HandleBoolChanged);
            Refresh();
        }

        private void OnDisable()
        {
            _onLevelUp?.RemoveListener(HandleIntChanged);
            _onLPChanged?.RemoveListener(HandleIntChanged);
            _onPlayerHealthChanged?.RemoveListener(HandleFloatChanged);
            _onPlayerStaminaChanged?.RemoveListener(HandleFloatChanged);
            _onStatsChanged?.RemoveListener(HandleBoolChanged);
            _onXPGained?.RemoveListener(HandleIntChanged);
            _onPlayerFactionChanged?.RemoveListener(HandleFactionChanged);
            _onLoadFinished?.RemoveListener(HandleBoolChanged);
            _refreshPending = false;
            _vitalsPending = false;
        }

        // IScreenPanel — the cursor is handled by UIScreenManager; OnEnable already refreshes.
        public void OnScreenOpen()  => GameLog.Info(TAG, "Character Stats opened");
        public void OnScreenClose() => GameLog.Info(TAG, "Character Stats closed");

        // Several stat events can fire in one frame (a level-up raises level, XP and LP): repaint once.
        private void HandleIntChanged(int _) => _refreshPending = true;
        // Health / stamina change every frame during regen or a sprint: only their two values are rewritten.
        private void HandleFloatChanged(float _) => _vitalsPending = true;
        private void HandleBoolChanged(bool _) => _refreshPending = true;
        private void HandleFactionChanged(FactionSO _) => _refreshPending = true;

        private void LateUpdate()
        {
            if (_refreshPending) Refresh();
            else if (_vitalsPending) RefreshVitals();
        }

        private void RefreshVitals()
        {
            _vitalsPending = false;
            if (!enabled) return;
            if (_healthRow == null || _staminaRow == null) { Refresh(); return; }
            _healthRow.SetValue(StatsScreenModel.Pair(_playerHealth.CurrentHealth, _playerHealth.MaxHealth));
            _staminaRow.SetValue(StatsScreenModel.Pair(_staminaSystem.CurrentStamina, _staminaSystem.MaxStamina));
        }

        private void Refresh()
        {
            _refreshPending = false;
            _vitalsPending = false;
            if (!enabled) return;
            Paint(Snapshot());
            // Place the card now: the follower's own LateUpdate may already have run this frame (no execution order).
            if (_cardFollower != null) _cardFollower.Place();
        }

        /// <summary>Reads the player's systems into one snapshot.</summary>
        private StatsSnapshot Snapshot()
        {
            var s = new StatsSnapshot();
            s.level = _levelSystem.CurrentLevel;
            s.xp = _xpSystem.CurrentXP;
            int index = s.level - 1;
            var thresholds = _progressionConfig.xpPerLevel;
            s.xpNext = s.level >= _levelSystem.MaxLevel || thresholds == null || index < 0 || index >= thresholds.Length
                ? null : thresholds[index];
            s.learningPoints = _lpSystem.CurrentLP;
            s.health = _playerHealth.CurrentHealth;
            s.maxHealth = _playerHealth.MaxHealth;
            s.stamina = _staminaSystem.CurrentStamina;
            s.maxStamina = _staminaSystem.MaxStamina;
            foreach (var stat in StatsScreenModel.Attributes)
            {
                if (stat == StatType.Defense) continue;
                int trained = _playerStats.GetBaseStat(stat);
                s.trained[stat] = trained;
                s.fromEquipment[stat] = _playerStats.GetStat(stat) - trained;
            }
            s.defense = _playerStats.Defense;
            s.staminaPerEndurance = _progressionConfig.staminaPerEndurance;

            var state = WorldStateManager.Instance != null ? WorldStateManager.Instance.Factions : null;
            if (state?.Catalog == null && !_warnedNoFactionState)
            {
                _warnedNoFactionState = true;
                GameLog.Warn(TAG, "CharacterStatsUI: no WorldStateManager or faction catalog — no rank rows");
            }
            s.factionLines.AddRange(FactionScreenModel.StatsLines(state));

            if (_skillCatalog != null) s.skills = _skillCatalog.skills;
            if (_playerSkills != null) s.hasSkill = _playerSkills.HasSkill;
            if (_inventory != null)
                foreach (var slot in _inventory.Items)
                    if (slot.Item != null) s.items.Add(slot.Item);
            if (_equipment != null)
                foreach (var worn in _equipment.Equipped.Values)
                    if (worn != null) s.items.Add(worn);
            return s;
        }

        /// <summary>Fills the column and the card from <paramref name="s"/>; public for the editor layout preview.</summary>
        public void Paint(StatsSnapshot s)
        {
            if (s == null) return;
            _snapshot = s;
            _onPick ??= HandlePick;
            _pool ??= new HubListPool(_contentRoot, _headingPrefab, _rowPrefab);
            if (!_pool.IsUsable) return;

            Color name = UiSlate.TextSecond, value = UiSlate.Bone;
            _pool.Begin();
            _pool.Heading(StatsScreenModel.HEADING_PROGRESSION);
            Line(StatsScreenModel.ROW_LEVEL, StatsScreenModel.Number(s.level));
            Line(StatsScreenModel.ROW_EXPERIENCE, StatsScreenModel.Experience(s.xp, s.xpNext));
            Line(StatsScreenModel.ROW_LEARNING_POINTS, StatsScreenModel.Number(s.learningPoints));
            _pool.Heading(StatsScreenModel.HEADING_VITALS);
            _healthRow = Line(StatsScreenModel.ROW_HEALTH, StatsScreenModel.Pair(s.health, s.maxHealth));
            _staminaRow = Line(StatsScreenModel.ROW_STAMINA, StatsScreenModel.Pair(s.stamina, s.maxStamina));
            _pool.Heading(StatsScreenModel.HEADING_ATTRIBUTES);
            foreach (var stat in StatsScreenModel.Attributes)
            {
                _pool.Row()?.Bind(stat, SkillDetailFormatter.GetStatLabel(stat),
                    StatsScreenModel.RowValue(s, stat), name, value, _onPick);
                if (stat != StatType.Defense) continue;
                StatsScreenModel.DefenseLines(s, _defenseLines);
                foreach (var line in _defenseLines)
                    _pool.Row()?.Bind(null, line.Label, line.Value, name, value, null, subRow: true);
            }
            if (s.factionLines.Count > 0)
            {
                _pool.Heading(StatsScreenModel.HEADING_FACTIONS);
                foreach (var (faction, text) in s.factionLines)
                    _pool.Row()?.Bind(faction, text, null, UiSlate.Bone, value, _onPick);
            }
            _pool.End();
            if (_pool.MadeNew && _textScaleGroup != null) _textScaleGroup.Refresh();

            _selected ??= StatType.Strength;
            ApplySelection();

            HubListRowUI Line(string label, string text)
            {
                var row = _pool.Row();
                return row != null && row.Bind(null, label, text, name, value, null) ? row : null;
            }
        }

        /// <summary>Picks the attribute <paramref name="stat"/> (kept for the next open).</summary>
        public void Select(StatType stat)
        {
            _selected = stat;
            if (_snapshot != null) ApplySelection();
        }

        private void HandlePick(HubListRowUI row)
        {
            if (row == null) return;
            if (row.Key is StatType stat) Select(stat);
            else if (row.Key is FactionSO faction && _screenManager != null) _screenManager.OpenFactions(faction);
        }

        private void ApplySelection()
        {
            HubListRowUI picked = null;
            foreach (var row in _pool.Rows)
            {
                bool isPicked = row.Key is StatType stat && stat == _selected;
                row.SetSelected(isPicked);
                if (isPicked) picked = row;
            }
            if (_card == null) return;
            if (picked == null || !_selected.HasValue)
            {
                _card.Hide();
                if (_cardFollower != null) _cardFollower.Clear();
                return;
            }

            var model = StatsScreenModel.Card(_snapshot, _selected.Value);
            _cardContent.title = model.title;
            _cardContent.subLine = null;
            _cardContent.italic = model.does;
            _cardContent.body = null;
            _cardContent.lines.Clear();
            _cardContent.lines.AddRange(model.values);
            _cardContent.sectionHeading = StatsScreenModel.HEADING_ASKED_FOR;
            _cardContent.sectionLines.Clear();
            _cardContent.sectionLines.AddRange(model.askedFor);
            _cardContent.sectionEmpty = StatsScreenModel.NOTHING_ASKS;
            _card.Show(_cardContent);
            if (_cardFollower != null)
            {
                _cardFollower.Follow(picked.Rect, _listViewport);
                _cardFollower.MarkLayoutDirty();
            }
        }

        /// <summary>Defence per damage type on one line: <c>DEF: S8 B8 P8</c> (Slash / Blunt / Pierce — spec-damage-type-defense).</summary>
        public static string FormatDefense(DamageDefense defense) =>
            $"DEF: S{defense.slash} B{defense.blunt} P{defense.pierce}";
    }
}
