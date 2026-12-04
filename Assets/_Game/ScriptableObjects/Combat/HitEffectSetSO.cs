using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The combat hit effects (spec-combat-hit-effects): one pooled prefab per <see cref="HitEffectKind"/>, pool size, cull
    /// distance and the default blood. Asset <c>Data/VFX/HitEffectSet.asset</c>, read by <c>HitEffectPlayer</c>. Prefabs are
    /// built by <c>Tools/VFX/Build Hit Effects</c> (<c>HitEffectPrefabBuilder</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combat/Hit Effect Set", fileName = "HitEffectSet")]
    public class HitEffectSetSO : ScriptableObject
    {
        [Header("Flesh (tinted by the victim's blood)")]
        [Tooltip("Fists and other blunt blows: dull puff, a few drops.")]
        public HitEffectInstance bluntFlesh;
        [Tooltip("Blades: droplet fan thrown along the blade's travel.")]
        public HitEffectInstance slashFlesh;
        [Tooltip("Arrows, bites: small jet back toward the attacker.")]
        public HitEffectInstance pierceFlesh;

        [Header("Blocks")]
        [Tooltip("Block with a weapon or shield.")]
        public HitEffectInstance sparks;
        [Tooltip("Perfect block with a weapon or shield: more, brighter, larger sparks.")]
        public HitEffectInstance perfectSparks;
        [Tooltip("Block or parry with nothing metal in hand (fists, creatures): dull thud puff.")]
        public HitEffectInstance thud;

        [Header("Pool")]
        [Tooltip("Instances per effect, made at start. When all are playing, the one started first is restarted.")]
        [Range(1, 32)] public int poolSizePerEffect = 6;
        [Tooltip("Requests farther than this from the main camera are dropped, metres.")]
        [Min(1f)] public float cullDistance = 40f;

        [Header("Blood")]
        [Tooltip("Tint of flesh effects on a body with no BloodSO.")]
        public Color defaultBloodColor = new(0.478f, 0.165f, 0.133f, 1f);

        /// <summary>Prefab of <paramref name="kind"/>; null for None or an unassigned slot.</summary>
        public HitEffectInstance PrefabFor(HitEffectKind kind) => kind switch
        {
            HitEffectKind.BluntFlesh => bluntFlesh,
            HitEffectKind.SlashFlesh => slashFlesh,
            HitEffectKind.PierceFlesh => pierceFlesh,
            HitEffectKind.Sparks => sparks,
            HitEffectKind.PerfectSparks => perfectSparks,
            HitEffectKind.Thud => thud,
            _ => null,
        };
    }
}
