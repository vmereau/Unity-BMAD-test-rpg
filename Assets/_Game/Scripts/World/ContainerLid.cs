using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Raises a chest's lid while the player looks into it. Listens to the sibling <see cref="ContainerInteractable.Opened"/>
    /// (past the lock) and lowers it once no menu holds the cursor any more. Looks only: nothing is saved, a loaded chest is shut.
    /// </summary>
    [RequireComponent(typeof(ContainerInteractable))]
    public class ContainerLid : MonoBehaviour
    {
        private const string TAG = "[ContainerLid]";

        [Tooltip("The lid, its pivot on the hinge (local X), shut at the rotation it has in the prefab.")]
        [SerializeField] private Transform _lid;
        [Tooltip("Degrees round the hinge when open.")]
        [SerializeField] private float _openAngle = -100f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float _speed = 260f;

        private ContainerInteractable _container;
        private Quaternion _shut;
        private float _angle;
        private bool _open;

        /// <summary>The lid's next angle: toward <paramref name="openAngle"/> while open, else back to 0.</summary>
        public static float Step(float angle, bool open, float openAngle, float maxDelta) =>
            Mathf.MoveTowards(angle, open ? openAngle : 0f, maxDelta);

        private void Awake()
        {
            _container = GetComponent<ContainerInteractable>();
            if (_lid == null) GameLog.Warn(TAG, $"{name}: no lid assigned — it stays shut");
            else
            {
                _shut = _lid.localRotation;
                _container.Opened += HandleOpened;
            }
            enabled = false; // Update runs only while the lid moves or is up
        }

        private void OnDestroy()
        {
            if (_container != null) _container.Opened -= HandleOpened;
        }

        private void HandleOpened()
        {
            _open = true;
            enabled = true;
        }

        private void Update()
        {
            if (_open && CursorManager.IsLocked) _open = false; // the window is closed: back to play
            // Unscaled: a menu may stop the game time.
            float next = Step(_angle, _open, _openAngle, _speed * Time.unscaledDeltaTime);
            if (!Mathf.Approximately(next, _angle))
            {
                _angle = next;
                _lid.localRotation = _shut * Quaternion.Euler(_angle, 0f, 0f);
            }
            if (!_open && Mathf.Approximately(_angle, 0f)) enabled = false;
        }
    }
}
