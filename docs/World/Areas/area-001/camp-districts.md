# Camp districts: names, looks and landmarks

> **Status, 2026-12-27: build steps 1 to 3 are in the game (names, marks, signpost, landmarks, fire props, trade signs, each district's own huts and ground). Step 4 is a proposal.** Goal: a player with no marker knows which part of the camp they are in,
> and can find a part from its description. The quest texts in [quest-directions.md](quest-directions.md) use the names and landmarks of this page.

![Camp plan](camp-districts-map.jpg)

The tents outside the arrival gate (box F on the plan) are a placeholder: they are not a district.

## Why the player gets lost

- **One wood everywhere**, before step 3. The home huts, the East Court, the Warren, the Shelves and the gang's huts all use the same two wood materials and the
  same board roofs. Their shapes differ, but from the lanes you see the same brown wall.
- **"By the fire" says nothing.** The worker half has five fires that looked alike before step 2. The fire of the Wretches'
  Corner is **14 m** from the player's own.
- **Nothing showed the names** before step 1. The valley map draws the camp as an empty shape with one word in it: *Fort*.
- **Some names are our working names.** *Player's Zone* and *Mafia Zone* must never reach the player.

What works already: the buildings with **slate roofs** (Company side, canteen, warehouse, gang house) stand out, and so do the fort and the arrival towers.

## Four cues for each district

1. **A landmark above the roofs**, seen from the lanes around it.
2. **Who built it, with what, and how well it is kept** (`spec-camp-districts-lore-looks`). One common wood for the whole camp: a colour of wood per district was tried and taken back the same day,
   because nothing in the story explained a green or a black quarter (the user's word).
3. **A thing at its fire**, so that no two fires look the same.
4. **The Company's tally mark** at each way in, on nothing else (not on every hut: the user's word, 2026-12-27). Looking at one shows the district's name. The Company counts its men by district and brushes the mark on with
   limewash: plain shapes, since most workers can't read. It explains itself, and it costs very little to make.

## The worker half

| | District | Where | Landmark above the roofs | Walls and roofs | At the fire | Tally mark |
|---|---|---|---|---|---|---|
| **A** | **Washing Yard** (was *Player's Zone*, then *Kettle Yard*) | North of the square, beside the warehouse ramp | Two **washing lines** high between the huts: over the way in from the square, and by the water | The oldest huts, worn but looked after: a few new boards nailed in flush, sackcloth tied over leaks. One log hut | The big iron **kettle** on its tripod | A shirt on a line |
| **B** | **Wretches' Corner** | Just inside the arrival gate, on the left, under the rock | The plank **shelf** with rooms cut in the rock; a crooked **pole with pale rags** | The sick and the indebted build with what the camp throws away: boards missing, holes in the roofs, sagging ridges, props, rags over the gaps | Two bare logs and a **water barrel** | One stroke, crossed out |
| **C** | **The Warren** | Behind the canteen, against the west wall | An **ox skull** on a tall pole at the canteen way in; huts on **stilts**, plank bridges, the lookout | They ran out of room and each man added a floor with what he found: boards of all sorts, old doors and wattle as wall, braces, patches. Two log huts, built by the timber workers | The **straw heap** | A ladder |
| **D** | **East Court** | East of the square, through the gap in the log wall | A **cartwheel** on a pole over the gateway, with the lantern | The timber workers bring logs home: round **logs**, roofs of rough **bark**; big stacks of firewood | A **cartwheel** standing on a wood stack behind the log seat; no pot | A wheel |
| **E** | **Pitside** (was *Mafia Zone*) | East end, between the East Court and the fight pit | The boss's **slate-roofed house** on its rubble base | The gang takes the best: tight straight boards, a stone footing, hoods over some doors, **tar** on the feet of the posts only | A **joint of meat** on an iron spit, proper benches; no pot | Scraped off: only the patch is left |

From the worst kept to the best: B, C, A, D, E. The landmarks, marks and fires tell the districts apart from afar; the building tells whose it is from near.

**Fixed points between them:** the **stage** on the square, the **canteen** (the only slate roof west of the square, smoke all day), the **warehouse ramp**, the
**arrival towers** and the **inner gate**.

## The Company half

These buildings are large and few, so each only needs **one trade sign** on its wall (built: tavern, store, forge, sick house). They are objects, not writing; looking at one shows the building's name.

| Building | Where | Sign |
|---|---|---|
| The Short Measure (tavern) | Fort road, the largest roof | A tin measuring cup |
| Company store | First on the right after the inner gate | A pair of scales |
| Forge | Behind the store, on the same lane | A horseshoe and a hammer |
| Timber yard | By the wood gate, at the west wall | The saw stage is enough |
| Sick house | At the back of the timber yard | A white cloth on the porch post |
| Garrison | South end of the fort road, under the bell tower | The bell tower is enough |
| Staff house | Inside the garrison yard | The barred pay hatch, with a lamp |
| Stoneworks | Left after the inner gate, by the quarry gate | The derrick is enough |
| Tailor | Company yard, on the left past the quarry road | A pair of shears, part of the house: no name shown yet |

## Two helpers in the world

- **A post on the square** (built, at the stage's north-east corner) with one board per direction, each with its mark (shirt, stroke, ladder, wheel, the scraped patch, and
  cup and fish for The Short Measure and the docks). Looking at a board shows where it leads. Hobb sends the player to it ("How do I find my way around the camp?").
- **The camp on a map.** The valley map stays as it is. A second map, *Plan of the camp*, shows the districts, the marks and the main buildings. It is drawn by the
  same script (`Tools/UI/build_map_art.py`) and needs no new code. It could hang in the canteen and be sold by the storekeeper.

## Rules

- One name for each place, the same in dialogue, journal, glossary and map.
- A new hut takes its builders' way of building and its district's state of repair. Log huts may stand in the Warren and the Washing Yard, never at Pitside. No district borrows another one's landmark.
- Company red stays the Company's: no district uses red.
- A difference needs a reason in the story: who lives there, what they can get, how they keep it. Never a tint for its own sake. No bright colours, no written signs, no glow.
- The Shelves keep their "no tarps" rule.

## Build order

1. **Names, marks and the post: done** (`spec-camp-district-names-marks-post`; data `camp-marks.json`, tool `Tools/World/Place Area 1 Camp Marks`). The quest texts can follow at once.
2. **Landmarks, fire props and trade signs: done** (`spec-camp-district-landmarks`, same data file and tool; [the plan as approved](camp-landmarks-plan.jpg); moved before the wall values on the
   user's word).
3. **Wall values: done**, and grown into new huts, woods and ground for each district (`spec-camp-relief-east-court-ground`, `spec-camp-district-huts-and-ground`;
   [camp-ground-and-huts.md](camp-ground-and-huts.md)). The woods were replaced by differences in building and repair (`spec-camp-districts-lore-looks`).
4. **The camp map.**

![District looks, before and after](camp-districts-looks-before-after.jpg)

Each step ends with captures from the lanes, in colour and in greyscale.
