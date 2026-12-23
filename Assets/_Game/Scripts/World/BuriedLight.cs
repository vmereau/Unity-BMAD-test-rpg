using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A lamp that always burns in a closed room under the ground (tunnel, basement). Its shadows draw everything above it in
    /// its range, so it goes out while the camera is higher than its rooms: nobody up there can see it.
    /// </summary>
    public class BuriedLight : MonoBehaviour
    {
        private const string TAG = "[BuriedLight]";

        [SerializeField] private Light _light;

        [Tooltip("Metres above the light up to which an eye can still be in the rooms it lights.")]
        [SerializeField] private float _reachUp = 1.5f;

        private Camera _view;

        /// <summary>True while an eye at this height can be in the lamp's rooms.</summary>
        public static bool InSight(float eyeHeight, float lightHeight, float reachUp) => eyeHeight <= lightHeight + reachUp;

        private void Awake()
        {
            if (_light != null) return;
            GameLog.Error(TAG, $"{name}: needs its light — disabled.");
            enabled = false;
        }

        private void LateUpdate()
        {
            if (_view == null) _view = Camera.main; // the camera lives in Core, so it can load after this
            _light.enabled = _view == null || InSight(_view.transform.position.y, _light.transform.position.y, _reachUp);
        }
    }
}
