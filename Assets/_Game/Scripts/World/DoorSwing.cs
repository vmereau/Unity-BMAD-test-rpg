using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Pure geometry of a door leaf (spec-door-and-seat-walk-up, <c>DoorSwingTests</c>): which way it has to turn to open away
    /// from someone, and where a hand pushes it. Works from the closed pose, so it holds whatever the leaf does now.
    /// </summary>
    public readonly struct DoorSwing
    {
        private readonly Matrix4x4 _parent;
        private readonly Vector3 _position, _scale, _boxCenter, _boxSize;
        private readonly Quaternion _closed;

        /// <param name="parent">Local-to-world of the leaf's parent.</param>
        /// <param name="closed">The leaf's closed local rotation.</param>
        /// <param name="box">The leaf's box collider, in the leaf's frame.</param>
        public DoorSwing(Matrix4x4 parent, Vector3 position, Quaternion closed, Vector3 scale, Bounds box)
        {
            _parent = parent;
            _position = position;
            _closed = closed;
            _scale = scale;
            _boxCenter = box.center;
            _boxSize = box.size;
        }

        private Matrix4x4 Pose(float angle) =>
            _parent * Matrix4x4.TRS(_position, _closed * Quaternion.Euler(0f, angle, 0f), _scale);

        /// <summary>World middle of the leaf turned by <paramref name="angle"/>.</summary>
        public Vector3 MiddleAt(float angle) => Pose(angle).MultiplyPoint3x4(_boxCenter);

        /// <summary>Unit horizontal normal of the closed leaf, on the side <paramref name="point"/> stands on.</summary>
        public Vector3 SideOf(Vector3 point)
        {
            Vector3 across = Vector3.Cross(Vector3.up, WidthAxis(out _)).normalized;
            return Vector3.Dot(across, point - MiddleAt(0f)) < 0f ? -across : across;
        }

        /// <summary>
        /// <paramref name="openAngle"/> with the sign that takes the leaf away from <paramref name="opener"/>. Tried both
        /// ways rather than worked out, so a mirrored door comes out right too.
        /// </summary>
        public float AngleAwayFrom(Vector3 opener, float openAngle)
        {
            Vector3 side = SideOf(opener);
            return Vector3.Dot(MiddleAt(openAngle) - MiddleAt(-openAngle), side) <= 0f ? openAngle : -openAngle;
        }

        /// <summary>
        /// Where someone standing at <paramref name="opener"/> pushes the closed leaf: <paramref name="inset"/> from its free
        /// edge, on the face towards him, at the height of the leaf's middle.
        /// </summary>
        public Vector3 HandPoint(Vector3 opener, float inset)
        {
            Vector3 middle = MiddleAt(0f);
            Vector3 hinge = _parent.MultiplyPoint3x4(_position);
            Vector3 width = WidthAxis(out float metres);
            if (Vector3.Dot(width, middle - hinge) < 0f) width = -width;
            return middle + width * Mathf.Max(0f, metres * 0.5f - inset) + SideOf(opener) * (Thickness() * 0.5f);
        }

        // Unit horizontal direction along the leaf, and its width.
        private Vector3 WidthAxis(out float metres)
        {
            Vector3 axis = Pose(0f).MultiplyVector(DoorNavRules.LeafWidthAxis(_boxSize, out float width));
            metres = width * axis.magnitude;
            return Vector3.ProjectOnPlane(axis, Vector3.up).normalized;
        }

        private float Thickness()
        {
            Vector3 along = DoorNavRules.LeafWidthAxis(_boxSize, out _);
            Vector3 thin = along.x > 0f ? Vector3.forward * _boxSize.z : Vector3.right * _boxSize.x;
            return Pose(0f).MultiplyVector(thin).magnitude;
        }
    }

    /// <summary>
    /// Whoever opens a door for the player with his hands (<c>PlayerDoorOpening</c>); <see cref="DoorSystem"/> asks it before
    /// it swings the leaf itself.
    /// </summary>
    public interface IDoorOpener
    {
        /// <summary>True when it takes care of the door from here; false = open it at once.</summary>
        bool TryOpen(DoorInteractable door);
    }
}
