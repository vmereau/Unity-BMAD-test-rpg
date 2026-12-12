using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Lets a screen borrow the quick bar while the rest of the HUD is hidden (spec-inventory-slate-and-bone-proof):
    /// <see cref="Dock"/> moves the bar, makes it ignore the hidden HUD group and raises the stack counts to 18 px, <see cref="Undock"/> puts it back.
    /// Lives on <c>ActionBar</c>; the Inventory tab docks it inside its column so it stays a drag target.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ActionBarDockUI : MonoBehaviour
    {
        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _homePosition;
        private bool _homeIgnoreParentGroups;
        private ActionBarSlotUI[] _slots;

        public bool IsDocked { get; private set; }

        /// <param name="worldPosition">Where the bar's pivot goes (a marker's <c>position</c> in the borrowing screen).</param>
        public void Dock(Vector3 worldPosition)
        {
            Cache();
            if (!IsDocked)
            {
                _homePosition = _rect.anchoredPosition;
                _homeIgnoreParentGroups = _group.ignoreParentGroups;
            }
            IsDocked = true;
            _rect.position = worldPosition;
            _group.ignoreParentGroups = true;
            SetLargeStackCounts(true);
        }

        public void Undock()
        {
            if (!IsDocked) return;
            Cache();
            IsDocked = false;
            _rect.anchoredPosition = _homePosition;
            _group.ignoreParentGroups = _homeIgnoreParentGroups;
            SetLargeStackCounts(false);
        }

        private void SetLargeStackCounts(bool large)
        {
            if (_slots == null) _slots = GetComponentsInChildren<ActionBarSlotUI>(true);
            foreach (var slot in _slots) slot.SetLargeStackCount(large);
        }

        // Dock can be called before this object's Awake (the HUD is a sibling canvas branch).
        private void Cache()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_rect == null) _rect = (RectTransform)transform;
        }
    }
}
