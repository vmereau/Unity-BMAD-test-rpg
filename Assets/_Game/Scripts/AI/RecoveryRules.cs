namespace Game.AI
{
    /// <summary>What an NPC consumes next while recovering after a fight (spec-npc-post-fight-recovery).</summary>
    public enum RecoveryStep
    {
        /// <summary>Healed (or nothing left to use): the recovery ends.</summary>
        None,
        /// <summary>The game gives a potion, then the NPC drinks it (potion NPCs — their own potions stay for combat).</summary>
        DrinkGivenPotion,
        /// <summary>The NPC eats ready food it carries.</summary>
        EatCarriedFood,
        /// <summary>The game gives food, then the NPC eats it (its own food ran out).</summary>
        EatGivenFood
    }

    /// <summary>
    /// <b>Static, pure.</b> The post-fight recovery plan of one NPC: what it still misses once the heals it has queued
    /// pay out, and which item comes next. Tested by <c>RecoveryRulesTests</c>.
    /// </summary>
    public static class RecoveryRules
    {
        /// <summary>Health still missing once <paramref name="pendingHeal"/> (food heals not paid yet) lands; never negative.</summary>
        public static float StillMissing(float current, float max, float pendingHeal)
        {
            float missing = max - current - (pendingHeal > 0f ? pendingHeal : 0f);
            return missing > 0f ? missing : 0f;
        }

        /// <summary>
        /// Next item: nothing when <paramref name="stillMissing"/> is within <paramref name="margin"/> or
        /// <paramref name="itemsUsed"/> reached <paramref name="maxItems"/>. A potion NPC only drinks given potions;
        /// any other NPC eats its own ready food first, then given food. No item of the needed kind configured → nothing.
        /// </summary>
        public static RecoveryStep Next(float stillMissing, float margin, bool potionNpc, bool hasCarriedFood,
            bool hasGivenPotion, bool hasGivenFood, int itemsUsed, int maxItems)
        {
            if (stillMissing <= margin || itemsUsed >= maxItems) return RecoveryStep.None;
            if (potionNpc) return hasGivenPotion ? RecoveryStep.DrinkGivenPotion : RecoveryStep.None;
            if (hasCarriedFood) return RecoveryStep.EatCarriedFood;
            return hasGivenFood ? RecoveryStep.EatGivenFood : RecoveryStep.None;
        }

        /// <summary>A potion NPC: its combat style drinks potions (threshold above 0 — Trained / Expert).</summary>
        public static bool IsPotionNpc(float drinkHealthThreshold) => drinkHealthThreshold > 0f;
    }
}
