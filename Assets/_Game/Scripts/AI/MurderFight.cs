using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Factions;
using Game.NPC;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// The pending murder of a region (spec-murder-fight): the player's execute seen by anyone starts a fight to the death,
    /// and the crime is only decided when that fight ends. Holds the victims (every later execute and every NPC the player
    /// kills while pending join them) and the witnesses who fight or flee (<see cref="MurderFightRules"/>). A witness's
    /// 0-HP blow downs the player for execution; the nearest free fighter walks up and stomps. Once no witness hunts or
    /// runs from the player any more, the murder is final when one of them lives (each death becomes a fine record owned by
    /// the victim's catalog factions and the area law, spec-fine-records), else no crime. Saved through the fight record. One per region scene (StartingTown
    /// <c>AreaRules</c>); a region without one keeps the immediate rule of <c>EntityHealth.Execute</c>.
    /// </summary>
    public class MurderFight : MonoBehaviour, IFightRecordParticipant
    {
        private const string TAG = "[Murder]";

        [Tooltip("murderExecutionTimeout: how long the downed player waits for an executioner before he dies anyway.")]
        [SerializeField] private CombatConfigSO _combatConfig;

        /// <summary>The enabled murder fight of the loaded region, or null (immediate rule).</summary>
        public static MurderFight Current { get; private set; }

        private static readonly List<MurderFight> _enabled = new();

        private sealed class Victim
        {
            public EntityHealth health; // null once restored from a save (the body is only a key then)
            public string key;
            public string name;
            public NPCEntity npc;
            public string displayName; // its fine record's name (NPCEntity.entityName), null = unnamed
            public string lawFactionId; // the area law that owns the death too, read when it joined; null = none
            public readonly List<string> factionIds = new();
        }

        private readonly List<Victim> _victims = new();
        private readonly List<EntityBrain> _witnesses = new();
        private readonly List<EntityBrain> _failedExecutioners = new();
        private EntityBrain _executioner;
        private bool _wasAwaiting;
        private float _downedElapsed;

        /// <summary>A murder is pending here: it has a victim.</summary>
        public bool IsPending => _victims.Count > 0;

        public int VictimCount => _victims.Count;
        public int WitnessCount => _witnesses.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            _enabled.Clear();
            _quitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        // Leaving play / quitting: the session ends, nothing is settled (no faction change on the way out).
        private static bool _quitting;
        private static void OnQuitting() => _quitting = true;

        // ── Static reads (brains, perception, player health) ──────────────────

        /// <summary>
        /// <paramref name="member"/> hunts (or runs from) the player now: a reporting witness of the pending murder, and the
        /// player is up (never while he lies down — the executioner alone goes to him).
        /// </summary>
        public static bool IsHunting(FactionMember member)
        {
            if (member == null || !member.ReportsMurder || Current == null || !Current.IsPending) return false;
            FactionMember player = TargetRegistry.Player;
            return player != null && player.Damageable != null && !player.Damageable.IsDead &&
                   !player.Damageable.IsUnconscious;
        }

        /// <summary>
        /// The 0-HP blow of <paramref name="attacker"/> downs the player for execution instead of killing him. Never without
        /// a config (no execution timeout): the blow kills.
        /// </summary>
        public static bool ShouldDownPlayerForExecution(FactionMember attacker, bool swimming) =>
            Current != null && Current._combatConfig != null && MurderFightRules.ShouldDownForExecution(Current.IsPending,
                attacker != null && attacker.ReportsMurder, swimming);

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void OnEnable()
        {
            if (_combatConfig == null) GameLog.Warn(TAG, $"{name}: no CombatConfigSO — a witness's 0-HP blow kills (no execution)");
            Register(this);
            FightRecord.Register(this);
        }

        private void OnDisable()
        {
            FightRecord.Unregister(this);
            Unregister(this);
            if (!IsPending) return;
            // Region left: a load restores its own record; anything else settles the murder at once.
            if (_quitting) { _victims.Clear(); _witnesses.Clear(); EndDowning(); return; }
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) Clear("load");
            else Finish(AnyWitnessAlive() ? MurderOutcome.Final : MurderOutcome.NoCrime, "region unloaded");
        }

        internal static void Register(MurderFight fight)
        {
            if (fight == null || _enabled.Contains(fight)) return;
            _enabled.Add(fight);
            if (Current != null && Current != fight)
            {
                GameLog.Warn(TAG, $"{fight.name}: a second murder fight is enabled while {Current.name} is — {Current.name} kept");
                return;
            }
            Current = fight;
        }

        internal static void Unregister(MurderFight fight)
        {
            if (fight == null) return;
            _enabled.Remove(fight);
            if (Current != fight) return;
            Current = null;
            for (int i = 0; i < _enabled.Count && Current == null; i++)
                if (_enabled[i] != null) Current = _enabled[i];
        }

        // ── Murder and kills ──────────────────────────────────────────────────

        /// <summary>
        /// The player executed <paramref name="victim"/> (already dead) in front of <paramref name="witnesses"/> (read at
        /// the execute). Each new witness gets its role; one who already holds a role keeps it. Unseen (no reporting
        /// witness) and nothing pending: no crime. Otherwise the victim joins the pending murder.
        /// </summary>
        public void OnMurder(EntityHealth victim, FactionMember killer, List<EntityBrain> witnesses)
        {
            if (victim == null || killer == null || !killer.IsPlayer) return;
            int joined = 0;
            if (witnesses != null)
            {
                for (int i = 0; i < witnesses.Count; i++)
                {
                    EntityBrain brain = witnesses[i];
                    if (brain == null) continue;
                    if (_witnesses.Contains(brain))
                    {
                        // Already a witness, back to its routine: it sees another one and hunts (or runs) again.
                        if (!brain.IsHuntingMurderer(killer)) brain.JoinMurder(brain.MurderRole, killer, bark: true);
                        joined++;
                        continue;
                    }
                    MurderRole role = brain.ClassifyMurderWitness(victim);
                    GameLog.Info(TAG, $"{brain.name} saw the murder of {victim.name} — {role}");
                    if (!MurderFightRules.Reports(role)) continue;
                    _witnesses.Add(brain);
                    brain.JoinMurder(role, killer, bark: true);
                    joined++;
                }
            }
            if (!IsPending && joined == 0)
            {
                GameLog.Info(TAG, $"{victim.name} murdered unseen (no witness fights or flees) — no crime");
                return;
            }
            AddVictim(victim);
        }

        /// <summary>
        /// Any death (<c>EntityHealth.Die</c>): while a murder is pending, an NPC the player kills joins it, unless it was
        /// hostile to him.
        /// </summary>
        public void OnKilled(EntityHealth victim, FactionMember killer)
        {
            if (!IsPending || victim == null || killer == null || !killer.IsPlayer) return;
            FactionMember member = victim.GetComponent<FactionMember>();
            if (member == null || member.Faction == null) return;
            if (PlayerRelationship.IsHostileTo(member.Faction, killer.Faction)) return;
            AddVictim(victim);
        }

        private void AddVictim(EntityHealth victim)
        {
            for (int i = 0; i < _victims.Count; i++)
                if (_victims[i].health == victim) return;
            var entry = new Victim { health = victim, name = victim.name };
            PersistentID id = victim.GetComponent<PersistentID>();
            var fact = id != null ? id.KilledFact : null;
            entry.key = fact != null && !string.IsNullOrEmpty(fact.EntityGuid) ? fact.EntityGuid : null;
            if (entry.key != null)
                for (int i = 0; i < _victims.Count; i++)
                    if (_victims[i].key == entry.key) return;
            entry.npc = id != null ? id.Entity as NPCEntity : null;
            if (entry.npc != null && !string.IsNullOrEmpty(entry.npc.entityName)) entry.displayName = entry.npc.entityName;

            PlayerFactionState state = FactionState;
            if (state != null)
            {
                var factions = new List<FactionSO>(2);
                if (entry.npc != null) ShunnedRules.AddNpcFactions(entry.npc, factions);
                else
                {
                    FactionMember member = victim.GetComponent<FactionMember>();
                    if (member != null && member.Faction != null) factions.Add(member.Faction);
                }
                foreach (FactionSO f in factions)
                    if (state.IsListed(f) && !string.IsNullOrEmpty(f.FactionId)) entry.factionIds.Add(f.FactionId);
                // The law of the area where it happened owns the death too, unless it is the victim's enemy.
                FactionSO law = AreaLaw.CurrentLaw;
                if (law != null && state.IsListed(law) && !string.IsNullOrEmpty(law.FactionId) &&
                    !MurderRules.IsLawEnemyOfVictim(law, factions, state.AreFactionsHostile))
                    entry.lawFactionId = law.FactionId;
            }
            _victims.Add(entry);
            GameLog.Info(TAG, $"{victim.name} joins the pending murder ({_victims.Count} death(s), {_witnesses.Count} witness(es))");
        }

        // ── Each frame: executioner, then settling ────────────────────────────

        private void Update()
        {
            if (!IsPending) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null || player.Damageable == null || player.Damageable.IsDead) return; // game over: nothing to decide
            _witnesses.RemoveAll(w => w == null);

            IExecutionVictim downed = player.Damageable as IExecutionVictim;
            bool awaiting = downed != null && downed.IsAwaitingExecution;
            if (awaiting)
            {
                if (!_wasAwaiting)
                {
                    _wasAwaiting = true;
                    _downedElapsed = 0f;
                    _failedExecutioners.Clear();
                    _executioner = null;
                    GameLog.Info(TAG, "The player is down — a fighter comes to execute him");
                }
                TickExecution(player, downed);
                return;
            }
            if (_wasAwaiting) EndDowning();
            // Knocked out by someone else (or a normal knockout after a failed execution): nothing settles while he lies.
            if (player.Damageable.IsUnconscious) return;

            bool hunting = false;
            for (int i = 0; i < _witnesses.Count && !hunting; i++) hunting = _witnesses[i].IsHuntingMurderer(player);
            MurderOutcome outcome = MurderFightRules.Settle(false, hunting, AnyWitnessAlive());
            if (outcome != MurderOutcome.Pending) Finish(outcome, "every witness has lost the player");
        }

        private void TickExecution(FactionMember player, IExecutionVictim downed)
        {
            _downedElapsed += Time.deltaTime;
            if (_executioner != null && !_executioner.IsExecutingPlayer)
            {
                GameLog.Info(TAG, $"{_executioner.name} could not finish the execution — the next fighter comes");
                _failedExecutioners.Add(_executioner);
                _executioner = null;
            }

            EntityBrain candidate = null;
            float best = float.MaxValue;
            bool anyAble = false;
            for (int i = 0; i < _witnesses.Count; i++)
            {
                EntityBrain brain = _witnesses[i];
                // A fighter that already failed this downing isn't asked again, so it doesn't keep him waiting either.
                if (brain.MurderRole != MurderRole.Fight || !brain.isActiveAndEnabled || !brain.IsConsciousAlive ||
                    _failedExecutioners.Contains(brain)) continue;
                anyAble = true;
                if (_executioner != null || !brain.CanBeginExecutingPlayer) continue;
                float d = (brain.transform.position - player.Transform.position).sqrMagnitude;
                if (d < best) { best = d; candidate = brain; }
            }

            float timeout = _combatConfig != null ? _combatConfig.murderExecutionTimeout : 0f; // no config: never downed
            switch (MurderFightRules.Downed(_executioner != null, candidate != null, anyAble, _downedElapsed, timeout))
            {
                case ExecutionStep.Assign:
                    if (candidate.BeginExecutingPlayer(player)) _executioner = candidate;
                    else _failedExecutioners.Add(candidate);
                    break;
                case ExecutionStep.Recover:
                    GameLog.Info(TAG, "No fighter left to execute the player");
                    downed.RecoverFromExecution();
                    EndDowning();
                    break;
                case ExecutionStep.Die:
                    GameLog.Info(TAG, $"No one reached the downed player in {timeout:0} s — he dies");
                    if (_executioner != null) _executioner.AbortExecutingPlayer("timeout");
                    if (player.Damageable is IExecutable executable) executable.Execute(null);
                    EndDowning();
                    break;
            }
        }

        private void EndDowning()
        {
            _wasAwaiting = false;
            _executioner = null;
            _failedExecutioners.Clear();
            _downedElapsed = 0f;
        }

        private bool AnyWitnessAlive()
        {
            for (int i = 0; i < _witnesses.Count; i++)
                if (_witnesses[i] != null && _witnesses[i].IsAliveForMurder) return true;
            return false;
        }

        private static PlayerFactionState FactionState =>
            WorldStateManager.Instance != null ? WorldStateManager.Instance.Factions : null;

        // Final: every death becomes one fine record (its owners: the victim's catalog factions + the area law, spec-fine-records);
        // then the murder clears either way and the witnesses go back to their lives (no attack on sight).
        private void Finish(MurderOutcome outcome, string reason)
        {
            if (outcome == MurderOutcome.Final)
            {
                GameLog.Info(TAG, $"The murder is final ({reason}): {_victims.Count} death(s) recorded");
                PlayerFactionState state = FactionState;
                if (state == null) GameLog.Info(TAG, "No faction state (no WorldStateManager) — no consequence");
                else
                    foreach (Victim victim in _victims) Record(state, victim);
            }
            else GameLog.Info(TAG, $"No crime ({reason}): no witness of the murder lives");
            Clear(outcome.ToString());
        }

        private static void Record(PlayerFactionState state, Victim victim)
        {
            var factions = new List<FactionSO>(victim.factionIds.Count);
            FactionCatalogSO catalog = state.Catalog;
            foreach (string id in victim.factionIds)
            {
                FactionSO f = catalog != null ? catalog.FindById(id) : null;
                if (f != null) factions.Add(f);
                else GameLog.Warn(TAG, $"{victim.name}: faction '{id}' is no longer in the catalog — skipped");
            }
            FactionSO law = null;
            if (!string.IsNullOrEmpty(victim.lawFactionId))
            {
                law = catalog != null ? catalog.FindById(victim.lawFactionId) : null;
                if (law == null) GameLog.Warn(TAG, $"{victim.name}: law faction '{victim.lawFactionId}' is no longer in the catalog — skipped");
            }
            List<FactionSO> owners = state.RecordWitnessedMurder(factions, law, victim.displayName);
            if (owners.Count == 0)
            {
                GameLog.Info(TAG, $"{victim.name}: no catalog faction and no area law owns the death — no consequence");
                return;
            }
            foreach (FactionSO faction in owners)
            {
                NPCEntity authority = faction.AuthorityNpc;
                bool authorityDead = authority != null && (authority == victim.npc ||
                    (authority.KilledFact != null && WorldStateManager.Instance.IsKilled(authority.KilledFact)));
                if (authority == null || authorityDead)
                    GameLog.Info(TAG, $"'{faction.name}' shuns the player for the murder of {victim.name}, and no living authority NPC can take the fine");
            }
        }

        private void Clear(string reason)
        {
            if (_executioner != null) _executioner.AbortExecutingPlayer("the murder is over");
            // Downed and the murder ends (region unloaded): nobody comes, he gets up like after a knockout.
            FactionMember player = TargetRegistry.Player;
            if (player != null && player.Damageable is IExecutionVictim downed && downed.IsAwaitingExecution)
                downed.RecoverFromExecution();
            for (int i = 0; i < _witnesses.Count; i++)
                if (_witnesses[i] != null) _witnesses[i].LeaveMurder();
            if (_victims.Count > 0 || _witnesses.Count > 0) GameLog.Info(TAG, $"Pending murder cleared ({reason})");
            _witnesses.Clear();
            _victims.Clear();
            EndDowning();
        }

        // ── Fight record ──────────────────────────────────────────────────────

        void IFightRecordParticipant.CaptureFight(FightSaveData record)
        {
            if (!IsPending) return;
            var data = new MurderSaveData();
            foreach (Victim victim in _victims)
            {
                if (victim.key == null)
                {
                    GameLog.Warn(TAG, $"{victim.name} has no KilledFact GUID — its death isn't saved with the murder");
                    continue;
                }
                var saved = new MurderVictimSaveData { key = victim.key, displayName = victim.displayName, lawFactionId = victim.lawFactionId };
                saved.factionIds.AddRange(victim.factionIds);
                data.victims.Add(saved);
            }
            foreach (EntityBrain brain in _witnesses)
            {
                if (brain == null || !brain.IsAliveForMurder) continue; // a dead witness decides nothing any more
                MurderWitnessSaveData saved = brain.CaptureMurderWitness();
                if (saved != null) data.witnesses.Add(saved);
            }
            if (data.victims.Count > 0) record.murder = data;
        }

        void IFightRecordParticipant.RestoreFight(FightSaveData record)
        {
            Clear("load");
            MurderSaveData data = record.murder;
            if (data == null || data.victims == null || data.victims.Count == 0) return;
            foreach (MurderVictimSaveData saved in data.victims)
            {
                if (saved == null || string.IsNullOrEmpty(saved.key)) continue;
                var victim = new Victim
                {
                    key = saved.key, name = saved.displayName ?? saved.key, displayName = saved.displayName,
                    lawFactionId = saved.lawFactionId
                };
                if (saved.factionIds != null) victim.factionIds.AddRange(saved.factionIds);
                _victims.Add(victim);
            }
            if (data.witnesses != null)
                foreach (MurderWitnessSaveData saved in data.witnesses)
                {
                    if (saved == null) continue;
                    MurderRole role = MurderFightRules.ParseRole(saved.role);
                    EntityBrain brain = EntityBrain.FindByFightKey(saved.key);
                    if (brain == null || !MurderFightRules.Reports(role) || !brain.IsAliveForMurder)
                    {
                        GameLog.Warn(TAG, $"Saved murder witness '{saved.key}' is missing or dead — skipped");
                        continue;
                    }
                    _witnesses.Add(brain);
                    brain.RestoreMurderWitness(role, saved);
                }
            GameLog.Info(TAG, $"Pending murder restored: {_victims.Count} death(s), {_witnesses.Count} witness(es)");
        }

    }
}
