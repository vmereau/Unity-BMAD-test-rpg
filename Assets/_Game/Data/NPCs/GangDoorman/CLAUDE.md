# CLAUDE.md — Assets/_Game/Data/NPCs/GangDoorman

> Loaded when Claude accesses this NPC's data. Character sheet for Ketch — read it before writing any dialogue, memory or behaviour for this NPC.
>
> Accomplice "the door" in the smuggling chain (`docs/World/Quests/SmugglersTunnel.md` →
> GangDoorman, npc-022). Placed in StartingTown (spec-place-smuggling-accomplices).

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Ketch (one name only, like the gang's other men) |
| **Nickname / Known As** | Ketch; "the door" in Brann's dock tally |
| **Profession** | Brann's doorman: keeps the gang house deck, the hidden door behind the nets and the basement |
| **Faction / Affiliation** | Brann's Crew (`Faction_Gang`, combat and service faction since spec-faction-9, like Brann) |
| **Location** | Gang house deck by the hidden door 06–21; gang basement 02–03 (count with the Dock Guard); sleeps in a Mafia zone hut (`worker-hut-28`) |
| **Age** | Early 30s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Mercenary: loyal to whoever pays, no malice and no conscience about it |
| **Traits** | Big, slow to speak, literal, loyal for pay, stubborn |
| **Fears / Flaws** | Not quick and knows it; dozes on watch (Brann docked him two coin for it); afraid of Brann's ledger |
| **Desires / Goals** | Steady pay, a dry bed, no trouble he has to think about |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Flat, few words |
| **Tone** | Flat, unhurried; a quiet threat he never raises his voice for |
| **Vocabulary** | Few, plain words; short sentences and fragments ("Nets. Drying.") |
| **Quirks** | States the obvious as if it ends the matter ("Walls are dull."); passes decisions up to Brann ("If he wants you, he'll call."); speaks of himself through the door ("the door doesn't talk") |
| **Taboo Topics** | What's behind the nets, the basement, the tunnel, the money |

**Sample line:**
> "Nets. Drying. Nothing to see. Brann's inside if you want him. If he wants you, he'll call."

---

## Background

Ketch came to the camp on a work contract and was too big to be left hauling sacks. Brann saw a man who would
stand where he was put and not ask why, and now he keeps the gang's door for a cut of the count. He took the
Dock Guard's coin for the tunnel the same way he takes Brann's: without thinking about where it goes.

## Dialogue Writing Rules (NPC-specific)

- At most three short sentences per line, except when cornered (the Named line)
- Never threatens directly: he'll be "told to" stop you
- Doesn't lie cleverly: denies by stating something dull and literal

---

## Asset Reference

| Asset | Path |
|-------|------|
| Stats / equipment | `NPC_GangDoorman`: level 8, armour 15, 180 HP, 25 damage; `_startingEquipment` `Weapon_Axe` (no armour) |
| Own barks | 13 sets in `Barks/` (`NPC_GangDoorman._ownBarks`), texts in `_bmad-output/forge/generic-npc-voices/bark-lines.md` part 2; brush-off = the gang's shared set. Voice borrowed: `Voice_Male2_Sawyer` |
| Keys | `Key_GangTunnel` + `Key_GangBasement` in the scene instance's `InventorySystem` `_startingItems` (lootable after a knockout; lets him path through the locked doors). Both are **Heavy** pocket items (`PickpocketPockets`, Expert pickpocketing, spec-pickpocket-teaching-and-marks). Without `Key_GangBasement` the hidden door is a wall to him: at 02:00 he stops where his path ends, so no meeting is seen. SmugglersTunnel notes read `NpcLacksItemFact_GangDoorman_Key_GangBasement` / `_Key_GangTunnel` |
| Quest role | SmugglersTunnel accomplice "the door": memories `Mem_GangDoorman_Greeting`, `_Smuggling`, `_GateTally`, `_GateMeeting`; fact `DialogueFact_GangDoorman_Smuggling_Named` (also set by Brann's "I'll carry it." through `extraFacts`: accepting the run names him). GangNightRun: `Dialogues/Run/` ("Brann sent me.", `Mem_GangDoorman_Run`, from `DialogueFact_StashOwner_Run_Accepted` until the quest ends); `Run_Accepted` also closes his "What's behind the nets?" topic (`Mem_GangDoorman_Smuggling`) and swaps his greeting: `Mem_GangDoorman_Greeting` closes, `Mem_GangDoorman_Greeting_Run` (`Dialogues/Greeting/Start_GangDoorman_Greeting_Run`, "Nets. Drying. You know what's behind them. Don't say it out loud.") opens. He never blocks the hidden door (he stands 0.8 m from its hinge; it opens with `Key_GangBasement`) and sleeps through the run window (21–02). His brain is in `MeetingTrigger._extraRequiredNpcs` and `NPC_GangDoorman` in `RA_GangBasement`'s owners (`Scenes/STARTING_TOWN.md` → Smuggling route holders) |
| Scene | `StartingTown.unity` → scene-root `GangDoorman` (`NPC_base Variant` + `NpcRoutine`, no night torch). Routine: 06–21 Stand `NpcRoutineSpots/Spot_GangDoorman_Deck` (label `Deck`), 02–03 Stand `SmugglersTunnel/Spot_SmugglingMeeting` (label `Meeting`), 21–02 / 03–06 Sleep in `SmugglersTunnel/KetchBed` (owned by him, in `MafiaZone/worker-hut-28`) |
| KilledFact | `Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_GangDoorman.asset` (also `NPC_GangDoorman._killedFact`) |
| Ledger pointer (spec-faction-8-join-the-crew) | `Dialogues/LedgerPointer/` ("Anything for me?" → "Brann wants to see you. It's about his ledger. Don't make him wait."), `Mem_GangDoorman_LedgerPointer`: same gate as Brann's ledger (the three gang quests completed), one-shot (`DialogueFact_GangDoorman_LedgerPointer`), also closed by `DialogueFact_StashOwner_Ledger_Heard` / `QuestFact_CrewLedger_Failed` |
| Shunned access (spec-faction-8) | Ketch serves `Faction_Gang`: while it shuns the player only `Run` (GangNightRun) and `Smuggling` (SmugglersTunnel) stay, as QuestInProgress hand-ins |
