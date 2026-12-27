using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// HUD compass (<c>UICanvas/Game/Compass</c>, left of the clock): the four letters and the ticks between them turn
    /// round the dial with the camera, under a fixed pointer at the top. Shows directions only: no quest or place markers.
    /// Polls the main camera in <c>LateUpdate</c> (a continuous value, like <see cref="AimSpreadUI"/>) and only touches the
    /// marks when the view has turned.
    /// </summary>
    public class HudCompassUI : MonoBehaviour
    {
        private const string TAG = "[HudCompassUI]";
        private const float MIN_TURN = 0.2f; // degrees

        [Tooltip("Marks from north clockwise, evenly spread. The letters stay upright.")]
        [SerializeField] private RectTransform[] _marks;
        [Tooltip("Every second mark is a tick that points to the dial's middle.")]
        [Min(0f)] [SerializeField] private float _radius = 33f;

        private Camera _camera;
        private float _shown = float.NaN; // NaN: nothing placed yet

        private void Awake()
        {
            if (_marks == null || _marks.Length == 0) GameLog.Warn(TAG, "No marks assigned — the compass stays empty");
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main; // re-resolved only when lost (scene / player reload)
            if (_camera == null) return;
            float view = HudCompassMath.Bearing(_camera.transform.forward);
            if (!float.IsNaN(_shown) && Mathf.Abs(Mathf.DeltaAngle(_shown, view)) < MIN_TURN) return;
            Show(view);
        }

        /// <summary>Turns the dial to a view (also callable in edit mode, for layout captures).</summary>
        public void Show(float view)
        {
            _shown = view;
            if (_marks == null) return;
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i] == null) continue;
                float bearing = 360f / _marks.Length * i;
                _marks[i].anchoredPosition = HudCompassMath.MarkPosition(bearing, view, _radius);
                if (i % 2 == 1) _marks[i].localRotation = Quaternion.Euler(0f, 0f, view - bearing);
            }
        }
    }
}
