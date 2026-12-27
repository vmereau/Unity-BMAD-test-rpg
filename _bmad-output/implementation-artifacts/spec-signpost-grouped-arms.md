---
title: "The square's signpost points in four directions"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# The square's signpost points in four directions

## Intent

**Problem:** Seven boards at seven angles were hard to read (playtest note 2026-12-27 / 6).

**Approach:** Four arms, and places of one direction share an arm. The tool refuses a board more than 40° off its place, or two arms closer than 60°.

## Suggested Review Order

- The arms
  [`camp-marks.json:25`](../../docs/World/Areas/area-001/camp-marks.json#L25)

- The rules
  [`CampMarksRules.cs:198`](../../Assets/_Game/Editor/World/CampMarksRules.cs#L198)

- Tests
  [`CampMarksTests.cs:44`](../../Assets/Tests/EditMode/CampMarksTests.cs#L44)

## Checked

`CampMarksTests`, and a capture of the post.
