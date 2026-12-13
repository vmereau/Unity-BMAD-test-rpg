using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One Options row (<c>Prefabs/UI/OptionRow.prefab</c>, spec-options-screen; DESIGN.md sliders and choices): the
    /// setting's name, then a slider (well track, bone fill, value at the right), a ‹ value › choice or a read-only key
    /// cap. Hover raises the row; the picked row has the picked fill and the 6 px bone bar. Selecting the row (click,
    /// Up / Down) picks it; Left / Right move the slider by one step or cycle the choice. The slider and the arrows have
    /// Navigation None, so the row keeps the keyboard focus. Bound by <see cref="OptionsUI"/>; layout by
    /// <c>MenusSlateLayoutBuilder</c>.
    /// </summary>
    public class OptionRowUI : MonoBehaviour, ISelectHandler, IMoveHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _fill;
        [SerializeField] private GameObject _bar;
        [SerializeField] private TMP_Text _label;

        [Header("Slider")]
        [SerializeField] private GameObject _sliderRoot;
        [SerializeField] private Slider _slider;
        [SerializeField] private TMP_Text _sliderValue;

        [Header("Choice")]
        [SerializeField] private GameObject _choiceRoot;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private TMP_Text _choiceValue;

        [Header("Key")]
        [SerializeField] private GameObject _keyRoot;
        [SerializeField] private TMP_Text _keyText;

        private OptionEntry _entry;
        private Action<OptionRowUI> _onPick;
        private Action<OptionRowUI> _onChanged;
        private bool _picked;
        private bool _hovered;
        private bool _wired;
        // True while Bind / Refresh write the slider: Slider.minValue / maxValue re-clamp with the callback on, which
        // would otherwise store the clamped value (a fresh 0 → the minimum) into the setting.
        private bool _binding;

        public OptionEntry Entry => _entry;
        public RectTransform Rect => (RectTransform)transform;
        public bool IsPicked => _picked;

        private void Awake() => Wire();

        private void OnDisable()
        {
            _hovered = false;
            Paint();
        }

        /// <summary>Shows <paramref name="entry"/>; <paramref name="onPick"/> runs when the row is picked, <paramref name="onChanged"/> after its value changed.</summary>
        public void Bind(OptionEntry entry, Action<OptionRowUI> onPick, Action<OptionRowUI> onChanged)
        {
            Wire();
            _entry = entry;
            _onPick = onPick;
            _onChanged = onChanged;
            _picked = false;
            if (_label != null) _label.text = entry != null ? entry.Label : string.Empty;
            var kind = entry != null ? entry.Kind : OptionKind.Key;
            if (_sliderRoot != null) _sliderRoot.SetActive(entry != null && kind == OptionKind.Slider);
            if (_choiceRoot != null) _choiceRoot.SetActive(entry != null && kind == OptionKind.Choice);
            if (_keyRoot != null) _keyRoot.SetActive(entry != null && kind == OptionKind.Key);
            if (_slider != null && entry != null && kind == OptionKind.Slider)
            {
                _binding = true;
                try
                {
                    _slider.wholeNumbers = false;
                    _slider.SetValueWithoutNotify(0f); // min / max may swap order of validity
                    _slider.minValue = entry.Min;
                    _slider.maxValue = entry.Max;
                }
                finally
                {
                    _binding = false;
                }
            }
            Refresh();
            Paint();
        }

        /// <summary>Re-reads the value from the setting.</summary>
        public void Refresh()
        {
            if (_entry == null) return;
            switch (_entry.Kind)
            {
                case OptionKind.Slider:
                    if (_slider != null && _entry.Get != null) _slider.SetValueWithoutNotify(_entry.Get());
                    if (_sliderValue != null) _sliderValue.text = _entry.ValueText;
                    break;
                case OptionKind.Choice:
                    if (_choiceValue != null) _choiceValue.text = _entry.ValueText;
                    break;
                default:
                    if (_keyText != null) _keyText.text = _entry.KeyText ?? string.Empty;
                    break;
            }
        }

        public void SetPicked(bool picked)
        {
            _picked = picked;
            Paint();
        }

        /// <summary>Left (-1) / Right (+1) on the picked row; also the ‹ › arrows.</summary>
        public void Nudge(int direction)
        {
            if (_entry == null || _entry.Kind == OptionKind.Key) return;
            _entry.Nudge(direction);
            Changed();
        }

        public void OnSelect(BaseEventData eventData) => _onPick?.Invoke(this);

        public void OnMove(AxisEventData eventData)
        {
            // Up / Down are the button's own vertical navigation; Left / Right change the value.
            if (eventData.moveDir == MoveDirection.Left) Nudge(-1);
            else if (eventData.moveDir == MoveDirection.Right) Nudge(1);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            // Hover and keyboard focus drive the same card (UX: they look the same and show the same caption).
            if (Application.isPlaying) PickSelf();
            Paint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Paint();
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;
            if (_slider != null) _slider.onValueChanged.AddListener(HandleSliderChanged);
            if (_previous != null) _previous.onClick.AddListener(() => { PickSelf(); Nudge(-1); });
            if (_next != null) _next.onClick.AddListener(() => { PickSelf(); Nudge(1); });
            if (_button != null) _button.onClick.AddListener(PickSelf);
        }

        private void HandleSliderChanged(float value)
        {
            if (_binding || _entry == null || _entry.Set == null) return;
            PickSelf();
            // Snap the drag to the slider's steps (5 %), so the label and the stored value agree.
            _entry.Set(OptionsCatalog.StepValue(value, _entry.Step, 0, _entry.Min, _entry.Max));
            Changed();
        }

        // A click on the slider or an arrow (Navigation None: they never take the selection) still picks the row.
        private void PickSelf()
        {
            var system = EventSystem.current;
            if (system != null && _button != null && Application.isPlaying)
            {
                // A press on the slider or an arrow clears the selection (they are select handlers with Navigation
                // None): take it back even when this row is already picked, or the arrow keys stop working.
                if (system.currentSelectedGameObject != _button.gameObject) system.SetSelectedGameObject(_button.gameObject);
            }
            else if (!_picked) _onPick?.Invoke(this);
        }

        private void Changed()
        {
            Refresh();
            _onChanged?.Invoke(this);
        }

        private void Paint()
        {
            if (_bar != null) _bar.SetActive(_picked);
            if (_fill != null) _fill.color = _picked ? UiSlate.RowSelected : _hovered ? UiSlate.Raised : Color.clear;
        }
    }
}
