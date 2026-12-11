using System;
using Game.Core;
using Game.Inventory;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Marks an interactable (world item, container, door) as owned by an NPC. Taking / opening it while the owner
    /// lives is a theft: <see cref="InteractionSystem"/> draws the prompt and outline in red and raises
    /// <c>OnTheftCommitted</c> before the interaction. Free again once the owner's <see cref="NPCEntity.KilledFact"/>
    /// is set in <see cref="WorldStateManager"/>. Closing an owned open door is always free, and so is a locked door whose
    /// inner latch is usable (<see cref="DoorInteractable.DefersToLatch"/>): leaving from inside isn't a theft.
    /// Optional legal window: while ALL of <c>_legalWhile</c> are true and NONE of <c>_legalUntil</c> are (any Fact,
    /// computed ones included, e.g. a QuestFact Started / Completed / Failed), interacting is not a theft either.
    /// </summary>
    public class Ownership : MonoBehaviour
    {
        private const string TAG = "[Ownership]";

        [Tooltip("NPC that owns this object. Taking / opening it while the owner lives is a theft. Null = not owned.")]
        [SerializeField] private NPCEntity _owner;

        [Header("Legal window (optional)")]
        [Tooltip("Interacting is legal while ALL of these are true (and none of Legal Until). Any Fact, computed allowed. Both lists empty = no window.")]
        [SerializeField] private Fact[] _legalWhile = Array.Empty<Fact>();
        [Tooltip("The legal window closes as soon as ANY of these is true (e.g. the quest's Completed / Failed QuestFacts).")]
        [SerializeField] private Fact[] _legalUntil = Array.Empty<Fact>();

        private DoorInteractable _door;

        public NPCEntity Owner => _owner;
        public TheftKind Kind { get; private set; }

        /// <summary>
        /// Interacting with this object now is a theft (owner set and alive; open doors, usable latches and an open legal
        /// window excluded).
        /// </summary>
        public bool IsIllegal =>
            IsIllegalInteraction(_owner != null, IsOwnerKilled(), Kind == TheftKind.Door, _door != null && _door.IsOpen,
                _door != null && _door.DefersToLatch, IsLegalWindowNow());

        private void Awake()
        {
            // Harvesting an owned plant takes an item → item-theft scolds.
            if (TryGetComponent(out ItemPickup _) || TryGetComponent(out Harvestable _)) Kind = TheftKind.Item;
            else if (TryGetComponent(out ContainerInteractable _)) Kind = TheftKind.Container;
            else if (TryGetComponent(out _door)) Kind = TheftKind.Door;
            else Kind = TheftKind.Other;

            if (_owner != null && _owner.KilledFact == null)
                GameLog.Warn(TAG, $"{gameObject.name}: owner '{_owner.name}' has no KilledFact — stays owned even after the owner dies");
            if (HasEmptySlot(_legalWhile) || HasEmptySlot(_legalUntil))
                GameLog.Warn(TAG, $"{gameObject.name}: empty legal-while / legal-until slot — the legal window stays closed");
        }

        private static readonly Func<Fact, bool> s_getFact = fact => WorldStateManager.Instance.GetFact(fact);

        // Read on every focus scan: unowned / window-less objects return before touching any fact, and the reader is a
        // cached delegate (no allocation per call).
        private bool IsLegalWindowNow()
        {
            if (_owner == null || ((_legalWhile?.Length ?? 0) + (_legalUntil?.Length ?? 0)) == 0) return false;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return false;
            // An owner whose faction shuns the player grants no permission, as a restricted area's
            // (spec-faction-9-close-slice-1).
            if (Game.Factions.ShunnedRules.ShunningFaction(_owner, wsm.Factions) != null) return false;
            return IsLegalWindowOpen(_legalWhile, _legalUntil, s_getFact);
        }

        private static bool HasEmptySlot(Fact[] facts)
        {
            if (facts == null) return false;
            foreach (var fact in facts)
                if (fact == null) return true;
            return false;
        }

        private bool IsOwnerKilled() =>
            _owner != null && _owner.KilledFact != null && WorldStateManager.Instance != null &&
            WorldStateManager.Instance.IsKilled(_owner.KilledFact);

        /// <summary>
        /// Pure legality rule: owned, owner alive, outside the legal window, not closing an open door, and not a door its
        /// inner latch opens.
        /// </summary>
        public static bool IsIllegalInteraction(bool hasOwner, bool ownerKilled, bool isDoor, bool doorOpen,
            bool latchUsable = false, bool legalWindow = false) =>
            hasOwner && !ownerKilled && !legalWindow && !(isDoor && (doorOpen || latchUsable));

        /// <summary>
        /// Pure: the legal window is open when at least one list has entries, no slot is empty (a broken reference never
        /// loosens it), every <paramref name="legalWhile"/> fact is true and no <paramref name="legalUntil"/> fact is.
        /// </summary>
        public static bool IsLegalWindowOpen(Fact[] legalWhile, Fact[] legalUntil, Func<Fact, bool> getFact)
        {
            int whileCount = legalWhile?.Length ?? 0;
            int untilCount = legalUntil?.Length ?? 0;
            if (getFact == null || whileCount + untilCount == 0) return false;
            if (HasEmptySlot(legalWhile) || HasEmptySlot(legalUntil)) return false;
            for (int i = 0; i < whileCount; i++)
                if (!getFact(legalWhile[i])) return false;
            for (int i = 0; i < untilCount; i++)
                if (getFact(legalUntil[i])) return false;
            return true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (GetComponent<IInteractable>() == null)
                GameLog.Warn(TAG, $"{gameObject.name}: Ownership has no sibling IInteractable — it will never be checked");
        }
#endif
    }
}
