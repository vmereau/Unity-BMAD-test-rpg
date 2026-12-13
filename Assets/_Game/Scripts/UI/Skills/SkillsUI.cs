using System;
using System.Collections.Generic;
using Game.Core;
using Game.Player;
using Game.Progression;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The Skills tab (K; spec-stats-skills-factions-slate-and-bone, UX pick 19A): the catalog's skills grouped under their
    /// line (Thievery, Crafting…), each row with LEARNED / "n LP" / OUT OF REACH (greyed, still pickable); the card beside
    /// the picked row shows its line and cost, description, effect and NEEDS. Learning points sit under the list. Read-only:
    /// skills are learned from trainers and books, never here. Rules: <see cref="SkillDetailFormatter"/>.
    /// </summary>
    public class SkillsUI : MonoBehaviour, IScreenPanel
    {
        private const string TAG = "[UI]";

        [SerializeField] private SkillCatalogSO _catalog;

        // Cross-system MonoBehaviour refs (prototype shortcut, same as CharacterStatsUI) — read-only queries.
        // Wired as Player.prefab overrides on the nested UICanvas.
        [SerializeField] private PlayerSkills _playerSkills;
        [SerializeField] private PlayerStats _playerStats;
        [Tooltip("Optional: taken from the PlayerSkills object when empty.")]
        [SerializeField] private LearningPointSystem _lpSystem;

        [Header("Column and card (built by HubTabsSlateLayoutBuilder)")]
        [SerializeField] private Transform _contentRoot;
        [SerializeField] private HubListRowUI _rowPrefab;
        [SerializeField] private GameObject _headingPrefab;
        [SerializeField] private RectTransform _listViewport;
        [Tooltip("\"Learning points 12\" under the list.")]
        [SerializeField] private TMP_Text _learningPointsText;
        [SerializeField] private HubCardUI _card;
        [SerializeField] private DetailCardFollowerUI _cardFollower;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        // Event SOs
        [SerializeField] private GameEventSO_String _onSkillLearned;
        [SerializeField] private GameEventSO_Void _onStatsChanged;
        [SerializeField] private GameEventSO_Int _onLPChanged;

        private HubListPool _pool;
        private SkillSO _selected;
        private Func<string, bool> _hasSkill;
        private Func<StatType, int> _getStat;
        private Action<HubListRowUI> _onPick;
        private bool _refreshPending;
        private bool _warnedCatalog;
        private readonly List<SkillGroup> _groups = new();
        private readonly HubCardContent _cardContent = new();

        private void Awake()
        {
            if (_catalog == null || _playerSkills == null)
            {
                GameLog.Error(TAG, "SkillsUI: missing required reference — disabled");
                enabled = false;
                return;
            }
            if (_lpSystem == null) _lpSystem = _playerSkills.GetComponent<LearningPointSystem>();
            if (_playerStats == null)    GameLog.Warn(TAG, "SkillsUI: _playerStats not assigned — stat requirements never block");
            if (_onSkillLearned == null) GameLog.Warn(TAG, "SkillsUI: _onSkillLearned not assigned — learned state won't be live");
            if (_onStatsChanged == null) GameLog.Warn(TAG, "SkillsUI: _onStatsChanged not assigned — requirements won't be live");

            _hasSkill = _playerSkills.HasSkill;
            _getStat = _playerStats != null ? _playerStats.GetStat : null;
        }

        private void OnEnable()
        {
            _onSkillLearned?.AddListener(HandleSkillLearned);
            _onStatsChanged?.AddListener(HandleStatsChanged);
            _onLPChanged?.AddListener(HandleLPChanged);
            Refresh();
        }

        private void OnDisable()
        {
            _onSkillLearned?.RemoveListener(HandleSkillLearned);
            _onStatsChanged?.RemoveListener(HandleStatsChanged);
            _onLPChanged?.RemoveListener(HandleLPChanged);
            _refreshPending = false;
        }

        // IScreenPanel — cursor is handled by UIScreenManager; OnEnable already refreshes.
        public void OnScreenOpen()  => GameLog.Info(TAG, "Skills opened");
        public void OnScreenClose() => GameLog.Info(TAG, "Skills closed");

        private void HandleSkillLearned(string _) => _refreshPending = true;
        private void HandleStatsChanged(bool _)   => _refreshPending = true;
        private void HandleLPChanged(int _)       => _refreshPending = true;

        private void LateUpdate()
        {
            if (_refreshPending) Refresh();
        }

        private void Refresh()
        {
            _refreshPending = false;
            if (!enabled) return;
            WarnCatalog();
            Paint(_catalog.skills, _hasSkill, _getStat, _lpSystem != null ? _lpSystem.CurrentLP : 0);
            // Place the card now: the follower's own LateUpdate may already have run this frame (no execution order).
            if (_cardFollower != null) _cardFollower.Place();
        }

        /// <summary>
        /// Fills the column, the footer and the card; public for the editor layout preview. Null skills and skills with a
        /// blank or repeated id are left out.
        /// </summary>
        public void Paint(IReadOnlyList<SkillSO> skills, Func<string, bool> hasSkill, Func<StatType, int> getStat, int learningPoints)
        {
            _hasSkill = hasSkill;
            _getStat = getStat;
            _onPick ??= HandlePick;
            _pool ??= new HubListPool(_contentRoot, _headingPrefab, _rowPrefab);
            if (_learningPointsText != null)
                _learningPointsText.text = StatsScreenModel.Number(learningPoints);
            if (!_pool.IsUsable) return;

            SkillDetailFormatter.Groups(Listed(skills), _groups);
            _pool.Begin();
            foreach (var group in _groups)
            {
                _pool.Heading(group.line);
                foreach (var skill in group.skills)
                {
                    var state = SkillDetailFormatter.State(skill, getStat, hasSkill);
                    bool outOfReach = state == SkillRowState.OutOfReach;
                    Color word = outOfReach ? UiSlate.Danger : state == SkillRowState.Learned ? UiSlate.TextSecond : UiSlate.Bone;
                    _pool.Row()?.Bind(skill, skill.displayName, SkillDetailFormatter.RowWord(skill, state),
                        outOfReach ? UiSlate.TextSecond : UiSlate.Bone, word, _onPick);
                }
            }
            _pool.End();
            if (_pool.MadeNew && _textScaleGroup != null) _textScaleGroup.Refresh();

            if (_selected == null || _pool.Rows.Find(r => ReferenceEquals(r.Key, _selected)) == null)
                _selected = _pool.Rows.Count > 0 ? _pool.Rows[0].Key as SkillSO : null;
            ApplySelection();
        }

        /// <summary>Picks <paramref name="skill"/> (kept for the next open).</summary>
        public void Select(SkillSO skill)
        {
            _selected = skill;
            if (_pool != null) ApplySelection();
        }

        private void HandlePick(HubListRowUI row)
        {
            if (row != null && row.Key is SkillSO skill) Select(skill);
        }

        private static List<SkillSO> Listed(IReadOnlyList<SkillSO> skills)
        {
            var listed = new List<SkillSO>();
            if (skills == null) return listed;
            var seen = new HashSet<string>();
            foreach (var skill in skills)
                if (skill != null && !string.IsNullOrWhiteSpace(skill.skillId) && seen.Add(skill.skillId))
                    listed.Add(skill);
            return listed;
        }

        private void ApplySelection()
        {
            HubListRowUI picked = null;
            foreach (var row in _pool.Rows)
            {
                bool isPicked = ReferenceEquals(row.Key, _selected);
                row.SetSelected(isPicked);
                if (isPicked) picked = row;
            }
            if (_card == null) return;
            if (picked == null)
            {
                _card.Hide();
                if (_cardFollower != null) _cardFollower.Clear();
                return;
            }

            bool learned = _hasSkill != null && _hasSkill(_selected.skillId);
            _cardContent.title = _selected.displayName;
            _cardContent.subLine = SkillDetailFormatter.CategoryLine(_selected);
            _cardContent.italic = SkillDetailFormatter.GetDescription(_selected);
            _cardContent.body = SkillDetailFormatter.GetEffect(_selected);
            _cardContent.lines.Clear();
            _cardContent.sectionHeading = SkillDetailFormatter.HEADING_NEEDS;
            SkillDetailFormatter.BuildNeedLines(_selected, learned, _getStat, _hasSkill, _cardContent.sectionLines);
            _cardContent.sectionEmpty = null; // no requirement → no NEEDS block
            _card.Show(_cardContent);
            if (_cardFollower != null)
            {
                _cardFollower.Follow(picked.Rect, _listViewport);
                _cardFollower.MarkLayoutDirty();
            }
        }

        // Catalog problems, once per session, by name: the skill is left out (blank / repeated id) or grouped under "Other".
        private void WarnCatalog()
        {
            if (_warnedCatalog || _catalog == null) return;
            _warnedCatalog = true;
            var seen = new HashSet<string>();
            foreach (var skill in _catalog.skills)
            {
                if (skill == null) continue;
                if (string.IsNullOrWhiteSpace(skill.skillId)) GameLog.Warn(TAG, $"SkillsUI: skill '{skill.name}' has no skillId — not listed");
                else if (!seen.Add(skill.skillId)) GameLog.Warn(TAG, $"SkillsUI: duplicate skillId '{skill.skillId}' ('{skill.name}') — not listed");
                if (string.IsNullOrWhiteSpace(skill.line))
                    GameLog.Warn(TAG, $"SkillsUI: skill '{skill.name}' has no line — listed under \"{SkillDetailFormatter.DEFAULT_LINE}\"");
            }
        }
    }
}
