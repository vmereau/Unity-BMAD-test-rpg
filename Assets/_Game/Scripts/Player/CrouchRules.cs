using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Pure rules of the crouched body (<see cref="PlayerCrouchBody"/>, spec-wolf-den-interior): how tall the player's
    /// CharacterController is, and what happens under a roof too low to stand up.
    /// </summary>
    public static class CrouchRules
    {
        public enum Step { Keep, Shrink, Grow, CrouchAgain }

        /// <summary>
        /// One frame: sneaking makes the body short; it grows back once nobody sneaks and there is room. With no room the
        /// body stays short, and the player sneaks again as soon as he may (a stagger, a knockdown or a talk is over).
        /// </summary>
        public static Step Next(bool isShort, bool isSneaking, bool hasHeadroom, bool canSneak)
        {
            if (isSneaking) return isShort ? Step.Keep : Step.Shrink;
            if (!isShort) return Step.Keep;
            if (hasHeadroom) return Step.Grow;
            return canSneak ? Step.CrouchAgain : Step.Keep;
        }

        /// <summary>Centre height that keeps the feet where they were with another capsule height.</summary>
        public static float CentreY(float standingCentreY, float standingHeight, float height) =>
            standingCentreY - (standingHeight - height) * 0.5f;

        /// <summary>A crouched height the capsule can really have: at least its two half spheres, at most standing.</summary>
        public static float ClampHeight(float height, float radius, float standingHeight) =>
            Mathf.Clamp(height, Mathf.Min(radius * 2f, standingHeight), standingHeight);
    }
}
