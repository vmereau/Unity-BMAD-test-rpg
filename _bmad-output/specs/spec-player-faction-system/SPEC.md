---
id: SPEC-player-faction-system
companions:
  - faction-rules.md
  - brownfield.md
  - ../../project-context.md
sources:
  - ../../forge/player-faction-system/forged-idea.md
---

> **Canonical contract.** This SPEC and the files in `companions:` are the complete, preservation-validated contract for what to build, test, and validate. Source documents listed in frontmatter are for traceability — consult them only if you need narrative rationale or prose color this contract intentionally omits.

# Player Faction System

## Why

A vision to realize. The game's core fantasy is the Gothic 1/2 feel: a nobody earns a place in a group through quests, and a choice that matters closes doors. Today the player cannot belong to anything. The Area 1 Company and gang trust chains already behave as a join fork, but through hand-written facts, and the GDD defers faction standing. The genre's top complaint is a choice that changes little, and no game in it has a faction screen. So membership must change access visibly, and a discovery-gated Faction screen is a deliberate differentiator. The roster is undesigned story content, so the mechanics must work for any set of factions.

## Capabilities

- **CAP-1**
  - **intent:** The player holds one named standing with each faction (Hostile, Shunned, Neutral, Friendly, Member at rank N, Former member), changed only by authored acts.
  - **success:** Every faction resolves to exactly one standing at any time. Only an authored action, a witnessed murder (CAP-6) or a fact-driven pair rule (CAP-3) changes it. Standings survive save / load.
- **CAP-2**
  - **intent:** The player can join, leave and switch factions, and join sub-factions, only through authored quest or dialogue acts, holding several memberships unless a pair is exclusive.
  - **success:**
    - Joining exclusive faction B while a member of A is refused.
    - Leaving makes the faction Former member, and every earned item and skill stays.
    - A sub-faction membership keeps the parent membership.
    - No menu can change membership.
- **CAP-3**
  - **intent:** Story facts can change, at runtime, the relation between two factions: whether membership is exclusive, whether one shuns the other's members, and whether they are hostile to each other.
  - **success:** Setting the authored fact flips Exclusive or Shuns members in play, without restarting the game. Leaving the shunned faction lifts the derived shunning with no cleanup quest. Faction-vs-faction hostility can be authored as fact-driven data, but no NPC combat reads it yet.
- **CAP-4**
  - **intent:** NPC behavior that reads the Hostile / Neutral / Friendly tier follows the player's standing, and the player's combat faction never changes.
  - **success:**
    - Joining any faction never makes another faction attack on sight.
    - Members and Friendly NPCs of a faction assist the player in fights through the existing friendly assist.
    - Per-NPC overrides still win.
- **CAP-5**
  - **intent:** A faction that shuns the player refuses them service but not the story.
  - **success:** For a Shunned faction:
    - its NPCs answer with a brush-off line instead of their topics, and refuse trade and new quests;
    - its restricted areas never grant permission;
    - its authority NPC's fine topic, topics marked story-critical, and quests already in progress (except a rival's join chain) still work.
- **CAP-6**
  - **intent:** A witnessed murder of a faction member makes that faction shun the player until a fine is paid to its authority NPC.
  - **success:**
    - A murder seen by a witness of the victim's faction sets that faction to Shunned, even if the player then kills the witness. An unwitnessed murder, a knockout, a brawl or a theft does not.
    - Paying the fine clears that Shunned.
    - A member who murders a fellow member is expelled (Former member, Shunned), and paying the fine does not restore membership.
- **CAP-7**
  - **intent:** Designers can set standing, grant a rank and set membership, and can gate content on standing, rank and membership, with the existing authoring tools.
  - **success:** Dialogue choices, memory conditions, quest parts, talk openers and shop stock can test "standing is X", "rank ≥ N in F" and "member of F". The Quest Explorer validator lists their setters and readers.
- **CAP-8**
  - **intent:** Each faction defines ordered, branchable ranks. Each rank pays a bundle (title, armor, merchant stock, trainers, quests, areas), and an authored NPC grants it.
  - **success:**
    - Granting a rank changes the title and opens that rank's stock, trainers, quests and areas.
    - A rank's armor arrives through an authored occasion, never from a normal shop.
    - The UI shows no promotion condition anywhere.
- **CAP-9**
  - **intent:** The player can open a Faction screen showing only what their character has discovered.
  - **success:**
    - Each undiscovered faction shows as a "? ? ?" card with no name or details. An authored fact reveals it.
    - Each discovered faction shows its name, emblem, unlocked lore entries and named standing, plus the rank title and ranks held when a member.
    - A Shunned card names the cause and the fix.
    - No NPC membership, secret relation, future rank or promotion condition appears.
- **CAP-10**
  - **intent:** The stats screen shows the player's current faction rank and title.
  - **success:** The line reads the current title for each membership (or nothing when unaligned). Clicking it opens the Faction screen.
- **CAP-11**
  - **intent:** In Area 1 the player can join either the Company or the gang (a minor faction) at its lowest rank, but not both.
  - **success:**
    - **Company:** finishing Osgar's trust chain (`ManagersBottle` → `WarehouseInventory` → `WarehouseCellar`) and Reeve Pell's `TitheBarnShortfall` opens the audience with Voss. Voss warns, listing what will close, and the player can back out. Accepting makes the player a Company **Runner** (rank 1), with entry armor.
    - **Gang:** finishing Brann's trust chain (`CompanyPaper` → `GatePayment` → `GangNightRun`) opens a binding act with Brann. It has the same warning, back-out, rank 1 and entry armor.
    - **Either way:** joining one closes the other's binding act. Joining the Company closes the gang's smuggling offers, while the gang's other topics follow their own conditions.
    - **Faction screen:** the Company shows from the start. The gang is a "? ? ?" card until the player is introduced to it. Both have basic lore entries.
    - **Fines:** Voss is the Company's authority NPC.
    - **Migration:** `CompanyPaper`'s side rule reads membership instead of hand-written facts, with unchanged player-facing behavior.

## Constraints

- Roster-agnostic: no faction, rank or relation identity in code. All of it is data.
- No reputation number anywhere, visible or hidden.
- The player's combat faction stays `Faction_Player`; tiers are derived from standing.
- Systemic crime never produces Hostile. Hostile comes only from story acts or enmity built into a faction.
- Derived shunning is computed, never stored. Effective standing = the worse of earned and derived.
- Shunned has no partial form. Closures finer than a whole faction are per-topic conditions on membership.
- Leaving a faction never removes earned items or skills.
- Faction armor is never in normal shop stock, and no armor has a wear restriction.
- Promotion conditions and future rank titles never appear in UI. Every promotion NPC has a repeatable hint dialogue.
- An unaligned player must have non-faction routes to comparable power. Faction access is a shortcut, not a gate on power.
- Rules for standing transitions, pair switches, Shunned and the UI: `faction-rules.md`. Existing systems to reuse: `brownfield.md`.

## Non-goals

- Double agent or cover membership (a separate quest-level system).
- NPC reactions to the armor worn (disguise). The data must not block it later.
- Workers' Ring, Independents, switch offers and sub-faction content. The data must allow them; no content ships.
- A wear restriction or faction armor sold in shops.
- Murder making a faction Hostile.
- NPC combat that reacts to runtime changes in faction-vs-faction hostility (slice 1 ships only the data path).
- The GDD update (separate `gds-gdd` task).

## Success signal

On a new game:

1. The player finishes Osgar's chain and Pell's quest, hears Voss's warning listing the gang offers that close, and accepts.
2. The stats screen shows "Runner", and the Faction screen shows the Company as Member and the gang as "? ? ?" or as revealed.
3. Brann no longer offers smuggling work or his binding act, and no Company or gang NPC ever attacks on sight.
4. The player murders a Company guard in front of a Company witness. Company NPCs then brush the player off, and the Faction screen says to pay the fine to Voss.
5. The player pays Voss and is served again.
6. Every state above survives a save and load.

A second run joins the gang through Brann instead, and Voss's audience is closed.

## Assumptions

- Paying the fine returns standing to what it would otherwise be (Neutral, Member or Former member). The source's "time or a quest → Neutral" predates the revision that dropped murder → Hostile.
- Standing, rank and membership conditions are computed fact types, saved through `SaveSystem`, and the Faction screen is an `IScreenPanel` tab (see `brownfield.md`).
- Dev saves from before this feature need no faction-state migration.
- The fine amount is faction data, with its value set at implementation.
- Only the binding acts (Voss's audience, Brann's binding act) carry the join-chain tag. Osgar's and Pell's quests stay open after joining the gang, as `CompanyPaper`'s rule already does (Osgar knows nothing of the smuggling).
- `TitheBarnShortfall` counts when completed by either ending (Venn reported or Pim blamed).
- The gang's join mirrors the Company's: Brann's chain opens a binding act with Brann.

## Open Questions

Answered by story 8 (spec-faction-8-join-the-crew):

- Rank 1 is "Carrier", the entry armor is `Armor_GangLeathers` "Reinforced Work Clothes", and the binding act is Brann's ledger ("Write it.").
- Brann is the gang's authority NPC (fine 40 + 20).
- Any of four beats reveals the gang: accepting Brann's first errand, the start of `SmugglersTunnel`, or taking either of Brann's tallies.
