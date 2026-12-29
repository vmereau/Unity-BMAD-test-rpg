---
title: 'Readable heavy blows from human NPCs: wind-up and warning sound'
type: 'feature'
created: '2026-12-29'
status: 'done'
baseline_commit: 'a4455350199919d27afb1af98780875242ddcf59'
context:
  - '{project-root}/.claude/rules/attack-pipeline.md'
  - '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md'
  - '{project-root}/Assets/_Game/Art/Sounds/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A human NPC's heavy blows give no warning. Combo finishers land 0.40–0.60 s after they start and the only sound, the whoosh, plays when the hit
window opens. The kick takes 0.80 s but is just as silent.

**Approach:** Each heavy blow plays its own sound on the first frame of its wind-up: an effort grunt for the finisher (block it), a boot scrape and cloth snap
for the kick (a normal block fails). Finishers also wind up slower, by fighter tier, for NPCs only.

| Tier | Wind-up speed | Start → hit, today → new |
|---|---|---|
| Untrained | × 0.6 | hook 0.47 → 0.78 s, second sword cut 0.42 → 0.70 s |
| Trained | × 0.7 | uppercut 0.40 → 0.57 s, sword finisher 0.52 → 0.74 s |
| Expert | × 0.85 | uppercut 0.40 → 0.47 s, cross punch 0.50 → 0.59 s |

Finisher = the last hit of a combo of two hits or more. Opening and middle hits, and single hits, stay as fast and as quiet as today.

## Boundaries & Constraints

**Always:**
- The player's attacks keep their timings and sounds. Attack clips and `Humanoid_Template.controller` are not edited.
- The slowdown ends when the hit window opens: strike, window length, damage and reach stay as today.
- It uses the `AttackSpeed` parameter, never `Animator.speed` (owned by `HitStopBody`).
- Wind-up speed is data on `CombatStyleSO`; no style = × 1.
- The scripted forward step covers the same distance, in time with the slowed clip.
- However an attack ends, the next one starts at × 1.

**Ask First:**
- More than 100 ElevenLabs credits (planned: 4 grunts + 3 kick sounds, about 56).
- Tier speeds other than those above; any change to damage, cooldowns, stance, block chances or reaction delays.

**Never:**
- The player's attacks, monsters, block / perfect-block sounds, glints or hit flashes, off-screen indicators, new attacks, a slower kick.
- Existing pain grunts as a warning.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Finisher | Last hit of a 2–4 hit combo starts | Grunt once, slow wind-up; × 1 when the window opens | N/A |
| Light hit | Single hit, or not the last of a combo | No warning, × 1 | N/A |
| Kick | `BeginKick` succeeds and its state starts | Kick sound once, × 1 | N/A |
| Interrupted | Stagger, knockdown, death, block or weapon swap during a slow wind-up | No hit; next attack at × 1; the short sound finishes | N/A |
| Hit-stop | NPC hit during a slow wind-up | Freezes, then resumes the slow wind-up | N/A |
| Two fighters | Both start a finisher on the same frame | Both are heard | N/A |
| Data missing | No cue, no style, or a monster | Silent and / or × 1 | No warning logged |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- `NotifyAttackStateEntered` (wind-up start), `CommitSwing` (window opens), `BeginAttack` / `EndAttack`, `_isKick`, `_swingSounds` (humanoids only)
- `Assets/_Game/Scripts/AI/AttackComboPlan.cs` -- `CurrentStep` / `TotalHits`
- `Assets/_Game/Scripts/AI/EntityAttackStep.cs` -- step time, already scaled by `HitStopBody.TimeFactor`
- `Assets/_Game/ScriptableObjects/Entities/CombatStyleSO.cs` -- tiers in `Data/Entities/CombatStyles/`
- `Assets/_Game/Scripts/Core/Animations/` -- `AIAnimationDriver`, `HumanoidAIAnimationDriver`; `HumanoidAnimationBridge.SetAttackSpeed` drives `Attack_1..4_State`, not `Kick_State`
- `Assets/_Game/ScriptableObjects/Audio/CombatAudioSO.cs`, `Data/Audio/CombatAudio.asset` -- shared cues
- `Assets/Tests/EditMode/NpcSwingSoundTests.cs`, `MonsterBiteTests.cs`, `KickTests.cs` -- test patterns

## Tasks & Acceptance

**Execution:**
- [x] `AttackComboPlan.cs` -- add `IsFinisher` (total ≥ 2 and on the last step)
- [x] `CombatStyleSO.cs` + the three tier assets -- add `finisherWindUpSpeed` (0.3–1, default 1); set 0.6 / 0.7 / 0.85
- [x] `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `HumanoidAnimationBridge.cs` -- `SetAttackSpeed` (no-op for monsters); correct the "player only" comment
- [x] `EntityMeleeAttacker.cs` -- on state enter: play the finisher or kick cue (self as emitter, `_swingSounds` on) and set the wind-up speed; back to 1 on commit, begin and end; expose the current speed
- [x] `EntityAttackStep.cs` -- scale step time by that speed
- [x] `CombatAudioSO.cs`, `CombatAudio.asset` -- `npcFinisherTell`, `npcKickTell`
- [x] `Assets/_Game/Art/Sounds/humanoids/combat/`, `SFX/Cue_NpcFinisherTell.asset`, `SFX/Cue_NpcKickTell.asset` -- generate, trim to an instant attack, at most 0.6 s, level; 3D
- [x] `Assets/Tests/EditMode/NpcHeavyBlowTellTests.cs` -- every matrix row but hit-stop; tier values in order; step distance unchanged; shipped cues set, different, not the pain grunts
- [x] `COMBAT.md`, `Scripts/Audio/CLAUDE.md`, `Art/Sounds/CLAUDE.md`, `Animations/Combat/CLAUDE.md`, `Controllers/CLAUDE.md`, `deferred-work.md` -- rules, timings, prompts; close the entry

**Acceptance Criteria:**
- Given an NPC of each tier in Play mode, when it plays a finisher, then the sound is requested on the wind-up's first frame and the window opens at the new time (± 0.05 s).
- Given the player's fists and sword combos, when played before and after, then hit times are identical.
- Given a player who stands still in range, when a slowed finisher lands, then it still hits for the same damage.
- Given a hit-stop during a slow wind-up, when it ends, then `Animator.speed` is 1 and the wind-up is still slow.
- Given the full EditMode suite, when it runs, then it has no new failure.

## Spec Change Log

- 2026-12-29, review (no loop back): `SetAttackSpeed` says whether the animator can slow down, so a monster's step never runs slower than its clip; step time moved to
  `EntityAttackStep.StepTime` for a real test; tests added for the animator, the second sword cut and the length of each warning. Kick prompt changed after the first
  three takes gave a tick instead of a scrape (10 takes, about 20 credits). Not in the table above: Trained axe finishers land at about 0.81 and 0.86 s.

## Design Notes

`Attack_1..4_State` already read `AttackSpeed`; only the player writes it, on its own Animator. It also slows the tail of the previous hit during the 0.20 s
blend, whose window is closed by then.

Accepted, to watch in the playtest: NPCs that guard get more time against finishers (their reaction delays are unchanged), and the attacker turns toward its
target for longer, until the window opens.

If the strike looks sluggish because the slowdown runs up to the hit window, show it to the user before changing the approach.

Prompts (close, dry, no reverb, no music, no words, instant attack):
- Finisher: a man's short forceful effort grunt as he swings a heavy blow, from the chest, not pain
- Kick: a boot scraping hard on dirt, a sharp snap of heavy cloth, one quick breath out through the nose

## Verification

**Commands:**
- Unity MCP `read_console` after compiling -- expected: no `error CS`
- Unity MCP `run_tests` (EditMode) -- expected: all pass, no scene noise in `git status`

**Manual checks:**
- Play (`Tools/Combat/Dev`, Sandbox fighter, each tier; fists and sword): log start → hit, watch a finisher from the player's camera
- Sounds: the user kept all seven takes in the cues (finisher 1–4, kick 4–6) on 2026-12-29

## Suggested Review Order

**Which blow, and when**

- Entry point: first wind-up frame sets the speed and plays the warning
  [`EntityMeleeAttacker.cs:336`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L336)

- Finisher or kick: two sounds, because blocking only stops one
  [`EntityMeleeAttacker.cs:363`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L363)

- A finisher is the last hit of a combo of two or more
  [`AttackComboPlan.cs:19`](../../Assets/_Game/Scripts/AI/AttackComboPlan.cs#L19)

**Slow wind-up, normal strike**

- One place changes the speed; stays 1 if the animator cannot slow
  [`EntityMeleeAttacker.cs:354`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L354)

- Back to normal when the hit window opens
  [`EntityMeleeAttacker.cs:414`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L414)

- The forward step keeps time with the slowed clip
  [`EntityAttackStep.cs:96`](../../Assets/_Game/Scripts/AI/EntityAttackStep.cs#L96)

- Only humanoids have an attack speed
  [`HumanoidAIAnimationDriver.cs:196`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs#L196)

**Data**

- Speed per fighting tier: 0.6 / 0.7 / 0.85
  [`CombatStyleSO.cs:45`](../../Assets/_Game/ScriptableObjects/Entities/CombatStyleSO.cs#L45)

- The two shared cues
  [`CombatAudioSO.cs:28`](../../Assets/_Game/ScriptableObjects/Audio/CombatAudioSO.cs#L28)

**Tests**

- Combo rules, interruptions, real animator and step, shipped timings and sounds
  [`NpcHeavyBlowTellTests.cs:23`](../../Assets/Tests/EditMode/NpcHeavyBlowTellTests.cs#L23)
