using UnityEngine;

namespace Game.AI
{
    /// <summary>Why the player is credited with a kill / knockout (spec-kill-xp-credit-assist). None = no XP.</summary>
    public enum KillCreditKind { None, Player, Friendly, Assist }

    /// <summary>
    /// Player credit for a kill or knockout, decided by the victim from the killing blow's source: the player's own
    /// blow, a blow from an NPC Friendly to the player (<see cref="PlayerRelationship"/>) within
    /// <c>friendlyRange</c> of the player (spec-faction-7-join-the-company: membership makes a whole faction Friendly),
    /// or an assist (the player landed damage on the victim earlier). Unknown source → assist only.
    /// </summary>
    public static class KillCredit
    {
        /// <summary>
        /// Credit for a blow dealt by <paramref name="killer"/> (null = unknown source). A Friendly killer counts only
        /// within <paramref name="friendlyRange"/> of the registered player (0 / no player = never).
        /// </summary>
        public static KillCreditKind Resolve(GameObject killer, bool playerAssisted, float friendlyRange)
        {
            FactionMember member = FactionMember.Of(killer);
            bool isPlayer = member != null && member.IsPlayer;
            bool isFriendly = !isPlayer && member != null && PlayerRelationship.Of(member) == RelationshipTier.Friendly;
            if (isFriendly)
            {
                FactionMember player = TargetRegistry.Player;
                isFriendly = player != null && FriendlyInRange(
                    (killer.transform.position - player.transform.position).sqrMagnitude, friendlyRange);
            }
            return Evaluate(isPlayer, isFriendly, playerAssisted);
        }

        /// <summary>Pure rule (KillCreditTests): first match of player → friendly → assist.</summary>
        public static KillCreditKind Evaluate(bool killerIsPlayer, bool killerIsFriendly, bool playerAssisted)
        {
            if (killerIsPlayer) return KillCreditKind.Player;
            if (killerIsFriendly) return KillCreditKind.Friendly;
            return playerAssisted ? KillCreditKind.Assist : KillCreditKind.None;
        }

        /// <summary>Pure rule (KillCreditTests): a Friendly kill counts within <paramref name="range"/> (edge included); range ≤ 0 = never.</summary>
        public static bool FriendlyInRange(float sqrDistance, float range) =>
            range > 0f && sqrDistance <= range * range;
    }
}
