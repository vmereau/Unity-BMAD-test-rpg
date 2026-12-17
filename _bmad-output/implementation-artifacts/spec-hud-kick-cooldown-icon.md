---
title: 'HUD ability cooldown slot — the kick'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: 'a56a4ada'
context:
  - '{project-root}/Assets/_Game/Scripts/UI/HUD/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-arena-fights-1-kick.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The kick (Q) has a 3 s cooldown (`PlayerCombat.KickCooldownRemaining`, `CombatConfigSO.kickCooldown`), but nothing on screen says when it is ready again, so a press during the cooldown looks like a dropped input.

**Approach:** A general **ability cooldown slot** in the vitals block, right of the bars: a 40 px well with the ability glyph that refills clockwise while cooling, with the whole seconds left in the middle. A small source component on the player says whether the ability is learned and how long is left; the kick is the first source, later abilities (kick tiers, arena-fights story 2) add their own source and slot.

## Boundaries & Constraints

**Always:** built by `HudSlateLayoutBuilder` (idempotent, `Tools/UI/Build Slate HUD`), never hand-edited prefabs. The slot is a child of `Game/Vitals`, so it scales with `HudScaleUI`, docks with `HudDockUI` and hides with `HudVisibilityUI`; it has its own nested `Canvas` + `HudElementToggle` on the **Vitals** switch. It polls its source in `LateUpdate` (continuous value, the accepted exception like `AimSpreadUI`) and only writes the label when the whole seconds change (no per-frame string). Display math is a pure static rule. Slate & Bone colours from `UiSlate`; text ≥ `UiSlate.MIN_TEXT_SIZE`.

**Ask First:** a Meshy `text_to_image` glyph (prompt + cost shown first); a new Options → Interface switch for abilities; any change to `PlayerCombat.cs`, `KickRules.cs` or `CombatConfigSO.cs`.

**Never:** `generate_image` / OpenRouter; the bottom-centre subtitle band; `SetActive` on the slot (it fades its `CanvasGroup`); a slot for any ability other than the kick in this spec.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Unlearned | kick skill not learned | Slot hidden (alpha 0) | — |
| Ready | learned, remaining 0 | Glyph full bone, no number | — |
| Just kicked | remaining 3.0 of 3.0 | Fill 0, label "3" | — |
| Cooling | remaining 1.2 of 3.0 | Fill 0.6 (refilled part), label "2" | — |
| Almost ready | remaining 0.01 | Label "1", fill ≈ 1 | — |
| Bad duration | duration ≤ 0, remaining > 0 | Fill 1 (shown ready), label from remaining | — |
| Learned mid-play | skill learned while shown | Slot fades in on the next frame | — |
| No source | `_source` unassigned | Slot stays hidden | Warn once in `Awake` |

</frozen-after-approval>

## Code Map

- `Scripts/UI/HUD/AbilityCooldownRules.cs` (new) -- pure: refill fraction, whole seconds, visible / cooling
- `Scripts/UI/HUD/AbilityCooldownSource.cs` (new) -- abstract `MonoBehaviour`: `IsUnlocked`, `CooldownRemaining`, `CooldownDuration` (seconds)
- `Scripts/Combat/KickCooldownSource.cs` (new) -- on `Player.prefab`: reads `PlayerCombat.KickCooldownRemaining`, `CombatConfigSO.kickCooldown`, `PlayerSkills.HasSkill(kickSkillId)`
- `Scripts/UI/HUD/AbilityCooldownSlotUI.cs` (new) -- polls the source, fades its group, sets glyph fill + label
- `Editor/UI/HudSlateLayoutBuilder.cs` -- builds `Vitals/KickCooldown`, the glyph import, the `Player.prefab` source + `_source` override
- `Tools/UI/make_ability_glyphs.py` (new) → `Art/UI/Sprites/UI_AbilityKick.png` -- placeholder boot glyph, white on transparent
- `Scripts/Combat/PlayerCombat.cs` -- read only (`KickCooldownRemaining`, from the kick session)

## Tasks & Acceptance

**Execution:**
- [x] `Tools/UI/make_ability_glyphs.py` + `Art/UI/Sprites/UI_AbilityKick.png` -- 256² bold boot in a front thrust with speed streaks, white on transparent, readable at 32 px -- placeholder until a real glyph is approved
- [x] `AbilityCooldownRules.cs`, `AbilityCooldownSource.cs`, `KickCooldownSource.cs`, `AbilityCooldownSlotUI.cs` -- the matrix; slot warns once on a missing source, errors on missing images (broken build), and stays hidden
- [x] `HudSlateLayoutBuilder.cs` -- generic `BuildAbilitySlot(vitals, name, glyph, index)`: 40 px `UiSlate` well at local (VitalsW + 8 + index × 46, top 72), base glyph TextSecond 30 %, fill glyph (Filled Radial360, origin top, clockwise) bone when ready, TextSecond 60 % while cooling, label Body bold 22 bone centred; own `Canvas` + `CanvasGroup` + `HudElementToggle(Vitals)`; glyph importer Sprite / no mipmaps / Clamp; on `Player.prefab` add `KickCooldownSource` (`_config` = `PlayerCombat._config`, `_skills` from the root) and wire the slot's `_source`
- [x] `Tests/EditMode/AbilityCooldownTests.cs` -- rule matrix; built `UICanvas` has `Vitals/KickCooldown` with the slot, toggle on Vitals, own Canvas, CanvasGroup, images and label; `Player.prefab` slot `_source` is the root's `KickCooldownSource` with a config
- [x] Run the builder, `Scripts/UI/HUD/CLAUDE.md` (slot row + vitals line), `Art/UI/CLAUDE.md` (glyph row), `UI_METRICS.md` (slot numbers)

**Acceptance Criteria:**
- Given the kick learned and a weapon drawn, when Q kicks, then the slot shows "3", "2", "1" while the glyph refills, and is full with no number when Q can kick again.
- Given HUD scale 150 %, the Inventory tab open, the Vitals switch off, or a world screen open, then the slot scales, docks, hides and hides with the bars.
- Given a fresh character without the kick, then no slot shows next to the bars.

## Spec Change Log

- **Review 1 (2026-12-18), no loopback.** The acceptance audit found the code dimmer than the task text: base glyph 30 % (not 50 %), the fill TextSecond 60 % while cooling (so the bone seconds read over it), and a thrust boot rather than a sole. Amended the task text to the built values after seeing them in play; KEEP the cooling tint and the 30 % base. Patches from the edge-case and blind reviews: bad duration reads ready (bone, `IsCooling` needs duration > 0, matching the matrix row), NaN / ∞ guards, builder checks the glyph before any prefab edit and imports a fresh PNG, the source takes `PlayerCombat`'s own config (one duration) and `PlayerSkills` from the root.

## Design Notes

Why a source component instead of the slot reading `PlayerCombat`: the slot stays ability-agnostic, and a later ability only adds a source subclass and a `BuildAbilitySlot` call with the next index. The source lives on the player (UICanvas is nested in `Player.prefab`, so `_source` is a prefab override like `AimSpreadUI._playerCombat`).

Fill reads as "recharging": `fill = 1 − remaining / duration`; label = `ceil(remaining)` while > 0. The slot shows the cooldown only: a kick refused for stamina or state still shows ready (deferred). Placement: at 100 % HUD the slot ends at x 448, left of the 1000 px subtitle band (460).

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green, no `error CS` in the console

**Manual checks:**
- Play: `Tools/Combat/Dev/Learn Kick`, kick, watch the countdown; HUD scale 150 %; inventory dock; Vitals switch off. Valentin sees it in play.
