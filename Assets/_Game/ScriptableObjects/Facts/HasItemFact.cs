using Game.AI;
using Game.Inventory;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact (spec-carried-quest-item-fact): true while the player carries <see cref="Count"/> or more of
    /// <see cref="Item"/> (bag, plus what he wears), <b>or</b> once any of <see cref="OrOnceTrue"/> is true, e.g. he handed it
    /// over: quest parts have no "or" of their own. False without a player. NOT stored or saved.
    /// <see cref="WorldStateManager"/> polls the ones that were read and raises a fact change when they turn, so quest
    /// parts may use it, but <b>never give a reward to a step that does</b>: after a reload the player could lose the item,
    /// take it again and be paid twice. Prefix intentionally not set.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Has Item Fact", fileName = "HasItemFact_")]
    public class HasItemFact : Fact
    {
        [Tooltip("True while the player carries this item.")]
        [SerializeField] private ItemSO _item;
        [Tooltip("How many he must carry.")]
        [Min(1)] [SerializeField] private int _count = 1;
        [Tooltip("Optional: also true once any of these stored facts is true (e.g. he gave it to the one who wanted it).")]
        [SerializeField] private Fact[] _orOnceTrue;

        public ItemSO Item => _item;
        public int Count => Mathf.Max(1, _count);
        public Fact[] OrOnceTrue => _orOnceTrue ?? System.Array.Empty<Fact>();

        /// <summary>Runtime / test initialiser.</summary>
        public HasItemFact Init(ItemSO item, int count = 1, params Fact[] orOnceTrue)
        {
            _item = item;
            _count = count;
            _orOnceTrue = orOnceTrue;
            return this;
        }

        /// <summary>Reads the player's bag and gear, and the "or" facts, now.</summary>
        public bool IsTrueNow(WorldStateManager world)
        {
            foreach (Fact fact in OrOnceTrue)
                if (fact != null && !(fact is HasItemFact) && world.GetFact(fact)) return true;
            return HasItemFactRules.IsCarried(Carried(_item), Count);
        }

        /// <summary>Units of <paramref name="item"/> the player holds, worn or in the bag. 0 without a player.</summary>
        private static int Carried(ItemSO item)
        {
            FactionMember player = TargetRegistry.Player;
            if (item == null || player == null || player.Transform == null) return 0;
            int count = player.Transform.TryGetComponent(out InventorySystem inventory) ? inventory.CountOf(item) : 0;
            if (player.Transform.TryGetComponent(out EquipmentSystem equipment))
                foreach (var worn in equipment.Equipped)
                    if (worn.Value == item) count++;
            return count;
        }

        /// <summary>Why this fact can't work, or null when it is fine (shared with Quest Explorer V19).</summary>
        public string Problem()
        {
            if (_item == null) return "has no item — nothing to carry";
            foreach (Fact fact in OrOnceTrue)
            {
                if (fact == null) return "has an empty \"or once true\" slot";
                if (!(fact is KilledFact || fact is DialogueFact || fact is WorldFact || fact is RecipeFact))
                    return $"\"or once true\" fact '{fact.name}' is computed — use a stored one, which stays true";
            }
            return null;
        }

        /// <summary>Change-event key and debugging only — not a stored key.</summary>
        public override string ToString() => $"Player.Has.{(_item != null ? _item.name : "null")}.{Count}";

#if UNITY_EDITOR
        private void OnValidate()
        {
            string problem = Problem();
            if (problem != null) GameLog.Warn("[HasItemFact]", $"{name} {problem}");
        }
#endif
    }

    /// <summary>Pure rule for <see cref="HasItemFact"/>. Tested by <c>HasItemFactTests</c>.</summary>
    public static class HasItemFactRules
    {
        public static bool IsCarried(int carried, int wanted) => carried >= Mathf.Max(1, wanted);
    }
}
