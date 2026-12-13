using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Start menu (MainMenu scene, Slate &amp; Bone 29B): the game's name and bare words on the key art — Continue (newest
    /// valid save, its line under it) / New game (origin pick) / Load game (shared slot list) / Options (music / SFX) /
    /// Quit. The sub-screens open in a slate column with a Back row. New game opens <see cref="OriginPickUI"/>; Begin
    /// hands the origin to Core through <see cref="GameSession"/>. Continue and Load game hand the slot the same way.
    /// Esc: confirm dialog → sub-screen → nothing.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        private const string TAG = "[MainMenu]";
        private const string NO_SAVE_TEXT = SaveSlotListUI.NO_SAVE_LINE;

        [SerializeField] private GameObject _mainButtons;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _continueButton;
        [Tooltip("Continue's word row: greyed (with \"No saved game\" under it) when there is no save.")]
        [SerializeField] private SlateMenuRowUI _continueRow;
        [SerializeField] private TMP_Text _continueDetailsText;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _optionsButton;
        [SerializeField] private Button _quitButton;
        [Tooltip("Full-screen key art; without a sprite the background is plain slate.")]
        [SerializeField] private Image _keyArt;
        [Tooltip("Slate column behind the sub-screens (load list, options, origin rows) and the Back row.")]
        [SerializeField] private GameObject _column;

        [Header("Options")]
        [SerializeField] private OptionsUI _optionsPanel;

        [Header("Load Game")]
        [SerializeField] private SaveSlotListUI _saveSlotList;
        [SerializeField] private Button _backButton;
        [SerializeField] private ConfirmDialogUI _confirmDialog;
        [Tooltip("Region names for the Continue line of saves made before the name was stored in them.")]
        [SerializeField] private RegionCatalogSO _regionCatalog;

        [Header("New Game")]
        [SerializeField] private OriginPickUI _originPick;

        private InputSystem_Actions _input;
        private string _continueSlot;
        private bool _starting;

        private void Awake()
        {
            GameMenuUI.Wire(_newGameButton, ShowOriginPick);
            GameMenuUI.Wire(_continueButton, HandleContinue);
            GameMenuUI.Wire(_loadButton, ShowLoadList);
            GameMenuUI.Wire(_optionsButton, ShowOptions);
            GameMenuUI.Wire(_quitButton, GameMenuUI.QuitGame);
            GameMenuUI.Wire(_backButton, ShowMain);
            _input = new InputSystem_Actions();
        }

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

        private void OnDestroy() => _input?.Dispose();

        private void Start()
        {
            Time.timeScale = 1f; // never inherit a paused scale
            CursorManager.Unlock();
            if (_confirmDialog != null) _confirmDialog.Hide();
            CheckKeyArt();
            ShowMain();
        }

        // A missing key art leaves a plain slate background: the words stay readable.
        private void CheckKeyArt()
        {
            if (_keyArt != null && _keyArt.sprite != null) return;
            GameLog.Warn(TAG, "Key art missing — plain background");
            if (_keyArt == null) return;
            _keyArt.sprite = null;
            _keyArt.color = UiSlate.Slate;
        }

        private void ShowMain()
        {
            if (_confirmDialog != null) _confirmDialog.Hide();
            if (_saveSlotList != null) _saveSlotList.Hide();
            if (_originPick != null) _originPick.Hide();
            HideOptions();
            if (_column != null) _column.SetActive(false);
            if (_mainButtons != null) _mainButtons.SetActive(true);
            if (_backButton != null) _backButton.gameObject.SetActive(false);
            RefreshContinue();
        }

        // The words give way to the slate column and its Back row.
        private void ShowSubScreen()
        {
            if (_mainButtons != null) _mainButtons.SetActive(false);
            if (_column != null) _column.SetActive(true);
            if (_backButton != null) _backButton.gameObject.SetActive(true);
        }

        private void ShowLoadList()
        {
            if (_saveSlotList == null) return;
            ShowSubScreen();
            _saveSlotList.Show(SaveSlotListUI.Mode.Load, LoadSlot);
        }

        private void ShowOptions()
        {
            if (_optionsPanel == null)
            {
                GameLog.Warn(TAG, "OptionsUI not assigned — Options does nothing");
                return;
            }
            ShowSubScreen();
            _optionsPanel.gameObject.SetActive(true);
            _optionsPanel.OnScreenOpen();
        }

        private void HideOptions()
        {
            if (_optionsPanel == null || !_optionsPanel.gameObject.activeSelf) return;
            _optionsPanel.OnScreenClose(); // flushes the volumes to PlayerPrefs
            _optionsPanel.gameObject.SetActive(false);
        }

        private void ShowOriginPick()
        {
            if (_originPick == null)
            {
                GameLog.Warn(TAG, "OriginPickUI not assigned — starting with the default origin");
                StartNewGame(null);
                return;
            }
            ShowSubScreen();
            _originPick.Show(StartNewGame);
        }

        private void RefreshContinue()
        {
            var newest = SaveFileStore.MostRecentValid();
            _continueSlot = newest?.slotId;
            if (_continueRow != null) _continueRow.SetInteractable(newest != null);
            else if (_continueButton != null) _continueButton.interactable = newest != null;
            if (_continueDetailsText != null)
                _continueDetailsText.text = newest != null
                    ? $"{SaveSlotListUI.FormatSlotLabel(newest.Value.slotId)} · {SaveSlotListUI.FormatDetails(newest.Value, _regionCatalog)}"
                    : NO_SAVE_TEXT;
        }

        private void HandleContinue()
        {
            if (!string.IsNullOrEmpty(_continueSlot)) LoadSlot(_continueSlot);
        }

        private void StartNewGame(Game.Player.OriginSO origin)
        {
            if (_starting) return;
            GameSession.SetOrigin(origin != null ? origin.originId : null);
            GameLog.Info(TAG, $"Origin: {(origin != null ? origin.displayName : "default")}");
            LoadCore(null);
        }

        private void LoadSlot(string slotId) => LoadCore(slotId);

        private void LoadCore(string slotId)
        {
            if (_starting) return; // a double click must not queue two loads
            _starting = true;
            GameSession.RequestLoad(slotId);
            GameLog.Info(TAG, slotId == null ? "New Game" : $"Loading save '{slotId}'");
            SceneManager.LoadScene(GameConstants.CORE_SCENE_NAME, LoadSceneMode.Single);
        }

        private void HandleCancel(InputAction.CallbackContext _)
        {
            if (_confirmDialog != null && _confirmDialog.IsOpen) _confirmDialog.Cancel();
            else if (_saveSlotList != null && _saveSlotList.gameObject.activeSelf) ShowMain();
            else if (_originPick != null && _originPick.gameObject.activeSelf) ShowMain();
            else if (_optionsPanel != null && _optionsPanel.gameObject.activeSelf) ShowMain();
        }
    }
}
