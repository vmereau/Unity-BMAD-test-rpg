using System.Collections.Generic;
using Game.Core;
using Game.Factions;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A place the player may not be. Shape = every <see cref="BoxCollider"/> on this GameObject and its children
    /// (triggers on Ignore Raycast — only their center / size are read, no trigger events). Owners = listed
    /// <see cref="NPCEntity"/> assets and/or every NPC of a listed <see cref="FactionSO"/>. An owner's
    /// <c>EntityPerception</c> perceives a player inside (while <see cref="IsRestrictedNow"/>) like a hostile target;
    /// once fully aware its brain warns + chases + scolds (theft pursuit flow). A scold starts a grace period
    /// (<see cref="StartGrace"/>) so the player can leave, and counts as a warning (<see cref="RecordWarning"/>). Once the
    /// area gave <c>_warningsBeforeFight</c> warnings (0 = attack on sight), owners brawl the trespasser instead
    /// (<see cref="ShouldFightTrespasser"/>). Warnings expire after a number of in-game hours and reset when the player is
    /// knocked out in such a fight. Runtime only, not saved.
    /// </summary>
    public class RestrictedArea : MonoBehaviour
    {
        private const string TAG = "[RestrictedArea]";

        [Header("Owners")]
        [Tooltip("NPCs that own this area (react to the player inside).")]
        [SerializeField] private List<NPCEntity> _ownerEntities = new();
        [Tooltip("Every NPC of these factions owns this area (guard corps, guild…).")]
        [SerializeField] private List<FactionSO> _ownerFactions = new();

        [Header("Hours")]
        [Tooltip("Off = restricted all day. On = restricted only from Start Hour (incl.) to End Hour (excl.), wrapping midnight.")]
        [SerializeField] private bool _useHours;
        [Range(0, 23)] [SerializeField] private int _startHour = 21;
        [Range(0, 23)] [SerializeField] private int _endHour = 6;

        [Header("Legal window (optional)")]
        [Tooltip("The player may be here while ALL of these are true (and none of Legal Until). Any Fact, computed allowed. Both lists empty = no window. Empty here with Legal Until filled = legal from the start until a Legal Until fact turns true.")]
        [SerializeField] private Fact[] _legalWhile = System.Array.Empty<Fact>();
        [Tooltip("The legal window closes as soon as ANY of these is true (e.g. the side the gang won't forgive). Filled alone (Legal While empty), the area is legal from the start until one turns true.")]
        [SerializeField] private Fact[] _legalUntil = System.Array.Empty<Fact>();

        [Header("Reaction")]
        [Tooltip("Scolds given before owners attack the trespasser instead of warning, chasing and scolding. 0 = attack on sight.")]
        [Min(0)] [SerializeField] private int _warningsBeforeFight = 1;

        private static readonly List<RestrictedArea> _active = new();
        private static int s_lastIncidentId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _active.Clear();
            s_lastIncidentId = 0;
        }

        private BoxCollider[] _boxes = System.Array.Empty<BoxCollider>();
        private List<FactionSO> _areaFactions; // owner factions + owner NPCs' factions (built once, on first need)
        private float _graceUntil = float.NegativeInfinity;
        private int _warnings;
        private double _lastWarningAt;

        public string DebugName { get; private set; }

        /// <summary>Trespass incident currently chased by this area's owners (0 = none). Negative ids, never colliding
        /// with <c>InteractionSystem</c>'s positive theft ids.</summary>
        public int OpenIncidentId { get; private set; }

        /// <summary>Within the hours window, not in a grace period, and outside the legal window (if any).</summary>
        public bool IsRestrictedNow => !IsInGrace && IsRestrictedIgnoringGrace;

        /// <summary>A scold's grace is running (owners ignore the area).</summary>
        public bool IsInGrace => Time.time < _graceUntil;

        /// <summary>Within the hours window and outside the legal window (if any), whatever the grace: what a watching
        /// owner checks to tell the grace apart from the area stopping being restricted.</summary>
        public bool IsRestrictedIgnoringGrace
        {
            get
            {
                GameClock clock = GameClock.Active;
                bool hourRestricted = RestrictedAreaRules.IsRestrictedHour(clock != null, _useHours,
                    clock != null ? clock.Hour : 0, _startHour, _endHour);
                return RestrictedAreaRules.IsRestricted(hourRestricted, hourRestricted && IsLegalWindowNow());
            }
        }

        private static readonly System.Func<Fact, bool> s_getFact = fact => WorldStateManager.Instance.GetFact(fact);

        // Read on every perception / pursuit check: window-less areas return before touching any fact (a stored fact's
        // lookup builds its key string), and TryFindTrespassedArea only asks once the point is inside. The reader is a
        // cached delegate. Same rule as Ownership's legal window.
        private bool IsLegalWindowNow()
        {
            if (((_legalWhile?.Length ?? 0) + (_legalUntil?.Length ?? 0)) == 0) return false;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return false;
            // A faction that shuns the player never grants permission (spec-faction-4-shunned-behavior).
            _areaFactions ??= AreaFactions(_ownerEntities, _ownerFactions);
            if (ShunnedRules.AnyShuns(_areaFactions, wsm.Factions)) return false;
            return Ownership.IsLegalWindowOpen(_legalWhile, _legalUntil, s_getFact);
        }

        /// <summary>
        /// The factions this area belongs to: its owner factions, plus each owner NPC's combat and service faction. Only
        /// catalog factions ever shun the player, so the others are harmless here.
        /// </summary>
        public static List<FactionSO> AreaFactions(IReadOnlyList<NPCEntity> ownerEntities, IReadOnlyList<FactionSO> ownerFactions)
        {
            var factions = new List<FactionSO>();
            if (ownerFactions != null)
                foreach (FactionSO faction in ownerFactions)
                    if (faction != null && !factions.Contains(faction)) factions.Add(faction);
            if (ownerEntities != null)
                foreach (NPCEntity owner in ownerEntities)
                    ShunnedRules.AddNpcFactions(owner, factions);
            return factions;
        }

        private static bool HasEmptySlot(Fact[] facts)
        {
            if (facts == null) return false;
            foreach (Fact fact in facts)
                if (fact == null) return true;
            return false;
        }

        private void Awake()
        {
            DebugName = gameObject.name;
            _areaFactions ??= AreaFactions(_ownerEntities, _ownerFactions);
            _boxes = GetComponentsInChildren<BoxCollider>(true);
            if (_boxes.Length == 0)
                GameLog.Warn(TAG, $"{DebugName}: no BoxCollider shape — the area contains nothing");
            if (_ownerEntities.Count == 0 && _ownerFactions.Count == 0)
                GameLog.Warn(TAG, $"{DebugName}: no owners — nobody will ever react");
            if (HasEmptySlot(_legalWhile) || HasEmptySlot(_legalUntil))
                GameLog.Warn(TAG, $"{DebugName}: empty legal-while / legal-until slot — the legal window stays closed");
        }

        private void OnEnable() => _active.Add(this);

        private void OnDisable() => _active.Remove(this);

        public bool IsOwnedBy(NPCEntity entity, FactionSO faction) =>
            RestrictedAreaRules.IsOwner(_ownerEntities, _ownerFactions, entity, faction);

        public bool Contains(Vector3 worldPoint)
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

        /// <summary>Opens a new trespass incident (the previous one was claimed or never opened) and returns its id.</summary>
        public int OpenIncident()
        {
            OpenIncidentId = --s_lastIncidentId;
            return OpenIncidentId;
        }

        /// <summary>The trespasser was scolded: owners ignore this area for <paramref name="seconds"/>.</summary>
        public void StartGrace(float seconds)
        {
            _graceUntil = Time.time + seconds;
            OpenIncidentId = 0;
            GameLog.Info(TAG, $"{DebugName}: trespasser scolded — grace {seconds:0.#} s");
        }

        /// <summary>Keeps the grace running for at least <paramref name="seconds"/> more (silent, called every frame while
        /// a scold dialogue is open).</summary>
        public void HoldGrace(float seconds)
        {
            _graceUntil = Mathf.Max(_graceUntil, Time.time + seconds);
            OpenIncidentId = 0;
        }

        /// <summary>Warnings still in force (expire <paramref name="expiryHours"/> in-game hours after the latest one).</summary>
        public int ActiveWarnings(float expiryHours)
        {
            GameClock clock = GameClock.Active;
            return RestrictedAreaRules.ActiveWarnings(_warnings, clock != null, clock != null ? clock.Now : 0d,
                _lastWarningAt, expiryHours);
        }

        /// <summary>Owners attack the trespasser instead of warning: enough warnings were already given.</summary>
        public bool ShouldFightTrespasser(float expiryHours) =>
            RestrictedAreaRules.ShouldFight(ActiveWarnings(expiryHours), _warningsBeforeFight);

        /// <summary>The trespasser was scolded here: one more warning (expired ones are dropped first).</summary>
        public void RecordWarning(float expiryHours)
        {
            GameClock clock = GameClock.Active;
            _warnings = ActiveWarnings(expiryHours) + 1;
            _lastWarningAt = clock != null ? clock.Now : 0d;
            GameLog.Info(TAG, $"{DebugName}: trespasser warned ({_warnings}/{_warningsBeforeFight} before a fight)");
        }

        /// <summary>The trespasser was punished (knocked out in an escalation fight): back to a first warning.</summary>
        public void ClearWarnings()
        {
            if (_warnings == 0) return;
            _warnings = 0;
            GameLog.Info(TAG, $"{DebugName}: trespasser punished — warnings reset");
        }

        /// <summary>
        /// First enabled area owned by (<paramref name="entity"/>, <paramref name="faction"/>), restricted now, that
        /// contains <paramref name="point"/>.
        /// </summary>
        public static bool TryFindTrespassedArea(Vector3 point, NPCEntity entity, FactionSO faction, out RestrictedArea area)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                RestrictedArea a = _active[i];
                if (a.IsOwnedBy(entity, faction) && a.Contains(point) && a.IsRestrictedNow)
                {
                    area = a;
                    return true;
                }
            }
            area = null;
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            BoxCollider[] boxes = GetComponentsInChildren<BoxCollider>(true);
            Gizmos.color = _warningsBeforeFight <= 0 || (Application.isPlaying && _warnings > 0) ? new Color(1f, 0f, 0f, 0.9f) : new Color(1f, 0.45f, 0.1f, 0.9f);
            foreach (BoxCollider box in boxes)
            {
                Gizmos.matrix = box.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
#endif
    }
}
