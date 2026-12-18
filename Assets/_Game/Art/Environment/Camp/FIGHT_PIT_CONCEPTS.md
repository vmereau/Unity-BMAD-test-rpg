# Fight Pit and Lakeside Concepts — reference captures, prompts and build brief

> Read when generating or judging a fight pit artwork (F1–F8), or before building the pit, its gateway and the spots
> round it. Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the house
> that overlooks it: `BOSS_COMPOUND_CONCEPTS.md`; the pieces model the build copies: `GUARD_POST_CONCEPTS.md`; the
> ground: `GROUND_CONCEPTS.md`. Spec: `spec-area-1-fight-pit-lakeside`.

The pit is the round bowl under the gang boss's box (`Area1_Blockout/FightPit`, floor centre (52.5, 24)). Before this
pack it was a graybox: two grey posts in the gap of its north bank and 16 copies of one rock. The ground between it and
the lake held a cut trunk, a bench rock and a loose stone, and the path to the east two barricades. No NPC, routine spot or quest uses any of
it. This pack fixes its look before the build: eight captures with temporary massing shapes, one image-to-image prompt
per capture, and the facts the build must keep.

---

## The place

- **Who built it.** The gang, for the night fights that the Company pretends not to know about. Dug by tired men and lined with
  whatever came off the warehouse carts: stolen planks, pier piles, rubble. It is rougher than the boss's house above it.
- **The pit.** A round floor of churned mud, empty. Its edge is a wall about 1.2 m high, planks behind short piles with
  rubble where the planks ran out, and a ledge of packed earth on top where the crowd stands. On the south side the
  black garden rocks are the wall, with the boss's box above them.
- **The gateway.** The only level way in: two thick pier piles and a lintel in the gap of the north bank, a hurdle gate,
  hurdle wings to the banks, a fire basket on each side. Fighters tie their used hand wraps to the lintel.
- **The fighters' corner.** Left of the crowd, right of the gate as one walks in: a canvas lean-to with its back to the bank, a bench,
  a rail of practice clubs, a water butt, a table with bandages.
- **The betting table.** A plank counter on the lake side of the way in, with a board for the tallies.
- **The cheap side.** Log seats on the pit's east crest, for those who are not let onto the boss's stand.
- **The washing place.** Plank steps down between the shore rocks to a gravel shelf at the water: a plank mat, a bucket,
  a line of washed rags. The blood goes into the lake.
- **The crowd's fire.** A ring of stones and a few seats on the open lakeside, where the crowd waits between fights.
- **The lookout.** A seat behind a low hurdle on the lake side of the east path: someone always watches the quarry road.
- **At night** the two gateway baskets and the crowd's fire burn, and a small lantern hangs by the tally board.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The lining**: how planks, piles and rubble mix; how ragged its top is; how it ends against the rocks.
2. **The gateway**: how heavy the piles and the lintel are, and whether the hanging wraps read as wraps.
3. **Hurdles**: woven rods as described, or rough boards.
4. **The lean-to**: canvas as captured, or boards.
5. **The floor**: how churned and how stained; how little blood is enough.
6. **Dressing**: how much stands round the betting table, the fire and the lean-to before it stops reading as poor.
7. **Night**: three fires and a lantern, or fewer.
8. **Ground**: how far the bare earth spreads over the lakeside, and where grass survives.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Fight pit/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Fight pit/`).
4. **Generate F1 first**: it sets the look. Once it is accepted, add it as a second reference image to every other
   view, start the template's second line with `Repaint the first input image.` instead of `Repaint the input image.`
   and append this sentence to that line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   If F1 holds an invented object, regenerate it before using it: the other views copy it.
5. **F8 is the night view**: it replaces the template's sixth line and shortens the last one, as given under the view.
6. Fill the verdict log at the end.

In every capture the rocks, the banks, the trees, the lake, the log palisade, the boss's house with its box and its
stand, the gang house and the fort are real. Every smooth single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Bright orange posts, beams, planks and boxes | Carpentry: the lining's piles and planks, the gateway, fence stakes, lean-to frame, tables, benches, plank steps, the plank mat |
| Bright orange lying cylinders; the short upright one | Log seats; a stump seat |
| Grey panels in the lining; the grey box and the grey disc | Rubble panels; a flat washing stone and the fire's ring of stones |
| Sand-coloured slabs on top of the lining | The ledge: packed earth |
| Ochre-yellow panels | Hurdles: woven rods (the gate leaf and wings, the lookout's fence) |
| Dark olive or dull beige sheets | The lean-to's patched canvas |
| Pale yellow cylinders | Casks and the water butt; the small ones a wooden bucket and a bowl |
| Off-white strips and box | Washed rags; folded bandages |
| Dark red strips | Old cloth: hand wraps on the lintel, one stained rag on the line |
| Dark brown box on the counter, dark brown panel, dark brown poles | The money box; the tally board; practice clubs. The disc inside the fire ring is ash |
| Small purple cylinders | Clay jugs |
| Black boxes on poles | Iron fire baskets |
| Small yellow boxes | Lights: coals in the baskets and the fire, the lantern by the tally board |

The flat dark-brown huts west of the lakeside and the thin dark-brown rail along the water are graybox of other sites:
they keep their place and their shape. NPCs are hidden in the captures.

---

## Template (same for all eight views)

Keep every line **verbatim**; only `{VIEW}` changes (and the sixth and last lines for F8).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks, the trees and the water, and repaint their surfaces; ignore the hard cast shadows of the input. The large grey and black rocks, the weathered plank buildings with their decks and rails, the walls of upright sharpened logs and the buildings in the distance are finished: keep them exactly as they are. The lake stays open water. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Do not add, move or remove buildings. Add no object where the input shows none.
{VIEW}
The place is an illegal fighting pit, built by a gang inside a trading company's labour camp from stolen timber and rubble. The bright orange shapes are rough camp carpentry: unplaned weathered planks of different ages and widths, round piles with split tops, dark and wet at the foot, lashed with rope or held by bent iron nails; nothing is straight, nothing matches. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no glass, no new towers, no signboard, no lettering, no banners, no flags, no heraldry, no carved ornament, no skulls, no spikes, no chains, no cages, no weapons, no pools of blood, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flower beds, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

The fourth line names only the carpentry that every view shows. Hurdles, canvas, rubble, casks, rags, clubs and the
fire are named **in the view paragraphs that show them and nowhere else** (`BOSS_COMPOUND_CONCEPTS.md` → Round 1). The
ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim.

---

## Views

### F1 — From the gateway (the look-setting view)

Input: `refs/F1 from the gateway ref.png`. Save as `F1 from the gateway.png`.

```
View at eye level from the lakeside, looking south through the gateway of the fighting pit. In the middle stand two thick old pier piles carrying a heavy rough lintel; from the lintel hang five narrow strips of old cloth, used hand wraps, stiff and stained rusty brown. The ochre-yellow panels on both sides of the gateway are hurdles: fences of woven grey rods between thin stakes; the right one climbs the bank with the ground. In front of each hurdle a black iron fire basket on a pole, cold, with dead coals. Through the gateway a short passage lined with planks leads down to the round floor of the pit, empty mud from edge to edge; behind it on the left a piece of the pit's low wall of planks and piles with one panel of rough rubble bound with clay (grey), and on the bank above it log seats (the lying cylinders). Behind the pit the tall rocks with the plank house above them, which stay. In the left foreground the end of a rough plank counter with a small closed wooden box on it, and beside it an old oak cask with rusted iron hoops (the pale yellow cylinder). At the right edge the end of a pole rail and a corner of patched canvas on a post. Far left, a few plank steps going down between rocks and, small in the distance, a low woven hurdle. The ground in front of the gateway is bare trampled earth, a darker worn line of mud and boot prints running through the gateway, a shallow puddle beside it; coarse grass only on the bank at the right and at the feet of the hurdles.
```

### F2 — The pit floor, looking south

Input: `refs/F2 pit floor looking south ref.png`. Save as `F2 pit floor looking south.png`.

```
Low view from the floor of the fighting pit, looking south at the tall grey rocks that close it, with the boss's roofed plank box above them on slanted braces; rocks, box, the long plank stand on posts at the right and the bank under it stay exactly as they are. On the left and on the right a low wall about chest high runs round the edge of the floor up to the rocks: rough horizontal planks behind short round piles, and between them the grey panels, rough local rubble bound with clay. On top of the wall a narrow ledge of packed earth. On the bank above the wall at the left edge, the end of a log seat. The planks are scuffed, splintered and splashed with mud, with a few old dark stains. The floor is churned dark grey-brown mud, scuffed by feet, with two shallow puddles and small stones trodden into it, and one or two old rusty-brown stains, small and dull. Tufts of coarse grass only at the foot of the rocks and of the wall. The floor of the pit is empty from edge to edge: no furniture, no barrels, no logs, no posts, no straw, nothing stored.
```

### F3 — From the boss's box

Input: `refs/F3 from the boss box ref.png`. Save as `F3 from the boss box.png`.

```
High view from the boss's box, over its worn pole rail in the foreground, looking north down into the fighting pit. The round floor is empty churned mud. Round it runs a low wall of rough planks behind short round piles, with some panels of rough rubble bound with clay (grey); on top of the wall a narrow trodden ledge of packed earth (the sand-coloured slabs), where the crowd stands. At the far side a short plank-lined passage leads out through the gateway: two thick piles and a heavy lintel with a few strips of old cloth hanging from it, a gate leaf of woven rods standing open, hurdles of woven rods (ochre-yellow) on both sides and a black iron fire basket on a pole behind each, cold. Left of the gateway, on the grass behind the bank, a lean-to of patched dirty canvas on poles (the dark sheet) with a bench and a small table under it. Beyond the gateway, small, a plank counter, a cask and log seats round a ring of fire stones. On the right, on the bank, log seats in two rows; below them by the water, between the rocks, a plank mat and a line of washed rags. The big timber house by the water, the log palisade, the rocks, the stand on the left and the lake stay exactly as they are. Feet have worn the ledge and the banks near the gateway bare; the west bank is coarse grass. Nothing stands on the floor of the pit.
```

### F4 — The night crowd's ground

Input: `refs/F4 the night crowds ground ref.png`. Save as `F4 the night crowds ground.png`.

```
View at eye level across the open lakeside ground, looking south toward the gateway of the fighting pit. In the foreground a ring of fire stones with grey ash and charcoal in it, cold; round it two log seats, a rough plank bench and an old oak cask (the pale yellow cylinder). Behind, on the left, the betting table: a rough plank counter on plank legs with a small closed wooden box and a clay jug on it, a stump seat behind it, an old cask beside it, and a dark plank board on two posts with rows of short chalk strokes, no letters, with a small iron lantern, unlit. In the middle the gateway: two thick pier piles, a heavy lintel with a few strips of old stained cloth, hurdles of woven grey rods on both sides (ochre-yellow), a black iron fire basket on a pole in front of each, cold. On the right the fighters' corner: a low lean-to of patched dirty canvas on poles (the dark and beige sheets), open toward the viewer, with a bench and a small table with folded bandages, a jug and a bowl; in front of it a pole rail with four plain wooden practice clubs leaning on it; at its right an oak water butt. Behind it the plain dark-brown board huts, which keep their place and shape and have old weathered plank walls and roofs. The thin dark rail at the left edge stays. The water lies at the left behind the rocks. The ground is bare trampled earth round the fire and toward the gateway, darker and muddier on the line between them; coarse grass spreads from the right, thin and trodden, thicker behind the lean-to. Ash and charcoal lie by the fire ring, a wet patch by the water butt.
```

### F5 — The washing place and the cheap side

Input: `refs/F5 washing place and cheap side ref.png`. Save as `F5 washing place and cheap side.png`.

```
View from the water's edge, looking south up a narrow ramp between large rocks. In the foreground a small shelf of wet gravel: a mat of four old planks, beside it a flat washing stone (the grey box) and a wooden bucket (the small pale yellow cylinder). At the left of the mat two thin poles with a sagging rope between them, and four washed rags of undyed linen hanging from it, one of them stained dull brown-red. From the shelf plank steps, each a single worn board pressed into the earth, climb the ramp between the rocks. Above, at the top of the bank on the right, two log seats with their backs to the lake, and behind them the long grey rocks and the boss's plank house, which stay. Far behind on the left, small, a low hurdle of woven rods. The big rocks keep their shape and place; the lake at the left stays open water. The ramp is worn bare earth with gravel, dark and wet near the water; the planks and the rock feet are wet; a little coarse grass grows only where the ramp meets the rocks. No boat, no jetty, no net.
```

### F6 — The lookout

Input: `refs/F6 the lookout ref.png`. Save as `F6 the lookout.png`.

```
View from the path along the lake shore, looking north-east over the water. In the middle a lookout's place: a short rough plank bench, and behind it on the lake side a low fence of two hurdles of woven grey rods between thin stakes (the ochre-yellow panels), leaning a little, chest high for a man sitting. In the left foreground the corner of an old plank table, which stays. At the left edge the end of the topmost plank step of a way down to the water (the flat bar), pressed into the earth. Behind the hurdles the lake, open water, a few rocks in it, and on the far shore a grassy slope with bare birch trees, which stay exactly as they are. The path in the foreground is bare trampled earth with small stones and one shallow puddle, worn darker in front of the bench; coarse grass and dry stalks only at the feet of the hurdles and along the edge of the bank. Nothing else stands here: no fire, no barrel, no tent.
```

### F7 — Overview

Input: `refs/F7 overview ref.png`. Save as `F7 overview.png`.

```
High view from above the lake, looking south-west over the fighting pit. In the middle the round floor of the pit, empty churned mud. Round its north, east and west edges runs a low wall of rough planks and short piles with a few panels of rough rubble (grey), a ledge of packed earth on top; on the south the tall rocks under the boss's house close it. On the near right the gateway: two thick piles and a lintel, hurdles of woven rods (ochre-yellow) on both sides, two black iron fire baskets on poles, cold. Right of it a lean-to of patched dirty canvas, a small rail of wooden clubs and a water butt. Nearer, a plank counter with a dark board on posts and a cask. At the right a ring of fire stones with ash, two log seats, a bench and a cask. On the pit's near bank, at the left of the gateway, log seats in two rows. Below them plank steps go down between the big shore rocks to a plank mat at the water and a line of washed rags. At the far left a low hurdle of woven rods with a bench. The boss's house and garden, the plank stand, the dark board huts, the palisade, the camp behind it, the rocks, the thin dark rails by the water and the lake at the bottom stay exactly as they are. The ground is bare trampled earth along the ways people walk: from the huts to the gateway, from the fire to the gateway, round the pit's east side to the steps and on to the hurdle at the left; between these ways coarse olive grass creeps in. Nothing stands on the floor of the pit.
```

### F8 — Night, from the lakeside

Input: `refs/F8 night from the lakeside ref.png`. Save as `F8 night from the lakeside.png`.

Replace the template's **sixth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Four small warm lights only: a low fire in the ring of stones in the foreground, burning coals in the two iron baskets at the gateway, and one small lantern on a post by the dark board. Their orange light falls a few metres on the nearest wood and mud, and no further. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no lit windows, no glow around objects.
```

and delete `no fire, no lit lanterns, ` from the last line. View paragraph:

```
View at night across the open lakeside ground, looking south toward the gateway of the fighting pit. In the foreground a ring of stones with a low fire; behind it a log seat, in front of it a rough plank bench, at its right an old oak cask (the pale yellow cylinder). On the left the betting table: a rough plank counter with a small wooden box and a clay jug, an old cask behind it, and a dark plank board on two posts with rows of short chalk strokes, no letters. In the middle the gateway: two thick piles and a heavy lintel with strips of old cloth, hurdles of woven rods on both sides, an iron basket of burning coals on a pole on each side; through it, in the dark, a piece of the pit's low plank wall. On the right a low lean-to of patched canvas on poles with a bench and a small table with bandages under it, in shadow; before it a pole rail with four wooden clubs leaning on it, at its right an oak water butt. Behind them the rocks and the boss's house with its box, dark against the sky; the board hut at the right edge, the palisade, the fort wall and the trees stay as they are. At the left the lake, black open water with a dull reflection of the sky, and a thin rail at its edge. The ground is bare trampled earth with boot prints, shining dully where it is wet, with coarse grass at the right.
```

---

## Build brief (facts the build keeps)

Measured on the site on 2026-12-17 and on the massing used for the captures (world coordinates, x east, z north).

| What | Value |
|------|-------|
| Floor | Centre (52.5, 24), y −0.83. Flat to radius 5.5 m today, to be widened to 6.2 m. The inner 11 m stay clear of props |
| Banks today | At radius 7: y 0.84 west, 0.6 north-west, 0.29 east, −0.2 north. Crest at radius 9: y 3.1 west, 1.0..1.4 east. The north gap is y 0.55 at z 33, −0.22 at z 31, −0.65 at z 30 |
| Lining | Face at radius 6.2, from the floor to y 0.4 (1.2 m), pile heads to y 0.65. Two arcs (degrees from east, counter-clockwise): **−42..71** (east) and **109..229** (west), 8 bays each, about 1.6 m a bay; in the massing 3 bays of each arc are rubble |
| Ledge | On top, about 0.8 m wide beyond the lining, y 0.4 |
| Passage | Plank sides at x 50.5 and 54.5, z 29.9..32.8, tops at about y 0.75 |
| Gateway | Posts at x 51.1 and 53.9 on z 33, 0.38 m thick, so **2.4 m clear**; lintel 4 m long, underside about y 3.45; leaf of woven rods open inward along the west side, to (50.95, 30.6) |
| Wings | Hurdles 1.2 m high from the posts to x 48.8 and x 56, on z 33..33.2 |
| Fire baskets | (50.15, 34) and (54.85, 34), 1.45 m poles |
| Lean-to | x 44.4..48.4, z 33..35.7, roof y 2.86 at the front (north) and y 2.2 at the back against the bank; west side closed by a sheet |
| Under and by it | Bench (45.75, 33.75), bandage table (47.4, 34), club rail (49, 35.8), water butt (43.85, 35.4) |
| Betting table | Counter 0.7 × 2.2 m at (54.4, 36.6), 0.94 m high; tally board on x 55.5; stump (55.05, 36.5); cask (54.5, 34.95); lantern on the board's south post |
| Cheap side | Five log seats at radius 7.9 and 9.0 between −24° and 12°, 2.0–2.3 m long, 0.42 m thick; a stump at 21° |
| Washing place | Eight plank steps x 64.8..65, z 24.5..29.1; mat 1.5 × 1.2 m about (65.7, 31.9) at y −1.4; washing stone (66.45, 32.15); bucket (66.75, 31.5); rag line (66.05, 29.3) to (67.25, 30.9), top y 0.3 |
| Crowd's fire | Ring 1.24 m wide at (50, 40.5); logs 1.75 m out at 200° and 285°, bench at (49.1, 42.1), cask (47.9, 41.4) |
| Lookout | Bench at (69.9, 17.7) facing the lake; hurdles (71.5, 16.5) → (70.7, 18.5) → (69.5, 20.3), 0.9 m high |

Constraints:

- **The floor is for fighting**: no prop inside radius 5.5 m.
- **The wider floor is a sculpt** within 7.5 m of the centre, made in the scene after `Capture Area 1 Terrain Sculpt` and captured again.
  `FightPit.Offset` in `Area1TerrainMath` is not changed.
- **Open walks, on the NavMesh:** the tents and the gang house to the gateway; round the pit (53, 36) → (56, 34.3) →
  (59, 32.6) → (60.8, 31) → (61.9, 29) → (62.3, 26) → (62.8, 22.5) → (65, 21.4), then the east path to the quarry. The
  first stretch passes the end of the east wing, the cask and the betting table: check it with a 0.6 m radius on the built pieces.
- **The boss garden stays closed all round** (dropped at the build, see *As built*). No piece may be a step up to its rocks: the lining stops where it meets
  them, no log seat stands near the south rocks. Rerun the held-jump walk (`Editor/World/CLAUDE.md` → Play tests).
- The lining (1.2 m) is just under the player's jump (1.27 m): the player can climb out, NPCs use the gateway.
- **Removed by the build:** `FightPit/Rock_00..03` and `Rock_09..13`, both `GapPost_*`, the pieces of `Camp/Lakeside`
  in the way, `SM_Barricade_Var5 (2)` and `(5)`. **Kept:** `Rock_04`, `04 (1)`, `04 (2)`, `05..08`, every `EastBank` rock, the bench and crate of
  `Outskirts/EastBarricade`. The captures also hide its stool (68.8, 20.4), which would stand by the hurdle: keep it or not at the build.
- Public ground: no restricted area. Steps under 0.3 m. At most 45,000 triangles.

### Ground brief

Mud on the floor and the lakeside today, grass to the west; no zone covers the plot (`pit-west-bank` ends at x 46.5,
`east-shore` starts at x 63.5). On it lie 110 clutter pieces and no hand edits of its own.

- **Zones (new):** `fight-pit`, x 46.5..62, z 17.5..33, and `lakeside`, x 43..57, z 33..47; bare in the middle, grass at
  the edges. Exact windows and grounds at the build, so that nothing changes outside the plot.
- **Worn lines (trodden):** tents to the gateway, (43, 38) → (48, 37) → (52.5, 35.2) → (52.5, 30), 2.2 m; fire to the
  gateway, (50.5, 39) → (52.2, 36), 2 m; round the pit to the east path, the walk above, 2 m.
- **Wet spots:** the pit floor (two puddles), the water butt (43.85, 35.4), the washing shelf.
- **Stony:** the passage under the gateway; the shelf is stony already (`east-shore`).
- **Clutter anchors (piece paths, fixed at the build):** the crowd's fire, recipe `fire`; the two gateway baskets, recipe
  `basket`; the casks of the betting table, recipe `goods`. Room for ash, charcoal and straw comes from the pebble cap, the sum unchanged.
- **Decals, at most 16:** prints on the tents line and on the way round, two puddles on the floor, one at the water
  butt, ash rings under the fire and the baskets. No ruts: no cart comes here.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| F1 from the gateway | 2026-12-17 | Yes, the reference | **Carry:** thick split-topped piles with a bowed lintel laid across them, rusty cloth strips, woven grey hurdles between stakes (the right one climbing the bank), three-legged iron fire baskets, a plank sill in the gateway, piles lashed with rope, the mud with one puddle and grass at the wall feet. **Ignore:** a palisade on the eastern hills; leftover basket poles with a wooden head; the cluster of cut piles in front of the left wing; a heap of coal and the thick chip litter; broad-leaved plants |
| F2 pit floor looking south | 2026-12-17 | Yes | **Carry:** the lining: wide planks behind round piles, rubble panels, short stub piles lashed at the foot of the main ones, an uneven top, a gap to the rocks closed by a pile. **Ignore:** F1's foreground copied onto the floor (chips, stones, the same puddle): the floor stays empty |
| F3 from the boss box | 2026-12-17 | Yes | **Carry:** the plank boards down the passage, the lining seen from above with the worn ledge behind it, the patched canvas on thin poles, the log seats on the crest. **Ignore:** a second boss house and the fort painted across the lake; two long benches beside the log seats; straw heaps on the floor; orange and yellow placeholders left by the lean-to |
| F4 the night crowds ground | 2026-12-17 | Yes | **Carry:** the whole lakeside group: the fire ring with ash spread round it, bark-covered logs, the plank bench, the table with its box, jug and stump, the lantern on the tally board's post, a patched lean-to closed at its back and side, the club rail. Pale linen strips on the lintel. **Ignore:** writing on the board (strokes only); red-painted rail posts; a second cask by the gate. **Differs from** F1: posts run up past the lintel (F1 is followed) |
| F5 washing place and cheap side | 2026-12-17 | Yes | **Carry:** worn plank steps set into the earth, the four-plank mat, a washing stone hollowed by use with water in it, the stave bucket, linen rags and one brown one on a sagging rope. **Ignore:** F1's foreground copied in (table, two fire baskets, hurdle, rail post, chips, broad-leaved plants); log seats with a back rest |
| F6 the lookout | 2026-12-17 | Yes | **Carry:** the plank bench in front of two woven hurdles on lashed stakes, grass at their feet. **Ignore:** F1's foreground copied in (table, two fire baskets, sill, chips); a house on stilts at the left; extra rocks by the water |
| F7 overview | 2026-12-17 | Yes | **Carry:** the layout reads: one ring, one gate, small groups spaced apart with bare earth between them and grass in the corners nobody walks; loose rubble along the outer foot of the lining. **Ignore:** the tall sharp boards of the lining (it stays 1.2 m); placeholders left unpainted; heaps of cloth by the mat |
| F8 night from the lakeside | 2026-12-17 | Yes | **Carry:** the light: three small fires that reach a few metres, coals glowing through the iron straps, the rest blue and dark. **Ignore:** the layout, which is F1's camera (fire ring in front of the gate, two benches, the gateway shut by a plank gate and a log); writing on the board |

Generated by the user with their own tool. F5, F6 and F8 copied the camera or the foreground of the second reference (F1) although the prompt
forbids it: their own view is the capture, the artwork gives only materials and light.

### Decided by the user on 2026-12-17

1. **Lining:** F2. Wide planks behind round piles, about one panel in three of rubble, lashed stub piles, an uneven top; the last pile stands
   against the rock.
2. **Gateway:** F1. Two thick piles, a bowed lintel on top, seven strips of old cloth, some rusty and some pale.
3. **Hurdles:** woven rods, for the wings, the gate leaf and the lookout.
4. **Lean-to:** patched canvas on poles, closed at the back and on the west side (F4).
5. **Floor:** churned mud and puddles, no blood: no artwork shows any, and a stain would need a new decal texture.
6. **Dressing:** F4 as it is, with one cask fewer. No chip heaps: nobody cuts wood here.
7. **Night:** three fires and the small lantern on the tally board (F4, F8).
8. **Ground:** F7. Bare earth where people walk and round the fire, grass in the corners, behind the lean-to and along the rail.

- **Changes to the layout:** the betting table stands 0.6 m further north with its cask behind it (the cask stood in the walk round the
  pit); a plank sill in the gateway and boards down the passage; three-legged fire baskets.
- **Pipeline:** generated prefab + place command, in about 27 pieces.
- **Ground:** two new zones; about 45 ash and charcoal pieces, the same number of pebbles taken off the plot; at most 16 decals.

## As built

Accepted by the user on 2026-12-17. Captures: `Artworks/Starting area/Camp/Fight pit/built/`. Model and prefab:
`Prefabs/World/FightPit/CLAUDE.md`. 31 pieces, 39,596 triangles.

- **The garden is no longer sealed.** The user deleted the invisible `EastBank/GardenWalls`: no invisible walls in the
  game. Walking never gets in; holding jump does, from the pit's bank and the lake side, always inside `RA_BossCompound`.
- **Differs from the artworks:** hurdles coarser and darker than the painted wicker; the lean-to's canvas plainer; grass
  tufts at the lining's foot; the floor is the mud the artworks were painted over. The strips use their own material,
  `M_Camp_RustCloth`, because `M_Camp_Rag` read maroon.
- **Differs from the brief:** the ground zones are smaller (`fight-pit` (47, 20)..(58, 30.5), `lakeside`
  (43, 34)..(55, 44)), so that rock-foot litter stays within the caps; no stony spot in the gateway; a worn line down the
  washing steps. The stool of `Outskirts/EastBarricade` stayed.
- **Added:** a stone under the north post of the boss's stand, which the dig had left over the bank.
- **Night:** three fires and the lantern as painted, so the pit's floor is dark. The user accepted it so.
- **Ground:** 16 new decals, which fill Area 1's cap (200); clutter caps add up to 899 of 900.
