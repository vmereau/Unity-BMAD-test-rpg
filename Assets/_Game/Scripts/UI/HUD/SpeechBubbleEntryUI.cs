using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One pooled bark subtitle (<c>SpeechBubble.prefab</c>, spec-hud-slate-and-bone): the speaker's name over the wrapped
    /// line on a dark well backing. Owned by <see cref="SpeechBubbleUI"/>; laid out by its bottom-centre stack.
    /// </summary>
    public class SpeechBubbleEntryUI : MonoBehaviour
    {
        private const string TAG = "[SpeechBubble]";

        [SerializeField] private RectTransform _rect;
        [SerializeField] private CanvasGroup _canvasGroup;
        [Tooltip("Speaker's name (heading face, capitals); hidden when the speaker has none.")]
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private LayoutElement _textLayout;
        [Tooltip("Lines wider than this (px) wrap onto several lines; shorter lines hug the text.")]
        [SerializeField] private float _maxTextWidth = 964f;

        public RectTransform Rect => _rect;

        private void Awake()
        {
            if (_rect == null || _canvasGroup == null || _text == null || _textLayout == null)
            {
                GameLog.Error(TAG, $"{gameObject.name}: _rect, _canvasGroup, _text or _textLayout not assigned — entry disabled");
                enabled = false;
            }
        }

        public void SetText(string speakerName, string text)
        {
            if (_text == null || _textLayout == null || _rect == null) return;
            if (_nameText != null)
            {
                _nameText.text = speakerName;
                _nameText.gameObject.SetActive(!string.IsNullOrEmpty(speakerName));
            }
            _text.text = text;
            _textLayout.preferredWidth = Mathf.Min(_text.GetPreferredValues(text).x, _maxTextWidth);
            // Resize now (request-time only) so the subtitle stack lays out with the new size this frame.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        }

        public void SetAlpha(float alpha)
        {
            if (_canvasGroup == null) return;
            if (!Mathf.Approximately(_canvasGroup.alpha, alpha)) _canvasGroup.alpha = alpha;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }
    }
}
