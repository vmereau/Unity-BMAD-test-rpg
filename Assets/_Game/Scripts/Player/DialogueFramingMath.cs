using UnityEngine;

namespace Game.Player
{
    /// <summary>Where the dialogue camera stands, in the order the framings are tried.</summary>
    public enum DialogueFraming { None, RightShoulder, LeftShoulder, Close }

    /// <summary>
    /// Pure rules of the dialogue framing used by <see cref="DialogueCamera"/>: camera places around the player, the
    /// rotation that puts the NPC's face at a chosen point of the screen, the lens by distance and the pick order.
    /// </summary>
    public static class DialogueFramingMath
    {
        private const float MIN_SEPARATION = 0.01f;

        /// <summary>The framings in the order they are tried: the first that fits is used.</summary>
        public static readonly DialogueFraming[] PickOrder =
            { DialogueFraming.RightShoulder, DialogueFraming.LeftShoulder, DialogueFraming.Close };

        /// <summary>
        /// Counts how long the framing in use has been blocked. True once it stayed blocked for <paramref name="limit"/>
        /// seconds: another one must be picked. A view that clears starts the count over.
        /// </summary>
        public static bool TickBlocked(ref float blockedTime, bool valid, float deltaTime, float limit)
        {
            blockedTime = valid ? 0f : blockedTime + deltaTime;
            return !valid && blockedTime >= limit;
        }

        /// <summary>A framing fits when what walls left of its length is enough and the camera sees the face.</summary>
        public static bool IsValid(float achieved, float minimum, bool faceVisible) => faceVisible && achieved >= minimum;

        /// <summary>Horizontal direction and distance from the player to the face; false when one stands on the other.</summary>
        public static bool TryFlatDirection(Vector3 pivot, Vector3 face, out Vector3 direction, out float gap)
        {
            direction = face - pivot;
            direction.y = 0f;
            gap = direction.magnitude;
            if (gap < MIN_SEPARATION) return false;
            direction /= gap;
            return true;
        }

        /// <summary>Camera place over the player's shoulder; <paramref name="sideSign"/> +1 = right, -1 = left.</summary>
        public static Vector3 ShoulderPosition(Vector3 pivot, Vector3 direction, float sideSign, float side, float back, float raise)
            => pivot + Vector3.Cross(Vector3.up, direction) * (sideSign * side) - direction * back + Vector3.up * raise;

        /// <summary>
        /// Camera place between the two, <paramref name="closeDistance"/> from the face but never nearer the player than
        /// <paramref name="minFromPlayer"/>.
        /// </summary>
        public static Vector3 ClosePosition(Vector3 pivot, Vector3 direction, float gap, float closeDistance,
            float minFromPlayer, float raise)
            => pivot + direction * Mathf.Max(minFromPlayer, gap - closeDistance) + Vector3.up * raise;

        /// <summary>
        /// Vertical FOV that shows <paramref name="visibleHeight"/> metres at <paramref name="distance"/>, clamped: the face
        /// keeps its size on screen, so a farther speaker gets a narrower lens.
        /// </summary>
        public static float FieldOfView(float distance, float visibleHeight, float min, float max)
            => Mathf.Clamp(2f * Mathf.Atan2(visibleHeight * 0.5f, Mathf.Max(distance, MIN_SEPARATION)) * Mathf.Rad2Deg, min, max);

        /// <summary>Horizontal face place per framing: mirrored over the left shoulder, centred for the close shot.</summary>
        public static float FaceScreenX(DialogueFraming framing, float rightShoulderX)
        {
            switch (framing)
            {
                case DialogueFraming.RightShoulder: return rightShoulderX;
                case DialogueFraming.LeftShoulder: return 1f - rightShoulderX;
                default: return 0.5f;
            }
        }

        /// <summary>
        /// Level (no roll) camera rotation that shows <paramref name="face"/> at the screen point
        /// (<paramref name="screenX"/> from the left, <paramref name="screenFromTop"/> from the top, both 0..1).
        /// </summary>
        public static Quaternion AimRotation(Vector3 camera, Vector3 face, float screenX, float screenFromTop,
            float verticalFov, float aspect)
        {
            Vector3 toFace = face - camera;
            if (toFace.sqrMagnitude < MIN_SEPARATION * MIN_SEPARATION) return Quaternion.identity;
            toFace.Normalize();

            // The face as a direction in camera space, then the pitch and yaw that turn it onto the world direction.
            float halfHeight = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            Vector3 local = new Vector3((2f * screenX - 1f) * halfHeight * aspect, (1f - 2f * screenFromTop) * halfHeight, 1f).normalized;
            float reach = Mathf.Sqrt(local.y * local.y + local.z * local.z);
            float pitch = Mathf.Acos(Mathf.Clamp(toFace.y / reach, -1f, 1f)) - Mathf.Atan2(local.z, local.y);
            float forward = local.y * Mathf.Sin(pitch) + local.z * Mathf.Cos(pitch);
            float yaw = Mathf.Atan2(toFace.x, toFace.z) - Mathf.Atan2(local.x, forward);
            return Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f);
        }

        /// <summary>Yaw (degrees) that looks from <paramref name="from"/> to <paramref name="to"/>; <paramref name="fallback"/> when one is above the other.</summary>
        public static float YawTo(Vector3 from, Vector3 to, float fallback)
        {
            float x = to.x - from.x;
            float z = to.z - from.z;
            return x * x + z * z < MIN_SEPARATION * MIN_SEPARATION ? fallback : Mathf.Atan2(x, z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Eases a yaw along the shorter way round, starting and ending softly (an ease that starts at full speed jolts the
        /// picture). <paramref name="velocity"/> is kept between calls; reset it when a new turn starts.
        /// </summary>
        public static float EaseYaw(float current, float target, ref float velocity, float smoothTime, float deltaTime)
            => deltaTime <= 0f ? current : Mathf.SmoothDampAngle(current, target, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
    }
}
