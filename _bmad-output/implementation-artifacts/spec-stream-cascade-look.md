---
title: 'Wilds stream: a cascade of ledges instead of a white sheet'
type: 'feature'
created: '2026-12-22'
status: 'done'
route: 'one-shot'
---

# Wilds stream: a cascade of ledges instead of a white sheet

## Intent

**Problem:** The cascade of the wilds stream was a flat, near-white sheet: its foam never fell under 85 % brightness
whatever the light, covered the whole 14 m slope and stopped dead at the pool.

**Approach:** Follow the accepted artwork S3 with the water alone: `Game/StreamWater` breaks the slope into lifted ledges
with threads of falling water, dark wet gaps and churned feet, all lit and shadowed by the scene; the ribbon mesh carries
foam into the pool below. The ground, rocks, colliders and the walk are unchanged.

## Suggested Review Order

**The ledges**

- One function decides which ledge a point is on; the lift and the foam both use it
  [`StreamWater.shader:132`](../../Assets/_Game/Shaders/StreamWater.shader#L132)

- The surface rises toward each lip, only ever up, never at the banks
  [`StreamWater.shader:147`](../../Assets/_Game/Shaders/StreamWater.shader#L147)

- Curtains, dark gaps and churned feet, faded with distance so they don't flicker
  [`StreamWater.shader:179`](../../Assets/_Game/Shaders/StreamWater.shader#L179)

**Light: the "too white" fix**

- Foam takes the sun, its shadow and the ambient light; the brightness floor is gone
  [`StreamWater.shader:321`](../../Assets/_Game/Shaders/StreamWater.shader#L321)

- How bright and how much white, tuned on the material
  [`M_Stream_Water.mat:44`](../../Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Water.mat#L44)

**Foam in the pool**

- Foam is made on the cascade and thins out over 7 m below it
  [`StreamWaterMesh.cs:73`](../../Assets/_Game/Editor/World/StreamWaterMesh.cs#L73)

- Drawn as clumps that loosen into a web
  [`StreamWater.shader:215`](../../Assets/_Game/Shaders/StreamWater.shader#L215)

**Robustness**

- The noise repeats every 256 cells, so long sessions don't freeze the foam
  [`StreamWater.shader:114`](../../Assets/_Game/Shaders/StreamWater.shader#L114)

- Ledges rise from the waterline, not from the ribbon's buried edge
  [`StreamWaterMesh.cs:143`](../../Assets/_Game/Editor/World/StreamWaterMesh.cs#L143)

**Tests and docs**

- Froth, row spacing and no lift under the banks
  [`StreamTests.cs:125`](../../Assets/Tests/EditMode/StreamTests.cs#L125)

- The narrow stream leaves no foam
  [`Area1WildsRulesTests.cs:239`](../../Assets/Tests/EditMode/Area1WildsRulesTests.cs#L239)

- Tuning rules for the next change
  [`CLAUDE.md:164`](../../Assets/_Game/Editor/World/CLAUDE.md#L164)
