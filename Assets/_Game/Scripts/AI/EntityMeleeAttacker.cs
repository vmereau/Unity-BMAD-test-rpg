using System.Collections.Generic;
using Game.Animations;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Owner-agnostic AI melee attacker on the entity root (same GO as <see cref="EntityBrain"/> /
    /// <see cref="FactionMember"/>). Owns named <see cref="WeaponHitbox"/>es (bone-attached for
    /// creatures, weapon-attached for humanoids) and opens/closes them from <c>HitboxEnable(id)</c> /
    /// <c>HitboxDisable(id)</c> animation events routed by <see cref="EntityAnimationEventReceiver"/>.
    /// Hits are filtered by faction hostility, then resolved like the player:
    /// <c>TryReceiveHit → TakeDamage</c> only on <see cref="HitResult.NotBlocked"/>.
    /// Damage comes from the brain (<see cref="BeginAttack"/>), not the hitbox. Dedupe stays in
    /// <see cref="WeaponHitbox"/> — one hit per target per window; two hitboxes open at once can each
    /// hit the same target once.
    /// Humanoid reuse path: register the equipped weapon's <see cref="WeaponHitbox"/> at runtime
    /// (<see cref="RegisterHitbox"/>, e.g. id <c>Weapon</c>); the player's parameterless clip events
    /// arrive as an empty id, which opens every hitbox.
    /// Combos: the brain rolls the hit count (<see cref="BeginAttack(float, int, Transform)"/>, clamped to the
    /// driver's <see cref="AIAnimationDriver.MaxComboSteps"/>); step 1 is the driver's TriggerAttack,
    /// steps 2..N are requested on <see cref="OnComboWindowOpen"/>. Each step's clip opens its own window,
    /// so every hit can damage the target once (damage per hit).
    /// The attack ends when the animator's active attack-state count (SMB enter/exit) returns to 0 —
    /// crossfades between combo states overlap enter(next) before exit(previous), keeping the attack alive.
    /// </summary>
    public class EntityMeleeAttacker : MonoBehaviour, IMeleeThreat
    {
        private const string TAG = "[AI]";
        // Rooting grace between the attack trigger and the attack state's enter (transition still pending).
        private const float PENDING_SWING_GRACE = 0.5f;
        // Safety net: an attack-state count leaked by a missed exit (Animator rebind / disabled) must not root forever.
        private const float SWING_TIMEOUT = 4f;

        [System.Serializable]
        public struct NamedHitbox
        {
            public string Id;
            public WeaponHitbox Hitbox;
        }

        [Tooltip("Hitboxes opened by HitboxEnable(id) animation events. An event with an empty id opens all.")]
        [SerializeField] private List<NamedHitbox> _hitboxes = new();
        [Tooltip("Plays attack/combo steps. Auto-resolved on the same GO if null.")]
        [SerializeField] private AIAnimationDriver _animationDriver;
        [Tooltip("Kick values (CombatConfigSO [Kick]: damage ×, stance, the player's stamina drain). Empty = this entity " +
                 "can't kick (BeginKick refuses).")]
        [SerializeField] private CombatConfigSO _combatConfig;

        [Header("Audio")]
        [Tooltip("Shared combat cues (hit / block / perfect block at the contact point). Empty = silent.")]
        [SerializeField] private CombatAudioSO _combatAudio;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [Tooltip("Whoosh when a swing commits (its first hit window opens): the wielded weapon's archetype swing, the unarmed " +
                 "swing for fists and kicks. On for humanoids; off for monsters, which have no swing cue of their own.")]
        [SerializeField] private bool _swingSounds;

        [Header("Hit feedback")]
        [Tooltip("Melee contact (hit / block / parry) → hit-stop + camera impulse. Raised for every target; the player's " +
                 "CombatImpactFeedback ignores NPC-vs-NPC contacts. Empty = none.")]
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;
        [Tooltip("Hit effect (blood / sparks) at the contact point, raised with the hit sound — melee and this entity's " +
                 "arrows (EntityArcher). Empty = none.")]
        [SerializeField] private GameEventSO_HitEffectRequest _onHitEffectRequested;

        public float CurrentDamage { get; private set; }
        public bool IsAttacking { get; private set; }
        public IReadOnlyList<NamedHitbox> Hitboxes => _hitboxes;
        public bool IsInAttackState => _activeAttackStates > 0;
        public int ComboStep => _combo.CurrentStep;
        public int ComboHits => _combo.TotalHits;


        /// <summary>
        /// True once a hit window opened in the current attack state — the swing is committed, the brain stops turning toward
        /// the target (the player's wind-up steering rule, spec-ai-attack-root-and-step). Re-opened by every attack-state enter.
        /// </summary>
        public bool IsAttackCommitted { get; private set; }

        /// <summary>
        /// Speed of the attack clip right now (spec-npc-heavy-blow-tells): the style's <c>finisherWindUpSpeed</c> from the
        /// finisher's state enter until its hit window opens, else 1. The forward step runs at the same speed.
        /// </summary>
        public float WindUpSpeed { get; private set; } = 1f;

        /// <summary>Who the current attack is aimed at (set by <see cref="BeginAttack(float, int, Transform)"/>); the
        /// forward step stops short of it. Null = no target distance check.</summary>
        public Transform AttackTarget { get; private set; }

        /// <summary>
        /// True while the brain must keep the entity rooted (spec-ai-attack-root-and-step): an attack is running and its state
        /// is playing (or its trigger was just set and the state hasn't entered yet), bounded by a timeout since the last
        /// attack start / state enter so a leaked attack-state count never freezes the entity.
        /// </summary>
        public bool IsInSwing => IsAttacking
            && (IsInAttackState || Time.time - _swingEventTime < PENDING_SWING_GRACE)
            && Time.time - _swingEventTime < SWING_TIMEOUT;

        /// <summary><see cref="IMeleeThreat"/>: a swing a defender can read = <see cref="IsInSwing"/>.</summary>
        public bool IsMeleeAttacking => IsInSwing;
        /// <summary><see cref="IMeleeThreat"/>: = <see cref="IsAttackCommitted"/> (re-opens per combo step).</summary>
        public bool IsMeleeCommitted => IsAttackCommitted;

        /// <summary>Non-hostile target this entity may hit anyway (owner attacking a trespasser in a highly restricted
        /// area). Set / cleared by <see cref="EntityBrain"/>; null = faction rules only.</summary>
        public FactionMember AggroTarget { get; private set; }

        public void SetAggroTarget(FactionMember target) => AggroTarget = target;

        /// <summary>A training partner (spec-arena-sparring): blows on him land, stagger and sound as usual but take no health.
        /// Set by <see cref="EntityBrain"/> for a brawl with pulled blows, cleared when it leaves combat.</summary>
        public FactionMember PulledTarget { get; private set; }

        public void SetPulledTarget(FactionMember target) => PulledTarget = target;

        private float DamageTo(IDamageable target) =>
            PulledTarget != null && target is Component component && FactionMember.Of(component.gameObject) == PulledTarget
                ? 0f : CurrentDamage;

        /// <summary>Weapon in hand for stance / knockdown (set by <see cref="NpcArmament"/>); null = fists / monster.</summary>
        public WeaponSO WieldedWeapon { get; private set; }

        public void SetWieldedWeapon(WeaponSO weapon) => WieldedWeapon = weapon;

        private FactionMember _knockedOutVictim;

        /// <summary>
        /// The target the last landed hit knocked out (conscious → unconscious inside that hit), then cleared. Read by
        /// <see cref="EntityBrain"/> when its target goes down, so only the NPC that delivered the knockout loots it.
        /// </summary>
        public FactionMember TakeKnockedOutVictim()
        {
            FactionMember victim = _knockedOutVictim;
            _knockedOutVictim = null;
            return victim;
        }

        private EntityStance _stance;
        private PersistentID _persistentID;
        private readonly HashSet<string> _warnedUnknownIds = new();
        private FactionMember _selfFactionMember; // same-GO FactionMember, resolved in Awake
        private readonly AttackComboPlan _combo = new();
        private int _activeAttackStates;
        private EntityAttackStep _attackStep; // optional (humanoids) — forward step of each attack state
        private float _swingEventTime = float.NegativeInfinity; // Time.time of the last BeginAttack / attack-state enter
        private bool _isKick; // the attack in progress is a kick: its hits resolve through KickRules
        private bool _warnedCannotKick;
        private float _lastKickTime = float.NegativeInfinity; // Time.time at the last kick's start (kickCooldown)

        private void Awake()
        {
            _selfFactionMember = GetComponent<FactionMember>();
            // No warning when missing — driverless setups (tests) are valid and play single hits.
            if (_animationDriver == null) _animationDriver = GetComponent<AIAnimationDriver>();
            _stance = GetComponent<EntityStance>();        // optional — perfect block deals no stance damage without it
            _persistentID = GetComponent<PersistentID>();
            _attackStep = GetComponent<EntityAttackStep>(); // optional — monsters attack in place
            if (_selfFactionMember == null)
                GameLog.Warn(TAG, $"{gameObject.name}: EntityMeleeAttacker has no FactionMember — hits land on any target with a FactionMember");

            var seenIds = new HashSet<string>();
            foreach (NamedHitbox entry in _hitboxes)
            {
                if (entry.Hitbox == null)
                {
                    GameLog.Warn(TAG, $"{gameObject.name}: hitbox '{entry.Id}' is not assigned — skipped");
                    continue;
                }
                if (!seenIds.Add(entry.Id ?? string.Empty))
                    GameLog.Warn(TAG, $"{gameObject.name}: duplicate hitbox id '{entry.Id}'");
                entry.Hitbox.SetOwner(transform);
                entry.Hitbox.OnHit += HandleHit;
            }
        }

        private void OnDisable()
        {
            EndAttack();
            _activeAttackStates = 0;
        }

        private void OnDestroy()
        {
            foreach (NamedHitbox entry in _hitboxes)
                if (entry.Hitbox != null) entry.Hitbox.OnHit -= HandleHit;
        }

        /// <summary>Runtime add (e.g. a humanoid's equipped weapon). Duplicate id → warn and ignore.</summary>
        public void RegisterHitbox(string id, WeaponHitbox hitbox)
        {
            if (hitbox == null) return;
            id ??= string.Empty;
            if (IndexOf(id) >= 0)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: hitbox id '{id}' already registered — ignored");
                return;
            }
            hitbox.SetOwner(transform);
            hitbox.OnHit += HandleHit;
            _hitboxes.Add(new NamedHitbox { Id = id, Hitbox = hitbox });
        }

        /// <summary>True when a hitbox is registered under <paramref name="id"/> (null = "").</summary>
        public bool HasHitbox(string id) => IndexOf(id ?? string.Empty) >= 0;

        /// <summary>Runtime remove — closes the hitbox's window and unsubscribes it.</summary>
        public void UnregisterHitbox(string id)
        {
            int index = IndexOf(id ?? string.Empty);
            if (index < 0) return;
            WeaponHitbox hitbox = _hitboxes[index].Hitbox;
            if (hitbox != null)
            {
                hitbox.Disable();
                hitbox.OnHit -= HandleHit;
            }
            _hitboxes.RemoveAt(index);
        }

        /// <summary>Single-hit attack — see <see cref="BeginAttack(float, int, Transform)"/>.</summary>
        public void BeginAttack(float damage) => BeginAttack(damage, 1);

        /// <summary>
        /// Called by the brain when an attack starts: closes stale windows, stores the per-hit damage and
        /// plans a combo of <paramref name="comboHits"/> (clamped to the driver's MaxComboSteps, 3 with a weapon; no driver → 1).
        /// </summary>
        public void BeginAttack(float damage, int comboHits, Transform target = null)
        {
            CloseAllWindows();
            CurrentDamage = damage;
            IsAttacking = true;
            _isKick = false;
            IsAttackCommitted = false;
            SetWindUpSpeed(1f);
            AttackTarget = target;
            _swingEventTime = Time.time;
            if (_attackStep != null) _attackStep.Stop(); // a step of the previous attack must not run into this one
            _knockedOutVictim = null; // a new swing means the brain saw a valid target: an old knockout is stale
            // Step 4 (the cross punch) only with fists: weapon overrides don't map Attack_4 (spec-arena-fights-3-fighter-ai).
            _combo.Begin(comboHits, AttackComboPlan.MaxSteps(_animationDriver != null ? _animationDriver.MaxComboSteps : 1,
                WieldedWeapon != null));
        }

        /// <summary>
        /// The NPC kick tool (spec-arena-fights-1-kick): one kick at <paramref name="target"/> — <c>Kick_State</c>, the foot
        /// hitbox <c>Kick</c> opened by the clip, health damage <paramref name="baseDamage"/> × <c>kickDamageMultiplier</c>,
        /// and <see cref="KickRules"/> on contact (a regular block takes the full stance damage). When to kick is the
        /// caller's decision (<c>EntityBrain.TryKick</c>). False (nothing started) without a config or a kick hitbox, or
        /// within <c>kickCooldown</c> of the last kick's start.
        /// </summary>
        public bool BeginKick(float baseDamage, Transform target)
        {
            if (_combatConfig == null || !HasHitbox(KICK_HITBOX_ID))
            {
                if (!_warnedCannotKick)
                {
                    _warnedCannotKick = true;
                    GameLog.Warn(TAG, $"{gameObject.name}: cannot kick — no CombatConfigSO or no '{KICK_HITBOX_ID}' hitbox");
                }
                return false;
            }
            if (!KickReady) return false; // cooldown (same checks as the fighter tools read)
            BeginAttack(baseDamage * Mathf.Max(0f, _combatConfig.kickDamageMultiplier), 1, target);
            _isKick = true;
            _lastKickTime = Time.time;
            if (_animationDriver != null) _animationDriver.TriggerKick();
            return true;
        }

        /// <summary>
        /// A kick could start now (spec-arena-fights-3-fighter-ai): a config, a <c>Kick</c> hitbox and the kick off cooldown —
        /// the same checks as <see cref="BeginKick"/>, without the warning.
        /// </summary>
        public bool KickReady => _combatConfig != null && HasHitbox(KICK_HITBOX_ID)
                                 && KickRules.CooldownRemaining(Time.time, _lastKickTime, _combatConfig.kickCooldown) <= 0f;

        /// <summary>Hitbox id the kick clip's events open (the kicking foot, <c>Hitbox_Kick</c> on humanoids).</summary>
        public const string KICK_HITBOX_ID = "Kick";

        /// <summary>
        /// Attack over or interrupted (last state exit, death, disengage) — closes every window, clears the
        /// combo and drops any queued attack trigger. Does not touch the attack-state count, which mirrors
        /// the animator.
        /// </summary>
        public void EndAttack()
        {
            CloseAllWindows();
            IsAttacking = false;
            _isKick = false;
            IsAttackCommitted = false;
            SetWindUpSpeed(1f);
            AttackTarget = null;
            _combo.Reset();
            if (_attackStep != null) _attackStep.Stop();
            if (_animationDriver != null) _animationDriver.CancelAttack();
        }

        /// <summary>
        /// Drops an attack whose hit window has not opened yet: a monster hit during its wind-up does not bite
        /// (spec-monster-bite-tells). Too late once the strike is committed.
        /// </summary>
        public void CancelWindUp()
        {
            if (IsAttacking && !IsAttackCommitted) EndAttack();
        }

        /// <summary>ComboWindowOpen clip event — requests the next combo step while hits remain.</summary>
        public void OnComboWindowOpen()
        {
            if (!IsAttacking) return;
            if (!_combo.TryAdvance(out int next)) return;
            if (_animationDriver != null) _animationDriver.TriggerComboStep(next);
        }

        /// <summary>
        /// The animator controller was swapped (NPC weapon / fists): its states restart without SMB exits, so the attack
        /// ends and the active attack-state count is cleared — a stuck count would block every later attack.
        /// </summary>
        public void ResetAttackStates()
        {
            EndAttack();
            _activeAttackStates = 0;
        }

        /// <summary>
        /// An attack animator state was entered (SMB_EntityAttackState): counts it, re-opens the wind-up steering and starts
        /// the state's forward step (<paramref name="attackIndex"/> 1..3; 0 = no step). This is the first frame of the wind-up: the
        /// entity's attack sound (monsters) and the warning of a heavy blow (humanoids) play here, and a finisher starts
        /// winding up at its style's speed. A stale enter (no attack) only counts.
        /// </summary>
        public void NotifyAttackStateEntered(int attackIndex = 0)
        {
            _activeAttackStates++;
            if (!IsAttacking) return;
            IsAttackCommitted = false;
            _swingEventTime = Time.time;
            SetWindUpSpeed(!_isKick && _combo.IsFinisher ? FinisherWindUpSpeed() : 1f);
            if (_attackStep != null) _attackStep.Begin(attackIndex);
            PlayAttackCue();
            PlayHeavyBlowTell();
        }

        private float FinisherWindUpSpeed()
        {
            CombatStyleSO style = _persistentID != null && _persistentID.Entity != null ? _persistentID.Entity.CombatStyle : null;
            return style != null ? style.finisherWindUpSpeed : 1f;
        }

        private void SetWindUpSpeed(float speed)
        {
            if (Mathf.Approximately(WindUpSpeed, speed)) return;
            // An animator without attack speed (monsters) plays at full speed: the step and this property stay at 1 with it.
            WindUpSpeed = _animationDriver != null && _animationDriver.SetAttackSpeed(speed) ? speed : 1f;
        }

        // The warning of a heavy blow (humanoids: swing sounds on). The kick and the finisher sound different because the answer
        // differs: a normal block stops the finisher, not the kick. Light hits stay silent until their whoosh.
        private void PlayHeavyBlowTell()
        {
            if (!_swingSounds || _onSfxRequested == null || _combatAudio == null) return;
            if (_isKick) _onSfxRequested.Play(_combatAudio.npcKickTell, transform.position, this);
            else if (_combo.IsFinisher) _onSfxRequested.Play(_combatAudio.npcFinisherTell, transform.position, this);
        }

        // The audible half of the tell (Entity.AttackCue, monsters; empty = silent). Emitter = this: every biter is heard.
        private void PlayAttackCue()
        {
            if (_onSfxRequested == null || _persistentID == null || _persistentID.Entity == null) return;
            _onSfxRequested.Play(_persistentID.Entity.AttackCue, transform.position, this);
        }

        /// <summary>An attack animator state was exited — ends the attack when none remain active.</summary>
        public void NotifyAttackStateExited()
        {
            _activeAttackStates = Mathf.Max(0, _activeAttackStates - 1);
            if (_activeAttackStates == 0) EndAttack();
        }

        /// <summary>
        /// Opens the hitbox with <paramref name="id"/>; null/empty = all but the kick foot (weapon clips send <c>""</c>).
        /// The <c>Kick</c> hitbox opens only during a kick (<see cref="BeginKick"/>). Ignored outside an attack.
        /// </summary>
        public void OpenWindow(string id)
        {
            if (!IsAttacking) return;
            if (string.IsNullOrEmpty(id))
            {
                foreach (NamedHitbox entry in _hitboxes)
                    if (entry.Hitbox != null && entry.Id != KICK_HITBOX_ID) entry.Hitbox.Enable();
                CommitSwing(); // the swing is locked in: no more turning toward the target this state
                return;
            }

            if (id == KICK_HITBOX_ID && !_isKick) return; // the kick clip played without BeginKick: no kick damage
            int index = IndexOf(id);
            if (index < 0)
            {
                if (_warnedUnknownIds.Add(id))
                    GameLog.Warn(TAG, $"{gameObject.name}: HitboxEnable('{id}') — no hitbox registered with that id");
                return;
            }
            if (_hitboxes[index].Hitbox == null) return;
            _hitboxes[index].Hitbox.Enable();
            CommitSwing();
        }

        // First hit window of this attack state: the swing commits and, for humanoids, whooshes (once per state, however
        // many hitbox ids the clip opens). NotifyAttackStateEntered re-opens it for the next combo step.
        private void CommitSwing()
        {
            if (IsAttackCommitted) return;
            IsAttackCommitted = true;
            SetWindUpSpeed(1f); // the strike itself is as fast as ever
            if (_swingSounds && _onSfxRequested != null) _onSfxRequested.Play(SwingCue(), transform.position, this);
        }

        /// <summary>
        /// The swing cue of the attack in progress (spec-npc-swing-whooshes): a kick → the unarmed swing; a wielded weapon →
        /// its archetype's swing (null archetype = silent); fists → the unarmed swing. Null without a <c>CombatAudioSO</c>
        /// where the unarmed swing is needed. Played only with swing sounds on.
        /// </summary>
        public SoundCueSO SwingCue()
        {
            if (!_isKick && WieldedWeapon != null)
                return WieldedWeapon.archetype != null ? WieldedWeapon.archetype.swingSound : null;
            return _combatAudio != null ? _combatAudio.unarmedSwing : null;
        }

        /// <summary>Closes the hitbox with <paramref name="id"/>; null/empty = all. Unknown id is silent.</summary>
        public void CloseWindow(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                CloseAllWindows();
                return;
            }
            int index = IndexOf(id);
            if (index >= 0 && _hitboxes[index].Hitbox != null) _hitboxes[index].Hitbox.Disable();
        }

        private void CloseAllWindows()
        {
            foreach (NamedHitbox entry in _hitboxes)
                if (entry.Hitbox != null) entry.Hitbox.Disable();
        }

        private int IndexOf(string id)
        {
            for (int i = 0; i < _hitboxes.Count; i++)
                if ((_hitboxes[i].Id ?? string.Empty) == id) return i;
            return -1;
        }

        private void HandleHit(IDamageable target, HitboxContact contact)
        {
            if (target == null || target.IsDead || !IsAttacking) return;
            if (!IsHostileTarget(target)) return;

            Vector3 hitPoint = contact.Point;
            HitResult result = target.TryReceiveHit(gameObject);
            PlayHitSound(result, hitPoint);
            PlayHitEffect(result, contact.DamageType, target, hitPoint, contact.Velocity);
            RaiseImpact(target, result);
            if (_isKick && result != HitResult.PerfectBlock)
            {
                HandleKickHit(target, result, contact);
                return;
            }
            switch (result)
            {
                case HitResult.PerfectBlock:
                    // Perfect block hits the attacker's stance — never below the stagger threshold (no knockdown).
                    if (_stance != null && _persistentID != null && _persistentID.Entity != null)
                        _stance.ApplyPerfectBlockStanceDamage(_persistentID.Entity.PerfectBlockStanceDamage);
                    GameLog.Info(TAG, $"{gameObject.name} attack perfect-blocked");
                    break;
                case HitResult.Blocked:
                    GameLog.Info(TAG, $"{gameObject.name} attack blocked — no damage");
                    if (TryGetStanceTarget(target, out IStanceTarget blocker))
                        blocker.ApplyBlockedStanceDamage(ResolveStanceDamage(out _));
                    break;
                case HitResult.Dodged:
                    GameLog.Info(TAG, $"{gameObject.name} attack dodged — no damage");
                    break;
                case HitResult.NotBlocked:
                    // Tell the victim's brain who hit it, so its damage reaction engages us, not a bystander.
                    if (target is Component targetComponent &&
                        targetComponent.TryGetComponent(out ISneakAttackTarget victim))
                        victim.NotifyHitBy(gameObject);
                    bool wasUnconscious = target.IsUnconscious;
                    target.TakeDamage(DamageTo(target), gameObject, contact.DamageType);
                    // This blow knocked the target out: the brain may rob it (spec-knockout-gold-looting).
                    if (!wasUnconscious && target.IsUnconscious && target is Component knockedOut)
                        _knockedOutVictim = FactionMember.Of(knockedOut.gameObject);
                    GameLog.Info(TAG, $"{gameObject.name} hit landed at {hitPoint}");
                    // Stance after health, like the player's hits: a lethal or knockout hit skips stance.
                    if (!target.IsDead && !target.IsUnconscious && TryGetStanceTarget(target, out IStanceTarget stanceTarget))
                        stanceTarget.ApplyStanceDamage(ResolveStanceDamage(out bool canKnockDown), canKnockDown);
                    break;
            }
        }

        // A kick that landed or met a regular block (KickRules): health only when landed; the full kick stance with knockdown
        // either way, and the target's stamina (the player) drained. A parry goes through the usual PerfectBlock branch.
        private void HandleKickHit(IDamageable target, HitResult result, HitboxContact contact)
        {
            KickOutcome kick = KickRules.Resolve(result);
            if (kick.DealsHealthDamage)
            {
                if (target is Component targetComponent && targetComponent.TryGetComponent(out ISneakAttackTarget victim))
                    victim.NotifyHitBy(gameObject);
                bool wasUnconscious = target.IsUnconscious;
                target.TakeDamage(DamageTo(target), gameObject, contact.DamageType);
                if (!wasUnconscious && target.IsUnconscious && target is Component knockedOut)
                    _knockedOutVictim = FactionMember.Of(knockedOut.gameObject);
            }
            if (kick.DealsStanceDamage && !target.IsDead && !target.IsUnconscious &&
                TryGetStanceTarget(target, out IStanceTarget stanceTarget))
                stanceTarget.ApplyStanceDamage(_combatConfig.kickStanceDamage, true);
            if (kick.DrainsStamina && target is Component staminaOwner && staminaOwner != null &&
                staminaOwner.TryGetComponent(out StaminaSystem stamina))
                stamina.Drain(_combatConfig.kickStaminaDrain);
            GameLog.Info(TAG, $"{gameObject.name} kick {result} at {contact.Point}");
        }

        // Hit-stop / camera impulse (melee only: arrows go through EntityArcher). Dodged raises nothing.
        private void RaiseImpact(IDamageable target, HitResult result)
        {
            if (_onCombatImpact == null || target is not Component victim || victim == null) return;
            if (!CombatImpact.TryKindOf(result, out CombatImpactKind kind)) return;
            _onCombatImpact.Raise(new CombatImpact(gameObject, victim.gameObject, kind,
                _isKick ? CombatImpactFlags.Kick : CombatImpactFlags.None));
        }

        // Stance damage of the combo step being played (Entity: monster fixed / humanoid base + wielded weapon + finisher).
        private float ResolveStanceDamage(out bool canKnockDown)
        {
            canKnockDown = false;
            if (_persistentID == null || _persistentID.Entity == null) return 0f;
            return _persistentID.Entity.ResolveAttackStance(Mathf.Max(1, _combo.CurrentStep), Mathf.Max(1, _combo.TotalHits),
                WieldedWeapon, out canKnockDown);
        }

        private static bool TryGetStanceTarget(IDamageable target, out IStanceTarget stanceTarget)
        {
            stanceTarget = null;
            return target is Component component && component != null && component.TryGetComponent(out stanceTarget);
        }

        /// <summary>Hit / block / parry sound of this entity's combat audio at <paramref name="point"/> (melee and arrows).</summary>
        public void PlayHitSound(HitResult result, Vector3 point)
        {
            if (_onSfxRequested != null && _combatAudio != null) _onSfxRequested.Play(_combatAudio.ForHit(result), point);
        }

        /// <summary>Hit effect of a contact (melee here, arrows from <c>EntityArcher</c>), raised with the hit sound.</summary>
        public void PlayHitEffect(HitResult result, DamageType damageType, IDamageable target, Vector3 point, Vector3 velocity) =>
            HitEffectRaiser.Raise(_onHitEffectRequested, result, damageType, gameObject, target, point, velocity);

        /// <summary>
        /// Faction filter shared by melee hits and NPC arrows (<see cref="EntityArcher"/>): the target's
        /// <see cref="FactionMember"/> must be hostile to this entity, or be its <see cref="AggroTarget"/>.
        /// </summary>
        public bool IsHostileTarget(IDamageable target)
        {
            if (target is not Component component || component == null) return false;
            if (!component.TryGetComponent(out FactionMember member))
                member = component.GetComponentInParent<FactionMember>();
            if (member == null) return false;
            if (AggroTarget != null && member == AggroTarget) return true;
            if (_selfFactionMember == null || _selfFactionMember.Faction == null) return true;
            return PlayerRelationship.IsHostileTo(_selfFactionMember.Faction, member.Faction);
        }

#if UNITY_EDITOR
        /// <summary>Editor-only: appends to the serialized list (caller records Undo). Used by the Hitbox Tuner.</summary>
        public void EditorAddHitbox(string id, WeaponHitbox hitbox)
        {
            _hitboxes.Add(new NamedHitbox { Id = id, Hitbox = hitbox });
        }
#endif
    }
}
