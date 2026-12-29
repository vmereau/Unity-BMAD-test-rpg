# CLAUDE.md — Assets/_Game/Data/NPCs/GateGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Emil Maurer — read it before writing any dialogue, memory or behaviour for this NPC.
>
> Accomplice "the gate" in the smuggling chain (`docs/World/Quests/SmugglersTunnel.md` →
> GateGuard, npc-021). Placed in StartingTown (spec-place-smuggling-accomplices).

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Emil Maurer |
| **Nickname / Known As** | Emil; "the gate" in Rocco's dock tally |
| **Profession** | Company guard, night post at the wilderness gate |
| **Faction / Affiliation** | The Company (`Faction_Company`); secretly on the gang's payroll |
| **Location** | Wilderness gate 21–06 (Zoller holds it 14–21); sleeps by day in a garrison barracks bed |
| **Age** | Late 20s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Decent man compromised — takes a bribe for a reason he believes is good |
| **Traits** | Nervous, apologetic, soft-hearted, guilty, too honest a face for it |
| **Fears / Flaws** | Being found out (docked pay, or Rocco's men); his daughter dying before he can pay the healer; can't lie well |
| **Desires / Goals** | Keep money going home with the barges until his daughter is well, then get out of the gang's debt |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Says sorry for everything |
| **Tone** | Polite, anxious, apologetic even when giving an order |
| **Vocabulary** | Plain soldier's words |
| **Quirks** | Says "sorry" and "please" (no other guard does); blames the rules ("I don't make the hours"); repeats himself when cornered ("That's all. Please. That's all it is.") |
| **Taboo Topics** | The boats on the lake, the gang's money, his daughter (until cornered) |

**Sample line:**
> "Gate's shut till dawn. I'm sorry, I don't make the hours. Back to the tents, please."

---

## Background

Emil signed on with the Company to send a wage home to the kingdom, where his daughter lies sick with a fever
(no women or girls live in the encampment). The healer there asks more than a month of his pay. Rocco's people
found him on the night gate and offered five coin a boat to watch the road while the gang's boats slip by on the
lake. He carries nothing and touches nothing, and tells himself that makes it not quite a crime; the money goes
home with the barges.

## Dialogue Writing Rules (NPC-specific)

- Apologises, even when refusing or ordering the player off
- Never threatens; when cornered he pleads and gives in
- Mentions his daughter only once his part is out (the Named line), never in casual talk
- Always plays down his part: "I look at the road, that's all"

---

## Asset Reference

| Asset | Path |
|-------|------|
| Equipment | `_startingEquipment`: `Armor_CompanyGrunt` + `Weapon_ShortIronSword` (stats copied from `NPC_DockGuard`) |
| Quest role | SmugglersTunnel accomplice "the gate": memories `Mem_GateGuard_Greeting`, `_Smuggling`, `_GateTally`, `_GateKey`, `_GatePaid`, `_GateSkimmed`; fact `DialogueFact_GateGuard_Smuggling_Named` |
| After the report | `Dialogues/SmugglingAfter/` ("About Brossard.", repeatable): `Mem_GateGuard_SmugglingAfter`, unlocked by `DialogueFact_Warden_Smuggling_ReportedAll` (the player gave Brossard his name, he lost a month's pay) |
| GatePayment | `Dialogues/Gate/` ("Rocco sent me."): by day `Mem_GateGuard_Gate_Day` (waved off, hidden 21–06 by `HourWindowFact_Night_21_06`), at night `Mem_GateGuard_Gate` (pay 10 → `DialogueFact_GateGuard_Gate_Paid`, or 5 → `_Skimmed`; both `goldCost` rows). Either fact gates the evidence row "I handed you Rocco's coin myself." in his Smuggling topic |
| Bed / chest | `SmugglersTunnel/GateGuardBed` (barracks `Bunk_1`) and `GateGuardChest` at its foot, both owned by him; the chest holds a `Key_GangTunnel` copy, `ContainerTakeFact` → `WorldFact_Smuggling_GateGuardKeyFound` |
| Pocket | A second `Key_GangTunnel` in his inventory (`_startingItems`), a **Heavy** pocket item (spec-pickpocket-teaching-and-marks); the chest copy stays, so its evidence line still works. He can't reach either tunnel door (the cellar and hidden doors need other keys). SmugglersTunnel note reads `NpcLacksItemFact_GateGuard_Key_GangTunnel` |
| Scene | `StartingTown.unity` → scene-root `GateGuard` (`NPC_base Variant` + `NpcRoutine`, torch at night). Routine: 21–06 Stand `NpcRoutineSpots/Spot_GateGuard_Night` (wilderness gateway, camp side; label `Gate`), 06–14 Sleep in `GateGuardBed`, 14–21 Stand `Spot_GateGuard_Yard` (garrison yard by the well, off duty; label `Yard`) |
| KilledFact | `Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_GateGuard.asset` (also `NPC_GateGuard._killedFact`) |
