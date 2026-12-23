# Faction rules

Cited by SPEC.md (CAP-1–CAP-11). All values are data. Faction names below are examples.

## Standings

| Standing | Set by | Player-facing effect | Derived tier |
|---|---|---|---|
| Hostile | Story act; enmity built into a faction (bandits, monsters) | Attacks on sight | Hostile |
| Shunned | Earned (witnessed murder, quest outcome) or derived (pair rule) | See *Shunned* | Neutral |
| Neutral | Default | Normal service | Neutral |
| Friendly | Authored act | Assists the player in fights | Friendly |
| Member (rank N) | Binding act / promotion | That rank's bundle | Friendly |
| Former member | Leaving, switching, expulsion | The story decides; re-admission is authored per transition | Neutral |

- **Effective standing** = the worse of the earned standing and the derived shunning.
- **Per-NPC overrides** (`NPCEntity._playerRelationship`) still sit on top of the derived tier.

## Membership

- **Membership is a set.** Each membership holds one rank. A sub-faction is a branch of its parent's ranks; joining it keeps the parent membership.
- **Joining needs an authored binding act** (quest step or dialogue choice). Before it, a warning lists what will close and offers a way out.
- **Leaving or switching:**
  - the faction becomes Former member;
  - its rank bundle closes;
  - earned items and skills stay.

## Faction-pair relations

Each pair has two independent switches, and authored story facts can change both at runtime:

| Switch | Effect |
|---|---|
| **Exclusive** | No dual membership. Joining one closes the other's join-chain quests (quests tagged as its join chain fail or stop being offered). |
| **Shuns members** | A member of A is derived-Shunned by B. Computed, never stored; leaving A lifts it. |

Faction-vs-faction hostility can also be authored to change by story fact (example: a camp that turns on another after a story event). Slice 1 ships the data only; NPC combat doesn't read it yet.

## Shunned

- **For every NPC of the faction:**
  - a one-line brush-off bark replaces its topics;
  - no trade;
  - no new quest offers;
  - the faction's restricted areas never grant permission.
- **Exceptions:**
  - the authority NPC's fine topic;
  - topics marked story-critical;
  - quests already in progress, unless tagged as a rival's join chain.
- **No partial flag.** Closing only some topics is done with per-topic conditions on membership. Example: the gang closes its smuggling offers to Company members and may keep trading.

## Crime

- **What counts:** the murder of a faction member, seen by a witness of the victim's faction → earned Shunned with that faction, the moment it's seen. Killing the witness afterwards doesn't undo it.
- **What doesn't:** an unwitnessed murder goes unpunished. Knockouts, brawls and theft stay local (existing confrontations).
- **Way back:** each faction may name an **authority NPC** whose fine topic clears the earned Shunned. The authority NPC's fine topic stays reachable while Shunned.
- **Expulsion:** a member who murders a fellow member becomes Former member and is earned-Shunned. The fine never restores membership.

## Ranks

- Each faction has its own ordered list of ranks, which can branch. There's no fixed count; aim for 3–4 for a full Area 1 faction.
- **Bundle per rank:**
  - title;
  - armor (given on an authored occasion);
  - merchant stock;
  - trainers;
  - quests;
  - areas.
- **Promotion:**
  - an authored NPC grants it, and the NPC can differ per rank;
  - its conditions live in that NPC's dialogue;
  - the NPC has a repeatable hint line ("Am I ready?").

## Gear

- Faction armor is given at ranks and other occasions. It's never in normal shop stock.
- Anyone owning faction armor can wear it.
- Other armor comes from the world (loot, finds, non-faction sources).

## Faction screen: show / never show

| Show | Never show |
|---|---|
| Factions known from the start (Company), others once revealed (by fact) | An undiscovered faction's name or details: it is a "? ? ?" card |
| Name, emblem, lore entries unlocked one by one (by fact) | Any NPC's membership |
| Named standing, once: in the list row, never repeated on the page | Secret faction relations |
| Member: rank title, ranks held | Future rank titles, promotion conditions |
| Shunned: cause + fix (e.g. "Murder witnessed. Pay the fine to <authority NPC>") | Any reputation value |

**Stats screen:** the current rank title per membership. Clicking it opens the Faction screen.

## Slice-1 data

| | Company | Gang |
|---|---|---|
| On the screen | From the start | "? ? ?" until the introduction fact |
| Join requirements | Osgar's chain (`ManagersBottle` → `WarehouseInventory` → `WarehouseCellar`) + `TitheBarnShortfall` (either ending) | Brann's chain (`CompanyPaper` → `GatePayment` → `GangNightRun`) |
| Binding act (join-chain tag) | Audience with Voss | Binding act with Brann |
| Rank 1 | Runner | Open |
| Authority NPC (fines) | Voss | Open |
| Pair switches | Exclusive with the gang. Company membership closes the gang's smuggling offers (topic conditions) | Exclusive with the Company |
| Lore | Basic placeholder entries | Basic placeholder entries |
