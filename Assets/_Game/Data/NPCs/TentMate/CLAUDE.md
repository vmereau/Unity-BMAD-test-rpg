# CLAUDE.md — Assets/_Game/Data/NPCs/TentMate

> Loaded when Claude accesses this NPC's data. Character sheet for Old Hobb — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Old Hobb |
| **Nickname / Known As** | Hobb |
| **Profession** | Veteran laborer, the player's tent mate (npc-001) |
| **Faction / Affiliation** | Unaffiliated |
| **Location** | Washing Yard, his hut (`worker-mate`) next to the player's |
| **Age** | Early 60s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral Good, worn down |
| **Traits** | Practical, tired, kind in small ways, cautious |
| **Fears / Flaws** | Too old for the quarry; afraid of being moved to the Wretches' Corner |
| **Desires / Goals** | Keep his place; see one newcomer survive their first season |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Practical: turns everything into what to do next |
| **Tone** | Low, plain, unsentimental; kind through what he does |
| **Vocabulary** | Working-class, simple words; names places by what happens there |
| **Quirks** | Gives directions by who to avoid; turns everything into a practical how-to; changes the subject when the past comes up |
| **Taboo Topics** | How he came to the camp |

**Sample line:**
> "Keep your head down and your bowl close. The first season's the worst, and after that you stop expecting anything, which helps more than you'd think."

---

## Background

Hobb signed the same false contract years ago. He knows where everything is, and covers the what and where of camp life. Social information belongs to Fabien.

**Hidden side:** Hobb leads the rebels' cell in the camp (npc-005). He tells the player in `ShutTheDoor`. Nothing he says
may give it away before that. Design: `docs/World/Areas/area-001/free-worker-path.md`.

---

## Dialogue Writing Rules (NPC-specific)

- Practical logistics only: places, routines, rules
- Warm through actions, never through speeches
- Leaves judgments of people to the Beaten Worker
- Talks to the player directly. When he has heard what the player did, he says it plainly ("You took Walter his crutches. Thank you."):
  no hints, no "somebody", no riddles (Valentin, 2026-12-24)

---

## Asset Reference

| Asset | Path |
|-------|------|
| Dialogues | `Assets/_Game/Data/NPCs/TentMate/Dialogues/` — `Arrival/Start_TentMate_ArrivalBriefing` is event-001's forced briefing (`ArrivalSequence_Event001.hutBriefing`), in no memory |
| Facts | `Facts/WorldFact_Hobb_BelongingsRummaged` (set by `HobbsBox`'s `ContainerTakeFact`), `WorldFact_Hobb_RummageOpenerPlayed`, `ElapsedFact_Hobb_BelongingsRummaged_2h` (the opener's condition: 2 game hours after the take), `KilledFact_HobbsBox` (the box's save key) |
| Voice | `Data/Audio/Voices/Voice_OldMale1_Finley`: the barks he can say + every dialogue text (`_voiced` ticked: **tick it on any new text node**, tested). ElevenLabs Finley, recorded 2026-12-15 on a paid plan. Early 60s, low, plain, tired, kind |
| Suspicion opener | `Dialogues/Suspicion/Start_TentMate_Rummaged` → `Text_TentMate_Rummaged`: the scene `NPCPresence._talkOpeners` entry, pending 2 game hours after an unseen take (cancelled at once when Hobb witnessed the theft). In no memory, so Quest Explorer may list it as unattributed |
| Thanks for a favour | One talk opener a favour of the free worker path, `Dialogues/<Topic>/Start_TentMate_<Topic>`, played fact `WorldFact_Hobb_<Topic>_Played`: `CrutchesThanks` (`DialogueFact_Wat_Crutches_Given`), `OdoThanks` (`QuestFact_SealedPassage_Completed`), `TamThanks` (`QuestFact_HiddenStash_Completed`), `SweepingsThanks`, `ScytheThanks`, `CrateThanks`, `SnoringThanks`, `SawThanks`, `CrutchesJoryThanks`, `SweepingsJoryThanks`. Only the kind ending of a quest opens one. Ticked Voiced, not recorded yet |
| Free worker path | `WhatHarlTook`: `Wat`, five `WatReport_*` (one per way it ended), `WatRepaid`. `BetterWorkBetterFood`: `Fort` (`Fort_Jory` when Walter is dead), `FortWhere`, `FortReport`, `FortBetrayed`. `ShutTheDoor`: `RevealNotHere` (by day), `Reveal`, `RevealAgain`, `CompanyKnows`. Gate memories: `Mem_TentMate_Gate*`. Ticked Voiced, not recorded yet |
| His evenings | Once `DialogueFact_TentMate_FortReport_Heard` is true he sits on `PlayersZone/HobbsStool` 21–02 with his candle lit, his hut stops being forbidden to the player, and he goes to bed at 02 |
| Finding the way | `Dialogues/FindYourWay/` (`Mem_TentMate_FindYourWay`, "How do I find my way around the camp?"): always there, repeatable; the five districts, their marks and the signpost (`docs/World/Areas/area-001/camp-districts.md`). Ticked Voiced, not recorded yet |
| Weapon rule | `Dialogues/Weapon/` (`Mem_TentMate_Weapon`, "Can I get a weapon here?"): repeatable until the player joins the Company, then closed for good (stored join fact too); the rule, and the branch by the fire (the club). He doesn't name the knife or the hatchet (user, 2026-12-27). Ticked Voiced, not recorded yet |
| Champion | `Dialogues/Champion/` (`Mem_TentMate_Champion`): one-shot line about the new champion, unlocked by `Data/Arena/WorldFact_Arena_Won_Cassius`, gone once heard (`DialogueFact_TentMate_Champion`; spec-arena-fights-8-champion-lines). Its text is ticked Voiced like all his lines but not recorded yet (user, 2026-12-19: text only for now), so it plays as a subtitle |
