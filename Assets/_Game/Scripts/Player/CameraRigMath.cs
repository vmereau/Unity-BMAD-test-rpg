using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Pure rules for the third-person camera rig driven by <see cref="CameraController"/>
    /// (CinemachineThirdPersonFollow). Pitch sign: negative = looking up, positive = looking down.
    /// </summary>
    public static class CameraRigMath
    {
        /// <summary>
        /// Arm distance multiplier: 1 at level or looking down, easing linearly to <paramref name="minScale"/>
        /// at full look-up (<paramref name="pitchMin"/>). Looking down needs no change: the orbit raises the camera.
        /// </summary>
        public static float LookUpDistanceScale(float pitch, float pitchMin, float minScale)
        {
            if (pitch >= 0f || pitchMin >= 0f) return 1f;
            return Mathf.Lerp(1f, minScale, Mathf.InverseLerp(0f, pitchMin, pitch));
        }

        /// <summary>Shortest arm the rig may get from the aim blend (a positive aim z would flip the camera).</summary>
        public const float MinArmDistance = 0.5f;

        /// <summary>
        /// Look-up shortening applied to the rig: full at no aim, none at full aim
        /// (the aim arm is already short — compounding would put the camera inside the head).
        /// </summary>
        public static float RigDistanceScale(float pitch, float pitchMin, float minScale, float aimBlend)
            => Mathf.Lerp(LookUpDistanceScale(pitch, pitchMin, minScale), 1f, Mathf.Clamp01(aimBlend));

        /// <summary>Lowest (most upward) pitch allowed: limited to <paramref name="swimPitchMin"/> while swimming.</summary>
        public static float EffectivePitchMin(float pitchMin, bool swimming, float swimPitchMin)
            => swimming ? Mathf.Max(pitchMin, swimPitchMin) : pitchMin;

        /// <summary>
        /// One frame of the eased pitch limit: the floor moves towards <paramref name="targetFloor"/> by at most
        /// <paramref name="maxStep"/> degrees, and the pitch is pushed up to stay at or above it (eased, never snapped).
        /// </summary>
        public static void StepPitchFloor(ref float floor, ref float pitch, float targetFloor, float maxStep)
        {
            floor = Mathf.MoveTowards(floor, targetFloor, maxStep);
            if (pitch < floor) pitch = floor;
        }

        /// <summary>
        /// New zoom target after one frame of mouse wheel: wheel forward (positive) brings the camera closer.
        /// The wheel value is clamped to one notch per frame, so ±1 and ±120 per notch give the same step.
        /// </summary>
        public static float StepZoomTarget(float target, float wheelY, float step, float min, float max)
        {
            float notches = Mathf.Clamp(wheelY, -1f, 1f);
            return Mathf.Clamp(target - notches * step, min, max);
        }

        /// <summary>
        /// Frame-rate independent exponential ease of the arm towards the zoom target; never overshoots,
        /// snaps once within 1 mm.
        /// </summary>
        public static float EaseZoom(float current, float target, float speed, float deltaTime)
        {
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-Mathf.Max(0f, speed) * Mathf.Max(0f, deltaTime)));
            return Mathf.Abs(next - target) < 0.001f ? target : next;
        }

        /// <summary>
        /// Highest shoulder height (ShoulderOffset.y) the ceiling allows: the clearance above the camera target
        /// minus the headroom kept above the hand for the downward-look orbit, clamped between
        /// <paramref name="minHeight"/> and <paramref name="defaultHeight"/>. No ceiling (infinite or NaN
        /// clearance) = the default height. Never above the default: this only lowers the rig.
        /// </summary>
        public static float CeilingShoulderCap(float clearance, float headroom, float minHeight, float defaultHeight)
        {
            float max = Mathf.Max(minHeight, defaultHeight);
            if (float.IsNaN(clearance) || float.IsInfinity(clearance)) return max;
            return Mathf.Clamp(clearance - headroom, minHeight, max);
        }

        /// <summary>
        /// Height of the camera pivot (CameraTarget) over the player's feet under a low roof: <paramref name="roofRoom"/> is how
        /// high a sphere of the camera's size can rise there (infinite = no roof). Never above <paramref name="defaultHeight"/>,
        /// never under <paramref name="minHeight"/>.
        /// </summary>
        public static float PivotHeight(float roofRoom, float minHeight, float defaultHeight)
        {
            if (float.IsNaN(roofRoom) || float.IsInfinity(roofRoom)) return defaultHeight;
            return Mathf.Clamp(roofRoom, Mathf.Min(minHeight, defaultHeight), defaultHeight);
        }

        /// <summary>
        /// <see cref="EaseZoom"/> with one speed going down (<paramref name="lowerSpeed"/>) and another going
        /// up (<paramref name="raiseSpeed"/>): a low ceiling is answered fast, its end slowly (no pop under a lintel).
        /// </summary>
        public static float EaseAsymmetric(float current, float target, float lowerSpeed, float raiseSpeed, float deltaTime)
            => EaseZoom(current, target, target < current ? lowerSpeed : raiseSpeed, deltaTime);

        /// <summary>
        /// How much to widen the lens (0..1) when the obstacles hold the arm shorter than asked:
        /// 0 while the achieved arm is at least min(<paramref name="startArm"/>, requested), 1 at
        /// <paramref name="fullArm"/> or shorter. When the requested arm is already at or under the full arm
        /// (a close zoom looking up), any forced shortening is full width.
        /// </summary>
        public static float TightSpaceWeight(float achievedArm, float requestedArm, float startArm, float fullArm)
        {
            float start = Mathf.Min(startArm, requestedArm);
            if (achievedArm >= start) return 0f;
            if (start <= fullArm) return 1f;
            return Mathf.InverseLerp(start, fullArm, achievedArm);
        }

        /// <summary>
        /// Player model hide with hysteresis: hidden once the camera comes nearer than
        /// <paramref name="hideDistance"/> to the head, shown again only beyond <paramref name="showDistance"/>.
        /// </summary>
        public static bool NextBodyHidden(bool hidden, float cameraToHead, float hideDistance, float showDistance)
            => hidden ? cameraToHead <= Mathf.Max(hideDistance, showDistance) : cameraToHead < hideDistance;

        /// <summary>
        /// Blends the resting rig towards the bow aim offset. <paramref name="aimOffset"/> uses the
        /// follow-offset convention: x, y = shoulder offset, -z = arm distance.
        /// </summary>
        public static void BlendRig(Vector3 baseShoulder, float baseDistance, Vector3 aimOffset, float blend,
            out Vector3 shoulder, out float distance)
        {
            blend = Mathf.Clamp01(blend);
            shoulder = new Vector3(
                Mathf.Lerp(baseShoulder.x, aimOffset.x, blend),
                Mathf.Lerp(baseShoulder.y, aimOffset.y, blend),
                baseShoulder.z);
            distance = Mathf.Max(MinArmDistance, Mathf.Lerp(baseDistance, -aimOffset.z, blend));
        }
    }
}
