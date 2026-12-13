using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One quest row of the Journal column (Slate list row): the title, NEW ENTRY in torch when the quest gained a
    /// paragraph since the journal was last closed. Hover = raised, picked = row-selected + the bone bar on the left.
    /// </summary>
    public class QuestButtonUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string TAG = "[QuestButtonUI]";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [Tooltip("The 6 px bone bar on the left of the picked row.")]
        [SerializeField] private GameObject _selectedBar;
        [Tooltip("NEW ENTRY word (torch), shown while the quest has unseen paragraphs.")]
        [SerializeField] private GameObject _newEntryMark;
        [SerializeField] private Color _normalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color _hoverColor  = UiSlate.Raised;
        [SerializeField] private Color _selectedColor = UiSlate.RowSelected;

        private QuestSO _quest;
        private QuestLogUI _parent;
        private UnityAction _selectAction;
        private bool _hovered;
        private bool _selected;

        public QuestSO Quest => _quest;

        private void Awake()
        {
            _parent = GetComponentInParent<QuestLogUI>(includeInactive: true);
            if (_parent == null)
                GameLog.Warn(TAG, "QuestButtonUI could not find a parent QuestLogUI — button clicks will be ignored.");
        }

        /// <summary>Returns false when the row could not be bound (missing references) — the caller discards it.</summary>
        public bool Bind(QuestSO quest, bool hasNewEntry)
        {
            if (_titleText == null) { GameLog.Warn(TAG, "_titleText is not assigned."); return false; }
            if (_button == null)    { GameLog.Warn(TAG, "_button is not assigned."); return false; }
            if (_parent == null)    { GameLog.Warn(TAG, "Cannot bind quest — no parent QuestLogUI."); return false; }

            _quest = quest;
            _titleText.text = quest.title;
            if (_newEntryMark != null) _newEntryMark.SetActive(hasNewEntry);

            if (_selectAction != null) _button.onClick.RemoveListener(_selectAction);
            _selectAction = () => _parent.SelectQuest(_quest);
            _button.onClick.AddListener(_selectAction);

            _hovered  = false;
            _selected = false;
            UpdateColor();
            return true;
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            UpdateColor();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true;  UpdateColor(); }
        public void OnPointerExit(PointerEventData eventData)  { _hovered = false; UpdateColor(); }

        private void UpdateColor()
        {
            if (_selectedBar != null) _selectedBar.SetActive(_selected);
            if (_backgroundImage == null) return;
            _backgroundImage.color = _selected ? _selectedColor : _hovered ? _hoverColor : _normalColor;
        }
    }
}
