---
note: 18
session: 2026-12-23
recorded: triage
type: bug
system: scenes
status: done
spec: spec-interior-and-torch-light.md
title: "The shadow atlas warnings are back in the console"
---

# The shadow atlas warnings are back in the console

**Summary:** Spotted during triage, not spoken. The console warning about too many shadowed lights, closed on 2026-12-22
([2026-12-18, note 1](../2026-12-18/001-shadow-atlas-console-spam.md)), shows up again: URP removed up to 38 shadow maps at
once.

**Context:** seen in `recentLogs` of notes 11, 12 and 17: 20 entries, at 15:40:49–15:40:52, 15:41:25 and 16:47:16–16:47:17.
All three notes were taken in the evening or at night (21:16, 21:54 and 23:02 in game). None in the notes taken by day. The
recorder keeps only the last 10 entries before a note, so there may be more.

**Warning:** `Too many additional punctual lights shadows to look good, URP removed 38 shadow maps to make the others fit in
the shadow atlas. ...`

**Where to look:** as in the first note: the additional-lights shadow atlas on `Assets/Settings/PC_RPAsset` and the shadowed
lights in `StartingTown`. The first fix was `708af653`; the camp's interiors were furnished after it (`26bea447`,
`c24ef72d`), so their night lamps are worth checking first.
