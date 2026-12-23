---
title: 'Softer light indoors, wider torch light, shadows within budget'
type: 'bugfix'
created: '2026-12-23'
status: 'done'
baseline_commit: 'cedbf5e7'
context:
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
  - '{project-root}/Assets/_Game/Scripts/Rendering/CLAUDE.md'
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Entering a building throws a strong whitish filter over the picture within half a metre (playtest 2026-12-23, notes 4 and 10). The torch leaves everything past its circle black (note 17). At night the console fills with shadow atlas warnings, and URP drops shadows at random (note 18).

**Approach:** Lift the dark parts of a room rather than the whole picture, by less, and ease into it like an eye getting used to the dark. Let the torch reach further with the same light close up. Give shadows only to the nearest lamps, up to what the atlas holds.

## Boundaries & Constraints

**Always:** At noon, furniture and walls of a closed room stay readable without a lamp. The torch's near light keeps its brightness (within 10 % up to 4 m). A lamp keeps its light when it loses its shadow; its shadow fades, it doesn't pop. The player's torch always has its shadow.

**Ask First:** A bigger shadow atlas or other quality settings.

**Never:** New post effects. Changing the outdoor look or the day/night cycle. Removing a lamp.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Walk into a hut at noon | Camera crosses the door | The look eases in over about 2 s, no white veil | N/A |
| Teleport, load, sleep | Camera appears inside | The look is there at once | N/A |
| Night in the tavern | More lamps in range than the budget holds | Nearest keep shadows, no warning | N/A |
| Lamp switched off | `ClockNightLight` / `ClockHearth` by day | Costs no budget | N/A |
| No main camera yet | Region loads before Core | Budget waits | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/InteriorDaylight.cs` -- volume weight by the hour; gains the eased entry
- `Assets/_Game/Editor/World/InteriorDaylightBuilder.cs` -- `EXPOSURE`, `CONTRAST`, `SATURATION`, `BLEND`
- `Assets/_Game/Data/Look/Look_CampInterior.asset` -- the shared profile
- `Assets/_Game/Prefabs/Items/Torch/Torch_Visual.prefab` -- point light, range 8, intensity 4
- `Assets/Settings/PC_RPAsset.asset` -- 4096 atlas = 64 maps at 512; High tier 1024
- `Assets/_Game/Editor/World/SiteLights.cs` -- shadow tier of site lights
- `Assets/Tests/EditMode/InteriorDaylightTests.cs`, `TorchTests.cs`

## Tasks & Acceptance

**Execution:**
- [x] `InteriorDaylight.cs` -- ease the weight in when the camera enters, at once after a jump; pure step function
- [x] `InteriorDaylightBuilder.cs` + `Look_CampInterior.asset` -- lower exposure, shadows lifted, longer blend; apply to the placed volumes
- [x] `Torch_Visual.prefab` -- longer range, same intensity
- [x] `Assets/_Game/Scripts/World/SiteShadowBudget.cs` -- nearest-first shadows within a map budget, faded; one in `StartingTown`
- [x] `Assets/Tests/EditMode/` -- easing, budget choice and hysteresis, torch range
- [x] Docs and playtest notes 4, 10, 17, 18 -- `done`

**Acceptance Criteria:**
- Given noon, when the camera goes through a hut, the warehouse hall and the tavern, then before/after captures show no white veil and a readable room.
- Given night, when the player walks the camp from gate to gate and through the tavern, then the console shows no shadow atlas message.

## Spec Change Log

- 2026-12-23, torch: range 8 -> 17 and intensity 4 -> 6. Measured on the real player at note 17's spot, 23:00 (ground brightness
  against 8/4): 17/4 changes little; **17/6 kept**: +31 % at 1.5 m, x1.8 at 3 m, x2.3 at 4 m, x1.4 at 6 m, and the trees show;
  17/8 +58 % at 1.5 m. **This departs from the frozen "near light within 10 % up to 4 m".** For the user to confirm.
- 2026-12-23, torch, after the user's drawing (the lit area has to reach a ring about 7 m away): a cookie shapes the light, 6 at the feet and
  8 times more toward the far ground, range 22 (`TorchReachBuilder`). Ground against 17/6: same up to 2 m, x1.9 at 4 m, x3 at 5 m; the
  ground at 7 m is as bright as it was at 4 m. +0.5 to 1.2 ms a frame. Four ground shaders now read cookies. NPC torches (no shadows, so
  through walls) are back to a plain 4 / 8 m. **Confirmed by the user, 2026-12-23.**
- 2026-12-23, interiors: exposure 1.9 -> 1.0, contrast 6 -> 9. Lifting only the shadows was tried and rejected: it made a veil.
- 2026-12-23, review: going from one room to the next dipped the look (one fading, the other coming); the eye is now one for all rooms.
  The shadow budget's hold also covers its reach, and is tested.

## Design Notes

URP's falloff is inverse square times a window that closes at the range. Moving the range from 8 m outward leaves the first metres as they are and opens only the far part: exactly what the note asks for.

Budget in 512-px tiles: 64 in all, 24 kept for the torch (six 1024 faces), so 40 for the site: a point light costs 6, a spot 1.

## Verification

**Commands:**
- Unity EditMode tests -- expected: all pass

**Manual checks (if no CLI):**
- Play at noon and at 23 h; console filtered on "shadow"

## Suggested Review Order

- The look eases in over 1.8 s
  [`InteriorDaylight.cs`](../../Assets/_Game/Scripts/World/InteriorDaylight.cs)
- Nearest lamps first, within the atlas
  [`SiteShadowBudget.cs`](../../Assets/_Game/Scripts/World/SiteShadowBudget.cs)
- Exposure and blend
  [`InteriorDaylightBuilder.cs`](../../Assets/_Game/Editor/World/InteriorDaylightBuilder.cs)
- The torch's light shape
  [`TorchReachBuilder.cs`](../../Assets/_Game/Editor/Items/TorchReachBuilder.cs)
- Upright, and short without shadows
  [`TorchLight.cs`](../../Assets/_Game/Scripts/Inventory/TorchLight.cs)
