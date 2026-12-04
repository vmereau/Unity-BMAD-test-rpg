using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Payload of <c>OnHitEffectRequested</c>: which effect, where, its spray direction (the prefab's +Z) and, for flesh
    /// effects, the victim's blood (null = the set's default). Built by <see cref="HitEffectRaiser"/>.
    /// </summary>
    public readonly struct HitEffectRequest
    {
        public readonly HitEffectKind Kind;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly BloodSO Blood;

        public HitEffectRequest(HitEffectKind kind, Vector3 position, Vector3 direction, BloodSO blood)
        {
            Kind = kind;
            Position = position;
            Direction = direction;
            Blood = blood;
        }
    }
}
