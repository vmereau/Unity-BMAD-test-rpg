using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// One toast card (spec-quest-progress-toast, grouped cards since spec-hud-slate-and-bone): small heading, body lines,
    /// optional XP line. Every toast uses it (quest progress, titled results, plain kinds). Spawned and faded by
    /// <see cref="NotificationToastUI"/>; this only holds the text references.
    /// </summary>
    public class QuestProgressToastUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [SerializeField] private TMP_Text _quest;
        [SerializeField] private TMP_Text _reason;
        [SerializeField] private TMP_Text _xp;

        private Color _headingColor;
        private bool _headingColorCached;

        private void Awake()
        {
            if (_quest == null || _reason == null || _xp == null)
                GameLog.Warn(TAG, $"QuestProgressToastUI on '{name}': a text reference is not assigned — that line stays empty");
            CacheHeadingColor();
        }

        /// <param name="heading">Card heading (quest title, toast title or kind); empty hides it.</param>
        /// <param name="body">Body lines, separated by new lines.</param>
        public void SetTexts(string heading, string body)
        {
            if (_quest != null)
            {
                _quest.text = heading;
                _quest.gameObject.SetActive(!string.IsNullOrEmpty(heading));
            }
            if (_reason != null) _reason.text = body;
        }

        /// <summary>Shows "+N XP", or hides the line for an empty text.</summary>
        public void SetXp(string xpText)
        {
            if (_xp == null) return;
            _xp.text = xpText;
            _xp.gameObject.SetActive(!string.IsNullOrEmpty(xpText));
        }

        /// <summary>Danger-coloured heading for refusals (the heading word says it too).</summary>
        public void SetWarning(bool warning)
        {
            if (_quest == null) return;
            CacheHeadingColor();
            _quest.color = warning ? UiSlate.Danger : _headingColor;
        }

        private void CacheHeadingColor()
        {
            if (_headingColorCached || _quest == null) return;
            _headingColorCached = true;
            _headingColor = _quest.color;
        }
    }
}
