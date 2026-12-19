# Fight rules

## Flow

1. **Sign up.** The player talks to the organiser at the arena's entrance between 19:00 and 23:00 and pays the fee. A player the gang shuns is refused until he pays his fine.
2. **Walk-in.** The fighter leaves his routine, walks into the arena and waits there. In build 3 the spectators take their places at the same time.
3. **Challenge.** The player talks to the fighter. He checks the requirements: no armor worn, no weapon equipped. The player undresses himself; nothing is removed for him.
4. **Fight.** It starts from the dialogue, with fists only.
5. **End.** Win, loss or forfeit, below. The fighter returns to his routine.

## Endings

| Ending | Trigger | Fee | Also |
|---|---|---|---|
| Win | The fighter is knocked out | Returned, plus a bonus | The player may loot him as after any knockout. The quest completes |
| Loss | The player is knocked out | Lost | The fighter loots the player as after any knockout |
| Forfeit | The player draws a weapon or leaves the arena | Lost | The fight stops at once, and the fighter stops attacking |

After a loss or a forfeit the player can sign up again, paying again, as long as the window is open.

## Killing and death

- Killing a fighter during an arena fight (the execute stomp on a downed man) is a murder in front of the crowd, handled by the general murder fight (spec-murder-fight, shipped):
  - every spectator and every NPC who sees the stomp is a witness; trained fighters attack the player to the death, untrained ones flee (one the player hits turns and fights); personal friends and enemies of the victim's faction stay out;
  - if the player loses, the nearest fighter walks up and executes him ("Die, you scum.");
  - every NPC the player kills during that fight is one more murder;
  - when the fight ends with a witness alive, the murder is final; with every witness dead, there is no crime.
- At the final moment each death becomes a **fine record** (spec-fine-records), naming the dead man. Its owners are his factions and the law of the area: the Company owns every death in its camp (a worker's: the Company; a gang man's: the gang and the Company). Each owner shuns the player until it is paid at its own authority (Voss, Brann), with its own fine: the base for its first record, plus its per-death step for each further record it owns. A man who kills a fellow member of his own faction is expelled; nobody attacks him on sight.
- A fighter dead before his fight, by anyone's hand: his fight and quest are skipped, and the organiser says so in a line of his own. The next man is offered. If the champion is dead, the chain ends there.

## Saving

- Saving is allowed at every step, the fight included (spec-save-in-combat; this replaced the first rule, which blocked
  saving from the sign-up to the end of the fight). A load brings the match back to its step: the fighter waits in the
  ring, or fights again from where he stood at his saved health, and the crowd gathers.
- Reloading to retry a lost fight is accepted.
- A player knocked out can't save (anywhere): a load would stand him up before the winner robs him.

## During the fight

- Consumables are allowed for the player. Later fighters use them too.
- Parry, dodge, block and the kick all work as they do anywhere else.

## Consequences to keep

- The gold a fighter took stays in his inventory. Beating him later lets the player loot it back.
- A player gets up from a knockout with little health, so an immediate retry is a risk he chooses.
- Leaving gold in a chest before a fight is allowed play, not an exploit to block.
