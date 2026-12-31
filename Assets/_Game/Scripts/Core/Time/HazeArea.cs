using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A place where the distance fog is thinner or thicker than the valley's (the mountain pass: a clear vista, a misty gorge).
    /// While the camera is inside the box, <see cref="DayNightController"/> multiplies its density by <see cref="_factor"/>, eased over
    /// <see cref="_ease"/> metres outside it. The whole view changes, not the fog in the box: keep factors gentle and eases long.
    /// The box is the transform's: position, rotation, scale as its size in metres.
    /// </summary>
    public class HazeArea : MonoBehaviour
    {
        private static readonly List<HazeArea> _all = new List<HazeArea>();

        [Tooltip("Fog density in here, as a share of the valley's: 0.5 half as thick, 2 twice.")]
        [SerializeField, Range(0.2f, 4f)] private float _factor = 1f;
        [Tooltip("Metres outside the box over which the valley's fog comes back.")]
        [SerializeField, Min(0.1f)] private float _ease = 40f;

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        /// <summary>What the density is multiplied by for a camera standing at <paramref name="eye"/>.</summary>
        public static float FactorAt(Vector3 eye)
        {
            float factor = 1f;
            foreach (HazeArea area in _all)
            {
                Vector3 half = area.transform.lossyScale * 0.5f, local = Quaternion.Inverse(area.transform.rotation) * (eye - area.transform.position);
                var past = new Vector3(Mathf.Max(0f, Mathf.Abs(local.x) - half.x), Mathf.Max(0f, Mathf.Abs(local.y) - half.y), Mathf.Max(0f, Mathf.Abs(local.z) - half.z));
                factor *= DayNightMath.HazeFactor(area._factor, past.magnitude, area._ease);
            }
            return factor;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
            Gizmos.color = _factor < 1f ? new Color(0.5f, 0.8f, 1f) : new Color(0.7f, 0.7f, 0.7f);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
#endif
    }
}
