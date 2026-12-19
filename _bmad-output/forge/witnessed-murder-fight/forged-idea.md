# Witnessed murder → fight to the death (forged 2026-12-19)

Source: `docs/IDEAS.md` (Combat, 2026-12-17). Replaces today's rule (spec-faction-5: Shunned + fine at the execute, no reaction).
Target for an arena kill: `specs/spec-arena-fights/fight-rules.md` → Killing and death.

## Decisions

- **Murder** stays the player's execute of an unconscious NPC. It is **pending** from the execute until the fight settles.
- **Witnesses** = anyone who sees the execute, whatever the victim's faction.
  - **Personal friends** (`IsFriendlyByOverride`, e.g. Tam) never report and help the player. Faction members are plain witnesses.
  - A witness whose faction is the victim's enemy (without attack on sight) stays out of the fight. Gang and Company start Neutral, so both join.
  - **Trained / Expert** fight to the death. **Untrained** flee; once hit by the player they fight to the death.
- **Losing**: the player's 0-HP blow knocks him down; the nearest fighting witness walks up and executes him (new NPC stomp) with its own bark ("Die, you scum.").
- **Settling**: the murder is final when the fight ends (every living witness has lost the player) with any non-friend witness alive. No such witness left = **no crime**.
- **Every NPC killed during the murder fight** joins the pending murder; when final, each death is its own fine record.
- **Owners** of a record = the victim's catalog factions + the **law of the area** (Company in Area 1). Worker killed: Company. Gang member killed: gang and Company. Each owner is paid separately at its own authority; the record goes when no owner is left.
- **After final**: survivors return to their routines; owners shun the player until paid. No attack on sight. A member's murder still expels him.
- **Brawl ladder**: the area's law faction defends anyone inside its area (guards step in when a worker is hit). Nearby workers gather and watch a brawl like the arena crowd (lines, hit reactions): a generic version of `ArenaCrowd`.
- **Saving** is allowed during any fight or chase, the arena included. Save a small record (pending murder: witnesses / fleeing / dead; arena match: rung, fighter; NPC positions, health); on load, NPCs re-engage from there. No brain snapshot.

## Rejected

- Shun from the witnesses' factions: witnesses only report, victims + law own the crime.
- Shun stands after killing every witness: Valentin chose no witness, no crime.
- Report-to-authority step: escaping = the witnesses lose the player.
- Membership friends staying silent: a faction would become a murder licence.
- Plain lethal death on losing; survivors hunting on sight; one fine per fight; blocking saves; a full combat snapshot.

## Stories (order)

1. Save in combat (any fight / chase, arena included; record + re-engage).
2. Camp brawl response: area-law defense + generic spectators.
3. Murder fight: pending murder, witness reactions, flee, NPC execute of the player.
4. Fine records: per-death records, owners, per-owner payment, shun until paid.

1 and 2 are independent; 3 needs 1 and 2; 4 needs 3.

## Later

- Several authority NPCs per faction ("any authority member").
