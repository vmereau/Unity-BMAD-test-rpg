---
title: 'NPC swing whooshes: humanoid NPCs make their swings heard'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: '8b7f6726'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPC swings are silent (`Scripts/Audio/CLAUDE.md` → "AI swings: none yet"), so the player can't hear an incoming
attack, and in an arena or brawl fight only the player's own swings whoosh. Picked from the *Combat readability* idea
(`docs/IDEAS.md`, 2026-12-04); the wind-up tell, the hit flash and block sounds by surface are left for later (user, 2026-12-19).

**Approach:** `EntityMeleeAttacker` plays a swing cue when each attack state's swing commits (its first hit window opens),
the way `PlayerCombat.OnHitboxEnable` does: the wielded weapon's `archetype.swingSound`, `CombatAudioSO.unarmedSwing` for
fists and for a kick. A serialized opt-in keeps monsters silent (no sword whoosh on a spider). Swing requests carry their
emitter so the global per-cue cooldown no longer lets one fighter's whoosh swallow the other's.

## Boundaries & Constraints

**Always:** raise through `OnSfxRequested` (no `AudioSource` in gameplay); sound on the gameplay frame the window opens, never
offset; one swing sound per attack state (a creature opening several hitbox ids in one state whooshes once); a cue left
empty = silent; callers that pass no emitter keep today's global cooldown.

**Ask First:** generating or regenerating any clip (ElevenLabs credits); changing cue volumes / distances / cooldowns; giving
monsters a swing cue.

**Never:** a wind-up tell, a hit flash or block-by-surface sounds (deferred); a new `AudioSource` or singleton; changing the
player's swing cue choice.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Armed swing | swing sounds on, `WieldedWeapon` with archetype, window opens | its `swingSound` at the NPC's position | archetype or cue null → silent |
| Fists | swing sounds on, no weapon | `unarmedSwing` | no `CombatAudioSO` → silent |
| Kick | swing sounds on, `BeginKick`, `Kick` window opens | `unarmedSwing`, even with a weapon in hand | N/A |
| Combo | 3-hit combo | one whoosh per attack state (3) | N/A |
| Several ids | two hitbox ids opened in one state | one whoosh | N/A |
| Monster | swing sounds off | nothing | N/A |
| Not attacking | `OpenWindow` while not attacking | nothing | N/A |
| Two fighters | player and NPC swing within the cue's cooldown | both play | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- `OpenWindow` sets `IsAttackCommitted` (reset per attack state); already holds `_combatAudio`, `_onSfxRequested`, `WieldedWeapon`, `_isKick`
- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- `OnHitboxEnable` / `SwingCue()` / `PlaySfx`: the player's swing, the pattern to mirror
- `Assets/_Game/ScriptableObjects/Events/GameEventSO_SfxRequest.cs` -- `SfxRequest` (cue, position) + `Play`
- `Assets/_Game/Scripts/Audio/SfxPlayer.cs` -- per-cue `CueState` (no-repeat index + last play = cooldown)
- `Assets/_Game/Scripts/AI/EntityHealth.cs` -- NPC hurt grunt (`_hurtCue`), same global-cooldown issue (deferred-work)
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` / `Monsters/Monster_DarknessSpider Variant.prefab` -- both assign `CombatAudio`
- `Assets/Tests/EditMode/EntityMeleeAttackerTests.cs` -- attacker tests (fields set through `SerializedObject`)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/ScriptableObjects/Events/GameEventSO_SfxRequest.cs` -- add `UnityEngine.Object emitter` to `SfxRequest` and an optional `emitter` parameter to `Play` -- per-emitter cooldown
- [x] `Assets/_Game/Scripts/Audio/SfxPlayer.cs` -- keep the no-repeat index per cue; key the last-play time by (cue, emitter), emitter null = shared per cue as today -- two fighters' swings both play
- [x] `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- `[SerializeField] bool _swingSounds` (default off, tooltip); in `OpenWindow`, on the false → true commit only, raise the swing cue (kick → unarmed, else weapon archetype, else unarmed) with `this` as emitter; expose the pick as a public `SwingCue()` for tests -- the feature
- [x] `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- pass `this` as emitter for the swing -- the player's whoosh is no longer swallowed by an NPC's
- [x] `Assets/_Game/Scripts/AI/EntityHealth.cs` -- pass `this` as emitter for the hurt grunt -- closes the deferred "grunt swallowed by another fight" item
- [x] `NPC_base Variant.prefab` -- `_swingSounds` on (through PrefabUtility / MCP, not raw YAML); spider stays off -- humanoids only
- [x] `Assets/Tests/EditMode/` -- tests for the matrix rows (a test `GameEventSO_SfxRequest` with a listener), and a data test pinning the flag on `NPC_base Variant` and off on the spider -- regression cover
- [x] `Scripts/Audio/CLAUDE.md`, `Scripts/AI/COMBAT.md`, `deferred-work.md`, `docs/IDEAS.md` -- swing row + emitter cooldown rule; strike "AI swing whooshes" and the per-emitter cooldown item; log the wind-up tell and hit flash as deferred; archive the idea entry pointing here -- docs follow the code

**Acceptance Criteria:**
- Given an NPC fist fighter in the arena, when it throws a combo at the player, then each punch whooshes at the moment its hit window opens.
- Given a sword-armed guard and the player trading blows, when both swing within 0.2 s, then both whooshes play.
- Given the darkness spider, when it bites, then no swing sound plays and its hit sound is unchanged.
- Given the EditMode suite, when it runs, then all tests pass and the console shows no `error CS`.

## Design Notes

The commit edge is already in the code: `NotifyAttackStateEntered` resets `IsAttackCommitted`, the first `OpenWindow` of the
state sets it. Play only when it was false before the call. A kick plays the unarmed cue because a sword whoosh on a foot
reads wrong (the player's kick still uses `SwingCue()`; logged, not changed here).

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass, no `error CS` in `read_console`

**Manual checks (if no CLI):**
- Play an arena fight (Ebb, fists) and a guard fight (sword): NPC swings are heard; the spider in the quarry stays silent on its swings.

## Suggested Review Order

**NPC swing sound**

- Entry point: the first hit window of an attack state commits the swing and whooshes once.
  [`EntityMeleeAttacker.cs:353`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L353)

- Cue pick: kick → unarmed, weapon → archetype swing, fists → unarmed.
  [`EntityMeleeAttacker.cs:365`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L365)

- Both `OpenWindow` paths now go through the commit; behaviour otherwise unchanged.
  [`EntityMeleeAttacker.cs:334`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L334)

- Opt-in flag keeps monsters silent.
  [`EntityMeleeAttacker.cs:61`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L61)

- Turned on for every humanoid NPC through the base variant.
  [`NPC_base Variant.prefab:663`](../../Assets/_Game/Prefabs/Entities/Humanoids/NPC_base%20Variant.prefab#L663)

**Per-emitter cooldown**

- Requests carry who made the sound; null keeps the old shared cooldown.
  [`GameEventSO_SfxRequest.cs:16`](../../Assets/_Game/ScriptableObjects/Events/GameEventSO_SfxRequest.cs#L16)

- Pure cooldown table keyed (cue, emitter), pruned past 256 entries.
  [`SfxCooldowns.cs:23`](../../Assets/_Game/Scripts/Audio/SfxCooldowns.cs#L23)

- The player uses the table; the no-repeat pick stays per cue.
  [`SfxPlayer.cs:77`](../../Assets/_Game/Scripts/Audio/SfxPlayer.cs#L77)

- Player swing and NPC hurt grunt pass themselves as emitter.
  [`PlayerCombat.cs:1310`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1310)
  [`EntityHealth.cs:228`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L228)

**Tests**

- Swing rows of the matrix, back-to-back attacks, and the prefab flags.
  [`NpcSwingSoundTests.cs:137`](../../Assets/Tests/EditMode/NpcSwingSoundTests.cs#L137)

- Cooldown keying, shared null emitter, pruning.
  [`SfxCooldownsTests.cs:36`](../../Assets/Tests/EditMode/SfxCooldownsTests.cs#L36)
