using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Pickpocketing tuning (spec-pickpocket-core). Read by <c>PlayerPickpocket</c>, <c>NPCPresence</c> (prompt gate),
    /// <c>EntityBrain</c> (catch window) and the HUD. Rules: <see cref="PickpocketRules"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Config/Pickpocket", fileName = "PickpocketConfig")]
    public class PickpocketConfigSO : ScriptableObject
    {
        [Header("Skills")]
        [Tooltip("SkillSO id that unlocks pickpocketing (coins + light items).")]
        public string beginnerSkillId = "beginner_pickpocket";
        [Tooltip("SkillSO id of the expert tier (heavy items, faster reach, earlier tell).")]
        public string expertSkillId = "expert_pickpocket";

        [Tooltip("Gold item the purse is recorded as in a theft (StolenGoodsLedger counts GoldValue per unit) — Item_Gold.")]
        public Game.Inventory.GoldItemSO goldItem;

        [Header("Approach")]
        [Tooltip("Max flat distance (m) from the player to the mark for the Pickpocket prompt and the attempt.")]
        public float reach = 1.5f;
        [Tooltip("A mark moving faster than this (m/s) counts as walking.")]
        public float walkingSpeed = 0.2f;

        [Header("Reach")]
        [Tooltip("Seconds of holding per pocket layer (coins → light → heavy) at Beginner speed.")]
        public float layerTime = 0.45f;
        [Tooltip("Expert reach speed multiplier.")]
        public float expertReachSpeed = 1.5f;

        [Header("Difficulty (0 = one-tap auto-success)")]
        [Range(0f, 1f)] public float asleepDifficulty = 0.2f;
        [Range(0f, 1f)] public float standingDifficulty = 0.35f;
        [Range(0f, 1f)] public float walkingDifficulty = 0.6f;
        [Tooltip("Difficulty removed per Dexterity point.")]
        public float dexterityPerPoint = 0.005f;
        [Tooltip("Difficulty removed by the expert tier.")]
        public float expertBonus = 0.15f;

        [Header("Notice")]
        [Tooltip("Seconds before the mark notices at difficulty 0+ (the attempt never lasts longer).")]
        public float maxNoticeTime = 2f;
        [Tooltip("Seconds before the mark notices at difficulty 1.")]
        public float minNoticeTime = 0.7f;
        [Tooltip("Twitch tell, seconds before the notice (Beginner).")]
        public float tellLead = 0.3f;
        [Tooltip("Twitch tell, seconds before the notice (Expert).")]
        public float expertTellLead = 0.5f;

        [Header("Catch")]
        [Tooltip("A second catch by the same NPC within this many game hours starts a fight.")]
        public float repeatWindowHours = 24f;
        [Tooltip("Seconds the catch scold bubble stays up.")]
        public float scoldBubbleDuration = 3f;

        [Header("Witness eye")]
        [Tooltip("Seconds between two 'does any witness see me' checks while sneaking.")]
        public float eyeCheckInterval = 0.15f;
    }
}
