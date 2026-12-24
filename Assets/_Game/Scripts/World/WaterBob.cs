using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Rocks a floating thing gently: a little up and down, a little tilt. Moves <c>_model</c> only, so the collider a player aims at and the
    /// object itself stay where the scene puts them. It doesn't drift.
    /// </summary>
    public class WaterBob : MonoBehaviour
    {
        [Tooltip("The child that moves. Never the object itself: its collider would move too.")]
        [SerializeField] private Transform _model;
        [Tooltip("Metres up and down.")]
        [SerializeField, Min(0f)] private float _height = 0.02f;
        [Tooltip("Degrees of tilt to each side.")]
        [SerializeField, Min(0f)] private float _tilt = 2.5f;
        [Tooltip("Seconds for one rise and fall.")]
        [SerializeField, Min(0.5f)] private float _period = 3.4f;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private float _phase;

        private void Awake()
        {
            if (_model == null || _model == transform)
            {
                enabled = false;
                return;
            }
            _restPosition = _model.localPosition;
            _restRotation = _model.localRotation;
            _phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float t = Time.time * Mathf.PI * 2f / _period + _phase;
            _model.localPosition = _restPosition + transform.InverseTransformDirection(Vector3.up) * (Mathf.Sin(t) * _height);
            // The two tilts run at different speeds, so the rocking doesn't repeat visibly.
            _model.localRotation = _restRotation * Quaternion.Euler(Mathf.Sin(t * 0.83f + 1f) * _tilt, 0f, Mathf.Sin(t * 1.27f) * _tilt);
        }
    }
}
