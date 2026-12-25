using System.Collections;
using System.Collections.Generic;
using Game.AI;
using Game.Core;
using Game.Inventory;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// Lets an NPC use doors (spec-npc-door-traversal). On <c>NPC_base Variant</c>. Its agent's area mask gets the
    /// <c>Door</c> area plus the area of every door key it carries (checked every <see cref="KEY_POLL"/> s, so a looted
    /// key re-gates it), so pathing goes through unlocked doors and through locked doors it has the key for, and a
    /// locked door it can't open is a wall. Off-mesh links are crossed here (<c>autoTraverseOffMeshLink</c> off): on a
    /// <see cref="DoorNavLink"/> it unlocks with the key, opens, walks through, and the door restores itself (closes,
    /// relocks) once the doorway is clear. The brain stays the only planner; this only drives the crossing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcDoorUser : MonoBehaviour
    {
        private const string TAG = "[NpcDoor]";
        private const float KEY_POLL = 1f;
        private const float DOORWAY_RADIUS = 1.0f;   // someone this close to the leaf's middle keeps the door open
        private const float RESTORE_MAX_WAIT = 5f;   // then it closes anyway
        private const float TURN_SPEED = 720f;       // deg/s while crossing
        private const float MIN_CROSS_SPEED = 0.5f;  // m/s, should the agent's speed be set to 0 mid-crossing
        private const float RELOCK_CLEAR_RADIUS = 6f; // the player this close keeps a passed door unlocked (never locked in)

        private static readonly List<NpcDoorUser> _active = new List<NpcDoorUser>();

        private NavMeshAgent _agent;
        private EntityHealth _health;
        private NpcLadderUser _ladders; // optional: crosses the ladder links, and says whether to path over them
        private InventorySystem _inventory;
        private int _baseMask;
        private float _nextKeyPoll;
        private Coroutine _crossRoutine;
        private DoorInteractable _crossingDoor;   // set while this NPC holds a door passage
        private readonly List<Vector3> _waypoints = new List<Vector3>(4);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _active.Clear();

        public bool IsCrossing => _crossRoutine != null;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _inventory = GetComponent<InventorySystem>();
            _health = GetComponent<EntityHealth>();
            _ladders = GetComponent<NpcLadderUser>();
            // The prefab mask leaves every door area out (monsters never use doors); start from it without them.
            // Missing area names (DoorNavAreas logs the error) leave the mask untouched rather than strip Walkable.
            int first = DoorNavAreas.FirstArea;
            _baseMask = first >= 0 ? DoorNavRules.WithoutDoorAreas(_agent.areaMask, first, DoorNavAreas.AREA_COUNT) : _agent.areaMask;
            if (Ladder.NavArea >= 0) _baseMask &= ~(1 << Ladder.NavArea);
            _agent.autoTraverseOffMeshLink = false;
        }

        private void OnEnable()
        {
            _active.Add(this);
            _nextKeyPoll = 0f; // first poll in the first Update, after every door link registered its key
        }

        private void OnDisable()
        {
            _active.Remove(this);
            if (_crossRoutine != null)
            {
                StopCoroutine(_crossRoutine);
                _crossRoutine = null;
                AbortCrossing();
            }
        }

        private void Update()
        {
            if (Time.time >= _nextKeyPoll)
            {
                _nextKeyPoll = Time.time + KEY_POLL;
                RefreshMask();
            }

            if (_crossRoutine != null || !_agent.isActiveAndEnabled || !_agent.isOnOffMeshLink || !IsConscious()) return;
            OffMeshLinkData data = _agent.currentOffMeshLinkData;
            if (_ladders != null && (_ladders.IsOnLadder || Ladder.TryGetFromLink(data.owner, out _))) return; // NpcLadderUser climbs it
            _crossRoutine = StartCoroutine(CrossCoroutine(data));
        }

        /// <summary>Sets the areas the agent may path through now (door keys, ladders).</summary>
        public void RefreshMask()
        {
            int mask = DoorNavRules.With(_baseMask, DoorNavAreas.DoorArea);
            if (_ladders != null && _ladders.WantsLadders) mask = DoorNavRules.With(mask, Ladder.NavArea);
            if (_inventory != null)
            {
                for (int i = 0; i < DoorNavAreas.KeyCount; i++)
                    if (_inventory.CountOf(DoorNavAreas.KeyAt(i)) > 0) mask = DoorNavRules.With(mask, DoorNavAreas.KeyAreaAt(i));
            }
            if (_agent.areaMask != mask) _agent.areaMask = mask;
        }

        private bool HoldsKey(Lockable lockable) =>
            lockable != null && lockable.KeyItem != null && _inventory != null && _inventory.CountOf(lockable.KeyItem) > 0;

        private IEnumerator CrossCoroutine(OffMeshLinkData data)
        {
            Vector3 end = data.endPos; // already the far end for the direction the agent travels
            _waypoints.Clear();

            if (DoorNavLink.TryGetFromLink(data.owner, out DoorNavLink doorLink) && doorLink.Door != null)
            {
                AddViaPoints(doorLink, data.startPos);
                DoorInteractable door = doorLink.Door;
                Lockable lockable = door.Lockable;
                bool locked = lockable != null && lockable.IsLocked;
                if (!DoorNavRules.CanPass(locked, HoldsKey(lockable)))
                {
                    // The mask was stale (a key just taken): step back off the link and let the brain re-plan.
                    GameLog.Info(TAG, $"{name}: no key for {door.name} — turning back");
                    RefreshMask();
                    WarpKeepingDestination(data.startPos);
                    _crossRoutine = null;
                    yield break;
                }

                _crossingDoor = door;
                door.BeginNpcPassage();
                if (locked) lockable.Unlock();
                if (!door.IsOpen) door.ToggleOpen(transform.position);
                // Wait for the leaf to finish swinging (also when another NPC just opened it).
                while (door.IsRotating)
                {
                    if (!StillOnLink()) { AbortCrossing(); _crossRoutine = null; yield break; }
                    FaceTowards(_waypoints.Count > 0 ? _waypoints[0] : end);
                    yield return null;
                }
            }

            _waypoints.Add(end);
            for (int i = 0; i < _waypoints.Count; i++)
            {
                Vector3 target = _waypoints[i];
                while (true)
                {
                    if (!StillOnLink()) { AbortCrossing(); _crossRoutine = null; yield break; }
                    // Shut in its face (the player took the door over): push it open again rather than walk through it.
                    if (_crossingDoor != null && !_crossingDoor.IsOpen) _crossingDoor.ToggleOpen(transform.position);
                    Vector3 pos = transform.position;
                    if ((target - pos).sqrMagnitude < 0.0004f) break;
                    transform.position = Vector3.MoveTowards(pos, target, Mathf.Max(MIN_CROSS_SPEED, _agent.speed) * Time.deltaTime);
                    FaceTowards(target);
                    yield return null;
                }
            }

            _agent.CompleteOffMeshLink();
            ReleaseDoor();
            _crossRoutine = null;
        }

        // Via points in order of distance from the end the crossing starts at (insertion sort: one or two points).
        private void AddViaPoints(DoorNavLink link, Vector3 start)
        {
            for (int i = 0; i < link.ViaCount; i++)
            {
                if (!link.TryGetVia(i, out Vector3 via)) continue;
                float d = (via - start).sqrMagnitude;
                int at = _waypoints.Count;
                while (at > 0 && (_waypoints[at - 1] - start).sqrMagnitude > d) at--;
                _waypoints.Insert(at, via);
            }
        }

        // The agent can be warped (routine snap, load), disabled (knockout, death) or reset by the brain mid-crossing.
        // Knocked out or dead: stop crossing (the body is not slid on through the doorway).
        private bool StillOnLink() => _agent != null && _agent.isActiveAndEnabled && _agent.isOnOffMeshLink && IsConscious();

        private bool IsConscious() => _health == null || (!_health.IsDead && !_health.IsUnconscious);

        // Warp clears the path, which the brain would read as "arrived": ask for the same destination again.
        private void WarpKeepingDestination(Vector3 position)
        {
            Vector3 destination = _agent.destination;
            bool hadPath = _agent.hasPath || _agent.pathPending;
            if (!_agent.Warp(position)) return;
            if (hadPath && _agent.isOnNavMesh) _agent.SetDestination(destination);
        }

        private void FaceTowards(Vector3 target)
        {
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), TURN_SPEED * Time.deltaTime);
        }

        // Interrupted: release the door (its restore still waits for the doorway to clear), and if the agent is still
        // on the link, put it on the nearer end so it isn't left hanging inside the leaf.
        private void AbortCrossing()
        {
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnOffMeshLink)
            {
                OffMeshLinkData data = _agent.currentOffMeshLinkData;
                Vector3 pos = transform.position;
                bool nearStart = (data.startPos - pos).sqrMagnitude <= (data.endPos - pos).sqrMagnitude;
                WarpKeepingDestination(nearStart ? data.startPos : data.endPos);
            }
            ReleaseDoor();
        }

        private void ReleaseDoor()
        {
            if (_crossingDoor == null) return;
            DoorInteractable door = _crossingDoor;
            _crossingDoor = null;
            Vector3 center = door.TryGetComponent(out DoorNavLink link) ? link.LeafCenter : door.transform.position;
            if (door == null) return; // destroyed with the scene
            door.EndNpcPassage(() => IsDoorwayBusy(center), () => IsPlayerWithin(center, RELOCK_CLEAR_RADIUS), RESTORE_MAX_WAIT);
        }

        private static bool IsPlayerWithin(Vector3 center, float radius)
        {
            FactionMember player = TargetRegistry.Player;
            return player != null && FlatDistanceSq(player.transform.position, center) < radius * radius;
        }

        /// <summary>True while the player or a conscious door-using NPC stands within reach of the doorway.</summary>
        private static bool IsDoorwayBusy(Vector3 center)
        {
            const float r2 = DOORWAY_RADIUS * DOORWAY_RADIUS;
            FactionMember player = TargetRegistry.Player;
            if (player != null && FlatDistanceSq(player.transform.position, center) < r2) return true;
            for (int i = 0; i < _active.Count; i++)
            {
                NpcDoorUser user = _active[i];
                if (user == null || user._agent == null || !user._agent.isActiveAndEnabled || !user.IsConscious()) continue; // down / dead: not in the way
                if (FlatDistanceSq(user.transform.position, center) < r2) return true;
            }
            return false;
        }

        /// <summary>
        /// True when the player or a conscious door-using NPC has its feet where <paramref name="inTheWay"/> says. By position, not by
        /// collider: an NPC's solid colliders are its ragdoll's, on no layer of their own.
        /// </summary>
        internal static bool AnyoneWhere(System.Predicate<Vector3> inTheWay)
        {
            FactionMember player = TargetRegistry.Player;
            if (player != null && inTheWay(player.transform.position)) return true;
            for (int i = 0; i < _active.Count; i++)
            {
                NpcDoorUser user = _active[i];
                if (user == null || user._agent == null || !user._agent.isActiveAndEnabled || !user.IsConscious()) continue;
                if (inTheWay(user.transform.position)) return true;
            }
            return false;
        }

        private static float FlatDistanceSq(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
