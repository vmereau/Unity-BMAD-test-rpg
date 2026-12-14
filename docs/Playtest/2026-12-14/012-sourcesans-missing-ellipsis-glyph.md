---
note: 12
session: 2026-12-14
recorded: triage
type: bug
system: ui
status: planned
spec: spec-styled-text-ellipsis-warning.md
title: SourceSans3-Regular SDF has no ellipsis glyph
---

# SourceSans3-Regular SDF has no ellipsis glyph

**Summary:** Spotted during triage. Opening the cooking and anvil screens logs `The character used for Ellipsis is not
available in font asset [SourceSans3-Regular SDF] or any potential fallbacks. Switching Text Overflow mode to
Truncate.` Long labels get cut off without "…".

**Context:** `recentLogs` of notes 5 and 6 (5 warnings, 17:01:30–17:02:31).

**Where to look:** the `SourceSans3-Regular SDF` font asset under `Art/UI/Fonts/` (character set / fallback list).
