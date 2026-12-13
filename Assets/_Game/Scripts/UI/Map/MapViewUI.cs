using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The framed map of the Map tab (spec-map-tab, UX 24A): the wheel zooms around the cursor between the whole map and
    /// <see cref="MapScreenModel.MAX_ZOOM"/>, a left drag moves it, <see cref="ShowWhole"/> (Home) returns to the whole
    /// map. The map never leaves the frame. Sits on the viewport (a centred, masked rect that catches the pointer).
    /// </summary>
    public class MapViewUI : MonoBehaviour, IScrollHandler, IBeginDragHandler, IDragHandler
    {
        private const string TAG = "[MapViewUI]";

        [Tooltip("Masked rect the map is shown in; its pivot must be the centre.")]
        [SerializeField] private RectTransform _viewport;
        [Tooltip("The map art: anchored and pivoted at the viewport's centre.")]
        [SerializeField] private Image _mapImage;
        [Tooltip("Zoom factor per wheel notch.")]
        [SerializeField] private float _wheelStep = 1.2f;

        private Vector2 _artSize;
        private float _zoom = 1f;
        private Vector2 _offset;

        /// <summary>Current zoom as a multiple of the whole-map scale (1 = whole map).</summary>
        public float Zoom => _zoom;
        public Vector2 Offset => _offset;

        /// <summary>Shows <paramref name="art"/> whole; null hides the image (the frame's parchment fill stays).</summary>
        public void Show(Sprite art)
        {
            if (_mapImage == null || _viewport == null)
            {
                GameLog.Warn(TAG, "_mapImage or _viewport is not assigned.");
                return;
            }
            _mapImage.sprite = art;
            _mapImage.enabled = art != null;
            _artSize = art != null ? art.rect.size : Vector2.zero;
            ShowWhole();
        }

        /// <summary>The whole map, centred (Home).</summary>
        public void ShowWhole()
        {
            _zoom = 1f;
            _offset = Vector2.zero;
            Apply();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_artSize == Vector2.zero || eventData.scrollDelta.y == 0f) return;
            float fit = MapScreenModel.FitScale(ViewSize, _artSize);
            if (fit <= 0f) return;
            float step = Mathf.Max(1.01f, _wheelStep); // 1 or less would freeze or reverse the wheel
            float newZoom = MapScreenModel.ClampZoom(eventData.scrollDelta.y > 0f ? _zoom * step : _zoom / step);
            if (Mathf.Approximately(newZoom, _zoom)) return;
            if (TryLocal(eventData.position, eventData.enterEventCamera, out Vector2 point))
                _offset = MapScreenModel.ZoomAround(_offset, fit * _zoom, fit * newZoom, point);
            _zoom = newZoom;
            Apply();
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _artSize == Vector2.zero) return;
            var cam = eventData.pressEventCamera;
            if (!TryLocal(eventData.position, cam, out Vector2 now) || !TryLocal(eventData.position - eventData.delta, cam, out Vector2 before))
                return;
            _offset += now - before;
            Apply();
        }

        private Vector2 ViewSize => _viewport != null ? _viewport.rect.size : Vector2.zero;

        // Pointer position relative to the viewport's centre, in its local units.
        private bool TryLocal(Vector2 screen, Camera cam, out Vector2 point)
        {
            point = Vector2.zero;
            if (_viewport == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, screen, cam, out point))
                return false;
            point -= _viewport.rect.center; // the pivot should already be the centre; tolerate another one
            return true;
        }

        private void Apply()
        {
            if (_mapImage == null) return;
            float scale = MapScreenModel.FitScale(ViewSize, _artSize) * _zoom;
            Vector2 scaled = _artSize * scale;
            _offset = MapScreenModel.ClampOffset(_offset, ViewSize, scaled);
            var rt = _mapImage.rectTransform;
            rt.sizeDelta = scaled;
            rt.anchoredPosition = _offset;
        }
    }
}
