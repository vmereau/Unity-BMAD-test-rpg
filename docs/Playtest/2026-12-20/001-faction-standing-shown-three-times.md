---
note: 1
session: 2026-12-20
recorded: 2026-12-20T17:01:20
type: improvement
system: ui
status: done
spec: spec-faction-tab-standing-once.md
title: The Factions tab shows the same standing three times
---

# The Factions tab shows the same standing three times

![screenshot](001.jpg)

**Summary:** With the Company selected, "Shunned" is written three times: once in the list row and twice in the page on
the right (under the title, then as the heading of the cause / fix block). The selected faction's standing should be
shown once, for example only on the page or only in the list.

**Transcript (fr):**
> Le statut lié à une faction, par exemple la compagnie ici, est affichée trois fois, une fois dans la liste, chand, et deux fois dans le texte de la pop-up sur la droite, chand, deux fois. Il faudrait que chand soit affiché une seule fois, enfin le statut de la relation avec la faction sélectionnée, par exemple seulement dans la carte ou seulement dans la liste.

("chand" is the transcriber's spelling of "Shunned", the word on screen.)

**Context:** Day 1, 19:54 · StartingTown · player (-2.9, 0.5, 18.8) facing 288° · nothing aimed at · no dialogue · menu
open on Factions · quests: The Warden's Errand (0/2), A Bowl of Soup (1/1) · audio 28.9 s

**Warnings / errors since the previous note** (not about this remark):
- 16:57:43 · Warning · `[NpcVoice] Voice_Male3_Philip: no clip for Barks_Brawl_Parry #2 "Too slow, too slow!" — subtitle only`
- 16:57:47 · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 2)`
- 16:57:49 · Warning · `[Combat] Cannot block: insufficient stamina`
- 16:57:52 · Warning · `[NpcVoice] Voice_Male3_Philip: no clip for Barks_Brawl_PlayerHit #3 "Right in the gob!" — subtitle only`
- 16:57:52 · Warning · `[NpcVoice] Voice_Male3_Philip: no clip for Barks_Brawl_Loss #5 "Somebody throw water on him." — subtitle only`
- 16:57:53 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_Brawl_Loss #2 "That's what you get round here." — subtitle only`
- 16:57:53 · Warning · `[NpcVoice] Voice_Male3_Philip: no clip for Barks_Brawl_Loss #3 "Lights out, greenhorn." — subtitle only`
- 16:59:51 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_Murder_Flee #3 "Stay away from me!" — subtitle only`
- 16:59:52 · Warning · `[NpcVoice] Voice_Male3_Philip: no clip for Barks_Murder_Flee #2 "Gods, a killer! Run!" — subtitle only`
- 17:00:10 · Warning · `[NpcVoice] Voice_Male1_Wyatt: no clip for Barks_Warden_BrushOff #2 "Unless you came to settle, you are wasting my time." — subtitle only`

**Where to look:** `Scripts/UI/Factions/CLAUDE.md`. The three places: the row's standing word (`FactionScreenUI`,
`Prefabs/UI/Factions/FactionRow.prefab`), `_standingText` in `FactionPageUI`, and the `SHUNNED_HEADING` block heading of
`FactionScreenModel.PageBlocks`. The heading only exists for Shunned; every other standing shows twice (row and page).
`FactionScreenTests` covers the model.
