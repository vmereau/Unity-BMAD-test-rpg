# NPC 023 — Basile Perrin (Warehouse Manager)

> id: npc-023
> type: npc
> name: Basile Perrin
> status: draft
> location: area-001 — dock warehouse: tally desk (06–21), ramp top at the dock end (10–11, 16–17), sleeps in the tally room (21–06)
> faction: faction-001 (the Company, `Faction_Company`)
> role: quest-giver (Company trust quests), keeper of the warehouse keys
> personality: honest, tired, precise
> unity-asset: Assets/_Game/Data/NPCs/WarehouseManager/
> quests-given: ManagersBottle, WarehouseInventory
> quests-involved: ManagersBottle, WarehouseInventory, WarehouseCellar (lends the cellar key), SmugglersTunnel (deferred step "A friend in the warehouse")
> events: (TBD)
> knows-of: the warehouse counts and every cargo that leaves on the barges; Aldo owes him for a crate of salt; nothing of the smuggling

---

## Identity

Basile has kept the Company's books for most of his working life and came out to the camp to keep the warehouse's.
Somewhere between the barges and the long nights in the tally room the beer stopped being a habit and became the thing
that steadies his pen. He is still honest, still exact once his hands are still, and he would rather die than sign for
a short count. He has no idea the cellar under his own desk feeds a smugglers' tunnel.

---

## Role in Area

Keeps the warehouse counts at the tally desk from 06 to 21 and signs for the cargo that leaves on the barges; twice a
day (10–11, 16–17) he stands at the dock end of the ramp top watching the quay. Sleeps in the tally room, in his own
bed along its south wall (co-owner of `RA_Warehouse`, restricted 21–06: a trespasser who wakes him at night gets a trespass response; by day the warehouse is open). For the
player he is the way into the Company's trust: a beer for his shakes (`ManagersBottle`), then a cargo to check against
his list (`WarehouseInventory`). A player who counted straight gets the cellar key when Brossard sends him
(`WarehouseCellar`); one who stole from the crates loses him for good.

---

## Personality

**Tone:** Polite, quiet, tired; dry about himself, exact about everything else
**Vocabulary:** A clerk's: counts, columns, books, signing, owing
**Quirks:** Talks in numbers and lists; keeps a ledger of favours ("I owe you, and I write down what I owe"); always counts after others; asks for discretion ("Quietly, mind")
**Taboo topics:** His drinking (he calls it "the morning", "my hands"); the Warden finding out
**Sample line:** "A hand? Look at mine, they won't stop shaking. There are forty-one sacks of meal here, and I've written forty-four, then thirty-one. It's like this every morning."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| npc-006 Warden Brossard | His superior; Basile fears the office "looking down on the yard". Brossard thinks him "a drinker, but an honest one" |
| npc-011 Aldo Serra (Cook) | Sells him beer on the quiet; owes him for a crate of salt he never paid for |
| npc-012 Warehouse Guard | Guards his warehouse; Basile tells him when the player is "with me" |

---

## State Changes

| Condition | Change |
|-----------|--------|
| `DialogueFact_WarehouseManager_Bottle_Given` | His count adds up again; he owes the player (`ManagersBottle` done) |
| `QuestFact_ManagersBottle_Completed` | Inventory topic opens |
| `DialogueFact_WarehouseManager_Inventory_Clean` | Trusts the player's count (`WarehouseInventory` done) |
| `_Inventory_LiedAll` / `_LiedMissing` | Takes the lie for now (quest completed at 75 XP), but trust path closed for good: no cellar key |
| `DialogueFact_Warden_Cellar_Asked` + `DialogueFact_WarehouseManager_Inventory_Clean` | Lends `Key_WarehouseCellar` |
| `DialogueFact_Warden_Cellar_Asked` without `_Inventory_Clean` | Says the cellar is locked and that he doesn't lend the key to a man he doesn't know |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Help | Always (until accepted) | His shaking hands; asks for a beer from the canteen, quietly |
| Bottle | `_Bottle_Accepted` | Hand in the beer, or get five coin for it |
| Inventory | `QuestFact_ManagersBottle_Completed` | Four crates, one list: check them before he signs |
| InventoryReport | `_Inventory_Accepted` | Report the count; a take makes every report a lie |
| Cellar | Brossard asked + honest inventory report (`_Inventory_Clean`) | Lends the cellar key |

Lines are in `docs/World/Quests/ManagersBottle.md`, `WarehouseInventory.md`, `WarehouseCellar.md`.

---

## Open Threads

- Dialogue scripts not yet built (`/quests:implement ManagersBottle` etc.)
- Head / skin tone not assigned
