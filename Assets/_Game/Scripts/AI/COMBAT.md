# Combat — EntityMeleeAttacker, tactics, blocking, potions, stance

> Read when touching `EntityMeleeAttacker`, `AttackComboPlan`, `EntityAttackStep`, `SMB_EntityAttackState`,
> `EntityCombatTactics` / `CombatTacticsRules` / `AttackTokenRegistry`, `EntityGuard` / `CombatBlockRules`,
> `EntityPotionDrinker`, `EntityStance`, or the `EntityBrain` Engaging / Attacking / Staggered / KnockedDown handling.
> Specs: `spec-ai-attack-root-and-step`, `spec-ai-combat-tactics-foundation`, `spec-ai-npc-blocking`,
> `spec-shield-offhand-blocking`, `spec-potion-drink-animation`, `spec-ai-stance-stagger-knockdown`,
> `spec-player-stance-stagger-knockdown`. Shared event / SMB contract: `.claude/rules/attack-pipeline.md`.

---

## EntityMeleeAttacker

- `_hitboxes` = `Id` + `WeaponHitbox`. Clip events open/close them by id (`""` = all). `RegisterHitbox` /
  `UnregisterHitbox` for runtime (equipped-weapon) hitboxes. Unknown id → one warning per id.
- `AggroTarget` (`SetAggroTarget`, set by the brain for brawls, incl. the trespass escalation fight): hits land on it even when its
  faction isn't hostile.
- `BeginAttack(damage, comboHits)` / `EndAttack()` bracket an attack; `OpenWindow` is ignored while
  `!IsAttacking`. Hits are faction-filtered (target's `FactionMember` must be hostile; none → ignored), then
  `TryReceiveHit → TakeDamage(CurrentDamage, gameObject)` on `NotBlocked`.
- **Combo:** `comboHits` is clamped to `AIAnimationDriver.MaxComboSteps` (no driver → 1; humanoids 4), and to
  `AttackComboPlan.ARMED_MAX_STEPS` (3) with a wielded weapon: step 4 is the unarmed cross punch, which weapon overrides
  don't map (`AttackComboPlan.MaxSteps`).
  `OnComboWindowOpen()` advances and calls `TriggerComboStep(next)`; each step's clip opens its own
  window → damage per hit.
- **Attack-state counter:** SMB enter/exit count active attack states; reaching 0 calls `EndAttack()`.
  `IsInAttackState => count > 0`. `EndAttack()` never touches the counter (it mirrors the animator) and calls
  `AIAnimationDriver.CancelAttack()` to drop queued triggers; `OnDisable` resets the counter.
- **Swing rules = the player's, all entities:** while `EntityMeleeAttacker.IsInSwing`
  (attacking and in an attack state, or within 0.5 s of the trigger before the state enters; capped at 4 s since the last
  start / state enter so a leaked state count never freezes the entity), `EntityBrain.HandleAttack` keeps the agent stopped
  and returns before any range / sight check — the swing and its combo finish rooted even if the target backs off (a dead /
  invalid target still ends it). The brain turns toward the target only while `!IsAttackCommitted`: a hitbox actually
  opening (`OpenWindow`, known id) commits, every attack-state enter (`NotifyAttackStateEntered(index)`) re-opens it.
- **Swing sound (spec-npc-swing-whooshes):** the commit (`CommitSwing`, false → true only) also whooshes when `_swingSounds`
  is on (`NPC_base Variant`; off on monsters, which have no swing cue of their own): `SwingCue()` = kick → `unarmedSwing`,
  wielded weapon → its `archetype.swingSound`, fists → `unarmedSwing`. One per attack state, emitter = the attacker
  (`Scripts/Audio/CLAUDE.md`). `NpcSwingSoundTests`.
- **Heavy-blow warnings (humanoids, spec-npc-heavy-blow-tells):** on the first frame of the wind-up (`NotifyAttackStateEntered`, `_swingSounds` on) the
  **finisher** (`AttackComboPlan.IsFinisher`: last hit of a combo of 2+) plays `CombatAudioSO.npcFinisherTell` and the **kick** `npcKickTell`: two sounds because a
  normal block stops the finisher, not the kick. Light and single hits stay silent until their whoosh. The finisher also winds up at
  `CombatStyleSO.finisherWindUpSpeed` (Untrained 0.6, Trained 0.7, Expert 0.85; no style = 1): `WindUpSpeed` → driver `SetAttackSpeed` (false on monsters: stays 1) → the Animator's
  `AttackSpeed`, back to 1 when the hit window opens (`CommitSwing`), and on `BeginAttack` / `EndAttack`. `EntityAttackStep` runs at the same speed, so the step
  covers the same ground. The kick stays at x1 (0.80 s already). Never slow it with `Animator.speed`: `HitStopBody` owns that. `NpcHeavyBlowTellTests`.
- **Attack sound (monsters, spec-monster-bite-tells):** `NotifyAttackStateEntered` plays the optional `Entity.AttackCue` during an attack: the
  first frame of the wind-up, not the hit window. Empty on humanoid NPCs. `MonsterBiteTests`.
- **A hit during a monster's wind-up stops its attack:** `EntityHealth` calls `CancelWindUp()` with the hit reaction when the driver says
  `HitCutsWindUp` (monsters only). No effect once the hit window has opened.
- **Forward step:** `EntityAttackStep` (optional, on `NPC_base Variant`; monsters have none) — `Begin(index)` from the
  state enter resolves `CombatConfigSO.ResolveAttackStep(WieldedWeapon, index)` (same rule as `PlayerCombat`) and moves
  through `NavMeshAgent.Move` (works while stopped, velocity stays 0; skips avoidance). `Stop()` on `BeginAttack` /
  `EndAttack`; stops off-mesh; never brings the bodies within `_contactMargin` of `AttackTarget` (agent radius + target
  NavMeshAgent / CharacterController / CapsuleCollider radius; target passed to `BeginAttack(damage, hits, target)`). The
  index comes from `SMB_EntityAttackState.attackIndex` (1/2/3 on `Humanoid_Template` Attack_1/2/3_State; 0 on `EntityBase` = no step).
- **Kick tool (spec-arena-fights-1-kick):** `EntityBrain.TryKick()` (in a fight, Engaging / Attacking, within `AttackRange`,
  melee mode, no swing / guard / drink / stance reaction) → `EntityMeleeAttacker.BeginKick(damage, target)` → driver
  `TriggerKick()` (`Kick_State`). Needs `_combatConfig` and a `Kick` hitbox (`Hitbox_Kick` under the right foot on
  `NPC_base Variant`); else it refuses. Damage = `AttackDamage` × `kickDamageMultiplier` (no weapon bonus). The `Kick`
  hitbox opens only during a kick: `OpenWindow("")` (weapon clips) skips it. Step: `kickStep`'s scripted values (forward
  only — the NPC ends the kick ~0.2 m ahead, the player returns). On contact,
  `KickRules`: landed → health + full `kickStanceDamage` (can knock down); regular block → the full stance, no health;
  both drain `kickStaminaDrain` from a target with `StaminaSystem` (the player, after the block's own cost); a perfect
  block is the usual parry. Counts as a swing (sets the cooldown, keeps the token) but ignores the attack cooldown; it has its own: `BeginKick`
  refuses within `kickCooldown` (3 s, `Time.time`) of the last kick's start. **When** to kick is the caller's decision: the fighter
  tools below, or `Tools/Combat/Dev/Selected NPC Kicks` (play mode). `KickReady` = the same checks without the warning.

---

## Fighter tools and tiers (spec-arena-fights-3-fighter-ai)

- **Opt-in by data**, `CombatStyleSO` "Fighter tools" — all off by default (guard / bandit styles have none):
  - **Kick a held guard:** `kickGuardTime` (0 = never) + `kickChance`. `EntityCombatTactics` counts how long the target's
    guard has been up (`FighterRules.AdvanceGuardHeld`, 0 the moment it drops); `HandleAttack`, on a **tactical** swing
    (token held), asks `ShouldKick(KickReady)` — guard up **now**, one roll per swing — and calls `TryKick`; a refused kick
    falls back to the combo. Decided at the swing, so a guard dropped meanwhile gets the combo.
  - **Press:** `pressRetreatingTarget` (the target opens the distance at ≥ `retreatSpeed` for ≥ `retreatTime`) and
    `pressHealingTarget` (drinking). Sets `CombatTacticsInput.Press`: `Decide` returns Attack right after the held-token
    rule — no circle time, no aggression roll, even beyond the ring — when ready and a token is free; else the usual
    decision. Opening speed = the target's **own** flat displacement along entity → target per second, smoothed
    (`FighterRules.OpeningSpeed` / `SmoothSpeed`, 0.15 s): the entity's back-off never counts. A retreat that reached
    `retreatTime` is latched until the next decision (a stop just before it is still pressed). One info log per press.
  - **Sampling:** the tells are read once per frame over the real time since the last sample — by `Tick` while Engaging
    and by `Observe` (called at the top of `HandleAttack`) while Attacking, so the guard held through the entity's own
    combo counts and the retreat speed never spans a whole swing.
  - **Four hits:** `ComboHitsMax` 4 on the Entity SO, fists only (above). The cross is then the finisher.
  - **Potions:** the existing drink rule (style threshold + a potion in the inventory).
- **Tells:** the target's `Game.Combat.ICombatTells` (`IsGuarding`, `IsHealing`; `PlayerCombat` = `IsBlocking` /
  `IsDrinking`). A target without it never shows either; backing off works on any target. Read live-checked (a disabled
  component shows nothing). Timers reset on retarget / `End`.
- **Tiers are style assets, never code** (`Data/Entities/CombatStyles/`): an NPC can sit between tiers through its own style,
  Entity SO or inventory.

  | Tier | Asset | Plays |
  |---|---|---|
  | Untrained | `CombatStyle_Untrained` | Short circling, aggression 0.9, block 0.1, no perfect block, never drinks, no tools — predictable |
  | Trained | `CombatStyle_Trained` | Patient, block 0.5, perfect 0.1, drinks at 35 %, kicks a guard held 2 s (× 0.5), no press |
  | Expert | `CombatStyle_Expert` | Quick decisions and guard, block 0.45, perfect 0.2, drinks at 40 %, kicks a guard held 1.5 s (× 0.8), presses retreat and heals |

  Unshielded perfect blocks are × 0.5 (fists). Arena ladder: worker and quarryman Untrained, Arena Fighter Trained,
  champion Expert (`_bmad-output/specs/spec-arena-fights/fighters.md`). Combo length per tier (2 / 3 / 4) is set on the
  NPC's Entity SO (`_comboHitsMax`; the minimum stays 1 on world NPCs).
- **World NPCs (spec-npc-fighting-tiers):** every NPC under `Data/NPCs/` except the Sandbox ones uses a tier style — workers
  and civilians Untrained, guards / gang / bandit Trained, Brossard Expert (4 hits: 3 armed, the cross in a fists brawl). Per-NPC
  table and the rule for new NPCs: `Data/NPCs/CLAUDE.md` → Fighting tier. `NpcFightingTierTests` fails on an NPC without a
  tier style or with a combo above its tier.
- **Pulled blows (spec-arena-sparring):** `StartBrawl(..., pullBlows: true)` sets `EntityMeleeAttacker.PulledTarget`: hits on
  that man land, stagger and sound as usual with 0 health; cleared when the brain leaves combat. A hit that takes health while
  sparring ends the spar first, then gets the normal reaction. `EndBrawl` on a staggered / knocked-down man leaves him in place
  and sends him to his routine once he recovers.
- **Dev:** Sandbox `SandboxFighter` (`Data/NPCs/SandboxFighter`); `Tools/Combat/Dev/Sandbox Fighter/<tier>` sets its style
  and combo length; `Tools/Combat/Dev/Selected NPC Brawls Player` starts a solo fists brawl (play mode). Tests:
  `FighterAiTests`.

---

## Combat tactics (EntityCombatTactics)

- **Opt-in by data:** `Entity._combatStyle` (`CombatStyleSO`, `Data/Entities/CombatStyles/`) + `EntityCombatTactics` on the
  root (`NPC_base Variant`). No style / no component → the plain chase-and-swing (monsters). NPCs use the tier styles (Fighter tools and
  tiers, above); `CombatStyle_CompanyGuard` (patient guard: Trained's pacing, block 0.4 / perfect 0.08, no kick) and `CombatStyle_Bandit` (pushier)
  are kept but unused since spec-npc-fighting-tiers.
- **Brain integration:** `HandleEngage` → `_tactics.Tick(target, distToTarget, IsAttackReady())` (the brain's **3D**
  distance — a flat one never matches the brain's range check on stairs) instead of the straight chase; enters Attacking
  only with a token on the **current** target (`HoldsAttackToken` → `WantsAttackOn(target)`) within `AttackRange`.
  `HandleAttack` swings once (`_tacticsSwingStarted`), then — after `IsInSwing` ends — `NotifySwingEnded()` (token released,
  fresh circle time) and back to Engaging (`ResumeEngageAgent`: unstopped, EngageSpeed / EngageStoppingDistance), instead of
  standing out the cooldown. Attacking **without** a token (stance reaction ended tactics, retarget) → straight back to
  Engaging — never a plain swing that would break the cap. Out of sight a tactical fighter only chases the last seen
  position (no swing); tactics handing back to the plain chase restore its agent settings. Skipped (plain chase) while chasing a last-seen position and against a
  **passive target** (`DetectionRange <= 0`, e.g. Fabien in the arrival beating — circling a victim that never fights back
  reads wrong). **Single release point:** `Update` calls `EndTactics()` whenever the state is not Engaging / Attacking, and
  on death, unconscious and stance reactions — never add per-exit release calls.
- **Decision** every `decisionInterval` (`CombatTacticsRules.Decide`): held token → Attack; beyond ring + `approachMargin`
  → Approach (`updateRotation` on); circle time elapsed + attack ready + free token + `roll < aggression` → take token,
  Attack; closer than `AttackRange × backOffFraction` → BackOff; else Circle (flip on `directionChangeChance`). Ring =
  `AttackRange + ringMargin`. Circle point = rotate (self − target) around the target, leading 2 intervals, NavMesh-sampled;
  both directions blocked → Approach. While not Approaching, `updateRotation` is off and the component faces the target at
  `WarningTurnSpeed` — the strafe blend comes from `DriveLocomotion`'s local velocity (`LockOn Locomotion`).
- **Commit timeout:** a token held `attackCommitTimeout` (2.5 s) without a swing (unreachable / kiting target, avoidance)
  is given back and the entity circles again — otherwise two stuck holders starve every other attacker. Circle time only
  counts while circling / backing off. BackOff with no NavMesh point behind → `ResetPath` (holds), never a stale chase path.
- **Tokens:** `AttackTokenRegistry` (static, keyed by the target `FactionMember`, reset on `SubsystemRegistration`), capacity
  `CombatConfigSO.maxAttackersPerTarget` (2; no config → uncapped, one warning). One token per holder.
- `DebugStateName` shows `Engaging/Circle`, `Attacking/Attack`… (cached strings) while tactics drive.
- Open ideas (blocking, potions and ranged are done): `deferred-work.md`.

---

## Blocking (EntityGuard)

- **Opt-in by data:** `CombatStyleSO` "Blocking" (`blockChance` 0 = never; Untrained 0.1, Trained 0.5, Expert 0.45) + `EntityGuard` on the root
  (`NPC_base Variant`). A parallel check, not a `CombatAction`: `Block_State` is UpperBody-only, so the NPC keeps circling /
  backing off with its guard up. The raise passes `NpcArmament.ShieldInHand` (`AIAnimationDriver.SetBlocking(true, shield)`),
  which picks the shield guard or the weapon's own guard (spec-one-hand-braced-block).
- **Brain:** `Update` ticks `_guard.Tick(_currentTarget)` after the state switch while Engaging / Attacking **and tactics are
  active** (else `End()`); `EndTactics()` also ends it (single release point). `IsAttackReady()` is false and `HandleAttack`
  won't `ExecuteAttack` while `IsRaised` — `IsBlocking` cancels attack states (block-cancel transitions). `DebugStateName`
  shows `Engaging/Guard` / `Attacking/Guard`.
- **Reading the swing:** the target's `Game.Combat.IMeleeThreat` (`PlayerCombat`: `IsAttacking` without a bow;
  `EntityMeleeAttacker`: `IsInSwing` / `IsAttackCommitted`). Wind-up = attacking and not committed; both sides re-open
  "committed" per combo step, so `GuardPlan` rolls **once per step** on the wind-up edge: pass while down → raise after
  `reactionDelayMin..Max` (too slow = that hit lands), pass while up → stays up, fail → guard lowered (opening). Only a target
  within `guardThreatRange` and the front arc (`guardArcAngle` half-angle) is read; the guard only rises / stays up while it
  remains there. Threat over (or out of arc / range) → `guardHoldTime`, then down. A late reaction still raises the guard for
  the rest of the swing (the hit already landed). Retarget → the plan resets, so a swing the new target is already winding up
  is read. The threat must be a live, enabled component (a disabled `PlayerCombat` keeps stale flags). A raised guard is
  re-sent to the animator every tick — an `NpcArmament` controller swap resets every parameter.
- **Can't guard** (drops at once; a step that started meanwhile is never read): own `IsInSwing`, staggered / knocked down,
  dead / unconscious, `IsChangingWeapon`, drinking a potion, **guard broken** (`EntityStance.IsGuardBroken`: stance ≤ threshold),
  **ranged mode** (`NpcArmament.IsRanged`), or no ready `NpcArmament` (`IsReady`). Any melee mode guards
  (spec-unshielded-blocking): fists, one-hander, two-hander. A shield in hand (`NpcArmament.ShieldInHand` = a `ShieldSO` in
  the Offhand slot and the weapon drawn) keeps the full `perfectBlockChance`; without one it is × the style's
  `unshieldedPerfectBlockMultiplier` (0.5, `CombatBlockRules.PerfectBlockChance`) and no shield armor. Guards (`CompanyGuard_*`,
  Dock / Racket / Warehouse / Barn guards, Warden) carry `Shield_KiteWoodShield`, the bandit `Shield_RoundWoodShield`
  (`NPCEntity._startingEquipment`). The shield's `defense` adds to `Entity.Defense` per damage type in `EntityHealth.TakeDamage`
  (`NpcArmament.ShieldDefense`; none in a fists fight — the shield stays on the back; body armor still doesn't count). Shield stamina / window are player-only — NPCs use the
  style's `perfectBlockChance` (halved without a shield, above). A bow swap bumps the shield into the inventory; `NpcArmament.EquipCarriedShield` re-equips it
  on the way back to melee and on wake-up — only the shield it stowed (`_stowedShield`), never trade stock. `GrantLoadout`
  equips shields after weapons (a loadout shield next to a two-hander is carried, warned). A restored living NPC with no
  offhand re-equips its starting shield only if its inventory still holds it (never granted anew: a looted shield stays
  gone). Going down (knockout / death) drops the shield into the lootable inventory with the weapon; wake-up re-equips it
  if not looted (`RANGED_EQUIPMENT.md` → Down, spec-npc-shield-loot-on-down).
- **Hit:** `EntityHealth.TryReceiveHit` → `EntityGuard.ResolveHit(attacker)`: raised + attacker in the front arc **and within
  `guardThreatRange`** → `Blocked`, or `PerfectBlock` on `perfectBlockChance` (× the unshielded multiplier without a shield); else `NotBlocked`. Any attacker in reach is
  blocked, not only the read target. Arrows share the check: a point-blank shot into a raised guard is blocked, a distant
  shooter is never blocked or parried (the parry would stagger the player at range).
- A blocked hit raises no damage reaction (no `HealthChanged`), like the player's own block — a guarding NPC doesn't retarget
  to a third party whose hits it blocks.
- **Guard budget = stance:** attackers apply `ApplyBlockedStanceDamage` on `Blocked` (`EntityMeleeAttacker`, and
  `PlayerCombat.ResolveHit`); `EntityStance` scales it by the style's `guardStanceMultiplier` (never knockdown) — crossing the
  threshold staggers (guard break), and the guard stays down until regen lifts stance above it. Without that gate the
  floored-hit rule would let a broken guard absorb blocked hits for free.
- **Parry:** NPC attacker → its own `Entity.PerfectBlockStanceDamage` (existing); player attacker →
  `PlayerStance.ApplyParriedStanceDamage(CombatConfigSO.parriedStanceDamage)` (60, no knockdown, skips attack resistance).

---

## Potions (EntityPotionDrinker)

- **Opt-in by data:** `CombatStyleSO` "Potions" (`drinkHealthThreshold` 0 = never; Untrained 0, Trained 0.35, Expert 0.4 — needs a potion in the inventory) +
  `EntityPotionDrinker` on the root (`NPC_base Variant`) + a drinkable `PotionItemSO` (`IsDrunk`: kind `Potion`, not an ingredient) in the NPC `InventorySystem`
  (six of the seven Company guards: one `Item_Health_Potion` each, scene `_startingItems` overrides in StartingTown;
  `BarnGuard` (Vogel) has none). Meals / raw
  food are never drunk.
- **Decision** (`CombatTacticsRules.WantsDrink`, checked **first**, before the held-token rule — the token is given back):
  health ≤ threshold, has a potion, `DrinksUsed < maxDrinksPerFight`, off `drinkCooldown` → `BackOff` (destination past
  `drinkSafeDistance` + 0.5 m, not the ring) until distance ≥ `drinkSafeDistance` **or** `drinkBackOffMaxTime` backing off
  (cornered) → `CombatAction.Drink` (appended to the enum — `DebugStateName` arrays are built from it: `Engaging/Drink`).
- **Drink:** `TryBegin` takes the potion out of the inventory (**consumed at start**), `AIAnimationDriver.SetDrinking`
  (`IsDrinking`, re-sent every frame — controller swaps), heal at `CombatConfigSO.drinkHealTime` via
  `PotionItemSO.ApplyHeal(EntityHealth)` (instant, HoT collapsed, no meal bonus), done at `drinkDuration`. Tactics hold the
  agent still and face the target until it ends, then circle. No swing (`IsAttackReady`), no guard (`EntityGuard.CanGuard`).
- **Interrupt** (potion lost before the sip): `HealthChanged` decrease (a landed hit), `EndTactics` (the single release
  point — stagger, knockout, death, disengage, Searching), tactics retarget, disable. A drink in progress keeps tactics
  ticking through a brief loss of sight (`HandleEngage` skips the last-seen chase while `IsDrinking`).
- `DrinksUsed` / cooldown reset in `SetCombatState(false)` (`ResetFight`) and `OnEnable`. An undrunk potion stays loot.
- **Outside combat the brain ends it at once** (`EndTactics` every frame outside Engaging / Attacking) — a direct
  `TryBegin` test needs a running fight (`StartBrawl`).

---

## Post-fight recovery (EntityRecovery)

spec-npc-post-fight-recovery. Without it an NPC never regains health outside the knockout recovery.

- **Who:** `EntityRecovery` on the `NPC_base Variant` root (every humanoid NPC; monsters have none). Settings in
  `CombatConfigSO` "Post-fight recovery" (`recoveryPotion` = `Item_Health_Potion`, `recoveryFood` = `Item_WorkersSandwich`,
  `recoveryDelay` 2 s, `recoveryMaxItems` 8, `recoveryHealthMargin` 1 HP).
- **Triggers** (`EntityBrain`): `SetCombatState` true → false calls `Begin` (refused while dead or unconscious, so a
  knockout or a death starts nothing; silent when nothing is missing) and false → true calls `Cancel`;
  `HandleRegainedConsciousness` calls `Begin` after `ResumeNonCombat`. **Self-start:** idle, it checks every
  `recoveryCheckInterval` (1 s) and begins on its own when wounded and free — wounds no edge reports (a load restoring a
  fighter's health, a fleeing witness hit). Not after a recovery that stopped short (cap / nothing to give) until new
  damage or a new `Begin`. Items start only while `EntityBrain.CanRecoverNow` (Idle / Patrolling, out of combat, not the
  player's dialogue speaker, not hunting the player for a murder — `MurderFight.IsHunting`): asleep, chasing, fleeing or
  looting, it waits. **After a search for an enemy** (`EndSearch`, not an investigation) items wait
  `recoveryAfterSearchDelay` (30 s, `HoldAfterSearch`): a player who broke line of sight finds the hunter as worn as he left it.
- **Who may heal:** `NPCEntity.RecoveryConditions` (any fact true, empty = always) gate the whole recovery — Fabien
  (`NPC_BeatenWorker`): `DialogueFact_HiddenStash_FedFood` / `_FedMeal`, so he stays hurt from the arrival beating until
  his quest is done. **Traders** (`NPCEntity.RunsShop`: a memory's start chain reaches a `ShopDialogueNode` along
  `nextNode`) never eat carried food — their inventory is their stock — and go straight to given food.
- **Plan** (pure `RecoveryRules`, `RecoveryRulesTests`): still missing = max − current − food heal queued. A **potion NPC**
  (`CombatStyleSO.drinkHealthThreshold > 0`: Trained / Expert) only drinks potions the game gives (its own stay for
  combat). Any other NPC eats its own food (`PotionItemSO.IsNpcRecoveryFood`: heals, not drunk, `IsReadyToEat` or kind
  `Meal`, never kind `Drink`), then given food; a trader skips its own (Who may heal, above). One item at a time until
  covered or the item cap.
- **Consume at the sip:** the item leaves the inventory at the sip (a given item is `AddItem`ed then `TryConsume`d —
  inventory net unchanged; a carried item gone by then ends the recovery). A clip cut before the sip — a fight, a
  landed hit (`HealthChanged` decrease), the NPC no longer free (dialogue, bed, a chase) — heals nothing and takes
  nothing (differs from the combat drink, which consumes at the start: no stock drained by a flickering warning). Food and potions both play the
  drink clip (`SetDrinking`, `drinkHealTime` / `drinkDuration`) — **there is no eating clip** (none on Mixamo; the user
  chose the potion clip, 2026-12-19). At the sip a potion heals at once (`ApplyHeal`); food queues a heal paid over its
  `DurationMinutes` on `GameClock.Active` (`StatusEffectMath.PaidBy`, the item's effect tick), instant without a clock.
  Queued food keeps paying through a new fight, pauses while unconscious (paid on waking: time-based), clears on death /
  disable. Not saved (a load drops the queued heal). Missing-setup warnings are static (once per play session).
- Log lines `[AI] <npc> recovery starts / eats / drinks / recovery done`. Checked in play 2026-12-19: a Trained guard at
  30/150 drank three given potions to full and kept its own; the Storekeeper at 30/80 ate two given sandwiches.

---

## Stance (EntityStance)

- `EntityStance` (`IStanceTarget`, on the `Entity_base` root → every entity) holds a hidden meter (`Entity` SO
  `[Header("Stance")]`), state in the shared `Game.Combat.StanceMeter` (also used by the player's `PlayerStance`;
  `StanceMeterTests`). Rules are pure in `Game.Combat.StanceMath` (`StanceMathTests`): crossing the threshold
  (`_staggerThreshold` × max, from above to at/below) **staggers once per drain** (re-armed when regen brings stance
  back above it); reaching 0 **knocks down**; a hit with `canKnockDown = false` never takes stance below the threshold.
  Regen after `_stanceRegenDelay`, **never while staggered / knocked down** (no re-stagger stun-lock); refilled to max
  on getting up. A floored or fully absorbed hit changes nothing and does **not** reset the regen delay (otherwise a
  sword user pins stance at the threshold forever). Hyper-armor: `_attackStanceResistance` while
  `EntityMeleeAttacker.IsInAttackState`. Runtime only (not saved, reset in `OnEnable`). One info log per stance hit.
- Sources: `PlayerCombat.ResolveHit` → `ApplyStanceDamage` (after `TakeDamage`, skipped on a lethal hit) and
  `EntityMeleeAttacker` on `PerfectBlock` → `ApplyPerfectBlockStanceDamage(Entity.PerfectBlockStanceDamage)` (never
  knockdown, **skips hyper-armor** — the parried attacker is always mid-attack). By design a perfect block on an entity
  already at/below the threshold deals nothing.
- **AI hits deal stance damage** to any `IStanceTarget` (player or another NPC): `EntityMeleeAttacker.HandleHit` →
  `ApplyStanceDamage` after `TakeDamage` on `NotBlocked` (skipped on a lethal hit), `ApplyBlockedStanceDamage` on
  `Blocked` (player: × `blockStanceMultiplier`; NPC: × its style's `guardStanceMultiplier`; never knockdown). Amount = `Entity.ResolveAttackStance(step, hits, wielded)`:
  monsters → fixed `_attackStanceDamage` / `_attackCanKnockDown` (rat 10, viper 15, spider 20, wolf 25 KD, grunt 30 KD);
  `NPCEntity` → `_attackStanceDamage` (15) + the **wielded** weapon (`EntityMeleeAttacker.WieldedWeapon`, set by
  `NpcArmament`; `WeaponSO.ResolvedStanceDamage`), × `_finisherStanceMultiplier` on the last hit of a multi-hit combo;
  knockdown = the wielded weapon's `ResolvedCanKnockDown` (fists = never). `ResolveAttackStance(step, hits, wielded, out kd)`. Step / hits come from `AttackComboPlan` (`CurrentStep` advances at `ComboWindowOpen`).
- Reaction: `AIAnimationDriver.TriggerStagger(variant 0/1)` / `TriggerKnockDown()` (base default = `TriggerGetHit`, so
  monsters fall back to GetHit). Timed by `_staggerDuration` / `_knockdownDuration` — **match the clip lengths**
  (humanoid 1.1 / 4.6 s, monsters 0.6 / 1.5 s).
- Brain: `Staggered` / `KnockedDown` → `EndAttack()` + `HoldAgentForReaction` (previous `isStopped` saved once; re-held
  every paused tick, so an agent off the NavMesh at the hit is stopped once back on it); `Update` skips state handling
  while `IsIncapacitated`; `Recovered` restores the agent and the state continues. **Event-driven entry points must
  respect the pause:** a damage reaction stores the target and engages on recovery, `SetRoutineTarget` stores the spot / route and
  walks to it on recovery (never snaps mid-reaction), `HandleTheftCommitted` ignores thefts. `ClearStanceReaction()`
  drops the bookkeeping on recovery, death (`TransitionToDead`) and `OnEnable` (respawn mid-reaction raises no
  `Recovered`). `EntityPresence.IsAliveAndOutOfCombat` is false while incapacitated (no dialogue with a downed NPC).
- `EntityStance.Recover` calls `AIAnimationDriver.ClearStanceReaction()` (resets unconsumed `Stagger` / `KnockDown`).
- `EntityHealth` skips `TriggerGetHit` while incapacitated (it would cut the clip); the bridge also resets a pending
  `GetHit` on stagger / knockdown (same-hit order: `TakeDamage` → GetHit, then stance).
