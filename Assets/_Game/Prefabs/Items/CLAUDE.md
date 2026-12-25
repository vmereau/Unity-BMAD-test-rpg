# CLAUDE.md — Assets/_Game/Prefabs/Items

> Loaded when Claude accesses item prefabs. Covers world-item (dropped / pickup) prefabs.
> Weapons have their own two-prefab convention: `Weapons/CLAUDE.md`. Shields (`Shields/<Name>/`) use the same `_World` /
> `_Visual` split without a hitbox — see Shield prefabs below. Item data (incl. `ShieldSO` fields): `ScriptableObjects/Items/CLAUDE.md`.

---

## World Item Prefabs (`ItemSO.worldItemPrefab`)

A prefab assigned to `ItemSO.worldItemPrefab` **must** have, on its root:

- a **Rigidbody** — `InventoryUI.DropItem()` calls `AddForce` right after `Instantiate`; missing → NRE;
- **Layer Interactable (8)** with a collider — `InteractionSystem` raycasts only Layer 8;
- **`ItemPickup`** with `_item` pre-assigned;
- **`InteractionHighlight`** (`_targets` empty = outline all child meshes) — otherwise the focused item gets
  a prompt card but no outline.

**Drop:** `InventoryUI.DropItem` instantiates the prefab 1.5 m in front of / 0.5 m above the player and
applies `AddForce(forward * 2f + Vector3.up * 1f, ForceMode.Impulse)`. An item without `worldItemPrefab`
is not droppable (the drop is skipped with a `GameLog` warning).

---

## Quest items (`QuestItemWriter`)

MCP: `Game.Editor.QuestItemWriter.Write(name, displayName, description, modelPath, iconEuler)` makes `Data/Items/Quest/Item_<Name>` (never sold,
dropped or put away) with an icon rendered from its model. `WritePickup(...)` also makes the world prefab, kinematic. Add a
`SaveableObject` on the scene instance, or a load brings the item back.

---

## Gold coin (`Item_Gold`, spec-gold-coin-model)

One pickup = one gold = one coin at true size (4.8 cm, `Art/Items/Gold/GoldCoin.fbx`), on the bottom of a 14 cm pickup box:
the box is what the crosshair finds, the coin alone would be too small to aim at. Mesh and textures come from
`Art/Items/Gold/Source~/build_gold_coin.py` (Blender, headless, free; seeded: a rebuild gives the same coin, only the FBX's
time stamp differs); size, relief and colours are its constants. The Rigidbody can't tilt (X / Z rotation frozen): a flipped
box would hold the coin 3 cm up. Metallic stays low (0.35): a full metal has little to reflect in a cave or at
night and reads as mud. A **kinematic** coin placed in a scene doesn't settle: seat it on the floor along its slope (the
coin's underside is 17.5 mm under the root), a few millimetres of air show under something this thin.

---

## Torch prefabs (`Torch/`, spec-torch-offhand-item)

`Torch_World` (builder output, moved here: `Model` laid on its side, rot (0, 0, 90), box fitted) and `Torch_Visual`
(root → `Drawn` / `Sheathed` → `Mesh`; `Drawn/Flame` = `TorchLight` + `FireFX` (`Multistory Dungeons 2` `Torch_Fire_FX_01`,
URP particles, scale 0.4) + point `Light` (`#E0A35A`, soft shadows, shaped: see below)). `Mesh` frame: **shaft +Y, head up, grip at the
origin** (Meshy FBX 0.01 units at scale 55 = 0.55 m, `Mesh` pos y +0.12). No collider on the visual.
**The light is shaped by a cookie** (`Torch_Reach.asset`): 6 at the feet, 8 times more toward the far ground, so the lit ground reaches
about 7 m without burning at the feet. Never tune the `Light` by hand: change `Editor/Items/TorchReachBuilder` and run
`Tools/Items/Build Torch Reach`. `TorchLight` keeps the light upright, and gives a torch without shadows (NPCs) a plain 4 / 8 m light, as it
goes through walls. **A lit HLSL shader needs `#pragma multi_compile_fragment _ _LIGHT_COOKIES`**, or it gets the full 48 at the feet.

## Shield prefabs (`Shields/<Name>/`)

`<Name>_World` (Rigidbody, BoxCollider, `ItemPickup`, `InteractionHighlight`, layer 8)
and `<Name>_Visual` (root → `Drawn` / `Sheathed` → `Mesh`, **no hitbox**). The `Mesh` child normalizes the art: **front +Z, up +Y,
grip (back of the handle) at the origin** (Hivemind shields face +X: `Mesh` rot (0, −90, 0), pos = −(rot × grip)).

Kite back, in that frame: the forearm pad is at y 0.2–0.45, the origin sits by the loose carry strap (`heldAdjustment` y −0.24 puts the
pad on the arm). Held pose: `ScriptableObjects/Items/CLAUDE.md` → Shield categories.

`ShieldSO.backPose` (`Sheathed` pose on `BackWeaponSocket`) offsets: bind pose: face backward, world-up, Kite (0, −0.47, −0.016)
puts its top at the neck, Round (0, −0.08, 0.018); both clear the player and `NPC_base` bodies by ~1.5–2 cm; meshes at 0.8 scale.
