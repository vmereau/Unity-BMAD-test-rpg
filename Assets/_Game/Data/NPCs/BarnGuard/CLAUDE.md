# CLAUDE.md — Assets/_Game/Data/NPCs/BarnGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Otto Vogel — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Otto Vogel |
| **Nickname / Known As** | Vogel |
| **Profession** | Garrison guard, fields gate post; keeps the second key to the tithe barn for the fort's ration draws |
| **Faction / Affiliation** | The Company (`Faction_Company`); secretly sells barn grain to the gang through Rocco (npc-003) |
| **Location** | Fields gate by day, barracks bunk at night, tithe barn door 00–03 |
| **Age** | Mid-30s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Corrupt but not cruel; practical |
| **Traits** | Charming, easy, reasonable, self-justifying, unhurried |
| **Fears / Flaws** | Being called a thief; believes everything is a fair arrangement if framed right |
| **Desires / Goals** | Keep his side income quiet, keep his post, stay friends with everyone who matters |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Calls everything a fair arrangement |
| **Tone** | Friendly and reasonable, a salesman's ease |
| **Vocabulary** | Company and guard words (gate, post, draws, the fort), trade words (arrangement, cut, fair) |
| **Quirks** | Reframes everything as a fair arrangement; calls the player "friend"; answers a threat with a smile |
| **Taboo Topics** | Being called a thief (he moves grain, he doesn't steal it) |

**Sample line:**
> "Fields gate. Workers out at dawn, in at dusk, and nobody in between who hasn't got a reason. Have you got one? Good. Then we're friends."

---

## Background

Vogel has stood the fields gate for two seasons and holds the fort's second key to the tithe barn. He sells
three sacks a week to the gang's black market through Rocco, carefully enough that Tellier's count is only ever a little
short. He thinks of it as a tax on a Company that taxes everyone.

## Dialogue Writing Rules (NPC-specific)

- Never sounds guilty or threatened in the moment. When refused he threatens calmly, as a friendly warning ("nobody's
  going to believe you", "the men who buy that grain remember faces"), never angrily.
- Never calls himself a thief and never says "steal" about himself.

---

## Quest Role — TitheBarnShortfall (`docs/World/Quests/TitheBarnShortfall.md`)

The thief. Caught at the barn door 00–03 (`WorldFact_TitheBarn_ThiefCaught`), he offers a deal (40 gold, name Pim) or
is refused. Removed 12 h after Tellier hears his name (`ElapsedFact_FarmReeve_Shortfall_ReportedGuard_12h`, scene
`FactRemovedObject` wrapper). His death fails the quest (`KilledFact_BarnGuard`).

Topics: `NightPatrol` (00–03 via `HourWindowFact_Night_00_03`, until caught: "walking the fields for the fort, back to the camp"), `NightTalk` (by day, quest started + `WorldFact_TitheBarn_VennSeenAtNight`: shushes the player, meet me at the barn door after midnight; replaces `BarnTalk`), `Greeting` (by day, until caught), `BarnTalk` (quest started, until caught: blames the workers, brush-off), `Caught` (deal / refuse; refuse = calm threat, dialogue only; the deal names Pim, so "What's it worth to you?" needs `Mem_BarnGuard_GatePimAlive`), `AfterRefused`, `AfterDeal`, `AfterReported`.

---

## Quest Role — WolvesAtTheFarm (`docs/World/Quests/WolvesAtTheFarm.md`)

`Wolves`: one brush-off while the quest runs (the wolves are on the other side of the fence). Hidden 00–03, and once he is
caught or reported.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `TitheBarnShortfall/BarnGuard_Removal/BarnGuard` (NPC_base Variant instance; wrapper has the `FactRemovedObject`). Routine: 06–21 Stand `Spot_BarnGuard_Gate`, 00–03 Stand `Spot_BarnGuard_BarnDoor` (label `Barn`), 21–00 / 03–06 Sleep `TitheBarnShortfall/BarnGuardBed` (pallet on barracks `Bunk_0`). Barn trigger: `TitheBarnShortfall/BarnDoorTrigger` (hours 0–3, NearSpot r 3) |
