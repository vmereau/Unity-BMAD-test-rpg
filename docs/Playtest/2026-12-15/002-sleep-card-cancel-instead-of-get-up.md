---
note: 2
session: 2026-12-15
recorded: 2026-12-15T16:54:21
type: improvement
system: ui
status: done
spec: spec-drop-redundant-ui-words.md
title: Sleep card button should say "Cancel" instead of "Get up"
---

# Sleep card button should say "Cancel" instead of "Get up"

![screenshot](002.jpg)

**Summary:** On the sleep card, the button that backs out is labelled "Get up" although the player has not started
sleeping yet. It should simply say "Cancel".

**Transcript (fr):**
> lorsqu'on essaye de dormir le bouton pour annuler l'action et get up alors qu'on n'a même pas encore déjà commencé à dormir ce bouton devrait tout simplement être cancel au lieu de get up

**Context:** Day 2, 02:45 · StartingTown · player (0.0, 0.5, 47.2) facing 9° · nothing aimed at · no dialogue ·
menu closed, sleep card open ("Sleep until 06:00", 4 hours) · quests: The Warden's Errand (0/2) · audio 13.3 s

**Where to look:** label text only. `Prefabs/UI/UICanvas.prefab` (`m_text: Get up`) and
`Editor/UI/MenusSlateLayoutBuilder.Screens.cs:208`, which would write the old label back on a rebuild. The old wording is
also in `Scripts/UI/Screens/SleepUI.cs` (summary), `Scripts/UI/Screens/CLAUDE.md` and `Art/UI/UI_METRICS.md`.
