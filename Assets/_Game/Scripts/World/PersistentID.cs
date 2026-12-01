using System.Collections.Generic;
using _Game.ScriptableObjects.Entities;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Marks a world entity as permanently tracked by WorldStateManager.
    /// On Awake: checks if this entity was previously killed and deactivates silently if so.
    /// Call RegisterDeath(playerCredited) when the entity is killed — before playing death effects.
    /// Every world enemy, NPC, and container MUST have this component with a KilledFact assigned.
    /// Story 2.8: Initial implementation.
    /// MIGRATION NOTE: The previous _guid string field has been replaced by _killedFact.
    /// Existing PersistentID instances will need a KilledFact asset created and assigned.
    /// </summary>
    public class PersistentID : MonoBehaviour
    {
        private const string TAG = "[WorldState]";

        [SerializeField] private KilledFact _killedFact;
        
        [SerializeField] private Entity entityType;
        public Entity Entity => entityType;
        public KilledFact KilledFact => _killedFact;

        // Enabled NPC instances by NPCEntity, in enable order (spec-pickpocket-npc-lacks-item-fact: NpcLacksItemFact reads
        // the NPC's live inventory). Monsters share their Entity assets and are not registered. The first live instance
        // answers; the next takes over when it goes (a reload enables the new instance before the old one is disabled).
        private static readonly FirstActiveRegistry<Entity, PersistentID> s_active = new FirstActiveRegistry<Entity, PersistentID>();
        private static readonly HashSet<Entity> s_warnedShared = new HashSet<Entity>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_active.Clear();
            s_warnedShared.Clear();
        }

        /// <summary>The enabled instance of NPC <paramref name="entity"/>, if one is loaded (null / non-NPC entity → false).</summary>
        public static bool TryGetActive(Entity entity, out PersistentID instance)
        {
            instance = null;
            return entity != null && s_active.TryGetFirst(entity, p => p != null, out instance); // Unity null: destroyed
        }

        private void OnEnable()
        {
            if (!(entityType is Game.NPC.NPCEntity)) return;
            if (!s_active.Add(entityType, this) && s_warnedShared.Add(entityType))
                GameLog.Warn(TAG, $"{gameObject.name}: entity '{entityType.name}' is enabled on another GameObject too — " +
                                  "NpcLacksItemFact reads the first one");
        }

        private void OnDisable()
        {
            if (entityType is Game.NPC.NPCEntity) s_active.Remove(entityType, this);
        }

        private void Awake()
        {
            if (_killedFact == null)
            {
                GameLog.Error(TAG, $"PersistentID on {gameObject.name} has no KilledFact assigned — entity will not be tracked");
                return;
            }

            if (entityType is Game.NPC.NPCEntity npc && npc.KilledFact != _killedFact)
                GameLog.Warn(TAG, $"{gameObject.name}: NPCEntity '{npc.name}' KilledFact ({(npc.KilledFact != null ? npc.KilledFact.name : "none")}) differs from PersistentID ({_killedFact.name}) — ownership liveness will be wrong");
        }

		private void Start()
        {
            if (!enabled) return;

            if (WorldStateManager.Instance == null)
            {
                GameLog.Warn(TAG, $"WorldStateManager not found — PersistentID check skipped for {gameObject.name}");
                return;
            }

            if (WorldStateManager.Instance.IsKilled(_killedFact))
                gameObject.SetActive(false);
        }

        /// <summary>
        /// Call when this entity is killed. Registers the kill in WorldStateManager
        /// and raises the OnEntityKilled event channel if assigned. <paramref name="playerCredited"/> = the player
        /// earns the kill XP (spec-kill-xp-credit-assist); the kill is recorded either way.
        /// </summary>
        public void RegisterDeath(bool playerCredited)
        {
            if (_killedFact == null)
            {
                GameLog.Error(TAG, $"RegisterDeath called on {gameObject.name} but KilledFact is not assigned — kill ignored");
                return;
            }

            WorldStateManager.Instance?.RegisterKill(_killedFact, entityType, playerCredited);
        }

        /// <summary>
        /// Call when a knockout credited to the player (own blow, Friendly blow or assist) knocks this entity out.
        /// The first knockout per identity raises the
        /// OnEntityKnockedOut reward event (knockout XP); WorldStateManager ignores later ones.
        /// </summary>
        public void RegisterKnockout()
        {
            if (_killedFact == null)
            {
                GameLog.Warn(TAG, $"RegisterKnockout called on {gameObject.name} but KilledFact is not assigned — knockout reward ignored");
                return;
            }

            WorldStateManager.Instance?.RegisterKnockout(_killedFact, entityType);
        }
    }
}
