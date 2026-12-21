# Boss Compound Concepts — reference captures, prompts and build brief

> Read when generating or judging a boss compound artwork (B1–B8), or before building the compound.
> Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the guard post,
> whose pieces model the build copies: `GUARD_POST_CONCEPTS.md`; the ground: `GROUND_CONCEPTS.md`.
> Spec: `spec-area-1-boss-compound`.

The gang boss's ground is the dry shelf above the fight pit's south rim, against the inner palisade
(`Area1_Blockout/TentCamp/MafiaZone`, around (50, 13)). Before this pack it was a graybox: a house stretched to
11.5 m on posts (`BossHouse`, over the old `BossGarden` deck), a deck on 5.5 m stilts standing in the pit
(`BossOverlook`), one stair and an L of rough decks shared by the boss and the crowd (`BossApproach`,
`ArenaSpectatorPlatforms`), and a kit paddock (`Outskirts/EastPaddock`, 138,000 triangles). Nobody uses it yet: no
NPC, spot, bed, restricted area or quest fact stands there. This pack fixes its look before the build: eight
captures with temporary massing shapes, one image-to-image prompt per capture, and the facts the build must keep.

---

## The place

- **Who lives here.** The man who runs the gang and the pit, above Brann: the camp's old barber-surgeon. He patched
  the fighters, learned who owes whom, and now takes a cut of every fight and every pipe smoked in the camp. No NPC
  yet: the place only has to read as his.
- **Who built it.** The gang, from the Company's own timber skimmed off the warehouse. Better than any hut (a plank
  floor, shingles, a real door, shutters), plainer than the canteen, mismatched and never inspected: boards of two
  ages, a porch post that was a pier pile.
- **One stair, as in the graybox.** A side stair climbs from the mafia square to a landing on the bank. North of
  the landing runs the crowd's stand; south of it, four steps up, a gate closes the boss's porch. The landing is
  where a doorman will stand (a bench and a cask are his); the house has a real door behind the gate. Everyone who
  comes to watch a fight walks past the boss's gate.
- **The house.** 8 × 4.8 m on the shelf, back to the palisade. A hall where the gang reports (a table and two
  benches, a rubble hearth, the surgeon's chair under the window, a shelf of clay jars) and a back count room (a
  real bed, an iron-bound strongbox).
- **The box.** A roofed deck stepping out over the pit's south rim from the hall's north door, hung on braces from
  the rock: the boss's high-backed chair, a bench, an announcer's rail with an iron triangle to start a fight, a
  fire basket on each front corner.
- **The rail.** The crowd's stand on the pit's west rim: two rough tiers of offcuts on posts, a rail toward the
  pit. Public, like the stair and the landing.
- **The physic garden.** Behind the house, ringed by the black rocks: raised plank beds of healing herbs and of
  smoke-leaf (the pipe leaf the gang sells), mushroom logs in the rocks' shade, a drying shed on the house's east
  gable with leaf bunches hanging from poles, a rain barrel, a bench. A notched log leans against the rocks
  outside, from the lakeside: the thief's way in.
- **Off limits:** everything behind the gate (the porch, the house, the box, the garden), at all hours.
- **At night** the lantern on the gate post is lit, the hearth shows in the hall's window, both fire baskets burn over the pit
  and a candle stands in the drying shed.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **House walls and roof**: how it reads against the huts (one wood, rough boards) and the canteen (squared posts,
   tight planks, shingles): which boards, how mismatched, shingles everywhere or patched with boards.
2. **The box**: a board roof on posts as captured, or a canvas awning; how the braces meet the rock; the rail.
3. **The boss's chair and the announcer's rail**: how much they stand out before it stops being a labour camp.
4. **The rail (stand)**: two plain tiers as captured, or rougher (logs, crates, mixed heights).
5. **The landing and the gate**: two posts and a lintel with a plank leaf as captured, or lighter; how the boss's
   side is told from the crowd's side on one deck; the house door.
6. **Beds and drying shed**: plank beds or wattle; how the leaf bunches hang.
7. **The plants**: how healing herbs, smoke-leaf and mushrooms read without bright colour.
8. **How much dressing** in the hall and the garden.
9. **Night**: four warm lights (lantern, hearth, two fire baskets) or fewer.
10. **Ground**: how worn the garden's paths are, and whether the bank under the stand is bare or grassy.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Boss compound/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Boss compound/`).
4. The look is set: **B8 (the landing and the gate), kept in the first round, is the reference.** Add it as a
   second reference image to every view generated from now on and append this sentence to the template's second
   line:
   `The second image is a material and construction reference only: copy its wood, roofs and carpentry, never its camera, its layout, its plants or its objects.`
5. **B5 is an interior** and **B7 is the night view**: each replaces the template's sixth line, as given under the
   view. For B5 also delete the fifth line (`Ground materials…`): there is no ground in the room.
6. Fill the verdict log at the end.

In every capture the tall log palisade, the black and grey rocks, the earth banks, the pit's floor, the trees, the
board huts and the buildings beyond are real. Every smooth single-coloured shape is a temporary massing
placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat mid-brown walls | Plank walls: the house, its gables, the porch's skirts, the drying shed's end |
| Flat grey-brown slabs | Roofs: the house, the porch, the box, the drying shed |
| Grey boxes | Rubble: the house's sill course, the hearth and its chimney |
| Light orange-brown boxes, slabs and poles | Carpentry: decks, stairs and their rails, posts, braces, the gate's posts, lintel and leaf, the house's door leaf, tables, benches, chairs, the bed frame, shelves, drying poles, the garden's bed frames, bench and fence |
| Light orange-brown lying cylinders; the long one leaning on the rocks | Mushroom logs; a notched climbing log |
| Pale yellow cylinders | Barrels: the rain barrel in the garden, a cask on the stand |
| Off-white flattened balls | Sacks |
| Off-white slabs | A straw mattress on the bed; a sheepskin on the boss's chair |
| Dark brown boxes | Crates; in the garden the long one is a stack of split firewood; the thin dark slab on each bed is its soil |
| Small dark-red cylinders | Clay jars and bottles |
| Bright mid-green low slabs | Healing herbs: low leafy plants |
| Dark green tall blocks | Smoke-leaf: waist-high broad-leaved plants |
| Ochre hanging strips | Bunches of drying leaf |
| Small tan balls | Brown mushrooms |
| Black boxes and balls | Iron: the strongbox, the fire baskets on their brackets, the hanging triangle, a pot, a mortar, a bucket |
| Small yellow boxes | Lights: the gate lantern, the coals in the fire baskets, a candle |

NPCs are hidden in the captures (in edit mode they stand in a T-pose).

---

## Template (same for all eight views)

Keep every line **verbatim**; only `{VIEW}` changes (and the sixth line for B5 and B7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the black and grey boulders, the board huts with their plank roofs and the buildings in the distance are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings, and add no object where the input shows none: paint no plant, pot, planted bed, sack, barrel, crate, jar, log or piece of furniture that the view description does not name.
{VIEW}
The place is the house of the gang boss of a trading company's labour camp, an old barber-surgeon, on a shelf above a fighting pit. The flat mid-brown walls are plank walls: squared posts of pitch-stained dark oak with the frame showing, horizontal weathered planks of two ages between them, some paler where a board was replaced, vertical boards in the gables. The flat grey-brown slabs are roofs: split wooden shingles on the house, grey and weathered, patched with rough boards; rough overlapping boards on the porch, the box and the shed. The grey boxes are rough local rubble bound with clay. The light orange-brown boxes, slabs and poles are camp carpentry in weathered wood, heavier than it needs to be: plank decks on posts, plank stairs, pole rails, slanted braces. The black shapes are blackened iron. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no half-timbered infill, no glass windows, no upper storey, no towers, no signboard, no banners, no heraldry, no carved ornament, no skulls, no fresh or new-looking timber, no flowers, no bright blossoms, no lawn, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

The fourth line names only what every view shows. Plants, beds, hanging leaf, sacks, barrels, jars and furniture
are named **in the view paragraphs that show them and nowhere else**: in the first round that line listed them all,
and they were painted into views that had none (see the verdict log).

The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim. The ground bans differ in one point: "no flower beds"
is replaced by "no flowers, no bright blossoms", because this place has planted beds.

---

## Views

### B1 — From the mafia square (the look-setting view)

Input: `refs/B1 from the mafia square ref.png`. Save as `B1 from the mafia square.png`.

```
View at eye level from the gang's square, looking east at a grassy bank about three metres high. In the middle one plank stair with pole rails climbs from the left up to a plank landing on tall posts at the top of the bank. From the landing, to the right, a few steps rise through a gate of two heavy posts and a lintel, an iron lantern on its post, to the roofed porch of the boss's house: the west gable of a plank house under a shingled roof, a heavy plank door standing open on the porch, a pole rail along the porch's edge. On the landing by the gate stand an old cask and a short bench. Left of the stair the crowd's stand runs along the top of the bank: a long rough plank deck on posts with pole rails, a bench, a crate and a cask at its far left end. Behind the stair's top, further back, the board roof of the box on its posts with a black iron fire basket at its corner. Grey lichened boulders sit in the bank under the stand. In the right foreground the corner of a board hut, which stays; behind it the tall log palisade closes the right side. The dark-brown blocks lying in the foreground are log seats round a ring of fire stones and stay as they are. The ground of the square is bare trampled earth, worn darker toward the foot of the stair; the bank is coarse grass, bare and muddy where feet have cut beside the stair. The pale yellow cylinders are old oak casks with rusted iron hoops, the dark brown box on the stand a plain plank crate, the small yellow box on the gate post an iron lantern, unlit. Under the landing, the stair and the stand there is only the grass of the bank and their bare posts: no leafy plants, no plants in pots, no planted beds, no jars, nothing stored. Nothing hangs from the rails or the roofs.
```

### B2 — From the pit floor

Input: `refs/B2 from the pit floor ref.png`. Save as `B2 from the pit floor.png`.

```
Low view from the floor of the fighting pit, looking up and south at its rim. Above the tall black rocks in the middle hangs the box: a plank deck stepping out over the rock on three slanted timber braces, with a pole rail, four posts and a low roof of rough boards; on each front corner a black iron fire basket on a bracket, cold; under the roof a hanging triangle of bent iron bar; behind the rail the back of a heavy chair and a small stand with a clay jar. Behind and left of the box, the shingled roof of the house. On the right the crowd's stand runs along the top of the grassy bank: a rough plank deck on long posts with a pole rail; where it meets the house, small in the distance, the landing with the gate to the boss's porch. The black rocks and the grey lichened boulders at their foot stay exactly as they are. The floor of the pit in the foreground is churned grey-brown mud with small stones and scuffed boot prints; the bank on the right is coarse grass, worn bare in streaks. The small dark-red cylinder is a stoppered clay jar. No chimney and no garden show in this view: no smoke, no plants, no planted beds, no bunches hanging from the box. The floor of the pit is empty mud from edge to edge: no tables, no benches, no stairs or ladders down the bank, no barrels, no sacks, no crates, no logs, nothing stored. The posts of the stand end on the grassy bank.
```

### B3 — The garden

Input: `refs/B3 the garden ref.png`. Save as `B3 the garden.png`.

```
View from inside the walled garden, looking west along its beds toward the house. In the foreground two long raised beds of thick planks filled with dark soil and low healing herbs run away from the viewer; at the right edge a third bed of waist-high smoke-leaf. Between the beds, narrow paths of bare trodden earth. At the end of the paths stands the drying shed against the house's east gable: a low roof of rough boards on two posts, open toward the viewer, with three poles of brown leaf bunches hanging under it, a work bench with a clay jar and an iron mortar, a plank door into the house, and two full sacks on the ground at its left. Above the shed roof, the plank gable of the house under its shingles. Right of the shed an old rain barrel with a small iron bucket beside it, and behind it the plank steps and the roofed deck of the box with its chair and rail. On the left a low fence of sharpened stakes and a stack of split firewood, and behind them the tall log palisade, which stays. The ground between the beds is dark trodden earth; along the fence, the shed posts and the bed frames grow tufts of coarse grass, nettles and dock leaves; a puddle of wet mud under the rain barrel. The healing herbs have small dull-green leaves in dense clumps and a few pale seed heads. The smoke-leaf has broad drooping dull-green leaves on thick stems, yellowing at the bottom; the hanging bunches are the same leaf dried brown, tied with twine. The barrel is old oak with rusted iron hoops, the sacks rough undyed linen, the dark boxes plain plank crates.
```

### B4 — Inside the box

Input: `refs/B4 inside the box ref.png`. Save as `B4 inside the box.png`.

```
View from inside the box, under its low board roof, looking north-west over the fighting pit. The floor is wide worn planks. In the left foreground stands the boss's chair seen from behind and beside: heavy squared timber with a high plank back and plain arms, a worn sheepskin on its seat. Right of it a small stand of rough planks with a stoppered clay bottle. A pole rail on posts runs along the edge of the deck; from the roof at the right hangs a triangle of bent iron bar on a chain, and at the far right corner a black iron fire basket on a bracket, cold. Beyond the rail, below, the round floor of the pit: churned grey-brown mud ringed by grassy banks and boulders. On the left across the pit runs the crowd's stand: a rough plank deck with benches, a pole rail and a cask. The board huts, the palisades, the rocks, the big timber house by the water and the river in the distance stay exactly as they are. The pale yellow cylinder on the stand is an old oak cask. No sacks and no other goods on the stand; nothing stands on the floor of the pit.
```

### B5 — The hall

Input: `refs/B5 the hall ref.png`. Save as `B5 the hall.png`.

Replace the template's **sixth line** (`Overcast sky…`) with:

```
Interior, dim: cold grey daylight falls in through the small window on the left and the doorways, the corners stay in shadow. Unlit hearth. Muted earthy palette: dark wood browns, soot blacks, stone grays, dull clay reds; no saturated colors, no glow.
```

View paragraph:

```
Interior of the hall, one low room, seen from its corner by the entrance. Plank walls on squared posts, an open roof of pole rafters and the underside of the shingles, a floor of wide worn planks. In the middle of the far wall stands a rubble hearth with its chimney breast rising through the roof, a soot-black iron pot at its foot. Right of it a heavy trestle table with a bench on each side. On the right wall two plank shelves of stoppered clay jars and small bottles, dusty, each different. In the left foreground the surgeon's chair seen from behind: a heavy plain timber armchair with worn leather straps on its arms, and beside it a small work stand with two clay jars, a folded linen cloth and a bone-handled razor. On the left wall a small window with a propped plank shutter. In the far wall left of the hearth a doorway opens into a second room: the corner of an iron-bound chest on its floor, and through a further door the green of the garden beds, which stay as they are. The floor is planks from wall to wall: no grass, no earth and no weeds inside the room.
```

### B6 — Overview

Input: `refs/B6 overview ref.png`. Save as `B6 overview.png`.

```
High view from the north-east over the south rim of the fighting pit, whose round muddy floor fills the lower right. In the middle, against the long log palisade, stands the boss's house seen from above: a shingled gable roof with a rubble chimney, a lower board roof over the porch at its far end and another over the drying shed at its near end. In front of the house the board roof of the box steps out over the black rocks on slanted braces, a black fire basket on each front corner, plank steps down to the garden on its left. On the left, inside a ring of black rocks, the garden: four raised plank beds, two of low healing herbs and two of tall smoke-leaf, a bench, a rain barrel, a stack of firewood along a low stake fence, short rotting logs with mushrooms at the foot of the rocks; outside the rocks at the bottom left, a notched trunk leans up against them. On the right of the house a plank landing on posts joins everything: one plank stair with pole rails comes up to it from the square, a few steps with a gate of two posts and a lintel lead from it to the house's porch, and from it the crowd's stand runs away along the pit's bank: a long plank deck on posts with a rail, benches, a crate and a cask. The huts, the fire ring with its log seats, the big dark hall, the palisades, the buildings and the stacked stone blocks beyond stay exactly as they are. Inside the garden the paths between the beds are bare trodden earth and the corners coarse grass; the bank under the stand is rough grass worn bare in streaks; the square is bare trampled earth with a darker worn line to the foot of the stair. The healing herbs are low dense clumps of small dull-green leaves, the smoke-leaf waist-high plants with broad drooping dull-green leaves. The pale yellow cylinders are old oak barrels, the off-white balls by the shed full linen sacks, the small tan balls brown mushrooms, which grow only on the short logs inside the garden. Nothing stands on the floor of the pit and nothing is stored on its banks.
```

### B7 — Night, from the pit gap

Input: `refs/B7 night from the pit gap ref.png`. Save as `B7 night from the pit gap.png`.

Replace the template's **sixth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Three small warm lights only: a low fire of coals in each of the two iron fire baskets on the front corners of the box, and a little hearth light in the house's window behind it. Their orange light falls a few metres on the box's posts and rail, the top of the black rocks and the nearest mud, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, ` from the last line. View paragraph:

```
View at night from the gap in the pit's bank, looking south across the empty fighting floor. Straight ahead above the tall black rocks hangs the box: a roofed plank deck on slanted braces with a pole rail, a fire basket burning on each front corner, the dark shape of a high-backed chair under the roof, an iron triangle hanging. Behind it the house as a dark shape under its shingled roof, a little warm light in one small window. On the right the crowd's stand runs along the top of the bank, empty and dark: a plank deck on long posts with a rail, a crate and a cask at its near end; far along it, by the house, a gate of two posts. On the left, far away above the rock tops, only the dark tops of a few tall leafy plants show, and a notched trunk leans against the rocks at the far left. The birch trees on the left, the hills, the stone tower and the timber house in the distance stay as they are, dark against the sky. The floor of the pit is churned mud with a dull wet sheen and scuffed prints. The floor of the pit is empty from edge to edge: no planted beds, no plants, no logs, no mushrooms, no barrels, no crates, no furniture, no heaps of straw. Nothing hangs on the palisade. No lantern on the stand.
```

### B8 — The landing and the gate

Input: `refs/B8 the landing and the gate ref.png`. Save as `B8 the landing and the gate.png`.

```
View from the plank landing at the top of the stair, looking south-east at the gate of the boss's house. The floor in the foreground is the landing's wide worn planks, with a pole rail on the right; in the right foreground an old cask, and beside it a short plank bench: the doorman's place. Ahead, four plank steps rise through a gate of two heavy squared posts and a lintel, an iron lantern on a bracket on the left post, its plank leaf standing open inside. Behind the gate the roofed porch: a plank floor, a pole rail on the right, a board roof on posts, and in the house's plank gable a heavy plank door on blackened iron strap hinges, standing open. Above the porch roof the gable of vertical boards under the shingles. On the left, past a pole rail, grey boulders on the rim of the pit, and beyond them the box: a roofed plank deck on slanted braces over black rock, with a pole rail, a hanging iron triangle and a black iron fire basket on its near corner. On the right the grassy bank falls away to the tall log palisade, which stays. Far left, the lake and its shore stay as they are. The cask is old oak with rusted iron hoops. Nothing grows on the landing and nothing lies on its planks: no plants, no straw, no jars.
```

---

## Build brief (facts the build keeps)

Measured on the site on 2026-12-03 and on the massing used for the captures (world coordinates, x east, z north).

| What | Value |
|------|-------|
| The shelf | Flat at y 3.9 over x 47..64, z 10..16; it falls west to y 3.0 at x 44 and y 0.6 at x 42 (the square). North edge about z 17.5 over x 50..55, then the pit's rock wall down to y −0.3 by z 18. Rim rocks reach y 4.5 at (48, 15), (52, 16), y 4.4 at (53, 15) |
| Inner palisade | On z 9, its camp face about z 9.3. **Top y 6.0–6.1 over x 40..45, y 7.0 over x 46..48, y 8.5–8.7 over x 49..54**; it turns south at x 55–56 (`outer-fence-4`). East of x 56 the shelf is open to the south |
| House | x 46..54, z 9.8..14.6 (8 × 4.8 m), floor y 4.05 on a rubble sill, walls to y 6.45, ridge along x at z 12.2, pitch 24°, **ridge y 7.52**, eaves 0.35 m, chimney top y 8.2 at (50.8, 11.2). The gap to the palisade is closed by boards at both ends |
| Rooms | Hall x 46..51, count room x 51..54, plank partition on x 51 with a door at z 13.2..14.2 and the hearth (0.65 × 1.4 m) on its hall side at z 10.5..11.9 |
| Doors (1.0 × 2.1 m) | West gable z 11.7..12.7 (from the porch; the only one with a door leaf: the project's door, so it can be locked later); north wall x 49.8..50.8 (to the box); east gable z 12.9..13.8 (count room to the drying shed) |
| Windows (0.8 × 0.6 m, sill 1.2 m) | North wall x 47.2..48 (hall) and x 52..52.8 (count room) |
| Inside | Hall: table 1.8 × 0.8 m at (48.5, 11.1) with two benches; surgeon's chair at (47.6, 13.8) under the window with a stand east of it; two jar shelves on the south wall x 46.5..47.9. Count room: bed 2 × 1 m along the south wall, strongbox at (53.45, 11.6), a small table, a crate |
| Porch | x 41.95..46 (as built; 44.4..46 in the first brief), z 9.8..14.6 at y 4.05 on posts (ground 2.9–3.6), board roof sloping west from y 6.4, pole rails on its south and west edges, plank skirts under the deck. Entered from the north only. **Widened and opened on 2026-12-21** (below) |
| Gate | In the porch's north end, on z 14.6: posts at x 44.46 and x 45.94, lintel underside y 6.15 (2.1 m clear), 1.4 m wide, leaf open inward along the west rail; lantern on the west post at y 5.45. Four risers of 0.19 m from the landing (z 14.6..15.5) |
| Landing | Deck x 40..46, z 15.2..18 at y 3.3 on posts (ground 0.6 at x 40, 3.6 at x 46); rails on its south and west sides and on the east side toward the pit; open to the stand on the north (x 44.2..45.8 level, x 42.4..44.2 up two risers to the back tier). Doorman's bench at (43.3, 15.5), cask at (42.2, 15.6); a stand spot for a future doorman at about (44.6, 16.0) facing north-west |
| The stair | One, 1.6 m wide, x 40..41.6, from the square at about z 22.2 north of the landing up to its north-west corner at z 18: 14 risers of 0.2 m, pole rails on both sides |
| The box | Deck x 49.5..54.5, z 15.4..18.9 at y 4.65; four risers of 0.15 m from the hall's north door (x 49.7..50.9, z 14.6..15.4); three braces from the deck's front down to the rock; rail 1.0 m; board roof 5.5 × 4.2 m, y 7.2 (south) to 6.7 (north), its south edge over the house's north eave (y 6.3); chair at (52, 16.55); bench along the west rail; triangle at (53.05, 18.85); fire baskets outside the rail at (49.3, 18.95) and (54.7, 18.95), top y 5.7 |
| Garden steps | From the box's east side, x 54.5..55.4, z 15.6..16.6, three risers down to y 4.0 |
| The rail (stand) | Front tier x 44.2..45.8 at y 3.3 (level with the landing), back tier x 42.4..44.2 at y 3.8, z 18..27, two risers between them; rails toward the pit (y 4.3) and at the back; posts to the ground (y 2.0 at x 42.4, about y 0.2 at x 45.8, on the bank, not the floor) |
| Drying shed | Lean-to on the east gable, x 54..56.2, z 9.9..14.5, roof y 6.25 → 5.75; three drying poles at y 5.5; bench 0.6 × 1.8 m at (54.4, 11) |
| Garden | x 56..62.5, z 10.8..16.8 inside the rocks. Beds (frame top y 4.2): herbs x 57.2..60.4, z 10.9..12.0 and z 12.8..13.9; smoke-leaf x 61.2..62.4, z 11.0..14.2 and x 57.6..60.6, z 14.7..15.8. Bench at (59.55, 16.6). Rain barrel at (56.55, 14.75). Firewood 1.8 m long at (57.4, 9.85). Stake fence on z 9.4, x 56.3..59.3, 1.3 m high. Mushroom logs round (62.5, 15.7) |
| Thief's way | A notched log from the lakeside ground at (66.6, 0.7, 17.6) up to the rock top at (64.4, 4.3, 17.1) |

Constraints:

- **No way over the inner palisade.** West of x 48 its top is only 2–3 m above the porch floor. Nothing a player
  can stand on may come within reach of it (except the porch's south rail, accepted by the user on 2026-12-21, below), the house's eaves stay
  out of reach from every deck and rail (the box's roof covers the house's north eave), no prop stands against the
  south wall. Prove it with a jump test in Play (run and jump from every rail but the porch's south one, roof edge and
  bed toward z 9); if a spot fails, close it with something the player can see: no invisible walls in the game. The
  house's south eave (y ≈ 7) stays out of reach from the porch's south rail (top 5.05, jump reach about 6.6).
- **Nothing stands on the pit floor** (y −0.8, x 47..58.5, z 17.5..30.5): the box hangs on braces, the stand's
  posts stop on the bank. `Area1_Blockout/FightPit` (rocks, gap posts) is not touched.
- **The rim rocks decide the box's height**: its deck stays at y 4.65 and its underside clears y 4.5.
- **The square stays open**: the stair's foot at (40.8, 22.2) is 5 m south of `worker-hut-28 (2)`; the gang fire
  and its log seats at (32, 17.5) keep their place. Nothing is built in front of `worker-hut-26`.
- **One way in.** The gate on the landing is the only walkable way to the porch, the house, the box and the garden
  (the thief's log aside). The house door is the project's door prefab, unlocked in this build; lock, key and the
  doorman NPC are later specs.
- **The ground is not cut.** The house sits on the shelf as it is; posts and the sill take up the fall at its west
  end.
- **Restricted area** `RestrictedAreas/RA_BossCompound`: boxes over the gate's steps, the porch, the house, the box and
  the garden; owners `NPC_StashOwner` and `NPC_GangDoorman`, all hours. It must not reach the landing, the stand,
  the stair or the square.
- **Harvestables**: `Harvestable_HealingPlant` instances in the two herb beds (count to fix at the build).
  Smoke-leaf and mushrooms are dressing.
- **Removed by the build**: `MafiaZone/BossApproach`, `BossHouse`, `BossGarden`, `BossOverlook`,
  `ArenaSpectatorPlatforms` and `Outskirts/EastPaddock`.
- Doorways at least 2.1 m high and 1 m wide, steps under 0.3 m.

### Ground brief

The plot lies outside every zone of `camp-ground.json`; terrain today is Grass on the shelf, Rock on the banks,
Mud in the pit. No clutter piece or decal is on it.

- **Zones (new, Ask First for their grass):** `boss-shelf`, x 44..65, z 9.3..17.5, ground `grass` (the house and
  decks cover most of it; grass shows at the wall feet and in the garden's corners); `pit-west-bank`, x 37..46.5,
  z 10..28, ground `grass` on the bank with the worn lines below.
- **Worn lines (trodden):** square to the stair, (33, 18.5) → (37, 21.5) → (40.8, 22.6), 2 m wide; the garden's main path from the box steps,
  (55.6, 16.1) → (56.8, 14.3) → (56.6, 12.4) → (56.6, 10.6), 1.5 m; between the herb beds, (56.8, 12.4) →
  (60.8, 12.4) → (60.8, 14.4), 1.5 m.
- **Wet spots:** the rain barrel (56.55, 14.75), radius 1.0; the foot of the stair (40.8, 22.8), radius 1.0.
- **Clutter anchors (piece paths, fixed at the build):** the firewood stack, recipe `wood`; the drying shed's
  sacks, recipe `goods`. No fire stands on the ground (the baskets hang over the pit), so no ash.
- **Decal routes:** prints on the square line (id `boss-stair-walk`); a puddle on each wet spot.
- **Not here:** ruts (no cart reaches the bank), stony ground.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| B1 from the mafia square | 2026-12-03 | Yes, first version | A redo grew a second staircase to the boss's house and was dropped; the first version is used. **Carry:** the stair, landing and stand, weathered grey-brown wood, the fire basket on a pole. **Ignore:** broad-leaf plants, clay pots and a planted bed under the landing; leaf bunches hanging on the stand |
| B2 from the pit floor | 2026-12-03 | Yes, second version | Redone with the fixed prompt: the pit floor is empty. **Carry:** the box on three slanted braces over the black rock, its board roof on round poles, baskets on brackets, the grassy bank with bare streaks, the stand's long posts ending on the bank. **Ignore:** a hut on the stand at the right |
| B3 the garden | 2026-12-03 | Yes | **Carry:** the look of the whole pack (user: "look and vibe from B3 and rest is great"): plank beds held by stakes, low herb clumps, tall smoke-leaf yellowing at the bottom, brown bunches under the shed roof, sacks, the rain barrel with its puddle, the crossed-stake fence, boot prints in the paths. **Ignore:** the box's hanging placeholders left unpainted on the right |
| B4 inside the box | 2026-12-03 | Yes | **Carry:** the chair with its sheepskin, the plank stand and bottle, the triangle on a chain, the basket on its bracket, worn deck planks. **Ignore:** sacks on the stand; a black placeholder left hanging in the middle |
| B5 the hall | 2026-12-03 | Yes | **Carry:** rubble hearth, trestle table and benches, jar shelves, the strapped chair with the work stand and razor, open rafters, the strongbox through the door. **Ignore:** grass growing on the floor at the right (the ground paragraph, now dropped for this view); candles on the hearth stone |
| B6 overview | 2026-12-03 | Yes | **Carry:** the layout reads: house, box, landing, stand, garden in its rock ring. **Ignore:** firewood laid as a ring round the garden, mushrooms and logs outside the rocks, a straw heap and a red pot on the bank |
| B7 night from the pit gap | 2026-12-03 | Yes, first version | Not redone. **Carry:** the two fire baskets and the hearth window as the only lights over the pit, the box's silhouette. **Ignore:** herb beds, a mushroom log and straw on the pit floor; a palisade and hanging bunches on the left; a lantern and goods on the stand |
| B8 the landing and the gate | 2026-12-03 | Yes, the reference | **Carry:** the gate posts and lintel with the lantern, the porch, vertical-board gable, steep shingles, the box beyond, the doorman's bench and cask. **Ignore:** weeds growing through the landing, straw and jars by the bench, the lit lantern by day |

### Round 1 (2026-12-03): why plants appeared where there are none

The template's materials line listed every object of the place (herbs, smoke-leaf, hanging bunches, mushrooms,
sacks, barrels, jars, garden beds), so each view was told about all of them and painted them wherever it found
room: under the landing (B1), on the pit floor (B2, B7). The image model did what the prompt said. Fixed above:
the template now names only walls, roofs, rubble, carpentry and iron; everything else is named in the views that
show it, and B1, B2 and B7 say what is **not** there (an empty pit floor, bare posts under the landing). B2 was
redone with it and came out clean. B1's redo invented a second staircase and B7 was not redone: their first
versions stand, read without the plants under the landing (B1) and without anything on the pit floor (B7).

### Changed by the user on 2026-12-21

- **The cellar's stair is gone** (`spec-gang-cellar-seal-and-porch-extension`): the hall's floor is whole, without the
  opening or its three rails; the gang corner's cellar is reached from the smoke den only.
- **The porch is widened** west to x 41.95, onto the den's back wall, with a strip x 41.95..44.57, z 14.6..15.2 out to
  the landing, so its deck and roof hide the rubble of the den wall and of the cellar passage's cap. A rail on the west
  edge and beside the gate's steps; the skirt ends in the den wall's top; the roof falls from 6.87 at the
  house to 6.57 at the west edge. The restricted area has one more box over the strip.
- **The porch is open over its deck** (`spec-boss-porch-rails`): the plank screens on the south side (ground to roof)
  and on the strip's north side (1.9 m over the deck) are cut at the deck. Their boards stay under it (`Skirt_South`
  down to the ground, `Skirt_North` down to the landing's deck), and pole rails 1 m high stand over it (`Rail_South`,
  `Rail_Strip`). The landing's south rail runs on to the strip (x 41.95). The user accepted two jumps that the screens
  used to stop: from the south rail onto the inner palisade (top 6.0, 0.6 m away), and from the landing's cask and
  bench over the strip's rail onto the porch, past the doorman (the porch stays restricted).

### Changed by the user on 2026-12-17

- **No thief's log and no mushroom logs.** The log was built with the east shore and taken out again ("not right in my
  view"), so the garden has no second way in. `Pieces/MushroomLogs` is removed from the scene's instance only: the prefab
  and its script still hold it, so placing the compound afresh brings it back.
- **The bench** (`Pieces/GardenBench`) stands at (61.8, 15.8), turned 46°, and the ground behind it was raised to y 3.9.

### Decided by the user on 2026-12-03

- **Look:** as B3, B8, B5, B4 and the second B2: horizontal weathered planks on squared posts, vertical boards in
  the gables, grey split shingles patched with boards; the box under a board roof on three slanted braces; a plain
  heavy chair with a sheepskin; two plain tiers for the stand; a gate of two posts and a lintel with a lantern;
  thick plank beds held by stakes; five night lights (two fire baskets, hearth, gate lantern, shed candle).
- **Pipeline:** generated prefab + place command. **Pieces:** `House`, `Porch` (with the gate), `Landing`, `Stair`,
  `Stand`, `Box`, `DryingShed`, `Bed_Herbs_1`, `Bed_Herbs_2`, `Bed_Leaf_1`, `Bed_Leaf_2`, `GardenFence`,
  `GardenBench`, `MushroomLogs`, `ThiefsLog`. Kit props as dressing under `Camp/BossCompound`.
- **Plants:** kit plant and mushroom meshes for smoke-leaf and mushrooms (size-checked), `Harvestable_HealingPlant`
  in the herb beds (six per bed).
- **Yes to:** grass in the two new ground zones; 25–35 clutter pieces above the camp's guide of about 900; a
  50,000 triangle budget; the project's door prefab on the house, unlocked.
