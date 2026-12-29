# CLAUDE.md — Assets/_Game/Data/NPCs/FarmReeve

> Loaded when Claude accesses this NPC's data. Character sheet for Reeve Tellier — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Reeve Tellier |
| **Nickname / Known As** | Reeve Tellier (`entityName`), Tellier |
| **Profession** | Farm manager: the Company's reeve of the farm and its tithe barn |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Outside the east door of the manager's house, all day |
| **Age** | Late 50s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | TBD |
| **Traits** | Fussy, precise, suspicious |
| **Fears / Flaws** | Being blamed for the missing grain; happier with a tally stick than a person |
| **Desires / Goals** | Find whoever is skimming the tithe barn |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Fussiness: counts, corrects, writes it down |
| **Tone** | Prim, fussy and suspicious |
| **Vocabulary** | Tallies, sacks, tithe, strips; every number exact |
| **Quirks** | Corrects small things; counts out loud; treats every newcomer as a suspect in the barn shortfall |
| **Taboo Topics** | The idea that the shortfall is his own fault |

**Sample line:**
> "I write it all down, every sack, every strip and every pair of hands. Forty-one sacks in on Tuesday and forty in the barn, so you'll understand why I count twice."

---

## Background

Tellier is a bookkeeper at heart. Every week he counts the tithe barn, and every week it is short. Not by much, just enough
that someone is being careful. He is determined to find them, and anyone new is a suspect. He answers to Warden Brossard and
is the way into the farm's work and the barn.

## Dialogue Writing Rules (NPC-specific)

- TBD

---

## Quest Role — TitheBarnShortfall

The barn-theft quest `TitheBarnShortfall` (`Data/Quests/TitheBarnShortfall/`) starts with him. Topics:

- `Dialogues/Shortfall/` — quest start; the sighting choice, gated on `Mem_FarmReeve_GateSeenVenn`, starts the quest
  (sets `Accepted`) and gives the "real proof" warning; `Choice_FarmReeve_Shortfall_Venn` then sets `NeedProof` and ends
  on `Text_FarmReeve_Shortfall_VennAccept`. "I found this in Rocco's stash." (shown only while holding `Item_BrannsTally`)
  hands it in on the spot: `Accepted` + `ReportedGuard` (`extraFacts`) → `Text_FarmReeve_Shortfall_Tally` → the shared
  `ShortfallReport/Text_FarmReeve_Report_Guard_2` Warden hook.
- `Dialogues/ShortfallReport/` — open from quest start; name Vogel by handing over `Item_BrannsTally`, the no-proof Vogel
  line gated on `Mem_FarmReeve_GateCaught` sets `NeedProof`, Pim gated on `Mem_FarmReeve_GateDeal` (closed once Pim is dead).
- `Dialogues/ShortfallAfter/` — one repeatable aftermath per ending, open 48 h after it.
- `Dialogues/AudiencePointer/` — one-shot "Anything else, Reeve?" (`Mem_FarmReeve_AudiencePointer`): the Warden asked
  after the player. Same gate as Brossard's audience (`Data/NPCs/Warden/CLAUDE.md`), closed by its own fact, by
  `DialogueFact_Warden_Audience_Heard` or by `QuestFact_CompanyAudience_Failed` (Brossard dead, chain closed).

---

## Quest Role — WolvesAtTheFarm (`docs/World/Quests/WolvesAtTheFarm.md`)

He gives it and takes the report (word is enough). He never asks: he "would be really grateful", the same words that sent
a field hand to his death. His death fails the quest (`KilledFact_FarmReeve`). Topics:

- `Dialogues/Wolves/`: the offer, open after the arrival. Its answers are gated by `Mem_FarmReeve_GateWolvesAlive`,
  `_GateCalfSeen` and `_GateWolvesDead` ("They're already dead" starts and completes the quest at once).
- `Dialogues/WolvesReport/`: the report. Once he has been hit, `_GateWolvesDeadStruck` gives the cold answer, same pay.
- `Dialogues/Farmhand/`: the dead man in the wolves' den, once his body is found. The last choice sets
  `DialogueFact_FarmReeve_Farmhand_Struck` and raises `Signal_Farmhand_Strike`: the `DialogueBrawl` on his scene instance
  starts a fist fight, one against one. The quest still completes, but no longer counts for the Company audience (P2).
- `Dialogues/WolvesAfter/`: one repeatable aftermath, and a cold one once he has been hit.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | Instance under the hand-owned `WorkSiteManagers` root; stands all day at `WorkSiteManagers/FarmReeve_Spot` |
| Dialogues | `Dialogues/Notice/` (one-time Warden's-errand delivery, needs `Item_Notice_Farm`), `Dialogues/Work/` (repeatable), quest topics above |
| Head | Borrows the WarehouseGuard's talking head (`HeadAppearance_WarehouseGuardTalking`) until `/characters:portrait-face`; `HeadAppearance_FarmReeve` is the old, still one |

---

## Quest Role — LeftInTheMeadow (`docs/World/Quests/LeftInTheMeadow.md`)

He talked Pim into going after the wolves. `Dialogues/Scythe/` (`Mem_FarmReeve_Scythe`): the player brings him Pim's scythe; he pays five coins,
puts ten on Pim's debt, and denies having sent him. In `WolvesAtTheFarm`'s `Farmhand` topic, a player who heard Pim can answer
"You said the same thing to Pim." (`Mem_FarmReeve_GateHeardPim`).
