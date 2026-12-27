using System;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Shows the name of the painted sign the player looks at, just above it: the marks painted at the ways into a camp
    /// district, the boards of the signpost and the trade signs (spec-camp-district-names-marks-post). One label for all of them, since only
    /// one sign is looked at at a time. Not an <c>IInteractable</c>: a sign has no prompt and no outline. The signs and the
    /// label are written by <c>Tools/World/Place Area 1 Camp Marks</c>. Follows the Focus names switch, like entity names.
    /// </summary>
    [DefaultExecutionOrder(200)] // after the CinemachineBrain (100), or the label trembles against the wall behind it
    public class SignNames : MonoBehaviour
    {
        private const string TAG = "[SignNames]";
        private const float WALL_CLEARANCE = 0.4f;     // a hut's wall collider stands up to this far in front of its boards
        private const float REFERENCE_HEIGHT = 1080f;
        private const float SCREEN_MARGIN = 60f;       // 1080p pixels kept between the label's foot and the top of the screen

        [Serializable]
        public struct Sign
        {
            public string name;
            public Vector3 from;    // the sign's middle line, from end to end (one point for a mark)
            public Vector3 to;
            public float halfHeight;
            [Tooltip("The way the painted face looks. Zero: painted on both faces.")]
            public Vector3 facing;

            public Vector3 Middle => (from + to) * 0.5f;
        }

        [SerializeField] private InteractionConfigSO _config;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private TextMeshProUGUI _label;
        [Tooltip("Layers that hide a sign behind them.")]
        [SerializeField] private LayerMask _occlusionMask = 1; // Default
        [SerializeField] private Sign[] _signs = Array.Empty<Sign>();

        private Camera _camera;
        private float _scanTimer;
        private int _shown = -1;
        private Func<Vector3, Vector3, bool> _isHidden;

        private void Awake()
        {
            _isHidden = IsHidden;
            if (_canvas != null) _canvas.enabled = false;
            if (_config != null && _canvas != null && _label != null) return;
            GameLog.Error(TAG, "_config, _canvas or _label is null: signs show no name");
            enabled = false;
        }

        private void OnDisable() => Show(-1);

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            // Checked every frame: pausing menus stop the scan timer.
            if (_camera == null || !CursorManager.IsLocked || !HudElementSettings.IsOn(HudElement.FocusNames)) { Show(-1); return; }

            _scanTimer += Time.deltaTime;
            if (_scanTimer >= _config.scanInterval)
            {
                _scanTimer = 0f;
                Transform eye = _camera.transform;
                Show(LookedAt(_signs, eye.position, eye.forward, _config.signNameRange, _config.signAimRadius, _isHidden));
            }
            if (_shown >= 0) PlaceLabel(_signs[_shown]);
        }

        /// <summary>
        /// The sign under the crosshair, or -1: in range, its painted face towards the viewer, not hidden, and the line of
        /// sight passes no further from it than its half height plus <paramref name="aimRadius"/>. The one the line really
        /// crosses wins (the nearest, when it crosses two), then the one it misses by the smallest angle.
        /// </summary>
        /// <param name="isHidden">(eye, looked-at point of the sign, clear of its own wall) → something stands between. Null: nothing does.</param>
        public static int LookedAt(Sign[] signs, Vector3 eye, Vector3 forward, float range, float aimRadius,
                                   Func<Vector3, Vector3, bool> isHidden = null)
        {
            int best = -1;
            float bestMiss = float.MaxValue, bestDistance = float.MaxValue;
            for (int i = 0; i < signs.Length; i++)
            {
                Sign s = signs[i];
                if (s.facing != Vector3.zero && Vector3.Dot(eye - s.Middle, s.facing) <= 0f) continue;
                Vector3 nearest = Nearest(eye, forward, s.from, s.to, out float gap);
                float distance = (nearest - eye).magnitude;
                if (distance > range || gap > s.halfHeight + aimRadius) continue;
                float miss = Mathf.Max(0f, gap - s.halfHeight) / Mathf.Max(distance, 0.01f);
                if (miss > bestMiss || (miss == bestMiss && distance >= bestDistance)) continue;
                if (isHidden != null && isHidden(eye, nearest + s.facing * WALL_CLEARANCE)) continue;
                bestMiss = miss;
                bestDistance = distance;
                best = i;
            }
            return best;
        }

        /// <summary>The point of a segment closest to a ray, and how far apart they are.</summary>
        private static Vector3 Nearest(Vector3 eye, Vector3 forward, Vector3 from, Vector3 to, out float gap)
        {
            Vector3 along = to - from, start = from - eye;
            float length = along.sqrMagnitude, lean = Vector3.Dot(along, forward);
            float spread = length - lean * lean; // 0 for a point, or a segment seen end on
            float t = spread > 1e-5f
                ? Mathf.Clamp01((lean * Vector3.Dot(start, forward) - Vector3.Dot(along, start)) / spread)
                : 0f;
            Vector3 nearest = start + along * t;
            float ahead = Mathf.Max(0f, Vector3.Dot(nearest, forward));
            gap = (nearest - forward * ahead).magnitude;
            return eye + nearest;
        }

        private bool IsHidden(Vector3 eye, Vector3 point)
        {
            return Physics.Linecast(eye, point, out RaycastHit hit, _occlusionMask, QueryTriggerInteraction.Ignore)
                   && !hit.transform.IsChildOf(transform); // the post does not hide its own boards
        }

        private void Show(int sign)
        {
            if (sign == _shown) return;
            _shown = sign;
            if (_canvas == null) return;
            if (sign >= 0) _label.text = _signs[sign].name;
            _canvas.enabled = sign >= 0;
        }

        /// <summary>
        /// Above the sign, facing the camera, the same size on screen at any distance (times the text size setting), and
        /// never off the top of the screen. Its material ignores depth: the wall or a higher board cannot cut the name.
        /// </summary>
        private void PlaceLabel(Sign sign)
        {
            Transform eye = _camera.transform, label = _canvas.transform;
            Vector3 at = eye.InverseTransformPoint(sign.Middle + Vector3.up * sign.halfHeight);
            at.z = Mathf.Max(at.z, _camera.nearClipPlane + 0.01f);
            float halfScreen = at.z * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // World size of one pixel of a 1080p screen at that depth: the label is authored in those pixels.
            float pixel = 2f * halfScreen / REFERENCE_HEIGHT * UiScaleSettings.GetTextScale();
            at.y = Mathf.Min(at.y, halfScreen - SCREEN_MARGIN * pixel);
            label.SetPositionAndRotation(eye.TransformPoint(at), eye.rotation);
            label.localScale = Vector3.one * pixel;
        }

#if UNITY_EDITOR
        /// <summary>Editor tools only: the signs, their label and the settings.</summary>
        public void Init(InteractionConfigSO config, Canvas canvas, TextMeshProUGUI label, Sign[] signs)
        {
            _config = config;
            _canvas = canvas;
            _label = label;
            _signs = signs;
        }
#endif
    }
}
