---
note: 4
session: 2026-12-16
recorded: 2026-12-16T18:50:39
type: improvement
system: quest
status: done
title: Company Paper gives no feedback when the blank bills of lading are taken
---

# Company Paper gives no feedback when the blank bills of lading are taken

![screenshot](004.jpg)

**Summary:** After taking the Blank Bills of Lading for the quest "Company Paper", no toast said it was the right item,
and the quest didn't update to say the needed items had been collected.

**Transcript (fr):**
> j'ai récupéré les Blancs Bill of Lighting pour la 4 compagnie paper et je n'ai pas eu de toast me signifiant que j'ai récupéré le bon item et la 4 ne s'est pas mis à jour avec les informations me disant que j'avais récupéré les thèmes nécessaires

"les Blancs Bill of Lighting pour la 4 compagnie paper" is read as "les Blank Bills of Lading pour la quête Company
Paper", "la 4" as "la quête" and "les thèmes" as "les items".

**Context:** Day 1, 08:38 · StartingTown · player (21.6, 4.7, 53.4) facing 170° · aiming at `OsgarsDesk` ("Open"), Osgar
Pruitt standing beside it · no dialogue · menu closed · quests: The Warden's Errand (0/2), Company Paper (no steps) ·
audio 24.8 s

**Warnings / errors since the previous note:**
- 18:49:32 · Warning · `The referenced script (Unknown) on this Behaviour is missing!`
- 18:49:32, 18:49:39 (×2) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 18:49:40 · Warning · `Mesh 'SM_RockBench_UV_LOD0' has more materials (3) than submeshes (1)`

**Where to look:** this is the current design, not a regression, hence `improvement`. `Quest_CompanyPaper` has no steps
and `docs/World/Quests/CompanyPaper.md` says why: "getting the slips has no fact of its own". Quest toasts only fire
when a step part becomes true (`Data/Quests/CLAUDE.md` → Progress toasts). `ManagersBottle`, `GatePayment` and
`CrewLedger` have no steps either, so check whether they need the same treatment.
