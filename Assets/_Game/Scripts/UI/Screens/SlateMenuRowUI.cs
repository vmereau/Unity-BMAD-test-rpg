using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One word row of a Slate &amp; Bone menu column (Esc menu 26A): hover and keyboard focus look the same, the row
    /// fill turns <see cref="UiSlate.RowSelected"/> and a 6 px bone bar shows on its left. A disabled row keeps its word
    /// in <see cref="UiSlate.Disabled"/> (the reason sits under it). A picked row (<see cref="SetPicked"/>, the origin
    /// pick's list) stays lit. Sits beside the row's <see cref="Button"/>, whose
    /// own transition is None.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class SlateMenuRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image _fill;
        [SerializeField] private GameObject _bar;
        [SerializeField] private TMP_Text _label;

        private Button _button;
        private bool _hovered;
        private bool _focused;
        private bool _picked;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            // A row still selected from before the menu / sub-panel closed gets no new OnSelect: read the selection.
            var eventSystem = EventSystem.current;
            _focused = eventSystem != null && eventSystem.currentSelectedGameObject == gameObject;
            Paint();
        }

        private void OnDisable()
        {
            _hovered = false;
            _focused = false;
        }

        /// <summary>Enables or greys the row (use instead of <c>Button.interactable</c> so the look follows).</summary>
        public void SetInteractable(bool interactable)
        {
            if (_button == null) _button = GetComponent<Button>();
            _button.interactable = interactable;
            Paint();
        }

        /// <summary>Keeps the row lit while it is the picked entry of a list (the origin pick).</summary>
        public void SetPicked(bool picked)
        {
            _picked = picked;
            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; Paint(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; Paint(); }
        public void OnSelect(BaseEventData eventData) { _focused = true; Paint(); }
        public void OnDeselect(BaseEventData eventData) { _focused = false; Paint(); }

        private void Paint()
        {
            bool interactable = _button == null || _button.interactable;
            bool lit = interactable && (_hovered || _focused || _picked);
            if (_fill != null) _fill.color = lit ? UiSlate.RowSelected : Color.clear;
            if (_bar != null) _bar.SetActive(lit);
            if (_label != null) _label.color = interactable ? (lit ? UiSlate.Bone : UiSlate.WithAlpha(UiSlate.Bone, 0.85f)) : UiSlate.Disabled;
        }
    }
}
