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
    /// Shared confirm card (Game Menu quit, slot overwrite / load / delete; Slate &amp; Bone, decision log entry 24): the
    /// message in the body face, then the verb and Cancel buttons with [ENTER] / [ESC] key caps. Enter confirms, Esc
    /// (routed by the screen that opened it, through <see cref="Cancel"/>) cancels. A permanent loss (Delete save, Quit
    /// without saving) shows no Enter cap and Enter does nothing.
    /// Lives on its own GameObject drawn above the Game Menu and death screen; inactive when hidden.
    /// Doesn't touch the cursor or timeScale — the screen that opens it already owns both.
    /// </summary>
    public class ConfirmDialogUI : MonoBehaviour
    {
        private const string TAG = "[ConfirmDialog]";

        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _yesButton;
        [SerializeField] private TMP_Text _yesLabel;
        [Tooltip("The [ENTER] key cap on the verb button; hidden for a permanent loss.")]
        [SerializeField] private GameObject _yesKeyCap;
        [SerializeField] private Button _noButton;

        private Action _onYes;
        private Action _onNo;
        private bool _permanent;
        private InputSystem_Actions _input;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>True when Enter may confirm: never for a permanent loss.</summary>
        public static bool EnterConfirms(bool permanent) => !permanent;

        private void Awake()
        {
            if (_yesButton != null) _yesButton.onClick.AddListener(HandleYes);
            else GameLog.Warn(TAG, "_yesButton not assigned");
            if (_noButton != null) _noButton.onClick.AddListener(Cancel);
            else GameLog.Warn(TAG, "_noButton not assigned");
            _input = new InputSystem_Actions();
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Submit.performed += HandleSubmit;
            _input.UI.Enable();
        }

        private void OnDisable()
        {
            if (_input == null) return; // Awake may disable before OnEnable runs
            _input.UI.Submit.performed -= HandleSubmit;
            _input.UI.Disable();
        }

        private void OnDestroy() => _input?.Dispose();

        /// <summary>
        /// Shows the card. <paramref name="verb"/> is the confirm button's word (Overwrite, Load, Delete, Quit);
        /// <paramref name="permanent"/> hides its Enter cap and ignores Enter. <paramref name="onYes"/> runs after the card hides.
        /// </summary>
        public void Show(string message, string verb, Action onYes, Action onNo = null, bool permanent = false)
        {
            _onYes = onYes;
            _onNo = onNo;
            _permanent = permanent;
            if (_messageText != null) _messageText.text = message;
            if (_yesLabel != null) _yesLabel.text = string.IsNullOrEmpty(verb) ? "Yes" : verb;
            if (_yesKeyCap != null) _yesKeyCap.SetActive(EnterConfirms(permanent));
            gameObject.SetActive(true);
            // Enter is read here, never as uGUI Submit on a selected button: a button selected by the click that opened
            // the card (Delete, Load…) must not be clicked again by Enter.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Same as clicking Cancel (also used by Esc).</summary>
        public void Cancel()
        {
            var onNo = _onNo;
            Hide();
            onNo?.Invoke();
        }

        /// <summary>Hides without invoking either callback.</summary>
        public void Hide()
        {
            _onYes = null;
            _onNo = null;
            gameObject.SetActive(false);
        }

        private void HandleSubmit(InputAction.CallbackContext _)
        {
            if (IsOpen && EnterConfirms(_permanent)) HandleYes();
        }

        private void HandleYes()
        {
            var onYes = _onYes;
            Hide();
            onYes?.Invoke();
        }
    }
}
