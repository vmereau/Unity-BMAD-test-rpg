using System;
using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One "Appears in" line of a Glossary page (spec-glossary-tab): a quest title; a click opens the Journal on it.
    /// Hover = raised.
    /// </summary>
    public class GlossaryQuestLinkUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string TAG = "[GlossaryQuestLinkUI]";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Color _normalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color _hoverColor = UiSlate.Raised;

        private QuestSO _quest;
        private Action<QuestSO> _onOpen;

        private void OnEnable()
        {
            if (_button != null) _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
            SetHover(false);
        }

        public bool Bind(QuestSO quest, Action<QuestSO> onOpen)
        {
            if (_titleText == null || _button == null)
            {
                GameLog.Warn(TAG, "_titleText or _button is not assigned.");
                return false;
            }
            _quest = quest;
            _onOpen = onOpen;
            _titleText.text = quest.title;
            SetHover(false);
            return true;
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
        public void OnPointerExit(PointerEventData eventData) => SetHover(false);

        private void HandleClick()
        {
            if (_quest != null) _onOpen?.Invoke(_quest);
        }

        private void SetHover(bool hovered)
        {
            if (_backgroundImage != null) _backgroundImage.color = hovered ? _hoverColor : _normalColor;
        }
    }
}
