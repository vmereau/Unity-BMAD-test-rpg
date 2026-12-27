# CLAUDE.md — Assets/_Game/ScriptableObjects/Items

> Loaded when Claude accesses files in this folder. Covers the Item SO hierarchy, field tables, `Resolved*` rules, forged
> weapons and save IDs. Prefab requirements / drop: `Prefabs/Items/CLAUDE.md`; runtime systems: `Scripts/Inventory/CLAUDE.md`.
> **New generic item from a model folder:** `/items:create <folder> [Name]` (`Editor/Items/ItemAssetBuilder`) —
> creates `Data/Items/Item_<Name>.asset`, `Prefabs/Items/Item_<Name>.prefab`, `Art/Items/<Name>/` (FBX, maps,
> `M_<Name>.mat`) and the icon, then syncs `ItemCatalog`. Weapons use the Weapon Creator instead.
> **New generic item from a kit prop already in the project** (a pack prefab: cup, plate, book…):
> `ItemAssetBuilder.BuildFromKitPrefab(new KitItemBuildRequest {...})` (`ItemAssetBuilder.Kit.cs`) — copies the
> prop's LOD0 mesh renderers into the pickup's `Model` (kit mesh and materials referenced in place, no copy), optional
> `TargetSize` rescale, fitted `BoxCollider`, then `Tools/Items/Render Icon From Model` (`ItemIconRenderer`) for the
> icon. Used for the camp trade goods (spec-camp-trade-goods).

---

## Topic files

| File | Read when |
|------|-----------|
| `ADDING_ITEM_TYPES.md` | Adding a new `ItemSO` subclass (usable or equippable) |

Gold coins (`GoldItemSO`, `Item_Gold`): `Scripts/Inventory/CLAUDE.md` → Gold loot.

---

## Class Hierarchy

```
ItemSO                              (base — any item in the inventory)
├── UsableItemSO  (abstract)        (items that can be "used" from the context menu)
│   ├── SkillItemSO                 (teaches a SkillSO to the player on use)
│   ├── RecipeItemSO                (teaches a cooking RecipeSO on use — sets its RecipeFact)
│   └── PotionItemSO                (restores player health when used; stackable; optional first-meal permanent bonus)
└── EquipableItemSO  (abstract)     (items that can be equipped to a slot)
    ├── WeaponSO  (abstract)        (occupies the Weapon slot; references a WeaponArchetypeSO)
    │   ├── SwordSO                 (Weapons/SwordSO.cs — every melee weapon)
    │   └── BowSO                   (Weapons/BowSO.cs — ranged: ammoItem, projectilePrefab, speed, cooldown; see Scripts/Combat/BOW.md)
    ├── ArmorSO                     (Helmet/Armor/Necklace slots; a ring asset uses `slot = Ring1` and equips to Ring1 or Ring2 — `EquipmentRules`)
    ├── ShieldSO                    (occupies Offhand; blockStaminaCost, perfectBlockWindow, archetype + heldAdjustment / backPose — armor = `defense` per damage type)
    └── TorchSO                     (occupies Offhand; light source, no stats; heldPose / stowPose — see TorchSO below)
KeyItemSO                           (ItemSO: a key a Lockable names as its _keyItem — see KeyItemSO below)
MapItemSO                           (ItemSO: a map shown in the Map tab — see MapItemSO below)

WeaponArchetypeSO                   (weapon family preset — Weapons/WeaponArchetypeSO.cs)
  + WeaponPose (struct), WeaponSheathSocket (Hip/Back), WeaponHand (Right/Left), SignedAxis, WeaponGripMath (static) — all in Weapons/
```

All types live in namespace `Game.Inventory`.

**`WeaponSO` is abstract** — `ScriptableObject.CreateInstance<WeaponSO>()` will return null. Always instantiate a concrete subclass (e.g. `SwordSO`).

**New weapon family = new `WeaponArchetypeSO` asset** in `Data/Items/Weapons/Archetypes/` (drawn hand, grip poses, Hip/Back
sheath socket, animator override, default combo steps) — no code. Add a new `XxxSO : WeaponSO` class only when
the family needs new **fields**. `SwordSO` is kept (renaming would break asset `m_Script` refs) even though the
class name doesn't determine the family. See `Prefabs/Items/Weapons/CLAUDE.md` for the normalized mesh frame.

**Forged weapons (crafted bonus):** an inventory slot is `(ItemSO, Count)` and saves store `itemId`, so a copy can't carry
"was crafted". A crafted weapon is its **own asset** `Weapon_<Name>_Forged` with better stats, its `WeaponSO.baseWeapon` →
the standard `Weapon_<Name>` (bought / looted). Both keep the **same `itemName`** — `IsForged` → detail category
"Weapon · Forged" tells them apart, and the bonus is simply the higher Damage value (no extra comparison row). The
smithing recipe outputs the forged one. Both share the `_Visual`
prefab; each has its own `_World` variant (its `ItemPickup._item`). Example: `Weapon_ShortIronSword` (12) /
`Weapon_ShortIronSword_Forged` (16), `Prefabs/Items/Weapons/Swords/ShortIronSword/`.

**`WeaponSO` fields** (`WeaponSO.cs`): `archetype`, `damageBonus` (base damage; raw hit = it + the wielder's
`scalingStat`, 1:1), `scalingStat` (Strength for melee, Dexterity for bows), `baseWeapon` (forged → standard
counterpart), `comboSteps`, `animatorOverrideController`, `stanceDamage` (0 = archetype), `knockDown`
(`KnockDownOverride`: Archetype / Yes / No).

**Weapon-level overrides win over the archetype:**
- `ResolvedComboSteps` = `comboSteps` if > 0, else `archetype.defaultComboSteps` (min 1), else `WeaponSO.DEFAULT_COMBO_STEPS` (2).
- `ResolvedAnimatorOverride` = `animatorOverrideController` if set, else `archetype.animatorOverrideController`, else null (default controller).
- `ResolvedAttackStaminaMultiplier` = `archetype.attackStaminaMultiplier` (default 1), else 1 — archetype-only, no weapon override.
  `PlayerCombat` multiplies `CombatConfigSO.attackStaminaCost` by it for melee swings (bow shots keep the flat cost).
- `ResolveAttackStep(attackIndex, fallback)` = `archetype.attackSteps[attackIndex − 1]` (`AttackStep`: forward metres +
  start / duration seconds), else `fallback` (`CombatConfigSO.defaultAttackStep`) — archetype-only. Player swing step,
  see `Scripts/Combat/PLAYER_COMBO.md`.
- Always read the `Resolved*` properties in runtime code — never the raw fields.

`EquipableItemSO.offhandArmPose` (`OffhandArmPose`: `None` / `TorchHold` / `ShieldLowReady`, append-only ints, spec-sword-shield-take-combo):
the left-arm pose held while the item is in the Offhand slot (`LeftArm` Animator layer, idle and locomotion only, actions play the clips' arm —
`Scripts/Core/Animations/CLAUDE.md`). Both shields set `ShieldLowReady` (forearm level across the front, shield upright and facing forward, counted only while the shield is in the hand beside a weapon with its own stance, the sword); a new
shield must set it too. `Item_Torch` sets `TorchHold`.

`EquipableItemSO` defines `public abstract bool CanEquip()` — always `true` in current stories; future stories override for conditional equipping (stat gates, quest requirements). All equippability type-checks use `item is EquipableItemSO` — never `item is WeaponSO || item is ArmorSO`.

---

## ItemSO (base)

`Assets/_Game/ScriptableObjects/Items/ItemSO.cs`

| Field | Type | Purpose |
|---|---|---|
| `itemId` | `string` | Stable save ID — auto-generated, never edit. Clear it on a duplicated asset so it regenerates |
| `itemName` | `string` | Display name in UI |
| `description` | `string` | Shown in detail panel |
| `icon` | `Sprite` | Inventory slot + detail panel icon |
| `maxStacks` | `int` | Max units per inventory slot (default 1 = non-stackable) |
| `IsStackable` | `bool` (computed) | `true` when `maxStacks > 1`; drives stacking logic in `InventorySystem` |
| `worldItemPrefab` | `GameObject` | Prefab spawned when the item is dropped |
| `buyValue` | `int` | Price the player pays a trader (default 1) |
| `sellValue` | `int` | Price a trader pays the player (default 1) |
| `isCraftingMaterial` | `bool` | Smithing material (`Item_IronIngot`): the only items an anvil's grid lists. Detail category **Crafting Material** (after the ingredient rule) |
| `isQuestItem` | `bool` | Quest item: detail category **Quest Item** (wins over every other rule), Misc filter tab. It can't be sold (`NPCTradeUI.SellItem`), dropped (`InventoryUI.DropItem`), put into a container (`ContainerUI.PutItem`) or bound to the action bar (`ActionBarSystem.Assign`); the matching buttons are hidden. It only leaves the player through a dialogue choice's `requiredItem`. One rule: `ItemSO.CanPlayerPart`. Example: `Data/Items/Quest/Item_Notice_*` (Warden's errand), `sellValue` 0, no world prefab |
| `isTradeGood` | `bool` | Trade good (was `isTrinket`, `FormerlySerializedAs`; spec-inventory-context-menu): no use of its own, carried to be sold — junk or valuable loot (`Item_ClayPipe`, `Item_BoneComb`, `Item_TinWhistle`, `Item_BoneDice`, `Item_WhittledFigure`: pickpocket loot on the StartingTown workers; the Darkness Spider head and leg; the Wolf Pelt; the twelve camp goods of spec-camp-trade-goods, built from kit props — cheap: `Item_WoodenBowl`, `WoodenSpoon`, `ClayCup`, `TinMug`, `TallowCandle`, `ClayJug`, `EmptyBottle` (buy 6–14); valuable: `Item_PewterGoblet`, `Inkpot`, `OldLedger`, `BrassScales`, `SilverPlate` (buy 40–110); sell ≈ ¼ of buy, placed in StartingTown under `Camp/TradeGoods`). Detail category **Trade Good** (after the ingredient / material rules, before the class rules), **Trade Goods** filter type (before Misc), sold at once by the trade screen's Sell all trade goods. `OnValidate` warns when combined with a quest / ingredient / material flag or a usable / equipable class |
| `document` | `DocumentSO` | What the player reads when they open the item; any item type can have one (`IsReadable`). See Documents below |
| `isIngredient` | `bool` | Accepted by the cooking Experiment slots and the only items the cooking grid lists (`Scripts/Crafting/CLAUDE.md`). A flag, not a subclass: any item type (raw food `PotionItemSO`, future non-edible ingredients) can be one. Its detail category is **Ingredient**, whatever the class. Never set it on a cooked meal |

Create via **Assets → Create → Items → Item**.

Keep `description` as flavour text; numeric effects are shown by the detail panel's stat rows (`ItemDetailFormatter`) — add a row there when a new item type gains a numeric field.

---

## Documents (`DocumentSO`) — spec-readable-documents

`Data/Items/Documents/Document_<Name>.asset` (**Items → Document**): `_look` (Sheet / Book / Slate), `_hand` (who wrote it: Neat, Rough, Warden, Clerk, Chalk), `_heading`, `_pages` (one entry starts one page;
a long one runs on by itself), `_signature`. Shown by the reading window (`Scripts/UI/Inventory/CLAUDE.md` → Reading window).

- Every document is opened by an item and every recipe has one (`DocumentTextTests`), so a new `RecipeItemSO` needs its page.
- A page must agree with the item's `description` and with what NPCs say about it (Rocco's tally, the Warden's notices), and only uses the glyphs of
  its hand's font (ASCII, curly quotes, dashes).
- **Table:** `Bread | 5 |` is a row (first cell left, the others in columns of 22 % against the right edge, whole numbers lined up), a line `---` rules under
  the row above. Keep cells after the first to four letters or three digits, and a first cell to about ten letters: they must still fit at 200 % text (tested).
- **Say it plainly.** A letter states who, what, how much, by when and what happens otherwise. No riddles, no aphorisms, Brossard included: he orders in
  whole sentences and in the ledger's words (count, cost, debt).

---

## MapItemSO (concrete) — spec-map-tab

`Assets/_Game/ScriptableObjects/Items/MapItemSO.cs`, menu **Items → Map**. One field, `_mapArt` (`Sprite`, `MapArt`):
the drawn map the Map tab (M) frames on parchment. A plain item otherwise (bought, sold, dropped, stored); detail
category **Map**, Misc filter. Carrying one enables the Map tab (`Scripts/UI/Map/CLAUDE.md`). Asset:
`Data/Items/Item_MapOfTheValley.asset` (placeholder art from `Tools/UI/build_map_art.py`).

---

## UsableItemSO (abstract)

`Assets/_Game/ScriptableObjects/Items/UsableItemSO.cs`

Adds to `ItemSO`:

| Field | Type | Purpose |
|---|---|---|
| `consumable` | `bool` | If true, item is removed from inventory after a successful use |

Implementors must override:
```csharp
public abstract bool OnUse(GameObject user);
// Returns true  → use succeeded (consumable items are then removed)
// Returns false → use rejected (item stays in inventory)
```

The `user` parameter is the **player GameObject** — use `GetComponent<T>()` on it to access player systems.

---

## PotionItemSO (concrete)

`Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs`

Adds to `UsableItemSO`:

| Field | Type | Purpose |
|---|---|---|
| `_kind` / `Kind` | `ConsumableKind` | `Potion` (default), `Meal` (cooked food) or `Drink` (spec-item-beer: `Item_Beer`) — the detail category. Raw food stays `Potion` but is `isIngredient`, so it shows "Ingredient". A Drink is category "Drink", filter tab **Meals**, drunk with the potion clip, never an NPC combat heal (`IsCombatHeal`: kind Potion only). `OnValidate` warns on `Meal` / `Drink` + `isIngredient` |
| `_healAmount` | `float` | HP restored on use (default 30) |
| `_readyToEat` / `IsReadyToEat` | `bool` | Eaten as is (`Item_Apple`, `Item_Bread`): matches `GiveItemCategory.ReadyFood`, the food a dialogue Give choice accepts. Leave off raw fish, mushrooms, herbs and meals (`OnValidate` warns on Meal + readyToEat). Category rules: `GiveItemCategory.cs` (`GiveItemRules.Matches` / `Label`, `GiveItemRulesTests`) |
| `HealAmount` (property) | `float` | Public read accessor |

**Drink (spec-potion-drink-animation):** kind `Potion` or `Drink` **and not `isIngredient`** (`IsDrunk` — raw food is kind Potion too) used by an `IPotionDrinker` (the player's
`PlayerPotionDrinker`) → `TryBeginDrink` (true = started, the caller consumes the item now; the heal lands at the sip via
`ApplyHeal(GameObject)`). NPCs heal through `ApplyHeal(EntityHealth)` (instant full amount, no meal bonus). Meals / raw food
(and a user without a drinker) keep the path below.

`ApplyHeal` (and `OnUse` without a drinker) heals `_healAmount`: **instantly** (potions, `Item_HealingPlant`) or, when `_overTimeEffect` + `_durationMinutes`
(game minutes) are both set (food), **over time** through the player's `StatusEffectHost` (`SE_WellFed`, see
`Scripts/StatusEffects/CLAUDE.md`). No host / clock → instant heal + warning. Returns false (and keeps the item) if
`PlayerHealth` is missing or the player is dead. The detail row reads "+8 over 20 min".

**First-meal bonus** (food only): `_permanentBonuses` (`List<MealBonus>` — `MealBonusStat` MaxHealth / Strength /
Dexterity / Endurance / Intelligence + `amount`, ≤ 0 ignored) and `_onMealBonusGained` (`OnMealBonusGained` toast,
"Permanent bonus: +5 Max HP"). The first eat (after the heal) applies each bonus — MaxHealth →
`PlayerHealth.AddMaxHealthBonus` (max **and** current), stats → `PlayerStats.UpgradeStat` — then
`WorldStateManager.ClaimMealBonus(item)`; later eats only heal. No Core → heal only, nothing claimed. Text:
`MealBonusText.Format` (`MealBonus.cs`), shared by the toast and the detail "First meal" row (grayed "(gained)" once
claimed). Example: `Item_AppleMushroomSandwich` +5 Max HP. Quests read the first eat through a `MealEatenFact` (only for
a food with a bonus — `Data/Facts/CLAUDE.md`).

Create via **Assets → Create → Items → Potion Item**.

---

## SkillItemSO (concrete)

`Assets/_Game/ScriptableObjects/Items/SkillItemSO.cs`

Adds to `UsableItemSO`:

| Field | Type | Purpose |
|---|---|---|
| `_skill` | `SkillSO` | The skill taught on use |
| `Skill` (property) | `SkillSO` | Public read accessor (used by `ItemDetailPanelUI`) |

`OnUse` calls `PlayerSkills.LearnSkill(_skill)`. Returns false (and keeps the item) if the skill is already learned or `PlayerSkills` is missing.

Create via **Assets → Create → Items → Skill Item**.

---

## RecipeItemSO (concrete)

`Assets/_Game/ScriptableObjects/Items/RecipeItemSO.cs` — fields `_recipe` (`RecipeSO`, needs `output` + `knownFact`),
`_onRecipeLearned` (`OnRecipeLearned` toast channel). `OnUse` → `WorldStateManager.SetRecipeKnown`; returns false when
the recipe is already known, misconfigured, or Core isn't loaded. Assets: `Data/Items/Item_Recipe_<Output>.asset`,
consumable. Create via **Assets → Create → Items → Recipe Item**. Details: `Scripts/Crafting/CLAUDE.md`.

---

## ShieldSO (concrete) — spec-shield-offhand-blocking

`Assets/_Game/ScriptableObjects/Items/ShieldSO.cs`, menu **Items → Shield**. Data: `Data/Items/Shields/Shield_<Name>.asset`;
prefabs `Prefabs/Items/Shields/<Name>/` (`_World` / `_Visual` hierarchy, `Mesh` normalisation: `Prefabs/Items/CLAUDE.md` → Shield prefabs).

| Field | Purpose |
|---|---|
| `defense` (inherited, `DamageDefense` slash / blunt / pierce) | Armor per damage type — player `Defense`, NPC armor (offhand only) |
| `blockStaminaCost` | Player stamina per absorbed hit (and the minimum to raise the block) |
| `perfectBlockWindow` | Player perfect-block window (s) |
| `archetype` | `ShieldArchetypeSO` (`Data/Items/Shields/Archetypes/`): the shield's category, see below. Empty = hand socket, posed by the adjustment alone |
| `heldAdjustment` | This shield's own offset on top of the category pose, in the shield's axes (x right, y up, z out of the face): kite (0, −0.24, 0.03), round (0, 0, 0.03) |
| `backPose` | `Sheathed` pose on `BackWeaponSocket` (tuned offsets: `Prefabs/Items/CLAUDE.md` → Shield prefabs) |

**Shield categories (`ShieldArchetypeSO`, spec-shield-grip-categories):** `Strapped` (kite: the forearm lies in the pad) and
`CentreGrip` (round: handle near the hand). Both have `mount` = Forearm for now. A new shield picks a category and sets `heldAdjustment`,
which counts on the category's own mount only: a forearm shield that ends up in the hand socket takes `handPose` as it is.
- `heldPose` = pose in `mixamorig:LeftForeArm` space (+Y runs to the hand), solved in Play so the shield faces front and upright in the
  sword's block. **It depends on the block clip**: changing the sword override's `Block Idle` means solving it again, then `ShieldLowReady`.
- `handPose` = the old pose in the hand socket, used on a rig without a forearm bone and with a weapon without `fullBodyCombatLocomotion` (the axe): its square stance and
  `Block Idle` fit that pose, and the forearm mount would turn the shield 57° outward there. `EquipmentVisuals.ResolveShieldMount` decides.
- A shield really held by its centre handle needs its own block arm pose: in the block clip the fist's grip line runs front to back.

Detail panel: category "Shield", rows Block Stamina / Perfect Block, then Slash / Blunt / Pierce Defense. Shields: `Shield_RoundWoodShield`
(+3, 20, 0.35 s, 40 g) and `Shield_KiteWoodShield` (+6, 12, 0.2 s, 60 g); both sold by the Storekeeper.

---

## TorchSO (concrete) — spec-torch-offhand-item

`Assets/_Game/ScriptableObjects/Items/TorchSO.cs`, menu **Items → Torch**. Data: `Data/Items/Item_Torch.asset` (5 g / 1 g,
`offhandArmPose = TorchHold`, no stats, never used up); prefabs `Prefabs/Items/Torch/` (`Prefabs/Items/CLAUDE.md` → Torch).

| Field | Purpose |
|---|---|
| `heldPose` | `Drawn` pose in `LeftWeaponSocket`: shaft halfway between the Torch Hold fist's axis and upright-forward (the fist axis alone leans the flame back over the head) |
| `stowPose` | `Sheathed` pose on the hip socket (back-left of the belt, head up and back). **Unused today:** the stowed torch is hidden |

Equips to Offhand like a shield and replaces one; unlike a shield it **stays equipped next to a two-hander or bow**
(`EquipmentRules.CoexistsWithTwoHands`) and is stowed while one is drawn. Detail category "Torch", no stat rows, filter Misc.
Built with `ItemAssetBuilder` (base `ItemSO`), then turned into a `TorchSO` by swapping the asset's `m_Script` GUID — keeps
`itemId` and every reference.

---

## KeyItemSO (concrete) — spec-smuggling-route-locks-and-keys

`Assets/_Game/ScriptableObjects/Items/KeyItemSO.cs`, menu **Items → Key**, no fields of its own. Every key is one
(`KeyItemTests` fails on a `Key_*` / `Item_Key_*` asset that isn't). A `Lockable` whose `_keyItem` the player holds
opens with nothing consumed and no skill (`Scripts/World/CLAUDE.md` → Locks).

- **Never parted with:** `ItemSO.CanPlayerPart` is false for it, like a quest item (no drop, sale, container put or
  action-bar binding; the buttons hide). Detail category **Key** (after the quest-item rule), filter tab **Misc**.
- **Worth nothing:** `OnValidate` forces `buyValue` / `sellValue` to 0. Leave `isQuestItem` off: the category would
  read "Quest Item".
- Copies of one key stack (`maxStacks` 5 on every key: some have several sources). No world prefab needed (it can't be
  dropped).
- **One exception to "never parted with":** a key taken from an owned container is stolen goods, and a guard's
  confiscation (`InventorySystem.HandleStolenGoodsRequested`) takes it back without asking `CanPlayerPart`.
- Keys: `Data/Items/Quest/Item_Key_QuarrySouthDoor` (converted by an `m_Script` swap, `itemId` kept),
  `Key_WarehouseCellar`, `Key_GangTunnel`, `Key_GangBasement` (each has its own icon, `Art/UI/Items/Item_Key_*_Icon`).
- Other quest items in `Data/Items/Quest/`: the notices (one shared icon, `Item_CompanyNotice_Icon`), `Item_BrannsTally`,
  `Item_DockTally`, `Item_LadingSlips` (`CompanyPaper`: stolen from `OsgarsDesk`, handed to Rocco), `Item_AldricsNote`
  ("Folded Note", `StrangeNote`: taken from Aldo's store chest, never handed in). A new quest item
  gets its own icon, never a borrowed one (the recipe parchment is for `Item_Recipe_*`). Quest items can't go into a container,
  so goods a quest has the player stow must be normal items: `Item_GangBundle` ("Oilcloth Bundle", `GangNightRun`,
  not a quest item, values 0, no world prefab so it can't be dropped; it sits in `Data/Items/Quest/` with them).

---

## Save IDs — `itemId` + `ItemCatalog`

- `ItemSO.itemId` is the stable save ID (GUID, auto-filled in `OnValidate`) — **never edit it**. Subclasses that
  need `OnValidate` must `override` and call `base.OnValidate()`.
- `Data/Items/ItemCatalog.asset` (`ItemCatalogSO`, `FindById`) lists every item; `Editor/Save/ItemCatalogAutoSync`
  keeps it in sync on item import / move / delete (or `Tools/Save/Sync Item Catalog`). A duplicated item asset keeps
  the original's `itemId` → the sync logs an error naming both paths: clear the copy's `itemId` so it regenerates.

---

## Code Review Checklist — Items

| Severity | Pattern |
|---|---|
| HIGH | New `UsableItemSO` subclass returns `true` from `OnUse` when the use actually failed — item will be consumed incorrectly |
| HIGH | `worldItemPrefab` left unassigned on a droppable item — `InventoryUI.DropItem` refuses the drop (`GameLog.Warn`, item kept) |
| MEDIUM | New item type with numeric fields but no category/stat rows in `ItemDetailFormatter` (+ `ItemDetailFormatterTests`) — detail panel shows only the generic rows. `ItemDetailPanelUI` has no per-type code; never add cases there |
| MEDIUM | `OnUse` calls `GetComponent` on `user` without a null guard — logs no error if component is missing |
| MEDIUM | New stackable item type (`maxStacks > 1`) without verifying `worldItemPrefab` has `ItemPickup` + `Rigidbody` — dropped items must be re-pickable |
