using Game.Core;
using UnityEngine;

namespace Game.AI
{
    // Save in combat (spec-save-in-combat): a brain engaging or attacking the player writes where it stands, its health and
    // how it fights into the fight record; on load it goes back there and brawls the player again. No brain state is saved.
    public partial class EntityBrain
    {
        /// <summary>Engaging or attacking <paramref name="member"/> (a Warning or a search is not a fight to record).</summary>
        public bool IsInFightWith(FactionMember member) =>
            IsFighting(member) && (_state == EntityState.Engaging || _state == EntityState.Attacking);

        // Same key as SaveableObject: the entity's KilledFact GUID.
        private string FightRecordKey
        {
            get
            {
                var fact = _persistentID != null ? _persistentID.KilledFact : null;
                return fact != null && !string.IsNullOrEmpty(fact.EntityGuid) ? fact.EntityGuid : null;
            }
        }

        void IFightRecordParticipant.CaptureFight(FightSaveData record)
        {
            FactionMember player = TargetRegistry.Player;
            if (_entityHealth == null || !IsInFightWith(player)) return;
            string key = FightRecordKey;
            if (key == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} fights the player but has no KilledFact GUID — its fight isn't saved");
                return;
            }
            // On a ladder: the end it would stand at, a spot in mid-air can't be loaded back.
            Vector3 position = _ladders != null && _ladders.TryGetStandPoint(out Vector3 floor) ? floor : transform.position;
            record.fighters.Add(new FighterSaveData
            {
                key = key,
                position = SVector3.From(position),
                rotation = SQuaternion.From(transform.rotation),
                health = _entityHealth.CurrentHealth,
                fists = _armament != null && _armament.FistsRequested,
                solo = IsSoloFight(_soloFightTarget, player)
            });
        }

        void IFightRecordParticipant.RestoreFight(FightSaveData record)
        {
            string key = FightRecordKey;
            if (key == null || record.fighters == null) return;
            FighterSaveData saved = record.fighters.Find(f => f != null && f.key == key);
            if (saved == null) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null || _entityHealth == null || _entityHealth.IsDead || _entityHealth.IsUnconscious) return;

            // Every Start ran: the routine has snapped it home (a sleeper lies in bed). The brawl first, since it gets a
            // sleeper up at his bed's approach; then back to where it fought, at its saved health.
            if (!IsFighting(player)) // the arena may have started it already
            {
                if (_rest != null) _rest.StandUp(); // loaded into a fight: no get-up hold
                if (StartBrawl(player, saved.fists, saved.solo))
                    GameLog.Info(TAG, $"{gameObject.name} resumes its fight with the player (load)");
                else
                    GameLog.Warn(TAG, $"{gameObject.name} can't resume its fight with the player after the load");
            }
            PlaceForFightRestore(saved.position.To(), saved.rotation.To());
            _previousHealth = 0f; // below any restored value: never read as a drop, even when the brawl couldn't start
            _entityHealth.RestoreHealth(saved.health);
            _previousHealth = _entityHealth.CurrentHealth;
        }

        // On the NavMesh near the saved spot (it may have stood on a ledge or a prop); an off-mesh spot the agent can't
        // reach would be undone by the agent next frame, so it stays where the routine put it, with a warning.
        private void PlaceForFightRestore(Vector3 position, Quaternion rotation)
        {
            transform.rotation = rotation;
            if (_agent == null || !_agent.isActiveAndEnabled)
            {
                transform.position = position;
                return;
            }
            if (_agent.Warp(position)) return;
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, FIGHT_RESTORE_SAMPLE_RADIUS,
                    UnityEngine.AI.NavMesh.AllAreas) && _agent.Warp(hit.position)) return;
            GameLog.Warn(TAG, $"{gameObject.name}: saved fight spot {position} is off the NavMesh — fights from where it stands");
        }

        // Structural (how far a saved spot may lie off the mesh), not a gameplay tunable.
        private const float FIGHT_RESTORE_SAMPLE_RADIUS = 2f;
    }
}
