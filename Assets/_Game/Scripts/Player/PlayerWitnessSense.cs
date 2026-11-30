using Game.AI;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The witness eye's source (spec-pickpocket-core), on the Player root: while sneaking, every
    /// <see cref="PickpocketConfigSO.eyeCheckInterval"/> asks whether any brain would witness a theft by the player right now
    /// (<see cref="EntityBrain.AnyWitnessSees"/> — the theft channel's own rule). Polled by <c>WitnessEyeUI</c>.
    /// </summary>
    public class PlayerWitnessSense : MonoBehaviour
    {
        [SerializeField] private PickpocketConfigSO _config;

        private FactionMember _self;
        private float _timer;

        /// <summary>True while the player sneaks (the eye shows only then).</summary>
        public bool IsSneaking { get; private set; }

        /// <summary>True when, at the last check, some witness had the sneaking player in its theft sight.</summary>
        public bool IsSeen { get; private set; }

        private void Awake() => _self = GetComponent<FactionMember>();

        private void OnDisable()
        {
            IsSneaking = false;
            IsSeen = false;
        }

        private void Update()
        {
            IsSneaking = _self != null && _self.StealthTarget != null && _self.StealthTarget.IsSneaking;
            if (!IsSneaking)
            {
                IsSeen = false;
                _timer = 0f;
                return;
            }
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _config != null ? _config.eyeCheckInterval : 0f;
            IsSeen = EntityBrain.AnyWitnessSees(_self);
        }
    }
}
