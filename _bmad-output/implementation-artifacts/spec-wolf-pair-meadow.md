---
title: 'Wolf pair at the wolf meadow: wolf prefab from the Fantasy Wolf pack, resting by the carcass until they notice the player'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'c45e34d1'
context:
  - '{project-root}/Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Area 1's wilds have no wild creatures: the wolf meadow (75, −125) holds two `Marker_Wolves` capsules
(`Enemies/WildsMarkers`), and the only monster prefab is the cave spider. `EnemyType_FantasyWolf` and
`FantasyWolf.overrideController` exist from the early epics, but there is no wolf prefab.

**Approach:** Build `Monster_FantasyWolf Variant` (an `Entity_base` variant, same recipe as the spider) from the pack's
Fantasy Wolf. Place two of them on the markers, lying by the dragged carcass. A new rest behaviour lets a monster lie
down while idle and get up (a held get-up clip) when anything takes it out of Idle. Then it fights as a normal monster.

## Boundaries & Constraints

**Always:**
- Keep the existing `EnemyType_FantasyWolf` stats: level 5, 70 HP, 18 bite, knockdown. Change only what a quadruped
  needs: eye height at the scaled head height, and attack and stopping range from the measured bite reach.
- The rest behaviour is opt-in per prefab. A monster without it (the spider) behaves exactly as today.
- Resting = lying-down clip, then a looping rest clip. The monster does not wander while resting. Leaving Idle for any
  reason (detection, damage, defending a packmate, a brawl) plays the get-up clip. The brain holds still for its length
  and then carries on into the reaction it chose. Perception keeps ticking during the hold.
- At scene start a resting monster begins already lying down (no lie-down clip). After a fight, back in Idle, it returns
  to its spot and lies down again after a short delay.
- Rest state is not saved: a loaded wolf in Idle lies down as at scene start.
- Vendor rule: the HEROIC FANTASY pack is gitignored. The bite clip is copied to a project `.anim` and its events are
  authored there. Never edit the pack's FBX files or metas.
- New Animator states go in the shared `EntityBase.controller`. Every override controller in use (spider) maps the new
  clip slots to one of its own clips.
- The wolf pair defend each other (the `Monsters` faction already does mutual defense).

**Ask First:**
- If the pack wolf at about 0.75 scale reads wrong next to the player (too big or too small), ask before settling another scale.
- Any change to the brain's state machine beyond the rest hold and gate.

**Never:**
- No loot: pelt and raw meat are the next spec (`deferred-work.md` → spec-wolf-pair-meadow).
- No wolf sounds (howl, growl, bite), no warning-specific clip, no root motion, no run-bite or jump-bite attacks.
- No change to the spider, to `EnemyType` defaults or to NPC sleep and activities.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Player sneaks close | Wolves resting, player enters detection | Wolf gets up (hold), then Warning or Engaging as today | N/A |
| Hit while lying | Player hits a resting wolf | Gets up, then engages. The other wolf gets up and joins | N/A |
| Fight ends | Player flees past disengage range | Wolf returns to its spot and lies down after the delay | N/A |
| Dies during get-up | Lethal hit in the hold | Death plays, the hold ends | N/A |
| No rest clips mapped | Override lacks the rest slots | Monster without rest unaffected | Rest component warns once and disables itself |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- Idle handling (`HandleIdle` ~707, `ExecuteIdle`), stance hold gate (`Update` 577-585, `HoldAgentForReaction` 2913) to copy for the get-up hold
- `Assets/_Game/ScriptableObjects/Entities/Monsters/MonsterEntity.cs` -- `ExecuteIdle` wander (20-40)
- `Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs`, `MonsterAnimationDriver.cs`, `MonsterAnimationBridge.cs` -- driver hooks and the five monster parameters
- `Assets/_Game/Art/Characters/Monsters/EntityBase.controller` -- shared monster controller (built on the wolf clips)
- `Assets/_Game/Art/Characters/Monsters/Enemies/FantasyWolf.overrideController`, `DarknessSpider.overrideController`
- `Assets/_Game/Data/Enemies/EnemyType_FantasyWolf.asset` -- wolf stats
- `Assets/_Game/Prefabs/Entities/Monsters/Monster_DarknessSpider Variant.prefab` -- recipe to mirror
- `Assets/Tests/EditMode/EntityWarningStateTests.cs` -- pure brain-rule tests (model for the rest rules)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/AI/MonsterRest.cs` (+ pure `MonsterRestRules`) -- opt-in component: rest spot, lie-down delay, get-up hold length, resting / getting-up state; driver calls -- rest behaviour
- [x] `Assets/_Game/Scripts/AI/EntityBrain.cs` -- with a `MonsterRest`: in Idle at its spot, start resting (no wander); on leaving Idle, start the get-up and gate state handling like the stance hold, then resume the stored reaction -- integration
- [x] `Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs`, `MonsterAnimationDriver.cs`, `MonsterAnimationBridge.cs` -- `SetResting(bool)` hook, `IsResting` parameter -- animation
- [x] `EntityBase.controller` -- `IsResting` bool; `LieDown` → `Resting` (loop) → `GetUp` states; spider override maps the new slots to its idle -- animation
- [x] `Assets/_Game/Art/Characters/Monsters/FantasyWolf/Animations/fantasyWolf_bite.anim` -- project copy of `FantasyWolf@Bite` with `HitboxEnable/Disable("Bite")` at the measured lunge, assigned in the wolf override -- attack
- [x] `Assets/_Game/Prefabs/Entities/Monsters/Monster_FantasyWolf Variant.prefab` -- spider recipe: visual at ~0.75 scale, URP material from the pack, Box hurtbox on Layer 7, `Hitbox_Bite` (Pierce) under the jaw or head bone, NavMeshAgent sized to the body, `MonsterRest` on -- prefab
- [x] `EnemyType_FantasyWolf.asset` -- eye height, `AttackRange` / `EngageStoppingDistance` from the measured reach -- data
- [x] StartingTown scene -- two wolf instances under `Enemies/MeadowWolves` on the `Marker_Wolves` spots, on the NavMesh, facing `WolfMeadow/Body`, unique `PersistentID`s; delete both `Marker_Wolves` -- placement
- [x] `Assets/Tests/EditMode/MonsterRestRulesTests.cs` -- matrix rows as pure rules -- tests
- [x] `Prefabs/Entities/Monsters/CLAUDE.md`, `Scripts/AI/CLAUDE.md`, `docs/World/Areas/area-001/spatial-design.md` (queue: wolf prefab done) -- docs

**Acceptance Criteria:**
- Given the scene starts, when the player reaches the meadow, then both wolves lie by the carcass with the rest loop and do not wander.
- Given a wolf bites the player, when the bite lands at its lunge frame, then the player takes Pierce damage and can be knocked down. A bite out of reach never hits.
- Given the spider's cave, when the spider idles and fights, then it behaves as before (no rest states entered).
- Given EditMode tests run, then all pass and the console shows no `error CS`.

## Design Notes

The get-up hold mirrors the stance hold: `Update` skips the state switch while the hold runs and stores the chosen
reaction (as `_engageAfterRecovery` does). It never adds a new brain state. `MonsterRest` owns the timers, and the brain
only asks `IsHolding` and calls `BeginRest` / `GetUp`.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all green, then `read_console` shows no `error CS`

**Manual checks:**
- Play from the quarry road to the meadow: the wolves rest, get up, fight as a pair, and lie down again after a flee. Capture before and after.
</content>
</invoke>
<invoke name="Bash">
<parameter name="command">cd /d/github/perso/Unity-BMAD-test-rpg && wc -w _bmad-output/implementation-artifacts/spec-wolf-pair-meadow.md
## Spec Change Log

- 2026-12-21 review (patches only, no loopback): hold gate skipped once dead and the rest cleared on death; any damage
  disturbs a lying monster; a wolf loaded lying off its spot gets up; a fight restored from a save stands it up with no
  hold; `OnEnable` resyncs the Animator; a restored corpse never starts resting; the spot is snapped to the NavMesh and
  compared flat; the "no rest clips" check now reads the override's slots (wolf override maps its three slots
  explicitly). Found in the play check: a wolf killed out of view (Animator culled) stayed standing, since the empty
  `Dead` state wrote nothing; `Dead` now plays the death clip held at its last frame (`DeadTime` motion time), write
  defaults back on.

## Suggested Review Order

**Rest in the brain**

- Entry point: rest tick before the stance gate, then the get-up hold gate.
  [`EntityBrain.cs:580`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L580)

- Hold waits the chosen state; skipped once dead.
  [`EntityBrain.cs:596`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L596)

- Idle with a rest: walk back, stop at the spot, no wander.
  [`EntityBrain.cs:751`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L751)

- Flat, NavMesh-snapped arrival check.
  [`EntityBrain.cs:744`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L744)

- Restores the agent the hold stopped, unless the stance owns it.
  [`EntityBrain.cs:782`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L782)

- Any damage gets a lying monster up.
  [`EntityBrain.cs:2882`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2882)

- Death clears the rest; a restored fight skips the hold.
  [`EntityBrain.cs:3610`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L3610)
  [`EntityBrain.FightRecord.cs:58`](../../Assets/_Game/Scripts/AI/EntityBrain.FightRecord.cs#L58)

**Rest component and rules**

- Pure phase rules: Up → Resting → GettingUp.
  [`MonsterRestRules.cs:24`](../../Assets/_Game/Scripts/AI/MonsterRestRules.cs#L24)

- Phase edges drive the animation; turns to the spot's facing.
  [`MonsterRest.cs:76`](../../Assets/_Game/Scripts/AI/MonsterRest.cs#L76)

- Starts lying; disables itself without mapped rest clips.
  [`MonsterRest.cs:49`](../../Assets/_Game/Scripts/AI/MonsterRest.cs#L49)

**Animation seam**

- Virtual seam, false for humanoids.
  [`AIAnimationDriver.cs:39`](../../Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs#L39)

- Checks the override maps all three rest slots.
  [`MonsterAnimationDriver.cs:61`](../../Assets/_Game/Scripts/Core/Animations/MonsterAnimationDriver.cs#L61)

- No-ragdoll death: jump a restored corpse to `Dead`.
  [`MonsterAnimationDriver.cs:100`](../../Assets/_Game/Scripts/Core/Animations/MonsterAnimationDriver.cs#L100)

- `IsResting` bool; instant start at a random loop time.
  [`MonsterAnimationBridge.cs:73`](../../Assets/_Game/Scripts/Core/Animations/MonsterAnimationBridge.cs#L73)

**Peripherals**

- Rest rule tests.
  [`MonsterRestRulesTests.cs:1`](../../Assets/Tests/EditMode/MonsterRestRulesTests.cs#L1)
