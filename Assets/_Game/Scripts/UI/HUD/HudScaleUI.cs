using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Scales one HUD corner group by the HUD-scale setting (<see cref="UiScaleSettings.GetHudScale"/>, UX 35B), toward
    /// its own screen corner: the <see cref="_corner"/> point of the bounds of its rects (its own rect for a
    /// <c>_keepWidth</c> lane) stays where it is at 100 % (the position shifts to compensate). On
    /// <c>Vitals</c>, <c>ActionBar</c>, <c>Clock</c> and <c>NotificationContainer</c> (placed by
    /// <c>Editor/UI/HudSlateLayoutBuilder</c>). While a sibling <see cref="HudDockUI"/> is docked (the Inventory borrows
    /// the group) the scale is 1 and the position belongs to the dock.
    /// </summary>
    [DisallowMultipleComponent]
    public class HudScaleUI : MonoBehaviour
    {
        [Tooltip("Point of the group's rect bounds that stays fixed (0,0 bottom-left … 1,1 top-right). Over 1: a point outside it, for an element that scales round its neighbour's corner.")]
        [SerializeField] private Vector2 _corner = new(0f, 0f);

        [Tooltip("Keep the on-screen width of the 100 % layout: contents grow, the column does not widen (toasts keep their lane beside the dialogue band).")]
        [SerializeField] private bool _keepWidth;

        private RectTransform _rect;
        private HudDockUI _dock;
        private bool _captured;
        private Vector2 _homePosition;
        private float _homeWidth;

        public Vector2 Corner => _corner;

        private void Awake()
        {
            Capture();
        }

        private void OnEnable()
        {
            UiScaleSettings.HudScaleChanged += HandleHudScaleChanged;
            Apply(UiScaleSettings.GetHudScale());
        }

        private void OnDisable()
        {
            UiScaleSettings.HudScaleChanged -= HandleHudScaleChanged;
        }

        private void HandleHudScaleChanged(float scale)
        {
            Apply(scale);
        }

        /// <summary>Re-applies the current setting (called by <see cref="HudDockUI"/> after docking / undocking).</summary>
        public void Refresh()
        {
            Apply(UiScaleSettings.GetHudScale());
        }

        /// <summary>Scales the group for <paramref name="scale"/> (also callable in edit mode: <c>UILayoutCapture</c>).</summary>
        public void Apply(float scale)
        {
            Capture();
            if (_rect == null) return;
            if (_dock != null && _dock.IsDocked)
            {
                _rect.localScale = Vector3.one;
                return;
            }
            if (_keepWidth && scale > 0f) _rect.sizeDelta = new Vector2(_homeWidth / scale, _rect.sizeDelta.y);

            // Scaling happens around the pivot: shift the position so the corner point (local, unscaled) stays put. A
            // _keepWidth lane uses its own rect: its children are laid out for the old width until the next rebuild.
            Bounds bounds = _keepWidth
                ? new Bounds(_rect.rect.center, _rect.rect.size)
                : RectTransformUtility.CalculateRelativeRectTransformBounds(_rect);
            Vector2 cornerLocal = new(
                Mathf.LerpUnclamped(bounds.min.x, bounds.max.x, _corner.x),
                Mathf.LerpUnclamped(bounds.min.y, bounds.max.y, _corner.y));
            _rect.localScale = new Vector3(scale, scale, 1f);
            _rect.anchoredPosition = _homePosition + cornerLocal * (1f - scale);
        }

        /// <summary>Reads the 100 % position now: <see cref="HudDockUI"/> calls it before moving the group (it can dock before Awake).</summary>
        public void EnsureCaptured()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            _rect = transform as RectTransform;
            TryGetComponent(out _dock);
            if (_rect == null) return;
            _homePosition = _rect.anchoredPosition;
            _homeWidth = _rect.sizeDelta.x;
        }
    }
}
