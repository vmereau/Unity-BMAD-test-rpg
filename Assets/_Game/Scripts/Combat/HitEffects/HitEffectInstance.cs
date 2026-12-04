using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Root of a pooled hit effect prefab (spec-combat-hit-effects). Holds its particle systems (none plays on awake);
    /// <see cref="Play"/> moves it to the hit, turns its +Z to the spray direction, tints the systems listed in
    /// <c>_tinted</c> (blood droplets / mist; dust and sparks keep their colour) and restarts every system.
    /// Owned by <c>HitEffectPlayer</c>, which reuses it once <see cref="IsPlaying"/> is false.
    /// </summary>
    public class HitEffectInstance : MonoBehaviour
    {
        [Tooltip("Every particle system of the effect.")]
        [SerializeField] private ParticleSystem[] _systems;
        [Tooltip("Systems whose start colour is multiplied by the request tint (victim blood).")]
        [SerializeField] private ParticleSystem[] _tinted;

        private ParticleSystem.MinMaxGradient[] _baseColors;

        /// <summary>Time the effect was last started (unscaled), for oldest-first reuse.</summary>
        public float StartedAt { get; private set; } = float.NegativeInfinity;

        public bool IsPlaying
        {
            get
            {
                if (_systems == null) return false;
                foreach (ParticleSystem system in _systems)
                    if (system != null && system.IsAlive(false)) return true;
                return false;
            }
        }

        private void Awake()
        {
            int count = _tinted != null ? _tinted.Length : 0;
            _baseColors = new ParticleSystem.MinMaxGradient[count];
            for (int i = 0; i < count; i++)
                if (_tinted[i] != null) _baseColors[i] = _tinted[i].main.startColor;
        }

        public void Play(Vector3 position, Vector3 direction, Color tint)
        {
            Quaternion rotation = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            transform.SetPositionAndRotation(position, rotation);
            ApplyTint(tint);
            if (_systems == null) return;
            foreach (ParticleSystem system in _systems)
            {
                if (system == null) continue;
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                system.Play(false);
            }
            StartedAt = Time.unscaledTime;
        }

        private void ApplyTint(Color tint)
        {
            if (_tinted == null || _baseColors == null) return;
            for (int i = 0; i < _tinted.Length && i < _baseColors.Length; i++)
            {
                if (_tinted[i] == null) continue;
                ParticleSystem.MainModule main = _tinted[i].main;
                main.startColor = Multiply(_baseColors[i], tint);
            }
        }

        // Authored colours are light (white / grey) so the tint sets the hue; only Color / TwoColors modes are tinted.
        private static ParticleSystem.MinMaxGradient Multiply(ParticleSystem.MinMaxGradient gradient, Color tint) =>
            gradient.mode switch
            {
                ParticleSystemGradientMode.Color => new ParticleSystem.MinMaxGradient(gradient.color * tint),
                ParticleSystemGradientMode.TwoColors =>
                    new ParticleSystem.MinMaxGradient(gradient.colorMin * tint, gradient.colorMax * tint),
                _ => gradient,
            };
    }
}
