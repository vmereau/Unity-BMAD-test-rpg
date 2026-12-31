# Player Origins and the Stripped Beat

> Status: first cut implemented (2026-11-16, `spec-player-origins`): pick panel in `MainMenu`, `Data/Origins/`,
> Brossard's belongings topic. Extended 2026-12-23: **Pickpocket** and **Pit Fighter** (`spec-pickpocket-and-fistfighter-origins`),
> and the belongings are now real and can be found (`spec-stolen-belongings-quest`, `Quests/StolenBelongings.md`): where this
> page says "no quest" or "never spawn", that decision is superseded. Shipped values: see *Origins*. Replaces the old "stripped beat / empty starting inventory" item
> deferred from `spec-area-1-arrival-escort-beating`, `-hut-briefing` and `-wardens-errand`.
> Story beats: **The Promise** → **Stripped** (narrative-design.md, Act 1). Event: event-001 (area-001).

## Intent

At a new game the player picks an **origin**: who the protagonist was before signing the Company contract. An origin
gives three things:

| Grant | Kept after arrival? |
|---|---|
| Small permanent stat bonus | **Yes** |
| Optional starting skill | **Yes** |
| Belongings: gold and origin items | **No**. Always taken on arrival |

The belongings are the bait. They travel with the player, on the convoy's wagon, and should be handed back at the camp. They never
are: the wagon goes to the docks, and what comes off it is counted as the Company's. Anyone in authority who is asked says so and tells
the player to forget it. (Until 2026-12-31 they were sent ahead on a baggage cart that everyone denied.) The player should come away understanding that the "starting gear" was a lure and
that they have been robbed. Only the stat bonus and the skill remain, because the Company can't take what's in their
head and hands.

The **Wretch** origin starts with nothing and loses nothing. For a Wretch, the "where are my belongings?" topic never
appears.

## Origins

The roster is open. Every origin with a bonus gets 10 points in all (base stats start at 10), so none is the better pick
on paper (the GDD is classless). Stats use the code names in `PlayerStats.StatType`: the
"vitality" bonus is **Endurance**.

| Origin | Stat bonus | Starting skill | Belongings (taken on arrival) |
|---|---|---|---|
| **Blacksmith's Apprentice** | Strength +5, Endurance +5 | Smithing (first tier) | Iron Ingot ×2, Tin Mug, 30 gold |
| **Joiner's Apprentice** | Dexterity +10 | Beginner Lockpicking | Whittled Figure, Wooden Bowl, Wooden Spoon, 20 gold |
| **Pickpocket** | Dexterity +10 | Beginner Pickpocketing | Lockpick ×3, Pewter Goblet, 10 gold |
| **Pit Fighter** | Strength +5, Endurance +5 | Beginner Fistfighting | Beer, Bread, Salt Pork, 25 gold |
| **Wretch** | none | none | none, so no belongings topic, no quest and no crate |
| *Later candidate:* Deserter | small Strength | — (or a basic weapon skill) | a sword, a soldier's coat, some gold |
| *Later candidate:* Poacher | small Dexterity | — | hunting bow, arrows, snares |

**First cut:** Blacksmith's Apprentice, Joiner's Apprentice, Wretch. **2026-12-23:** Pickpocket, Pit Fighter.

**Joiner's Apprentice** (confirmed 2026-11-16): a carpenter who did the fine work: cabinets, chests and strongboxes, including fitting their
locks. That explains the lockpicking (he knows how a lock sits in the wood and where it gives), and the Dexterity comes
from the fine handwork. It keeps the carpenter idea, and fits the camp's timber work. A plain locksmith's apprentice
would be the blunter alternative.

**Wretch:** nothing in exchange for now; starting with nothing *is* the intended design. A compensation (bonus, unique
lines, XP) may be revisited later.

The narrative premise ("a destitute young man fleeing a homeland at war") still holds. Every origin is someone with
nowhere else to go. The Wretch is the literal version of it, and the others had *something* left and put it on the
Company's wagon.

## Player flow

1. **Origin pick (new game).** Opened from the **New Game** entry of a start menu; the arrival sequence plays after the
   pick. A start menu doesn't exist yet (today a new game only starts on project launch or via
   `SaveSystem.RestartNewGame` from the death screen), so the menu is a prerequisite: its own spec, or part of the
   origins spec. The screen lists each origin with its stat bonus, skill and belongings.
   Belongings are listed under "On the Company's wagon:".
2. **Arrival.** Stats and skill are applied at once. The belongings are on the wagon: they never reach the
   player's inventory on the way. In the night camp Lorenz says that they are unloaded at the docks, and Sergeant Hartmann repeats it at the
   camp's gate.
3. **Asking.** After event-001 (`WorldFact_Arrival_Done`), NPCs in authority get a **"Where are my belongings?"**
   topic, shown only when the origin had belongings.
   - **First cut: Brossard only.** He is cold and final: everything on a Company wagon is the Company's. The player came in with
     what they're wearing and should forget it and think about their debt. His line alone has to make the theft
     clear.
   - *Later:* escort / gate guards ("Ask at the docks."), the storekeeper / Debt Manager (nothing in the ledger, but "lost"
     goods can be bought back on credit), and **Hobb**, who says it plainly: nobody ever gets back what was on the
     wagon.
4. **Close.** Since 2026-12-23: a journal quest (*Unloaded at the Docks*), since 2026-12-31 from the camp's gate on, closed by finding the
   crate in the warehouse cellar. Asking Brossard is optional and adds a note to it.

## Possible payoffs (later specs, not in the first cut)

- An origin item turns up **for sale** at the camp store or the black market, at a price the player can't afford yet.
  This is the proof the gear was stolen, and it gives the player an early goal ("buy back my father's hammer").
- The Company's false ledgers (staff house) list confiscated goods per arrival, as evidence for the Company-crimes ending.
- NPC lines that react to the origin (a smith recognising an apprentice's hands, a guard spotting a deserter).

## Data and implementation notes (for the quick-dev spec)

- **Origin data:** an `OriginSO` per origin (id, display name, description, stat bonuses, optional `SkillSO`, list of
  promised items + gold, shown on the pick screen only and kept for later payoffs, `hasBelongings` flag (false for the Wretch)).
- **Persistence:** the chosen origin must survive saves. Stat bonuses go into saved base stats and the skill into
  `PlayerSkills` (both already saved). The origin itself can be a `WorldFact_Origin_<Id>` set at new game, which also
  makes it readable by memory conditions and quests.
- **Topic gating:** the belongings topic needs "arrival done **and** origin had belongings". Either set a single
  `WorldFact_Origin_HadBelongings` at new game (simplest condition), or gate on each `WorldFact_Origin_<Id>`
  except Wretch. Prefer the single fact.
- **Belongings never reach the inventory on arrival.** Gold and inventory stay empty from frame one. `FactStock` puts the picked
  origin's `OriginSO.belongings` into the crate in the warehouse cellar, once.
- **Dev skip:** `Dev: Skip Arrival` must still apply a default origin (Wretch, or the last pick) so dev runs are
  consistent.
- Dialogue goes through `NPC:dialogue`. The screen goes through `ui:create` for sprites and the usual `UIScreenManager`
  rules.

## Decisions (2026-11-16)

- **Wretch:** no starting gear, stats or skills. That is the intended design for now; a compensation may come later.
- **Entry point:** New Game in a start menu → origin pick → arrival sequence.
- **Belongings:** never in the inventory on arrival (2026-12-23: in the cellar crate instead of only on the pick screen).
- **Belongings topic:** Brossard only in the first cut.
- **Roster:** Blacksmith's Apprentice, Wretch and a Dexterity origin with Beginner Lockpicking: Joiner's Apprentice (confirmed).
