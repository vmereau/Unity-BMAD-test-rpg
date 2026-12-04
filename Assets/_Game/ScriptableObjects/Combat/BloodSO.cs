using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// What a body bleeds (spec-combat-hit-effects): the tint of its flesh hit effects. Assets <c>Data/VFX/Blood_*.asset</c>,
    /// referenced by <c>EntityHealth</c> / <c>PlayerHealth</c> (<see cref="IBloodSource"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combat/Blood", fileName = "Blood_")]
    public class BloodSO : ScriptableObject
    {
        [Tooltip("Multiplies the droplet / mist colours of flesh hit effects. Keep it dark and muted (ART_DIRECTION: dried blood).")]
        public Color color = new(0.478f, 0.165f, 0.133f, 1f);
    }
}
