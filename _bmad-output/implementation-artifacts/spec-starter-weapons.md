---
title: 'Starter weapons: club, butcher''s knife, hatchet'
type: 'feature'
created: '2026-12-25'
status: 'done'
baseline_commit: '6fc271d89f7d4f78fb1a097f19db443f92933704'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Prefabs/Items/Weapons/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Workers may only have primitive weapons (area-001 → Weapons, GDD), but none exist, and Keel sells a Flamberge and a bow to anyone. Fists (20 / 20 / 30) also out-hit the Short Iron Sword (22 / 22 / 22), so a first weapon would feel like a downgrade.

**Approach:** Add three starter weapons, each with its own way to get it, give the player's weapon combos the fists' ×1.5 last blow, and hold Keel's weapons back until the player joins the Company.

| Weapon | Got by | Moves | Damage | Stance | Knockdown |
|---|---|---|---|---|---|
| Wooden Club | Found: free, by the chopping block near the player's hut | Axe's 2-hit combo, Blunt | 8 | 35 | yes |
| Butcher's Knife | Stolen: Tob's kitchen table, owned by him | Sword's 3-hit combo, Slash | 9 | 15 | no |
| Hatchet | Earned: Gorm Holl gives it once Voss's notice is delivered | Axe's 2-hit combo, Slash | 10 | 35 | yes |

## Boundaries & Constraints

**Always:**
- Models are free: club and knife from a seeded Blender script with the camp's materials, hatchet from the kit's `SM_ToolHatchet_01a`. Icons are rendered from the models.
- The ×1.5 is a `CombatConfigSO` value and applies to the player's melee weapons only. Fists, kick, bow and every NPC keep their damage.
- Hobb gets a repeatable topic, "Can I get a weapon here?", until the player joins the Company: he states the rule and names the three sources plainly. Holl gets a one-time topic that gives the hatchet. Text only, no voice credits.
- Keel's Flamberge, Hunting Bow and arrows leave his starting stock and return, once, when the player is a Company member. Shields, armour, torch and the rest stay.
- Scene pickups carry a `SaveableObject`, so a taken weapon never comes back on load.
- The scenery axe in the chopping block beside the club goes: it looks takeable and isn't.

**Ask First:** any paid generation; changing another weapon's or NPC's numbers; moving hand-placed scene objects other than that axe.

**Never:** guards reacting to a worn or drawn weapon; Edric's sword, lesson or recipe; Voss's lines; gang or black market weapon sales; new attack clips; deleting `Assets/_Recovery`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Weapon last blow | STR 10, club, 2nd hit | (8 + 10) × 1.5 = 27 raw | N/A |
| Weapon other blow | STR 10, knife, 1st hit | 19 raw | N/A |
| Fists | STR 10, combo | 20 / 20 / 30, unchanged | N/A |
| Knife seen taken | Tob or a witness sees it | Normal theft reaction, knife can be claimed back | N/A |
| Tob dead | `KilledFact` set | Knife is a legal pickup | N/A |
| Hatchet topic | Notice not delivered / already given | Topic hidden | N/A |
| Joins Company | Member fact turns true | Flamberge, bow, arrows added once | Reload never adds them twice |
| Older save | Keel's saved stock still holds them | Kept as saved, not removed | Accepted, documented |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- `ComputeEffectiveDamage`: weapon branch has no finisher; `IsMaxCombo()` tells the last blow
- `Assets/_Game/Scripts/Combat/DamageMath.cs`, `ScriptableObjects/Config/CombatConfigSO.cs` -- pure damage rule, config value
- `Assets/_Game/Editor/WeaponCreatorWindow.cs` -- builds a weapon's assets, but only through its window; its world prefab lacks `InteractionHighlight`
- `Assets/_Game/Data/Items/Weapons/Archetypes/` -- axe archetype (Slash) to copy for a Blunt club family
- `Assets/_Game/Editor/Items/ItemIconRenderer.cs` -- free icon render
- `Assets/_Game/Editor/NPCs/{DialogueWriter,NpcShopEditor}.cs`, `Editor/QuestExplorer/QuestEditActions.cs` -- topics, stock, rewards
- `Assets/_Game/Scripts/World/FactStock.cs` -- stock on a fact (see `Cook_LockpickStock`); `Data/Facts/Factions/FactionMemberFact_Company`
- `StartingTown.unity` -- `PlayersZone/HomeYardDressing/WoodCorner` (8.9, 0.5, 39.9); kitchen table by (−16, 1, 18); `Storekeeper`

## Tasks & Acceptance

**Execution:**
- [x] `CombatConfigSO.cs`, `DamageMath.cs`, `PlayerCombat.cs` -- add `weaponFinisherDamageMultiplier` (1.5) through a pure method -- balance
- [x] `Editor/Items/WeaponAssetBuilder.cs`, `WeaponCreatorWindow.cs` -- move the asset building into a static builder the window calls, add `InteractionHighlight` -- buildable from code, pickups get their outline
- [x] `Art/Items/Weapons/Source~/build_starter_weapons.py` -- model club (~0.70 m) and butcher's knife (~0.45 m), grip at origin, blade +Y, edge +Z -- free models
- [x] `Data/Items/Weapons/`, `Prefabs/Items/Weapons/` -- `Archetype_OneHandedClub`, three weapons, prefabs, fitted hitboxes, icons, prices, catalog -- the items
- [x] `Data/NPCs/TentMate/`, `Data/NPCs/TimberBoss/` -- the two topics, memories, given-fact, reward -- acquisition
- [x] `StartingTown.unity` (and the home yard dressing tool, if it places the axe) -- two pickups, axe prop removed, Keel's stock, `FactStock` root -- acquisition and rule
- [x] `Assets/Tests/EditMode/StarterWeaponTests.cs`, `DamageMathTests.cs` -- matrix numbers, weapon wiring, topic gates, stock -- regressions
- [x] `balance.md`, `gdd.md`, area-001, `docs/IDEAS.md`, folder `CLAUDE.md` files -- record what shipped and what stays open -- docs match the game

**Acceptance Criteria:**
- Given a new game, when the player walks from the hut to the chopping block, then the club can be picked up, equipped, drawn and swung, and sits correctly in the hand and on the hip.
- Given a worker, when he opens Keel's store, then no weapon or arrow is for sale.
- Given a weapon was taken, when the game is saved and loaded, then it is in the inventory and not in the world.
- Given the Quest Explorer audit, when it runs, then it reports no new issue.

## Design Notes

Average raw damage per blow at STR 10: fists 23.3, club 22.5, knife 22.2, hatchet 25, short sword 25.7. Starters match fists and add reach, stagger and knockdown; the sword is the real upgrade. All three stay in balance.md's T0 band (5–10), and since the bonus is the player's only, guards hit no harder.

## Verification

**Commands:**
- Unity `run_tests` EditMode (split by group) -- expected: all pass, no `error CS` in the console
- `quest_report` target `audit` -- expected: no new issue

**Manual checks:**
- Play mode: take each weapon its own way, fight with it, save and load; look at each one drawn and sheathed.

## Spec Change Log

**2026-12-25, review (iteration 1, patches only):** Hobb's hatchet line sends the player to Voss first; a full sentence on what the guards
allow; hatchet models lose their static flags; the builder refuses a taken name and cleans up a failed build; wiring tests; the level 25
example in `balance.md`. Deferred: `FactStock` with a dead owner (`deferred-work.md`).

**Departures from the plan:** the club uses the sword's hip pose (the axe's put it through the body) and leans on the chopping block (lying
on the mud it was nearly invisible). An older save gets a second set of Keel's three weapons once the player is a Company member (accepted).

## Suggested Review Order

**Damage: the last blow**

- The one rule: × 1.5 on a weapon combo's last blow.
  [`DamageMath.cs:22`](../../Assets/_Game/Scripts/Combat/DamageMath.cs#L22)

- Only the player's melee weapons reach it; kick, bow and NPCs don't.
  [`PlayerCombat.cs:1576`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1576)

- The number to tune.
  [`CombatConfigSO.cs:54`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L54)

**Getting the weapons**

- Hobb names the three sources; the hatchet line is the longest.
  [`Text_TentMate_Weapon_4.asset:15`](../../Assets/_Game/Data/NPCs/TentMate/Dialogues/Weapon/Text_TentMate_Weapon_4.asset#L15)

- Closes for good once the player joins the Company.
  [`Mem_TentMate_Weapon.asset:16`](../../Assets/_Game/Data/NPCs/TentMate/Memories/Mem_TentMate_Weapon.asset#L16)

- Opens when Holl has his notice, closes once he gave one.
  [`Mem_TimberBoss_Hatchet.asset:15`](../../Assets/_Game/Data/NPCs/TimberBoss/Memories/Mem_TimberBoss_Hatchet.asset#L15)

- The hatchet itself, paid by the given fact.
  [`PlayerReward_TimberBoss_Hatchet.asset:23`](../../Assets/_Game/Data/Rewards/PlayerReward_TimberBoss_Hatchet.asset#L23)

- Club, stolen knife and Keel's held-back stock, as placed.
  [`STARTING_TOWN.md:829`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L829)

**Building weapons from code**

- Refuses a taken name, and removes what it wrote on failure.
  [`WeaponAssetBuilder.cs:59`](../../Assets/_Game/Editor/Items/WeaponAssetBuilder.cs#L59)

- The window now only collects the inputs.
  [`WeaponCreatorWindow.cs:218`](../../Assets/_Game/Editor/WeaponCreatorWindow.cs#L218)

- Clears the static flags art-pack models carry.
  [`WeaponModelUtility.cs:69`](../../Assets/_Game/Editor/WeaponModelUtility.cs#L69)

- Both script-built models, grip at the origin.
  [`build_starter_weapons.py:52`](../../Assets/_Game/Art/Items/Weapons/Source~/build_starter_weapons.py#L52)

**Tests and records**

- Numbers, wiring, topic gates, Keel's stock.
  [`StarterWeaponTests.cs:21`](../../Assets/Tests/EditMode/StarterWeaponTests.cs#L21)

- What the last blow does to every example.
  [`balance.md:14`](../balance.md#L14)
