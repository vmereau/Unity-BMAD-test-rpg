# CLAUDE.md — Assets/_Game/Art/Environment/Interior

> The camp's interior kit: textures, `M_Int_*` materials, script-built furniture, beds, cooking stations, chests and meal
> things, and which pack props go with them. Placing and rules of the live prefabs: `Prefabs/CLAUDE.md`.

## Pipeline

| Step | What | Writes |
|------|------|--------|
| 1 | `Source~/` scripts (textures in Python, models in Blender) | `textures/T_Int_*`, `models/*.fbx`, `models/InteriorKit.json` (boxes, seats, lids, fire points) |
| 1b | `Source~/patch_limewash.py`, after `make_interior_textures.py` | the paler patches of `T_Int_Limewash_BaseColor` |
| 2 | `Tools/World/Build Interior Kit` (`Editor/World/InteriorKitBuilder`) | Import settings, `Materials/M_Int_*`, `Prefabs/World/Interior/`, the kit's `Beds/`, `CookingStations/`, `Containers/` variants |
| 3 | `Tools/World/Build Seat And Tool Prefabs`, then `Tools/Characters/Build Activity Clips` | Kit seats, the meal in `NpcActivityCatalog` (first fill only), the eating states |

- Generated: change the builder's tables (`Looks`, `Statics`, `Beds`, `Stations`, `Chests`), not the prefabs or materials.
- Frame: metres, origin on the floor, front +Z; beds along X, pillow at +X; a lid turns round its local X, negative = open.
- Look: muted and dirty. The painted sets are pale, `_BaseColor` in `Looks` brings them down: judge in Play against the site's
  accepted artwork (`Art/Artworks/Starting area/Camp/<Site>/`).
- Masks are URP Lit's (R metallic, G occlusion, A smoothness).

## Repainting a building (material swap)

The site scripts lay wood at 2 m per UV unit and stone at 1 m, which these sets are drawn for: no new UVs. Swap **per
renderer, by the end of the object's name and the model's slot**, never the shared `M_Camp_*` asset:

| Object ends with | Slot | Material |
|---|---|---|
| `_Walls` | `Wh_Wood`, `Ga_Log`, `Wh_Shingle` | `M_Int_WallBoards` |
| `_Floor`, `_Upper`, `_Deck`, `_Steps` | `Wh_Wood`, `Ga_Log`, `Wh_Frame`, `Wh_ShinglePale` | `M_Int_FloorBoards` |
| `_Roof` | `Wh_Wood` | `M_Int_RoofUnder` |
| `_Furniture` | `Wh_Wood` / `Wh_Frame` | `M_Int_Board` (`M_Int_Top` on tables) / `M_Int_Oak` |
| any other | `Wh_Frame` | `M_Int_Timber` |
| any | `Wh_Rubble` | `M_Int_Stone` |
| any | `Wh_Rope`, `Sm_` / `Ty_Wool`, `Ga_Linen`, `Sm_` / `Ty_Clay` | `M_Int_Rope`, `_WoolGrey`, `_Linen`, `_Clay` |

- Leave `Wh_Shingle` on `_Roof` (the outside) and `Wh_Iron` (UVs inside one patch of the atlas). Walls are one mesh: the
  swap shows outside too.
- **`M_Int_Stone` is coursed: rebuild the site's model first.** `course_uv` in `build_warehouse.py` (all site scripts share its
  `Mesh.hexa`) lays rubble level from the model's own space since 2026-12-23. An FBX exported before keeps the old random,
  partly turned UVs and shows jumbled stones. A rebuild changes no geometry and no other UV (compared on the cookhouse and
  the garrison).
- **Never do that kind of fix with an `AssetPostprocessor`**: one with `OnPostprocessModel` changes the import hash of every
  model in the project, packs included (4,000 FBX, 20 minutes, and an out-of-memory crash of the editor).
- Soot, mud and walked lanes: `M_Int_Mark*` on quads 5 mm off the surface; the pictures carry the alpha. `_BaseColor` is white, but for mud and
  lanes (`MudTint`, half strength: at full strength they read as spilled paint).
- The hung cloaks' wool (`WoolBlue`) is tinted nearly grey: a clear blue breaks the camp's palette under the cold day light.
- **Models built with an inside already have it in slots of their own** (`In_*`, `Sm_PaintRed`; `SiteInteriors.InsideSlots`): no swap needed there.
- **Rough stone walls seen from a room are settled** (`Surfaces.settle`, `Camp/models/warehouse/Source~/interior_surfaces.py`, used by every rubble
  building's script): joints lapped shut and stones pulled to the wall's plane. Unsettled, the wedges between stones and the shadows of proud
  ones read as black slits by lamplight. No triangle added, outside faces unchanged. It needs the stones' record (`Mesh.stones`, kept by `framed`).

## Pack props that go with the kit

Beds, seats, tables, chests and stations come from the kit; packs fill the rest. *Multistory Dungeons 2* (in git): `Barrel_01/02`,
`Shelf_01`, `Jug_01..03` (0.7), `Bucket_01` (0.7), `Table_Wooden_02` (0.9), `Drawer_01` (0.85), `Books_Preset_04`, `Book_05/06`, `Paper_*`
(0.75), `Scale_01` (0.8), `Bottle_01/03`, `Glass_Jar_01/02`, `Mortar_01`. *Hivemind* (gitignored): `SM_Sack_01/02` (1.2),
`SM_Crate_A_01/B_01`, `SM_Cauldron` (0.8), `SM_KettlePot_01`, `SM_MetalKitPot_02a/03a`, `SM_FoodKitBread_01a`, `SM_WickedBasket_01a`,
`SM_shelfA_a1`, `SM_woodenShelfB_a1` (0.8), `SM_basketA_a1`, `SM_WeaponStand`, `SM_Lantern_Hanging` (0.8), `SM_burlapSackA_a1` (6.5k
triangles: one or two a room). Look at one `Candle_02/03` in Unity first: its flame shader isn't under `Assets/`. No carved
legs, gilt or candelabra; `SM_WoodChest_01a_1` only for the boss or the keep.
