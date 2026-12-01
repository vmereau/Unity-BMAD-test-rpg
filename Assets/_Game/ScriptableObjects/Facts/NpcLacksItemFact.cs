using Game.Inventory;
using Game.NPC;
using Game.World;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact (spec-pickpocket-npc-lacks-item-fact): true while <see cref="Npc"/>'s live inventory holds none of
    /// <see cref="Item"/> — pickpocketed, looted from its body, or never handed back. A returned item makes it false
    /// again; a copy the player got elsewhere doesn't count. False while the NPC isn't loaded (no active
    /// <see cref="PersistentID"/> for it). NOT stored and raises no change event (pull-only, like
    /// <see cref="HourWindowFact"/>): read it from quest notes and memory / choice conditions, never from quest progress
    /// parts or event-driven scene readers (Quest Explorer V27). Prefix intentionally not set.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Npc Lacks Item Fact", fileName = "NpcLacksItemFact_")]
    public class NpcLacksItemFact : Fact
    {
        [Tooltip("The NPC whose inventory is checked (its scene instance's PersistentID entity).")]
        [SerializeField] private NPCEntity _npc;
        [Tooltip("True while the NPC holds none of this item.")]
        [SerializeField] private ItemSO _item;

        public NPCEntity Npc => _npc;
        public ItemSO Item => _item;

        /// <summary>Runtime / test initialiser.</summary>
        public NpcLacksItemFact Init(NPCEntity npc, ItemSO item)
        {
            _npc = npc;
            _item = item;
            return this;
        }

        /// <summary>Reads the NPC's live inventory now.</summary>
        public bool IsTrueNow()
        {
            if (_npc == null || _item == null) return false;
            InventorySystem inventory = null;
            bool found = PersistentID.TryGetActive(_npc, out PersistentID npc) && npc.TryGetComponent(out inventory);
            return NpcLacksItemFactRules.IsTrue(found, found ? inventory.CountOf(_item) : 0);
        }

        /// <summary>Why this fact can never become true, or null when it is fine (shared with Quest Explorer V19).</summary>
        public static string Problem(NPCEntity npc, ItemSO item)
        {
            if (npc == null) return "has no NPC — always false";
            if (item == null) return "has no item — always false";
            if (item is EquipableItemSO)
                return $"item '{item.name}' is equipable — an NPC's equipped item leaves its inventory, so the fact flips with its gear";
            return null;
        }

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() =>
            $"Npc.Lacks.{(_npc != null ? _npc.name : "null")}.{(_item != null ? _item.name : "null")}";

#if UNITY_EDITOR
        private void OnValidate()
        {
            string problem = Problem(_npc, _item);
            if (problem != null) GameLog.Warn("[NpcLacksItemFact]", $"{name} {problem}");
        }
#endif
    }

    /// <summary>Pure rule for <see cref="NpcLacksItemFact"/>. Tested by <c>NpcLacksItemFactTests</c>.</summary>
    public static class NpcLacksItemFactRules
    {
        /// <summary>True when the NPC is loaded (<paramref name="found"/>) and holds none of the item.</summary>
        public static bool IsTrue(bool found, int count) => found && count <= 0;
    }
}
