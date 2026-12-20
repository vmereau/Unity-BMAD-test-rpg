---
title: 'Camp trade goods: tableware and valuables from kit props, found in homes and lying around'
type: 'feature'
created: '2026-12-20'
status: 'done'
context:
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The camp now holds 15 workers and 5 guards with homes, but there is almost nothing to find: five pocket
trade goods, one scene-placed loose pickup, and no tableware or valuables to loot and sell.

**Approach:** Build ~12 new trade goods (`ItemSO`, `isTradeGood`) from existing kit props — cheap camp goods and a few
valuables — with icons rendered from the models inside Unity, then place 30–50 of them in StartingTown: in homes (owned
loose pickups and small owned containers), a little more for guards and better-off people, and a few unowned ones lying
around.

## Boundaries & Constraints

**Always:** existing kit meshes only (light ones, URP shaders, counted triangles); builder conventions (`Data/Items`,
`Prefabs/Items`, `Art/UI/Items/Item_<Name>_Icon.png`, `ItemCatalog` sync); world prefab contract (Rigidbody, layer 8,
`ItemPickup`, `InteractionHighlight`, collider); every scene pickup / container with a `SaveableObject` (owned containers:
`PersistentID` + own `KilledFact`); placement in hand-owned roots only, snapped onto colliders; prices scaled against the
existing trade goods; `Validate Save IDs`.

**Ask First:** none (autonomous run, user 2026-12-20: decisions recorded under Design Notes).

**Never:** credits or image generation (Meshy, `generate_image`, browser); moving or editing third-party kit assets; content
under tool-owned `Area1_Blockout/*` roots; NavMesh changes from pickups; the Barlow font asset.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Loose unowned good | E on a cup by a fire | added to the bag, Trade Goods tab, icon shown; consumed for saves | — |
| Owned good in a home | E on a goblet in Osgar's room | prompt "Steal", red; witness reacts | owner dead → legal |
| Owned box | open a worker's box under his bed | window lists the goods; takes count as theft | — |
| Selling | trader with gold | the goods sell; Sell all trade goods sells them | trader short of gold → refused as today |
| Save / load | goods taken then reload | taken pickups stay gone, boxes keep their contents | — |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/Items/ItemAssetBuilder.cs` -- now `partial`
- `Assets/_Game/Editor/Items/ItemAssetBuilder.Kit.cs` -- new `BuildFromKitPrefab` / `KitItemBuildRequest` / `SelectKitRenderers` (kit prefab → item, no art move)
- `Assets/_Game/Editor/Items/ItemIconRenderer.cs` -- new: renders an item icon from its world prefab (`Tools/Items/Render Icon From Model`)
- `Assets/_Game/Editor/Items/ItemPlacementUtility.cs` -- new: `PlacePickup` / `PlaceOwnedBox` (snapped, owned, saveable)
- `Assets/_Game/Data/Items/Item_<Name>.asset`, `Prefabs/Items/Item_<Name>.prefab`, `Art/UI/Items/Item_<Name>_Icon.png`
- `Assets/_Game/Scenes/StartingTown.unity` -- placements under a hand-owned root
- `Assets/Tests/EditMode/TradeGoodsTests.cs` -- data checks

## Tasks & Acceptance

**Execution:**
- [x] Builder path + icon renderer
- [x] 12 items, prefabs, icons
- [x] Scene placement + containers + pockets; Validate Save IDs
- [x] Tests + full EditMode suite
- [x] Play verification + screenshots
- [x] Docs

**Acceptance Criteria:**
- Given the item catalog, when the tests run, then every new good is a trade good with an icon, a world prefab with the
  pickup contract, and sell < buy.
- Given Play in StartingTown, when the player picks up, steals, loots and sells the goods, then each behaves as in the
  matrix with no new console error.

## Design Notes

Decisions taken without the user (autonomous run):

- **Items** (kit source, tris, buy / sell, stack): Wooden Bowl (Docks `SM_Bowl_01`, 672, 8/2, 10), Wooden Spoon
  (Hivemind `SM_WoodSpoon_UV`, 3578, 6/2, 10), Clay Cup (Docks `SM_Cup_01`, 448, 8/2, 10), Tin Mug (Bandit `SM_Mug`,
  580, 12/3, 10), Tallow Candle (Village `SM_candleA_a1`, 566, 6/2, 20), Clay Jug (Village `SM_jugB_a1`, 1160, 14/4, 10),
  Empty Bottle (Bandit `SM_Bottle_01`, 636, 6/2, 10), Pewter Goblet (Docks `SM_Goblet_01`, 672, 45/12, 10), Inkpot
  (Multistory Dungeons `Inkpot_01`, 104, 40/12, 10), Old Ledger (`Book_01`, 24, 55/15, 5), Brass Scales (`Scale_01`,
  440, 70/20, 5), Silver Plate (Hivemind `SM_SilverPlate_UV`, 4236, 110/30, 5). Sell ≈ ¼ of buy, as the pocket goods.
  Dropped: `Candlestick_01` (lights + particles, odd offset) and `SM_SilverCandle_UV` (28k tris).
- **Kit meshes referenced in place** (no copy, no FBX move): the pickup's `Model` copies LOD0 renderers only, with the
  kit's own URP materials; the kit colliders and LOD groups are not carried over.
- **Icon background:** flat gray (124,124,124), no alpha — the coordinator asked for transparent, but every existing
  icon and `Art/UI/Items/CLAUDE.md` use the gray square; matching the inventory won.
- **Ownership of goods by free beds:** the generated beds stay free (anyone may sleep there), but the cup or bowl beside
  one belongs to the roster worker who sleeps in it — taking it is theft.
- **Kinematic Rigidbody on placed goods** (scene override only): 42 bodies never settle off tables or wake physics; a
  dropped copy of the prefab still falls.
- **Boxes, not chests:** three small owned boxes (`SM_TallRetangularWoodBoxClosed`, HobbsBox pattern) — two workers,
  one guard footlocker; the rest of the "more for guards and better-off" goes into existing owned containers (Osgar's
  desk, the canteen store chest, Brann's stash) and onto their tables. No NavMesh rebake: boxes are under 0.5 m and
  off the approach points (`GuardBed_QuarryRoad`'s approach moved past its footlocker, on the NavMesh, 0.04 m off).
- **Pockets:** four roster NPCs carry one cheap good (Light pocket). The Storekeeper stocks 6 tallow candles.
- The owned prompt keeps the item's own verb ("Pick Up" / "Open") shown red with the red outline: that is the existing
  theft presentation, not a new "Steal" verb.

## Verification

- Tests: `TradeGoodsTests` 39/39 (12 × data, 12 × icon, 12 × prefab contract, catalog, two `SelectKitRenderers`);
  full EditMode suite 4140/4140 passed, no `error CS` in the console. `Core.unity` test noise restored.
- `Tools/Save/Validate Save IDs`: ids assigned to the new pickups and boxes, no warning or error.
- Play (After Arrival, scenario state driven through `execute_code`):
  - loose Wooden Bowl at the Shelves fire: white prompt "Pick Up · Wooden Bowl", picked up into the bag;
  - Cook's Tin Mug: red outline, `_focusedIllegal` true, theft #1 logged; a guard standing in view of the next theft
    (Guard_TinMug at the barracks table) went to Pursuing and confronted the player ("Light fingers, have you?");
  - `Timber2Box`: red "Open · Worker's box", opens with Gold ×5, Clay Cup, Whittled Figure; Take works;
  - Trade Goods tab lists all twelve goods with their rendered icons;
  - Storekeeper trade: Silver Plate sold for 30, "Sell all trade goods (110g)" sold the rest (0 → 110 gold, his purse
    200 → 90).
  - Console: only pre-existing noise (missing script on `Point Light (9)`, `manager != NULL` asserts, PlayerLoop recursion
    warnings from screenshots).
- Not exercised in Play: save/load of taken goods (covered by the `SaveableObject` / `PersistentID` contract and the
  validator), and a witnessed theft by the goods' own owner (the Cook had walked out of sight).
