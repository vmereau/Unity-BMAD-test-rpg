# CLAUDE.md — Assets/_Game/Prefabs/World/CompanyYard

> The Company yard outside the inner gate (`StartingTown` → `Area1_Blockout/CompanyYard`, x −8.5..20, z −27..8.7): muster board, well,
> tailor's house, convoy shed with its wagon, rocks at the fort's foot. One script-built Blender model and kit rocks in one generated
> prefab, in pieces the user can move. Look, prompts, as built: `Art/Environment/Camp/COMPANY_YARD_CONCEPTS.md`. Spec:
> `spec-area-1-company-yard`. Wood rules: `Art/Environment/Camp/CLAUDE.md`.

---

## Pipeline

Same code as the farm (`FarmBuilder.Site`): never edit the prefab by hand.

| Step | What |
|------|------|
| 0 | `Tools/World/Capture Company Yard Ground` (only after a terrain change under the yard) → `Source~/company_yard_ground.json` |
| 1 | `Art/Environment/Camp/models/company yard/Source~/build_company_yard.py` in Blender (`blender -b -P`) → `CompanyYard.fbx`, the parts file `CompanyYard.json`, the `.blend` |
| 2 | `Tools/World/Build Company Yard Prefab` (`Editor/World/CompanyYardBuilder`) → `CompanyYard.prefab`. Refuses a malformed parts file; touches no scene |
| 3 | `Tools/World/Place Company Yard`: stands the prefab once; a root already there is left as it is (a warning when it is off, moved or turned). Refuses a prefab not built from today's parts file, rocks and plants included. Never saves, never bakes |
| 4 | First time only: the interior goods and `Place Interior Daylight` (below) |
| 5 | `Build Area 1 Palisade Foot` when the shed moved; rebake; then paint, scatter, save, decals, save |

- The script is the only source of sizes and first poses (constants at its top; `ROCKS` and `PLANTS` are the kit pieces). It loads `farm_lib.py`.
- A change in the script reaches the scene through step 2: the instance follows its prefab, except where a piece was moved by hand.
- **Its random draws run on from piece to piece**: a change in one piece can redraw all the later ones. `board()` takes its draws apart (`BOARD_DRAWS`)
  for that reason; do the same, and compare the parts file before and after.

Checks: `Tests/EditMode/CompanyYardPrefabTests` (the layout as the script wrote it, not hand-moved pieces).

## Pieces and contract

- **The root stands unturned at the world's origin**: a piece's pose in the prefab is its pose in the scene. 19 pieces under `Pieces`, each with
  its own meshes, colliders, Not Walkable volumes and lights.

| Piece | Where (x, z) | Carries |
|-------|--------------|---------|
| `MusterBoard` | (−7.4, 1.8) | Pegs in rows, against the store's north wall west of its porch, facing north, under the store's eave (2.5 m). No marks (user) |
| `Well`, `WellTrough` | (7.2, −3.2), (7.2, −4.7) | Ring, windlass and small roof; log trough. Nobody can draw water |
| `TailorHouse` | (14.65, −7.75), floor y 0.55 | Shop with counter window, loft, both doorways, `LoftLadder` (2.25 m), walk boxes `*_Walk`, furniture, `TailorLantern` |
| `Tub`, `ClothFrames_West`, `ClothFrames_East` | (11.95, −11.05), (14.2, −12.75), (16.3, −13.15) | Wash tub; two rows of drying cloth |
| `ConvoyShed` | (15.3, 6.3) | Roof, walls, `ShedLantern`, three ferns. Its back is against the palisade: no room behind it |
| `ConvoyWagon`, `CarterBunk`, `ShedCrates`, `ShedCasks` | under the shed | Each moves alone: take them along with the shed |
| `Rocks_KeepFoot`, `Rocks_CliffFoot` | (1.7, −25.7), (9.7, −22.4) | 13 kit slabs over the bare slope, eight ferns |
| `Rocks_BandWest`, `_BandMiddle`, `_BandEast` | z −25.4..−21.4 | 13 fallen stones in front of them |
| `DeadTrunk`, `OldStump` | (−2.1, −24.2), (2.0, −23.7) | Dead wood |

- **Kit rocks and plants** come from the parts file's `rocks` (child `Rocks`: kit collider, Not Walkable) and `plants` (child `Plants`: one mesh, no
  collider, out of the bake). The site's `Kit` list names their prefabs. Any `FarmBuilder` site can use both.
  Add one at the end of its piece's list: it is named by its place there, and a pose set by hand goes back to that name after a rebuild.
- **Anchors** for later NPCs, in the parts file and in their piece's frame. `[x, y, z, yaw]`: `musterBoard`, `well`, `counterOutside`, `counterInside`,
  `loom`, `bed`, `wagon`, `bunk`; boxes `[x0, x1, y0, y1, z0, z1]`: `roomShop`, `roomLoft`, `doorShop`, `doorBack`, `window`.
- **Own material slots** (`Cy_*`, mapped by `OwnSlots`): `M_Camp_RoofMoss`, `M_Camp_WoolPale`, `M_Int_WoolRust`, `M_Int_WoolGrey`.
- **Kept clear:** gate way (x −2..2), quarry road (z −2.7..1.3, but the well's ring and roof stand 0.4 m into it: 3.6 m there), 3 m south of the tailor, fort road 5 m, tavern lane and store front 3 m, the middle
  of the muster ground.
- **Low on purpose:** nothing passes y 5.7, so the camp square still sees the fort tower (S6).
- Lights: `TailorLantern` and `ShedLantern`, at night only, no shadows. The middle of the yard stays dark. The tailor's hearth is cold.
- Budget 60,000 triangles, **59,406 used** (31,710 modelled, the rest kit rocks and ferns): a new piece needs another one gone, or the user's word. The
  tailor's ten goods (`Camp/CompanyYard/Interior`) add **8,700** outside that count: about 68,100 for the whole place.

## In the scene

- `Area1_Blockout/CompanyYard` is **hand-owned**: no Sites or Camp Edge run replaces it, and it needs no Hand Edits row.
- The tailor's ten goods stand under `Camp/CompanyYard/Interior/TailorHouse` (`SiteInteriors.CompanyYard`), his day light under
  `Environment/LookVolumes/CampInteriors/TailorHouse`. **`Camp/CompanyYard` also holds the Storekeeper's bed and two chests**, which belong to
  the store (`Prefabs/World/ForgeStore/CLAUDE.md`): leave them.
- `Furnish Area 1 Interiors` does all 16 sites: goods the user deleted elsewhere come back. For this house alone call
  `SiteInteriors.Place(SiteInteriors.CompanyYard)`.
- `CompanyGuard_CompanyYard`'s `WP_3_Stoneworks` (15, −0.7) and `WP_4_YardEast` (10.2, −12.4) moved out of the shed and the cloth frames
  (`CampCast.cs`).
- Ground (`camp-ground.json`): zones `company-yard`, `yard-shed`, `yard-fort-foot`; lines `yard-quarry-road`, `yard-tailor-walk`, `yard-gate-fort`,
  `yard-store-well`, `yard-frames-walk`, `yard-tailor-drip`, `yard-shed-way`,
  `yard-board`, `yard-fort-lane`; eight spots, four decal routes, no clutter. The other `yard-*` lines are the workers' home yard's.

## Moving a piece by hand

Move or turn the piece under `CompanyYard/Pieces`, never a child. To take the prefab's own pose again, revert the piece's overrides. Then:

1. `TailorHouse`: run `SiteInteriors.Place(SiteInteriors.CompanyYard)`: its goods follow the house (a group moved by hand is pulled back to it). Delete its object under
   `CampInteriors` before `Place Interior Daylight`.
2. `ConvoyShed`: move the wagon, bunk, crates and casks too. Rerun `Build Area 1 Palisade Foot`.
3. `MusterBoard`: it is only as high as the store's eave allows; it does not follow the store.
4. A piece keeps its height: posts, sill and rocks were cut to the ground where they were modelled.
5. Rebake, save, then the ground: capture its hand edits, paint, scatter, save, decals, save. Grass follows; worn lines, spots and decal routes are world points.

After moving a rock or anything with a flat top, search again for a way up the cliff or over the palisade (`Editor/World/CLAUDE.md` → Play tests).

## Known limits

- **The fort's cliff can be climbed from the yard, with or without its rocks** (searched with the real controller, 2026-12-29). Three ways, so moving the
  yard's rocks alone closes nothing: the yard's own (`Rocks_BandEast/SM_bigRockA_a1_00` → `Rocks_CliffFoot/SM_Rock_08_02`, top y 3.0 → the slope at
  (11.4, −22.2)); the older `FortWestCliff/Rocks_North` (from (2.2, −26.4) and (8.6, −22.9), found with the yard switched off); the bare slope at
  x 12..14, z −25..−21 (found with every rock switched off). They end on the side entrance's foot path at (15.2, −29.3), which the road also reaches.
- No way over the palisade: a jump from the shed's roof ends 0.55 m under the lowest panel's top.
- **Nobody lives or works here yet:** no tailor, no carter, no shop, no bed in use, no loot, no restricted area. The loft's bed and the
  carter's bunk are only models.
- NPCs crossing the yard were not watched in Play: their paths were only calculated. From the quarry to the tavern and the garrison they pass east of
  the tailor (27 m to the fort road, 33 m by the west), through 1.7 m between his house and the stone yard's `Stack_0`.
- The keep shades its own foot all day: the rocks read darker than in the artwork E4.
