using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The Journal page (UX pick 14A): the quest title, the "giver · state" line, every entry written so far as
    /// paragraphs, then a hairline and NEXT over the open step's lead in italics (in-progress quests only). Content comes
    /// from <see cref="JournalPageModel"/>. Hidden while no quest is picked.
    /// </summary>
    public class QuestInfoPanelUI : MonoBehaviour
    {
        private const string TAG = "[QuestInfoPanel]";

        [Tooltip("The framed page: hidden while no quest is picked.")]
        [SerializeField] private GameObject _page;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _stateLineText;
        [Tooltip("All paragraphs in one text, one per line (spacing comes from the text's paragraph spacing).")]
        [SerializeField] private TMP_Text _paragraphsText;
        [Tooltip("Hairline + NEXT label + lead; hidden when the quest has no lead (done, failed, no open step).")]
        [SerializeField] private GameObject _nextBlock;
        [SerializeField] private TMP_Text _nextLeadText;
        [Tooltip("Scroll content (top-anchored): reset to the top when another quest is shown.")]
        [SerializeField] private RectTransform _contentRoot;

        private QuestSO _shownQuest;
        private readonly List<string> _paragraphs = new List<string>();

        public void Show(QuestSO quest)
        {
            if (quest == null)
            {
                GameLog.Warn(TAG, "Show called with null quest — hiding the page.");
                Hide();
                return;
            }
            if (_titleText == null || _paragraphsText == null)
            {
                GameLog.Warn(TAG, "_titleText or _paragraphsText is not assigned — cannot show the page.");
                return;
            }

            bool questChanged = quest != _shownQuest;
            _shownQuest = quest;
            if (_page != null) _page.SetActive(true);

            _titleText.text = quest.title;
            if (_stateLineText != null)
                _stateLineText.text = JournalPageModel.StateLine(quest.giver, JournalPageModel.StateWord(quest));

            JournalPageModel.Paragraphs(quest, _paragraphs);
            _paragraphsText.text = string.Join("\n", _paragraphs);

            string lead = JournalPageModel.NextLead(quest);
            if (_nextBlock != null) _nextBlock.SetActive(lead != null);
            if (_nextLeadText != null && lead != null) _nextLeadText.text = lead;

            if (questChanged)
            {
                if (_contentRoot != null) _contentRoot.anchoredPosition = Vector2.zero; // top-anchored: zero = top
                GameLog.Info(TAG, $"Showing quest: {quest.title}");
            }
        }

        public void Hide()
        {
            _shownQuest = null;
            if (_page != null) _page.SetActive(false);
        }
    }
}
