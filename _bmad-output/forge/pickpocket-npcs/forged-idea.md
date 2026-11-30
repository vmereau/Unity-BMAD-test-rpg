---
idea: Pickpocketing NPCs
status: hardened
date: 2026-11-30
source: docs/IDEAS.md → Player / Progression → "Vol à la tire (pickpocket) sur les NPC"
---

# Pickpocketing — forged decisions

## What it is
- Take items from an NPC's **real inventory** without knocking them out. Items are **marked pickpocketable**; no separate loot table. Stolen = gone for later knockout loot.
- **Coins:** every coin the NPC carries is reachable. **No refill** beyond existing sources (quest payments, `FactStock`, knockout loot). No prompt once nothing pocketable is left.

## Gate and skill
- **Untrained = no attempt** (no prompt). Two tiers mirroring lockpicking, taught by **Aldric**:
  - Beginner: coins + **light** marked items.
  - Expert: **heavy** items too (keys, papers), faster reach, earlier tell; can reach difficulty 0 (one-tap full take) vs unaware / sleeping marks.
- Per-item depth flag: `light` / `heavy`.

## Attempt
- Player must be **sneaking**, in reach, **outside the mark's view cone**. Prompt "Pickpocket" on the mark while sneaking; E without sneaking = dialogue as today. A **suspicious** mark can't be attempted.
- **Real time** (world keeps running), **≤ 2 s**.
- **Minigame = push your luck:** hold to reach in, release to take what is reached (coins first, marked items deeper). A **twitch tell** warns before the mark notices; releasing after it = caught, nothing taken.
- One **difficulty number** from tier, Dexterity, mark state (asleep < idle < working < walking) and item depth scales the minigame; **0 = auto-success**. No hidden roll: everything shows in the minigame.
- **Eye indicator** while any theft-capable witness has the player in sight — same check as theft witnesses (`CanSeeTheft`).

## Failure and consequences
- Follows the **existing theft system**: victim or bystander scolds (unless Friendly); **second offence within a time window → aggression**. Bystanders who saw a successful take run the normal pursue / give-back flow.
- Failing on a **sleeping** mark wakes them (existing wake scold).
- **No delayed discovery** of unwitnessed thefts.
- **Key items an NPC needs** (routine doors, quest facts) may be marked as a deliberate consequence. Taking one leaves a **player-facing note** on the consequence (e.g. "I took Ketch's tunnel key — he won't be able to use the tunnel anymore").
- **`/quests:design` and `/quests:audit` (Quest Explorer validator)** must flag pocketable key / quest items: an NPC's pocketable item that unlocks a door on its routine or feeds a quest fact needs a handled "stolen" outcome.

## Rejected
- Every inventory open to pickpocketing (B): breaks economy and every quest gate.
- Separate per-NPC loot list: duplicates items across routes, fights permanent world state.
- Hidden success roll (G1 Remake): opaque.
- Paused minigame: the eye and witnesses would play no part.
- Needle sweep (cheap fallback only), steady hand (bad on controller / walking mark), body-rhythm cue (needs per-animation beats), QTE sequence (action-game feel).
- "Wary forever" after a catch: replaced by the existing repeat-offence rule.

## Open / parked
- Retry after the repeat window costs one scold; mostly closed by finite pouches — watch in play.
- Darkness / light as a stealth factor (stealth-system change, not this scope).
- Lockpicking minigame for consistency.
- Content: Edwy's tunnel key copy sits in `GateGuardChest`, not on him (move or duplicate it onto him as the first example); Ketch carries `Key_GangTunnel` + `Key_GangBasement`, needed for his key-gated door links.
