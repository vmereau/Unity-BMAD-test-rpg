using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Lets a screen borrow a HUD group while the rest of the HUD is hidden (spec-inventory-slate-and-bone-proof,
    /// spec-hud-slate-and-bone): <see cref="Dock"/> moves the group's pivot to a marker and makes it ignore the hidden
    /// HUD group, <see cref="Undock"/> puts both back. On <c>ActionBar</c> (the Inventory tab docks it in its column, where
    /// it stays a drag target) and on <c>Vitals</c> (docked under the paper doll, so damage and effects stay visible).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HudDockUI : MonoBehaviour
    {
        private CanvasGroup _group;
        private RectTransform _rect;
        private HudScaleUI _hudScale;
        private Vector2 _homePosition;
        private bool _homeIgnoreParentGroups;

        public bool IsDocked { get; private set; }

        /// <param name="worldPosition">Where the group's pivot goes (a marker's <c>position</c> in the borrowing screen).</param>
        public void Dock(Vector3 worldPosition)
        {
            Cache();
            if (_hudScale != null) _hudScale.EnsureCaptured(); // before the first move: its home is the HUD position
            if (!IsDocked)
            {
                _homePosition = _rect.anchoredPosition;
                _homeIgnoreParentGroups = _group.ignoreParentGroups;
            }
            IsDocked = true;
            _rect.position = worldPosition;
            _group.ignoreParentGroups = true;
            if (_hudScale != null) _hudScale.Refresh(); // docked groups show at 100 % (spec-ui-scale-text-size-hud-scale)
        }

        public void Undock()
        {
            if (!IsDocked) return;
            Cache();
            IsDocked = false;
            _rect.anchoredPosition = _homePosition;
            _group.ignoreParentGroups = _homeIgnoreParentGroups;
            if (_hudScale != null) _hudScale.Refresh();
        }

        // Dock can be called before this object's Awake (the HUD is a sibling canvas branch).
        private void Cache()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_rect == null) _rect = (RectTransform)transform;
            if (_hudScale == null) TryGetComponent(out _hudScale);
        }
    }
}
