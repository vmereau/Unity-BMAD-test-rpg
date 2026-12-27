using Game.Core;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// The solid collider of a small animal, on while it lives (spec-giant-rat-monster). It stands taller than the animal, so a charge can't slide under
    /// the player and lift them out of reach; over a corpse the same collider would be an unseen wall, so zero health turns it off
    /// (a kill, or a corpse put back by a load) and a respawn turns it on again.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LivingBodyBlocker : MonoBehaviour
    {
        private const string TAG = "[AI]";

        private Collider _collider;
        private EntityHealth _health;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _health = GetComponentInParent<EntityHealth>(true);
            if (_health == null) GameLog.Warn(TAG, $"{name}: no EntityHealth above it — the blocker stays on after death");
        }

        private void OnEnable()
        {
            if (_health != null) _health.HealthChanged += OnHealthChanged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(float current, float max) => _collider.enabled = current > 0f;
    }
}
