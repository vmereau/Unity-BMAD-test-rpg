---
title: 'Talking head prototype: Tam gets lip sync, blinks, gaze and two moods'
type: 'feature'
created: '2026-12-16'
status: 'done'
baseline_commit: '660b021cea94b3a54ef0615d4fa7ef42e0e9eafa'
context:
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/PIPELINE.md'
  - '{project-root}/Assets/_Game/Scripts/Audio/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPC faces are still while they talk. All heads share one closed mesh with painted lips and eyelids, so nothing can open.

**Approach:** On Tam only, prove a speech-ready head: the CC0 MakeHuman head (real mouth, teeth, tongue, eyes) joined to our neck, shaped and coloured as today's Tam, with blend shapes driven in step with his recorded lines. Ends in a go / no-go verdict for the other heads.

## Boundaries & Constraints

**Always:**
- **Neck contract unchanged:** the stump and the ring at z 1.585 m keep their exact positions, normals, UVs, weights. No shape moves a vertex there.
- **Additive:** a new head `TamTalking` beside `TamMeshy`; going back = one field on `NPC_BeatenWorker`. The player, the other NPCs, their heads and the canonical FBXs stay byte-identical.
- **One mesh, one material, one texture + skin mask**, so `NpcHeadAppearance` and `NpcSkinTone` work as they are. Eyes, teeth and tongue are never toned.
- **The audio is the clock:** mouth shapes are read at the clip's playback time. The face polls what is being said and waits for no "ended" event.
- **Mouth data belongs to its take:** stored with the voice clip, so a new take can't play old shapes.
- A head without blend shapes gets no face component and costs nothing.
- Tunable values live in a config SO; timing and weight rules are pure and EditMode-tested.

**Ask First:**
- **Checkpoint A:** neutral fitted head beside today's Tam. **Checkpoint B:** mouth open, blink, smile. Stop at each and wait.
- Any further download, any Meshy or ElevenLabs credit, switching to uLipSync.

**Never:**
- Other NPCs' heads, the player's face, mouth movement for unvoiced lines, a mood authoring UI, edits to dialogue assets, `Humanoid_Template` or `NPC_base Variant`. No Blender add-on installed.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Voiced dialogue line | clip with mouth data | lips follow the audio, blinks, eyes on the player | N/A |
| Line cut (advance, Escape, hit) | audio source released | mouth closes within about 0.1 s | N/A |
| Game paused mid-line | `timeScale` 0 | mouth holds, resumes in step | N/A |
| Bark outside dialogue | same voice, clip with data | lips move; gaze only in dialogue | N/A |
| Voiced line, no mouth data | clip only | mouth stays closed, still blinks | one warning per clip |
| Player beside or behind him | beyond eye range | eyes stop at their limit, then return to centre | N/A |
| Mood line | Warm / Sad | smile / sad brow and mouth, under the speech shapes | other moods: neutral |
| Knocked out or dead | down | mouth closed, eyes shut, no blink or gaze | N/A |
| Off screen or far | renderer not visible, beyond range | no face work | N/A |

</frozen-after-approval>

## Code Map

- `Tools/Blender/make_head_variant.py` -- `_load`, freeze weights, `_meshy_fit`, `_project_meshy`, `_render`: reuse by import, don't change its results
- `Tools/Blender/configs/heads/tammeshy.json`, `sources/meshy_heads/tam/` -- Tam's shape and colour source, already paid for
- `Assets/_Game/Editor/Characters/SkinnedMeshBaker.cs` -- refuses blend shapes; `CopyInto` drops them
- `Assets/_Game/Editor/Characters/SkinnedHeadVariantBaker.cs` -- `importBlendShapes` off; bakes every folder at once
- `Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs` -- `Play` / `ReleaseSource`: the only places a voice starts and stops
- `Assets/_Game/ScriptableObjects/Audio/NpcVoiceSO.cs` -- `VoiceClip` (`recordedText`)
- `Assets/_Game/Scripts/Core/DialogueStage.cs` -- polled speaker and `LineMood`; the pattern to copy
- `Assets/_Game/Scripts/AI/NpcHeadAppearance.cs`, `ScriptableObjects/Characters/HeadAppearanceSO.cs` -- head swap at spawn

## Tasks & Acceptance

**Execution:**
- [x] `Tools/Blender/sources/makehuman/` -- base mesh, only the targets used, licence and origin note -- reproducible, CC0
- [x] `Tools/Blender/make_talking_head.py`, `configs/heads/tamtalking.json` -- cut the MakeHuman head, join it to the kept neck, fit to Tam, carry the shapes through the fit, pack UVs around the neck's texels, bake colour and mask, paint eyes / teeth / inner mouth / eyelids, render, export -- **stop at A, then B**
- [x] `SkinnedMeshBaker.cs` -- carry blend shapes through `Bake` and `CopyInto`, with normals computed at canonical scale
- [x] `SkinnedHeadVariantBaker.cs` -- keep shapes on heads that have them; bake one head by name; refuse a shape that moves the neck ring
- [x] `Assets/_Game/Art/.../heads/TamTalking/`, `HeadAppearance_TamTalking.asset` -- baked output
- [x] `NpcVoiceSO.cs` (mouth cues on `VoiceClip`), `Editor/Audio/Voices/LipSyncBaker.cs` -- run Rhubarb with `recordedText`, store the cues; executable in a gitignored `Tools/Voices/rhubarb/` -- Philip's clips only
- [x] `Scripts/Core/SpeechPlayback.cs`, `NpcVoicePlayer.cs` -- polled "this speaker, this clip, this time", set and cleared with the audio source
- [x] `ScriptableObjects/Config/FaceAnimationConfigSO.cs` + asset, `Scripts/AI/FaceRules.cs` (pure), `Scripts/AI/NpcFace.cs` -- mouth, blink, gaze, moods
- [x] `HeadAppearanceSO.cs`, `NpcHeadAppearance.cs` -- optional face config; adds `NpcFace` when set
- [x] `Assets/Tests/EditMode/` -- matrix rows as pure rules; shapes survive the baker; update the Tam row of `NpcHeadAppearanceTests`
- [x] `NPC_BeatenWorker.asset` -- head → `TamTalking`
- [x] `HEADS_SKIN.md`, `Scripts/Audio/CLAUDE.md`, `Tools/Blender/README.md` -- recipe, gotchas, verdict

**Acceptance Criteria:**
- Given a dialogue close-up with Tam, when he says a voiced line, then his lips match it by eye, he blinks and looks at the player.
- Given Tam before and after, when seen in the same framing, then he is recognisably the same man, with no visible neck seam and the same skin tone, bare and in work clothes.
- Given the mouth fully open, then beard and lips don't smear visibly.
- Given the work is finished, then the verdict states triangles, blend shapes, memory and frame cost per character, and the steps to convert each other head.

## Design Notes

**Changes to the proposed route.** MPFB itself isn't needed: its base file already holds the mouth interior, teeth, tongue and eyeballs (checked by rendering it), and the shape packs are plain offset lists. Rhubarb's nine mouth shapes map onto the ARKit and viseme shapes, so about 20 to 25 are kept, not 66.

**UVs.** Only the kept neck's texels are tied to the body atlas. The rest of the head's texture is free, so the face gets its own clean layout.

**Gaze.** The eyeballs turn through the pack's look shapes: no extra bones, so the skeleton contract holds.

**Main risk.** Meshy's closed, bearded mouth gives no colour for the inner lips or the eyelids: both are painted.

## Spec Change Log

- **Deviation from "one texture + skin mask":** the head has its own normal map. Its new UVs can't use the base hero's, and the
  kept neck needs those normals at the join. Flat elsewhere, so one shared map can serve every talking head (rollout).
- **Review (3 reviewers), patched:** lids follow knockout / sleep / death off screen and far; glance fades under a closing
  lid; lips keep the voice's speed in slow motion; blend shapes refused again outside the head variant baker; re-import says
  it cleared the lip sync; face decisions moved to `FaceRules.Plan` with tests.
- **Rejected:** hysteresis on the gaze limit (the turn speed hides it); UV strip at the neck cut (no seam seen).

## Verdict: go (Valentin, 2026-12-17)

| Per character | Talking | TamMeshy |
|---|---|---|
| Triangles / vertices | 11,044 / 6,653 | 6,380 / 4,151 |
| Blend shapes | 15 | 0 |
| Mesh memory | 2.1 MB | 0.9 MB |
| Textures (GPU) | 2.7 colour + 2.7 mask + 5.3 normal MB | 2.7 + 2.7 MB |
| Frame cost (40 heads, editor) | +0.5 to 0.8 ms | +1.0 ms |
| `NpcFace` | ~1 µs, 0 B | none |

Steps per head: config → render → export → bake → assign → lip sync of its voice. Three heads are ready for it (Warden,
TentMate, Storekeeper); ten need a Meshy head first, or a script change (`HEADS_SKIN.md` → NPC talking heads).

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode, new classes then the full run -- expected: only the 3 known failures; no `error CS` in the console
- `git status` after the bake -- expected: no other head's files changed

**Manual checks:**
- Play StartingTown: talk to Tam, capture the close-up at several points of one line, cut a line midway, pause midway; compare with the same shots of `TamMeshy`.

## Suggested Review Order

**Lips follow the voice**

- Start here: one polled decision per frame, then mouth, mood, eyes.
  [`NpcFace.cs:106`](../../Assets/_Game/Scripts/AI/NpcFace.cs#L106)

- Pure rule: who may speak, look, and whose lids are shut.
  [`FaceRules.cs:30`](../../Assets/_Game/Scripts/AI/FaceRules.cs#L30)

- The audio source is the clock; no "ended" event exists.
  [`SpeechPlayback.cs:54`](../../Assets/_Game/Scripts/Core/SpeechPlayback.cs#L54)

- Published where the voice starts, removed where it stops.
  [`NpcVoicePlayer.cs:349`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L349)

**Lip sync data**

- Rhubarb run per clip, results stored on the take.
  [`LipSyncBaker.cs:36`](../../Assets/_Game/Editor/Audio/Voices/LipSyncBaker.cs#L36)

- Three bytes per mouth change.
  [`MouthTrack.cs:52`](../../Assets/_Game/ScriptableObjects/Audio/MouthTrack.cs#L52)

**Blend shapes through the Unity bake**

- Deltas turned and scaled; normals recomputed at final scale.
  [`BlendShapeBaker.cs:17`](../../Assets/_Game/Editor/Characters/BlendShapeBaker.cs#L17)

- A shape that moves the neck ring stops the bake.
  [`SkinnedHeadVariantBaker.cs:120`](../../Assets/_Game/Editor/Characters/SkinnedHeadVariantBaker.cs#L120)

- Every other mesh still refuses blend shapes.
  [`SkinnedMeshBaker.cs:48`](../../Assets/_Game/Editor/Characters/SkinnedMeshBaker.cs#L48)

- Neck repair adds vertices: shapes come off, then back on.
  [`SkinnedNeckBaker.cs:201`](../../Assets/_Game/Editor/Characters/SkinnedNeckBaker.cs#L201)

**The head itself**

- MakeHuman head warped onto Tam, jaw relaxed, eyes kept rigid.
  [`make_talking_head.py:290`](../../Tools/Blender/make_talking_head.py#L290)

- Shapes go through the same warp, faded at the neck.
  [`make_talking_head.py:1076`](../../Tools/Blender/make_talking_head.py#L1076)

**Supporting**

- Face component only on heads that can move.
  [`NpcHeadAppearance.cs:48`](../../Assets/_Game/Scripts/AI/NpcHeadAppearance.cs#L48)

- Every tunable value.
  [`FaceAnimationConfigSO.cs:14`](../../Assets/_Game/ScriptableObjects/Config/FaceAnimationConfigSO.cs#L14)

- Edge cases as pure rules.
  [`FaceRulesTests.cs:105`](../../Assets/Tests/EditMode/FaceRulesTests.cs#L105)

- Shapes survive repair, save and bake.
  [`TalkingHeadTests.cs:45`](../../Assets/Tests/EditMode/TalkingHeadTests.cs#L45)
