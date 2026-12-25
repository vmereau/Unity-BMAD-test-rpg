---
paths:
  - "Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md"
  - "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/MESHY_PROMPTS.md"
  - "Tools/Blender/meshy_motion_*"
  - "Tools/Blender/configs/**/meshy_*.json"
---

# Meshy MCP — Generation Quirks

> **The Meshy MCP is off since 2026-12-25** (removed from the user's `~/.claude.json`; its entry, with the API key, is kept in
> `~/.claude/mcp-meshy-disabled.json`). Images are now made in Tripo Studio (`tripo-studio.md`), 3D models with the Tripo MCP.
> To put it back, on the user's request only: copy that entry into `mcpServers.meshy` of `~/.claude.json`, start a new session.
> *Image to image* below stays useful: its prompt lessons hold for Tripo Studio, which runs the same model.

Read before calling any `mcp__meshy__*` tool that costs credits. Add a line here whenever a generation behaves
unexpectedly. Prompt rules and the per-clip prompt log for combat clips:
`Assets/_Game/Art/Characters/Humanoids/Animations/Combat/MESHY_PROMPTS.md`.

## Before spending

- Present the cost and wait for the user's OK, every time (`meshy_check_balance` is free). Agree a credit cap for
  regenerations up front, and stop at the cap.
- Tasks made in the Meshy web app are **not** visible through the API (`meshy_list_tasks` is empty for them), so
  nothing rigged or generated there can be reused by id.
- After a timeout or 5xx on a create call, check `meshy_list_tasks` before retrying: the task may exist and be charged.
- Save downloads with `save_to` into a fresh scratchpad folder, then copy what is kept into the project.

## Text-to-motion (`meshy_text_to_motion`)

- `prime` = 10 credits, FBX. `swift` = 3 credits, BVH. Finishes in 10–30 s. Clips expire after 3 days: download at once.
- Hard limits: prompt **400 characters** (the call is rejected above, count before sending), duration 2–10 s in 0.5 s steps.
- Output FBX (~16 MB): **SMPL-H skeleton**, not Mixamo names — `Pelvis`, `L_Hip` (thigh), `L_Knee` (shin), `L_Ankle`
  (foot), `L_Foot` (toes), `Spine1–3`, `L_Collar`, `L_Shoulder` (upper arm), `L_Elbow`, `L_Wrist` (hand). Armature
  `Reference` at scale 0.01, mannequin meshes parented to it, action `Reference|SMPLH_Animation|Base Layer`, 60 frames at
  30 fps for 2 s. In Blender the character faces **−Y**, its left is **+X**.
- **Distance words are ignored.** "one short step", "about 0.3 m", "tiny shuffle step, half a foot length" gave 0.65 m,
  1.22 m and 0.9 m of travel. Do not regenerate to fix a distance: scale the stride in Blender.
- **Direction drifts.** "Straight ahead" still travels 23–45° toward the lead-foot side, with the hips yawing 30–45°.
  Plan to straighten the travel in Blender.
- **"Returns to the guard" / "ends in the starting pose" makes the character step back** to the start (net travel ≈ 0).
  For a clip that must end ahead of its start, describe the rear foot following and "finishes one step ahead".
- "Shuffle", "slides" and "tiny" pushed the body into a deep crouch (pelvis 0.85 → 0.59 m) and dropped the punch to
  waist height. Plain verbs ("steps", "jabs at head height") kept the upper body upright.
- The action starts slowly (first ~10 frames barely move) and the clip can end mid-motion (a foot lifting again):
  expect to trim both ends and retime.
- Measure before judging: import in a new Blender scene and sample pelvis, ankles and wrists per frame. Three clips
  that read the same in the prompt differed by a factor of 10 in net travel.
- **A described arm path is not a punch.** "Throws a horizontal hook … across the front" and "drops to waist height then
  drives up" gave the step and no strike. "Throws a fast right hook punch" / "a fast left uppercut punch: …" in the same
  sentence as the lead step gave both. Check the wrist relative to the pelvis and its speed (the kept punches: 5.8 and 6.7 m/s).
  Prompt wording: `MESHY_PROMPTS.md` → *Clips that travel*.
- **The guard is different in every generation** (stance 0.26–0.55 m long, 0.05–0.48 m wide for the same opening words),
  so clips meant to chain need their starts matched in Blender (`Tools/Blender/meshy_motion_fit.py`, `start_match`).
- Two create calls sent in parallel both run; each is charged.
- **Weapon words don't place the arms.** "Holds a sword hilt in front of his right shoulder, blade angled up-left" gave the
  right hand at face height, and with the sword attached in Unity the blade pointed right (130° off); the left "palm on
  the blade" ended 21 cm from it. Meshy animates no weapon, so the wrist orientation is arbitrary. The
  body (bladed torso, breathing loop) was usable: fit the arms in Unity (`Combat/BAKE_RECIPES.md` → One-hand braced guard).

- **Passing the measurements is not looking good.** A fitted three-hit sword combo met its travel, blade and clearance
  targets and was rejected by the user on sight (spec-sword-three-hit-combo, abandoned). Put a first clip in front of the
  user in game before spending on the rest of a set or on tuning.
- **One-handed weapon strikes come out when the weapon and the hand are named** ("swings the sword down diagonally from his
  right shoulder to his left hip, one-handed"): the arm path is usable, the wrist is not (re-aimed in Blender,
  `meshy_motion_fit.py` → `blade_aim`). "backhand" gave a two-handed swing; "at chest height" gave an arc over the head.
- **One clip can hold two strikes in a row**, the step under the first and none under the second: measure the whole
  clip before rejecting it (`upper_body` in the fit splices the two stretches).
- A weapon clip came out with the strike over 0.5–0.9 s after the start and the character walking on afterwards: trim it,
  and slow the follow-through in the fit when the clip needs a combo window (`time_map`).

## Multi-image to 3D (`meshy_multi_image_to_3d`) — NPC heads

- Used for NPC heads from the existing portrait pair (`refs/<name>_front.png` + `_side.png`, local `file_paths`):
  `meshy-7.1` + texture `meshy-7`, 4K, `remove_lighting`, GLB = 30 credits, done in ~90 s. Pipeline:
  `Assets/_Game/Art/Characters/Humanoids/HEADS_SKIN.md` → *NPC Meshy heads*.
- From a head-and-shoulders front + side profile it still builds the **whole head**: back of the skull, both ears, hair
  volume and the shoulders, with a delit texture close to the portrait (identity kept).
- Output GLB 60–256 MB (1.6M–7.6M faces, varies per generation; the 256 MB one takes ~3 min to import and trim), one 4096 base colour, normalised to about ±1 unit (shoulders width), glTF import faces
  **−Y**, Z up. Trim and decimate it (`meshy_trim_source`) before keeping anything in the repo.
- Hair and beard are **sculpted** (curl bumps on the scalp): use it as a shape source only through a smoothed fit.
- The generated head's proportions differ from the portrait-derived base: Storekeeper's ears came out 19 mm lower and the
  crown ~20 mm lower than the canonical head once aligned on the eyes.

## Preset animations (`meshy_animate`)

- Needs a `rig_task_id` from an API rigging task (5 credits, textured humanoid `.glb`, public URL). There is none for
  this project's characters (they are rigged through Mixamo), so the preset library is not directly usable.
- `meshy_list_animations` is free; filter with `category` / `search` (the full library is long).

## Multi-image to 3D — full-body characters (base hero v2)

- `pose_mode: "t-pose"` re-posed the hands palms-down and **fused the index and middle fingers**. Without it, a
  palms-forward concept with spread fingers gave five clean, separate fingers (the fit turns the palms down).
- meshy-7.1 + meshy-7, Ultra geometry, 4K = 35 credits. The glTF import splits vertices at UV seams: weld
  (`remove_doubles` 1e-6) before walking boundaries. The thumb web comes out as a thin double-sided sail
  (`fit_base_body.retract_sheets`), the neck texture under the chin is the underside of Meshy's own chin (shadow,
  stubble), and the neck UVs change island every few degrees: never project new faces into that atlas.

## Image to 3D — props (`meshy_image_to_3d`)

- **Feed an upright, flat-lit front view, not the icon.** `meshy-t2` smart topology from a diagonal three-quarter icon of
  a torch built **two crossed sticks** (an X). An `image_to_image` of the same image ("standing perfectly vertical, front
  view, flat shadowless light", nano-banana-pro, 9 credits) gave a clean single shaft. Keep the icon image as the icon.
- `meshy-t2` + `meshy-n1` 2K at `target_polycount` 3000 = 15 credits, ~2,750 tris, FBX 0.01 units long (scale 55 for
  0.55 m), centred at the origin, the long axis on +Y as in the image. Base colour only (no PBR maps with n1).

## Image to image (`meshy_image_to_image`) — environment concepts

- A scene capture repainted from a long template prompt works (`nano-banana-pro`, `aspect_ratio` 16:9, 9 credits,
  30–70 s, output 1376 × 768): composition and placeholder shapes are kept. Give two `reference_file_paths`, the capture
  first and an accepted artwork second, and say in the prompt which is which ("repaint the first input image", "the
  second image is a material reference only").
- **Every object the prompt names gets painted.** A shared template listing the whole site's props (sacks, crates,
  firewood, a fish rack) put all of them against the nearest wall in a view that showed none (canteen K1). Cut each
  view's description down to what that view shows, and add "add no object where the first image shows none".
- Interiors from grey-box massing work as well as exteriors (canteen K4, K5), but a fixture can slide along its wall
  (a hearth moved into the corner), and "no smoke" / "no text" are not reliably obeyed (chimney smoke, writing on a board).
- Small props drift toward the foreground (a stool and a fire basket moved in two views of four), and a steep
  top-down view lost what was outside the subject (a river and a dock became a stream between rocks): name such
  things in the view paragraph as "stays exactly as it is".
- **"Far off" buildings get painted where there is room** (fishery F3): sheds described as "far off, against the log
  fence" appeared on the opposite river bank. Give their side of the frame, or leave distant buildings out of the
  view paragraph. In the same view, placeholder decks over water in the middle distance stayed in the placeholder
  colour: name them by position ("the orange deck on the right, over the water").
- A river behind buildings seen from a slope was painted as grass (fishery F1); "the river stays open water" in the
  repaint rules kept it in the six later views.
- Six create calls sent together all ran and finished in under 30 s (east court T2–T7). A loose sheet between two
  buildings ("a tarp hangs across a narrow gap") was painted flat on the nearest wall, and an overview added a
  second copy of a named prop (a chopping block) outside the site: in a top-down view, give each prop's place.
- **Key art repaint (main menu, 2026-12-13): the composition was not kept.** A capture taken from a high rock looking
  down on the camp came back as a ground-level view from the river bank (same elements: river, palisade, tower, two
  mountain flanks), with the log tower given crenellations. "The left third stays calm and darker for menu text" was
  painted as a **hard-edged dark rectangle** over the left third: ask for "darker forest on the left" as scene content,
  never for a darker region of the image. A flat band can be undone locally (multiply back, blend the seam).
- **The look-setting view's mistakes are copied by the views that take it as reference** (Wretches' shelves W4): a
  fire ring and two flags the model invented in W1 came back in the overview, though that prompt said "only one
  fire ring" and "no flags". Regenerate a look-setting view that holds invented objects, or name each of them in the
  later prompts as "in the second image only, do not copy".
- **"Edit the input image", not "repaint"**, keeps the camera (fort keep, Nano Banana Pro on Tripo Studio): "Edit the input
  image … laid over the input, every edge would match" held the framing where "Repaint" moved it.
