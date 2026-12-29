---
title: 'Readable monster bites: wind-up and attack sound'
type: 'feature'
created: '2026-12-29'
status: 'done'
baseline_commit: 'add37046cec542149ccc02fd1e56d5a040527732'
context:
  - '{project-root}/docs/World/Creatures/bestiary-rules.md'
  - '{project-root}/Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Sounds/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The bites hit 0.20 s (wolf), 0.23 s (spider) and 0.27 s (rat) after they start, inside or barely past the 0.25 s animation blend, and they make no
sound before the hit. The player can't learn them, nor answer with a dodge or a block (bestiary rule R6).

**Approach:** Hold a clear pose at the start of each project bite clip and move its hit window, keeping the strike as fast as today. Play one attack sound per
creature on the first frame of the wind-up.

| Creature | Tell → hit | Held pose |
|---|---|---|
| Giant rat (T0) | 0.37 s (frame 11) | up on its hind legs |
| Darkness spider (T1) | 0.47 s (frame 14) | body lifted off the ground, pose taken from the pack's `JumpBiteThreat` |
| Wolf (T1) | 0.53 s (frame 16) | head thrown back, jaws wide open |

## Boundaries & Constraints

**Always:**
- Pack clips are read, never edited. The project clips keep their GUID.
- From the strike on, speed, reach and hit-window length stay as today.
- The attack sound is data on the `Entity` asset, differs from the warning sound, and is heard for each creature that bites. No sound set = silent, no error.
- Turning toward the player until the hit window opens stays as it is.
- The spider's bite clip stops looping.

**Ask First:**
- More than 100 ElevenLabs credits (planned: 3 sounds × 3 takes, about 72).
- Any change to damage, cooldowns, ranges, stance, or the 0.25 s blend.

**Never:**
- Human NPC wind-ups or sounds, block / perfect-block sounds, attacks in turn, a forward step for monsters, new attacks.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Bite | Creature in range, cooldown over | Sound and pose start together; the hit window opens at the time above | N/A |
| Several bite at once | Three rats, same frame | Each one is heard | N/A |
| Interrupted | The player hits it during the wind-up | No hit window opens; the short sound finishes | N/A |
| Player walks away | Out of reach before the strike | The bite misses | N/A |
| Bite ends | Spider clip blends back to idle | No second hit window | N/A |
| No sound set | Humanoid NPC, giant viper | Silent | No warning logged |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Monsters/{FantasyWolf,DarknessSpider,GiantRat}/Animations/*_bite.anim` -- project copies, 30 fps, events in seconds
- `Assets/_Game/Art/Characters/Monsters/EntityBase.controller` -- any state → `Attack` over 0.25 s
- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- `NotifyAttackStateEntered` = first frame of the clip; already has `_onSfxRequested`, wired on the three prefabs
- `Assets/_Game/ScriptableObjects/Entities/Entity.cs` -- `_warningCue` is the pattern to follow
- `Assets/_Game/Editor/Characters/` -- home of the clip builders
- `Assets/Tests/EditMode/MonsterWarningTests.cs`, `NpcSwingSoundTests.cs` -- test patterns

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Editor/Characters/MonsterBiteBuilder.cs` -- menu `Tools/Combat/Rebuild Monster Bites`: from the pack clip, a table (pose, hold, events) and a time warp, rewrites the three clips in place -- tunable after a playtest
- [x] `.../Animations/*_bite.anim` -- rebuild; spider loop off
- [x] `Assets/_Game/ScriptableObjects/Entities/Entity.cs` -- add optional `_attackCue` and its getter
- [x] `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- play it in `NotifyAttackStateEntered` during an attack, with itself as emitter
- [x] `Assets/_Game/Art/Sounds/monsters/` -- `SFX_{Wolf,Rat,Spider}Attack_1..3` + `_Trim` files: instant attack, at most 0.8 s, levelled
- [x] `Assets/_Game/Art/Sounds/SFX/Cue_{Wolf,Rat,Spider}Attack.asset` -- 3D, min 3 m, max 20 m; assign to the three `EnemyType` assets
- [x] `Assets/Tests/EditMode/MonsterBiteTests.cs` -- time warp; per clip: tell → hit, window length, pose still held after the blend, no loop, attack shorter than its cooldown; per creature: own cue, not the warning's; none on NPCs; played once at the wind-up, before the window, per emitter, never without an attack
- [x] `docs/World/Creatures/` -- the three sheets, the R6 row and tested table of `bestiary-rules.md`
- [x] `Monsters/CLAUDE.md`, `Scripts/AI/COMBAT.md`, `Scripts/Audio/CLAUDE.md`, `Art/Sounds/CLAUDE.md` -- timings, builder, where the sound is raised, prompts

**Acceptance Criteria:**
- Given each creature biting in Play mode, when the bite starts, then its sound is requested on that frame and the hit window opens at the time above (± 0.05 s).
- Given a player standing still in range, when the bite lands, then it still hits, for the same damage.
- Given a player who raises an unshielded block, or dodges, after seeing the held pose, then the bite can be perfect-blocked or dodged.
- Given the full EditMode suite, when it runs, then it has no new failure.

## Spec Change Log

- 2026-12-29, review (patch, no spec change): the "Interrupted" row was not true. In Play, a creature hit during its wind-up still opened its window (rat 4/4,
  spider 4/4, wolf 2/4), because the attack clip plays on under the blend into the hit reaction. Fixed for monsters only (`HitCutsWindUp`, `CancelWindUp`),
  replayed in Play: 12 hits during the wind-up, no window; a hit after the window opens still does not stop the bite. KEEP: humanoids swing through a hit.
- Same review: the clips are written without the editor's copy of their curves (17 MB to 4.7 MB, same sampled values), the builder computes every bite before writing,
  and the tests also check the pose after the blend.

## Design Notes

The cooldown runs from the start of a bite, so bites come as often as today. Two side effects are accepted and left for the playtest: there is more time to
interrupt a bite by hitting the creature, and to walk out of its reach. NPC guards also get more time to raise their guard.

The spider chases and warns with its front legs already up, and its bite starts in that pose: only the lifted body sets the tell apart.

Prompts (close, dry, no reverb, no music, instant attack):
- Wolf: one vicious snapping bark-snarl, a lunge, very short
- Rat: one sharp aggressive squeak, high and raspy, very short
- Spider: one fast burst of chitin clicks ending in a sharp rasp, very short

## Verification

**Commands:**
- Unity MCP `read_console` after compiling -- expected: no `error CS`
- Unity MCP `run_tests` (EditMode) -- expected: all pass, no scene noise in `git status`

**Manual checks:**
- Play: log the bite timings of each creature and capture the held pose from the player's camera
- The user listens to the sounds and picks the takes to keep

## Suggested Review Order

**The wind-ups**

- One row per creature: how long it rises, holds, then strikes.
  [`MonsterBiteBuilder.cs:58`](../../Assets/_Game/Editor/Characters/MonsterBiteBuilder.cs#L58)

- Loads and computes everything before touching a clip.
  [`MonsterBiteBuilder.cs:98`](../../Assets/_Game/Editor/Characters/MonsterBiteBuilder.cs#L98)

- Lays the spider's lifted body over its bite.
  [`MonsterBiteBuilder.cs:176`](../../Assets/_Game/Editor/Characters/MonsterBiteBuilder.cs#L176)

**The sound**

- Played on the first frame of the clip, the attacker as emitter.
  [`EntityMeleeAttacker.cs:338`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L338)

- Optional cue on each creature, none on NPCs.
  [`Entity.cs:93`](../../Assets/_Game/ScriptableObjects/Entities/Entity.cs#L93)

**A hit stops the bite**

- Asked with the hit reaction, monsters only.
  [`EntityHealth.cs:236`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L236)

- Too late once the hit window has opened.
  [`EntityMeleeAttacker.cs:299`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L299)

- The switch between monsters and humanoids.
  [`AIAnimationDriver.cs:19`](../../Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs#L19)

**Checks and rules**

- Timings, held pose, cues, interruption.
  [`MonsterBiteTests.cs:82`](../../Assets/Tests/EditMode/MonsterBiteTests.cs#L82)

- The rule and the tested table.
  [`bestiary-rules.md:67`](../../docs/World/Creatures/bestiary-rules.md#L67)
