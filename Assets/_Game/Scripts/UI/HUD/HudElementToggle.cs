using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Hides one HUD element while the player has switched it off in Options → Interface (<see cref="HudElementSettings"/>,
    /// spec-options-screen). Disables the element's own nested <see cref="Canvas"/>, never the GameObject: the HUD
    /// scripts keep hearing their event channels. Several elements already fade their own <c>CanvasGroup</c>, which is
    /// why a canvas is used. Added with its canvas by <c>HudSlateLayoutBuilder</c> (a new canvas gets a
    /// <c>GraphicRaycaster</c>, so the quick bar keeps its drag and drop).
    /// </summary>
    [DisallowMultipleComponent]
    public class HudElementToggle : MonoBehaviour
    {
        private const string TAG = "[HudElementToggle]";

        [SerializeField] private HudElement _element;
        [SerializeField] private Canvas _canvas;

        public HudElement Element => _element;

        private void Awake()
        {
            if (_canvas == null && !TryGetComponent(out _canvas))
                GameLog.Warn(TAG, $"{name}: no Canvas — the {_element} switch can't hide it");
        }

        private void OnEnable()
        {
            HudElementSettings.Changed += HandleChanged;
            Apply(HudElementSettings.IsOn(_element));
        }

        private void OnDisable()
        {
            HudElementSettings.Changed -= HandleChanged;
        }

        private void HandleChanged(HudElement element, bool on)
        {
            if (element == _element) Apply(on);
        }

        private void Apply(bool on)
        {
            if (_canvas != null && _canvas.enabled != on) _canvas.enabled = on;
        }
    }
}
