---
title: 'Talking heads, first batch: Warden, TentMate, Storekeeper'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: '35172c464a53a13645927c284a44524e5920875c'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-npc-talking-head-prototype.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Only Tam has a talking head. Each new one would also add its own 5.3 MB normal map, and nobody knows whether the ten NPCs without a Meshy source can be converted for free.

**Approach:** Put all talking heads on one shared normal map, convert the three NPCs that already have a Meshy source, and test whether a shipped portrait / painted head can be the source for the other ten.

## Boundaries & Constraints

**Always:**
- The prototype's neck contract holds: ring and stump keep exact positions, normals, UVs, weights; no shape moves them.
- New heads sit beside the old ones; going back = one field on the NPC. Shipped heads, the canonical FBXs and Tam's mesh, colours and mask stay byte-identical. Only his normal map changes.
- One normal map for every talking head. The builder refuses a head whose own UV islands touch the map's neck area.
- Each man keeps what identifies him: ears, eye colour, lips, hairline, scars, skin tone.
- Every NPC whose head has a face config has lip sync on all the clips of his voice, checked by a test.

**Ask First:**
- **Checkpoint A, per NPC:** neutral fitted head beside today's, three-quarter view first. **Checkpoint B, per NPC:** mouth open, blink, smile. Nothing enters Unity before both are accepted.
- Any download, any Meshy or ElevenLabs credit.

**Never:**
- The player's face, converting any of the ten other heads, new recordings, dialogue or prefab edits.
- Touching the user's own modified files (`DefaultVolumeProfile`, BarlowCondensed-SemiBold SDF, `GraphicsSettings`, `UnityConnectSettings`).

</frozen-after-approval>

## Code Map

- `Tools/Blender/make_talking_head.py` -- `fit` (ear anchors), `unwrap` (packing), `paint`, `Stage`, `export`, `Today`
- `Tools/Blender/configs/heads/{warden,tentmate,storekeeper}meshy.json` -- the sources, paid for
- `Assets/_Game/Editor/Characters/SkinnedHeadVariantBaker.cs` -- `ConfigureNormalMap`, `BuildMaterial`, `BakeOne`
- `Assets/_Game/Editor/Audio/Voices/LipSyncBaker.cs` -- `Bake(voice)`
- `Assets/Tests/EditMode/{NpcHeadAppearance,NpcSkinTone,TalkingHead}Tests.cs` -- head lists, material count (19 -> 22)

## Tasks & Acceptance

**Execution:**
- [x] `make_talking_head.py` -- reserve the neck area in the packing and refuse an overlap; write the shared map `heads/T_TalkingHead_Normal.png` with `--shared-normal`; stop exporting one per head -- Tam's output must not change
- [x] `make_talking_head.py` -- ear anchors taken from today's head (config option), untoned previews, side by side sheets -- the ears break on all three
- [x] `configs/heads/{warden,tentmate,storekeeper}talking.json` -- one each, with his own iris and lips -- **stop at A, then B**
- [x] `SkinnedHeadVariantBaker.cs` -- heads with blend shapes use the shared map; missing map = refused
- [x] `heads/TamTalking/` -- material on the shared map, own map deleted
- [x] `heads/{Warden,TentMate,Storekeeper}Talking/`, `HeadAppearance_*Talking.asset` -- export, `BakeOne`, `_face`
- [x] `NPC_Warden`, `NPC_TentMate`, `NPC_Storekeeper` -- `_head`
- [x] `Voice_Male1_Wyatt`, `Voice_OldMale1_Finley`, `Voice_Male2_Sawyer` -- lip sync
- [x] `Assets/Tests/EditMode/` -- lists and count; every talking head uses the shared map; mouth data for every NPC with a face
- [x] Source test on Cook (painted) and Tob (portrait) -- renders only; keep the code only if the route is recommended
- [x] `HEADS_SKIN.md`, `Scripts/AI/CLAUDE.md`, `Tools/Blender/README.md` -- shared map, ears, the route for the ten

**Acceptance Criteria:**
- Given each of the three in a dialogue close-up, when he says a voiced line, then his lips match by eye, he blinks and looks at the player.
- Given before and after in the same framing, then he is recognisably the same man, with no visible neck seam and the right tone, bare and dressed.
- Given Tam on the shared map, then his neck join is unchanged in the same shot.
- Given the docs, then they say which route the ten remaining heads take, and why.

## Spec Change Log

- Ears: the option became `fit.skull_from: "today"`, which also takes the back of the skull from today's head (dent in the Warden's crown).
- Added: landmarks that move more than 4 cm front to back are skipped (the TentMate's jaw folded when his mouth opened).
- Tam's colours are identical after rounding (under one 8-bit step), not byte for byte: the script doesn't rewrite his files.
- Source test: route recommended, but not added to `make_talking_head.py`. The method is in `HEADS_SKIN.md`; the code is the next batch's.
- Review (3 reviewers), patched: the overlap check covers the map's 8 px padding; a config must set its own `name` and `base_config`;
  `--export` refuses a head without shapes or an out-of-date shared map; skipped landmarks are reported; the voice test needs real clips.

## Design Notes

Measured on trial builds of all four heads (2026-12-17):

- **One map works.** The kept neck texels are the same in every head (identical normals, 0 differing texels) and no head's islands touch them, or the wider area a future fit could keep.
- **Ears.** The anchors take the highest point of the source's outer rim, which is hair on these three: pointed or torn ears. Today's heads already have a whole ear at the right height.
- **Colour.** Iris colour is a config value copied from Tam (grey-green). The Storekeeper's eyes are brown, the Warden's and TentMate's blue-grey.
- **The ten others.** Only Tob has a portrait; the other nine are painted variants of the base head. Their landmarks can be derived by moving the base head's landmarks with the mesh, so no new image is needed for the test.

## Verification

**Commands:**
- `blender -b --factory-startup -P Tools/Blender/make_talking_head.py -- <config>` for Tam -- expected: colour, mask and mesh identical to the shipped ones
- Unity MCP `run_tests` EditMode -- expected: only `GoldLootTests` x1 and `LakeShoreTests` x2 fail; no `error CS` in the console
- `git status` -- expected: no other head's files, none of the user's files

**Manual checks:**
- Play StartingTown: a voiced line with each of the three and Tam, close-up at several points, neck bare and dressed.

### Results (2026-12-17)

- Checkpoints A and B: all three accepted by the user on the review sheets, before the import. No credits spent.
- All four heads rebuilt with the final script: colours, mask and shared normal map equal the shipped files (under one 8-bit step);
  Tam's mesh was bit-identical in the earlier check.
- EditMode after the review fixes: 3746 tests, only the 3 known failures.
- Neck: join gap max 0.0004 mm on 4 clips x 8 poses; no seam on the four heads, bare, in the Company armor and in game.
- In game (StartingTown), lips against the voice, frame by frame, in a dialogue: Tam 760/763, TentMate 644/647, Warden 202/203,
  Storekeeper 267/270. Blink and gaze seen on all four, mouth closed after each line.
- The Warden and the Storekeeper spoke `Text_TheftReturn_Refused`, opened by script: their normal topics have no recording yet.

## Suggested Review Order

**One normal map**

- The neck area every head shares; the whole idea rests on it
  [`make_talking_head.py:271`](../../Tools/Blender/make_talking_head.py#L271)

- Refuses a head whose own islands touch that area
  [`make_talking_head.py:830`](../../Tools/Blender/make_talking_head.py#L830)

- Heads with blend shapes get the shared map; missing = refused
  [`SkinnedHeadVariantBaker.cs:110`](../../Assets/_Game/Editor/Characters/SkinnedHeadVariantBaker.cs#L110)

**Fitting the three men**

- Ears and skull come from the head worn today
  [`make_talking_head.py:325`](../../Tools/Blender/make_talking_head.py#L325)

- Landmarks that missed the face are skipped
  [`make_talking_head.py:340`](../../Tools/Blender/make_talking_head.py#L340)

- One man's config: only what differs from Tam
  [`wardentalking.json:1`](../../Tools/Blender/configs/heads/wardentalking.json#L1)

**Tests and docs**

- Shared map on every talking head
  [`TalkingHeadTests.cs:100`](../../Assets/Tests/EditMode/TalkingHeadTests.cs#L100)

- Mouth data for every NPC with a face
  [`TalkingHeadTests.cs:119`](../../Assets/Tests/EditMode/TalkingHeadTests.cs#L119)

- The route for the ten heads left
  [`HEADS_SKIN.md:217`](../../Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md#L217)
