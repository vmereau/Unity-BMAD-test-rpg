---
title: 'A real gold coin pickup'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'a85fceb8'
context:
  - '{project-root}/Assets/_Game/Prefabs/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Gold in the world is Unity's built-in cylinder, 18 cm across and 3 cm thick: far too big, and not a coin (playtest 2026-12-22, note 1).

**Approach:** A struck gold coin modelled after its inventory icon (crown on one face, hammer on the other, chipped raised rim), a few centimetres across, in place of the placeholder in `Item_Gold.prefab`.

## Boundaries & Constraints

**Always:** One pickup stays one gold. The coin is as easy to aim at as before for its use: the pickup collider stays much larger than the coin. It lies on the floor, neither floating nor sunk. Existing placements keep working without being edited. Worn, dull gold: no glow, no mirror shine.

**Ask First:** Spending Meshy / Tripo credits. Changing what a pickup is worth, or the icon.

**Never:** Several coins shown for one gold. Readable lettering (none is written in the lore). Changes to gold rules, containers or saves.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Wolf den | The six placed coins | Coins 4–5 cm wide, flat on the floor | N/A |
| Aim | Crosshair within 6 cm of a coin | "Pick Up / Gold", the coin is outlined | N/A |
| Pick up | E | +1 gold, coin gone | As today |
| Physics | Coin falls onto the ground | Rests flat, face up | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Prefabs/Items/Item_Gold.prefab` -- `Coin` child (cylinder, scale 0.18 / 0.015 / 0.18), root box 0.18 × 0.035 × 0.18
- `Assets/_Game/Art/Items/Gold/M_Gold.mat` -- its URP Lit material, no maps
- `Assets/_Game/Art/UI/Items/Item_Gold_Icon.png` -- the look to match
- `Assets/_Game/Scenes/StartingTown.unity` -- `WolfDen_Gold_0`–`5`, prefab instances, seated on the floor
- `Assets/_Game/Scripts/Inventory/CLAUDE.md` -- calls the prefab a placeholder

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Items/Gold/Source~/build_gold_coin.py` -- Blender script: the mesh, base colour and normal map -- reproducible and free
- [x] `Assets/_Game/Art/Items/Gold/GoldCoin.fbx`, `GoldCoin_BaseColor.png`, `GoldCoin_Normal.png`, `M_Gold.mat` -- its output and the material that uses it -- the look
- [x] `Assets/_Game/Prefabs/Items/Item_Gold.prefab` -- the new mesh in `Coin`, on the bottom of a 14 cm pickup box -- true size, easy to aim at
- [x] `Assets/Tests/EditMode/GoldCoinPrefabTests.cs` -- size, collider, layer, coin on the box's bottom -- regression guard
- [x] `Assets/_Game/Scripts/Inventory/CLAUDE.md`, `Assets/_Game/Prefabs/Items/CLAUDE.md` -- no longer a placeholder, how to rebuild -- next agents
- [x] `docs/Playtest/2026-12-22/001-gold-coin-too-big-needs-model.md` + its README -- `done`, `spec:` -- note lifecycle

**Acceptance Criteria:**
- Given the wolf den in Play, when the player looks down at the coins with a torch, then they read as gold coins next to the dead man's boot, and each can be picked up.

## Spec Change Log

- 2026-12-23, implementation: the six den coins are kinematic and stood 2–12 mm above the uneven floor (hidden by the old
  3 cm disc), against "neither floating nor sunk". They were seated on the floor in `StartingTown.unity`. KEEP: the prefab
  itself needs no placement to be edited. Size 4.8 cm (top of the range) and a low metallic, to read under a torch.
- 2026-12-23, review: X / Z rotation of the Rigidbody frozen (a flipped box held the coin 3 cm up).

## Design Notes

4.8 cm across and 4 mm thick: a large coin, but believable, and still visible from a standing camera. The box keeps its old bottom (17.5 mm under the root), so placed coins stand where the disc did.

## Verification

**Commands:**
- Unity EditMode tests `Tests.EditMode.GoldCoinPrefabTests` and the full EditMode assembly -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- Captures of the coin close up and of the six in the wolf den; a pickup in Play

## Suggested Review Order

**The pickup**

- Entry point: the coin on the bottom of its pickup box
  [`Item_Gold.prefab:43`](../../Assets/_Game/Prefabs/Items/Item_Gold.prefab#L43)

- The box stays three times wider than the coin
  [`Item_Gold.prefab:148`](../../Assets/_Game/Prefabs/Items/Item_Gold.prefab#L148)

- It can't land upside down
  [`Item_Gold.prefab:175`](../../Assets/_Game/Prefabs/Items/Item_Gold.prefab#L175)

**How the coin is made**

- Crown and hammer, after the icon
  [`build_gold_coin.py:78`](../../Assets/_Game/Art/Items/Gold/Source~/build_gold_coin.py#L78)

- Tarnish follows the relief
  [`build_gold_coin.py:123`](../../Assets/_Game/Art/Items/Gold/Source~/build_gold_coin.py#L123)

- Hand-hammered outline, rim and bevel
  [`build_gold_coin.py:153`](../../Assets/_Game/Art/Items/Gold/Source~/build_gold_coin.py#L153)

**Tests**

- Size, seat, pickup box, material
  [`GoldCoinPrefabTests.cs:28`](../../Assets/Tests/EditMode/GoldCoinPrefabTests.cs#L28)
