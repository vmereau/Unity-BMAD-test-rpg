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
        [Tooltip("The well backing (root image): its alpha follows the subtitle background setting.")]
        [SerializeField] private Image _backing;

        private string _speakerName = string.Empty;
        private bool _showName = true;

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
            _speakerName = speakerName ?? string.Empty;
            if (_nameText != null)
            {
                _nameText.text = _speakerName;
                _nameText.gameObject.SetActive(_showName && _speakerName.Length > 0);
            }
            _text.text = text;
            _textLayout.preferredWidth = Mathf.Min(_text.GetPreferredValues(text).x, _maxTextWidth);
            // Resize now (request-time only) so the subtitle stack lays out with the new size this frame.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        }

        /// <summary>Applies the current <see cref="SubtitleSettings"/> (size, backing, speaker names).</summary>
        public void ApplySettings()
        {
            float line = SubtitleSettings.LineSize(SubtitleSettings.Size);
            ApplyStyle(line, SubtitleSettings.NameSize(line), SubtitleSettings.Background, SubtitleSettings.SpeakerNames);
        }

        /// <summary>
        /// Line / name sizes (px), backing alpha (0–1) and name visibility; re-lays the current text. The subtitle layer
        /// ignores the text-size setting (<see cref="UiTextScaleIgnore"/>), so the sizes are written raw.
        /// </summary>
        public void ApplyStyle(float lineSize, float nameSize, float backingAlpha, bool showName)
        {
            if (_text == null) return;
            _showName = showName;
            _text.fontSize = lineSize;
            if (_nameText != null) _nameText.fontSize = nameSize;
            if (_backing != null)
            {
                Color c = _backing.color;
                c.a = Mathf.Clamp01(backingAlpha);
                _backing.color = c;
            }
            SetText(_speakerName, _text.text ?? string.Empty);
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
