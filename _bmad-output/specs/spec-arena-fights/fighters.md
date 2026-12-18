# Fighters and the men around the pit

## The ladder

Health and damage rise with each rung. Tools are added, and each man teaches one thing.

| Rung | Man | Style | Tools | What beats him |
|---|---|---|---|---|
| 1 | Ebb, a worker who needs the money | Wild swings, rarely blocks, leaves openings | None | Parry and punish |
| 2 | Gorm, a heavy quarryman | Slow, and his hits break the player | None required | Dodge, don't block |
| 3 | Jean, the Arena Fighter | Patient, guards well | At least one of: kick, fourth hit, consumable | Break his guard, with the kick he teaches |
| Champion | Cassius, the Kingpin's man | Complete, few openings | Kick, fourth hit and consumable | All of the above, without retreating |

**The champion's reactions:** he kicks a player who keeps blocking. He closes in and attacks when the player backs off or starts to heal.

**Fighting tiers (spec-arena-fights-3-fighter-ai):** each man's style is a tier asset (`Data/Entities/CombatStyles/`):
worker and quarryman **Untrained**, the Arena Fighter **Trained** (blocks, drinks, kicks a long-held guard), the champion
**Expert** (all tools, presses retreat and heals). Health, damage, stance and combo length (champion 4, with fists) stay on
each man's own NPC data.

## Characters

- **The Arena Fighter, Jean** (`narrative-design.md`, `Data/NPCs/Jean/`): veteran, still active. Looks brutish and is not. Rude, direct and cold at first, respectful once the player has proved himself. The Kingpin holds his winnings, so he cannot go home to his wife in the Kingdom. He is the **trainer** for the kick, fistfighting and Strength (up to 40), the third opponent, and a later companion.
- **The champion, Cassius** (`Data/NPCs/Cassius/`): a gang member close to the Kingpin, early 30s. Arrogant, has never lost, calls the player "labourer"; meant to be disliked.
- **Fighter 2, Gorm** (`Data/NPCs/Gorm/`): a Company quarryman in his late 30s, slow-spoken and proud, fighting to pay his brother's passage north.
- **The organiser:** works for the Kingpin. Takes the fees and watches from the arena's entrance.
- **The Kingpin:** runs the gang and the pit, and watches from his box. No role in this spec.
- **Spectators:** selected NPCs from nearby, workers and off-duty guards. Some guards bet; this shows only in barks.
