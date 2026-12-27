# CLAUDE.md — Assets/_Game/Data/NPCs/RacketGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Guard Zoller — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Guard Zoller |
| **Nickname / Known As** | Zoller |
| **Profession** | Armed camp guard and extortionist (npc-007) |
| **Faction / Affiliation** | The Company |
| **Location** | Camp exits and the Company yard |
| **Age** | Mid-30s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral self-serving — a thief with a uniform |
| **Traits** | Lazy, friendly on the surface, greedy, petty |
| **Fears / Flaws** | Workers who aren't afraid of him |
| **Desires / Goals** | Personal enrichment at no risk |
| **Hobby** | Fishing. He really loves it and brags about catches nobody saw. Out there he's calm, and never brings up money himself |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Sells his threats like a shopkeeper |
| **Tone** | Mock-friendly, then flat |
| **Vocabulary** | Casual and slangy; calls workers "new meat"; talks about protection like a shopkeeper selling it |
| **Quirks** | Dresses extortion up as a favour; jokes at your expense and enjoys his own jokes; turns wheedling once he has been beaten |
| **Taboo Topics** | How much he skims |

**Sample line:**
> "Handled means you, new meat. I'd do it myself, but then what would you do all day?"

---

## Background

Zoller abuses his small authority: he skims food and coin and sells "protection" to new arrivals. The Warden and some guards know. It's pocket money: they
frown on it, but nobody has the time or the wish to confront him. He works
two exit tolls (spec-racket-guard-exit-toll): the quarry opening by the tally post 06–14 and the wilderness opening
(bridge head) 14–21; nights outside The Short Measure. The fee is 10 gold per gate, paid once. "Can't pay" works once across
both gates. Refusing or walking off means a brawl: if the player loses, Zoller robs them and that gate counts as paid. If Zoller
loses any fight to the player, he never collects again.

**Fishing:** every night from 21:00 to midnight he fishes alone at the cove on the lake shore
(`Wilds/FishingSpot`), then stands outside the tavern. His father taught him. Lines and routine: `docs/World/Quests/WhatHarlTook.md`.

---

## Dialogue Writing Rules (NPC-specific)

- Calls the player "new meat" until the player earns something better
- Every favor has a price; coin he hands over should feel like a loan

---

## Asset Reference

| Asset | Path |
|-------|------|
| Toll racket | `TollRacket_Harl.asset` (facts `WorldFact_Toll_*`, signals in `Dialogues/Toll/`); scene gates under `StartingTown/TollGates` |
| Toll dialogue | `Dialogues/Toll/` — **forced** topics (`Start_RacketGuard_Toll`, `_TollOtherGate`) opened by `TollGate`, not exposed by a memory (Quest Explorer may list them as unattributed — expected). `Memories/Toll/Mem_RacketGuard_TollCanDefer` gates the "can't pay" choice; `Mem_RacketGuard_TollBeaten` + `Dialogues/TollBeaten/` = his grudging line after losing |
| Free worker path | `Dialogues/Fishing/` and `FishingBeaten/` (his evening, neutral lines: he never brings up money there), `WatPurse/` and `WatPurse_Beaten/` (quest `WhatHarlTook`). He carries `Item_WatsPurse`: a pickpocket or a looter can take it, or `DialogueHandover` gives it when he gives in |
| Evening | Seat on the cove's log and a fire that burns only in those hours (`Quests/WhatHarlTook/FishingFire`), in place of his torch: `Scenes/STARTING_TOWN.md` → Free worker path |
