# CLAUDE.md — Assets/_Game/Data/NPCs/Warden

> Loaded when Claude accesses this NPC's data. Character sheet for Warden Brossard — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Warden Brossard |
| **Nickname / Known As** | the Warden |
| **Profession** | Camp overseer for the Company (npc-006) |
| **Faction / Affiliation** | The Company |
| **Location** | Company house on the outcrop; camp center by day |
| **Age** | Late 40s |
| **Fighting tier** | Expert (`CombatStyle_Expert`), combo up to 4 (3 with his sword; the cross only in a fists brawl) — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Lawful cruel — the rules are his tool, not his belief |
| **Traits** | Authoritarian, rude, calculating, publicly brutal |
| **Fears / Flaws** | Bigger Company men above him; needs the camp's numbers to look good |
| **Desires / Goals** | Maximize output, keep control, be noticed by the Company |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Contempt |
| **Tone** | Contemptuous, calm, final |
| **Vocabulary** | The ledger's words: debt, output, cost. Talks about people as numbers |
| **Quirks** | Never says please or thanks; never repeats himself; states outcomes as facts; speaks in whole, unhurried sentences, a man who never needs to raise his voice |
| **Taboo Topics** | Any suggestion that the workers were deceived |

**Sample line:**
> "Medicine costs coin, and coin goes on your debt. If you'd rather not owe for it, don't bleed."

---

## Background

Brossard runs Altenau Camp for the Company. He uses punishment as theater: every beating at the center stage is staged for the people watching. Not a final boss — a mid-tier bully who feels enormous when the player has nothing.

---

## Dialogue Writing Rules (NPC-specific)

- Orders, never requests. Refusing him gets contempt, not anger
- Refers to the player's debt whenever money comes up
- No exposition: he assumes workers already know their place

---

## Gameplay Notes

- event-001: snapped to `ArrivalSequence/WardenStageSpot` for the arrival; forced topic `Dialogues/Arrival/Start_Warden_ArrivalSpeech`,
  then beats Fabien; closing bubble `Barks_Warden_ArrivalClosing`. His routine resumes afterwards.
- Own barks (spec-npc-voice-system): 9 sets in `Barks/` through `_ownBarks` + `Barks_Warden_BrushOff` (`_brushOffBarks`), texts
  in `_bmad-output/forge/generic-npc-voices/bark-lines.md` part 2. Voice borrowed: `Voice_Male1_Wyatt`.
- `_engageStoppingDistance` 0.9 / `_attackRange` 1.1 (not the humanoid 1.3 / 1.5): at the default range his unarmed punches
  whiffed (known humanoid reach gap, `deferred-work.md`).
- Stripped beat (spec-player-origins): one-shot topic `Dialogues/Belongings/Start_Warden_Belongings` ("Where are my
  belongings?") via `Mem_Warden_Belongings`: unlocks on `WorldFact_Arrival_Done` + `WorldFact_Origin_HadBelongings` (never for
  the Wretch), invalidated by `DialogueFact_Warden_Belongings` or `WorldFact_Belongings_Found`. He says that what came off the
  convoy's wagon was counted as the Company's, and that nobody promised anything in writing (`Text_Warden_Belongings_Excuse`). Texts of 2026-12-31, not voiced yet. Asking adds a note to
  `Quest_StolenBelongings` (`docs/World/Quests/StolenBelongings.md`).
- SmugglersTunnel (quest giver and turn-in): `Dialogues/Smuggling/` ("Tellier said you wanted to see me.", one version per
  Counted Twice ending: `Mem_Warden_Smuggling_Venn` / `_Pim`, both set `DialogueFact_Warden_Smuggling_Assigned`, shared tail
  `Text_Warden_Smuggling_Shared` → `_2`); `Dialogues/SmugglingReport/` ("About the cargo.": full report / route only / Rocco's
  cover story, gated by `Mem_Warden_GateAllNamed` / `_GateRoute` / `_GateJoined`; the two report gates also close on
  `FactionMemberFact_Gang`, so a Carrier can't report the tunnel, spec-faction-9). The two reports trigger
  `SmugglersTunnel/Seizure` and pay 40 / 20 (`PlayerReward_SmugglersTunnel_ReportedAll` / `_Reported`).
- Company authority NPC (spec-faction-5-witnessed-murder-and-fine): `Faction_Company._authorityNpc`, fine 50 + 25 per extra
  fine record the Company owns (placeholders). As the camp's area law the Company owns every death in it, a gang member's or a
  plain worker's too (spec-fine-records), so his line speaks of blood in the camp, not of a Company man. Fine topic `Dialogues/Fine/Start_Warden_Fine` ("I've come about the fine.", `FineTopic`,
  repeatable) via `Mem_Warden_Fine` (no conditions: the mark shows it only while a fine is owed) → `Choice_Warden_Fine`:
  "I'll pay the fine." (`[PayFine Company]`, the fine shows as the gold cost) → `Text_Warden_Fine_Paid`, or "Not now." →
  `Text_Warden_Fine_Later`. If he dies there is no other way to pay.
- Company join (spec-faction-7-join-the-company, quest `CompanyAudience`, `docs/World/Quests/CompanyAudience.md`): repeatable
  topic `Dialogues/Audience/Start_Warden_Audience` ("I hear you asked after me.") via `Mem_Warden_Audience`, unlocked once
  `ManagersBottle`, `WarehouseInventory`, `WarehouseCellar` and `TitheBarnShortfall` are completed (any ending), invalidated by
  `DialogueFact_Warden_Audience_Joined` or `QuestFact_CompanyAudience_Failed` (closed join chain). The offer and the cost
  (`Text_Warden_Audience` → `_2`: no gang work, a murdered Company man means out for good, the debt stays) →
  `Choice_Warden_Audience`: "I'll serve." (`[Join Company]`, `_Heard` + `_Joined`) → `Text_Warden_Audience_Joined`, or
  "Not yet." (`_Heard`) → `Text_Warden_Audience_Later`; the topic stays. Not marked for shunned access: a shunned player
  pays the fine first. Never reopens after `_Joined` (an expelled member stays out).
- Audience closed (spec-faction-9-close-slice-1): one-shot `Dialogues/AudienceClosed/` ("Is there still a place for me in the
  Company?" → the half-written line), `Mem_Warden_AudienceClosed`: unlocked by `QuestFact_CompanyAudience_Failed` (a gate quest
  failed, or the chain closed), invalidated by its own `DialogueFact_Warden_AudienceClosed` and `DialogueFact_StashOwner_Ledger_Joined`
  (Brossard doesn't know of the ledger). The only word the player gets: `CompanyAudience` is never started, so not in the log.

- WardensErrand (`docs/World/Quests/WardensErrand.md`): `Dialogues/Errand/`, assign and report topics. Both close on
  `QuestFact_WardensErrand_Failed` (he or one of the four managers died before the report).
- BetterWorkBetterFood (`docs/World/Quests/BetterWorkBetterFood.md`): `Dialogues/BookErrand/` sends a Company man to the ledger room
  (`DialogueFact_Warden_BookErrand_Given` makes the room legal), `BookErrandReport/` pays 10 gold. `FortQuestions/`: naming Hobb pays 30 gold
  and fails the quest.
