# Gang Corner Concepts — reference captures, prompts and build brief

> Read when generating or judging a gang corner artwork (G1–G8), or before building the corner.
> Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the boss's
> compound above it, whose wood and carpentry this corner continues: `BOSS_COMPOUND_CONCEPTS.md`; the hut family:
> `EAST_COURT_CONCEPTS.md`; the ground: `GROUND_CONCEPTS.md`.
> Spec: `spec-area-1-gang-corner`.

The gang's corner is the square under the boss's stair, between the inner palisade and the fight pit's west bank
(`Area1_Blockout/TentCamp/MafiaZone`, x 21..46, z 9..32). The boss's compound above it is built. Before this pack
the square below was half graybox: a stretched hall with no interior (`MafiaQuarters`), three bare hut boxes in a
row on the north side (`worker-hut-28` and its two copies), two flat tarps on poles (`worker-tarp-mafia`), a ring
of stones with four log seats (`Fire`), and an empty grass alcove 5 × 5 m under the boss's porch, between
`worker-hut-26` and the boss's landing. This pack fixes its look before the build: eight captures with temporary
massing shapes, one image-to-image prompt per capture, and the facts the build must keep.

---

## The place

- **Who lives here.** The gang's rank and file: the men who collect for the boss, run the pit's bets and sell his
  leaf. Ketch has a room of his own; Florian and Cesare sleep in the long room; Rocco holds the fire.
- **Who built it.** The same hands as the boss's house, with what was left over. Better than a worker hut (a
  porch, a hearth, a real door), poorer than the boss's (board roofs, no shingles, canvas where boards ran out).
- **The smoke den** fills the alcove under the boss's porch: a lean-to half dug into the bank, a low board roof
  on poles, sides of patched canvas, open toward the square. Benches and a log seat round an iron brazier, the
  leaf seller's crate table with his jars, bunches of leaf drying under the roof. The boss's landing above is its
  porch roof: two casks stand under it. Its back wall is rubble against the bank, with a plank door.
- **The cellar** is behind that door: a short stepped passage up through the bank into a low room under the
  boss's porch and the west half of his hall, dug against the boulders the house stands on: one of them bulges
  out of its north side. The boss's store: casks, crates, sacks, a shelf of jars, an iron-bound strongbox. A plank
  stair in the middle of the room climbs west through a hatch in his hall's floor and lands just inside his door.
  It is the only part of the corner that is off limits.
- **The long room** replaces the stretched hall on the west side, back to the palisade: one room with three
  bunks, a mess table, a rubble hearth, under a single-pitch board roof that falls toward the palisade. A plank
  porch runs along its whole front, facing the fire.
- **The card corner**: a patched canvas from the long room's porch to the next hut's eave, a table and two
  benches under it.
- **The enforcers' row** closes the north side: Ketch's room, a small gabled hut, then the open way north, then a
  twin hut (two rooms, two doors) with a shared porch.
- **The tally corner**, between two huts on the west side: a canvas, a board of tally marks, a small table with
  an iron cash box, a stool.
- **The market front**, on the corner's outer face toward the camp: a counter under a board awning on the door
  side of the trader's hut.
- **The gang fire**, in the middle: a stone ring with a spit and a pot, three heavy benches, a log seat, and the
  debt post: a tall post with a tally board, strips of leaf and an upturned clay pot on top.
- **At night** the fire burns, the brazier glows in the den, and three lanterns are lit: the long room's porch,
  the market front, and (seen only from inside) the cellar.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The den**: a board roof on poles with canvas sides as captured, or all canvas; how low and dark it reads
   under the boss's porch; how the rubble back wall and its door sit in the bank.
2. **The long room**: one single-pitch roof as captured, or a low gable; how its walls read beside the boss's
   house (same wood, rougher) and the worker huts.
3. **The porches** (long room, twin hut): plank decks on short posts with pole roofs, or bare earth under an eave.
4. **The row**: plain gabled huts of the east court's family, or with something that says "enforcers" (a heavier
   door, a shutter, a weapon rack) without leaving the labour camp.
5. **The canvas corners** (card corner, tally corner): how patched, how low, tied to eaves or to poles.
6. **The gang fire and the debt post**: how much the post stands out; a spit and a pot, or a bare ring.
7. **The market front**: a counter with an awning as captured, or a shutter that drops from the hut's wall.
8. **The cellar**: rubble walls and a packed-earth floor as captured, or shored with planks like the smuggling
   tunnel; how the stair meets the hall's floor.
9. **How much dressing** on the square: it must stay a place people cross.
10. **Night**: the fire, the den's brazier and two lanterns, or fewer.
11. **Ground**: how bare the square is, and where grass survives (the foot of the bank, wall feet, behind the row).

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Gang corner/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Gang corner/`).
4. **Generate G1 (the den from the fire) first**: it sets the look. Once it is accepted, add it as a second
   reference image to every other view and append this sentence to the template's second line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   If G1 comes back with an object the prompt did not ask for, regenerate it before using it as a reference: the
   other views copy its mistakes.
5. **G6 is an interior** and **G8 is the night view**: each replaces the template's sixth line, as given under the
   view. For G6 also delete the fifth line (`Ground materials…`): the room has no outdoor ground.
6. Fill the verdict log at the end.

In every capture the tall log palisade, the boss's house with its porch, landing, stair and stand, the board huts
with plank roofs, the grassy bank, the trees, the stone fort and the buildings beyond are real. Every smooth
single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat mid-brown walls | Plank walls: the long room, Ketch's room, the twin hut |
| Flat grey-brown slabs | Board roofs: the den, the long room and its porch, the row and its porch, the market awning |
| Light tan thin sheets | Patched canvas: the den's sides, the card corner's and the tally corner's sheets |
| Grey boxes | Rubble: the den's back wall, the long room's sill and hearth, the cellar's walls |
| Grey balls | Fire stones round the gang fire |
| Dull grey-brown slabs | Packed-earth floors: the long room, the cellar and its passage |
| Light orange-brown boxes, slabs and poles | Carpentry: porch decks and posts, benches, tables, bunk frames, the counter, the spit, the debt post, the den's poles and its door leaf, the cellar's joists, stair and shelf, the tally board |
| Light orange-brown lying cylinders | Log seats |
| Pale yellow cylinders | Barrels and casks |
| Off-white flattened balls | Sacks |
| Off-white slabs | Straw mattresses on the bunks |
| Dark brown boxes | Crates |
| Small dark-red cylinders | Clay jars and bottles; the one on top of the debt post is an upturned clay pot |
| Ochre hanging strips | Bunches of drying leaf |
| Black boxes and cylinders | Iron: the den's brazier, the pot over the fire, the cash box, the strongbox, a plate on the debt post |
| Small yellow boxes | Lights: lanterns, the coals in the brazier |

NPCs are hidden in the captures (in edit mode they stand in a T-pose). G1 was taken with the terrain's grass
hidden, so the den is not screened; G6 was taken with the boss's house and the terrain hidden, so the room can be seen at all; the grey rock in it is real.

---

## Template (same for all eight views)

Keep every line **verbatim**; only `{VIEW}` changes (and the sixth line for G6 and G8).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the timber house on the bank with its plank stair, landing and decks on posts, the board huts with their plank roofs, the stone walls and towers and the buildings in the distance are finished: keep them exactly as they are. Every smooth single-coloured box, slab, sheet, pole, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings, and add no object where the input shows none: paint no sack, barrel, crate, jar, log, weapon or piece of furniture that the view description does not name.
{VIEW}
The place is the gang's corner of a trading company's labour camp: the square where the men who collect debts, take bets and sell pipe leaf live, under their boss's house. The flat mid-brown walls are plank walls: squared posts of pitch-stained dark oak with the frame showing, horizontal weathered planks of two ages between them, some paler where a board was replaced, vertical boards in the gables. The flat grey-brown slabs are roofs of rough overlapping boards, grey and weathered, with ragged ends, weighted with lashed bark poles. The light tan sheets are old canvas: undyed, stained, patched with sackcloth, sagging between their ropes. The grey boxes are rough local rubble bound with clay. The light orange-brown boxes, slabs and poles are camp carpentry in weathered wood, heavier than it needs to be: plank decks on short posts, pole posts, plank benches and tables. The black shapes are blackened iron. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no half-timbered infill, no glass windows, no upper storey, no towers, no signboard, no banners, no heraldry, no carved ornament, no skulls, no fresh or new-looking timber, no flower beds, no lawn, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

The fourth line names only what every view shows. Barrels, sacks, crates, jars, hanging leaf, furniture and the
fire are named **in the view paragraphs that show them and nowhere else** (`.claude/rules/meshy-mcp.md`: every
object a prompt names gets painted). The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim.

---

## Views

### G1 — The den from the fire (the look-setting view)

Input: `refs/G1 the den from the fire ref.png`. Save as `G1 the den from the fire.png`.

```
View at eye level from the gang's square, looking south-east into a corner closed by the tall log palisade. In the middle stands the smoke den: a low lean-to, its flat roof of rough boards carried on five thin poles just under the deck of the house above, its two visible sides closed by hanging sheets of patched canvas, open toward the viewer between the poles. Inside, in the shade, an iron brazier stands on the earth floor with dull coals, a plank bench behind it and another on the right, and a short thick log lying as a seat in front. Under the roof on the left hang three bunches of brown dried leaf, and behind them a low plank door stands in a back wall of rough rubble built against the earth bank. On the left the timber house's landing on tall posts, its stair and the house above stay exactly as they are; under the landing stand two old oak casks with rusted hoops on the bare earth. On the right the corner of a board hut with its doorway, which stays. The ground of the square in the foreground is bare trampled earth, worn darker in a line that leads into the den; the bank on the left is coarse grass and bare earth; a strip of nettles and coarse grass grows along the canvas and at the hut's foot. The small yellow box on the brazier is its coals, a dull red-orange, giving no light. Nothing else stands under the landing or in front of the den: no crates, no sacks, no jars, no table, no tools.
```

### G2 — The square from the boss's landing

Input: `refs/G2 the square from the landing ref.png`. Save as `G2 the square from the landing.png`.

```
View from the plank landing of the timber house, looking west and down over the gang's square. The landing's worn planks, its pole rails, the cask and the bench in the foreground stay exactly as they are, and so does the second deck on the right. Below the rail at the bottom left, the flat board roof of the smoke den seen from above, weighted with two bark poles, and beside it the plank roof of a board hut, which stays. In the middle distance, against the tall log palisade on the left, the long room: a long low plank building under one single-pitch board roof, a plank porch on posts along its front with a bench on it. In front of it, in the middle of the square, the gang fire: a ring of stones with a spit of two forked poles and a crossbar, a black iron pot hanging from it, and heavy plank benches round it. On the right, the board roofs of the row: two low gabled plank huts and the porch roof of the nearer one. The board huts between them, the palisades, the big timber hall on the right and everything beyond stay exactly as they are. The square is bare trampled earth, darkest round the fire, with thin coarse grass only along the walls. No goods on the roofs; nothing hangs from the rails.
```

### G3 — The long room from the fire

Input: `refs/G3 the long room from the fire ref.png`. Save as `G3 the long room from the fire.png`.

```
View at eye level from the middle of the square, looking west at the long room. It stands against the tall log palisade: a plank building under one single-pitch roof of rough boards that is highest at the right end and falls to the left. Along its whole front runs a porch: a plank deck a step above the ground, three pole posts, a lean-to roof of boards. On the porch, from left to right: an old oak cask, a plank crate, an iron lantern hanging unlit on the middle post, and a heavy plank bench against the wall. The door stands open in the middle of the wall: inside, dimly, the end of a trestle table and a bench on a packed-earth floor. Left of the porch a sheet of patched canvas is stretched flat from the porch roof to the eave of the board hut at the left edge; under it a small heavy table with a plank bench on each side. The board hut on the left edge and the board hut on the right stay exactly as they are; so do the palisade, the stone tower above it and the hills. The ground in front is bare trampled earth, worn darkest in front of the porch step; a strip of coarse grass and dock leaves runs along the foot of the porch and under the canvas at the palisade's foot. The orange block at the bottom right corner is the end of a plank bench. Nothing else stands on the porch or under the canvas: no sacks, no jars, no weapons, no tools.
```

### G4 — The row and the fire from the den's mouth

Input: `refs/G4 the row from the den ref.png`. Save as `G4 the row from the den.png`.

```
View at eye level from the mouth of the smoke den, looking north across the gang's square. In the foreground the gang fire: a ring of grey fire stones on a bed of ash and charcoal, a spit of two forked poles and a crossbar over it with a soot-black iron pot hanging, two heavy plank benches on the left and one behind, and a short thick log lying as a seat on the right. Right of the fire stands the debt post: a tall squared post, taller than a man, with a blackened iron plate nailed at chest height and an upturned clay pot on its top. Behind the fire, the row: on the left a small gabled plank hut with a plank door, a short plank step and a low bench before it; on the right a longer gabled plank hut with a porch along its front, a plank deck on three pole posts under a lean-to board roof, an old oak cask at its right end. Between the two huts an open way leads on to the camp. On the far left, between two board huts that stay as they are, a small sheet of patched canvas shelters a plank table, a crate and a low cask. The plank stair on the right edge, the board huts, the big hall, the palisade and the trees behind stay exactly as they are. The ground round the fire is bare trampled earth, grey with ash near the stones; a worn darker line leads from the fire to the open way between the huts; the bank on the right under the stair is coarse grass. Nothing else stands on the square: no barrels, no sacks, no carts, no racks.
```

### G5 — The market front

Input: `refs/G5 the market front ref.png`. Save as `G5 the market front.png`.

```
View at eye level from the camp's lane, looking south-west at the outer face of the gang's corner. On the left, close, the plank gable wall of a small hut under its board roof: weathered horizontal planks between dark squared posts, no opening. Right of it, against the front of a board hut that stays exactly as it is, the market front: a heavy plank counter as long as two men, under a short awning of rough boards that slopes down from the hut's wall onto two thin pole posts. On the counter stand two stoppered clay jars and a small plank box; an iron lantern hangs unlit from the left awning post; a plank crate stands on the ground at the counter's left end, a second crate behind the counter, and one full sack of rough linen lies at its right end. The row of board huts running away on the right, the lane, the flags and the camp in the distance stay exactly as they are. The ground in front of the counter is bare trampled earth, worn darkest where customers stand; coarse grass and dock leaves grow along the foot of the plank wall on the left and round the awning posts. Nothing else is for sale and nothing hangs from the awning: no weapons, no meat, no cloth, no signboard.
```

### G6 — The cellar

Input: `refs/G6 the cellar ref.png`. Save as `G6 the cellar.png`.

Replace the template's **sixth line** (`Overcast sky…`) with:

```
Interior, underground, dark: one small warm light from an iron lantern hanging on the post in the middle, and a little cold grey daylight falling down the stair from the hatch above. The corners stay black. Muted earthy palette: dark wood browns, soot blacks, stone grays, dull clay reds; no saturated colors, no glow around objects.
```

and delete `no lit lanterns, ` from the last line. Delete the fifth line (`Ground materials…`). View paragraph:

```
Interior of a low cellar under a timber house, seen from the corner by its entrance, looking along the room. The wall on the right and the far wall are rough local rubble bound with clay, damp at the foot; the floor is packed earth. Overhead, close, heavy squared floor joists carry the wide planks of the floor above. In the middle of the room two squared timber posts prop the joists, an iron lantern hanging on the right one. Behind the posts a plank stair with open treads and no rail rises from the far end of the room toward the viewer, up to a hatch in the floor above; its foot stands free on the earth floor, a good step away from the far wall. On the left, behind the posts, a mass of grey living rock bulges out of the wall and the ceiling: it stays exactly as it is, rough and unworked, the room dug against it. Along the left wall in the foreground stand four old oak casks with rusted hoops. In the right foreground two plank crates are stacked, a full sack of rough linen lying behind them. Nothing else is stored here: no weapons, no gold, no bottles on the floor, no shelves, no cobwebs across the room, no windows.
```

### G7 — Overview

Input: `refs/G7 overview ref.png`. Save as `G7 overview.png`.

```
High view from the north-east over the gang's corner, a square of bare earth ringed by huts and closed at the back by the long log palisade. On the left the timber house with its shingled roofs, its porch, landing, stair and long deck stay exactly as they are. Tucked under the house's porch, against the palisade, the flat board roof of the smoke den, weighted with two bark poles, a plank door leaf and a rubble wall showing at its back. Right of it a board hut that stays, then a sheet of patched canvas stretched over a small table and two benches, then the long room: a long plank building under one single-pitch board roof with a rubble chimney at its far side, and a lower lean-to roof over the plank porch along its front. In the middle of the square, the gang fire: one ring of fire stones on ash with a spit and a black pot, three heavy plank benches round it, one short log seat, and one tall post beside it with a clay pot on top. On the right of the square, between two board huts that stay, a small sheet of patched canvas over a table and a cask. In the foreground the row: at the bottom right a small gabled plank hut with, on its far side against the next hut, a counter under a short board awning; at the bottom middle a longer gabled plank hut with a lean-to porch roof along the side facing the fire. Every board hut with a plank roof, the palisades, the second fire ring with its log seats beyond the huts on the right, the yard beyond the palisade and the buildings at the top stay exactly as they are. The square is bare trampled earth, darkest round the fire, with worn darker lines from the fire to each door, to the den, to the foot of the stair and out between the two huts of the row; coarse grass survives only along wall feet, at the foot of the bank on the left and behind the row. There is only one fire with a spit on the square. Nothing is stored on the roofs or in the open: no carts, no stacks of barrels, no heaps of sacks.
```

### G8 — Night, from the north way

Input: `refs/G8 night from the north way ref.png`. Save as `G8 night from the north way.png`.

Replace the template's **sixth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Three small warm lights only: a low cooking fire in the ring of stones in the middle, a dull red glow of coals inside the canvas den in the distance on the left, and one iron lantern on the porch post of the long building on the right. Their orange light falls a few metres on the nearest benches, posts, canvas and earth, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lanterns, ` from the last line. View paragraph:

```
View at night from the way into the gang's square, looking south. In the left foreground a pole post and the edge of a lean-to board roof, dark. In the middle the gang fire burns low in its ring of stones under a spit with a black pot; three heavy plank benches stand round it and a short log seat lies on its left. Left of the fire stands the debt post, a tall dark squared post with a clay pot on top. Behind it on the left the plank stair, the landing and the timber house on the bank stay exactly as they are, dark against the sky; at the foot of the bank, far back, the low canvas den under the house with a red glow inside, two casks beside it. In the middle distance a board hut that stays, and a pale sheet of canvas stretched beside it. On the right the long room: a low plank building under a single-pitch board roof with a plank porch on pole posts, a lit lantern on the middle post, a bench, a cask and a crate on the porch. The tall log palisade closes the back; the stone walls and the tower above it stay as they are, dark. The ground is bare trampled earth with a dull damp sheen near the fire; the grass on the left is dark. No one is here: no figures, no light in any hut's doorway, no torches on the palisade.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north); ground of the square y 0.5–0.9. The massing shapes of the captures were built
at these sizes.

| Piece | Where (x, z) | Sizes |
|-------|--------------|-------|
| Smoke den | x 37.9..43.6, z 9.9..15.1 | Floor y 0.6. Roof slab 5.9 × 5.3 m, top y ≤ 3.2 (the boss's landing floor is y 3.1–3.3, his porch 3.85). Five poles; canvas west (z 10..13.5), south, and north (x 40.35..42.6); open to the north-west. Rubble back wall x 42.6..43.6, doorway z 12.1..13.1, 2.15 m high |
| Den furniture | brazier (40.3, 12.5) | Benches at z 10.25..10.65 and x 42.05..42.45, log seat (38.9, 12.6), seller's crates and jars (41.9, 14.2), two casks under the landing (41.2, 16.1) and (41.3, 16.95) |
| Cellar passage | x 42.6..44.6, z 12.1..13.1 | Steps from y 0.6 up to y 1.85, about 32°, rubble sides, timber lintels |
| Cellar room | inside x 44.6..50.7, z 11.0..15.2 | Floor **y 1.85**, 2.0 m clear under the joists (y 3.85). Rubble walls 0.2 m visible, thicker toward the hole's edge. Posts at (47.2, 12.8) and (47.2, 13.9). The north side is partly living rock (below) |
| Cellar stair (**removed 2026-12-21**: the hall's floor is whole) | x 47.25..49.61, z 12.85..13.85 | One flight in the middle of the room, foot at x 49.61 (y 1.85) with 1.1 m of floor before the east wall, rising **west** to x 47.25 (y 4.05), 43°. The opening in the hall's floor is that rectangle; the top lands on the 1 m of hall floor inside the boss's door (x 46.25..47.25) |
| Long room | x 21.9..28.0, z 9.5..17.0 | Rubble sill to y 0.9, floor y 0.9. Single-pitch roof: y 3.2 at z 9.5 (palisade side) to y 4.2 at z 17. Door on the east wall, z 12.3..14.3. Hearth and chimney at (22.45, 13.3), chimney top y 4.75. Three bunks along the south wall, table at (25.5, 13.3) |
| Long room porch | x 28.0..30.5, z 9.8..17.0 | Deck y 0.8, four posts at x 30.4, lean-to roof 2.9 m deep |
| Card corner | canvas centre (32.2, 11.9) | 3.5 × 3.0 m sheet at y ≈ 2.75, from the porch roof to hut 26's west eave; table 0.9 m, two benches |
| Ketch's room | x 28.0..31.3, z 26.9..30.4 | Eave 3.1, ridge 4.3 (ridge along x). Door on the south wall, x 29.2..30.2 |
| North way | x 31.3..34.3 | Kept open, 3 m |
| Twin hut | x 34.3..40.7, z 26.6..30.2 | Eave 3.1, ridge 4.5, a wall between the rooms at x 37.5. Doors on the south wall, x 35.4..36.4 and 38.6..39.6. Porch z 25.4..26.6, three posts |
| Market front | counter x 25.0..27.2, z 30.35..30.85 | On `worker-hut-30`'s north (door) face; awning 2.6 × 1.7 m, posts at z 31.65 |
| Tally corner | canvas centre (26.7, 22.0) | 2.4 × 2.9 m at y ≈ 2.55; board on the west side, table with the cash box, a stool, a cask |
| Gang fire | (34.7, 19.9) | Stone ring r 0.8, spit 2 m wide; benches north (z 21.75..22.2), south (z 17.6..18.05), west (x 32.35..32.8); log seat (36.9, 19.0); debt post (37.3, 21.2), 2.4 m |

Constraints:

- **The palisade.** The player jumps 1.27 m. The inner palisade's top is y 5.3 at x 22..38, 6.0 at x 40..45,
  7.2 at x 46. No surface a player can stand on above y ≈ 3.6 within reach of it: the long room's roof falls
  toward the palisade (3.2 at its edge), the den's roof stays under 3.2 and is Not Walkable, like every roof.
- **The cellar differs from the spec's frozen text**, which says "floor y 0.6" and a stair in two flights along
  the hall's west wall. With the hall floor at y 4.05 and its joists at 3.85, a stair from y 0.6 cannot keep both
  2 m of headroom and a slope under 45°. The floor is raised to y 1.85 (agreed by the user, 2026-12-20) and the
  first rise is the stepped passage from the den. The first massing put the flight along the west wall with its
  foot against the north wall, where nobody could step onto it (the user's remark): the flight now runs east-west
  in the middle of a longer room, with clear floor at its foot and the hall's floor at its top.
- **Living rock.** `FightPit/Rock_04 (1)` and `(2)` and two `Garden_North` cliff rocks reach under the house's
  north side, down to y 1.7 at about x 45.7..49, z > 13.5 (seen in the G6 capture). They carry the box's braces
  and are not moved: the cellar is dug against them. Before modelling, measure their colliders against the
  stair's strip and the casks' places; if the rock crosses the flight, the strip moves south, not the rock.
- **The boss's house changes**: an opening x 47.25..49.61, z 12.85..13.85 in the hall floor with a rail on its
  north, south and east sides; the surgeon's chair and its stand moved; the steps up to the dais (`DoorSteps`,
  x 48.5..49.6, z 13.38..14.52) moved about 1.2 m east; the rubble sill under the west wall replaced by a beam
  over z 11..15.2, and the porch's posts re-footed on the cellar's wall. The dais keeps its length. All through
  `build_boss_compound.py`.
- **A terrain hole** over the cellar and the passage: whole cells of 0.977 m, inside the rubble walls' outer
  face; the terrain tool cuts it again on every run. The den's back wall and the boss's porch skirt hide its edge.
- **No ladder exists in the game**: every level change here is a stair or steps under 45°.
- **Doorways** 2.1 × 1 m at least, steps under 0.3 m. The den's back door is the project's door prefab, unlocked.
- **Off limits:** the cellar only, as one more box of `RestrictedAreas/RA_BossCompound`. Everything else is public.
- **Things that follow the pieces:** Ketch's bed (`SmugglersTunnel/KetchBed`) and its approach go into Ketch's
  room; `Spot_Silas_Night` and `Spot_Cassius_Night` go to bunks in the long room; `Quests/Brann_GangFireSpot`
  stays at the fire; Ketch's bottle (`Camp/TradeGoods`) goes on his room's shelf.
- **Things removed:** `MafiaQuarters`, `worker-hut-25`, the three `worker-hut-28`, both `worker-tarp-mafia`,
  `Fire`. `worker-hut-26`, `-27`, `-29`, `-30` stay.
- **Walks kept:** fire → den, long room door, stair foot, the east court's hidden passage (21.75, 21.3), and the
  north way. All were complete paths in the survey.
- **Owner:** hand-owned root `MafiaZone/GangCorner` with `Pieces`; the user's own props under `Camp/GangCorner`.
- **Budget:** 60,000 triangles for the corner (the graybox it replaces: about 5,000).

### Ground brief

- **Zone.** The square west of x 37 lies in no zone of `camp-ground.json` today. A new zone `gang-square`,
  x 21.5..44, z 9.3..31, bare earth by default; its east edge overlaps `pit-west-bank` (x 37..46.5): the bank keeps
  its grass, the flat keeps the earth.
- **Worn lines**, 1.5–2 m wide, all from the fire (34.7, 19.9): to the long room's step (30.6, 13.3); into the
  den (38.6, 14.4) → (40.3, 13.2); to Ketch's door (29.7, 26.6); to the twin's porch (37.5, 25.3); out by the
  north way (32.8, 24) → (32.8, 31.5); to the hidden passage (28, 20.5) → (21.75, 21.3). The existing `boss-stair`
  line keeps its points. One more in front of the market counter: (24.5, 31.6) → (28.2, 31.6).
- **Wet spots:** the drip line of the long room's porch (x 30.7, z 10..17), the den's west canvas foot (x 37.8,
  z 10..13.5), under the two casks by the landing, in front of the twin's porch step.
- **Ash:** a ring at the gang fire; a small one at the den's brazier (under cover).
- **Grass survives** at the palisade's foot behind the long room and the den, along the bank's foot, behind the
  row (z > 30.4), round the canvas corners' poles.
- **Clutter anchors** (piece paths under `MafiaZone/GangCorner/Pieces`): `GangFire` → `fire`; `Den` → `fire`,
  `underCover`; `LongRoomPorch` → `goods`; `MarketFront` → `goods`; a firewood stack by the long room → `wood`.
- **Decal routes:** boot prints fire → long room and fire → den; an ash ring at the fire; a puddle at the porch's
  drip line. Area 1's decals are at their cap: these replace decals the removed graybox carried, or wait for the
  user's OK to raise it.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| G1 the den from the fire | 2026-12-20 | yes | **Carry:** board roof on thin poles, patched canvas sides, rubble back wall with a low plank door, leaf bunches under the roof, brazier, two benches, log seat, two casks under the landing, nettles along the canvas. **Ignore:** the rubble pier under the boss's landing (his compound, not this build), the wood chips, the straw in hut 26. |
| G2 the square from the landing | 2026-12-20 | yes (second try) | **Carry:** the square as one bare earth floor round the fire, the long room's single pitch, the row's gables, roof poles on the den. **Ignore:** the den's board side wall (G1's canvas holds), the bench against it, the red flags, the straw heaps. **Differs from** the brief: none. |
| G3 the long room from the fire | 2026-12-20 | yes | **Carry:** single-pitch board roof, plank walls rougher than the boss's house, plank deck porch on short posts with a board lean-to roof, one lantern on a porch post, the card corner's patched sheet from the porch roof to a pole and an eave, trestle table and benches under it, a cask and a crate by the door. **Ignore:** the stone tower behind the palisade, the grass over the square (too green: the square is earth). **Differs from** the brief: the doorway reads wider than 2 m; the brief's 2 m holds. |
| G4 the row from the den | 2026-12-20 | yes | **Carry:** plain gabled huts of the east court's family, a heavier ledged door with paler replaced planks as the only "enforcer" mark, the twin's plank porch, the fire as a stone ring with a spit and a pot, plank benches and a log seat, the debt post as a tall dark post with a rusted iron band. **Ignore:** the rubble wall on the bank under the boss's stair, the broken jar on the post unless the user wants it. |
| G5 the market front | 2026-12-20 | yes | **Carry:** a plank counter on trestle legs under a board awning on two poles, a lantern on an awning post, two jars, a small box, crates and one sack at its foot, dock leaves at the wall foot, a strip of stones under the awning's drip line. **Ignore:** the cart ruts (no cart comes here), the red flags. |
| G6 the cellar | 2026-12-20 | yes | **Carry:** rubble walls, packed earth floor, heavy joists and boards overhead, two posts, an open-tread plank stair with clear floor at its foot, living rock breaking through the north wall, three casks, stacked crates and sacks, one lantern on a post. **Ignore:** the daylight down the stair (the hatch opens into the hall, not outdoors). |
| G7 overview | 2026-12-20 | layout from `v1`, materials from the second try | **Carry:** from `v1`, where everything stands; from the second try, the roofs (boards with poles, patched in places) and the patched canvas sheets. **Ignore:** the second try's layout, its second fire and its diagonal palisade. |
| G8 night from the north way | 2026-12-20 | yes | **Carry:** four lights and no more: the fire low and orange, a dull red glow inside the den, one lantern on the long room's porch, and (G5) one at the market front; the rest of the square dark. **Ignore:** the casks at the stair's foot (they stay under the landing), the stone tower on the skyline. |

Rows proposed by Claude from the images on 2026-12-20.

**Decided by the user on 2026-12-20:** the rows above, the answers to the eleven questions and the build plan below are agreed as written, with the cellar as in the build brief (the spec's frozen line was changed to match). No jar on the debt post.

**Generated on 2026-12-20** by Claude through Tripo Studio's web page (`studio.tripo3d.ai/fr/workspace/generate-image`,
driven in Chrome; the Tripo connector has no prompt + image repaint). Nano Banana Pro, 16:9, one image per view,
1376 x 768, no credits spent (the page's free quota, 8 of 100 used). G1 from its capture alone; G2 to G8 with the
capture first and G1 second, the template's second line reading "Repaint the first input image ... where the first
image shows none" followed by the second-reference sentence (with "or its objects" added).
**G2 and G7 regenerated the same day** at the user's request (first tries kept as `... v1.png`), with one sentence
added after the second-reference sentence: "No flat single-coloured surface may remain in the result: every flat
brown wall, every flat orange bench, deck, post and pole, every flat tan sheet and every flat grey slab must be
painted as its real weathered material, including those in the foreground and at the edges of the image." Free
quota 10 of 100.

First look, before the user's verdict (not verdicts):

- **G1** as asked; adds wood chips in the foreground, straw in hut 26, and a rubble pier under the landing.
- **G2** (second try) everything painted, the den roof now boards weighted with poles. The den's side came out as
  a board wall, not canvas; a bench was added against it and a stair rail in the foreground. First try (`v1`): the
  den roof stayed a placeholder.
- **G3** as asked (long room open-fronted, porch, lantern, card corner under canvas with its table). A crenellated
  stone tower was added behind the palisade.
- **G4** as asked; the debt post carries a rusted iron band and a broken jar on top. A rubble wall appears on the
  bank under the boss's stair.
- **G5** as asked (counter under a board awning, two jars, crates, a sack, a lantern); cart-like ruts in the lane.
- **G6** as asked: stair down the middle with clear floor at its foot, living rock on the north side, casks, crates,
  one lantern on a post. Daylight falls down the stair from the hatch.
- **G7** (second try) everything painted, but **the camera and the layout drifted**: the palisade runs diagonally
  and the huts are rearranged, with a second fire outside the corner. Use it for materials and roofs, and `v1`
  (walls flat brown, benches and debt post flat orange) for the layout. Neither is a faithful overview.
- **G8** as asked (red glow in the den, one lantern on the long room's porch, the fire low); the casks moved from
  under the landing to the stair's foot, and a stone tower stands on the right skyline.

### Answers to the eleven questions (agreed 2026-12-20)

1. **The den:** a board roof on five thin poles, weighted with two lashed poles, with patched canvas on the west,
   south and part of the north side (G1). Low and dark under the porch: the roof stays under y 3.2. The back wall
   is rough rubble set into the bank, with a low ledged plank door.
2. **The long room:** one single-pitch board roof falling toward the palisade (G3, G8). Plank walls of the hut
   family's wood, rougher than the boss's house: boards of two ages, no frame showing beyond the corner posts.
3. **The porches:** plank decks on short posts with board lean-to roofs on pole posts, for the long room and the
   twin hut alike.
4. **The row:** plain gabled huts of the east court's family. One mark only: a heavier ledged door with paler
   replaced planks. No weapon rack, no shutter.
5. **The canvas corners:** heavily patched, low (2.55–2.75 m), tied to an eave on one side and to poles on the
   other.
6. **The gang fire:** a stone ring with a spit and a pot, three plank benches and a log seat. The debt post is a
   tall dark post with a rusted iron band and ring, standing clear of the benches.
7. **The market front:** a counter under a board awning on two poles, as captured. No drop shutter.
8. **The cellar:** rubble walls and a packed-earth floor, heavy joists overhead, not shored like the tunnel. The
   stair is one open-tread plank flight; the living rock shows on the north side.
9. **Dressing:** sparse. Goods stand against walls only (casks under the landing, a cask and a crate by the long
   room's door, the counter's goods). Nothing in the middle of the square but the fire and its seats.
10. **Night:** four lights: the fire, the den's brazier (a dull red), one lantern on the long room's porch, one at
    the market front. The cellar's lantern is separate and lit at all hours (no daylight reaches it).
11. **Ground:** bare trampled earth over the whole square, darkest round the fire and on the lines to the doors.
    Grass only at the bank's foot, the palisade's foot, wall feet and behind the row. One ash ring, two puddles
    at most (the porch's drip line, in front of the twin's step).

### Build plan (agreed 2026-12-20)

**Pipeline:** generated prefab in movable pieces with a place command (the guard post's and the east court's
pipeline). `models/gang corner/Source~/build_gang_corner.py` loads the east court's script as a library (one wood,
the hut family's walls and roofs) and writes `GangCorner.fbx` and `GangCorner.json`; `GangCornerBuilder` builds
`GangCorner.prefab`; `Tools/World/Place Area 1 Gang Corner` removes the graybox, cuts the terrain hole, places the
prefab under the hand-owned root `MafiaZone/GangCorner` and moves the beds and spots. The boss's house changes go
through `build_boss_compound.py` and its own builder.

**Pieces** (`MafiaZone/GangCorner/Pieces/<name>`):

| Piece | Carries | Moves by hand? |
|-------|---------|----------------|
| `Den` | roof, poles, canvas sides, rubble back wall and door frame, brazier and its night light, benches, log seat, leaf bunches, seller's crates and jars | no: tied to the cellar passage |
| `Cellar` | passage steps, rubble walls, posts, casks, crates, sacks, lantern (always lit); the stair was removed on 2026-12-21 | no: tied to the terrain hole and the boss's house |
| `LandingCasks` | the two casks under the boss's landing | yes |
| `LongRoom` | walls, roof, sill, floor, hearth and chimney with its light, three bunks, table and benches | yes |
| `LongRoomPorch` | deck, posts, lean-to roof, lantern, a cask and a crate | yes (with the long room) |
| `CardCorner` | table, two benches, the far pole | yes; its sheet is generated cloth tied to the porch roof and hut 26's eave, laid by the place command |
| `KetchRoom` | hut, door frame, shelf | yes |
| `TwinHut` | two rooms, two doors, porch deck, posts and roof | yes |
| `TallyCorner` | board, table with the cash box, stool, cask, poles | yes; sheet laid by the place command |
| `MarketFront` | counter, awning, poles, lantern, jars, crates, sack | yes (stands against hut 30) |
| `GangFire` | stone ring, spit, pot, the fire's night light | yes |
| `Bench_North`, `Bench_South`, `Bench_West`, `LogSeat` | one seat each | yes |
| `DebtPost` | post, iron band and ring | yes |
| `FirewoodStack` | a modelled stack by the long room | yes |

**Ground:** as the ground brief above, with the wet spots cut to two puddles (answer 11). Decals: Area 1 is at
its cap, so the corner's boot prints, ash ring and puddles take the place of those the removed graybox carried;
the counts are measured before the first ground run and any shortfall is put to the user, not taken.

**Differs from the spec's frozen text:** the cellar (floor y 1.85, one flight east-west in the middle of a longer
room, the dais keeps its length), as logged in the spec's change log. The frozen block is the user's to change.

**Open before modelling:** the rocks' colliders against the cellar stair's strip (if a rock crosses it, the strip
moves south); the broken jar on the debt post (G4, G8), left out unless the user wants it.

---

## As built (2026-12-20)

> **Changed 2026-12-27** (`spec-camp-district-landmarks`): a joint of meat hangs on the gang fire's spit in place of the pot; 48,224 triangles.

Built captures: `Art/Artworks/Starting area/Camp/Gang corner/built/` (G0 top-down, G1 to G7 by day, G1, G5, G6 and G8
at 23:00 in Play). Pipeline and contract: `Prefabs/World/GangCorner/CLAUDE.md`. 17 pieces, 46,312 triangles since the stair was removed (46,932 as first built).

**Differs from the artworks and the brief:**

- **The cellar.** Floor at y 1.85 (the user's change at the first pause). The den's back door is the game's
  `Poor small door`, unlocked. As first built, a flight rose along the room's south side through a railed 3 m
  opening in the hall's floor; on 2026-12-21 the user had it removed (`spec-gang-cellar-seal-and-porch-extension`):
  the hall's floor is whole and the cellar is reached from the den only. The boss's porch was widened west onto the
  den's back wall, with a strip out to the landing, so its deck and roof hide the rubble of that wall and of the
  passage's cap from above.
- **The long room** stands on a rubble sill (floor 0.9) with a porch and steps; its roof falls toward the palisade
  and its chimney stands 2.2 m over the roof (out of a jump's reach).
- **The twin hut** stands on a sill (floor 1.25) with a porch of its own.
- **Canvas corners** hang from their own poles (modelled cloth in the piece), not tied to the porch or hut 26, and
  the card corner stands further south than drawn.
- **Bunks and pallets are furniture**; the only bed is Ketch's own, moved into his room.
- **The fire's seats** are the game's seat prefabs (three benches and a log, two places each), not modelled planks;
  the west bench stands 1.6 m from the ring so Rocco's spot lies between them.
- **The cellar's lantern is always on**; the other five lights follow the clock.

**Ground as built** (`camp-ground.json`, entries `gang-*`):

- Zone `gang-square`, x 21.5..42, z 9.3..32.3 (1.3 m further north than the brief, for the market's front), listed
  before `pit-west-bank` so the flat is earth and the bank keeps its grass.
- Seven worn lines from the fire (long room, den, Ketch's door, twin's porch, north way, hidden passage, market
  counter), a trodden disc at the fire, two mud spots, two wet spots (the porch's drip line, the landing casks)
  with a puddle each.
- Litter: `gang-fire` (`fire`), `gang-firewood` (`wood`), `gang-market` (`goods`, under the awning),
  `gang-landing-casks` (`goods`). Marks: boot prints fire → long room and fire → den, the fire's ash ring.
- **Left out of the agreed plan:** no ash or litter at the den's brazier and no goods litter at the long room's
  porch, and no puddle before the twin's step: the caps the user raised (clutter by 11 pieces to 1,087, decals to
  248, 247 used) cover the four anchors above and no more.

**Known limits:** `Prefabs/World/GangCorner/CLAUDE.md` → Known limits (the older jump from hut 26's ridge among them).
