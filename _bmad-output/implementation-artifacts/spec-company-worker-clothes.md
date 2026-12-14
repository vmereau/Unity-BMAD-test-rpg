---
title: 'Company worker clothes — starting armor for the player and laborers'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '04655269bfc28e0829c25879be994da23ac3846a'
context:
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/PIPELINE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-company-grunt-armor.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The player (a new Company worker) and the laborer NPCs have no clothing armor: all of them show the bare base body (shirtless, linen trousers).

**Approach:** Generate the existing `worker clothes front.png` concept with Meshy image-to-3D, fit and weight it to the canonical rig in Blender like the Company grunt, then build a "Company Work Clothes" armor item in Unity (minimal defense). It is worn at New Game for every origin and by the Neutral laborers' loadouts.

## Boundaries & Constraints

**Always:** Meshy: one `meshy_image_to_3d` call, `meshy-7.1` + texture `meshy-7`, 4K, from the existing front concept: **30 credits, approved; cap 30, no regeneration** (balance 33). Keep the Meshy source files, concept and every existing armor / head / body asset unchanged. Fit on the canonical skeleton and bind space; the player head keeps the exposed neck; bare hands are replaced by the v2 hands (`OutfitHandGraft`). Stats: defense 3 / 3 / 3, no stat bonus, buy 10 / sell 5, new `itemId`, synced into `ItemCatalog`. Restore editor scenes and the player's test inventory after verification.

**Ask First:** a fit that keeps a visible defect (neck hole, torn hand, gross clipping) after reasonable correction; any Meshy spend beyond the 30 credits; a change to `EquipmentSystem` beyond the new-game equip.

**Never:** Edit `fit_company_grunt.py`, the grunt assets or `prepare_armor_neck.py`'s defaults; dress guards, the trades (Cook, Blacksmith, Storekeeper), Company staff, Brann, Gang or Bandit NPCs; add the item to shops; touch the two modified TMP font assets.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| New game | Any origin (or none → Wretch), menu New Game or Play in Core | Work clothes equipped, body hidden, head kept, defense +3, inventory unchanged (no toast) | Item unassigned → `GameLog.Warn`, game starts bare |
| Restart | After New Game | Clothes still worn (in the new-game snapshot) | — |
| Load a save | Any save | Saved equipment restored; new-game equip never runs | — |
| Unequip / drop / pick up | Player in clothes | Goes to inventory; dropped pickup returns the same item | — |
| Laborer spawns | `NPC_BarnWorker` etc. on a new game | Clothes worn, hands toned by `NpcSkinTone` | — |
| Old save | Laborer / player saved bare before this change | Stays bare (saved state wins) | — |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Humanoids/models/Company/Worker clothes/` -- concept; Meshy source + derived outputs go here.
- `Tools/Blender/fit_company_grunt.py` -- reference fit (source alignment, head cut, barycentric weights, `prepare_armor_neck.outfit`, conforming neck sleeve, canonical re-export); numbers are tuned to the grunt source.
- `Assets/_Game/Editor/Characters/CompanyGruntArmorBuilder.cs` -- reference Unity build (bake, bind / neck UV validation, normals, hand graft, visual from the leather template, world pickup, icon crop, catalog sync).
- `Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs` -- `ApplyOrigin` (new-game only); has `_equipment`.
- `Assets/_Game/Scripts/Core/Save/SaveSystem.cs:403` -- `ApplyNewGameOrigin`, run before the new-game snapshot.
- `Assets/_Game/Scripts/Inventory/EquipmentSystem.cs` -- `RestoreEquipped` (equips without touching the inventory, refreshes visuals + bonuses), `EquipmentRules.TryGetTargetSlot`.
- `Assets/_Game/Data/NPCs/*/NPC_*.asset` -- `NPCEntity._startingEquipment` (granted by `NpcArmament`, already on `NPC_base Variant`).

## Tasks & Acceptance

**Execution:**
- [x] Meshy -- `meshy_image_to_3d` (settings above) from `worker clothes front.png`; download FBX + PNG maps into a scratchpad folder, then copy into `Worker clothes/` -- source asset. *Done differently:* the 58 MB FBX + 4K maps are kept in `Tools/Blender/sources/company_worker/` (gitignored, like `sources/base_hero_v2/`); only the 2K base colour / normal maps and the fitted FBX are in `Worker clothes/`.
- [x] `Tools/Blender/fit_company_worker.py` -- new script modeled on the grunt fit, with its own measured alignment, head cut, weights and neck finishing (stand collar over the head-owned neck); export `Worker clothes/CompanyWorker_Fitted.fbx` -- reproducible fit.
- [x] `Assets/_Game/Editor/Characters/CompanyWorkerClothesBuilder.cs` -- builder modeled on the grunt's (share helpers instead of copying where practical — done: `CompanyGruntArmorBuilder` now exposes `BakeOutfit` / `SaveVisual` / `SaveWorld` / `CropIcon`; the grunt assets were not rebuilt): baked mesh, `M_CompanyWorker.mat`, `CompanyWorkerClothes_Visual.prefab`, `_World.prefab`, icon cropped from the concept, `Data/Items/Armor_CompanyWorkClothes.asset` -- equippable item.
- [x] `PlayerSaveAdapter.cs` + `SaveSystem.cs` -- serialized `_newGameEquipment` list; `ApplyNewGameEquipment()` called from the new-game path whether or not an origin resolves; equips through `RestoreEquipped` merged with the current set -- per I/O matrix.
- [x] `Assets/_Game/Prefabs/Player/Player.prefab` -- assign `Armor_CompanyWorkClothes` to `_newGameEquipment`; confirm the `Core.unity` Player instance does not override it.
- [x] `NPC_BarnWorker`, `NPC_BeatenWorker`, `NPC_FieldHand`, `NPC_KitchenHand`, `NPC_QuarryWorker`, `NPC_TentMate`, `NPC_TimberBoss` -- `_startingEquipment` = the clothes.
- [x] `Assets/Tests/EditMode/PlayerSaveAdapterTests.cs` -- new-game equipment: equipped, inventory untouched, null item warns and skips; an occupied slot is never overwritten (RestoreEquipped would lose the replaced item).
- [x] `PIPELINE.md`, `Tools/Blender/README.md`, `_bmad-output/balance.md` (+ `Scripts/Core/Save/CLAUDE.md`) -- document the outfit, its pipeline and its defense row.

**Acceptance Criteria:**
- Given the fitted clothes on the player, when viewed from four sides through idle, walk, run, attack and dodge, then there is no neck hole, chin flap, torn hand or gross clipping.
- Given a laborer with a non-default skin tone, when it wears the clothes, then its hands match its head tone.
- Given guards wearing the grunt armor, when the game starts, then they are unchanged.

## Design Notes

`RestoreEquipped` is the right entry point: it is the save path, so it equips without an inventory add (no toast, no "new" mark) and raises `OnEquipmentChanged` for visuals and bonuses. Running before `BuildSaveData` puts the clothes in the Restart snapshot for free.

## Verification

**Commands:**
- `run_tests` EditMode (`PlayerSaveAdapterTests`, `EquipmentSystemTests`) -- all pass; console shows no `error CS`.

**Manual checks:**
- Builder logs vertex / bone counts and passes bind-space, neck-UV and extent checks.
- Play from Core: player dressed at start; unequip / re-equip / drop / pick up; a laborer dressed, the guards unchanged. Four-sided pose captures (`verify_company_grunt.cs` pattern, `forceMatrixRecalculationPerRender`).

## Accepted Limits

- 2026-12-14: in deep bends (dodge roll, overhead attack) thin gaps open between the stand collar and the neck
  (idle / walk / run clean). Accepted by the user as a prototype limit, like the grunt's collar edge (AC1 "no neck
  hole" waived for these poses).

## Suggested Review Order

**Wearing the clothes at a new game**

- Entry point: one call in the single new-game gate, after the origin, before the Restart snapshot.
  [`SaveSystem.cs:397`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L397)

- Equips through the load path (no inventory, no toast); never overwrites or pushes out an item.
  [`PlayerSaveAdapter.cs:227`](../../Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs#L227)

- The serialized list, assigned on the Player prefab only.
  [`PlayerSaveAdapter.cs:45`](../../Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs#L45)
  [`Player.prefab:1133`](../../Assets/_Game/Prefabs/Player/Player.prefab#L1133)

**Building the item**

- Worker builder: shared bake, URP Lit material, item stats (defense 3, 10 / 5).
  [`CompanyWorkerClothesBuilder.cs:31`](../../Assets/_Game/Editor/Characters/CompanyWorkerClothesBuilder.cs#L31)

- Grunt builder refactor: helpers extracted unchanged so both outfits share one bake path.
  [`CompanyGruntArmorBuilder.cs:65`](../../Assets/_Game/Editor/Characters/CompanyGruntArmorBuilder.cs#L65)
  [`CompanyGruntArmorBuilder.cs:142`](../../Assets/_Game/Editor/Characters/CompanyGruntArmorBuilder.cs#L142)

**Fitting the Meshy mesh (Blender)**

- Pipeline order: decimate, skin detection, chest cover, arms, head cut, weights, collar, neck sleeve.
  [`fit_company_worker.py:351`](../../Tools/Blender/fit_company_worker.py#L351)

- Hand skin pinned to Hand, cloth Hand weight capped so the graft cut lands on skin.
  [`fit_company_worker.py:169`](../../Tools/Blender/fit_company_worker.py#L169)

- Neck sleeve UV layer renamed before the join, else its UVs collapse to (0, 0).
  [`fit_company_worker.py:224`](../../Tools/Blender/fit_company_worker.py#L224)

**Peripherals**

- Laborer loadouts (same one-line change in all seven NPC assets).
  [`NPC_BarnWorker.asset:75`](../../Assets/_Game/Data/NPCs/BarnWorker/NPC_BarnWorker.asset#L75)

- EditMode tests: worn without inventory, null entry, occupied slot, empty list.
  [`PlayerSaveAdapterTests.cs:310`](../../Assets/Tests/EditMode/PlayerSaveAdapterTests.cs#L310)

- Pipeline doc and known collar limit.
  [`PIPELINE.md`](../../Assets/_Game/Art/Characters/Humanoids/PIPELINE.md)

