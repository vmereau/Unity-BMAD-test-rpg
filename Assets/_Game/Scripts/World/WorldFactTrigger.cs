using System.Collections.Generic;
using Game.AI;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Sets a <see cref="WorldFact"/> once when the player stands inside this volume. Shape = every
    /// <see cref="BoxCollider"/> on this GameObject and its children (triggers on Ignore Raycast, only center / size
    /// are read). The project has no trigger events: containment is polled every <c>_pollInterval</c> seconds with
    /// <see cref="RestrictedAreaRules.IsInsideBox"/>, like <see cref="RestrictedArea"/>. Idles once the fact is true
    /// (also after a load), so it never writes the fact twice.
    /// <para>Two optional gates (<see cref="WorldFactTriggerRules"/>) must also pass in the same poll: an hour window read
    /// from <see cref="GameClock.Active"/> (no clock = never fires), and a required NPC that is present (active), alive,
    /// conscious and placed per <see cref="NpcPlacementGate"/>. No gates = plain box trigger.</para>
    /// <para>Extra required NPCs (<c>_extraRequiredNpcs</c>) share the same placement rule: every configured NPC must
    /// pass (e.g. a meeting that needs two men at one spot). An empty (or Missing) slot is warned about and counts as an
    /// NPC that never passes, so a broken reference blocks the gate instead of loosening it. A repeated NPC counts once.</para>
    /// </summary>
    public class WorldFactTrigger : MonoBehaviour
    {
        private const string TAG = "[WorldFactTrigger]";

        [SerializeField] private WorldFact _fact;
        [Min(0.05f)] [SerializeField] private float _pollInterval = 0.25f;

        [Header("Required fact (optional)")]
        [Tooltip("When set, this fact must be true (e.g. a QuestFact 'started') for the trigger to fire. Empty = no fact gate.")]
        [SerializeField] private Fact _requiredFact;

        [Header("Hour gate (optional)")]
        [Tooltip("Only fire between Start (inclusive) and End (exclusive), wrapping midnight. Needs the GameClock (Core): without it a gated trigger never fires.")]
        [SerializeField] private bool _useHours;
        [Range(0, 23)] [SerializeField] private int _startHour;
        [Range(0, 23)] [SerializeField] private int _endHour;

        [Header("Required NPC (optional)")]
        [Tooltip("When set, this NPC must be present (active), alive and conscious, and placed as below. Empty = no NPC gate.")]
        [SerializeField] private EntityBrain _requiredNpc;
        [SerializeField] private NpcPlacementGate _npcPlacement = NpcPlacementGate.Anywhere;
        [Tooltip("InRoutineBlock: label of the NpcRoutine block the NPC must currently be in.")]
        [SerializeField] private string _routineBlockLabel;
        [Tooltip("NearSpot: the spot the NPC must stand near.")]
        [SerializeField] private Transform _spot;
        [Tooltip("NearSpot: max flat (XZ) distance from the spot, in metres.")]
        [Min(0.1f)] [SerializeField] private float _spotRadius = 2f;
        [Tooltip("More NPCs that must ALL pass the same placement gate as the one above (e.g. a meeting of two). An empty slot blocks the gate (warning); a repeated NPC counts once.")]
        [SerializeField] private List<EntityBrain> _extraRequiredNpcs = new();

        private struct GateNpc
        {
            public EntityBrain Brain;
            public EntityHealth Health;
            public NpcRoutine Routine;
            public bool Missing; // empty / Missing slot: never passes
        }

        private BoxCollider[] _boxes = System.Array.Empty<BoxCollider>();
        private GateNpc[] _gateNpcs = System.Array.Empty<GateNpc>();
        private bool[] _npcResults = System.Array.Empty<bool>();
        private bool _loggedNoClock;
        private float _nextPoll;

        private void Awake()
        {
            _boxes = GetComponentsInChildren<BoxCollider>(true);
            if (_fact == null || _boxes.Length == 0)
            {
                GameLog.Error(TAG, $"{name}: needs a WorldFact and at least one BoxCollider shape — disabled.");
                enabled = false;
                return;
            }

            if (_useHours && _startHour == _endHour)
                GameLog.Warn(TAG, $"{name}: hour gate on with start == end ({_startHour}) — passes all day (needs only a clock).");

            var npcs = new List<GateNpc>();
            var seen = new HashSet<EntityBrain>();
            if (_requiredNpc != null && seen.Add(_requiredNpc)) npcs.Add(Resolve(_requiredNpc));
            for (int i = 0; i < _extraRequiredNpcs.Count; i++)
            {
                EntityBrain extra = _extraRequiredNpcs[i];
                if (extra == null)
                {
                    GameLog.Warn(TAG, $"{name}: extra required NPC slot {i} is empty — the NPC gate never passes until it is filled.");
                    npcs.Add(new GateNpc { Missing = true });
                    continue;
                }
                if (!seen.Add(extra))
                {
                    GameLog.Warn(TAG, $"{name}: {extra.name} is listed twice as a required NPC — counted once.");
                    continue;
                }
                npcs.Add(Resolve(extra));
            }
            _gateNpcs = npcs.ToArray();
            _npcResults = new bool[_gateNpcs.Length];
            if (_gateNpcs.Length == 0) return;

            string problem = null;
            if (_npcPlacement == NpcPlacementGate.NearSpot && _spot == null)
                problem = "NearSpot gate has no spot";
            else if (_npcPlacement == NpcPlacementGate.InRoutineBlock && string.IsNullOrEmpty(_routineBlockLabel))
                problem = "InRoutineBlock gate has no block label";
            for (int i = 0; problem == null && i < _gateNpcs.Length; i++)
            {
                GateNpc npc = _gateNpcs[i];
                if (npc.Missing) continue;
                if (npc.Health == null)
                    problem = $"{npc.Brain.name} has no EntityHealth (dead / unconscious can't be read)";
                else if (_npcPlacement == NpcPlacementGate.InRoutineBlock && npc.Routine == null)
                    problem = $"InRoutineBlock gate but {npc.Brain.name} has no NpcRoutine";
                else if (_npcPlacement == NpcPlacementGate.InRoutineBlock && !npc.Routine.HasBlockLabel(_routineBlockLabel))
                    GameLog.Warn(TAG, $"{name}: no routine block on {npc.Brain.name} is labelled '{_routineBlockLabel}' — the gate never passes.");
            }
            if (problem == null) return;

            GameLog.Error(TAG, $"{name}: {problem} — disabled.");
            enabled = false;
        }

        private static GateNpc Resolve(EntityBrain brain)
        {
            NpcRoutine routine = brain.GetComponent<NpcRoutine>();
            if (routine == null) routine = brain.GetComponentInChildren<NpcRoutine>(true);
            return new GateNpc { Brain = brain, Health = brain.GetComponent<EntityHealth>(), Routine = routine };
        }

        private void Update()
        {
            if (Time.time < _nextPoll) return;
            _nextPoll = Time.time + _pollInterval;

            // A load restores the facts first and moves the player last: until then he still stands where he died.
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;

            WorldStateManager state = WorldStateManager.Instance;
            var player = TargetRegistry.Player;
            if (state == null || player == null || state.GetFact(_fact)) return;
            if (!Contains(player.transform.position)) return;
            if (!GatesPass(state)) return;

            state.SetWorldEvent(_fact, true);
            GameLog.Info(TAG, $"{name}: player entered — {_fact.name} set");
        }

        private bool GatesPass(WorldStateManager state)
        {
            if (!WorldFactTriggerRules.FactGatePasses(_requiredFact != null, _requiredFact != null && state.GetFact(_requiredFact)))
                return false;

            GameClock clock = GameClock.Active;
            if (_useHours && clock == null && !_loggedNoClock)
            {
                _loggedNoClock = true;
                GameLog.Info(TAG, $"{name}: hour-gated but no GameClock loaded (region without Core) — won't fire.");
            }
            if (!WorldFactTriggerRules.HourGatePasses(_useHours, clock != null, clock != null ? clock.Hour : 0, _startHour, _endHour))
                return false;
            for (int i = 0; i < _gateNpcs.Length; i++)
                _npcResults[i] = NpcPasses(_gateNpcs[i]);
            return WorldFactTriggerRules.AllNpcsPass(_npcResults);
        }

        private bool NpcPasses(GateNpc npc)
        {
            if (npc.Missing) return false;
            // Unity null: a destroyed NPC (fact-driven removal) reads as null here.
            bool present = npc.Brain != null && npc.Brain.gameObject.activeInHierarchy;
            if (!present) return false;
            bool isDead = npc.Health != null && npc.Health.IsDead;
            bool isUnconscious = npc.Health != null && npc.Health.IsUnconscious;
            return WorldFactTriggerRules.NpcGatePasses(true, isDead, isUnconscious, PlacementOk(npc));
        }

        private bool PlacementOk(GateNpc npc)
        {
            switch (_npcPlacement)
            {
                case NpcPlacementGate.InRoutineBlock:
                    // Suspended = a story sequence moves the NPC; the stale block label doesn't say where it is.
                    if (npc.Routine == null || npc.Routine.IsSuspended) return false;
                    NpcRoutineBlock block = npc.Routine.CurrentBlock;
                    return WorldFactTriggerRules.IsInBlock(block?.label, _routineBlockLabel);
                case NpcPlacementGate.NearSpot:
                    return _spot != null && WorldFactTriggerRules.IsNearSpot(npc.Brain.transform.position, _spot.position, _spotRadius);
                default:
                    return true;
            }
        }

        private bool Contains(Vector3 worldPoint)
        {
            for (int i = 0; i < _boxes.Length; i++)
            {
                BoxCollider box = _boxes[i];
                if (box == null || !box.enabled || !box.gameObject.activeInHierarchy) continue;
                if (RestrictedAreaRules.IsInsideBox(box.transform.InverseTransformPoint(worldPoint), box.center, box.size))
                    return true;
            }
            return false;
        }
    }
}
