using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// One quest progress toast (spec-quest-progress-toast): quest title, short reason, optional XP line. Spawned and
    /// faded by <see cref="NotificationToastUI"/>; this only holds the text references.
    /// </summary>
    public class QuestProgressToastUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [SerializeField] private TMP_Text _quest;
        [SerializeField] private TMP_Text _reason;
        [SerializeField] private TMP_Text _xp;

        private void Awake()
        {
            if (_quest == null || _reason == null || _xp == null)
                GameLog.Warn(TAG, $"QuestProgressToastUI on '{name}': a text reference is not assigned — that line stays empty");
        }

        public void SetTexts(string quest, string reason)
        {
            if (_quest != null)
            {
                _quest.text = quest;
                _quest.gameObject.SetActive(!string.IsNullOrEmpty(quest));
            }
            if (_reason != null) _reason.text = reason;
        }

        /// <summary>Shows "+N XP", or hides the line for an empty text.</summary>
        public void SetXp(string xpText)
        {
            if (_xp == null) return;
            _xp.text = xpText;
            _xp.gameObject.SetActive(!string.IsNullOrEmpty(xpText));
        }
    }
}
