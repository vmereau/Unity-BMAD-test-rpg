---
note: 11
session: 2026-12-14
recorded: triage
type: bug
system: editor
status: planned
spec: spec-playtest-recorder-menu-tab.md
title: Playtest recorder writes menuOpen false while a Game Menu tab is open
---

# Playtest recorder writes menuOpen false while a Game Menu tab is open

**Summary:** Spotted during triage. Notes 1, 2 (Inventory tab) and 9 (Map tab) show the Game Menu open on the
screenshot, yet their context JSON says `"menuOpen": false`. The F8 recorder's menu lookup misses the Game Menu.

**Context:** `PlaytestSessions/2026-12-14/note-001.json`, `note-002.json`, `note-009.json`.

**Where to look:** `Scripts/Debug/CLAUDE.md` (`PlaytestNoteRecorder` context capture).
