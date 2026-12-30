using Game.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// Bridges a door's doorway for NPCs (spec-npc-door-traversal). The bake leaves the doorway cut (a Not Walkable
    /// <c>NavMeshModifierVolume</c> over the closed leaf, <c>Door Base/NavCut</c>); in <c>Start</c> this builds a
    /// bidirectional <see cref="NavMeshLink"/> across the leaf's middle, its ends found on the NavMesh along the
    /// crossing axis. The link's area follows the lock (<see cref="DoorNavRules.LinkArea"/>): <c>Door</c> when unlocked,
    /// the key's area when locked, so only key holders path through. <c>NpcDoorUser</c> crosses it.
    /// </summary>
    [RequireComponent(typeof(DoorInteractable))]
    public class DoorNavLink : MonoBehaviour
    {
        private const string TAG = "[DoorNav]";
        private const float SAMPLE_RADIUS = 0.25f;     // how far a probe point may be from the NavMesh
        private const float MAX_FLOOR_STEP = 0.5f;     // an end higher / lower than this off the leaf's foot is refused
        private const float EDGE_INSET = 0.05f;        // an end is moved this far in: right on the edge, a link may not connect

        [Tooltip("Distance from the leaf where the search for each end starts, and where it gives up (m).")]
        [SerializeField] private float _minReach = 0.45f;
        [SerializeField] private float _maxReach = 1.6f;
        [Tooltip("Path cost of a crossing, like this many metres of extra walking, so NPCs don't cut through houses.")]
        [SerializeField] private float _crossingCost = 10f;
        [Tooltip("Optional authored ends, for a doorway the probe can't solve: each replaces the probe on the side of the " +
                 "leaf it stands on (e.g. the hidden door's deck end, past the nets).")]
        [SerializeField] private Transform[] _authoredEnds;
        [Tooltip("Optional points walked between the ends, in order of distance from the end the NPC starts at " +
                 "(e.g. just outside the hidden door, behind the nets).")]
        [SerializeField] private Transform[] _via;

        private DoorInteractable _door;
        private Lockable _lockable;
        private NavMeshLink _link;
        private Vector3 _leafCenter;

        public DoorInteractable Door => _door;
        public int ViaCount => _via != null ? _via.Length : 0;

        /// <summary>World position of via point <paramref name="index"/> (null entries return false).</summary>
        public bool TryGetVia(int index, out Vector3 position)
        {
            Transform via = _via != null && index >= 0 && index < _via.Length ? _via[index] : null;
            position = via != null ? via.position : Vector3.zero;
            return via != null;
        }

        /// <summary>World point in the middle of the closed leaf, at its foot.</summary>
        public Vector3 LeafCenter => _leafCenter;

        private void Awake()
        {
            _door = GetComponent<DoorInteractable>();
            _lockable = GetComponent<Lockable>();
        }

        private void OnEnable()
        {
            if (_lockable != null) _lockable.LockChanged += HandleLockChanged;
            if (_link != null) RefreshArea();
        }

        private void OnDisable()
        {
            if (_lockable != null) _lockable.LockChanged -= HandleLockChanged;
        }

        private void Start() => BuildLink();

        private void BuildLink()
        {
            if (!TryGetLeaf(out Vector3 center, out Vector3 widthDir, out float width))
            {
                GameLog.Warn(TAG, $"{name}: no leaf collider under Visual — no NavMesh link, NPCs can't pass");
                return;
            }
            _leafCenter = center;
            Vector3 across = Vector3.Cross(Vector3.up, widthDir).normalized;

            if (!TryAuthoredEnd(center, across, out Vector3 a) && !TryFindEnd(center, across, out a)
                || !TryAuthoredEnd(center, -across, out Vector3 b) && !TryFindEnd(center, -across, out b))
            {
                GameLog.Warn(TAG, $"{name}: no NavMesh on both sides of the doorway — no link, NPCs can't pass");
                return;
            }

            var holder = new GameObject("NavLink");
            holder.transform.SetParent(transform, false);
            holder.transform.SetPositionAndRotation(center, Quaternion.LookRotation(across, Vector3.up));
            Quaternion toLocal = Quaternion.Inverse(holder.transform.rotation);

            _link = holder.AddComponent<NavMeshLink>();
            _link.agentTypeID = 0; // Humanoid, the project's only agent type
            _link.bidirectional = true;
            _link.autoUpdate = false;
            float agentDiameter = 2f * NavMesh.GetSettingsByID(_link.agentTypeID).agentRadius;
            _link.width = Mathf.Max(0f, width - agentDiameter);
            _link.costModifier = _crossingCost;
            _link.startPoint = toLocal * (a - center);
            _link.endPoint = toLocal * (b - center);
            RefreshArea();
        }

        // The leaf in its closed pose: the Visual's box collider placed with the door's authored closed rotation, so a door
        // authored or restored open still gets its doorway's link.
        private bool TryGetLeaf(out Vector3 center, out Vector3 widthDir, out float width)
        {
            center = transform.position;
            widthDir = transform.right;
            width = 1f;
            Transform visual = _door != null ? _door.Visual : null;
            if (visual == null || !visual.TryGetComponent(out BoxCollider box))
            {
                if (visual == null) GameLog.Warn(TAG, $"{name}: no Visual child");
                return false;
            }
            Transform parent = visual.parent;
            Matrix4x4 closed = (parent != null ? parent.localToWorldMatrix : Matrix4x4.identity)
                               * Matrix4x4.TRS(visual.localPosition, _door.ClosedVisualRotation, visual.localScale);
            Vector3 localAxis = DoorNavRules.LeafWidthAxis(box.size, out float localWidth);
            Vector3 worldAxis = closed.MultiplyVector(localAxis);
            width = localWidth * worldAxis.magnitude;
            widthDir = Vector3.ProjectOnPlane(worldAxis, Vector3.up).normalized;
            Vector3 mid = closed.MultiplyPoint3x4(box.center);
            center = new Vector3(mid.x, transform.position.y, mid.z);
            return widthDir.sqrMagnitude > 0.5f;
        }

        private bool TryAuthoredEnd(Vector3 center, Vector3 dir, out Vector3 end)
        {
            end = center;
            if (_authoredEnds == null) return false;
            foreach (Transform t in _authoredEnds)
            {
                if (t == null || Vector3.Dot(t.position - center, dir) <= 0f) continue;
                end = t.position;
                return true;
            }
            return false;
        }

        private bool TryFindEnd(Vector3 center, Vector3 dir, out Vector3 end)
        {
            for (float d = _minReach; d <= _maxReach; d += 0.1f)
            {
                Vector3 probe = center + dir * d;
                if (NavMesh.SamplePosition(probe, out NavMeshHit hit, SAMPLE_RADIUS, NavMesh.AllAreas)
                    && Mathf.Abs(hit.position.y - center.y) <= MAX_FLOOR_STEP)
                {
                    end = NavMesh.SamplePosition(hit.position + dir * EDGE_INSET, out NavMeshHit inner, EDGE_INSET, NavMesh.AllAreas)
                        ? inner.position
                        : hit.position;
                    return true;
                }
            }
            end = center;
            return false;
        }

        private void HandleLockChanged(bool locked) => RefreshArea();

        /// <summary>
        /// Sets the link's area from the lock. Skipped while an NPC holds the door: changing the area rebuilds the link
        /// under the agent crossing it, and the door is relocked on the way out anyway. The door calls it again when the
        /// last NPC is through.
        /// </summary>
        public void RefreshArea()
        {
            if (_link == null || (_door != null && _door.IsHeldByNpc)) return;
            bool locked = _lockable != null && _lockable.IsLocked;
            int keyArea = locked && _lockable.KeyItem != null ? DoorNavAreas.AreaForKey(_lockable.KeyItem) : -1;
            _link.area = DoorNavRules.LinkArea(locked, keyArea, DoorNavAreas.DoorArea, DoorNavAreas.LockedArea);
        }

        /// <summary>True when this link component belongs to a door (lookup from an agent's current link).</summary>
        public static bool TryGetFromLink(Object owner, out DoorNavLink doorLink)
        {
            doorLink = null;
            if (owner is NavMeshLink link && link != null) doorLink = link.GetComponentInParent<DoorNavLink>();
            return doorLink != null;
        }
    }
}
