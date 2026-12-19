---
id: SPEC-arena-fights
companions:
  - fight-rules.md
  - fighters.md
  - brownfield.md
  - ../../project-context.md
sources:
  - ../../brainstorming-arena-fights-2026-12-17.md
---

> **Canonical contract.** This SPEC and the files in `companions:` are the complete, preservation-validated contract for what to build, test, and validate. Source documents listed in frontmatter are for traceability — consult them only if you need narrative rationale or prose color this contract intentionally omits.

# Area 1 Arena Fights

## Why

A vision to realize. The player arrives in the camp as a nobody, finds the fight pit, and can earn money, experience and a name there with his fists. The pit is built but is only scenery. Fist combat has a three-hit combo, a block, a parry and a dodge, but no answer to an opponent who keeps blocking and nothing to learn. The arena gives skilled play a place to pay off: a player who fights perfectly can beat a stronger man without growing stronger himself.

## Capabilities

**Build 1: fist combat**

- **CAP-1**
  - **intent:** The player can learn a kick, a special attack that breaks the stance of an enemy who keeps blocking.
  - **success:** Unlearned, the kick does nothing. Learned, it costs stamina, and a kick that lands on a raised guard drains far more stance than a blocked punch and staggers an ordinary blocker. A kick taken by the player drains his stance and his stamina.
- **CAP-2**
  - **intent:** The player can learn fistfighting in tiers that make his fists cheaper, stronger and longer in combo.
  - **success:** Each tier measurably lowers the stamina cost of a punch or raises its damage. One tier adds a fourth attack to the unarmed combo: Mixamo "Cross Punch", the new finisher. Weapons are unaffected. Quicker attacks are explored here (a shorter recovery between hits against a 10–15 % faster clip) and ship only if they feel better in game.
- **CAP-3**
  - **intent:** The player can learn both skills from a trainer near the arena.
  - **success:** The trainer offers the kick and the fistfighting tiers for gold and learning points once the player has won his first arena fight, and not before.
- **CAP-4**
  - **intent:** Fighters get harder by fighting better, not only by having more health and damage.
  - **success:** Each fighter plays the style in `fighters.md`. The champion kicks a player who keeps blocking, uses the fourth hit, uses a consumable, and presses a player who backs off or starts to heal.

**Build 2: the arena**

- **CAP-5**
  - **intent:** At dusk the player can sign up for his next fight with the organiser at the arena's entrance, for a small fee.
  - **success:** The organiser offers only the next man on the ladder, only between 19:00 and 23:00, and takes the fee on agreement. Without enough gold, the fight is not offered. While the gang shuns the player, the organiser refuses him until his fine is paid.
- **CAP-6**
  - **intent:** The fighter walks into the arena and waits, and the player starts the fight by talking to him.
  - **success:** The line that starts the fight is available only when the player wears no armor and has no weapon equipped. Otherwise the fighter says what is wrong, and the player can fix it and talk again.
- **CAP-7**
  - **intent:** Every fight ends in a clear win, loss or forfeit, with the stakes in `fight-rules.md`.
  - **success:** All three endings pay or take exactly what `fight-rules.md` says, put the fighter back in his routine, and let the player sign up again while the window is open.
- **CAP-8**
  - **intent:** The player climbs a ladder of three fighters, then faces the champion, as a chain of quests.
  - **success:** Each win opens the next man and completes that fight's quest, which pays its XP once. A man already dead is skipped: his quest is not offered, and the organiser has a line for it instead. The same holds for the champion, whose death ends the chain. Beating the champion ends the chain, and no further fight is offered. Progress survives save and load.

**Build 3: the crowd**

- **CAP-9**
  - **intent:** Selected NPCs from nearby come to the stands and react to the fight.
  - **success:** During a fight the selected NPCs stand at their places in the stands, play watching animations, and comment with barks on events such as a hit, a kick or a knockout. None of them joins the fight. Afterwards they go back to their routines.
- **CAP-10**
  - **intent:** Some NPCs acknowledge the player as the new champion.
  - **success:** After the last win, at least three camp NPCs have a line about it. Nothing else in the world changes.

## Constraints

- Arena fights end at a knockout. A fighter can still be killed, and that is a witnessed murder: see `fight-rules.md` → Killing and death. Faction standing never becomes Hostile.
- Skill comes first: every fighter, the champion included, can be beaten without learning any skill.
- No XP farming: XP is paid once per man knocked out and once per quest.
- No one else may join an arena fight, on either side, whatever his faction or friendship.
- The Company tolerates the pit while the men can work the next day. No guard treats an arena fight as a crime.
- No invisible walls: the ring's limit is a rule, not a collider.
- Only men live in the camp. No NPC line may put a wife, daughter or mother there.
- Nothing about a specific fighter in code: fee, purse, style and tools are data, so a later fight needs no new code.
- Clips from Mixamo: the kick is "Male Thrust Kick With The Rear Foot", the fourth hit "Cross Punch". Any Meshy generation needs the user's approval of plan and cost first.

## Non-goals

- Betting by the player on other men's fights.
- Rematches, challengers or a title defence.
- The Arena Fighter's companion role and his debt quest. Only his place on the ladder and his teaching ship here.
- A scene or fight with the Kingpin.
- Weapon fights, group fights or fights against beasts in the pit.
- Changes to the pit's model or the boss's compound.
- The witnessed-murder fight itself (witnesses attack, a lost fight ends in the player's execution, escaping leaves him Shunned). It is a separate, general spec (`docs/IDEAS.md` → Combat). Until it exists, a kill in the ring follows today's murder rule: Shunned by the victim's factions, with a fine.

## Success signal

On a new game, the player goes to the pit at dusk, pays the organiser, is turned down by the waiting worker until he takes his armor off, and beats him for his fee and a bonus. He learns the kick from the Arena Fighter, then breaks that same man's guard with it two fights later. He loses once to the champion, is robbed, comes back the same evening, wins, and takes his gold back from the man's pockets while the stands shout.

## Assumptions

- Fistfighting has two tiers. Beginner: cheaper stamina and a little more damage. Expert: the fourth hit and more of both.
- The kick can knock down a target whose stance reaches zero, as axes and two-handers do.
- The trainer opens after the first win (the user said "maybe").
- "No weapon" covers a bow and a shield, and an equipped weapon counts even when sheathed.
- The Kingpin is the old barber-surgeon of `spec-area-1-boss-compound`, above Brann.
- A fee paid for a fight that never starts is lost when the window closes.
- Saving is blocked during a fight. Loading drops the fight and restores the saved gold.
- "Some NPCs" acknowledging the champion means at least three.

## Open Questions

- None left for the ladder (amounts and names: Decisions → Ladder).

## Decisions

- **Work hours (user, 2026-12-18):** the camp's working day ends at 19:00 and its bedtime moves from 21:00 to 23:00, so
  19:00–23:00 is a free evening. Workers and civilians only: guards and toll collectors keep their watch shifts. Story 4
  applies it to its own cast (organiser, first fighter); the rest of the camp moves in a separate spec, before story 7.
- **Fight 1 (user, 2026-12-18):** fee 10, bonus 15 (a win returns 25).
- **Names (user, 2026-12-18):** the organiser is **Silas**, the first fighter (the worker who needs the money) **Ebb**, a
  new NPC.
- **Armor (user, 2026-12-18):** "no armor" means nothing in the Armor or Helmet slot, work clothes included; rings and
  the necklace are allowed. "No weapon" means nothing in the Weapon or Offhand slot (bow, shield, torch).
- **Trainer (user, 2026-12-18):** the Arena Fighter is **Jean**, Neutral, at the fighters' bench by day and by the
  crowd's fire at night (no bed). Once the first fight is won he teaches the Kick for 50 g, Fistfighting Beginner for 50 g
  and Expert for 120 g (LP from the skills), and +1 / +5 Strength on the default curve up to a base 40. Before the win he
  brushes the player off.
- **Ladder (user, 2026-12-18, story 6):** fighter 2 is **Gorm**, a Company quarryman; the champion is **Cassius**, the
  Kingpin's man. Fee + bonus = purse: Ebb 10 + 15 = 25, Gorm 20 + 30 = 50, Jean 30 + 50 = 80, Cassius 50 + 100 = 150. Each
  fight is its own quest given by Silas, started when the fee is paid, paying 50 / 100 / 150 / 250 XP once on the win. Gorm
  and Cassius stand at their spots, no bed. A man dead before his fight is skipped (Silas says a line instead); the
  trainer Jean opens on any arena win.
- **Payout (user, 2026-12-18):** the purse (fee + bonus) is paid by the organiser after the win, through a one-shot
  topic and a player reward, not by the fight itself.
- **Champion lines (user, 2026-12-19, story 8):** Old Hobb, Aldric and Jean each get a one-shot topic about the new
  champion, unlocked by Cassius's won fact (not his death). Text only, no recording for now.
  Extended the same day: Gorm, Cassius and Ebb too; Ebb's line depends on whether the player gave him his fee back.
