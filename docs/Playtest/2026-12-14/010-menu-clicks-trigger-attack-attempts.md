---
note: 10
session: 2026-12-14
recorded: triage
type: bug
system: combat
status: planned
spec: spec-quiet-refused-attack-warning.md
title: Clicks in open menus reach the attack input
---

# Clicks in open menus reach the attack input

**Summary:** Spotted during triage, not spoken. While a menu or crafting screen is open with the cursor unlocked,
`[Combat] Cannot attack — airborne, blocking or drawing / sheathing` is logged on almost every click (10 in 17 s with
the Inventory open before notes 1 and 2, more during the cooking, anvil and Map screens). UI clicks seem to reach the
player's attack action instead of being swallowed by the open screen.

**Context:** seen in `recentLogs` of notes 1, 2, 3, 5, 6, 8 and 9 (Inventory, dialogue, cooking, anvil and Map tab
open).

**Where to look:** `Scripts/Player/CLAUDE.md` (`PlayerStateManager` gates), `Scripts/Combat/CLAUDE.md`,
`Scripts/UI/CLAUDE.md` (UI input lifecycle).
