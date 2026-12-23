using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Flames or chimney smoke that burn while the fire's own light does. The light already follows the world clock
    /// (<see cref="ClockNightLight"/>, <see cref="ClockHearth"/>), so this only reads it: one place holds a fire's hours.
    /// Out beyond the cull distance. Checked a few times a second, not every frame.
    /// </summary>
    public class FireEffect : MonoBehaviour
    {
        private const float CHECK_INTERVAL = 0.4f;

        [Tooltip("The fire's light. None: it burns all day and night.")]
        [SerializeField] private Light _light;
        [Tooltip("Burns only while the light is stronger than this: between a hearth's ember and fire intensity, so a banked hearth shows no flame.")]
        [SerializeField, Min(0f)] private float _minIntensity;
        [Tooltip("Metres from the camera beyond which nothing is simulated or drawn.")]
        [SerializeField, Min(1f)] private float _cullDistance = 60f;
        [SerializeField] private ParticleSystem[] _particles;

        private readonly List<ParticleSystem> _live = new List<ParticleSystem>();
        private Camera _view;
        private float _nextCheck;
        private bool _burning;

        /// <summary>Whether the effect shows: the light is on, above its threshold, and the camera is near enough.</summary>
        public static bool ShouldBurn(bool lit, float intensity, float minIntensity, float sqrDistance, float cullDistance) =>
            lit && intensity > minIntensity && sqrDistance <= cullDistance * cullDistance;

        private void Awake()
        {
            if (_particles != null)
                foreach (ParticleSystem system in _particles)
                    if (system != null) _live.Add(system);
            _burning = true;
            Set(false);
            _nextCheck = Time.time + Random.value * CHECK_INTERVAL; // so a camp full of fires doesn't check on the same frame
        }

        private void OnDisable() => Set(false);

        private void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + CHECK_INTERVAL;
            if (_view == null) _view = Camera.main; // the camera lives in Core, so it can load after this
            if (_view == null) return;

            bool lit = _light == null || (_light.enabled && _light.gameObject.activeInHierarchy);
            float intensity = _light == null ? float.MaxValue : _light.intensity;
            float sqrDistance = (_view.transform.position - transform.position).sqrMagnitude;
            Set(ShouldBurn(lit, intensity, _minIntensity, sqrDistance, _cullDistance));
        }

        private void Set(bool burning)
        {
            if (_burning == burning) return;
            _burning = burning;
            foreach (ParticleSystem system in _live)
            {
                if (burning) system.Play(false);
                else system.Stop(false, ParticleSystemStopBehavior.StopEmitting); // what is in the air burns out
            }
        }
    }
}
