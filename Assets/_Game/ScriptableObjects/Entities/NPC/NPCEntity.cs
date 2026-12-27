using System.Collections.Generic;
using _Game.ScriptableObjects.Entities;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.NPC
{
    /// <summary>Per-NPC override of the faction-derived player relationship tier (spec-player-relationship-tiers).
    /// Hostile is faction-only, so an override can only pick Neutral or Friendly.</summary>
    public enum PlayerRelationshipOverride { Faction, Neutral, Friendly }

    [CreateAssetMenu(menuName = "Game/NPC/NPC Data", fileName = "NPC_")]
    public class NPCEntity : Entity
    {
        [Header("NPC properties")]
        public NPCState dayState = NPCState.Working;
        public NPCState nightState = NPCState.Sleeping;
        public GameObject prefab;

        public List<NPCMemoryEntrySO>  memories;

        [Header("Identity")]
        [Tooltip("This NPC's KilledFact (same asset as its PersistentID). Owned objects become free to take once it is set.")]
        [SerializeField] private KilledFact _killedFact;

        public KilledFact KilledFact => _killedFact;

        [Tooltip("Set the first time a conversation with this NPC opens (NPCPresence); lists the NPC in the Glossary " +
                 "(spec-glossary-tab). WorldFact_Met_{NpcFolder}, created by Tools/Glossary/Refresh Glossary.")]
        [SerializeField] private WorldFact _metFact;

        public WorldFact MetFact => _metFact;

        [Header("Appearance")]
        [Tooltip("Face of this NPC (NpcHeadAppearance swaps the Head SMR at spawn). Empty = the base-hero head.")]
        [SerializeField] private HeadAppearanceSO _head;

        public HeadAppearanceSO Head => _head;

        [Tooltip("Skin tone of this NPC (NpcSkinTone recolours the masked skin at spawn). Empty = the base-hero skin.")]
        [SerializeField] private SkinToneSO _skinTone;

        public SkinToneSO SkinTone => _skinTone;

        [Header("Voice (spec-npc-voice-system)")]
        [Tooltip("The voice this NPC speaks with, set by hand. Several NPCs can share one; Tools > Audio > NPC Voices shows who uses it. Empty = subtitles only.")]
        [SerializeField] private Game.Audio.NpcVoiceSO _voice;
        [Tooltip("Ticked: this voice is a stand-in until the NPC gets another one, so its own lines are not recorded with it.")]
        [SerializeField] private bool _voiceIsTemporary;
        [Tooltip("This NPC's own lines, per situation. A situation not listed uses the shared lines, in this NPC's voice. " +
                 "Brush-offs have their own field below.")]
        [SerializeField] private List<OwnBarks> _ownBarks = new();

        /// <summary>One situation this NPC has its own lines for.</summary>
        [System.Serializable]
        public struct OwnBarks
        {
            public Game.Dialogue.BarkKind kind;
            public Game.Dialogue.BarkSetSO barks;
        }

        public Game.Audio.NpcVoiceSO Voice => _voice;
        public bool VoiceIsTemporary => _voiceIsTemporary;
        public IReadOnlyList<OwnBarks> OwnBarkSets => _ownBarks;

        /// <summary>
        /// The set <paramref name="entity"/> uses for <paramref name="kind"/>: its own when it has one with lines, else
        /// <paramref name="shared"/>. Every bark call site goes through here.
        /// </summary>
        public static Game.Dialogue.BarkSetSO ResolveBarks(Entity entity, Game.Dialogue.BarkKind kind, Game.Dialogue.BarkSetSO shared)
        {
            if (entity is NPCEntity npc && npc._ownBarks != null)
                foreach (OwnBarks own in npc._ownBarks)
                    if (own.kind == kind && own.barks != null && own.barks.Count > 0) return own.barks;
            return shared;
        }

        [Header("Witness")]
        [Tooltip("Reaction to a sneaking, non-hostile player (WitnessProfile_Humanoid for every humanoid). Swap the profile to tune one NPC. Null = never reacts.")]
        [SerializeField] private WitnessProfileSO _witnessProfile;

        public override WitnessProfileSO WitnessProfile => _witnessProfile;

        [Header("Player relationship")]
        [Tooltip("Faction = the tier comes from the faction (hostile list → Hostile, allied with the player → Friendly, " +
                 "else Neutral). Neutral / Friendly override it while a condition holds — never when the faction is hostile.")]
        [SerializeField] private PlayerRelationshipOverride _playerRelationship = PlayerRelationshipOverride.Faction;
        [Tooltip("The override applies while ANY of these facts is true. Empty = always.")]
        [SerializeField] private List<Fact> _relationshipConditions = new();

        public PlayerRelationshipOverride PlayerRelationship => _playerRelationship;
        public IReadOnlyList<Fact> RelationshipConditions => _relationshipConditions;

        [Header("Post-fight recovery (spec-npc-post-fight-recovery)")]
        [Tooltip("The NPC heals itself after a fight or a knockout only while ANY of these facts is true. Empty = always. " +
                 "Fabien: only once his quest is done (fed), so he stays hurt in the arrival scene.")]
        [SerializeField] private List<Fact> _recoveryConditions = new();

        public IReadOnlyList<Fact> RecoveryConditions => _recoveryConditions;

        [System.NonSerialized] private int _runsShopCache; // 0 unknown, 1 yes, 2 no

        /// <summary>
        /// One of its topics leads to a <see cref="Game.Dialogue.ShopDialogueNode"/> (its inventory is its trade stock).
        /// Walks each memory's start chain along <c>nextNode</c>; cached for the session.
        /// </summary>
        public bool RunsShop
        {
            get
            {
                if (_runsShopCache == 0) _runsShopCache = FindShopNode() ? 1 : 2;
                return _runsShopCache == 1;
            }
        }

        private bool FindShopNode()
        {
            if (memories == null) return false;
            const int MAX_CHAIN = 32;
            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i] == null || memories[i].effects == null) continue;
                Game.Dialogue.DialogueNode node = memories[i].effects.startdialog;
                for (int depth = 0; node != null && depth < MAX_CHAIN; depth++, node = node.nextNode)
                    if (node is Game.Dialogue.ShopDialogueNode) return true;
            }
            return false;
        }

        [Header("Faction service (spec-faction-4-shunned-behavior)")]
        [Tooltip("Optional: a catalog faction this NPC serves without fighting for it (e.g. a Company storekeeper who is a " +
                 "Neutral worker in combat). While it — or the combat faction — shuns the player, this NPC brushes them " +
                 "off, refuses trade and hides its topics except the marked ones.")]
        [SerializeField] private Game.Factions.FactionSO _serviceFaction;
        [Tooltip("Optional: this NPC's own brush-off lines while shunned. Empty = the shunning faction's.")]
        [SerializeField] private Game.Dialogue.BarkSetSO _brushOffBarks;

        public Game.Factions.FactionSO ServiceFaction => _serviceFaction;
        public Game.Dialogue.BarkSetSO BrushOffBarks => _brushOffBarks;

        [Header("Loadout")]
        [Tooltip("Equipped when the NPC spawns (NpcArmament): armor is worn, a weapon is wielded in every fight unless the " +
                 "caller asks for fists. Empty = unarmed. Needs EquipmentSystem + EquipmentVisuals + NpcArmament on the NPC.")]
        [SerializeField] private List<EquipableItemSO> _startingEquipment = new();

        [Header("Rewards (knockout)")]
        [Tooltip("XP granted once, the first time the player's blow knocks this NPC out (spec-knockout-xp-reward). " +
                 "Separate from XpOnKill, which is still paid if the NPC dies.")]
        [SerializeField, Min(0)] private int _xpOnKnockout = 25;

        public int XpOnKnockout => _xpOnKnockout;

        [Header("Execute")]
        [Tooltip("False protects this NPC from the player's execute stomp while unconscious (spec-execute-unconscious-npc).")]
        [SerializeField] private bool _canBeExecuted = true;

        public bool CanBeExecuted => _canBeExecuted;

        [Header("Combat")]
        [Tooltip("Stance damage multiplier on the last hit of a multi-hit combo (finisher), like the player's.")]
        [SerializeField, Min(1f)] private float _finisherStanceMultiplier = 1.5f;

        public IReadOnlyList<EquipableItemSO> StartingEquipment => _startingEquipment;

        /// <summary>Humanoid: entity base + wielded weapon stance, × finisher on the last hit of a multi-hit combo.
        /// Knockdown only with a weapon that can knock down (fists never).</summary>
        public override float ResolveAttackStance(int step, int hits, WeaponSO wielded, out bool canKnockDown)
        {
            canKnockDown = wielded != null && wielded.ResolvedCanKnockDown;
            bool isFinisher = hits > 1 && step >= hits;
            return StanceMath.ComputeHumanoidStanceDamage(AttackStanceDamage,
                wielded != null ? wielded.ResolvedStanceDamage : 0f, isFinisher, _finisherStanceMultiplier);
        }

#if UNITY_EDITOR
        private const string DEFAULT_WITNESS_PROFILE = "WitnessProfile_Humanoid";

        // New NPC assets start with the shared humanoid witness profile.
        private void Reset()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"{DEFAULT_WITNESS_PROFILE} t:{nameof(WitnessProfileSO)}"))
            {
                var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<WitnessProfileSO>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (profile == null || profile.name != DEFAULT_WITNESS_PROFILE) continue;
                _witnessProfile = profile;
                return;
            }
        }
#endif
    }
}
