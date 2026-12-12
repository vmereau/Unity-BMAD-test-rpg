using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One option row of the dialogue band (<c>TopicButtonPrefab</c>, spec-dialogue-panel-slate-and-bone): key cap,
    /// outlined Trade / Teach tag, label, and the word ASKED. Paints the row state (<see cref="DialogueOptionState"/>)
    /// and the hover look (6 px bone bar + <see cref="UiSlate.RowSelected"/> fill) on pickable rows. The click itself
    /// is the <see cref="Button"/>, wired by <see cref="DialogueUI"/>.
    /// </summary>
    public class DialogueOptionRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [Tooltip("Row fill: clear, RowSelected while hovered. Also the button's raycast target.")]
        [SerializeField] private Image _background;
        [Tooltip("6 px bone bar on the left edge, shown while hovered.")]
        [SerializeField] private GameObject _hoverBar;
        [Tooltip("Key cap group: alpha 0 past slot 10 so the text stays aligned with the keyed rows.")]
        [SerializeField] private CanvasGroup _keyGroup;
        [SerializeField] private TMP_Text _keyText;
        [SerializeField] private GameObject _tagRoot;
        [SerializeField] private TMP_Text _tagText;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameObject _askedWord;

        private DialogueOptionState _state;
        private bool _hovered;

        public Button Button => _button;

        /// <summary>Fills the row. <paramref name="key"/> null = no key cap; <paramref name="label"/> is rich text.</summary>
        public void Bind(string key, string label, DialogueOptionTag tag, DialogueOptionState state)
        {
            _state = state;
            bool hasKey = !string.IsNullOrEmpty(key);
            if (_keyGroup != null) _keyGroup.alpha = hasKey ? 1f : 0f;
            if (_keyText != null) _keyText.text = hasKey ? key : string.Empty;

            string tagText = DialogueOptionFormat.TagText(tag);
            if (_tagRoot != null) _tagRoot.SetActive(tagText != null);
            if (_tagText != null) _tagText.text = tagText ?? string.Empty;

            if (_label != null)
            {
                _label.text = label ?? string.Empty;
                _label.color = state == DialogueOptionState.Normal ? UiSlate.Bone : UiSlate.TextSecond;
            }
            if (_askedWord != null) _askedWord.SetActive(state == DialogueOptionState.Asked);
            if (_button != null) _button.interactable = state != DialogueOptionState.Unavailable;
            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Paint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Paint();
        }

        // Rows are deactivated before Destroy (and with the panel): drop the hover without toggling a child here,
        // which Unity refuses while the hierarchy is being deactivated. Bind repaints the bar on reuse.
        private void OnDisable()
        {
            _hovered = false;
            if (_background != null) _background.color = Color.clear;
        }

        private void Paint()
        {
            bool lit = _hovered && _state != DialogueOptionState.Unavailable;
            if (_background != null) _background.color = lit ? UiSlate.RowSelected : Color.clear;
            if (_hoverBar != null) _hoverBar.SetActive(lit);
        }
    }
}
