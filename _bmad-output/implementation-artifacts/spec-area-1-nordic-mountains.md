---
title: 'Area 1 Nordic mountains: concept pack, then the pass, its ravine and the valley walls rebuilt'
type: 'feature'
created: '2026-12-31'
status: 'done'
baseline_commit: 'edc89e4a'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-mountain-pass.md'
  - '{project-root}/Assets/_Game/Art/Environment/Pass/NORDIC_MOUNTAINS_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/MountainPass/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The pass and the valley's walls are smooth, flat-topped and one colour under an empty sky. The rock arch, the camp's slabs and the cliffs are three different stones. The road ends in a tunnel.

**Approach:** A Nordic mountain look (user's reference: *Blood of Dawnwalker*: grey weathered crags, patchy snow, moss, scattered young firs, layered snowy peaks in blue haze,
broken clouds). Concept art first, then ground, rock, snow, sky, plants, animals and sound, one commit and push per finished stage so any stage can be rolled back alone.

## Boundaries & Constraints

**Always** (user, 2026-12-31):
- The tunnel goes. Road and ravine both keep climbing west, then bend together to the north, out of sight. The river comes down the ravine.
- Snow: white peaks, patches on high ledges and rock tops, a few shaded traces near the road. The camp valley below stays autumn.
- Reach: pass, gorge and road down rebuilt; peaks and sky all round; new rock, snow and taller crests on the mountain walls round the camp valley.
- One rock: arch, ledge, camp slabs, loose boulders and cliffs read as the same stone.
- Trees, moss, plants, variety. Birds are scenery (fly, perch, scatter). Mountain hares flee and can be shot for meat, with a creature sheet, little or no XP.
- The ruins shelf (−673, 60), y 60, stays as it is. So do the night camp, the stone bridge, the rock arch's way and every finished site of the valley.
- Nights stay as dark and readable as today; the skybox keeps its `_Exposure`.
- Muted palette, no invisible walls, kit materials never edited, URP Decal feature off.
- The user waived the workflow's pauses: Claude judges the artworks and goes on until the area is done. Tripo and ElevenLabs credits are authorised.

**Ask First:** ground changes inside finished sites; more than 8,000 trees in the valley; deleting the user's own work.

**Never:** `generate_image` / OpenRouter; designing the ruins; closing the way back up the road (the user designs it later).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Export and builds twice | nothing changed | Same heights, poses, no duplicates | N/A |
| Mountain data missing or broken | no block, bad number | Old ground stays, the error names the field | Nothing saved |
| New game | opening played to the gate | Plays as before, without the passage gate | N/A |
| Night, 23:00 | sky, snow, peaks | Dark; snow never glows; the camp's fire still reads | N/A |
| Hare near the player | seen or heard | Flees, never fights; shot: meat | N/A |
| Birds near the player | walks up | Scatter, come back later | N/A |

</frozen-after-approval>

## Tasks & Acceptance

- [x] Concept pack: captures, `NORDIC_MOUNTAINS_CONCEPTS.md`, artworks, verdicts
- [x] Ground: `pass.json`, `pass_plan.py`, valley crests; tunnel removed from model, scene, opening
- [x] Rock, snow, moss (`make_cliff_terrain.py`, a rock shader for meshes), river and falls
- [x] Distant peaks, sky, haze
- [x] Trees, plants, boulders
- [x] Hares, birds, sounds
- [x] Captures by day and at 23:00, EditMode tests, opening, sightlines, frame cost against the baseline
- [x] Review, docs

**Acceptance Criteria:**
- Given the stone bridge, when looking west, then arch, cliffs and boulders read as one stone, the road leaves round a bend to the north, and no tunnel is left.
- Given any vista of the valley, when looking at the walls, then snowy crests and hazy peaks close the view and no flat top or straight flute is left.
- Given the finished sites, when compared with `edc89e4a`, then their ground has not moved.

## Spec Change Log

- 2026-12-31, baselines before any change: pass road, V8 / O13 / O14 views and every `area_views.py` sightline pass. Captures `N1`–`N9 … before.png`.
- 2026-12-31, stage 1 (`d755ba67`): the landscape. The road and the ravine climb on west and bend north; the tunnel, its lantern and its 15 terrain hole cells are gone.
- 2026-12-31, stage 2 (`c052895a`): 14 hares (raw and roasted meat), three raven flocks, eagles, wind, water, calls.
- 2026-12-31, stage 3, found while playing the opening through:
  - The crags closed the gullies between the road's bends: who fell off the road there was stuck. 21 blocks are now laid as steps (`crags.footholds`). Proved with the player's own movement from 29 starts.
  - The corner shelf's inside brink was a ruler-straight edge of bare earth: 7 boulders stand along it (`crags.brink`).
  - The crests had sunk the ground under the cache and cairns on the Tooth by 15 to 30 cm: kept still now (`valley.keep`). No drawn object under `Area1_Blockout` stands on ground that moved since `edc89e4a`; the ruins' shelf moved 0 m.
- 2026-12-31, review (one fresh reviewer, nine findings, all patched). Terrain run, dry run and sculpt capture refuse without the file of the laid crests. `Raise` puts the terrain back on an
  error and dresses only ground that moves; `Dress Area 1 Mountain Crests` is new. The pass's ground checks its plants first. Crags and far peaks leave no second root.
  A sleeping hare no longer runs on the spot, and one hit from afar flees. Ambient sounds follow the listener that is on.
- **Not fully met:** "no straight flute is left". The valley's lower walls still show upright folds in slanting light: they are heightmap terrain.
- **Not tried by hand:** the hare's looting window, roasting the meat, and how the sounds are heard (only their values were checked).
- **Files not named in a task line:** `SkittishAnimal`, `BirdFlock`, `AmbientLoop`, `AmbientCalls`, `AmbientListener` and the `MountainLife` data, `Prefabs/World/Crags/`, `Pass/Plants/`, `ItemCatalog`, `CookingStation_Base` (the recipe), `Core.unity` (the sky).
