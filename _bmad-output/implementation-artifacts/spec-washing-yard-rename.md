---
title: "Kettle Yard becomes Washing Yard"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Kettle Yard becomes Washing Yard

## Intent

**Problem:** The name and the painted kettle rested on the camp having one last kettle, which doesn't hold with smiths about (playtest note 2026-12-27 / 2).

**Approach:** The district is called after the washing lines that stand in it, and its painted mark is a shirt on a line. Glossary, dialogue, signpost and docs follow. Ids and file names keep `kettle-yard`, so saves and references hold.

## Suggested Review Order

- The name and the mark
  [`camp-marks.json:4`](../../docs/World/Areas/area-001/camp-marks.json#L4)

- The rules
  [`CampMarksRules.cs:19`](../../Assets/_Game/Editor/World/CampMarksRules.cs#L19)

- Naming
  [`naming-rules.md:100`](../../docs/World/naming-rules.md#L100)

## Checked

Full EditMode suite: 5097 of 5098, the one failure being a list of allowed UpperBody states that did not know the new idles; fixed, and its class passes with `NpcActivityTests` and `CampMarksTests` (98 of 98). No asset, scene or script still says Kettle Yard (searched).
