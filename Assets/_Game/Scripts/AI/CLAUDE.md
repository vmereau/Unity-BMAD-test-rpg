# CLAUDE.md — Assets/_Game/Scripts/AI

> Loaded when Claude accesses files in this folder. Entity brains, health, faction targeting, melee
> attacks, and entity/NPC presence. Namespace: `Game.AI` — except `EntityPresence.cs`, which is in
> `Game.World` although the file lives here. Most system detail lives in the topic files below — read the
> matching one before editing that part of `EntityBrain` or the component.
> AI animation polymorphism (Brain/Health → Driver → Bridge): `Scripts/Core/Animations/CLAUDE.md`.
> Event/SMB contract shared with the player: `.claude/rules/attack-pipeline.md` (AI side: `COMBAT.md` → EntityMeleeAttacker).

---

## What's here

| File | Role |
|------|------|
| `EntityBrain` | State machine (flows + which topic file owns each state: **Topic files** below). Implements `ICombatStateProvider` and `Game.Combat.ISneakAttackTarget`. Targets from `TargetRegistry` (radius) and `EntityPerception` (stealth targets). `DebugStateName` for debug views. |
| `EntityPerception` | Vision-cone awareness (0..1) of **stealth targets** (the player), math in `Game.Stealth.StealthDetection`. Ticked by the brain; never changes brain state itself. Static `Active` list (F3 overlay); gizmos. On `Entity_base` root — `PERCEPTION.md`. |
| `EntityHealth` | Health for any entity; `IDamageable`. On death: stops NavMeshAgent (optional), `PersistentID.RegisterDeath(credited)`, death anim. Body stays (ragdoll, never `SetActive(false)`). Optional `_hurtCue` + `_onSfxRequested`: grunt on a hit that leaves it alive and conscious (`NPC_base Variant` → `Cue_NpcHurt`; monsters none — `Scripts/Audio/CLAUDE.md`). `_blood` (`IBloodSource`): tint of its flesh hit effects (`Blood_Human` from `Entity_base`, spider `Blood_SpiderIchor` — `Scripts/Combat/CLAUDE.md` → Hit effects). Knockout / credit / execute: `KNOCKOUT.md`. |
| `KillCredit` | Pure player-credit rule for kills / knockouts (`KillCreditTests`) — `KNOCKOUT.md`. |
| `MurderFight` + `MurderFightRules` | Scene component holding the pending murder (witness roles, settling, the NPC stomp on the downed player, save); pure rules (`MurderFightRulesTests`) — `KNOCKOUT.md` → Murder fight. |
| `FactionMember` | Targetable faction participant; self-registers with `TargetRegistry` — see **Factions & registries**. |
| `TargetRegistry` | **Static** registry of live `FactionMember`s — use it instead of `FindGameObjectWithTag` — see **Factions & registries**. |
| `TheftPursuitRegistry` | **Static** claim set of theft ids (reset on play). `TryClaim(id)` — first catcher wins; `IsClaimed(id)` tells the other pursuers to give up. `TheftPursuitRegistryTests`. |
| `FactionSO.Defends` / `AidGroupSO` | Who defends whom in a fight — `RELATIONS.md` → Mutual defense. |
| `PlayerRelationship` | Static tier query `Of(npc)` → `RelationshipTier` Hostile / Neutral / Friendly, and the standing-aware hostility check `IsHostileTo` / `AreHostile` for any pair that can include the player (catalog factions read the player's standing). Pure `TierOf` / `TierFor` / `Resolve` (`PlayerRelationshipTests`) — `RELATIONS.md`. |
| `ICombatStateProvider` | Read-only "in combat?". Implemented by `EntityBrain`, polled by `NPCPresence`. |
| `EntityMeleeAttacker` | Entity-side owner of named `WeaponHitbox`es — `COMBAT.md`. |
| `AttackComboPlan` | Pure combo bookkeeping (`Begin`, `TryAdvance`, `Reset`) for `EntityMeleeAttacker`. `AttackComboPlanTests`. |
| `EntityAttackStep` | Optional per-state forward step during a swing (`NPC_base Variant`) — `COMBAT.md` → EntityMeleeAttacker. |
| `EntityAnimationEventReceiver` | On the **Animator GO**. Hit-window events by id → attacker; SMB notifications → attacker state counter; `ComboWindowOpen()` → `attacker.OnComboWindowOpen()`; `WeaponSwap` → `NpcArmament` (`RANGED_EQUIPMENT.md`). |
| `NpcArmament` | Equipped NPCs: loadout, weapon vs fists, draw / sheathe, weapon loot — `RANGED_EQUIPMENT.md`. |
| `NpcHeadAppearance` | NPC face: Head SMR mesh + material from `NPCEntity.Head` — see **NPC appearance**. |
| `NpcSkinTone` + `SkinToneMaterials` | NPC skin tone: toned copies of masked `SG_SkinLit` materials — see **NPC appearance**. |
| `SMB_EntityAttackState` | On attack states of `EntityBase.controller` and `Humanoid_Template`. Enter/exit → receiver → attacker counter. Receiver lookup cached; no-op on the Player. |
| `SMB_DeathState` | On the death animator state. |
| `EntityCombatTactics` + `CombatTacticsRules` + `AttackTokenRegistry` | Circling, attack tokens. Pure + tested (`CombatTacticsRulesTests`, `AttackTokenRegistryTests`). Profile: `CombatStyleSO` (`ScriptableObjects/Entities/`) — `COMBAT.md`. |
| `FighterRules` | Pure fighter tools (spec-arena-fights-3-fighter-ai): kick a held guard, opening speed / retreat, press. Read by `EntityCombatTactics` (`FighterAiTests`) — `COMBAT.md` → Fighter tools and tiers. |
| `EntityGuard` + `CombatBlockRules` / `GuardPlan` | NPC blocking. Rules pure + tested (`CombatBlockRulesTests`) — `COMBAT.md` → Blocking. |
| `EntityArcher` | NPC bow shots. Decision in `CombatTacticsRules` (`CombatTacticsRangedTests`), lead math in `Game.Combat.RangedAimMath` (`RangedAimMathTests`) — `RANGED_EQUIPMENT.md`. |
| `EntityPotionDrinker` | Tactical potion drinking. Decision in `CombatTacticsRules` (`CombatTacticsDrinkTests`), timing in `Game.Combat.DrinkTimeline` (`DrinkTimelineTests`) — `COMBAT.md` → Potions. |
| `EntityRecovery` + `RecoveryRules` | NPC post-fight healing (eat / drink given or carried items after a fight or a knockout). Plan pure + tested (`RecoveryRulesTests`) — `COMBAT.md` → Post-fight recovery. |
| `EntityStance` | Hidden stance meter (`IStanceTarget`) — stagger / knockdown, `COMBAT.md` → Stance. |
| `LivingBodyBlocker` | On a small monster's `BodyBlocker` (rat): its solid collider is on only while `EntityHealth` is above zero. Why: `Prefabs/Entities/Monsters/CLAUDE.md`. |
| `MonsterRest` + `MonsterRestRules` | Opt-in monster rest (wolf): lies at its scene spot while Idle, held get-up when it leaves Idle — see **Monster rest**. Rules pure + tested (`MonsterRestRulesTests`). |
| `Livestock` + `LivestockRules` + `LivestockConfigSO` | Passive farm animal, in place of `EntityBrain` and the agent: stand / eat / look round / walk near its place; hit, it stays. Moves its own transform (box overlap + ground ray), so it needs no NavMesh. Rules pure + tested. |
| `SkittishAnimal` + `SkittishRules` + `SkittishConfigSO` | Wild animal that only runs (the hare), in place of `EntityBrain` and the agent: nibbles, hops, sits up when it notices the player, bolts. Notice and flee ranges (`ScareRange`) depend on how he comes: sneaking, still, walking, running. No NavMesh: ground rays and body spheres, so terrain trees, rocks and water stop it. `docs/World/Creatures/MountainHare.md`. |
| `EntityPresence` (`Game.World`) | Base `IInteractable` for every entity — see **EntityPresence loot** below. |
| `NPC/` | `NPCPresence`, memory / dialogue graph components, routines, sleep, toll gates, `NpcApproachTalk` (walks up once and opens a topic) — `NPC/CLAUDE.md`. |

---

## Topic files

`EntityBrain` flows: Idle / Patrolling → (Suspicious) → Warning → Engaging ⇄ Attacking → (Searching) → back; witnesses:
(Suspicious) → **Watching** → back; theft witnesses / restricted-area owners: **Pursuing** → **Confronting** → (trespass, player still inside: **KeepingWatch**) → back;
an owner that heard a trespasser who fell silent: Suspicious → non-combat **Searching** (investigation) → back;
knockout winner over the player: **Looting** → back; toll collector: **Intercepting** (driven by `TollGate`) → back or
brawl; murder witnesses (`MurderFight`): **Fleeing** → back, a fighter over the downed player: **ExecutingPlayer** → back;
routine **Sleeping**; stance **Staggered / KnockedDown**; Dead. Warning / Engaging basics and the damage rules are
in **Rules** below.

| File | Read before touching |
|------|----------------------|
| `PERCEPTION.md` | `EntityPerception`, `TheftPursuitRegistry`; brain states **Suspicious / Searching / Watching / Pursuing / Confronting / KeepingWatch**; witness, theft pursuit + return, trespass (+ escalation fight), hearing, patrol detection, damage reaction (`NotifyHitBy`), sneak attack (`IsUnawareOf`) |
| `COMBAT.md` | `EntityMeleeAttacker`, `AttackComboPlan`, `EntityAttackStep`, `SMB_EntityAttackState`; **Engaging / Attacking** with tactics, attack tokens, blocking (`EntityGuard`), potions (`EntityPotionDrinker`), stance (`EntityStance`, **Staggered / KnockedDown**) |
| `RANGED_EQUIPMENT.md` | `EntityArcher`, NPC `BowAimCorrection`, `NpcArmament` (loadout, fists vs weapon, draw / sheathe, ranged switch, `WeaponSwap`, save) |
| `KNOCKOUT.md` | `EntityHealth` death / knockout / execute, `KillCredit`, brawl retaliation, **Looting** state, the murder fight (`MurderFight`, `MurderFightRules`, `EntityBrain.MurderFight.cs`: **Fleeing / ExecutingPlayer**) |
| `RELATIONS.md` | `PlayerRelationship`, friendly assist / grace, relationship barks, `FactionSO.Defends` / `AidGroupSO`, `TryJoinNearbyFight` |
| `NPC/CLAUDE.md` | **Idle / Patrolling** routine targets (`SetRoutineTarget`, `NpcRoutine`), **Sleeping**, **Intercepting** (`TollGate`, `NpcApproachTalk`), `NPCPresence` (forced topics, talk openers, dialogue close), StartingTown routine cast |

---

## Factions & registries

- **`FactionMember` — one faction source per GO:** an entity always uses `PersistentID.Entity.Faction` (the `Entity` SO);
  the serialized `_faction` is only for a GO without an Entity — the Player (`Faction_Player`). `_faction` set on an entity →
  `GameLog.Error`, ignored. `IsPlayer` = an `IStealthTarget` component exists (even disabled). Brain / perception / attacker
  resolve the same-GO member in `Awake` (no inspector field). Consumers read `member.Faction` at query time — never copy it
  into their own field (future runtime faction change). **Only the player may implement `IStealthTarget`** (it is the
  player marker).
- **`TargetRegistry`:** reset on play-mode enter (`SubsystemRegistration`). `Player` = the registered `IsPlayer` member (null
  when absent; a second one is ignored with a warning, promoted if the first unregisters) — how non-player systems
  (`NPCPresence`) get the player's faction; Player-side systems (`LockOnSystem`, `SleepSystem`) read their own same-GO
  `FactionMember`, the same component. `NPCPresence` warns once if it is null. `FindClosestHostile(..., skipStealthTargets)` /
  `FindClosestHostileStealthTarget` / `FindClosestNonHostileStealthTarget` (witnesses). Hostility in every scan goes through
  `PlayerRelationship.IsHostileTo` (the player's standing with a catalog faction replaces the lists — `RELATIONS.md`).

---

## NPC appearance

- `NpcHeadAppearance`: in `Awake` swaps the model's Head SMR mesh + material to `NPCEntity.Head` (`HeadAppearanceSO`). An
  incompatible mesh (bind-pose count / values, bone indices) → warning, default head kept. Asset pipeline:
  `Art/Characters/Humanoids/HEADS_SKIN.md` → NPC head variants.
- `NpcFace` (spec-npc-talking-head-prototype; every NPC with a `_head`): added by `NpcHeadAppearance` when the head has a
  `FaceAnimationConfigSO` (`Data/Config/FaceAnimationConfig`). Drives the head's blend shapes: lips from
  `SpeechPlayback` (`Scripts/Audio/CLAUDE.md` → Lip sync), blinks, gaze at the player in a dialogue, smile / sad for
  Warm / Sad lines, eyes shut when down or asleep. It **polls everything** (no "line ended" event), holds while paused,
  and does nothing off screen or far. Math in `FaceRules` (`FaceRulesTests`).
- `NpcSkinTone`: in `Start` swaps every masked `SG_SkinLit` material under the model for a cached toned copy
  (`NPCEntity.SkinTone`); re-tones a rebuilt armor by polling `EquipmentVisuals.ArmorVisual` in `LateUpdate` (no cross-system
  event). A skin material without a mask (legacy / unbaked head) is kept, one warning; every shipped `M_Head_*` has its own
  mask. Cache (`SkinToneMaterials`): one copy per source × tone, plain materials (SRP Batcher-safe), cleared on
  `SubsystemRegistration`. Pipeline: `Art/Characters/Humanoids/HEADS_SKIN.md` → NPC skin tones.

---

## Monster rest

`MonsterRest` (spec-wolf-pair-meadow; on `Monster_FantasyWolf Variant`): phases Up → Resting → GettingUp (pure
`MonsterRestRules.Next`). Spot and facing = the scene transform at `Awake` (not saved; a loaded monster lies down again).
- **Brain hook** (`EntityBrain`, `HasRest`): `Tick(idle, atSpot)` runs every frame after the perception tick and
  **before the stance gate**, so a hit that takes a lying monster out of Idle stands it up at once. While `IsHolding`
  (the get-up clip, `_getUpHold` 1.2 s) the state already chosen (Warning, Engaging...) waits — same gate shape as the
  stance hold (`HoldAgentForReaction`, restored by `ReleaseRestHold`). Never a new brain state.
- Idle with a rest = `HandleRestIdle`: no wander, walk back to the spot; at the spot it turns to the spot's facing and lies
  down after `_lieDownDelay` (4 s). Starts lying (`_restAtStart`, rest loop at a random time, no lie-down clip).
- Driver hook `AIAnimationDriver.SetResting(resting, instant)` → `IsResting` bool; false (no `Resting` state, or a rest
  slot unmapped in the override) disables the component with one warning.
- Any damage calls `Disturb()` (up even when the brain stays Idle); lying more than 1.5 m off its spot (a load) → `Disturb()`;
  a fight restored from a save → `StandUp()` (no hold); death → `Clear()`. The spot is snapped to the NavMesh (2 m) and
  compared flat (x/z). `OnEnable` after `Start` resyncs the Animator; a restored corpse never starts resting.

## EntityPresence loot

`EntityPresence` sits on the `Entity_base.prefab` root, so every entity is found by `InteractionSystem` and
shows its world-space `EntityUI` on hover. `NameTag` is null-guarded (`""` without `PersistentID.Entity`).

- **Loot:** `IsLootable = IsDown && HasLoot` (`IsDown` = dead **or unconscious and not yet getting up**) (`HasLoot` = `InventorySystem.Count > 0`).
  When the get-up clip starts (`EntityHealth.GettingUp`), `EntityPresence` raises `GameEventSO_Inventory _onLootSourceLost`
  (`OnLootSourceLost`) with its inventory; `ContainerUI` closes if that inventory is the one open. Wired on `Entity_base`,
  `NPC_base Variant` and any non-prefab scene NPC. `CanInteract => IsLootable || IsExecutable` (an executable unconscious
  body takes focus even when empty, so the HUD `[F] Execute` row follows it — spec-npc-interaction-prompt-unify),
  `InteractPrompt` = `"Loot"` when lootable, else `""`. `Interact()` → `OpenLoot()` raises
  `GameEventSO_ContainerOpenRequest _onLootRequested` with the entity's `InventorySystem` and
  `takeOnly = true` — reusing the container pipeline (`ContainerSystem` / `ContainerUI`). An emptied dead body
  is inert (no focus, no prompt); an emptied unconscious one has focus but no `[E]` verb (`Interact()` no-op).
- `NPCPresence` (dialogue subclass, forced topics, talk openers, wiring gotcha): `NPC/CLAUDE.md`.

---

## Rules

- **No `event Action` across system boundaries** (project-context.md). `ICombatStateProvider` is polled via
  `GetComponent`; use a `GameEventSO<T>` channel if push is ever needed.
- `EntityHealth.MaxHealth` = `PersistentID.Entity.BaseHealth`, fallback `100f`.
- `PersistentID`, `AIAnimationDriver` and `NavMeshAgent` are **optional** — guard every access.
- **Passive entities** (e.g. `Entity_HumanoidNPC` — only the `NPC_base Variant` default; every scene NPC overrides
  it with its own `NPCEntity` asset, `DetectionRange 8`) have `_detectionRange = 0`. Any `WarningRange` vs
  `DetectionRange` check (`Entity.OnValidate`, `EntityBrain` guard) must skip when `DetectionRange <= 0`.
- **AI damage flows only through `EntityMeleeAttacker` hit windows — `EntityBrain` never calls `TakeDamage`.**
  `ExecuteAttack` = `BeginAttack(Entity.AttackDamage, hits)` (hits rolled in `[ComboHitsMin, ComboHitsMax]`,
  default 1/1) + `TriggerAttack()` + cooldown. Range decides *when* to swing, the hitbox *if* it lands. No
  hitscan fallback: a brain without an attacker logs `GameLog.Error` once in `Awake` (only when
  `DetectionRange > 0`).
- `EntityBrain` calls `EndAttack()` in `TransitionToDead` and `DisengageFromCombat`; the SMB covers state exits.
  `EntityBrain.Start` warns once when `ComboHitsMax` exceeds the driver's `MaxComboSteps`.
- **Brain gate:** `HandleAttack` returns while `_meleeAttacker.IsInAttackState` (after `FaceTarget()`, before
  the cooldown) — a ~3.3 s combo outlasts the 2 s cooldown and must not be cut. Interval =
  `max(cooldown, attack duration)`.
- **The brain faces its target while Attacking** (`FaceTarget()` every tick, `Entity.WarningTurnSpeed`) — a
  non-facing attacker whiffs.
- **Humanoid NPCs without a weapon fight unarmed** (random 1–3 hits of lead jab → hook → uppercut; hitboxes `Unarmed` =
  right fist, `UnarmedLeft` = left fist, opened by the id on each clip's hit events — left, right, left).
  Armed NPCs: `NpcArmament` (`RANGED_EQUIPMENT.md` → NPC equipment).
- One damage value per attack (`Entity.AttackDamage`, + the wielded weapon's `damageBonus` for an armed NPC). Two open hitboxes can each hit the same target once
  (dedupe is per `WeaponHitbox`).
- **Known gap:** spider `AttackRange` 0.8 is root-to-root, but agent avoidance holds it ≈ 1.0 m from an NPC →
  spiders engage NPCs but never bite them (they do bite the player). Retune the spider SO if needed.
- **`EntityBrain.IsAnyFighting(member)`** (static, over `_active`): some brain `IsFighting` that member — backs the player's `PlayerStateManager.IsAggroed` (aggro run / jump stamina costs, `Scripts/Player/PLAYER_STATES.md` → Aggro movement costs).
- **Fight record** (spec-save-in-combat, `EntityBrain.FightRecord.cs`, a partial of the brain): every brain is an
  `IFightRecordParticipant`. Engaging / Attacking the player (`IsInFightWith`; a Warning or a search is not recorded) → its
  save key (KilledFact GUID), spot, health, fists (`NpcArmament.FistsRequested`) and solo flag go into the save. On load it
  `StartBrawl`s the player unless already fighting him (first: it gets a sleeper up), warps back (NavMesh sample within 2 m,
  else a warning and it fights from where it stands), then takes its health through `EntityHealth.RestoreHealth`
  (`_previousHealth` zeroed first, so it is never read as a hit). Hostile NPCs too (aggro target set, blows still lethal).
  **Limits:** a toll, trespass or refused-return brawl comes back as a plain brawl (its owner — `TollGate`, the trespass /
  theft flags — is not a participant); NPCs fighting *for* the player, and NPC-vs-NPC fights, are not recorded.
- **Ladders** (`Scripts/World/Ladders/CLAUDE.md`): the brain waits while `NpcLadderUser.IsOnLadder`, chases through
  `Ladder.ChasePoint`, and stands aside in Idle / Patrolling / Searching while `IsGivingWay` (`TickGiveWay`: the states that set their goal once).
- **`EntityBrain.EndBrawl(target)`**: disengages a fight with that target back to the routine (story sequences calling off a
  scripted brawl); no-op otherwise.
- **Anything an NPC says** goes through `RaiseBark(BarkKind, shared set, duration, priority)` → `OnSpeechRequested`
  (`Scripts/Audio/CLAUDE.md` → NPC voices). It resolves the NPC's own set first (`NPCEntity.ResolveBarks`). A new bark
  situation = a new `BarkKind` value (append, the numbers are serialized). Only dialogue-window scolds pick their line here.
- **`EntityBrain.Say(barkSet, duration, priority)`**: a scripted line of the NPC (story sequences), never lost in a group
  reaction; false without lines or `_onSpeechRequested`.

---

## Code Review Checklist — AI

| Severity | Pattern |
|----------|---------|
| HIGH | Attacking entity without `EntityMeleeAttacker` on the root or `EntityAnimationEventReceiver` on the Animator GO — attacks animate but deal no damage |
| HIGH | `EntityBrain` (or any AI code) calling `TakeDamage` directly |
| HIGH | A damage source calling `TakeDamage(amount)` with a known attacker — use `TakeDamage(amount, attacker, damageType)` or brawls kill |
| MEDIUM | Hitbox GO under a ragdoll bone carrying a `Rigidbody` — drivers collect every child Rigidbody for the ragdoll |
| MEDIUM | Clip event id (`HitboxEnable("Bite")`) not matching a registered `_hitboxes` id — one warning, then silent misses |
| MEDIUM | `_onLootRequested` unwired on a prefab that has its own `EntityPresence` / `NPCPresence` — corpse never opens |
| MEDIUM | Raw `FactionSO.IsHostileTo` / `FactionSO.AreHostile` where one side can be the player — bypasses the player's faction standing; use `PlayerRelationship.IsHostileTo` / `AreHostile` (`RELATIONS.md`) |
