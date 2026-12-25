using System;
using Game.Core;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The reading window (spec-readable-documents): a sheet, an open book or a slate over the darkened screen, with its
    /// text and, under it, Previous / Next, Learn (an item that is also used) and Close.
    /// <c>DocumentWindow.prefab</c> (built by <c>Tools/UI/Build Document Window</c>) is instantiated by <see cref="Open"/> and
    /// destroyed when it closes. Esc is owned through <see cref="UiCancelGuard"/>, a click beside the page closes it, left /
    /// right (A / D, arrows) turn the pages. The text grows with the text-size setting and runs on to further pages: it is
    /// never shrunk, so the page texts sit under a <see cref="UiTextScaleIgnore"/> and are sized here.
    /// </summary>
    public class DocumentWindowUI : MonoBehaviour
    {
        private const string TAG = "[DocumentWindow]";
        private const float TURN_THRESHOLD = 0.5f;

        [Serializable]
        private struct LookView
        {
            public DocumentLook Look;
            public RectTransform Root;
            public TMP_Text Page;
            [Tooltip("The facing page (book only).")]
            public TMP_Text FacingPage;
        }

        [Serializable]
        private struct HandView
        {
            public DocumentHand Hand;
            public TMP_FontAsset Font;
            [Tooltip("Empty: the font's own.")]
            public Material Material;
            [Tooltip("Written faces differ a lot in size at the same point size.")]
            public float Scale;
            [Tooltip("From one line to the next, in text sizes (before the hand's scale): the faces' own spacing is anything.")]
            public float LinePitch;
        }

        [SerializeField] private LookView[] _looks;
        [SerializeField] private HandView[] _hands;
        [Tooltip("Size of the document's text at 100 %, times its hand's scale.")]
        [SerializeField] private float _textSize = 28f;
        [Tooltip("The row of buttons: a click between two of them must not close the window.")]
        [SerializeField] private RectTransform _bar;
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TMP_Text _pageLabel;
        [SerializeField] private Button _useButton;
        [SerializeField] private TMP_Text _useLabel;
        [SerializeField] private Button _closeButton;

        private InputSystem_Actions _input;
        private Action _onUse;
        private LookView _active;
        private float _handScale = 1f;
        private int _perView = 1;
        private int _pageCount = 1;
        private int _view;
        private float _lastTurn; // Navigate is pass-through: a held key turns one page
        private bool _pushed;
        private bool _closing;

        public int PageCount => _pageCount;
        public int View => _view;

        /// <summary>
        /// Opens <paramref name="document"/>. <paramref name="useVerb"/> null = no use button; <paramref name="onUse"/> runs
        /// after the window has closed. Null when there is nothing to show.
        /// </summary>
        public static DocumentWindowUI Open(DocumentWindowUI prefab, Canvas canvas, DocumentSO document, string useVerb,
            bool canUse, Action onUse)
        {
            if (prefab == null || canvas == null) { GameLog.Warn(TAG, "Open: prefab or canvas missing"); return null; }
            if (document == null || !document.HasText) return null;
            var window = Instantiate(prefab, canvas.transform);
            window.Show(document, useVerb, canUse, onUse);
            return window;
        }

        private void Awake()
        {
            _input = new InputSystem_Actions();
            Wire(_previousButton, () => Turn(-1), nameof(_previousButton));
            Wire(_nextButton, () => Turn(1), nameof(_nextButton));
            Wire(_useButton, UseDocument, nameof(_useButton));
            Wire(_closeButton, Close, nameof(_closeButton));
            gameObject.AddComponent<AnyButtonClickListener>().callback = _ => Close(); // the dark around the page
            // A click on the page itself or in the button row must not bubble up to the root's listener.
            if (_bar != null) _bar.gameObject.AddComponent<AnyButtonClickListener>();
            if (_looks == null) return;
            foreach (LookView look in _looks)
                if (look.Root != null) look.Root.gameObject.AddComponent<AnyButtonClickListener>();
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action, string field)
        {
            if (button != null) button.onClick.AddListener(action);
            else GameLog.Warn(TAG, $"{field} not assigned");
        }

        private void OnEnable()
        {
            UiScaleSettings.TextScaleChanged += HandleTextScaleChanged;
            if (_input == null) return;
            _input.UI.Cancel.performed += HandleCancel;
            _input.UI.Navigate.performed += HandleNavigate;
            _input.UI.Enable();
        }

        private void OnDisable()
        {
            UiScaleSettings.TextScaleChanged -= HandleTextScaleChanged;
            if (_input == null) return; // Awake may disable before OnEnable runs
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.Navigate.performed -= HandleNavigate;
            _input.UI.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
        }

        private void HandleCancel(InputAction.CallbackContext _) => Close();

        private void HandleNavigate(InputAction.CallbackContext context)
        {
            float x = context.ReadValue<Vector2>().x;
            float turn = Mathf.Abs(x) < TURN_THRESHOLD ? 0f : Mathf.Sign(x);
            if (turn != 0f && turn != _lastTurn) Turn((int)turn);
            _lastTurn = turn;
        }

        private void Show(DocumentSO document, string useVerb, bool canUse, Action onUse)
        {
            _onUse = onUse;
            UiCancelGuard.Push();
            _pushed = true;
            transform.SetAsLastSibling();
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (_useButton != null)
            {
                _useButton.gameObject.SetActive(!string.IsNullOrEmpty(useVerb));
                SlateButton.SetAvailable(_useButton, _useLabel, canUse);
            }
            if (_useLabel != null) _useLabel.text = useVerb ?? "";
            Paint(document, UiScaleSettings.GetTextScale());
            // The button clicked to open the page must not be pressed again by Enter.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Shows a document's first pages at a text size; public for edit-mode previews.</summary>
        public void Paint(DocumentSO document, float textScale)
        {
            if (document == null || _looks == null) return;
            _active = default;
            foreach (LookView look in _looks)
            {
                bool shown = look.Look == document.Look;
                if (look.Root != null) look.Root.gameObject.SetActive(shown);
                if (shown) _active = look;
            }
            if (_active.Page == null)
            {
                GameLog.Warn(TAG, $"No page text for the look {document.Look}");
                return;
            }
            _perView = _active.FacingPage != null ? DocumentText.PagesPerView(document.Look) : 1;
            WriteIn(document.Hand);
            string text = DocumentText.Compose(document);
            _active.Page.text = text;
            if (_active.FacingPage != null) _active.FacingPage.text = text; // the same text, one page further on
            _view = 0;
            Lay(textScale);
        }

        private void WriteIn(DocumentHand hand)
        {
            _handScale = 1f;
            if (_hands == null) return;
            foreach (HandView view in _hands)
            {
                if (view.Hand != hand || view.Font == null) continue;
                _handScale = view.Scale > 0f ? view.Scale : 1f;
                SetHand(_active.Page, view);
                if (_active.FacingPage != null) SetHand(_active.FacingPage, view);
                return;
            }
            GameLog.Warn(TAG, $"No font for the hand {hand}");
        }

        /// <summary>TMP's line spacing (1/100 em, added to the face's own) that gives the hand its line pitch.</summary>
        private static float LineSpacing(HandView view)
        {
            var face = view.Font.faceInfo;
            if (view.LinePitch <= 0f || view.Scale <= 0f || face.pointSize <= 0f) return 0f;
            return (view.LinePitch / view.Scale - face.lineHeight / face.pointSize) * 100f;
        }

        private static void SetHand(TMP_Text text, HandView view)
        {
            text.font = view.Font;
            text.lineSpacing = LineSpacing(view);
            text.fontSharedMaterial = view.Material != null ? view.Material : view.Font.material;
            // A material of its own has a grain: spread it over the page, not once per letter.
            var mapping = view.Material != null ? TextureMappingOptions.Paragraph : TextureMappingOptions.Character;
            text.horizontalMapping = mapping;
            text.verticalMapping = mapping;
        }

        private void HandleTextScaleChanged(float scale)
        {
            if (_active.Page != null) Lay(scale);
        }

        // Cuts the pages at this size and keeps the page being read on show.
        private void Lay(float textScale)
        {
            int page = DocumentText.FirstPage(_view, _perView);
            int oldCount = _pageCount;
            float size = _textSize * _handScale * textScale;
            _active.Page.fontSize = size;
            if (_active.FacingPage != null) _active.FacingPage.fontSize = size;
            _active.Page.ForceMeshUpdate(true);
            _pageCount = Mathf.Max(1, _active.Page.textInfo.pageCount);
            if (oldCount > 1 && page > 1) page = Mathf.RoundToInt((float)page / oldCount * _pageCount);
            _view = DocumentText.ClampView(DocumentText.ViewOf(page, _perView), _pageCount, _perView);
            ShowView();
        }

        /// <summary>Turns to the next (1) or previous (−1) view; nothing at either end.</summary>
        public void Turn(int direction)
        {
            int view = DocumentText.ClampView(_view + direction, _pageCount, _perView);
            if (view == _view) return;
            _view = view;
            ShowView();
        }

        private void ShowView()
        {
            int page = DocumentText.FirstPage(_view, _perView);
            _active.Page.pageToDisplay = page;
            if (_active.FacingPage != null)
            {
                // Past the end TextMeshPro would show the last page again: leave the facing page blank.
                _active.FacingPage.enabled = page + 1 <= _pageCount;
                _active.FacingPage.pageToDisplay = page + 1;
            }
            int views = DocumentText.ViewCount(_pageCount, _perView);
            if (_previousButton != null)
            {
                _previousButton.gameObject.SetActive(views > 1);
                SlateButton.SetAvailable(_previousButton, _previousButton.GetComponentInChildren<TMP_Text>(true), _view > 0);
            }
            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(views > 1);
                SlateButton.SetAvailable(_nextButton, _nextButton.GetComponentInChildren<TMP_Text>(true), _view < views - 1);
            }
            if (_pageLabel != null)
            {
                _pageLabel.gameObject.SetActive(views > 1);
                _pageLabel.text = DocumentText.PageLabel(_view, _pageCount, _perView);
            }
        }

        private void UseDocument()
        {
            if (_closing) return;
            var onUse = _onUse;
            Close();
            onUse?.Invoke();
        }

        /// <summary>Closes the window. Safe to call twice.</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            _onUse = null;
            if (_pushed) { _pushed = false; UiCancelGuard.Pop(); }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
