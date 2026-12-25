using UnityEngine;

namespace Game.Inventory
{
    /// <summary>Local position + rotation of a weapon visual child (Drawn / Sheathed) relative to its socket.</summary>
    [System.Serializable]
    public struct WeaponPose
    {
        public Vector3 localPosition;
        public Vector3 localEulerAngles;

        public void ApplyTo(Transform t)
        {
            t.localPosition = localPosition;
            t.localRotation = Quaternion.Euler(localEulerAngles);
        }

        /// <summary><paramref name="adjustment"/> applied in the axes of <paramref name="basePose"/>, as a child transform would be.</summary>
        public static WeaponPose Combine(WeaponPose basePose, WeaponPose adjustment)
        {
            Quaternion rotation = Quaternion.Euler(basePose.localEulerAngles);
            return new WeaponPose
            {
                localPosition = basePose.localPosition + rotation * adjustment.localPosition,
                localEulerAngles = (rotation * Quaternion.Euler(adjustment.localEulerAngles)).eulerAngles,
            };
        }

        public static WeaponPose From(Transform t) => new()
        {
            localPosition = t.localPosition,
            localEulerAngles = t.localEulerAngles,
        };
    }
}
