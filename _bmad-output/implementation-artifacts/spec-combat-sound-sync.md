---
title: 'Combat sound sync: trimmed clip onsets, lower audio latency, humanoid hurt grunts'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
baseline_commit: 'cc24d3c9'
context:
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Combat sounds play late: the ElevenLabs `.mp3` clips in `Art/Sounds/humanoids/` start with a ~40 ms blip then
near-silence, so the audible event lands 0.42–0.47 s (hit flesh), 0.45–0.55 s (light swing), 0.65–0.75 s (heavy swing)
and up to 0.53 s (footsteps) after the gameplay frame that raised it; the DSP buffer (1024) adds ~40–90 ms more. Only the
player grunts when hit; NPCs are silent.

**Approach:** An editor tool writes onset-trimmed `_Trim.wav` copies of the clips and re-points every `SoundCueSO` at
them (sources kept), the DSP buffer drops to Good Latency (512), and every humanoid NPC plays a 3D hurt grunt when a
hit leaves it alive and conscious.

## Boundaries & Constraints

**Always:** Gameplay call sites keep their frame (hit sound on the sweep's hit frame, swing on `HitboxEnable`, grunt
in `TakeDamage`). Sounds go through `OnSfxRequested` only. Trimmed clips use the short-SFX import recipe
(`Art/Sounds/CLAUDE.md`). The source `.mp3` stays in the repo. Commit each clip with its `.meta`.

**Ask First:** Dropping or replacing a take (e.g. `SwingLight_4`, cut off at its loudest point) or any clip whose
trim result sounds wrong on listening.

**Never:** No hit-stop, camera shake, VFX or perfect-parry work (follow-up specs in `deferred-work.md`). No grunt for
monsters, on the killing / knockout blow, or on an unconscious body. No time-offset hacks at the call sites to
compensate for clip padding. No ElevenLabs generation calls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Blip then gap | 40 ms blip (≤ 20 % of peak), silence, event at 450 ms | Start ≈ event onset − pre-roll; blip removed | N/A |
| Soft build-up | Whoosh rising 10 → 15 → 30 → 52 % before peak | Start where the rise leaves the silence floor, not at the threshold crossing | N/A |
| Already tight | Grunt audible from 60 ms | Trim ≤ 60 ms; nothing audible cut | N/A |
| Silent clip | All samples ≈ 0 | Returns 0 (no trim), tool logs a warning | Skip writing |
| NPC hit, survives | Humanoid NPC, `NotBlocked` hit, HP > 0, conscious | `Cue_NpcHurt` plays at its position | Cue / channel unassigned → silent |
| NPC hit, dies / KO / already unconscious | HP reaches 0, or `IsUnconscious` | No grunt | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Audio/SfxPlayer.cs` -- pooled one-shots; plays at request time (correct, unchanged)
- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- swing on `OnHitboxEnable`, hit sound on hit (correct, unchanged)
- `Assets/_Game/Scripts/AI/EntityHealth.cs` -- `TakeDamage`: add the grunt beside `TriggerGetHit`
- `Assets/_Game/Scripts/Player/PlayerHealth.cs` -- reference pattern for the grunt (`FinishDamage`)
- `Assets/_Game/ScriptableObjects/Audio/CombatAudioSO.cs` -- shared combat cues (player hurt is 2D)
- `Assets/_Game/Art/Sounds/SFX/Cue_*.asset` -- cue clip arrays to re-point
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- humanoid NPC prefab (already wires attacker audio)
- `ProjectSettings/AudioManager.asset` -- `m_DSPBufferSize` 1024 / `m_RequestedDSPBufferSize` 0
- `Assets/_Game/Art/Sounds/pickpocket/*_Trim.wav` -- precedent for trimmed copies

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Audio/AudioOnsetMath.cs` -- pure static `FindTrimStartFrame(float[] interleaved, int channels, int sampleRate)` (returns frames) (algorithm in Design Notes) + `ApplyFadeIn` -- testable onset rule
- [x] `Assets/Tests/EditMode/AudioOnsetMathTests.cs` -- synthetic buffers covering every matrix row of the trim rule
- [x] `Assets/_Game/Editor/Audio/AudioOnsetTrimmer.cs` -- menu `Tools/Audio/Trim Clip Onsets` on the selected clips / folders: decode, trim, fade-in, write 16-bit PCM `<name>_Trim.wav` beside the source (overwrite, skip `_Trim` sources), apply the import recipe, replace the source clip by the trimmed one in every `SoundCueSO`; log one line per clip (ms trimmed) -- reusable for future ElevenLabs clips
- [x] Run the tool on `Art/Sounds/humanoids/` (combat, footsteps, hurt) -- the actual fix
- [x] `Assets/_Game/Scripts/AI/EntityHealth.cs` -- optional `[SerializeField] SoundCueSO _hurtCue` + `GameEventSO_SfxRequest _onSfxRequested`; play it on a surviving, conscious hit (same branch as `TriggerGetHit`, also while staggered) -- per-prefab cue keeps monsters silent
- [x] `Assets/_Game/Art/Sounds/SFX/Cue_NpcHurt.asset` -- the four `SFX_Male_hurt_N_Trim` clips, 3D (spatial 1, min 1.5, max 25), cooldown 0.1 -- short enough that NPCs hit in turn each grunt; two hurt within 0.1 s (one sweep through two) grunt once — the per-cue cooldown is global
- [x] `NPC_base Variant.prefab` -- wire `_hurtCue` + `_onSfxRequested`; check scene humanoid NPCs not instanced from it and wire them too
- [x] `ProjectSettings/AudioManager.asset` -- DSP Buffer Size = Good Latency (512)
- [x] `Art/Sounds/CLAUDE.md`, `Scripts/Audio/CLAUDE.md` -- correct the lead-in numbers, document the tool and the `_Trim.wav` rule, add the NPC grunt row

**Acceptance Criteria:**
- Given the trimmed cues, when measured, then every combat clip is audible (≥ 3 % of peak) within 30 ms of the clip start; its build-up before the peak is kept (Design Notes).
- Given a sword swing that connects, when the hit frame is reached, then the hit sound and (for a surviving humanoid) the grunt are heard with that frame, and the whoosh starts as the hit window opens.
- Given a monster (spider) is hit, when it survives, then no grunt plays.
- Given the EditMode suite, when run, then all tests pass, `AudioOnsetMathTests` included.

## Spec Change Log

- **Review loop 1 (2026-12-04).** Acceptance auditor: AC1 ("main event within 30 ms") contradicted the Design Notes, which
  keep a whoosh's build-up (25 %-of-peak point 15–91 ms in after trim). Amended AC1 to the audible onset; code unchanged
  (re-deriving gives the same code). Also: task name `FindTrimStartFrame`, cooldown rationale corrected (same-window hits
  grunt once). Avoids: a trim that cuts build-ups to hit the old AC. KEEP: uncapped walk-back — a 150 ms cap tried in the
  same loop would have cut `SFX_Draw`'s 430 ms scrape; under-trim on a noisy gap is the safer failure.

## Design Notes

Trim rule (envelope = max |sample| over 5 ms windows, all channels):
1. `peak` = max envelope; `peak < 0.01` → return 0.
2. `hit` = first window ≥ 25 % of peak (skips the ≤ 20 % blip).
3. Walk back from `hit` while the envelope stays ≥ 3 % of peak → `start` (keeps a whoosh's build-up, stops in the gap).
4. Return `max(0, start − 10 ms)` in samples (frame-aligned); writer applies a 5 ms linear fade-in.
Measured: blip 0.02–0.11, gaps below 1 % before the event — the 3 % floor separates them.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass
- `read_console` after compile -- expected: no errors

**Manual checks (if no CLI):**
- Re-run the envelope analysis on the `_Trim` clips: onset ≤ 30 ms, no clip shortened past its event.
- Play: sword combo on an NPC — hit and grunt on contact, whoosh with the swing; take a hit — player grunt prompt.

## Suggested Review Order

**Onset trim rule**

- Entry point: blip skipped by the 25 % event threshold, build-up kept by the 3 % walk-back.
  [`AudioOnsetMath.cs:28`](../../Assets/_Game/Scripts/Audio/AudioOnsetMath.cs#L28)

- Uncapped walk-back on purpose — a cap would cut SFX_Draw's 430 ms scrape.
  [`AudioOnsetMath.cs:59`](../../Assets/_Game/Scripts/Audio/AudioOnsetMath.cs#L59)

**Trim tool (editor)**

- Batch loop: per-clip try/catch, dedupe, name clash guard; cues re-pointed for every success.
  [`AudioOnsetTrimmer.cs:45`](../../Assets/_Game/Editor/Audio/AudioOnsetTrimmer.cs#L45)

- Source decoded as PCM then import settings restored — no double lossy compression.
  [`AudioOnsetTrimmer.cs:112`](../../Assets/_Game/Editor/Audio/AudioOnsetTrimmer.cs#L112)

- Fade-in only when something was cut, so a transient at sample 0 keeps its attack.
  [`AudioOnsetTrimmer.cs:144`](../../Assets/_Game/Editor/Audio/AudioOnsetTrimmer.cs#L144)

- Cue re-pointing: replaces the source clip by its trim in every SoundCueSO.
  [`AudioOnsetTrimmer.cs:168`](../../Assets/_Game/Editor/Audio/AudioOnsetTrimmer.cs#L168)

**NPC hurt grunt**

- Grunt beside GetHit: only alive and conscious; killing / knockout blows returned earlier.
  [`EntityHealth.cs:206`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L206)

- Misconfiguration (cue without channel) warns once instead of failing silently.
  [`EntityHealth.cs:123`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L123)

- Humanoid-only wiring: the cue is set on NPC_base Variant, monsters stay silent.
  [`NPC_base Variant.prefab:275`](../../Assets/_Game/Prefabs/Entities/Humanoids/NPC_base%20Variant.prefab#L275)

- 3D cue on the trimmed male takes, 0.1 s global cooldown.
  [`Cue_NpcHurt.asset:27`](../../Assets/_Game/Art/Sounds/SFX/Cue_NpcHurt.asset#L27)

**Peripherals**

- DSP buffer 1024 → 512 (Good Latency), about 40 ms less output delay.
  [`AudioManager.asset:20`](../../ProjectSettings/AudioManager.asset#L20)

- Trim rule tests: blip, build-up, tight, silent, stereo, WAV header, fade-in.
  [`AudioOnsetMathTests.cs:21`](../../Assets/Tests/EditMode/AudioOnsetMathTests.cs#L21)
