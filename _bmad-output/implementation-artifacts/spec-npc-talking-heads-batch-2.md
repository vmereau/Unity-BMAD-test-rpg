---
title: 'Talking heads, second batch: the ten heads without a Meshy source'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: '48ec56ddeb77b6a912473d2582d3c56489e83b2d'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-npc-talking-heads-batch-1.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Four NPCs blink, look at the player and move their lips; everyone else in the camp still talks with a closed, painted mouth. The ten remaining heads have no Meshy source, which `make_talking_head.py` needs.

**Approach:** Teach the script to use the **shipped head itself** as shape, landmark and colour source (proven on Cook and Tob, no credits), fix the pointed ear lobes that route gives, then convert Cook, Blacksmith, Brann, Harl, DockGuard, GuardLeft, GuardRight, WarehouseGuard, Bandit and Tob.

## Boundaries & Constraints

**Always:**
- The neck contract holds: ring and stump keep exact positions, normals, UVs, weights; no shape moves them.
- New heads sit beside the old ones; going back = `_head` on the NPC. Every shipped head (the four talking ones included), the canonical FBXs and `T_TalkingHead_Normal.png` stay byte-identical.
- The new route is used only when a man's base config has no `meshy` block. With one, the script gives the same result as at `48ec56dd`.
- Each man keeps what identifies him: ears, eye colour, lips, hairline, beard, scars, Company neck brand, skin tone.
- Every NPC whose head has a face config has lip sync on all the clips of his voice (tested). An NPC without a voice only blinks and looks.

**Ask First:**
- **Checkpoint, per man:** today's head beside the new one, then mouth open / blink / smile. Nothing enters Unity before the user accepts him. A refused man stays on his old head.
- Any download, any Meshy or ElevenLabs credit.

**Never:**
- The player's face, new recordings, dialogue or prefab edits, changes to `make_head_variant.py`.
- Touching the user's own modified files (`DefaultVolumeProfile`, BarlowCondensed-SemiBold SDF, `GraphicsSettings`, `UnityConnectSettings`): backed up before any bake, compared after.

</frozen-after-approval>

## Code Map

- `Tools/Blender/make_talking_head.py` -- `Today` (source, landmarks), `fit` (`_ear_points`, ear anchors), `paint` (`_project_meshy` call)
- `Tools/Blender/make_head_variant.py` -- reused, never changed: `_portrait_inputs`, `_portrait_fit`, `_deform`, `BASE_LANDMARKS`
- `Tools/Blender/configs/heads/<man>.json` -- the ten shipped configs: shape, `iris` colour, `preview_tone`
- `Assets/_Game/Editor/Characters/SkinnedHeadVariantBaker.cs` -- `BakeOne`; saves every unsaved asset
- `Assets/_Game/Data/Characters/Heads/` -- `HeadAppearance_*`; four NPCs wear a placeholder that shares one of the ten meshes
- `Assets/_Game/Data/Audio/Voices/` -- all wearers with a voice use Wyatt or Sawyer, whose mouth data exists since batch 1
- `Assets/Tests/EditMode/{NpcHeadAppearance,NpcSkinTone,TalkingHead}Tests.cs` -- head list, material count (22 -> 32)

## Tasks & Acceptance

**Execution:**
- [x] `Tools/Blender/make_talking_head.py` -- shipped-head source: shape rebuilt from the base config, base-head landmarks carried by the mesh, shipped colours and mask; refuse a rebuilt shape that differs from the shipped FBX -- a config edited after its export would give another man
- [x] `Tools/Blender/make_talking_head.py` -- round ear lobes on the new route only
- [x] `Tools/Blender/configs/heads/{cook,blacksmith,brann,harl,dockguard,guardleft,guardright,warehouseguard,bandit,tob}talking.json` -- one per man, with his own iris
- [x] `Temp/TalkingHead/Review/<Man>.png` -- labelled review sheets -- **stop at the checkpoint**
- [x] `models/heads/<Man>Talking/`, `HeadAppearance_<Man>Talking.asset` -- export, `BakeOne`, `_face`
- [x] `Assets/_Game/Data/NPCs/` -- `_head` of every NPC who shows one of the ten heads: the ten themselves, the three `NPC_Sandbox*` (Blacksmith's head), and the four placeholders: FarmReeve (WarehouseGuard's), LeadHunter (DockGuard's), QuarryOverseer (Bandit's), TimberBoss (GuardRight's)
- [x] `Voice_Male1_Wyatt`, `Voice_Male2_Sawyer` -- check their mouth data covers every clip; bake only if not
- [x] `Assets/Tests/EditMode/` -- head list, material count, at least one talking NPC per converted man
- [x] `HEADS_SKIN.md`, `Scripts/AI/CLAUDE.md`, `Tools/Blender/README.md`, NPC folder notes that name the old head -- the route as it now works

**Acceptance Criteria:**
- Given each accepted man in a dialogue close-up, when he says a voiced line, then his lips follow it, he blinks and looks at the player, and his mouth closes after it.
- Given before and after in the same framing, then he is recognisably the same man, with no visible neck seam and the right tone, bare and dressed.
- Given the four existing talking heads rebuilt with the final script, then mesh, colours and mask match those built by the script at `48ec56dd`.
- Given an NPC without a voice, then he blinks and looks, and the console stays clean.

## Spec Change Log

- Added: the untoned oval the shipped skin mask leaves around each painted eye is filled from the skin beside it (pale crescents on toned men).
- Cook's and WarehouseGuard's shipped neck rings sit 4-6 um off the body's: the new heads take the exact ring.
- WarehouseGuard's and Tob's irises are lighter than their source: darker ones hide the pupil.
- Found on the Unity sheets: the new necks bulged up to 4 mm out of the shipped ones (large faces bridging a hollow) and came through the
  Company collar. `NECK_TUCK` holds their sides and back inside the shipped surface, on the shipped-head route only.

## Design Notes

- Prototype: `shipped_head_source_test.py` in the side-session notes; it replaces `Today` and skips `_project_meshy`.
- Iris: the painted heads state theirs in the `iris` layer (Cook, Blacksmith, Brann, GuardRight, WarehouseGuard, Bandit brown; Harl hazel; DockGuard, GuardLeft blue-grey). Tob's comes from `refs/tob_front.png`. The talking eye adds a constant, so dark irises need checking for a visible pupil.
- The new face is as soft as the painted one; that is accepted here.

## Verification

**Commands:**
- `blender -b --factory-startup -P Tools/Blender/make_talking_head.py -- <config>` for the four existing heads, old and new script -- expected: identical positions, UVs, shapes, colours, mask
- Unity MCP `run_tests` EditMode -- expected: only `GoldLootTests` x1 and `LakeShoreTests` x2 fail; no `error CS`
- `git status` -- expected: no other head's files, none of the user's files changed by this work

**Manual checks:**
- Play StartingTown: a voiced line with each man, close-up at several points, neck bare and dressed.

### Results (2026-12-17)

- Checkpoint: the user accepted all ten on the review sheets, before the import. The neck correction (`NECK_TUCK`) came after that, from a defect
  seen on the Unity sheets: it changes the sides and back of the neck only, not the face. No credits spent.
- Tam, Warden, TentMate and Storekeeper rebuilt with the old and the final script: all arrays identical. The ten shipped shapes rebuilt from
  their configs within 0.3 um.
- EditMode after the review fixes: 3746 tests, only the 3 known failures.
- Neck: exact join on all ten, posed gap max 0.0005 mm, untoned diff 0/255; old and new heads compared bare and in the Company armor. No
  skin through the collar with the mouth wide open (`Mouth_D`, the shape that moves the neck most: 1.7 mm past the shipped surface).
- In game (StartingTown): 13 men in an open dialogue, each with a voiced line of his own voice raised by script: lips move, mouth closed after the
  line, blink and gaze seen. The Bandit is hostile and can't be talked to: only his lips were checked. The three sandbox NPCs have no voice:
  they blink and look, mouth still, clean console.
- Not heard from the men's own topics: the lines were chosen by script.

## Suggested Review Order

**The shipped head as source**

- Landmarks follow the reshaped head instead of a Meshy scan
  [`make_talking_head.py:290`](../../Tools/Blender/make_talking_head.py#L290)

- Refuses a config that no longer gives the shipped head
  [`make_talking_head.py:305`](../../Tools/Blender/make_talking_head.py#L305)

**Ears, neck, eyelids**

- Ear matched on eight outline points, lobe protected
  [`make_talking_head.py:368`](../../Tools/Blender/make_talking_head.py#L368)

- Neck held inside the shipped one, for the collars
  [`make_talking_head.py:766`](../../Tools/Blender/make_talking_head.py#L766)

- Pale crescents on toned eyelids filled from the skin
  [`make_talking_head.py:1107`](../../Tools/Blender/make_talking_head.py#L1107)

**One man**

- A config: only what differs from Tam
  [`harltalking.json:1`](../../Tools/Blender/configs/heads/harltalking.json#L1)

**Tests and docs**

- Who wears which head
  [`NpcHeadAppearanceTests.cs:18`](../../Assets/Tests/EditMode/NpcHeadAppearanceTests.cs#L18)

- How to do it for the next head
  [`HEADS_SKIN.md:220`](../../Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md#L220)
