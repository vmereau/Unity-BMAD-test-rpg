using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// One place to sit (spec-npc-activities-seats): a stool, a log, one end of a bench (a bench carries one Seat per
    /// place). <see cref="Approach"/> is a point on the NavMesh in front of it, facing away from it (where a sitter stands
    /// before sitting down and after getting up); <see cref="SitAnchor"/> is where the sitter's root goes, tuned to the sit
    /// clip <see cref="SitState"/>. One occupant at a time, NPC (routine Sit block) or the player (<see cref="Interact"/>
    /// raises <c>OnSeatRequested</c>; <c>PlayerSeating</c> sits him down). Public: no owner, no theft. Stateless, not saved.
    /// </summary>
    public class Seat : MonoBehaviour, IInteractable
    {
        private const string TAG = "[Seat]";

        [SerializeField] private string _interactPrompt = "Sit";
        [SerializeField] private string _nameTag = "Seat";
        [Tooltip("On the NavMesh in front of the seat, facing away from it: where a sitter stands up to / sits down from.")]
        [SerializeField] private Transform _approach;
        [Tooltip("Where the sitter's root is placed (position + facing), tuned to the sit clip.")]
        [SerializeField] private Transform _sitAnchor;
        [Tooltip("Base state played while seated (Activity_<clip>, Tools/Characters/Build Activity Clips).")]
        [SerializeField] private string _sitState = "Activity_sit idle relaxed";
        [SerializeField] private GameEventSO_SeatRequest _onSeatRequested;

        private int _sitStateHash;

        public string InteractPrompt => _interactPrompt;
        public string NameTag => _nameTag;
        public bool CanInteract => Occupant == null && IsUsable;

        public Transform Approach => _approach;
        public Transform SitAnchor => _sitAnchor;
        public string SitState => _sitState;
        public int SitStateHash => _sitStateHash != 0 ? _sitStateHash : _sitStateHash = Animator.StringToHash(_sitState);
        /// <summary>Both points set: someone can sit here.</summary>
        public bool IsUsable => _approach != null && _sitAnchor != null;
        /// <summary>Who sits on it (an NPC or the player), or null.</summary>
        public GameObject Occupant { get; private set; }

        private void Awake()
        {
            if (!IsUsable) GameLog.Warn(TAG, $"{gameObject.name}: approach or sit anchor missing — nobody can sit here");
            if (_onSeatRequested == null) GameLog.Warn(TAG, $"{gameObject.name}: no seat event — the player can't sit here");
        }

        private void OnDisable() => Occupant = null; // a seat unloaded with someone on it frees itself

        /// <summary>Claims the seat for <paramref name="sitter"/>; false when someone else sits on it.</summary>
        public bool TryOccupy(GameObject sitter)
        {
            if (sitter == null || !IsUsable) return false;
            if (Occupant != null && Occupant != sitter) return false;
            Occupant = sitter;
            return true;
        }

        /// <summary>Frees the seat if <paramref name="sitter"/> holds it.</summary>
        public void Release(GameObject sitter)
        {
            if (Occupant == sitter) Occupant = null;
        }

        public void Interact()
        {
            if (!CanInteract || _onSeatRequested == null) return;
            _onSeatRequested.Raise(new SeatRequestData { seat = this });
        }
    }
}
