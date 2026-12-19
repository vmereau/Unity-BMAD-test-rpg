# Knockout — Unconscious, kill credit, execute, Looting

> Read when touching `EntityHealth` death / knockout / execute, `KillCredit`, brawl retaliation, or the `EntityBrain`
> **Looting** state (`TryStartLooting`).
> Specs: `spec-unconscious-knockout`, `spec-knockout-xp-reward`, `spec-kill-xp-credit-assist`, `spec-execute-unconscious-npc`,
> `spec-knockout-gold-looting`.

---

## Unconscious

- **Who decides:** the victim. Hits go through `IDamageable.TakeDamage(amount, attacker, damageType)` (`PlayerCombat.ResolveHit`,
  `EntityMeleeAttacker.HandleHit`); `TakeDamage(amount)` = unknown source = lethal. A 0-HP blow is a **knockout** when
  `FactionMember.IsKnockoutPair(attacker, victim)`: both `IsHumanoid` (`IsPlayer` or `Entity is NPCEntity`) and not
  `PlayerRelationship.AreHostile` (standing-aware with the player, `RELATIONS.md`) (pure rule `Game.Combat.KnockoutRules`, `KnockoutRulesTests`). Monsters / hostiles / unknown
  always kill, even a downed target. No `RegisterDeath`, no kill, no kill XP. A knockout **credited to the player** calls
  `PersistentID.RegisterKnockout()` → one-time knockout XP per NPC (`Scripts/Player/Progression/CLAUDE.md`);
  an uncredited one leaves the claim free.
- **Player credit (`KillCredit`):** resolved by `EntityHealth` at death / knockout from the
  killing blow's `GameObject` (execute = the executor): player → Friendly NPC (`PlayerRelationship.Of`) **within
  `CombatConfigSO.friendlyAssistRange` of the player** (spec-faction-7: membership makes a whole faction Friendly, so a
  guard's kill across the map pays nothing; no config → no Friendly credit; `KillCredit.FriendlyInRange`) → assist
  (`EntityHealth.PlayerDamaged`: the player landed damage since `OnEnable`) → none. Unknown source → assist only. The kill
  fact is always recorded (`RegisterDeath(credited)`); only kill / knockout XP depends on it. Pure `Evaluate` (`KillCreditTests`).
- `EntityHealth` (needs `_combatConfig`, wired on `Entity_base` + any non-prefab scene NPC — null = always lethal):
  `IsUnconscious` from the knockout until the get-up clip ends. HP regains linearly to
  `CombatConfigSO.unconsciousRecoverHealthFraction` over `unconsciousDuration`, then `AIAnimationDriver.SetUnconscious(false)`
  (get-up), then `getUpDuration` later `RegainedConsciousness`. A knockout-pair hit while down is ignored — the only
  finishing move is the player's execute stomp (below). Same-GO events `KnockedOut` / `RegainedConsciousness`. `OnEnable` resets it (not saved).
- `EntityBrain`: `KnockedOut` → target dropped, combat off, attack ended, perception reset, agent held, state Idle;
  `Update` returns early while unconscious (no perception); `RegainedConsciousness` → `ResumeNonCombat()` then
  `EntityRecovery.Begin` (eats / drinks back to health, `COMBAT.md` → Post-fight recovery) (routine, never
  a re-attack). Routine requests / thefts / damage reactions are stored or ignored while down. `HasValidTarget` is false for
  an unconscious target this brain could only knock out → the winner disengages to its routine.
- **Brawl retaliation:** `HandleHealthChanged` with a known, live, conscious, **non-hostile** attacker forming a knockout
  pair with this entity (and `DetectionRange > 0`) → `EntityMeleeAttacker.SetAggroTarget(attacker)` + engage (same aggro
  mechanism as the trespass escalation fight). Passive NPCs still never fight back.
- `EntityStance` / `PlayerStance` treat unconscious like dead (meter refilled, `Apply` ignored); hit resolvers skip stance
  on an unconscious target. `EntityPresence.IsAliveAndOutOfCombat` is false while down.
- A loot screen open on an NPC that gets up closes (`OnLootSourceLost`, `CLAUDE.md` → EntityPresence loot).
- **Execute:** `EntityHealth` implements `Game.Combat.IExecutable`. `CanBeExecuted` =
  unconscious, not getting up, not dead, `NPCEntity.CanBeExecuted` (per-NPC opt-out, default true). `ExecutePoint` = the
  body Animator's Chest bone (fallback Hips, then root). `Execute(executor)` → `Die(ragdollNow: true)`: a normal death
  (`RegisterDeath`, kill XP, lootable corpse) but straight to ragdoll — the standing death clip would lift the lying body.
  Player side: `Scripts/Combat/EXECUTE.md`.
- **Murder** (spec-faction-5-witnessed-murder-and-fine): an execute by the player is the only murder (a knockout, a kill by
  anyone else, a fall or an unknown source never is). Before `Die`, `CollectWitnessedMurder` takes the victim's catalog
  factions (combat + `NPCEntity.ServiceFaction`) and asks `EntityBrain.CollectMurderWitnessFactions` who sees it now
  (`PERCEPTION.md` → Murder witnesses); after `Die`, `RecordMurder` hands the factions a witness belongs to to
  `PlayerFactionState.RecordWitnessedMurder` (listeners see a dead victim): one named fine record owned by those factions,
  no area law (earned Shunned until each is paid, expulsion of a member — `Scripts/Factions/CLAUDE.md` → Murder and fine). No report step and no witness reaction. **This immediate rule is only
  the fallback of a region without a `MurderFight`**; StartingTown has one (below).

## Murder fight (spec-murder-fight)

A scene component `MurderFight` (StartingTown root `AreaRules`, beside `AreaLaw` / `BrawlCrowd`; static `Current`) holds
the **pending murder**: victims + witnesses. Pure rules in `MurderFightRules` (`MurderFightRulesTests`).

- **Start:** `EntityHealth.Execute` by the player with a `MurderFight` → `EntityBrain.CollectMurderWitnesses` before `Die`
  (`WouldWitnessMurder`, or a crowd spectator alive, conscious, awake and within max(DetectionRange, DisengageRange) of the
  body), then `MurderFight.OnMurder` after it. Each new
  witness gets a role (`ClassifyMurderWitness` → `MurderFightRules.Classify`): personal friend (`IsFriendlyByOverride`),
  already Hostile to the player, or a faction hostile to the victim's (combat lists either way, or the catalog pair
  `PlayerFactionState.AreFactionsHostile`) → **Out**; can't fight (passive / no attacker) or `CombatStyleSO.fleesLethalFight`
  (`CombatStyle_Untrained` only) → **Flee**; else **Fight**. No Fight / Flee witness and nothing pending → no crime.
- **Joins:** every later execute (its witnesses added; a witness keeps its first role, and one back on its routine
  hunts or runs again) and every NPC the player kills while
  pending, unless Hostile to him (`EntityHealth.Die` → `OnKilled`). One entry per body.
- **Lethal pair:** a reporting witness sets `FactionMember.ReportsMurder`; `IsKnockoutPair` is false between it and the
  player both ways. Its perception sees the player in hostile mode (`MurderFight.IsHunting`, ahead of trespass / witness),
  and a re-detection engages (fighter) or runs (fleer) at once, never a Warning (`TryRespondAsMurderWitness`, from
  `RespondToDetectedTarget` and `HandleSearching`; a refused `StartBrawl` falls back to the ordinary response). Only a
  fighter gets the hostile-mode scan; a fleer sees him again through its ordinary sight (DetectionRange < the
  DisengageRange it stops at: no edge bounce). Fighter = `StartBrawl(player)` armed + `Barks_Murder_Alert`. A hit by the
  player: no friendly grace; a fleer that can fight turns fighter (`OnHitByPlayer`). A witness never assists the player, and
  `TryDefendMember` never joins a witness's fight with the player (non-witnesses stay out).
- **Fleeing** state (non-combat, `EngageSpeed`): legs of `CombatConfigSO.murderFleeDistance` away from the player, sampled on
  the NavMesh, farther from him than it stands (directions 0, ±35, ±70, ±110°); a new leg on arrival or when the player cuts
  ahead; cornered (no leg) it stands still and tries again after `LoseSightTime`. `Barks_Murder_Flee` once. Lost at `DisengageRange` or `LoseSightTime` unseen → routine (role kept: it runs again
  if it re-detects him). Perception tracks it like an alert (`IsAlertedOnStealthTarget`). Dialogue refused
  (`ICombatStateProvider.IsInCombat` is true while Fleeing / ExecutingPlayer, explicitly implemented).
- **Losing:** a reporting witness's 0-HP blow downs the player for execution (`PlayerHealth`, `IExecutionVictim`: unconscious,
  no recovery; a witness's blow on an unconscious player is ignored, whoever knocked him out). Never without a
  `CombatConfigSO` on the `MurderFight` (the blow kills). Every witness's target is then invalid (`IsDownedMurderer`): it
  stands back (`StandDownFromMurderer`, never loots). `MurderFight.Update` sends the nearest free fighter
  (`BeginExecutingPlayer` → **ExecutingPlayer**: walk at `BaseSpeed` until the chest is within `executeRange`, align like
  the player's stomp over `executeAlignDuration` with `NavMeshAgent.Move`, `AIAnimationDriver.SetExecuting(true)` +
  `Barks_Murder_Execute`, kill on `ExecuteImpact` after `executeMinEventDelay` or at `executeClipDuration`, end on
  `ExecuteEnd` or + `executeWatchdogMargin`). Hit, staggered, knocked out, killed, disabled, can't reach (invalid / short
  partial path, `SetDestination` refused; it stomps only within `executeRange` across and in height) → it gives up and the
  next nearest fighter comes. A failed one is not asked again during that downing and no longer counts as able: no
  enabled, conscious fighter left that hasn't failed → `RecoverFromExecution` (a normal knockout from then on). Nobody done in
  `murderExecutionTimeout` → `Execute(null)` (death). Downed while swimming → plain death.
- **Settling** (each `Update`, never while the player is unconscious — downed or knocked out by anyone — or dead): no
  enabled witness Engaging / Attacking / Warning on him, Searching with him as aggro target, Fleeing or ExecutingPlayer → **final** if a witness lives (unconscious counts),
  else **no crime**. Final makes every death one **fine record** (spec-fine-records): `RecordWitnessedMurder(victim's catalog
  factions, law, name)`, no witness-faction filter. The law = `AreaLaw.CurrentLaw` read when the victim joins (`AddVictim`),
  unless it is hostile to one of the victim's factions (combat lists either way, or the catalog pair); the name =
  `NPCEntity.entityName`. Both are saved per victim (`MurderVictimSaveData.displayName` / `lawFactionId`). Authority-dead
  log as before. Then the murder clears (`LeaveMurder`: roles off, a
  fleer stops) — no attack on sight afterwards.
- **Region unload** (`OnDisable`, not loading) → settles at once by "a witness alive" (a downed player is released:
  `RecoverFromExecution`); during a load → dropped (the load restores its own record); leaving play / quitting
  (`Application.quitting`) → dropped, nothing recorded.
- **Save:** `FightSaveData.murder` (`MurderSaveData`: victims = key + catalog `factionId`s; witnesses = key, role, `hunting` (fighting,
  searching for him or running when saved), spot / rotation / health). Capture skips dead witnesses and keyless victims. Restore clears, rebuilds,
  `EntityBrain.FindByFightKey`; a missing or dead witness is skipped (none left → no crime next frame). Fighters in a fight
  come back through their own fighter entries, a hunting fighter outside one (searching) brawls him again from where it
  stands; a hunting fleer goes back to its spot and runs on.
- **Known limits:** the guard sheathes its weapon as the execute starts (the sheathe watchdog warns, no visual break
  seen); `ReportsMurder` reaches no ranged code path beyond the knockout pair; the executioner ignores scenery between
  the body and its stance (the player's stomp checks access, the NPC walks a NavMesh path).

---

## Knockout loot — `Looting` state

- **Who:** only the NPC whose blow knocked the **player** out. `EntityMeleeAttacker.HandleHit` records the victim when
  `IsUnconscious` flips inside its own `TakeDamage` call; `TakeKnockedOutVictim()` reads + clears it (also cleared by the
  next `BeginAttack`). The brain's `!HasValidTarget()` branch in `HandleEngage` / `HandleAttack` calls `TryStartLooting()`
  before disengaging. Other brawlers disengage as before.
- **Flow:** combat off (aggro cleared), perception reset, taunt bubble (`CombatConfigSO.knockoutLootTauntBarks`), walk at
  `BaseSpeed` → flat distance ≤ `knockoutLootReachDistance` → stop, `AIAnimationDriver.TriggerPickUp()` → at
  `knockoutLootGrabTime` raise `OnGoldTheftRequested` (`GoldTheftRequest`, base + random fraction in
  `[knockoutLootFractionMin, Max]`; the player's `GoldSystem` deducts with `Game.Economy.GoldTheftRules`) → `Taken` ×
  `knockoutLootGold` into its own `InventorySystem` → thanks bubble (had ≥ base) or poor bubble → `ResumeNonCombat()` at
  `knockoutLootClipDuration`. The gold is lootable back like any NPC inventory (and saved with it).
- **Timing:** the grab / end timers start when the animator is actually in `PickUp` (`AIAnimationDriver.IsPickingUp`;
  1.5 s fallback) — on arrival the Base Layer is often still blending out of the knockout punch.
- **Cancel:** the victim must stay "lying" = `IsUnconscious` and not `IKnockoutRecovery.IsGettingUp` (`PlayerHealth`).
  Up before the grab (walking or mid-clip) → no gold, `EndLooting` → routine. Every exit (end, cancel, hit reaction,
  hostile spotted by the throttled radius scan, own knockout, death, `OnDisable`) goes through `StopLooting()` →
  `AIAnimationDriver.CancelPickUp()` (resets the `PickUp` trigger, blends a playing clip back to locomotion — an
  unconsumed trigger would otherwise fire on the next locomotion entry). The end waits while the cursor is unlocked (the
  player may be up and talking to the robber). Unreachable body: invalid path, or a partial path ending > 2 × reach away
  → gives up. The attacker's knockout record is cleared on disengage / own knockout / death / disable, so a stale one
  can't make it loot someone else's knockout.
- Setup (warned once if missing): `EntityHealth._combatConfig` with `knockoutLootGold`, a same-GO `InventorySystem`,
  `EntityBrain._onGoldTheftRequested` (wired on `Entity_base` and any non-prefab scene NPC). Looting is reactive to hits (in
  `HandleHealthChanged`'s list), ignores thefts, stores routine requests; not unaware (no sneak bonus). Bubbles fall back
  to the default duration / priority without a stealth config.
