# Quest directions: rules and audit

> **Status: proposal, 2026-12-27. No quest text is changed yet.** Place names come from [camp-districts.md](camp-districts.md). People have the names of
> [naming-rules.md](../../naming-rules.md), already in the game.

## Where the text has to be

The Journal page shows the entries reached so far, plus the description of **the next open step**. It never shows the quest's own description. So:

- a quest **with steps** gives the direction in the **step description**;
- a quest **with no steps** gives it in the **start entry**. Today that is the arena quests, *A Place in the Company*, *Ink, Not Chalk*, *Five a Boat*,
  *Something for the Shakes* and *Strange Note*.

## Rules

1. **Who or what + place + something to see + how to get there from a known point.**
2. **Known points:** the stage on the square, the arrival gate, the inner gate, the canteen, the warehouse ramp, the fort. Nothing else counts as known.
3. **"By the fire" is never enough.** Name the district and what stands at that fire.
4. **If the person moves, give the hours** and both places.
5. **What the player must find out stays hidden,** but the text says where to start.
6. The hero's voice, two or three short sentences. The giver says the same direction once in dialogue.

## Audit: 34 quests, 26 to rewrite

**Fine as they are (8):** Shut the Door, Rats on the Shore, The Snare Line, Left in the Meadow, One Calf Short, Before the Count, Counted Once More, and What Was Sent
Ahead (vague on purpose).

| Quest | What is missing | Proposed text |
|---|---|---|
| A Pair of Crutches, The Sweepings, What Zoller Took | Where the Corner is, which fire | *Walter sits on a log by the fire in the Wretches' Corner. It's just inside the arrival gate, under the rock, where men sleep on a plank shelf.* |
| What Zoller Took (Zoller) | Where the fishing spot is | *From nine to midnight Zoller fishes alone. I go out by the quarry gate and follow the road to the stream, then the stream down to the lake.* |
| The Snoring Guard | Where the East Court is | *The bunkhouse is in the East Court: from the stage, through the gap in the log wall, under the cartwheel. It's the long hut on the right.* |
| Lighter Work, step 1 | Three places, no directions | *Stefan works on the quarry floor. Marten's shop is in the timber yard, by the wood gate. The sick house is behind it, with a white cloth on the porch.* |
| Lighter Work, step 2 | Where the staff house is | *The staff house is in the garrison, at the end of the fort road, under the bell tower. It's the one with the barred pay hatch.* |
| Lighter Work, step 3 | Which bank | *The archway is at the foot of the fort's rock, across the road from the garrison. A guard stands beside it day and night.* |
| The Warden's Errand | No route to any of the four sites; where Brossard is | *Quarry: out by the quarry gate, then the road east. Wood camp: out by the wood gate, then west. Farm: through the fields gate, below the fort. Hunting camp: over the bridge, then north past the ruins.* Report: *Brossard stands by the inner gate during the day, near the stage.* |
| A Place in the Company | Where Brossard is | Add to the start entry: *He's by the inner gate during the day.* |
| Ten in the Box, Softer Than Stone, The Old Fighter, The Champion | Where the pit and Florian are | *The pit is by the lake, at the east end of the camp, past Pitside. Florian has his table outside its gateway.* |
| Five a Boat | Where the gate is, and that Emil is there at night only | *The wilderness gate is at the lake end of the camp, beside the gang house. Emil stands there from nine in the evening until six.* |
| Food for Fabien | Two gang places that sound alike | *The gang house is the big lodge on the lake shore, raised on rubble, next to the wilderness gate. From six in the evening Rocco is at the gang's fire in Pitside, two minutes away.* |
| Ink, Not Chalk; Company Paper | Where Rocco is, and when | *By day he's in the gang house on the lake shore. From six in the evening he's at the fire in Pitside.* |
| Something for the Shakes, Down at the Docks, Company Paper | Where the tally room is | *The warehouse is at the top of the long ramp beside Kettle Yard. Basile's desk is in the tally room, at the dock end.* |
| Bigger Than It Looks | Where the side room is, and how to look for the other end | Keep the mystery. Add where to start: *The cellar is under the warehouse, and its side room is on the dock side.* |
| The One That Floated Off | Where the quay and the tavern are | *The quay is behind the warehouse, on the river. In the evening Jordi is at The Short Measure, the tavern on the fort road.* |
| The Other End of the Saw | Where the timber yard is | *The timber yard is by the wood gate: through the inner gate, then right. Sylvain is at the big saw.* |
| The Sealed Passage | Where the south face and Krantz's hut are | *The door is in the quarry's south wall, across the floor from the road. Krantz's hut is by the sledge.* The goat track needs a landmark: check on site. |
| Counted Twice | Where the barn, Vogel and the threshing floor are | *The barn is the biggest roof on the farm, below the fort. Vogel guards the fields gate, on the way there.* Later: *Aldo's canteen is the slate roof beside the stage.* |
| Strange Note | Where Aldo is | *Aldo cooks in the canteen, the slate roof beside the stage.* |
| A Bowl of Soup | Where Tonio is | *Tonio serves at the canteen, the slate roof beside the stage.* |
| Bread, Onion and Pork; Something New | Which fire can cook | *The cauldron under the canteen's porch will do.* |

Every line is checked in the scene before it goes in (route walked, hours, what is seen from where): these were written from the scene's coordinates.

## Texts outside the quests

- **Dialogue:** 35 lines send the player somewhere. The ones to change say "by the fire", "the Corner", "the gang's tent" or "down there" with nothing else
  (Marten, Gerrit, Hobb, Aldo). Hobb's are recorded.
- **Glossary:** *My hut* (names the Player's Zone), *Walter*, *Pascal*, *Ansel*, *Night guard*, *Wretches' perch*. New place entries: Kettle Yard, Wretches' Corner, the Warren,
  East Court, Pitside, canteen, The Short Measure, garrison, timber yard, sick house, Company store.
- **Quest template and commands:** `QUEST_SPEC_TEMPLATE.md`, `/quests:design` and `/quests:audit` get the rules above, so new quests follow them.
