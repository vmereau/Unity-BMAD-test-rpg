using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// "Split stack" count card (spec-inventory-context-menu): the item's name in grey capitals, − count + (Shift ±10,
    /// <see cref="SplitStackRules"/>: starts at half, 1 … count − 1) and Split / Cancel (Enter / Esc, no key caps), in the crafting
    /// stepper's look. <c>SplitStackCard.prefab</c> (built by <c>Tools/UI/Build Item Context Menu</c>) is instantiated by
    /// <see cref="Open"/> at the menu's place and destroyed when it closes. A click outside the card cancels. Esc is
    /// owned through <see cref="UiCancelGuard"/>, so it closes nothing else.
    /// </summary>
    public class SplitStackCardUI : MonoBehaviour
    {
        private const string TAG = "[SplitStackCard]";

        [SerializeField] private RectTransform _card;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Button _minusButton;
        [SerializeField] private Button _plusButton;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _cancelButton;

        private InputSystem_Actions _input;
        private Canvas _canvas;
        private Action<int> _onConfirm;
        private int _stackCount;
        private int _value;
        private bool _pushed;
        private bool _closing;

        public bool IsOpen => this != null && !_closing;

        /// <summary>Opens the card for a stack of <paramref name="stackCount"/>; <paramref name="onConfirm"/> gets the count to split off.</summary>
        public static SplitStackCardUI Open(SplitStackCardUI prefab, Canvas canvas, Vector2 screenPos, string itemName,
            int stackCount, Action<int> onConfirm)
        {
            if (prefab == null || canvas == null) { GameLog.Warn(TAG, "Open: prefab or canvas missing"); return null; }
            if (!SplitStackRules.CanSplit(stackCount)) return null;
            var card = Instantiate(prefab, canvas.transform);
            card.Show(canvas, screenPos, itemName, stackCount, onConfirm);
            return card;
        }

        private void Awake()
        {
            _input = new InputSystem_Actions();
            if (_minusButton != null) _minusButton.onClick.AddListener(() => Step(-1));
            else GameLog.Warn(TAG, "_minusButton not assigned");
            if (_plusButton != null) _plusButton.onClick.AddListener(() => Step(1));
            else GameLog.Warn(TAG, "_plusButton not assigned");
            if (_confirmButton != null) _confirmButton.onClick.AddListener(Confirm);
            else GameLog.Warn(TAG, "_confirmButton not assigned");
            if (_cancelButton != null) _cancelButton.onClick.AddListener(Close);
            else GameLog.Warn(TAG, "_cancelButton not assigned");
            gameObject.AddComponent<AnyButtonClickListener>().callback = _ => Close(); // the transparent root = outside the card
            // A click on the card itself must not bubble up to the root's listener.
            if (_card != null) _card.gameObject.AddComponent<AnyButtonClickListener>();
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Cancel.performed += HandleCancel;
            _input.UI.Submit.performed += HandleSubmit;
            _input.UI.Enable();
        }

        private void OnDisable()
        {
            if (_input == null) return; // Awake may disable before OnEnable runs
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Submit.performed -= HandleSubmit;
            _input.UI.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
        }

        private void HandleCancel(InputAction.CallbackContext _) => Close();
        private void HandleSubmit(InputAction.CallbackContext _) => Confirm();

        private void Show(Canvas canvas, Vector2 screenPos, string itemName, int stackCount, Action<int> onConfirm)
        {
            _canvas = canvas;
            _onConfirm = onConfirm;
            _stackCount = stackCount;
            _value = SplitStackRules.Default(stackCount);
            UiCancelGuard.Push();
            _pushed = true;
            transform.SetAsLastSibling();
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (_title != null) _title.text = string.IsNullOrEmpty(itemName) ? "" : itemName.ToUpperInvariant();
            Paint();
            // Enter is read here, never as uGUI Submit on a selected button (the click that opened the card).
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            var group = GetComponent<UiTextScaleGroup>();
            if (group != null) group.Refresh();
            Place(screenPos);
        }

        private void Step(int direction)
        {
            bool bulk = _input != null && _input.UI.BulkModifier.IsPressed();
            _value = SplitStackRules.Step(_value, direction, bulk, _stackCount);
            Paint();
        }

        private void Paint()
        {
            if (_countText != null) _countText.text = _value.ToString();
            if (_minusButton != null) _minusButton.interactable = _value > 1;
            if (_plusButton != null) _plusButton.interactable = _value < _stackCount - 1;
        }

        private void Confirm()
        {
            if (_closing) return;
            var onConfirm = _onConfirm;
            int value = _value;
            Close();
            onConfirm?.Invoke(value);
        }

        /// <summary>Closes without splitting. Safe to call twice.</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            _onConfirm = null;
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        // Card centred on the menu's place (the cursor), kept inside the canvas.
        private void Place(Vector2 screenPos)
        {
            if (_card == null) return;
            var canvasRect = (RectTransform)_canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos,
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera, out Vector2 local);
            _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(0.5f, 0.5f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_card);
            Vector2 half = canvasRect.rect.size * 0.5f;
            Vector2 cardHalf = _card.rect.size * 0.5f;
            local.x = Mathf.Clamp(local.x, -half.x + cardHalf.x, Mathf.Max(-half.x + cardHalf.x, half.x - cardHalf.x));
            local.y = Mathf.Clamp(local.y, -half.y + cardHalf.y, Mathf.Max(-half.y + cardHalf.y, half.y - cardHalf.y));
            _card.anchoredPosition = local;
        }
    }
}
