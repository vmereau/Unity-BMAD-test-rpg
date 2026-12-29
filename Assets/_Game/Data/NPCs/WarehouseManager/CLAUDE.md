# CLAUDE.md — Assets/_Game/Data/NPCs/WarehouseManager

> Loaded when Claude accesses this NPC's data. Character sheet for Basile Perrin — read it before writing any dialogue, memory or behaviour for this NPC.
>
> Giver of the Company trust quests (`docs/World/Quests/ManagersBottle.md` → `WarehouseInventory.md`, then the key in
> `WarehouseCellar.md`), npc-023. Placed in StartingTown (spec-place-warehouse-manager).

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Basile Perrin |
| **Nickname / Known As** | Basile; "the clerk", "the warehouse clerk" (Brossard: "a drinker, but an honest one") |
| **Profession** | The Company's warehouse clerk: keeps the counts, signs for the cargo that leaves on the barges, holds the warehouse keys (tally room, cellar) |
| **Faction / Affiliation** | The Company (`Faction_Company`; co-owner of `RA_Warehouse`, restricted 21–06) |
| **Location** | Dock warehouse: the tally desk 06–21, the dock end of the warehouse ramp's top 10–11 and 16–17 (watching the quay), sleeps in the tally room 21–06 |
| **Age** | Early 50s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), single hits only (a weak clerk) — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Honest and law-abiding; a decent man with one weakness he hides |
| **Traits** | Honest, tired, precise, polite, ashamed |
| **Fears / Flaws** | Drinks: his hands shake by mid-morning until the first beer, and his counts stop adding up. Afraid the Warden hears of it. Precise with numbers, vague with himself. Not in on the smuggling and doesn't suspect it |
| **Desires / Goals** | A count he can sign without a drink first; to keep his post; someone with a straight eye he can trust |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Counts and lists everything |
| **Tone** | Polite, quiet, tired; dry about himself, exact about everything else |
| **Vocabulary** | A clerk's: counts, columns, books, signing, owing ("that's two in my book", "I sign for every one of them") |
| **Quirks** | Talks in numbers and lists ("Salt pork, six. Bread, eight."); keeps a ledger of favours ("I owe you, and I write down what I owe"); always counts after others; asks for discretion ("Quietly, mind") |
| **Taboo Topics** | His drinking (he calls it "the morning", "my hands", never "drink"); the Warden finding out |

**Sample line:**
> "A hand? Look at mine, they won't stop shaking. There are forty-one sacks of meal here, and I've written forty-four, then thirty-one. It's like this every morning."

---

## Background

Basile has kept the Company's books for most of his working life and came out to the camp to keep the warehouse's.
Somewhere between the barges and the long nights in the tally room the beer stopped being a habit and became the
thing that steadies his pen. He is still honest, still exact once his hands are still, and he would rather die than
sign for a short count. He has no idea the cellar under his own desk feeds a smugglers' tunnel.

## Dialogue Writing Rules (NPC-specific)

- Ground his lines in numbers: a count, a list, a column, what is owed. Concrete figures over adjectives
- Never names his drinking: "the morning", "the shakes", "my hands", "I don't always trust my own eyes"
- Polite and quiet even when hurt or lied to; when he doubts the player he takes the word politely and says he'll count it himself ("I'll take your word on this one, for now."), and simply never trusts them with anything again: once he has counted for himself, he says plainly that he knows and what he won't give them (`Dialogues/CellarRefusedLiar/`). Never loud
- He knows nothing of the smuggling: never let him hint at it. Surprise or worry about what isn't "on my books" is the most he gets

---

## Asset Reference

| Asset | Path |
|-------|------|
| Stats / equipment | `NPC_WarehouseManager`: level 4, armour 0, 70 HP, 8 damage, no `_startingEquipment` (a clerk: no armour, no weapon) |
| Quest role | `ManagersBottle` (giver: Help, Bottle, gate GateNoMoney; Help's "I've got one on me.", shown only while holding `Item_Beer`, hands it in on the spot: `Bottle_Accepted` + `Bottle_Given` via `extraFacts`), `WarehouseInventory` (giver: Inventory, InventoryReport, gates GateCountedClean / GateCountedTaken; owns the four cargo crates), `WarehouseCellar` (lends `Key_WarehouseCellar` only after the honest inventory report, `DialogueFact_WarehouseManager_Inventory_Clean`; a lie completes WarehouseInventory at 75 XP instead of 150 but never earns the key: until then CellarRefused names what would earn it, and from two game hours after a lie, `CountFact_WarehouseManager_LieFound_1`, CellarRefusedLiar replaces it). Pointer to Brossard's Company audience: one-shot "How are the books, Basile?" (`Dialogues/AudiencePointer/`, same gate as the audience, closed by its own fact, `DialogueFact_Warden_Audience_Heard` or `QuestFact_CompanyAudience_Failed`; worded for both the honest and the lying inventory report). Memories `Mem_WarehouseManager_*`, facts `DialogueFact_WarehouseManager_*` (see the specs) |
| Scene | StartingTown root `WarehouseManager` (`NPC_base Variant` + `NpcRoutine`): `Ramp` 10–11 / 16–17 `Spot_WarehouseManager_Ramp` (landing's dock end, facing the quay), `Desk` 06–21 `Spot_WarehouseManager_Desk` (tally room), `Sleep` 21–06 in `CompanyTrust/WarehouseManagerBed` (tally room, owned, "Basile's bed"). Co-owner of `RA_Warehouse` with the Warehouse Guard (restricted 21–06 only, so the player reaches his desk by day). Details: `Scenes/STARTING_TOWN.md` → Company trust |
| KilledFact | `Data/Enemies/StartingTown/Generic/KilledFact_WarehouseManager`, on both the scene `PersistentID` and `NPC_WarehouseManager._killedFact` |
