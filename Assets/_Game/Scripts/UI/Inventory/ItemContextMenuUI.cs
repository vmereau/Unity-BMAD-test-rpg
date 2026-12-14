using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The item context menu (UX 34C, spec-inventory-context-menu), shared by the Inventory tab, the paper doll, the
    /// container and the trade screens. <c>ItemContextMenu.prefab</c> (built by <c>Tools/UI/Build Item Context Menu</c>)
    /// is instantiated per right-click with <see cref="Open"/> and destroyed by <see cref="Close"/>. It paints a
    /// <see cref="ContextMenuModel"/> (title, groups split by hairlines, rows cloned from its templates), opens the
    /// quick-bar submenu beside itself, owns a transparent blocker (any click on it closes the menu) and closes on Esc
    /// through <see cref="UiCancelGuard"/>, so that Esc closes nothing else.
    /// </summary>
    public class ItemContextMenuUI : MonoBehaviour
    {
        private const string TAG = "[ItemContextMenu]";
        private const float SUBMENU_GAP = 10f; // clears the 4 px hairline outside both frames

        [SerializeField] private TMP_Text _title;
        [SerializeField] private ContextMenuRowUI _rowTemplate;
        [SerializeField] private GameObject _separatorTemplate;
        [SerializeField] private RectTransform _submenu;
        [SerializeField] private ContextMenuRowUI _submenuRowTemplate;

        private readonly List<GameObject> _built = new List<GameObject>();
        private readonly List<GameObject> _builtSubmenu = new List<GameObject>();
        private readonly Vector3[] _corners = new Vector3[4];
        private Canvas _canvas;
        private GameObject _blocker;
        private ContextMenuRowUI _quickBarRow;
        private string[] _quickBarHoldings;
        private Action<ContextMenuAction> _onPick;
        private Action<int> _onQuickBarSlot;
        private Action _onClosed;
        private InputSystem_Actions _input;
        private bool _pushed;
        private bool _closing;

        public bool IsOpen => this != null && !_closing;

        /// <summary>
        /// Opens a menu at <paramref name="screenPos"/>. <paramref name="quickBarHoldings"/>: what each of the six slots
        /// holds (the submenu's grey marks). <paramref name="blockerSiblingIndex"/> −1 = the blocker sits right under the
        /// menu; the Inventory tab passes the index above its own branch so the docked quick bar stays clickable.
        /// Returns null (nothing opened) for an empty model.
        /// </summary>
        public static ItemContextMenuUI Open(ItemContextMenuUI prefab, Canvas canvas, Vector2 screenPos, ContextMenuModel model,
            string[] quickBarHoldings, Action<ContextMenuAction> onPick, Action<int> onQuickBarSlot, Action onClosed = null,
            int blockerSiblingIndex = -1)
        {
            if (prefab == null || canvas == null) { GameLog.Warn(TAG, "Open: prefab or canvas missing"); return null; }
            if (model == null || model.IsEmpty) return null;
            var menu = Instantiate(prefab, canvas.transform);
            menu.Show(canvas, screenPos, model, quickBarHoldings, onPick, onQuickBarSlot, onClosed, blockerSiblingIndex);
            return menu;
        }

        private void Awake() => _input = new InputSystem_Actions();

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Cancel.performed += HandleCancel;
            _input.UI.Enable();
        }

        private void OnDisable()
        {
            if (_input == null) return; // Awake may disable before OnEnable runs
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
            if (_blocker != null) Destroy(_blocker);
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
        }

        private void HandleCancel(UnityEngine.InputSystem.InputAction.CallbackContext _) => Close();

        /// <summary>Closes and destroys the menu and its blocker (no row runs). Safe to call twice.</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
            if (_blocker != null) { Destroy(_blocker); _blocker = null; }
            var onClosed = _onClosed;
            _onClosed = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            onClosed?.Invoke();
        }

        private void Show(Canvas canvas, Vector2 screenPos, ContextMenuModel model, string[] quickBarHoldings,
            Action<ContextMenuAction> onPick, Action<int> onQuickBarSlot, Action onClosed, int blockerSiblingIndex)
        {
            _canvas = canvas;
            _onPick = onPick;
            _onQuickBarSlot = onQuickBarSlot;
            _onClosed = onClosed;
            _quickBarHoldings = quickBarHoldings;
            UiCancelGuard.Push();
            _pushed = true;

            BuildBlocker(blockerSiblingIndex);
            transform.SetAsLastSibling();
            if (_title != null) _title.text = model.Title;
            BuildRows(model);
            if (_submenu != null) _submenu.gameObject.SetActive(false);

            var group = GetComponent<UiTextScaleGroup>();
            if (group != null) group.Refresh();
            Place(screenPos);
        }

        private void BuildBlocker(int siblingIndex)
        {
            _blocker = new GameObject("ContextMenuBlocker", typeof(RectTransform));
            _blocker.layer = gameObject.layer;
            _blocker.transform.SetParent(_canvas.transform, false);
            var image = _blocker.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            var rt = (RectTransform)_blocker.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (siblingIndex >= 0) _blocker.transform.SetSiblingIndex(siblingIndex);
            else _blocker.transform.SetSiblingIndex(transform.GetSiblingIndex()); // right under the menu
            _blocker.AddComponent<AnyButtonClickListener>().callback = _ => Close();
        }

        private void BuildRows(ContextMenuModel model)
        {
            if (_rowTemplate == null) { GameLog.Error(TAG, "_rowTemplate not assigned"); return; }
            _rowTemplate.gameObject.SetActive(false);
            if (_separatorTemplate != null) _separatorTemplate.SetActive(false);
            Transform parent = _rowTemplate.transform.parent;
            for (int g = 0; g < model.Groups.Count; g++)
            {
                if (g > 0 && _separatorTemplate != null)
                {
                    var separator = Instantiate(_separatorTemplate, parent);
                    separator.SetActive(true);
                    _built.Add(separator);
                }
                foreach (var entry in model.Groups[g])
                {
                    var row = Instantiate(_rowTemplate, parent);
                    row.gameObject.SetActive(true);
                    _built.Add(row.gameObject);
                    var e = entry;
                    if (e.HasSubmenu)
                    {
                        _quickBarRow = row;
                        row.Bind(e.Label, "1–6", true, e.Enabled, e.Danger, OpenSubmenu, OpenSubmenu); // hover opened it: a click must not shut it
                    }
                    else
                    {
                        row.Bind(e.Label, null, false, e.Enabled, e.Danger, () => Pick(e.Action), CloseSubmenu);
                    }
                }
            }
            if (_submenu != null) _submenu.SetAsLastSibling();
        }

        private void Pick(ContextMenuAction action)
        {
            var onPick = _onPick;
            Close();
            onPick?.Invoke(action);
        }

        // ── Quick-bar submenu ────────────────────────────────────────────────

        private void OpenSubmenu()
        {
            if (_submenu == null || _submenuRowTemplate == null || _quickBarRow == null) return;
            if (_submenu.gameObject.activeSelf) return;
            foreach (var go in _builtSubmenu) if (go != null) Destroy(go);
            _builtSubmenu.Clear();
            _submenuRowTemplate.gameObject.SetActive(false);
            Transform parent = _submenuRowTemplate.transform.parent;
            for (int i = 0; i < ItemContextMenuRules.QUICK_BAR_SLOTS; i++)
            {
                var row = Instantiate(_submenuRowTemplate, parent);
                row.gameObject.SetActive(true);
                _builtSubmenu.Add(row.gameObject);
                int slot = i;
                string holding = _quickBarHoldings != null && i < _quickBarHoldings.Length
                    ? _quickBarHoldings[i] : ItemContextMenuRules.EMPTY_SLOT;
                row.Bind(ItemContextMenuRules.SlotLabel(i), holding, false, true, false, () => PickSlot(slot), null);
            }
            _submenu.gameObject.SetActive(true);
            _quickBarRow.SetHeld(true);
            var group = GetComponent<UiTextScaleGroup>();
            if (group != null) group.Refresh();
            PlaceSubmenu();
        }

        private void CloseSubmenu()
        {
            if (_submenu == null || !_submenu.gameObject.activeSelf) return;
            _submenu.gameObject.SetActive(false);
            if (_quickBarRow != null) _quickBarRow.SetHeld(false);
        }

        private void PickSlot(int slot)
        {
            var onSlot = _onQuickBarSlot;
            Close();
            onSlot?.Invoke(slot);
        }

        // ── Placement ────────────────────────────────────────────────────────

        // At the cursor (top-left corner), kept inside the canvas.
        private void Place(Vector2 screenPos)
        {
            var rt = (RectTransform)transform;
            var canvasRect = (RectTransform)_canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos,
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera, out Vector2 local);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            Vector2 half = canvasRect.rect.size * 0.5f;
            float w = rt.rect.width, h = rt.rect.height;
            local.x = Mathf.Clamp(local.x, -half.x, Mathf.Max(-half.x, half.x - w));
            local.y = Mathf.Clamp(local.y, Mathf.Min(half.y, -half.y + h), half.y);
            rt.anchoredPosition = local;
        }

        // Beside the menu, level with the quick-bar row; on the left when the right side has no room.
        private void PlaceSubmenu()
        {
            var rt = (RectTransform)transform;
            var canvasRect = (RectTransform)_canvas.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_submenu);
            Vector2 half = canvasRect.rect.size * 0.5f;
            float subW = _submenu.rect.width, subH = _submenu.rect.height;

            ((RectTransform)_quickBarRow.transform).GetWorldCorners(_corners);
            float rowTop = rt.InverseTransformPoint(_corners[1]).y; // menu pivot is its top-left: ≤ 0
            float menuRight = rt.anchoredPosition.x + rt.rect.width;
            bool left = menuRight + SUBMENU_GAP + subW > half.x;

            _submenu.anchorMin = _submenu.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            _submenu.pivot = new Vector2(left ? 1f : 0f, 1f);
            float y = rowTop;
            float bottom = rt.anchoredPosition.y + y - subH; // canvas-local bottom edge
            if (bottom < -half.y) y += -half.y - bottom;
            _submenu.anchoredPosition = new Vector2(left ? -SUBMENU_GAP : SUBMENU_GAP, y);
        }
    }
}
