---
title: 'Visible and audible monster warning'
type: 'feature'
created: '2026-12-29'
status: 'done'
baseline_commit: '534609b1efaf00ca25781c06bc808a6537e982dd'
context:
  - '{project-root}/docs/World/Creatures/bestiary-rules.md'
  - '{project-root}/Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Sounds/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A monster that notices the player stops and faces them for 3 s before attacking, but it stands in its idle pose and makes no sound, so nobody can tell they are being warned (bestiary rule R5, a gap on all three creatures).

**Renegotiated by the user (2026-12-29, "Do both"):** a player who simply walked up was noticed inside `WarningRange` and attacked with no warning. The three creatures
now notice sooner, and warn for at least 1 s even up close.

**Approach:** Give the `Warning` state its own clip slot, mapped for every creature, and play one warning sound per creature when the warning starts. Poses: wolf `IdleAggressive` (snarl, chosen by the user), rat `Taunt`, spider `IdleThreat`. The three sounds are generated on ElevenLabs.

## Boundaries & Constraints

**Always:**
- The pose and the sound are used for nothing else.
- Pack clips are referenced, never edited.
- The cue is data on the `Entity` asset; no cue = silent, no error.
- Sounds follow `Art/Sounds/CLAUDE.md` (names, trim, import).

**Ask First:**
- Spending more than 225 ElevenLabs credits (3 sounds × 3 takes, 25 each).
- Changing distances, times, damage or bite clips.
- Any change to the look or sound of humanoid NPCs.

**Never:**
- Retiming the bites, the 0.25 s attack blend or the spider's looping bite; a question for the spider.
- Other monster sounds; new brain states; any change to when a humanoid NPC warns or attacks.
- Committing files that this work did not change.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Noticed in the band | Player between `WarningRange` and `DetectionRange` | Warning pose loops until the state ends; one sound at the start | N/A |
| Player leaves | Beyond `DetectionRange` | Back to idle; no second sound | N/A |
| Walking up | Player walks straight at it (3 m/s) | Noticed before `WarningRange`, warns | N/A |
| Noticed up close | First noticed inside `WarningRange` (running, a corner) | Pose and sound for 1 s, then attacks | N/A |
| Crossed early | Player crosses `WarningRange` less than 1 s into the warning | Attacks once the warning has lasted 1 s | N/A |
| Hit, or found again | Player hits it, or it finds them while searching | Fights at once, no warning (as today) | N/A |
| Resting wolf | Wolf lying down notices the player | Growl at once, gets up, then snarls | N/A |
| Two at once | Two wolves warn within 0.4 s | One growl, both snarl | N/A |
| No cue | Humanoid NPC, or a creature without one | Silent | No warning logged |
| No warning clip | Giant viper | Its own idle clip, never the wolf's | Test fails on an unmapped slot |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Monsters/EntityBase.controller` -- `Warning` state shares the `Idle` clip, so overrides can't tell them apart
- `Assets/_Game/Art/Characters/Monsters/Enemies/*.overrideController` -- wolf, rat, spider, viper mappings (key = original clip)
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `TransitionToWarning()` (~3603), the only entry to the state
- `Assets/_Game/ScriptableObjects/Events/GameEventSO_SfxRequest.cs` -- `Play(cue, position, emitter)`; skips a null cue
- `Assets/Tests/EditMode/NpcSwingSoundTests.cs` -- pattern for channel and prefab-wiring tests

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Characters/Monsters/EntityBase.controller` -- set the `Warning` motion to the pack's `FantasyWolf@IdleAggressive` (guid `1fda657c…`) -- its own slot
- [x] `Assets/_Game/Art/Characters/Monsters/Enemies/*.overrideController` -- map the new slot: wolf to itself, rat `GiantRat@Taunt` (`abe6c393…`), spider `DarknessSpider@IdleThreat` (`6321fac9…`), viper its own idle -- no creature plays another's clip
- [x] `Assets/_Game/ScriptableObjects/Entities/Entity.cs` -- add `_warningCue` (`SoundCueSO`, optional) and its getter
- [x] `Assets/_Game/Scripts/AI/EntityBrain.cs` -- add the `_onSfxRequested` channel; play the cue in `TransitionToWarning()` without an emitter, so a group shares the cue's cooldown
- [x] `Assets/_Game/Prefabs/Entities/Entity_base.prefab` -- wire `OnSfxRequested` on `EntityBrain`, inherited by the monsters
- [x] `Assets/_Game/Art/Sounds/monsters/` -- generate `SFX_WolfWarning_1..3`, `SFX_RatWarning_1..3`, `SFX_SpiderWarning_1..3`; run *Trim Clip Onsets*
- [x] `Assets/_Game/Art/Sounds/SFX/Cue_{Wolf,Rat,Spider}Warning.asset` -- `_Trim` clips, 3D, min 5 m, max 30 m, cooldown 0.4 s; assign to the three `EnemyType` assets
- [x] `Assets/Tests/EditMode/MonsterWarningTests.cs` -- `Warning` and `Idle` clips differ; every override maps the slot, and the three creatures to a clip other than their idle; each has a cue with clips and the channel on its prefab
- [x] `Assets/_Game/Scripts/AI/WarningRules.cs`, `EntityBrain.cs`, `Entity.cs` -- `_closeWarningTime` (0 = as before) and the two rules that use it
- [x] `EnemyType_{FantasyWolf,GiantRat,DarknessSpider}.asset` -- `DetectionRange` 10, `AwarenessFillTime` 0.3, `CloseWarningTime` 1
- [x] `EntityWarningStateTests.cs`, `MonsterWarningTests.cs` -- the real rules; a walking player is noticed before `WarningRange`
- [x] `docs/World/Creatures/` -- `bestiary-rules.md` (R5, *can't do yet*, tested table) and the three sheets
- [x] `Monsters/CLAUDE.md`, `Scripts/Audio/CLAUDE.md`, `Art/Sounds/CLAUDE.md` -- new-monster checklist, where the sound is raised, the prompts, and that Claude may generate sounds once the user agrees

**Acceptance Criteria:**
- Given the player standing 7 m from a wolf that sees them, when it notices them, then it growls at once and snarls within 0.5 s (a resting wolf: once it is up), in a pose clearly different from its idle.
- Given the same test with a rat (6 m) and a spider (7 m), then each shows its own pose and sound.
- Given a player walking straight at each creature at 3 m/s, when it notices them, then it warns before `WarningRange` (a resting wolf: it stands up before `WarningRange`, then warns).
- Given a player running at it, or first noticed at 3 m, then it warns for 1 s before it attacks.
- Given the full EditMode suite, when it runs, then it has no new failure.

## Spec Change Log

- 2026-12-29, implementation: the takes were too quiet (peak 0.05–0.43) and the wolf's were over the trimmer's 5 s limit, so the `_Trim` files were
  made by a script with the tool's encoder and import recipe: onset or chosen start, crop to 1.2–2.8 s, fade out, levelled. Credits: 72 of 225.
- The creature documents also hold corrections the user asked for before this spec: missing-clip steps in R5, blend note in R6, template v1.1, index.
- Review: `creatures/design.md` check mode reads the mapped clip and the cue; the tests look at every override of the controller.
- Review: the sound is skipped when the target is beyond `DetectionRange` in 3D, because the warning is cancelled on the next frame and comes back every few
  seconds (played: 3 times in 14 s, silent). The loop itself is older and is in `deferred-work.md`.
- After delivery, the user did not hear the rat. Played: a player walking straight up at 3 m/s is noticed at 1.5 m (rat), 2.7 m (spider), 2.1 m (wolf), inside
  `WarningRange`, so no warning starts. The acceptance check used a player standing in the band and missed it. Fixing it is under Ask First (distances, times).
- 2026-12-29, "Do both": all three now have `DetectionRange` 10 (rat 7, spider 9 before), `AwarenessFillTime` 0.3 (1 before) and `CloseWarningTime` 1 (new, 0 =
  attack at once as before, kept by humanoid NPCs). Played by script, player walking / running straight up, distance where the warning starts: rat 5.5 / 2.8 m,
  spider 7.1 / 5.1 m, wolf 4.6 / 1.5 m (it lies down and stands up for 1.2 s first: seen at 8.5 / 7.2 m). Each held the warning 1.0 s before attacking, also
  when the player appeared at 3 m, and the sound reached the listener. Leaving still cancels it.

## Design Notes

An override replaces a clip by its original, so two states with the same original always share the override: the state needs another original, not code.

Prompts (close, dry, no reverb, no music):
- Wolf: large wolf threat growl, low rumbling snarl through bared teeth, rising then held, no bark, no howl
- Rat: giant rat threat screech, harsh raspy squeal with a wet hiss, short
- Spider: giant spider threat hiss, dry breathy rasp with fast chitin clicking

## Verification

**Commands:**
- Unity MCP `read_console` after compiling -- expected: no `error CS`
- Unity MCP `run_tests` (EditMode) -- expected: all pass, no scene noise in `git status`

**Manual checks:**
- Play `StartingTown`: capture each creature's warning, and leave the range to see it stand down
- The user listens to the sounds and picks the takes to keep

## Suggested Review Order

**When the warning sounds**

- Entry point: the only place a warning starts, now with its sound.
  [`EntityBrain.cs:3608`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L3608)
- Silent when the next frame would cancel the warning (player far above or below).
  [`EntityBrain.cs:3623`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L3623)
- The sound is data on the creature; empty means silent.
  [`Entity.cs:50`](../../Assets/_Game/ScriptableObjects/Entities/Entity.cs#L50)
- Monsters warn even up close; `CloseWarningTime` 0 keeps the old behaviour.
  [`WarningRules.cs:10`](../../Assets/_Game/Scripts/AI/WarningRules.cs#L10)
- A warning ends by leaving, by time, or up close after 1 s.
  [`EntityBrain.cs:986`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L986)

**The pose**

- `Warning` gets its own original clip, so overrides can tell it from `Idle`.
  [`EntityBase.controller:616`](../../Assets/_Game/Art/Characters/Monsters/EntityBase.controller#L616)
- Rat mapped to `Taunt`; the other three follow the same pattern.
  [`GiantRat.overrideController:31`](../../Assets/_Game/Art/Characters/Monsters/Enemies/GiantRat.overrideController#L31)
- Viper keeps its own idle, never the wolf's snarl.
  [`GiantViper.overrideController:24`](../../Assets/_Game/Art/Characters/Monsters/Enemies/GiantViper.overrideController#L24)

**Sounds and wiring**

- Channel wired once, inherited by every monster.
  [`Entity_base.prefab:526`](../../Assets/_Game/Prefabs/Entities/Entity_base.prefab#L526)
- 3D, 5 to 30 m, 0.4 s shared cooldown.
  [`Cue_WolfWarning.asset:26`](../../Assets/_Game/Art/Sounds/SFX/Cue_WolfWarning.asset#L26)
- Prompts, and why the trim tool must not run on this folder.
  [`CLAUDE.md:98`](../../Assets/_Game/Art/Sounds/CLAUDE.md#L98)

**Tests and documents**

- Fails when an override leaves the slot unmapped.
  [`MonsterWarningTests.cs:63`](../../Assets/Tests/EditMode/MonsterWarningTests.cs#L63)
- Checklist line for the next monster.
  [`CLAUDE.md:77`](../../Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md#L77)
- Rule R5, and what to do without a warning clip.
  [`bestiary-rules.md:45`](../../docs/World/Creatures/bestiary-rules.md#L45)
