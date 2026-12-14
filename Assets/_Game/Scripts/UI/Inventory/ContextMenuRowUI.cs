using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One 42 px row of the item context menu or its quick-bar submenu (UX 34C): the verb, an optional grey mark on the
    /// right (what a quick-bar slot holds, "1–6") and an optional chevron. Hover = the picked-row look (row fill + 6 px
    /// bone bar). A disabled row is grey and ignores the pointer; Drop is danger red. Paints only: the menu routes clicks.
    /// </summary>
    public class ContextMenuRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const string TAG = "[ContextMenuRow]";

        [SerializeField] private Image _fill;
        [SerializeField] private GameObject _bar;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _mark;
        [SerializeField] private GameObject _chevron;

        private Action _onClick;
        private Action _onHover;
        private bool _enabled;
        private bool _held; // kept lit while its submenu is open

        public void Bind(string label, string mark, bool chevron, bool enabled, bool danger, Action onClick, Action onHover)
        {
            _enabled = enabled;
            _onClick = onClick;
            _onHover = onHover;
            _held = false;
            if (_label != null)
            {
                _label.text = label;
                _label.color = !enabled ? UiSlate.Disabled : danger ? UiSlate.Danger : UiSlate.Bone;
            }
            else GameLog.Warn(TAG, $"{name}: _label not assigned");
            if (_mark != null)
            {
                _mark.text = mark ?? "";
                _mark.gameObject.SetActive(!string.IsNullOrEmpty(mark));
            }
            if (_chevron != null) _chevron.SetActive(chevron);
            Paint(false);
        }

        /// <summary>Keeps the hover look while the row's submenu is open.</summary>
        public void SetHeld(bool held)
        {
            _held = held;
            Paint(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _onHover?.Invoke(); // a disabled row still closes the quick-bar submenu
            if (_enabled) Paint(true);
        }

        public void OnPointerExit(PointerEventData eventData) => Paint(false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_enabled || eventData.button != PointerEventData.InputButton.Left) return;
            _onClick?.Invoke();
        }

        private void Paint(bool hover)
        {
            bool lit = _enabled && (hover || _held);
            if (_fill != null) _fill.color = lit ? UiSlate.RowSelected : Color.clear;
            if (_bar != null) _bar.SetActive(lit);
        }
    }
}
